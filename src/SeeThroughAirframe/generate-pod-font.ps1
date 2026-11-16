param(
    [string]$OutputPath = (Join-Path $PSScriptRoot "pod-font-atlas.png"),
    [string]$FontFamily = "Cascadia Mono",
    [int]$FontSize = 72,
    [int]$CellWidth = 64,
    [int]$CellHeight = 80
)

Add-Type -AssemblyName System.Drawing

$characters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 "
$characters += ".,:;+-*/()[]<>%="
$characters += [char]0x00B0
$characters += [char]0x27
$characters += [char]0x22
$characters += "#@&_|"
$characters += [char]0x5C
$characters += '!?$~^'

$columns = 10
$rows = 8
$width = $columns * $CellWidth
$height = $rows * $CellHeight

$bitmap = New-Object System.Drawing.Bitmap -ArgumentList $width, $height, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$graphics.Clear([System.Drawing.Color]::Transparent)
$graphics.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAlias
$graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias

$font = New-Object System.Drawing.Font -ArgumentList $FontFamily, $FontSize, ([System.Drawing.FontStyle]::Regular), ([System.Drawing.GraphicsUnit]::Pixel)
$brush = [System.Drawing.Brushes]::White
$format = New-Object System.Drawing.StringFormat
$format.Alignment = [System.Drawing.StringAlignment]::Center
$format.LineAlignment = [System.Drawing.StringAlignment]::Center
$format.FormatFlags = [System.Drawing.StringFormatFlags]::NoClip

for ($i = 0; $i -lt $characters.Length; $i++) {
    $column = $i % $columns
    $row = [Math]::Floor($i / $columns)
    $rect = New-Object System.Drawing.RectangleF -ArgumentList ($column * $CellWidth), ($row * $CellHeight), $CellWidth, $CellHeight
    $graphics.DrawString([string]$characters[$i], $font, $brush, $rect, $format)
}

$graphics.Dispose()
$font.Dispose()
$format.Dispose()
$bitmap.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
$bitmap.Dispose()

Write-Host "Wrote $OutputPath"
Write-Host "Characters: $characters"
