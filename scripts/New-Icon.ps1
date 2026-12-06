$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$projectRoot = Split-Path -Parent $PSScriptRoot
$sizes = @(16, 24, 32, 48, 64, 128, 256)
$images = @()

foreach ($size in $sizes) {
    $bitmap = [System.Drawing.Bitmap]::new($size, $size)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.ScaleTransform($size / 256.0, $size / 256.0)
    $graphics.Clear([System.Drawing.Color]::Transparent)
    # Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    $pen = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml('#5bdcff'), 12)
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $background = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#101e29'))
    $graphics.FillRectangle($background, 28, 42, 200, 142)
    $graphics.DrawRectangle($pen, 28, 42, 200, 142)
    $points = [System.Drawing.PointF[]]@(
        [System.Drawing.PointF]::new(50, 115),
        [System.Drawing.PointF]::new(84, 115),
        [System.Drawing.PointF]::new(104, 77),
        [System.Drawing.PointF]::new(132, 149),
        [System.Drawing.PointF]::new(152, 107),
        [System.Drawing.PointF]::new(206, 107)
    )
    $graphics.DrawLines($pen, $points)
    $graphics.DrawLine($pen, 128, 187, 128, 214)
    $graphics.DrawLine($pen, 91, 218, 165, 218)
    $memory = [System.IO.MemoryStream]::new()
    $bitmap.Save($memory, [System.Drawing.Imaging.ImageFormat]::Png)
    $images += ,$memory.ToArray()

    if ($size -eq 256) {
        $bitmap.Save((Join-Path $projectRoot 'assets\Pulso.png'), [System.Drawing.Imaging.ImageFormat]::Png)
    }

    $memory.Dispose()
    $background.Dispose()
    $pen.Dispose()
    $graphics.Dispose()
    $bitmap.Dispose()
}

$file = [System.IO.File]::Create((Join-Path $projectRoot 'assets\Pulso.ico'))
$writer = [System.IO.BinaryWriter]::new($file)
$writer.Write([uint16]0)
$writer.Write([uint16]1)
$writer.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count

for ($index = 0; $index -lt $sizes.Count; $index++) {
    $dimension = if ($sizes[$index] -eq 256) { 0 } else { $sizes[$index] }
    $writer.Write([byte]$dimension)
    $writer.Write([byte]$dimension)
    $writer.Write([byte]0)
    $writer.Write([byte]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]32)
    $writer.Write([uint32]$images[$index].Length)
    $writer.Write([uint32]$offset)
    $offset += $images[$index].Length
}

foreach ($imageBytes in $images) {
    $writer.Write([byte[]]$imageBytes)
}

$writer.Dispose()
