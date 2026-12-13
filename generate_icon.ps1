$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$projectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$assetsDir = Join-Path $projectDir "Assets"
New-Item -ItemType Directory -Force -Path $assetsDir | Out-Null
$icoPath = Join-Path $assetsDir "app.ico"

function New-RoundedRectPath([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function Render-IconPng([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.Clear([System.Drawing.Color]::Transparent)

    $s = [float]$size
    $pad = $s * 0.05
    $box = $s - ($pad * 2)
    $rad = $s * 0.24

    # 1. Dark squircle base with subtle gradient
    $bgPath = New-RoundedRectPath $pad $pad $box $box $rad
    $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        [System.Drawing.PointF]::new(0, 0),
        [System.Drawing.PointF]::new($s, $s),
        [System.Drawing.Color]::FromArgb(255, 22, 27, 40),
        [System.Drawing.Color]::FromArgb(255, 9, 11, 17)
    )
    $g.FillPath($bgBrush, $bgPath)

    # 2. Subtle chromatic outer rim glow
    $endPt = $s - $pad
    $rimBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        [System.Drawing.PointF]::new($pad, $pad),
        [System.Drawing.PointF]::new($endPt, $endPt),
        [System.Drawing.Color]::FromArgb(190, 56, 189, 248),
        [System.Drawing.Color]::FromArgb(190, 244, 114, 182)
    )
    $rimBlend = New-Object System.Drawing.Drawing2D.ColorBlend
    $rimBlend.Colors = @(
        [System.Drawing.Color]::FromArgb(210, 34, 211, 238),
        [System.Drawing.Color]::FromArgb(190, 129, 140, 248),
        [System.Drawing.Color]::FromArgb(210, 244, 114, 182)
    )
    $rimBlend.Positions = @(0.0, 0.5, 1.0)
    $rimBrush.InterpolationColors = $rimBlend
    $rimPen = New-Object System.Drawing.Pen($rimBrush, [Math]::Max(1.2, $s * 0.032))
    $g.DrawPath($rimPen, $bgPath)

    # 3. Soft inner chromatic aura (only on >= 32px)
    if ($size -ge 32) {
        $auraPath = New-Object System.Drawing.Drawing2D.GraphicsPath
        $auraPath.AddEllipse($s * 0.16, $s * 0.16, $s * 0.68, $s * 0.68)
        $auraBrush = New-Object System.Drawing.Drawing2D.PathGradientBrush($auraPath)
        $auraBrush.CenterColor = [System.Drawing.Color]::FromArgb(72, 129, 140, 248)
        $auraBrush.SurroundColors = @([System.Drawing.Color]::FromArgb(0, 15, 18, 28))
        $g.FillPath($auraBrush, $auraPath)
        $auraBrush.Dispose()
        $auraPath.Dispose()
    }

    # 4. Crisp vibrant chromatic "V" prism chevron
    $vBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        [System.Drawing.PointF]::new($s * 0.2, $s * 0.2),
        [System.Drawing.PointF]::new($s * 0.8, $s * 0.82),
        [System.Drawing.Color]::FromArgb(255, 34, 211, 238),
        [System.Drawing.Color]::FromArgb(255, 251, 146, 60)
    )
    $vBlend = New-Object System.Drawing.Drawing2D.ColorBlend
    $vBlend.Colors = @(
        [System.Drawing.Color]::FromArgb(255, 34, 211, 238),
        [System.Drawing.Color]::FromArgb(255, 99, 102, 241),
        [System.Drawing.Color]::FromArgb(255, 244, 114, 182),
        [System.Drawing.Color]::FromArgb(255, 251, 191, 36)
    )
    $vBlend.Positions = @(0.0, 0.35, 0.72, 1.0)
    $vBrush.InterpolationColors = $vBlend

    # Outer V stroke
    $vPen = New-Object System.Drawing.Pen($vBrush, [Math]::Max(2.2, $s * 0.115))
    $vPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $vPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $vPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round

    $pts = [System.Drawing.PointF[]]@(
        [System.Drawing.PointF]::new($s * 0.26, $s * 0.30),
        [System.Drawing.PointF]::new($s * 0.50, $s * 0.73),
        [System.Drawing.PointF]::new($s * 0.74, $s * 0.30)
    )
    $g.DrawLines($vPen, $pts)

    # Top glowing spectrum dot (accent spark inside the V)
    $dotSize = [Math]::Max(2.4, $s * 0.14)
    $dotX = ($s - $dotSize) / 2.0
    $dotY = $s * 0.26
    $dotEndX = $dotX + $dotSize
    $dotEndY = $dotY + $dotSize
    $dotBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        [System.Drawing.PointF]::new($dotX, $dotY),
        [System.Drawing.PointF]::new($dotEndX, $dotEndY),
        [System.Drawing.Color]::FromArgb(255, 255, 255, 255),
        [System.Drawing.Color]::FromArgb(255, 56, 189, 248)
    )
    $g.FillEllipse($dotBrush, $dotX, $dotY, $dotSize, $dotSize)

    $dotBrush.Dispose()
    $vPen.Dispose()
    $vBrush.Dispose()
    $rimPen.Dispose()
    $rimBrush.Dispose()
    $bgBrush.Dispose()
    $bgPath.Dispose()
    $g.Dispose()

    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    return $ms.ToArray()
}

# Build multi-resolution PNG-compressed ICO (16, 32, 48, 64, 256)
$sizes = @(16, 32, 48, 64, 256)
$images = @()
foreach ($sz in $sizes) {
    $images += ,@( $sz, (Render-IconPng $sz) )
}

$fs = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter($fs)

# ICONDIR header
$bw.Write([uint16]0)
$bw.Write([uint16]1)
$bw.Write([uint16]$images.Count)

$offset = 6 + (16 * $images.Count)
foreach ($entry in $images) {
    $sz = [int]$entry[0]
    $bytes = [byte[]]$entry[1]
    $dimByte = if ($sz -ge 256) { [byte]0 } else { [byte]$sz }

    $bw.Write($dimByte)          # Width
    $bw.Write($dimByte)          # Height
    $bw.Write([byte]0)           # ColorCount
    $bw.Write([byte]0)           # Reserved
    $bw.Write([uint16]1)         # Planes
    $bw.Write([uint16]32)        # BitCount
    $bw.Write([uint32]$bytes.Length)
    $bw.Write([uint32]$offset)
    $offset += $bytes.Length
}

foreach ($entry in $images) {
    $bytes = [byte[]]$entry[1]
    $bw.Write($bytes)
}

$bw.Flush()
$bw.Close()
$fs.Close()

Write-Host "Generated icon: $icoPath" -ForegroundColor Green
