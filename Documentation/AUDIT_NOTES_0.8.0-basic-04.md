# OTIS Análisis Basic 0.8.0 — basic-04

Fecha: 27 de diciembre de 2026.

## Base
- `OTIS_Analisis_Basic_0.8.0-basic-03.zip`.
- SHA-256 de origen: `1cf3650f372d25098a85f74b933f95636e49c0e20ead9aca27bc4e049144b0fc`.

## Hallazgos y correcciones
1. `Engine/excel_report.py`: la protección contra fórmulas en celdas ahora detecta prefijos `=`, `+`, `-` y `@` incluso cuando están precedidos por espacios o caracteres de control.
2. `Engine/excel_report.py`: los encabezados procedentes de archivos de entrada ahora pasan por la misma sanitización que los valores de las celdas, evitando que un encabezado malicioso sea interpretado como fórmula por Excel.
3. `Tests/test_excel_report_integration.py`: dos pruebas de regresión verifican valores con espacios iniciales y encabezados que parecen fórmulas.

## Verificación ejecutada en este entorno
- `pytest -q`: 128 passed.
- `python -m unittest discover -s Tests -p 'test_*.py' -q`: 64 tests, OK.
- `python -m compileall -q Engine Tests`: correcto.
- XML Ribbon: parseado correctamente.
- Callbacks Ribbon: 14 detectados; 14 procedimientos públicos VBA correspondientes; ninguno ausente.
- Integridad ZIP: comprobada después de empaquetar.

## Limitaciones
- No se dispone de Microsoft Excel para Windows en este entorno. No se afirma compilación ni ejecución real de VBA/Ribbon.
- La entrega es un paquete de fuentes e instrucciones, no un XLAM compilado ni firmado.
- Las pruebas automatizadas de callbacks comprueban la correspondencia nominal, no la ejecución real del código VBA.
