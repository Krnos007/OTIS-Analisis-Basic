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
            ["origin"] = [
                "origen", "origin", "a", "numero origen", "numero de origen", "numero a", "from", "calling number",
                "calling party", "a party", "numero llamante", "teléfono origen", "telefono origen",
                "msisdn a", "msisdn-a", "calling msisdn", "caller number", "caller"
            ],
            ["destination"] = [
                "destino", "destination", "b", "numero destino", "numero de destino", "numero b", "to", "called number",
                "called party", "b party", "numero llamado", "teléfono destino", "telefono destino",
                "msisdn b", "msisdn-b", "called msisdn", "callee number", "callee"
            ],
            ["date"] = [
                "fecha", "date", "fecha llamada", "fecha de llamada", "datetime", "fecha hora",
                "start date", "call date", "date of call", "fecha de inicio", "fecha inicio",
                "fecha del evento", "event date", "call start date"
            ],
            ["time"] = ["hora", "time", "hora llamada", "start time", "call time", "hora inicio", "hora de inicio", "event time"],
            ["duration"] = ["duracion", "duration", "segundos", "duracion segundos", "duration seconds", "dur", "call duration", "duracion llamada"],
            ["type"] = ["tipo", "type", "servicio", "service", "record type", "event type", "call type"],
            ["message"] = ["mensaje", "sms", "contenido", "message", "text", "message body", "sms content"],
            ["direction"] = ["direccion", "direction", "sentido", "in out", "call direction", "traffic direction"],
            ["number"] = ["numero", "number", "msisdn", "abonado", "subscriber", "subscriber number", "phone number"],
            ["province"] = ["provincia", "province", "estado", "state", "region"],
            ["municipality"] = ["municipio", "municipality", "localidad", "municipalidad", "town", "city"],
            ["lac"] = ["lac", "location area code", "tracking area code", "tac"],
            ["antenna"] = [
                "antena", "celda", "cell id", "ci", "cell", "cell site", "cell name", "site name",
                "site", "cgi", "ecgi", "e utr an cell id", "e utran cell id", "eutran cell id",
                "cell global identity", "cell identity", "sector", "cell sector", "tower id", "tower"
            ],
            ["location"] = ["ubicacion", "location", "area", "zona", "coverage area"],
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
