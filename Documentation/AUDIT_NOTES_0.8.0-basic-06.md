# OTIS Análisis Basic 0.8.0 — basic-06

## Objetivo

Reforzar la trazabilidad de las operaciones ejecutadas desde la hoja activa de Excel. OTIS continúa trabajando dentro del libro del analista: no genera informes ni libros XLSX separados.

## Cambios

1. La exportación temporal desde VBA añade un marcador técnico `__OTIS_SOURCE_ROW__` con el número real de fila de la hoja, respetando el desplazamiento de UsedRange y los saltos de línea dentro de celdas.
2. El lector CSV reconoce el marcador reservado, lo excluye de los datos del analista y utiliza su valor como `source_row`.
3. El puente VBA transmite `ActiveWorkbook.FullName` y `ActiveSheet.Name` al motor.
4. Los registros resultantes conservan la ruta del libro y la hoja originales, en lugar de identificar el CSV temporal como origen.
5. El lector rechaza marcadores duplicados o números de fila no válidos para evitar procedencias engañosas.

## Pruebas añadidas

- Procedencia exacta con filas originales desplazadas.
- Celda con salto de línea sin alterar el número real de fila Excel.
- Exclusión del marcador técnico de los campos visibles.
- Conservación de ruta y nombre de hoja originales.
- Rechazo de números de fila no válidos.

## Limitaciones

- La ejecución real de VBA, Ribbon y QueryTables todavía requiere Excel de escritorio para Windows.
- Las filas completamente vacías siguen omitiéndose como registros, aunque existan entre datos en la hoja.
- La ruta de origen se registra como FullName del libro activo; el archivo debe estar guardado para que Excel proporcione una ruta persistente.
