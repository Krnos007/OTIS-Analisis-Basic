namespace OTIS.Engine;

public static class ContactAnalysis
{
    private sealed class ContactStat
    {
        public int IncomingCount { get; set; }
        public int OutgoingCount { get; set; }
        public int TotalCount { get; set; }
        public List<object> Sources { get; } = [];
        public DateTime? FirstSeen { get; set; }
        public DateTime? LastSeen { get; set; }
    }

    public static object CommonContacts(IReadOnlyList<SourceRecord> records, IReadOnlyList<string> requested)
    {
        var subjects = requested.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim())
            .Distinct(StringComparer.Ordinal).ToList();
        if (subjects.Count < 2) throw new ArgumentException("Seleccione al menos dos números válidos.");
        if (subjects.Count > 20) throw new ArgumentException("El análisis admite como máximo 20 números por ejecución.");
        var selected = subjects.ToHashSet(StringComparer.Ordinal);
        var perSubject = subjects.ToDictionary(x => x, _ => new Dictionary<string, ContactStat>(StringComparer.Ordinal), StringComparer.Ordinal);
        var direct = new Dictionary<string, (int AtoB, int BtoA, List<object> Sources)>(StringComparer.Ordinal);
        foreach (var record in records)
        {
            var origin = Clean(record.Normalized.GetValueOrDefault("origin"));
            var destination = Clean(record.Normalized.GetValueOrDefault("destination"));
            if (origin is null || destination is null) continue;
            var source = new { source_file = record.SourceFile, source_sheet = record.SourceSheet, source_row = record.SourceRow };
            var date = TemporalParsing.ParseDate(record);
            if (selected.Contains(origin) && !selected.Contains(destination)) Add(perSubject[origin], destination, false, date, source);
            if (selected.Contains(destination) && !selected.Contains(origin)) Add(perSubject[destination], origin, true, date, source);
            if (selected.Contains(origin) && selected.Contains(destination) && origin != destination)
            {
                var a = string.CompareOrdinal(origin, destination) <= 0 ? origin : destination;
                var b = a == origin ? destination : origin;
                var key = a + "\u001f" + b;
                var item = direct.GetValueOrDefault(key, (AtoB: 0, BtoA: 0, Sources: new List<object>()));
                if (origin == a) item.AtoB++; else item.BtoA++;
                item.Sources.Add(source); direct[key] = item;
            }
        }
        var contactSets = perSubject.ToDictionary(x => x.Key, x => x.Value.Keys.ToHashSet(StringComparer.Ordinal), StringComparer.Ordinal);
        var union = contactSets.Values.SelectMany(x => x).ToHashSet(StringComparer.Ordinal);
        var shared = contactSets.Values.Aggregate((a, b) => { a.IntersectWith(b); return a; });
        var membership = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var set in contactSets.Values) foreach (var contact in set) membership[contact] = membership.GetValueOrDefault(contact) + 1;
        object Detail(string subject, string contact)
        {
            var s = perSubject[subject][contact];
            return new { contact_number = contact, incoming_count = s.IncomingCount, outgoing_count = s.OutgoingCount,
                total_count = s.TotalCount, first_seen = s.FirstSeen?.ToString("O"), last_seen = s.LastSeen?.ToString("O"), sources = s.Sources };
        }
        var directRows = direct.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x =>
        {
            var split = x.Key.Split('\u001f');
            return new { number_a = split[0], number_b = split[1], a_to_b = x.Value.AtoB, b_to_a = x.Value.BtoA,
                total = x.Value.AtoB + x.Value.BtoA, reciprocal = x.Value.AtoB > 0 && x.Value.BtoA > 0, sources = x.Value.Sources };
        }).ToList();
        return new { subject_numbers = subjects, subject_count = subjects.Count,
            shared_contacts = shared.Order(StringComparer.Ordinal).Select(c => new { contact_number = c, subjects = subjects.Where(s => contactSets[s].Contains(c)).ToList(), by_subject = subjects.ToDictionary(s => s, s => Detail(s, c)) }),
            exclusive_contacts = subjects.ToDictionary(s => s, s => perSubject[s].Keys.Where(c => membership[c] == 1).Order(StringComparer.Ordinal).Select(c => Detail(s, c)).ToList()),
            contacts_by_subject = subjects.ToDictionary(s => s, s => perSubject[s].Keys.Order(StringComparer.Ordinal).Select(c => Detail(s, c)).ToList()),
            direct_subject_communications = directRows,
            counts = new { shared_contacts = shared.Count, unique_contacts_union = union.Count, direct_subject_pairs_with_records = direct.Count },
            interpretation_note = "Los contactos en común reflejan coincidencias en los registros; no demuestran identidad ni coordinación. Las comunicaciones directas entre sujetos se informan por separado." };
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static void Add(Dictionary<string, ContactStat> map, string contact, bool incoming, DateTime? date, object source)
    {
        if (!map.TryGetValue(contact, out var item)) map[contact] = item = new ContactStat();
        if (incoming) item.IncomingCount++; else item.OutgoingCount++;
        item.TotalCount++; item.Sources.Add(source);
        if (date.HasValue) { item.FirstSeen = !item.FirstSeen.HasValue || date < item.FirstSeen ? date : item.FirstSeen; item.LastSeen = !item.LastSeen.HasValue || date > item.LastSeen ? date : item.LastSeen; }
    }
}
