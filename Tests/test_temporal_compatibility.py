from datetime import datetime
from types import SimpleNamespace
from Engine.common_contacts import compare_common_contacts
from Engine.relationship_graph import analyze_relationship_graph

def row(a,b,d):
    return SimpleNamespace(normalized={'origin':a,'destination':b,'date':d},source_file='x',source_sheet=None,source_row=1)

def test_mixed_contact_ranges():
    rows=[row('a','c',datetime.fromisoformat('2026-01-01T10:00:00+02:00')),row('a','c',datetime(2026,1,2)),row('b','c',datetime(2026,1,3))]
    r=compare_common_contacts(rows,['a','b'])['shared_contacts'][0]['by_subject']['a']
    assert r['total_count']==2 and r['mixed_timezones'] and r['first_seen'] is None
    assert set(r['date_ranges'])=={'aware','naive'}

def test_mixed_graph_chronology_unknown():
    rows=[row('a','c',datetime.fromisoformat('2026-01-01T10:00:00+02:00')),row('c','b',datetime(2026,1,2))]
    r=analyze_relationship_graph(rows,['a','b'])['routes_between_subjects'][0]
    assert r['chronological'] is None and r['chronological_sequence']==[]

def test_aware_offsets_order_by_instant():
    rows=[row('a','b',datetime.fromisoformat('2026-01-01T10:00:00+02:00')),row('a','b',datetime.fromisoformat('2026-01-01T07:00:00+00:00'))]
    r=analyze_relationship_graph(rows,['a','b'])['directed_edges'][0]
    assert r['first_seen'].endswith('+00:00') and r['last_seen'].endswith('+02:00')
