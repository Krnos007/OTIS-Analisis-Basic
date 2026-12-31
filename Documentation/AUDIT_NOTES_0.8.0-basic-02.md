# OTIS Análisis Basic 0.8.0 — basic-02

Fecha: 27 de diciembre de 2026.

## Base
- Proyecto: `OTIS_Analisis_Basic_0.8.0-basic-01.zip`.
- Se conserva íntegramente la capa funcional y de informes de `basic-01`.

## Trabajo realizado
- Se añadió una batería de humo de integración de extremo a extremo para las 14 operaciones publicadas en la pestaña Ribbon.
- Las 12 operaciones sobre la hoja activa se ejecutan contra CSV sintéticos con llamadas, SMS y datos de antena.
- Las dos operaciones de archivos (`compare_files` y `merge_files`) se prueban con dos entradas independientes.
- Cada escenario verifica el estado de respuesta, correlación `request_id`, creación del archivo XLSX y presencia de la hoja `Resumen`.

## Resultados reproducibles en este entorno
- `pytest -q`: 124 passed.
- `python -m unittest discover -s Tests -q`: 64 passed.
- `python -m compileall -q Engine Tests`: correcto.
- XML Ribbon: bien formado.
- Callbacks Ribbon: 14 declarados, 14 implementados en VBA.
- ZIP: integridad comprobada después de extraer el paquete.

## Alcance y limitaciones
- Las pruebas de humo validan el motor Python y la generación de informes para todas las operaciones del Ribbon.
- No validan la compilación de VBA, el renderizado de Ribbon ni la ejecución real dentro de Excel; este entorno no dispone de Excel para Windows.
- La entrega sigue siendo un paquete de fuentes instalable manualmente, no un XLAM compilado y firmado.
- Continúan pendientes timeout/cancelación/progreso del proceso Python y certificación en versiones concretas de Office.
