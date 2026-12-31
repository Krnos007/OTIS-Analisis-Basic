from datetime import datetime, date, time, timedelta
from .phone_normalizer import normalize_phone


def parse_datetime(record):
    """Parse date/time fields without silently discarding a separate time cell.

    Excel commonly exposes a date-only cell as ``datetime`` at midnight and
    stores the clock time in a neighbouring column. A real non-midnight time
    already present in the date cell takes precedence over the separate field.
    """
    n = record.normalized
    value = n.get('date')
    tm = n.get('time')

    parsed_time = None
    if isinstance(tm, time):
        parsed_time = tm
    elif tm not in (None, ''):
        time_text = str(tm).strip()
        try:
            parsed_time = time.fromisoformat(time_text)
        except (ValueError, TypeError):
            for fmt in ('%H:%M:%S', '%H:%M'):
                try:
                    parsed_time = datetime.strptime(time_text, fmt).time()
                    break
                except ValueError:
                    pass
            if parsed_time is None:
                return None

    if isinstance(value, datetime):
        if value.time() == time.min and parsed_time is not None:
            return datetime.combine(value.date(), parsed_time)
        return value
    if isinstance(value, date):
        return datetime.combine(value, parsed_time or time.min)
    if value is None or str(value).strip() == '':
        return None

    text = str(value).strip()
    if parsed_time is not None and ' ' not in text and 'T' not in text:
        text += ' ' + parsed_time.isoformat()
    # Numeric slash dates can be valid under both day/month and month/day
    # conventions. Do not silently choose one when both interpretations differ.
    import re
    ambiguous = re.fullmatch(r'(\d{1,2})/(\d{1,2})/(\d{4})(.*)', text)
    if ambiguous:
        first, second = int(ambiguous.group(1)), int(ambiguous.group(2))
        if 1 <= first <= 12 and 1 <= second <= 12 and first != second:
            suffix = ambiguous.group(4)
            parsed = []
            for fmt in ('%d/%m/%Y', '%m/%d/%Y'):
                try:
                    base = datetime.strptime(f'{ambiguous.group(1)}/{ambiguous.group(2)}/{ambiguous.group(3)}', fmt)
                    if suffix:
                        tail = suffix.strip()
                        if tail:
                            base = datetime.combine(base.date(), time.fromisoformat(tail))
                    parsed.append(base)
                except ValueError:
                    pass
            if len(parsed) == 2 and parsed[0] != parsed[1]:
                return None
    for fmt in ('%Y-%m-%d %H:%M:%S','%Y-%m-%d %H:%M','%d/%m/%Y %H:%M:%S','%d/%m/%Y %H:%M','%d/%m/%Y','%Y-%m-%d','%m/%d/%Y','%m/%d/%Y %H:%M:%S','%m/%d/%Y %H:%M'):
        try: return datetime.strptime(text, fmt)
        except ValueError: pass
    try: return datetime.fromisoformat(text)
    except (ValueError, TypeError): return None


def parse_duration(value):
    """Return whole, non-negative duration seconds; support Excel timedeltas."""
    if value is None or isinstance(value, bool) or (isinstance(value, str) and value.strip() == ''): return None
    if isinstance(value, timedelta):
        seconds = value.total_seconds()
        return int(seconds) if seconds >= 0 and seconds.is_integer() else None
    try:
        number = float(value)
        if number < 0 or not number.is_integer(): return None
        return int(number)
    except (TypeError, ValueError, OverflowError): return None


def validate_record(record):
    n = record.normalized
    issues = []
    if not n.get('origin'): issues.append({'field': 'origin', 'code': 'missing_origin'})
    if not n.get('destination'): issues.append({'field': 'destination', 'code': 'missing_destination'})
    if n.get('date') not in (None, '') and parse_datetime(record) is None:
        issues.append({'field': 'date', 'code': 'unparseable_date'})
    if n.get('duration') not in (None, '') and parse_duration(n.get('duration')) is None:
        issues.append({'field': 'duration', 'code': 'invalid_duration'})
    return {'valid': not issues, 'issues': issues, 'source_file': record.source_file,
            'source_sheet': record.source_sheet, 'source_row': record.source_row}


def validate_phone_value(value, **options):
    return normalize_phone(value, **options).to_dict()
