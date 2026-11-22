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
3. ✅ 균형 69106d6 (서리 119.9분 · 첫 파산 20% · 6종 ±10%) · 다듬기 ba18e92 (강화 옮기기 · 돌파 위력 유지 · 부품 이름 · 새 장비 포기 · 첫 주포 고르기 · 서리 16씨앗 124.5분 · 31%)
4. ✅ 유니티 HUD ccfe11f (보관함 · 강화 · 돌파 · 재련 · 합성 · 보급 상자 · 새 장비 · 셋 중 하나)
5. ✅ 최종 촬영 gear-1120-final 42장 점검 통과 (영어 작은 칸 이름 잘림만 남음)
6. ✅ 영어 검수 36줄 b548126 (luna 는 한글 PowerShell 깨짐으로 실패 → sol)
7. ✅ 보고 https://claude.ai/artifact/YZrauzyomvQTgqUfvivJVC (사진 원본 · 판단 필요 5개)
8. [진행 중] GPT: 영어 작은 칸 이름 잘림 · fx 빛 그림 연출에 붙이기 / 남으면: 진공 포 · 전자 채찍 아이콘 다시 · 연출 손맛 다듬기 · PixelLab 효과(합성 빛 · 강화 빛) · 봇 숫자 재확인

9. ✅ 넘침 · 외형: 잘림 402 → 0곳 · 외형 검토 2회 반영 · 강화 실패 = 불발 (9abc9f6 ~ 0f163b7) · 보고 v4
10. ✅ 주포 6종 측정 r4: 레이저 서리보다 10.4% 빠름 · 첫 파산 작살 44% vs 미사일 13% → 사장님 판단
11. [진행 중] 첫 30분 흐름 점검 (GPT 측정 · 읽기)

## 한 것
- 11-20 HUD 첫 판 (Claude opus · 미커밋): SweepHudGear.cs(보관함 · 카드 · 끌어다 놓기 · 분해 · 잠금 · 가득) · SweepHudGearForge.cs(강화 · 돌파 · 재련 · 합성 + 연출) · SweepHudGacha.cs(보급 상자 · 카드 깔기 · 새 장비 · 보조 칸 셋 중 하나 · 상인 방) · 스킬 창 왼쪽 판 = 「장비 ▸」 단추 · 아래 줄 「장비 ▸ ● 새것」 · 사진 Builds/ux-1114/gear-1120-before · after (UX_OUT=gear)
  - Sim API 빈 곳: 대기함 장비 버리기 없음 · 첫 출동 전 주포 고르기 화면 없음 · 부품 장비 이름(사출구 · 채집기 · 장신구)이 탭 이름(사출기 · 레이더 · 부적)과 다름 → 화면은 부품 원래 이름 · Parts.SlotName
- 11-20 오후: 첫 30분 다섯 가지 d7ca09d · 주포 6종 맞춤 d92083a · 실제 옛 저장 변환 0cf8ddb · a8e5a26 · 버그 3건 58ebf8f · 봇 첫 주포 규칙 2f2064c · 보고 https://claude.ai/artifact/YZrauzyomvQTgqUfvivJVC
