# Installs Repo rar from the current folder (Release) to %LOCALAPPDATA%\RepoRar and adds a Desktop shortcut.
$ErrorActionPreference = 'Stop'
$src = $PSScriptRoot
$dst = Join-Path $env:LOCALAPPDATA 'RepoRar'
New-Item -ItemType Directory -Force -Path $dst | Out-Null

Get-ChildItem -LiteralPath $src -File |
    Where-Object { $_.Extension -in '.dll', '.exe', '.pdb', '.json' } |
    Copy-Item -Destination $dst -Force

$exe = Join-Path $dst 'RepoRar.exe'
if (-not (Test-Path -LiteralPath $exe)) {
    Write-Error "RepoRar.exe not found. Запустите этот скрипт из папки Release с результатом сборки."
}

$wsh = New-Object -ComObject WScript.Shell
$desktop = [Environment]::GetFolderPath('Desktop')
$lnkPath = Join-Path $desktop 'Repo rar.lnk'
$sc = $wsh.CreateShortcut($lnkPath)
$sc.TargetPath = $exe
$sc.WorkingDirectory = $dst
$sc.IconLocation = "$exe,0"
$sc.Description = 'Repo rar'
$sc.Save()

Write-Host "Установлено в:" $dst
Write-Host "Ярлык:" $lnkPath
