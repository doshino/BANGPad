param([string]$IsccPath)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $IsccPath) {
    $cmd = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($cmd) { $IsccPath = $cmd.Source }
    else {
        $IsccPath = @(${env:ProgramFiles(x86)}, $env:ProgramFiles, "$env:LOCALAPPDATA\Programs") | Where-Object { $_ } | ForEach-Object { Join-Path $_ 'Inno Setup 7\ISCC.exe'; Join-Path $_ 'Inno Setup 6\ISCC.exe' } | Where-Object { Test-Path $_ } | Select-Object -First 1
    }
}
if (-not $IsccPath -or -not (Test-Path $IsccPath)) { throw 'Inno Setup 6 or 7 not found. Supply -IsccPath with the full path to ISCC.exe.' }
Write-Host "Inno Setup compiler: $IsccPath"
Push-Location $root
try {
    $output = Join-Path $root 'publish\installer-win-x64'
    if (Test-Path $output) { Remove-Item -LiteralPath $output -Recurse -Force }
    dotnet publish .\StickLab.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -p:PublishTrimmed=false -o $output
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }
    foreach ($file in @('BANGPad.exe','HIDMaestro.Core.dll','coreclr.dll')) {
        if (-not (Test-Path (Join-Path $output $file))) { throw "Missing published file: $file" }
    }
    [xml]$project = Get-Content -LiteralPath (Join-Path $root 'StickLab.csproj') -Raw
    $version = [string]$project.Project.PropertyGroup.Version
    if ($version -notmatch '^(\d+\.\d+\.\d+)-(alpha\.\d+|beta)$') { throw "Unsupported version: $version" }
    $numeric = $Matches[1] + '.0'
    $display = $version -replace '-alpha\.', ' Alpha ' -replace '-beta$', ' Beta'
    $slug = $display.Replace(' ', '-')
    & $IsccPath "/DBuildDisplay=$display" "/DBuildSlug=$slug" "/DBuildNumeric=$numeric" (Join-Path $PSScriptRoot 'BANGPad.iss')
    if ($LASTEXITCODE -ne 0) { throw 'Inno Setup compilation failed.' }
    $installer = Join-Path $root "dist\BANGPad-Setup-$slug.exe"
    if (-not (Test-Path -LiteralPath $installer)) { throw "Installer missing: $installer" }
    Write-Host "Installer: $installer"
    $hash = Get-FileHash -LiteralPath $installer -Algorithm SHA256
    $hash | Format-List
    $checksum = "$installer.sha256"
    "$($hash.Hash.ToLowerInvariant())  $([System.IO.Path]::GetFileName($installer))" | Set-Content -LiteralPath $checksum -Encoding ascii
    Write-Host "Checksum: $checksum"
} finally { Pop-Location }
