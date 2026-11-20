# unity-clipprobe.ps1 — 배치 모드로 「글자 잘림 검사」(한국어 · 영어 화면)
#
# ⚠️ Unity 에디터가 켜져 있으면 실패한다.
# ⚠️ 이 파일은 BOM 포함 UTF-8 (BOM 없으면 PowerShell 5.1 이 한글을 깨뜨린다).
#
# 사용법:  powershell -ExecutionPolicy Bypass -File tools\unity-clipprobe.ps1
# 결과:    Builds\clip_probe.txt   로그: tools\logs\clipprobe.log

$ErrorActionPreference = "Stop"
try { [Console]::OutputEncoding = [System.Text.Encoding]::UTF8; $OutputEncoding = [System.Text.Encoding]::UTF8 } catch {}

$Editor = "C:\Program Files\Unity\Hub\Editor\6000.3.22f1\Editor\Unity.exe"
$Project = Split-Path -Parent $PSScriptRoot
$GameDir = Join-Path $Project "game"
$LogDir = Join-Path $Project "tools\logs"
$Log = Join-Path $LogDir "clipprobe.log"
$Report = Join-Path $Project "Builds\clip_probe.txt"
$Lock = Join-Path $env:TEMP "salvagerun-unity.lock"

# 🔴 종료 코드: unity-check.ps1 과 같은 방식 (핸들 미리 잡기 + 로그 「return code」 우선).
#    전에는 핸들을 안 잡아서 ExitCode 가 빈 값 → `$null -ne 0` 이 참 →
#    「[X] Unity exit code :」 로 멀쩡한 실행을 실패라 찍었다 (2026-11-21).
function Get-UnityExitCode($proc, $log) {
    if (Test-Path $log) {
        $m = Select-String -Path $log -Pattern 'return code (-?\d+)' | Select-Object -Last 1
        if ($m) { return [int]$m.Matches[0].Groups[1].Value }
    }
    try { [void]$proc.WaitForExit(5000) } catch {}
    if ($proc.HasExited -and $null -ne $proc.ExitCode) { return [int]$proc.ExitCode }
    return $null
}

if (-not (Test-Path $Editor)) { Write-Host "[X] Unity를 못 찾음: $Editor"; exit 1 }
if (-not (Test-Path $GameDir)) { Write-Host "[X] 프로젝트를 못 찾음: $GameDir"; exit 1 }
$running = Get-Process Unity -ErrorAction SilentlyContinue
if ($running) { Write-Host "[X] Unity 에디터가 실행 중이다. 닫고 다시 실행할 것 (PID: $($running.Id -join ', '))"; exit 2 }
if (Test-Path $Lock) {
    $age = (Get-Date) - (Get-Item $Lock).LastWriteTime
    if ($age.TotalMinutes -lt 30) { Write-Host "[X] 다른 Unity 배치가 실행 중이다 ($([math]::Round($age.TotalMinutes,1))분 전 시작)"; exit 3 }
    Remove-Item $Lock -Force
}
New-Item -ItemType File -Path $Lock -Force | Out-Null

function Invoke-ClipProbe {
    $env:SALVAGE_UI_QA = "1"
    New-Item -ItemType Directory -Force -Path $LogDir | Out-Null
    if (Test-Path $Log) { Remove-Item $Log -Force }
    $started = Get-Date
    Write-Host "[*] 글자 잘림 검사 시작..."
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    $proc = Start-Process -FilePath $Editor -PassThru -NoNewWindow -ArgumentList @(
        "-batchmode", "-projectPath", $GameDir,
        "-executeMethod", "SalvageRun.EditorTools.ClipProbeTour.RunBatch",
        "-logFile", $Log
    )
    $null = $proc.Handle   # 핸들을 잡아 둬야 끝난 뒤 ExitCode 를 읽을 수 있다
    for ($i = 0; $i -lt 60; $i++) {
        if (Get-Process Unity -ErrorAction SilentlyContinue) { break }
        Start-Sleep -Seconds 1
    }
    while (Get-Process Unity -ErrorAction SilentlyContinue) { Start-Sleep -Seconds 2 }
    $sw.Stop()
    $exitCode = Get-UnityExitCode $proc $Log
    $codeText = if ($null -eq $exitCode) { "모름" } else { "$exitCode" }
    Write-Host "[*] 종료 코드 $codeText · $([math]::Round($sw.Elapsed.TotalSeconds,1))초"

    if (-not (Test-Path $Log)) { Write-Host "[X] 로그가 없다"; return 1 }
    $errors = @(Select-String -Path $Log -Pattern "error CS\d+" -AllMatches | ForEach-Object { $_.Line.Trim() } | Select-Object -Unique)
    if ($errors.Count -gt 0) { Write-Host "===== 컴파일 에러 $($errors.Count)건 ====="; $errors | ForEach-Object { Write-Host $_ }; return 1 }
    if ($null -ne $exitCode -and $exitCode -ne 0) { Write-Host "[X] 유니티 종료 코드 $exitCode. 로그: $Log"; return 1 }
    # 보고서는 이번 실행에서 새로 써져야 한다 (예전 파일이 남아 있으면 통과로 오판)
    if (-not (Test-Path $Report) -or (Get-Item $Report).LastWriteTime -lt $started) {
        Write-Host "[X] 이번 실행의 보고서가 없다: $Report  로그: $Log"; return 1
    }
    Write-Host "[OK] 잘림 검사 보고서: $Report"
    return 0
}

$code = 1
try { $code = Invoke-ClipProbe }
finally { if (Test-Path $Lock) { Remove-Item $Lock -Force -ErrorAction SilentlyContinue } }
exit $code
