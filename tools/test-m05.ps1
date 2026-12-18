#Requires -Version 5.1
<#
.SYNOPSIS
    Installs the M05 APK, starts a real local match on BlueStacks, captures the
    first gameplay frames and measures SurfaceFlinger frame statistics.
.DESCRIPTION
    M05 validation helper. Unlike test-bluestacks.ps1 it uses a direct activity
    launch (so the optional "detail" profile extra can be passed) and does not
    copy the full build diagnostics at the end. It still uses real ADB touches,
    logcat and screenshots; no shortcuts.
#>
[CmdletBinding()]
param(
    [string]$Apk = 'builds\OpenEmpires-M05-20261217-231537.apk',
    [string]$PackageName = 'com.openempires.game',
    [string]$Serial = '127.0.0.1:6610',
    [string]$AdbPath,
    [switch]$Reinstall,
    [switch]$Installed,
    [switch]$Fresno,
    [switch]$ValleySeed,
    [switch]$Fullscreen,
    [ValidateRange(-1,2)][int]$Detail = -1,
    [string]$Seed,
    [int]$LaunchWaitSeconds = 24,
    [int]$GameStartTimeoutSeconds = 180,
    [int]$FpsSeconds = 20,
    [string]$OutDir = 'logs\captures'
)
$ErrorActionPreference = 'Continue'
. (Join-Path $PSScriptRoot '_common.ps1')
$repo = Get-OpenEmpiresRepoRoot
$adb = Find-OpenEmpiresAdb $AdbPath
if (-not $adb) { throw 'adb.exe was not found.' }
$apkPath = Get-OpenEmpiresApkPath $Apk
if (-not $apkPath) { throw "APK not found: $Apk" }
& $adb start-server 2>&1 | Out-Null
& $adb connect $Serial 2>&1 | Out-Null
$devices = @(& $adb devices 2>&1 | Where-Object { $_ -match '^\S+\s+device$' } | ForEach-Object { ($_ -split '\s+')[0] })
if ($devices -notcontains $Serial) { throw "ADB device not available: $Serial" }

$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$captureDir = Join-Path $repo (Join-Path $OutDir "$stamp-m05")
New-Item -ItemType Directory -Path $captureDir -Force | Out-Null
function Screenshot {
    param([string]$Name)
    $remote = "/sdcard/m05_$Name.png"
    & $adb -s $Serial shell screencap -p $remote 2>&1 | Out-Null
    $local = Join-Path $captureDir "$Name.png"
    & $adb -s $Serial pull $remote $local 2>&1 | Out-Null
    & $adb -s $Serial shell rm $remote 2>&1 | Out-Null
    if (Test-Path -LiteralPath $local) { Write-Host "[m05] Screenshot: $local" }
}
function HoldTap {
    param([int]$X, [int]$Y, [int]$Ms = 80)
    & $adb -s $Serial shell input swipe $X $Y $X $Y $Ms 2>&1 | Out-Null
}
function WaitForMarker {
    param([string]$Pattern, [int]$Seconds)
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) {
        $text = (& $adb -s $Serial logcat -d -v threadtime 2>&1 | Out-String)
        if ($text -match $Pattern) { return $true }
        Start-Sleep -Seconds 2
    }
    return $false
}
function Get-LayerStats {
    $raw = (& $adb -s $Serial shell dumpsys SurfaceFlinger --timestats -dump 2>&1 | Out-String)
    $idx = $raw.LastIndexOf('layerName = ')
    if ($idx -lt 0) { $idx = $raw.IndexOf('layerName = ') }
    $block = if ($idx -ge 0) { $raw.Substring($idx) } else { '' }
    $fps = ''; $frames = ''; $dropped = ''
    if ($block -match 'averageFPS\s*=\s*([0-9.]+)') { $fps = $Matches[1] }
    if ($block -match 'totalFrames\s*=\s*(\d+)') { $frames = $Matches[1] }
    if ($block -match 'droppedFrames\s*=\s*(\d+)') { $dropped = $Matches[1] }
    return @{ Raw = $block; Fps = $fps; Frames = $frames; Dropped = $dropped }
}

if ($Reinstall) { & $adb -s $Serial uninstall $PackageName 2>&1 | Out-Host }
if (-not $Installed) {
    Write-Host "[m05] Installing $apkPath"
    $install = & $adb -s $Serial install -r $apkPath 2>&1
    $install | Out-Host
    if (($install -join "`n") -notmatch 'Success') { throw 'adb install failed' }
}
& $adb -s $Serial logcat -c 2>&1 | Out-Null
& $adb -s $Serial shell am force-stop $PackageName 2>&1 | Out-Null
$component = "$PackageName/com.unity3d.player.UnityPlayerGameActivity"
if ($Detail -ge 0) {
    Write-Host "[m05] Launch with detail=$Detail"
    & $adb -s $Serial shell am start -n $component --ei detail $Detail 2>&1 | Out-Null
} else {
    Write-Host '[m05] Launch with default profile'
    & $adb -s $Serial shell monkey -p $PackageName -c android.intent.category.LAUNCHER 1 2>&1 | Out-Null
}
Start-Sleep -Seconds $LaunchWaitSeconds
if ($Fullscreen) {
    # BlueStacks Desktop opens new installations in a floating window.
    # Only use the known title-bar coordinates on this specific layout.
    function Get-MatchSurface {
        $focus = & $adb -s $Serial shell dumpsys activity activities | Select-String 'topResumedActivity.*com\.openempires\.game/'
        if (!$focus) { throw 'Expected the game in the foreground' }
        $appId = & $adb -s $Serial shell pidof $PackageName
        (& $adb -s $Serial logcat -d "--pid=$appId" -s Unity | Select-String 'EGLSurface:' | Select-Object -Last 1).Line
    }
    $surface = Get-MatchSurface
    if ($surface -match 'EGLSurface: \(900/458\)' -and ((& $adb -s $Serial shell wm size) -match '1600x900')) {
        HoldTap 1178 223
        Start-Sleep 1
        HoldTap 1178 293
        Start-Sleep 3
        $surface = Get-MatchSurface
    }
    if ($surface -notmatch 'EGLSurface: \(1600/900\)') { throw "Unexpected viewport $surface" }
    Write-Host "[Fresno] $surface"
}
Screenshot 'menu'

if ($Seed) {
    # Map Seed field in the 1600x900 main menu.
    HoldTap 534 374 90
    Start-Sleep -Milliseconds 1200
    & $adb -s $Serial shell input keyevent 123 2>&1 | Out-Null
    for ($i = 0; $i -lt 14; $i++) { & $adb -s $Serial shell input keyevent 67 2>&1 | Out-Null }
    & $adb -s $Serial shell input text $Seed 2>&1 | Out-Null
    Start-Sleep -Milliseconds 1500
    Screenshot 'menu-seed'
}

HoldTap 531 594 80
Start-Sleep -Seconds 2
if($ValleySeed){Screenshot "modes"; HoldTap 625 572 80}elseif($Fresno){ Screenshot "modes"; HoldTap 625 519 80 }else{ HoldTap 531 519 80 }
$started = WaitForMarker '\[SyncCheck\] Tick0 Checksum=' $GameStartTimeoutSeconds
if(($Fresno -or $ValleySeed) -and $started){
    $started=WaitForMarker '\[Fresno\] Pilot terrain' 10
    $mapName=if($ValleySeed){'Valle por semilla'}else{'Valle del Fresno'}
    if ($started) { $started=WaitForMarker "Map=$mapName " 5 }
}
if (-not $started) { Write-Warning '[m05] Local match marker not seen' }
# The first rendered gameplay frame can arrive a few seconds after SyncCheck;
# 5 s was not always enough and produced a blank-window screenshot.
Start-Sleep -Seconds 15
Screenshot 'match'

$seedLine = (& $adb -s $Serial logcat -d -v threadtime 2>&1 | Select-String '\[SyncCheck\] Map=' | Select-Object -Last 1 | Out-String).Trim()
$pss = ''
$stats = @{ Raw = ''; Fps = ''; Frames = ''; Dropped = '' }
if ($FpsSeconds -gt 0) {
    & $adb -s $Serial shell dumpsys SurfaceFlinger --timestats -clear -enable 2>&1 | Out-Null
    Start-Sleep -Seconds $FpsSeconds
    $stats = Get-LayerStats
    & $adb -s $Serial shell dumpsys SurfaceFlinger --timestats -disable 2>&1 | Out-Null
    $stats.Raw | Out-File -LiteralPath (Join-Path $captureDir 'frames.txt') -Encoding UTF8
    $mem = (& $adb -s $Serial shell dumpsys meminfo $PackageName 2>&1 | Select-String 'TOTAL PSS' | Select-Object -First 1 | Out-String).Trim()
    $pss = $mem
    Write-Host "[m05] FPS=$($stats.Fps) frames=$($stats.Frames) dropped=$($stats.Dropped)"
    Write-Host "[m05] $pss"
}
$unityLog = & $adb -s $Serial logcat -d -v threadtime -s Unity AndroidRuntime
$runtimeErrors = @($unityLog | Select-String 'FATAL EXCEPTION|Shader error|[a-zA-Z]+Exception:' | Where-Object { $_.Line -notmatch 'ClassNotFoundException: .*com.google.android.play.core.assetpacks.AssetPackManager' })
$interesting = ($unityLog |
    Select-String '\[Fresno\]|\[ValleyMap\]|\[SyncCheck\]|Exception|FATAL EXCEPTION|Shader error' |
    ForEach-Object { $_.Line })
$interesting | Out-File -LiteralPath (Join-Path $captureDir 'logcat-interesting.txt') -Encoding UTF8
$summary = @(
    "apk=$apkPath"
    "package=$PackageName"
    "detail=$Detail"
    "seedLine=$seedLine"
    "matchStarted=$started"
    "runtimeErrors=$($runtimeErrors.Count)"
    "fps=$($stats.Fps)"
    "frames=$($stats.Frames)"
    "dropped=$($stats.Dropped)"
    "memory=$pss"
    "capture=$captureDir"
)
$summary | Out-File -LiteralPath (Join-Path $captureDir 'summary.txt') -Encoding UTF8
$summary | ForEach-Object { Write-Host "[m05] $_" }
Write-Host "[m05] Capture: $captureDir"
if (-not $started) { exit 1 }
if (($Fresno -or $ValleySeed) -and $runtimeErrors.Count) {
    $runtimeErrors | Select-Object -First 3 | Write-Host
    exit 2
}
exit 0
