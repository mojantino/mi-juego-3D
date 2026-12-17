#Requires -Version 5.1
<#
.SYNOPSIS
    Runs the Unity Test Framework tests for OpenEmpires from the terminal.

.DESCRIPTION
    Wraps Unity's -runTests command line mode. Defaults to the existing
    EditMode tests (Assets\Tests\EditMode). Results are written under logs\.

.PARAMETER Platform
    EditMode or PlayMode. Default EditMode.

.PARAMETER UnityPath
    Full path to Unity.exe. Defaults to INFERENCE via _common.ps1.

.PARAMETER Results
    XML result path (relative to repo root). Default logs\tests-<platform>.xml.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File tools\run-tests.ps1
#>
[CmdletBinding()]
param(
    [ValidateSet('EditMode', 'PlayMode')]
    [string]$Platform = 'EditMode',
    [string]$UnityPath,
    [string]$Results
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_common.ps1')

$repo = Get-OpenEmpiresRepoRoot
$project = Join-Path $repo 'Open Empires'
$unity = Find-OpenEmpiresUnity $UnityPath
if (-not $unity) { throw 'Unity was not found. Pass -UnityPath or set OPENEMPIRES_UNITY_PATH.' }

$logsDir = Join-Path $repo 'logs'
New-Item -ItemType Directory -Path $logsDir -Force | Out-Null
if (-not $Results) { $Results = Join-Path 'logs' ("tests-{0}.xml" -f $Platform) }
$resultsPath = if ([System.IO.Path]::IsPathRooted($Results)) { $Results } else { Join-Path $repo $Results }
$logPath = Join-Path $logsDir ("unity-tests-{0}.log" -f $Platform)

$unityArgs = @(
    '-batchmode',
    '-nographics',
    '-projectPath', $project,
    '-runTests',
    '-testPlatform', $Platform,
    '-testResults', $resultsPath,
    '-logFile', $logPath
)

Write-Host "[tests] Unity : $unity"
Write-Host "[tests] Platform: $Platform"
Write-Host "[tests] Log   : $logPath"
Write-Host "[tests] Results: $resultsPath"

# Unity.exe is a GUI-subsystem executable; Windows PowerShell returns immediately
# when it is invoked with '&'. Start-Process -Wait is required to get its exit code.
$quotedUnityArgs = ($unityArgs | ForEach-Object {
    if ($_ -match '\s') { '"' + ($_ -replace '"', '\"') + '"' } else { $_ }
}) -join ' '
$unityProcess = Start-Process -FilePath $unity -ArgumentList $quotedUnityArgs -PassThru -Wait -WindowStyle Hidden
$code = $unityProcess.ExitCode
Write-Host "[tests] Unity exit code: $code"

if (Test-Path -LiteralPath $resultsPath) {
    try {
        [xml]$xml = Get-Content -LiteralPath $resultsPath -Raw
        $run = $xml.'test-run'
        Write-Host ("[tests] total={0} passed={1} failed={2} skipped={3} inconclusive={4}" -f $run.total, $run.passed, $run.failed, $run.skipped, $run.inconclusive)
    } catch {
        Write-Warning "[tests] Could not parse result XML: $($_.Exception.Message)"
    }
    Write-Host "[tests] Results written: $resultsPath"
} else {
    Write-Warning '[tests] No result XML was produced.'
}

if ($code -ne 0) {
    Write-Host "[tests] ---- last 40 lines of $logPath ----"
    if (Test-Path -LiteralPath $logPath) { Get-Content -LiteralPath $logPath -Tail 40 | ForEach-Object { Write-Host $_ } }
}
exit $code
