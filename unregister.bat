@echo off
REM Yonetici olarak calistirin.
setlocal
set REGASM=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\RegAsm.exe
set DLL=%~dp0SwObjExporter.dll
if not exist "%DLL%" set DLL=%~dp0bin\Release\net48\SwObjExporter.dll
if not exist "%DLL%" set DLL=%~dp0bin\Debug\net48\SwObjExporter.dll
"%REGASM%" /u "%DLL%"
pause
