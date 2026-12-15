# SOLIDWORKS OBJ Exporter - derleme ve kurulum betigi
# kur.bat tarafindan yonetici olarak calistirilir.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

function Fail($msg) {
    Write-Host ""
    Write-Host "HATA: $msg" -ForegroundColor Red
    Read-Host "Kapatmak icin Enter"
    exit 1
}

Write-Host "== SOLIDWORKS OBJ Exporter kurulumu ==" -ForegroundColor Cyan

# 1) SOLIDWORKS API klasorunu bul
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
if (-not $api) { Fail "SOLIDWORKS API dosyalari bulunamadi. SOLIDWORKS kurulu mu?" }
Write-Host "SOLIDWORKS API: $api"

# 2) Derleyici (Windows ile gelen .NET Framework 4 csc.exe)
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$regasm = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\RegAsm.exe"
if (-not (Test-Path $csc)) { Fail ".NET Framework 4 derleyicisi bulunamadi: $csc" }

# 3) Derle
$out = Join-Path $root 'bin'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$dll = Join-Path $out 'SwObjExporter.dll'

Write-Host "Derleniyor..."
$cscArgs = @(
    '/nologo', '/target:library', '/platform:x64', '/optimize+',
    "/out:$dll",
    "/link:$api\SolidWorks.Interop.sldworks.dll",
    "/link:$api\SolidWorks.Interop.swconst.dll",
    "/reference:$api\SolidWorks.Interop.swpublished.dll",
    '/reference:System.Windows.Forms.dll',
    '/reference:System.Drawing.dll',
    "$root\src\*.cs"
)
& $csc @cscArgs
if ($LASTEXITCODE -ne 0) { Fail "Derleme basarisiz (yukaridaki hatalara bakin)." }
Copy-Item "$api\SolidWorks.Interop.swpublished.dll" $out -Force
Write-Host "Derleme tamam: $dll" -ForegroundColor Green

# 4) COM kaydi
Write-Host "Kaydediliyor..."
& $regasm /codebase /nologo $dll
if ($LASTEXITCODE -ne 0) { Fail "RegAsm kaydi basarisiz." }

Write-Host ""
Write-Host "KURULUM TAMAM. SOLIDWORKS'u yeniden baslatin; menude 'OBJ > OBJ olarak kaydet...' gorunecek." -ForegroundColor Green
Read-Host "Kapatmak icin Enter"
