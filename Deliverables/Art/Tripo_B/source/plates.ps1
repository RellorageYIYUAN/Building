# PowerShell 7, Windows GDI+ layout for original orthographic projections
using namespace System.Drawing
using namespace System.Drawing.Drawing2D
using namespace System.Drawing.Text
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Set-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
$items=Get-Content -LiteralPath 'assets.json' -Raw -Encoding UTF8 | ConvertFrom-Json
$red='9F3925'; $ink='203533'; $muted='536965'; $rule='D2DCD7'; $teal='1B635E'; $sand='F7F5F0'
function New-Page([int]$w,[int]$h) {
    $script:page=[Bitmap]::new($w,$h)
    $script:g=[Graphics]::FromImage($page)
    $g.Clear([Color]::White)
    $g.SmoothingMode=[SmoothingMode]::AntiAlias
    $g.InterpolationMode=[InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode=[PixelOffsetMode]::HighQuality
    $g.TextRenderingHint=[TextRenderingHint]::AntiAliasGridFit
}
function Save-Page($file) {
    $page.Save([IO.Path]::GetFullPath($file,(Get-Location).Path),[System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $page.Dispose()
}
function Add-Block($x,$y,$w,$h,$hex) {
    $brush=[SolidBrush]::new([ColorTranslator]::FromHtml('#'+$hex))
    $g.FillRectangle($brush,[single]$x,[single]$y,[single]$w,[single]$h)
    $brush.Dispose()
}
function Add-Rule($x1,$y1,$x2,$y2,$hex=$rule,$width=2) {
    $p=[Pen]::new([ColorTranslator]::FromHtml('#'+$hex),$width)
    $g.DrawLine($p,[single]$x1,[single]$y1,[single]$x2,[single]$y2)
    $p.Dispose()
}
function Add-Label($str,$x,$y,$pt,$hex=$ink,$align='Near',$family='Microsoft YaHei',$bold=$false,$width=2000) {
    $style=if($bold){[FontStyle]::Bold}else{[FontStyle]::Regular}
    $font=[Font]::new($family,[single]$pt,$style,[GraphicsUnit]::Pixel)
    $sf=[StringFormat]::new()
    $sf.Alignment=[StringAlignment]::$align
    $sf.LineAlignment=[StringAlignment]::Near
    if($align -eq 'Center'){$x-=$width/2}elseif($align -eq 'Far'){$x-=$width}
    $brush=[SolidBrush]::new([ColorTranslator]::FromHtml('#'+$hex))
    $g.DrawString([string]$str,$font,$brush,[RectangleF]::new($x,$y,$width,220),$sf)
    $brush.Dispose();$sf.Dispose();$font.Dispose()
}
function Add-PlateImage($path,$cx,$cy,$w,$h,$crop=$false) {
    $bm=[Bitmap]::FromFile((Resolve-Path -LiteralPath $path).Path)
    $n=$bm.Width
    if($crop) {
        $top=0;$bottom=$n-1
        :toploop for($j=0;$j -lt $n;$j+=3){for($k=0;$k -lt $n;$k+=6){if($bm.GetPixel($k,$j).B -lt 248){$top=$j;break toploop}}}
        :bottomloop for($j=$n-1;$j -ge 0;$j-=3){for($k=0;$k -lt $n;$k+=6){if($bm.GetPixel($k,$j).B -lt 248){$bottom=$j;break bottomloop}}}
        $s=[Math]::Min(($w/($n*.90)),($h/($bottom-$top+14)))
        $w=$s*$n*.92; $h=$s*($bottom-$top+14)
        $src=[RectangleF]::new($n*.04,$top-7,$n*.92,$bottom-$top+14)
    }else{
        $src=[RectangleF]::new(($n-$w/$scale)/2,($n-$h/$scale)/2,$w/$scale,$h/$scale)
    }
    $dest=[RectangleF]::new($cx-$w/2,$cy-$h/2,$w,$h)
    $g.DrawImage($bm,$dest,$src,[GraphicsUnit]::Pixel)
    $bm.Dispose()
}
function Add-View($file,$cx,$cy,$w,$h,$caption,$tag,$measure) {
    $fit=$script:factor
    $scale=$fit*$script:longest/(1536*.88)
    Add-PlateImage $file $cx $cy ($w*$fit+12) ($h*$fit+12)
    $yy=$cy+$h*$fit/2+26
    $x0=$cx-$w*$fit/2; $x1=$cx+$w*$fit/2
    Add-Rule $x0 $yy $x1 $yy 'A3B6B1' 2
    foreach($xx in @($x0,$x1)){Add-Rule ($xx-7) ($yy+7) ($xx+7) ($yy-7) $teal 2}
    Add-Label "$caption    $tag   /   $measure" $cx ($yy+15) 29 $ink 'Center' 'Microsoft YaHei' $false 720
}
function Add-Facts($x,$y,$w,$item){
    Add-Rule $x $y ($x+$w) $y $teal 3
    Add-Label '用途' $x ($y+26) 28 $red 'Near' 'Microsoft YaHei' $true
    Add-Label $item.usage ($x+102) ($y+26) 28 $ink 'Near' 'Microsoft YaHei' $false ($w-102)
    Add-Label '复核' $x ($y+150) 28 $red 'Near' 'Microsoft YaHei' $true
    Add-Label $item.check ($x+102) ($y+150) 28 $ink 'Near' 'Microsoft YaHei' $false ($w-102)
}
function Add-Header($item,$num,$series){
    Add-Block 92 60 102 102 $red
    Add-Label $num 143 74 54 'FFFFFF' 'Center' 'Georgia'
    Add-Label $item.name 228 44 63 $ink 'Near' 'Microsoft YaHei' $true
    Add-Label ($item.en.ToUpperInvariant()) 232 134 26 $muted 'Near' 'Georgia'
    Add-Label "紫禁营造师     /     $series     /     三视图" 2300 52 31 $teal 'Far' 'Microsoft YaHei' $true
    $a,$b,$c=$item.size
    Add-Label "宽 $a    ×    高 $b    ×    深 $c    mm" 2300 117 34 $ink 'Far'
    Add-Rule 92 207 2308 207 $ink 3
}
$ref=[pscustomobject]@{name='九件成品参照';en='Palace assembly';size=@(600,400,420);usage='按台基、四柱、额枋框、斗栱层、重檐顶、正脊的顺序组合。';check='六种网格组成九件。此图只检查整体比例，制作时逐种生成。'}
foreach($item in (@($items)+@($ref))) {
    if($item -eq $ref){$dir='reference/Palace';$num='合';$series='拼合校核';$out='reference/Palace_Sheet.png'}
    else {
        $dir="models/$($item.id)";$num=$item.id.Substring(0,2)
        $series=if([int]$num -le 6){'殿宇构件'}else{'庭院陈设'}
        $out="$dir/Sheet.png"
    }
    $w,$h,$d=$item.size
    $script:longest=($item.size | Measure-Object -Maximum).Maximum
    if($h -gt $w){
        $script:factor=[Math]::Min(1030/$h,650/$w)
        New-Page 2400 1580
        Add-Header $item $num $series
        Add-View "$dir/Multi/Front.png" 466 819 $w $h '正视' 'FRONT' "$w × $h"
        Add-View "$dir/Multi/Right.png" 1193 819 $d $h '右视' 'RIGHT' "$d × $h"
        Add-View "$dir/Top.png" 1935 616 $w $d '俯视' 'TOP' "$w × $d"
        Add-Facts 1580 1070 724 $item
    }else{
        $script:factor=[Math]::Min([Math]::Min(1260/$w,775/$d),1280/($h+$d))
        $fh=$h*$factor; $th=$d*$factor
        $fy=318+$fh/2; $ty=532+$fh+[Math]::Max(153.0,$th/2)
        $Htot=($ty+[Math]::Max(153.0,$th/2)+242)
        New-Page 2400 $Htot
        Add-Header $item $num $series
        Add-View "$dir/Multi/Front.png" 748 $fy $w $h '正视' 'FRONT' "$w × $h"
        Add-View "$dir/Multi/Right.png" 1894 $fy $d $h '右视' 'RIGHT' "$d × $h"
        Add-View "$dir/Top.png" 748 $ty $w $d '俯视' 'TOP' "$w × $d"
        Add-Facts 1490 ($ty-100) 810 $item
    }
    $y=$page.Height-94
    Add-Rule 92 $y 2308 $y
    Add-Label '同图等比例正投影     /     建议尺寸以毫米计     /     正面朝 −Z，顶部朝 +Y' 92 ($y+25) 24 $muted
    Add-Label '装配校核用图     ·     请勿整张上传' 2306 ($y+25) 25 $red 'Far'
    Save-Page $out
}
New-Page 2000 1370
Add-Block 0 0 2000 166 $sand
Add-Block 70 44 9 78 $red
Add-Label '紫禁营造师' 105 35 60 $ink 'Near' 'Microsoft YaHei' $true
Add-Label '分工 B    /    模型图录' 502 63 33 $muted
Add-Label '06   殿宇构件      +      07   庭院陈设' 1927 60 32 $teal 'Far' 'Microsoft YaHei' $true
Add-PlateImage 'reference/Palace.png' 463 488 785 528 $true
Add-Label '成品参照     /     四柱复用，六种模型拼成九件' 465 796 27 $teal 'Center'
Add-Rule 908 215 908 847
for($i=0;$i -lt 13;$i++){
    $it=$items[$i]
    if($i -lt 6){
        $x=1113+($i%3)*325; $y=342+[Math]::Floor($i/3)*330; $ww=298; $hh=221; $yy=$y+130
    }else{
        $x=188+($i-6)*271; $y=1112; $ww=242; $hh=226; $yy=1266
    }
    Add-PlateImage "models/$($it.id)/Single.png" $x $y $ww $hh $true
    Add-Label ($it.id.Substring(0,2)+'   '+$it.name) $x $yy 24 $ink 'Center'
}
Add-Rule 70 890 1930 890 $teal 2
Add-Label '小院与工坊' 68 914 28 $red 'Near' 'Microsoft YaHei' $true
Add-Label '各物件独立缩放，实际尺寸见单件三视图' 1930 919 23 $muted 'Far'
Save-Page 'Overview.png'
