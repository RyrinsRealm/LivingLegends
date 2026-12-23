# Sends one line to a running Kiln through its control folder and prints the answer.
#   .\kiln-control.ps1 -Game "C:\Games\Steam\steamapps\common\EnshroudedServer" -Line "gc"
# Kiln reads and deletes <name>.cmd and writes <name>.result.json beside it (dedicated-servers.md). An async command
# answers "running": true first, so this waits until it is done.
param(
    [Parameter(Mandatory)] [string] $Game,
    [Parameter(Mandatory)] [string] $Line,
    [int] $TimeoutSeconds = 60
)
$ErrorActionPreference = 'Stop'

$control = Join-Path $Game 'kiln\control'
if (-not (Test-Path $control)) { throw "no kiln\control folder in $Game; is Kiln installed there?" }

$name = 'legends-test-' + [DateTime]::Now.ToString('HHmmssfff')
$result = Join-Path $control "$name.result.json"
# Written under another name first, so Kiln never reads half a file.
$temp = Join-Path $control "$name.tmp"
[IO.File]::WriteAllText($temp, "$Line`n", [Text.UTF8Encoding]::new($false))
Rename-Item $temp "$name.cmd"

$until = [DateTime]::Now.AddSeconds($TimeoutSeconds)
while ([DateTime]::Now -lt $until) {
    Start-Sleep -Milliseconds 500
    if (-not (Test-Path $result)) { continue }
    $text = Get-Content $result -Raw
    if ($text -match '"running"\s*:\s*true') { continue }
    $text
    Remove-Item $result
    exit 0
}
Write-Host "no answer from Kiln in $TimeoutSeconds s (is the game or server running?)" -f red
exit 1
