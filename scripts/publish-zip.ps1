# Build portable zip for scoop/winget. Run from repo root.
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root "artifacts\RuchaZip-win-x64"
$zip = Join-Path $root "artifacts\RuchaZip-win-x64.zip"

dotnet publish (Join-Path $root "src\Rucha.App\Rucha.App.csproj") `
  -c Release -r win-x64 --self-contained false -o $out

if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path (Join-Path $out "*") -DestinationPath $zip
$hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
Write-Host "ZIP: $zip"
Write-Host "SHA256: $hash"
Write-Host "Paste into packaging/scoop/rucha-zip.json and packaging/winget/bossxor.RuchaZip.yaml after GitHub release upload."
