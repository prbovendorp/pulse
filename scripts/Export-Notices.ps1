$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$licenseDirectory = Join-Path $projectRoot 'licenses'
$notices = [System.Collections.Generic.List[string]]::new()
$seen = [System.Collections.Generic.HashSet[string]]::new()
$notices.Add('DEPENDÊNCIAS NUGET DO PULSO — versões, autores e licenças')

foreach ($project in @('Pulso.Service', 'Pulso.App')) {
    $assetsFile = Join-Path $projectRoot "src\$project\obj\project.assets.json"
    $assets = Get-Content -LiteralPath $assetsFile -Raw | ConvertFrom-Json
    $packageRoots = $assets.packageFolders.PSObject.Properties.Name

    foreach ($entry in $assets.libraries.PSObject.Properties) {
        if ($entry.Value.type -ne 'package' -or -not $seen.Add($entry.Name)) {
            continue
        }

        foreach ($packageRoot in $packageRoots) {
            $packagePath = Join-Path $packageRoot $entry.Value.path
            if (-not (Test-Path -LiteralPath $packagePath)) { continue }
            $nuspec = Get-ChildItem -LiteralPath $packagePath -Filter '*.nuspec' | Select-Object -First 1
            if (-not $nuspec) { continue }
            [xml]$specification = Get-Content -LiteralPath $nuspec.FullName -Raw
            $metadata = $specification.package.metadata
            $notices.Add("`n$($entry.Name)")
            $notices.Add("Autores: $($metadata.authors)")
            $notices.Add("Copyright: $($metadata.copyright)")
            $notices.Add("Projeto: $($metadata.projectUrl)")
            $notices.Add("Licença: $($metadata.license.InnerText) $($metadata.licenseUrl)")
            $packageNotices = Get-ChildItem -LiteralPath $packagePath -Recurse -File |
                Where-Object { $_.Name -match '^(LICENSE|LICENCE|COPYING|NOTICE|THIRD-PARTY-NOTICES)(\..*)?$' }

            if ($packageNotices) {
                $destination = Join-Path $licenseDirectory ($entry.Name -replace '/', '-')
                New-Item -ItemType Directory -Path $destination -Force | Out-Null
                foreach ($notice in $packageNotices) {
                    Copy-Item -LiteralPath $notice.FullName -Destination $destination -Force
                }
            }
            break
        }
    }
}

$notices | Set-Content -LiteralPath (Join-Path $licenseDirectory 'NuGet-NOTICES.txt') -Encoding utf8
