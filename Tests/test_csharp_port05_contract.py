from pathlib import Path

ROOT = Path(__file__).resolve().parents[1] / "OTIS.Next" / "OTIS.Engine"


def read(name):
    return (ROOT / name).read_text(encoding="utf-8")


def test_common_contacts_is_wired():
    assert '"common_contacts" => ContactAnalysis.CommonContacts' in read("Operations.cs")
    assert (ROOT / "ContactAnalysis.cs").is_file()


def test_relationship_graph_is_wired_and_bounded():
    source = read("Operations.cs")
    graph = read("RelationshipGraph.cs")
    assert '"relationship_graph" => RelationshipGraph.Analyze' in source
    assert "maxEdgeVisits" in graph and "maxRoutes" in graph
    assert "interpretation_note" in graph


def test_compare_and_merge_are_wired():
    source = read("Operations.cs")
    file_ops = read("FileSetOperations.cs")
    assert '"compare_files" => CompareFiles' in source
    assert '"merge_files" => MergeFiles' in source
    assert "exact_match_groups" in file_ops
    assert "exact_repetition_excess" in file_ops


def test_merge_preserves_provenance_without_deduplication():
    source = read("FileSetOperations.cs")
    assert "records, policy" in source
    assert "no elimina ni modifica registros" in source
