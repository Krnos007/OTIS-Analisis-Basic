using System.Text.Json;

namespace OTIS.Desktop;

internal static class ProvenanceExtractor
{
    internal sealed record SourceReference(string File, string Sheet, string Row);

    internal static List<SourceReference> Extract(IEnumerable<KeyValuePair<string, string?>> cells)
    {
        var result = new List<SourceReference>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Add(string? file, string? sheet, string? sourceRow)
        {
            if (string.IsNullOrWhiteSpace(file) || string.IsNullOrWhiteSpace(sourceRow)) return;
            var normalizedSheet = sheet ?? "";
            // JSON encoding avoids collisions when source values contain separators.
            var key = JsonSerializer.Serialize(new[] { file, normalizedSheet, sourceRow });
            if (seen.Add(key)) result.Add(new SourceReference(file, normalizedSheet, sourceRow));
        }

        var values = cells.ToList();
        string? Find(string name) => values.FirstOrDefault(cell =>
            string.Equals(cell.Key, name, StringComparison.OrdinalIgnoreCase)).Value;

        Add(Find("source_file"), Find("source_sheet"), Find("source_row"));
        foreach (var cell in values)
        {
            if (!cell.Key.EndsWith("sources", StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrWhiteSpace(cell.Value)) continue;

            try
            {
                using var document = JsonDocument.Parse(cell.Value);
                if (document.RootElement.ValueKind != JsonValueKind.Array) continue;
                foreach (var item in document.RootElement.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object) continue;
                    Add(Get(item, "source_file"), Get(item, "source_sheet"), Get(item, "source_row"));
                }
            }
            catch (JsonException)
            {
                // A malformed provenance payload must not prevent exporting the row.
            }
        }
        return result;
    }

    private static string? Get(JsonElement item, string property) =>
        item.TryGetProperty(property, out var value) && value.ValueKind is not JsonValueKind.Null and not JsonValueKind.Undefined
            ? value.ToString()
            : null;
}
