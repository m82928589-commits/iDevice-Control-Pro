$ErrorActionPreference = "Stop"
$project = Join-Path $PSScriptRoot "src/iDeviceControlPro.csproj"
$out = Join-Path $PSScriptRoot "publish"
if (Test-Path $out) { Remove-Item $out -Recurse -Force }
dotnet publish $project -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -o $out
if ($LASTEXITCODE -ne 0) { throw "Build fehlgeschlagen (dotnet exit code $LASTEXITCODE)." }
Write-Host "Fertig: $out/iDevice-Control-Pro.exe" -ForegroundColor Green
