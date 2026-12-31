@echo off
setlocal
cd /d "%~dp0"
echo ================================================
echo OTIS Analisis Basic - Verificacion local
echo ================================================
python --version
if errorlevel 1 goto :error
python -m pip install -r requirements-dev.txt
if errorlevel 1 goto :error
python -m pytest -q
if errorlevel 1 goto :error
python -m unittest discover -s Tests -q
if errorlevel 1 goto :error
python -m compileall -q Engine Tests
if errorlevel 1 goto :error
echo.
echo Verificacion completada correctamente.
pause
exit /b 0
:error
echo.
echo ERROR: La verificacion fallo. Revise el mensaje anterior.
pause
exit /b 1
