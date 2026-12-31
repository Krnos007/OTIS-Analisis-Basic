using System.Text;
using System.Text.RegularExpressions;
using System.Text.Json.Serialization;

namespace OTIS.Engine;

public sealed record SourceRecord(
    [property: JsonPropertyName("values")] Dictionary<string, string?> Values,
    [property: JsonPropertyName("source_file")] string SourceFile,
    [property: JsonPropertyName("source_sheet")] string? SourceSheet,
    [property: JsonPropertyName("source_row")] int SourceRow,
    [property: JsonPropertyName("original_headers")] IReadOnlyList<string> OriginalHeaders,
    [property: JsonPropertyName("normalized")] Dictionary<string, string?> Normalized);

public static class HeaderMap
{
    private static readonly Dictionary<string, string> Aliases = Build();
    private static Dictionary<string, string> Build()
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        var groups = new Dictionary<string, string[]>
        {
            ["origin"] = ["origen", "origin", "a", "numero origen", "numero de origen", "numero a", "from", "calling number"],
            ["destination"] = ["destino", "destination", "b", "numero destino", "numero de destino", "numero b", "to", "called number"],
            ["date"] = ["fecha", "date", "fecha llamada", "fecha de llamada", "datetime", "fecha hora"],
            ["time"] = ["hora", "time", "hora llamada"],
            ["duration"] = ["duracion", "duration", "segundos", "duracion segundos", "duration seconds"],
            ["type"] = ["tipo", "type", "servicio", "service"],
            ["message"] = ["mensaje", "sms", "contenido", "message", "text"],
            ["direction"] = ["direccion", "direction", "sentido", "in out"],
            ["number"] = ["numero", "number", "msisdn", "abonado", "subscriber"],
            ["province"] = ["provincia", "province", "estado", "state"],
            ["municipality"] = ["municipio", "municipality", "localidad"],
            ["lac"] = ["lac", "location area code"],
            ["antenna"] = ["antena", "celda", "cell id", "ci", "cell"],
            ["location"] = ["ubicacion", "location", "area", "localidad"],
            ["latitude"] = ["latitud", "latitude", "lat"],
            ["longitude"] = ["longitud", "longitude", "lon", "lng"]
        };
        foreach (var (field, names) in groups) foreach (var name in names) map[Clean(name)] = field;
        return map;
    }

    public static string Clean(string? value)
    {
        var normalized = (value ?? "").Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var ch in normalized)
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark)
                sb.Append(char.ToLowerInvariant(ch));
        return Regex.Replace(Regex.Replace(sb.ToString(), "[^a-z0-9]+", " "), @"\s+", " ").Trim();
    }

    public static Dictionary<string, string?> Normalize(IReadOnlyList<string> headers, Dictionary<string, string?> values)
    {
        var result = new Dictionary<string, string?>(StringComparer.Ordinal);
        var seen = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var header in headers)
        {
            var clean = Clean(header);
            if (!Aliases.TryGetValue(clean, out var field)) continue;
            if (seen.TryGetValue(field, out var previous) && previous != clean)
                throw new InvalidDataException($"Encabezados ambiguos: varias columnas representan el campo '{field}'.");
            seen[field] = clean;
            if (!result.ContainsKey(field)) result[field] = values.GetValueOrDefault(header);
        }
        return result;
    }
}
