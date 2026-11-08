# 코드 다듬기 (11-09~)

사장님 11-09 「코드 다듬기 · GPT랑 이야기하면서 · 루프걸고」. 루프가 이 파일을 읽고 위에서부터 처리한다.
원칙: **동작 그대로** (겉모습 · 숫자 · 규칙 · 난수 순서 안 바꿈) · 한 줄 코드 주석은 줄 끝 · 컴파일 확인 · 커밋 · 빌드/푸시 금지.
GPT(codex exec -s read-only)가 처음 목록을 짰다 (scratchpad gpt_refactor_a.txt). 큰 변경은 GPT 에게 diff 검토.

## 진행 중

## 할 것
1. OrbitSfx — Arp(t, new[]{…}) 가 샘플마다 배열 생성 → static readonly (GPT 2, 낮음 · PCM 일치 확인)
2. HUD 작은 임시 리스트 — Console 항로 목록 · Run 특성 칩 · News 최근 목록 → 버퍼 재사용 (GPT 9, 낮음)
3. FamPoints() 매번 배열 + 전체 순회 → 버퍼 채우기 (GPT 1, 중 · ProcTxt 임시 레벨 때문에 프레임 캐시 금지)
4. 기본 범위 공격 · 산탄 공격 Hit 묶음 중복 → 공통 함수 (GPT 7, 중 · 난수는 호출부 · list.Count 조건 보존)
5. 줄바꿈 세 벌 (HudUtil 두 곳 + Bay) → 공통 줄 조립 · AutoWrapK 키 할당 (GPT 4, 중 · 한/영 문자열 일치)
6. Bay() 390줄 → 단계별로 나누기 · new int[nT] 재사용 (GPT 6, 중 · 정비고 전후 촬영)

## 보류 (안 함 · 이유)
- 주식 코드 덜어내기 (GPT 10) — 위험 높음 · NoStocks 는 스위치라 되살릴 수 있게 둔다 · 옛 저장 환불 경로
- 상점 카드 설명 캐시 (GPT 5) · 잔해 생성 버퍼 (GPT 8) — 효과 작고 결정성 위험 · 위 7개 끝나면 다시 본다

## 한 것
- 11-09 칸 이름 → 번호 찾기 `SweepSim.NodeAt(id)` 하나로 (FindIndex 7곳 · 안 쓰는 NodeIndex 삭제)
- 11-09 죽은 코드 — 빈 RingFx 와 부르는 곳 9곳 · 고리 세기 / 로또 추첨(return 뒤) / Fire2(부르는 곳 없음) / 정비고 안 그리는 범례 LegendKey / MgTick 안 쓰는 변수 → 경고 0 (GPT 3 + 컴파일 경고 둘)
