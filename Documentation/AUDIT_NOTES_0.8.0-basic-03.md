# OTIS Análisis Basic 0.8.0 — basic-03

Fecha: 27 de diciembre de 2026.

## Base
- `OTIS_Analisis_Basic_0.8.0-basic-02.zip`.
- SHA-256 de origen: `625ac6b351171f3eb8aa77c0dd68a37a8f8994019d8638d050b6ab32c7d306a2`.

## Correcciones
1. `Engine/excel_report.py`: los textos mayores de 32.767 caracteres ya no se recortan sin indicación; se conserva el máximo permitido y se añade una marca visible de truncamiento.
2. `Engine/excel_report.py`: caracteres de control no permitidos por XML 1.0 se reemplazan por U+FFFD para impedir que un carácter aislado haga fallar la generación completa del XLSX.
3. `Tests/test_excel_report_integration.py`: dos pruebas de regresión para límites de celda y caracteres de control.

## Verificación ejecutada en este entorno
- `pytest -q`: 126 passed.
- `python -m unittest discover -s Tests -q`: 64 tests, OK.
- `python -m compileall -q Engine Tests`: correcto.
- Integridad del ZIP: comprobada después de empaquetar.

## Limitaciones
- No se dispone de Excel para Windows en este entorno. No se afirma compilación ni ejecución real de VBA/Ribbon.
- La entrega es un paquete de fuentes con instrucciones de instalación; no es un XLAM firmado ni certificado.
- La sustitución U+FFFD permite generar el informe, pero el carácter original no representable en XML no puede conservarse literalmente en una celda XLSX.
- Los valores que exceden el límite de celda siguen sujetos al máximo de Excel; ahora la pérdida parcial queda señalada dentro de la celda.
