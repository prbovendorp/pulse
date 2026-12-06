$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$localSdk = Join-Path $projectRoot '.tools\dotnet\dotnet.exe'
$dotnet = if (Test-Path -LiteralPath $localSdk) { $localSdk } else { 'dotnet' }
$service = Join-Path $projectRoot 'artifacts\service\Pulso.Service.exe'

if (-not (Test-Path -LiteralPath $service)) {
    throw 'Execute scripts/build.ps1 antes das verificações.'
}

$testPipe = 'Pulso.Test.' + [Guid]::NewGuid().ToString('N').Substring(0, 16)
$collector = Start-Process -FilePath $service -ArgumentList @('--diagnostic-pipe', $testPipe) -WorkingDirectory (Split-Path $service) -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $projectRoot 'artifacts\collector-check.log') -RedirectStandardError (Join-Path $projectRoot 'artifacts\collector-check-error.log')

try {
    Push-Location $projectRoot
    try {
        & $dotnet run --project (Join-Path $projectRoot 'tests\Pulso.Checks') -c Release -- --pipe --pipe-name $testPipe --preview
    }
    finally {
        Pop-Location
    }
    if ($LASTEXITCODE -ne 0) { throw 'As verificações falharam.' }
}
finally {
    if (-not $collector.HasExited) {
        Stop-Process -Id $collector.Id
    }
}
