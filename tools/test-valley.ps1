#Requires -Version 5.1
param([Parameter(Mandatory=$true)][string]$Apk,[string]$Serial="127.0.0.1:6610",[int]$Seconds=20,[switch]$Installed,[switch]$M03,[switch]$M04,[ValidateRange(0,2)][int[]]$Levels=@(1,0,2))
$adb="$env:LOCALAPPDATA\OpenEmpires\AndroidTools\SDK\platform-tools\adb.exe"
$pkg=if($M03 -or $M04){'com.mojantino.valle'}else{'com.openempires.valley'}
$aapt="$env:LOCALAPPDATA\OpenEmpires\AndroidTools\SDK\build-tools\36.0.0\aapt2.exe"
$description=& $aapt dump badging $Apk
if($LASTEXITCODE -ne 0 -or !($description -match "^package: name='$([regex]::Escape($pkg))'")){
    throw "Not the selected pilot APK"
}
$folder=Join-Path (Split-Path $PSScriptRoot) ("logs\valley-"+(Get-Date -Format yyyyMMdd-HHmmss))
New-Item -ItemType Directory -Path $folder -ErrorAction Stop | Out-Null
function Invoke-ValleyDevice {
    $out=& $adb -s $Serial @args
    if($LASTEXITCODE -ne 0){throw "adb $args failed"}
    $out
}
& $adb connect $Serial
if(!(Test-Path -LiteralPath $Apk)){throw "APK missing"}
if(!$Installed){
if(Invoke-ValleyDevice shell pm list packages $pkg | Where-Object {$_ -eq "package:$pkg"}){
    Invoke-ValleyDevice uninstall $pkg
}
Invoke-ValleyDevice install $Apk
}
foreach($level in $Levels){
    $base=Join-Path $folder "level$level"
    Invoke-ValleyDevice shell am force-stop $pkg
    Invoke-ValleyDevice shell am start --windowingMode 1 -n "$pkg/com.unity3d.player.UnityPlayerGameActivity" --ei detail $level
    Start-Sleep 3
    $appId=Invoke-ValleyDevice shell pidof $pkg
    for($i=0;$i -lt 45;$i++){
        $ready=Invoke-ValleyDevice logcat -d "--pid=$appId" -s Unity | Select-String "Valley ready"
        if($ready){break}
        Start-Sleep 1
    }
    if(!$ready){throw "No ready log for $level"}
    $expected=@('Low','Medium','High')[$level]
    if(!($ready.Line -match "Valley ready $expected ")){throw "Wrong detail level"}
    $ready.Line
    if($ready.Line -notmatch '1600x900'){
        Write-Warning 'Windowed sample. Select full screen in BlueStacks and repeat with -Installed.'
    }
    Start-Sleep 4
    Invoke-ValleyDevice shell dumpsys SurfaceFlinger --timestats -clear -enable | Out-Null
    try {
        Start-Sleep $Seconds
        $stats=Invoke-ValleyDevice shell dumpsys SurfaceFlinger --timestats -dump
        $stats | Set-Content "$base-stats.txt" -Encoding UTF8
        $stats | Select-String "averageFPS|layerName = .*$pkg"
        if(!($stats -match "layerName = .*$pkg")){throw "No SurfaceFlinger layer for $pkg"}
    } finally {Invoke-ValleyDevice shell dumpsys SurfaceFlinger --timestats -disable | Out-Null}
    Invoke-ValleyDevice shell screencap -p /sdcard/valley.png
    Invoke-ValleyDevice pull /sdcard/valley.png "$base.png"
    Invoke-ValleyDevice shell dumpsys meminfo $pkg | Set-Content "$base-memory.txt" -Encoding UTF8
    Invoke-ValleyDevice logcat -d "--pid=$appId" -s Unity | Set-Content "$base-log.txt" -Encoding UTF8
}
Write-Host $folder
