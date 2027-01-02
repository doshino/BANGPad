param([string]$IsccPath)
$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'Build-Installer.ps1') -IsccPath $IsccPath
& (Join-Path $PSScriptRoot 'Build-Portable.ps1')
