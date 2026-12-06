$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$projectRoot = Split-Path -Parent $PSScriptRoot
$outputPath = Join-Path $projectRoot 'assets\github-social-preview.png'
$bitmap = [System.Drawing.Bitmap]::new(1280, 640)
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$logo = [System.Drawing.Image]::FromFile((Join-Path $projectRoot 'assets\Pulso.png'))
$resources = [System.Collections.Generic.List[System.IDisposable]]::new()

function New-PreviewBrush
{
    param([string]$Color)

    $brush = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml($Color))
    $resources.Add($brush)
    return $brush
}

function New-PreviewFont
{
    param([float]$Size, [System.Drawing.FontStyle]$Style = [System.Drawing.FontStyle]::Regular)

    $font = [System.Drawing.Font]::new('Segoe UI', $Size, $Style, [System.Drawing.GraphicsUnit]::Pixel)
    $resources.Add($font)
    return $font
}

try
{
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $graphics.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    $graphics.Clear([System.Drawing.ColorTranslator]::FromHtml('#0c141e'))

    $white = New-PreviewBrush '#f2f7fb'
    $muted = New-PreviewBrush '#a2b7c7'
    $cyan = New-PreviewBrush '#5bdcff'
    $titleFont = New-PreviewFont 112 ([System.Drawing.FontStyle]::Bold)
    $subtitleFont = New-PreviewFont 32
    $captionFont = New-PreviewFont 23

    $graphics.DrawImage($logo, [System.Drawing.Rectangle]::new(130, 130, 340, 340))
    $graphics.DrawString('WINDOWS 11', $captionFont, $cyan, [single]520, [single]156)
    $graphics.DrawString('Pulse', $titleFont, $white, [single]510, [single]185)
    $graphics.DrawString('O ritmo do seu hardware.', $subtitleFont, $muted, [single]520, [single]330)

    $linePen = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml('#263a49'), 2)
    $resources.Add($linePen)
    $graphics.DrawLine($linePen, 130, 496, 1150, 496)
    $graphics.DrawString('CPU  /  GPU  /  RAM  /  VRAM  /  FPS  /  FRAMETIME', $captionFont, $muted, [single]145, [single]528)

    $bitmap.Save($outputPath, [System.Drawing.Imaging.ImageFormat]::Png)
    Write-Host $outputPath
}
finally
{
    foreach ($resource in $resources)
    {
        $resource.Dispose()
    }

    $logo.Dispose()
    $graphics.Dispose()
    $bitmap.Dispose()
}
