$assembly=[Reflection.Assembly]::LoadFile((Resolve-Path Sideglass.exe).Path)
$map=$assembly.GetType('Session').GetMethod('Map',[Reflection.BindingFlags]'NonPublic,Static')
foreach($w in 1,960,1920,2560){
 foreach($x in -200,0,5000,10000,12000){
  $r=$map.Invoke($null,@($x,$w))
  if($r -lt 0 -or $r -ge $w -or ($x -le 0 -and $r -ne 0) -or ($x -ge 10000 -and $r -ne ($w-1))){throw "Mapping error"}
 }
}
'Coordinate edge checks passed'
