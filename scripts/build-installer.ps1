param([string]$Configuration = 'Release', [string]$CompilerPath = '')
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot

if ([string]::IsNullOrWhiteSpace($CompilerPath)) {
    $candidates = @(
        (Join-Path $projectRoot '.tools\inno-package\tools\ISCC.exe'),
        (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
        (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe')
    )
    $CompilerPath = $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
}
if (-not $CompilerPath -or -not (Test-Path -LiteralPath $CompilerPath)) {
    throw 'Compilador Inno Setup 6.7 ou superior não encontrado. Informe -CompilerPath.'
}

$payload = Join-Path $projectRoot 'artifacts\installer-app'
& (Join-Path $PSScriptRoot 'build.ps1') -Configuration $Configuration -AppOutputDirectory $payload -WithoutEmbeddedCollector
if ($LASTEXITCODE -ne 0) {
    throw 'Falha ao gerar os componentes do instalador.'
}

& $CompilerPath (Join-Path $projectRoot 'installer\Pulso.iss')
if ($LASTEXITCODE -ne 0) {
    throw 'Falha ao compilar o instalador.'
}

$installer = Join-Path $projectRoot 'artifacts\installer\Pulse-Setup-0.4.2-win-x64.exe'
Get-FileHash -LiteralPath $installer -Algorithm SHA256 | Format-List
Write-Host "Instalador único pronto: $installer"
