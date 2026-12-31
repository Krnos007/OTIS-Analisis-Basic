"""SMS metadata statistics; message content is never interpreted."""
from collections import Counter
from .validation import parse_datetime
from .cdr_statistics import TIME_BANDS

def _direction(value):
    text = str(value or '').strip().casefold()
    if text in {'in', 'incoming', 'entrante', 'recibido', 'recibida', 'rx'}: return 'incoming'
    if text in {'out', 'outgoing', 'saliente', 'enviado', 'enviada', 'tx'}: return 'outgoing'
    return 'unknown'

def summarize_sms(records, subject_number=None):
    daily, bands, contacts = Counter(), Counter(), Counter()
    incoming = outgoing = unknown = 0; dates = []; accepted = 0
    for record in records:
        n = record.normalized
        # Require an SMS marker or message content; avoid treating arbitrary CDR rows as SMS.
        kind = str(n.get('type') or '').casefold()
        has_message = n.get('message') not in (None, '')
        if not has_message and not any(x in kind for x in ('sms', 'text message', 'mensaje')):
            continue
        accepted += 1
        direction = _direction(n.get('direction') or n.get('type'))
        origin, destination = n.get('origin'), n.get('destination')
        if subject_number is not None:
            # Evaluate both endpoints independently: a self-addressed SMS
            # represents both endpoint roles, just as a self-call does.
            is_outgoing = origin not in (None, '') and str(origin) == str(subject_number)
            is_incoming = destination not in (None, '') and str(destination) == str(subject_number)
            if is_outgoing or is_incoming:
                if is_outgoing: outgoing += 1
                if is_incoming: incoming += 1
                peer = None if is_outgoing and is_incoming else (destination if is_outgoing else origin)
                direction = None
            else:
                peer = None
        else:
            peer = destination if direction == 'outgoing' else origin if direction == 'incoming' else None
        if subject_number is None:
            if direction == 'incoming': incoming += 1
            elif direction == 'outgoing': outgoing += 1
            else: unknown += 1
        elif not (origin not in (None, '') and str(origin) == str(subject_number)) and not (destination not in (None, '') and str(destination) == str(subject_number)):
            unknown += 1
        if peer not in (None, ''): contacts[str(peer)] += 1
        dt = parse_datetime(record)
        if dt:
            dates.append(dt); daily[dt.date().isoformat()] += 1
            band = next(name for name, start, end in TIME_BANDS if start <= dt.hour <= end)
            bands[band] += 1
    return {
        'total_sms': accepted, 'incoming_sms': incoming, 'outgoing_sms': outgoing,
        'unknown_direction_sms': unknown, 'unique_contacts': len(contacts),
        'frequency_by_contact': [{'contact': k, 'sms': contacts[k]} for k in sorted(contacts)],
        'first_date': min(dates).isoformat(sep=' ') if dates else None,
        'last_date': max(dates).isoformat(sep=' ') if dates else None,
        'activity_by_day': [{'date': k, 'sms': daily[k]} for k in sorted(daily)],
        'activity_by_time_band': {name: bands.get(name, 0) for name, _, _ in TIME_BANDS},
        'content_analysis': 'No realizado; solo metadatos y estadísticas.',
    }
