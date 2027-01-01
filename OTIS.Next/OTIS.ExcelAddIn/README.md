# OTIS Excel Add-in

Complemento de Excel basado en Excel-DNA y en el motor compartido `OTIS.Engine`. Se generan paquetes XLL para Excel x86 y x64.

## Pestaña OTIS

El complemento incorpora una pestaña nativa **OTIS** en la cinta de Excel:

- **Abrir OTIS:** inicia la aplicación de escritorio sin seleccionar un libro.
- **Analizar libro activo:** transmite a OTIS la ruta local del libro abierto y el nombre de la hoja activa. La aplicación abre el contexto recibido para que el usuario seleccione la operación y ejecute el análisis.
- **Acerca de OTIS:** muestra la versión del complemento.

La integración admite libros guardados localmente en formato XLSX/XLSM y archivos CSV. Los libros sin guardar deben guardarse primero. El complemento no transmite el contenido del libro por la red ni escribe sobre el libro fuente. El análisis se ejecuta en OTIS Desktop.

## Módulos disponibles en la cinta

La pestaña OTIS incluye un menú **Módulos de análisis** con acceso directo a los 14 módulos del escritorio. Al abrir un módulo desde Excel, OTIS recibe el libro y la hoja activos cuando hay un libro guardado compatible; si no hay libro activo, abre el módulo para que se añadan archivos desde el escritorio.

## Si no aparece la pestaña OTIS

1. Cierra todas las ventanas de Excel antes de instalar o reparar OTIS.
2. En el instalador, deja marcada la opción **Instalar y activar el complemento OTIS para Microsoft Excel**. Esta opción viene seleccionada por defecto.
3. Termina la instalación y vuelve a abrir Excel.
4. Si no aparece, entra en **Archivo → Opciones → Complementos**. En **Administrar: Complementos de Excel**, pulsa **Ir…** y comprueba que OTIS está marcado. Si no figura, pulsa **Examinar…** y selecciona:
   - Excel de 64 bits: `C:\\Program Files\\OTIS Análisis Basic\\ExcelAddIn\\OTIS.ExcelAddIn.xll`
   - Excel de 32 bits: `C:\\Program Files\\OTIS Análisis Basic\\ExcelAddIn\\OTIS.ExcelAddIn-x86.xll`
5. Revisa también **Administrar: Elementos deshabilitados**. Excel puede deshabilitar el componente de interfaz de Excel-DNA después de un fallo de carga; si aparece allí, vuelve a habilitarlo y reinicia Excel.

Si la pestaña sigue sin aparecer, comprueba que el XLL de la arquitectura instalada coincide con la arquitectura de Excel, no con la de Windows.

## Funciones de hoja incluidas en esta primera versión

- `=OTIS.NORMALIZARTELEFONO(A2)`: normaliza el número cuando puede hacerlo sin inventar un país para números nacionales ambiguos.
- `=OTIS.ESTADOTELEFONO(A2)`: devuelve el estado de validación sintáctica.
- `=OTIS.PAISDETELEFONO(A2)`: devuelve el país o región identificable por prefijo internacional.
- `=OTIS.CLAVEDECOMPARACION(A2)`: devuelve una clave normalizada para comparar teléfonos.
- `=OTIS.VERSION()`: devuelve la versión del complemento.

Las funciones procesan el valor recibido localmente. No envían datos a Internet ni modifican la celda de origen. La normalización es sintáctica y no verifica titularidad, asignación real ni disponibilidad de una línea telefónica.

## Instalación manual de desarrollo

1. Cerrar Excel.
2. Copiar el archivo XLL empaquetado correspondiente a la arquitectura de Excel a una carpeta local.
3. Abrir Excel de escritorio.
4. Ir a **Archivo → Opciones → Complementos**.
5. En **Administrar: Complementos de Excel**, pulsar **Ir… → Examinar…** y seleccionar el archivo XLL.
6. Aceptar y comprobar que aparece la pestaña OTIS.

Para quitarlo, volver a la misma pantalla, desmarcar el complemento y cerrar Excel.
