param([string]$Version = '0.4.1')
$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^\d+\.\d+\.\d+$') {
    throw 'Informe uma versão no formato 0.4.1.'
}
$projectRoot = Split-Path -Parent $PSScriptRoot
$sourceRoot = Join-Path $projectRoot '.tools\upstream-sources'
$outputRoot = Join-Path $projectRoot 'artifacts\release'
New-Item -ItemType Directory -Path $sourceRoot, $outputRoot -Force | Out-Null
$components = Get-Content -LiteralPath (Join-Path $projectRoot 'third-party-sources.json') -Raw | ConvertFrom-Json

function Invoke-SourceGit([string]$Directory, [string[]]$GitArguments) {
    & git -C $Directory @GitArguments
    if ($LASTEXITCODE -ne 0) {
        throw "Falha ao preparar fontes: $Directory"
    }
}

foreach ($component in $components) {
    $destination = Join-Path $sourceRoot $component.name
    if (-not (Test-Path -LiteralPath (Join-Path $destination '.git'))) {
        if (Test-Path -LiteralPath $destination) {
            throw "Pasta de fontes existente sem Git: $destination"
        }
        New-Item -ItemType Directory -Path $destination | Out-Null
        Invoke-SourceGit $destination @('init', '--quiet')
        Invoke-SourceGit $destination @('remote', 'add', 'origin', $component.repository)
        Invoke-SourceGit $destination @('fetch', '--depth', '1', 'origin', $component.commit)
        Invoke-SourceGit $destination @('checkout', '--detach', 'FETCH_HEAD')
    }
    $actualCommit = (& git -C $destination rev-parse HEAD).Trim()
    if ($actualCommit -ne $component.commit) {
        throw "Commit inesperado nas fontes de $($component.name)."
    }
    Invoke-SourceGit $destination @('submodule', 'update', '--init', '--recursive', '--depth', '1')
}

# Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archivePath = Join-Path $outputRoot "Pulse-$Version-third-party-sources.zip"
$temporaryPath = $archivePath + '.' + [Guid]::NewGuid().ToString('N') + '.tmp'
$archive = [IO.Compression.ZipFile]::Open($temporaryPath, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($component in $components) {
        $directory = Join-Path $sourceRoot $component.name
        $files = Get-ChildItem -LiteralPath $directory -Force -Recurse -File |
            Where-Object { $_.FullName -notmatch '[\\/]\.git([\\/]|$)' }
        foreach ($file in $files) {
            $relative = $file.FullName.Substring($directory.Length + 1).Replace('\', '/')
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $file.FullName,
                "$($component.name)/$relative", [IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
    }
    foreach ($file in @('third-party-sources.json', 'THIRD-PARTY.md')) {
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, (Join-Path $projectRoot $file), $file) | Out-Null
    }
}
finally {
    $archive.Dispose()
}
Move-Item -LiteralPath $temporaryPath -Destination $archivePath -Force
Get-FileHash -LiteralPath $archivePath -Algorithm SHA256
Write-Host "Fontes correspondentes prontas: $archivePath"
