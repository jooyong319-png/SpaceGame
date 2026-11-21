param([string]$Dir = "C:\Users\user\AppData\Local\Temp\claude\7a27e2a7e8b74727\3f3aed19-4c63-4215-8635-1b53076846a2\scratchpad\qa\run1")
$Editor = "C:\Program Files\Unity\Hub\Editor\6000.3.22f1\Editor\Unity.exe"
$Lock = Join-Path $env:TEMP "salvagerun-unity.lock"
if ((Get-Process Unity -ErrorAction SilentlyContinue)) { "다른 유니티 실행 중"; exit 3 }
New-Item -ItemType File -Path $Lock -Force | Out-Null
New-Item -ItemType Directory -Force $Dir | Out-Null
Remove-Item (Join-Path $Dir "ready.txt"), (Join-Path $Dir "done.txt"), (Join-Path $Dir "cmd.txt") -ErrorAction SilentlyContinue
$bk = Join-Path $PSScriptRoot "regbk"; New-Item -ItemType Directory -Force $bk | Out-Null
reg export "HKCU\Software\Unity\UnityEditor\jooco\Orbit Sweeper" "$bk\a.reg" /y | Out-Null
reg export "HKCU\Software\Unity\UnityEditor\DefaultCompany\game" "$bk\b.reg" /y | Out-Null
try {
  $env:SALVAGE_UI_QA = "1"; $env:QA_DIR = $Dir
  $p = Start-Process -FilePath $Editor -PassThru -NoNewWindow -ArgumentList @("-batchmode","-projectPath","C:\Make_Game\SalvageRun\game","-executeMethod","SalvageRun.EditorTools.QaPlay.Run","-logFile","$Dir\unity.log")
  $h = $p.Handle
  while (-not $p.HasExited) { Start-Sleep -Seconds 3; (Get-Item $Lock).LastWriteTime = Get-Date }
  "끝 · 종료 코드 $($p.ExitCode)"
} finally {
  Get-Process Unity -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
  reg import "$bk\a.reg" 2>$null; reg import "$bk\b.reg" 2>$null
  Remove-Item $Lock -Force -ErrorAction SilentlyContinue
  "레지스트리 복원"
}
