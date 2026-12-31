"""Conservative telephone normalization for OTIS Basic 0.2.

No national country is inferred unless the caller explicitly enables it.
"""
from __future__ import annotations
import re
from dataclasses import asdict, dataclass
from typing import Optional

# E.164 country calling codes. Longest-prefix matching is used; this identifies
# a calling code only, not subscriber validity or geographic location.
_COUNTRY_CODES = {
    '1': 'US/CA', '7': 'RU/KZ', '20': 'EG', '27': 'ZA', '30': 'GR', '31': 'NL',
    '32': 'BE', '33': 'FR', '34': 'ES', '36': 'HU', '39': 'IT', '40': 'RO',
    '41': 'CH', '43': 'AT', '44': 'GB', '45': 'DK', '46': 'SE', '47': 'NO',
    '48': 'PL', '49': 'DE', '51': 'PE', '52': 'MX', '53': 'CU', '54': 'AR',
    '55': 'BR', '56': 'CL', '57': 'CO', '58': 'VE', '60': 'MY', '61': 'AU',
    '62': 'ID', '63': 'PH', '64': 'NZ', '65': 'SG', '66': 'TH', '81': 'JP',
    '82': 'KR', '84': 'VN', '86': 'CN', '90': 'TR', '91': 'IN', '92': 'PK',
    '93': 'AF', '94': 'LK', '95': 'MM', '98': 'IR', '211': 'SS', '212': 'MA',
    '213': 'DZ', '216': 'TN', '218': 'LY', '220': 'GM', '221': 'SN', '234': 'NG',
    '254': 'KE', '255': 'TZ', '256': 'UG', '351': 'PT', '352': 'LU', '353': 'IE',
    '354': 'IS', '358': 'FI', '359': 'BG', '370': 'LT', '371': 'LV', '372': 'EE',
    '380': 'UA', '420': 'CZ', '421': 'SK', '852': 'HK', '853': 'MO', '855': 'KH',
    '856': 'LA', '880': 'BD', '886': 'TW', '960': 'MV', '961': 'LB', '962': 'JO',
    '963': 'SY', '964': 'IQ', '965': 'KW', '966': 'SA', '971': 'AE', '972': 'IL',
    '973': 'BH', '974': 'QA', '975': 'BT', '976': 'MN', '977': 'NP', '992': 'TJ',
    '993': 'TM', '994': 'AZ', '995': 'GE', '996': 'KG', '998': 'UZ',
}

@dataclass
class PhoneResult:
    original: str
    normalized: Optional[str]
    comparison_key: Optional[str]
    country: Optional[str]
    country_code: Optional[str]
    number_type: str
    method: str
    confidence: str
    validation_status: str
    warnings: list[str]

    def to_dict(self):
        return asdict(self)


def _country_for_e164(digits: str):
    for length in (3, 2, 1):
        code = digits[:length]
        if code in _COUNTRY_CODES:
            return code, _COUNTRY_CODES[code]
    return None, None


def normalize_phone(value, *, national_country: Optional[str] = None,
                    assume_national: bool = False) -> PhoneResult:
    original = '' if value is None else str(value)
    raw = str(int(value)) if isinstance(value, float) and value.is_integer() else original.strip()
    warnings: list[str] = []
    if isinstance(value, (int, float)) and not isinstance(value, bool):
        warnings.append('Origen numérico: los ceros iniciales pueden haberse perdido antes de la importación.')
    if isinstance(value, bool):
        return PhoneResult(original, None, None, None, None, 'unknown', 'rejected', 'none', 'invalid_type', ['Un valor booleano no es un número telefónico.'])
    if not raw:
        return PhoneResult(original, None, None, None, None, 'unknown', 'empty', 'none', 'empty', ['Número vacío.'])

    # Keep only a leading plus and digits; reject alphabetic extensions rather
    # than silently merging them into the subscriber number.
    if re.search(r'[A-Za-z]', raw):
        return PhoneResult(original, None, None, None, None, 'unknown', 'rejected', 'none', 'ambiguous', ['Contiene letras o una extensión no interpretada.'])
    compact = re.sub(r'[\s().\-/]', '', raw)
    if compact.startswith('00'):
        digits = compact[2:]
        method = 'international_prefix_00'
        explicit_international = True
    elif compact.startswith('+'):
        digits = compact[1:]
        method = 'international_plus'
        explicit_international = True
    elif re.fullmatch(r'[0-9]+', compact):
        digits = compact
        method = 'digits_only'
        explicit_international = False
    else:
        return PhoneResult(original, None, None, None, None, 'unknown', 'rejected', 'none', 'invalid_characters', ['Formato no reconocido.'])

    if not re.fullmatch(r'[0-9]{1,15}', digits) or (explicit_international and digits.startswith('0')):
        return PhoneResult(original, None, None, None, None, 'unknown', method, 'none', 'invalid_length', warnings + ['Se requieren de 1 a 15 dígitos ASCII; el número internacional no puede comenzar por cero.'])

    if explicit_international:
        code, country = _country_for_e164(digits)
        if code is None:
            return PhoneResult(original, '+' + digits, '+' + digits, None, None, 'unknown', method, 'low', 'unknown_country_code', warnings + ['No se pudo identificar el código de país.'])
        normalized = '+' + digits
        status = 'syntax_only'
        confidence = 'medium'
        if country == 'CU':
            subscriber = digits[len(code):]
            if len(subscriber) != 8:
                warnings.append('Longitud nacional cubana distinta de 8 dígitos; requiere revisión.')
                status = 'review'
                confidence = 'low'
        return PhoneResult(original, normalized, digits, country, code, 'unknown', method, confidence, status, warnings)

    if assume_national and national_country:
        cc_by_iso = {v: k for k, v in _COUNTRY_CODES.items() if '/' not in v}
        code = cc_by_iso.get(national_country.upper())
        if not code:
            warnings.append('País nacional no reconocido por la tabla de códigos incluida.')
            return PhoneResult(original, digits, digits, None, None, 'unknown', 'national_context_unresolved', 'low', 'review', warnings)
        # Do not strip national prefixes such as 0 or 99: they need a country-
        # specific numbering plan and must never be guessed away.
        if len(digits) + len(code) > 15:
            return PhoneResult(original, digits, digits, national_country.upper(), code, 'unknown', 'national_context', 'low', 'invalid_length', warnings + ['Longitud resultante superior a 15 dígitos.'])
        normalized = '+' + code + digits
        if national_country.upper() == 'CU' and len(digits) != 8:
            warnings.append('Longitud nacional cubana distinta de 8 dígitos; requiere revisión.')
            return PhoneResult(original, normalized, normalized[1:], 'CU', code, 'unknown', 'national_context', 'low', 'review', warnings)
        return PhoneResult(original, normalized, normalized[1:], national_country.upper(), code, 'unknown', 'explicit_national_context', 'medium', 'syntax_only', warnings)

    return PhoneResult(original, digits, digits, None, None, 'unknown', 'digits_only_unassigned', 'low', 'unassigned_national', warnings + ['Sin prefijo internacional; no se asignó país automáticamente.'])
