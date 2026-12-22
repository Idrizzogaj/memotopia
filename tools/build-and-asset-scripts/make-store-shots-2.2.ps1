Add-Type -AssemblyName System.Drawing
# Store screenshots for Memotopia 2.2 from real iPhone screenshots (docs/store-screenshots/raw-2.2) -> docs/store-screenshots/2.2
$root='C:\Users\IdrZog_MEM\GitProjects\memotopia-ui\docs\store-screenshots'
$rawDir="$root\raw-2.2"; $outRoot="$root\2.2"
$items=@(
 @('IMG_2940.PNG','Train your brain.|Challenge your friends.'),
 @('IMG_2941.PNG','Memory and Focus|in one app'),
 @('IMG_2943.PNG','NEW Focus:|fast 90-second games'),
 @('IMG_2946.PNG','Train your attention|green and red'),
 @('IMG_2950.PNG','20 levels in every game|with stars'),
 @('IMG_2951.PNG','NEW Says:|repeat the sequence'),
 @('IMG_2947.PNG','Follow your progress|levels, stars and XP'),
 @('IMG_2953.PNG','Every game|at a glance')
)
function Round($g,$img,$x,$y,$w,$h,$r){
  $p=New-Object Drawing.Drawing2D.GraphicsPath; $d=$r*2
  $p.AddArc($x,$y,$d,$d,180,90); $p.AddArc($x+$w-$d,$y,$d,$d,270,90); $p.AddArc($x+$w-$d,$y+$h-$d,$d,$d,0,90); $p.AddArc($x,$y+$h-$d,$d,$d,90,90); $p.CloseFigure()
  $g.SetClip($p); $g.DrawImage($img,$x,$y,$w,$h); $g.ResetClip()
  $pen=New-Object Drawing.Pen([Drawing.Color]::FromArgb(255,255,255,255),10); $g.DrawPath($pen,$p)
}
function Make($W,$H,$shotW,$top,$capSize,$outDir){
  New-Item -ItemType Directory -Force $outDir | Out-Null; $n=0
  foreach($it in $items){ $n++
    $src=[Drawing.Image]::FromFile("$rawDir\$($it[0])")
    $bmp=New-Object Drawing.Bitmap $W,$H,([Drawing.Imaging.PixelFormat]::Format24bppRgb); $g=[Drawing.Graphics]::FromImage($bmp)   # 24-bit: Apple rejects images with an alpha channel
    $g.SmoothingMode='AntiAlias'; $g.InterpolationMode='HighQualityBicubic'; $g.TextRenderingHint='AntiAliasGridFit'
    $br=New-Object Drawing.Drawing2D.LinearGradientBrush((New-Object Drawing.Rectangle 0,0,$W,$H),[Drawing.Color]::FromArgb(255,123,31,255),[Drawing.Color]::FromArgb(255,70,20,180),90)
    $g.FillRectangle($br,0,0,$W,$H)
    $font=New-Object Drawing.Font('Segoe UI',$capSize,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
    $sf=New-Object Drawing.StringFormat; $sf.Alignment='Center'; $sf.LineAlignment='Center'
    $lines=$it[1] -split '\|'; $lh=$capSize*1.25
    for($i=0;$i -lt $lines.Count;$i++){ $rect=New-Object Drawing.RectangleF 0,($top*0.15+$i*$lh),$W,$lh; $g.DrawString($lines[$i],$font,[Drawing.Brushes]::White,$rect,$sf) }
    $shotH=[int]($shotW*$src.Height/$src.Width); $x=[int](($W-$shotW)/2); $y=$H-$shotH-[int]($H*0.035)
    Round $g $src $x $y $shotW $shotH ([int]($shotW*0.06))
    $bmp.Save(("$outDir\{0:D2}.png" -f $n),[Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose(); $src.Dispose()
  }
}
Make 1206 2622 960 470 102 "$outRoot\app-store-iphone-6.3"
Make 1320 2868 1050 515 112 "$outRoot\app-store-iphone-6.9"
Make 1080 2160 760 330 86 "$outRoot\google-play-phone"
Make 2064 2752 960 500 130 "$outRoot\app-store-ipad-13"
Make 2007 2853 970 560 130 "$outRoot\app-store-iphone-duo"
'done'
