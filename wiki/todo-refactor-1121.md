# 리팩토링 루프 (11-21 사장님 「클로드 토큰 팍팍 쓸 만한 업무 · 리팩토링 · 쭉 해 · 루프 짧게」)

## 규칙
- 🔴 동작은 하나도 안 바뀐다: 단계마다 기준 봇 결과(scratchpad/refbase)와 숫자까지 똑같아야 통과
- 단계마다: tools/pacing 빌드 · test 4 · gear-test · realsave 3개 · 기준 비교(scripts: scratchpad/refbase/check.sh) · 유니티 컴파일 · 잘림 검사 → 커밋
- Claude 에이전트 1~2개 · 파일 겹침 금지 · 끝난 단계마다 GPT(gpt-6-sol, read-only) 두 번째 눈
- C# 주석은 줄 끝에만 · Loc.Reset 금지 · 빌드 · 푸시 금지 · PM 은 이미지 직접 Read 금지
- 옛 저장 변환에 필요한 id · 필드는 지우지 말 것 (변환 표로만 남김)

## 할 것
1. 죽은 코드: (a) Sim — 장비로 옮긴 스킬 무기 · 형태 노드 · 옛 청구서 15장 흔적 · 은퇴 부품 · 안 쓰는 상수/함수 (b) HUD — 옛 트리 SweepHudBay · 안 쓰는 화면 함수 · 청구서 글
1c. 옛 규칙 분기(GearEnabled=false · S.gearV<=0 · 옛 부품 가게 · OfferOdds/GateOdds · 무기 노드 경로) 걷어내기: test 4 의 2~25절을 장비 규칙으로 옮겨 다시 쓴 뒤 지움 · 옛 저장 변환(realsave)이 쓰는 경로는 Legacy 로 모아 남김 · gear-seeds · realsave 는 SAME 유지
   + HUD formSuffix 죽은 분기
2. 큰 파일 기능별로 나누기 (SweepSim.Weapons.cs · SweepHudGear.cs 등 · 600줄 넘는 것)
3. 주석 정리: 날짜 이력 → 지금 규칙만 짧게 (이력은 git · 위키)
4. 중복: 봇(PacingPolicy)과 게임 판단 합치기 · 같은 계산 여러 곳
5. 남으면: 옛 증권 방 흔적(SweepHudUtil flow==4 · SweepHudDialogue tour:stock) · UxCapture 옛 트리 장면 + SweepHudBay userZ/pan/testZoom 정리 · 궤도일보 띠 영어에서 기사 한글 섞임(SweepHudNews.cs:27) · Test* 훅 11개 정리 · 이름 정리 · 경고 0 · 잘림 검사 · 테스트 보강

## 진행 중

## 한 것
- ✅ GPT 전체 최종 검토: 없음 (partial static 초기화 순서 · 옛 저장 변환 · 직렬화 · Resources 이름 이상 없음) · 루프 끝 (11-21 09:27)
- 버그 3건 da497e6 (둘째 회사 기한 · 보조 칸 옮기기 · NaN) · 기준 6형태(FORM 2~7)로 다시 뜸
- 5 시험 보강 test 27~29 · 도구 스크립트 종료 코드 · code-map.md d909006
- 4 화면 중복 11가지 fd89ddc (픽셀 0~0.04%) · GPT loc 재확인 → 1줄 되살림 cefe2ac
- 4 Sim · 봇 중복 합치기 (SAME · 봇 Expect/Growth · PayPlan 은 의도적으로 다르게 둠)
- 5 loc_en 852줄 정리 · 경고 0 · 잘림 0 (복원용 scratchpad/loc_removed.txt)
- 5 일부 (GPT): 궤도일보 속보 영어 버그(표시할 때 번역) · 옛 증권 방 · 빈 트리 장면 · Test 훅 11 · 잘림 0곳
- 3 Sim · 봇 주석 정리 (GPT): 주석 글자 −16% · 코드 동일 89/89(Claude 재검사) · 봇 동일
- 2 Sim 큰 파일 나누기 f03e5da (GPT): 무기 1086→23 · 데이터 862→8 · 봇 동일
- 1c 옛 규칙 분기 걷어냄 · Legacy.cs 로 변환 전용 모음 · 시험 장비 규칙으로 재작성 · SAME · 오류 0
- 3 화면 · Editor 주석 정리 (78파일 · 주석 글자 −12% · 코드 동일 82/82 · 사장님 인용 143)
- 2 화면 큰 파일 나누기 6e63720: 스킬 창 917→7 · 장비 751→9 · 게임 사건 678→4 (옮기기만 · 줄 누락 검사)
- GPT 1단계 검토: 큰 문제 없음 (일회용 촬영 메뉴 삭제 의도 · 옛 트리 촬영 장면 빈 것 → 5단계)
- 1 죽은 코드 a335230: Sim 약 75줄 · HUD/Editor 2356줄 · SAME · 오류 0 · 경고 0 · 잘림 1곳(궤도일보 한영 섞임 · 원래 버그 · 5단계)
