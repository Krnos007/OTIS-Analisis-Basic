"""Safe conversion of engine values to standards-compliant JSON values."""
from datetime import date, datetime, time, timedelta
from decimal import Decimal
import math


def json_safe(value):
    """Recursively convert supported Python values to strict JSON values.

    Non-finite floats become ``None`` (JSON null); Decimal values are emitted
    as strings to avoid silently losing decimal precision. Timedeltas are
    represented as total seconds, preserving fractional seconds.
    Unsupported objects fail explicitly instead of leaking into json.dumps.
    """
    if value is None or isinstance(value, (str, bool, int)):
        return value
    if isinstance(value, float):
        return value if math.isfinite(value) else None
    if isinstance(value, Decimal):
        # Decimal supports NaN and infinities too. Keep JSON semantics aligned
        # with float handling instead of leaking non-finite tokens as strings.
        return str(value) if value.is_finite() else None
    if isinstance(value, datetime):
        return value.isoformat()
    if isinstance(value, date):
        return value.isoformat()
    if isinstance(value, time):
        return value.isoformat()
    if isinstance(value, timedelta):
        return value.total_seconds()
    if isinstance(value, dict):
        converted = {}
        for key, item in value.items():
            json_key = str(key)
            if json_key in converted:
                raise ValueError(
                    f"Claves de objeto JSON colisionan tras conversión: {json_key!r}"
                )
            converted[json_key] = json_safe(item)
        return converted
    if isinstance(value, (list, tuple)):
        return [json_safe(v) for v in value]
    raise TypeError(f"Tipo no serializable para JSON: {type(value).__name__}")
