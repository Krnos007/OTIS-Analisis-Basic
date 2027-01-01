namespace OTIS.Engine;

public static class RelationshipGraph
{
    private sealed class Edge
    {
        public string Origin { get; init; } = "";
        public string Destination { get; init; } = "";
        public int Count { get; set; }
        public DateTime? FirstSeen { get; set; }
        public DateTime? LastSeen { get; set; }
        public List<object> Sources { get; } = [];
    }

    public static object Analyze(IReadOnlyList<SourceRecord> records, IReadOnlyList<string> requested, int maxLevels = 3, int maxRoutes = 5000, int maxEdgeVisits = 200000)
    {
        var subjects = requested.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct(StringComparer.Ordinal).ToList();
        if (subjects.Count < 2 || subjects.Count > 20) throw new ArgumentException("Seleccione entre 2 y 20 números válidos.");
        if (maxLevels is < 1 or > 3) throw new ArgumentOutOfRangeException(nameof(maxLevels));
        if (maxRoutes is < 1 or > 50000) throw new ArgumentOutOfRangeException(nameof(maxRoutes));
        if (maxEdgeVisits is < 1 or > 10000000) throw new ArgumentOutOfRangeException(nameof(maxEdgeVisits));
        var edges = new Dictionary<(string, string), Edge>();
        var adjacency = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        foreach (var r in records)
        {
            var a = r.Normalized.GetValueOrDefault("origin")?.Trim(); var b = r.Normalized.GetValueOrDefault("destination")?.Trim();
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) || a == b) continue;
            if (!edges.TryGetValue((a, b), out var edge)) edges[(a, b)] = edge = new Edge { Origin = a, Destination = b };
            edge.Count++;
            var eventDate = TemporalParsing.ParseDate(r);
            if (eventDate.HasValue)
            {
                if (!edge.FirstSeen.HasValue || eventDate.Value < edge.FirstSeen.Value) edge.FirstSeen = eventDate;
                if (!edge.LastSeen.HasValue || eventDate.Value > edge.LastSeen.Value) edge.LastSeen = eventDate;
            }
            edge.Sources.Add(new { source_file = r.SourceFile, source_sheet = r.SourceSheet, source_row = r.SourceRow });
            if (!adjacency.TryGetValue(a, out var next)) adjacency[a] = next = new SortedSet<string>(StringComparer.Ordinal);
            next.Add(b);
        }
        var edgeRows = edges.Values.OrderBy(x => x.Origin, StringComparer.Ordinal).ThenBy(x => x.Destination, StringComparer.Ordinal).Select(e =>
            new { origin = e.Origin, destination = e.Destination, record_count = e.Count,
                reciprocal = edges.ContainsKey((e.Destination, e.Origin)),
                reverse_record_count = edges.GetValueOrDefault((e.Destination, e.Origin))?.Count ?? 0,
                first_seen = e.FirstSeen?.ToString("O"),
                last_seen = e.LastSeen?.ToString("O"), sources = e.Sources }).ToList();
        var routes = new List<object>(); var routeKeys = new HashSet<string>(StringComparer.Ordinal);
        var visits = 0; var truncated = false; var routesTruncated = false; var directRoutes = 0; var indirectRoutes = 0;
        foreach (var start in subjects.Order(StringComparer.Ordinal))
        {
            var queue = new Queue<List<string>>(); queue.Enqueue([start]);
            while (queue.Count > 0)
            {
                var path = queue.Dequeue(); if (path.Count - 1 >= maxLevels) continue;
                foreach (var next in adjacency.GetValueOrDefault(path[^1], new SortedSet<string>(StringComparer.Ordinal)))
                {
                    if (++visits > maxEdgeVisits) { truncated = true; break; }
                    if (path.Contains(next, StringComparer.Ordinal)) continue;
                    var extended = path.Append(next).ToList();
                    if (subjects.Contains(next, StringComparer.Ordinal))
                    {
                        var key = string.Join("\u001f", extended);
                        if (routeKeys.Add(key))
                        {
                            if (routes.Count >= maxRoutes) { truncated = true; routesTruncated = true; break; }
                            var pathEdges = extended.Zip(extended.Skip(1), (a, b) => edges[(a, b)]).ToList();
                            if (extended.Count == 2) directRoutes++; else indirectRoutes++;
                            routes.Add(new { from_subject = start, to_subject = next, path = extended, levels = extended.Count - 1,
                                intermediaries = extended.Skip(1).SkipLast(1), structural_link = true, directed = true,
                                reciprocal_edges = pathEdges.Select(e => edges.ContainsKey((e.Destination, e.Origin))),
                                edge_record_counts = pathEdges.Select(e => e.Count), sources = pathEdges.SelectMany(e => e.Sources),
                                chronological = (bool?)null, chronological_sequence = Array.Empty<string>() });
                        }
                    }
                    if (extended.Count - 1 < maxLevels) queue.Enqueue(extended);
                }
                if (truncated) break;
            }
            if (truncated) break;
        }
        return new { subject_numbers = subjects, max_levels = maxLevels, max_routes = maxRoutes, max_edge_visits = maxEdgeVisits,
            directed_edges = edgeRows, routes_between_subjects = routes,
            counts = new { directed_edges = edgeRows.Count, routes_found = routes.Count, edge_visits = Math.Min(visits, maxEdgeVisits),
                direct_routes = directRoutes, indirect_routes = indirectRoutes }, truncated, routes_truncated = routesTruncated,
            search_truncated = visits > maxEdgeVisits, search_complete = !truncated,
            interpretation_note = "Las rutas son conexiones estructurales observadas en los registros; no demuestran coordinación, identidad, control común ni encuentro físico. La cronología no se certifica en esta versión del puerto." };
    }
}
