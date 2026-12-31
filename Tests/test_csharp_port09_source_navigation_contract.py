from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
MAIN = ROOT / "OTIS.Next" / "OTIS.Desktop" / "MainForm.cs"


def source() -> str:
    return MAIN.read_text(encoding="utf-8")


def test_port09_adds_selected_source_open_button():
    text = source()
    assert 'Text = "Abrir fuente de fila seleccionada"' in text
    assert '_openSource.Click += (_, _) => OpenSelectedSource();' in text


def test_port09_validates_source_file_before_opening():
    text = source()
    assert 'Path.GetFullPath(file)' in text
    assert 'if (!File.Exists(fullPath))' in text
    assert 'UseShellExecute = true' in text


def test_port09_copies_full_source_reference():
    text = source()
    assert 'Clipboard.SetText($"{fullPath}\\t{sheet}\\t{sourceRow}")' in text


def test_port09_displays_visible_and_total_row_counts():
    text = source()
    assert 'UpdateRowCount();' in text
    assert '$"{visible:N0} de {total:N0} filas"' in text


def test_port09_does_not_write_to_source_workbook():
    text = source()
    assert 'Process.Start(new ProcessStartInfo { FileName = fullPath, UseShellExecute = true })' in text
    method = text.split('private void OpenSelectedSource()', 1)[1].split('private static string? FindCell', 1)[0]
    assert 'File.WriteAll' not in method
