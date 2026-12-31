import unittest
from Engine.phone_normalizer import normalize_phone
from Engine.phone_equivalence import compare_phones
from Engine.international_number_detector import detect_international_number

class PhoneNormalizerTests(unittest.TestCase):
    def test_plus_prefix_cuba(self):
        r = normalize_phone('+53 5123-4567')
        self.assertEqual(r.normalized, '+5351234567')
        self.assertEqual(r.country, 'CU')
        self.assertEqual(r.validation_status, 'syntax_only')

    def test_00_prefix(self):
        r = normalize_phone('00 1 (201) 555-0100')
        self.assertEqual(r.normalized, '+12015550100')
        self.assertEqual(r.country_code, '1')

    def test_no_country_inference(self):
        r = normalize_phone('51234567')
        self.assertIsNone(r.country)
        self.assertEqual(r.validation_status, 'unassigned_national')

    def test_cuba_only_when_explicitly_enabled(self):
        r = normalize_phone('51234567', national_country='CU', assume_national=True)
        self.assertEqual(r.normalized, '+5351234567')
        self.assertEqual(r.country, 'CU')

    def test_never_strip_leading_zero(self):
        r = normalize_phone('051234567', national_country='CU', assume_national=True)
        self.assertEqual(r.normalized, '+53051234567')
        self.assertEqual(r.validation_status, 'review')

    def test_identical_digits_are_comparable_without_country_claim(self):
        r = compare_phones('51234567', '51234567')
        self.assertTrue(r['equivalent'])
        self.assertEqual(r['status'], 'same_digits_unassigned')

    def test_international_detector(self):
        self.assertTrue(detect_international_number('005351234567')['is_explicit_international'])

    def test_numeric_values_warn_about_lost_leading_zeroes(self):
        for value in (12345678, 12345678.0):
            result = normalize_phone(value)
            self.assertTrue(any('ceros iniciales' in warning for warning in result.warnings))

    def test_only_ascii_digits_are_accepted(self):
        for value in ('+53١٢٣٤٥٦٧٨', '١٢٣٤٥٦٧٨', '+05312345678', '0005312345678'):
            self.assertIsNone(normalize_phone(value).comparison_key)

    def test_boolean_is_not_a_phone_number(self):
        self.assertEqual(normalize_phone(True).validation_status, 'invalid_type')

    def test_numeric_excel_cell(self):
        self.assertEqual(normalize_phone(12345678).normalized, '12345678')
        self.assertEqual(normalize_phone(12345678.0).normalized, '12345678')

if __name__ == '__main__': unittest.main()
