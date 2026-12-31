# OTIS Análisis Basic

Aplicación de análisis de registros y libros de datos para Windows, diseñada para trabajar **localmente y sin conexión**. La solución combina una aplicación de escritorio, un motor analítico compartido, una interfaz CLI y un complemento inicial para Microsoft Excel.

Repositorio de desarrollo: https://github.com/Krnos007/OTIS-Analisis-Basic

## Estado de la versión

Última validación continua confirmada: **CI99**, commit `99023ab`, terminada correctamente el 31 de diciembre de 2026. Pasaron las pruebas Python, la restauración y compilación .NET, las pruebas de humo C# y la publicación del Desktop portátil.

La ejecución CI99 publicó el artefacto `OTIS-Desktop-portable-win-x64`: un `OTIS.Desktop.exe` x64 autocontenido de aproximadamente 51,7 MB. Se descargó y verificó su cabecera como ejecutable PE32+ x86-64. El artefacto de GitHub se conserva durante 14 días; cada ejecución normal de CI genera uno nuevo.

El instalador completo sigue generándose únicamente mediante lanzamiento manual del workflow o una etiqueta de versión. El flujo contiene pasos para publicar Desktop autónomo, empaquetar XLL x86/x64, incluir los runtimes oficiales y probar instalación/desinstalación. La prueba de instalación con conexiones salientes bloqueadas está incorporada, pero todavía no se ha ejecutado en una compilación de distribución.

No se declara todavía una versión final. La carga real del complemento en Excel x86/x64, la validación de libros de referencia y la prueba de instalación sin Internet siguen siendo criterios de aceptación pendientes.

## Componentes

| Componente | Responsabilidad |
|---|---|
| `OTIS.Engine` | Lectura, normalización, validación y análisis de datos. Es el motor común. |
| `OTIS.Desktop` | Aplicación gráfica Windows para abrir archivos, elegir operaciones, configurar parámetros, revisar resultados y exportar libros. |
| `OTIS.Cli` | Interfaz de línea de comandos JSON-lines para automatización e integración. |
| `OTIS.ExcelAddIn` | Complemento Excel-DNA inicial, con cinta OTIS y funciones de hoja de normalización/validación telefónica. |
| `installer/OTIS.iss` | Instalador único de Windows con instalación opcional del complemento. |
| `OTIS.SmokeTests` y `Tests/` | Pruebas automatizadas del motor, contratos, exportación y empaquetado. |

## Operaciones del motor

| Operación | Qué hace |
|---|---|
| `read_records` | Lee los registros del archivo/hoja seleccionados y devuelve sus datos y procedencia. |
| `summary_cdr` | Resume registros de llamadas; puede limitarse a un número de interés. |
| `summary_sms` | Resume registros de SMS; puede limitarse a un número de interés. |
| `summary_locations` | Resume registros de ubicación; puede limitarse a un número de interés. |
| `compare_locations` | Compara ubicaciones de dos números dentro de una ventana temporal configurable. |
| `separate_communications` | Extrae/separa comunicaciones relacionadas con los números seleccionados. |
| `common_contacts` | Busca contactos comunes entre los números indicados. |
| `relationship_graph` | Analiza relaciones y rutas entre números, con límites configurables de niveles y recorrido. |
| `global_search` | Busca texto en los registros y permite limitar campos y cantidad de resultados. |
| `compare_files` | Compara los registros de dos archivos y permite seleccionar las hojas. |
| `merge_files` | Une conjuntos de registros procedentes de hasta 100 archivos por ejecución. |
| `deduplicate_exact` | Separa registros exactamente duplicados de los registros conservados. |
| `normalize_phones` | Normaliza valores telefónicos en los campos configurados, con país opcional. |
| `validate_records` | Ejecuta validaciones sobre los registros. |

La aplicación de escritorio presenta parámetros específicos para las operaciones principales y conserva un modo avanzado JSON para opciones adicionales. La CLI permite automatizar el uso del mismo motor.

## Archivos admitidos y procedencia

- **CSV:** detección de separadores habituales (coma, punto y coma, tabulación y barra vertical); lectura UTF-8 y alternativa Windows-1252.
- **XLSX y XLSM:** lectura de hojas y celdas, cadenas compartidas, valores y formatos de fecha habituales.
- **XLS binario:** no está admitido por el lector actual.

Los registros mantienen referencia al archivo, hoja y fila de origen cuando esa información existe. El motor procesa los archivos localmente y no necesita conexión a Internet.

## Flujo de trabajo en Desktop

1. Seleccionar un archivo CSV, XLSX o XLSM.
2. Elegir la hoja, cuando corresponda.
3. Seleccionar la operación analítica.
4. Completar los parámetros de la operación.
5. Ejecutar el análisis y revisar la tabla de resultados.
6. Aplicar filtros y exportar los resultados visibles a un libro nuevo.

### Exportación del libro OTIS

La exportación actual crea un XLSX nuevo con tres hojas:

- **Resumen:** operación, archivo y hoja de entrada, fecha de exportación, cantidad de filas y estado del filtro.
- **Resultados:** columnas visibles y filas visibles del resultado, respetando el filtro aplicado.
- **Procedencia:** archivo, hoja y fila de origen de cada resultado.

Las hojas incluyen encabezado congelado y autofiltro. Los valores se exportan como texto para preservar identificadores y números telefónicos con ceros iniciales. El libro original no se modifica.

## Complemento de Excel

El instalador ofrece instalar el complemento como opción independiente. El complemento inicial incluye:

- **Analizar libro activo:** abre OTIS Desktop con el libro y la hoja activos como entrada (el libro debe estar guardado).
- **Abrir OTIS:** inicia la aplicación de escritorio.
- **Acerca de OTIS:** muestra información del complemento.
- Funciones de hoja para normalización y validación sintáctica de teléfonos.

Esta primera fase no ejecuta todavía todas las operaciones analíticas dentro de Excel ni escribe resultados directamente en las hojas del libro. La carga, las fórmulas y el comportamiento deben validarse en Excel de escritorio real, tanto x86 como x64.

## Instalación y ejecución offline

- El instalador está dirigido a Windows x64.
- Desktop se instala como componente principal.
- El complemento Excel es opcional; el instalador selecciona el XLL adecuado para Excel x86 o x64.
- Cuando se instala el complemento, el paquete incluye el runtime .NET 10 Desktop correspondiente para evitar depender de una descarga durante la instalación.
- El ejecutable portátil de Desktop se publica como single-file autocontenido x64; no requiere instalar Python ni .NET por separado.
- El programa y el análisis de archivos funcionan localmente. La conexión a GitHub se utiliza para alojar el código y construir los instaladores, no para procesar los libros del usuario.

La aplicación no debe incorporar telemetría, activación remota, servicios cloud ni transmisión de los datos analizados.

## Compilación y pruebas

Requisitos de desarrollo: Windows 10/11 x64, .NET 10 SDK y Python 3.10 o posterior para las pruebas de referencia.

Desde PowerShell, en `OTIS.Next`:

```powershell
.\publicar_windows.ps1
```

Desde la raíz del repositorio:

```powershell
python -m pip install -r requirements-dev.txt
python -m pytest -q
```

Cada cambio en `main` dispara GitHub Actions. El flujo automatizado prueba Python, compila .NET y ejecuta pruebas de humo C#. También publica un Desktop portátil x64 como artefacto temporal. El empaquetado del complemento, los runtimes y el instalador completo se reservan para lanzamientos manuales o etiquetas de versión.

Compilaciones: https://github.com/Krnos007/OTIS-Analisis-Basic/actions

## Trabajo pendiente para una versión madura

1. Validar todas las operaciones con archivos CSV/XLSX/XLSM reales y variados, incluidos archivos grandes y fechas/codificaciones no habituales.
2. Comprobar exhaustivamente la trazabilidad de archivo, hoja y fila en cada operación y en cada tipo de resultado.
3. Abrir los libros exportados en Excel real y validar estructura, filtros, formatos y legibilidad.
4. Probar el complemento instalado y cargado en Excel de escritorio x86 y x64.
5. Completar pruebas de rendimiento, usabilidad, errores recuperables y compatibilidad Windows 10/11.
6. Ampliar la integración del complemento para ejecutar más operaciones desde Excel sin modificar el libro original.

No considerar la versión como sustituto definitivo de la herramienta histórica hasta completar estas pruebas de aceptación.
