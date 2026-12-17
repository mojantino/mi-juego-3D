#Requires -Version 5.1
<#
.SYNOPSIS
    Installs the APK on BlueStacks/Android via ADB, launches it, optionally taps
    scripted coordinates, takes screenshots and collects logs.

.DESCRIPTION
    Proof script for Mission 01. It does not assume a fixed screen size: taps are
    given in device pixels (use a screenshot to find them) or with -Taps.

    Examples:
      # launch and capture the menu
      powershell -ExecutionPolicy Bypass -File tools\test-bluestacks.ps1 -StartBlueStacks

      # install + launch + tap Single Player then 1v1 + expect logs.
      # Separate taps with ';' (or '|'); a plain PowerShell array also works when the
      # script is called directly instead of via powershell.exe -File.
      powershell -ExecutionPolicy Bypass -File tools\test-bluestacks.ps1 -Taps "531,594;531,519" -ExpectGameStart

    The script never claims success when no device is available: it exits non-zero.

.PARAMETER Apk
    APK path, default builds\OpenEmpires-M01.apk.

.PARAMETER StartBlueStacks
    Start BlueStacks (HD-Player.exe) when no device is connected.

.PARAMETER BlueStacksInstance
    Optional instance name passed to HD-Player.exe (--instance <name>).

.PARAMETER Taps
    Screen-space taps performed after launch, in order. Use "x,y;x,y" for several taps
    (also accepts a PowerShell array when the script is called directly).

.PARAMETER ExpectGameStart
    Require the Unity logcat marker "[SyncCheck] Tick0 Checksum=" (a local match
    actually started). The script polls logcat up to -GameStartTimeoutSeconds because the
    first gameplay frame on BlueStacks can take 10-20 s while the map is generated; the
    menu can stay on screen during that load.

.PARAMETER GameStartTimeoutSeconds
    Maximum time to wait for the local-match marker after the taps (default 60).

.PARAMETER TapDurationMs
    Hold time for each tap (default 80 ms). A real touch held for a few frames is far more
    reliable for uGUI than 'input tap' (which can down+up inside one frame). Set 0 to use
    'input tap' instead.

.PARAMETER Reinstall
    Uninstall the package before installing (needed when signatures differ).

.PARAMETER LaunchWaitSeconds
    Seconds to wait after launch before the first screenshot/taps.

.PARAMETER TapWaitSeconds
    Seconds between taps and after the last tap.

.PARAMETER BootTimeoutSeconds
    Maximum time to wait for the BlueStacks/Android device to boot.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File tools\test-bluestacks.ps1 -Reinstall
#>
[CmdletBinding()]
param(
    [string]$Apk = 'builds\OpenEmpires-M01.apk',
    [string]$PackageName = 'com.openempires.game',
    [string]$Serial,
    [string]$AdbPath,
    [switch]$StartBlueStacks,
    [string]$BlueStacksPlayer = 'C:\Program Files\BlueStacks_polar\HD-Player.exe',
    [string]$BlueStacksInstance,
    [string[]]$Taps = @(),
    [switch]$ExpectGameStart,
    [switch]$Reinstall,
    [int]$LaunchWaitSeconds = 20,
    [int]$TapWaitSeconds = 6,
    [int]$GameStartTimeoutSeconds = 60,
    [int]$TapDurationMs = 80,
    [int]$BootTimeoutSeconds = 240,
    [string]$OutDir = 'logs\captures'
)

# Windows PowerShell 5.1 turns native stderr (adb/keytool/tar progress) into error
# records. Keep going here and fail explicitly on the checks below.
$ErrorActionPreference = 'Continue'
. (Join-Path $PSScriptRoot '_common.ps1')

$repo = Get-OpenEmpiresRepoRoot
$apkPath = Get-OpenEmpiresApkPath $Apk
if (-not (Test-Path -LiteralPath $apkPath)) { throw "APK not found: $apkPath. Run tools\build-android.ps1 first." }

$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$captureDir = Join-Path $repo (Join-Path $OutDir ("$stamp-bluestacks"))
New-Item -ItemType Directory -Path $captureDir -Force | Out-Null
Write-Host "[test] APK       : $apkPath"
Write-Host "[test] Capture   : $captureDir"

function Get-AdbDevices {
    param([string]$Adb)
    $lines = & $Adb devices 2>&1
    $devices = @()
    foreach ($line in $lines) {
        if ($line -match '^(\S+)\s+device$') { $devices += $Matches[1] }
    }
    return $devices
}

function Save-Screenshot {
    param([string]$Name)
    $remote = "/sdcard/openempires_$Name.png"
    & $script:adb -s $script:serial shell screencap -p $remote 2>&1 | Out-Null
    $local = Join-Path $captureDir "$Name.png"
    & $script:adb -s $script:serial pull $remote $local 2>&1 | Out-Null
    & $script:adb -s $script:serial shell rm $remote 2>&1 | Out-Null
    if (Test-Path -LiteralPath $local) { Write-Host "[test] Screenshot: $local" }
}

$adb = Find-OpenEmpiresAdb $AdbPath
if (-not $adb) { throw 'adb.exe was not found. Install Android platform-tools or pass -AdbPath.' }
Write-Host "[test] adb       : $adb"
& $adb start-server 2>&1 | Out-Null

$devices = @(Get-AdbDevices $adb)
if ($Serial) {
    $devices = @($devices | Where-Object { $_ -eq $Serial })
}

if ($devices.Count -eq 0 -and $StartBlueStacks) {
    if (-not (Test-Path -LiteralPath $BlueStacksPlayer)) { throw "BlueStacks player not found: $BlueStacksPlayer" }
    Write-Host "[test] Starting BlueStacks..."
    if (Test-Path -LiteralPath (Join-Path $env:LOCALAPPDATA 'BlueStacks_polar\instances')) {
        # BlueStacks Desktop 16: HD-Player.exe --instance only opens the shell (no Android
        # guest, no ADB). The Start Menu shortcut launches it with these guest arguments.
        $playerArgs = @('--guest', '--present=embed', '--chrome=windows')
    } else {
        # Classic BlueStacks 5 multi-instance launcher.
        $playerArgs = @()
        if ($BlueStacksInstance) { $playerArgs += @('--instance', $BlueStacksInstance) }
    }
    Start-Process -FilePath $BlueStacksPlayer -ArgumentList $playerArgs -WorkingDirectory (Split-Path -Parent $BlueStacksPlayer) | Out-Null
}

$deadline = (Get-Date).AddSeconds($BootTimeoutSeconds)
$connected = $false
while ((Get-Date) -lt $deadline) {
    $devices = @(Get-AdbDevices $adb)
    if ($Serial) {
        $devices = @($devices | Where-Object { $_ -eq $Serial })
    }
    if ($devices.Count -gt 0) {
        $connected = $true
        break
    }

    # BlueStacks exposes ADB on localhost ports. Classic BlueStacks 5 uses 5555 + n*10;
    # BlueStacks Desktop 16 stores a per-instance port (e.g. 6610) in
    # %LOCALAPPDATA%\BlueStacks_polar\instances\*.conf, read by the helper below.
    foreach ($port in (Get-OpenEmpiresBlueStacksAdbPorts)) {
        if ($Serial -and $Serial -ne "127.0.0.1:$port") { continue }
        & $adb connect "127.0.0.1:$port" 2>&1 | Out-Null
    }
    Start-Sleep -Seconds 5
}

if (-not $connected) {
    $deviceList = (& $adb devices 2>&1) -join "`n"
    $deviceList | Out-File -LiteralPath (Join-Path $captureDir 'adb-devices.txt') -Encoding UTF8
    throw "No ADB device became available within $BootTimeoutSeconds s. adb devices:`n$deviceList`nStart BlueStacks manually, enable ADB debugging, then pass -Serial (e.g. 127.0.0.1:5555) or -StartBlueStacks."
}

if (-not $Serial) { $Serial = $devices[0] }
$script:adb = $adb
$script:serial = $Serial
Write-Host "[test] Device    : $Serial"

# Wait for Android boot completion.
$booted = $false
while ((Get-Date) -lt $deadline) {
    $boot = (& $adb -s $Serial shell getprop sys.boot_completed 2>&1 | Out-String).Trim()
    if ($boot -eq '1') { $booted = $true; break }
    Start-Sleep -Seconds 5
}
if (-not $booted) { throw "Device $Serial did not finish booting within $BootTimeoutSeconds s." }

# Install.
if ($Reinstall) {
    & $adb -s $Serial uninstall $PackageName 2>&1 | Out-Host
}
Write-Host "[test] Installing APK..."
$installOutput = & $adb -s $Serial install -r $apkPath 2>&1
$installOutput | Out-Host
$installOutput | Out-File -LiteralPath (Join-Path $captureDir 'install.txt') -Encoding UTF8
if (($installOutput -join "`n") -notmatch 'Success') {
    throw "adb install failed. Check install.txt in $captureDir."
}

Write-Host "[test] Clearing logcat and launching $PackageName..."
& $adb -s $Serial logcat -c 2>&1 | Out-Null
& $adb -s $Serial shell am force-stop $PackageName 2>&1 | Out-Null
& $adb -s $Serial shell monkey -p $PackageName -c android.intent.category.LAUNCHER 1 2>&1 | Out-Null

Start-Sleep -Seconds $LaunchWaitSeconds
Save-Screenshot 'menu'

# Accept several CLI forms so both interactive and -File invocations work:
#   -Taps "531,594;531,519"   -Taps @("531,594","531,519")   -Taps "531,594,531,519"
# The last form (four numbers in one string) happens when Windows PowerShell joins an
# array argument for a native powershell.exe -File call.
$tapList = @()
foreach ($entry in $Taps) {
    foreach ($piece in ($entry -split '\s*[;|]\s*')) {
        if (-not $piece) { continue }
        $numbers = $piece -split '\s*,\s*'
        if ($numbers.Count -ge 2 -and ($numbers.Count % 2) -eq 0) {
            for ($k = 0; $k -lt $numbers.Count; $k += 2) {
                $tapList += ("{0},{1}" -f $numbers[$k], $numbers[$k + 1])
            }
        } else {
            $tapList += $piece
        }
    }
}

foreach ($tap in $tapList) {
    if ($tap -notmatch '^\s*(\d+)\s*,\s*(\d+)\s*$') { throw "Invalid tap '$tap'. Expected x,y." }
    $x = $Matches[1]
    $y = $Matches[2]
    if ($TapDurationMs -gt 0) {
        Write-Host "[test] Tap $x,$y (${TapDurationMs}ms)"
        & $adb -s $Serial shell input swipe $x $y $x $y $TapDurationMs 2>&1 | Out-Null
    } else {
        Write-Host "[test] Tap $x,$y"
        & $adb -s $Serial shell input tap $x $y 2>&1 | Out-Null
    }
    Start-Sleep -Seconds $TapWaitSeconds
}
if ($tapList.Count -gt 0) { Save-Screenshot 'after-taps' }

# The first gameplay frame can take 10-20 s on BlueStacks while the map is generated.
# Poll logcat for the local-match marker instead of relying on a single timed snapshot.
if ($ExpectGameStart) {
    $startDeadline = (Get-Date).AddSeconds($GameStartTimeoutSeconds)
    $markerSeen = $false
    while ((Get-Date) -lt $startDeadline) {
        $partial = (& $adb -s $Serial logcat -d -v threadtime 2>&1 | Out-String)
        if ($partial -match '\[SyncCheck\] Tick0 Checksum=') { $markerSeen = $true; break }
        Start-Sleep -Seconds 2
    }
    if ($markerSeen) {
        Write-Host '[test] Local match marker found; waiting for the first gameplay frame...'
        Start-Sleep -Seconds 4
        Save-Screenshot 'match'
    } else {
        Write-Warning "[test] Local match marker not seen within $GameStartTimeoutSeconds s."
    }
}

# Process alive?
$pidText = (& $adb -s $Serial shell pidof $PackageName 2>&1 | Out-String).Trim()
$pidText | Out-File -LiteralPath (Join-Path $captureDir 'pid.txt') -Encoding UTF8
Write-Host "[test] PID       : $pidText"

# Logcat snapshot.
$logcatPath = Join-Path $captureDir 'logcat.txt'
& $adb -s $Serial logcat -d -v threadtime 2>&1 | Out-File -LiteralPath $logcatPath -Encoding UTF8
if (Test-Path -LiteralPath $logcatPath) {
    Select-String -LiteralPath $logcatPath -Pattern '\[SyncCheck\]|\[AndroidBuild\]|FATAL EXCEPTION|AndroidRuntime|Exception|OpenEmpires' |
        ForEach-Object { $_.Line } |
        Out-File -LiteralPath (Join-Path $captureDir 'logcat-interesting.txt') -Encoding UTF8
}

$gameStarted = $false
if (Test-Path -LiteralPath $logcatPath) {
    $gameStarted = [bool](Select-String -LiteralPath $logcatPath -Pattern '\[SyncCheck\] Tick0 Checksum=' -Quiet)
}

# Full diagnostics (copies into a second timestamped folder).
$collectScript = Join-Path $PSScriptRoot 'collect-logs.ps1'
if (Test-Path -LiteralPath $collectScript) {
    & $collectScript -PackageName $PackageName -Serial $Serial -AdbPath $adb -OutDir $OutDir
}

Write-Host "[test] Running   : $(if ($pidText) { 'yes' } else { 'NO' })"
Write-Host "[test] Local match started (SyncCheck marker): $gameStarted"

if (-not $pidText) {
    Write-Error "[test] $PackageName is not running after launch. See captured logcat and screenshots."
    exit 1
}
if ($ExpectGameStart -and -not $gameStarted) {
    Write-Error "[test] Expected a local match start ([SyncCheck] Tick0 Checksum=) but the marker was not found."
    exit 1
}

Write-Host "[test] PASS: package running$(if ($ExpectGameStart) { ', local match marker found' })."
exit 0
