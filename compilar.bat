@echo off
rem Compila o instalador com o csc que ja vem no Windows (.NET Framework 4). Gera AC1_PTBR_Instalador.exe (janela) e AC1_PTBR.exe (console, usado pelos .bat).
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
set OPT=/nologo /optimize+ /codepage:65001 /resource:ptbr.patch,ptbr.patch /r:System.Windows.Forms.dll /r:System.Drawing.dll
"%CSC%" %OPT% /target:winexe /win32manifest:admin.manifest /out:AC1_PTBR_Instalador.exe src\Installer.cs || goto erro
"%CSC%" %OPT% /target:exe /out:AC1_PTBR.exe src\Installer.cs || goto erro
echo Pronto.
pause
exit /b
:erro
echo Falhou.
pause
