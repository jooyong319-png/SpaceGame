> **보관본** · 2026-12-15 갱신 이전의 문서다. 현재 기준은 [[index|현재 위키]]와 [[game|게임 규칙]]에서 확인한다.

# architecture — 코드 어디에 뭐가 있나 (궤도 청소부)

> **2026-09-24 새로 썼다 · 10-31 코드와 다시 맞췄다.** 게임 규칙은 [[game]]이 정본이고, 여기는 코드 지도 · 도구 · 함정만.
> 옛 살비지런 코드 지도는 [[archive/salvagerun-0902/architecture]]. **문서와 코드가 다르면 코드가 맞다.**

## 폴더

```
game/Assets/_Project/
  Scripts/Orbit/Sim/     🔴 규칙 (순수 C# · 유니티 없음 · 봇이 그대로 컴파일) · partial SweepSim
    SweepSim.cs          파생 숫자 · 저장 옮기기(생성자)
    SweepSim.Run.cs      출동 · 잔해 뿌리기 · 한 걸음(Tick) · 사건 · 블랙홀
    SweepSim.Weapons.cs  무기 · Hit · Kill · 폭발 · 판 끝(EndRun)
    SweepSim.Money.cs    대출 · 증권 · 복권 · 스테이지 보상 · 가게 · 잔해 상한
    SweepSim.Bills.cs    청구서 · 파산 · 궤도일보 기사
    SweepSim.Gate.cs     관문 · 공로주 · 행성 허가
    SweepSim.Tree.cs     칸 값 · 칸 상태 · 구역
    SweepSim.Builds.cs   계열 6
    SweepSim.Data.cs     표 — 행성 · 칸 · 청구서 · 영구 강화 · 배
    SweepTraits.cs       행성 특성 · SimTypes.cs 저장 모양 · Market.cs 증권(종목 10) · Parts.cs 부품 46종 · Loc.cs 언어
  Scripts/Orbit/         화면
    SweepGame.cs         부팅 · 저장 · 입력 · 카메라 · SweepGameDraw 궤도 · 잔해 · SweepGameEvents 사건 → 연출 · SweepGameArt · Shapes 그림
    SweepHud.cs          OnGUI 순서 · 모달 막기 · 출동 시작 (partial · 방마다 파일)
    SweepHudCockpit · Console 조종실 | Bay 정비고 | Parts 가게 | Stock · StockFx 증권 | Money 복권 · 대출 · 계약서 | Result · Cert 결산 · 증서
    SweepHudRun 출동 위 줄 · 주식 창 | News 궤도일보 · 엔딩 | Hangar 격납고 | Lobby · Settings · Dialogue · Radio · Opening
    OrbitSfx · OrbitMusic 소리 합성 | PlanetArt · OrbitArt · OrbitFxArt 코드 그림 | KNum 숫자 | LocBoot
  (옛 살비지런 코드 Scripts/Run · Data · Meta · UI · Core · Tests · GreyboxMenu 는 10-31 삭제 · 태그 old-salvage-code-1031)
  Resources/             ship · junk · att · anim · planet_anim · bgparts · news (픽셀랩 그림) · loc_en.txt
  Editor/                ClipProbeTour 글자 잘림 검사 · AspectTour 화면 비율 · WinBuild · WebGLBuild
tools/pacing/            봇 · 시험 — Program · Tests · Hand · Worth
```

## 데이터 흐름

`SweepSim.Tick()` → `Events` 큐(`SwEv`) → `SweepGame.Consume()`이 연출 · 소리로 바꾼다. 화면은 sim을 **읽기만** 한다.
저장은 PlayerPrefs `sweep.state` · `sweep.meta` (JSON · 5초마다 · 약 19만 바이트 · 한 번 3ms). 새 필드는 기본값으로 채워진다. 켤 때 잘 읽힌 저장은 `.good` 으로 복사 · 깨지면 그걸로 되살림. 출동 중에 꺼진 판은 `S.inRun` 으로 켤 때 끝난 것으로 친다.
방 번호 `hud.flow`: 0 출동 · 1 결산 · 2 조종실 · 3 정비고 · 4 증권 · 5 부품 가게. `hud.lobby`가 켜져 있으면 로비.

## 도구

### 유니티 MCP (`unity-orbit` · Unity_RunCommand)

- 🔴 **먼저 `EditorApplication.isPlaying` 확인** — 사장님이 플레이 중이면 멈추고 말씀드린다. 유니티 끄지 않기.
- **컴파일**: `AssetDatabase.Refresh(ForceSynchronousImport); UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();` → `%LOCALAPPDATA%/Unity/Editor/Editor.log`의 「Domain Reload Profiling」 줄 수가 늘 때까지 기다림 → 그다음 명령은 따로.
- **플레이 캡처**: `sweep.state/meta`를 `sweep.backup.*`에 복사 → Play → `EditorApplication.update`로 단계 진행 → `ScreenCapture.CaptureScreenshot` → 끝나면 되돌림. 🔴 **찍는 틱과 화면을 바꾸는 틱을 나눌 것** (같은 틱이면 바뀐 첫 프레임이 찍힌다).
- 🔴 시험 플레이를 멈추면 게임이 한 번 더 저장한다 → 멈춘 **뒤** 백업으로 되돌린다. 새 게임 촬영은 `.good` 도 백업 · 첫 판 연습이 시뮬을 멈추니 `M.flags` 에 `coach` · `g:yoon0` 을 넣고 찍는다.
- 키 입력 시험: `InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.Space))` → 다음 단계에 빈 상태로 뗀다 (10-31 설정창 뒤 Space · 대조 시험까지 됨). 파일에 못 쓰니 결과는 `EditorPrefs` 에 적어 다음 명령에서 읽는다.
- 마우스 클릭 시험: `typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")` 창을 `EditorWindow.GetWindow` 로 잡아 `SendEvent(new Event { type = EventType.MouseDown … })` · `MouseUp` (창 크기 비율로 자리 계산 · 10-31 격납고 구매 대조 시험)
- 시험용 훅: `hud.TestLotto` · `TestEnd` · `testTip/testTipId` · `testShopHot`(가게 깜빡일 칸) · `Deny/WhyNot` · `game.TestAim`.
- RunCommand 안에서 `System.Reflection` 네임스페이스는 막혀 있다 (`Type.GetMethod`는 된다).

### 페이스 봇

- `tools/pacing/Program.cs`를 `sed`로 `public static class PaceBotTmp` · `public static void Main`으로 바꿔 `Assets/_Project/Editor/PaceBotTmp.cs`에 복사 → 컴파일 → 스레드에서 `Type.GetType("PaceBotTmp, SalvageRun.Editor").GetMethod("Main")` 실행, `Console.SetOut`으로 파일에.
- 🔴 끝나면 `Console.SetOut(new StreamWriter(Console.OpenStandardOutput()){AutoFlush=true})`로 되돌린다 — 안 하면 다음 컴파일이 `ObjectDisposedException`.
- 재는 것: 끝나는 분 · 파산 수 · 행성 허가 시각. 재미 · 난이도는 안 잰다. 🔴 비교는 **60판 이상 · 청구서 11장까지 시간**으로 — 마지막 12장은 71~302분으로 흩어져 20판 가운데값은 40분씩 움직인다(10-31). 지금은 `dotnet build -c Release -o <스크래치>` 뒤 `dotnet <스크래치>/pacing.dll bal 60` 이 된다.

### 🧪 헤드리스 테스트 (유니티 없이 · 09-25)

- `cd tools/pacing && dotnet run -c Release -- test [씨앗 수]` — 기본 12. 유니티가 켜져 있어도 된다 (Sim 폴더를 그대로 컴파일).
- ⚠️ 윈도우 「애플리케이션 제어」가 `bin/` 의 새 dll 을 막을 때가 있다 (0x800711C7) → `dotnet build -c Release -o <스크래치 폴더>` 뒤 `dotnet <폴더>/pacing.dll test 100`.
- ① 봇 N판 끝까지(분 분포 · 파산) ② 무작위 손 퍼징(아무 칸 · 대출 · 복권 · 가게 · 파산 · 행성 · 수동 사격 — 걸음마다 돈 · 빚 · 칸 레벨 · 가격 · 구역 검사) ③ 밀린 저장 옮기기 ④ 구역이 끝까지 차례로 열리는가 ⑤ 무한 궤도 ⑥ 파산 10연속 + 다시 불러오기 ⑦ 무한 궤도 60층 ⑧ 가게 소모품 ⑨ 복권 칸 ⑩ 수동 사격 ⑪ 트리 배치(같은 자리에 칸 둘 · 한 자리에 쌓인 단계).
- 통과하면 끝 줄 「✅ 모두 통과」, 실패하면 씨앗 · 걸음을 찍고 종료 코드 1. 첫 실행에 무한 궤도 → 청산 출동 버그를 잡았다. ⚠ 10-31 현재 「봇이 끝까지 간다」 2~4건 실패는 알려진 것 ([[loop-polish]] 봇 시험 1번).
- 🔴 규칙(Sim)을 고치면 커밋 전에 한 번 돌린다.

### 🎚 소리 크기 재기 (유니티 플레이 · 09-25)

- 못 들으니 숫자로 — `AudioListener.GetOutputData`로 매 프레임 출력을 받아 평균(RMS) · 최고치 · 찢어짐(>0.99) 비율.
- 곡마다 음악만(`OrbitMusic.Force`, 효과음 0) 4초 · 출동 효과음만 6초 · 둘 다 6초. 측정 동안 전체 소리 100%, 끝나면 되돌린다.
- 지금 기준: 음악 평균 0.044~0.062 · 출동 효과음 0.144 · 최고 0.88 · 찢어짐 0. 곡 목표는 `OrbitMusic.Target`, 효과음 전체는 `OrbitSfx.SfxBase`(0.6).

### 픽셀랩 (PixelLab MCP)

- 사장님 구독 Tier 1 (월 2000 생성). 키는 `C:/Make_Game/.mcp.json` — **커밋 금지**.
- `create_image_pro_flash` (5~9 생성, 품질 좋음) · `create_image_pixen/pixflux` (1) · `animate_image` (64² 8장 = 1). 받기: `https://api.pixellab.ai/mcp/images/{job}/download?index=N`.
- 가져오기: Sprite · Point · 무압축 · 밉맵 없음. 두 장이 조금씩 다르게 나오면(입 벌린 앵커) **바뀐 부분만 오려 붙인다** — 통째로 바꾸면 깜빡인다.
- 애니메이션을 뽑을 땐 사장님께 먼저 여쭌다 (자리 비우실 때 「마음대로」 허락은 그때만).

### 🎥 에디터 촬영 (다듬기 루프 09-29 ~ 10-25에서 모은 요령)

- 틀: prefs 백업(`sweep.state` · `sweep.meta` · `orbit.lastTile` → `sweep.backup.*`) → `AspectTour.SetSize(w,h)` → EnterPlaymode → `EditorApplication.update` 단계 기계 → `ScreenCapture.CaptureScreenshot` → `Done()`에서 prefs · 크기 되돌림. 새 게임 촬영은 `sweep.state.good` · `sweep.meta.good`도 백업 · **`WipeAll` 금지**
- 기다림은 프레임 수 말고 `timeSinceStartup` 초로 (update 는 게임 프레임보다 자주 돈다)
- **찍기와 바꾸기는 다른 단계로** — `CaptureScreenshot`은 프레임 끝에 찍어서 같은 단계에서 언어 · 화면을 바꾸면 바뀐 뒤가 찍힌다
- 🔴 **한 번에 두세 장** — 10-22 플레이 모드를 수백 번 드나들다 d3d12 GPU 메모리(16.7GB)로 유니티가 죽었다(저장은 백업 덕에 무사)
- `loc_en.txt`만 고치면 번역을 다시 안 읽는다 → `RequestScriptReload` 뒤 찍기 · 에디터 정지 중엔 Loc 표가 비어 `Loc.T`가 한글 그대로 → 번역 확인은 플레이 중에 · `Loc.Reset()` 금지
- 언어만 바꿔 찍으면 이미 떠 있던 사건 띠 · 기사 · 증서는 옛 언어 그대로 (촬영 탓 · 고칠 것 아님)
- 부품 가게는 `S.merchant=true`일 때만 열림(`TestTip=-1` · `flow=5`) · `MerchantArrive()`는 인사 대사가 떠서 `TestDlgEnd()` 먼저
- 결산: 출동 뒤 `R.fuel=0` → 약 3.5초 · 증서는 `TestCertClose()` · 공짜 표가 있으면 복권 창이 먼저 덮음(`S.freeTix=0`) · 자동 상환 명세서는 `S.debt`를 먼저 넣어야 뜸(1.4~2.3초)
- `TestSettings`로 연 설정 창은 다음 창을 열어도 안 닫힘 → 맨 끝에 · 에디터 마우스가 카드 위에 있으면 설명 창이 찍힌다
- 시험 훅: `TestOpen("glass"|"loan"|…, bool)` · `TestCert` · `TestEnd` · `TestLotto` · `TestLottoWin(등-1, 9)` · `TestHire` · `TestHangar(탭, 배)` · `TestTip` · `TestBuyAsk` · `TestRadio(k, hold)` · `TestStockSide(면, 비율)` · `TestStockTf(0|1|2)` · `TestDlg(id)` · `TestDlgLine` · `TestDlgLog` · `TestDlgEnd` · `EventWarn` · `Anchor` · 정비고 `testZoom` · `testFocusK/Dx` · `testHoverK` · `TestLockedWithBlocker()` · `wipeAsk`
- 관문이 없는 저장에서 관문 찍기: 출동 중 잔해 하나를 `k=Big · sig=GateSig`로 바꾼다 · 판정 원은 `WorldToScreen` 좌표를 적어 PIL 로 그린다 (10-25 `scratchpad/gatehit`)
- 글자 잘림 검사 `ClipProbeTour.Run()` → `Builds/clip_probe.txt` (10-26부터 영어 화면에 그려진 한글도 「[한글]」로 같이 · 언어 고르기 줄은 뺌) · 번역 빠짐 `tools/locmiss.py` · 줄표 검사 스크립트는 10-22 루프 기록

- 봇 첫 회사 판별 기록: `DBG=first dotnet pacing.dll <씨앗>` → `FIRST` 줄(판 · 분 · 판초 · 벌이 · 돈 · 청구서 · 금액 · 기한 · 산 칸 · 살 칸 · 최저가) · 11-01

### 🤖 GPT (Codex CLI · 10-25)

- `codex` (npm 전역 · ChatGPT 로그인 · 기본 모델 gpt-6-astra · `image_generation` 켜짐). 부를 땐 `codex exec --skip-git-repo-check "…"` — 기본이 읽기 전용 · 사진은 `-i 파일` · 깊게는 `-c model_reasoning_effort=high` · 코드 검토는 `codex review`
- 역할: 영어 검수 · 큰 그림(스팀은 사장님 말씀 전까지 X) · 두 번째 눈. 파일 · PixelLab 은 Claude 만. 사용량 한도가 있다

## 도트 격자

카메라가 `pixRT`(모니터 높이 ÷ 정수 ≈ 540줄)에 그리고 OnGUI가 `ViewRect`에 키워 그린다. 마우스 ↔ 월드는 `ScreenToWorld` · `WorldToScreen`을 거친다. 시안 좌표는 1280×720(`TW(mx,my)`), HUD는 높이 600 기준(`RefH`).

## 🔴 반복해서 밟은 함정

1. 🔴 **줄 가운데에 `//` 주석을 넣지 말 것** — 뒤 코드를 삼킨다. 컴파일이 깨지면 그나마 낫고, **통과하면 몇 주씩 묻힌다** (10-31 관광 셔틀 · 레이저 태우는 점 · 벼랑 끝 금빛 3곳). 검사: `//` 뒤가 `대입;` 이나 `함수(…);` 로 끝나는 줄 grep.
2. **python 문자열 안의 `\n`** — C# 문자열에 실제 줄바꿈으로 들어가 깨진다. `chr(92)+'n'`로.
3. **모달 뒤 버튼** — OnGUI는 먼저 그린 버튼이 클릭을 가져간다. 모달이 뜨면 뒤를 `GUI.enabled=false`로 (뉴스 닫기가 뒤 전광판에 먹혀 다시 열렸다). 키는 Update 에서 읽으니 `GUI.enabled` 로 안 막힌다 → `hud.ModalUp`. 맨 나중에 그리는 설정창은 뒤를 그리는 동안 마우스 이벤트를 `Ignore` 로 숨겼다 되돌린다(10-31).
   OnGUI 안에서 시간을 줄이는 값은 `UiDt` 만 쓴다(10-31): 그릴 때 한 번 · 지금 체감을 지키려고 ×2. `Time.deltaTime` 을 직접 쓰면 마우스를 움직일수록 빨라진다. 이미 `Repaint` 로 막은 곳(복권 가루 · 키링 · 연습 판)과 Update 쪽 대사 시계는 그대로 둔다.
4. **시뮬이 조준점을 잠깐 바꾸면**(FireAt) 포구 위치 비교가 빗나간다 — 연출 쪽은 「지금 쏘는 무기」(`curW`)로 판단.
5. **구역 「다 찍기」 조건에 봇이 안 사는 칸이 들어가면** 봇이 끝나지 않는다 (906분).
6. PlayerPrefs 되돌리기를 빼먹으면 사장님 저장이 망가진다. 🔴 **`isPlaying=false` 한 틱 안에서 되돌리면 안 된다** — 게임이 꺼지면서 한 번 더 저장해 덮어쓴다(09-25). 플레이가 완전히 멈춘 뒤 되돌리고 `sweep.state == sweep.backup.state` 확인.
7. 🔴 **새 트리 칸은 `Nodes` 맨 뒤에만** — 저장은 칸 번호로 레벨을 든다. 09-24 밤 중간(106번)에 12칸을 끼웠다가 뒤 칸 12개가 밀렸다. `SweepState.layout`(지금 2)으로 밀린 저장(126 · 130칸)을 id 기준으로 옮겨 고쳤다.

8. 🔴 **트리 칸 자리(`Layout`)** — 단계가 여럿인 칸은 `dx`/`dy`가 0이면 Ⅰ·Ⅱ·Ⅲ이 한 자리에 쌓여 「같은 곳을 두 번 눌러야」 한다. 새 칸은 빈자리 확인 필수. 09-24 밤 붙인 28칸 중 26곳이 겹쳐 있었다 → 테스트 11 「트리 배치」가 잡는다.

9. 🔴 **이 프로젝트는 플레이 들어갈 때 도메인 재로드를 안 한다**(`EnterPlayModeOptions = DisableDomainReload`) — static 필드가 플레이 사이에 남는다. 코드로 만든 Sprite · Texture를 static에 담으면 플레이를 멈출 때 유니티가 지워 「지워진 Sprite」 오류가 난다 → `== null`이면 다시 만들고 `hideFlags = HideAndDontSave`. (09-26 `OrbitFxArt` 자석 · 얼음, 로그 1,200번 · 랙)
10. 🔴 **사장님 플레이 중에 스크립트를 고치면** 예전엔 유니티가 플레이 도중 다시 컴파일해 `tracks` 같은 배열이 날아가고 매 프레임 NullReference(로그 10만 8천 번 · 랙). 09-26 에디터 설정 「플레이 중 스크립트 변경」을 **플레이 끝난 뒤 컴파일**(`EditorPrefs ScriptCompilationDuringPlay = 1`)로 바꿨다. 되돌리기 = 0.
11. 🔴 **화면 밖에서 들어오는 것을 「화면을 벗어났다」로 지우지 말 것** — 호송대 뒤쪽이 첫 틱에 지워져 금고 5개 중 2개만 왔다(10-19 ~ 10-31). 나가는 방향일 때만 지운다.
12. 랙이 나면 먼저 `%LOCALAPPDATA%/Unity/Editor/Editor.log`에서 `(Filename: … Line: N)`을 줄별로 센다 — 매 프레임 오류가 가장 흔한 원인.

## 태그

#orbitsweeper #architecture #unity #tools
