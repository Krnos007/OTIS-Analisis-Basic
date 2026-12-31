"""Antenna/location metadata statistics without asserting physical presence."""
from collections import Counter
from .validation import parse_datetime

def summarize_locations(records, subject_number=None):
    antennas, areas, daily, per_number = Counter(), Counter(), Counter(), Counter()
    dates = []; accepted = 0
    for record in records:
        n = record.normalized
        antenna = n.get('antenna')
        number = n.get('number') or n.get('origin')
        if antenna in (None, '') and n.get('latitude') in (None, '') and n.get('longitude') in (None, ''):
            continue
        if subject_number and str(number) != str(subject_number): continue
        accepted += 1
        if antenna not in (None, ''): antennas[str(antenna)] += 1
        area = ' / '.join(str(n.get(k)).strip() for k in ('province', 'municipality', 'location') if n.get(k) not in (None, ''))
        if area: areas[area] += 1
        if number not in (None, ''): per_number[str(number)] += 1
        dt = parse_datetime(record)
        if dt: dates.append(dt); daily[dt.date().isoformat()] += 1
    return {
        'location_records': accepted,
        'frequency_by_antenna': [{'antenna': k, 'records': antennas[k]} for k in sorted(antennas)],
        'frequency_by_area': [{'area': k, 'records': areas[k]} for k in sorted(areas)],
        'frequency_by_number': [{'number': k, 'records': per_number[k]} for k in sorted(per_number)],
        'activity_by_day': [{'date': k, 'records': daily[k]} for k in sorted(daily)],
        'first_observation': min(dates).isoformat(sep=' ') if dates else None,
        'last_observation': max(dates).isoformat(sep=' ') if dates else None,
        'interpretation_warning': 'Una observación de antena no demuestra presencia física exacta, domicilio ni lugar de trabajo.',
    }

def compare_location_observations(records, number_a, number_b, window_minutes=60):
    """Find same-antenna observations within a time window; not a co-location proof."""
    from datetime import timedelta
    if isinstance(window_minutes, bool) or not isinstance(window_minutes, int) or window_minutes < 0 or window_minutes > 1440:
        raise ValueError('window_minutes debe ser un entero entre 0 y 1440.')
    if number_a in (None, '') or number_b in (None, ''):
        raise ValueError('Los dos números deben estar informados.')
    if str(number_a) == str(number_b):
        return {
            'number_a': str(number_a), 'number_b': str(number_b),
            'window_minutes': window_minutes, 'coincidence_count': 0,
            'matches': [],
            'warning': 'La comparación requiere dos números distintos; no se comparó un número consigo mismo.',
        }
    # Separate naive timestamps from timezone-aware timestamps. Their relative
    # instant cannot be established safely without a timezone for naive values.
    observed = {str(number_a): [], str(number_b): []}
    for record in records:
        n = record.normalized
        number = n.get('number') or n.get('origin')
        antenna = n.get('antenna')
        dt = parse_datetime(record)
        if number is None or antenna in (None, '') or dt is None: continue
        key = str(number)
        if key in observed:
            observed[key].append((str(antenna), dt, record.source_file, record.source_sheet, record.source_row))
    # Group by antenna and sort observations. A sliding window avoids scanning
    # every A/B pair when observations are far apart in time. Output can still
    # be quadratic when the data genuinely contains that many matches.
    from collections import defaultdict
    by_antenna_a, by_antenna_b = defaultdict(list), defaultdict(list)
    for item in observed[str(number_a)]:
        by_antenna_a[(item[0], item[1].tzinfo is not None)].append(item)
    for item in observed[str(number_b)]:
        by_antenna_b[(item[0], item[1].tzinfo is not None)].append(item)
    limit = timedelta(minutes=window_minutes)
    matches = []
    for antenna_key in by_antenna_a.keys() & by_antenna_b.keys():
        antenna = antenna_key[0]
        left = sorted(by_antenna_a[antenna_key], key=lambda x: x[1])
        right = sorted(by_antenna_b[antenna_key], key=lambda x: x[1])
        first = 0
        for a in left:
            while first < len(right) and right[first][1] < a[1] - limit:
                first += 1
            j = first
            while j < len(right) and right[j][1] <= a[1] + limit:
                b = right[j]
                delta = abs(a[1] - b[1])
                matches.append({
                    'antenna': antenna, 'observation_a': a[1].isoformat(sep=' '),
                    'observation_b': b[1].isoformat(sep=' '),
                    'difference_seconds': int(delta.total_seconds()),
                    'source_a': {'file': a[2], 'sheet': a[3], 'row': a[4]},
                    'source_b': {'file': b[2], 'sheet': b[3], 'row': b[4]},
                })
                j += 1
    return {
        'number_a': str(number_a), 'number_b': str(number_b),
        'window_minutes': window_minutes, 'coincidence_count': len(matches),
        'matches': sorted(matches, key=lambda x: (x['observation_a'], x['observation_b'])),
        'warning': 'Coincidencias de observación en una misma antena no demuestran que dos personas estuvieran juntas ni una ubicación física exacta.',
    }
