# Auditfix-14 — Presupuesto de exploración de rutas

## Cambios
- max_edge_visits: presupuesto global de aristas examinadas por búsqueda (200000 por defecto, 1–10000000).
- edge_visits cuenta cada candidato, incluso ciclos descartados. El límite se comprueba antes de visitar una arista adicional; terminar exactamente al límite no implica truncamiento si no queda trabajo.
- routes_truncated: se detectó una ruta adicional omitida. search_truncated: quedó trabajo sin explorar al agotar presupuesto. search_complete solo si ninguno de los dos indicadores está activo. truncated conserva significado conservador de resultados potencialmente incompletos.
- Orden lexicográfico determinista por nodo y reutilización de listas de vecinos ordenadas. El presupuesto se comparte entre sujetos y no garantiza representación uniforme de todos ellos.
- API JSON admite options.max_edge_visits; no se modificó Ribbon/VBA.

## Verificación
- 100 pytest, 64 unittest, compileall correcto.
- Siete pruebas nuevas: límites exactos, búsqueda sin resultados, límites independientes, ciclos, validación, determinismo y puente JSON.
- Microprueba sintética: 20.000 aristas salientes, presupuesto 1.000, 1.000 visitas, búsqueda incompleta, 0.570 s, pico Python tracemalloc 22.861.312 bytes en este entorno. Medición única, no benchmark comparativo ni medición de RSS.

## Limitaciones
- La carga, construcción y ordenación del grafo y la preparación de cronología/procedencia no están limitadas por max_edge_visits. No es un límite de memoria o tiempo total.
- El recorrido BFS con presupuesto global puede favorecer sujetos anteriores; un resultado incompleto no demuestra ausencia de conexión.
- El valor predeterminado es provisional. No se validó Windows, Excel ni rendimiento productivo. Se recomienda inspeccionar los indicadores nuevos antes de interpretar ausencia de rutas.
