from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DESKTOP = ROOT / "OTIS.Next" / "OTIS.Desktop"


def test_desktop_has_offline_xlsx_exporter_without_external_package():
    exporter = (DESKTOP / "XlsxExporter.cs").read_text(encoding="utf-8")
    project = (DESKTOP / "OTIS.Desktop.csproj").read_text(encoding="utf-8")
    assert "ZipArchive" in exporter
    assert "[Content_Types].xml" in exporter
    assert "xl/worksheets/sheet1.xml" in exporter
    assert "CompressionLevel.Optimal" in exporter
    assert "PackageReference" not in project


def test_desktop_exposes_filtered_table_export_action():
    source = (DESKTOP / "MainForm.cs").read_text(encoding="utf-8")
    exporter = (DESKTOP / "XlsxExporter.cs").read_text(encoding="utf-8")
    assert 'Text = "Exportar tabla a Excel…"' in source
    assert "XlsxExporter.Export(_grid, dialog.FileName)" in source
    assert "row.Cells[column.Index].Value" in exporter
    assert "r.Visible" in exporter
    assert "El archivo fuente permanece intacto" in source


def test_xlsx_exporter_freezes_headers_and_adds_filter():
    exporter = (DESKTOP / "XlsxExporter.cs").read_text(encoding="utf-8")
    assert 'writer.WriteStartElement("sheetViews")' in exporter
    assert 'writer.WriteAttributeString("ySplit", "1")' in exporter
    assert 'writer.WriteAttributeString("state", "frozen")' in exporter
    assert 'writer.WriteStartElement("autoFilter")' in exporter
    assert 'writer.WriteAttributeString("ref", $"A1:{lastColumn}{lastRow}")' in exporter
    assert "RemoveInvalidXmlCharacters" in exporter
