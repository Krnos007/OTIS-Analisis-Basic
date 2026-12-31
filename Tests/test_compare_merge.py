import csv
from pathlib import Path
from Engine.readers import read_file
from Engine.compare_merge import compare_record_sets, search_records, merge_record_sets
from Engine.otis_basic import handle


def make_csv(path, headers, rows):
    with path.open('w', newline='', encoding='utf-8') as f:
        w=csv.writer(f); w.writerow(headers); w.writerows(rows)


def test_compare_exact_content_independent_of_column_order(tmp_path):
    a=tmp_path/'a.csv'; b=tmp_path/'b.csv'
    make_csv(a,['Origen','Destino','Fecha'],[['111','222','2026-01-01'],['111','333','2026-01-02']])
    make_csv(b,['Fecha','Destino','Origen'],[['2026-01-01','222','111'],['2026-01-03','444','111']])
    result=compare_record_sets(list(read_file(a)),list(read_file(b)))
    assert result['exact_match_rows_a']==1
    assert len(result['only_in_a'])==1 and len(result['only_in_b'])==1


def test_compare_does_not_match_approximate_date(tmp_path):
    a=tmp_path/'a.csv'; b=tmp_path/'b.csv'
    make_csv(a,['Origen','Destino','Fecha'],[['111','222','2026-01-01 10:00']])
    make_csv(b,['Origen','Destino','Fecha'],[['111','222','2026-01-01 10:01']])
    result=compare_record_sets(list(read_file(a)),list(read_file(b)))
    assert result['exact_match_rows_a']==0


def test_global_search_keeps_provenance(tmp_path):
    a=tmp_path/'a.csv'; make_csv(a,['Origen','Destino'],[['111','222'],['333','444']])
    result=search_records(list(read_file(a)),'222')
    assert result['match_count_returned']==1
    assert result['matches'][0]['source']['source_row']==2


def test_merge_preserves_duplicates_and_provenance(tmp_path):
    a=tmp_path/'a.csv'; make_csv(a,['Origen','Destino'],[['111','222']])
    records=list(read_file(a))
    result=merge_record_sets([records,records])
    assert result['record_count']==2 and result['exact_repetition_excess']==1
    assert result['records'][0]['source_row']==2


def test_json_compare_and_merge_contract(tmp_path):
    a=tmp_path/'a.csv'; b=tmp_path/'b.csv'
    make_csv(a,['Origen','Destino'],[['111','222']]); make_csv(b,['Origen','Destino'],[['111','222']])
    c=handle({'request_id':'cmp','operation':'compare_files','input':{'paths':[str(a),str(b)]}})
    m=handle({'request_id':'mrg','operation':'merge_files','input':{'paths':[str(a),str(b)]}})
    assert c['status']=='ok' and c['request_id']=='cmp'
    assert m['status']=='ok' and m['result']['record_count']==2


def test_json_global_search_contract(tmp_path):
    a=tmp_path/'a.csv'; make_csv(a,['Origen','Destino'],[['111','222']])
    r=handle({'request_id':'s','operation':'global_search','input':{'path':str(a)},'options':{'query':'111'}})
    assert r['status']=='ok' and r['result']['match_count_returned']==1


def test_compare_reports_excess_duplicate_occurrences(tmp_path):
    a=tmp_path/'a.csv'; b=tmp_path/'b.csv'
    make_csv(a,['Origen','Destino'],[['111','222'],['111','222'],['111','222']])
    make_csv(b,['Origen','Destino'],[['111','222']])
    result=compare_record_sets(list(read_file(a)),list(read_file(b)))
    assert result['exact_match_rows_a']==1
    assert len(result['only_in_a'])==2


def test_global_search_exact_limit_is_not_reported_as_truncated(tmp_path):
    a=tmp_path/'a.csv'
    make_csv(a,['Origen','Destino'],[['111','222'],['333','444']])
    result=search_records(list(read_file(a)),'1',limit=1)
    assert result['match_count_returned']==1
    assert result['total_match_count']==1
    assert result['truncated'] is False


def test_global_search_reports_real_truncation(tmp_path):
    a=tmp_path/'a.csv'
    make_csv(a,['Origen','Destino'],[['111','222'],['111','333'],['111','444']])
    result=search_records(list(read_file(a)),'111',limit=2)
    assert result['match_count_returned']==2
    assert result['total_match_count']==3
    assert result['truncated'] is True


def test_compare_preserves_duplicate_normalized_header_pairs(tmp_path):
    a=tmp_path/'a.csv'; b=tmp_path/'b.csv'
    make_csv(a,['Origen','ORIGEN'],[['111','222']])
    make_csv(b,['ORIGEN','Origen'],[['111','222']])
    result=compare_record_sets(list(read_file(a)),list(read_file(b)))
    assert result['exact_match_rows_a']==1
    pairs=result['exact_match_groups'][0]['row_content_pairs']
    assert len([pair for pair in pairs if pair[0]=='origen'])==2
