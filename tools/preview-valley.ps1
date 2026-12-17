param([switch]$M03,[switch]$M04,[switch]$Lab)
$env:VALE_LAB=if($Lab){'1'}else{'0'}
$env:VALE_M03=if($M03 -or $M04 -or $Lab){'1'}else{'0'}
$root = Split-Path $PSScriptRoot
$unity = 'C:\Program Files\Unity 6000.5.9f1\Editor\Unity.exe'
$argsLine = '-batchmode -quit -buildTarget Android -projectPath "{0}\Open Empires" -executeMethod ValleyPreview.Render -logFile "{0}\logs\valley.log"' -f $root
$p = Start-Process $unity -ArgumentList $argsLine -WindowStyle Hidden -Wait -PassThru
Get-Content "$root\logs\valley.log" | Select-String 'error CS|Shader error|Exception|Valley stats'
exit $p.ExitCode

