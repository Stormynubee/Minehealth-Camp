# Run in Windows PowerShell against one built Miso executable per process.
# This measures offscreen software drawing, not the display's presented FPS.
param([Parameter(Mandatory=$true)][string]$Exe, [ValidateRange(1,600)][int]$Frames=60)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
$assembly=[Reflection.Assembly]::LoadFrom((Resolve-Path $Exe).Path)
$type=$assembly.GetType('Miso.Cat+GiftSurface',$true)
$retained=$type.GetMethod('SetTime')
foreach($kind in 'Hearts','Flowers'){
 $view=[Activator]::CreateInstance($type,[object[]]@(($kind -eq 'Flowers'),$false))
 $view.Measure([Windows.Size]::new(1920,1080))
 $view.Arrange([Windows.Rect]::new(0,0,1920,1080))
 $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new(1920,1080,96,96,[Windows.Media.PixelFormats]::Pbgra32)
 $times=@()
 $watch=[Diagnostics.Stopwatch]::new()
 # Sample the dense middle of a shower after warming the artwork cache.
 for($n=-8;$n -lt $Frames;$n++){
  $t=2.15+$n*.6/$Frames
  $watch.Restart()
  if($retained){$view.SetTime($t)}else{$view.time=$t; $view.InvalidateVisual()}
  $view.UpdateLayout()
  $bitmap.Clear()
  $bitmap.Render($view)
  $watch.Stop()
  if($n -ge 0){$times+=$watch.Elapsed.TotalMilliseconds}
 }
 if($retained -and [Windows.Media.VisualTreeHelper]::GetChildrenCount($view) -ne 168){
  throw 'Unexpected number of sprites at 1920 x 1080'
 }
 $sorted=$times|Sort-Object
 "$kind median $($sorted[[int][Math]::Floor($Frames*.5)]) ms, p95 $($sorted[[int][Math]::Ceiling($Frames*.95)-1]) ms"
}
