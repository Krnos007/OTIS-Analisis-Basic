namespace OTIS.Engine;

public static class FileSetOperations
{
    private static string Canonical(SourceRecord record) => string.Join("\u001e", record.Values
        .Select(x => (Header: HeaderMap.Clean(x.Key), Value: x.Value?.Trim()))
        .OrderBy(x => x.Header, StringComparer.Ordinal).ThenBy(x => x.Value, StringComparer.Ordinal)
        .Select(x => x.Header + "\u001f" + (x.Value ?? "<NULL>")));

    private static object Source(SourceRecord r) => new { source_file = r.SourceFile, source_sheet = r.SourceSheet, source_row = r.SourceRow };

    public static object Compare(IReadOnlyList<SourceRecord> a, IReadOnlyList<SourceRecord> b)
    {
        var mapA = a.GroupBy(Canonical).ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);
        var mapB = b.GroupBy(Canonical).ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);
        var common = mapA.Keys.Intersect(mapB.Keys, StringComparer.Ordinal).Order(StringComparer.Ordinal).Select(key => new
        {
            row_content = mapA[key][0].Values,
            count_a = mapA[key].Count,
            count_b = mapB[key].Count,
            sources_a = mapA[key].Select(Source),
            sources_b = mapB[key].Select(Source)
        }).ToList();
        var onlyA = new List<SourceRecord>(); var onlyB = new List<SourceRecord>();
        foreach (var pair in mapA) { var matched = Math.Min(pair.Value.Count, mapB.GetValueOrDefault(pair.Key)?.Count ?? 0); onlyA.AddRange(pair.Value.Skip(matched)); }
        foreach (var pair in mapB) { var matched = Math.Min(pair.Value.Count, mapA.GetValueOrDefault(pair.Key)?.Count ?? 0); onlyB.AddRange(pair.Value.Skip(matched)); }
        return new { count_a = a.Count, count_b = b.Count, exact_match_groups = common,
            exact_match_rows_a = common.Sum(x => Math.Min(x.count_a, x.count_b)), only_in_a = onlyA, only_in_b = onlyB,
            similarity_policy = "Solo se comparan filas completas con contenido exacto normalizado por encabezado; no se infieren coincidencias aproximadas.",
            note = "Revise la procedencia y las diferencias de formato antes de extraer conclusiones." };
    }

    public static object Merge(IReadOnlyList<IReadOnlyList<SourceRecord>> sets)
    {
        if (sets.Count == 0) throw new ArgumentException("Indique al menos un conjunto de registros.");
        var records = sets.SelectMany(x => x).ToList();
        var excess = records.GroupBy(Canonical, StringComparer.Ordinal).Sum(g => Math.Max(0, g.Count() - 1));
        return new { record_count = records.Count, source_count = sets.Count, exact_repetition_excess = excess,
            records, policy = "Fusión aditiva: no elimina ni modifica registros y conserva la procedencia original." };
    }
}
