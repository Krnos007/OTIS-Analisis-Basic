# OTIS Análisis Basic — auditfix-10

## Alcance
Auditoría de ambigüedad semántica de encabezados durante importación CSV/XLSX y prueba de estrés del flujo de lectura + estadísticas CDR.

## Hallazgo corregido
`map_headers` conserva la primera columna que coincide con un campo normalizado. Si un archivo contiene, por ejemplo, `Origen` y `Origin`, el motor podía seleccionar una y dejar la otra fuera de la vista semántica sin advertencia. Esto podía producir análisis incompletos aunque los valores originales permanecieran en `SourceRecord.values`.

## Cambio
La lectura ahora comprueba los encabezados antes de construir registros. Si nombres de encabezado distintos se asignan al mismo campo semántico, lanza `ReadError` con el campo y los nombres conflictivos. Los duplicados que solo difieren en mayúsculas/minúsculas (como `Origen` y `ORIGEN`) siguen preservándose para compatibilidad con las operaciones de comparación que conservan pares encabezado/valor.

## Pruebas
- `pytest -q`: 84 passed.
- `python -m unittest discover -s Tests -q`: 58 tests OK.
- `python -m compileall -q Engine Tests`: correcto.
- Estrés sintético: 100.000 registros CSV, lectura y resumen CDR completos; 2.000 números únicos; 8.946.000 segundos agregados. Tiempo medido en este entorno: lectura 2,246 s; estadísticas 1,063 s.

## Limitaciones
La prueba de estrés se realizó con datos sintéticos y una máquina/entorno concreto; no constituye garantía de rendimiento en otros equipos ni de lectura de archivos reales de operadores. No se ejecutaron Excel, VBA ni Ribbon en Windows.
