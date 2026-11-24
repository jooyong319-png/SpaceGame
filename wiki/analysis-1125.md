# 지금 상태 분석 (11-25) — 10-02 되돌림 기준 · 주식 · 로또 걷어내기 전

기준 커밋 3eaa95d5 (= game/Assets · tools 가 3c792a1c, 10-02 23:03). 그 뒤 작업은 태그 gear-era-1124.
wiki 의 다른 문서 대부분은 이 코드보다 나중 일이라 지금 코드와 다르다(특히 code-map.md · plan-*-11xx).

## 1. 코드 크기
| 묶음 | 파일 | 줄 | 쓰임 |
|---|---|---|---|
| Scripts/Orbit (화면 · 게임) | 47 | 11,460 | 지금 게임 전부 (SweepGame 이 AfterSceneLoad 로 뜸) |
| Scripts/Orbit/Sim (규칙) | 12 | 약 3,300 | 순수 C# · tools/pacing 이 그대로 컴파일 |
| Scripts/Run · UI · Data · Meta · Core | 29 | 약 11,600 | 🗑 rev11~15 옛 그레이박스 · 시작점이 주석 처리돼 안 돎 · Orbit 은 ContentDefaults · MetaSave · PixelArt 만 조금 참조 |
| Editor · Tests | 9 | 약 2,400 | 촬영 · 잘림 검사 · 옛 SmokeTest |

## 2. 게임 뼈대
- 방 4개 좌우 밀기: 정비고(트리) · 가게(e_shop 사야) · 조종실 · **증권**(a_open 사야). SweepHudRooms.Rooms = {3,5,2,4}
- 출동 → 잔해 부수기 → 결산 → 청구서 12장(마지막 13.8조) · 기한 · 파산 → 경력 · 대출(연체 대신)
- 행성 12 · 관문 · 부품 칸 5 · 가게 · 궤도일보(뉴스) · 대사(윤 대리 무전)
- 스킬 트리 하나 134칸 (arm 43 · eco 28 · drone 16 · route 16 · claw 15 · bh 15 · hull 1). 은퇴는 e_quest 하나
- 공격은 클릭(수동) · AUTO 는 q_auto 칸
- 봇(tools/pacing): 시험 12절 통과 · bal 6 완납 134분 2/6 (11-25 한 번 잼 · 사장님 「봇 아직 필요 없음」)
- 🔑 **봇은 주식 · 로또를 안 쓴다** → 청구서 숫자는 주식 · 로또 없는 벌이로 맞춰져 있음. 걷어내도 봇 경제는 그대로

## 3. 주식이 닿는 곳
- 규칙: Sim/Market.cs(217 · 종목 Defs · 속보 NewsBook) · SweepSim.Money.cs(시장 시간 · 배당 · 자동 매도 · StockOpen · ★1면 조작) · SweepSim.cs(MakeMarket · PlanetStockBonus) · Bills.cs(파산 때 새 시장) · Run.cs(출동 중 속보 ArmNews · 운석 기사) · Weapons.cs(q_insider · q_front) · Gate.cs:76(관문 깨면 업종 속보)
- 저장: SimTypes `S.market` (MarketState)
- 스킬 9칸: a_open(증권 계좌, 부모 e_val) → a_auto → a_read → a_ins → a_big · q_insider(a_read 밑) · q_rage(a_big 밑) · q_front(e_tip 밑) · x_eco_route(e_tip 밑)
- 설명에 주가가 섞인 칸: q_meteor(연료공사 주가 ↓) · q_tour(관광 주가 ↑) — 효과 문구만 고치면 됨
- 부품: 증권사 배지(fee0 · div) Parts.cs:91
- 화면: SweepHudStock.cs(342 · 증권 방) · SweepHudStockFx.cs(246 · 체결 · 대박 연출 · 속보 앵커) · SweepHudRun.cs(출동 중 내 주식 칩 · S 키 시세 30곳) · SweepHudResult.cs(결산 종목 줄) · 조종실 시세판 · Dialogue("stock" 대사) · Ticker(궤도일보 흐르는 줄)
- 궤도일보: 1면 · 속보가 Market.NewsBook 을 씀 → 주식 빼면 뉴스는 게임 사건 기사만 남김(또는 같이 정리)

## 4. 로또가 닿는 곳 (두 가지)
- 즉석 복권(긁기): 출동마다 3장 + 2×l_more · 공짜 표 freeTix(황금 잔해 q_gold · 복권 묶음) · ScratchBuy/Claim
- 궤도 로또(번호 셋 · 추첨): 출동 3번마다 추첨 LottoDraw (Weapons.cs:802)
- 규칙: SweepSim.Money.cs 51곳 · 저장 SimTypes `scratchRun · scratchN · freeTix · lotto · lottoRound · lottoDrawAt · lottoLast*`
- 스킬 4칸: l_more(부모 e_val) → l_luck → l_free · l_jack
- 걸린 것: q_gold 황금 잔해 「공짜 복권 +1」 → 값 ×3 만 남기거나 다른 보상으로 · 부품/가게 「복권 묶음」
- 화면: SweepHudMoney.cs(긁기 Scratch · 로또 Lotto · 당첨 토스트) · 조종실 콘솔 복권 단추(SweepHudConsole.cs:285) · lottoOpen 이 키 입력을 막는 곳(Rooms.NavKeys 등)
- 시험: Tests.cs 「9. 복권 칸」 · 복권 묶음 → 같이 걷어냄

## 5. 걷어낼 때 지킬 것 (11-09 plan-remove-stocks.md 경험)
- 스킬 칸은 **배열에서 빼지 말고 Retired** (S.lv 인덱스가 밀림). TreeSpot · 아이콘 슬롯도 자리 유지
- 저장 필드는 남겨 두고 안 씀 (옛 저장 안 깨지게) · 부품 배지 슬롯도 Retired 식
- 증권 방이 빠지면 방 3개(정비고 · 가게 · 조종실) → Rooms · RoomX · NavKeys · 조종실 오른쪽 탭 단추 정리
- 삭제하는 .cs 의 .meta 도 같이
- 경제: 봇이 안 썼으니 청구서 숫자는 안 건드려도 됨. 다만 사장님 손 플레이에선 주식 · 로또 벌이가 빠지므로 체감은 해 보고 판단

## 6. 덤으로 보이는 것
- 옛 그레이박스 11,600줄(1절 🗑)은 안 돌고 있음 → 정리 후보 (Orbit 이 쓰는 3개만 확인 후)
- 경고 6건(안 쓰는 필드 lottoTab 등) — 로또 걷으면 일부 사라짐

## 7. ✔ 11-25 주식 · 로또 걷어냄 (자리 안 남김)
- 사장님 「은퇴로 숨기지 말고 그냥 걷어내 · 자리도 남겨두지 마 · 쓰면 새로 만든다」
- 스킬 14칸 삭제(주식 9 · 복권 4 · 관광 명소 — 효과가 주가뿐) → NodeCount 134 → 120 · IconOrder 는 그림 시트 순서라 "" 로 비움
- 저장 판 22 → 23 · 옛 판은 회사 진행만 새로(영구 강화 · 신용은 그대로) · 옛 칸 옮기기 코드 삭제
- 저장 필드 · Market.cs · 증권 방 · 출동 중 주식 창/칩 · 결산 종목 줄 · 조종실 시세판/증권 탭 · ★1면 조작 · 속보 띠/앵커 · 즉석 복권 · 궤도 로또 · 복권기 · 공짜 표 삭제
- 황금 잔해 = 값 ×3 만 · 가게 「복권 묶음」 삭제(cons_1 그림 빼고 뒤를 당김) · 부품 「증권사 배지」 삭제(part_19 빼고 20~26 → 19~25)
- 한 주임(증권) 그림 · 대사 삭제 · b7 케슬러 소문은 윤 대리가 말함 · 관광 셔틀 그림 삭제
- 방 3개: 정비고 · 가게 ← 조종실 (오른쪽 탭 없음)
- 시험 11절 통과 · 유니티 컴파일 오류 0
