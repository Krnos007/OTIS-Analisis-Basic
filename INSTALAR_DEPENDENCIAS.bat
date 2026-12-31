@echo off
setlocal
cd /d "%~dp0"
echo ================================================
echo OTIS Analisis Basic - Instalacion de dependencias
echo ================================================
where python >nul 2>nul
if errorlevel 1 (
  echo ERROR: Python no aparece en PATH.
  echo Instale Python 3.10 o superior y active la opcion Add Python to PATH.
  pause
  exit /b 1
)
python --version
python -m pip install --upgrade pip
if errorlevel 1 goto :error
python -m pip install -r requirements.txt
if errorlevel 1 goto :error
echo.
echo Dependencias instaladas correctamente.
echo Ahora puede seguir Documentation\QUICK_START_EXCEL.md.
pause
exit /b 0
:error
echo.
echo ERROR: No se pudieron instalar las dependencias.
pause
exit /b 1
