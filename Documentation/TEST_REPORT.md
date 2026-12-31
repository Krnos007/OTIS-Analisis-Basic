# Verificación técnica — OTIS Análisis Basic 0.8.0-basic-05

- pytest: 125 passed.
- unittest: 64 passed.
- `compileall Engine`: correcto.
- Ribbon XML: validado con parser XML.
- Callbacks: 14/14 procedimientos públicos VBA encontrados.
- Intercambio: se prueban exportación de conjuntos CSV, encabezados y valores tipo fórmula, estructuras anidadas, listas primitivas y preservación de identificadores con ceros iniciales.
- VBA: comprobación estática de inserción en `ActiveWorkbook`, ausencia de apertura de libros de informes y limpieza de hojas parcialmente importadas ante error.

**Limitación:** estas pruebas no ejecutan Excel/VBA. La importación de CSV mediante `QueryTables`, el formato de celdas, Ribbon y el ciclo de vida del complemento requieren validación en Excel de escritorio para Windows.

## Basic-06 — 27 de diciembre de 2026
- pytest: 128 passed.
- unittest: 64 tests, OK.
- compileall Engine Tests: correcto.
- Ribbon XML: parseado correctamente.
- Callbacks Ribbon: 14 callbacks, 14 procedimientos públicos encontrados.
- Integración de procedencia: verificada con CSV sintético, salto de línea y fila original no consecutiva.
- Prueba de protocolo: `read_records` devuelve ruta de libro, hoja y fila original mediante metadatos de intercambio.
- Excel/VBA real: no ejecutado en este entorno; no se certifica todavía funcionamiento en escritorio Windows.
