# Plan de madurez y aceptación de OTIS Análisis Basic

**Repositorio:** `Krnos007/OTIS-Analisis-Basic`  
**Base revisada:** commit `c25e972` (CI90 aprobada).  
**Objetivo:** convertir la base actual en una versión de uso real, instalable y verificablemente offline, sin confundir compilación con aceptación funcional.

## Estado confirmado

| Área | Estado comprobado | Lo que aún no demuestra |
|---|---|---|
| Motor C# | 14 operaciones disponibles; solución compila en CI y pruebas de humo pasan | Paridad completa con la herramienta histórica y validación con todos los formatos reales |
| Lectura | CSV, XLSX y XLSM; CSV con delimitadores habituales y UTF-8/Windows-1252 | Compatibilidad universal con libros complejos, dañados, protegidos o fórmulas sin valores calculados |
| Procedencia | Archivo, hoja y fila; extractor de referencias múltiples en exportación | Procedencia inequívoca para todos los resultados agregados y todas las operaciones |
| Desktop | WinForms; selección de operación, tabla, filtros y exportación | Prueba de aceptación visual/funcional en Windows 10 y 11 con conjuntos de datos representativos |
| Excel Add-in | Excel-DNA, cinta OTIS, funciones de teléfono y lanzamiento de Desktop con libro/hoja | Carga y uso real en Excel x86 y x64; integración aún no ejecuta todas las operaciones directamente en la cinta |
| Navegación | Automatización COM para abrir XLSX/XLSM en solo lectura y seleccionar fila | Validación real con Excel; CSV conserva apertura manual, no navegación a celda |
| Exportación | XLSX nuevo con Resumen, Resultados y Procedencia, filtros y primera fila congelada | Abrir y revisar archivos exportados en Excel de escritorio real |
| Instalador | Inno Setup, Desktop autónomo, XLL x86/x64 y runtimes incluidos en el paquete | Ejecución actual del empaquetado y prueba offline del artefacto de esta revisión |
| CI | CI90 aprobada | CI normal no genera el instalador; CI90 no probó la instalación |

## Trabajo pendiente, por prioridad

### P0 — Cerrar distribución offline

1. Ejecutar el workflow de publicación en Windows.
2. Confirmar que genera `Instalar_OTIS.exe` y que el tamaño/estructura del paquete es coherente.
3. Instalar con la salida de red bloqueada.
4. Comprobar Desktop, ambos XLL, runtime Desktop .NET 10, registro del complemento y desinstalación limpia.
5. Conservar el artefacto y registrar su SHA-256.
6. Probar el instalador en una máquina Windows limpia sin Python ni .NET preinstalados.

**Criterio de aprobación:** OTIS Desktop funciona sin instalar dependencias manualmente; si se instala el complemento, el runtime necesario queda instalado desde el propio paquete. Excel de escritorio sigue siendo un requisito externo para utilizar el complemento.

### P1 — Aceptación del complemento Excel

1. Instalar en Excel x64 y verificar que aparece la pestaña OTIS.
2. Probar Abrir OTIS, Analizar libro activo y las cinco funciones de hoja.
3. Repetir en Excel x86.
4. Probar CSV, XLSX y XLSM guardados; probar libro sin guardar y confirmar el mensaje correcto.
5. Confirmar que el libro original no se modifica y que la apertura desde Excel pasa ruta y hoja correctas.
6. Verificar registro, carga al reiniciar Excel, actualización y desinstalación.

**Límite funcional conocido:** la primera fase del complemento delega el análisis a OTIS Desktop. No se debe presentar como una suite que ejecuta ya las 14 operaciones dentro de la cinta o escribe resultados en hojas.

### P2 — Paridad y calidad de datos

1. Preparar un corpus de referencia anonimizado y controlado para CDR, SMS, ubicaciones y contactos.
2. Comparar salidas del motor histórico con C# para las operaciones equivalentes.
3. Probar fechas ambiguas, zonas horarias, celdas vacías, encabezados repetidos, teléfonos con ceros iniciales, codificaciones, delimitadores y filas malformadas.
4. Probar archivos grandes, límites de memoria, errores recuperables y cancelación.
5. Verificar que cada operación conserva archivo/hoja/fila, incluso en comparaciones, fusiones, deduplicación y resultados derivados.
6. Revisar explícitamente que los resultados estadísticos no conviertan coincidencias de antena o relaciones de números en afirmaciones de identidad o ubicación física.

### P3 — Experiencia de uso

1. Sustituir progresivamente el JSON avanzado por controles específicos y validados para cada operación.
2. Mejorar presentación de resultados: formatos de fecha/hora, teléfonos, conteos, advertencias y columnas.
3. Añadir progreso y cancelación en operaciones largas.
4. Mejorar mensajes para errores de formato, hoja inexistente, archivo bloqueado y falta de Excel.
5. Añadir ayuda contextual y ejemplos locales sin conexión.

### P4 — Seguridad, rendimiento y compatibilidad

1. Probar Windows 10 y 11 x64.
2. Confirmar que no hay telemetría, activación remota ni conexiones de red durante el análisis.
3. Revisar rutas largas, permisos limitados, carpetas con espacios/acentos y nombres de archivos Unicode.
4. Probar archivos grandes y operaciones de grafo con límites de recursos.
5. Validar que las fuentes siempre se abren en modo no destructivo y que OTIS nunca las sobrescribe.
6. Documentar claramente formatos admitidos, límites y arquitectura de Excel.

## Política de versión

No etiquetar como versión final ni entregar un instalador como maduro hasta completar P0 y P1. La aceptación completa de la herramienta requiere además P2. Los pasos P3/P4 pueden continuar después de una primera versión candidata, pero los errores críticos de seguridad, pérdida de datos o corrupción de fuentes bloquean cualquier entrega.

## Próxima secuencia de trabajo

1. Cerrar y verificar el workflow de empaquetado/offline.
2. Ejecutar la prueba real en Excel cuando haya una máquina con Excel disponible.
3. Construir el corpus de paridad y ampliar pruebas del motor.
4. Mejorar UX en función de las operaciones más usadas.
