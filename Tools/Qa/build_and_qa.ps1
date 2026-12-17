# Build the Windows player and run the in-game QA capture tour.
#   pwsh -NoProfile -File Tools/Qa/build_and_qa.ps1 -Tag b2
param(
    [string]$Tag = 'run',
    [string]$ProjectRoot = 'C:\03-WorkSpace\20161215_THE_LAST_WINTER',
    [string]$Unity = 'C:\Users\27808\AppData\Local\Unity\Hub\Editor\6000.0.63f1\Editor\Unity.exe'
)

$ErrorActionPreference = 'Continue'
$log = Join-Path $ProjectRoot ("Logs\build-{0}.log" -f $Tag)
$qaOut = Join-Path $ProjectRoot ("Logs\qa-{0}" -f $Tag)
$playerLog = Join-Path $env:USERPROFILE 'AppData\LocalLow\ConcreteWinterStudio\ConcreteWinter\Player.log'

Set-Location $ProjectRoot
Get-Process Unity -ErrorAction SilentlyContinue | ForEach-Object { Stop-Process -Id $_.Id -Force -ErrorAction SilentlyContinue }
Start-Sleep -Seconds 4
if (Test-Path $log) { Remove-Item $log -Force }

$build = Start-Process -FilePath $Unity -PassThru -ArgumentList @(
    '-batchmode', '-nographics', '-quit',
    '-projectPath', $ProjectRoot,
    '-executeMethod', 'ConcreteWinter.Iso.Editor.IsoProjectBuilder.BuildWindowsPlayer',
    '-logFile', $log
)

$marker = $null
for ($i = 0; $i -lt 120; $i++) {
    Start-Sleep -Seconds 5
    if (Test-Path $log) {
        $marker = Select-String -Path $log -Pattern 'Build Finished, Result|Build Failed|error CS' | Select-Object -Last 1
        if ($marker) { break }
    }
}
if ($marker) { 'BUILD: ' + $marker.Line.Trim() } else { 'BUILD: no marker (timeout)' }

Get-Process Unity -ErrorAction SilentlyContinue | ForEach-Object { Stop-Process -Id $_.Id -Force -ErrorAction SilentlyContinue }
Start-Sleep -Seconds 3

New-Item -ItemType Directory -Force -Path $qaOut | Out-Null
$player = Start-Process -FilePath (Join-Path $ProjectRoot 'Build\ConcreteWinter\ConcreteWinter.exe') -PassThru -ArgumentList "-isoqa=$qaOut"
$player.WaitForExit(600000) | Out-Null
'QA exit=' + $player.ExitCode + ' shots=' + (Get-ChildItem $qaOut -Filter *.png).Count

if (Test-Path $playerLog) {
    Select-String -Path $playerLog -Pattern '\[IsoQA\] facade|\[IsoQA\] map=|stage2RoundTrip' | ForEach-Object { $_.Line.Trim() }
}
