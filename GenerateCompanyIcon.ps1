param([string]$Source,[string]$Destination)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$src=[System.Drawing.Bitmap]::FromFile($Source)
try {
 $left=$src.Width;$top=$src.Height;$right=-1;$bottom=-1
 for($y=0;$y -lt $src.Height;$y++){for($x=0;$x -lt $src.Width;$x++){if($src.GetPixel($x,$y).A -gt 32){$left=[Math]::Min($left,$x);$top=[Math]::Min($top,$y);$right=[Math]::Max($right,$x);$bottom=[Math]::Max($bottom,$y)}}}
 if($right -lt $left){throw 'Logo is empty'}
 $crop=New-Object System.Drawing.Rectangle $left,$top,($right-$left+1),($bottom-$top+1)
 $frames=@()
 foreach($size in @(16,20,24,32,40,48,64,128,256)){
  $bmp=New-Object System.Drawing.Bitmap $size,$size
  $g=[System.Drawing.Graphics]::FromImage($bmp)
  $m=New-Object System.IO.MemoryStream
  try {
   $g.Clear([System.Drawing.Color]::Transparent)
   $g.InterpolationMode=[System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
   $g.PixelOffsetMode=[System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
   $g.SmoothingMode=[System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
   $pad=[Math]::Max(1,[int]($size*.06))
   $scale=[Math]::Min(($size-2*$pad)/$crop.Width,($size-2*$pad)/$crop.Height)
   $w=[Math]::Max(1,[int]($crop.Width*$scale));$h=[Math]::Max(1,[int]($crop.Height*$scale))
   $dest=New-Object System.Drawing.Rectangle ([int](($size-$w)/2)),([int](($size-$h)/2)),$w,$h
   $g.DrawImage($src,$dest,$crop,[System.Drawing.GraphicsUnit]::Pixel)
   $bmp.Save($m,[System.Drawing.Imaging.ImageFormat]::Png)
   $frames+=@{Size=$size;Bytes=$m.ToArray()}
  } finally {$g.Dispose();$bmp.Dispose();$m.Dispose()}
 }
 $writer=New-Object System.IO.BinaryWriter ([System.IO.File]::Create($Destination))
 try {
  $writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]$frames.Count)
  $offset=6+16*$frames.Count
  foreach($frame in $frames){
   $dimension=[byte]($frame.Size % 256)
   $writer.Write([byte[]]@($dimension,$dimension,0,0));$writer.Write([uint16]1);$writer.Write([uint16]32)
   $writer.Write([uint32]$frame.Bytes.Length);$writer.Write([uint32]$offset);$offset+=$frame.Bytes.Length
  }
  foreach($frame in $frames){$writer.Write([byte[]]$frame.Bytes)}
 } finally {$writer.Dispose()}
} finally {$src.Dispose()}
