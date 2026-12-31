namespace OTIS.Engine;

public static class RecordValidation
{
    public static object Validate(IReadOnlyList<SourceRecord> records)
    {
        var results = new List<object>(records.Count);
        var invalid = 0;
        foreach (var record in records)
        {
            var issues = new List<object>();
            var n = record.Normalized;
            if (string.IsNullOrWhiteSpace(n.GetValueOrDefault("origin"))) issues.Add(new { field = "origin", code = "missing_origin" });
            if (string.IsNullOrWhiteSpace(n.GetValueOrDefault("destination"))) issues.Add(new { field = "destination", code = "missing_destination" });
            if (!string.IsNullOrWhiteSpace(n.GetValueOrDefault("date")) && TemporalParsing.ParseDate(record) is null)
                issues.Add(new { field = "date", code = "unparseable_date" });
            if (!string.IsNullOrWhiteSpace(n.GetValueOrDefault("duration")) && TemporalParsing.ParseDuration(n.GetValueOrDefault("duration")) is null)
                issues.Add(new { field = "duration", code = "invalid_duration" });
            if (issues.Count > 0) invalid++;
            results.Add(new { valid = issues.Count == 0, issues, source_file = record.SourceFile, source_sheet = record.SourceSheet, source_row = record.SourceRow });
        }
        return new { total_records = records.Count, valid_records = records.Count - invalid, invalid_records = invalid, records = results };
    }
}
