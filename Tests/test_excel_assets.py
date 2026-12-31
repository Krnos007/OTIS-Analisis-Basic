from pathlib import Path
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]


def test_ribbon_xml_is_well_formed():
    ET.parse(ROOT / "Excel" / "Ribbon" / "customUI14.xml")


def test_ribbon_callbacks_exist_in_vba_modules():
    ribbon = (ROOT / "Excel" / "Ribbon" / "customUI14.xml").read_text(encoding="utf-8")
    main = (ROOT / "Excel" / "VBA" / "modOTISMain.bas").read_text(encoding="cp1252")
    for callback in ("OTIS_LeerHoja", "OTIS_ValidarDatos", "OTIS_ResumenCDR", "OTIS_SepararComunicaciones"):
        assert f'onAction="{callback}"' in ribbon
        assert f"Public Sub {callback}" in main


def test_bridge_targets_active_workbook_and_preserves_source():
    bridge = (ROOT / "Excel" / "VBA" / "modOTISBridge.bas").read_text(encoding="cp1252")
    main = (ROOT / "Excel" / "VBA" / "modOTISMain.bas").read_text(encoding="cp1252")
    assert "OTIS_ExportActiveSheetCsv" in main
    assert "OTIS_RunEngine" in main
    assert "OTIS_ImportExchange exchangeDir" in main
    assert "ActiveWorkbook.Worksheets.Add" in main
    assert "ImportFailure:" in main
    assert "For Each addedSheet In addedSheets" in main
    assert "Application.Workbooks.Open" not in main
    assert "OTIS_ShowJsonResponse" not in bridge


def test_vba_uses_user_temp_and_unique_run_files():
    bridge = (ROOT / "Excel" / "VBA" / "modOTISBridge.bas").read_text(encoding="cp1252")
    assert 'Environ$("TEMP")' in bridge
    assert '"request_" & token & ".json"' in bridge
    assert '"response_" & token & ".json"' in bridge
    assert '"active_sheet_" & OTIS_NewRunToken()' in bridge
    assert '"request.json"' not in bridge
    assert '"response.json"' not in bridge


def test_vba_checks_response_correlation_id():
    main = (ROOT / "Excel" / "VBA" / "modOTISMain.bas").read_text(encoding="cp1252")
    assert '"request_id"' in main
    assert 'no corresponde a la solicitud enviada' in main


def test_all_primary_ribbon_callbacks_are_implemented():
    ribbon = (ROOT / "Excel" / "Ribbon" / "customUI14.xml").read_text(encoding="utf-8")
    main = (ROOT / "Excel" / "VBA" / "modOTISMain.bas").read_text(encoding="cp1252")
    import re
    callbacks = re.findall(r'onAction="([A-Za-z0-9_]+)"', ribbon)
    assert callbacks
    for callback in callbacks:
        assert re.search(r"Public Sub\s+" + re.escape(callback) + r"\s*\(", main), callback


def test_vba_inserts_working_datasets_into_active_workbook_and_supports_primary_operations():
    main = (ROOT / "Excel" / "VBA" / "modOTISMain.bas").read_text(encoding="cp1252")
    for operation in (
        "read_records", "validate_records", "summary_cdr", "summary_sms",
        "summary_locations", "normalize_phones", "deduplicate_exact",
        "global_search", "separate_communications", "common_contacts",
        "relationship_graph", "compare_locations", "compare_files", "merge_files",
    ):
        assert operation in main
    assert "exchange_dir" in main
    assert "OTIS_ImportExchange" in main
    assert "OTIS_OpenReport" not in main
    assert "Application.Workbooks.Open" not in main


def test_vba_csv_export_uses_cell_values_and_streams_output():
    bridge = (ROOT / "Excel" / "VBA" / "modOTISBridge.bas").read_text(encoding="cp1252")
    assert "used.Cells(rowIndex, colIndex).Value" in bridge
    assert "stream.WriteText line & vbCrLf" in bridge
    assert "Application.International(3)" in bridge
    assert "OTIS_CsvField" in bridge


def test_vba_preserves_original_excel_source_location_metadata():
    bridge = (ROOT / "Excel" / "VBA" / "modOTISBridge.bas").read_text(encoding="cp1252")
    main = (ROOT / "Excel" / "VBA" / "modOTISMain.bas").read_text(encoding="cp1252")
    assert "__OTIS_SOURCE_ROW__" in bridge
    assert "used.Row + rowIndex - 1" in bridge
    assert "ActiveWorkbook.FullName" in main
    assert "ActiveSheet.Name" in main
    assert "OTIS_AddSourceContext" in main


def test_vba_imports_all_excel_columns_as_text_and_does_not_echo_engine_payload():
    main = (ROOT / "Excel" / "VBA" / "modOTISMain.bas").read_text(encoding="cp1252")
    assert "OTIS_AllTextFieldInfo(16384)" in main
    assert "El motor rechazó la operación. Revise los parámetros y el archivo de origen." in main
    assert '" & responseJson' not in main
