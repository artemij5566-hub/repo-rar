param(
    [Parameter(Mandatory = $true)][string] $ReleaseDir,
    [Parameter(Mandatory = $true)][string] $OutZip
)

$ErrorActionPreference = 'Stop'
$ReleaseDir = (Resolve-Path -LiteralPath $ReleaseDir).Path
$outParent = Split-Path -Parent $OutZip
if (-not (Test-Path -LiteralPath $outParent)) {
    New-Item -ItemType Directory -Force -Path $outParent | Out-Null
}

$exclude = @(
    'RepoRar_Setup.exe',
    'RepoRar_Portable.exe',
    'Install-RepoRar.ps1',
    'README-Release.txt'
)
$files = Get-ChildItem -LiteralPath $ReleaseDir -File |
    Where-Object { $exclude -notcontains $_.Name }

if ($files.Count -eq 0) {
    Write-Error "Release folder has no files to zip: $ReleaseDir"
}

if (Test-Path -LiteralPath $OutZip) {
    Remove-Item -LiteralPath $OutZip -Force
}

$paths = @($files | ForEach-Object { $_.FullName })
Compress-Archive -Path $paths -DestinationPath $OutZip -CompressionLevel Optimal -Force
$len = (Get-Item -LiteralPath $OutZip).Length
Write-Host ('Payload: {0} ({1} bytes)' -f $OutZip, $len)
