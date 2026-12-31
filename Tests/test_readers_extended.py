import csv
import tempfile
import unittest
from pathlib import Path
from openpyxl import Workbook
from Engine.readers import read_file

class ExtendedReaderTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.root = Path(self.tmp.name)
    def tearDown(self): self.tmp.cleanup()

    def test_csv_quoted_multiline_message_and_semicolon(self):
        p = self.root / 'quoted.csv'
        with p.open('w', encoding='utf-8-sig', newline='') as f:
            w = csv.writer(f, delimiter=';')
            w.writerow(['Origen', 'Destino', 'Mensaje'])
            w.writerow(['111', '222', 'línea uno\nlínea dos'])
        rows = list(read_file(p))
        self.assertEqual(len(rows), 1)
        self.assertEqual(rows[0].normalized['message'], 'línea uno\nlínea dos')
        self.assertEqual(rows[0].source_row, 2)

    def test_hidden_sheet_excluded_by_default_but_explicitly_readable(self):
        p = self.root / 'sheets.xlsx'
        wb = Workbook()
        ws = wb.active; ws.title = 'Visible'
        ws.append(['Origen', 'Destino']); ws.append(['111', '222'])
        hidden = wb.create_sheet('Oculta')
        hidden.append(['Origen', 'Destino']); hidden.append(['333', '444'])
        hidden.sheet_state = 'hidden'
        wb.save(p); wb.close()
        self.assertEqual(len(list(read_file(p))), 1)
        explicit = list(read_file(p, 'Oculta'))
        self.assertEqual(len(explicit), 1)
        self.assertEqual(explicit[0].normalized['origin'], '333')


    def test_semicolon_delimiter_with_comma_inside_quoted_header(self):
        p = self.root / 'quoted_header.csv'
        p.write_text('"Origen, principal";Destino;Mensaje\n111;222;hola\n', encoding='utf-8')
        rows = list(read_file(p))
        self.assertEqual(len(rows), 1)
        self.assertEqual(rows[0].values['Origen, principal'], '111')

    def test_csv_multiline_physical_source_row(self):
        p = self.root / 'physical_rows.csv'
        p.write_text('Origen,Destino,Mensaje\n111,222,"primera\nsegunda"\n333,444,ok\n', encoding='utf-8')
        rows = list(read_file(p))
        self.assertEqual([r.source_row for r in rows], [2, 4])

    def test_duplicate_headers_are_preserved_without_overwriting(self):
        p = self.root / 'duplicate_headers.csv'
        p.write_text('Origen,Nota,Nota\n111,primera,segunda\n', encoding='utf-8')
        record = list(read_file(p))[0]
        self.assertEqual(record.values['Nota'], 'primera')
        self.assertEqual(record.values['Nota#2'], 'segunda')
        self.assertEqual(record.original_headers, ['Origen', 'Nota', 'Nota'])

    def test_csv_rejects_duplicate_semantic_headers(self):
        p = self.root / 'ambiguous.csv'
        p.write_text('Origen,Origin,Destino\n111,222,333\n', encoding='utf-8')
        from Engine.readers import ReadError
        with self.assertRaisesRegex(ReadError, 'Encabezados ambiguos'):
            list(read_file(p))

    def test_xlsx_rejects_duplicate_semantic_headers(self):
        p = self.root / 'ambiguous.xlsx'
        wb = Workbook(); ws = wb.active
        ws.append(['Origen', 'Calling number', 'Destino'])
        ws.append(['111', '222', '333'])
        wb.save(p); wb.close()
        from Engine.readers import ReadError
        with self.assertRaisesRegex(ReadError, 'Encabezados ambiguos'):
            list(read_file(p))

    def test_csv_overflow_columns_are_preserved(self):
        p = self.root / 'overflow.csv'
        p.write_text('Origen,Destino\n111,222,EXTRA,OTRA\n', encoding='utf-8')
        record = list(read_file(p))[0]
        self.assertEqual(record.values['__extra_column_1'], 'EXTRA')
        self.assertEqual(record.values['__extra_column_2'], 'OTRA')

    def test_xlsx_duplicate_headers_are_preserved(self):
        p = self.root / 'duplicate_headers.xlsx'
        wb = Workbook(); ws = wb.active
        ws.append(['Origen', 'Nota', 'Nota'])
        ws.append(['111', 'primera', 'segunda'])
        wb.save(p); wb.close()
        record = list(read_file(p))[0]
        self.assertEqual(record.values['Nota'], 'primera')
        self.assertEqual(record.values['Nota#2'], 'segunda')


    def test_xlsx_formula_without_cached_value_is_not_silently_lost(self):
        p = self.root / 'formula.xlsx'
        wb = Workbook(); ws = wb.active
        ws.append(['Origen', 'Destino', 'Duracion'])
        ws.append(['111', '222', '=1+2'])
        wb.save(p); wb.close()
        record = list(read_file(p))[0]
        self.assertEqual(record.values['Duracion'], '=1+2')
        self.assertEqual(record.normalized['duration'], '=1+2')

    def test_csv_reader_does_not_mutate_global_excel_dialect(self):
        original = csv.excel.delimiter
        p = self.root / 'semicolon.csv'
        p.write_text('Origen;Destino\n111;222\n', encoding='utf-8')
        list(read_file(p))
        self.assertEqual(csv.excel.delimiter, original)

if __name__ == '__main__': unittest.main()


def test_excel_exchange_marker_preserves_real_worksheet_row_and_source_context(tmp_path):
    p = tmp_path / "active_sheet.csv"
    p.write_text(
        'Origen,Destino,Mensaje,__OTIS_SOURCE_ROW__\n'
        '111,222,"texto\ncon salto",18\n'
        '333,444,ok,25\n',
        encoding='utf-8-sig',
    )
    rows = list(read_file(p, source_file=r"C:\Casos\CDR.xlsx", source_sheet="CDR Enero"))
    assert [row.source_row for row in rows] == [18, 25]
    assert all(row.source_file == r"C:\Casos\CDR.xlsx" for row in rows)
    assert all(row.source_sheet == "CDR Enero" for row in rows)
    assert all("__OTIS_SOURCE_ROW__" not in row.values for row in rows)
    assert all("__OTIS_SOURCE_ROW__" not in row.original_headers for row in rows)
    assert rows[0].values["Mensaje"] == "texto\ncon salto"


def test_excel_exchange_marker_rejects_invalid_source_row(tmp_path):
    from Engine.readers import ReadError
    p = tmp_path / "bad_marker.csv"
    p.write_text("Origen,Destino,__OTIS_SOURCE_ROW__\n111,222,0\n", encoding="utf-8")
    try:
        list(read_file(p))
    except ReadError as exc:
        assert "Número de fila Excel inválido" in str(exc)
    else:
        raise AssertionError("Debe rechazar números de fila de Excel inválidos")
