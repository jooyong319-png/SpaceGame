$ErrorActionPreference = 'Stop'
. (Join-Path (Split-Path -Parent $PSScriptRoot) 'unity-compile-result.ps1')
$caseDir = Join-Path ([System.IO.Path]::GetTempPath()) ('salvage-compile-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $caseDir | Out-Null
$successLog = "Exiting batchmode successfully now!`nApplication will terminate with return code 0"
$cases = @(
    @{ Name = '정상 종료'; Text = $successLog; Code = 0; Want = $true },
    @{ Name = '재시작 뒤 로그로 정상 종료 확인'; Text = $successLog; Code = $null; Want = $true },
    @{ Name = '경고만 있음'; Text = "warning CS0649: unused`n$successLog"; Code = 0; Want = $true },
    @{ Name = 'C# 오류'; Text = "error CS0103: missing`n$successLog"; Code = 0; Want = $false },
    @{ Name = '비정상 프로세스 종료'; Text = $successLog; Code = 1; Want = $false },
    @{ Name = '라이선스 초기화에서 중단'; Text = '[Licensing::Module] Licensing is not yet initialized.'; Code = 0; Want = $false },
    @{ Name = '비어 있는 로그'; Text = ''; Code = 0; Want = $false },
    @{ Name = '실패 종료 기록'; Text = "Application will terminate with return code 1`n$successLog"; Code = 0; Want = $false },
    @{ Name = '배치 강제 중단'; Text = "Aborting batchmode`n$successLog"; Code = 0; Want = $false },
    @{ Name = '정상 종료 기록 누락'; Text = 'Application will terminate with return code 0'; Code = 0; Want = $false }
)
try {
    foreach ($case in $cases) {
        $casePath = Join-Path $caseDir 'compile.log'
        [System.IO.File]::WriteAllText($casePath, $case.Text)
        $result = Get-UnityCompileResult -LogPath $casePath -ProcessExitCode $case.Code
        if ($result.Success -ne $case.Want) { throw "실패: $($case.Name) — $($result.Reason)" }
        Write-Host "통과: $($case.Name)"
    }
    $missing = Get-UnityCompileResult -LogPath (Join-Path $caseDir 'missing.log') -ProcessExitCode 0
    if ($missing.Success) { throw '로그가 없는데 통과했습니다.' }
    Write-Host '통과: 로그 파일 없음'
    Write-Host 'Unity 컴파일 결과 검사 11건 통과'
} finally {
    Get-ChildItem -LiteralPath $caseDir -File | Remove-Item -Force
    Remove-Item -LiteralPath $caseDir -Force
}
