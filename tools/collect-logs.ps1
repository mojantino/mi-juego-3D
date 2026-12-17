#Requires -Version 5.1
<#
.SYNOPSIS
    Collects Unity logs and (optionally) Android/BlueStacks diagnostics for OpenEmpires.

.DESCRIPTION
    Always copies the local Unity Editor/UPM/build logs. When an ADB device is
    available it also saves logcat, getprop, package info, activity info and a
    screenshot. Everything lands in logs\captures\<timestamp>\.

.PARAMETER PackageName
    Android application id. Default com.openempires.game.

.PARAMETER OutDir
    Capture base folder (relative to repo root). Default logs\captures.

.PARAMETER Serial
    ADB serial. Defaults to the only connected device.

.PARAMETER AdbPath
    Explicit adb.exe. Defaults to Android SDK platform-tools, then BlueStacks HD-Adb.

.PARAMETER Bugreport
    Also run adb bugreport (slow, large zip).

.PARAMETER NoDevice
    Skip all ADB collection (local logs only).

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File tools\collect-logs.ps1
#>
[CmdletBinding()]
param(
    [string]$PackageName = 'com.openempires.game',
    [string]$OutDir = 'logs\captures',
    [string]$Serial,
    [string]$AdbPath,
    [switch]$Bugreport,
    [switch]$NoDevice
)

$ErrorActionPreference = 'Continue'
. (Join-Path $PSScriptRoot '_common.ps1')

$repo = Get-OpenEmpiresRepoRoot
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$target = Join-Path $repo (Join-Path $OutDir $stamp)
New-Item -ItemType Directory -Path $target -Force | Out-Null
Write-Host "[collect] Output: $target"

# ---- Local Unity / build logs ----
$localLogs = @(
    @{ Source = (Join-Path $repo 'logs\unity-android-build.log'); Name = 'unity-android-build.log' },
    @{ Source = (Join-Path $repo 'logs\build-result.json'); Name = 'build-result.json' },
    @{ Source = (Join-Path $env:LOCALAPPDATA 'Unity\Editor\Editor.log'); Name = 'unity-editor.log' },
    @{ Source = (Join-Path $env:LOCALAPPDATA 'Unity\Editor\upm.log'); Name = 'unity-upm.log' },
    @{ Source = (Join-Path $env:LOCALAPPDATA 'Unity\Editor\Editor-prev.log'); Name = 'unity-editor-prev.log' }
)

foreach ($item in $localLogs) {
    if (Test-Path -LiteralPath $item.Source) {
        Copy-Item -LiteralPath $item.Source -Destination (Join-Path $target $item.Name) -Force
        Write-Host "[collect] Copied $($item.Name)"
    }
}

if ($NoDevice) {
    Write-Host '[collect] Device collection skipped (-NoDevice).'
    Write-Host "[collect] Done: $target"
    exit 0
}

$adb = Find-OpenEmpiresAdb $AdbPath
if (-not $adb) {
    Write-Warning '[collect] adb.exe was not found; only local logs were collected.'
    exit 0
}

function Invoke-Adb {
    param([string[]]$Arguments)
    & $adb -s $script:SelectedSerial @Arguments 2>&1
}

$deviceLines = & $adb devices 2>&1
$known = @()
foreach ($line in $deviceLines) {
    if ($line -match '^(\S+)\s+device$') { $known += $Matches[1] }
}

# No device yet? Try BlueStacks localhost ADB ports (including the per-instance
# port stored by BlueStacks Desktop 16) before giving up.
if ($known.Count -eq 0 -and -not $Serial) {
    foreach ($port in (Get-OpenEmpiresBlueStacksAdbPorts)) {
        & $adb connect "127.0.0.1:$port" 2>&1 | Out-Null
    }
    $deviceLines = & $adb devices 2>&1
    $known = @()
    foreach ($line in $deviceLines) {
        if ($line -match '^(\S+)\s+device$') { $known += $Matches[1] }
    }
}

$deviceLines | Out-File -LiteralPath (Join-Path $target 'adb-devices.txt') -Encoding UTF8

if ($Serial) {
    $script:SelectedSerial = $Serial
} elseif ($known.Count -eq 1) {
    $script:SelectedSerial = $known[0]
} else {
    Write-Warning ("[collect] No single ADB device found. Known: {0}. Connect BlueStacks (see docs\BUILD_ANDROID.md) or pass -Serial." -f ($known -join ', '))
    Write-Host "[collect] Done (local logs only): $target"
    exit 0
}

Write-Host "[collect] Using device: $script:SelectedSerial"

Invoke-Adb @('shell', 'getprop') | Out-File -LiteralPath (Join-Path $target 'getprop.txt') -Encoding UTF8
Invoke-Adb @('shell', 'dumpsys', 'package', $PackageName) | Out-File -LiteralPath (Join-Path $target 'package.txt') -Encoding UTF8
Invoke-Adb @('shell', 'dumpsys', 'activity', 'activities') | Out-File -LiteralPath (Join-Path $target 'activities.txt') -Encoding UTF8
Invoke-Adb @('shell', 'dumpsys', 'window', 'windows') | Out-File -LiteralPath (Join-Path $target 'windows.txt') -Encoding UTF8
Invoke-Adb @('shell', 'pidof', $PackageName) | Out-File -LiteralPath (Join-Path $target 'pid.txt') -Encoding UTF8
Invoke-Adb @('logcat', '-d', '-v', 'threadtime') | Out-File -LiteralPath (Join-Path $target 'logcat.txt') -Encoding UTF8

# Filter the interesting lines so the handoff report stays readable.
$logcat = Join-Path $target 'logcat.txt'
if (Test-Path -LiteralPath $logcat) {
    Select-String -LiteralPath $logcat -Pattern 'OpenEmpires|Unity|AndroidRuntime|FATAL EXCEPTION|Exception|Error|Gralloc|GLES|Vulkan|IL2CPP|libunity' |
        ForEach-Object { $_.Line } |
        Out-File -LiteralPath (Join-Path $target 'logcat-interesting.txt') -Encoding UTF8
}

# Device-side screenshot + pull avoids binary corruption from PowerShell pipelines.
$remoteShot = '/sdcard/openempires_collect.png'
Invoke-Adb @('shell', 'screencap', '-p', $remoteShot) | Out-Null
$pull = Invoke-Adb @('pull', $remoteShot, (Join-Path $target 'screenshot.png'))
Write-Host "[collect] Screenshot: $pull"
Invoke-Adb @('shell', 'rm', $remoteShot) | Out-Null

if ($Bugreport) {
    Write-Host '[collect] Running adb bugreport (this can take a minute)...'
    Invoke-Adb @('bugreport', (Join-Path $target 'bugreport.zip')) | Out-Null
}

Write-Host "[collect] Done: $target"
