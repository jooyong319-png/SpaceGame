# 장비 개편 루프 (11-20 사장님 「루프 걸고 쭉 · 오후 10시까지 사용량 다 쓰는 걸 목표로 · GPT 잘 활용」)

기준: wiki/plan-gear-1120.md · 시안 https://claude.ai/artifact/JCYv9yumxVzkhfcfcwMsQM (승인 · 「디자인만 좀 손보면 · 시안이라 어색한 부분 · 픽셀랩 얼마든지」)

## 규칙
- 제작은 GPT 먼저: `codex exec --skip-git-repo-check -s workspace-write -m gpt-6-sol -c model_reasoning_effort=high -C /c/Make_Game/SalvageRun - < 지시서` (nohup · 출력 scratchpad) · 문구/번역 `-m gpt-6-luna` · 막히면 gpt-6-astra (6.2 계열은 계정에서 안 됨) · GPT 한도면 Claude 에이전트
- Claude: 설계 · 지시서 · 검수 · 커밋 · 사진 확인은 sonnet(화면) / haiku(사용량) · PM 은 이미지 직접 Read 금지
- 사용량: 틱마다 캡처 → haiku 로 읽기 · Session 85%↑ 면 리셋까지 대기 · 주간은 오늘 22:00 리셋이라 그때까지 다 써도 됨
- 동시에 GPT 1 + Claude 에이전트 1~2 · 파일 겹침 금지
- 빌드 · 푸시 금지 (사장님이 말할 때만) · 커밋은 항목마다

## 할 것
1. ✅ 장비 Sim 커밋 9f432bc (GPT sol + Claude) · 서리 40씨앗 114.7분 · 파산 1/40
2. ✅ 그림 29장 커밋 (GPT 검수 3회) · 진공 포 · 전자 채찍 아이콘은 8번에서 다시
3. [진행 중] 균형 다시 (Claude opus · Sim/ · pacing): 첫 파산 20~30% · 레이저 ±10% · 전설 늦게 · 봇 보조 무기 강화
4. [진행 중 · Claude opus · GPT 6:26 뒤 보조] 유니티 HUD: 정비고 장비 탭(보관함 · 칸 · 비교 · 분해) · 강화 · 재련 · 합성 · 보급 상자(가게 자리) · 얻는 순간 · 연출 — GPT sol 에 지시서 · 그림 쓰기 · 시안보다 다듬기 · 튜토리얼 없이 직관
5. 촬영 전 · 후 (UxCapture 장면 추가) → sonnet 점검 → 고침 → 커밋
6. 영어 문구 검수(GPT luna) · 글자 잘림 검사
7. 보고 페이지(전후 사진 원본 크기 · 한 줄 하나) + 사장님 판단 필요한 것 정리
8. 남으면: 진공 포 · 전자 채찍 아이콘 다시 · 연출 손맛 다듬기 · PixelLab 효과(합성 빛 · 강화 빛) · 봇 숫자 재확인

## 한 것
- 11-20 HUD 첫 판 (Claude opus · 미커밋): SweepHudGear.cs(보관함 · 카드 · 끌어다 놓기 · 분해 · 잠금 · 가득) · SweepHudGearForge.cs(강화 · 돌파 · 재련 · 합성 + 연출) · SweepHudGacha.cs(보급 상자 · 카드 깔기 · 새 장비 · 보조 칸 셋 중 하나 · 상인 방) · 스킬 창 왼쪽 판 = 「장비 ▸」 단추 · 아래 줄 「장비 ▸ ● 새것」 · 사진 Builds/ux-1114/gear-1120-before · after (UX_OUT=gear)
  - Sim API 빈 곳: 대기함 장비 버리기 없음 · 첫 출동 전 주포 고르기 화면 없음 · 부품 장비 이름(사출구 · 채집기 · 장신구)이 탭 이름(사출기 · 레이더 · 부적)과 다름 → 화면은 부품 원래 이름 · Parts.SlotName
