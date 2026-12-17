#Requires -Version 5.1
<#
.SYNOPSIS
    Installs the exact Unity editor, Android Build Support and the Android
    SDK/NDK/OpenJDK for this project without requiring Unity Hub.

.DESCRIPTION
    The project pins Unity 6000.5.9f1 (ProjectSettings/ProjectVersion.txt).
    This script:
      1. Finds that editor (or downloads and installs the standalone Windows installer).
      2. Installs the 'Android Build Support' player module if missing.
      3. Downloads the Android SDK, NDK r27c and OpenJDK 17.0.18+8 archives from
         Unity's release metadata and extracts them to a user-writable folder
         (%LOCALAPPDATA%\OpenEmpires\AndroidTools) - the player module itself does
         not include them.
      4. Verifies the expected files/versions.

    The editor/module installers require administrator elevation (Windows UAC).
    The tool archives are extracted to the user profile so this step needs no
    admin rights. tools\build-android.ps1 exports ANDROID_SDK_ROOT,
    ANDROID_NDK_ROOT and JAVA_HOME for Unity automatically.

.PARAMETER ToolsRoot
    SDK/NDK/OpenJDK folder. Default %LOCALAPPDATA%\OpenEmpires\AndroidTools.

.PARAMETER DownloadDir
    Archive cache. Default %LOCALAPPDATA%\OpenEmpires\downloads.

.PARAMETER Force
    Re-download/re-extract missing or corrupt tools (existing files are kept).

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File tools\setup-android-tools.ps1
#>
[CmdletBinding()]
param(
    [string]$ToolsRoot = (Join-Path $env:LOCALAPPDATA 'OpenEmpires\AndroidTools'),
    [string]$DownloadDir = (Join-Path $env:LOCALAPPDATA 'OpenEmpires\downloads'),
    [switch]$Force
)

# Windows PowerShell 5.1 turns native stderr (curl/tar/installers) into error records.
# Fail explicitly with throw / exit 1 after checking exit codes.
$ErrorActionPreference = 'Continue'
. (Join-Path $PSScriptRoot '_common.ps1')

$repo = Get-OpenEmpiresRepoRoot
$version = Get-OpenEmpiresProjectVersion
if (-not $version) { throw 'Could not read ProjectSettings/ProjectVersion.txt' }
$projectVersionText = Get-Content -LiteralPath (Join-Path $repo 'Open Empires\ProjectSettings\ProjectVersion.txt') -Raw
$changesetMatch = [regex]::Match($projectVersionText, 'm_EditorVersionWithRevision:\s*\S+\s*\(([0-9a-f]+)\)')
$changeset = if ($changesetMatch.Success) { $changesetMatch.Groups[1].Value } else { '' }
Write-Host "[setup] Project Unity version: $version ($changeset)"

New-Item -ItemType Directory -Path $DownloadDir -Force | Out-Null
New-Item -ItemType Directory -Path $ToolsRoot -Force | Out-Null

function Get-RemoteFile {
    param([string]$Url, [string]$Path)
    if ((-not $Force) -and (Test-Path -LiteralPath $Path) -and ((Get-Item -LiteralPath $Path).Length -gt 1024)) {
        Write-Host "[setup] Cached: $Path"
        return
    }
    Write-Host "[setup] Downloading $Url"
    & curl.exe -L --retry 5 --retry-delay 3 -s -S -o $Path $Url
    if ($LASTEXITCODE -ne 0) { throw "Download failed ($LASTEXITCODE): $Url" }
}

function Expand-Zip {
    param([string]$Zip, [string]$Dest)
    New-Item -ItemType Directory -Path $Dest -Force | Out-Null
    $tar = Join-Path $env:SystemRoot 'system32\tar.exe'
    & $tar -xf $Zip -C $Dest 2>$null
    if ($LASTEXITCODE -ne 0) { throw "Extraction failed ($LASTEXITCODE): $Zip -> $Dest" }
}

# ---- 1. Editor ----
$unity = Find-OpenEmpiresUnity
if (-not $unity) {
    if (-not $changeset) { throw 'Cannot determine the Unity changeset from ProjectVersion.txt.' }
    $editorUrl = "https://download.unity3d.com/download_unity/$changeset/Windows64EditorInstaller/UnitySetup64-$version.exe"
    $editorInstaller = Join-Path $DownloadDir "UnitySetup64-$version.exe"
    Get-RemoteFile -Url $editorUrl -Path $editorInstaller
    Write-Host '[setup] Installing Unity editor silently (UAC elevation may be requested)...'
    $p = Start-Process -FilePath $editorInstaller -ArgumentList '/S' -PassThru -Wait
    Write-Host "[setup] Editor installer exit code: $($p.ExitCode)"
    $unity = Find-OpenEmpiresUnity
    if (-not $unity) { throw "Unity $version was not found after installation. Check the Unity installer output." }
}
Write-Host "[setup] Unity: $unity"

# ---- 2. Android player module ----
$editorDir = Split-Path -Parent $unity
$androidPlayer = Join-Path $editorDir 'Data\PlaybackEngines\AndroidPlayer'
if (-not (Test-Path -LiteralPath (Join-Path $androidPlayer 'UnityEditor.Android.Extensions.dll'))) {
    if (-not $changeset) { throw 'Cannot determine the Unity changeset from ProjectVersion.txt.' }
    $moduleUrl = "https://download.unity3d.com/download_unity/$changeset/TargetSupportInstaller/UnitySetup-Android-Support-for-Editor-$version.exe"
    $moduleInstaller = Join-Path $DownloadDir "UnitySetup-Android-Support-for-Editor-$version.exe"
    Get-RemoteFile -Url $moduleUrl -Path $moduleInstaller
    Write-Host '[setup] Installing Android Build Support silently (UAC elevation may be requested)...'
    $p = Start-Process -FilePath $moduleInstaller -ArgumentList '/S' -PassThru -Wait
    Write-Host "[setup] Android module installer exit code: $($p.ExitCode)"
    if (-not (Test-Path -LiteralPath (Join-Path $androidPlayer 'UnityEditor.Android.Extensions.dll'))) {
        throw 'Android Build Support was not detected after installation. If several editors are installed, install the module manually via Unity Hub.'
    }
}
Write-Host "[setup] Android Build Support: $androidPlayer"

# ---- 3. Android SDK / NDK / OpenJDK (external, user-writable) ----
$sdk = Join-Path $ToolsRoot 'SDK'
$ndk = Join-Path $ToolsRoot 'NDK'
$jdk = Join-Path $ToolsRoot 'OpenJDK'

$needJdk = $Force -or -not (Test-Path -LiteralPath (Join-Path $jdk 'bin\java.exe'))
$needNdk = $Force -or -not (Test-Path -LiteralPath (Join-Path $ndk 'source.properties'))
$needSdk = $Force -or -not (Test-Path -LiteralPath (Join-Path $sdk 'platforms'))

if ($needJdk -or $needNdk -or $needSdk) {
    $apiUrl = "https://services.api.unity.com/unity/editor/release/v1/releases?limit=1&version=$version&platform=WINDOWS&architecture=X86_64"
    Write-Host "[setup] Reading Unity release metadata: $apiUrl"
    $release = Invoke-RestMethod -Uri $apiUrl -UseBasicParsing -TimeoutSec 60
    $winDownload = $release.results[0].downloads | Where-Object { $_.platform -eq 'WINDOWS' } | Select-Object -First 1
    $androidModule = $winDownload.modules | Where-Object { $_.id -eq 'android' }
    if (-not $androidModule) { throw 'Unity release metadata has no android module.' }

    $openJdk = $androidModule.subModules | Where-Object { $_.id -like 'android-open-jdk*' } | Select-Object -First 1
    $sdkTools = $androidModule.subModules | Where-Object { $_.id -eq 'android-sdk-ndk-tools' } | Select-Object -First 1

    if ($needJdk -and $openJdk) {
        Write-Host '[setup] Installing OpenJDK...'
        $zip = Join-Path $DownloadDir ([System.IO.Path]::GetFileName(([Uri]$openJdk.url).AbsolutePath))
        Get-RemoteFile -Url $openJdk.url -Path $zip
        if (Test-Path -LiteralPath $jdk) { Remove-Item -LiteralPath $jdk -Recurse -Force }
        Expand-Zip -Zip $zip -Dest $jdk
    }

    if ($sdkTools) {
        foreach ($component in $sdkTools.subModules) {
            $id = $component.id
            $url = $component.url
            if (-not $url) { continue }
            $zip = Join-Path $DownloadDir ([System.IO.Path]::GetFileName(([Uri]$url).AbsolutePath))

            if ($id -like 'android-ndk-*') {
                if (-not $needNdk) { continue }
                Write-Host "[setup] Installing Android NDK ($id)..."
                Get-RemoteFile -Url $url -Path $zip
                Expand-Zip -Zip $zip -Dest $ToolsRoot
                $extracted = Get-ChildItem -LiteralPath $ToolsRoot -Directory -Filter 'android-ndk-*' | Select-Object -First 1
                if (-not $extracted) { throw 'NDK archive did not produce an android-ndk-* directory.' }
                if (Test-Path -LiteralPath $ndk) { Remove-Item -LiteralPath $ndk -Recurse -Force }
                Rename-Item -LiteralPath $extracted.FullName -NewName 'NDK'
            }
            elseif ($id -like 'cmake-*') {
                $cmakeVersion = $id.Substring('cmake-'.Length)
                $dest = Join-Path $sdk "cmake\$cmakeVersion"
                if ((-not $Force) -and (Test-Path -LiteralPath (Join-Path $dest 'bin\cmake.exe'))) { continue }
                Write-Host "[setup] Installing CMake $cmakeVersion..."
                Get-RemoteFile -Url $url -Path $zip
                Expand-Zip -Zip $zip -Dest $dest
            }
            elseif ($id -like 'android-sdk-build-tools-*') {
                $btVersion = $id.Substring('android-sdk-build-tools-'.Length)
                if ((-not $Force) -and (Test-Path -LiteralPath (Join-Path $sdk "build-tools\$btVersion"))) { continue }
                Write-Host "[setup] Installing Android SDK build-tools $btVersion..."
                Get-RemoteFile -Url $url -Path $zip
                Expand-Zip -Zip $zip -Dest (Join-Path $sdk 'build-tools')
                $extracted = Get-ChildItem -LiteralPath (Join-Path $sdk 'build-tools') -Directory |
                    Where-Object { $_.Name -notmatch '^\d' } | Select-Object -First 1
                if ($extracted) { Rename-Item -LiteralPath $extracted.FullName -NewName $btVersion }
            }
            elseif ($id -like 'android-sdk-platform-tools-*') {
                if ((-not $Force) -and (Test-Path -LiteralPath (Join-Path $sdk 'platform-tools\adb.exe'))) { continue }
                Write-Host '[setup] Installing Android SDK platform-tools...'
                Get-RemoteFile -Url $url -Path $zip
                Expand-Zip -Zip $zip -Dest $sdk
            }
            elseif ($id -like 'android-sdk-platforms-*') {
                $platformName = $id.Substring('android-sdk-platforms-'.Length)
                if ((-not $Force) -and (Test-Path -LiteralPath (Join-Path $sdk "platforms\android-$platformName\android.jar"))) { continue }
                Write-Host "[setup] Installing Android SDK platform $platformName..."
                Get-RemoteFile -Url $url -Path $zip
                Expand-Zip -Zip $zip -Dest (Join-Path $sdk 'platforms')
            }
            elseif ($id -like 'android-sdk-command-line-tools-*') {
                $cmdVersion = $id.Substring('android-sdk-command-line-tools-'.Length)
                if ((-not $Force) -and (Test-Path -LiteralPath (Join-Path $sdk "cmdline-tools\$cmdVersion"))) { continue }
                Write-Host "[setup] Installing Android SDK command-line tools $cmdVersion..."
                Get-RemoteFile -Url $url -Path $zip
                Expand-Zip -Zip $zip -Dest (Join-Path $sdk 'cmdline-tools')
                $extracted = Get-ChildItem -LiteralPath (Join-Path $sdk 'cmdline-tools') -Directory |
                    Where-Object { $_.Name -ne $cmdVersion } | Select-Object -First 1
                if ($extracted) { Rename-Item -LiteralPath $extracted.FullName -NewName $cmdVersion }
            }
        }
    }
} else {
    Write-Host "[setup] Android tools already present under $ToolsRoot"
}

# Copy accepted Android SDK licenses from an existing Android Studio SDK, when available.
$systemLicenses = Join-Path $env:LOCALAPPDATA 'Android\Sdk\licenses'
if ((Test-Path -LiteralPath $systemLicenses) -and (Test-Path -LiteralPath $sdk)) {
    $licenseDest = Join-Path $sdk 'licenses'
    New-Item -ItemType Directory -Path $licenseDest -Force | Out-Null
    Copy-Item -Path (Join-Path $systemLicenses '*') -Destination $licenseDest -Force
}

# ---- 4. Verify ----
$checks = @(
    @{ Name = 'Java 17'; Path = (Join-Path $jdk 'bin\java.exe') },
    @{ Name = 'keytool'; Path = (Join-Path $jdk 'bin\keytool.exe') },
    @{ Name = 'NDK source.properties'; Path = (Join-Path $ndk 'source.properties') },
    @{ Name = 'NDK clang'; Path = (Join-Path $ndk 'toolchains\llvm\prebuilt\windows-x86_64\bin\clang.exe') },
    @{ Name = 'platform-tools adb'; Path = (Join-Path $sdk 'platform-tools\adb.exe') },
    @{ Name = 'build-tools aapt2'; Path = (Join-Path $sdk 'build-tools\36.0.0\aapt2.exe') },
    @{ Name = 'platform android-36'; Path = (Join-Path $sdk 'platforms\android-36\android.jar') },
    @{ Name = 'platform android-37.0'; Path = (Join-Path $sdk 'platforms\android-37.0\android.jar') },
    @{ Name = 'CMake 3.22.1'; Path = (Join-Path $sdk 'cmake\3.22.1\bin\cmake.exe') }
)

$failed = $false
foreach ($check in $checks) {
    $ok = Test-Path -LiteralPath $check.Path
    Write-Host ("[setup] {0,-28} {1} {2}" -f $check.Name, $(if ($ok) { 'OK   ' } else { 'MISS ' }), $check.Path)
    if (-not $ok) { $failed = $true }
}

if ($failed) {
    Write-Warning '[setup] Some Android tools are missing. Re-run with -Force or inspect the download/extraction errors.'
    exit 1
}

Write-Host ''
Write-Host '[setup] Android toolchain ready.'
Write-Host "[setup] SDK: $sdk"
Write-Host "[setup] NDK: $ndk"
Write-Host "[setup] JDK: $jdk"
Write-Host '[setup] tools\build-android.ps1 exports ANDROID_SDK_ROOT / ANDROID_NDK_ROOT / JAVA_HOME automatically.'
exit 0
