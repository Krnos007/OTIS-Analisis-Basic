import csv
import tempfile
import unittest
from pathlib import Path

from Engine.readers import read_file
from Engine.common_contacts import compare_common_contacts
from Engine.separate_communications import separate_communications
from Engine.otis_basic import handle


class CommonContactsTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.path = Path(self.tmp.name) / 'relations.csv'
        with self.path.open('w', newline='', encoding='utf-8') as stream:
            writer = csv.writer(stream)
            writer.writerow(['Número origen', 'Número destino', 'Fecha', 'Hora', 'Duración'])
            writer.writerows([
                ['100', '200', '2026-02-01', '09:00:00', '30'],
                ['200', '100', '2026-02-02', '10:00:00', '20'],
                ['100', '300', '2026-02-03', '11:00:00', '10'],
                ['300', '200', '2026-02-04', '12:00:00', '15'],
                ['200', '400', '2026-02-05', '13:00:00', '10'],
                ['400', '500', '2026-02-06', '14:00:00', '10'],
                ['100', '100', '2026-02-07', '15:00:00', '1'],
            ])
        self.records = list(read_file(self.path))

    def tearDown(self):
        self.tmp.cleanup()

    def test_shared_and_exclusive_contacts_separate_direct_links(self):
        result = compare_common_contacts(self.records, ['100', '200'])
        self.assertEqual(result['counts']['shared_contacts'], 1)
        self.assertEqual(result['shared_contacts'][0]['contact_number'], '300')
        self.assertEqual([x['contact_number'] for x in result['exclusive_contacts']['100']], [])
        self.assertEqual([x['contact_number'] for x in result['exclusive_contacts']['200']], ['400'])
        pair = result['direct_subject_communications'][0]
        self.assertEqual((pair['a_to_b'], pair['b_to_a'], pair['total']), (1, 1, 2))
        self.assertTrue(pair['reciprocal'])

    def test_sources_and_date_range_are_preserved(self):
        result = compare_common_contacts(self.records, ['100', '200'])
        shared = result['shared_contacts'][0]['by_subject']
        self.assertEqual(shared['100']['outgoing_count'], 1)
        self.assertEqual(shared['200']['incoming_count'], 1)
        self.assertEqual(shared['100']['sources'][0]['source_row'], 4)
        self.assertTrue(shared['100']['first_seen'].startswith('2026-02-03'))

    def test_rejects_less_than_two_subjects(self):
        with self.assertRaises(ValueError):
            compare_common_contacts(self.records, ['100'])

    def test_json_operation(self):
        response = handle({
            'request_id': 'common-1', 'operation': 'common_contacts',
            'input': {'path': str(self.path)},
            'options': {'subject_numbers': ['100', '200']},
        })
        self.assertEqual(response['status'], 'ok')
        self.assertEqual(response['request_id'], 'common-1')
        self.assertEqual(response['result']['counts']['shared_contacts'], 1)

    def test_separation_excludes_third_parties_and_self_records(self):
        rows = separate_communications(self.records, ['100', '200'])
        self.assertEqual(len(rows), 2)
        self.assertTrue(all(r.normalized['origin'] in {'100', '200'} and
                            r.normalized['destination'] in {'100', '200'} and
                            r.normalized['origin'] != r.normalized['destination'] for r in rows))


if __name__ == '__main__':
    unittest.main()
