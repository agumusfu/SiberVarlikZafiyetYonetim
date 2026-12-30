$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$publishDir = Join-Path $root "artifacts\publish"
$payloadDir = Join-Path $root "src\SiberVarlik.Setup\Payload"
$payloadZip = Join-Path $payloadDir "AppPayload.zip"
$setupOutDir = Join-Path $root "setup"

Write-Host "[1/3] SiberVarlik.UI Release yayınlanıyor..." -ForegroundColor Cyan
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
dotnet publish (Join-Path $root "src\SiberVarlik.UI\SiberVarlik.UI.csproj") -c Release -r win-x64 --self-contained false -o $publishDir
if ($LASTEXITCODE -ne 0) { throw "SiberVarlik.UI Release yayınlama başarısız oldu." }

Write-Host "[2/3] Uygulama paketi (AppPayload.zip) sıkıştırılıyor..." -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path $payloadDir | Out-Null
if (Test-Path $payloadZip) { Remove-Item $payloadZip -Force }
Compress-Archive -Path (Join-Path $publishDir "*") -DestinationPath $payloadZip -CompressionLevel Optimal

Write-Host "[3/3] Tek dosya Windows Setup (SiberVarlik_Setup.exe) derleniyor..." -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path $setupOutDir | Out-Null
dotnet publish (Join-Path $root "src\SiberVarlik.Setup\SiberVarlik.Setup.csproj") -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o $setupOutDir
if ($LASTEXITCODE -ne 0) { throw "SiberVarlik.Setup yayınlama başarısız oldu." }

$exePath = Join-Path $setupOutDir "SiberVarlik_Setup.exe"
$sizeMb = [Math]::Round((Get-Item $exePath).Length / 1MB, 2)
Write-Host "TAMAMLANDI: $exePath ($sizeMb MB)" -ForegroundColor Green
