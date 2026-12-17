#Requires -Version 5.1
param([Parameter(Mandatory=$true)][string]$Folder)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=(Resolve-Path -LiteralPath $Folder).Path
$a=$null
$b=$null
try {
    $a=[Drawing.Bitmap]::FromFile((Join-Path $root 'first.png'))
    $b=[Drawing.Bitmap]::FromFile((Join-Path $root 'second.png'))
    foreach($frame in $a,$b){
        if($frame.Width -ne 1600 -or $frame.Height -ne 900){throw 'Expected initial camera at 1600x900'}
    }
    foreach($region in @(@(1090,200,'Falls'),@(1070,535,'River'),@(775,466,'Path'))){
        $count=0
        for($x=$region[0]-25;$x -lt $region[0]+25;$x++){
            for($y=$region[1]-25;$y -lt $region[1]+25;$y++){
                $c=$a.GetPixel($x,$y)
                $d=$b.GetPixel($x,$y)
                if(([Math]::Abs($c.R-$d.R)+[Math]::Abs($c.G-$d.G)+[Math]::Abs($c.B-$d.B)) -gt 12){$count++}
            }
        }
        "$region => $count / 2500"
    }
} finally {
    if($a){$a.Dispose()}
    if($b){$b.Dispose()}
}
