param([string]$Sdk="$HOME\AppData\Local\Android\Sdk")
$ErrorActionPreference='Stop'
$tools="$Sdk\build-tools\35.0.0"
$platform="$Sdk\platforms\android-35\android.jar"
$work=New-Item -Force -ItemType Directory -Path '../AndroidStage33'
$target=New-Item -ItemType Directory -Force -Path '../artifacts'
$classes=New-Item -ItemType Directory -Force -Path "$work\classes"
$keys=if($env:CAMP_SIGNING_DIR){Get-Item -LiteralPath $env:CAMP_SIGNING_DIR}else{New-Item -ItemType Directory -Force -Path '../MinehealthSigning'}
function Check-BuildStep {if($LASTEXITCODE){throw "Build step exited with $LASTEXITCODE"}}
& "$tools\aapt2.exe" compile --dir android/res -o "$work\res.zip"
Check-BuildStep
& "$tools\aapt2.exe" link -I $platform -A web --manifest android/AndroidManifest.xml -o "$work\app.zip" "$work\res.zip"
Check-BuildStep
& javac -encoding UTF-8 --release 8 -classpath $platform -d "$classes" android/Camp.java android/Bell.java android/Grove.java android/ShortsRules.java android/ShortsGuard.java
Check-BuildStep
& jar cf "$work\code.jar" -C "$classes" .
Check-BuildStep
& java -cp "$tools\lib\d8.jar" com.android.tools.r8.D8 --min-api 26 --lib "$platform" --output "$work" "$work\code.jar"
Check-BuildStep
& jar uf "$work\app.zip" -C "$work" classes.dex
Check-BuildStep
& "$tools\zipalign.exe" -f 4 "$work\app.zip" "$work\aligned.apk"
Check-BuildStep
$store="$keys\Camp.p12"
$secure="$keys\personal.dpapi"
if(!(Test-Path $secure)){
 if(Test-Path $store){throw 'Missing signing secret'}
 $b=New-Object byte[] 32
 [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b)
 ConvertTo-SecureString ([Convert]::ToBase64String($b)) -AsPlainText -Force | ConvertFrom-SecureString | Set-Content $secure
}
try {
 $env:CAMP_PASS=[Net.NetworkCredential]::new('',((Get-Content $secure) | ConvertTo-SecureString)).Password
 if(!(Test-Path $store)){
 & keytool -genkeypair -keystore "$store" -storetype PKCS12 -storepass:env CAMP_PASS -alias camp -keyalg RSA -keysize 3072 -validity 10000 -dname 'CN=Minehealth Personal Build'
 Check-BuildStep
 }
 & java -jar "$tools\lib\apksigner.jar" sign --ks "$store" --ks-pass env:CAMP_PASS --v4-signing-enabled false --out "$target\Minehealth-3.7.0.apk" "$work\aligned.apk"
 Check-BuildStep
 & java -jar "$tools\lib\apksigner.jar" verify -v "$target\Minehealth-3.7.0.apk"
 Check-BuildStep
}finally{$env:CAMP_PASS=$null}
& "$tools\aapt.exe" dump badging "$target\Minehealth-3.7.0.apk" | Select-Object -First 15


