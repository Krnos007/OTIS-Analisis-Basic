namespace OTIS.Engine;

public static class CommunicationStatistics
{
    public static object SummarizeCdr(IReadOnlyList<SourceRecord> records, string? subjectNumber)
    {
        var contacts = new SortedDictionary<string, ContactStats>(StringComparer.Ordinal);
        var daily = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var bands = NewBands();
        var dates = new List<DateTime>();
        var valid = 0; var incoming = 0; var outgoing = 0; long durationTotal = 0;
        var invalidDate = 0; var invalidDuration = 0;

        foreach (var record in records)
        {
            var n = record.Normalized;
            var origin = n.GetValueOrDefault("origin");
            var destination = n.GetValueOrDefault("destination");
            if (string.IsNullOrWhiteSpace(origin) || string.IsNullOrWhiteSpace(destination)) continue;
            valid++;
            var date = TemporalParsing.ParseDate(record);
            var rawDuration = n.GetValueOrDefault("duration");
            var duration = TemporalParsing.ParseDuration(rawDuration);
            if (date.HasValue)
            {
                dates.Add(date.Value);
                var day = date.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                daily[day] = daily.GetValueOrDefault(day) + 1;
                var band = TemporalParsing.Band(date.Value); bands[band]++;
            }
            else invalidDate++;
            if (!string.IsNullOrWhiteSpace(rawDuration) && !duration.HasValue) invalidDuration++;
            if (duration.HasValue) durationTotal = checked(durationTotal + duration.Value);

            // A self-call contributes both endpoint roles, but one event and one duration per number.
            foreach (var number in new[] { origin, destination }.Distinct(StringComparer.Ordinal))
            {
                if (!contacts.TryGetValue(number!, out var stats)) contacts[number!] = stats = new ContactStats();
                if (origin == number) stats.Outgoing++;
                if (destination == number) stats.Incoming++;
                stats.Total++;
                if (duration.HasValue) stats.DurationSeconds = checked(stats.DurationSeconds + duration.Value);
                if (date.HasValue)
                {
                    stats.FirstDate = !stats.FirstDate.HasValue || date.Value < stats.FirstDate.Value ? date : stats.FirstDate;
                    stats.LastDate = !stats.LastDate.HasValue || date.Value > stats.LastDate.Value ? date : stats.LastDate;
                }
            }
            if (subjectNumber is not null)
            {
                if (origin == subjectNumber) outgoing++;
                if (destination == subjectNumber) incoming++;
            }
        }

        var contactRows = contacts.Select(pair => new
        {
            contact = pair.Key, incoming = pair.Value.Incoming, outgoing = pair.Value.Outgoing,
            total = pair.Value.Total, duration_seconds = pair.Value.DurationSeconds,
            first_date = pair.Value.FirstDate?.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
            last_date = pair.Value.LastDate?.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture)
        }).ToList();
        return new
        {
            total_records = records.Count, valid_communications = valid,
            invalid_or_unparseable_dates = invalidDate, invalid_durations = invalidDuration,
            unique_numbers = contacts.Count, subject_number = subjectNumber,
            incoming_calls_for_subject = subjectNumber is null ? (int?)null : incoming,
            outgoing_calls_for_subject = subjectNumber is null ? (int?)null : outgoing,
            incoming_endpoint_events = valid, outgoing_endpoint_events = valid,
            total_duration_seconds = durationTotal,
            first_date = dates.Count == 0 ? null : dates.Min().ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
            last_date = dates.Count == 0 ? null : dates.Max().ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
            days_with_activity = daily.Count,
            average_events_per_active_day = daily.Count == 0 ? 0m : Math.Round((decimal)valid / daily.Count, 2),
            activity_by_day = daily.Select(x => new { date = x.Key, events = x.Value }).ToList(),
            activity_by_time_band = bands,
            contacts = contactRows,
            notes = new[]
            {
                "Las estadísticas por número cuentan cada evento en ambos extremos.",
                "La duración global se suma una sola vez por registro.",
                "Los totales entrantes/salientes respecto al objetivo solo se calculan cuando se proporciona subject_number."
            }
        };
    }

    public static object SummarizeSms(IReadOnlyList<SourceRecord> records, string? subjectNumber)
    {
        var daily = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var bands = NewBands();
        var contacts = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var dates = new List<DateTime>();
        var incoming = 0; var outgoing = 0; var unknown = 0; var accepted = 0;
        foreach (var record in records)
        {
            var n = record.Normalized;
            var kind = n.GetValueOrDefault("type") ?? "";
            var hasMessage = !string.IsNullOrEmpty(n.GetValueOrDefault("message"));
            if (!hasMessage && !kind.Contains("sms", StringComparison.OrdinalIgnoreCase) &&
                !kind.Contains("text message", StringComparison.OrdinalIgnoreCase) && !kind.Contains("mensaje", StringComparison.OrdinalIgnoreCase)) continue;
            accepted++;
            var direction = Direction(n.GetValueOrDefault("direction") ?? kind);
            var origin = n.GetValueOrDefault("origin"); var destination = n.GetValueOrDefault("destination");
            string? peer = null;
            if (subjectNumber is not null)
            {
                var isOutgoing = !string.IsNullOrEmpty(origin) && origin == subjectNumber;
                var isIncoming = !string.IsNullOrEmpty(destination) && destination == subjectNumber;
                if (isOutgoing || isIncoming)
                {
                    if (isOutgoing) outgoing++;
                    if (isIncoming) incoming++;
                    peer = isOutgoing && isIncoming ? null : isOutgoing ? destination : origin;
                }
                else unknown++;
            }
            else
            {
                if (direction == "incoming") { incoming++; peer = origin; }
                else if (direction == "outgoing") { outgoing++; peer = destination; }
                else unknown++;
            }
            if (!string.IsNullOrEmpty(peer)) contacts[peer] = contacts.GetValueOrDefault(peer) + 1;
            var date = TemporalParsing.ParseDate(record);
            if (date.HasValue)
            {
                dates.Add(date.Value);
                var day = date.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                daily[day] = daily.GetValueOrDefault(day) + 1;
                bands[TemporalParsing.Band(date.Value)]++;
            }
        }
        return new
        {
            total_sms = accepted, incoming_sms = incoming, outgoing_sms = outgoing,
            unknown_direction_sms = unknown, unique_contacts = contacts.Count,
            frequency_by_contact = contacts.Select(x => new { contact = x.Key, sms = x.Value }).ToList(),
            first_date = dates.Count == 0 ? null : dates.Min().ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
            last_date = dates.Count == 0 ? null : dates.Max().ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
            activity_by_day = daily.Select(x => new { date = x.Key, sms = x.Value }).ToList(),
            activity_by_time_band = bands,
            content_analysis = "No realizado; solo metadatos y estadísticas."
        };
    }

    private static string Direction(string? value) => (value ?? "").Trim().ToLowerInvariant() switch
    {
        "in" or "incoming" or "entrante" or "recibido" or "recibida" or "rx" => "incoming",
        "out" or "outgoing" or "saliente" or "enviado" or "enviada" or "tx" => "outgoing",
        _ => "unknown"
    };
    private static SortedDictionary<string, int> NewBands() => new(StringComparer.Ordinal)
    { ["madrugada"] = 0, ["mañana"] = 0, ["tarde"] = 0, ["noche"] = 0 };

    private sealed class ContactStats
    {
        public int Incoming { get; set; }
        public int Outgoing { get; set; }
        public int Total { get; set; }
        public long DurationSeconds { get; set; }
        public DateTime? FirstDate { get; set; }
        public DateTime? LastDate { get; set; }
    }
}
