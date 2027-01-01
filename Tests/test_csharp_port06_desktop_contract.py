from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
NEXT = ROOT / "OTIS.Next"


def test_desktop_project_is_windows_self_contained_and_reuses_engine():
    project = (NEXT / "OTIS.Desktop" / "OTIS.Desktop.csproj").read_text(encoding="utf-8")
    assert "net10.0-windows" in project
    assert "<UseWindowsForms>true</UseWindowsForms>" in project
    assert "<SelfContained>true</SelfContained>" in project
    assert "<RuntimeIdentifier>win-x64</RuntimeIdentifier>" in project
    assert "OTIS.Engine.csproj" in project


def test_desktop_exposes_all_current_engine_operations():
    ui = (NEXT / "OTIS.Desktop" / "MainForm.cs").read_text(encoding="utf-8")
    operations = (NEXT / "OTIS.Engine" / "Operations.cs").read_text(encoding="utf-8")
    for operation in (
        "read_records", "global_search", "deduplicate_exact", "summary_cdr",
        "summary_sms", "summary_locations", "compare_locations",
        "separate_communications", "validate_records", "normalize_phones",
        "common_contacts", "relationship_graph", "compare_files", "merge_files",
    ):
        assert f'("{operation}"' in ui or f'new("{operation}"' in ui
        assert f'"{operation}" =>' in operations


def test_desktop_runs_engine_locally_and_exports_json():
    ui = (NEXT / "OTIS.Desktop" / "MainForm.cs").read_text(encoding="utf-8")
    assert "Operations.ExecuteMany(operation, paths, sheet, options)" in ui
    engine = (NEXT / "OTIS.Engine" / "Operations.cs").read_text(encoding="utf-8")
    assert "public static object ExecuteMany(" in engine
    assert "Multiselect = true" in ui
    assert "ConfigureDropTarget" in ui
    assert "Task.Run" in ui
    assert "SaveFileDialog" in ui
    assert "File.WriteAllText" in ui
    assert "HttpClient" not in ui


def test_publish_script_builds_both_cli_and_desktop_executables():
    script = (NEXT / "publicar_windows.ps1").read_text(encoding="utf-8")
    assert "OTIS.Cli\\OTIS.Cli.csproj" in script
    assert "OTIS.Desktop\\OTIS.Desktop.csproj" in script
    assert "--self-contained true" in script
    assert "win-x64" in script
