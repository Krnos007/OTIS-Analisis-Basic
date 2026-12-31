# OTIS Análisis Basic — repositorio de desarrollo

**Objetivo:** producto Windows local/offline con una aplicación independiente y un complemento integrado en Excel, ambos sobre el mismo motor analítico C#. La distribución prevista es un único instalador Windows con instalación opcional del complemento Excel.

## Estado real de esta base

El repositorio contiene el motor analítico C#, una aplicación WinForms, una CLI, la base histórica Python/VBA, documentación y pruebas de referencia. GitHub Actions valida automáticamente el código en Windows: pruebas Python, compilación .NET 10, pruebas de humo C# y publicación autocontenida `win-x64`. La última ejecución aprobada está vinculada al commit `e16ea60f79853b22da8b0a5c213290f2662308cf`.

**Estado:** existe una compilación Windows autocontenida y reproducible, con lectura CSV/XLSX y pruebas automatizadas. Se incorporó un proyecto Excel-DNA inicial y un instalador Inno Setup que instala OTIS Desktop y ofrece el complemento Excel como componente opcional. El nuevo flujo CI debe confirmar la generación de los dos XLL (32/64 bits) y del instalador antes de considerar esta distribución validada. La interfaz, la carga real del complemento y la desinstalación aún requieren pruebas en Windows con Excel instalado.

## Contenido

- `OTIS.Next/OTIS.Engine`: motor analítico C# compartido.
- `OTIS.Next/OTIS.Desktop`: primera aplicación gráfica WinForms.
- `OTIS.Next/OTIS.Cli`: interfaz de línea de comandos.
- `OTIS.Next/OTIS.Next.sln`: solución .NET.
- `Tests/`: pruebas Python del motor de referencia y contratos de integración.
- `Excel/`: recursos históricos RibbonX/VBA; no constituyen todavía un complemento instalable certificado.
- `.github/workflows/windows-ci.yml`: validación de referencia Python y compilación/publicación C# en Windows.

## Requisitos para desarrollo local

- Windows 10/11 x64.
- .NET 10 SDK para compilar C#.
- Python 3.10+ para las pruebas del motor de referencia.
- Excel de escritorio Windows únicamente para validar la futura integración y la navegación real en Excel.

## Instalador único de Windows

El proyecto `installer/OTIS.iss` define un instalador Inno Setup llamado `Instalar_OTIS.exe`. Instala siempre OTIS Desktop y presenta una casilla opcional para instalar y registrar el complemento de Excel. Si se selecciona, permite elegir Excel de 32 o 64 bits (la detección automática se usa como valor inicial), instala el XLL correspondiente y registra su carga para el usuario actual. El desinstalador elimina el registro de inicio del complemento y los archivos de OTIS.

El instalador es x64 porque la aplicación Desktop se publica para Windows x64; puede instalar el XLL x86 si Microsoft Excel es de 32 bits. Cuando se selecciona el complemento, el paquete incluye los instaladores oficiales de .NET 10 Desktop Runtime para x86 y x64, verifica sus hashes y firmas en CI e instala localmente la arquitectura correspondiente. Así, el equipo de destino no necesita descargar .NET ni disponer de conexión a Internet durante la instalación.

## Complemento de Excel (primera fase)

El proyecto `OTIS.Next/OTIS.ExcelAddIn`, basado en Excel-DNA 1.9.0, utiliza el mismo motor local `OTIS.Engine`. Expone funciones de hoja para normalización y validación sintáctica de teléfonos. La siguiente ampliación será el panel de análisis y la integración de operaciones completas dentro de Excel.

La compilación CI debe confirmar la generación de los XLL x86 y x64 y del instalador. La carga y desinstalación todavía requieren pruebas en equipos Windows con Excel de escritorio real.

## Compilación automática en GitHub

El repositorio ya está conectado al flujo de CI. No es necesario subir ZIPs ni iniciar manualmente cada compilación:

1. Cada cambio guardado en la rama `main` dispara GitHub Actions automáticamente.
2. El flujo ejecuta las pruebas Python, compila la solución .NET 10, ejecuta las pruebas de humo C#, publica Desktop, compila los XLL de Excel para 32/64 bits y genera el instalador Inno Setup.
3. Si todo termina correctamente, se genera el artefacto `OTIS-Installer-Windows-x64`, que contiene un único `Instalar_OTIS.exe`.

La compilación requiere Internet únicamente en el runner de GitHub para instalar el SDK y preparar el entorno. El ejecutable publicado es autocontenido; el procesamiento de archivos está diseñado para ser local y offline.

[Consultar las compilaciones y descargar el artefacto](https://github.com/Krnos007/OTIS-Analisis-Basic/actions).

## Compilar manualmente en Windows

Desde PowerShell, en `OTIS.Next`:

```powershell
.\publicar_windows.ps1
```

Los ejecutables publicados se guardan en `Dist/win-x64`. La solución usa .NET 10 y publica `win-x64`.

Para ejecutar las pruebas Python desde la raíz:

```powershell
python -m pip install -r requirements-dev.txt
python -m pytest -q
```

## Próximas fases obligatorias

1. Ampliar las pruebas C# y fixtures reales para CSV/XLSX, fechas, codificaciones, archivos grandes y operaciones analíticas.
2. Validar la interfaz WinForms y el comportamiento completo en Windows 10/11.
3. Ampliar el complemento Excel-DNA con cinta OTIS y panel de tareas, compartiendo `OTIS.Engine`.
4. Validar instalación, carga, fórmulas, registro y desinstalación en Excel de 32 y 64 bits.
5. Verificar apertura, lectura y escritura de libros reales y preservar los originales.
6. Validar rendimiento, trazabilidad y experiencia de instalación en Windows 10/11.

## Privacidad y operación offline

El diseño del motor es local. No se deben incorporar telemetría, servicios cloud, activación remota ni transmisión de los datos analizados. GitHub se utiliza para alojar el código y compilar artefactos; no para procesar los libros de trabajo del usuario. No subir datos reales, registros personales, archivos de investigación ni libros Excel sensibles al repositorio.

## Documentación

Consultar `OTIS.Next/README.md`, `OTIS.Next/Documentation/ESTADO_PORT_CSHARP.md` y los documentos de cada Port para conocer las capacidades y limitaciones de esta base.
