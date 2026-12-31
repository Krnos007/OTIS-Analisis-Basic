import csv, tempfile, unittest
from pathlib import Path
from Engine.readers import read_file
from Engine.cdr_statistics import summarize_cdr
from Engine.sms_statistics import summarize_sms
from Engine.location_statistics import summarize_locations, compare_location_observations
from Engine.otis_basic import handle

class Statistics03Tests(unittest.TestCase):
    def make_csv(self, headers, rows):
        tmp = tempfile.TemporaryDirectory(); self.addCleanup(tmp.cleanup)
        path = Path(tmp.name) / 'records.csv'
        with path.open('w', newline='', encoding='utf-8') as f:
            w = csv.writer(f); w.writerow(headers); w.writerows(rows)
        return path

    def test_cdr_duration_counted_once_globally(self):
        p = self.make_csv(['Origen','Destino','Fecha','Hora','Duración'], [
            ['A','B','2026-01-01','02:00','60'], ['B','A','2026-01-02','14:00','30']])
        result = summarize_cdr(list(read_file(p)))
        self.assertEqual(result['total_duration_seconds'], 90)
        self.assertEqual(result['valid_communications'], 2)
        self.assertEqual(result['days_with_activity'], 2)
        self.assertEqual(result['activity_by_time_band']['madrugada'], 1)
        self.assertEqual(result['activity_by_time_band']['tarde'], 1)

    def test_sms_stats_do_not_add_call_duration(self):
        p = self.make_csv(['Origen','Destino','Fecha','Hora','Tipo','Mensaje','Duración'], [
            ['A','B','2026-01-01','10:00','saliente','hola','999'],
            ['B','A','2026-01-02','20:00','entrante','ok','888']])
        rows = list(read_file(p)); result = summarize_sms(rows, 'A')
        self.assertEqual(result['total_sms'], 2)
        self.assertEqual(result['incoming_sms'], 1)
        self.assertEqual(result['outgoing_sms'], 1)
        self.assertEqual(result['unique_contacts'], 1)
        self.assertNotIn('duration_seconds', result)

    def test_location_metadata_and_warning(self):
        p = self.make_csv(['Número','Fecha','Hora','Antena','LAC','Provincia','Municipio'], [
            ['A','2026-01-01','09:00','CELL-1','100','Habana','Centro']])
        result = summarize_locations(list(read_file(p)))
        self.assertEqual(result['location_records'], 1)
        self.assertEqual(result['frequency_by_antenna'][0]['antenna'], 'CELL-1')
        self.assertIn('no demuestra presencia física', result['interpretation_warning'])


    def test_location_comparison_same_antenna_within_window(self):
        p = self.make_csv(['Número','Fecha','Hora','Antena'], [
            ['A','2026-01-01','10:00','CELL-1'], ['B','2026-01-01','10:30','CELL-1'],
            ['B','2026-01-01','12:00','CELL-2']])
        result = compare_location_observations(list(read_file(p)), 'A', 'B', 60)
        self.assertEqual(result['coincidence_count'], 1)
        self.assertEqual(result['matches'][0]['difference_seconds'], 1800)

    def test_cdr_self_call_counts_one_contact_event_and_one_duration(self):
        p = self.make_csv(['Origen','Destino','Fecha','Duración'], [
            ['A','A','2026-01-01 10:00','60']])
        result = summarize_cdr(list(read_file(p)), 'A')
        contact = result['contacts'][0]
        self.assertEqual(result['valid_communications'], 1)
        self.assertEqual(result['total_duration_seconds'], 60)
        self.assertEqual(contact['total'], 1)
        self.assertEqual(contact['duration_seconds'], 60)
        self.assertEqual(contact['outgoing'], 1)
        self.assertEqual(contact['incoming'], 1)
        self.assertEqual(result['outgoing_calls_for_subject'], 1)
        self.assertEqual(result['incoming_calls_for_subject'], 1)

    def test_cdr_subject_direction_is_only_claimed_when_selected(self):
        p = self.make_csv(['Origen','Destino','Fecha','Duración'], [
            ['A','B','2026-01-01 10:00','10'], ['B','A','2026-01-01 11:00','20']])
        result = summarize_cdr(list(read_file(p)), 'A')
        self.assertEqual(result['incoming_calls_for_subject'], 1)
        self.assertEqual(result['outgoing_calls_for_subject'], 1)

    def test_json_dispatch_for_sms_and_locations(self):
        p = self.make_csv(['Origen','Destino','Fecha','Hora','Tipo','Mensaje','Antena'], [
            ['A','B','2026-01-01','10:00','SMS','hola','CELL-1']])
        sms = handle({'request_id':'s1','operation':'summary_sms','input':{'path':str(p)}})
        loc = handle({'request_id':'l1','operation':'summary_locations','input':{'path':str(p)}})
        self.assertEqual(sms['status'], 'ok'); self.assertEqual(sms['result']['total_sms'], 1)
        self.assertEqual(loc['status'], 'ok'); self.assertEqual(loc['result']['location_records'], 1)

class IteratorAndExcelDurationRegressionTests(unittest.TestCase):
    def test_cdr_accepts_one_shot_iterator(self):
        from datetime import datetime
        from Engine.models import SourceRecord
        record = SourceRecord(
            values={'Origen': 'A', 'Destino': 'B', 'Duracion': 12},
            source_file='fixture.csv', source_sheet=None, source_row=2,
            original_headers=['Origen', 'Destino', 'Duracion'],
            normalized={'origin': 'A', 'destination': 'B', 'duration': 12,
                     'date': datetime(2026, 1, 1)},
        )
        result = summarize_cdr(iter([record]))
        self.assertEqual(result['total_records'], 1)
        self.assertEqual(result['valid_communications'], 1)

    def test_excel_timedelta_duration_is_seconds(self):
        from datetime import timedelta
        from Engine.validation import parse_duration
        self.assertEqual(parse_duration(timedelta(minutes=2, seconds=3)), 123)
        self.assertIsNone(parse_duration(timedelta(seconds=-1)))
        self.assertIsNone(parse_duration(timedelta(milliseconds=500)))


if __name__ == '__main__': unittest.main()

class AuditFix05EdgeCaseTests(unittest.TestCase):
    def make_csv(self, headers, rows):
        tmp = tempfile.TemporaryDirectory(); self.addCleanup(tmp.cleanup)
        path = Path(tmp.name) / 'records.csv'
        with path.open('w', newline='', encoding='utf-8') as f:
            w = csv.writer(f); w.writerow(headers); w.writerows(rows)
        return path

    def test_sms_self_addressed_counts_both_endpoint_roles_once(self):
        p = self.make_csv(['Origen', 'Destino', 'Fecha', 'Tipo', 'Mensaje'], [
            ['A', 'A', '2026-01-01 10:00', 'SMS', 'nota']])
        result = summarize_sms(list(read_file(p)), 'A')
        self.assertEqual(result['total_sms'], 1)
        self.assertEqual(result['outgoing_sms'], 1)
        self.assertEqual(result['incoming_sms'], 1)
        self.assertEqual(result['unknown_direction_sms'], 0)
        self.assertEqual(result['unique_contacts'], 0)

    def test_location_comparison_rejects_same_number_as_both_subjects(self):
        p = self.make_csv(['Número', 'Fecha', 'Antena'], [
            ['A', '2026-01-01 10:00', 'CELL-1']])
        result = compare_location_observations(list(read_file(p)), 'A', 'A')
        self.assertEqual(result['coincidence_count'], 0)
        self.assertEqual(result['matches'], [])

    def test_location_comparison_does_not_compare_naive_and_aware_times(self):
        p = self.make_csv(['Número', 'Fecha', 'Antena'], [
            ['A', '2026-01-01T10:00:00', 'CELL-1'],
            ['B', '2026-01-01T10:00:00+00:00', 'CELL-1']])
        result = compare_location_observations(list(read_file(p)), 'A', 'B', 60)
        self.assertEqual(result['coincidence_count'], 0)

class SeparateDateAndTimeRegressionTests(unittest.TestCase):
    def _record(self, date_value, time_value):
        from Engine.models import SourceRecord
        return SourceRecord(
            values={}, source_file='fixture.xlsx', source_sheet='Sheet1',
            source_row=2, original_headers=['Fecha', 'Hora'],
            normalized={'date': date_value, 'time': time_value},
        )

    def test_excel_datetime_midnight_uses_separate_time_cell(self):
        from datetime import date, datetime, time
        from Engine.validation import parse_datetime
        self.assertEqual(
            parse_datetime(self._record(datetime(2026, 12, 26), time(14, 35))),
            datetime(2026, 12, 26, 14, 35),
        )
        self.assertEqual(
            parse_datetime(self._record(date(2026, 12, 26), '14:35:12')),
            datetime(2026, 12, 26, 14, 35, 12),
        )

    def test_non_midnight_datetime_cell_takes_precedence(self):
        from datetime import datetime
        from Engine.validation import parse_datetime
        self.assertEqual(
            parse_datetime(self._record(datetime(2026, 12, 26, 9, 10), '14:35')),
            datetime(2026, 12, 26, 9, 10),
        )

    def test_invalid_separate_time_is_not_silently_ignored(self):
        from datetime import date
        from Engine.validation import parse_datetime
        self.assertIsNone(parse_datetime(self._record(date(2026, 12, 26), '25:99')))
