import csv
import tempfile
import unittest
from pathlib import Path

from Engine.readers import read_file
from Engine.relationship_graph import analyze_relationship_graph
from Engine.otis_basic import handle


class RelationshipGraphTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.path = Path(self.tmp.name) / 'graph.csv'
        with self.path.open('w', newline='', encoding='utf-8') as stream:
            writer = csv.writer(stream)
            writer.writerow(['Número origen', 'Número destino', 'Fecha', 'Hora'])
            writer.writerows([
                ['100', '300', '2026-03-01', '08:00:00'],
                ['300', '200', '2026-03-01', '09:00:00'],
                ['200', '300', '2026-03-01', '10:00:00'],
                ['300', '100', '2026-03-01', '11:00:00'],
                ['200', '400', '2026-03-01', '12:00:00'],
                ['400', '500', '2026-03-01', '13:00:00'],
                ['500', '100', '2026-03-01', '14:00:00'],
                ['700', '100', '2026-03-02', '08:00:00'],
            ])
        self.records = list(read_file(self.path))

    def tearDown(self):
        self.tmp.cleanup()

    def test_finds_directed_two_and_three_hop_routes(self):
        result = analyze_relationship_graph(self.records, ['100', '200'])
        routes = result['routes_between_subjects']
        self.assertTrue(any(r['path'] == ['100', '300', '200'] for r in routes))
        self.assertTrue(any(r['path'] == ['200', '400', '500', '100'] for r in routes))
        self.assertEqual(result['counts']['indirect_routes'], 3)

    def test_chronology_and_reciprocity_are_separate(self):
        result = analyze_relationship_graph(self.records, ['100', '200'])
        route = next(r for r in result['routes_between_subjects'] if r['path'] == ['100', '300', '200'])
        self.assertTrue(route['chronological'])
        edge = next(e for e in result['directed_edges'] if e['origin'] == '100' and e['destination'] == '300')
        self.assertTrue(edge['reciprocal'])

    def test_max_levels_limits_routes(self):
        result = analyze_relationship_graph(self.records, ['100', '200'], max_levels=2)
        self.assertFalse(any(r['levels'] == 3 for r in result['routes_between_subjects']))

    def test_preserves_source_rows(self):
        result = analyze_relationship_graph(self.records, ['100', '200'])
        route = next(r for r in result['routes_between_subjects'] if r['path'] == ['100', '300', '200'])
        self.assertEqual([x['source_row'] for x in route['sources']], [2, 3])

    def test_json_operation_and_request_id(self):
        response = handle({'request_id': 'graph-1', 'operation': 'relationship_graph',
                           'input': {'path': str(self.path)},
                           'options': {'subject_numbers': ['100', '200'], 'max_levels': 3}})
        self.assertEqual(response['status'], 'ok')
        self.assertEqual(response['request_id'], 'graph-1')
        self.assertGreater(response['result']['counts']['routes_found'], 0)

    def test_exact_limit_and_overflow(self):
        all_routes = analyze_relationship_graph(self.records, ['100', '200'])['routes_between_subjects']
        n = len(all_routes)
        self.assertFalse(analyze_relationship_graph(self.records, ['100', '200'], max_routes=n)['truncated'])
        self.assertTrue(analyze_relationship_graph(self.records, ['100', '200'], max_routes=n-1)['truncated'])
        self.assertFalse(analyze_relationship_graph(self.records, ['100', '200'], max_routes=n+1)['truncated'])

    def test_selected_intermediate_and_cycle(self):
        result = analyze_relationship_graph(self.records, ['100','300','200'])
        paths = [r['path'] for r in result['routes_between_subjects']]
        self.assertIn(['100','300','200'], paths)
        self.assertTrue(all(len(x)==len(set(x)) for x in paths))
        self.assertTrue(all(r['levels']<=3 for r in result['routes_between_subjects']))

    def test_rejects_invalid_level(self):
        with self.assertRaises(ValueError):
            analyze_relationship_graph(self.records, ['100', '200'], max_levels=4)


if __name__ == '__main__':
    unittest.main()
