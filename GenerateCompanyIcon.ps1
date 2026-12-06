param([string]$Source,[string]$Destination)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$src=[System.Drawing.Image]::FromFile($Source)
$bmp=New-Object System.Drawing.Bitmap 256,256
$g=[System.Drawing.Graphics]::FromImage($bmp)
$g.Clear([System.Drawing.Color]::Transparent)
$g.InterpolationMode=[System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$s=[Math]::Min(256.0/$src.Width,256.0/$src.Height)
$w=[int]($src.Width*$s);$h=[int]($src.Height*$s)
$g.DrawImage($src,[int]((256-$w)/2),[int]((256-$h)/2),$w,$h)
$m=New-Object System.IO.MemoryStream
$bmp.Save($m,[System.Drawing.Imaging.ImageFormat]::Png)
$b=$m.ToArray()
$writer=New-Object System.IO.BinaryWriter ([System.IO.File]::Create($Destination))
try {
$writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]1)
$writer.Write([byte[]]@(0,0,0,0));$writer.Write([uint16]1);$writer.Write([uint16]32)
$writer.Write([uint32]$b.Length);$writer.Write([uint32]22);$writer.Write($b)
} finally {$writer.Dispose();$g.Dispose();$bmp.Dispose();$src.Dispose();$m.Dispose()}
