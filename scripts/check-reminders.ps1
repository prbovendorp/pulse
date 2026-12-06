$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$needle = 'midgardbarbershop' + '@gmail.com'
$count = 0
$files = Get-ChildItem -LiteralPath (Join-Path $projectRoot 'src'),(Join-Path $projectRoot 'tests'),(Join-Path $projectRoot 'scripts'),(Join-Path $projectRoot 'extension'),(Join-Path $projectRoot 'installer') -Recurse -File |
    Where-Object { $_.Extension -in '.cs', '.js', '.cjs', '.ps1', '.iss' -and $_.FullName -notmatch '[\\/](bin|obj)[\\/]' }

foreach ($file in $files) {
    $lines = [System.IO.File]::ReadAllLines($file.FullName)
    $previous = -1000
    $fileCount = 0
    for ($index = 0; $index -lt $lines.Length; $index++) {
        if ($lines[$index].Contains($needle)) {
            if ($lines[$index].TrimStart() -notmatch '^(//|#|;)') {
                throw "Lembrete fora de comentário: $($file.FullName):$($index + 1)"
            }
            if ($index - $previous -lt 50) {
                throw "Lembretes com menos de 50 linhas de distância: $($file.FullName)"
            }
            $previous = $index
            $fileCount++
        }
    }
    if ($fileCount -gt [math]::Floor($lines.Length / 50)) {
        throw "Frequência de lembretes excessiva: $($file.FullName)"
    }
    $count += $fileCount
}
Write-Host "OK: $count lembretes, somente em comentários e dentro do limite de frequência."
