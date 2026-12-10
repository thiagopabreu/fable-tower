param([Parameter(Mandatory=$true)][string]$ProjectDirectory)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName PresentationCore
Add-Type -AssemblyName WindowsBase
$base = Join-Path $ProjectDirectory 'art-dev/characters/tower-recruit'
$source = Join-Path $base 'archive/idle-v2/tower-recruit-idle-v2-00.png'
$canonical = Join-Path $base 'master/tower-recruit-master-v1.png'
$idle = Join-Path $base 'archive/idle-v3/tower-recruit-idle-v3'
$preview = Join-Path $base 'archive/tower-recruit-idle-v3-preview.gif'
$files = @($canonical,"$idle-00.png","$idle-01.png","$idle-02.png","$idle-03.png","$idle-256x64.png",$preview)
foreach ($file in $files) { if(Test-Path -LiteralPath $file){throw "Already exists: $file"} }
[void][IO.Directory]::CreateDirectory((Split-Path -Parent $canonical))
[IO.File]::Copy($source,$canonical)
[IO.File]::Copy($source,"$idle-00.png")
$master = [Drawing.Bitmap]::FromFile($source)
function Get-Part($x,$y) {
  if ($y -le 20) {return 'head'}
  if ($y -le 26) {
    $headEdges = @(@(26,40),@(27,40),@(28,39),@(29,38),@(31,37),@(33,35))
    $edge=$headEdges[$y-21]
    if($x -ge $edge[0] -and $x -le $edge[1]){return 'head'}
  }
  if ($x -lt 20 -and $y -ge 40){return 'weapon'}
  if ($x -ge 42 -and $y -ge 24 -and $y -le 35){return 'left'}
  if ($y -le 34 -and ($x -ge 23 -or $y -lt 32)){return 'chest'}
  return 'fixed'
}
$palette=[Collections.Generic.List[int]]::new()
$palette.Add([Drawing.Color]::FromArgb(85,96,108).ToArgb())
foreach ($y in 0..63) {foreach($x in 0..63) {$c=$master.GetPixel($x,$y); if($c.A -gt 0 -and !$palette.Contains($c.ToArgb())){$palette.Add($c.ToArgb())}}}
$frames=@($master)
foreach($index in 1..3) {
  $frame=[Drawing.Bitmap]::new(64,64)
  # Place the original ink on semantic layers, with a one-pixel underlap
  # at moving joints. Keep the head on top of armor and both on top of the belt.
  foreach($layer in @('fixed','weapon','chest','left','head')) {
    for($y=0;$y -lt 64;$y++){for($x=0;$x -lt 64;$x++){
      $c=$master.GetPixel($x,$y); if(!$c.A -or (Get-Part $x $y) -ne $layer){continue}
      $dx=0; $dy=0
      if($layer -eq 'left' -or ($layer -eq 'chest' -and $index -le 2) -or ($layer -eq 'head' -and $index -eq 2)){$dy=-1}
      if($layer -eq 'weapon' -and $index -eq 2 -and $y -ge 47){$dx=-1}
      if($dy -eq -1 -and $y -lt 63) {
        $below=$master.GetPixel($x,($y+1))
        if($below.A -and (Get-Part $x ($y+1)) -ne $layer){$frame.SetPixel($x,$y,$below)}
      }
      $frame.SetPixel(($x+$dx),($y+$dy),$c)
    }}
  }
  $frame.Save(("$idle-{0:D2}.png" -f $index),[Drawing.Imaging.ImageFormat]::Png)
  $frames+= $frame
}
$sheet=[Drawing.Bitmap]::new(256,64)
for($i=0;$i -lt 4;$i++){for($y=0;$y -lt 64;$y++){for($x=0;$x -lt 64;$x++){$sheet.SetPixel(($i*64+$x),$y,$frames[$i].GetPixel($x,$y))}}}
$sheet.Save("$idle-256x64.png",[Drawing.Imaging.ImageFormat]::Png)
# GIF89a, fixed global palette and opaque slate preview at 4x.
# Resets bound each 8-bit LZW stream segment below the next code width.
$gif=[IO.MemoryStream]::new()
$writer=[IO.BinaryWriter]::new($gif)
function Bytes([byte[]]$values){$writer.Write($values)}
function Word([uint16]$value){$writer.Write($value)}
$writer.Write([Text.Encoding]::ASCII.GetBytes('GIF89a'));Word 256;Word 256;Bytes @(246,0,0)
for($i=0;$i -lt 128;$i++){$color=if($i -lt $palette.Count){[Drawing.Color]::FromArgb($palette[$i])}else{[Drawing.Color]::Black};Bytes @($color.R,$color.G,$color.B)}
Bytes @(33,255,11);$writer.Write([Text.Encoding]::ASCII.GetBytes('NETSCAPE2.0'));Bytes @(3,1,0,0,0)
$delays=@(30,20,22,28)
for($i=0;$i -lt 4;$i++){
  Bytes @(33,249,4,4);Word $delays[$i];Bytes @(0,0,44);Word 0;Word 0;Word 256;Word 256;Bytes @(0,7)
  $codes=[Collections.Generic.List[byte]]::new()
  $count=0
  for($y=0;$y -lt 256;$y++){for($x=0;$x -lt 256;$x++){
    if($count -eq 0){$codes.Add(128)}
    $c=$frames[$i].GetPixel(($x -shr 2),($y -shr 2));$n=if($c.A){$palette.IndexOf($c.ToArgb())}else{0};$codes.Add([byte]$n)
    $count=($count+1)%120
  }}
  $codes.Add(129)
  $data=$codes.ToArray()
  for($p=0;$p -lt $data.Length;$p+=255){$size=[Math]::Min(255,$data.Length-$p);$writer.Write([byte]$size);$writer.Write($data,$p,$size)}
  Bytes @(0)
}
Bytes @(59)
$writer.Flush()
[IO.File]::WriteAllBytes($preview,$gif.ToArray())
$writer.Dispose();$gif.Dispose();$sheet.Dispose();foreach($frame in $frames){$frame.Dispose()}