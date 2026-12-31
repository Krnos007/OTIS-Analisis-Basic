# OTIS Análisis Basic 0.8.0 — basic-01

Fecha: 27 de diciembre de 2026.

## Base
- Proyecto de origen: `OTIS_Analisis_Basic_0.8.0-auditfix-15.zip`.
- SHA-256 de origen: `8a1d5879ef0661c7e12afc480772883abe0bfac495903e3b4818e1e28138ec84`.
- Se conserva el motor Python existente y se amplía la integración Excel sin retirar operaciones.

## Objetivo
Entregar una primera capa de trabajo práctica desde Excel: seleccionar una operación en Ribbon, introducir los parámetros necesarios y recibir un informe XLSX legible, sin modificar el libro de origen.

## Cambios

### VBA / Ribbon
- Ampliada la pestaña `OTIS Basic` a 14 botones para las operaciones principales.
- Conectadas macros para lectura, validación, estadísticas CDR/SMS/localizaciones, normalización telefónica, duplicados exactos, búsqueda, separación de comunicaciones, contactos comunes, grafo, comparación de ubicaciones, comparación de archivos y fusión de archivos.
- Incorporados cuadros de entrada para números investigados, listas de sujetos, consultas y ventana de comparación temporal.
- Incorporado selector de archivos para comparación y fusión.
- Las ejecuciones ahora solicitan al motor un informe XLSX y abren el informe generado; el JSON deja de ser la presentación principal al usuario.
- Corregida la detección de errores del motor en JSON con espacios (el `json.dumps` predeterminado incluye espacios después de `:`).
- La exportación CSV escribe los campos entrecomillados, usa el valor de celda en vez del texto visual y convierte fechas reconocidas por Excel a ISO. Se escribe incrementalmente mediante `ADODB.Stream` para no acumular todo el CSV en una cadena de memoria.

### Motor / informes
- `compare_files` y `merge_files` ahora respetan `options.report_path`, igual que las operaciones sobre una hoja.
- Se mantienen informes XLSX con hoja `Resumen`, hojas de datos, tablas con filtros, encabezados y formato uniforme. Los diccionarios anidados de las filas se convierten en columnas jerárquicas para evitar bloques JSON difíciles de leer.
- Se mejora la jerarquía visual del encabezado de indicadores en la hoja `Resumen`.
- Se añade protección de texto para evitar que contenido importado que comience con `=`, `+`, `-` o `@` se interprete como fórmula de Excel.

### Documentación / utilidades
- Añadida guía de instalación y uso en Excel para Windows.
- Añadidos `INSTALAR_DEPENDENCIAS.bat` y `VERIFICAR_OTIS.bat`.
- Documentadas las limitaciones que siguen pendientes.

## Pruebas nuevas
- Informe XLSX para una operación de hoja.
- Informe XLSX para `compare_files` y `merge_files`.
- Comprobación de que texto de origen con apariencia de fórmula se exporta como texto.
- Verificación estática de callbacks Ribbon y de operaciones conectadas.

## Límites y advertencias
- No se compiló ni ejecutó VBA real: el entorno no dispone de Excel para Windows ni del editor RibbonX.
- No se entrega un XLAM ya compilado; la guía explica cómo construirlo desde las fuentes incluidas.
- El puente sigue siendo síncrono y no incorpora timeout, cancelación ni progreso.
- No se ha certificado compatibilidad de Office 32/64 bits ni versiones específicas de Excel.
- La conversión a CSV puede preservar únicamente lo que Excel mantiene en el valor de celda; si Excel ya eliminó ceros iniciales al almacenar un teléfono como número, no pueden reconstruirse.

## Verificación adicional de cobertura operativa

Se añadió `Tests/test_excel_workflow_smoke.py` para ejecutar de extremo a extremo las 14 operaciones expuestas en Ribbon contra archivos CSV sintéticos con CDR, SMS y campos de antena. Cada operación debe devolver `status=ok`, conservar el identificador de solicitud y generar un XLSX legible con la hoja `Resumen`. Estas pruebas verifican el motor y el generador de informes; no sustituyen la ejecución de las macros dentro de Excel para Windows.
