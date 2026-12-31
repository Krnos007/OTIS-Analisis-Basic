"""Observed telephone relationship graph and intermediary paths (up to 3 hops).

A path is a structural route through records, not evidence of coordination,
common ownership, or a real-world meeting. Source provenance is retained.
"""
from collections import defaultdict, deque
from .validation import parse_datetime
from .common_contacts import _range, _export_dates


def _num(value):
    if value is None:
        return None
    value = str(value).strip()
    return value or None


def _source(record):
    return {
        'source_file': record.source_file,
        'source_sheet': record.source_sheet,
        'source_row': record.source_row,
    }


def _iso(value):
    return value.isoformat(sep=' ') if value is not None else None


def _chronological_sequence(edge_events):
    """Return a feasible non-decreasing event sequence, or None if impossible."""
    chosen = []
    previous = None
    known = [d for events in edge_events for d in events if d is not None]
    if len({d.utcoffset() is not None for d in known}) > 1:
        return None
    for events in edge_events:
        candidates = [event for event in events if event is not None]
        if not candidates:
            return None
        candidates.sort()
        candidate = next((event for event in candidates if previous is None or event >= previous), None)
        if candidate is None:
            return None
        chosen.append(candidate)
        previous = candidate
    return chosen


def analyze_relationship_graph(records, subject_numbers, max_levels=3, max_routes=5000, max_edge_visits=200000):
    subjects = list(dict.fromkeys(filter(None, (_num(x) for x in (subject_numbers or [])))))
    subject_set = set(subjects)
    if len(subjects) < 2:
        raise ValueError('Seleccione al menos dos números válidos.')
    if len(subjects) > 20:
        raise ValueError('El análisis admite como máximo 20 números por ejecución.')
    if isinstance(max_levels, bool) or not isinstance(max_levels, int) or not 1 <= max_levels <= 3:
        raise ValueError('max_levels debe ser un entero entre 1 y 3.')
    if isinstance(max_routes, bool) or not isinstance(max_routes, int) or not 1 <= max_routes <= 50000:
        raise ValueError('max_routes debe ser un entero entre 1 y 50000.')

    if isinstance(max_edge_visits, bool) or not isinstance(max_edge_visits, int) or not 1 <= max_edge_visits <= 10000000:
        raise ValueError('max_edge_visits debe ser un entero entre 1 y 10000000.')

    edges = {}
    adjacency = defaultdict(set)
    for record in records:
        origin = _num(record.normalized.get('origin'))
        destination = _num(record.normalized.get('destination'))
        if not origin or not destination or origin == destination:
            continue
        key = (origin, destination)
        item = edges.setdefault(key, {'origin': origin, 'destination': destination,
            'record_count': 0, 'events': [], 'sources': []})
        item['record_count'] += 1
        item['events'].append(parse_datetime(record))
        item['sources'].append(_source(record))
        adjacency[origin].add(destination)

    edge_rows = []
    for (origin, destination), item in sorted(edges.items()):
        reverse = edges.get((destination, origin))
        date_info = {}
        for event in item['events']:
            _range(date_info, event)
        date_info = _export_dates(date_info)
        edge_rows.append({
            'origin': origin, 'destination': destination,
            'record_count': item['record_count'],
            **date_info,
            'reciprocal': bool(reverse and reverse['record_count']),
            'reverse_record_count': reverse['record_count'] if reverse else 0,
            'sources': item['sources'],
        })

    routes = []
    routes_truncated = False
    search_truncated = False
    edge_visits = 0
    per_subject_edge_visits = {subject: 0 for subject in subjects}
    ordered_adjacency = {}

    def candidate_edges(start):
        """Yield one candidate edge at a time in deterministic BFS order."""
        queue = deque([(start, (start,))])
        while queue:
            current, path = queue.popleft()
            hops = len(path) - 1
            if hops >= max_levels:
                continue
            if current not in ordered_adjacency:
                ordered_adjacency[current] = sorted(adjacency.get(current, ()))
            for nxt in ordered_adjacency[current]:
                new_path = None if nxt in path else path + (nxt,)
                if new_path is not None and len(new_path) - 1 < max_levels:
                    queue.append((nxt, new_path))
                yield path, nxt, new_path

    # Round-robin edge visits prevent an early subject with a large adjacency
    # list from consuming the entire global budget. Sorting only the scheduler
    # order makes allocation independent of caller-provided subject order;
    # the public subject_numbers field retains its original order.
    subject_order = sorted(subjects)
    iterators = {subject: iter(candidate_edges(subject)) for subject in subject_order}
    active = deque(subject_order)
    pending = {}

    while active and edge_visits < max_edge_visits:
        start = active.popleft()
        try:
            candidate = pending.pop(start) if start in pending else next(iterators[start])
        except StopIteration:
            continue

        path, nxt, new_path = candidate
        edge_visits += 1
        per_subject_edge_visits[start] += 1

        if new_path is not None and nxt in subject_set and nxt != start:
            edge_items = [edges[(a, b)] for a, b in zip(new_path, new_path[1:])]
            sequence = _chronological_sequence([x['events'] for x in edge_items])
            dates = [d for x in edge_items for d in x['events'] if d is not None]
            all_dates_known = (
                all(any(d is not None for d in x['events']) for x in edge_items)
                and len({d.utcoffset() is not None for d in dates}) <= 1
            )
            if len(routes) == max_routes:
                routes_truncated = True
                break
            routes.append({
                'from_subject': start,
                'to_subject': nxt,
                'path': list(new_path),
                'levels': len(new_path) - 1,
                'intermediaries': list(new_path[1:-1]),
                'structural_link': True,
                'directed': True,
                'chronological': bool(sequence) if all_dates_known else None,
                'chronological_sequence': [_iso(x) for x in sequence] if sequence else [],
                'reciprocal_edges': [
                    bool(edges[(a, b)].get('record_count') and edges.get((b, a), {}).get('record_count'))
                    for a, b in zip(new_path, new_path[1:])
                ],
                'edge_record_counts': [edges[(a, b)]['record_count'] for a, b in zip(new_path, new_path[1:])],
                'sources': [src for edge in edge_items for src in edge['sources']],
            })

        active.append(start)

    if active and not routes_truncated and edge_visits >= max_edge_visits:
        # Probe (without counting) to distinguish an exact-budget completion
        # from an actual unfinished search. Keep the first candidate buffered.
        for start in list(active):
            try:
                pending[start] = next(iterators[start])
                search_truncated = True
                break
            except StopIteration:
                active.remove(start)

    routes.sort(key=lambda r: (r['levels'], r['from_subject'], r['to_subject'], tuple(r['path'])))
    direct_pairs = sum(1 for route in routes if route['levels'] == 1)
    return {
        'subject_numbers': subjects,
        'max_levels': max_levels,
        'max_routes': max_routes,
        'max_edge_visits': max_edge_visits,
        'directed_edges': edge_rows,
        'routes_between_subjects': routes,
        'counts': {
            'directed_edges': len(edge_rows),
            'routes_found': len(routes),
            'edge_visits': edge_visits,
            'edge_visits_by_subject': per_subject_edge_visits,
            'direct_routes': direct_pairs,
            'indirect_routes': sum(1 for route in routes if route['levels'] > 1),
        },
        'truncated': routes_truncated or search_truncated,
        'routes_truncated': routes_truncated,
        'search_truncated': search_truncated,
        'search_complete': not (routes_truncated or search_truncated),
        'interpretation_note': (
            'Las rutas representan conexiones estructurales observadas en los registros. '
            'La dirección refleja el origen y destino registrados; la cronología solo se '
            'marca cuando existen fechas interpretables y una secuencia no decreciente. '
            'La búsqueda puede detenerse por límite de rutas o de aristas examinadas; '
            'la ausencia de rutas solo es concluyente para la búsqueda estructural si terminó. '
            'Una ruta o intermediario no demuestra coordinación, identidad, control común '
            'ni encuentro físico. Revise siempre las filas de procedencia.'
        ),
    }
