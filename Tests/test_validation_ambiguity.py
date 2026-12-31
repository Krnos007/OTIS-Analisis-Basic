import unittest
from datetime import datetime
from Engine.models import SourceRecord
from Engine.validation import parse_datetime, parse_duration
from Engine.location_statistics import compare_location_observations

class ValidationAmbiguityTests(unittest.TestCase):
    def record(self, value, time_value=None):
        return SourceRecord(values={}, source_file='fixture.csv', source_sheet=None,
            source_row=2, original_headers=['Fecha'],
            normalized={'date': value, 'time': time_value})

    def test_ambiguous_slash_date_is_not_guessed(self):
        self.assertIsNone(parse_datetime(self.record('01/02/2026')))
        self.assertIsNone(parse_datetime(self.record('02/01/2026 10:30')))

    def test_unambiguous_slash_date_remains_supported(self):
        self.assertEqual(parse_datetime(self.record('13/02/2026')), datetime(2026, 2, 13))
        self.assertEqual(parse_datetime(self.record('02/13/2026')), datetime(2026, 2, 13))

    def test_boolean_duration_is_rejected(self):
        self.assertIsNone(parse_duration(True))
        self.assertIsNone(parse_duration(False))
        self.assertEqual(parse_duration(60), 60)

    def test_boolean_window_is_rejected(self):
        with self.assertRaises(ValueError):
            compare_location_observations([], 'A', 'B', True)

if __name__ == '__main__':
    unittest.main()
