# 실행과 저장 및 검증

> 2026-12-15 · [[game|현재 규칙]] · [[code-map|기능별 파일]] · [[todo|알려진 문제]]. 저장소는 `SalvageRun`, Unity 프로젝트는 그 아래 `game/`이다. 이 기록은 커밋 `3b3a59cc` 이후의 미커밋 변경도 포함한다. 그 커밋만 체크아웃하면 같은 구성이 되지 않는다.

## 실행 경로

Unity **6000.3.22f1**에서 `game/Assets/Scenes/SampleScene.unity`를 연다. 게임 실행에 별도 그레이박스 생성 단계는 없다. Unity Input System을 사용한다.

1. 씬 로드가 끝나면 `SweepGame.AutoBoot`이 기존 인스턴스를 확인하고 없을 때만 게임 오브젝트를 만든다.
2. `SweepGame.Awake`에서 저장 상태를 불러온다. `SweepHud`가 로비, 함선 선택, 조종실과 출동 화면을 표시한다.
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

`EndRun` → `RecordRun` → `AdvanceGate` 순서를 지킨다. 수거한 금액 `Earned`와 실제 입금액 `payout`은 다를 수 있다. 출동 기록의 구역은 현재 선택된 궤도 대신 `launchOrbit`에서 읽는다. 최종 청소 출동은 `FinishCleanup`에서 별도로 끝난다.

**구역 순서와 행성 ID**를 구분한다. `Frontier`는 가장 멀리 연 구역의 순번이고 `S.orbit`은 선택한 행성의 ID다. 소행성대는 순번 3, ID 5다. 구역 순번을 행성으로 바꿀 때는 `OrbitOrder`를 쓴다. 보스 생성 조건과 기회 차감 조건의 차이는 [[todo]]에 기록했다.

## 저장과 플레이 기록

진행 저장은 `PlayerPrefs`에 JSON 두 개로 기록한다. `sweep.state`와 `sweep.meta`가 한 쌍이다. 현재 저장 버전은 **55**다. 버전 52·53의 스킬 340칸, 버전 54의 스킬 342칸은 순서와 지불액을 유지한다. 맨 끝 두 칸은 블랙홀 각성용이며 총 344칸이다. 정상 로드 시 백업을 `.good`에 남긴다. 읽기 실패 시 기존 값을 `.broken`에 보존하고 정상 백업을 시도한다. 백업도 읽을 수 없으면 새 게임으로 시작한다.

- `SweepSaveValidation.Validate`에서 형식과 범위를 검사한다. 생성자에서 버전 35 미만은 새 상태로 시작한다. 버전 51 이전 AUTO 구매자의 호환 처리와 스킬 지불액 이전도 확인한다.
- 기존 노드 배열의 순서를 바꾸면 예전 저장이 다른 스킬을 가리킬 수 있다. 새 ID는 뒤에 붙이고 폐기한 효과는 구매·실행·환불 경로를 함께 점검한다.
- TSV는 출동 분석용이다. TSV나 실행 폴더만 옮겨서는 다른 PC에서 진행 상태를 이어갈 수 없다. 실제 저장으로 초기화나 마이그레이션을 시험하지 않는다.

| 환경 | 출동 기록 폴더 |
|---|---|
| 에디터 | 저장소 최상위 |
| Windows 빌드 | `Application.persistentDataPath`. 실제 배포본의 `SalvageRun_Data/app.info`에서 회사와 제품명을 확인한다. |
| 2026-12-14 로컬 검수본 | `%USERPROFILE%\AppData\LocalLow\CodexLocalUIAudit\SalvageRun UI Preview\`. 프로젝트 기본값 `jooco\Orbit Sweeper`와 다르다. |

`playlog.tsv`는 구역, 시간, 사격과 수입을 남긴다. `playlog.detail.tsv`는 정산액, AUTO 시간, 패턴 시작·저지·실패, 피격과 연료 손실, 종료 시점의 보유 스킬을 남긴다. 복제 번호와 출동 번호를 함께 맞춘다. 요약의 누른 비율에는 자동 사격이 섞이며 두 파일 모두 구매 순서를 기록하지 않는다.

## 화면과 판정

- 월드는 **960×540** `PixelGrid` 렌더 텍스처와 Point 필터를 사용한다. `PixelViewport`가 화면 비율을 맞춰 가운데 배치한다. HUD는 높이 **600**을 기준으로 그린다. 조준 위치와 효과 위치를 비교할 때 `ViewRect`와 `ScreenToWorld` 변환을 거친다.
- 효과는 실제로 맞은 지점에 그린다. 화면이 흔들릴 때 조준점, 공격의 시작점, 충돌 위치가 함께 밀리는지 살핀다. 클릭 가능한 범위와 보이는 표적의 크기를 함께 확인한다.
- OnGUI는 한 프레임에 여러 번 호출될 수 있다. 시간 갱신을 중복하지 않는다. 창 뒤의 클릭과 키 입력, 연출을 건너뛴 클릭이 첫 사격으로 이어지는 경우도 검사한다.

## 검증 방법과 범위

1. **Unity** · Test Runner의 PlayMode에서 `SalvageRun.Tests`를 실행한다. 2026-12-15에 항로 고정을 적용한 작업 폴더에서 276건이 통과했다. [Unity 결과 XML](../tools/logs/flight-check-1215/play1.xml)은 로컬에 있다.
2. **스킬 수 재확인** · 2026-12-15에는 임시 .NET 10 프로젝트에서 `Sim/*.cs`를 읽었다. 함선별로 `CommonSkills`의 유효 단계를 세고 `RouteSteps`를 합산했다. 미사일 탄수는 해당 함선에서만 세며 궤도 확장은 한 단계씩 센다. 모든 구역과 충분한 자금을 설정해 세 함선에서 상호 배타 갈래의 양쪽을 각각 `BuyTile`로 구매했다. 6개 구성 모두 [[game#함선 강화 회로|표의 보유 수]]와 일치했다. 각 루트 초기화 후 지불액 전액 반환, 잔여 환불액 0, AUTO 유지도 확인했다. 실제 플레이 시간을 재는 실험과는 조건이 다르다.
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
