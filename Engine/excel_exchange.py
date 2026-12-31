"""Export OTIS result datasets as temporary CSV tables for insertion into the active workbook.

This is an Excel data-exchange layer, not a report generator. It never creates an
XLSX workbook and never changes the analyst's source workbook.
"""
from __future__ import annotations

import csv
import json
import re
from pathlib import Path
from typing import Any


def _flatten(value: dict[str, Any], prefix: str = "") -> dict[str, Any]:
    result: dict[str, Any] = {}
    for key, item in value.items():
        name = f"{prefix}.{key}" if prefix else str(key)
        if isinstance(item, dict):
            result.update(_flatten(item, name))
        elif isinstance(item, (list, tuple)):
            result[name] = json.dumps(item, ensure_ascii=False, separators=(",", ":"))
        else:
            result[name] = item
    return result


def _safe_cell(value: Any) -> str:
    if value is None:
        return ""
    if isinstance(value, (dict, list, tuple)):
        text = json.dumps(value, ensure_ascii=False, separators=(",", ":"))
    else:
        text = str(value)
    # Excel may evaluate formula-like text when importing CSV. Keep source data as text.
    if re.match(r"^[\s\x00-\x20]*[=+\-@]", text):
        text = "'" + text
    return text


def _write_table(path: Path, rows: list[dict[str, Any]]) -> int:
    flattened = [_flatten(row) for row in rows]
    headers: list[str] = []
    for row in flattened:
        for key in row:
            if key not in headers:
                headers.append(key)
    if not headers:
        headers = ["Estado"]
        flattened = [{"Estado": "Sin registros"}]
    # UTF-8 BOM helps Excel identify UTF-8 when importing through text query.
    with path.open("w", newline="", encoding="utf-8-sig") as stream:
        writer = csv.writer(stream, lineterminator="\r\n", quoting=csv.QUOTE_MINIMAL)
        writer.writerow([_safe_cell(header) for header in headers])
        for row in flattened:
            writer.writerow([_safe_cell(row.get(header)) for header in headers])
    return len(rows)


def write_excel_exchange(result: Any, operation: str, output_dir: str | Path) -> dict[str, Any]:
    """Write result collections to CSV datasets for import as sheets in the active workbook."""
    folder = Path(output_dir)
    folder.mkdir(parents=True, exist_ok=False)
    datasets: list[dict[str, Any]] = []
    metrics: list[dict[str, Any]] = []

    def add_dataset(name: str, values: list[Any]) -> None:
        filename = re.sub(r"[^A-Za-z0-9_-]", "_", name).strip("_")[:40] or "datos"
        path = folder / f"{len(datasets)+1:02d}_{filename}.csv"
        if values and all(isinstance(item, dict) for item in values):
            rows = values
        else:
            rows = [{"Valor": item} for item in values]
        count = _write_table(path, rows)
        datasets.append({"name": name, "file": path.name, "rows": count})

    def walk(value: Any, prefix: str = "") -> None:
        if isinstance(value, dict):
            for key, item in value.items():
                name = f"{prefix}.{key}" if prefix else str(key)
                if isinstance(item, list):
                    add_dataset(name, item)
                elif isinstance(item, dict):
                    walk(item, name)
                else:
                    metrics.append({"Indicador": name, "Valor": item})
        elif isinstance(value, list):
            add_dataset(prefix or "datos", value)
        else:
            metrics.append({"Indicador": prefix or "resultado", "Valor": value})

    walk(result)
    if metrics:
        path = folder / "00_indicadores.csv"
        count = _write_table(path, metrics)
        datasets.insert(0, {"name": "indicadores", "file": path.name, "rows": count})
    if not datasets:
        path = folder / "00_resultado.csv"
        count = _write_table(path, [{"Resultado": "La operación terminó sin conjuntos tabulares."}])
        datasets.append({"name": "resultado", "file": path.name, "rows": count})

    # A plain manifest makes the exchange auditable and independent of workbook automation.
    manifest = folder / "_otis_exchange.txt"
    with manifest.open("w", encoding="utf-8") as stream:
        stream.write(f"operation\t{operation}\n")
        for item in datasets:
            stream.write(f"dataset\t{item['name']}\t{item['file']}\t{item['rows']}\n")
    return {"directory": str(folder), "datasets": datasets, "dataset_count": len(datasets)}
