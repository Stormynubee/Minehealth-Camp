# Run a real parent/child transition in an isolated directory, with a disposable key.
$ErrorActionPreference='Stop'
$csc=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$rsa=New-Object System.Security.Cryptography.RSACryptoServiceProvider(2048)
$rsa.PersistKeyInCsp=$false
$entry=@'
class Handoff {
    public static int Main(string[] args) {
        if (args.Length>0) {
            if (NativeUpdate.Start(Array.IndexOf(args,"--signin")>=0)) return 5;
            bool tray=args[0]=="--tray";
            if (NativeUpdate.CompanionVersion()!=(tray?0:2)) return 8;
            if (!NativeUpdate.Resuming || NativeUpdate.InTray!=tray || !File.Exists("closed")) return 6;
            File.WriteAllText("resumed",args[0]);
            return 0;
        }
        NativeUpdate.Pending=2;
        if (NativeUpdate.Apply(3,true) || !NativeUpdate.Apply(2,true) || NativeUpdate.Apply(2,true)) return 7;
        System.Threading.Thread.Sleep(500);
        File.WriteAllText("closed","ok");
        return 0;
    }
}
'@
foreach($channel in 'windows','miso'){
 $root=New-Item -ItemType Directory -Path (Join-Path $env:TEMP ("camp-switch-"+[guid]::NewGuid()))
 Push-Location $root.FullName
 try {
  $source=Get-Content -Raw -LiteralPath "$PSScriptRoot\NativeUpdate.cs"
  $source=$source.Replace("Minehealth.Desktop.Update.","Test.$([guid]::NewGuid()).")
  $source=$source.Replace('@XML@',$rsa.ToXmlString($false)).Replace('@CHANNEL@',$channel)
  $source=$source -replace '(?s)string Root = Path.Combine\(.*?;','string Root = AppDomain.CurrentDomain.BaseDirectory;'
  if(!$source.Contains('string Root = AppDomain.CurrentDomain.BaseDirectory;')){throw "Isolation failed"}
  foreach($version in 1,2){
   $exe=if($version -eq 1){'parent.exe'}else{"$channel-2.exe"}
   Set-Content -Encoding UTF8 -Path update.cs -Value ($source.Replace('@VERSION@',"$version")+$entry)
   & $csc /nologo "/out:$exe" update.cs
   if($LASTEXITCODE){throw "Compilation failed"}
  }
  $hash=(Get-FileHash "$channel-2.exe").Hash.ToLowerInvariant()
  $fields="2`n$hash`n$hash"
  $message=[Text.Encoding]::UTF8.GetBytes("camp-native-1`n$channel`n$fields")
  $sig=[Convert]::ToBase64String($rsa.SignData($message,'SHA256'))
  Set-Content -Encoding ASCII -Path current.txt -Value "$fields`n$sig"
  & .\parent.exe
  if($LASTEXITCODE){throw "Parent handoff failed"}
  for($i=0;$i -lt 50 -and !(Test-Path resumed);$i++){Start-Sleep -Milliseconds 100}
  $expected=if($channel -eq 'miso'){'--signin'}else{'--tray'}
  if((Get-Content resumed) -ne $expected){throw "Wrong window mode"}
  Write-Output "$channel waited for the parent and resumed in background"
 } finally {Pop-Location}
}
$rsa.Dispose()
