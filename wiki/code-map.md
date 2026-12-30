# 기능별 코드 지도

2026-12-30 · 규칙은 [[game]], 실행과 저장은 [[architecture]]를 본다. 아래 파일은 `game/Assets/_Project/Scripts/Orbit/` 기준이다. `Sim/`은 Unity를 참조하지 않는 규칙 폴더다.

## 플레이 흐름

| 바꾸거나 조사할 내용 | 먼저 읽을 파일 | 이어서 볼 곳 |
|---|---|---|
| 진행과 수집 기록, 채널별 복구 | `OrbitSaveStore.cs` | `Current`, `Open`, `Write`, `SweepGame.Load` |
| 자동 시작, 마우스와 키보드, 저장, 출동 로그 | `SweepGame.cs` | `AutoBoot`, `ReadAim`, `Load`, `Save`, `PlayLog` |
| 시작 화면과 함선 선택 | `SweepHudLobby.cs`, `SweepHudMainPick.cs` | `Sim/SweepSim.cs`의 `MainOpen`과 `PickMain` |
| 첫 출동 안내와 귀환 무전 | `DockLines.cs`, `SweepHudRadio.cs` | `BriefingDue`, `TickReturn`, `AdvanceRadio`, `NextPage`. `SweepHud.cs`에서 채팅 위에 무전 배경과 말풍선을 그린다. |
| 첫 출동 잠금과 무료 코어 | `SweepHudCore.cs`, `SweepHudCockpit.cs` | `SweepHud.cs`의 `Go`와 `CoreRequired` 조건 |
| 행성 선택과 보스 등장 | `SweepHudConsole.cs`, `SweepHudBossArrival.cs` | `Sim/SweepSim.Bills.cs`의 `SetOrbit`, `Sim/SweepSim.Gate.cs`의 `SpawnGate` |
| 출동 횟수와 정산 | `Sim/SweepSim.Run.cs`, `Sim/SweepSim.Settlement.cs` | `StartRun`, `EndRun`, `AdvanceGate`, `SweepHudResult.cs` |
| 첫 방송과 재복제, 함선 선택 | `SweepHudCast.cs`, `SweepHudClone.cs`, `SweepHudCloneFx.cs`, `SweepHudMainPick.cs` | `CastTick`, `CloneScene`, `ConfirmMainChoice`, `EnterCockpit` |
| 12개 관문 영상과 저장 | `Sim/SweepSim.Settlement.cs`, `SweepHudEpisodes.cs`, `SweepHudEpisodeArt.cs` | `pendingEpisode`, `TickEpisode`, `FinishEpisode`, `broadcast:gate:N` |
| 성간 관문 너머의 LIVE와 캡슐 | `DockLines.cs`의 `A25`, `SweepHudStandby.cs`의 `StandbyMonitor`, `LabView` | `SweepHudCockpit.cs`에서 대기실을 띄우고 `EndCredits`에서 같은 연구실을 다시 보여 준다. |
| 36초 귀환 출동 | `Sim/SweepSim.Homecoming.cs`의 `HomeClock`, `AdvanceHomeFlight`, `Sim/SweepSim.Settlement.cs`의 `FinishCleanup` | `SweepGameHomecoming.cs`, `SweepHudHomecoming.cs`, `RunSettlementTests.cs` |
| 방송 종료, 다음 청소부와 무한 궤도 | `SweepHudSignOff.cs`, `SweepHudEnding.cs`, `SweepHudNews.cs` | `awaitingSignOff`, `ConfirmSignOff`, `SignOff`, `StartNextShift`, `NextClone`, `EnterEndless` |
| 생방송 채팅, 뉴스, 언어 | `SweepHudChat.cs`, `SweepHudChatLines.cs`, `SweepHudChatView.cs`, `Sim/SweepSim.Bills.cs` | `LocBoot.cs`, `Sim/Loc.cs` |
| 저장 호환 | `Sim/SimTypes.cs`, `Sim/SweepSaveValidation.cs` | `Sim/SweepSim.cs` 생성자, `Sim/SweepSim.SkillRoutes.cs`의 지불 내역 복구 |

## 스킬 회로와 전투

| 범위 | 파일과 확인할 값 |
|---|---|
| 스킬 정의와 현재 사용 여부 | `Sim/SweepSim.Data.cs`의 정의를 읽고 `Sim/SweepSim.Progression.cs`, `Sim/SweepSim.ExpandedSkills.cs`, `Sim/SweepSim.RouteBranches.cs`의 구성·제외 처리까지 확인한다. |
| 공개와 구매 | `Sim/SweepSim.Research.cs`의 `ResearchZones` → `Sim/SweepSim.SkillRoutes.cs`의 `PreviousRouteStep` → `Sim/SweepSim.Tree.cs`의 `State`와 `BuyTile` 순서로 본다. 공통 칸의 구역은 `PurchaseZone`도 확인한다. |
| 가격과 환불 | `Sim/SweepSim.SkillPricing.cs`의 `TileCost`와 `Sim/SweepSim.SkillRoutes.cs`의 `RouteRefund`, `ResetSkillRoute`. 과거 지불액은 `S.skillPaid`에 저장한다. |
| 화면 배치와 설명 | `SweepHudRoutes.cs`의 `RouteBay`가 `SweepHudCircuit.cs`의 `DrawCircuitBoard`를 호출한다. `PlanetSkillLayout.cs`는 여기서 단계 정보를 공급한다. `SweepHudSkillPreview.cs`, `Sim/SweepSim.SkillDescriptions.cs`, `Sim/SweepSim.SkillStageDescriptions.cs`, `Sim/SweepSim.SkillReadout.cs`에서 미리보기와 문구를 확인한다. |
| AUTO 입력과 표적 우선순위 | `SweepGame.cs`의 `SyncAutoUnlock`과 `ReadAim` → `Sim/SweepSim.cs`의 `SetAutoInput` → `Sim/SweepAutoAim.cs`. 출동 중 AUTO 버튼과 중앙 표시는 `SweepHudRun.cs`의 `AutoSwitch`에서 확인한다. `auto_hazard`의 현재 기능은 금고 탐색이다. |
| 잔해와 수거 효과 | `Sim/SweepTraits.cs`, `Sim/SweepSim.Chains.cs`, `Sim/SweepSim.Weapons.cs`, `Sim/SweepSim.Nova.cs`. 화면은 `SweepGamePlanetTraits.cs`, `SweepGameNova.cs`, `SweepGameCombatFx.cs`로 이어진다. |
| 출동 HUD와 공격 피드백 | `SweepHudRun.cs`, `SweepHudPressure.cs`, `SweepGameDraw.cs`, `SweepGameEvents.cs`, `SweepGameAttackLighting.cs`, `SweepGameLaserLighting.cs`, `OrbitSfx.cs` |

## 각성, 장식과 무한 궤도

| 기능 | 규칙과 데이터 | 화면과 검증 |
|---|---|---|
| 블랙홀과 초신성 각성 | `Sim/SweepSim.Gravity.cs`, `Sim/SweepSim.Nova.cs`, `Sim/SweepSim.Run.cs`, `Sim/SweepSim.Weapons.cs` | `SweepGameGravity.cs`, `SweepGameNova.cs`, `GravityEvolutionTests.cs`, `NovaEvolutionTests.cs` |
| 조종석 장식과 테이프 | `Sim/SweepSim.Keepsakes.cs`의 `SettleTapes`, `EquipKeepsake`, `Sim/SweepSim.Progression.cs`의 `AutoFromBadge` | `SweepHudKeepsakes.cs`, `SweepHudKeepsakeArt.cs`, `KeepsakeTests.cs` |
| 무한 궤도와 5층 보스 | `Sim/SweepSim.Money.cs`의 `EnterEndless`, `SettleEndlessFloor`, `PrepareEndlessBoss`와 `Sim/SweepSim.Gate.cs`의 `LaunchOrbit` | `SweepHudNews.cs`, `SweepHudResult.cs`, `BossSignatureTests.cs` |
| 무한 궤도 종료와 정산 | `Sim/SweepSim.Money.cs`의 `CanExitEndless`, `ExitEndless`, `EndlessTapeReward` | `SweepHudConsole.cs`, `SweepHudSettings.cs` → `SweepHudEndlessExit.cs` → `SweepHudRecap.cs`, `SweepHudLobby.cs` |
| 층별 장식과 돌파 배지 | `Sim/SweepSim.Keepsakes.cs`의 `endlessFloor`, `BestClearedFloor`, `CheckKeepsakes`와 `Sim/SimTypes.cs`의 `FloorMilestone` | `SweepHudKeepsakes.cs`, `SweepHudResult.cs` · [[architecture#무한 궤도 기록과 정산|도달과 돌파 판정]] |
| 행성 외형 변경 | `SetEndlessLook` → `DisplayOrbit` | `SweepHudConsole.cs`의 `EndlessLookPanel`, `SweepHudWindow.cs`의 `NavigateTo`, `PlanetArt.cs`의 `MobiusGlobe` |
| 성운과 조명 | `SweepGameDraw.cs`에서 배경과 행성 외형을 분리한다. `SweepGameShapes.cs`와 `SweepGameBossFraming.cs`에서 은하를 배치한다. | `SweepGameFlightOptics.cs`, `Resources/vfx/FlightOptics.shader`, `Resources/vfx/OrbitSurface.shader` |

테스트 파일은 `game/Assets/_Project/Tests/`, 셰이더는 `game/Assets/_Project/Resources/vfx/`에서 찾는다.

## 보스 패턴

`Sim/SweepSim.BossPatterns.cs`의 `BossPatternAt`이 실제 순서를 정한다. `BossDeck`은 편성 목록이다. 상태는 대기 → 예고 → 대응 → 결과 순으로 흐른다. 등장 경고와 개별 패턴 예고는 별도로 처리한다.

| 대상 | 규칙 파일 | 화면 파일 |
|---|---|---|
| 본체 HP, 패턴 순서와 피격 | `Sim/SweepSim.Gate.cs`, `Sim/SweepSim.BossPatterns.cs` | `SweepHudBoss.cs`, `SweepGameBossPatterns.cs`, `SweepGameBossPresentation.cs`, `SweepGameBossFraming.cs`, `SweepGameBossImpact.cs` |
| 패턴 사이의 이동과 평타 | `Sim/SweepSim.BossPatrol.cs`의 `PatrolAttacks`, `PatrolPoint`와 `Sim/SweepSim.BossProjectiles.cs`의 `TickPatrolShot` | `SweepGameBossPatrol.cs`, `SweepGamePatrolArt.cs`, `SweepGamePatrolNose.cs` |
| 지구부터 천왕성까지 고유 표적 | `Sim/SweepSim.Signatures.cs` | `SweepGameSignatures.cs`, `SweepGameInnerBoss.cs`, `SweepGameGiantBoss.cs`, `SweepGameOreSeam.cs`, `SweepGameSignatureHull.cs` |
| 해왕성부터 성간 공간까지 고유 공격 | `Sim/SweepSim.Signatures.cs`, `Sim/SweepSim.FlightHazards.cs` | `SweepGameFlightHazards.cs`, `SweepGameNeptune.cs`, `SweepGameOort.cs`, `SweepGameSectorContact.cs`, `SweepGameSectorEmitters.cs` |
| 순간이동, 미사일, 복제체 | `Sim/SweepSim.BossProjectiles.cs`, `Sim/SweepSim.BossReplica.cs` | `SweepGameBossTeleport.cs`, `SweepGameBossProjectiles.cs`, `SweepGameBossReplica.cs` |
| 잔해 흡수와 중계기 | `Sim/SweepSim.BossPatterns.cs`, `Sim/SweepSim.BossRelays.cs` | `SweepGameBossAbsorb.cs`, `SweepGameBossAbsorbBurst.cs`, `SweepGameBossSignals.cs` |

**예시** · 광맥 끝에서 맞았는데 반응이 없다면 `CanCounterAt`과 `NextSeamPoint`가 같은 표적을 고르는지 확인하고 `TraceOre`에서 진행 순서를 본다. 피격 시 연료가 두 번 빠진다면 `BossDamagePlayer` 호출과 `Boss.impacted`를 추적한다. 별도 미사일이 여러 발 도달한 경우도 구분한다.

## 같이 볼 Unity 테스트

`game/Assets/_Project/Tests/` 아래에서 찾는다.

- **첫 진입과 저장** · `OrbitSaveAndInputTests.cs`, `RunSettlementTests.cs`
- **관문 영상과 송출 종료** · `BroadcastEpisodeTests.cs`에서 출동 구역별 예약, 실패와 재도전, 완주 전후 재접속, 이전 버전의 저장을 검사한다. 실제 관문 번호와 구역 순서가 달라 `OrbitOrder` 순위로 저장한다.
- **시청자 채팅** · `BroadcastChatTests.cs`에서 스킬 추천과 구매 분리, 달 분사구 양방향 추적, 17종 공략 문구, 채팅 설정, 대화 일시 정지와 복귀, 완주 기록 중복을 검사한다. `SweepHudChatView.cs`의 `DrawViewerAlert`가 현재 하트 카드를 화면에 띄우고 `StageChat`은 조종실에서만 채팅창을 옮긴다. `FilmFeed`는 첫 방송과 최종화의 녹화 대화를 담당한다.
- **성장과 갈래** · `ResearchDiscoveryTests.cs`, `SkillRouteTests.cs`, `SkillBranchTests.cs`, `ExpandedSkillTests.cs`
- **보스 체력 표시** · `BossMeterTests.cs`에서 최대 체력별 줄 수, 재도전, 연속 피격, 보호막, 회복과 10줄 경계를 확인한다.
- **자동 조준과 전투** · `OrbitAutoProgressionTests.cs`, `AutoThreatTests.cs`, `BossSignatureTests.cs`, `FlightPolishTests.cs`

[[index|위키 첫 화면]] · [[todo|확인할 문제]]
