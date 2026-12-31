# C# Port 10 — navegación a la fila fuente en Excel

## Cambio

La aplicación de escritorio incorpora el botón **Ir a fila en Excel**. Cuando la fila seleccionada contiene `source_file`, `source_sheet` y `source_row`, la acción:

1. Comprueba que el archivo exista y sea XLSX/XLSM.
2. Comprueba que se ejecute en Windows y que esté registrado Microsoft Excel de escritorio.
3. Inicia una instancia de Excel mediante automatización COM tardía (sin agregar una dependencia NuGet ni referencia de Office al motor).
4. Abre el libro en modo solo lectura, desactiva la ejecución de macros para esta apertura y desactiva la actualización de vínculos externos.
5. Activa la hoja indicada y selecciona la celda A de la fila de origen, desplazando la vista hasta ella.

Se mantiene **Abrir archivo fuente** como alternativa para CSV y equipos sin Excel. La automatización solo se intenta al pulsar el botón; el motor analítico continúa sin depender de Excel.

## Límites y seguridad

- Requiere Windows y Excel de escritorio instalado y registrado como `Excel.Application`.
- No se ha probado en Excel real desde este entorno; requiere validación manual en Windows.
- La apertura es de solo lectura y no guarda cambios en el original.
- La automatización establece `AutomationSecurity = 3` antes de abrir el libro para impedir la ejecución de macros del archivo.
- No se implementa todavía navegación a una columna específica porque la procedencia actual conserva número de fila, pero no la dirección de celda original.
- Para resultados agregados o filas que combinan varias fuentes, solo se habilita la navegación cuando hay una referencia de procedencia inequívoca en la fila mostrada.

## Verificación de esta entrega

Se realizaron comprobaciones estáticas del flujo, guardas de plataforma, apertura `ReadOnly`, desactivación de macros y vínculos, activación de hoja y selección de fila. La compilación C# y la prueba COM en Excel quedan pendientes porque el entorno no contiene SDK .NET ni Microsoft Excel.
