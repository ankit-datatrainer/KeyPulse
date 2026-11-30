# Draws the KeyPulse app icon (a yellow raised keycap with an ink "K", matching the Studio theme)
# and writes it as a multi-size .ico into both the app and the installer.
# Run with Windows PowerShell:  powershell -File scripts\make-icon.ps1
param(
    [string]$PreviewPng = ""
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $PSScriptRoot
$targets = @(
    (Join-Path $root "src\KeyPulse.App\Assets\app.ico"),
    (Join-Path $root "src\KeyPulse.Installer\Assets\app.ico")
)

$ink = [System.Drawing.Color]::FromArgb(255, 2, 2, 2)
$yellow = [System.Drawing.Color]::FromArgb(255, 255, 199, 0)

function New-RoundedPath([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = [Math]::Max(0.5, [Math]::Min($r * 2, [Math]::Min($w, $h)))
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

function New-IconBitmap([int]$s) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $margin = if ($s -le 24) { 0 } else { [Math]::Round($s * 0.035) }
    $border = [Math]::Max(1, [Math]::Round($s * 0.065))
    $lip = [Math]::Max(1, [Math]::Round($s * 0.075))
    $outer = $s - 2 * $margin
    $radius = $outer * 0.23

    # Ink body: the outline plus the thicker bottom-right "lip" of the raised keycap.
    $body = New-RoundedPath $margin $margin $outer $outer $radius
    $inkBrush = New-Object System.Drawing.SolidBrush $ink
    $g.FillPath($inkBrush, $body)

    # Yellow face.
    $fx = $margin + $border
    $fw = $outer - 2 * $border - $lip
    $face = New-RoundedPath $fx $fx $fw $fw ([Math]::Max(1, $radius - $border))
    $yellowBrush = New-Object System.Drawing.SolidBrush $yellow
    $g.FillPath($yellowBrush, $face)

    # Ink "K", centred on the face by its real outline bounds.
    $family = $null
    foreach ($name in @("Segoe UI Black", "Arial Black", "Segoe UI")) {
        try { $family = New-Object System.Drawing.FontFamily $name; if ($family.Name -eq $name) { break } } catch { }
    }
    $letter = New-Object System.Drawing.Drawing2D.GraphicsPath
    $letter.AddString("K", $family, [int][System.Drawing.FontStyle]::Bold, 100.0,
        (New-Object System.Drawing.PointF 0, 0), [System.Drawing.StringFormat]::GenericTypographic)
    $b = $letter.GetBounds()
    $targetH = $fw * 0.60
    $scale = $targetH / $b.Height
    $m = New-Object System.Drawing.Drawing2D.Matrix
    $m.Translate(($fx + ($fw - $b.Width * $scale) / 2), ($fx + ($fw - $targetH) / 2))
    $m.Scale($scale, $scale)
    $m.Translate(-$b.X, -$b.Y)
    $letter.Transform($m)
    $g.FillPath($inkBrush, $letter)

    $g.Dispose()
    return $bmp
}

function Get-BmpEntryBytes([System.Drawing.Bitmap]$bmp) {
    $s = $bmp.Width
    $rect = New-Object System.Drawing.Rectangle 0, 0, $s, $s
    $data = $bmp.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $pixels = New-Object byte[] ($s * $s * 4)
    for ($y = 0; $y -lt $s; $y++) {
        # ICO bitmaps are stored bottom-up.
        $src = [IntPtr]($data.Scan0.ToInt64() + ($s - 1 - $y) * $data.Stride)
        [System.Runtime.InteropServices.Marshal]::Copy($src, $pixels, $y * $s * 4, $s * 4)
    }
    $bmp.UnlockBits($data)

    $maskStride = [int]([Math]::Ceiling($s / 32.0) * 4)
    $ms = New-Object System.IO.MemoryStream
    $w = New-Object System.IO.BinaryWriter $ms
    $w.Write([int]40); $w.Write([int]$s); $w.Write([int]($s * 2))
    $w.Write([int16]1); $w.Write([int16]32); $w.Write([int]0)
    $w.Write([int]($pixels.Length + $maskStride * $s))
    $w.Write([int]0); $w.Write([int]0); $w.Write([int]0); $w.Write([int]0)
    $w.Write($pixels)
    $w.Write((New-Object byte[] ($maskStride * $s)))
    $w.Flush()
    return ,$ms.ToArray()
}

function Get-PngBytes([System.Drawing.Bitmap]$bmp) {
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    return ,$ms.ToArray()
}

$sizes = @(16, 20, 24, 32, 40, 48, 64, 256)
$entries = @()
foreach ($s in $sizes) {
    $bmp = New-IconBitmap $s
    $bytes = if ($s -ge 256) { Get-PngBytes $bmp } else { Get-BmpEntryBytes $bmp }
    $entries += [pscustomobject]@{ Size = $s; Bytes = $bytes }
    if ($PreviewPng -and $s -eq 256) { $bmp.Save($PreviewPng, [System.Drawing.Imaging.ImageFormat]::Png) }
    if ($PreviewPng) { $bmp.Save(($PreviewPng -replace '\.png$', "_$s.png"), [System.Drawing.Imaging.ImageFormat]::Png) }
    $bmp.Dispose()
}

$ico = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter $ico
$w.Write([int16]0); $w.Write([int16]1); $w.Write([int16]$entries.Count)
$offset = 6 + 16 * $entries.Count
foreach ($e in $entries) {
    $dim = if ($e.Size -ge 256) { 0 } else { $e.Size }
    $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([int16]1); $w.Write([int16]32)
    $w.Write([int]$e.Bytes.Length); $w.Write([int]$offset)
    $offset += $e.Bytes.Length
}
foreach ($e in $entries) { $w.Write($e.Bytes) }
$w.Flush()

foreach ($t in $targets) {
    [System.IO.File]::WriteAllBytes($t, $ico.ToArray())
    Write-Output "wrote $t ($([Math]::Round($ico.Length / 1KB, 1)) KB)"
}
