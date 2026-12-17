#Requires -Version 5.1
param([switch]$M03)
$mission=if($M03){'M03'}else{'M02'}
$env:OPENEMPIRES_M03=if($M03){'1'}else{'0'}
$root=Split-Path $PSScriptRoot
$target=Join-Path $root ("builds\OpenEmpires-$mission-{0}.apk" -f (Get-Date -Format yyyyMMdd-HHmmss))
if(Test-Path -LiteralPath $target){throw "Existing APK: $target"}
$env:OPENEMPIRES_VALLEY="1"
try {
    & "$PSScriptRoot\build-android.ps1" -Output $target
    if($LASTEXITCODE -ne 0){throw "Valley build failed"}
} finally {Remove-Item Env:OPENEMPIRES_VALLEY,Env:OPENEMPIRES_M03}

