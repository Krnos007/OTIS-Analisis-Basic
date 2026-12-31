# OTIS Next — primera base C#/.NET

## Objetivo de esta entrega

Se incorpora una primera capa de migración a C# con un motor sin dependencias NuGet y un ejecutable de consola JSON-lines. La arquitectura queda preparada para que el mismo motor sea consumido por la futura aplicación Windows y por el complemento de Excel.

## Incluido en esta base

- Solución `OTIS.Next.sln` con `OTIS.Engine` y `OTIS.Cli`.
- Lector CSV con detección de delimitador, campos entrecomillados, encabezados repetidos y trazabilidad de fila.
- Lector inicial XLSX/XLSM mediante ZIP/XML de .NET, sin automatización COM y sin paquetes externos.
- Mapeo conservador de encabezados frecuentes en español/inglés.
- Protocolo JSON-lines compatible en forma con el motor anterior.
- Operaciones migradas en esta fase: `read_records`, `global_search`, `deduplicate_exact`, `summary_cdr`, `summary_sms`, `validate_records` y `normalize_phones`.
- Estadísticas CDR: conteos por extremo, duración global sin doble conteo, contactos, actividad diaria y bandas horarias; llamadas propias cuentan como un evento por número.
- Estadísticas SMS: clasificación conservadora de SMS, dirección, contactos y actividad temporal; el contenido del mensaje no se interpreta.
- Parseo temporal conservador: rechaza fechas numéricas ambiguas día/mes frente a mes/día y combina fecha a medianoche con una columna de hora separada.
- Publicación configurada para producir un único ejecutable autónomo `win-x64` con .NET 10.

## No declarar todavía como paridad funcional

Esta es una primera migración de infraestructura, no la sustitución completa de Basic-06. Las operaciones de antenas, contactos comunes, grafo y comparación/fusión aún deben migrarse. La normalización telefónica y la validación básica ya tienen una primera implementación C#, pero todavía deben contrastarse con pruebas de paridad completas. Las operaciones CDR/SMS recién migradas también requieren pruebas automatizadas de paridad antes de considerarse equivalentes al motor anterior.

El lector XLSX inicial conserva los valores como texto y no reproduce todavía toda la semántica de tipos/fechas de `openpyxl`. Tampoco se certifica compatibilidad con archivos XLS binarios, macros VBA complejas, fórmulas sin resultado calculado, formatos protegidos o libros dañados. La importación de Excel real debe pasar una batería de archivos de referencia antes de sustituir el lector anterior.

## Compilación prevista en Windows

Requisito: .NET 10 SDK. Desde esta carpeta:

```powershell
dotnet publish .\OTIS.Cli\OTIS.Cli.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o ..\..\Dist\win-x64
```

El resultado esperado es `Dist\win-x64\OTIS.Cli.exe`. El proyecto no necesita paquetes NuGet externos; el SDK/runtime de compilación sí debe estar instalado en la máquina que compila. Una vez publicado, el ejecutable funciona sin instalar .NET en el equipo de destino y no requiere Internet.

## Protocolo de prueba manual

```powershell
'{' + '"request_id":"smoke-1","operation":"read_records","input":{"path":"..\\Examples\\sample_cdr.csv"}}' | .\OTIS.Cli.exe
```

Cada línea de entrada devuelve una línea JSON. No se escriben datos de registros ni números en logs remotos: no existe telemetría ni conexión de red implementada.

## Estado de verificación de este entorno

La sesión de desarrollo disponible es Linux y no contiene `dotnet`, `msbuild` ni compilador C#. Por ello, aquí se pudo preparar el código fuente y la configuración de publicación, pero **no se pudo compilar ni ejecutar el binario Windows**. No se entrega este código como un `.exe` ya probado. La compilación y pruebas en Windows son un criterio pendiente, no una validación implícita.

## Solicitudes JSON para las nuevas estadísticas

Llamadas:

```json
{"request_id":"cdr-01","operation":"summary_cdr","input":{"path":"C:\\Datos\\llamadas.xlsx","sheet_name":"CDR"},"options":{"subject_number":"5551234567"}}
```

SMS:

```json
{"request_id":"sms-01","operation":"summary_sms","input":{"path":"C:\\Datos\\mensajes.csv"},"options":{"subject_number":"5551234567"}}
```

El campo `subject_number` es opcional. Si no se proporciona, las estadísticas se calculan sin atribución a un abonado objetivo.


## Operaciones añadidas en C# Port 03

Validación de registros:

```json
{"request_id":"val-01","operation":"validate_records","input":{"path":"C:\\Datos\\llamadas.xlsx"}}
```

Normalización telefónica conservadora (no asigna país a números nacionales si no se solicita explícitamente):

```json
{"request_id":"phone-01","operation":"normalize_phones","input":{"path":"C:\\Datos\\llamadas.xlsx"},"options":{"fields":["origin","destination"],"assume_national":false}}
```

Para aportar contexto nacional explícito, se pueden indicar `national_country` y `assume_national:true`. La salida mantiene archivo, hoja y fila de origen. La normalización informa estado sintáctico y advertencias; no certifica que un número esté asignado o activo.

## Port 04 — estadísticas de ubicación y selección de comunicaciones

Se amplió el motor C# con tres operaciones conectadas al protocolo JSON:

- `summary_locations`: frecuencias por antena, área, número y día, con límites de interpretación explícitos.
- `compare_locations`: coincidencias de antena dentro de una ventana temporal configurable; conserva archivo, hoja y fila de ambas observaciones y advierte que no demuestra encuentro físico.
- `separate_communications`: extrae comunicaciones entre los números seleccionados y ordena los resultados cronológicamente, conservando la procedencia.

La batería Python de referencia y los contratos estáticos del port se ejecutaron en este entorno: 135 pruebas aprobadas. El entorno no dispone de `dotnet`, `csc` ni `mcs`; por ello no se afirma compilación ni ejecución del código C#.

## Port 06 — primera interfaz de escritorio Windows

Se añade `OTIS.Desktop`, una aplicación WinForms para Windows que consume directamente `OTIS.Engine` (no mantiene una segunda implementación de las operaciones). Incluye:

- Selección de archivos CSV, XLSX y XLSM.
- Campo opcional para seleccionar una hoja Excel por nombre.
- Selector de las 14 operaciones actualmente expuestas por el motor C#.
- Parámetros configurables como JSON, con validación antes de ejecutar.
- Ejecución fuera del hilo de interfaz para mantener la ventana receptiva.
- Visualización del resultado JSON y guardado local del resultado.
- Mensajes y tratamiento de errores en la interfaz.

La interfaz es una primera estación de trabajo funcional, no todavía una experiencia final de tablas analíticas ni una integración dentro de la cinta de Excel. Los resultados se guardan como JSON; la exportación tabular a hojas Excel y la navegación de doble clic a la fila fuente quedan pendientes.

### Publicación

`publicar_windows.ps1` publica ahora dos aplicaciones autónomas `win-x64`:

- `Dist\win-x64\OTIS.Cli\OTIS.Cli.exe`
- `Dist\win-x64\OTIS.Desktop\OTIS.Desktop.exe`

La publicación debe ejecutarse en Windows con .NET 10 SDK y los paquetes de targeting de Windows disponibles. Una vez publicadas, las aplicaciones no necesitan instalar .NET ni conectarse a Internet para procesar los archivos. Este entorno de desarrollo no tiene el SDK `dotnet`; por eso la compilación sigue pendiente y no se adjunta ningún ejecutable como si estuviera probado.

## Port 07 — resultados tabulares

La interfaz añade una vista de tabla filtrable y ordenable junto al JSON original. Los resultados tabulares se generan desde colecciones de objetos de la respuesta, aplanando campos anidados. El doble clic consulta y copia la procedencia archivo/hoja/fila cuando está presente. Esta acción no modifica el libro fuente ni navega todavía a una celda dentro de Excel. Ver `PORT_07_RESULTADOS_TABULARES.md`.

La verificación de compilación sigue pendiente: este entorno no contiene el SDK .NET ni compilador C#.

## Port 09 — acceso al archivo fuente y contador de filas

Se añade un botón contextual para abrir el archivo fuente correspondiente a la fila seleccionada, después de validar que existe. La ruta completa, hoja y número de fila se copian al portapapeles. Se incorpora un contador de filas visibles/total que responde al filtro. La exportación mantiene el criterio de exportar solo filas visibles. Esta función no modifica los originales.

**Límite:** aún no hay navegación automática a la celda exacta dentro de Excel; la referencia queda copiada para localización manual. La automatización COM se mantiene pendiente de compilación y prueba en Windows con Excel instalado.

## Port 10 — navegación a la fila fuente en Excel

Se añade el botón **Ir a fila en Excel** para resultados con archivo, hoja y fila de procedencia. En Windows con Excel de escritorio, utiliza automatización COM tardía para abrir el libro en modo solo lectura, desactivar macros y actualización de vínculos, activar la hoja y seleccionar la celda A de la fila de origen. Se conserva la apertura con aplicación predeterminada como alternativa. No se añade dependencia NuGet ni se exige Excel para el procesamiento normal.

**Pendiente de validación:** compilación C# y prueba de automatización en Windows con Excel real. No se afirma que esta función esté certificada hasta completar esas pruebas.
