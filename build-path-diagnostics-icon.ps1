$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$directory = Join-Path $PSScriptRoot 'assets/icons'
New-Item -ItemType Directory -Force -Path $directory | Out-Null
$bitmap = New-Object System.Drawing.Bitmap(256,256)
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$graphics.Clear([System.Drawing.Color]::FromArgb(24,45,72))
$pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(65,215,184),16)
$pen.LineJoin = [Drawing.Drawing2D.LineJoin]::Round
$graphics.DrawLines($pen, [Drawing.Point[]]@([Drawing.Point]::new(48,204),[Drawing.Point]::new(48,116),[Drawing.Point]::new(204,116),[Drawing.Point]::new(204,46)))
foreach ($point in @(@(48,204),@(48,116),@(204,116),@(204,46))) {
    $graphics.FillEllipse([Drawing.Brushes]::White, ($point[0]-22), ($point[1]-22), 44, 44)
    $graphics.FillEllipse([Drawing.Brushes]::DarkSlateBlue, ($point[0]-10), ($point[1]-10), 20, 20)
}
$png = Join-Path $directory 'path-diagnostics.png'
$bitmap.Save($png,[System.Drawing.Imaging.ImageFormat]::Png)
$bytes = [System.IO.File]::ReadAllBytes($png)
$writer = New-Object System.IO.BinaryWriter([System.IO.File]::Create((Join-Path $directory 'path-diagnostics.ico')))
$writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]1)
$writer.Write([byte]0); $writer.Write([byte]0); $writer.Write([byte]0); $writer.Write([byte]0)
$writer.Write([uint16]1); $writer.Write([uint16]32); $writer.Write([uint32]$bytes.Length); $writer.Write([uint32]22); $writer.Write($bytes)
$writer.Dispose(); $pen.Dispose(); $graphics.Dispose(); $bitmap.Dispose()
