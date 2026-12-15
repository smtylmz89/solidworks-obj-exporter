@echo off
REM Run as administrator. Registers the Visual Studio build output.
setlocal
set REGASM=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\RegAsm.exe
set DLL=%~dp0SwObjExporter.dll
if not exist "%DLL%" set DLL=%~dp0bin\Release\net48\SwObjExporter.dll
if not exist "%DLL%" set DLL=%~dp0bin\Debug\net48\SwObjExporter.dll
if not exist "%DLL%" (
  echo SwObjExporter.dll not found. Build the project first.
  pause
  exit /b 1
)
"%REGASM%" /codebase "%DLL%"
echo.
echo Registered. Restart SOLIDWORKS.
pause
