# Unity batch clip probe for Korean and English screens.
# Usage: powershell -ExecutionPolicy Bypass -File tools\unity-clipprobe.ps1

$ErrorActionPreference = "Stop"
$Editor = "C:\Program Files\Unity\Hub\Editor\6000.3.22f1\Editor\Unity.exe"
$Project = Split-Path -Parent $PSScriptRoot
$GameDir = Join-Path $Project "game"
$LogDir = Join-Path $Project "tools\logs"
$Log = Join-Path $LogDir "clipprobe.log"
$Report = Join-Path $Project "Builds\clip_probe.txt"
$Lock = Join-Path $env:TEMP "salvagerun-unity.lock"

if (-not (Test-Path $Editor)) { Write-Host "[X] Unity missing: $Editor"; exit 1 }
if (-not (Test-Path $GameDir)) { Write-Host "[X] Project missing: $GameDir"; exit 1 }
$running = Get-Process Unity -ErrorAction SilentlyContinue
if ($running) { Write-Host "[X] Unity already running (PID: $($running.Id -join ', '))"; exit 2 }
if (Test-Path $Lock) {
    $age = (Get-Date) - (Get-Item $Lock).LastWriteTime
    if ($age.TotalMinutes -lt 30) { Write-Host "[X] Another Unity batch is running"; exit 3 }
    Remove-Item $Lock -Force
}
New-Item -ItemType File -Path $Lock -Force | Out-Null

function Invoke-ClipProbe {
    $env:SALVAGE_UI_QA = "1"
    New-Item -ItemType Directory -Force -Path $LogDir | Out-Null
    if (Test-Path $Log) { Remove-Item $Log -Force }
    $proc = Start-Process -FilePath $Editor -PassThru -NoNewWindow -ArgumentList @(
        "-batchmode", "-projectPath", $GameDir,
        "-executeMethod", "SalvageRun.EditorTools.ClipProbeTour.RunBatch",
        "-logFile", $Log
    )
    for ($i = 0; $i -lt 60; $i++) {
        if (Get-Process Unity -ErrorAction SilentlyContinue) { break }
        Start-Sleep -Seconds 1
    }
    while (Get-Process Unity -ErrorAction SilentlyContinue) { Start-Sleep -Seconds 2 }
    if (-not (Test-Path $Log)) { Write-Host "[X] Log missing"; return 1 }
    $errors = @(Select-String -Path $Log -Pattern "error CS\d+" -AllMatches | ForEach-Object { $_.Line.Trim() } | Select-Object -Unique)
    if ($errors.Count -gt 0) { $errors | ForEach-Object { Write-Host $_ }; return 1 }
    if ($proc.HasExited -and $proc.ExitCode -ne 0) { Write-Host "[X] Unity exit code $($proc.ExitCode): $Log"; return 1 }
    if (-not (Test-Path $Report)) { Write-Host "[X] Report missing: $Log"; return 1 }
    Write-Host "[OK] Clip probe report: $Report"
    return 0
}

$code = 1
try { $code = Invoke-ClipProbe }
finally { if (Test-Path $Lock) { Remove-Item $Lock -Force -ErrorAction SilentlyContinue } }
exit $code
