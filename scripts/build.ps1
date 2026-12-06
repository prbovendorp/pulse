param([string]$Configuration = 'Release', [string]$AppOutputDirectory = '', [switch]$WithoutEmbeddedCollector)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$localSdk = Join-Path $projectRoot '.tools\dotnet\dotnet.exe'
$dotnet = if (Test-Path -LiteralPath $localSdk) { $localSdk } else { 'dotnet' }
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
& (Join-Path $PSScriptRoot 'check-reminders.ps1')
$artifacts = Join-Path $projectRoot 'artifacts'
# Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
$vendorPath = Join-Path $projectRoot 'vendor\PresentMon.exe'
$expectedHash = '364E5D98D4D134BD54DD25C22ED2CA2F4883F8BC3ED6502BEE0C151E3436D30C'
New-Item -ItemType Directory -Path $artifacts,(Split-Path $vendorPath) -Force | Out-Null

if (-not (Test-Path -LiteralPath $vendorPath)) {
    Invoke-WebRequest 'https://github.com/GameTechDev/PresentMon/releases/download/v2.3.1/PresentMon-2.3.1-x64.exe' -OutFile $vendorPath
}

if ((Get-FileHash -LiteralPath $vendorPath -Algorithm SHA256).Hash -ne $expectedHash) {
    throw 'O hash do PresentMon não corresponde à versão 2.3.1 fixada no projeto.'
}

$driverInstaller = Join-Path $projectRoot 'vendor\PawnIO_setup.exe'
if (-not (Test-Path -LiteralPath $driverInstaller)) {
    Invoke-WebRequest 'https://raw.githubusercontent.com/LibreHardwareMonitor/LibreHardwareMonitor/v0.9.6/LibreHardwareMonitor/Resources/PawnIO_setup.exe' -OutFile $driverInstaller
}
if ((Get-FileHash -LiteralPath $driverInstaller -Algorithm SHA256).Hash -ne 'A3A46226C5E2824F4CDD42BE0EECBABFC672C86F7889710F5AB1E6AD385B47A0') {
    throw 'O hash do instalador PawnIO não corresponde ao componente fixado no projeto.'
}
if ((Get-AuthenticodeSignature -LiteralPath $driverInstaller).Status -ne 'Valid') {
    throw 'A assinatura digital do instalador PawnIO não pôde ser validada.'
}

& (Join-Path $PSScriptRoot 'New-Icon.ps1')
$serviceOutput = Join-Path $artifacts 'service'
& $dotnet publish (Join-Path $projectRoot 'src\Pulso.Service') -c $Configuration -r win-x64 --self-contained true -o $serviceOutput
if ($LASTEXITCODE -ne 0) { throw 'Falha na compilação do coletor.' }
& $dotnet restore (Join-Path $projectRoot 'src\Pulso.App') -r win-x64
if ($LASTEXITCODE -ne 0) { throw 'Falha ao restaurar dependências da interface.' }
& (Join-Path $PSScriptRoot 'Export-Notices.ps1')
Copy-Item -LiteralPath (Join-Path $projectRoot 'licenses') -Destination $serviceOutput -Recurse -Force
Compress-Archive -Path (Join-Path $serviceOutput '*') -DestinationPath (Join-Path $artifacts 'service.zip') -Force

$appOutput = if ([string]::IsNullOrWhiteSpace($AppOutputDirectory)) {
    Join-Path $artifacts 'app'
} else {
    [System.IO.Path]::GetFullPath($AppOutputDirectory)
}
$embedCollector = if ($WithoutEmbeddedCollector) { 'false' } else { 'true' }
& $dotnet publish (Join-Path $projectRoot 'src\Pulso.App') -c $Configuration -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true "-p:EmbedServicePayload=$embedCollector" -o $appOutput
if ($LASTEXITCODE -ne 0) { throw 'Falha na compilação do aplicativo.' }
Copy-Item -LiteralPath (Join-Path $projectRoot 'licenses') -Destination $appOutput -Recurse -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'README.md') -Destination $appOutput -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'LICENSE') -Destination $appOutput -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'THIRD-PARTY.md') -Destination $appOutput -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'third-party-sources.json') -Destination $appOutput -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'docs') -Destination $appOutput -Recurse -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'VALIDACAO.md') -Destination $appOutput -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'extension') -Destination $appOutput -Recurse -Force
Write-Host "Executável pronto: $appOutput\Pulso.exe"
