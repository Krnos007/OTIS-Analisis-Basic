from types import SimpleNamespace
import pytest
from Engine.relationship_graph import analyze_relationship_graph
from Engine.otis_basic import handle

def rows(pairs):
    return [SimpleNamespace(normalized={'origin':a,'destination':b},source_file='x',source_sheet=None,source_row=i) for i,(a,b) in enumerate(pairs)]

def test_exact_budget_is_complete():
    data=rows([('a','b')])
    r=analyze_relationship_graph(data,['a','b'],max_edge_visits=1)
    assert r['counts']['edge_visits']==1 and r['search_complete'] and not r['truncated']

def test_budget_exhaustion_without_routes():
    data=rows([('a',str(i)) for i in range(50)])
    r=analyze_relationship_graph(data,['a','z'],max_edge_visits=7)
    assert not r['routes_between_subjects'] and r['search_truncated'] and not r['routes_truncated']
    assert r['counts']['edge_visits']==7 and not r['search_complete']

def test_result_limit_distinct_from_budget():
    data=rows([('a','b'),('a','c'),('c','b')])
    r=analyze_relationship_graph(data,['a','b'],max_routes=1,max_edge_visits=100)
    assert r['routes_truncated'] and not r['search_truncated'] and not r['search_complete']

def test_cycles_consume_budget():
    data=rows([('a','c'),('c','a'),('c','d')])
    r=analyze_relationship_graph(data,['a','z'],max_edge_visits=1)
    assert r['search_truncated'] and r['counts']['edge_visits']==1

def test_invalid_budget():
    for value in (0,-1,True,1.5,10000001):
        with pytest.raises(ValueError):
            analyze_relationship_graph([],['a','b'],max_edge_visits=value)

def test_deterministic_prefix():
    data=rows([('a',str(i)) for i in reversed(range(20))])
    x=analyze_relationship_graph(data,['a','z'],max_edge_visits=5)
    y=analyze_relationship_graph(list(reversed(data)),['a','z'],max_edge_visits=5)
    assert x['counts']==y['counts'] and x['search_truncated']==y['search_truncated']

def test_budget_through_bridge(tmp_path):
    path=tmp_path/'g.csv'
    path.write_text('origin,destination\na,b\na,c\n',encoding='utf-8')
    response=handle({'operation':'relationship_graph','input':{'path':str(path)},'options':{'subject_numbers':['a','z'],'max_edge_visits':1}})
    assert response['status']=='ok' and response['result']['search_truncated']


def test_budget_is_distributed_round_robin_across_subjects():
    data = rows([('a', f'x{i:02d}') for i in range(30)] + [('b', 'y')])
    forward = analyze_relationship_graph(data, ['a', 'b'], max_edge_visits=2)
    reverse = analyze_relationship_graph(data, ['b', 'a'], max_edge_visits=2)
    assert forward['counts']['edge_visits'] == 2
    assert forward['counts']['edge_visits_by_subject'] == {'a': 1, 'b': 1}
    assert reverse['counts']['edge_visits_by_subject'] == {'a': 1, 'b': 1}
    assert forward['search_truncated'] and reverse['search_truncated']


def test_unused_subject_budget_is_redistributed():
    # Subject b has no outgoing candidates, so a can consume the remaining budget.
    data = rows([('a', f'x{i:02d}') for i in range(10)])
    result = analyze_relationship_graph(data, ['a', 'b'], max_edge_visits=4)
    assert result['counts']['edge_visits'] == 4
    assert result['counts']['edge_visits_by_subject'] == {'a': 4, 'b': 0}
    assert result['search_truncated']


def test_fair_scheduler_is_independent_of_record_order():
    data = rows([('a', f'x{i:02d}') for i in range(10)] + [('b', 'y')])
    left = analyze_relationship_graph(data, ['a', 'b'], max_edge_visits=5)
    right = analyze_relationship_graph(list(reversed(data)), ['b', 'a'], max_edge_visits=5)
    assert left['counts']['edge_visits_by_subject'] == right['counts']['edge_visits_by_subject']
    assert left['counts']['edge_visits'] == right['counts']['edge_visits']
