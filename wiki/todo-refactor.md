# 코드 다듬기 (11-09~)

사장님 11-09 「코드 다듬기 · GPT랑 이야기하면서 · 루프걸고」. 루프가 이 파일을 읽고 위에서부터 처리한다.
원칙: **동작 그대로** (겉모습 · 숫자 · 규칙 · 난수 순서 안 바꿈) · 한 줄 코드 주석은 줄 끝 · 컴파일 확인 · 커밋 · 빌드/푸시 금지.
GPT(codex exec -s read-only)가 처음 목록을 짰다 (scratchpad gpt_refactor_a.txt). 큰 변경은 GPT 에게 diff 검토.

## 진행 중

## 할 것
1. Bay() 390줄 → 단계별로 나누기 · new int[nT] 재사용 (GPT 6, 중 · 정비고 전후 촬영)

## 보류 (안 함 · 이유)
- 주식 코드 덜어내기 (GPT 10) — 위험 높음 · NoStocks 는 스위치라 되살릴 수 있게 둔다 · 옛 저장 환불 경로
- 상점 카드 설명 캐시 (GPT 5) · 잔해 생성 버퍼 (GPT 8) — 효과 작고 결정성 위험 · 위 7개 끝나면 다시 본다

## 한 것
- 11-09 칸 이름 → 번호 찾기 `SweepSim.NodeAt(id)` 하나로 (FindIndex 7곳 · 안 쓰는 NodeIndex 삭제)
- 11-09 죽은 코드 — 빈 RingFx 와 부르는 곳 9곳 · 고리 세기 / 로또 추첨(return 뒤) / Fire2(부르는 곳 없음) / 정비고 안 그리는 범례 LegendKey / MgTick 안 쓰는 변수 → 경고 0 (GPT 3 + 컴파일 경고 둘)
- 11-09 효과음 화음 배열 6개를 static 으로 (시작 때 약 20만 번 생기던 배열) · 조종실 항로 목록 · 특성 칩 · 연료 표 · 뉴스 띠 목록 재사용 (GPT 2 · 9) — 조종실 전후 촬영 같음 (scratchpad ref/route_cmp.png)
- 11-09 계열 점수 — FillFamPoints(버퍼) · 칸 번호 → 계열 표 한 번만 (판 밖 FamT 가 부를 때마다 배열 + 사전 찾기) (GPT 1)
- 11-09 기본 집게 · 산탄선의 같은 범위 맞히기 묶음 → AreaHit (난수는 호출부 그대로) · GPT diff 검토 「OK」 (GPT 7)
- 11-09 줄바꿈 KWrap · AutoWrapK 의 같은 안쪽 반복 → WrapPara · AutoWrapK 캐시 키 튜플 (KWrapRich 는 태그 빼고 재는 방식이 달라 둠) — 칸 설명 셋 전후 글자 픽셀 차이 0 (GPT 4)
