"""Detect explicit international telephone prefixes without guessing."""
from .phone_normalizer import normalize_phone


def detect_international_number(value):
    result = normalize_phone(value)
    return {
        'is_explicit_international': result.method in ('international_plus', 'international_prefix_00'),
        'country': result.country,
        'country_code': result.country_code,
        'status': result.validation_status,
        'confidence': result.confidence,
    }
