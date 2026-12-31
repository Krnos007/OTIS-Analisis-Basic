# auditfix-12 — compatibilidad temporal en contactos y grafos

Base: auditfix-11. Los rangos separan fechas con zona de las fechas sin zona. Las fechas conscientes se ordenan por instante; las ingenuas por hora civil. Cuando hay mezcla no se publica un rango global. La cronología de rutas mixtas es desconocida (null), no falsa. No se infiere zona horaria. Se conserva el conteo y la procedencia.

Limitación: una fecha sin zona no permite establecer orden absoluto. No se probó Excel/VBA en Windows. La búsqueda de rutas sigue sujeta a límites y no se optimizó en esta entrega.
