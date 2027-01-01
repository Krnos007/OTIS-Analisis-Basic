namespace OTIS.Engine;

public static class Operations
{
    public static object Execute(string operation, string path, string? sheet, Dictionary<string, System.Text.Json.JsonElement>? options)
    {
        options ??= new();
        OperationOptionsValidator.Validate(operation, options);
        var records = FileReader.Read(path, sheet);
        return operation switch
        {
            "read_records" => new { row_count = records.Count, records },
            "global_search" => Search(records, options),
            "deduplicate_exact" => Deduplicate(records),
            "summary_cdr" => CommunicationStatistics.SummarizeCdr(records, GetString(options, "subject_number")),
            "summary_sms" => CommunicationStatistics.SummarizeSms(records, GetString(options, "subject_number")),
            "summary_locations" => LocationStatistics.Summarize(records, GetString(options, "subject_number")),
            "compare_locations" => LocationStatistics.Compare(records, GetString(options, "number_a"), GetString(options, "number_b"), GetInt(options, "window_minutes", 60)),
            "separate_communications" => CommunicationSelection.Separate(records, GetStringArray(options, "selected_numbers")),
            "validate_records" => RecordValidation.Validate(records),
            "normalize_phones" => NormalizePhones(records, options),
            "common_contacts" => ContactAnalysis.CommonContacts(records, GetStringArray(options, "subject_numbers")),
            "relationship_graph" => RelationshipGraph.Analyze(records, GetStringArray(options, "subject_numbers"), GetInt(options, "max_levels", 3), GetInt(options, "max_routes", 5000), GetInt(options, "max_edge_visits", 200000)),
            "compare_files" => CompareFiles(path, options),
            "merge_files" => MergeFiles(path, sheet, options),
            _ => throw new ArgumentException($"Operación aún no implementada en el motor C#: {operation}")
        };
    }


    /// <summary>Runs one analysis over a selected set of local source files.</summary>
    public static object ExecuteMany(string operation, IReadOnlyList<string> paths, string? sheet,
        Dictionary<string, System.Text.Json.JsonElement>? options)
    {
        options ??= new();
        if (operation == "compare_files" && !options.ContainsKey("second_path") && paths.Count >= 2)
        {
            using var secondPathDocument = System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(paths[1]));
            options["second_path"] = secondPathDocument.RootElement.Clone();
        }
        OperationOptionsValidator.Validate(operation, options);
        if (paths.Count == 0) throw new ArgumentException("Seleccione al menos un archivo de entrada.");
        if (paths.Count > 100) throw new ArgumentException("OTIS admite hasta 100 archivos por ejecución.");
        foreach (var path in paths)
        {
            if (!File.Exists(path)) throw new FileNotFoundException($"No existe el archivo de entrada: {path}", path);
        }

        if (operation == "compare_files")
        {
            var firstPath = paths[0];
            var secondPath = GetString(options, "second_path");
            if (string.IsNullOrWhiteSpace(secondPath)) throw new ArgumentException("compare_files requiere un segundo archivo.");
            var firstRecords = FileReader.Read(firstPath, GetString(options, "first_sheet") ?? sheet);
            var secondRecords = FileReader.Read(secondPath, GetString(options, "second_sheet"));
            var comparison = FileSetOperations.Compare(firstRecords, secondRecords);
            var comparedPaths = new[] { firstPath, secondPath };
            return AddBatchMetadata(comparison, comparedPaths, firstRecords.Concat(secondRecords).ToList());
        }

        if (operation == "merge_files")
        {
            var allPaths = paths.ToList();
            if (options.TryGetValue("paths", out var additional) && additional.ValueKind == System.Text.Json.JsonValueKind.Array)
            {
                foreach (var item in additional.EnumerateArray())
                {
                    if (item.ValueKind != System.Text.Json.JsonValueKind.String) continue;
                    var candidate = item.GetString();
                    if (!string.IsNullOrWhiteSpace(candidate) && !allPaths.Contains(candidate, StringComparer.OrdinalIgnoreCase))
                        allPaths.Add(candidate);
                }
            }
            if (allPaths.Count > 100) throw new ArgumentException("La unión admite como máximo 100 archivos.");
            var sets = allPaths.Select((path, index) => (IReadOnlyList<SourceRecord>)FileReader.Read(path, index == 0 ? sheet : null)).ToList();
            var merged = FileSetOperations.Merge(sets);
            return AddBatchMetadata(merged, allPaths, sets.SelectMany(x => x).ToList());
        }

        var records = paths.SelectMany(path => FileReader.Read(path, sheet)).ToList();
        object result = operation switch
        {
            "read_records" => new { row_count = records.Count, records },
            "global_search" => Search(records, options),
            "deduplicate_exact" => Deduplicate(records),
            "summary_cdr" => CommunicationStatistics.SummarizeCdr(records, GetString(options, "subject_number")),
            "summary_sms" => CommunicationStatistics.SummarizeSms(records, GetString(options, "subject_number")),
            "summary_locations" => LocationStatistics.Summarize(records, GetString(options, "subject_number")),
            "compare_locations" => LocationStatistics.Compare(records, GetString(options, "number_a"), GetString(options, "number_b"), GetInt(options, "window_minutes", 60)),
            "separate_communications" => CommunicationSelection.Separate(records, GetStringArray(options, "selected_numbers")),
            "validate_records" => RecordValidation.Validate(records),
            "normalize_phones" => NormalizePhones(records, options),
            "common_contacts" => ContactAnalysis.CommonContacts(records, GetStringArray(options, "subject_numbers")),
            "relationship_graph" => RelationshipGraph.Analyze(records, GetStringArray(options, "subject_numbers"), GetInt(options, "max_levels", 3), GetInt(options, "max_routes", 5000), GetInt(options, "max_edge_visits", 200000)),
            _ => throw new ArgumentException($"Operación no compatible con procesamiento por lotes: {operation}")
        };
        return AddBatchMetadata(result, paths, records);
    }

    private static object AddBatchMetadata(object result, IReadOnlyList<string> paths, IReadOnlyList<SourceRecord> records)
    {
        var node = System.Text.Json.JsonSerializer.SerializeToNode(result) as System.Text.Json.Nodes.JsonObject
            ?? new System.Text.Json.Nodes.JsonObject { ["result"] = System.Text.Json.JsonSerializer.SerializeToNode(result) };
        node["input_file_count"] = paths.Count;
        node["input_record_count"] = records.Count;
        node["input_files"] = System.Text.Json.JsonSerializer.SerializeToNode(paths);
        var diagnostics = paths.Select(path =>
        {
            var fileRecords = records.Where(record =>
                string.Equals(Path.GetFullPath(record.SourceFile), Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase)).ToList();
            var sample = fileRecords.FirstOrDefault();
            var headers = sample?.OriginalHeaders ?? Array.Empty<string>();
            var fields = sample?.Normalized.Keys.OrderBy(x => x, StringComparer.Ordinal).ToArray() ?? Array.Empty<string>();
            var message = fileRecords.Count == 0
                ? "No se detectaron filas de datos. El lector no puede inferir encabezados de un archivo sin registros."
                : fields.Length == 0
                    ? "Se leyeron filas, pero ningún encabezado coincide con los campos reconocidos por OTIS."
                    : "Encabezados y campos normalizados detectados.";
            return new
            {
                file = Path.GetFullPath(path),
                record_count = fileRecords.Count,
                sheet = sample?.SourceSheet,
                original_headers = headers,
                recognized_fields = fields,
                diagnostic = message
            };
        }).ToArray();
        node["import_diagnostics"] = System.Text.Json.JsonSerializer.SerializeToNode(diagnostics);
        return node;
    }

    private static object CompareFiles(string firstPath, Dictionary<string, System.Text.Json.JsonElement> options)
    {
        var secondPath = GetString(options, "second_path");
        if (string.IsNullOrWhiteSpace(secondPath)) throw new ArgumentException("compare_files requiere options.second_path.");
        var first = FileReader.Read(firstPath, GetString(options, "first_sheet"));
        var second = FileReader.Read(secondPath, GetString(options, "second_sheet"));
        return FileSetOperations.Compare(first, second);
    }

    private static object MergeFiles(string firstPath, string? firstSheet, Dictionary<string, System.Text.Json.JsonElement> options)
    {
        var paths = new List<string> { firstPath };
        if (options.TryGetValue("paths", out var values) && values.ValueKind == System.Text.Json.JsonValueKind.Array)
            paths.AddRange(values.EnumerateArray().Where(x => x.ValueKind == System.Text.Json.JsonValueKind.String)
                .Select(x => x.GetString()!).Where(x => !string.IsNullOrWhiteSpace(x)));
        if (paths.Count > 100) throw new ArgumentException("La unión admite como máximo 100 archivos por ejecución.");
        // Respect the sheet selected for the primary workbook; additional files remain whole-file imports.
        var sets = paths.Select((p, index) => (IReadOnlyList<SourceRecord>)FileReader.Read(p, index == 0 ? firstSheet : null)).ToList();
        return FileSetOperations.Merge(sets);
    }

    private static object Search(IReadOnlyList<SourceRecord> records, Dictionary<string, System.Text.Json.JsonElement> options)
    {
        var query = GetString(options, "query")?.Trim() ?? "";
        if (query.Length == 0) throw new ArgumentException("La búsqueda requiere un texto no vacío.");
        var limit = GetInt(options, "limit", 1000);
        if (limit is < 1 or > 10000) throw new ArgumentOutOfRangeException(nameof(limit), "limit debe estar entre 1 y 10000.");
        var selected = options.TryGetValue("fields", out var f) && f.ValueKind == System.Text.Json.JsonValueKind.Array
            ? f.EnumerateArray().Where(x => x.ValueKind == System.Text.Json.JsonValueKind.String).Select(x => x.GetString()!).ToHashSet(StringComparer.Ordinal)
            : new HashSet<string>(StringComparer.Ordinal);
        var matches = new List<object>(); var total = 0;
        foreach (var record in records)
        {
            var found = record.Values.Where(x => (selected.Count == 0 || selected.Contains(x.Key)) && x.Value?.Contains(query, StringComparison.OrdinalIgnoreCase) == true)
                .Select(x => new { field = x.Key, value = x.Value }).ToList();
            found.AddRange(record.Normalized.Where(x => (selected.Count == 0 || selected.Contains(x.Key)) && x.Value?.Contains(query, StringComparison.OrdinalIgnoreCase) == true)
                .Select(x => new { field = x.Key, value = x.Value }));
            if (found.Count == 0) continue;
            total++;
            if (matches.Count < limit) matches.Add(new { source = new { source_file = record.SourceFile, source_sheet = record.SourceSheet, source_row = record.SourceRow }, matches = found, record });
        }
        return new { query, match_count_returned = matches.Count, total_match_count = total, limit, truncated = total > limit, matches };
    }

    private static object Deduplicate(IReadOnlyList<SourceRecord> records)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var kept = new List<SourceRecord>(); var duplicates = new List<SourceRecord>();
        foreach (var record in records)
        {
            var key = System.Text.Json.JsonSerializer.Serialize(record.Values.OrderBy(x => x.Key, StringComparer.Ordinal));
            if (seen.Add(key)) kept.Add(record); else duplicates.Add(record);
        }
        return new { input_count = records.Count, kept_count = kept.Count, exact_duplicates_count = duplicates.Count, kept_records = kept, duplicate_records = duplicates };
    }


    private static object NormalizePhones(IReadOnlyList<SourceRecord> records, Dictionary<string, System.Text.Json.JsonElement> options)
    {
        var nationalCountry = GetString(options, "national_country");
        var assumeNational = options.TryGetValue("assume_national", out var assume) && assume.ValueKind == System.Text.Json.JsonValueKind.True;
        var fields = options.TryGetValue("fields", out var f) && f.ValueKind == System.Text.Json.JsonValueKind.Array
            ? f.EnumerateArray().Where(x => x.ValueKind == System.Text.Json.JsonValueKind.String).Select(x => x.GetString()!).ToHashSet(StringComparer.Ordinal)
            : new HashSet<string>(["origin", "destination", "number"], StringComparer.Ordinal);
        var results = new List<object>();
        foreach (var record in records)
        {
            foreach (var field in fields)
            {
                if (!record.Normalized.TryGetValue(field, out var value) || string.IsNullOrWhiteSpace(value)) continue;
                var normalized = PhoneNormalization.Normalize(value, nationalCountry, assumeNational);
                results.Add(new { field, result = normalized, source_file = record.SourceFile, source_sheet = record.SourceSheet, source_row = record.SourceRow });
            }
        }
        return new { input_records = records.Count, phone_values_processed = results.Count, national_country = nationalCountry, assume_national = assumeNational, results };
    }

    private static IReadOnlyList<string> GetStringArray(Dictionary<string, System.Text.Json.JsonElement> options, string name) =>
        options.TryGetValue(name, out var value) && value.ValueKind == System.Text.Json.JsonValueKind.Array
            ? value.EnumerateArray().Where(x => x.ValueKind == System.Text.Json.JsonValueKind.String).Select(x => x.GetString()!).ToList()
            : Array.Empty<string>();
    private static string? GetString(Dictionary<string, System.Text.Json.JsonElement> options, string name) =>
        options.TryGetValue(name, out var value) && value.ValueKind == System.Text.Json.JsonValueKind.String ? value.GetString() : null;
    private static int GetInt(Dictionary<string, System.Text.Json.JsonElement> options, string name, int fallback) =>
        options.TryGetValue(name, out var value) && value.TryGetInt32(out var n) ? n : fallback;
}
