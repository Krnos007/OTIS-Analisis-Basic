# Port 09 — acceso a fuente y control de filas

La estación de escritorio añade un acceso explícito al archivo que originó el registro seleccionado:

- El botón **Abrir fuente de fila seleccionada** comprueba que la ruta exista y abre el archivo con la aplicación predeterminada de Windows.
- Copia al portapapeles la ruta completa, hoja y fila de origen para facilitar la localización manual.
- El botón solo se habilita cuando la fila contiene `source_file` y `source_row`.
- El contador muestra filas visibles frente al total y se actualiza al filtrar.
- La exportación XLSX continúa incluyendo solo filas y columnas visibles.
- La fuente se abre sin editarse ni sobrescribirse.

## Límite explícito

Esta versión **no navega automáticamente a una celda dentro de Excel**. Abrir el libro y copiar la referencia permite localizar el registro, pero la navegación exacta requiere automatización COM/Excel en Windows y pruebas con Excel de escritorio instalado. CSV se abre con la aplicación asociada al tipo de archivo.

La función usa `Process.Start` con `UseShellExecute=true`; no realiza llamadas de red ni requiere paquetes externos. La compilación y prueba funcional en Windows siguen pendientes en el entorno actual.
