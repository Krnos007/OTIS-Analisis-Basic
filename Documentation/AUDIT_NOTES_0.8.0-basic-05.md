# Auditoría OTIS Análisis Basic 0.8.0 — basic-05

## Cambio de alcance confirmado

OTIS es una herramienta de trabajo sobre los libros de Excel del analista. No debe generar informes ni crear libros XLSX independientes. Los resultados de las operaciones deben quedar disponibles como conjuntos de datos tabulares dentro del mismo libro activo.

## Cambios implementados

- Retirado `Engine/excel_report.py` y eliminadas las pruebas del generador de informes.
- Añadido `Engine/excel_exchange.py`, que convierte colecciones y métricas de las respuestas en conjuntos CSV temporales de intercambio.
- Los conjuntos CSV se importan mediante VBA como hojas `OTIS_*` en `ActiveWorkbook`.
- La hoja original no se sobrescribe ni modifica.
- La importación configura las columnas como texto para preservar números telefónicos, identificadores y ceros iniciales.
- Se aplica formato operativo básico: encabezados, filtros, ajuste de columnas y paneles inmovilizados.
- Los valores y encabezados que pudieran interpretarse como fórmulas se protegen durante el intercambio CSV.
- Se añade limpieza de hojas recién creadas si falla una importación parcial.
- La pestaña Ribbon deja de utilizar la categoría «Archivos e informes».
- Se actualizan README y guía de puesta en marcha para reflejar el flujo de trabajo dentro del libro activo.

## Verificaciones ejecutadas

- `pytest`: 125 passed.
- `unittest`: 64 passed.
- `compileall Engine`: correcto.
- Ribbon XML: correcto.
- Callbacks Ribbon/VBA: 14 de 14 presentes.
- Comprobación estática: no existe llamada a generador de informes ni apertura de libro XLSX externo.
- Pruebas de intercambio: aplanado de objetos, métricas, listas primitivas, ceros iniciales y protección de fórmulas CSV.

## Limitaciones pendientes

- No se ejecutó Microsoft Excel en Windows; `QueryTables` y el comportamiento real del Ribbon aún requieren validación de escritorio.
- No se ha compilado ni firmado un XLAM.
- El intercambio CSV mantiene todos los campos como texto para priorizar integridad de identificadores. El analista podrá necesitar convertir columnas de fecha/duración a tipos Excel para ordenación cronológica o cálculos nativos; ese tratamiento debe hacerse por tipo de campo y sin alterar los valores originales.
- La capa de interfaz todavía usa cuadros `InputBox` para varios parámetros; debe evolucionar a formularios de selección más cómodos.
- La exportación temporal de la hoja activa conserva el límite de lo que Excel ya almacenó: ceros iniciales previamente perdidos en celdas numéricas no pueden reconstruirse automáticamente.
