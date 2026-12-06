param(
    [string]$Output = "$PSScriptRoot\..\src\KeyMacro.App\Assets\KeyMacro.ico"
)

Add-Type -AssemblyName System.Drawing

$assets = Split-Path -Parent $Output
New-Item -ItemType Directory -Path $assets -Force | Out-Null
$temp = Join-Path ([System.IO.Path]::GetTempPath()) ("keymacro-icon-" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $temp -Force | Out-Null

$sizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)
$images = @()

foreach ($size in $sizes) {
    $bitmap = New-Object System.Drawing.Bitmap($size, $size)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    $graphics.Clear([System.Drawing.Color]::Transparent)

    $inset = [Math]::Max(0, [int]($size * 0.03))
    $rect = New-Object System.Drawing.Rectangle($inset, $inset, ($size - 2 * $inset), ($size - 2 * $inset))
    $radius = [Math]::Max(2, [int]($size * 0.24))
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $diameter = 2 * $radius
    $path.AddArc($rect.X, $rect.Y, $diameter, $diameter, 180, 90)
    $path.AddArc($rect.Right - $diameter, $rect.Y, $diameter, $diameter, 270, 90)
    $path.AddArc($rect.Right - $diameter, $rect.Bottom - $diameter, $diameter, $diameter, 0, 90)
    $path.AddArc($rect.X, $rect.Bottom - $diameter, $diameter, $diameter, 90, 90)
    $path.CloseFigure()

    $start = [System.Drawing.ColorTranslator]::FromHtml('#4D8DFF')
    $end = [System.Drawing.ColorTranslator]::FromHtml('#2459C9')
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, $start, $end, 45.0)
    $graphics.FillPath($brush, $path)
    $brush.Dispose()
    $path.Dispose()

    $text = if ($size -le 24) { 'K' } else { 'KM' }
    $fontSize = if ($size -le 24) { $size * 0.68 } elseif ($size -le 64) { $size * 0.40 } else { $size * 0.38 }
    $font = New-Object System.Drawing.Font('Segoe UI', $fontSize, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
    $format = New-Object System.Drawing.StringFormat
    $format.Alignment = [System.Drawing.StringAlignment]::Center
    $format.LineAlignment = [System.Drawing.StringAlignment]::Center
    $textBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
    $textRect = New-Object System.Drawing.RectangleF(0, 0, $size, $size)
    $graphics.DrawString($text, $font, $textBrush, $textRect, $format)

    $textBrush.Dispose()
    $format.Dispose()
    $font.Dispose()
    $graphics.Dispose()

    $pathPng = Join-Path $temp ("icon-" + $size + ".png")
    $bitmap.Save($pathPng, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
    $images += [PSCustomObject]@{ Size = $size; Path = $pathPng }
}

$data = New-Object System.Collections.Generic.List[byte]
$data.AddRange([byte[]](0, 0, 1, 0, [byte]$images.Count, 0))
$offset = 6 + 16 * $images.Count

foreach ($image in $images) {
    $bytes = [System.IO.File]::ReadAllBytes($image.Path)
    $dimension = if ($image.Size -ge 256) { 0 } else { $image.Size }
    $data.AddRange([byte[]]($dimension, $dimension, 0, 0, 1, 0, 32, 0))
    $data.AddRange([BitConverter]::GetBytes([int]$bytes.Length))
    $data.AddRange([BitConverter]::GetBytes([int]$offset))
    $offset += $bytes.Length
}

foreach ($image in $images) {
    $data.AddRange([System.IO.File]::ReadAllBytes($image.Path))
}

[System.IO.File]::WriteAllBytes($Output, $data.ToArray())
Remove-Item -Path $temp -Recurse -Force
Write-Output "Wrote $Output ($($data.Count) bytes)"
