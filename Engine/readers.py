"""CSV/XLSX readers with source-row provenance. Hidden worksheets are skipped."""
import csv
import io
from pathlib import Path
from typing import Iterator
from .models import SourceRecord
from .normalize import map_headers

class ReadError(Exception):
    pass


def _detect_delimiter(header_line: str) -> str:
    """Choose the delimiter producing the most header fields outside quotes.

    Parsing each candidate is safer than counting raw punctuation: commas or
    semicolons inside quoted header names are data, not delimiters.
    """
    candidates = (',', ';', '\t', '|')
    scores = {}
    for delimiter in candidates:
        try:
            fields = next(csv.reader([header_line], delimiter=delimiter, strict=True))
            scores[delimiter] = len(fields)
        except (csv.Error, StopIteration):
            scores[delimiter] = 0
    best = max(scores.values(), default=0)
    if best <= 1:
        return ','
    # Stable preference for common delimiters when a malformed/ambiguous
    # header produces a tie.
    return next(d for d in candidates if scores[d] == best)



def _row_values(headers, row):
    """Build a lossless dict even when source headers are duplicated or rows are wide.

    The first occurrence keeps its original header. Later occurrences receive a
    deterministic suffix; unnamed overflow cells receive explicit synthetic names.
    original_headers remains the authoritative positional header list.
    """
    values = {}
    for index, value in enumerate(row):
        base = headers[index] if index < len(headers) else f'__extra_column_{index - len(headers) + 1}'
        key = base
        suffix = 2
        while key in values:
            key = f'{base}#{suffix}'
            suffix += 1
        values[key] = value
    # Preserve absent trailing cells as None, including duplicate header names.
    for index, header in enumerate(headers):
        if index >= len(row):
            key = header
            suffix = 2
            while key in values:
                key = f'{header}#{suffix}'
                suffix += 1
            values[key] = None
    return values



def _checked_header_mapping(headers):
    """Reject ambiguous semantic headers instead of silently selecting one."""
    mapping = map_headers(headers)
    # map_headers currently keeps the first alias; independently detect every
    # source header that resolves to an already-used semantic field.
    from .normalize import clean_header, ALIASES
    alias_to_field = {clean_header(alias): field for field, aliases in ALIASES.items() for alias in aliases}
    seen = {}
    for header in headers:
        field = alias_to_field.get(clean_header(header))
        if field is None:
            continue
        seen.setdefault(field, []).append(str(header))
    collisions = {field: names for field, names in seen.items() if len({clean_header(name) for name in names}) > 1}
    if collisions:
        details = '; '.join(f"{field}: {', '.join(names)}" for field, names in sorted(collisions.items()))
        raise ReadError(f'Encabezados ambiguos: varias columnas representan el mismo campo ({details}). Renombre o elimine las columnas duplicadas.')
    return mapping


EXCEL_SOURCE_ROW_HEADER = "__OTIS_SOURCE_ROW__"


def _csv_rows(path, source_file=None, source_sheet=None):
    raw = Path(path).read_bytes()
    try:
        text = raw.decode('utf-8-sig')
    except UnicodeDecodeError:
        try:
            text = raw.decode('cp1252')
        except UnicodeDecodeError as exc:
            raise ReadError('Codificación CSV no reconocida; use UTF-8 o Windows-1252.') from exc

    lines = text.splitlines()
    if not lines:
        return
    delimiter = _detect_delimiter(lines[0])
    reader = csv.reader(io.StringIO(text, newline=None), delimiter=delimiter, strict=True)
    try:
        headers = [str(x) for x in next(reader)]
    except StopIteration:
        return
    except csv.Error as exc:
        raise ReadError(f'Encabezado CSV inválido: {exc}') from exc

    marker_indexes = [i for i, header in enumerate(headers) if header == EXCEL_SOURCE_ROW_HEADER]
    if len(marker_indexes) > 1:
        raise ReadError(f"El archivo contiene más de una columna reservada {EXCEL_SOURCE_ROW_HEADER}.")
    marker_index = marker_indexes[0] if marker_indexes else None
    data_headers = [h for i, h in enumerate(headers) if i != marker_index]
    mapping = _checked_header_mapping(data_headers)
    previous_end_line = reader.line_num
    try:
        for row in reader:
            # Default CSV provenance is the physical starting line, including
            # quoted multiline fields. Excel exchange files can carry an exact
            # worksheet-row marker, which takes precedence.
            source_row = previous_end_line + 1
            previous_end_line = reader.line_num
            marker_value = None
            if marker_index is not None:
                marker_value = row[marker_index] if marker_index < len(row) else None
                row = [value for i, value in enumerate(row) if i != marker_index]
            if not any(str(x).strip() for x in row):
                continue
            if marker_index is not None and str(marker_value or "").strip():
                try:
                    numeric_marker = float(str(marker_value).strip())
                    if not numeric_marker.is_integer() or numeric_marker < 1:
                        raise ValueError
                    source_row = int(numeric_marker)
                except (TypeError, ValueError):
                    raise ReadError(f"Número de fila Excel inválido en {EXCEL_SOURCE_ROW_HEADER}: {marker_value!r}.")
            values = _row_values(data_headers, row)
            normalized = {key: values.get(header) for key, header in mapping.items()}
            yield SourceRecord(values, str(source_file or Path(path).resolve()), source_sheet, source_row, data_headers, normalized)
    except csv.Error as exc:
        raise ReadError(f'CSV inválido cerca de la línea física {reader.line_num}: {exc}') from exc


def read_file(path, sheet_name=None, source_file=None, source_sheet=None) -> Iterator[SourceRecord]:
    p = Path(path)
    if not p.is_file():
        raise ReadError(f'No existe el archivo: {p}')
    ext = p.suffix.lower()
    if ext == '.csv':
        yield from _csv_rows(p, source_file=source_file, source_sheet=source_sheet)
        return
    if ext in ('.xlsx', '.xlsm'):
        try:
            from openpyxl import load_workbook
        except ImportError as exc:
            raise ReadError('Falta dependencia openpyxl para leer XLSX.') from exc
        # Read cached results and formulas side-by-side. Some workbooks have
        # formulas without a cached result; data_only=True alone turns those
        # cells into None, silently losing the source expression.
        wb_values = load_workbook(p, read_only=True, data_only=True)
        wb_formulas = load_workbook(p, read_only=True, data_only=False)
        try:
            if sheet_name:
                if sheet_name not in wb_values.sheetnames:
                    raise ReadError(f'No existe la hoja solicitada: {sheet_name}')
                sheet_names = [sheet_name]
            else:
                sheet_names = [ws.title for ws in wb_values.worksheets if ws.sheet_state == 'visible']
            for name in sheet_names:
                ws_values, ws_formulas = wb_values[name], wb_formulas[name]
                values_iter = ws_values.iter_rows()
                formulas_iter = ws_formulas.iter_rows()
                first_values = next(values_iter, ())
                first_formulas = next(formulas_iter, ())
                header_cells = [v.value if v.value is not None else f.value for v, f in zip(first_values, first_formulas)]
                headers = [str(x) if x is not None else '' for x in header_cells]
                mapping = _checked_header_mapping(headers)
                for idx, (value_cells, formula_cells) in enumerate(zip(values_iter, formulas_iter), start=2):
                    row = []
                    for cached, formula in zip(value_cells, formula_cells):
                        value = cached.value
                        if value is None and formula.data_type == 'f':
                            value = formula.value
                        row.append(value)
                    if not any(x is not None and str(x).strip() for x in row):
                        continue
                    values = _row_values(headers, row)
                    normalized = {key: values.get(header) for key, header in mapping.items()}
                    yield SourceRecord(values, str(p.resolve()), ws_values.title, idx, headers, normalized)
        finally:
            wb_values.close()
            wb_formulas.close()
        return
    raise ReadError(f'Formato no admitido: {ext}. Use CSV, XLSX o XLSM.')
