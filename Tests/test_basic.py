import csv, json, tempfile, unittest
from pathlib import Path
from Engine.readers import read_file
from Engine.cdr_statistics import summarize_cdr
from Engine.separate_communications import separate_communications
from Engine.deduplicate import classify_exact_duplicates
from Engine.otis_basic import handle

class BasicTests(unittest.TestCase):
 def setUp(self):
  self.tmp=tempfile.TemporaryDirectory(); self.path=Path(self.tmp.name)/'sample.csv'
  with self.path.open('w',newline='',encoding='utf-8') as f:
   w=csv.writer(f); w.writerow(['Número origen','Número destino','Fecha','Hora','Duración'])
   w.writerow(['111','222','2026-01-01','10:00:00','60'])
   w.writerow(['222','111','2026-01-02','11:00:00','30'])
   w.writerow(['111','333','2026-01-03','12:00:00','10'])
   w.writerow(['111','222','2026-01-01','10:00:00','60'])
 def tearDown(self): self.tmp.cleanup()
 def test_reader_provenance(self):
  rows=list(read_file(self.path)); self.assertEqual(len(rows),4); self.assertEqual(rows[0].source_row,2); self.assertEqual(rows[0].normalized['origin'],'111')
 def test_summary(self):
  s=summarize_cdr(list(read_file(self.path))); self.assertEqual(s['valid_communications'],4); self.assertEqual(s['unique_numbers'],3); self.assertEqual(s['total_duration_seconds'],160)
 def test_separate_both_directions(self):
  rows=separate_communications(list(read_file(self.path)),['111','222']); self.assertEqual(len(rows),3); self.assertTrue(all(r.normalized['destination'] in ('111','222') for r in rows))
 def test_exact_duplicates(self):
  kept,dups=classify_exact_duplicates(list(read_file(self.path))); self.assertEqual((len(kept),len(dups)),(3,1))
 def test_json_contract(self):
  r=handle({'request_id':'test-1','operation':'summary_cdr','input':{'path':str(self.path)}}); self.assertEqual(r['request_id'],'test-1'); self.assertEqual(r['status'],'ok')
 def test_normalize_phones_contract(self):
  r=handle({'request_id':'phone-1','operation':'normalize_phones','input':{'path':str(self.path)},'options':{'fields':['origin']}})
  self.assertEqual(r['status'],'ok'); self.assertEqual(r['result']['processed_phone_fields'],4)
 def test_validate_records_contract(self):
  r=handle({'request_id':'valid-1','operation':'validate_records','input':{'path':str(self.path)}})
  self.assertEqual(r['status'],'ok'); self.assertEqual(r['result']['row_count'],4)
 def test_unknown_operation_error(self):
  r=handle({'request_id':'x','operation':'bad','input':{'path':str(self.path)}}); self.assertEqual(r['status'],'error'); self.assertEqual(r['error']['type'],'ValueError')

 def test_exact_duplicate_detection_preserves_value_types(self):
  from Engine.models import SourceRecord
  from Engine.deduplicate import classify_exact_duplicates
  def rec(value):
   return SourceRecord({'campo': value}, 'x.csv', None, 2, ['campo'], {})
  kept, duplicates = classify_exact_duplicates([rec(1), rec('1'), rec(True), rec(1)])
  self.assertEqual(len(kept), 3)
  self.assertEqual(len(duplicates), 1)

 def test_dedup_rejects_unknown_value_types(self):
  from Engine.models import SourceRecord
  from Engine.deduplicate import content_fingerprint
  class Custom:
   def __str__(self): return 'same-text'
  record=SourceRecord({'x':Custom()},'x.csv',None,2,['x'],{})
  with self.assertRaises(TypeError): content_fingerprint(record)

if __name__=='__main__': unittest.main()
