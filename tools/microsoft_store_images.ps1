param([Parameter(Mandatory=$true)][string]$GameDir)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = (Resolve-Path $GameDir).Path
$dest = Join-Path $root 'StoreImages'
New-Item -ItemType Directory -Force $dest | Out-Null
# Use approved art if provided in the repository; otherwise use the executable icon.
$source = Join-Path $PSScriptRoot '../store-art/icon.png'
$icon = $null
if (Test-Path $source) {
    $bitmap = [System.Drawing.Image]::FromFile((Resolve-Path $source).Path)
} else {
    $icon = [System.Drawing.Icon]::ExtractAssociatedIcon((Join-Path $root 'Evergrove.exe'))
    if ($null -eq $icon) { throw 'No game icon found; supply store-art/icon.png' }
    $bitmap = $icon.ToBitmap()
    Write-Warning 'Using executable icon; verify it is the actual Evergrove artwork before submission.'
}
function Save-Image([string]$name, [int]$w, [int]$h, [int]$iconSize) {
    $canvas = [System.Drawing.Bitmap]::new($w,$h)
    $g = [System.Drawing.Graphics]::FromImage($canvas)
    try {
        $g.Clear([System.Drawing.ColorTranslator]::FromHtml('#263C32'))
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $scale = [Math]::Min($iconSize / $bitmap.Width, $iconSize / $bitmap.Height)
        $iw = [int]($bitmap.Width * $scale)
        $ih = [int]($bitmap.Height * $scale)
        $g.DrawImage($bitmap,[int](($w-$iw)/2),[int](($h-$ih)/2),$iw,$ih)
        $canvas.Save((Join-Path $dest $name),[System.Drawing.Imaging.ImageFormat]::Png)
    } finally { $g.Dispose(); $canvas.Dispose() }
}
try {
    Save-Image 'StoreLogo.png' 100 100 100
    Save-Image 'Logo.png' 150 150 150
    Save-Image 'SmallLogo.png' 44 44 44
    $splash = Join-Path $PSScriptRoot '../store-art/splash.png'
    if (Test-Path $splash) {
        $image = [System.Drawing.Image]::FromFile((Resolve-Path $splash).Path)
        try {
            if ($image.Width -ne 1920 -or $image.Height -ne 1080) { throw 'store-art/splash.png must be 1920x1080' }
            $image.Save((Join-Path $dest 'SplashScreen.png'),[System.Drawing.Imaging.ImageFormat]::Png)
        } finally { $image.Dispose() }
    } else { Save-Image 'SplashScreen.png' 1920 1080 360 }
} finally { $bitmap.Dispose(); if ($null -ne $icon) { $icon.Dispose() } }
