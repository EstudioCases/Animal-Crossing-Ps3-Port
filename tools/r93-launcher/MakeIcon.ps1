# Convert the launcher's Lucide package glyph into the multi-size Windows icon.
param([Parameter(Mandatory=$true)][string]$OutputPath)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore, PresentationFramework, WindowsBase
$icons = [xml](Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Lucide.xaml') -Raw)
$shape = ($icons.ResourceDictionary.Geometry | Where-Object Key -eq 'package').InnerText
$glyph = [Windows.Media.Geometry]::Parse($shape)
$ink = [Windows.Media.SolidColorBrush]::new([Windows.Media.Color]::FromRgb(12, 72, 56))
$gold = [Windows.Media.SolidColorBrush]::new([Windows.Media.Color]::FromRgb(255, 213, 91))
$line = [Windows.Media.Pen]::new($ink, 1.8)
$line.LineJoin = 'Round'
$line.StartLineCap = 'Round'
$line.EndLineCap = 'Round'
$sizes = @(16, 24, 32, 48, 64, 128, 256)
$images = @()
$bin = [IO.BinaryWriter]::new([IO.File]::Create($OutputPath))
try {
    $bin.Write([uint16]0)
    $bin.Write([uint16]1)
    $bin.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    foreach ($n in $sizes) {
        $visual = [Windows.Media.DrawingVisual]::new()
        $ctx = $visual.RenderOpen()
        $ctx.PushTransform([Windows.Media.ScaleTransform]::new($n/32, $n/32))
        $ctx.DrawRoundedRectangle($ink, $null, [Windows.Rect]::new(0,0,32,32), 7,7)
        $ctx.DrawEllipse($gold, $null, [Windows.Point]::new(16,16), 13.5, 13.5)
        $ctx.PushTransform([Windows.Media.TranslateTransform]::new(4,4))
        $ctx.DrawGeometry($null, $line, $glyph)
        $ctx.Pop()
        $ctx.Pop()
        $ctx.Close()
        $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new($n,$n,96,96,[Windows.Media.PixelFormats]::Pbgra32)
        $bitmap.Render($visual)
        $png = [Windows.Media.Imaging.PngBitmapEncoder]::new()
        $png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
        $buffer = [IO.MemoryStream]::new()
        $png.Save($buffer)
        $images += ,$buffer.ToArray()
        $bin.Write([byte]($n % 256))
        $bin.Write([byte]($n % 256))
        $bin.Write([uint16]0)
        $bin.Write([uint16]1)
        $bin.Write([uint16]32)
        $bin.Write([int]$buffer.Length)
        $bin.Write([int]$offset)
        $offset += $buffer.Length
        $buffer.Dispose()
    }
    foreach ($png in $images) { $bin.Write([byte[]]$png) }
} finally {
    $bin.Dispose()
}
