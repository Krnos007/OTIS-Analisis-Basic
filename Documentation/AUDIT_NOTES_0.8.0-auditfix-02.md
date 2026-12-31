# OTIS Análisis Basic — Auditoría incremental 02

Base: `0.8.0-auditfix-01` (derivada del ZIP original 0.8.0).

## Hallazgos corregidos

1. **Detección CSV por conteo bruto:** contar puntuación en la primera línea confundía delimitadores que aparecían dentro de encabezados entrecomillados. Ahora se prueban candidatos mediante el parser CSV y se selecciona el que produce más campos.
2. **Estado global del módulo `csv`:** asignar `delimiter` a `csv.excel` modificaba un atributo compartido de la clase dialecto. Ahora se pasa el delimitador directamente al lector; no se altera el dialecto global.
3. **Procedencia de registros multilínea:** el índice lógico del iterador no coincide necesariamente con el número físico de línea. Ahora se utiliza `reader.line_num` para conservar la línea física inicial del registro.
4. **Errores CSV:** los errores de sintaxis se envuelven en `ReadError` con información de línea para que el llamador pueda gestionarlos uniformemente.
5. **Colisiones de tipos en deduplicación:** la conversión indiscriminada de valores a `str` hacía que `1`, `"1"` y `True` pudieran producir huellas iguales. La huella ahora codifica explícitamente el tipo y valor de cada clave y celda.

## Compatibilidad

- Se conserva la firma pública de `read_file` y `classify_exact_duplicates`.
- Se mantiene la estructura `SourceRecord`.
- La deduplicación sigue siendo exacta; no se aplica normalización de números telefónicos, fechas ni espacios, para evitar fusionar registros que sólo parecen equivalentes.
- Los encabezados CSV se esperan en una sola línea física. Los campos de datos sí pueden contener saltos de línea entrecomillados.

## Verificaciones

- ZIP base previo: integridad correcta.
- Pytest: 59 aprobadas.
- Unittest: 39 aprobadas.
- `compileall`: correcto.
- Excel/VBA/Ribbon en Windows: no ejecutado.
