"""JSON-lines request processor for OTIS Análisis Basic 0.1."""
import json, sys, os, tempfile
from datetime import datetime, timezone
from pathlib import Path
from .readers import read_file
from .cdr_statistics import summarize_cdr
from .separate_communications import separate_communications
from .common_contacts import compare_common_contacts
from .relationship_graph import analyze_relationship_graph
from .deduplicate import classify_exact_duplicates
from .serialize import json_safe
from .phone_normalizer import normalize_phone
from .validation import validate_record
from .sms_statistics import summarize_sms
from .location_statistics import summarize_locations, compare_location_observations
from .compare_merge import compare_record_sets, search_records, merge_record_sets
from .excel_exchange import write_excel_exchange

MAX_REQUEST_BYTES = 8 * 1024 * 1024


def _error_code(exc):
    if isinstance(exc, FileNotFoundError) or (type(exc).__name__ == "ReadError" and str(exc).startswith("No existe el archivo:")):
        return "INPUT_NOT_FOUND"
    if type(exc).__name__ == "ReadError":
        return "INVALID_INPUT_FILE"
    if isinstance(exc, PermissionError):
        return "ACCESS_DENIED"
    if isinstance(exc, (ValueError, TypeError, KeyError)):
        return "INVALID_REQUEST"
    if isinstance(exc, OSError):
        return "IO_ERROR"
    return "ENGINE_ERROR"


def _write_diagnostic(request_id, operation, status, error_type=None):
    """Write metadata only; never log phone numbers, paths, rows or payloads."""
    try:
        log_dir = Path(tempfile.gettempdir()) / "OTIS_Analisis_Basic" / "Logs"
        log_dir.mkdir(parents=True, exist_ok=True)
        log_path = log_dir / "engine.log"
        if log_path.exists() and log_path.stat().st_size > 1_000_000:
            backup = log_dir / "engine.previous.log"
            if backup.exists():
                backup.unlink()
            log_path.replace(backup)
        entry = {
            "timestamp": datetime.now(timezone.utc).isoformat(),
            "operation": str(operation or "")[:40],
            "status": status,
        }
        if error_type:
            entry["error_type"] = str(error_type)[:80]
        with log_path.open("a", encoding="utf-8") as stream:
            stream.write(json.dumps(entry, ensure_ascii=False) + "\n")
    except Exception:
        # Diagnostics must never prevent the engine from returning its response.
        pass


def _validate_request(request):
    if not isinstance(request, dict):
        raise ValueError("La solicitud debe ser un objeto JSON.")
    operation = request.get("operation")
    if not isinstance(operation, str) or not operation.strip():
        raise ValueError("Falta una operación válida.")
    request_id = request.get("request_id")
    # bool is a subclass of int in Python, but it is not a useful request ID
    # and accepting it creates surprising correlation values (True/False).
    if request_id is not None and (isinstance(request_id, bool) or not isinstance(request_id, (str, int))):
        raise ValueError("request_id debe ser texto o número entero, no booleano.")
    if request.get("input") is not None and not isinstance(request.get("input"), dict):
        raise ValueError("input debe ser un objeto JSON.")
    if request.get("options") is not None and not isinstance(request.get("options"), dict):
        raise ValueError("options debe ser un objeto JSON.")


def handle(request):
    rid = request.get('request_id') if isinstance(request, dict) else None
    op = request.get('operation') if isinstance(request, dict) else None
    try:
        _validate_request(request)
        op=request.get('operation'); inp=request.get('input') or {}; options=request.get('options') or {}
        path=inp.get('path')
        if op in ('compare_files', 'merge_files'):
            paths = inp.get('paths') or []
            if op == 'compare_files':
                if len(paths) != 2: raise ValueError('compare_files requiere exactamente dos rutas en input.paths.')
                left = list(read_file(paths[0], (options.get('sheets') or [None, None])[0]))
                right = list(read_file(paths[1], (options.get('sheets') or [None, None])[1]))
                result = compare_record_sets(left, right)
            else:
                if not paths: raise ValueError('merge_files requiere al menos una ruta en input.paths.')
                sets = [list(read_file(p)) for p in paths]
                result = merge_record_sets(sets)
            exchange_dir = options.get('exchange_dir')
            if exchange_dir:
                exchange = write_excel_exchange(json_safe(result), op, exchange_dir)
            else:
                exchange = None
            response = {'request_id':rid,'status':'ok','result':json_safe(result)}
            if exchange is not None:
                response['exchange'] = exchange
            _write_diagnostic(rid, op, 'ok')
            return response
        if not path: raise ValueError('Falta input.path.')
        records=list(read_file(path, inp.get('sheet_name'), source_file=options.get('source_file'), source_sheet=options.get('source_sheet')))
        if op=='global_search': result=search_records(records, options.get('query'), options.get('fields'), options.get('limit',1000))
        elif op=='summary_cdr': result=summarize_cdr(records, options.get('subject_number'))
        elif op=='summary_sms': result=summarize_sms(records, options.get('subject_number'))
        elif op=='summary_locations': result=summarize_locations(records, options.get('subject_number'))
        elif op=='compare_locations':
            if not options.get('number_a') or not options.get('number_b'): raise ValueError('Indique options.number_a y options.number_b.')
            result=compare_location_observations(records, options['number_a'], options['number_b'], options.get('window_minutes', 60))
        elif op=='common_contacts':
            result=compare_common_contacts(records, options.get('subject_numbers') or options.get('selected_numbers') or [])
        elif op=='relationship_graph':
            result=analyze_relationship_graph(records, options.get('subject_numbers') or options.get('selected_numbers') or [], options.get('max_levels', 3), options.get('max_routes', 5000), options.get('max_edge_visits', 200000))
        elif op=='separate_communications':
            selected=options.get('selected_numbers') or []
            selected_records=separate_communications(records, selected)
            result={'row_count':len(selected_records),'records':[r.to_dict() for r in selected_records]}
        elif op=='deduplicate_exact':
            kept, duplicates=classify_exact_duplicates(records)
            result={'input_count':len(records),'kept_count':len(kept),'exact_duplicates_count':len(duplicates),'kept_records':[r.to_dict() for r in kept],'duplicate_records':[r.to_dict() for r in duplicates]}
        elif op=='normalize_phones':
            assume_national = bool(options.get('assume_national', False))
            national_country = options.get('national_country')
            fields = options.get('fields') or ['origin', 'destination']
            normalized_rows = []
            for record in records:
                row = {'source_file': record.source_file, 'source_sheet': record.source_sheet, 'source_row': record.source_row, 'phones': {}}
                for field in fields:
                    if field in record.normalized and record.normalized[field] not in (None, ''):
                        row['phones'][field] = normalize_phone(record.normalized[field], national_country=national_country, assume_national=assume_national).to_dict()
                normalized_rows.append(row)
            result = {'row_count': len(records), 'processed_phone_fields': sum(len(x['phones']) for x in normalized_rows), 'records': normalized_rows}
        elif op=='validate_records':
            validations = [validate_record(r) for r in records]
            result = {'row_count': len(records), 'valid_count': sum(1 for x in validations if x['valid']), 'invalid_count': sum(1 for x in validations if not x['valid']), 'records': validations}
        elif op=='read_records': result={'row_count':len(records),'records':[r.to_dict() for r in records]}
        else: raise ValueError(f'Operación no reconocida: {op}')
        exchange_dir = options.get('exchange_dir')
        if exchange_dir:
            exchange = write_excel_exchange(json_safe(result), op, exchange_dir)
        else:
            exchange = None
        response = {'request_id':rid,'status':'ok','result':json_safe(result)}
        if exchange is not None:
            response['exchange'] = exchange
        _write_diagnostic(rid, op, 'ok')
        return response
    except Exception as exc:
        _write_diagnostic(rid, op, 'error', type(exc).__name__)
        return {'request_id':rid,'status':'error','error':{'code':_error_code(exc),'type':type(exc).__name__,'description':str(exc)}}

def main():
    for line in sys.stdin:
        rid = None
        op = None
        try:
            if len(line.encode("utf-8")) > MAX_REQUEST_BYTES:
                raise ValueError("La solicitud supera el límite de 8 MB.")
            request = json.loads(
                line,
                parse_constant=lambda token: (_ for _ in ()).throw(
                    ValueError(f"Constante JSON no permitida: {token}")
                ),
            )
            rid = request.get("request_id") if isinstance(request, dict) else None
            op = request.get("operation") if isinstance(request, dict) else None
            response = handle(request)
        except json.JSONDecodeError as exc:
            response = {'request_id': rid, 'status': 'error', 'error': {'code': 'INVALID_JSON', 'type': type(exc).__name__, 'description': 'La solicitud no contiene JSON válido.'}}
            _write_diagnostic(rid, op, 'error', type(exc).__name__)
        except Exception as exc:
            response = {'request_id': rid, 'status': 'error', 'error': {'code': _error_code(exc), 'type': type(exc).__name__, 'description': str(exc)}}
            _write_diagnostic(rid, op, 'error', type(exc).__name__)
        print(json.dumps(json_safe(response), ensure_ascii=False, allow_nan=False), flush=True)


if __name__=='__main__':
    main()
