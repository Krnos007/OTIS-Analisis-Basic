namespace OTIS.Engine;

public static class MultiValueInput
{
    public static string[] Parse(string? text, bool paths = false)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];
        var separators = paths ? new[] { '\\r', '\\n' } : new[] { '\\r', '\\n', ';', ',' };
        return text.Split(separators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(item => item.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }
}
