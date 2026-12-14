# Export the two approved source layers to the dimensions already mapped in PlayerSettings.
# Run from the repository with pwsh -File BrandKit/_tools/Export-SongfengIcons.ps1 -OutputDirectory <new staging folder>.
[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$project = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$source = Join-Path $project 'BrandKit/Songfeng'
$slots = Join-Path $project 'Assets/Art/Logo'
$destination = [IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path -LiteralPath $destination) { throw "Choose a new export folder: $destination" }
$icons = @(Get-ChildItem -LiteralPath $slots -Filter 'app_icon_*.png' -File)
if (!$icons.Count) { throw 'No mapped application icons found' }
$garden = [Drawing.Image]::FromFile((Join-Path $source 'Garden.png'))
$tower = [Drawing.Image]::FromFile((Join-Path $source 'VermilionTower.png'))
try {
    [IO.Directory]::CreateDirectory($destination) | Out-Null
    $attributes = [Drawing.Imaging.ImageAttributes]::new()
    $attributes.SetWrapMode([Drawing.Drawing2D.WrapMode]::TileFlipXY)
    foreach ($file in $icons) {
        # The platform slots use the original file names, dimensions and Unity importer GUIDs.
        if ($file.BaseName -notmatch '_(\d+)x(\d+)(?:_flat)?$') { throw $file.Name }
        $width = [int]$Matches[1]
        $height = [int]$Matches[2]
        $old = [Drawing.Image]::FromFile($file.FullName)
        try {
            if ($width -ne $old.Width -or $height -ne $old.Height) { throw "Unexpected size in $file" }
        } finally { $old.Dispose() }
        $foreground = $file.Name.StartsWith('app_icon_adaptive_fg_')
        $background = $file.Name.StartsWith('app_icon_adaptive_bg_')
        $format = if ($foreground) { [Drawing.Imaging.PixelFormat]::Format32bppArgb } else { [Drawing.Imaging.PixelFormat]::Format24bppRgb }
        $bitmap = [Drawing.Bitmap]::new($width, $height, $format)
        $canvas = [Drawing.Graphics]::FromImage($bitmap)
        try {
            $canvas.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $canvas.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
            $canvas.CompositingQuality = [Drawing.Drawing2D.CompositingQuality]::HighQuality
            if ($foreground) { $canvas.Clear([Drawing.Color]::Transparent) }
            else {
                $span = [Math]::Max($width,$height)
                $rect = [Drawing.Rectangle]::new(($width-$span)/2, ($height-$span)/2, $span, $span)
                $canvas.DrawImage($garden,$rect,0,0,$garden.Width,$garden.Height,[Drawing.GraphicsUnit]::Pixel,$attributes)
            }
            if (!$background) {
                # Additional inset for launcher masks and adaptive parallax. Never pre-mask the exported icons.
                $scale = if ($foreground) { 0.545 } else { 0.89 }
                $extent = [int]($scale * $height)
                $rect = [Drawing.Rectangle]::new([int](($width-$extent)/2),[int](($height-$extent)/2),$extent,$extent)
                $canvas.DrawImage($tower,$rect,0,0,$tower.Width,$tower.Height,[Drawing.GraphicsUnit]::Pixel,$attributes)
            }
            $bitmap.Save((Join-Path $destination $file.Name),[Drawing.Imaging.ImageFormat]::Png)
        } finally {
            $canvas.Dispose()
            $bitmap.Dispose()
        }
    }
} finally {
    if ($attributes) { $attributes.Dispose() }
    $garden.Dispose()
    $tower.Dispose()
}
Write-Output ("Exported {0} Unity platform icons into {1}" -f $icons.Count,$destination)
