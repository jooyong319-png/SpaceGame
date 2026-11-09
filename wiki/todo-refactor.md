# 코드 다듬기 (11-09~)

사장님 11-09 「코드 다듬기 · GPT랑 이야기하면서 · 루프걸고」. 루프가 이 파일을 읽고 위에서부터 처리한다.
원칙: **동작 그대로** (겉모습 · 숫자 · 규칙 · 난수 순서 안 바꿈) · 한 줄 코드 주석은 줄 끝 · 컴파일 확인 · 커밋 · 빌드/푸시 금지.
GPT(codex exec -s read-only)가 처음 목록을 짰다 (scratchpad gpt_refactor_a.txt). 큰 변경은 GPT 에게 diff 검토.

## 진행 중

## 할 것

## 보류 (안 함 · 이유)
- 봇 손 기록 사격 블록 두 벌 합치기 (GPT 도구-6) — 도구 안에서만 쓰여 득이 작고 난수 순서를 흔들 위험
- 무전 코칭 CoachOn=false (GPT6) — 「되살리려면 true」 스위치라 남김 · 튜토리얼 주석 · GUIContent 재사용(GPT6)은 효과 작아 넘어감
- 관문 붕괴 알림 두 벌 (GPT5-2) — 한쪽이 주식 공로주 길이라 지금 안 돎
- 주식 · 캐치 화면 할당 · 중복 (GPT4 CatchFx · StockFx) — 주식이 꺼져 지금 안 도는 길이라 득 없음
- 트리 Infinite() · BranchOpen() 늘 같은 값 (GPT3-1) — NoStocks 같은 기능 스위치 · pacing 도구 세 파일도 써서 부르는 곳 단순화는 득보다 손해
- 부품 표시 정보 중복 (GPT3-2) — 코어 · 소모품 분기 · 번역 시점이 얽혀 효과 대비 위험 · 다음 GPT 목록 때 다시 봄
- Bay() 390줄 나누기 (GPT 6) — 11-09 GPT 다시 물으니 스스로 「skip」: 지역 변수 20여 개 · ev.Use() 순서 · 그리기 순서가 얽혀 나누면 인자만 옮겨 다님. 칸 상태 배열 재사용만 함
- 주식 코드 덜어내기 (GPT 10) — 위험 높음 · NoStocks 는 스위치라 되살릴 수 있게 둔다 · 옛 저장 환불 경로
- 상점 카드 설명 캐시 (GPT 5) · 잔해 생성 버퍼 (GPT 8) — 효과 작고 결정성 위험 · 위 7개 끝나면 다시 본다

## 한 것
- 11-09 칸 이름 → 번호 찾기 `SweepSim.NodeAt(id)` 하나로 (FindIndex 7곳 · 안 쓰는 NodeIndex 삭제)
- 11-09 죽은 코드 — 빈 RingFx 와 부르는 곳 9곳 · 고리 세기 / 로또 추첨(return 뒤) / Fire2(부르는 곳 없음) / 정비고 안 그리는 범례 LegendKey / MgTick 안 쓰는 변수 → 경고 0 (GPT 3 + 컴파일 경고 둘)
- 11-09 효과음 화음 배열 6개를 static 으로 (시작 때 약 20만 번 생기던 배열) · 조종실 항로 목록 · 특성 칩 · 연료 표 · 뉴스 띠 목록 재사용 (GPT 2 · 9) — 조종실 전후 촬영 같음 (scratchpad ref/route_cmp.png)
- 11-09 계열 점수 — FillFamPoints(버퍼) · 칸 번호 → 계열 표 한 번만 (판 밖 FamT 가 부를 때마다 배열 + 사전 찾기) (GPT 1)
- 11-09 기본 집게 · 산탄선의 같은 범위 맞히기 묶음 → AreaHit (난수는 호출부 그대로) · GPT diff 검토 「OK」 (GPT 7)
- 11-09 줄바꿈 KWrap · AutoWrapK 의 같은 안쪽 반복 → WrapPara · AutoWrapK 캐시 키 튜플 (KWrapRich 는 태그 빼고 재는 방식이 달라 둠) — 칸 설명 셋 전후 글자 픽셀 차이 0 (GPT 4)
- 11-09 정비고 칸 상태 배열(st) 재사용 — 정비고 전후 촬영 차이는 같은 코드 두 번 찍은 깜빡임 차이와 같은 크기
- 11-09 GPT 두 번째 목록 — 안 쓰는 Beam() · CanPayNow · LoanMax · 늘 참인 ShopUnlocked 검사 삭제 / 코드와 안 맞던 주석 고침(사건 6~9 · 13~16초, 연쇄 100 · 250 · 500 고비 1.1초, 대출 배수 · 3번 한도) (GPT2-1 · 2 · 6 · 7 · 8)
- 11-09 포구 위치 식 5곳 → MuzzleNow · 서명 입력 두 벌 → SignInput / SignInk · 「승인」 도장 두 벌 → ApprovalStamp (GPT2-3 · 4 · 5) — GPT diff 검토 OK · 도장은 서명을 그어야 떠서 촬영 못 함(빌드에서 대출 · 첫 계약 서명 때 확인)
- 11-09 (GPT 한도 걸려 혼자) 저장소 전체(도구 포함)에서 한 번만 나오는 함수 23개 삭제 — 옛 경력 구매 · 무기 장착 · 수동 블랙홀(10-20 은퇴) · 조종실 판 · 경고 줄무늬 · 무기 바 · 로또 알림 · 증권 단추 · 스킬 칸 · 「으로」 조사 등 (154줄) + 따라 고아가 된 필드 6개 · 테스트 훅 · 저장 필드 · 번역 점검 LeftKorean 은 남김 · pacing 빌드 오류 0
- 11-09 한 번만 나오는 필드 · 속성 20개 삭제 (옛 색 · 이름 배열 WeaponName · BranchNames · FormNames · TraitDesc · 옛 계산 속성 HoleCd · Seg · TotalLv · BankruptKeys 등) · 번역 점검 TrackedCount · 언어 저장 Saved · 저장 필드는 남김 · 경고 0 · pacing OK
- 11-09 위에서 지운 것만 부르던 둘째 줄 — 판 중 옛 증권 창 StockWin(92줄) · 계열 줄 FamRow · CareerCost · recLbl · 다시 검색해 더 없음
- 11-09 GPT 세 번째 목록 — 대사 글자 한 칸씩 보이기 결과 기억(같은 글자 수면 다시 안 만듦) · 기록/건너뛰기 단추 임시 배열 없앰 · 사건 표적 주석을 그림에 맞춤 (GPT3-4 · 5 · 6) — 대사 창 전후 픽셀 차이 0
- 11-09 GPT 네 번째 목록 — 효과 조각 꾸미기 두 벌 → SetupFx · 5번 포구 배열 static · 조종실 안내 줄은 보일 때만 글을 만든다 (GPT4) · 조종실 전후 픽셀 차이 0 · OrbitMusic 은 GPT 도 깨끗하다고 함
- 11-09 GPT 다섯 번째 — 연쇄 처리 두 벌(연습 판 · 실제 판) → ChainTick (GPT 검토 OK) · 코드와 안 맞던 주석 셋(블랙박스 조건 · 관문 체력 × 60/× 6 · 부품 등급 배수) 고침 (GPT5-1 · 3 · 4 · 5) · 「켜짐 키에도 배수가 곱해진다」는 > 0 으로만 봐서 동작 같음
- 11-09 GPT 여섯 번째 — 격납고 배 가게 HangarShips(66줄, 11-08 배 없앤 뒤 안 열림) + 딸린 ShipStat · HangarHintWrap 삭제 · 보급품 비교 줄 l2k 를 글자 크기 반복 밖으로 · 오프닝 안 쓰던 zo 와 주석 고침 · 경고 0
- 11-09 무전 코칭(출발 튜토리얼 · CoachOn=false) 코드째 삭제 + 그것만 쓰던 sim 연습 모드(Practice · PracticeTick) 삭제 (124줄) · 되살리려면 git c9ca3eb · 경고 0 · pacing OK
- 11-09 주식 코드째 덜어냄 (5단계 · 554cb99 · c8021f4 · 이번) — 화면 5파일 · 시세 엔진 · 레버리지 · 공로주 · 내부자 · 증권 튜토리얼 · 봇 cert 모드 · 약 1900줄. 남긴 것: 저장 형식(MarketState 등) · 종목/기사 데이터 · 옛 저장 환급(Market.LegacyRefund) · 주식 칸 8개 자리(Retired) · 출동 시작 Rnd(5,14) 한 번 · 1면 고르기(옛 저장). 봇 씨앗 3 · 7 · 11 결과 처음과 같음 · test 통과(옛 주식 환급 테스트 새로) · GPT 검토: 정상 저장 · 새 게임 OK, 비정상 저장만 원금 환급으로 다름
- 11-09 늘 켜진/꺼진 상수 접기 — 오프닝 B안 충격파(OpeningWave, 사장님이 A안 골라 꺼 둔 것) · AutoClaw · ShopUnlocked · FreeLottoAutoOpen · 봇 결과 같음
- 11-09 무한 칸(Infinite, 09-26 없앰) · 가지 열기(BranchOpen, 늘 참) 분기 삭제 — sim · 정비고 · pacing (가지 잠금 안내 글 BranchNeed 는 화면 그대로 두려고 남김) · 봇 결과 같음 · 정비고 설명 글자 전후 0
- 11-09 의뢰(ContractsOn, 09-26 없앰) 코드 삭제 — 의뢰 데이터 27개 · 다시 굴리기 · 진행도 · 정산 · 의뢰 카드 · 조종실 의뢰 줄. RollContract 는 「의뢰 없음」 한 줄로 남김(부르는 곳 그대로) · 저장 필드 contract · rerolled · lastContract 유지 · 봇 결과 같음
- 11-09 사장님 승인(GPT 평가 A) — 대사창 · 정비고 칸 설명 판 안쪽만 CRT 주사선 · RGB 줄 30% (ScreenOverlay.CalmHere) · 게임 화면 · 다른 HUD 세기 그대로 · 대사 글자 전후 사진으로 획 끊김 사라짐 확인 · B(첫 출동 전 정비고 설명 뒤로)는 사장님이 그대로 두기로
- 11-09 잔해 무리(FormationsOn, 11-07 B안으로 끔) 코드 삭제 — 무리 4종 · 주기 생성 · 행성별 forms · FormRoom/FormOver · formT · 봇 FORMROOM/FORMOVER. 호송대 사건은 Convoy() 로 떼어 그대로 · 출동 시작 Rnd() 한 번 · 호송대 각도 Rnd 한 번 보존 → 봇 결과 같음
- 11-09 블랙박스(NoBlackBox, 11-07 끔) 코드 삭제 — 붙이기 · 줍기 · 그림 · 색 · 신문 「특종 / 6」 분기 (Att.BBox 자리 · 특종 기사 데이터 · M.scoops · 특종 6개 결말은 옛 저장 때문에 남김) · 봇 결과 같음 → 꺼 둔 스위치 다섯 다 끝
- 11-09 에디터 · 봇 도구 (GPT 도구 검토) — pacing 경고 2개(안 쓰는 v · earn50) · 늘 false 인 hold 분기 · 안 쓰는 Left() · Worth 의 주식 칸 목록 · ClipProbeTour 의 증권 화면(flow 4) · stock 대사 검사 · 게임 안 죽은 대사 stock / tour2 / tour3 삭제 · pacing 경고 0 · 봇 결과 같음
