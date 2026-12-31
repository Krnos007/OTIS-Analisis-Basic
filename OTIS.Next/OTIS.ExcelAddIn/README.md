# OTIS Excel Add-in

Complemento de Excel de 64 bits basado en Excel-DNA y en el motor compartido `OTIS.Engine`.

## Funciones de hoja incluidas en esta primera versión

- `=OTIS.NORMALIZARTELEFONO(A2)`: normaliza el número cuando puede hacerlo sin inventar un país para números nacionales ambiguos.
- `=OTIS.ESTADOTELEFONO(A2)`: devuelve el estado de validación sintáctica.
- `=OTIS.PAISDETELEFONO(A2)`: devuelve el país o región identificable por prefijo internacional.
- `=OTIS.CLAVEDECOMPARACION(A2)`: devuelve una clave normalizada para comparar teléfonos.
- `=OTIS.VERSION()`: devuelve la versión del complemento.

Las funciones procesan el valor recibido localmente. No envían datos a Internet ni modifican la celda de origen. La normalización es sintáctica y no verifica titularidad, asignación real ni disponibilidad de una línea telefónica.

## Instalación manual de desarrollo

1. Cerrar Excel.
2. Copiar el archivo `OTIS.ExcelAddIn-AddIn64-packed.xll` (el nombre se simplifica a `OTIS.ExcelAddIn.xll` en el paquete de distribución) a una carpeta local de confianza.
3. Abrir Excel de escritorio de 64 bits.
4. Ir a **Archivo → Opciones → Complementos**.
5. En **Administrar: Complementos de Excel**, pulsar **Ir… → Examinar…** y seleccionar el archivo XLL.
6. Aceptar y comprobar que las fórmulas OTIS aparecen en Excel.

Para quitarlo, volver a la misma pantalla, desmarcar el complemento y cerrar Excel.

## Compatibilidad

- Requiere Excel de escritorio para Windows; Excel para web y Mac no cargan este XLL.
- El XLL x64 requiere Office/Excel de 64 bits.
- La compilación se empaqueta con Excel-DNA y el motor .NET de OTIS. La ejecución no necesita conexión a Internet; la primera instalación debe realizarse desde una carpeta local.
- Esta primera entrega del complemento expone funciones de hoja. El panel de análisis, selección de archivos y escritura de resultados dentro de Excel se desarrollarán y validarán en fases posteriores.
