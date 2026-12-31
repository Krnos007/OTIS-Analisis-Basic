# OTIS Next — C#/.NET

Base de migración del motor de OTIS a C#/.NET 10, diseñada para uso local y offline.

## Proyectos

- `OTIS.Engine`: motor analítico compartido y lector CSV/XLSX/XLSM.
- `OTIS.Cli`: interfaz de consola JSON-lines para automatización e integración.
- `OTIS.Desktop`: primera interfaz gráfica Windows (WinForms) que consume el mismo motor.

## Compilar y publicar en Windows

Requisito de compilación: .NET 10 SDK. Desde PowerShell, ejecutar:

```powershell
.\publicar_windows.ps1
```

El script publica el CLI y la aplicación de escritorio como ejecutables autónomos `win-x64`. La máquina de destino no necesita instalar .NET y el análisis de archivos no requiere Internet.

## Operaciones disponibles

`read_records`, `summary_cdr`, `summary_sms`, `summary_locations`, `compare_locations`, `separate_communications`, `common_contacts`, `relationship_graph`, `global_search`, `compare_files`, `merge_files`, `deduplicate_exact`, `normalize_phones`, `validate_records`.

En la aplicación gráfica se selecciona el archivo y la operación; los parámetros específicos se introducen como objeto JSON. Los resultados pueden guardarse localmente en JSON.

## Límites actuales

- No se ha compilado ni ejecutado esta versión en Windows desde el entorno actual.
- El lector admite CSV, XLSX y XLSM; no admite XLS binario.
- La interfaz aún no escribe resultados directamente en hojas de Excel ni incluye panel lateral dentro de Excel.
- Los parámetros avanzados requieren familiaridad con JSON; se sustituirán por controles específicos en una fase de UX.
- El lector XLSX inicial no reproduce todas las reglas de cálculo/formato de Excel; se requiere validación con libros reales y variados.

No considerar esta versión como sustituto final de Basic-06 hasta completar pruebas de paridad, compilación y validación en Excel de escritorio para Windows.

## Port 08 — exportación tabular a Excel

La aplicación de escritorio incorpora `Exportar tabla a Excel…`. La exportación crea un libro `.xlsx` nuevo de forma local, sin dependencias NuGet adicionales, e incluye las columnas visibles y las filas que permanecen visibles después del filtro de la tabla. Las celdas se escriben como texto para preservar identificadores, números telefónicos y valores con ceros iniciales. El libro de origen no se modifica.

La exportación usa un paquete Open XML mínimo generado con las bibliotecas incluidas en .NET. Aún debe validarse abriendo el archivo generado con Excel de escritorio en Windows; el entorno de desarrollo actual no dispone del SDK .NET para compilar y ejecutar esta interfaz.
