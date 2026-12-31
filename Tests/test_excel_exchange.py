import csv
from pathlib import Path

from Engine.excel_exchange import write_excel_exchange


def test_exchange_flattens_nested_rows_and_keeps_leading_zero_text(tmp_path):
    out = tmp_path / "exchange"
    result = {"records": [{"source": {"row": 4}, "phone": "001234", "kind": "VOICE"}]}
    manifest = write_excel_exchange(result, "read_records", out)
    assert manifest["dataset_count"] == 1
    with (out / "01_records.csv").open(encoding="utf-8-sig", newline="") as stream:
        rows = list(csv.DictReader(stream))
    assert rows[0]["source.row"] == "4"
    assert rows[0]["phone"] == "001234"


def test_exchange_protects_formula_like_source_values_and_headers(tmp_path):
    out = tmp_path / "exchange"
    write_excel_exchange({"records": [{"=1+1": "  =HYPERLINK(\"x\")"}]}, "read_records", out)
    with (out / "01_records.csv").open(encoding="utf-8-sig", newline="") as stream:
        rows = list(csv.reader(stream))
    assert rows[0][0] == "'=1+1"
    assert rows[1][0] == "'  =HYPERLINK(\"x\")"


def test_exchange_writes_scalar_metrics_and_multiple_datasets(tmp_path):
    out = tmp_path / "exchange"
    manifest = write_excel_exchange({
        "row_count": 2, "invalid_count": 1,
        "records": [{"row": 1}], "duplicates": [{"row": 2}],
    }, "validate_records", out)
    assert manifest["dataset_count"] == 3
    names = {item["name"] for item in manifest["datasets"]}
    assert names == {"indicadores", "records", "duplicates"}
    assert (out / "_otis_exchange.txt").is_file()


def test_exchange_rejects_existing_output_directory(tmp_path):
    out = tmp_path / "exchange"
    out.mkdir()
    try:
        write_excel_exchange({"records": []}, "read_records", out)
    except FileExistsError:
        pass
    else:
        raise AssertionError("No debe reutilizar silenciosamente una carpeta de intercambio existente")


def test_exchange_exports_primitive_lists_as_one_column(tmp_path):
    out = tmp_path / "exchange"
    write_excel_exchange({"warnings": ["fecha ambigua", "número incompleto"]}, "validate_records", out)
    with (out / "01_warnings.csv").open(encoding="utf-8-sig", newline="") as stream:
        rows = list(csv.DictReader(stream))
    assert [row["Valor"] for row in rows] == ["fecha ambigua", "número incompleto"]
