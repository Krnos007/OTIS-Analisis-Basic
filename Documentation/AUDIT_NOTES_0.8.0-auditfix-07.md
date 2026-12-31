# OTIS Análisis Basic — auditfix-07

## Alcance

Auditoría de integridad de serialización JSON y validación del identificador de correlación. Base: `0.8.0-auditfix-06`. Se conserva la entrega anterior sin sobrescribirla.

## Hallazgos y correcciones

1. **Colisión de claves al serializar diccionarios.** La conversión previa transformaba todas las claves a texto. Por ejemplo, las claves `1` y `"1"` terminaban con el mismo nombre JSON y una de las entradas podía sobrescribir a la otra silenciosamente. Ahora la conversión detecta la colisión y falla explícitamente con `ValueError`, evitando pérdida silenciosa.
2. **Decimal no finito.** `Decimal` también admite `NaN`, `Infinity` y `-Infinity`. Antes se convertían en texto, mientras los floats no finitos se convertían en `null`. Ahora los Decimal no finitos también se convierten en `null`; los Decimal finitos siguen serializándose como texto para conservar precisión.
3. **Identificador booleano.** En Python, `bool` hereda de `int`, por lo que `True`/`False` pasaban la validación de `request_id`. Ahora se rechazan expresamente; se admiten texto o enteros, no booleanos.

## Pruebas incorporadas

- Decimal `NaN`, `Infinity` y `-Infinity` se convierten en `null` y producen JSON estricto.
- Colisión de claves `1` y `"1"` rechazada.
- `request_id=True` rechazado como `INVALID_REQUEST`.

## Validación ejecutada

- `pytest -q`: **75 passed**.
- `python -m unittest discover -s Tests -q`: **49 tests OK**.
- `python -m compileall -q Engine Tests`: correcto.
- La suite `unittest` no recoge las tres nuevas funciones de prueba pytest, por eso conserva 49 pruebas.

## Limitaciones pendientes

- No se ejecutó Excel/VBA/Ribbon en Windows; no se modificó el puente VBA en esta ronda porque un cambio de timeout requiere pruebas reales de terminación de procesos y recuperación en Windows.
- Sin pruebas de carga masiva ni mediciones de memoria.
- No se certifica XLAM ni instalador.
