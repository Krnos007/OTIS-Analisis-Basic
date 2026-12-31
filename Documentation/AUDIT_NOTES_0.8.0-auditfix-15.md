# Auditfix-15 — Distribución equitativa del presupuesto de exploración

## Base verificada
- Origen: `OTIS_Analisis_Basic_0.8.0-auditfix-14.zip`.
- SHA-256 de origen: `5059e36a973ea308905db4e1c15bd2426c3e422e397c43b5fac367c1603d45ee`.
- La integridad ZIP de origen fue correcta; contenía 60 archivos.
- La ejecución de referencia antes de modificar: 100 pytest y 64 unittest.

## Defecto confirmado
`relationship_graph` recorría completamente un sujeto antes de iniciar el siguiente. Con un presupuesto global compartido, un sujeto con muchos vecinos podía consumir el presupuesto e impedir que los demás fueran explorados. La propia nota auditfix-14 documentaba esta limitación.

## Cambios
- Sustituido el recorrido secuencial por un planificador round-robin: cada sujeto activo recibe una visita de arista por turno.
- El orden interno de planificación es lexicográfico y no depende del orden de entrada de `subject_numbers`; el campo público conserva el orden de entrada.
- El presupuesto global sigue siendo un límite absoluto: `edge_visits` nunca supera `max_edge_visits`.
- El presupuesto no utilizado por sujetos sin trabajo se redistribuye automáticamente a los sujetos que aún tienen candidatos.
- Se conserva el BFS por sujeto, el control de ciclos, `max_levels`, `max_routes` y la distinción entre `routes_truncated` y `search_truncated`.
- Se añade `counts.edge_visits_by_subject` para hacer visible la distribución de visitas.
- La comprobación posterior al último presupuesto distingue agotamiento real de terminación exactamente en el límite, sin contabilizar como visita la sonda de trabajo pendiente.

## Pruebas nuevas
- Distribución round-robin con un sujeto de alto grado y otro de bajo grado.
- Independencia respecto al orden de entrada de sujetos.
- Redistribución cuando un sujeto no tiene aristas salientes.
- Independencia respecto al orden de los registros de entrada.

## Verificación ejecutada en este entorno Linux
- `python -m pytest -q`: **103 passed**.
- `python -m unittest discover -s Tests -q`: **64 tests, OK**.
- `python -m compileall -q Engine Tests`: código de salida 0.
- ZIP de origen íntegro y SHA-256 de origen coincidente.
- No se ejecutó Excel ni VBA real; no hay certificación Windows/Excel.

## Microprueba sintética adicional\n- 20.001 aristas dirigidas, dos sujetos seleccionados y presupuesto 1.000: 1.000 visitas exactas; distribución observada `B=1`, `A=999` (el sujeto B agotó su único candidato y el presupuesto restante se redistribuyó). Tiempo medido: 0,905 s; pico `tracemalloc`: 22.740.466 bytes. Medición única en este entorno, no benchmark ni RSS.\n\n## Limitaciones pendientes
- El presupuesto limita visitas de exploración, no la lectura de registros, la construcción del grafo ni el almacenamiento de eventos y procedencias.
- `directed_edges` y las rutas conservan procedencias por registro; conjuntos grandes pueden consumir memoria considerable.
- El puente VBA continúa usando `WScript.Shell.Run` síncrono sin timeout/cancelación ni progreso. La exportación CSV usa el texto mostrado de las celdas (`.Text`), lo que puede reflejar formato de visualización en lugar del valor subyacente. Ambos puntos requieren diseño y pruebas específicos en Excel/Windows antes de cambiar su comportamiento.
- No se realizaron pruebas de estrés de 100.000 a 1.000.000 de registros ni mediciones RSS.
- No se validó instalación, desinstalación, firma, Ribbon ni Office 32/64 bits.

## Interpretación
Una búsqueda incompleta no permite concluir que no existen rutas. La nueva distribución reduce el sesgo por orden de sujetos, pero no convierte el presupuesto de exploración en un límite de memoria o tiempo total.
