"""Extract records whose origin and destination are both in the selected set."""
from datetime import datetime
from .validation import parse_datetime


def separate_communications(records, selected_numbers):
    selected = {str(x).strip() for x in (selected_numbers or []) if x is not None and str(x).strip()}
    if len(selected) < 2:
        raise ValueError('Seleccione al menos dos números válidos.')
    result = []
    for record in records:
        origin = record.normalized.get('origin')
        destination = record.normalized.get('destination')
        origin = str(origin).strip() if origin is not None else ''
        destination = str(destination).strip() if destination is not None else ''
        if origin in selected and destination in selected and origin != destination:
            result.append(record)
    result.sort(key=lambda r: (
        parse_datetime(r) is None,
        parse_datetime(r) or datetime.max,
        r.source_file or '', r.source_sheet or '', r.source_row
    ))
    return result
