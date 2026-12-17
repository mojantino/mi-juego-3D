# Shared helpers for OpenEmpires Android automation (Mission 01).
# Dot-source from the other scripts in this folder:
#   . (Join-Path $PSScriptRoot '_common.ps1')

$script:OpenEmpiresToolsDir = $PSScriptRoot

function Get-OpenEmpiresRepoRoot {
    return (Split-Path -Parent $script:OpenEmpiresToolsDir)
}

function Get-OpenEmpiresProjectVersion {
    $repo = Get-OpenEmpiresRepoRoot
    $versionFile = Join-Path $repo 'Open Empires\ProjectSettings\ProjectVersion.txt'
    if (-not (Test-Path $versionFile)) { return $null }
    $line = Select-String -Path $versionFile -Pattern '^m_EditorVersion:\s*(.+)$' | Select-Object -First 1
    if ($line) { return $line.Matches[0].Groups[1].Value.Trim() }
    return $null
}

function Find-OpenEmpiresUnity {
    param([string]$UnityPath)

    if ($UnityPath -and (Test-Path -LiteralPath $UnityPath)) {
        return (Resolve-Path -LiteralPath $UnityPath).Path
    }
    if ($env:OPENEMPIRES_UNITY_PATH -and (Test-Path -LiteralPath $env:OPENEMPIRES_UNITY_PATH)) {
        return (Resolve-Path -LiteralPath $env:OPENEMPIRES_UNITY_PATH).Path
    }

    $version = Get-OpenEmpiresProjectVersion
    if (-not $version) { return $null }

    $candidates = New-Object System.Collections.Generic.List[string]
    $candidates.Add("C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe")
    $candidates.Add("C:\Program Files\Unity $version\Editor\Unity.exe")

    # Unity Hub secondary install location (e.g. E:\Unity\Hub\Editor\...).
    $secondaryFile = Join-Path $env:APPDATA 'UnityHub\secondaryInstallPath.json'
    if (Test-Path -LiteralPath $secondaryFile) {
        try {
            $secondary = (Get-Content -LiteralPath $secondaryFile -Raw | ConvertFrom-Json)
            if ($secondary -is [string] -and $secondary.Trim().Length -gt 0) {
                $candidates.Add((Join-Path $secondary "Editor\$version\Editor\Unity.exe"))
                $candidates.Add((Join-Path $secondary "$version\Editor\Unity.exe"))
            }
        } catch { }
    }

    foreach ($candidate in $candidates) {
        if ($candidate -and (Test-Path -LiteralPath $candidate)) {
            return (Resolve-Path -LiteralPath $candidate).Path
        }
    }
    return $null
}

function Find-OpenEmpiresAdb {
    param([string]$AdbPath)

    if ($AdbPath -and (Test-Path -LiteralPath $AdbPath)) {
        return (Resolve-Path -LiteralPath $AdbPath).Path
    }
    if ($env:OPENEMPIRES_ADB -and (Test-Path -LiteralPath $env:OPENEMPIRES_ADB)) {
        return (Resolve-Path -LiteralPath $env:OPENEMPIRES_ADB).Path
    }

    $candidates = @(
        (Join-Path $env:LOCALAPPDATA 'Android\Sdk\platform-tools\adb.exe'),
        'C:\Program Files\BlueStacks_polar\HD-Adb.exe',
        'C:\Program Files\BlueStacks_nxt\HD-Adb.exe',
        'C:\Program Files (x86)\BlueStacks\HD-Adb.exe'
    )

    $command = Get-Command adb.exe -ErrorAction SilentlyContinue
    if ($command) { $candidates += $command.Source }

    foreach ($candidate in $candidates) {
        if ($candidate -and (Test-Path -LiteralPath $candidate)) {
            return (Resolve-Path -LiteralPath $candidate).Path
        }
    }
    return $null
}

function Find-OpenEmpiresKeytool {
    param([string]$UnityPath)

    if ($env:OPENEMPIRES_KEYTOOL -and (Test-Path -LiteralPath $env:OPENEMPIRES_KEYTOOL)) {
        return (Resolve-Path -LiteralPath $env:OPENEMPIRES_KEYTOOL).Path
    }

    $candidates = New-Object System.Collections.Generic.List[string]
    if ($UnityPath) {
        $editorDir = Split-Path -Parent $UnityPath
        $candidates.Add((Join-Path $editorDir 'Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe'))
    }
    if ($env:JAVA_HOME) {
        $candidates.Add((Join-Path $env:JAVA_HOME 'bin\keytool.exe'))
    }
    $candidates.Add('C:\Program Files\Android\Android Studio\jbr\bin\keytool.exe')
    $candidates.Add('C:\Program Files\Eclipse Adoptium\jdk-17\bin\keytool.exe')

    $command = Get-Command keytool.exe -ErrorAction SilentlyContinue
    if ($command) { $candidates.Add($command.Source) }

    foreach ($candidate in $candidates) {
        if ($candidate -and (Test-Path -LiteralPath $candidate)) {
            return (Resolve-Path -LiteralPath $candidate).Path
        }
    }
    return $null
}

function Get-OpenEmpiresBlueStacksAdbPorts {
    # Standard BlueStacks 5 ports plus the per-instance ports written by
    # BlueStacks Desktop 16 to %LOCALAPPDATA%\BlueStacks_polar\instances\*.conf.
    $ports = New-Object System.Collections.Generic.List[int]
    foreach ($port in @(5555, 5556, 5565, 5575, 5585, 5595, 5605)) { $ports.Add($port) }

    $instancesDir = Join-Path $env:LOCALAPPDATA 'BlueStacks_polar\instances'
    if (Test-Path -LiteralPath $instancesDir) {
        foreach ($conf in (Get-ChildItem -LiteralPath $instancesDir -Filter '*.conf' -File -ErrorAction SilentlyContinue)) {
            $match = Select-String -LiteralPath $conf.FullName -Pattern '\.adb_port="(\d+)"' | Select-Object -First 1
            if ($match -and $match.Matches[0].Groups[1].Value) {
                $value = [int]$match.Matches[0].Groups[1].Value
                if (-not $ports.Contains($value)) { $ports.Add($value) }
            }
        }
    }
    return $ports
}

function Get-OpenEmpiresApkPath {
    param([string]$Output)
    $repo = Get-OpenEmpiresRepoRoot
    if (-not $Output) { $Output = 'builds\OpenEmpires-M01.apk' }
    if ([System.IO.Path]::IsPathRooted($Output)) { return $Output }
    return [System.IO.Path]::GetFullPath((Join-Path $repo $Output))
}
