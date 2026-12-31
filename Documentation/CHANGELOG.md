# Cambios auditfix-15\n\n- Planificación round-robin de visitas de aristas entre sujetos para reducir el sesgo del presupuesto global.\n- Redistribución automática del presupuesto no utilizado.\n- Nuevo contador `counts.edge_visits_by_subject`.\n- Cuatro pruebas de regresión adicionales.\n\n# Cambios auditfix-14

- Presupuesto de exploración y estados explícitos de completitud para relationship_graph.
- Siete pruebas de regresión adicionales.

# Changelog

## 0.8.0-auditfix-05
- Corregida la clasificación de SMS cuyo origen y destino son el mismo número: se contabilizan ambos roles sin duplicar el evento total ni crear un contacto externo.
- Evitadas coincidencias artificiales al comparar un número consigo mismo en observaciones de antena.
- Separadas las fechas con zona horaria de las fechas sin zona en comparaciones temporales para evitar inferencias de zona y errores de comparación.
- Añadidas tres pruebas de regresión; 69 pruebas pytest y 49 pruebas unittest superadas.

# Registro de cambios

## 0.7.0 — Integración Excel inicial
- Se implementa el puente VBA de ejecución del motor Python mediante archivos JSON-lines y redirección de entrada/salida.
- Exportación de la hoja activa a CSV UTF-8 temporal, sin modificar la hoja de origen.
- Los resultados se escriben en una hoja `OTIS_Respuesta` del libro de trabajo activo; se conserva el JSON íntegro en fragmentos inferiores al límite de celda de Excel.
- Se incorporan callbacks Ribbon para leer hoja activa, validar registros y solicitar resumen CDR.
- Se amplía Ribbon con grupos de Datos, Estadísticas y Comunicaciones.
- La acción de separar comunicaciones sigue deshabilitada de forma segura hasta completar la lectura de números desde celdas seleccionadas.
- No se incluye todavía un XLAM empaquetado ni un instalador; la ejecución VBA/Ribbon requiere validación real en Windows/Excel.

## 0.8.0 — Robustez y diagnóstico

- Contrato JSON validado: tipo de solicitud, operación, `input`, `options` y `request_id`.
- Errores con códigos estables (`INVALID_REQUEST`, `INVALID_JSON`, `INPUT_NOT_FOUND`, `ACCESS_DENIED`, `IO_ERROR`, `ENGINE_ERROR`).
- Límite de 8 MB por solicitud JSON-lines para evitar cargas accidentales desproporcionadas.
- Registro técnico rotativo de metadatos únicamente en la carpeta temporal del usuario; no registra números, rutas, filas ni contenido de solicitudes.
- Archivos temporales VBA con identificadores por ejecución en `%TEMP%\OTIS_Analisis_Basic`, evitando colisiones por nombres fijos y problemas de permisos en la carpeta de instalación.
- Comprobación de correspondencia entre `request_id` enviado y respuesta recibida.
- Limpieza de temporales después de la ejecución normal y en errores de ausencia de respuesta.
- Se mantiene pendiente la compilación y ejecución del VBA/Ribbon dentro de Excel real.

## Auditoría incremental 0.8.0-auditfix-01

- Corregido el indicador `truncated` de `search_records`: ahora sólo es verdadero cuando existen más coincidencias que el límite solicitado.
- Añadido `total_match_count` para distinguir el total encontrado del número devuelto.
- Añadido `row_content_pairs` en los grupos de comparación para conservar encabezados distintos que colisionan tras normalización; se mantiene `row_content` por compatibilidad.
- Añadidas tres pruebas de regresión para límite exacto, truncamiento real y encabezados duplicados normalizados.

Verificación local: pytest 55 aprobadas; unittest 35 aprobadas; compileall correcto. Estas verificaciones no incluyen Excel/VBA en Windows.

## Auditoría incremental 0.8.0-auditfix-02

- Corregida la detección de delimitadores CSV para no confundir comas o punto y coma dentro de encabezados entrecomillados con separadores reales.
- Eliminada la mutación indirecta de `csv.excel.delimiter`; cada lectura usa su propio delimitador y no altera el estado global del módulo `csv`.
- Corregida la procedencia de filas CSV: `source_row` ahora representa la línea física inicial del registro, incluso cuando un campo anterior contiene saltos de línea.
- Los errores de sintaxis CSV se convierten en `ReadError` con referencia a la línea física aproximada.
- Corregida la huella de duplicados para preservar tipos: texto `"1"`, entero `1` y booleano `True` ya no se confunden como contenido idéntico.
- Añadidas pruebas de regresión para encabezados entrecomillados, filas multilínea, aislamiento del dialecto CSV y huellas tipadas.

Verificación local: pytest 59 aprobadas; unittest 39 aprobadas; compileall correcto. Estas verificaciones no incluyen Excel/VBA en Windows.

## Auditoría incremental 0.8.0-auditfix-03

- Corregida la pérdida silenciosa de columnas cuando un CSV/XLSX contiene encabezados duplicados: la primera conserva el nombre original y las siguientes reciben sufijos deterministas (`#2`, `#3`, etc.). `original_headers` conserva la secuencia original.
- Conservadas las celdas CSV/XLSX que exceden el número de encabezados mediante nombres explícitos `__extra_column_N`, en lugar de descartarlas.
- Corregida la estadística CDR para autocomunicaciones: se mantienen los dos roles de extremo (entrante y saliente), pero el contacto acumula un solo evento y una sola duración.
- Añadidas pruebas de regresión para encabezados duplicados, columnas sobrantes y autocomunicaciones.

## Auditoría incremental 0.8.0-auditfix-04

- `summarize_cdr` acepta iteradores de una sola pasada y calcula correctamente `total_records` sin requerir `len()` sobre el objeto original.
- `parse_duration` reconoce duraciones `datetime.timedelta` de Excel cuando representan segundos enteros no negativos; rechaza duraciones negativas o fraccionarias sin redondearlas.
- La lectura XLSX consulta tanto valores cacheados como fórmulas: si una fórmula carece de resultado cacheado, conserva la expresión en vez de convertirla silenciosamente en `None`. El motor no evalúa fórmulas.
- Optimizada la búsqueda de coincidencias de observaciones de antena mediante agrupación por antena y ventana temporal deslizante; el coste evita comparar indiscriminadamente pares que no pueden coincidir.
- Orden determinista de coincidencias para facilitar reproducibilidad de informes y pruebas.
- Añadidas pruebas de regresión para iteradores, `timedelta` y fórmulas XLSX sin valor cacheado.

Verificación local: pytest 66 aprobadas; unittest 46 aprobadas; compileall correcto. No incluye Excel/VBA en Windows.

## Auditoría incremental 0.8.0-auditfix-06

- Endurecida la serialización JSON: fechas, horas y duraciones se convierten de forma explícita; `Decimal` se conserva como texto para evitar pérdida silenciosa de precisión.
- Valores `NaN` e infinitos se convierten en `null`, evitando emitir tokens no válidos para JSON estricto.
- Los tipos no soportados producen un error explícito en lugar de llegar inadvertidamente a `json.dumps`.
- El protocolo JSON-lines rechaza constantes no estándar (`NaN`, `Infinity`, `-Infinity`) en solicitudes.
- La salida JSON se emite con `allow_nan=False` como última barrera de integridad.
- Añadidas pruebas de regresión para valores especiales, tipos no serializables y entradas JSON no estándar.

Verificación local: pytest 72 aprobadas; unittest 49 aprobadas; compileall correcto. No incluye Excel/VBA en Windows.

## 0.8.0-auditfix-07
- La serialización de diccionarios rechaza claves distintas que colisionan al convertirse a texto JSON, evitando pérdida silenciosa de campos.
- Los valores `Decimal` no finitos se convierten en `null`, de forma coherente con los floats no finitos; los Decimal finitos conservan representación textual de precisión.
- `request_id` ya no acepta booleanos aunque `bool` sea subtipo de `int` en Python.
- Añadidas tres pruebas de regresión. Verificación: 75 pruebas pytest, 49 unittest y compileall correcto.

## 0.8.0-auditfix-08
- Corregida la combinación de fecha y hora cuando Excel entrega la fecha como objeto `datetime` a medianoche y la hora en una columna separada; antes se devolvía medianoche y se ignoraba la hora.
- Las fechas de tipo `date` ahora también combinan la hora separada, incluidos segundos y desplazamientos horarios válidos.
- Una hora separada no interpretable ya no se ignora silenciosamente: la fecha/hora se marca como no interpretable.
- Se conserva la hora real de un campo `datetime` cuando ya contiene una hora distinta de medianoche, evitando sobrescribirla con otra columna.
- Añadidas tres pruebas de regresión para fechas Excel, precedencia de horas y horas inválidas.

Verificación local: pytest 78 aprobadas; unittest 52 correctas; compileall correcto. No incluye Excel/VBA en Windows ni pruebas de carga masiva.

## 0.8.0-auditfix-09
- La normalización telefónica ahora advierte cuando el dato de origen es numérico, porque los ceros iniciales pudieron perderse antes de que OTIS lo recibiera. Se conserva el formato numérico canónico para floats enteros al normalizar, sin ocultar la advertencia.
- Se restringe la aceptación de dígitos telefónicos a ASCII `0-9`; caracteres numéricos Unicode no se convierten silenciosamente.
- Se rechazan números explícitamente internacionales con cero inicial después de `+` o `00`, y valores booleanos como teléfonos.
- La deduplicación exacta rechaza tipos de valor no soportados en lugar de usar `str()` y arriesgar colisiones entre objetos distintos.
- Añadidas pruebas de regresión para procedencia numérica, dígitos Unicode, prefijos internacionales y tipos desconocidos.
- Verificación local: pytest 82 aprobadas; unittest 56 correctas; compileall correcto. No incluye Excel/VBA en Windows ni pruebas de carga masiva.

## 0.8.0-auditfix-10
- La importación CSV/XLSX ahora detecta encabezados semánticamente ambiguos cuando dos nombres distintos apuntan al mismo campo normalizado (por ejemplo, `Origen` y `Origin`) y detiene la lectura con un error explicativo, evitando que el motor analice silenciosamente solo una de las columnas.
- Se conserva el tratamiento de columnas duplicadas equivalentes por normalización (por ejemplo, `Origen` y `ORIGEN`) para mantener la compatibilidad con comparación y preservación posicional.
- Se añadieron pruebas de regresión para encabezados ambiguos en CSV y XLSX.

## 0.8.0-auditfix-11
- `parse_datetime` deja de elegir silenciosamente entre formatos numéricos de fecha día/mes y mes/día cuando ambos son válidos y representan fechas distintas; devuelve `None` para que el registro pueda marcarse como ambiguo/no interpretable.
- Añadido soporte explícito para fechas estadounidenses no ambiguas `MM/DD/YYYY` (incluida fecha sin hora), que antes no estaba contemplado de forma completa.
- `parse_duration` rechaza booleanos en lugar de interpretarlos como 0/1 segundos.
- La comparación de observaciones de antena rechaza `True`/`False` como ventana de minutos, aunque Python los considere enteros.
- Añadidas pruebas de regresión para fechas ambiguas/no ambiguas y parámetros booleanos.
- Verificación local: pytest 88 aprobadas; unittest 62 correctas; compileall correcto. No incluye Excel/VBA en Windows.

## 0.8.0-auditfix-12
- Rangos temporales separados por compatibilidad en contactos y grafos.
- Cronología desconocida para rutas con fechas conscientes e ingenuas mezcladas.
- Tres pruebas de regresión temporal.

## auditfix-13
- Corrección de truncamiento exacto y recorrido por sujetos intermedios.
- Optimización de contactos exclusivos.
- 93 pytest, 64 unittest.

## 0.8.0-basic-01 — primera capa operativa Excel

- Ampliada la pestaña Ribbon a 14 operaciones principales, todas con callback presente en VBA.
- Conectadas las operaciones de lectura, validación, estadísticas CDR/SMS/localizaciones, normalización, deduplicación, búsqueda, separación, contactos comunes, grafo, comparación de ubicaciones, comparación de archivos y fusión.
- Los análisis desde hoja activa reciben parámetros mediante cuadros de entrada y generan informes XLSX independientes con resumen y hojas tabulares; ya no se presenta JSON como resultado principal.
- Añadido selector de archivos para comparar exactamente dos fuentes o fusionar una o más fuentes.
- Corregida la detección de respuestas de error JSON que contienen espacios tras los dos puntos.
- Exportación de hoja activa mediante `ADODB.Stream`, valores de celda y serialización CSV entrecomillada; fechas con formato ISO y separador decimal normalizado.
- `compare_files` y `merge_files` ahora también generan informe cuando reciben `options.report_path`.
- Añadida guía de instalación, script de dependencias y verificación local.
- Pruebas añadidas para generación de informes de operaciones hoja/archivo y protección contra fórmulas inyectadas.
- Pendiente: compilación y ejecución real de VBA/Ribbon en Excel Windows; XLAM no compilado ni firmado.

## 0.8.0-basic-02 — cobertura integral de operaciones Excel
- Añadidas pruebas de integración de humo para las 14 operaciones expuestas por Ribbon.
- Verificada la generación de informes XLSX para operaciones de hoja, comparación de archivos y fusión.
- Sin cambios en la semántica del motor ni en el código VBA.

## 0.8.0-basic-03 — 27 de diciembre de 2026
- Los informes XLSX ya no recortan silenciosamente textos que exceden el máximo de 32.767 caracteres por celda: incorporan una marca explícita de truncamiento.
- Los caracteres de control no permitidos por XML 1.0 se sustituyen por U+FFFD al generar celdas, evitando que un valor anómalo invalide el informe completo.
- Se añadieron pruebas de regresión para ambos casos límite.

## 0.8.0-basic-04
- Endurecida la protección de informes XLSX frente a valores y encabezados que podrían interpretarse como fórmulas, incluidos prefijos precedidos por espacios o caracteres de control.
- Añadidas dos pruebas de regresión para inyección de fórmulas en valores y encabezados.


## 0.8.0-basic-05 — Enfoque de trabajo directo en Excel

- Se retira el generador de informes XLSX independientes (`Engine/excel_report.py`).
- Los resultados del motor se exportan como conjuntos CSV temporales de intercambio, no como documentos de informe.
- VBA importa esos conjuntos como hojas tabulares nuevas dentro del `ActiveWorkbook`; no abre otro libro ni modifica la hoja fuente.
- La importación configura las columnas como texto para conservar ceros iniciales, números telefónicos e identificadores.
- Se agrupan resultados escalares en una tabla de indicadores y colecciones en hojas de datos separadas.
- Se añade protección contra fórmulas CSV en valores y encabezados importados.
- La pestaña Ribbon cambia el grupo “Archivos e informes” por “Archivos y conjuntos”.
- Se añaden pruebas de intercambio, aplanado de estructuras, preservación de identificadores y protección contra fórmulas.
- Verificación de entrega: 125 pytest y 64 unittest superados; compileall y validaciones estáticas Ribbon/VBA correctas.
- Pendiente: compilar y ejecutar macros/Ribbon en Excel real para Windows; las pruebas estáticas no certifican el comportamiento de QueryTables en cada versión de Office.

## 0.8.0-basic-06 — Trazabilidad de origen Excel
- La exportación temporal de la hoja activa incorpora un marcador técnico con la fila real de Excel, sin añadirlo a los datos importados.
- El motor conserva la ruta y el nombre de la hoja originales en lugar de atribuir los registros al CSV temporal.
- La fila de origen permanece correcta aunque UsedRange comience más abajo de la primera fila o existan saltos de línea dentro de celdas CSV entrecomilladas.
- Se rechazan marcadores técnicos duplicados o con números de fila no válidos.
- Añadidas pruebas de regresión de procedencia y comprobaciones estáticas de la capa VBA.

## 0.9.0-csharp-port-02 — migración de estadísticas CDR/SMS

- Se migran `summary_cdr` y `summary_sms` al motor C# local.
- Se conserva la trazabilidad de registros al archivo, hoja y fila fuente.
- Se implementa parseo temporal conservador y rechazo de fechas numéricas ambiguas.
- Se documentan las solicitudes JSON de las nuevas operaciones.
- La batería Python de referencia ejecutó 129 pruebas aprobadas; la compilación C# y las pruebas de paridad siguen pendientes por falta del SDK .NET en el entorno actual.

## 0.9.0 C# Port 03 — 2026-12-30

- Migración inicial de validación básica de registros (`validate_records`) al motor C#.
- Migración inicial de normalización telefónica conservadora (`normalize_phones`), con código de país explícito opcional y sin inferencia automática para números nacionales.
- Las nuevas salidas mantienen trazabilidad al archivo, hoja y fila de origen.
- Se añadieron cuatro pruebas de contrato estático para verificar el enrutamiento JSON, la política de no inferencia y la trazabilidad. Estas pruebas no sustituyen una compilación ni pruebas de ejecución C#.

## 0.9.0 C# Port 04
- Añadidas las operaciones C# `summary_locations`, `compare_locations` y `separate_communications`.
- Conservada la trazabilidad de archivo, hoja y fila en las observaciones comparadas y los registros seleccionados.
- Añadidas pruebas de contrato estático para el enrutamiento y las salvaguardas de interpretación.
- La compilación C# y la publicación del ejecutable Windows siguen pendientes de un SDK .NET disponible.

## 0.9.0 C# Port 08

- Añadida exportación de la tabla visible de resultados a un libro XLSX nuevo desde la aplicación WinForms.
- Exportación local mediante ZIP/Open XML y bibliotecas estándar de .NET, sin paquetes externos ni conexión de red.
- Se exportan columnas visibles y filas no filtradas; todas las celdas se escriben como texto para preservar identificadores y teléfonos.
- El libro fuente no se abre para escritura ni se modifica.
- Añadidas pruebas de contrato estático para la nueva función. La compilación y validación del XLSX con Excel real siguen pendientes.
