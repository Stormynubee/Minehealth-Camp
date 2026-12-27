# Run from the fresh native destination prepared by build.cjs.
param([Parameter(Mandatory=$true)][string]$Sdk,[Parameter(Mandatory=$true)][string]$Loader)
$ErrorActionPreference='Stop'
$env:CAMP_SIGNING_DIR="$env:LOCALAPPDATA\MinehealthBossSigning"
if (!(Test-Path "$env:CAMP_SIGNING_DIR\Camp.p12")) {throw 'Existing Boss Trail Android signing certificate required'}
function Assert-Step {if ($LASTEXITCODE){throw 'Build failed'}}
Push-Location pc/camp
try {
 & ./windows/build.ps1 -Sdk $Sdk -Loader $Loader
 Assert-Step
 & ./companion/build.ps1
 Assert-Step
} finally {Pop-Location}
Push-Location pc/artifacts
try {
 $p=Start-Process .\Minehealth-3.7.1.exe -ArgumentList '--check --check-battle' -Wait -PassThru
 if ($p.ExitCode){throw 'Boss Trail test failed'}
} finally {Pop-Location}
Push-Location mobile/camp
try {
 & ./android/build.ps1
 Assert-Step
} finally {Pop-Location}
