from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DESKTOP = ROOT / "OTIS.Next" / "OTIS.Desktop"


def test_desktop_has_offline_multi_sheet_xlsx_exporter_without_external_package():
    exporter = (DESKTOP / "XlsxExporter.cs").read_text(encoding="utf-8")
    project = (DESKTOP / "OTIS.Desktop.csproj").read_text(encoding="utf-8")
    assert "ZipArchive" in exporter
    assert "[Content_Types].xml" in exporter
    assert "xl/worksheets/sheet{i + 1}.xml" in exporter
    assert "CompressionLevel.Optimal" in exporter
    assert "ExportWorkbook" in exporter
    assert "WorksheetData" in exporter
    assert "PackageReference" not in project


def test_desktop_exports_summary_results_and_source_provenance():
    source = (DESKTOP / "MainForm.cs").read_text(encoding="utf-8")
    exporter = (DESKTOP / "XlsxExporter.cs").read_text(encoding="utf-8")
    assert 'Text = "Exportar libro OTIS…"' in source
    assert "XlsxExporter.ExportWorkbook(dialog.FileName" in source
    assert 'WorksheetData("Resumen"' in source
    assert 'WorksheetData("Resultados"' in source
    assert 'WorksheetData("Procedencia"' in source
    assert "Archivo de origen" in source
    assert "Hoja de origen" in source
    assert "Fila de origen" in source
    assert "row.Cells[column.Index].Value" in source
    assert "row.Visible" in source
    assert "El archivo fuente permanece intacto" in source


def test_xlsx_exporter_freezes_headers_and_adds_filter_to_every_sheet():
    exporter = (DESKTOP / "XlsxExporter.cs").read_text(encoding="utf-8")
    assert 'writer.WriteStartElement("sheetViews")' in exporter
    assert 'writer.WriteAttributeString("ySplit", "1")' in exporter
    assert 'writer.WriteAttributeString("state", "frozen")' in exporter
    assert 'writer.WriteStartElement("autoFilter")' in exporter
    assert 'writer.WriteAttributeString("ref", $"A1:{ColumnName(headers.Count)}{rows.Count + 1}")' in exporter
    assert "RemoveInvalidXmlCharacters" in exporter
    assert "SanitizeSheetName" in exporter
