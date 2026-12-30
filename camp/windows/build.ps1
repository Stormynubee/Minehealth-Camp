param([string]$Sdk=$env:WEBVIEW2_LIB,[string]$Loader=$env:WEBVIEW2_LOADER)
$ErrorActionPreference="Stop"
if(!$Sdk -or !$Loader){throw 'Set WEBVIEW2_LIB (net462 folder) and WEBVIEW2_LOADER (x64 loader)'}
$dest=New-Item -Force -Type Directory -Path ../artifacts
$staging=New-Item -Force -Type Directory -Path ../windows34-stage
foreach($name in 'Microsoft.Web.WebView2.WinForms.dll','Microsoft.Web.WebView2.Core.dll'){Copy-Item -LiteralPath (Join-Path $Sdk $name) -Destination $staging}
Copy-Item -LiteralPath $Loader -Destination "$staging\WebView2Loader.dll"
Copy-Item -Recurse -Force -LiteralPath web -Destination $staging
Compress-Archive -Path "$staging\*" -DestinationPath ../camp34-build.zip -Force
$compiler="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $compiler /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /win32icon:windows\camp.ico /win32manifest:windows\camp.manifest /resource:..\camp34-build.zip,bundle /resource:windows\menucat.png,menucat /resource:web\panorama.png,trayview "/out:$dest\Minehealth-3.7.1.exe" /r:Microsoft.CSharp.dll /r:System.Security.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll "/r:$Sdk\Microsoft.Web.WebView2.Core.dll" "/r:$Sdk\Microsoft.Web.WebView2.WinForms.dll" windows\App.cs windows\Guard.cs windows\ForestGuard.cs windows\ForestBus.cs windows\PartnerPipe.cs windows\SignIn.cs windows\BoardDraft.cs windows\TrayMenu.cs companion\Agent.cs
if($LASTEXITCODE){throw 'C# compile failed'}
