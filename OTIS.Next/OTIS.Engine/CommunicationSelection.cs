namespace OTIS.Engine;

public static class CommunicationSelection
{
    public static object Separate(IReadOnlyList<SourceRecord> records, IReadOnlyCollection<string> selectedNumbers)
    {
        var selected = selectedNumbers.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).ToHashSet(StringComparer.Ordinal);
        if (selected.Count < 2) throw new ArgumentException("Seleccione al menos dos números válidos.");
        var result = records.Where(record =>
        {
            var origin = record.Normalized.GetValueOrDefault("origin")?.Trim();
            var destination = record.Normalized.GetValueOrDefault("destination")?.Trim();
            return !string.IsNullOrEmpty(origin) && !string.IsNullOrEmpty(destination) && origin != destination && selected.Contains(origin) && selected.Contains(destination);
        }).OrderBy(x => TemporalParsing.ParseDate(x).HasValue ? 0 : 1)
          .ThenBy(x => TemporalParsing.ParseDate(x) ?? DateTime.MaxValue)
          .ThenBy(x => x.SourceFile, StringComparer.Ordinal)
          .ThenBy(x => x.SourceSheet, StringComparer.Ordinal)
          .ThenBy(x => x.SourceRow)
          .ToList();
        return new { selected_numbers = selected.Order(StringComparer.Ordinal), record_count = result.Count, records = result };
    }
}
