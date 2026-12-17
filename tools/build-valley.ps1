#Requires -Version 5.1
param([switch]$M03,[switch]$M04)
$mission=if($M04){'M04'}elseif($M03){'M03'}else{'M02'}
$env:OPENEMPIRES_M03=if($M03 -or $M04){'1'}else{'0'}
$env:OPENEMPIRES_M04=if($M04){'1'}else{'0'}
$root=Split-Path $PSScriptRoot
$target=Join-Path $root ("builds\OpenEmpires-$mission-{0}.apk" -f (Get-Date -Format yyyyMMdd-HHmmss))
if(Test-Path -LiteralPath $target){throw "Existing APK: $target"}
$env:OPENEMPIRES_VALLEY="1"
try {
    & "$PSScriptRoot\build-android.ps1" -Output $target
    if($LASTEXITCODE -ne 0){throw "Valley build failed"}
} finally {Remove-Item Env:OPENEMPIRES_VALLEY,Env:OPENEMPIRES_M03,Env:OPENEMPIRES_M04}
