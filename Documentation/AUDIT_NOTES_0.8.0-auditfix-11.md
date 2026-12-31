# OTIS Análisis Basic — auditfix-11

## Alcance
Auditoría de ambigüedad temporal y validación estricta de tipos en duraciones y parámetros de comparación de antenas.

## Hallazgos y cambios

1. **Fechas regionales ambiguas.** La función `parse_datetime` probaba primero `DD/MM/YYYY`, lo que podía interpretar `01/02/2026` como 1 de febrero aunque el archivo usara `MM/DD/YYYY`. Ahora identifica fechas con ambos componentes entre 1 y 12 y devuelve `None` si las dos interpretaciones son válidas y distintas. Así no se inventa una convención regional. Las fechas no ambiguas `13/02/2026` y `02/13/2026` continúan siendo interpretables.
2. **Fechas estadounidenses sin hora.** Se añadió el formato `MM/DD/YYYY` date-only, que faltaba en la lista de formatos explícitos.
3. **Duraciones booleanas.** `True` y `False` ya no se convierten en 1 y 0 segundos.
4. **Ventana de comparación booleana.** `compare_location_observations` rechaza valores booleanos como ventana temporal, aunque `bool` sea subtipo de `int` en Python.

## Pruebas
- `pytest -q`: 88 passed.
- `python -m unittest discover -s Tests -q`: 62 tests OK.
- `python -m compileall -q Engine Tests`: correcto.

## Limitaciones
No se ejecutó Excel, VBA ni Ribbon en Windows. No se certifica compatibilidad de instalación ni se ejecutaron pruebas con archivos reales de operadores. Las fechas ambiguas ahora requieren que el origen se normalice o documente antes del análisis.
