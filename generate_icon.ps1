$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$projectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$assetsDir = Join-Path $projectDir "Assets"
$shotsDir = Join-Path $projectDir "docs\screenshots"
New-Item -ItemType Directory -Force -Path $assetsDir | Out-Null
New-Item -ItemType Directory -Force -Path $shotsDir | Out-Null
$icoPath = Join-Path $assetsDir "app.ico"
$logoPngPath = Join-Path $shotsDir "logo.png"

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

function Render-PrismLogo([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.Clear([System.Drawing.Color]::Transparent)

    $s = [float]$size
    $pad = $s * 0.04
    $box = $s - ($pad * 2)
    $rad = $s * 0.22

    # 1. Dark graphite-navy rounded square container (matching Fluent Dark #171B26 -> #11141D)
    $bgPath = New-RoundedRectPath $pad $pad $box $box $rad
    $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        [System.Drawing.PointF]::new(0, 0),
        [System.Drawing.PointF]::new($s, $s),
        [System.Drawing.Color]::FromArgb(255, 29, 35, 50),
        [System.Drawing.Color]::FromArgb(255, 16, 19, 28)
    )
    $g.FillPath($bgBrush, $bgPath)

    # Subtle crisp outer border (#2E3548)
    $rimPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(220, 52, 61, 82), [Math]::Max(1.0, $s * 0.025))
    $g.DrawPath($rimPen, $bgPath)

    # 2. Soft ambient prism glow behind the triangle (for >= 32px)
    if ($size -ge 32) {
        $glowPath = New-Object System.Drawing.Drawing2D.GraphicsPath
        $glowPath.AddEllipse($s * 0.14, $s * 0.16, $s * 0.72, $s * 0.72)
        $glowBrush = New-Object System.Drawing.Drawing2D.PathGradientBrush($glowPath)
        $glowBrush.CenterColor = [System.Drawing.Color]::FromArgb(70, 99, 102, 241)
        $glowBrush.SurroundColors = @([System.Drawing.Color]::FromArgb(0, 16, 19, 28))
        $g.FillPath($glowBrush, $glowPath)
        $glowBrush.Dispose()
        $glowPath.Dispose()
    }

    # 3. Main Equilateral Prism Triangle vertices
    $topPt   = [System.Drawing.PointF]::new($s * 0.50, $s * 0.17)
    $leftPt  = [System.Drawing.PointF]::new($s * 0.17, $s * 0.77)
    $rightPt = [System.Drawing.PointF]::new($s * 0.83, $s * 0.77)
    $centerPt = [System.Drawing.PointF]::new($s * 0.50, $s * 0.56)

    $triPath = New-Object System.Drawing.Drawing2D.GraphicsPath
    $triPath.AddPolygon([System.Drawing.PointF[]]@($topPt, $rightPt, $leftPt))

    # Full spectrum gradient base fill across the prism
    $specBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        [System.Drawing.PointF]::new($s * 0.16, $s * 0.22),
        [System.Drawing.PointF]::new($s * 0.84, $s * 0.80),
        [System.Drawing.Color]::FromArgb(255, 56, 189, 248),
        [System.Drawing.Color]::FromArgb(255, 255, 107, 26)
    )
    $blend = New-Object System.Drawing.Drawing2D.ColorBlend
    $blend.Colors = @(
        [System.Drawing.Color]::FromArgb(255, 56, 189, 248),   # Cyan
        [System.Drawing.Color]::FromArgb(255, 99, 102, 241),   # Indigo
        [System.Drawing.Color]::FromArgb(255, 236, 72, 153),   # Magenta/Pink
        [System.Drawing.Color]::FromArgb(255, 255, 107, 26)    # Vibrant Orange
    )
    $blend.Positions = @(0.0, 0.36, 0.70, 1.0)
    $specBrush.InterpolationColors = $blend
    $g.FillPath($specBrush, $triPath)

    # 4. Crisp 3D Glass Prism Facets (clipped to triangle)
    $savedState = $g.Save()
    $g.SetClip($triPath)

    # Left cool cyan/emerald facet
    $leftFacet = [System.Drawing.PointF[]]@($topPt, $centerPt, $leftPt)
    $leftBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        $topPt,
        $leftPt,
        [System.Drawing.Color]::FromArgb(220, 125, 211, 252),
        [System.Drawing.Color]::FromArgb(215, 52, 211, 153)
    )
    $g.FillPolygon($leftBrush, $leftFacet)

    # Right warm magenta/orange facet
    $rightFacet = [System.Drawing.PointF[]]@($topPt, $rightPt, $centerPt)
    $rightBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        $topPt,
        $rightPt,
        [System.Drawing.Color]::FromArgb(205, 167, 139, 250),
        [System.Drawing.Color]::FromArgb(240, 255, 107, 26)
    )
    $g.FillPolygon($rightBrush, $rightFacet)

    # Bottom vibrant spectrum base facet (emerald -> yellow -> orange -> pink)
    $bottomFacet = [System.Drawing.PointF[]]@($leftPt, $centerPt, $rightPt)
    $bottomBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        $leftPt,
        $rightPt,
        [System.Drawing.Color]::FromArgb(230, 34, 211, 238),
        [System.Drawing.Color]::FromArgb(245, 255, 107, 26)
    )
    $bBlend = New-Object System.Drawing.Drawing2D.ColorBlend
    $bBlend.Colors = @(
        [System.Drawing.Color]::FromArgb(235, 34, 211, 238),
        [System.Drawing.Color]::FromArgb(235, 52, 211, 153),
        [System.Drawing.Color]::FromArgb(235, 250, 204, 21),
        [System.Drawing.Color]::FromArgb(245, 255, 107, 26)
    )
    $bBlend.Positions = @(0.0, 0.33, 0.66, 1.0)
    $bottomBrush.InterpolationColors = $bBlend
    $g.FillPolygon($bottomBrush, $bottomFacet)

    # Subtle glossy white glass apex sheen
    $sheenPts = [System.Drawing.PointF[]]@(
        $topPt,
        [System.Drawing.PointF]::new($s * 0.50, $s * 0.56),
        [System.Drawing.PointF]::new($s * 0.34, $s * 0.48)
    )
    $sheenBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(80, 255, 255, 255))
    $g.FillPolygon($sheenBrush, $sheenPts)

    # Subtle internal facet ridge lines
    $ridgePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(95, 255, 255, 255), [Math]::Max(0.8, $s * 0.014))
    $g.DrawLine($ridgePen, $topPt, $centerPt)
    $g.DrawLine($ridgePen, $leftPt, $centerPt)
    $g.DrawLine($ridgePen, $rightPt, $centerPt)

    $g.Restore($savedState)

    # Crisp luminous triangle edge
    $edgePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(145, 255, 255, 255), [Math]::Max(1.0, $s * 0.018))
    $edgePen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $g.DrawPath($edgePen, $triPath)

    $edgePen.Dispose()
    $ridgePen.Dispose()
    $sheenBrush.Dispose()
    $bottomBrush.Dispose()
    $rightBrush.Dispose()
    $leftBrush.Dispose()
    $specBrush.Dispose()
    $triPath.Dispose()
    $rimPen.Dispose()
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
    $pngBytes = Render-PrismLogo $sz
    $images += ,@( $sz, $pngBytes )
    if ($sz -eq 256) {
        [System.IO.File]::WriteAllBytes($logoPngPath, $pngBytes)
    }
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

    $bw.Write($dimByte)
    $bw.Write($dimByte)
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([uint16]1)
    $bw.Write([uint16]32)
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

Write-Host "Generated prism logo ICO & PNG: $icoPath" -ForegroundColor Green
