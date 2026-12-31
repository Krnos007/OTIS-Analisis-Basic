# OTIS Análisis Basic — auditfix-06

## Alcance

Auditoría del límite entre el motor Python y el protocolo JSON-lines. Base: `0.8.0-auditfix-05`. La ronda anterior se conserva sin sobrescribir.

## Hallazgos y correcciones

1. **Valores numéricos no finitos.** Python permite `json.dumps` de `NaN` e infinitos por defecto, aunque esos tokens no forman parte del estándar JSON. Ahora se convierten en `null` y la serialización final usa `allow_nan=False`.
2. **Tipos Python especiales.** La conversión anterior solo contemplaba fechas y contenedores. Ahora admite `datetime`, `date`, `time`, `timedelta` y `Decimal` de manera explícita. `Decimal` se representa como texto para preservar todos sus dígitos; `timedelta`, como segundos totales.
3. **Objetos desconocidos.** Se rechazan explícitamente con `TypeError`, en vez de propagarse hasta una serialización ambigua o fallar más tarde sin contexto.
4. **Solicitudes JSON no estándar.** El protocolo ahora rechaza `NaN`, `Infinity` y `-Infinity` durante el análisis de solicitudes.

## Pruebas incorporadas

- Serialización estricta de valores no finitos, Decimal, fecha, fecha-hora, hora y duración.
- Rechazo explícito de objetos no soportados.
- Rechazo de constantes no estándar en JSON-lines.

## Validación ejecutada

- `pytest -q`: 72 passed.
- `python -m unittest discover -s Tests -q`: 49 tests OK.
- `python -m compileall -q Engine Tests`: correcto.

## Limitaciones pendientes

- No se ha ejecutado VBA/Ribbon en Excel para Windows.
- El puente VBA aún utiliza `WScript.Shell.Run` con espera síncrona sin timeout; requiere una siguiente ronda específica para evitar bloqueos prolongados.
- Debe evaluarse el manejo de archivos grandes, cancelación, limpieza de temporales ante cierre forzado y seguridad de rutas.
