$ErrorActionPreference = 'Stop'
$w = $PSScriptRoot
$game = 'D:\Steam\steamapps\common\Nuclear Option'
$bakManaged = 'C:\Users\MSI\Desktop\no-skills\NO035_Backup\Managed_035'
$bakCore    = 'C:\Users\MSI\Desktop\no-skills\NO035_Backup\BepInEx_035\core'

$m = if (Test-Path "$game\NuclearOption_Data\Managed\Assembly-CSharp.dll") { "$game\NuclearOption_Data\Managed" } else { $bakManaged }
$b = if (Test-Path "$game\BepInEx\core\BepInEx.dll") { "$game\BepInEx\core" } else { $bakCore }

$csc = (Get-ChildItem 'C:\Program Files\dotnet\sdk' -Recurse -Filter 'csc.dll' | Sort-Object FullName -Descending | Select-Object -First 1).FullName
if (-not $csc) { throw 'Roslyn csc.dll not found' }

$refs = @()
Get-ChildItem $m -Filter *.dll | Where-Object { $_.Name -ne '0Harmony20.dll' } | ForEach-Object { $refs += "-r:$($_.FullName)" }
Get-ChildItem $b -Filter *.dll | Where-Object { $_.Name -ne '0Harmony20.dll' } | ForEach-Object { $refs += "-r:$($_.FullName)" }

$src = Get-ChildItem "$w\src\*.cs" | ForEach-Object { $_.FullName }
$res = Get-ChildItem "$w\res" -File | ForEach-Object { "-resource:$($_.FullName),$($_.Name)" }

$outPath = Join-Path $w 'Su34Fullback.dll'
$args = @($csc, '-nologo', '-nostdlib', '-noconfig', '-target:library', '-langversion:latest',
          '-unsafe+', '-optimize+', '-deterministic',
          '-nowarn:CS0618,CS0649,CS0169,CS0414,CS1701,CS0162,CS0219,CS0067,CS0108',
          "-out:$outPath") + $refs + $src + $res

& dotnet $args
if ($LASTEXITCODE -ne 0) { Write-Host "BUILD FAILED ($LASTEXITCODE)"; exit $LASTEXITCODE }
Write-Host ("BUILD OK: {0} ({1} bytes)" -f $outPath, (Get-Item $outPath).Length)
