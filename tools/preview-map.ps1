param(
    [int]$Seed = 42,
    [ValidateRange(0,2)][int]$Profile = 2,
    [ValidateRange(2,8)][int]$Players = 2,
    [string]$Out = 'map',
    [switch]$NoPost,
    [switch]$DebugMasks
)
$root = Split-Path $PSScriptRoot
$unity = 'C:\Program Files\Unity 6000.5.9f1\Editor\Unity.exe'
$env:VALE_MAP_SEED = "$Seed"
$env:VALE_MAP_PROFILE = "$Profile"
$env:VALE_MAP_PLAYERS = "$Players"
$env:VALE_MAP_OUT = $Out
$env:VALE_MAP_NOPOST = if ($NoPost) { '1' } else { '0' }
$env:VALE_MAP_DEBUG = if ($DebugMasks) { '1' } else { '0' }
$argsLine = '-batchmode -quit -buildTarget Android -projectPath "{0}\Open Empires" -executeMethod ValleyMapPreview.Render -logFile "{0}\logs\map-preview.log"' -f $root
$p = Start-Process $unity -ArgumentList $argsLine -WindowStyle Hidden -Wait -PassThru
Get-Content "$root\logs\map-preview.log" | Select-String 'error CS|Shader error|Exception|ValleyMapPreview|ValleyMap\]|failed' | Select-Object -Last 40
exit $p.ExitCode
