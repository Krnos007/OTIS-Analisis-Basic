# OTIS Análisis Basic — repositorio de desarrollo

**Objetivo:** producto Windows local/offline con dos modalidades: aplicación independiente y, en una fase posterior, complemento integrado en Excel. Ambas modalidades deberán compartir el motor analítico C#.

## Estado real de esta base

Este repositorio parte de la entrega C# Port 10 y añade configuración inicial de GitHub Actions. Incluye el motor C#, una aplicación WinForms inicial, una CLI, la base histórica Python/VBA, documentación y pruebas de referencia.

**No es todavía el producto final instalable.** En esta base aún no se incluye un complemento Excel-DNA implementado ni un instalador MSI/EXE terminado. La navegación y automatización con Excel deben verificarse en Windows con Excel de escritorio. La compilación C# tampoco estaba certificada antes de la primera ejecución de GitHub Actions.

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

## Compilar en GitHub

1. Crear un repositorio **privado** llamado `OTIS-Analisis-Basic`.
2. Descomprimir este paquete.
3. Subir **el contenido interior de la carpeta `OTIS_Analisis_Basic`** a la raíz del repositorio (incluida la carpeta oculta `.github`). No subir el ZIP dentro del repositorio como único archivo.
4. En GitHub, abrir **Actions** y habilitar los workflows si GitHub lo solicita.
5. Hacer un commit/push a `main` o `master`, o ejecutar manualmente `OTIS Windows CI`.
6. Revisar ambos trabajos. Si terminan correctamente, abrir la ejecución y descargar el artefacto `OTIS-win-x64`.

La primera compilación restaura el SDK y los componentes de compilación en el runner de GitHub, por lo que requiere Internet en GitHub Actions. Los ejecutables publicados son autocontenidos y el procesamiento local está diseñado para funcionar sin Internet.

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

1. Conseguir una compilación C# limpia en el workflow Windows y corregir los errores que aparezcan.
2. Añadir pruebas unitarias C# y fixtures CSV/XLSX.
3. Implementar el complemento Excel-DNA (XLL), cinta OTIS y panel de tareas, compartiendo `OTIS.Engine`.
4. Verificar apertura, lectura y escritura de libros reales en Excel 32/64 bits según la matriz de soporte elegida.
5. Preparar instalador offline y pruebas de instalación/desinstalación.
6. Validar rendimiento, trazabilidad y preservación de los libros originales.

## Privacidad y operación offline

El diseño del motor es local. No se deben incorporar telemetría, servicios cloud, activación remota ni transmisión de los datos analizados. GitHub se utiliza para alojar el código y compilar artefactos; no para procesar los libros de trabajo del usuario. No subir datos reales, registros personales, archivos de investigación ni libros Excel sensibles al repositorio.

## Documentación

Consultar `OTIS.Next/README.md`, `OTIS.Next/Documentation/ESTADO_PORT_CSHARP.md` y los documentos de cada Port para conocer las capacidades y limitaciones de esta base.
