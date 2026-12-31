# =====================================================================
#  OpsToolbox - one-click publish script
# =====================================================================
#  Builds the project and packs it into a self-contained, single-file,
#  admin-elevated win-x64 EXE. Visual Studio is NOT required.
#
#  Requirements (run on Windows):
#    1. Install the .NET 8 SDK (free).
#       - Official download: https://dotnet.microsoft.com/download/dotnet/8.0
#       - Install the ".NET SDK 8.0.x" package.
#    2. Run this script from the project root directory (ops-toolbox/).
#
#  Usage (PowerShell, inside this folder):
#      .\Publish.ps1
#
#  Output:
#      ops-toolbox\dist\OpsToolbox.exe   (self-contained single file,
#                                        portable to any Windows 10/11)
# =====================================================================

$ErrorActionPreference = 'Stop'

# Project root is the directory containing this script.
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$proj = Join-Path $root 'src\OpsToolbox\OpsToolbox.csproj'
$out  = Join-Path $root 'dist'

Write-Host '==============================================' -ForegroundColor Cyan
Write-Host '  Compiling and publishing OpsToolbox (single) ' -ForegroundColor Cyan
Write-Host '==============================================' -ForegroundColor Cyan

# Locate a dotnet host that actually has an SDK installed. (Uninstalling Visual Studio
# may remove the SDK that came with it, so also check common standalone install folders.)
$dotnet = $null
$candidates = @()
$dotnetCommand = Get-Command dotnet -ErrorAction SilentlyContinue
if ($dotnetCommand) { $candidates += $dotnetCommand.Source }
$candidates += (Join-Path $env:USERPROFILE '.dotnet\dotnet.exe')
$candidates += 'D:\dotnet8-sdk\dotnet.exe'

foreach ($candidate in $candidates) {
    if (-not $candidate -or -not (Test-Path -LiteralPath $candidate)) { continue }
    $sdks = & $candidate --list-sdks 2>$null
    if ($LASTEXITCODE -eq 0 -and $sdks) {
        $dotnet = $candidate
        break
    }
}

if (-not $dotnet) {
    Write-Error 'No .NET SDK was found. Install the standalone .NET 8 SDK: https://dotnet.microsoft.com/download/dotnet/8.0' -ErrorAction Stop
}
Write-Host "Using dotnet: $dotnet" -ForegroundColor DarkGray

# Publish: win-x64, self-contained, single file, compression enabled.
& $dotnet publish $proj `
    --configuration Release `
    --runtime win-x64 `
    --self-contained true `
    --output $out `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true

if ($LASTEXITCODE -ne 0) {
    Write-Error 'dotnet publish failed. Review the error messages above.' -ErrorAction Stop
}

$exe = Join-Path $out 'OpsToolbox.exe'
if (-not (Test-Path $exe)) {
    Write-Error "Publish finished but output not found: $exe" -ErrorAction Stop
}

$size = [math]::Round((Get-Item $exe).Length / 1MB, 1)
Write-Host ''
Write-Host 'OK - build succeeded!' -ForegroundColor Green
Write-Host "  Executable: $exe"   -ForegroundColor Cyan
Write-Host "  Size:       $size MB" -ForegroundColor Cyan
Write-Host ''
Write-Host 'Copy OpsToolbox.exe to any Windows 10/11 and double-click (UAC prompt will appear).' -ForegroundColor Yellow
