# Build Win64 MSI (WiX 5) for Default Apps / file association installs.
# Requires: .NET SDK, `dotnet tool install -g wix`, and WixToolset.UI.wixext (auto-added).
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$csproj = Join-Path $root "src\Rucha.App\Rucha.App.csproj"
$publish = Join-Path $root "artifacts\RuchaZip-win-x64"
$wixDir = Join-Path $root "packaging\wix"
$msi = Join-Path $root "artifacts\RuchaZip-Setup-x64.msi"

# Read version from csproj
[xml]$proj = Get-Content $csproj
$version = $proj.Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if (-not $version) { throw "Version not found in Rucha.App.csproj" }

Write-Host "Version: $version"
Write-Host "Publish -> $publish"

dotnet publish $csproj -c Release -r win-x64 --self-contained false -o $publish
Get-ChildItem $publish -Include *.pdb,*.log -Recurse -ErrorAction SilentlyContinue | Remove-Item -Force

$wix = Get-Command wix -ErrorAction SilentlyContinue
if (-not $wix) {
    Write-Host "Installing WiX CLI tool..."
    dotnet tool install -g wix --version 5.0.2
}

Push-Location $wixDir
try {
    if (-not (Test-Path ".wix\extensions\WixToolset.UI.wixext")) {
        wix extension add WixToolset.UI.wixext/5.0.2
    }

    if (Test-Path $msi) { Remove-Item $msi -Force }

    wix build `
        (Join-Path $wixDir "Package.wxs") `
        -arch x64 `
        -d "ProductVersion=$version" `
        -b "publish=$publish" `
        -b "packaging=$wixDir" `
        -o $msi `
        -ext WixToolset.UI.wixext
}
finally {
    Pop-Location
}

if (-not (Test-Path $msi)) { throw "MSI not produced: $msi" }

$hash = (Get-FileHash $msi -Algorithm SHA256).Hash.ToLowerInvariant()
$size = (Get-Item $msi).Length
Write-Host "MSI: $msi"
Write-Host "Size: $size"
Write-Host "SHA256: $hash"
Write-Host "Install: msiexec /i `"$msi`""
Write-Host "After GitHub release upload, update packaging/winget with InstallerType: wix."
