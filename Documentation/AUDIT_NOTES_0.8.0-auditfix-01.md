# OTIS Análisis Basic — Notas de auditoría incremental

Base inspeccionada: `OTIS_Analisis_Basic_0.8.0.zip`.

## Hallazgos corregidos

1. `Engine.compare_merge.search_records` marcaba `truncated=True` cuando el número de coincidencias era exactamente igual al límite, aunque no se hubiera truncado nada. Ahora cuenta el total real y devuelve `total_match_count`.
2. `compare_record_sets` exponía `row_content` como diccionario. Cuando dos encabezados distintos se normalizaban al mismo texto, el diccionario podía colapsar una de las columnas en la representación informativa. Se añade `row_content_pairs`, que conserva todas las parejas encabezado/valor sin eliminar el campo anterior.

## Hallazgos que requieren una fase posterior

- La tabla de prefijos telefónicos internacionales debe revisarse contra una fuente oficial y versionada; la ausencia de un prefijo no debe interpretarse como prueba de que el número sea inválido.
- Las celdas numéricas de Excel pueden haber perdido ceros iniciales antes de que OTIS las lea. El motor debe advertirlo cuando el origen permita detectar el tipo numérico, no inventar dígitos.
- `separate_communications` actualmente selecciona registros donde origen y destino están ambos en el conjunto elegido. Es una modalidad de comunicaciones internas del conjunto, no la modalidad más amplia “cualquier extremo coincide”. La interfaz debe nombrar claramente la modalidad o exponer ambas.
- Las pruebas Python no validan el comportamiento de Excel, VBA, Ribbon ni procesos en Windows.

## Verificaciones realizadas

- Integridad del ZIP base: correcta.
- Pytest después de cambios: 55 aprobadas.
- Unittest: 35 aprobadas.
- `compileall`: correcto.
- Excel/VBA Windows: no ejecutado.
