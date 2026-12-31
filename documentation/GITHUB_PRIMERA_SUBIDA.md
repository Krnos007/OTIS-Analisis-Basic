# Primera subida a GitHub

- Repositorio: `OTIS-Analisis-Basic` (privado recomendado).
- Rama inicial: `main`.
- Subir el contenido de esta carpeta en la raíz, no el ZIP como único archivo.
- Asegurarse de incluir `.github/workflows/windows-ci.yml`.
- No subir libros Excel de trabajo ni datos reales.
- Después del primer push: pestaña Actions → `OTIS Windows CI`.

El workflow intenta compilar/publicar en un runner Windows. El resultado del workflow es la primera evidencia de compilación real; no asumir que el ejecutable está validado hasta que el job termine en verde y se pruebe en una PC Windows.
