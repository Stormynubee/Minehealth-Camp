$ErrorActionPreference='Stop'
function Assert-Step { if($LASTEXITCODE){throw 'Native update test failed'} }
foreach ($channel in 'windows','miso'){
 $folder=if($channel -eq 'windows'){'windows'}else{'companion'}
 $name=if($channel -eq 'windows'){'Minehealth-3.7.1.exe'}else{'Miso-3.7.0.exe'}
 & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /out:TestFeed.exe TestFeed.cs "pc\camp\$folder\NativeUpdate.cs"
 Assert-Step
 & .\TestFeed.exe $channel "pc\artifacts\$name" @args
 Assert-Step
}
& javac --release 8 -d . mobile/camp/android/NativeFeed.java TestFeed.java
Assert-Step
& java -cp . org.minehealth.camp.TestFeed
Assert-Step
