"""Exact-content duplicate detection with type-preserving canonical values.

Provenance is deliberately excluded: identical source data from two files is
still an exact content duplicate, but values of different types remain distinct.
"""
import hashlib
import json
from datetime import date, datetime, time
from decimal import Decimal


def _canonical_value(value):
    if value is None:
        return {'type': 'null', 'value': None}
    if isinstance(value, bool):
        return {'type': 'bool', 'value': value}
    if isinstance(value, datetime):
        return {'type': 'datetime', 'value': value.isoformat()}
    if isinstance(value, date):
        return {'type': 'date', 'value': value.isoformat()}
    if isinstance(value, time):
        return {'type': 'time', 'value': value.isoformat()}
    if isinstance(value, Decimal):
        return {'type': 'decimal', 'value': str(value)}
    if isinstance(value, int):
        return {'type': 'int', 'value': str(value)}
    if isinstance(value, float):
        # float.hex is deterministic and distinguishes values without locale
        # formatting; preserve NaN/Infinity explicitly if supplied by callers.
        return {'type': 'float', 'value': value.hex() if value == value and abs(value) != float('inf') else str(value)}
    if isinstance(value, str):
        return {'type': 'str', 'value': value}
    raise TypeError(f'Tipo no soportado para deduplicación exacta: {type(value).__module__}.{type(value).__qualname__}')


def content_fingerprint(record):
    payload = [
        {'key': _canonical_value(k), 'value': _canonical_value(v)}
        for k, v in record.values.items()
    ]
    payload.sort(key=lambda item: json.dumps(item['key'], ensure_ascii=False, sort_keys=True, separators=(',', ':')))
    canonical = json.dumps(payload, ensure_ascii=False, sort_keys=True, separators=(',', ':'))
    return hashlib.sha256(canonical.encode('utf-8')).hexdigest()


def classify_exact_duplicates(records):
    seen, kept, duplicates = set(), [], []
    for record in records:
        fp = content_fingerprint(record)
        if fp in seen:
            duplicates.append(record)
        else:
            seen.add(fp)
            kept.append(record)
    return kept, duplicates
