# Desenha o cristal do PRISMA! (luz branca no meio, cores em volta) e grava prisma.png e prisma.ico.
Add-Type -AssemblyName System.Drawing
$k=4; $g0=New-Object Drawing.Bitmap 1024,1024; $g=[Drawing.Graphics]::FromImage($g0); $g.SmoothingMode='AntiAlias'
$p=@{T=128,8;L=46,86;A=98,102;B=160,102;R=210,86;l1=52,164;a1=100,160;b1=158,160;r1=204,164;F=128,248}
$faces=@(
 @('T L A','#FF5A6E','#FF2D55'),@('T A B','#FFD27A','#FF9F2E'),@('T B R','#FFE94D','#E8C400'),
 @('L A a1 l1','#FF4FB4','#D9249A'),@('A B b1 a1','#FFFFFF','#DCEBFF'),@('B R r1 b1','#4BEB8C','#14B866'),
 @('l1 a1 F','#A05BFF','#6A2BE0'),@('a1 b1 F','#4F8DFF','#2257E6'),@('b1 r1 F','#35DDF5','#0AA3CF'))
foreach ($f in $faces) {
  $n=$f[0].Split(' '); $pts=[Drawing.PointF[]]@($n | ForEach-Object { $key=$_; $v=($p.GetEnumerator() | Where-Object { $_.Key -ceq $key }).Value; New-Object Drawing.PointF ($v[0]*$k),($v[1]*$k) })
  $x=$pts | Measure-Object X -Minimum -Maximum; $y=$pts | Measure-Object Y -Minimum -Maximum
  $b=New-Object Drawing.Drawing2D.LinearGradientBrush (New-Object Drawing.PointF $x.Minimum,($y.Minimum-1)),(New-Object Drawing.PointF $x.Maximum,($y.Maximum+1)),([Drawing.ColorTranslator]::FromHtml($f[1])),([Drawing.ColorTranslator]::FromHtml($f[2]))
  $g.FillPolygon($b,$pts); $c=New-Object Drawing.Pen ([Drawing.Color]::FromArgb(150,255,255,255)),7; $c.LineJoin='Round'; $g.DrawPolygon($c,$pts)
}
$g.Dispose(); $pngs=@(); $tams=256,128,64,48,32,24,16
foreach ($t in $tams) { $m=New-Object Drawing.Bitmap $t,$t; $h=[Drawing.Graphics]::FromImage($m); $h.InterpolationMode='HighQualityBicubic'; $h.PixelOffsetMode='HighQuality'; $h.DrawImage($g0,0,0,$t,$t); $h.Dispose(); $s=New-Object IO.MemoryStream; $m.Save($s,[Drawing.Imaging.ImageFormat]::Png); $pngs+=,$s.ToArray(); if ($t -eq 256) { $m.Save("$PWD\prisma.png") } }
$w=New-Object IO.BinaryWriter ([IO.File]::Create("$PWD\prisma.ico")); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$tams.Count); $o=6+16*$tams.Count
for ($i=0;$i -lt $tams.Count;$i++) { $z=[byte]($tams[$i]%256); $w.Write($z); $w.Write($z); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$pngs[$i].Length); $w.Write([uint32]$o); $o+=$pngs[$i].Length }
foreach ($q in $pngs) { $w.Write([byte[]]$q) }; $w.Close()
# folha para conferir em fundo escuro e claro
$b=New-Object Drawing.Bitmap 900,300; $g=[Drawing.Graphics]::FromImage($b); $g.Clear([Drawing.Color]::FromArgb(23,26,33)); $g.FillRectangle([Drawing.Brushes]::WhiteSmoke,450,0,450,300)
foreach ($d in 0,450) { $x=$d+10; foreach ($i in 0,2,4,6) { $m=[Drawing.Image]::FromStream((New-Object IO.MemoryStream (,$pngs[$i]))); $g.DrawImage($m,$x,20,$tams[$i],$tams[$i]); $x+=$tams[$i]+12 } }; $b.Save("$PWD\teste\icone.png")
