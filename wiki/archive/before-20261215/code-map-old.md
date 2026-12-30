> **보관본** · 2026-12-15 갱신 이전의 문서다. 현재 기준은 [[index|현재 위키]]와 [[game|게임 규칙]]에서 확인한다.

# code-map — 기능 → 파일 지도

> 2026-11-21 리팩토링(파일 쪼개기) 뒤 새로 씀. 「이거 고치려면 어디?」 를 찾는 문서.
> 문서와 코드가 다르면 코드가 맞다. 파일이 새로 생기거나 이름이 바뀌면 여기 한 줄 고칠 것.

## 큰 그림

```
game/Assets/_Project/
  Scripts/Orbit/       화면 · 소리 · 그림 · 입력 · 저장 (유니티 쪽)
  Scripts/Orbit/Sim/   게임 규칙 전부 (유니티 없이 돈다 → tools/pacing 봇이 그대로 씀)
  Editor/              에디터 메뉴 · 배치 촬영 · 빌드
  Resources/           그림 폴더 · 글꼴 Galmuri11 · 영어 번역 loc_en.txt
tools/                 유니티 배치 스크립트(.ps1) · 파이썬 도우미
tools/pacing/          봇 시험 (dotnet) — 규칙만 돌려 2시간 흐름 · 장비 · 저장을 잰다
```

규칙(돈 · 피해 · 확률 · 숫자)은 **Sim 만**, 보이는 것(그림 · 글자 · 소리)은 **Sim 밖**. 화면 파일에서 규칙을 바꾸면 봇 숫자와 어긋난다.

---

## 🔍 여기를 보면 됨

| 고치고 싶은 것 | 규칙 · 숫자 (Sim) | 화면 |
|---|---|---|
| 우주선 할부 6장 (금액 · 기한 · 지분) | `SweepSim.BillData.cs` (Bills 표) · `SweepSim.Bills.cs` (납부 · 파산) · `SweepSim.Pay.cs` | `SweepHudBills.cs` · `SweepHudPayHold.cs`(Space 꾹) · `SweepHudRepay.cs` · `SweepHudRadio.cs`(윤 대리 무전) |
| 장비 (뽑기 · 강화 · 분해 재료 · 위력) | `SweepSim.Gear.cs` (GearLevelK 등 손잡이 맨 위) · `SweepSim.Legacy.cs`(옛 저장 변환) | `SweepHudGear*.cs` 9개 · `SweepHudGacha.cs`(보급 상자) |
| 주포 · 형태 | `SweepSim.MainGun.cs` · `SweepSim.Forms.cs` · `SweepSim.LaserShip.cs` | `SweepGameFxWeapon.cs` · `SweepGameLaser.cs` · `SweepGameLate.cs` |
| 보조 · 특수 무기 | 아래 「Sim 무기」 표 · 발동 확률 `SweepSim.cs` (ProcBase · ProcK) | `SweepGameNewWeapons.cs` · `SweepGameFxStrange.cs` · `SweepGameFxBurst.cs` |
| 관문 (체력 · 보스 패턴) | `SweepSim.Gate.cs` (CampaignGateHp) · `SweepGateBoss.cs` | `SweepHudBoss.cs`(HP 바) · `SweepGameFxFin.cs` |
| 균형 숫자 (돈 · 값 · 칸 가격) | `SweepSim.cs` 상수 · `SweepSim.Money.cs` · `SweepSim.Tree.cs` · `SweepSim.NodeData.cs` · `SweepSim.Progression.cs` | — |
| 행성 · 항해 | `SweepSim.OrbitData.cs` · `SweepTraits*.cs` · `SweepSim.Planets15.cs` · `SweepEndSector.cs` | `SweepGameVoyage.cs` · `SweepHudVoyage.cs` · `PlanetArt.cs` |
| 스킬 창 (탭 3: 장비 · 전투 · 항해) | `SweepSim.Cards.cs` · `SweepSim.Skills2.cs` · 은퇴 칸 `SweepSim.NodeData.cs`(RetiredSkill) · 전설 특수 `SweepSim.Gear.cs`(LegendOn · GearSpecial) | `SweepHudSkills*.cs` 7개 (장비 탭은 `SweepHudGear*.cs` 를 그대로 그림) |
| 글자 (한국어 · 영어) | 모든 글은 `Loc.T("한국어")` · 영어는 `Resources/loc_en.txt` · 언어 처리 `Loc.cs` | 줄바꿈 · 자르기 `SweepHudUtil.cs` · 숫자 읽기 `KNum.cs` |
| 대사 · 뉴스 | — | `SweepHudDialogue.cs` · `SweepHudNews.cs` · `SweepHudRadio.cs` |
| 촬영 (화면 사진) | — | `Editor/UxCapture.cs` (UX_OUT 로 장면 고름) · `Editor/WprevCapture.cs` · `Editor/AspectTour.cs` |
| 봇 시험 | 봇 규칙 `tools/pacing/PacingPolicy.cs` · 게임 속 자동 `SweepPilot.cs` | 봇 관전 `SweepBotWatch.cs` (Ctrl+Shift+B) |

---

## Scripts/Orbit — 화면 · 소리 · 저장

**바탕 · 공용**
- `SweepGame.cs` — 게임 본체: 화면 · 입력 · 저장 · 불러오기. 규칙은 Sim 에 맡김
- `LocBoot.cs` — 켤 때 언어 정하기
- `KNum.cs` — 숫자를 만 · 억 · 조 단위로 읽기
- `SweepPilot.cs` — AUTO 조종 (게임 AUTO 와 봇 시험이 같이 씀)
- `SweepBotWatch.cs` — 봇이 직접 하는 걸 보는 관전 모드 (에디터 전용)
- `SweepGameEconomyLog.cs` — 돈 흐름 기록을 파일로 내보내기

**소리 · 그림 바탕**
- `OrbitSfx.cs` — 효과음 (코드로 합성) · `OrbitMusic.cs` — 배경음 (코드로 합성)
- `OrbitArt.cs` — 함선 · 쓰레기 도트 · `OrbitFxArt.cs` — 코드로 그린 공격 효과 · `PlanetArt.cs` — 행성 그림
- `ScreenOverlay.cs` — 브라운관 주사선 · 어두운 가장자리 · `SweepGameScreenFx.cs` — 화면 빛 번짐

**궤도 화면 (출동 중 그림)**
- `SweepGameDraw.cs` — 행성 · 잔해 · 도구 그리기
- `SweepGameArt.cs` — 그림 불러오기 · 포대 · 미사일 · 입자
- `SweepGameShapes.cs` — 기본 도형 · 별 · 마우스 커서
- `SweepGameEvents.cs` — 규칙이 낸 사건을 소리 · 빛 · 글자로 바꾸는 곳
- `SweepGameFxBurst.cs` — 터짐 효과 (번개 · 고리 · 눈꽃 · 불덩이)
- `SweepGameFxWeapon.cs` — 주포 · 무기 연출 (빔 · 산탄 · 작살 · 미사일 …)
- `SweepGameLaser.cs` — 집속 광선 그림 · 소리
- `SweepGameLate.cs` — 탄이 닿는 순간에 터지게 보이기 (판정은 이미 끝남)
- `SweepGameNewWeapons.cs` — 궤도 포격 · 전자 채찍 · 홀로 포대 그림 · 소리
- `SweepGameFxStrange.cs` — 웜홀 · 시간 정지장 · 초신성 씨앗 그림 · 소리
- `SweepGameFxFin.cs` — 블랙홀 · 관문 균열 연출
- `SweepGamePops.cs` — 떠오르는 값 숫자 · 잔해 색
- `SweepGameVoyage.cs` — 관문 깨고 다음 행성으로 가는 0.6초 연출

**HUD (글자 · 창 · 단추, 전부 OnGUI 960×600 기준)**
- `SweepHud.cs` — HUD 본체 · 화면 순서
- `SweepHudUtil.cs` — 글자 도우미 (조사 · 줄바꿈 · 자르기 · 테두리)
- `SweepHudTheme.cs` — 배 안쪽 색 테마
- `SweepHudLobby.cs` — 첫 화면 (이어하기 · 새로 시작 · 설정)
- `SweepHudSettings.cs` — 설정 창 (소리 · 언어 · 흔들림)
- `SweepHudRooms.cs` — 정비고 ← 조종실 → 가게, 방 옮기기
- `SweepHudCockpit.cs` — 조종실 그림 · 명판 · 조종대
- `SweepHudConsole.cs` — 조종대 위 홀로그램 (청구서 · 항로 · 복권 · 출동 보고)
- `SweepHudWindow.cs` — 출동 때 창문 연출 · 창틀
- `SweepHudRun.cs` — 출동 중 화면 (위 줄 · 알림 · 자동 조준 · 스킬)
- `SweepHudEvents.cs` — 출동 중 사건 표시
- `SweepHudMarkers.cs` — 겨눌 곳 꺾쇠 표식
- `SweepHudBoss.cs` — 관문 HP 바
- `SweepHudVoyage.cs` — 왼쪽 위 항로 띠 · 도착 이름
- `SweepHudResult.cs` — 결산 화면 · `SweepHudDmgChart.cs` — 무기별 피해 도넛
- `SweepHudBills.cs` — 우주선 할부 6장 · 납부 창 · `SweepHudPayHold.cs` — Space 꾹 납부 · `SweepHudRepay.cs` — 빚 갚기 동전 연출 · `SweepHudRadio.cs` — 윤 대리 무전
- `SweepHudMoney.cs` — 복권 · 의뢰 · 대출 창
- `SweepHudBay.cs` — 정비고 트리 (칸 그래프 · 카드)
- `SweepHudOpening.cs` — 계약할 때 트리가 사방으로 켜지는 연출
- `SweepHudOffer.cs` — 스테이지 보상 · 떠돌이 상인
- `SweepHudParts.cs` — 부품 가게 · 열쇠 · 핵심 칸
- `SweepHudHangar.cs` — 파산 뒤 격납고
- `SweepHudPopups.cs` — 구입 효과 · 못 사는 이유
- `SweepHudDialogue.cs` — 대화창 (초상화 · 한 글자씩)
- `SweepHudNews.cs` — 궤도일보 · 신문 · 크레딧 · 엔딩
- `SweepHudTutorial.cs` — 처음 들어간 방 단계형 튜토리얼

**스킬 창 7개** (`SweepHudSkills*`)
- `SweepHudSkills.cs` — 스킬 창 본체 (3탭 · 배치 · 0번 탭 = 장비)
- `SweepHudSkillsBuild.cs` — 왼쪽 현재 빌드
- `SweepHudSkillsCards.cs` — 가운데 카드 격자 · 툴팁 · 다음 행성
- `SweepHudSkillsText.cs` — 카드 상태 · 이름 · 잠긴 이유 · 효과 한 줄
- `SweepHudSkillsFooter.cs` — 아래 줄 (궤도일보 · 부품 가게 · 출동 단추)
- `SweepHudSkillsAll.cs` — 전체 스킬 목록
- `SweepHudSkillsKeys.cs` — 키보드 (Tab · Q E · 1~3 · 방향키)

**장비 화면** (`SweepHudGear*` 10개 · 본체 + 나눈 9)
- `SweepHudGear.cs` — 장비 화면 본체 (돈 · 일곱 탭 · 배치)
- `SweepHudGearInventory.cs` — 보관함 격자 · 스크롤
- `SweepHudGearTile.cs` — 보관함 칸 · 끼는 칸 그리기
- `SweepHudGearCard.cs` — 장비 카드 (큰 것 · 작은 것)
- `SweepHudGearDetail.cs` — 오른쪽 카드 (낀 것과 비교 ▲▼) · 단추
- `SweepHudGearInfo.cs` — 이름 · 등급 · 위력 숫자 · 알림
- `SweepHudGearArt.cs` — 아이콘 · 테두리 그림
- `SweepHudGearDrag.cs` — 끌어다 놓기 (끼기 · 빼기)
- `SweepHudGearForge.cs` — 강화 창 (돈 + 재료 · 실패 없음)
- (같은 묶음) `SweepHudGacha.cs` — 보급 상자 뽑기 · 천장 게이지

---

## Scripts/Orbit/Sim — 게임 규칙

유니티를 안 쓴다. 여기를 고치면 **봇 시험(tools/pacing)을 꼭 다시 돌린다.**

**바탕**
- `SweepSim.cs` — 규칙 본체 · 공통 상수 (무기 발동 확률 ProcBase · ProcK 등)
- `SimTypes.cs` — 데이터 모양 (잔해 · 저장 · 한 판 · 사건)
- `Loc.cs` — 언어 (Loc.T · 영어 표 읽기)
- `SweepSim.Run.cs` — 출동: 판 시작 · 잔해 뿌리기 · 한 걸음 · 움직임
- `SweepSim.EndRun.cs` — 판 끝 정산 · 다음 관문 열기
- `SweepSim.Preview.cs` — 판 사이 창밖 궤도 (규칙 안 움직임)
- `SweepSim.SpatialGrid.cs` — 잔해 1000개 빨리 찾는 격자
- `SweepSim.EconomyLog.cs` — 돈 흐름 기록 (Audit)

**데이터 표 8개** (숫자 고칠 때 먼저 보는 곳)
- `SweepSim.Data.cs` — 표 모음 입구 (잔해 종류 등)
- `SweepSim.BillData.cs` — 우주선 할부 6장 금액 · 기한
- `SweepSim.CareerData.cs` — 경력 (파산 때만 삼)
- `SweepSim.NodeData.cs` — 정비고 트리 칸
- `SweepSim.TreeLayout.cs` — 트리 칸 자리
- `SweepSim.OrbitData.cs` — 궤도 · 행성 표
- `SweepSim.ShipData.cs` — 옛 배 가격 (저장 호환용)
- `SweepSim.UpgradeData.cs` — 격납고 영구 강화

**돈 · 성장**
- `SweepSim.Bills.cs` — 청구서 · 파산 · 경력 · 항로 · 의뢰
- `SweepSim.Pay.cs` — 연료 · 잔해 값 받기 · 연쇄 보상
- `SweepSim.Money.cs` — 대출 · 무한 궤도 · 복권 · 1면 · 부품 가게
- `SweepSim.Tree.cs` — 트리 칸 값 · 상태 · 구역
- `SweepSim.Progression.cs` — 언제 무엇이 열리는지 일정
- `SweepSim.Cards.cs` — 스킬 창 카드 84장 ↔ 트리 칸 연결
- `SweepSim.Skills2.cs` — 뒤 행성 성장 칸
- `SweepSim.Gear.cs` — 장비 전부 (뽑기 · 강화 · 분해 재료 · 한 번에 분해 · 가득 차면 자동 분해 · 위력 · 손잡이 숫자)
- `SweepSim.Legacy.cs` — 장비 개편 전 저장 → 장비로 바꾸기
- `SweepSim.Shop.cs` — 떠돌이 상인
- `SweepSim.Expedition.cs` — 원정 작업
- `SweepSim.Salvage.cs` — 옛 인양품 (저장 호환만 · 게임엔 영향 없음)
- `Parts.cs` — 부품 다섯 칸 (엔진 · 사출기 · 선체 · 레이더 · 부적)
- `Market.cs` — 옛 주식 저장 환급 계산만

**행성 · 관문**
- `SweepSim.Gate.cs` — 행성 관문 · 체력 표 · 행성 허가
- `SweepGateBoss.cs` — 후반 관문 보스 패턴
- `SweepTraits.cs` — 행성마다 특성 하나 · `SweepTraitsLate.cs` — 후반 행성 특성
- `SweepEarlyMarks.cs` — 둘째 회사부터 앞 행성 조준 보상 표식
- `SweepEndSector.cs` — 무한 궤도 구역 (5층마다 새 구역)
- `SweepSim.Planets15.cs` — 옛 저장(행성 12) → 새 줄(15) 옮기기

**Sim 무기** (맞히기부터 포구까지)
- 맞히기 · 부수기: `SweepSim.Weapons.cs`(무기 입구) · `SweepSim.Damage.cs`(맞음) · `SweepSim.Kill.cs`(부서짐 · 연쇄) · `SweepSim.Blast.cs`(폭발) · `SweepSim.BlackHole.cs`(블랙홀)
- 주포: `SweepSim.MainGun.cs`(주포 특화 칸) · `SweepSim.Forms.cs`(형태 6) · `SweepSim.LaserShip.cs`(집속 광선) · `SweepSim.Harpoon.cs`(작살) · `SweepSim.Tesla.cs`(전격) · `SweepSim.Missile.cs`(미사일) · `SweepSim.FrostWeapon.cs`(냉동) · `SweepSim.ClusterWeapon.cs`(분열탄) · `SweepSim.ClawWeapon.cs`(집게 · 도탄)
- 보조: `SweepSim.NewWeapons.cs`(궤도 포격 · 전자 채찍 · 홀로 포대) · `SweepSim.Mines.cs`(기뢰) · `SweepSim.Vacuum.cs`(진공) · `SweepSim.MagnetWeapon.cs`(자석) · `SweepSim.RailWeapon.cs`(레일건) · `SweepSim.Drones.cs`(드론)
- 특수: `SweepSim.Strange.cs`(웜홀 · 시간 정지장 · 초신성 씨앗)
- 손 조작: `SweepSim.Manual.cs`(전탄 착탄 지정 등) · `SweepSim.ManualFire.cs`(클릭 한 방) · `SweepSim.Aim.cs`(약점 점)
- 모양: `SweepSim.Mounts.cs` — 조종실 포구 자리

---

## Editor — 에디터 메뉴 · 배치

- `ClipProbeTour.cs` — 「글자 잘림 검사」 한 · 영 전 화면 → `Builds/clip_probe.txt`
- `UxCapture.cs` — 직관성 점검 촬영 (배치 전용 · 저장 안 함) → `Builds/ux-1114/<UX_OUT>`
- `WprevCapture.cs` — 스킬 미리보기 그림 촬영 → `Builds/wprev-1115/`
- `AspectTour.cs` — 화면 비율 7가지 촬영 → `Builds/aspect/`
- `OrbitArtSheet.cs` — 도트 견본 한 장
- `WinBuild.cs` — 윈도우 빌드 · `WebGLBuild.cs` — WebGL 빌드 · `CopyLicenses.cs` — 글꼴 라이선스 넣기

## tools — 스크립트

- `unity-check.ps1` — 컴파일 검사 (배치)
- `unity-clipprobe.ps1` — 글자 잘림 검사 (배치)
- `unity-test.ps1` — 유니티 PlayMode 테스트 (컴파일 검사 먼저)
- `unity-webgl.ps1` · `unity-webgl-bg.ps1` — WebGL 빌드 (bg 는 세션과 떼어 돌림)
- `korscan.py` · `locmiss.py` — 영어 번역 빠진 한글 찾기
- `make-zip.py` — WebGL zip (itch 용 경로) · `wprev_sheet.py` — 미리보기 시트 자르기 · `draw_form_icons.py` — 형태 아이콘
- `pacing/` — 봇 시험 (아래)

---

## 🧪 검사 도구 사용법

🔴 **유니티 배치는 한 번에 하나만.** 에디터가 켜져 있으면 배치는 못 돈다(그땐 MCP). 모든 .ps1 은 같은 잠금 파일(`%TEMP%\salvagerun-unity.lock`)로 서로 막는다.

| 무엇 | 명령 (SalvageRun 폴더에서) | 통과 기준 |
|---|---|---|
| 컴파일 | `powershell -ExecutionPolicy Bypass -File tools\unity-check.ps1` | 「===== 컴파일 통과 =====」 · 종료 코드 0 (로그 `tools/logs/compile.log`) |
| 글자 잘림 | `powershell -ExecutionPolicy Bypass -File tools\unity-clipprobe.ps1` | 「[OK]」 · 결과 `Builds/clip_probe.txt` |
| 촬영 | `UX_OUT=<장면>` 주고 `UxCapture.Run` 배치 (장면: skills · bills · gear · g-fin · laser · strange · fx-fin · endless …) | `Builds/ux-1114/<장면>/` 에 사진 |
| 봇 전체 시험 | `cd tools\pacing` → `dotnet run -c Release -- test 4` | 26절 모두 통과 (2~4분) |
| 장비 시험 | `dotnet run -c Release -- gear-test` | 「장비 시험 통과」 |
| 장비 균형 | `dotnet run -c Release -- gear-seeds 1 16` (`FORM=2~7` 로 형태 고정) | 씨앗마다 한 줄: 완주 · 분 · 파산 · 장비 등급 |
| 실제 저장 점검 | `dotnet run -c Release -- realsave <파일.state.json> [파일.meta.json]` | 실패 0 (읽기만 함) |

- 그 밖 pacing 명령: `bal` (균형 보고서) · `timeline` · `econ` · `laser-check` · `progression-check` 등 — `tools/pacing/Program.cs` 맨 위 `args[0] ==` 줄들.
- 임시(이 세션 scratchpad, 지워질 수 있음): `uxcap.ps1` — 저장(레지스트리) 떠 두고 UxCapture 돌린 뒤 되돌림 · `refbase/check.sh` — 리팩토링 전후 봇 숫자가 똑같은지 비교. 오래 쓸 거면 tools/ 로 옮길 것.

### 배치 스크립트 종료 코드 (11-21 고침)
- 예전엔 끝에 「종료 코드 :」 가 빈칸으로 나와 멀쩡한데 실패로 찍혔다. `Start-Process -PassThru` 뒤 핸들을 안 잡아 ExitCode 가 비어 있었던 것.
- 지금: 핸들을 바로 잡고, 로그의 「return code N」 을 먼저 믿는다. 0 이 아니거나 「Aborting batchmode」 면 실패. 콘솔은 UTF-8 로 맞춰 한글이 안 깨진다.
- .ps1 은 **BOM 붙은 UTF-8** 로 저장 (없으면 PowerShell 5.1 이 한글을 깨뜨림).
