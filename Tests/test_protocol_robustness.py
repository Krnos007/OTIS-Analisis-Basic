import json
import subprocess
import sys
import tempfile
from pathlib import Path

import pytest

from Engine.otis_basic import handle

ROOT = Path(__file__).resolve().parents[1]


def test_request_contract_rejects_non_object():
    response = handle(None)
    assert response["status"] == "error"
    assert response["error"]["code"] == "INVALID_REQUEST"


def test_request_contract_rejects_invalid_options_type():
    response = handle({"request_id": "qa-1", "operation": "read_records", "input": {"path": "x.csv"}, "options": []})
    assert response["status"] == "error"
    assert response["request_id"] == "qa-1"
    assert response["error"]["code"] == "INVALID_REQUEST"


def test_missing_input_file_returns_typed_error():
    response = handle({"request_id": "qa-2", "operation": "read_records", "input": {"path": str(ROOT / "does-not-exist.csv")}})
    assert response["status"] == "error"
    assert response["error"]["code"] == "INPUT_NOT_FOUND"


def test_json_lines_protocol_handles_valid_and_invalid_json():
    command = [sys.executable, "-m", "Engine.otis_basic"]
    payload = json.dumps({"request_id": "protocol-1", "operation": "read_records", "input": {"path": str(ROOT / "Examples" / "sample_cdr.csv")}})
    proc = subprocess.run(command, input=payload + "\n{invalid-json}\n", text=True, capture_output=True, cwd=ROOT, check=True)
    lines = proc.stdout.strip().splitlines()
    assert len(lines) == 2
    first, second = map(json.loads, lines)
    assert first["request_id"] == "protocol-1" and first["status"] == "ok"
    assert second["status"] == "error" and second["error"]["code"] == "INVALID_JSON"


def test_diagnostic_log_does_not_store_payload_or_phone_number():
    log = Path(tempfile.gettempdir()) / "OTIS_Analisis_Basic" / "Logs" / "engine.log"
    before = log.read_text(encoding="utf-8") if log.exists() else ""
    secret_number = "+1-202-555-0199"
    handle({"request_id": "privacy-qa", "operation": "unknown-op", "input": {"path": str(ROOT / "Examples" / "sample_cdr.csv")}, "options": {"subject_number": secret_number}})
    after = log.read_text(encoding="utf-8")
    added = after[len(before):]
    assert "privacy-qa" not in added
    assert secret_number not in added
    assert str(ROOT) not in added


def test_json_safe_handles_special_values_without_nonstandard_json():
    from datetime import date, datetime, time, timedelta
    from decimal import Decimal
    import math
    from Engine.serialize import json_safe

    value = {
        "nan": float("nan"),
        "positive_inf": float("inf"),
        "negative_inf": float("-inf"),
        "decimal": Decimal("1234567890.123456789"),
        "date": date(2026, 12, 26),
        "datetime": datetime(2026, 12, 26, 10, 30),
        "time": time(10, 30),
        "duration": timedelta(seconds=1.25),
    }
    safe = json_safe(value)
    encoded = json.dumps(safe, allow_nan=False)
    decoded = json.loads(encoded)
    assert decoded["nan"] is None
    assert decoded["positive_inf"] is None
    assert decoded["negative_inf"] is None
    assert decoded["decimal"] == "1234567890.123456789"
    assert decoded["date"] == "2026-12-26"
    assert decoded["datetime"] == "2026-12-26T10:30:00"
    assert decoded["time"] == "10:30:00"
    assert decoded["duration"] == 1.25


def test_json_safe_rejects_unknown_object_types():
    from Engine.serialize import json_safe
    with pytest.raises(TypeError, match="Tipo no serializable"):
        json_safe(object())


def test_json_lines_protocol_rejects_nonstandard_nan_constant():
    command = [sys.executable, "-m", "Engine.otis_basic"]
    proc = subprocess.run(command, input='{"operation":"read_records","input":{"path":"x"},"value":NaN}\n',
                          text=True, capture_output=True, cwd=ROOT, check=True)
    response = json.loads(proc.stdout.strip())
    assert response["status"] == "error"
    assert response["error"]["code"] == "INVALID_REQUEST"


def test_json_safe_decimal_non_finite_values_become_null():
    from decimal import Decimal
    from Engine.serialize import json_safe

    safe = json_safe({
        "nan": Decimal("NaN"),
        "positive_inf": Decimal("Infinity"),
        "negative_inf": Decimal("-Infinity"),
        "finite": Decimal("0.0000000000000000001234"),
    })
    assert safe == {
        "nan": None,
        "positive_inf": None,
        "negative_inf": None,
        "finite": "1.234E-19",
    }
    json.dumps(safe, allow_nan=False)


def test_json_safe_rejects_dictionary_keys_that_collapse_to_same_json_key():
    from Engine.serialize import json_safe

    with pytest.raises(ValueError, match="colisionan"):
        json_safe({1: "integer", "1": "text"})


def test_request_contract_rejects_boolean_request_id():
    response = handle({
        "request_id": True,
        "operation": "read_records",
        "input": {"path": str(ROOT / "Examples" / "sample_cdr.csv")},
    })
    assert response["status"] == "error"
    assert response["error"]["code"] == "INVALID_REQUEST"
