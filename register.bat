@echo off
REM Yonetici olarak calistirin. DLL ile ayni klasorde olmali.
setlocal
set REGASM=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\RegAsm.exe
set DLL=%~dp0SwObjExporter.dll
if not exist "%DLL%" set DLL=%~dp0bin\Release\net48\SwObjExporter.dll
if not exist "%DLL%" set DLL=%~dp0bin\Debug\net48\SwObjExporter.dll
if not exist "%DLL%" (
  echo SwObjExporter.dll bulunamadi. Once projeyi derleyin.
  pause
  exit /b 1
)
"%REGASM%" /codebase "%DLL%"
echo.
echo Kayit tamam. SOLIDWORKS'u yeniden baslatin.
pause
