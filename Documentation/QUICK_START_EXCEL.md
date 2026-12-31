# OTIS Análisis Basic — puesta en marcha en Excel para Windows

## Qué contiene esta entrega

Esta versión conecta desde la pestaña **OTIS Basic** las operaciones principales del motor Python. Cada ejecución incorpora los conjuntos de datos obtenidos como hojas tabulares nuevas dentro del mismo libro de trabajo activo. No se genera ningún informe ni libro XLSX independiente. La hoja original se conserva sin modificaciones.

La entrega contiene el código VBA y el XML de Ribbon. **No contiene un XLAM compilado ni firmado**: este entorno no dispone de Microsoft Excel/VBA para generar y probar un complemento binario. La integración final debe completarse una vez en Excel para Windows siguiendo estos pasos.

## Requisitos

- Windows 10/11.
- Microsoft Excel de escritorio (no Excel para la web).
- Python 3.10 o superior, agregado a PATH; o la ruta completa a `python.exe` en la variable de entorno `OTIS_PYTHON`.
- Dependencias instaladas desde la carpeta del proyecto:

```bat
python -m pip install -r requirements.txt
```

También puede ejecutar `INSTALAR_DEPENDENCIAS.bat` desde la carpeta del proyecto.

## Instalación inicial del complemento

1. Extraiga la carpeta `OTIS_Analisis_Basic` en una ubicación local estable, por ejemplo `C:\OTIS\OTIS_Analisis_Basic`. Evite carpetas temporales, OneDrive sincronizado durante la primera prueba y ubicaciones de red.
2. Abra Excel y cree un libro en blanco. Guárdelo como `OTIS_Basic.xlsm` dentro de la carpeta `OTIS_Analisis_Basic`.
3. Pulse `Alt+F11`. En el editor VBA, use **Archivo > Importar archivo** e importe los tres módulos de `Excel\VBA`:
   - `modOTISBridge.bas`
   - `modOTISErrors.bas`
   - `modOTISMain.bas`
4. Los archivos `.bas` están guardados en codificación Windows-1252 para que los mensajes en español se importen correctamente en el editor VBA. Si Excel solicita habilitar macros, permita únicamente este archivo local de confianza. No habilite acceso programático al proyecto VBA: OTIS no lo necesita.
5. Instale el XML de Ribbon de `Excel\Ribbon\customUI14.xml` en `OTIS_Basic.xlsm` con un editor RibbonX compatible con Office. Guarde y cierre el archivo.
6. En Excel, use **Guardar como > Complemento de Excel (*.xlam)** y guarde `OTIS_Basic.xlam` en la misma carpeta `OTIS_Analisis_Basic`. Cierre el libro fuente.
7. Agregue `OTIS_Basic.xlam` desde **Archivo > Opciones > Complementos > Administrar: Complementos de Excel > Ir > Examinar**. Active el complemento.
8. Abra otro libro con sus registros y active la hoja que desea analizar. La pestaña **OTIS Basic** debe aparecer en la cinta.

> Si `python` no se reconoce, configure `OTIS_PYTHON` con la ruta completa de `python.exe`, por ejemplo `C:\Users\USUARIO\AppData\Local\Programs\Python\Python312\python.exe`, y reinicie Excel.

## Uso

**Importante:** OTIS trabaja dentro del libro de registros activo. Cada análisis agrega hojas `OTIS_*` con tablas operativas; no crea informes ni libros independientes. Ejecute el complemento con el libro que contiene los registros activo, no con el propio archivo del complemento.

- **Leer registros / Validar datos / Resumen CDR / Resumen SMS / Antenas y ubicaciones / Normalizar teléfonos / Duplicados exactos / Buscar registros / Separar comunicaciones / Contactos comunes / Grafo de relaciones / Comparar ubicaciones:** trabajan con la hoja activa del libro de datos.
- Las operaciones que necesitan números muestran cuadros de entrada. Introduzca varios números separados por punto y coma (`;`). Separar comunicaciones y contactos/grafos requieren al menos dos números.
- **Comparar archivos:** seleccione exactamente dos archivos CSV/XLSX/XLSM.
- **Unir archivos:** seleccione uno o más archivos.
- Los resultados tabulares se incorporan al mismo libro activo como hojas `OTIS_*`; se mantienen los valores como texto durante la importación para preservar ceros iniciales e identificadores. Los registros mantienen la ruta del libro original, el nombre de la hoja y la fila real de Excel para facilitar la verificación de procedencia.
- La hoja original se exporta temporalmente a CSV UTF-8; el motor no escribe sobre la hoja de origen. Los archivos de intercambio se eliminan después de incorporarlos al libro.

## Primer ensayo recomendado

1. Abra `Examples\sample_cdr.csv` en Excel.
2. Active la hoja que contiene los encabezados y los tres registros de ejemplo.
3. Ejecute **Resumen CDR**. Cuando se solicite, deje vacío el número investigado para obtener estadísticas globales.
4. Compruebe que aparecen nuevas hojas `OTIS_*` en el mismo libro, con los conjuntos de datos obtenidos.
5. Ejecute **Validar datos** y **Resumen SMS** para comprobar las operaciones adicionales.

## Limitaciones conocidas de esta entrega

- La integración Ribbon/VBA aún requiere validación real en Excel para Windows; el XML y las correspondencias de callbacks sí se prueban automáticamente.
- El puente ejecuta Python de forma síncrona. No incorpora todavía timeout, cancelación ni barra de progreso; una operación prolongada puede mantener Excel ocupado.
- No se ha certificado Office de 32/64 bits ni distintas versiones de Excel.
- La exportación de la hoja activa utiliza los valores de celda y convierte fechas reconocidas por Excel a ISO local-neutral. Valores numéricos que Excel ya haya almacenado sin ceros iniciales no permiten recuperar esos ceros.
- Para resultados extremadamente grandes, los límites de filas/columnas y memoria de Excel siguen aplicando.

## Seguridad y manejo de datos

El procesamiento es local. No se transmiten registros a servicios externos. Las hojas de resultados pueden contener datos sensibles: guárdelos y compártalos conforme a las políticas aplicables. Los logs técnicos del motor no registran números, rutas ni contenido de filas.
