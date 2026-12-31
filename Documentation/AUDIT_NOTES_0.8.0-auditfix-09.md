# OTIS Análisis Basic — notas de auditoría auditfix-09

## Alcance
Auditoría incremental basada en `0.8.0-auditfix-08`. Se modificaron `Engine/phone_normalizer.py` y `Engine/deduplicate.py`; se añadieron pruebas en `Tests/test_phone_normalizer.py` y `Tests/test_basic.py`.

## Hallazgos y correcciones

1. **Teléfonos procedentes de celdas numéricas.** Un número almacenado como número en Excel puede haber perdido ceros iniciales antes de llegar al motor. Ahora se añade una advertencia explícita para entradas `int`/`float`. Los floats enteros siguen normalizándose sin el sufijo `.0` para conservar el comportamiento previo.
2. **Dígitos Unicode.** `str.isdigit()` aceptaba caracteres numéricos fuera de ASCII. La entrada telefónica ahora exige `[0-9]` y no transforma dígitos de otros alfabetos.
3. **Prefijo internacional.** Se rechaza la secuencia internacional con cero inicial después de `+` o `00`, además de respetar el límite de 1 a 15 dígitos.
4. **Booleanos.** `True`/`False` se rechazan como valores telefónicos, aunque Python los trate como subtipos de entero.
5. **Deduplicación de tipos desconocidos.** Se elimina la conversión genérica a `str()` que podía producir huellas idénticas para objetos distintos. Los tipos no soportados generan `TypeError` explícito; se evita una clasificación engañosa como duplicado exacto.

## Verificación
- `pytest -q`: 82 passed.
- `python -m unittest discover -s Tests -q`: 56 tests OK.
- `python -m compileall -q Engine Tests`: correcto.

## Limitaciones
Las pruebas se ejecutaron en el entorno Python disponible. No se ejecutaron Excel, VBA, Ribbon, COM ni el instalador en Windows. Tampoco se realizó todavía una prueba de carga masiva. El rechazo de tipos desconocidos en deduplicación puede hacer visibles entradas que antes se aceptaban por conversión textual; es intencional para proteger la exactitud.
