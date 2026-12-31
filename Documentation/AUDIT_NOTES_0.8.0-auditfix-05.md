# OTIS Análisis Basic — auditfix-05

## Alcance

Ronda de auditoría centrada en estadísticas SMS y comparación temporal de observaciones de antena. La base es `0.8.0-auditfix-04`; se mantienen las entregas anteriores sin sobrescribirlas.

## Hallazgos y correcciones

1. **SMS dirigido al mismo número de origen y destino.** La lógica anterior usaba `if/elif` y clasificaba el evento en una sola dirección. Ahora evalúa ambos extremos independientemente: un evento autocontenido cuenta una vez como SMS total, una vez en el extremo saliente y una vez en el entrante. No se inventa un contacto externo.
2. **Comparación de un número consigo mismo.** Se evita producir coincidencias artificiales cuando `number_a` y `number_b` son iguales; ambos valores deben estar informados.
3. **Fechas con y sin zona horaria.** La comparación de antenas separa timestamps conscientes de zona horaria de timestamps sin zona. No compara entre sí ambos grupos, porque no existe una base segura para inferir la zona de los timestamps ingenuos. Los timestamps conscientes se siguen comparando por instante.

## Pruebas incorporadas

- SMS con origen y destino iguales: un evento, ambos roles de extremo y cero contactos externos.
- Comparación de antena con el mismo número en ambos argumentos: cero coincidencias.
- Comparación entre fecha ISO sin zona y fecha ISO con `+00:00`: no se mezclan ni provocan error.

## Validación ejecutada

- `pytest -q`: 69 passed.
- `python -m unittest discover -s Tests -q`: 49 tests OK.
- `python -m compileall -q Engine Tests`: correcto.

Estas pruebas se ejecutaron en el entorno Python disponible. No sustituyen pruebas de instalación, VBA, Ribbon ni automatización de Excel en Windows.

## Limitaciones pendientes

- Los registros de fecha sin zona horaria no se convierten a una zona local supuesta.
- La comparación de antenas puede generar una cantidad elevada de resultados si hay muchas observaciones dentro de la ventana; el tamaño de salida puede dominar el coste.
- Deben seguir auditándose fechas ambiguas, validación de formatos de proveedor, límites de memoria, entradas malformadas y compatibilidad real con Excel.
