# Run the EditMode test suite in batch mode.
#   pwsh -NoProfile -File Tools/Qa/run_tests.ps1 -Tag b5
param(
    [string]$Tag = 'run',
    [string]$ProjectRoot = 'C:\03-WorkSpace\20161215_THE_LAST_WINTER',
    [string]$Unity = 'C:\Users\27808\AppData\Local\Unity\Hub\Editor\6000.0.63f1\Editor\Unity.exe',
    [string]$Filter = ''
)

$ErrorActionPreference = 'Continue'
$xml = Join-Path $ProjectRoot ("Logs\iso-tests-{0}.xml" -f $Tag)
$log = Join-Path $ProjectRoot ("Logs\iso-tests-{0}.log" -f $Tag)

Set-Location $ProjectRoot
Get-Process Unity -ErrorAction SilentlyContinue | ForEach-Object { Stop-Process -Id $_.Id -Force -ErrorAction SilentlyContinue }
Start-Sleep -Seconds 3
if (Test-Path $xml) { Remove-Item $xml -Force }

$args = @(
    '-batchmode', '-nographics',
    '-projectPath', $ProjectRoot,
    '-runTests', '-testPlatform', 'EditMode',
    '-testResults', $xml,
    '-logFile', $log
)
if ($Filter -ne '') { $args += @('-testFilter', $Filter) }

$p = Start-Process -FilePath $Unity -PassThru -ArgumentList $args
for ($i = 0; $i -lt 180; $i++) {
    Start-Sleep -Seconds 5
    if (Test-Path $xml) { break }
    $done = Select-String -Path $log -Pattern 'Test run completed|error CS' -ErrorAction SilentlyContinue | Select-Object -Last 1
    if ($done) { break }
}
Get-Process Unity -ErrorAction SilentlyContinue | ForEach-Object { Stop-Process -Id $_.Id -Force -ErrorAction SilentlyContinue }

$compileErrors = Select-String -Path $log -Pattern 'error CS' -ErrorAction SilentlyContinue
if ($compileErrors) {
    'COMPILE ERRORS:'
    $compileErrors | Select-Object -First 12 | ForEach-Object { $_.Line.Trim() }
} elseif (Test-Path $xml) {
    [xml]$x = Get-Content $xml
    'total={0} passed={1} failed={2}' -f $x.'test-run'.total, $x.'test-run'.passed, $x.'test-run'.failed
    $x.SelectNodes('//test-case') | Where-Object { $_.result -ne 'Passed' } | ForEach-Object {
        'FAILED: ' + $_.name
        ($_.failure.message.'#cdata-section')
    }
} else {
    'NO RESULTS'
}
