"""Core data models for OTIS Análisis Basic 0.1."""
from dataclasses import dataclass, asdict
from typing import Any, Dict, List, Optional

@dataclass
class SourceRecord:
    values: Dict[str, Any]
    source_file: str
    source_sheet: Optional[str]
    source_row: int
    original_headers: List[str]
    normalized: Dict[str, Any]

    def to_dict(self):
        return asdict(self)
