# Полная сборка Release: основной exe, payload для Setup, portable single-file, установщик.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

dotnet build .\RepoRar\RepoRar.csproj -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$portableWork = Join-Path $root 'Release_PortableWork'
if (Test-Path $portableWork) { Remove-Item $portableWork -Recurse -Force }
dotnet publish .\RepoRar\RepoRar.csproj -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false `
    -o $portableWork
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Copy-Item (Join-Path $portableWork 'RepoRar.exe') (Join-Path $root 'Release\RepoRar_Portable.exe') -Force
Remove-Item $portableWork -Recurse -Force

dotnet build .\RepoRar.Setup\RepoRar.Setup.csproj -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Готово:"
Write-Host "  " (Join-Path $root 'Release\RepoRar.exe')
Write-Host "  " (Join-Path $root 'Release\RepoRar_Portable.exe')
Write-Host "  " (Join-Path $root 'Release\RepoRar_Setup.exe')
