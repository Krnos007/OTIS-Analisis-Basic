using System.Text.Json;
using OTIS.Engine;

const int MaxRequestBytes = 8 * 1024 * 1024;
var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
string? line;
while ((line = Console.ReadLine()) is not null)
{
    string? requestId = null;
    string? operation = null;
    try
    {
        if (System.Text.Encoding.UTF8.GetByteCount(line) > MaxRequestBytes) throw new InvalidDataException("La solicitud supera el límite de 8 MB.");
        using var doc = JsonDocument.Parse(line);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object) throw new ArgumentException("La solicitud debe ser un objeto JSON.");
        if (root.TryGetProperty("request_id", out var rid)) requestId = rid.ValueKind switch { JsonValueKind.String => rid.GetString(), JsonValueKind.Number => rid.GetRawText(), _ => null };
        operation = root.TryGetProperty("operation", out var op) ? op.GetString() : null;
        if (string.IsNullOrWhiteSpace(operation)) throw new ArgumentException("Falta una operación válida.");
        var input = root.TryGetProperty("input", out var inp) && inp.ValueKind == JsonValueKind.Object ? inp : throw new ArgumentException("Falta input.");
        var path = input.TryGetProperty("path", out var p) ? p.GetString() : null;
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Falta input.path.");
        var sheet = input.TryGetProperty("sheet_name", out var sh) ? sh.GetString() : null;
        Dictionary<string, JsonElement>? options = root.TryGetProperty("options", out var opts) && opts.ValueKind == JsonValueKind.Object
            ? opts.EnumerateObject().ToDictionary(x => x.Name, x => x.Value.Clone(), StringComparer.Ordinal) : null;
        var result = Operations.Execute(operation, path, sheet, options);
        Console.WriteLine(JsonSerializer.Serialize(new { request_id = requestId, status = "ok", result }, jsonOptions));
    }
    catch (Exception ex)
    {
        var code = ex switch
        {
            FileNotFoundException => "INPUT_NOT_FOUND",
            UnauthorizedAccessException => "ACCESS_DENIED",
            InvalidDataException => "INVALID_INPUT_FILE",
            ArgumentException or JsonException => "INVALID_REQUEST",
            IOException => "IO_ERROR",
            _ => "ENGINE_ERROR"
        };
        Console.WriteLine(JsonSerializer.Serialize(new { request_id = requestId, status = "error", error = new { code, type = ex.GetType().Name, description = ex.Message } }, jsonOptions));
    }
}
