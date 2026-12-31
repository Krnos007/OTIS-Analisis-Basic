"""End-to-end smoke coverage for every operation exposed by the Excel Ribbon."""
import csv
from pathlib import Path

import pytest

from Engine.otis_basic import handle


@pytest.fixture
def cdr_files(tmp_path):
    headers = [
        "Número origen", "Número destino", "Fecha", "Hora", "Duración", "Tipo",
        "Antena", "Municipio", "Latitud", "Longitud",
    ]
    rows = [
        ["5351000001", "5351000002", "2026-01-01", "09:30:00", "65", "VOZ", "ANT-01", "Centro", "19.43", "-99.13"],
        ["5351000002", "5351000001", "2026-01-01", "09:45:00", "32", "VOZ", "ANT-01", "Centro", "19.43", "-99.13"],
        ["5351000001", "5351000003", "2026-01-02", "18:05:00", "0", "SMS", "ANT-02", "Norte", "19.50", "-99.10"],
        ["5351000003", "5351000002", "2026-01-02", "18:15:00", "0", "SMS", "ANT-02", "Norte", "19.50", "-99.10"],
    ]
    paths = []
    for name, data in (("a.csv", rows), ("b.csv", rows[:2] + [rows[2]])):
        path = tmp_path / name
        with path.open("w", newline="", encoding="utf-8") as stream:
            writer = csv.writer(stream)
            writer.writerow(headers)
            writer.writerows(data)
        paths.append(path)
    return paths


@pytest.mark.parametrize("operation,options", [
    ("read_records", {}),
    ("validate_records", {}),
    ("summary_cdr", {"subject_number": "5351000001"}),
    ("summary_sms", {"subject_number": "5351000001"}),
    ("summary_locations", {"subject_number": "5351000001"}),
    ("normalize_phones", {}),
    ("deduplicate_exact", {}),
    ("global_search", {"query": "5351000001", "limit": 50}),
    ("separate_communications", {"selected_numbers": ["5351000001", "5351000002"]}),
    ("common_contacts", {"subject_numbers": ["5351000001", "5351000002"]}),
    ("relationship_graph", {"subject_numbers": ["5351000001", "5351000002"], "max_levels": 2}),
    ("compare_locations", {"number_a": "5351000001", "number_b": "5351000002", "window_minutes": 60}),
])
def test_every_ribbon_sheet_operation_exports_working_datasets(cdr_files, tmp_path, operation, options):
    source = cdr_files[0]
    exchange_dir = tmp_path / f"{operation}_exchange"
    response = handle({
        "request_id": f"smoke-{operation}",
        "operation": operation,
        "input": {"path": str(source)},
        "options": {**options, "exchange_dir": str(exchange_dir)},
    })
    assert response["status"] == "ok", response
    assert response["request_id"] == f"smoke-{operation}"
    assert exchange_dir.is_dir()
    csv_files = list(exchange_dir.glob("*.csv"))
    assert csv_files, "La operación debe producir al menos una tabla de trabajo"
    assert (exchange_dir / "_otis_exchange.txt").is_file()


@pytest.mark.parametrize("operation", ["compare_files", "merge_files"])
def test_every_ribbon_file_operation_exports_working_datasets(cdr_files, tmp_path, operation):
    exchange_dir = tmp_path / f"{operation}_exchange"
    response = handle({
        "request_id": f"smoke-{operation}",
        "operation": operation,
        "input": {"paths": [str(p) for p in cdr_files]},
        "options": {"exchange_dir": str(exchange_dir)},
    })
    assert response["status"] == "ok", response
    assert response["request_id"] == f"smoke-{operation}"
    assert exchange_dir.is_dir()
    assert list(exchange_dir.glob("*.csv"))
    assert (exchange_dir / "_otis_exchange.txt").is_file()
