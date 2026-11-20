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
5. 남으면: 이름 정리 · 경고 0 · 잘림 검사 · 테스트 보강

## 진행 중
- 1a Sim 죽은 코드 ✅ (약 75줄 · SAME · 커밋 대기) · 1b HUD 진행 중

## 한 것
