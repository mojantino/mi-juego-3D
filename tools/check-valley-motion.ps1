#Requires -Version 5.1
param([string]$Serial='127.0.0.1:6610')
$adb="$env:LOCALAPPDATA\OpenEmpires\AndroidTools\SDK\platform-tools\adb.exe"
$folder=Join-Path (Split-Path $PSScriptRoot) ("logs\motion-"+(Get-Date -Format yyyyMMdd-HHmmss))
New-Item -ItemType Directory -Path $folder -ErrorAction Stop | Out-Null
function Invoke-MotionDevice {
    $out=& $adb -s $Serial @args
    if($LASTEXITCODE -ne 0){throw "adb $args failed"}
    $out
}
function Confirm-ValleyFocus {
    if(!(Invoke-MotionDevice shell dumpsys activity activities | Select-String '(mResumedActivity|topResumedActivity).*com\.mojantino\.valle/')){
        throw 'M03 must be in the foreground'
    }
}
function Save-MotionFrame([string]$Name){
    Confirm-ValleyFocus
    Invoke-MotionDevice shell screencap -p /sdcard/valley-motion.png
    Invoke-MotionDevice pull /sdcard/valley-motion.png "$folder\$Name.png"
}
Save-MotionFrame 'first'
Start-Sleep -Seconds 2
Save-MotionFrame 'second'
foreach($gesture in 'Pan','Pinch'){
    Confirm-ValleyFocus
    & "$PSScriptRoot\invoke-android-multitouch.ps1" -Serial $Serial -Gesture $gesture -PanX -150 -PanY 90 -ZoomDelta 125
    if($LASTEXITCODE -ne 0){throw "Gesture $gesture failed"}
    Start-Sleep 1
    Save-MotionFrame $gesture
}
Write-Host $folder
