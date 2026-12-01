param(
    [Parameter(Mandatory = $true)]
    [string]$ExecutablePath,
    [int]$RunSeconds = 20
)

$ErrorActionPreference = 'Stop'
$resolvedExecutable = (Resolve-Path -LiteralPath $ExecutablePath).Path
$logPath = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'RunCat365\startup.log'
Remove-Item -LiteralPath $logPath -ErrorAction SilentlyContinue

Write-Host "Launching $resolvedExecutable for $RunSeconds seconds"
$process = Start-Process -FilePath $resolvedExecutable -PassThru
Start-Sleep -Seconds $RunSeconds

$exitedEarly = $process.HasExited
$windowTitle = if ($exitedEarly) { '' } else { (Get-Process -Id $process.Id).MainWindowTitle }
if (-not $exitedEarly) {
    Stop-Process -Id $process.Id -Force
    $process.WaitForExit()
}

$log = if (Test-Path -LiteralPath $logPath) { Get-Content -LiteralPath $logPath -Raw } else { '' }
Write-Host '--- startup.log'
Write-Host $log
Write-Host '---'

$problems = @()
if ($exitedEarly) { $problems += "the app exited on its own with code $($process.ExitCode)" }
if ($windowTitle) { $problems += "a window titled '$windowTitle' was open (a tray app shows none at startup)" }
if ($log -match '(?m)^\s+at ') { $problems += 'startup.log contains an exception stack trace' }
if ($log -match 'Fetch failed') { $problems += 'startup.log reports a failed metric fetch' }

if ($problems.Count -gt 0) {
    $problems | ForEach-Object { Write-Host "::error::$_" }
    exit 1
}
Write-Host 'PASS: the app started and kept running without errors.'
