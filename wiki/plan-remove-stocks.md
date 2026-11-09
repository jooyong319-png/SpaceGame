# 주식 코드 덜어내기 지도 (GPT · 11-09) — ✔ 11-09 끝 (1 기준선 · 2 554cb99 · 3 c8021f4 · 4+5 다음 커밋)

사장님 11-09 「꺼 둔 기능(주식 …) 코드 덜어내기」. GPT(codex read-only)가 짠 지도 — Claude 가 단계별로 따라가며 확인. 줄 번호는 11-09 c9ca3eb 기준.

파일은 수정하지 않았습니다. **시장 런타임은 제거할 수 있지만, 저장 DTO·옛 자산 환급·출동당 RNG 1회 소비·저장 배열 인덱스는 남겨야 합니다.** 또한 옛 저장의 1면 기사와 증권사 배지는 현재도 영향이 있어 예외 처리가 필요합니다.

아래 경로는 Scripts 기준이며, `H/`는 `Orbit/`, `S/`는 `Orbit/Sim/`, `P/`는 `../../../../tools/pacing/`입니다. 줄 번호는 현재 파일 기준입니다.

**1) 주식 전용 삭제 대상**

‘파일 전체 삭제’는 아래 2번의 외부 참조를 함께 정리한 뒤라는 뜻입니다.

| 파일:줄 | 삭제 대상 |
|---|---|
| `H/SweepHudStock.cs:12` | 파일의 모든 멤버: 시세 방, 차트, 주문, 시간봉, 지수, 색상·서식·차트 도우미, `TestStock*` |
| `H/SweepHudStockFx.cs:13` | 모든 멤버: 거래 동전·문구, 행 효과, 앵커, 보유주 보드·칩, 공로주 카드, `P1` 등 |
| `H/SweepHudCatchFx.cs:13` | 모든 멤버: `ct*`, `Catch*`, `StockSettled`, 차트·베팅 연출, 시험 API |
| `H/SweepHudShowdown.cs:10` | 모든 멤버: `mkCatch/mkCatchTotal/mkHold`, `SdOn`, 주문·결과·입력 차단, 시험 API |
| `H/SweepHudCert.cs:13` | 모든 멤버: `cert*`, `Cert*`, `TestCert*` |
| `S/SweepSim.Gate.cs:64` | `GateStock`, `AutoSellGifts`, `GiftSeq/GiftStock/GiftAmt`, `GiftShares`, `HireGift` |
| `S/SweepSim.Money.cs:63` | `StockOpen`, `StockBuyOpen`, `StockFee`, `StockDiv`, `LuckAt`, `MarketTick`, `StockBuy`, `StockSell` |
| `S/SweepSim.cs:190,260` | `StockListed`, `PlanetStockBonus` |
| `S/SimTypes.cs:95,103` | 런타임 `SweepRun.insiderN`, `gateStock/gateIdx/gateAmt/gateShares/gateName/gateRoute` |
| `H/SweepHudMoney.cs:454,525` | `hireFlyT/newStockBadge/hireGiftPos`, `HireFly`; 계약 자체는 유지 |
| `H/SweepHudRun.cs:417,435,438,456` | `stockOpen/overStock/StockRect`, 주식 속보 상태, `InsiderTip`, `NewsBanner` |
| `H/SweepHudConsole.cs:367` | `FocusInsider`, `InsiderFocus`와 전용 상태 |
| `H/SweepHudRepay.cs:119` | `LuckLine` — `UpHex` 잔여 참조도 제거 |
| `H/SweepHudUtil.cs:68` | `StockShort` |

다음은 **그대로 통째로 삭제하면 안 됩니다.**

- `S/Market.cs:13–35`: 저장 DTO 네 종류는 먼저 호환 파일로 이동.
- `S/Market.cs:41`: `Market` 런타임은 환급용 초기화·매도 계산을 분리한 뒤 삭제. `Defs`의 **종목 순서와 변동성**, `NewsBook`의 옛 1면 호환 데이터는 별도 보존 필요.
- `S/SweepSim.Showdown.cs:13–26`: `SdK/SdA/SdPnl` 계산을 환급 코드로 옮긴 뒤 파일 전체 삭제. 나머지 `Sd*`, `CatchBet*`는 제거 가능.
- `S/SweepSim.Money.cs:52–61,68`: `Mk/MakeMarket/CloseStocks`는 호환 분리 후 제거·대체. `StockNodes`는 폐기 ID 목록으로 유지.
- `S/SweepSim.Money.cs:296–308`, `H/SweepHudPopups.cs:61–94`, `H/SweepHudRun.cs:427`: 저장된 1면 처리 예외는 3번 참조.
- 삭제하는 Unity 스크립트의 짝 `.cs.meta`도 삭제 대상. **저장 클래스 `SweepMeta`와는 별개입니다.**

**2) 비주식 코드의 호출·참조 변경**

`[무주식]`은 현재 `NoStocks=true`가 선택하는 결과입니다.

| 파일:줄 | 구체적 변경 |
|---|---|
| `S/SweepSim.cs:49`; `S/SweepSim.Bills.cs:50` | `MakeMarket()` 제거. 옛 저장의 가격 보정·환급에 필요한 초기화만 호환 경로에 분리. 파산 후 새 시장 생성은 불필요 |
| `S/SweepSim.cs:185` | `[무주식] NoStocks && StockNodes.Contains(id)` → `StockNodes.Contains(id)` |
| `S/SweepSim.cs:259` | `ValMult`에서 `* PlanetStockBonus` 제거. 생성자 `:68`의 폐기 노드 레벨 0 처리를 유지해야 동일 |
| `S/SweepSim.Gate.cs:77` | `[무주식] SignHire`: 기존 `hired` 검사·설정 후 `freeTix += 3; return true` |
| `S/SweepSim.Gate.cs:80–98` | `[무주식] GateBroken`: 공통 상태 변경 `:80–81`과 true 본문 `:84–88` 유지. `:90–98` 주식 보상 경로 삭제. **현금 보상으로 바꾸지 않음** |
| `S/SweepSim.Gate.cs:108` | `Mk.GameEvent` 분기 삭제. 행성 개통·일반 신문·`RollContract/Preview`는 유지 |
| `S/SweepSim.Run.cs:14` | `Mk.ArmNews(...)`를 같은 위치의 `Rnd(5,14);`로 대체 |
| `S/SweepSim.Run.cs:60` | `PublishFront`의 시장 발행만 제거. 옛 `frontPick` 소비·일반 신문 추가는 보존 |
| `S/SweepSim.Run.cs:552` | 운석 `Mk.GameEvent` 호출만 삭제 |
| `S/SweepSim.Weapons.cs:615–619` | `q_insider` 블록 전체 삭제 — 현재 RNG까지 도달하지 않음 |
| `S/SweepSim.Weapons.cs:753` | 관광객 분기 중 `Mk.GameEvent`만 삭제. 기존 관광객 상태·이벤트는 별개 |
| `S/SweepSim.Weapons.cs:878` | `q_front` 기사 추첨 분기 삭제 |
| `S/SweepSim.Money.cs:257` | `[무주식] case "fee0": case "div": return false;`로 고정 |
| `H/SweepGame.cs:94–95` | `CloseStocks(); Save()`를 무조건 실행하는 옛 자산 변환으로 대체. `:95`는 앞 변환이 `sdOn`을 해제하므로 현재 도달 불가; 삭제 |
| `H/SweepGame.cs:186,203–204`; `S/SweepSim.Money.cs:33` | 로그의 주식 매수·매도 칼럼은 `0` 두 개로 유지하면 기존 TSV 호환. `Spend.stockBuy/stockSell` 제거 가능 |
| `H/SweepGame.cs:265` | S키 증권 이동 분기 삭제 |
| `H/SweepGame.cs:279–292,357` | 시장 틱·돌려보기·레버리지 틱과 `CatchUpNow` 삭제 |
| `H/SweepGame.cs:378,388` | 입력 조건에서 `overStock` 항 제거 |

HUD 쪽은 다음을 함께 정리해야 컴파일 참조가 남지 않습니다.

| 파일:줄 | 구체적 변경 |
|---|---|
| `H/SweepHud.cs:23–24,61,197` | `certOpen`, `SdOn`에 의한 모달·입력 조건 제거 |
| `H/SweepHud.cs:70,151,169,191,202,205,210,214–215,223` | 증서 설정·키·창, `SdSwallow`, `MyStockChips`, `InsiderFocus`, `NewsBanner`, `StockFxOverlay/AnchorBox`, `GiftCard/HireFly`, `SdResult` 호출 제거. **`BuyFxDraw/Opening` 유지** |
| `H/SweepHudCockpit.cs:133–135` | `MyStockBoard` 제거. `InsiderTip` 높이 조건 제거. `LedNews`는 일반 신문이므로 유지; `FrontPick`은 옛 저장 예외 |
| `H/SweepHudConsole.cs:104` | 주식 매도 시 납부 가능 문구 분기 삭제 |
| `H/SweepHudConsole.cs:398–411` | 내부자 정보 표시 삭제. 1면 선택 표시·버튼은 옛 저장 호환으로 유지 |
| `H/SweepHudBay.cs:527` | `a_read` 구매 후 `FocusInsider` 분기 삭제 |
| `H/SweepHudMoney.cs:489,492–498,513` | `[무주식] giftN=1`, 계약 사은품 제목·공짜 복권 3장·복권 지급 안내만 유지; 주식 else 삭제 |
| `H/SweepHudMoney.cs:500`; `H/SweepHudOpening.cs:46` | `hireGiftPos` 대입 및 `!NoStocks` 비행 효과 분기 삭제 |
| `H/SweepHudRooms.cs:36` | `[무주식] if (to == 4) to = 3` 유지. 방 번호를 재배열하지 않음 |
| `H/SweepHudRooms.cs:38,70,81` | `sdResT` 초기화만 제거; `payHold` 유지. 증권 탭·방·가이드 삭제 |
| `H/SweepHudResult.cs:46,110–123` | 증서 대기와 공로주 보상 띠 삭제 |
| `H/SweepHudResult.cs:165,225` | `[무주식] "다음 ▸"` 고정; `StockOpen` 조기 이동 삭제하고 기존 후속 경로 유지 |
| `H/SweepHudPayHold.cs:13,38` | `certOpen`, `mkCatch`, `CatchAsking`, `SdOn` 조건만 제거 |
| `H/SweepHudRun.cs:67,276–278,282,339` | 증권 창·칩·앵커 회피와 상태 초기화 제거. `:282`는 `nRight > vw-8` 검사 유지 |
| `H/SweepHudRun.cs:198` | `AnchorOn` 삼항식 → `y=102` |
| `H/SweepHudRun.cs:308,419` | **`Lcd` 유지** — 일반 런 HUD에서도 사용 |
| `H/SweepHudDialogue.cs:232,251` | `certOpen` 조건 제거 |
| `H/SweepHudDialogue.cs:248` | `StockDone=true`로 접기: bay 완료이면 chain 해제, 아니면 정비고 이동 |
| `H/SweepHudDialogue.cs:258,262` | `StockOpen`으로 막힌 투어 시작·증권 튜토리얼 삭제 |
| `H/SweepHudDialogue.cs:46,234,263` | stock 대사·stock 투어 상태/후속 분기 정리. bay 및 일반 대화 유지 |
| `H/SweepHudTutorial.cs:15,18,23–32` | 주식용 튜토리얼 사각형, `SharesSum`, stock 단계 삭제 |
| `H/SweepHudTutorial.cs:42,54–59,62–63` | `[무주식] 오른쪽 탭 안내, `StockDone=true`, `TutEnd`의 **else: chain 해제→조종실**, bay 미완료 시 정비고만 유지 |
| `H/SweepHudTutorial.cs:50,70,74,90–91,147` | stock 전용 플래그 기록·분기 정리, 방 판정은 bay=3. 기존 저장 flags는 보존 |
| `H/SweepBotWatch.cs:120,124` | 증서 닫기 제거; stock 전용 튜토리얼 플래그 주입 정리 |

**3) 저장 호환: 정확히 남길 것**

**저장 DTO는 런타임과 분리해 이름·타입·기본값을 유지하는 것이 안전합니다.**

- `S/SimTypes.cs:37`: `front1=-1`, `front2=-1`, `frontPick=-1`.
- `:48`: `sdOn`, `sdStock`, `sdLev`, `sdLast`, `sdSide`, `sdCatch`, `sdP0`, `sdStake`, `sdSpeed`, `sdLastPay`, `sdClock`, `sdCandleT`, `sdCandles`.
- `:55`: `SweepState.market`.
- `S/Market.cs:13–35`의 직렬화 클래스와 필드:
  - `StockCandle`: `o,h,l,c`
  - `StockState`: `price,shares,cost,co,ch,cl,push,pushLeft,hist`
  - `MarketNews`: `head,body,dir,rumor,t`
  - `MarketState`: `st,news,candleT,newsT,clock,seed,sel,takeProfit,stopLoss,nextNews,nextNewsT`
- 실제 환급 필수 입력은 `market.st[].price/shares`, `sdOn/sdStock/sdSide/sdP0/sdStake`; `cost`와 상태 플래그는 정산 후 정리에 사용합니다. 나머지는 보수적인 왕복 저장 호환용입니다.
- `S/SimTypes.cs:36,43,51–53`: `version/layout/lv/hired/parts/shop/offer/startUp` 등 기존 저장 구조 유지.
- `S/SimTypes.cs:68–83`: `SweepMeta`는 통째로 유지. 특히 `credit/career/up/perm/flags/news`를 주식 관련 이름이 있다는 이유로 제거하지 않습니다.
- `SweepRun`의 공로주 필드는 저장 DTO가 아니므로 삭제 가능.
- `H/SweepGame.cs:173–175`의 `FromJsonOverwrite` 로드 구조 유지.

**환급은 다음 순서·반올림을 그대로 보존합니다.**

1. 기존 `Market` 초기화의 저장 보정 후 가격 사용: `S/Market.cs:95–112`. 기존 보유주 가격은 유지되며, 부족한 종목을 뒤에 추가합니다. `st.Count>10`이면 현재는 전부 초기화하므로 이 정책 변경도 별도 변경으로 취급해야 합니다.
2. 레버리지 먼저 정산: `S/SweepSim.Money.cs:59`, `S/SweepSim.Showdown.cs:15,26`.
   ```csharp
   r = currentPrice / sdP0;
   if (sdSide < 0) r = 1 / r;
   pnl = sdStake * (r - 1) / (2 * Math.Max(0.005, legacyVol[sdStock]));
   cash += Math.Max(0, Math.Floor(sdStake + pnl));
   sdOn = false;
   sdCatch = false;
   ```
   종목 순서별 `legacyVol`은 `S/Market.cs:47–57`의  
   `0.016, 0.022, 0.032, 0.042, 0.034, 0.055, 0.085, 0.07, 0.05, 0.075`.
3. `sdLast=0` 유지: `S/SweepSim.Money.cs:60`.
4. 보유량 양수인 **각 종목마다** `cash += Floor(shares*price)`; 수수료 0. `shares=cost=0`: `S/SweepSim.Money.cs:61`, `S/Market.cs:247–254`. **합산 후 Floor로 바꾸면 안 됩니다.**
5. `H/SweepGame.cs:94`처럼 저장. 재로드 시 이중 환급되지 않아야 합니다. 현재 생성자 자체에는 `CloseStocks`가 없으므로, 이를 생성자로 옮기면 직접 생성하는 도구의 동작도 달라집니다.

**배열·옛 아이템 보존**

- `S/SweepSim.Data.cs:96–100,144,146,178`: 주식 노드 8개의 **슬롯·ID를 남기고 영구 Retired 처리**. 배열에서 빼면 `S.lv` 인덱스가 밀립니다.
- `S/SweepSim.cs:34–68`: 버전·레이아웃 변환과 폐기 레벨 0 처리 유지. **현재 주식 스킬 구매비 환불은 없습니다. 새 환불을 추가하면 경제가 달라집니다.**
- `S/SweepSim.Data.cs:393–397,440,442,486`의 TreeSpot은 폐기 노드 전용 정리 후보. `:494`의 `IconOrder`는 시트 인덱스를 밀지 않도록 슬롯 유지.
- `S/Parts.cs:113`: 증권사 배지 슬롯 및 효과 데이터 유지. `:26,59–60,158–159`의 처리·설명도 옛 배지 호환용으로 유지.
- `S/SweepSim.Builds.cs:37–38,55,67–68`: 노드/부품 계열 매핑 유지. **옛 배지는 경영 점수 +1에 기여하므로 `fee0/div` 계열 매핑 삭제도 게임플레이 변경입니다.**
- `S/SweepSim.cs:31,33,51`의 기존 경력·폐기 선박 환급, `perm` 정리도 유지.

**옛 1면 저장 예외**

현재 `NoStocks`는 `front1/front2/frontPick`을 비우지 않습니다.

- `H/SweepHudCockpit.cs:133,135`, `H/SweepHudConsole.cs:405`, `H/SweepHudPopups.cs:63–94`, `H/SweepHudRadio.cs:56`: 옛 기사 선택·예고·창 위치가 지금도 동작합니다.
- `S/SweepSim.Run.cs:60` → `S/SweepSim.Money.cs:302–308`: 선택 기사를 소비하고 **일반 신문 `M.news`에도 추가**합니다.

따라서 옛 저장까지 동일하게 하려면 이 경로를 작은 legacy 기사 처리로 남기고, `Mk` 검사를 없애되 기사 표·문구·선택 상태·`AddNews`를 유지해야 합니다. 시장의 `Publish`만 제거할 수 있습니다. 여기서 사용하는 `SecName`도 legacy 도우미로 옮깁니다. 단순히 세 필드를 `-1`로 초기화하고 UI를 지우는 것은 동일 동작이 아닙니다.

**4) RNG 보존 지도**

| 위치 | 현재 실행 및 처리 |
|---|---|
| `S/SweepSim.Run.cs:14` | **필수 보존.** 정상 생성자는 `Mk`를 만들므로 `NoStocks=true`에서도 출동마다 `Rnd(5,14)` 1회 실행. 같은 가드 뒤·같은 위치에 `Rnd(5,14);`를 남김 |
| `S/SweepSim.cs:87–88` | 위 호출은 게임용 `rng.NextDouble()` 1회. 없애면 이후 주사위·배치·스폰·공격 RNG가 모두 이동 |
| `S/Market.cs:99,105,107,115,124` | 생성 시 별도 시장 RNG 생성, 부족한 종목의 초기 가격·차트 난수 소비. **게임용 RNG와 별개**. 봇 스트림 보존용 더미 호출은 불필요하지만, 옛 저장 환급에 보정 가격이 필요하면 해당 초기화 결과는 보존 |
| `S/Market.cs:112,147,149` | 생성/`ArmNews`에서 다음 뉴스 추첨 가능. 시장 전용 RNG이므로 시장 제거 후 게임 RNG로 대체하면 안 됨 |
| `S/SweepSim.Run.cs:552` → `S/Market.cs:157,164` | 운석 뉴스는 주식 OFF에서도 시장 RNG 소비: `Next(3)`, 대상별 `NextDouble`. 시장 제거 시 함께 삭제 가능 |
| `S/SweepSim.Run.cs:60` → `S/SweepSim.Money.cs:307` → `S/Market.cs:157,164` | 옛 `frontPick` 발행도 시장 RNG 소비. 일반 신문 효과만 보존하고 난수는 제거 가능 |
| `S/SweepSim.Weapons.cs:753` | 관광객 시장 뉴스도 같은 시장 RNG 경로. 정상 로드에서는 `q_tour`가 Retired여서 비활성 |
| `S/SweepSim.Weapons.cs:615,618,878` | `StockOpen=false` 단락 평가로 `Rnd()/rng.Next()` **미실행**. 더미 소비를 넣지 말 것 |

HUD의 `Random`은 Unity RNG입니다. `H/SweepHudStockFx.cs:26,59,103`, `H/SweepHudCatchFx.cs:324`는 현재 정상 무주식 흐름에서 효과가 시작되지 않아 보존할 소비가 없습니다. 비주식 연출 RNG는 그대로 둡니다.

**5) pacing 도구에서 깨지는 참조**

- `P/Tests.cs:172–177`: `MarketState/StockState`, `Market.Defs`, `new Market`, `mk.M` 기반 구시장 확장 테스트. DTO는 유지하고 테스트를 **보유주 현금화·롱/숏 환급·반올림·재로드 중복 방지** 검증으로 대체.
- `P/Program.cs:103`: `sim.Mk != null` 디버그 출력 제거.
- `P/Program.cs:108,110`: `gateStock/gateAmt` 출력 제거; 관문 상태·열쇠·공짜 복권 증가 확인으로 대체.
- `P/pacing.csproj:11`: `Sim/*.cs` 와일드카드 포함. 같은 폴더에 호환 파일을 두면 자동 포함됩니다.

**6) 권장 커밋 순서 — 안전 → 위험**

1. **보존 기준 확보:** 고정 seed 봇 결과, 계약·관문 복권 +3, 옛 보유주·롱/숏·배지·1면 저장 fixture 확보.
2. **무주식 분기 고정:** `NoStocks/StockOpen` 분기 접기, 노드 영구 폐기·부품 제외 유지. 시장은 아직 남김.
3. **HUD 제거:** 전용 HUD 5개와 외부 호출 삭제. 일반 신문·계약·복권·옛 1면 호환은 유지.
4. **저장 호환 분리:** DTO·가격 보정·환급·legacy 기사 데이터를 별도 파일로 이동. 같은 로드 시점과 저장 순서 유지; pacing 테스트 전환.
5. **시장 런타임 제거:** `Mk/Market/Showdown/MakeMarket` 제거, `StartRun` RNG 소비 보존, pacing 디버그 정리. Unity 컴파일·고정 seed 비교·옛 저장 왕복 검증.

정적 조사만 수행했으며 빌드·실행 검증은 하지 않았습니다.
