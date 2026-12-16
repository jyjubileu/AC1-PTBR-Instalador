@echo off
rem Pede administrador (o jogo costuma ficar em Arquivos de Programas) e roda na pasta deste .bat
net session >nul 2>&1 || (set "BAT=%~f0" & powershell -NoProfile -Command "Start-Process -FilePath $env:BAT -Verb RunAs" & exit /b)
"%~dp0AC1_PTBR.exe" --uninstall "%~dp0."
echo.
pause
