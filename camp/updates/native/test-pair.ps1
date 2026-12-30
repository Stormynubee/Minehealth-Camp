# Build both test clients against a temporary signed feed, with no live profile or network.
$ErrorActionPreference='Stop'
$base=New-Item -ItemType Directory -Path (Join-Path $env:TEMP ("camp-pair-"+[guid]::NewGuid()))
$csc=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$rsa=New-Object System.Security.Cryptography.RSACryptoServiceProvider(2048)
$rsa.PersistKeyInCsp=$false
$aes=[Security.Cryptography.Aes]::Create()
$hash=[Security.Cryptography.SHA256]::Create()
function Digest([byte[]]$bytes){[BitConverter]::ToString($hash.ComputeHash($bytes)).Replace('-','').ToLowerInvariant()}
$entry=@'
class PairTest {
 public static int payloads,manifests;
 public static int Main(string[] args) {
  string mode=args[0];
  if(mode=="notice")NativeUpdate.NoticeInstall(null);
  else NativeUpdate.Check(null);
  if(mode=="stage"){
   NativeUpdate.Check(null);
   if(payloads!=2||manifests!=4)throw new Exception("Second check must read fresh manifests only");
  }
  int expected=mode=="reject"?0:2;
  if(NativeUpdate.Pending!=expected)throw new Exception("Unexpected target "+NativeUpdate.Pending);
  if(mode=="reject"&&NativeUpdate.InstalledDesktop(args[1]=="miso")!=null)throw new Exception("Invalid shortcut target");
  if(mode=="stage"||mode=="offline") {
   if(Path.GetFileName(NativeUpdate.InstalledDesktop(true))!="miso-2.exe")throw new Exception("Missing Miso target");
   if(Path.GetFileName(NativeUpdate.InstalledDesktop(false))!="windows-2.exe")throw new Exception("Verified startup target unavailable");
   foreach(string host in new[]{"windows","miso"})
    if(File.ReadAllText(Path.Combine(host,host+"-2.exe"))!=host)throw new Exception("Wrong package");
  }
  return 0;
 }
}
'@
Push-Location $base.FullName
try{
 $source=Get-Content -Raw -LiteralPath "$PSScriptRoot\NativeUpdate.cs"
 $source=$source.Replace('@XML@',$rsa.ToXmlString($false)).Replace('@VERSION@','1').Replace('@KEY@',[Convert]::ToBase64String($aes.Key))
 $source=$source -replace '(?s)string Root = Path.Combine\(.*?;','string Root = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Channel);'
 $source=$source -replace '(?s)static byte\[\] FetchFor\(.*?static byte\[\] Decode\(', 'static byte[] FetchFor(string channel,string suffix,int limit){if(suffix.StartsWith(".txt?check="))PairTest.manifests++;else if(suffix.StartsWith(".bin?v="))PairTest.payloads++;return File.ReadAllBytes("feed/"+channel+suffix.Split((char)63)[0]);} static byte[] Decode('
 $source=$source.Replace('static void Check(object','internal static void Check(object').Replace('static void NoticeInstall(object','internal static void NoticeInstall(object')
 $source=$source.Replace('Minehealth.Desktop.Update.',"Test.$([guid]::NewGuid()).")
 if($source.Contains('Environment.GetFolderPath') -or $source.Contains('WebRequest.Create')){throw "Isolation failed"}
 New-Item -ItemType Directory -Path feed,windows,miso | Out-Null
 foreach($channel in 'windows','miso'){
  $data=[Text.Encoding]::UTF8.GetBytes($channel)
  $aes.GenerateIV()
  $enc=$aes.CreateEncryptor()
  [byte[]]$sealed=$aes.IV+$enc.TransformFinalBlock($data,0,$data.Length)
  $enc.Dispose()
  $fields="2`n$(Digest $sealed)`n$(Digest $data)"
  $msg=[Text.Encoding]::UTF8.GetBytes("camp-native-1`n$channel`n$fields")
  $sig=[Convert]::ToBase64String($rsa.SignData($msg,'SHA256'))
  [IO.File]::WriteAllBytes((Join-Path $base.FullName "feed/$channel.bin"),$sealed)
  [IO.File]::WriteAllText((Join-Path $base.FullName "feed/$channel.txt"),"$fields`n$sig")
  Set-Content -Encoding UTF8 -Path test.cs -Value ($source.Replace('@CHANNEL@',$channel)+$entry)
  & $csc /nologo "/out:$channel.exe" test.cs
  if($LASTEXITCODE){throw 'Compiler failed'}
 }
 foreach($channel in 'windows','miso'){
  $other=if($channel -eq 'windows'){'miso'}else{'windows'}
  & ".\$channel.exe" stage
  if($LASTEXITCODE){throw 'Pair staging failed'}
  Rename-Item feed unavailable
  & ".\$other.exe" notice
  if($LASTEXITCODE){throw 'Did not notice peer download'}
  & ".\$channel.exe" offline
  if($LASTEXITCODE){throw 'Offline check lost pending update'}
  Copy-Item "$channel/current.txt" "$other/current.txt" -Force
  & ".\$other.exe" reject $other
  if($LASTEXITCODE){throw 'Accepted wrong channel'}
  Rename-Item unavailable feed
  Remove-Item windows/*,miso/*
  Write-Output "$channel staged both updates, peer noticed offline, wrong channel rejected"
 }
}finally{
 Pop-Location
 $rsa.Dispose();$aes.Dispose();$hash.Dispose()
 Remove-Item -LiteralPath $base.FullName -Recurse -Force
}
