"""Conservative phone equivalence: only identical normalized keys are equal."""
from .phone_normalizer import normalize_phone


def compare_phones(left, right, *, national_country=None, assume_national=False):
    a = normalize_phone(left, national_country=national_country, assume_national=assume_national)
    b = normalize_phone(right, national_country=national_country, assume_national=assume_national)
    if not a.comparison_key or not b.comparison_key:
        return {'equivalent': False, 'status': 'not_comparable', 'left': a.to_dict(), 'right': b.to_dict()}
    if a.validation_status == 'unassigned_national' or b.validation_status == 'unassigned_national':
        return {'equivalent': a.comparison_key == b.comparison_key, 'status': 'same_digits_unassigned' if a.comparison_key == b.comparison_key else 'not_equivalent', 'left': a.to_dict(), 'right': b.to_dict()}
    return {'equivalent': a.comparison_key == b.comparison_key, 'status': 'exact_normalized_match' if a.comparison_key == b.comparison_key else 'not_equivalent', 'left': a.to_dict(), 'right': b.to_dict()}
