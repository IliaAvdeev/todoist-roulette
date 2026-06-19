Add-Type -AssemblyName System.Drawing

# Generates the Todoist Roulette app/tray icons:
#   - Fully transparent background (no plate, no disc, no wheel).
#   - A circle OUTLINE (ring) in the app's brand indigo/purple gradient.
#   - A colored checkmark inside the ring.
#   - The glyph fills the canvas (~4% margin) so the tray icon reads as large
#     as the Telegram tray icon.
# The gradient endpoints are the main light app's Accent family
# (AppTheme.AccentHover #745FF7 -> AppTheme.AccentPressed #5640DA), whose midpoint
# is the app Accent #6750F5. This keeps the icon's color identity unified with the
# in-app ring/check marks (RouletteMark / TaskVisualMark) and primary buttons.
# Both .ico files are multi-resolution so Windows renders crisp frames at every
# tray / taskbar / Explorer size.

$assetDir = Join-Path $PSScriptRoot '..\src\TodoistRoulette.WinForms\Assets'
New-Item -ItemType Directory -Force -Path $assetDir | Out-Null

# Brand gradient endpoints (indigo/purple), shared by ring + checkmark.
# Matches the light app Accent palette: AccentHover -> AccentPressed (midpoint ~= #6750F5).
$colorAccentLight = [System.Drawing.Color]::FromArgb(255, 116, 95, 247)
$colorAccentDeep  = [System.Drawing.Color]::FromArgb(255, 86, 64, 218)

function New-CheckRingBitmap {
    param([int] $Size)

    $bitmap = New-Object System.Drawing.Bitmap $Size, $Size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $graphics.Clear([System.Drawing.Color]::Transparent)   # transparent background, no plate

    $s = [float] $Size

    # One brand gradient brush reused for the ring stroke and the checkmark stroke.
    $full = New-Object System.Drawing.RectangleF 0, 0, $s, $s
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush $full, $colorAccentLight, $colorAccentDeep, 60

    # Ring: stroke ~10% of canvas, drawn near the edge so it fills the icon (Telegram-sized).
    $ringStroke = [float]([Math]::Max(1.5, $s * 0.10))
    $margin = [float](($ringStroke / 2.0) + ($s * 0.04))   # outer stroke edge sits ~4% from the canvas edge
    $diameter = [float]($s - 2.0 * $margin)
    $ringRect = New-Object System.Drawing.RectangleF $margin, $margin, $diameter, $diameter

    $ringPen = New-Object System.Drawing.Pen $brush, $ringStroke
    $graphics.DrawEllipse($ringPen, $ringRect)

    # Checkmark: bold rounded polyline centered inside the ring.
    $checkPen = New-Object System.Drawing.Pen $brush, ([float]([Math]::Max(1.5, $s * 0.12)))
    $checkPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $checkPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $checkPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round

    $p1 = New-Object System.Drawing.PointF ([float]($s * 0.32)), ([float]($s * 0.52))
    $p2 = New-Object System.Drawing.PointF ([float]($s * 0.44)), ([float]($s * 0.64))
    $p3 = New-Object System.Drawing.PointF ([float]($s * 0.69)), ([float]($s * 0.37))
    $graphics.DrawLines($checkPen, @($p1, $p2, $p3))

    $ringPen.Dispose()
    $checkPen.Dispose()
    $brush.Dispose()
    $graphics.Dispose()
    return $bitmap
}

function Save-MultiResolutionIcon {
    # Writes a multi-frame ICO using PNG-compressed frames (Vista+ icon format).
    param(
        [int[]] $Sizes,
        [string] $Path
    )

    $bitmaps = @()
    $pngs = @()
    foreach ($size in $Sizes) {
        $bmp = New-CheckRingBitmap -Size $size
        $ms = New-Object System.IO.MemoryStream
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $pngs += , ($ms.ToArray())
        $ms.Dispose()
        $bitmaps += $bmp
    }

    $count = $pngs.Count
    $stream = [System.IO.File]::Create($Path)
    $writer = New-Object System.IO.BinaryWriter $stream
    try {
        # ICONDIR
        $writer.Write([UInt16] 0)       # reserved
        $writer.Write([UInt16] 1)       # type: 1 = icon
        $writer.Write([UInt16] $count)  # image count

        $offset = 6 + (16 * $count)     # data begins after dir + entries
        for ($i = 0; $i -lt $count; $i++) {
            $w = $Sizes[$i]
            $h = $Sizes[$i]
            $writer.Write([byte] ($(if ($w -ge 256) { 0 } else { $w })))  # 0 means 256
            $writer.Write([byte] ($(if ($h -ge 256) { 0 } else { $h })))
            $writer.Write([byte] 0)         # color count (0 = truecolor)
            $writer.Write([byte] 0)         # reserved
            $writer.Write([UInt16] 1)       # color planes
            $writer.Write([UInt16] 32)      # bits per pixel
            $writer.Write([UInt32] $pngs[$i].Length)  # bytes of PNG data
            $writer.Write([UInt32] $offset)           # offset to PNG data
            $offset += $pngs[$i].Length
        }
        foreach ($png in $pngs) {
            $writer.Write($png)
        }
        $writer.Flush()
    }
    finally {
        $writer.Dispose()
        $stream.Dispose()
        foreach ($bmp in $bitmaps) { $bmp.Dispose() }
    }
}

$appPng = Join-Path $assetDir 'App.png'
$trayPng = Join-Path $assetDir 'Tray.png'
$appIco = Join-Path $assetDir 'App.ico'
$trayIco = Join-Path $assetDir 'Tray.ico'

# PNG previews (kept at the historical sizes: App 256, Tray 64).
$appBitmap = New-CheckRingBitmap -Size 256
$trayBitmap = New-CheckRingBitmap -Size 64
$appBitmap.Save($appPng, [System.Drawing.Imaging.ImageFormat]::Png)
$trayBitmap.Save($trayPng, [System.Drawing.Imaging.ImageFormat]::Png)
$appBitmap.Dispose()
$trayBitmap.Dispose()

# Multi-resolution ICOs.
Save-MultiResolutionIcon -Sizes @(16, 24, 32, 48, 64, 128, 256) -Path $appIco
Save-MultiResolutionIcon -Sizes @(16, 20, 24, 32, 48, 64) -Path $trayIco
