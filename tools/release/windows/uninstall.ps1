# Removes Nightgrid's program files, Start menu entry and Settings > Apps entry.
# Settings, watch progress and the artwork cache (%LOCALAPPDATA%\Nightgrid, %APPDATA%\Nightgrid) are kept unless -RemoveData.
# Settings and user data (%APPDATA%, %LOCALAPPDATA%) are kept.
param([switch]$Quiet, [switch]$RemoveData)
$ErrorActionPreference = 'Continue'
$dest = $PSScriptRoot
if (-not $Quiet) {
    $answer = Read-Host "Uninstall Nightgrid from $dest? Your settings and watch progress are kept. [y/N]"
    if ($answer -notmatch '^[yY]') { exit 1 }
}
Get-Process -Name Nightgrid -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith($dest, 'OrdinalIgnoreCase') } | Stop-Process -Force
foreach ($lnk in @((Join-Path ([Environment]::GetFolderPath('Programs')) 'Nightgrid.lnk'), (Join-Path ([Environment]::GetFolderPath('Desktop')) 'Nightgrid.lnk'))) {
    if (Test-Path $lnk) { Remove-Item $lnk -Force }
}
Remove-Item 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Nightgrid' -Recurse -Force -ErrorAction SilentlyContinue
if ($RemoveData) {
    Remove-Item (Join-Path $env:LOCALAPPDATA 'Nightgrid'), (Join-Path $env:APPDATA 'Nightgrid') -Recurse -Force -ErrorAction SilentlyContinue
}
# This script runs from the folder being removed: finish from a separate process once it exits.
Start-Process cmd.exe -ArgumentList '/c', "timeout /t 2 /nobreak >nul & rmdir /s /q `"$dest`" & rmdir /s /q `"$dest.previous`"" -WindowStyle Hidden
Write-Host 'Nightgrid was uninstalled.'
