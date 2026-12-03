function Get-UnityCompileResult {
    param([string]$LogPath, [Nullable[int]]$ProcessExitCode)

    $reason = ''
    $errors = @()
    $warnings = @()
    if (-not (Test-Path -LiteralPath $LogPath -PathType Leaf)) {
        $reason = 'Unity 로그가 없습니다.'
    } else {
        $logText = [System.IO.File]::ReadAllText($LogPath)
        $errors = @([regex]::Matches($logText, '(?m)^.*error CS\d+.*$') | ForEach-Object { $_.Value.Trim() } | Select-Object -Unique)
        $warnings = @([regex]::Matches($logText, '(?m)^.*warning CS\d+.*$') | ForEach-Object { $_.Value.Trim() } | Select-Object -Unique)
        $loggedCodes = @([regex]::Matches($logText, 'Application will terminate with return code (-?\d+)') | ForEach-Object { [int]$_.Groups[1].Value })
        if ($errors.Count -gt 0) {
            $reason = "컴파일 오류 $($errors.Count)건"
        } elseif ($null -ne $ProcessExitCode -and $ProcessExitCode -ne 0) {
            $reason = "Unity 프로세스가 비정상 종료했습니다: $ProcessExitCode"
        } elseif (@($loggedCodes | Where-Object { $_ -ne 0 }).Count -gt 0 -or $logText -match 'Aborting batchmode|Fatal Error!|Scripts have compiler errors') {
            $reason = 'Unity 로그에 실패가 기록됐습니다.'
        } elseif ($logText -notmatch 'Exiting batchmode successfully' -or $loggedCodes.Count -eq 0) {
            $reason = 'Unity의 정상 배치 종료를 확인하지 못했습니다. 라이선스 초기화 또는 중단 여부를 확인하세요.'
        }
    }
    [pscustomobject]@{ Success = ($reason -eq ''); Reason = $reason; Errors = $errors; Warnings = $warnings }
}
