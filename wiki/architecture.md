# 실행과 저장 및 검증

> 2026-12-30 · 작업본 · [[game|게임 규칙]] · [[code-map|기능별 파일]] · [[todo|다음 확인 사항]]. 저장소는 `SalvageRun`, Unity 프로젝트는 그 아래 `game/`이다.

## 실행 경로

Unity **6000.3.22f1**에서 `game/Assets/Scenes/SampleScene.unity`를 연다. 게임 실행에 별도 그레이박스 생성 단계는 없다. Unity Input System을 사용한다.

1. 씬 로드가 끝나면 `SweepGame.AutoBoot`이 기존 인스턴스를 확인하고 없을 때만 게임 오브젝트를 만든다.
2. `SweepGame.Awake`에서 저장 상태를 불러온다. `SweepHud`가 로비, 함선 선택, 조종실과 출동 화면을 표시한다. 첫 청소부의 무료 코어가 대기 중이면 서 PD의 무전이 먼저 나온다. 대화를 끝내거나 건너뛰면 `SweepMeta.flags`에 `dock:I01`을 저장한다. 도중에 종료하면 무전 첫 문장부터 다시 읽는다. 첫 귀환용 `pendingRadio`는 그대로 둔다.
3. `SweepHud.Go`가 출동 조건을 확인하고 `SweepSim.StartRun`을 호출한다. 출동한 궤도에 실제 보스가 생성됐을 때만 `BeginLaunch`가 등장 경고를 시작한다.
4. `SweepGame.Update`가 입력과 게임 시간을 처리한다. 화면이 입력을 막는 동안에는 전투 갱신을 구분한다. 특히 등장 경고에 쓴 시간이 연료를 소모하지 않는지 확인한다.
5. `SweepSim`이 규칙을 계산하고 `Events`에 결과를 넣는다. Unity 쪽에서 그림, 효과음, HUD에 반영한다. 순수 C# 규칙 파일은 `game/Assets/_Project/Scripts/Orbit/Sim/`에 있다.

## 상태와 정산

| 값 | 수명 | 확인할 점 |
|---|---|---|
| `SweepMeta` · `M` | 여러 청소부에 걸친 기록 | 최고 구역, 방송 번호, 이전 도전, 뉴스와 플래그. 함선 선택 조건은 최고 기록을 읽는다. |
| `SweepState` · `S` | 현재 청소부 | 자금, 현재 궤도, 해금한 행성, 남은 준비와 도전, 스킬 레벨과 지불액. `NextClone`에서 새로 만든다. |
| `SweepRun` · `R` | 한 번의 출동 또는 조종실 미리보기 | 연료, 잔해, 조준, 출동 당시 궤도와 보스. 정산 직후 다음 궤도의 미리보기로 교체될 수 있다. |
| `CompletedRun` | 방금 마친 일반 출동 | 궤도 이동 전에 정산한 전투다. 승리한 판의 시간과 수익이 0으로 찍힌다면 먼저 확인한다. |

일반 출동은 `EndRun`에서 `RecordRun`을 호출한 뒤 캠페인은 `AdvanceGate`, 무한 궤도는 `SettleEndlessFloor`로 진행한다. 수거한 금액 `Earned`와 실제 입금액 `payout`은 다를 수 있다. 출동 기록의 구역은 `launchOrbit`에서 읽는다.

**마지막 출동**은 `HomeClock`이 연료를 유지하고 `HomeDuration`(36초)에 종료한다. `FinishCleanup`은 일반 정산을 거치지 않고 완주 이력과 `M.awaitingSignOff`를 기록한다. 플레이어가 방송 종료를 확정하면 `SignOff`가 이 값을 해제하고 테이프를 지급한다. 자동 검사에서도 연료를 0으로 만드는 방법으로는 끝나지 않으므로 `HomeFlightTestDriver.Finish`로 귀환 시간을 진행한다.

**구역 순서와 행성 ID**를 구분한다. `Frontier`는 가장 멀리 연 구역의 순번이고 `S.orbit`은 선택한 행성의 ID다. 소행성대는 순번 3, ID 5다. 구역 순번을 행성으로 바꿀 때는 `OrbitOrder`를 쓴다. 캠페인 보스 도전 중에는 `LaunchOrbit`이 최전선으로 고정된다.

**무한 궤도**의 실제 출동지는 `Mobius`(ID 12)다. 캠페인 `OrbitOrder`는 12개로 유지한다. `EconomyRank`는 뫼비우스를 성간 공간과 같은 11로 환산한다. `M.depth`는 현재 층, `S.endlessBoss`는 추첨된 보스 번호다. `S.endlessLook`이 0이면 전용 외형, 양수면 행성 ID에 1을 더한 값이다. `DisplayOrbit`은 렌더링에만 사용한다. 외형 교체는 `Preview`나 보스 추첨을 다시 실행하지 않는다.

### 무한 궤도 기록과 정산

| 확인할 값 | 계산과 적용 시점 |
|---|---|
| 이번 도전의 테이프 | `EndlessTapeReward`는 현재 층 `M.depth`를 5로 나눈 정수 몫에 2를 곱한다. 100층에 도달하면 40개다. `S.tapesSettled`가 중복 지급을 막는다. |
| 역대 최고 돌파 층 | `BestClearedFloor = max(0, M.bestDepth - 1)`. 최고 도달 층이 100이면 99층까지 돌파한 상태다. 왕관 지급 기준은 최고 도달 101층이다. |
| 업적 장식 | `Keepsake.endlessFloor`를 한·영 설명과 `CheckKeepsakes`가 함께 읽는다. 75층 황금 우주인과 100층 깨진 왕관의 저장 ID는 각각 12, 13으로 유지했다. 불러올 때 기존 보유 비트는 그대로 두고 새로 얻은 항목만 미확인으로 표시한다. |
| 직접 종료 | `ExitEndless`는 출동 중에만 해당 출동을 기록한다. 이미 격파한 보스가 있으면 층을 올린 뒤 업적을 확인한다. `S.endlessRetired`가 참이면 `S.dead` 없이도 `RecapReady`가 참이 된다. `ConfirmExitEndless`가 정산 후 저장한다. |

50·100층 출동 보고의 `FloorMilestone`은 그 출동의 `clearedFloor`를 본다. 장식 획득 여부, 개인 최고 기록, 테이프 지급 여부와 별개다. [[game#무한 궤도 장식 보상|보상표]] · [[playtests#2026-12-30 · 장식 지급과 저장 복원|경계값 검사]]

## 저장과 플레이 기록

현재 저장 버전은 **56**이다. 진행과 수집 기록을 하나의 파일로 묶고 무결성 값을 함께 쓴다. Windows 기본 위치는 `%USERPROFILE%\AppData\LocalLow\jooco\Orbit Sweeper\Profiles\` 아래 `standalone`, `stove`, `steam`이다. 편집기는 `editor`로 분리한다. 설정은 PlayerPrefs에 남는다.

- [저장소](../game/Assets/_Project/Scripts/Orbit/OrbitSaveStore.cs)는 `progress.tmp`를 디스크에 쓴 뒤 `progress.json`으로 교체한다. 직전 정상본은 `previous.json`에 남긴다. 손상된 원본은 복구 시 별도 파일로 보존한다. 두 파일 모두 읽히지 않거나 이후 버전이면 저장을 막고 재시도와 종료를 제공한다.
- 일반판은 새 파일이 없을 때만 예전 `sweep.state`와 `sweep.meta`를 가져온다. 완전한 쌍과 `.good`을 우선하고, 진행만 비어 있으면 유효한 경력을 복원한다. 예전 키는 지우지 않는다. 상점판은 새 프로필로 시작한다. 클라우드와 스토어별 계정 분리는 아직 적용하지 않았다.
- 기존 무한 궤도는 불러올 때 뫼비우스로 이동한다. 버전 52·53의 340칸과 버전 54의 342칸에서 순서와 지불액을 보존한다. 마지막 블랙홀 각성 두 칸까지 저장용 배열은 총 344칸이다.

- `SweepSaveValidation.Validate`에서 형식과 범위를 검사한다. 버전 35 미만의 회사 운영판 기록은 자동 변환하지 않는다. 버전 51 이전 AUTO 구매자의 호환 처리와 스킬 지불액 이전도 확인한다.
- 기존 노드 배열의 순서를 바꾸면 예전 저장이 다른 스킬을 가리킬 수 있다. 새 ID는 뒤에 붙이고 폐기한 효과는 구매·실행·환불 경로를 함께 점검한다.
- TSV는 출동 분석용이다. TSV나 실행 폴더만 옮겨서는 다른 PC에서 진행 상태를 이어갈 수 없다. 실제 저장으로 초기화나 마이그레이션을 시험하지 않는다.

| 환경 | 출동 기록 폴더 |
|---|---|
| 에디터 | 저장소 최상위 |
| Windows 빌드 | `Application.persistentDataPath`. 실제 배포본의 `OrbitSweeper_Data/app.info`에서 회사와 제품명을 확인한다. |
| 2026-12-14 로컬 검수본 | `%USERPROFILE%\AppData\LocalLow\CodexLocalUIAudit\SalvageRun UI Preview\`. 프로젝트 기본값 `jooco\Orbit Sweeper`와 다르다. |

`playlog.tsv`는 구역, 시간, 사격과 수입을 남긴다. `playlog.detail.tsv`는 정산액, AUTO 시간, 패턴 시작·저지·실패, 피격과 연료 손실, 종료 시점의 보유 스킬을 남긴다. 복제 번호와 출동 번호를 함께 맞춘다. 요약의 누른 비율에는 자동 사격이 섞이며 두 파일 모두 구매 순서를 기록하지 않는다.

## 화면과 판정

- 월드는 **960×540** `PixelGrid` 렌더 텍스처와 Point 필터를 사용한다. `PixelViewport`가 화면 비율을 맞춰 가운데 배치한다. HUD는 높이 **600**을 기준으로 그린다. 조준 위치와 효과 위치를 비교할 때 `ViewRect`와 `ScreenToWorld` 변환을 거친다.
- 효과는 실제로 맞은 지점에 그린다. 화면이 흔들릴 때 조준점, 공격의 시작점, 충돌 위치가 함께 밀리는지 살핀다. 클릭 가능한 범위와 보이는 표적의 크기를 함께 확인한다.
- OnGUI는 한 프레임에 여러 번 호출될 수 있다. 시간 갱신을 중복하지 않는다. 창 뒤의 클릭과 키 입력, 연출을 건너뛴 클릭이 첫 사격으로 이어지는 경우도 검사한다.

## 검증 방법과 범위

1. **Unity PlayMode** · 12월 30일에는 장식·저장·정산 3개 묶음 [[playtests#2026-12-30 · 장식 지급과 저장 복원|59건]]을 검사했다. [[release-audit-1228|12월 28일 Windows 후보]]의 전체 검수와 범위가 다르다. 이 프로젝트의 배치 검사는 그래픽 장치를 유지한다. `-nographics`를 붙였을 때 렌더 타깃 오류로 플레이 모드 진입 중 종료돼 `-force-d3d11`로 재검사했다.
2. **스킬 구매와 환불** · `tools/pacing/CurrentTests.cs`의 `Circuit`에서 세 함선에 대해 배타 갈래 양쪽을 각각 구매한다. 동시에 보유 가능한 칸은 빔 159개, 미사일 164개, 작살 165개다. [[game#함선 강화 회로|전체 배치와 보유 수]]를 구분한다. 충분한 구매 자금으로 실행하므로 실제 진행 속도는 [[playtests#2026-12-20 · 후반 전투 복원과 각성 구매 시점|출동별 검사]]에서 별도로 추적한다.
3. **헤드리스 검사** · .NET 10으로 게임의 `Sim/*.cs`를 직접 컴파일한다. 저장소 루트에서 아래 명령을 실행한다. 비교용 CSV는 기존 파일을 덮어쓰지 않으므로 실행할 때마다 새 이름을 쓴다.

   ```powershell
   dotnet run --project tools/pacing -c Release -- test 0
   dotnet run --project tools/pacing -c Release -- test 12
   New-Item -ItemType Directory -Force tools/logs | Out-Null
   dotnet run --project tools/pacing -c Release -- balance tools/logs/aim.csv 10
   dotnet run --project tools/pacing -c Release -- balance tools/logs/body.csv 10 --ignore-signatures
   ```

   `test 0`은 기본 규칙만 확인한다. `test 12`는 새 저장 완주와 무작위 입력을 추가하며 게임 오버 후 재도전을 허용한다. `balance`는 첫 게임 오버 또는 엔딩에서 멈춘다. 기본 수익은 게임과 같은 1배다. 비교할 때는 `EARN`, `MAIN`, `GHP` 등 실험용 환경 변수를 비워 둔다. `--ignore-signatures`는 고유 패턴 중 보스 본체를 조준하고, 나머지 입력 규칙은 유지한다. [[playtests#2026-12-15 · 보스 항로 고정과 밸런스 재검사|측정 조건과 한계]]를 참고한다.

4. **실제 장면** · 새 저장 조건에서 첫 코어와 출동, 행성 이동 직후 회로, AUTO 수동 전환, 패턴의 저지와 피격, 정산과 재실행을 본다. 한글과 영어, 좁은 화면과 와이드 화면에서 조준선·채팅·툴팁·연쇄 금액을 확인한다. [[playtests]]에서 실제 플레이와 자동 입력을 구분해 읽는다.

[[index|위키 첫 화면]] · [[SCHEMA|문서 관리]]


### 출동별 검사 재현

저장소 루트에서 `dotnet run --project tools/pacing -c Release -- audit run.csv 201 10 campaign`을 실행한다. 기존 파일은 덮어쓰지 않는다. 다른 모드에는 새 파일명을 사용한다. `moon`은 달의 구매 우선순위, `paired`는 목성 이후 같은 구매 상태에서 첫 패턴 대응 보류, `endless`는 159칸 빔 함선 각성 네 조합의 개별 층 검사다. [[playtests#2026-12-20 · 후반 전투 복원과 각성 구매 시점|검사 조건과 결과]]
