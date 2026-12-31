# OTIS Excel Add-in

Complemento de Excel basado en Excel-DNA y en el motor compartido `OTIS.Engine`. Se generan paquetes XLL para Excel x86 y x64.

## Pestaña OTIS\n\nEl complemento incorpora una pestaña nativa **OTIS** en la cinta de Excel. El botón **Abrir OTIS** inicia la aplicación de escritorio instalada junto al complemento; **Acerca de OTIS** muestra la versión. La pestaña es el punto de entrada inicial: todavía no ejecuta análisis ni presenta un panel analítico dentro de Excel.\n\n## Funciones de hoja incluidas en esta primera versión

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
- Se genera un XLL x64 y otro x86; cada uno debe coincidir con la arquitectura de Excel, no necesariamente con la de Windows.
- El complemento .NET 10 requiere el .NET 10 Desktop Runtime de la misma arquitectura. El instalador general de OTIS incluye los instaladores oficiales x86/x64 y los instala sin conexión cuando se selecciona el complemento. Para una instalación manual del XLL, instala primero el .NET 10 Desktop Runtime adecuado.
- La compilación se empaqueta con Excel-DNA y el motor .NET de OTIS. Una vez instalado, el análisis no necesita conexión a Internet.
- Esta primera entrega del complemento expone funciones de hoja. El panel de análisis, selección de archivos y escritura de resultados dentro de Excel se desarrollarán y validarán en fases posteriores.
