#Requires -Version 5.1
$root=Split-Path $PSScriptRoot
$target=Join-Path $root ("builds\OpenEmpires-M02-{0}.apk" -f (Get-Date -Format yyyyMMdd-HHmmss))
if(Test-Path -LiteralPath $target){throw "Existing APK: $target"}
$env:OPENEMPIRES_VALLEY="1"
try {
    & "$PSScriptRoot\build-android.ps1" -Output $target
    if($LASTEXITCODE -ne 0){throw "Valley build failed"}
} finally {Remove-Item Env:OPENEMPIRES_VALLEY}

