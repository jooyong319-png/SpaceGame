# 꺼 둔 스위치 덜어내기 지도 (GPT · 11-09) — ✔ 11-09 다섯 다 끝 (a39dc5b · 0b2ef22 · 7af2829 · 다음 커밋)

사장님 11-09 「꺼 둔 기능 코드 덜어내기」 둘째 묶음 — 의뢰 · 잔해 무리 · 블랙박스 · 무한 칸 · 가지 열기. 줄 번호는 11-09 e450f5b 기준.

파일 수정 없음. 아래 경로는 `Orbit/` 기준이며, `P = ../../../../tools/pacing`, `E = ../Editor`입니다. 정적 분석 결과이며 빌드·봇 실행은 하지 않았습니다.

**최우선: RNG 보존**

| 위치 | 현재 OFF 경로 | 제거 시 처리 |
|---|---|---|
| `Sim/SweepSim.Run.cs:32–33` | `nf`가 사용되지 않아도 **`Rnd()` 1회 실행**. 첫 판·청산 출동도 동일 | 두 줄을 **`Rnd();`**로 교체. 위치 유지 |
| `Sim/SweepSim.Run.cs:34–35` | 무리 생성과 인자 `Rnd(0, 1.5)` 모두 미실행 | 전체 삭제. 더미 RNG 추가 금지 |
| `Sim/SweepSim.Run.cs:297` | `rng.Next(f.Length)`, 각도 `Rnd()`, 생성 내부 RNG 모두 미실행 | 전체 삭제. 더미 RNG 추가 금지 |
| `Sim/SweepSim.Run.cs:384` | **호송대 이벤트는 실행**. 사용하지 않는 각도 인자도 `Rnd(0, Math.PI * 2)` 소비 | 호송대 함수로 추출해도 이 RNG 1회 먼저 보존 |
| `Sim/SweepSim.Run.cs:217–225` | 호송대 방향·높이·금고 오프셋 및 `SpawnFree → Spawn` RNG 실행 | 조건·횟수·순서 모두 유지 |
| `Sim/SweepSim.Run.cs:53–56` | `!NoBlackBox`에서 단락 평가. 확률 `Rnd()`와 숙주 `rng.Next()` 모두 미실행 | 블록 삭제. RNG 소비 추가 금지 |
| `Sim/SweepSim.Bills.cs:64,69` | `S.contract=-1` 후 반환. 계약 추첨 `rng.Next(pool.Count)` 미실행 | 상태 대입만 보존 |
| `Infinite`, `BranchOpen` | 관련 분기에 게임 RNG 없음 | 상수 접기 가능 |

`Sim/SweepSim.Run.cs:14`의 기존 `Rnd(5,14)`도 그대로 유지합니다.

**1. 의뢰 / `ContractsOn=false`**

- **삭제:** `Sim/SweepSim.cs:76,183`; `Sim/SweepSim.Bills.cs:62–82`의 `RollContract`, `Reroll`, `ContractProgress`; `Sim/SweepSim.Money.cs:369`의 `CurContract`; `Sim/SweepSim.Data.cs:644–673`의 `Contract`/`Contracts`; `Sim/SweepSim.Weapons.cs:849–851`의 의뢰 정산.
- **호출 교체:** `Sim/SweepSim.Bills.cs:60`, `Sim/SweepSim.Gate.cs:82`, `Sim/SweepSim.Money.cs:22`, `Sim/SweepSim.Weapons.cs:874`의 `RollContract();` → **`S.contract = -1;`**. 기존 위치와 주변 `Preview()`·정산 순서 유지.
- `Sim/SweepSim.Tree.cs:75`: `e_quest`는 `Retired`여서 구매 불가. 해당 호출 조건문 전체 삭제.
- **HUD 삭제:** `SweepHudConsole.cs:299–308` 의뢰 `else`; `SweepHudRun.cs:170` 변수와 `:172` 의뢰 접미사; `:335–354` 카드; `SweepHud.cs:219`의 `cardRun/cardOk/cardFlash`.
- **KEEP:** `Sim/SimTypes.cs:46` `SweepState.contract=-1`, `:49` `rerolled`, `:63` `lastContract`. `Sim/SweepSim.Run.cs:16`의 `S.rerolled=false`, `Sim/SweepSim.Weapons.cs:865`의 기록 갱신도 유지하면 기존 상태 변화까지 동일합니다.
- **노드 호환 KEEP:** `Sim/SweepSim.Data.cs:89,387,494`의 `e_quest` 노드·배치·아이콘 슬롯, `Sim/SweepSim.Builds.cs:37` 가족 목록, `Sim/SweepSim.cs:72` 구세이브 이관·`:184` 은퇴 판정. 노드 삭제/재정렬은 `S.lv[]` 인덱스와 계산 결과를 바꿉니다.
- **공유 코드 KEEP:** `Sim/SimTypes.cs:102,104`의 `bonus`·종류별 카운터; `SweepHud.cs:70`, `SweepHudResult.cs:76`; `E/ClipProbeTour.cs:147–149`의 카운터·보너스 주입. `SweepHudMoney.cs:333,380`의 `Contract()`는 **대출 계약서**입니다. `RerollShop()`도 별개입니다.
- **도구 KEEP:** `P/Program.cs:131`의 `e_quest` 통계 제외 조건.

**2. 잔해 무리 / `FormationsOn=false`**

- `Sim/SweepSim.Run.cs:32–35` → `Rnd();` 한 줄.
- **삭제:** 같은 파일 `:198–200`의 스위치·`FormRoom`·`FormSize`; `:297` 주기 생성.
- `:293` → `target = r.clean ? JunkCap : JunkTarget`, `alive = Alive()`, `fill = target`. `:294–295` 충전·생성 순서 유지.
- `:201–234`의 `Formation`은 **전체 삭제 금지**. `:206–214`의 종류 0·1·2와 `:228–232`의 종류 4 삭제. `:216–226` 호송대 본문을 전용 함수로 추출하고 `:384` 호출 교체. 불필요해진 `kind/a0`, `:203`의 `o/mid`, `switch` 껍데기 제거.
- **삭제:** `Sim/SweepSim.Data.cs:28`의 `OrbitDef.forms`만, `:31–42`의 `forms=` 초기화만. `events`는 유지.
- **삭제:** `Sim/SweepSim.Money.cs:370` `FormOver`; `P/Program.cs:70–71` `FORMROOM/FORMOVER` 입력.
- `Sim/SimTypes.cs:95`의 `SweepRun.formT`와 `Run.cs:296` 감소는 기능 전용이므로 함께 삭제 가능. 단, 전체 `SweepRun` 상태까지 비교하는 기준이면 둘 다 유지해야 합니다.
- HUD·Editor 직접 참조 없음. **`Sim/SweepSim.Forms.cs`는 주포 특화이며 삭제 대상 아님.**

**3. 블랙박스 / `NoBlackBox=true`**

- **삭제:** `Sim/SweepSim.cs:182`; `Sim/SweepSim.Run.cs:52–57`; `Sim/SweepSim.Weapons.cs:785–789`의 `Att.BBox` 획득 처리; `Sim/SweepSim.Bills.cs:103–108`의 신규 특종 원문 데이터.
- `Sim/SweepSim.cs:184`: `NoBlackBox && id == "e_tip"` → `id == "e_tip"`.
- **그림 삭제:** `SweepGameArt.cs:196`의 `(Att.BBox,"bbox")` 항목; `SweepGameEvents.cs:637` 색상 case; `SweepGameDraw.cs:168`의 `d.att == Att.BBox ||`.
- **HUD 상수 접기:** `SweepHudNews.cs:48` 특종 개수 계산 삭제, `:49,182`는 현재 true 쪽 문자열만 유지, `:167` 안내 삭제.
- **구세이브 표시 KEEP:** `SweepHudNews.cs:44,61–62,96–97`의 기존 특종 기사 표시, `:166`의 `M.scoops>=6` 결말. 이들은 현재도 실행 가능합니다. `SweepHudLobby.cs:100`의 특종 집계도 현재 표시 중이므로 제거는 별도 UI 변경입니다.
- **저장 KEEP:** `Sim/SimTypes.cs:73` `SweepMeta.scoops`, `:78–79` `news/flags`; `SweepGame.cs:223`의 `scoops` 이관. 기존 기사 본문은 `news`에 들어 있습니다.
- **숫자 호환 KEEP:** `Sim/SimTypes.cs:8`의 `Att.BBox` enum 슬롯. 삭제하면서 뒤의 `Tag/Gold/Rock` 값까지 당기면 안 됩니다.
- **노드 KEEP:** `Sim/SweepSim.Data.cs:91,389,494`의 `e_tip` 슬롯, `:146,178,442,486`의 부모 참조, `Sim/SweepSim.Builds.cs:37`. 부모 재연결도 이번 삭제에 포함하지 않습니다.
- `Sim/SweepSim.Bills.cs:133`과 `SweepHud.cs:45`의 특종 알림 분기는 신규 생성 제거 후 정리 가능하지만, 공용 뉴스 전달 자체는 유지합니다.
- **봇 출력 KEEP:** `P/Program.cs:301`의 `특종 {sim.M.scoops}`. 지우면 결과 텍스트가 byte-identical하지 않습니다. Editor 직접 참조 없음.

**4. 무한 구매 / `Infinite(i)=false`**

| 위치 | 제거·교체 |
|---|---|
| `Sim/SweepSim.Tree.cs:46` | 메서드 삭제 |
| `:47` | `Math.Min(Nodes[i].max, 5)` |
| `:51,60` | 무한 구매 조기 반환 삭제 |
| `:68` | `S.lv[i] = TileLv(i, NextTile(i))`; `infN=-1` 유지 |
| `:114` | `!Infinite(i) &&` 제거 |
| `Sim/SweepSim.Gate.cs:36` | 무한 구매 한도 분기 삭제 |
| `SweepHudBay.cs:480,719` | `inf` 변수 삭제 |
| `:481,517` | `(next || inf && owned)` → `next` |
| `:513–514` | `inf && owned` 조건·∞ 접두사 삭제 |
| `:720,750` | `vis == 3 && !inf` → `vis == 3` |
| `:724–725` | 반복 구매 문구 삭제, `if (vis == 3) foot=""` |
| `:749` | `(vis == 2 || inf && vis == 3)` → `vis == 2` |
| `P/Program.cs:80` | `Infinite(i) ||` 제거 |
| `P/Program.cs:92` | `mx = nd.max` |
| `P/Tests.cs:187,201` | `!Infinite(i) &&` 제거 |
| `P/Worth.cs:150` | `to = SweepSim.TileLv(i, nt)` |

`Sim/SweepSim.Tree.cs:15–16`의 `infN/infS`는 **물가 캐시**이므로 유지. 기존 `S.lv` 값·노드 최대값·무한 궤도 `M.endless`도 유지. Editor 직접 참조 없음.

**5. 가지 개방 / `BranchOpen(br)=true`**

- **삭제:** `Sim/SweepSim.Tree.cs:80` 메서드와 `:121` 잠금 조건. 유일한 호출입니다.
- **HUD 잔재:** `SweepHudBay.cs:731`의 청구서 기반 가지 잠금 문구 제거; `Ring4` 안내는 유지하고 기타 잠금은 일반 안내로 교체.
- 이에 따라 `SweepHudBay.cs:722`의 `b`, `Sim/SweepSim.Data.cs:500–501`의 `BranchIds/BranchNeed` 삭제 가능—다른 참조 없음.
- `Node.branch`, `TreeLocked`, 부모·구역·관문 잠금은 별도 기능이므로 유지. 저장 필드·RNG·pacing·Editor 직접 참조 없음.

`SweepRun`은 현재 저장 대상이 아닙니다(`SweepGame.cs:211–212`는 `S/M`만 저장). 따라서 `Sim/SimTypes.cs:101,103`의 의뢰 결과 필드는 HUD·정산 제거 후 삭제 가능하지만, `bonus`는 공유 참조 때문에 유지합니다.

**안전한 커밋 순서:** 기존 봇 출력·구세이브 기준 확보 → `BranchOpen` 및 `Infinite` 상수 접기 → 의뢰 제거와 상태 대입 보존 → 무리 제거와 RNG 2곳·호송대 보존 → 블랙박스 생성/표시 제거와 저장 슬롯 보존. **매 커밋마다 Unity·pacing 빌드, 기존 테스트, 동일 seed·환경의 봇 출력 byte 비교** 후 다음 단계로 진행합니다.
