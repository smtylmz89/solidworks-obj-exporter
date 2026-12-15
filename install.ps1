# SOLIDWORKS OBJ Exporter - build and install script
# Run as administrator by install.bat.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

function Fail($msg) {
    Write-Host ""
    Write-Host "ERROR: $msg" -ForegroundColor Red
    Read-Host "Press Enter to close"
    exit 1
}

Write-Host "== SOLIDWORKS OBJ Exporter setup ==" -ForegroundColor Cyan

# 1) Locate the SOLIDWORKS API folder
$candidates = @()
try {
    Get-ChildItem 'HKLM:\SOFTWARE\SolidWorks' -ErrorAction SilentlyContinue | ForEach-Object {
        $setup = Join-Path $_.PSPath 'Setup'
        $p = (Get-ItemProperty -Path $setup -Name 'SolidWorks Folder' -ErrorAction SilentlyContinue).'SolidWorks Folder'
        if ($p) { $candidates += (Join-Path $p 'api\redist') }
    }
} catch {}
$candidates += "$env:ProgramFiles\SOLIDWORKS Corp\SOLIDWORKS\api\redist"
$candidates += "$env:ProgramFiles\SolidWorks Corp\SolidWorks\api\redist"

$api = $candidates | Where-Object { Test-Path (Join-Path $_ 'SolidWorks.Interop.sldworks.dll') } | Select-Object -First 1
if (-not $api) { Fail "SOLIDWORKS API files not found. Is SOLIDWORKS installed?" }
Write-Host "SOLIDWORKS API: $api"

# 2) Compiler (.NET Framework 4 csc.exe that ships with Windows)
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$regasm = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\RegAsm.exe"
if (-not (Test-Path $csc)) { Fail ".NET Framework 4 compiler not found: $csc" }

# 3) Build
$out = Join-Path $root 'bin'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$dll = Join-Path $out 'SwObjExporter.dll'

Write-Host "Building..."
$cscArgs = @(
    '/nologo', '/codepage:65001', '/target:library', '/platform:x64', '/optimize+',
    "/out:$dll",
    "/link:$api\SolidWorks.Interop.sldworks.dll",
    "/link:$api\SolidWorks.Interop.swconst.dll",
    "/reference:$api\SolidWorks.Interop.swpublished.dll",
    '/reference:System.Windows.Forms.dll',
    '/reference:System.Drawing.dll',
    "$root\src\*.cs"
)
& $csc @cscArgs
if ($LASTEXITCODE -ne 0) { Fail "Build failed (see errors above). Close SOLIDWORKS if the DLL is in use." }
Copy-Item "$api\SolidWorks.Interop.swpublished.dll" $out -Force
Write-Host "Build OK: $dll" -ForegroundColor Green

# 4) COM registration
Write-Host "Registering..."
& $regasm /codebase /nologo $dll
if ($LASTEXITCODE -ne 0) { Fail "RegAsm registration failed." }

Write-Host ""
Write-Host "DONE. Restart SOLIDWORKS; the menu bar will show 'OBJ > Save as OBJ...'." -ForegroundColor Green
Read-Host "Press Enter to close"
