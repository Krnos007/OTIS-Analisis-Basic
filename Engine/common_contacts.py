"""Common-contact and direct-subject relationship analysis.

This module reports observed record relationships only. It does not infer identity,
coordination, ownership, or the meaning of a contact relationship.
"""
from collections import defaultdict
from .validation import parse_datetime


def _range(item, dt):
    if dt is None:
        return
    kind = 'aware' if dt.utcoffset() is not None else 'naive'
    ranges = item.setdefault('date_ranges', {})
    key = dt.timestamp() if kind == 'aware' else dt
    bucket = ranges.setdefault(kind, [dt, dt])
    def order(x):
        return x.timestamp() if kind == 'aware' else x
    bucket[0] = min(bucket[0], dt, key=order)
    bucket[1] = max(bucket[1], dt, key=order)

def _export_dates(item):
    ranges = item.pop('date_ranges', {})
    mixed = len(ranges) > 1
    item['date_ranges'] = {k: {'first_seen': v[0].isoformat(sep=' '), 'last_seen': v[1].isoformat(sep=' ')} for k,v in ranges.items()}
    for field, idx in [('first_seen',0), ('last_seen',1)]:
        item[field] = next(iter(ranges.values()))[idx].isoformat(sep=' ') if len(ranges) == 1 else None
    item['mixed_timezones'] = mixed
    return item

def _number(value):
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


def compare_common_contacts(records, subject_numbers):
    subjects = list(dict.fromkeys(filter(None, (_number(x) for x in (subject_numbers or [])))))
    if len(subjects) < 2:
        raise ValueError('Seleccione al menos dos números válidos.')
    if len(subjects) > 20:
        raise ValueError('El análisis admite como máximo 20 números por ejecución.')

    selected = set(subjects)
    per_subject = {s: defaultdict(lambda: {
        'incoming_count': 0, 'outgoing_count': 0, 'total_count': 0,
        'first_seen': None, 'last_seen': None, 'sources': []
    }) for s in subjects}
    direct = {}

    for record in records:
        origin = _number(record.normalized.get('origin'))
        destination = _number(record.normalized.get('destination'))
        if not origin or not destination:
            continue
        dt = parse_datetime(record)
        src = _source(record)

        # Contacts outside the selected subject set; a shared contact is not
        # confused with a direct communication between two selected subjects.
        if origin in selected and destination not in selected:
            item = per_subject[origin][destination]
            item['outgoing_count'] += 1
            item['total_count'] += 1
            item['sources'].append(src)
            _range(item, dt)
        if destination in selected and origin not in selected:
            item = per_subject[destination][origin]
            item['incoming_count'] += 1
            item['total_count'] += 1
            item['sources'].append(src)
            _range(item, dt)

        if origin in selected and destination in selected and origin != destination:
            key = tuple(sorted((origin, destination)))
            pair = direct.setdefault(key, {
                'number_a': key[0], 'number_b': key[1],
                'a_to_b': 0, 'b_to_a': 0, 'total': 0, 'sources': [],
                'first_seen': None, 'last_seen': None,
            })
            if origin == key[0]:
                pair['a_to_b'] += 1
            else:
                pair['b_to_a'] += 1
            pair['total'] += 1
            pair['sources'].append(src)
            _range(pair, dt)

    contact_sets = {s: set(per_subject[s]) for s in subjects}
    union = set().union(*contact_sets.values())
    shared = set.intersection(*contact_sets.values()) if contact_sets else set()
    membership_count = defaultdict(int)
    for contacts in contact_sets.values():
        for contact in contacts:
            membership_count[contact] += 1

    def detail(subject, contact):
        item = dict(per_subject[subject][contact])
        item['contact_number'] = contact
        return _export_dates(item)

    return {
        'subject_numbers': subjects,
        'subject_count': len(subjects),
        'shared_contacts': [
            {'contact_number': c, 'subjects': [s for s in subjects if c in contact_sets[s]],
             'by_subject': {s: detail(s, c) for s in subjects}}
            for c in sorted(shared)
        ],
        'exclusive_contacts': {
            s: [detail(s, c) for c in sorted({c for c in contact_sets[s] if membership_count[c] == 1})]
            for s in subjects
        },
        'contacts_by_subject': {
            s: [detail(s, c) for c in sorted(contact_sets[s])]
            for s in subjects
        },
        'direct_subject_communications': [
            {**_export_dates(dict(item)), 'reciprocal': bool(item['a_to_b'] and item['b_to_a'])}
            for _, item in sorted(direct.items())
        ],
        'counts': {
            'shared_contacts': len(shared),
            'unique_contacts_union': len(union),
            'direct_subject_pairs_with_records': len(direct),
        },
        'interpretation_note': (
            'Un contacto en común indica coincidencia en los registros analizados; '
            'no demuestra identidad, coordinación ni comunicación entre terceros. '
            'Las comunicaciones directas entre sujetos seleccionados se informan por separado.'
        ),
    }
