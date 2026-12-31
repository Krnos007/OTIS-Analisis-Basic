"""Conservative cross-file comparison, global search and provenance-safe merge."""
from collections import Counter, defaultdict
from .normalize import clean_header
from .validation import parse_datetime


def _canon(record):
    # Compare complete row content, independent of column order and header accents.
    pairs = []
    for key, value in (record.values or {}).items():
        header = clean_header(key)
        if value is None:
            normalized = None
        elif hasattr(value, 'isoformat'):
            normalized = value.isoformat()
        else:
            normalized = str(value).strip()
        pairs.append((header, normalized))
    return tuple(sorted(pairs))


def _source(record):
    return {'source_file': record.source_file, 'source_sheet': record.source_sheet,
            'source_row': record.source_row}


def compare_record_sets(records_a, records_b):
    """Exact full-row comparison; similar phone/date rows are never auto-matched."""
    a_map, b_map = defaultdict(list), defaultdict(list)
    for r in records_a: a_map[_canon(r)].append(r)
    for r in records_b: b_map[_canon(r)].append(r)
    common_keys = a_map.keys() & b_map.keys()
    common = []
    for key in sorted(common_keys, key=repr):
        common.append({'row_content': dict(key),
                       # Preserve duplicate/normalized-colliding headers without loss.
                       'row_content_pairs': [[header, value] for header, value in key],
                       'count_a': len(a_map[key]),
                       'count_b': len(b_map[key]),
                       'sources_a': [_source(x) for x in a_map[key]],
                       'sources_b': [_source(x) for x in b_map[key]]})
    only_a = [r for k, rs in a_map.items() for r in rs[(min(len(rs), len(b_map[k])) if k in b_map else 0):]]
    only_b = [r for k, rs in b_map.items() for r in rs[(min(len(rs), len(a_map[k])) if k in a_map else 0):]]
    return {'count_a': len(records_a), 'count_b': len(records_b),
            'exact_match_groups': common, 'exact_match_rows_a': sum(min(len(a_map[k]), len(b_map[k])) for k in common_keys),
            'only_in_a': [r.to_dict() for r in only_a],
            'only_in_b': [r.to_dict() for r in only_b],
            'similarity_policy': 'No se equiparan registros por número y fecha aproximada; solo coincidencia exacta del contenido completo de la fila.',
            'note': 'Las diferencias pueden deberse a formatos, columnas o exportaciones distintas. Revise la procedencia antes de concluir.'}


def search_records(records, query, fields=None, limit=1000):
    q = str(query or '').strip().casefold()
    if not q: raise ValueError('La búsqueda requiere un texto no vacío.')
    if isinstance(limit, bool) or not isinstance(limit, int) or not 1 <= limit <= 10000:
        raise ValueError('limit debe estar entre 1 y 10000.')
    matches=[]
    total_matches = 0
    selected = set(fields or [])
    for r in records:
        haystack = []
        for key, value in (r.values or {}).items():
            if not selected or key in selected:
                if value is not None: haystack.append((key, str(value)))
        for key, value in (r.normalized or {}).items():
            if not selected or key in selected:
                if value is not None: haystack.append((key, str(value)))
        found = [(k,v) for k,v in haystack if q in v.casefold()]
        if found:
            total_matches += 1
            if len(matches) < limit:
                matches.append({'source': _source(r), 'matches': [{'field':k,'value':v} for k,v in found], 'record':r.to_dict()})
    return {'query': str(query), 'match_count_returned':len(matches), 'total_match_count':total_matches,
            'limit':limit, 'truncated':total_matches > limit, 'matches':matches}


def merge_record_sets(record_sets):
    """Concatenate records without modifying sources or silently dropping duplicates."""
    if not isinstance(record_sets, list) or not record_sets:
        raise ValueError('Indique al menos un conjunto de registros.')
    merged=[]
    for records in record_sets: merged.extend(records)
    counts=Counter(_canon(r) for r in merged)
    repeated=sum(n-1 for n in counts.values() if n>1)
    return {'record_count':len(merged), 'source_count':len(record_sets),
            'exact_repetition_excess':repeated,
            'records':[r.to_dict() for r in merged],
            'policy':'Fusión aditiva: no elimina ni modifica registros; conserva la procedencia original.'}
