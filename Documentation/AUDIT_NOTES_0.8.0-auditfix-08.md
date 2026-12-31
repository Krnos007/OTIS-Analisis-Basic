# OTIS Análisis Basic — auditfix-08

## Alcance

Auditoría de interpretación temporal de registros procedentes de Excel y CSV. Base: `0.8.0-auditfix-07`; las entregas anteriores se conservan intactas.

## Hallazgo y corrección

`parse_datetime` retornaba inmediatamente cuando `normalized['date']` era un objeto `datetime` o `date`. En hojas Excel es habitual que la fecha esté en una celda y la hora en otra. Si la fecha llegaba como `datetime` a medianoche, la hora separada se descartaba y los análisis por franja horaria podían clasificar incorrectamente el evento.

La función ahora:

- Combina fechas `date` con una hora separada válida.
- Combina objetos `datetime` situados exactamente a medianoche con una hora separada válida.
- Conserva la hora del `datetime` cuando ya contiene una hora distinta de medianoche.
- Acepta objetos `time`, formatos ISO y horas `HH:MM` / `HH:MM:SS`.
- No oculta una hora separada inválida: devuelve `None` para que la validación pueda señalar el registro.

## Pruebas

- Fecha Excel a medianoche + hora separada `14:35`.
- Fecha Python + hora `14:35:12`.
- `datetime` con hora real + columna hora contradictoria: prevalece el valor completo de datetime.
- Hora inválida `25:99`: no se interpreta como medianoche.

## Validación ejecutada

- `pytest -q`: **78 passed**.
- `python -m unittest discover -s Tests -q`: **52 tests OK**.
- `python -m compileall -q Engine Tests`: correcto.

## Limitaciones

No se ejecutó Excel/VBA/Ribbon en Windows. No se realizaron pruebas de carga masiva ni mediciones de memoria en esta ronda. La interpretación de fechas ambiguas en texto (por ejemplo `01/02/2026`) sigue dependiendo de los formatos admitidos y no se infiere una configuración regional automáticamente.
