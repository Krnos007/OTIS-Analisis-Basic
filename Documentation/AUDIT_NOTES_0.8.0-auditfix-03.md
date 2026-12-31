# Notas de auditoría — auditfix-03

## Importación CSV/XLSX

`SourceRecord.values` es un diccionario y no puede representar dos claves idénticas. La implementación anterior sobrescribía silenciosamente el valor anterior al construir el diccionario con encabezados repetidos. Ahora se conserva la primera clave sin cambios y se asignan sufijos `#2`, `#3`, etc. a las siguientes apariciones. La lista `original_headers` no se altera y sigue reflejando exactamente los encabezados de origen, incluidas sus repeticiones.

Las filas que contienen más celdas que encabezados ya no pierden las celdas finales: se incorporan como `__extra_column_1`, `__extra_column_2`, etc. Esto hace visible la anomalía para búsqueda, comparación y revisión posterior. Los nombres sintéticos se desambiguan si colisionan con una clave ya presente.

La normalización semántica de encabezados sigue seleccionando la primera columna reconocida para cada campo normalizado. No se fusionan automáticamente columnas repetidas ni se supone cuál de ellas es correcta; las columnas adicionales quedan preservadas en `values` para inspección.

## Estadísticas CDR

Una fila cuyo origen y destino son el mismo número representa dos roles de extremo, pero un único registro/evento. Antes, el contacto podía acumular dos eventos y duplicar la duración. Ahora el contacto acumula un evento y una duración, mientras que sus contadores de rol entrante y saliente reflejan ambos extremos. Si ese número es el objetivo, las métricas entrante y saliente del objetivo incrementan ambas en uno.

## Límites pendientes

- Las pruebas XLSX usan `openpyxl` local; no validan Excel de escritorio ni macros.
- La lectura XLSX de auditfix-04 consulta valores cacheados y fórmulas; conserva como texto las fórmulas que carecen de resultado cacheado, sin evaluarlas.
- La detección CSV continúa basándose en el encabezado físico inicial; encabezados multilínea no están soportados.
- No se han cambiado las reglas de normalización telefónica ni se infiere validez real de números.
