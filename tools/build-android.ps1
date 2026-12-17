#Requires -Version 5.1
<#
.SYNOPSIS
    Builds the OpenEmpires Android APK from the command line.

.DESCRIPTION
    Calls Unity 6000.5.9f1 in batch mode with
    OpenEmpires.EditorTools.AndroidBuild.BuildFromCommandLine, which configures
    ARM64 + IL2CPP + landscape + OpenGLES3 (URP), signs the APK and writes
    logs/build-result.json.

.PARAMETER UnityPath
    Full path to Unity.exe. Defaults to OPENEMPIRES_UNITY_PATH then the editor
    matching ProjectSettings/ProjectVersion.txt installed under Unity Hub.

.PARAMETER Output
    APK path (relative to the repo root or absolute). Default builds\OpenEmpires-M01.apk.

.PARAMETER ReleaseBuild
    Build a non-development player (default is a development player with logs).

.PARAMETER AllowDebugging
    Add BuildOptions.AllowDebugging to the development player.

.PARAMETER CreateKeystoreIfMissing
    Create the development keystore at tools\keystore\openempires-dev.keystore
    when missing. The keystore/alias/passwords are dev-only defaults and can be
    overridden with OPENEMPIRES_KEYSTORE, OPENEMPIRES_KEYALIAS,
    OPENEMPIRES_KEYSTORE_PASS and OPENEMPIRES_KEYALIAS_PASS.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File tools\build-android.ps1
#>
[CmdletBinding()]
param(
    [string]$UnityPath,
    [string]$Output = 'builds\OpenEmpires-M01.apk',
    [switch]$ReleaseBuild,
    [switch]$AllowDebugging,
    [switch]$CreateKeystoreIfMissing,
    [string]$LogPath
)

# Windows PowerShell 5.1 turns native stderr (keytool, installers) into error records.
# Keep going and check $LASTEXITCODE / produced files explicitly.
$ErrorActionPreference = 'Continue'
. (Join-Path $PSScriptRoot '_common.ps1')

$repo = Get-OpenEmpiresRepoRoot
$project = Join-Path $repo 'Open Empires'
$apkPath = Get-OpenEmpiresApkPath $Output
$unity = Find-OpenEmpiresUnity $UnityPath

if (-not $unity) {
    $version = Get-OpenEmpiresProjectVersion
    throw "Unity $version was not found. Install it (tools\install-unity.ps1 or Unity Hub), or pass -UnityPath / set OPENEMPIRES_UNITY_PATH."
}

$editorDir = Split-Path -Parent $unity
$androidPlayer = Join-Path $editorDir 'Data\PlaybackEngines\AndroidPlayer'
if (-not (Test-Path -LiteralPath $androidPlayer)) {
    throw "Android Build Support is not installed for this editor: $androidPlayer is missing. See docs\BUILD_ANDROID.md."
}

Write-Host "[build] Unity        : $unity"
Write-Host "[build] Project      : $project"
Write-Host "[build] APK          : $apkPath"
Write-Host "[build] Development  : $(if ($ReleaseBuild) { 'no' } else { 'yes' })"

# ---- Android SDK / NDK / OpenJDK ----
# Unity's Android player module does not bundle these. The editor also looks at
# AndroidSdkRoot / AndroidNdkRootR27C / Jdk17.0.18+8Path EditorPrefs and at the
# ANDROID_SDK_ROOT / ANDROID_NDK_ROOT / JAVA_HOME environment variables, so we
# export them for the Unity process. Default location is user-writable (works
# without admin rights on Program Files): %LOCALAPPDATA%\OpenEmpires\AndroidTools.
$toolsRoot = $env:OPENEMPIRES_ANDROID_TOOLS
if (-not $toolsRoot) { $toolsRoot = Join-Path $env:LOCALAPPDATA 'OpenEmpires\AndroidTools' }
$sdkDir = if ($env:OPENEMPIRES_ANDROID_SDK) { $env:OPENEMPIRES_ANDROID_SDK } else { Join-Path $toolsRoot 'SDK' }
$ndkDir = if ($env:OPENEMPIRES_ANDROID_NDK) { $env:OPENEMPIRES_ANDROID_NDK } else { Join-Path $toolsRoot 'NDK' }
$jdkDir = if ($env:OPENEMPIRES_ANDROID_JDK) { $env:OPENEMPIRES_ANDROID_JDK } else { Join-Path $toolsRoot 'OpenJDK' }

if ((Test-Path -LiteralPath (Join-Path $sdkDir 'platforms')) -and
    (Test-Path -LiteralPath (Join-Path $ndkDir 'source.properties')) -and
    (Test-Path -LiteralPath (Join-Path $jdkDir 'bin\java.exe'))) {
    $env:ANDROID_SDK_ROOT = $sdkDir
    $env:ANDROID_HOME = $sdkDir
    $env:ANDROID_NDK_ROOT = $ndkDir
    $env:ANDROID_NDK_HOME = $ndkDir
    $env:JAVA_HOME = $jdkDir
    $env:OPENEMPIRES_ANDROID_TOOLS = $toolsRoot
    $env:OPENEMPIRES_ANDROID_SDK = $sdkDir
    $env:OPENEMPIRES_ANDROID_NDK = $ndkDir
    $env:OPENEMPIRES_ANDROID_JDK = $jdkDir
    $platforms = (Get-ChildItem -LiteralPath (Join-Path $sdkDir 'platforms') -Directory | ForEach-Object { $_.Name }) -join ', '
    $buildTools = (Get-ChildItem -LiteralPath (Join-Path $sdkDir 'build-tools') -Directory -ErrorAction SilentlyContinue | ForEach-Object { $_.Name }) -join ', '
    $ndkVersion = (Get-Content -LiteralPath (Join-Path $ndkDir 'source.properties') -ErrorAction SilentlyContinue | Select-Object -First 1)
    Write-Host "[build] Android SDK  : $sdkDir (platforms: $platforms; build-tools: $buildTools)"
    Write-Host "[build] Android NDK  : $ndkDir ($ndkVersion)"
    Write-Host "[build] OpenJDK      : $jdkDir"
} else {
    Write-Warning "[build] No external Android SDK/NDK/OpenJDK found under $toolsRoot. Unity will use its configured/embedded tools. Install them with tools\setup-android-tools.ps1 if the build fails."
}

# ---- Development keystore (created once, committed for reproducible dev builds) ----
$keystore = $env:OPENEMPIRES_KEYSTORE
if (-not $keystore) { $keystore = Join-Path $repo 'tools\keystore\openempires-dev.keystore' }
elseif (-not [System.IO.Path]::IsPathRooted($keystore)) { $keystore = Join-Path $repo $keystore }

if (-not $env:OPENEMPIRES_KEYALIAS) { $env:OPENEMPIRES_KEYALIAS = 'openempires' }
if (-not $env:OPENEMPIRES_KEYSTORE_PASS) { $env:OPENEMPIRES_KEYSTORE_PASS = 'openempires' }
if (-not $env:OPENEMPIRES_KEYALIAS_PASS) { $env:OPENEMPIRES_KEYALIAS_PASS = $env:OPENEMPIRES_KEYSTORE_PASS }

if (-not (Test-Path -LiteralPath $keystore)) {
    if ($CreateKeystoreIfMissing) {
        $keytool = Find-OpenEmpiresKeytool $unity
        if (-not $keytool) { throw "Cannot create dev keystore: keytool was not found. Install a JDK or set OPENEMPIRES_KEYTOOL." }
        $keystoreDir = Split-Path -Parent $keystore
        if (-not (Test-Path -LiteralPath $keystoreDir)) { New-Item -ItemType Directory -Path $keystoreDir | Out-Null }
        Write-Host "[build] Creating dev keystore: $keystore"
        & $keytool -genkeypair -v -noprompt `
            -keystore $keystore -storetype PKCS12 `
            -alias $env:OPENEMPIRES_KEYALIAS -keyalg RSA -keysize 2048 -validity 10000 `
            -storepass $env:OPENEMPIRES_KEYSTORE_PASS -keypass $env:OPENEMPIRES_KEYALIAS_PASS `
            -dname 'CN=OpenEmpires Development, OU=Development, O=OpenEmpires, L=Dev, ST=Dev, C=ES'
        if ($LASTEXITCODE -ne 0) { throw "keytool failed with exit code $LASTEXITCODE" }
    } else {
        Write-Warning "[build] Dev keystore not found at $keystore. The APK will use Unity's debug keystore. Pass -CreateKeystoreIfMissing to create one."
    }
}

$env:OPENEMPIRES_APK = $apkPath
$env:OPENEMPIRES_DEV_BUILD = if ($ReleaseBuild) { '0' } else { '1' }
$env:OPENEMPIRES_ALLOW_DEBUGGING = if ($AllowDebugging) { '1' } else { '0' }
$env:OPENEMPIRES_KEYSTORE = $keystore

$logsDir = Join-Path $repo 'logs'
if (-not (Test-Path -LiteralPath $logsDir)) { New-Item -ItemType Directory -Path $logsDir | Out-Null }
if (-not $LogPath) { $LogPath = Join-Path $logsDir 'unity-android-build.log' }

# Remove a stale APK so a failed build can never be mistaken for a fresh one.
if (Test-Path -LiteralPath $apkPath) { Remove-Item -LiteralPath $apkPath -Force }
foreach ($stale in @((Join-Path $logsDir 'build-result.json'))) {
    if (Test-Path -LiteralPath $stale) { Remove-Item -LiteralPath $stale -Force }
}

$unityArgs = @(
    '-batchmode',
    '-nographics',
    '-quit',
    '-accept-apiupdate',
    '-projectPath', $project,
    '-buildTarget', 'Android',
    '-executeMethod', 'OpenEmpires.EditorTools.AndroidBuild.BuildFromCommandLine',
    '-logFile', $LogPath
)

Write-Host "[build] Log          : $LogPath"
Write-Host "[build] Launching Unity (first import + IL2CPP compile can take 10-30 minutes)..."
$sw = [System.Diagnostics.Stopwatch]::StartNew()

# Unity.exe is a GUI-subsystem executable. Windows PowerShell does not wait for
# GUI apps started with '&', so use Start-Process -Wait and build a quoted argument
# string (the project and log paths contain spaces).
$quotedUnityArgs = ($unityArgs | ForEach-Object {
    if ($_ -match '\s') { '"' + ($_ -replace '"', '\"') + '"' } else { $_ }
}) -join ' '
$unityProcess = Start-Process -FilePath $unity -ArgumentList $quotedUnityArgs -PassThru -Wait -WindowStyle Hidden
$unityExit = $unityProcess.ExitCode
$sw.Stop()
Write-Host ("[build] Unity exited with code {0} after {1:N1} minutes" -f $unityExit, $sw.Elapsed.TotalMinutes)

function Show-LogTail {
    param([string]$Path, [int]$Lines = 80)
    if (Test-Path -LiteralPath $Path) {
        Write-Host "[build] ---- last $Lines lines of $Path ----"
        Get-Content -LiteralPath $Path -Tail $Lines | ForEach-Object { Write-Host $_ }
        Write-Host "[build] ---- end of log tail ----"
    }
}

if ($unityExit -ne 0) {
    Show-LogTail $LogPath
    Write-Error "[build] Unity build FAILED (exit $unityExit)."
    exit $unityExit
}
if (-not (Test-Path -LiteralPath $apkPath)) {
    Show-LogTail $LogPath
    Write-Error "[build] Unity exited 0 but $apkPath was not produced."
    exit 1
}

$apk = Get-Item -LiteralPath $apkPath
$hash = (Get-FileHash -LiteralPath $apkPath -Algorithm SHA256).Hash
Write-Host ("[build] APK OK: {0} ({1:N1} MB)" -f $apk.FullName, ($apk.Length / 1MB))
Write-Host "[build] SHA256: $hash"
$buildResult = Join-Path $logsDir 'build-result.json'
if (Test-Path -LiteralPath $buildResult) {
    Write-Host "[build] Build report: $buildResult"
    Get-Content -LiteralPath $buildResult
}
exit 0
