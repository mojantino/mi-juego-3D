#Requires -Version 5.1
<#
.SYNOPSIS
    Sends a synthetic two-finger Pan or Pinch gesture to an Android device/BlueStacks.

.DESCRIPTION
    'adb shell input' only supports one pointer, so this helper talks directly to the
    Linux multitouch input device (protocol B) with 'sendevent'. It auto-detects the
    first device exposing ABS_MT_SLOT + ABS_MT_POSITION_X/Y, reads its coordinate range
    and the guest display size, then moves two touch slots.

    Used in Mission 01 to verify MobileTouchInput's two-finger camera pan and pinch zoom
    on BlueStacks. The Android shell user must be allowed to write the event device
    (true on BlueStacks; on production devices this normally needs root, so treat it as
    a test-only tool).

    The synthetic touch device must already be enabled on BlueStacks (see
    docs\BUILD_ANDROID.md). Coordinates are in device pixels of the current orientation.

.PARAMETER Gesture
    Pan or Pinch.

.PARAMETER CenterX / CenterY
    Midpoint of the two fingers in device pixels (default 800,450 for a 1600x900 guest).

.PARAMETER Spread
    Initial distance between the fingers in pixels (horizontal), default 200.

.PARAMETER PanX / PanY
    Total midpoint movement for Pan in pixels, default 150,-100 (drag map right/up).

.PARAMETER ZoomDelta
    Total change of finger distance for Pinch in pixels, default 200 (spread apart = zoom in).

.PARAMETER Steps / StepDelayMs
    Number of move steps and the pause between them. More steps produce smoother gestures.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File tools\invoke-android-multitouch.ps1 -Gesture Pan

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File tools\invoke-android-multitouch.ps1 -Gesture Pinch -Serial 127.0.0.1:6610 -ZoomDelta 250
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('Pan', 'Pinch')]
    [string]$Gesture,
    [string]$Serial,
    [string]$AdbPath,
    [int]$CenterX = 800,
    [int]$CenterY = 450,
    [int]$Spread = 200,
    [int]$PanX = 150,
    [int]$PanY = -100,
    [int]$ZoomDelta = 200,
    [int]$Steps = 15,
    [int]$StepDelayMs = 30
)

# Native stderr is not a terminating error in Windows PowerShell 5.1 unless redirected
# while ErrorActionPreference=Stop; keep going and throw explicitly.
$ErrorActionPreference = 'Continue'
. (Join-Path $PSScriptRoot '_common.ps1')

$adb = Find-OpenEmpiresAdb $AdbPath
if (-not $adb) { throw 'adb.exe was not found. Install platform-tools or pass -AdbPath.' }

# ---- Connect / pick a device ----
if (-not $Serial) {
    $known = @()
    foreach ($line in (& $adb devices 2>&1)) {
        if ($line -match '^(\S+)\s+device$') { $known += $Matches[1] }
    }
    if ($known.Count -eq 0) {
        foreach ($port in (Get-OpenEmpiresBlueStacksAdbPorts)) {
            & $adb connect "127.0.0.1:$port" 2>&1 | Out-Null
        }
        foreach ($line in (& $adb devices 2>&1)) {
            if ($line -match '^(\S+)\s+device$') { $known += $Matches[1] }
        }
    }
    if ($known.Count -eq 0) { throw 'No ADB device. Start BlueStacks and enable its ADB access, or pass -Serial.' }
    $Serial = $known[0]
}

# ---- Display size ----
$wmOutput = (& $adb -s $Serial shell wm size 2>&1 | Out-String)
$wmMatch = [regex]::Match($wmOutput, '(\d+)x(\d+)')
if (-not $wmMatch.Success) { throw "Could not read display size from: $wmOutput" }
$screenWidth = [int]$wmMatch.Groups[1].Value
$screenHeight = [int]$wmMatch.Groups[2].Value

# ---- Touch device ----
$getevent = (& $adb -s $Serial shell getevent -pl 2>&1 | Out-String)
$devices = [regex]::Matches(
    $getevent,
    '(?ms)^add device \d+: (/dev/input/event\d+)\s*\r?\n(.*?)(?=^add device |\z)')

$chosen = $null
foreach ($device in $devices) {
    $path = $device.Groups[1].Value
    $body = $device.Groups[2].Value
    if ($body -notmatch 'ABS_MT_POSITION_X' -or $body -notmatch 'ABS_MT_POSITION_Y' -or $body -notmatch 'ABS_MT_SLOT') { continue }

    $xMatch = [regex]::Match($body, 'ABS_MT_POSITION_X\s*:\s*value\s+-?\d+,\s*min\s+(-?\d+),\s*max\s+(-?\d+)')
    $yMatch = [regex]::Match($body, 'ABS_MT_POSITION_Y\s*:\s*value\s+-?\d+,\s*min\s+(-?\d+),\s*max\s+(-?\d+)')
    if (-not $xMatch.Success -or -not $yMatch.Success) { continue }

    $nameMatch = [regex]::Match($body, 'name:\s*"([^"]*)"')
    $name = if ($nameMatch.Success) { $nameMatch.Groups[1].Value } else { '' }

    $candidate = [pscustomobject]@{
        Path = $path
        Name = $name
        MinX = [int]$xMatch.Groups[1].Value; MaxX = [int]$xMatch.Groups[2].Value
        MinY = [int]$yMatch.Groups[1].Value; MaxY = [int]$yMatch.Groups[2].Value
    }

    if (-not $chosen -or $name -match 'touch') { $chosen = $candidate }
    if ($name -match 'touch') { break }
}
if (-not $chosen) { throw 'No multitouch input device (ABS_MT_POSITION_X/Y + ABS_MT_SLOT) was found.' }

function ConvertTo-RawX {
    param([double]$Pixel)
    return [int][math]::Round($chosen.MinX + ($Pixel / $screenWidth) * ($chosen.MaxX - $chosen.MinX))
}
function ConvertTo-RawY {
    param([double]$Pixel)
    return [int][math]::Round($chosen.MinY + ($Pixel / $screenHeight) * ($chosen.MaxY - $chosen.MinY))
}

Write-Host "[touch] Device      : $Serial"
Write-Host "[touch] Touchscreen : $($chosen.Path) '$($chosen.Name)' X[$($chosen.MinX)..$($chosen.MaxX)] Y[$($chosen.MinY)..$($chosen.MaxY)]"
Write-Host "[touch] Screen      : ${screenWidth}x${screenHeight}  gesture=$Gesture steps=$Steps"

$eventPath = $chosen.Path
$parts = New-Object System.Collections.Generic.List[string]
$script:sendeventPath = $eventPath
function Add-RawEvent {
    param([int]$Type, [int]$Code, [int]$Value)
    $parts.Add("sendevent $eventPath $Type $Code $Value")
}

# ---- Start two fingers (protocol B) ----
$startX1 = $CenterX - ($Spread / 2.0)
$startX2 = $CenterX + ($Spread / 2.0)
$id0 = 1000 + (Get-Random -Minimum 1 -Maximum 5000)
$id1 = $id0 + 1
$delayText = [string]::Format([System.Globalization.CultureInfo]::InvariantCulture, '{0:0.###}', ($StepDelayMs / 1000.0))

Add-RawEvent 3 47 0
Add-RawEvent 3 57 $id0
Add-RawEvent 3 53 (ConvertTo-RawX $startX1)
Add-RawEvent 3 54 (ConvertTo-RawY $CenterY)
Add-RawEvent 1 330 1
Add-RawEvent 0 0 0

Add-RawEvent 3 47 1
Add-RawEvent 3 57 $id1
Add-RawEvent 3 53 (ConvertTo-RawX $startX2)
Add-RawEvent 3 54 (ConvertTo-RawY $CenterY)
Add-RawEvent 0 0 0

# ---- Move ----
for ($i = 1; $i -le $Steps; $i++) {
    $fraction = $i / [double]$Steps
    $x1 = $startX1
    $x2 = $startX2
    $y = $CenterY

    if ($Gesture -eq 'Pan') {
        $x1 += $PanX * $fraction
        $x2 += $PanX * $fraction
        $y += $PanY * $fraction
    } else {
        $halfZoom = ($ZoomDelta * $fraction) / 2.0
        $x1 -= $halfZoom
        $x2 += $halfZoom
    }

    Add-RawEvent 3 47 0
    Add-RawEvent 3 53 (ConvertTo-RawX $x1)
    Add-RawEvent 3 54 (ConvertTo-RawY $y)
    Add-RawEvent 3 47 1
    Add-RawEvent 3 53 (ConvertTo-RawX $x2)
    Add-RawEvent 3 54 (ConvertTo-RawY $y)
    Add-RawEvent 0 0 0
    if ($StepDelayMs -gt 0) { $parts.Add("sleep $delayText") }
}

# ---- Release both fingers ----
Add-RawEvent 3 47 1
Add-RawEvent 3 57 -1
Add-RawEvent 0 0 0
Add-RawEvent 3 47 0
Add-RawEvent 3 57 -1
Add-RawEvent 1 330 0
Add-RawEvent 0 0 0

$command = $parts -join '; '
Write-Host "[touch] Sending $($parts.Count) input events..."
& $adb -s $Serial shell $command | Out-Null
if ($LASTEXITCODE -ne 0) { throw "sendevent command failed with exit code $LASTEXITCODE" }
Write-Host '[touch] Gesture sent.'
exit 0
