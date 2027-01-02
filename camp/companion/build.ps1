param([string]$Sdk=$env:WEBVIEW2_LIB,[string]$Loader=$env:WEBVIEW2_LOADER)
$ErrorActionPreference="Stop"
Set-Location -LiteralPath $PSScriptRoot
New-Item -Force -ItemType Directory -Path '../../artifacts','qa' | Out-Null
if(!$Sdk){$Sdk='../../windows34-stage'}
if(!$Loader){$Loader=Join-Path $Sdk 'WebView2Loader.dll'}
node prepare.cjs
if($LASTEXITCODE){throw 'Companion resources failed'}
$fx=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$wpf=Join-Path $fx 'WPF'
$opts=@('/nologo','/t:winexe','/platform:x64',"/r:$Sdk\Microsoft.Web.WebView2.Core.dll","/resource:$Sdk\Microsoft.Web.WebView2.Core.dll,core","/resource:$Loader,loader",'/resource:Moonpeek.html,moonpeek','/resource:..\web\roomWorker.js,worker','/codepage:65001','/optimize+','/out:..\..\artifacts\Miso-3.7.0.exe','/win32icon:res\miso.ico','/r:System.dll','/r:System.Core.dll','/r:System.Xaml.dll','/r:System.Web.Extensions.dll','/r:System.Security.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:Microsoft.CSharp.dll',"/r:$wpf\WindowsBase.dll","/r:$wpf\PresentationCore.dll","/r:$wpf\PresentationFramework.dll",'/resource:..\src\plan.json,plan','/resource:res\phone.html,phone','/resource:res\room.png,room','/resource:..\web\panorama.png,sunset','/resource:coach.txt,coach','/resource:res\miso.ico,icon','/resource:Focusdesk.html,desk','/resource:res\meow1.wav,meow1','/resource:res\meow2.wav,meow2','/resource:res\emoji.png,emoji','/resource:res\emoji.txt,emojimap')
$opts+='/resource:..\src\moonPacks.json,packs'
$opts+='/resource:..\src\skyArt.json,skyArt'
$opts+='/resource:Call.html,callPage'
$opts+='/resource:..\src\call.js,callModule'
$opts+='/resource:Breathe.html,breathe'
$opts+='/resource:..\src\breatheScene.js,breatheScene'
foreach($sound in 'rain','waves','forest'){$opts+="/resource:..\web\$sound.ogg,$sound"}
foreach($file in (Get-ChildItem res\packs -File)){$opts+="/resource:res\packs\$($file.Name),$($file.Name)"}
foreach ($i in 0..9) {$opts+="/resource:res\loop$i.gif,loop$i"}
foreach ($i in 0..4) {$opts+="/resource:..\web\cat$i.png,cat$i"}
& "$fx\csc.exe" @opts Engine.cs UI.cs Pcm.cs Lectures.cs Water.cs WaterTests.cs Coach.cs CoachUI.cs Features.cs DailyGoals.cs CoachTests.cs Meditation.cs MeditationTests.cs Agent.cs Panels.cs Desktop.cs PetFloor.cs PetMenu.cs Playground.cs PetArt.cs Tests.cs Merge.cs Forest.cs Garden.cs Partner.cs Secret.cs Chat.cs GiftSky.cs ChatLinks.cs RequestComposer.cs Moonpeek.cs Call.cs Breathe.cs BreatheTests.cs ChatMedia.cs ChatPacks.cs Meow.cs RoomWorker.cs ..\windows\PartnerPipe.cs ..\windows\SignIn.cs ..\windows\ForestBus.cs ..\windows\ForestGuard.cs
if($LASTEXITCODE -ne 0){throw 'Build failed'}
