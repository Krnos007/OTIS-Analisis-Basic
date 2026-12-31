namespace OTIS.Engine;

public static class LocationStatistics
{
    public static object Summarize(IReadOnlyList<SourceRecord> records, string? subjectNumber)
    {
        var antennas = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var areas = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var numbers = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var daily = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var dates = new List<DateTime>();
        var accepted = 0;
        foreach (var record in records)
        {
            var n = record.Normalized;
            var antenna = n.GetValueOrDefault("antenna");
            var number = n.GetValueOrDefault("number") ?? n.GetValueOrDefault("origin");
            if (string.IsNullOrEmpty(antenna) && string.IsNullOrEmpty(n.GetValueOrDefault("latitude")) && string.IsNullOrEmpty(n.GetValueOrDefault("longitude"))) continue;
            if (!string.IsNullOrEmpty(subjectNumber) && !string.Equals(number, subjectNumber, StringComparison.Ordinal)) continue;
            accepted++;
            if (!string.IsNullOrEmpty(antenna)) Increment(antennas, antenna);
            var area = string.Join(" / ", new[] { "province", "municipality", "location" }
                .Select(k => n.GetValueOrDefault(k)?.Trim()).Where(x => !string.IsNullOrEmpty(x)));
            if (area.Length > 0) Increment(areas, area);
            if (!string.IsNullOrEmpty(number)) Increment(numbers, number);
            var date = TemporalParsing.ParseDate(record);
            if (date.HasValue)
            {
                dates.Add(date.Value);
                Increment(daily, date.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
            }
        }
        return new
        {
            location_records = accepted,
            frequency_by_antenna = antennas.Select(x => new { antenna = x.Key, records = x.Value }),
            frequency_by_area = areas.Select(x => new { area = x.Key, records = x.Value }),
            frequency_by_number = numbers.Select(x => new { number = x.Key, records = x.Value }),
            activity_by_day = daily.Select(x => new { date = x.Key, records = x.Value }),
            first_observation = dates.Count == 0 ? null : dates.Min().ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
            last_observation = dates.Count == 0 ? null : dates.Max().ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
            interpretation_warning = "Una observación de antena no demuestra presencia física exacta, domicilio ni lugar de trabajo."
        };
    }

    public static object Compare(IReadOnlyList<SourceRecord> records, string? numberA, string? numberB, int windowMinutes)
    {
        if (windowMinutes is < 0 or > 1440) throw new ArgumentOutOfRangeException(nameof(windowMinutes), "window_minutes debe estar entre 0 y 1440.");
        if (string.IsNullOrWhiteSpace(numberA) || string.IsNullOrWhiteSpace(numberB)) throw new ArgumentException("Los dos números deben estar informados.");
        if (numberA == numberB) return new { number_a = numberA, number_b = numberB, window_minutes = windowMinutes, coincidence_count = 0, matches = Array.Empty<object>(), warning = "La comparación requiere dos números distintos; no se comparó un número consigo mismo." };

        var left = new List<(string Antenna, DateTime Date, SourceRecord Record)>();
        var right = new List<(string Antenna, DateTime Date, SourceRecord Record)>();
        foreach (var record in records)
        {
            var n = record.Normalized;
            var number = n.GetValueOrDefault("number") ?? n.GetValueOrDefault("origin");
            var antenna = n.GetValueOrDefault("antenna");
            var date = TemporalParsing.ParseDate(record);
            if (string.IsNullOrEmpty(number) || string.IsNullOrEmpty(antenna) || !date.HasValue) continue;
            if (number == numberA) left.Add((antenna, date.Value, record));
            else if (number == numberB) right.Add((antenna, date.Value, record));
        }

        var matches = new List<object>();
        foreach (var a in left)
        foreach (var b in right)
        {
            if (!string.Equals(a.Antenna, b.Antenna, StringComparison.Ordinal)) continue;
            // Never compare local/unspecified timestamps with UTC/local-offset timestamps.
            if ((a.Date.Kind == DateTimeKind.Unspecified) != (b.Date.Kind == DateTimeKind.Unspecified)) continue;
            var delta = (a.Date - b.Date).Duration();
            if (delta > TimeSpan.FromMinutes(windowMinutes)) continue;
            matches.Add(new
            {
                antenna = a.Antenna,
                number_a = new { date = a.Date.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture), source_file = a.Record.SourceFile, source_sheet = a.Record.SourceSheet, source_row = a.Record.SourceRow },
                number_b = new { date = b.Date.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture), source_file = b.Record.SourceFile, source_sheet = b.Record.SourceSheet, source_row = b.Record.SourceRow },
                difference_seconds = delta.TotalSeconds
            });
        }
        return new { number_a = numberA, number_b = numberB, window_minutes = windowMinutes, coincidence_count = matches.Count, matches, warning = "La coincidencia de antena y tiempo no demuestra encuentro físico ni presencia simultánea exacta." };
    }

    private static void Increment(SortedDictionary<string, int> counter, string key) => counter[key] = counter.GetValueOrDefault(key) + 1;
}
