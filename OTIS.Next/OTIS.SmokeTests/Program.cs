using System.Text.Json;
using OTIS.Engine;

var root = Path.Combine(Path.GetTempPath(), "otis-smoke-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
try
{
    var csv = Path.Combine(root, "sample.csv");
    File.WriteAllText(csv,
        "Origen;Destino;Fecha;Duración\n" +
        "+12025550100;+12025550199;2026-12-30 10:30:00;65\n" +
        "+12025550100;+12025550199;2026-12-30 10:30:00;65\n");

    var records = FileReader.Read(csv);
    Check(records.Count == 2, "CSV: lectura de dos registros");
    Check(records[0].SourceRow == 2 && records[1].SourceRow == 3, "Procedencia: filas originales");
    Check(Path.GetFullPath(csv) == records[0].SourceFile, "Procedencia: ruta absoluta");
    Check(records[0].Normalized.GetValueOrDefault("origin") == "+12025550100", "Normalización de encabezados");

    var phone = PhoneNormalization.Normalize("+1 202-555-0100");
    Check(phone.Normalized == "+12025550100", "Normalización telefónica internacional");
    Check(phone.ValidationStatus == "syntax_only", "Estado de validación telefónica");

    var summary = JsonSerializer.SerializeToElement(
        Operations.Execute("summary_cdr", csv, null, null));
    Check(summary.GetProperty("valid_communications").GetInt32() == 2, "Estadísticas CDR: comunicaciones válidas");
    Check(summary.GetProperty("total_duration_seconds").GetInt64() == 130, "Estadísticas CDR: duración total");

    var validation = JsonSerializer.SerializeToElement(
        Operations.Execute("validate_records", csv, null, null));
    Check(validation.GetProperty("invalid_records").GetInt32() == 0, "Validación de registros");

    var dedup = JsonSerializer.SerializeToElement(
        Operations.Execute("deduplicate_exact", csv, null, null));
    Check(dedup.GetProperty("kept_count").GetInt32() == 1, "Deduplicación: conservar un registro");
    Check(dedup.GetProperty("exact_duplicates_count").GetInt32() == 1, "Deduplicación: detectar duplicado exacto");

    Console.WriteLine("OTIS C# smoke tests: todas las comprobaciones aprobadas.");
}
finally
{
    try { Directory.Delete(root, recursive: true); } catch { }
}

static void Check(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException("FALLO: " + name);
    Console.WriteLine("OK: " + name);
}
