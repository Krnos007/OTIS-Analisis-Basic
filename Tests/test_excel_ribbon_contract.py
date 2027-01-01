"""Contracts for Excel-DNA Ribbon wiring and the optional installer task."""

from pathlib import Path
import re


ROOT = Path(__file__).resolve().parents[1]


def test_ribbon_exposes_all_fourteen_engine_operations():
    ribbon = (ROOT / "OTIS.Next" / "OTIS.ExcelAddIn" / "OtisRibbon.cs").read_text(encoding="utf-8")
    operations = [
        "read_records", "summary_cdr", "summary_sms", "summary_locations",
        "compare_locations", "separate_communications", "common_contacts",
        "relationship_graph", "global_search", "compare_files", "merge_files",
        "deduplicate_exact", "normalize_phones", "validate_records",
    ]
    ids = re.findall(r'<button id="(module[^"]+)"', ribbon)
    assert len(ids) == 14
    assert len(set(ids)) == 14
    for operation in operations:
        assert f'=> "{operation}"' in ribbon, f"Falta el mapeo de la operación {operation}"
    assert ribbon.count('onAction="OnLaunchModule"') == 14
    assert '<menu id="menuOtisModules"' in ribbon
    assert "public void OnLaunchModule(IRibbonControl control)" in ribbon


def test_excel_ribbon_uses_excel_dna_custom_ui_entrypoint():
    project = (ROOT / "OTIS.Next" / "OTIS.ExcelAddIn" / "OTIS.ExcelAddIn.csproj").read_text(encoding="utf-8")
    ribbon = (ROOT / "OTIS.Next" / "OTIS.ExcelAddIn" / "OtisRibbon.cs").read_text(encoding="utf-8")
    assert 'PackageReference Include="ExcelDna.AddIn" Version="1.9.0"' in project
    assert "public sealed class OtisRibbon : ExcelRibbon" in ribbon
    assert "public override string GetCustomUI(string ribbonId)" in ribbon
    assert 'xmlns="http://schemas.microsoft.com/office/2009/07/customui"' in ribbon
    assert '[ComVisible(true)]' in ribbon


def test_excel_addin_installer_task_is_selected_by_default_and_registered():
    installer = (ROOT / "installer" / "OTIS.iss").read_text(encoding="utf-8")
    workflow = (ROOT / ".github" / "workflows" / "windows-ci.yml").read_text(encoding="utf-8")
    task = next((line for line in installer.splitlines() if 'Name: "exceladdin";' in line), None)
    assert task, "No existe la tarea opcional del complemento Excel"
    assert "unchecked" not in task.lower(), "El complemento Excel debe venir seleccionado por defecto"
    assert "procedure RegisterExcelAddIn" in installer
    assert "RegWriteStringValue(RootKey, Key, ValueName" in installer
    assert "CurStep = ssDone" in installer
    assert '/TASKS=exceladdin' not in workflow, (
        "La prueba del instalador debe comprobar la selección predeterminada, "
        "no forzar manualmente la tarea Excel"
    )


def test_module_launch_does_not_require_a_saved_supported_workbook():
    ribbon = (ROOT / "OTIS.Next" / "OTIS.ExcelAddIn" / "OtisRibbon.cs").read_text(encoding="utf-8")
    launch = ribbon.split("public void OnLaunchModule(IRibbonControl control)", 1)[1].split("public void OnOpenDesktop", 1)[0]
    assert "GetOptionalActiveWorkbookContext()" in launch
    assert "catch (InvalidOperationException)" in ribbon
    assert "LaunchDesktop(context.Path, context.Sheet, operation)" in launch
    # The explicit 'Analizar libro activo' command remains strict and must not silently drop the workbook.
    analyze = ribbon.split("public void OnAnalyzeActiveWorkbook(IRibbonControl control)", 1)[1].split("public void OnLaunchModule", 1)[0]
    assert "GetActiveWorkbookContext()" in analyze
