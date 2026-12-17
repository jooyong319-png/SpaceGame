# 궤도 청소부 · Orbit Sweeper

SalvageRun은 우주 잔해를 치우는 복제 청소부의 생방송을 다룬 게임이다. 출동에서 번 돈으로 함선을 강화하고 보스를 쓰러뜨려 지구부터 성간 공간까지 12개 항로를 연다.

**[위키 첫 화면](wiki/index.md)** · [게임 규칙과 보스 공략](wiki/game.md) · [최근 플레이 기록](wiki/playtests.md) · [확인할 문제](wiki/todo.md)

## 실행

1. Unity Hub에서 `game/`을 Unity 6000.3.22f1로 연다.
2. `Assets/Scenes/SampleScene.unity`를 열고 Play를 누른다. 씬 로드 후 `SweepGame.AutoBoot`이 게임을 시작한다.
3. 첫 함선을 확정한 뒤 조종실의 **함선 강화**에서 중앙 무료 코어를 장착한다. 이제 출동할 수 있다.

마우스 왼쪽 버튼을 누른 채 잔해를 조준한다. 목성에서 AUTO를 구매한 뒤 `A`로 켜고 끌 수 있다. 자동 조준 중에도 왼쪽 버튼을 누르면 직접 사격한다. 보스의 고유 패턴을 막을 때는 직접 조준해야 한다.

## 개발과 검수

- [기능별 코드 지도](wiki/code-map.md)에서 규칙과 표시를 담당하는 파일을 찾는다.
- [실행·저장·검사](wiki/architecture.md)에서 저장 경로와 Unity PlayMode 검사 방법을 확인한다.
- 저장소 루트에서 `dotnet run --project tools/pacing -c Release -- test 12`로 규칙과 완주를 검사한다. [구매·조준 방식별 결과](wiki/playtests.md#2026-12-15--보스-항로-고정과-밸런스-재검사)에서 달 보스와 후반 진행을 비교할 수 있다.
- [위키 관리 원칙](wiki/SCHEMA.md)과 [이전 문서 보관함](wiki/archive/README.md)은 현재 구현과 과거 기획을 구분할 때 사용한다.
