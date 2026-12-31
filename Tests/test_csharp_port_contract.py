from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CS = ROOT / "OTIS.Next" / "OTIS.Engine"


def test_phone_normalization_is_routed_through_json_operation():
    source = (CS / "Operations.cs").read_text(encoding="utf-8")
    assert '"normalize_phones" => NormalizePhones(records, options)' in source
    assert "PhoneNormalization.Normalize(value, nationalCountry, assumeNational)" in source


def test_validation_is_routed_through_json_operation():
    source = (CS / "Operations.cs").read_text(encoding="utf-8")
    assert '"validate_records" => RecordValidation.Validate(records)' in source


def test_phone_normalizer_does_not_guess_national_country():
    source = (CS / "PhoneNormalization.cs").read_text(encoding="utf-8")
    assert '"digits_only_unassigned"' in source
    assert "assumeNational && !string.IsNullOrWhiteSpace(nationalCountry)" in source


def test_new_operations_preserve_source_row_provenance():
    source = (CS / "Operations.cs").read_text(encoding="utf-8")
    validation = (CS / "RecordValidation.cs").read_text(encoding="utf-8")
    assert "source_row = record.SourceRow" in source
    assert "source_row = record.SourceRow" in validation


def test_location_statistics_operations_are_routed_and_keep_provenance():
    operations = (CS / "Operations.cs").read_text(encoding="utf-8")
    locations = (CS / "LocationStatistics.cs").read_text(encoding="utf-8")
    assert '"summary_locations" => LocationStatistics.Summarize' in operations
    assert '"compare_locations" => LocationStatistics.Compare' in operations
    assert "source_row = a.Record.SourceRow" in locations
    assert "source_row = b.Record.SourceRow" in locations
    assert "no demuestra presencia física" in locations


def test_separate_communications_operation_is_routed_and_sorted():
    operations = (CS / "Operations.cs").read_text(encoding="utf-8")
    selection = (CS / "CommunicationSelection.cs").read_text(encoding="utf-8")
    assert '"separate_communications" => CommunicationSelection.Separate' in operations
    assert "selected.Count < 2" in selection
    assert ".ThenBy(x => x.SourceRow)" in selection
    assert "SourceFile" in selection and "SourceSheet" in selection
