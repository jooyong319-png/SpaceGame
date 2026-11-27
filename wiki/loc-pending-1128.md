# 11-28 영어 문구 대기

`loc_en.txt`는 대사 작업 중이므로 이 파일에 적용할 줄을 모은다. 아래 각 줄은 한국어 원문과 영어 번역을 탭으로 구분한다.

## 추가·교체할 것

```text
전격 구체	Electric Orb
공격 때 발동 — 구체 번개 수 · 피해 · 머무는 시간이 증가	Triggers on attack — increases the orb's zaps, damage, and linger time
전격 구체 강화	Electric Orb Upgrade
구체 번개 수 · 피해 · 머무는 시간이 증가	Increases the orb's zaps, damage, and linger time
장착 중 게이지가 차면 강화 발동	While equipped, triggers an empowered attack when the gauge fills
잔해 80개 파괴마다 운석 낙하 · 대폭발 — 궤도일보 1면	Every 80 debris destroyed, a meteor falls and causes a huge blast — front page of the Orbital Daily
가끔 금빛 잔해 출현 — 값 ×3	Golden debris occasionally appears — value ×3
공격 때 발동 — 서리 범위 · 어는 시간 · 빙쇄 전파가 증가	Triggers on attack — increases frost radius, freeze duration, and shatter spread
냉동 강화	Frost Upgrade
서리 범위 · 어는 시간 · 빙쇄 전파가 증가	Increases frost radius, freeze duration, and shatter spread
분열	Cluster Shell
공격 때 발동 — 포탄 파편 수 · 범위 · 관문 피해가 증가	Triggers on attack — increases shell fragments, area, and gate damage
분열 강화	Cluster Shell Upgrade
포탄 파편 수 · 범위 · 관문 피해가 증가	Increases shell fragments, area, and gate damage
교대 조준	Alternating Aim
두 포구가 다른 표적을 더 잘 찾음	Each barrel finds a different target more easily
쌍포 연사	Twin Barrage
교대 사격 간격 감소	Reduces the interval between alternating shots
교차 화력	Crossfire
두 번째 표적 피해 증가	Increases damage to the second target
✨ 각성 · 쌍포 폭주	✨ Awakening · Twin Barrage
일정 시간 양쪽 포구 동시 연사	Both barrels fire together for a short time
파동 범위	Wave Reach
충격 고리 반경 증가	Increases the shock ring radius
파동 잔향	Wave Echo
같은 잔해를 다시 타격	Hits the same debris again
관문 진동	Gate Resonance
관문 피해 증가	Increases gate damage
✨ 각성 · 파동 횡단	✨ Awakening · Wave Crossing
화면을 가로지르는 연속 충격 고리	Sends successive shock rings across the screen
쌍포선	Twin Ship
교대 포격	Alternating Fire
교대 사격	Alternating Shots
좌우 포구가 서로 다른 잔해를 번갈아 겨눔. 각성하면 양쪽이 동시에 연사	Left and right barrels alternate between different debris. Awakening makes both fire together
조준점 둘레 잔해를 추적하는 유도 미사일	Homing missiles track debris around the aim point
파동선	Wave Ship
충격 고리	Shock Ring
연속 타격	Repeated Hits
맞은 자리에서 타원 충격 고리가 넓어지며 주변 잔해를 연속 타격	An elliptical shock ring expands from the impact point and repeatedly hits nearby debris
조준점 가까운 잔해부터 꺾여 날아 다음 잔해로 이어 튀는 작살	A harpoon bends from the debris nearest your aim to the next target
쌍포 위력	Twin Power
두 포구의 한 발 피해 +1 (단계마다)	Damage per shot from either barrel +1 per level
교대 탐지	Alternating Targeting
서로 다른 잔해를 찾는 범위 증가	Increases range for finding different debris
쌍포 증폭	Twin Amplifier
쌍포 화력 +8% (단계마다)	Twin damage +8% per level
파동 위력	Wave Power
충격 고리 피해 +1 (단계마다)	Shock ring damage +1 per level
파동 반경	Wave Radius
충격 고리 최대 반경 증가	Increases maximum shock ring radius
파동 증폭	Wave Amplifier
파동 화력 +8% (단계마다)	Wave damage +8% per level
파동 횡단	Wave Crossing
쌍포 폭주	Twin Barrage
강화 	Upgrade 
```

격납고의 두 줄 설명에도 번역이 필요하다. 원문은 `SweepHudHangar.cs`의 `Loc.T` 두 조각으로 나뉘어 있어 줄바꿈과 태그를 유지해 적용한다.

```text
<size=10><color=#5a6475>트리의 주포 칸 셋은 배의 무기에 맞게 바뀐다.\n보조 무기는 어느 배든 사용할 수 있다.	<size=10><color=#5a6475>The three main weapon nodes change with your ship.\nAuxiliary weapons work on any ship.
```

## 지울 것

`loc_en.txt`에서 아래 한국어·영어 줄은 더 이상 사용하지 않는 배 또는 자석 무기의 표시다. 이외 삭제된 전용 칸 `ft_*`, `ff_*`, `fc_*`와 보조 무기의 옛 특화·3단계 줄도 같은 기준으로 정리한다.

```text
전격선	Tesla Ship
냉동선	Frost Ship
분열탄선	Cluster Ship
자석 펄스	Magnet Pulse
자석 펄스 강화	Magnet Pulse Upgrade
자석 펄스 각성	Magnet Pulse Awakening
자석 펄스 특화	Magnet Pulse Mastery
✦ 자석 펄스 3단계	✦ Magnet Pulse Tier 3
```

## 대사 고칠 것

지정된 대사 파일 `SweepHudDialogue.cs`, `SweepHudRadio.cs`에는 삭제한 배 이름이 발견되지 않았다. 저장소에서 `SweepHudTutorial.cs`, `ScreenOverlay.cs`는 찾지 못했다.
