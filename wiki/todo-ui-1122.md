# UI 크기 · 스킬 · 장비 정리 (11-22 사장님 · 18:10 이후 진행)

## 사장님 말씀
1. 「PC용인데 UI 가 너무 큼」
2. 장비 칸도 인벤토리처럼 1페이지로 끝내기
3. 스킬 화면 「다른 행성에서 열림」 줄 빼기
4. 스킬 화면 왼쪽 장비(현재 빌드) 빼기
5. 시작할 때 스킬트리 켜지는 연출(SweepHudOpening.cs) — 스킬 화면이 카드 격자로 바뀌었으니 필요 없음 → 빼기
6. 스킬트리를 트리 구조로 (카드 격자는 너무 찍기 힘듦) — 시안 먼저

## 지금까지
- SweepHud.RefH const → public static (600 그대로 · 동작 같음) · UxCapture 가 UX_REFH 환경 변수로 바꿔 찍음
- 600 vs 720 촬영: Builds/ux-1114/size600 · size720 (기본 10장)
- 판독(sonnet): 큰 깨짐 없음 · 조종실 아래 1/6 · 결산 아래 1/3 빔(위 정렬) · 오른쪽 위 톱니 · 모서리 HUD 는 가장자리에 붙어 간격 벌어짐 · 작은 라벨 더 작아짐 · 정비고 · 상점은 720 이 확실히 나음(대사창에 가려졌던 것 보임) · 고 영감 그림이 아래 요소 가림(공통)
- 카드 부모 관계 뽑기: scratchpad/treemock/ex.py (Nodes.par → 카드 부모)

## 할 일 순서
- [ ] RefH 720(또는 680) + 아래 비는 화면(조종실 · 결산) 세로 가운데/아래 맞춤 · 작은 라벨 최소 크기
- [ ] 3 · 4 · 5 (작음 · 바로)
- [x] 2 장비 보관함 1페이지 (11-22 탭 7개 없앰 · 왼쪽 끼는 칸 9 · 보관함 10×10 = 100칸 스크롤 없음 · 보관함 가득도 10×10 · 사진 Builds/ux-1114/gear-1122b · 미커밋)
- [x] 3 · 4 · 5 끝 (d9282cb · 전후 https://claude.ai/artifact/RXNZfybMUoPTgvmWNriCDw)
- [ ] 6 트리 시안 https://claude.ai/artifact/CuUEHKZZ5kwd99G5wFARna → 사장님 「적용 ㄱ」(11-22) · 심화 묶음은 탭 끝 칸 하나(추천안) · 에이전트 진행 중 (SweepHudSkills*.cs 만)
- [x] 1 · 6 끝 (7f925ef) · RefH 720 · Cy0/PushY · 스킬 트리 SweepHudSkillsTree.cs · 전후 https://claude.ai/artifact/CXLhJSMtTxtLFSTCV5Jqjr
- [ ] 판단 대기: 강화 · 재련 · 합성 고르는 격자도 1페이지로? · 격납고 화면 촬영 안 됨(컴파일 · 잘림만)
