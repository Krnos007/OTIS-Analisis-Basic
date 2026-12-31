# Port 07 — resultados tabulares en escritorio

## Cambios

- Se añadió una pestaña **Tabla** junto a la pestaña **JSON**.
- La tabla busca colecciones de objetos habituales en las respuestas del motor (registros, resultados, coincidencias, contactos, nodos y aristas).
- Los objetos anidados se aplanan en columnas con nombres jerárquicos (`source.source_row`, por ejemplo).
- La cuadrícula permite ordenar por columnas y seleccionar filas.
- El filtro de texto reduce visualmente las filas sin alterar el resultado original.
- El doble clic muestra y copia al portapapeles la procedencia disponible: archivo, hoja y fila.
- El JSON íntegro se conserva y sigue siendo exportable.

## Límites explícitos

- El doble clic no automatiza Excel ni posiciona la selección en una celda; únicamente informa y copia la ubicación de origen.
- No se escribe todavía dentro del libro fuente. Esto evita modificarlo accidentalmente mientras se construye la exportación segura.
- Las operaciones cuya salida no contiene una colección de objetos muestran un mensaje en la tabla y conservan el detalle JSON.
- La compilación de C# y la ejecución de la interfaz requieren .NET 10 SDK y Windows; no se pudieron ejecutar en el entorno de desarrollo actual.

## Criterio de aceptación pendiente

En Windows, compilar `OTIS.Next.sln`, abrir CSV/XLSX de prueba, ejecutar `read_records`, `global_search` y `summary_cdr`, comprobar ordenamiento/filtro, y verificar que el doble clic copie correctamente archivo/hoja/fila. Después validar los demás esquemas de respuesta.
