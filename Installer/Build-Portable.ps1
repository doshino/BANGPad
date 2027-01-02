$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    $output = Join-Path $root 'publish\portable-win-x64'
    if (Test-Path $output) { Remove-Item -LiteralPath $output -Recurse -Force }
    dotnet publish .\StickLab.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -p:PublishTrimmed=false -o $output
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }
    foreach ($file in @('BANGPad.exe','HIDMaestro.Core.dll','coreclr.dll')) {
        if (-not (Test-Path (Join-Path $output $file))) { throw "Missing published file: $file" }
    }
    Get-ChildItem -LiteralPath $output -Recurse -File | Where-Object { $_.Extension -in '.pdb','.log' } | Remove-Item -Force
    foreach ($name in @('Data','settings.json','profiles.json','profile.json','calibration.json','controller.json','setup-state.json')) {
        $path = Join-Path $output $name
        if (Test-Path $path) { Remove-Item -LiteralPath $path -Recurse -Force }
    }
    New-Item -ItemType File -Path (Join-Path $output 'portable.flag') -Force | Out-Null
    [xml]$project = Get-Content .\StickLab.csproj -Raw
    $version = [string]$project.Project.PropertyGroup.Version
    if ($version -notmatch '^\d+\.\d+\.\d+-(alpha\.\d+|beta)$') { throw "Unsupported version: $version" }
    $slug = $version -replace '-alpha\.', '-Alpha-' -replace '-beta$', '-Beta'
    $dist = Join-Path $root 'dist'
    New-Item -ItemType Directory -Path $dist -Force | Out-Null
    $zip = Join-Path $dist "BANGPad-Portable-$slug.zip"
    if (Test-Path $zip) { Remove-Item -LiteralPath $zip -Force }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::CreateFromDirectory($output,$zip,[System.IO.Compression.CompressionLevel]::Optimal,$false)
    $hash = Get-FileHash -LiteralPath $zip -Algorithm SHA256
    "$($hash.Hash.ToLowerInvariant())  $([IO.Path]::GetFileName($zip))" | Set-Content -LiteralPath "$zip.sha256" -Encoding ascii
    Write-Host "Portable: $zip"
    $hash | Format-List
} finally { Pop-Location }
