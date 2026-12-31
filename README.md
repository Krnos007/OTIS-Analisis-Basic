# OTIS Análisis Basic — repositorio de desarrollo

**Objetivo:** producto Windows local/offline con dos modalidades: aplicación independiente y, en una fase posterior, complemento integrado en Excel. Ambas modalidades deberán compartir el motor analítico C#.

## Estado real de esta base

El repositorio contiene el motor analítico C#, una aplicación WinForms, una CLI, la base histórica Python/VBA, documentación y pruebas de referencia. GitHub Actions valida automáticamente el código en Windows: pruebas Python, compilación .NET 10, pruebas de humo C# y publicación autocontenida `win-x64`. La última ejecución aprobada está vinculada al commit `e16ea60f79853b22da8b0a5c213290f2662308cf`.

**Estado:** ya existe una compilación Windows autocontenida y reproducible, con lectura CSV/XLSX y pruebas de motor automatizadas. Todavía no es el producto final instalable: falta validar la interfaz en equipos Windows reales, completar pruebas de formatos y operaciones, y desarrollar el complemento Excel-DNA y el instalador. La automatización COM de navegación a Excel requiere validación con Excel de escritorio.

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

## Complemento de Excel (en desarrollo)

Se ha incorporado el proyecto `OTIS.Next/OTIS.ExcelAddIn`, basado en Excel-DNA 1.9.0 y el mismo motor local `OTIS.Engine`. La primera versión expone funciones de hoja para normalización y validación sintáctica de teléfonos. El flujo de Windows compila y empaqueta el programa Desktop y el XLL en un mismo artefacto cuando ambas compilaciones pasan.

**Todavía no se debe considerar el complemento como validado para producción:** falta confirmar la generación del XLL en CI y probar su carga y sus fórmulas en Excel de escritorio real. Esta primera fase no incluye aún un panel de análisis completo dentro de Excel ni un instalador integrado.

## Compilación automática en GitHub

El repositorio ya está conectado al flujo de CI. No es necesario subir ZIPs ni iniciar manualmente cada compilación:

1. Cada cambio guardado en la rama `main` dispara GitHub Actions automáticamente.
2. El flujo ejecuta las pruebas Python, compila la solución .NET 10, ejecuta las pruebas de humo C# y publica el ejecutable Desktop para Windows x64.
3. Si todo termina correctamente, se genera el artefacto `OTIS-Windows-x64` en la ejecución correspondiente.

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
3. Implementar el complemento Excel-DNA (XLL), cinta OTIS y panel de tareas, compartiendo `OTIS.Engine`.
4. Verificar apertura, lectura y escritura de libros reales en Excel 32/64 bits según la matriz de soporte elegida.
5. Preparar instalador offline y pruebas de instalación/desinstalación.
6. Validar rendimiento, trazabilidad y preservación de los libros originales.

## Privacidad y operación offline

El diseño del motor es local. No se deben incorporar telemetría, servicios cloud, activación remota ni transmisión de los datos analizados. GitHub se utiliza para alojar el código y compilar artefactos; no para procesar los libros de trabajo del usuario. No subir datos reales, registros personales, archivos de investigación ni libros Excel sensibles al repositorio.

## Documentación

Consultar `OTIS.Next/README.md`, `OTIS.Next/Documentation/ESTADO_PORT_CSHARP.md` y los documentos de cada Port para conocer las capacidades y limitaciones de esta base.
