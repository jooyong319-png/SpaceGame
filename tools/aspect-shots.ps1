# aspect-shots.ps1 — 에디터가 꺼져 있을 때 배치 모드로 「화면 검사 (16:9 하나)」 촬영 (11-27)
# 결과: Builds/aspect/16x9_*.png · 저장(레지스트리)은 찍기 전에 백업, 끝나면 복원
param([string]$Out = "")
$Editor = "C:\Program Files\Unity\Hub\Editor\6000.3.22f1\Editor\Unity.exe"
$Root = Split-Path -Parent $PSScriptRoot
if (Get-Process Unity -ErrorAction SilentlyContinue) { "유니티가 켜져 있음 — 에디터 메뉴로 찍을 것"; exit 3 }
$bk = Join-Path $env:TEMP "aspect-regbk"; New-Item -ItemType Directory -Force $bk | Out-Null
reg export "HKCU\Software\Unity\UnityEditor\DefaultCompany\game" "$bk\b.reg" /y | Out-Null
Remove-Item (Join-Path $Root "Builds\aspect") -Recurse -Force -ErrorAction SilentlyContinue
try {
  $p = Start-Process -FilePath $Editor -PassThru -NoNewWindow -ArgumentList @("-batchmode","-projectPath",(Join-Path $Root "game"),"-executeMethod","SalvageRun.EditorTools.AspectTour.RunOneBatch","-logFile",(Join-Path $bk "shots.log"))
  $t = 0; while (-not $p.HasExited -and $t -lt 1800) { Start-Sleep -Seconds 3; $t += 3 }
  if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force; "시간 초과 1800초" }
  "끝 ($t 초)"
} finally {
  reg import "$bk\b.reg" 2>$null
  "저장 복원"
}
if ($Out -ne "") { New-Item -ItemType Directory -Force $Out | Out-Null; Copy-Item (Join-Path $Root "Builds\aspect\*.png") $Out; "복사 → $Out" }
Get-ChildItem (Join-Path $Root "Builds\aspect") -ErrorAction SilentlyContinue | Select-Object Name, Length
