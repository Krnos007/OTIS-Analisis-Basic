"""Auditable CDR statistics. Durations are counted once per event."""
from collections import defaultdict, Counter
from .validation import parse_datetime, parse_duration

TIME_BANDS = (
    ('madrugada', 0, 5),
    ('mañana', 6, 11),
    ('tarde', 12, 17),
    ('noche', 18, 23),
)

def summarize_cdr(records, subject_number=None):
    # Accept one-shot iterators as well as lists; the result reports source count.
    records = list(records)
    contacts = defaultdict(lambda: {
        'incoming': 0, 'outgoing': 0, 'total': 0,
        'duration_seconds': 0, 'first_date': None, 'last_date': None,
    })
    bands = Counter(); daily = Counter(); dates = []
    valid = incoming = outgoing = duration_total = 0
    invalid_duration = invalid_date = 0
    for record in records:
        n = record.normalized
        origin, destination = n.get('origin'), n.get('destination')
        if origin in (None, '') or destination in (None, ''):
            continue
        valid += 1
        dt = parse_datetime(record)
        duration = parse_duration(n.get('duration'))
        if dt:
            dates.append(dt); daily[dt.date().isoformat()] += 1
            band = next(name for name, start, end in TIME_BANDS if start <= dt.hour <= end)
            bands[band] += 1
        else:
            invalid_date += 1
        if n.get('duration') not in (None, '') and duration is None:
            invalid_duration += 1
        if duration is not None:
            duration_total += duration
        # Per-number endpoint activity. A self-call has two endpoint roles but
        # remains one event and must not double its contact duration/total.
        endpoints = ((str(origin), 'outgoing'), (str(destination), 'incoming'))
        for number in dict.fromkeys(number for number, _ in endpoints):
            item = contacts[number]
            roles = [direction for endpoint, direction in endpoints if endpoint == number]
            for direction in roles:
                item[direction] += 1
            item['total'] += 1
            if duration is not None: item['duration_seconds'] += duration
            if dt:
                item['first_date'] = min(item['first_date'], dt) if item['first_date'] else dt
                item['last_date'] = max(item['last_date'], dt) if item['last_date'] else dt
        if subject_number is not None:
            if str(origin) == str(subject_number): outgoing += 1
            if str(destination) == str(subject_number): incoming += 1
    rows = []
    for number, stats in sorted(contacts.items()):
        rows.append({'contact': number, **{
            k: (v.isoformat(sep=' ') if hasattr(v, 'isoformat') else v)
            for k, v in stats.items()
        }})
    return {
        'total_records': len(records), 'valid_communications': valid,
        'invalid_or_unparseable_dates': invalid_date,
        'invalid_durations': invalid_duration,
        'unique_numbers': len(contacts),
        'subject_number': str(subject_number) if subject_number is not None else None,
        'incoming_calls_for_subject': incoming if subject_number is not None else None,
        'outgoing_calls_for_subject': outgoing if subject_number is not None else None,
        'incoming_endpoint_events': valid, 'outgoing_endpoint_events': valid,
        'total_duration_seconds': duration_total,
        'first_date': min(dates).isoformat(sep=' ') if dates else None,
        'last_date': max(dates).isoformat(sep=' ') if dates else None,
        'days_with_activity': len(daily),
        'average_events_per_active_day': round(valid / len(daily), 2) if daily else 0,
        'activity_by_day': [{'date': k, 'events': daily[k]} for k in sorted(daily)],
        'activity_by_time_band': {name: bands.get(name, 0) for name, _, _ in TIME_BANDS},
        'contacts': rows,
        'notes': [
            'Las estadísticas por número cuentan cada evento en ambos extremos.',
            'La duración global se suma una sola vez por registro.',
            'Los totales entrantes/salientes respecto al objetivo solo se calculan cuando se proporciona subject_number.'
        ],
    }
