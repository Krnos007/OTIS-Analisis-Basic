# Parámetros de las operaciones OTIS C#

En OTIS Desktop, pegue el objeto correspondiente en el cuadro **Parámetros JSON**. Use `{}` cuando la operación no requiera opciones. Las rutas de `compare_files` y `merge_files` deben ser rutas locales accesibles desde el equipo.

| Operación | Parámetros JSON de ejemplo |
|---|---|
| Leer registros | `{}` |
| Estadísticas CDR | `{"subject_number":"5551234567"}` |
| Estadísticas SMS | `{"subject_number":"5551234567"}` |
| Estadísticas de antenas | `{"subject_number":"5551234567"}` |
| Comparar ubicaciones | `{"number_a":"5551111111","number_b":"5552222222","window_minutes":60}` |
| Separar comunicaciones | `{"selected_numbers":["5551111111","5552222222"]}` |
| Contactos comunes | `{"subject_numbers":["5551111111","5552222222"]}` |
| Grafo de relaciones | `{"subject_numbers":["5551111111","5552222222"],"max_levels":3,"max_routes":5000,"max_edge_visits":200000}` |
| Búsqueda global | `{"query":"5551234567","limit":1000}` |
| Comparar archivos | `{"second_path":"D:\\Datos\\otro.xlsx"}` |
| Unir archivos | `{"paths":["D:\\Datos\\dos.csv","D:\\Datos\\tres.xlsx"]}` |
| Deduplicar registros | `{}` |
| Normalizar teléfonos | `{"fields":["origin","destination"],"assume_national":false}` |
| Validar registros | `{}` |

Las opciones son sensibles a los nombres de propiedad. Para operaciones de comparación/unión, seleccione un archivo principal en la interfaz y especifique los archivos adicionales en los parámetros. En esta versión, la hoja opcional de la interfaz se aplica al archivo principal; las operaciones de archivos adicionales usan la primera hoja visible.

**Precaución:** los resultados analíticos no deben interpretarse fuera de su contexto. En particular, coincidencias de antenas no prueban por sí solas presencia física ni encuentro entre personas.
