# 궤도 청소부 이야기 대본 · 1118

## 집필 기준

| 항목 | 기준 |
|---|---|
| 범위 | 이야기·대사 제안서 1개, 코드와 번역 파일 적용 제외 |
| 근거 | `plan-level-1118.md` §4F·§2.1·§3, `timeline-1118-C.md`, `SweepHudDialogue.cs`, `SweepSim.Bills.cs`의 Stories, `loc_en.txt` |
| 보조 확인 | `SweepHudRadio.cs`의 납부 무전, `SweepSim.Gate.cs`의 관문 이름, Bills의 BillNews 연결 |
| 시간 | C의 실제 가운데값, 전투 시계와 출동마다 정비 22초 포함 |
| 우선순위 | 실제 조건과 C 시각 우선, 계획서의 20·118·123분은 고정 재생 시각으로 사용 금지 |
| 실측 결말 | 완납 106.89분, 청산 종료 109.39분, 청산 종료 10~90% 102.31~119.68분 |
| 표의 분 | 배치 기준값, 분 타이머 트리거 아님; 추정·미측정·편집 구간은 별도 표기 |
| 문장 | 대사 한 줄에 짧은 문장 하나, 종결은 모두 다 계열; 긴 줄표·이모지 제외 |
| UI | 명사형: `조각 10개`, `연료비 납부`, `주포 형태 개조 허가`, `청산 출동` |
| 뉴스 | 제목과 본문은 기사 문장 그대로 사용, UI 명사형 규칙 적용 제외 |
| 축하 | 문구 대신 끊어진 채권 사슬·열린 선박 명판·세 사람의 손 그림; 납부·소유 확인 대사는 사실 전달용 |
| 번역 | 각 행 한국어와 대응하는 영어 한 줄, 화자 접두어는 별도 열 기준; 실제 loc_en 삽입 시 `화자|한국어`와 `화자|영어`를 탭으로 연결 |
| ID | 기존 ID만 기존으로 표시, `st1118_`는 신규 제안 ID; S·H·G·X·N 번호는 이 문서의 장면 번호 |

원시 로그의 `gate:id` 숫자를 관문 이름 순번으로 간주하지 않는다. 관문 표는 실제 이름 배열의 항로 순서와 출발 행성으로 연결한다. C에는 관문 14개의 첫 등장 시각 요약이 없어 해당 행성 도착을 배치 기준으로만 사용한다.

## 1. 이야기 뼈대

폐업한 주식회사 궤도 청소부의 배와 할부 계약서를 새 사장이 넘겨받는다. 케슬러는 위성을 만들고, 빨리 부서지는 부품을 팔고, 그 잔해를 치울 배에 대출과 보험을 붙인다. 플레이어는 작은 조각부터 회수해 자기 배의 소유권을 되찾는다.

| 구간 | 회사·빚·케슬러 | 윤 대리 yoon | 고 영감 go | 서 기자 anc | 플레이 감정 |
|---|---|---|---|---|---|
| 0~20분 | 연료비부터 빠지는 할부 회사, 계열사 상표의 반복 | 사장 이름보다 청구 순서를 먼저 기억 | 작은 조각과 다음 정비 한 칸 안내 | 위성 수명 제보, 단정 대신 확인 | 답답하지만 이번 출동 목표는 명확 |
| 21.67~25.71분 | 궤도 사용료 납부 뒤 형태 개조 허가, 구매는 별도 | 처음으로 회사 이름을 기억 | 손에 맞는 주포 선택 안내 | 새 장비를 취재할 준비 | 빚을 내면 끝나는 일이 아니라 도구가 열리는 반전 |
| 26.07~48.62분 | 포격·채찍·기뢰와 회수 장치로 확장 | 6장 보험료 납부부터 대표님 호칭 | 장비에 쓸 몫을 남기는 동료 | 추심선 투기 영상 확인 | 같은 시간에 더 많은 일을 처리하는 회사 |
| 51.16~74.63분 | 발사·금융·보험의 같은 주소, 금고 속 담보 서류 | 내부 수익 구조를 조심스럽게 전달 | 고물에서 증거를 구분 | 조종사의 기록을 기사로 연결 | 채권자의 설명을 믿을 필요가 사라지는 구간 |
| 75.79~93.69분 | 내부 기록과 익명 증언, 남은 청구서 축소 | 상부 경고 전달 뒤 개인적 귀환 요청 | 발사 기록 칩 확보 | 취재 방해에도 확인된 사실 보도 | 채권자 통제에서 심리적으로 이탈, 채무 의무는 완납까지 유지 |
| 106.89분 전후 | 15장 납부와 대출 0을 함께 확인 | 소유권 이전 확인 | 처음부터 끝까지 고친 배의 동료 | 완납 기사, 철수 확정 과장 제외 | 내 회사와 내 배 |
| 106.89~109.39분 전후 | 청산 출동과 종료, 이후 무한 궤도는 선택 | 영업을 끝낸 개인으로 인사 | 마지막 정비 동행 | 청소율 기사와 후속 취재 | 자유로운 마무리 |
| 임의 시점 파산 | 해당 법인 종료, 경력으로 다음 회사 시작 | 같은 계약을 다시 내미는 창구 | 몸에 익은 조종은 남았다는 말 | 패배 조롱 대신 반복 구조 기록 | 강제 실패 없이 재도전 가능 |

고 영감을 0대 사장으로 확정하지 않는다. `s3`의 이전 사장은 기사 속 인물로만 남긴다. 파산하지 않은 플레이어에게 이전에 파산했다는 대사를 하지 않는다. 채권자 통제 이탈은 새 전투나 회사 강제 철수 기능의 추가를 뜻하지 않는다.

## 2. 시간표 위치별 본편 장면

한국어와 영어는 각 행 한 문장으로 대응한다. 화자 셋의 교환은 연속 행으로 구성한다. 같은 조건에서 무전과 긴 장면을 모두 반복하지 않는다.

| 장면 | 분(C) | 계기·재생 조건 | 화자 | 한국어 대사 | 영어 한 줄 | 기존 ID·처리 |
|---|---|---|---|---|---|---|
| S01 | 0.00 | 첫 회사 계약 | yoon | 케슬러 금융 윤 대리, 네 청소선 할부 담당이다. | I am Deputy Yoon from Kessler Finance, handling your ship installments. | `pro` 수정 |
| S02 | 0.00 | 계약 설명 다음 줄 | yoon | 청구서는 열다섯 장이고 대출로 빌린 돈은 따로 갚아야 한다. | There are fifteen bills, and any loans must be repaid separately. | `pro` 수정 |
| S03 | 0.37 | 지구 첫 도착 | go | 오늘은 작은 조각 열 개부터 주우면 된다. | Start with ten small scraps today. | 신규 `st1118_earth` |
| S04 | 6.49 | 청구서 1장 납부, 기한 무관 | yoon | 연료비는 끝났고 다음은 첫 할부금이다. | Fuel is paid for; the first installment comes next. | `b1` 수정 |
| S05 | 7.14 | 달 첫 도착 | go | 드론 두 대는 예약만 했고 아직은 네 손으로 벌 차례다. | Two drones are only reserved; for now, your own hands do the earning. | `voy2` 수정 |
| S06 | 7.79 | 월면 금고 첫 등장 | go | 이번엔 금고 하나에 조준을 모으면 된다. | This time, focus your aim on one vault. | 신규 `st1118_moon_vault` |
| S07 | 12.47 | 청구서 2장 납부 | yoon | 첫 할부금 다음은 궤도 사용료다. | The orbital access fee comes after your first installment. | `b2` 수정 |
| S08 | 13.88 | 화성 첫 도착 | go | 화성부터 궤도 포격을 살 수 있지만 주포 형태는 청구서 세 장 뒤다. | Mars opens Orbital Strike purchases, but main gun forms require three paid bills. | 신규 `st1118_mars` |
| S09 | 14.53 | 폭풍 속 탐사차 첫 등장 | anc | 저 탐사차에도 케슬러 발사 상표가 보입니다. | That rover bears the Kessler Launch label too. | 신규 `st1118_rover` |
| S10 | 21.67 | 화성 도달·청구서 3장 납부 모두 충족 | yoon | 궤도 사용료 납부로 주포 형태 개조가 허가됐다. | Payment of the orbital access fee has authorized main gun form modifications. | `b3` 수정 |
| S11 | 22.53 | 형태 실제 첫 구매, 모든 형태 공통 | go | 이제 네 손에 맞춘 주포로 벌 차례다. | Now earn your keep with a main gun fitted to your hands. | 신규 `st1118_form_buy` |
| S12 | 25.71 | 소행성대 첫 도착 | go | 전자 채찍도 열렸으니 보조 무기 자리를 살펴보면 된다. | Arc Whip is now available, so check your sub-weapon slots. | 신규 `st1118_belt` |
| S13 | 25.80 | 광맥 소행성 첫 등장 | anc | 광석에 붙은 담보 번호도 영상에 남겼습니다. | I have recorded the collateral number on the ore as well. | 신규 `st1118_ore` |
| S14 | 26.07 | 드론 실제 첫 구매 | go | 예약했던 드론이 왔으니 작은 조각부터 맡기면 된다. | The reserved drones are here; let them handle the small scraps first. | 신규 `st1118_drone_buy` |
| S15 | 26.07 이후, 발동 시각 별도 미집계 | 궤도 포격 첫 실제 피해 | go | 포격이 떨어진 자리에 일감이 한꺼번에 줄었다. | That strike cleared a whole patch of work at once. | 신규 `st1118_orb_proc` |
| S16 | 29.39 | 블랙홀 첫 공개 활성화 | go | 블랙홀이 열린 자리부터 지켜보면 된다. | Watch the spot where the black hole opened. | 신규 `st1118_blackhole` |
| S17 | 30.42 | 청구서 4장 납부 | anc | 케레스 광구의 담보권자도 케슬러 금융입니다. | Kessler Finance holds the collateral rights to the Ceres mines too. | `b4` 수정 |
| S18 | 31.10 이후, 발동 시각 별도 미집계 | 전자 채찍 첫 실제 피해 | go | 채찍이 닿은 무리 쪽으로 조준을 이어 가면 된다. | Keep aiming through the cluster touched by the whip. | 신규 `st1118_whip_proc` |
| S19 | 31.87 | 전탄 첫 발사, 처치 판정과 분리 | yoon | 전탄 발사에는 추가 연료가 들지 않는다. | Full Salvo costs no additional fuel. | 신규 `st1118_volley` |
| S20 | 35.96 | 케레스 첫 도착 | go | 케레스에 닿았으니 기뢰도 고를 수 있다. | Reaching Ceres lets you choose Mines too. | 신규 `st1118_ceres` |
| S21 | 35.98 | 보급 기지 첫 등장 | go | 저 보급 기지에서 연료부터 챙기면 된다. | Pick up fuel from that supply base first. | 신규 `st1118_supply` |
| S22 | 37.18 이후, 발동 시각 별도 미집계 | 기뢰 첫 실제 피해 | go | 기뢰가 터진 자리까지 네 일터가 넓어졌다. | Your worksite now reaches the spot where that mine burst. | 신규 `st1118_mine_proc` |
| S23 | 40.75 | 청구서 5장 납부 | yoon | 광구 임차료까지 받았으니 다음은 보험료다. | The mine lease is paid; insurance is next. | `RadioLines[5]` 수정 |
| S24 | 41.62 | 목성 첫 도착 | anc | 추심선이 잔해를 버리는 영상도 확보했습니다. | We have footage of a collection ship dumping debris too. | 신규 `st1118_jupiter`, `s1` 연결 |
| S25 | 41.92 | 첫 각성 구매 | go | 각성 장치는 달았으니 이제 게이지가 찰 차례다. | The awakening upgrade is fitted; now its gauge needs to fill. | 신규 `st1118_awake_buy` |
| S26 | 미측정 | 각성 첫 실제 발동 확인 후 | go | 방금 그 한 번이 네 주포의 각성이다. | That burst was your main gun awakening. | 신규 `st1118_awake_proc` |
| S27 | 48.05 | 청구서 6장 납부 | yoon | 대표님, 앞으로는 제가 그렇게 부르겠습니다. | From now on, I will address you as the company owner. | `b6` 수정 |
| S28 | 48.62 | 유로파 첫 도착 | anc | 얼음 속 금고에도 담보 번호가 남아 있습니다. | Even the vaults in the ice still carry collateral numbers. | 신규 `st1118_europa` |
| S29 | 51.16 | 청구서 7장 납부 | anc | 발사와 보험과 금융이 같은 건물에 있습니다. | Launch, Insurance and Finance all share one building. | 신규 `st1118_shared_address`, `s2` 연결 |
| S30 | 51.85 | 토성 첫 도착 | go | 고리까지 왔으니 네 장비가 맡을 일이 더 많아졌다. | At the rings, your equipment has more work to take on. | 신규 `st1118_saturn` |
| S31 | 55.69 | 청구서 8장 납부 | yoon | 저희 그룹은 쓰레기를 만들 때도 치울 때도 돈을 법니다. | Our group profits both from making debris and from clearing it. | `b8` 수정 |
| S32 | 56.37 | 타이탄 첫 도착 | go | 저 구름 안의 연료도 누군가의 청구서가 된다. | Even the fuel in that cloud becomes somebody's bill. | 신규 `st1118_titan` |
| S33 | 61.17 | 청구서 9장 납부 | yoon | 운송 면허료 납부를 확인했습니다. | Your transport license fee has been paid. | `RadioLines[9]` 수정 |
| S34 | 62.07 | 천왕성 첫 도착 | anc | 금고에 든 것은 돈보다 담보 서류가 많았습니다. | The vaults held more collateral papers than money. | 신규 `st1118_uranus`, `s4` 연결 |
| S35 | 62.36 | 청구서 10장 납부 | anc | 대표님 회사의 법인세 납부도 기사에 남깁니다. | Your company's tax payment will go into the paper too. | `b10` 수정, 한 주임 대사 대체 |
| S36 | 63.34 | 해왕성 첫 도착 | yoon | 이 거리에서도 계약을 지키고 계십니다. | You are keeping the contract even at this distance. | 신규 `st1118_neptune` |
| S37 | 70.41 | 청구서 11장 납부 | anc | 케슬러가 취재를 막아도 확인한 기록은 남깁니다. | Even if Kessler blocks us, we will preserve the verified records. | `b11` 수정 |
| S38 | 71.57 | 카이퍼 벨트 첫 도착 | anc | 회의록에는 쓰레기가 늘수록 대출도 는다고 적혀 있습니다. | The minutes say that more debris means more loans. | 신규 `st1118_kuiper`, `s5` 연결 |
| S39 | 74.63 | 청구서 12장 납부 | yoon | 조용히 갚으라는 상부의 말을 전달합니다. | I am passing on management's instruction to keep paying quietly. | `b12` 수정 |
| S40 | 75.79 | 오르트 구름 첫 도착 | anc | 추심선 선장도 회사의 투기 지시를 증언했습니다. | A collection ship captain has testified about the company's dumping orders too. | 신규 `st1118_oort`, `s6` 연결 |
| S41 | 81.45 | 청구서 13장 납부 | go | 발사 기록 칩은 찾았으니 공개 여부는 네가 정하면 된다. | I found the launch record chip; you decide whether to release it. | `b13` 수정 |
| S42 | 82.77 | 태양권 계면 첫 도착 | go | 여기까지 고친 배니 마지막까지 손을 놓지 않으면 된다. | You have kept this ship running this far; stay with it to the end. | 신규 `st1118_heliopause` |
| S43 | 82.89 | 압력 반전 첫 활성화 | go | 압력이 뒤집힌 지금이 전탄을 쓸 때다. | With pressure reversed, now is the time for Full Salvo. | 신규 `st1118_pressure`, 전탄 보유·충전 시만 |
| S44 | 92.33 | 청구서 14장 납부 | yoon | 대표님, 이번 귀환 요청은 제 개인적인 부탁입니다. | I am asking you to come back as a personal request. | `b14` 수정 |
| S45 | 93.69 | 성간 공간 첫 도착 | go | 이제 청구서 한 장과 남은 대출을 확인할 차례다. | Now check the last bill and any outstanding loan. | 신규 `st1118_interstellar` |
| S46 | 93.76 기준, 성공 미측정 | 심우주 교정 첫 성공 | go | 방금 맞춘 조준으로 마지막 일감을 정리하면 된다. | Use that calibrated aim to clear the last work. | 신규 `st1118_calibrated` |
| S47 | 106.89 기준 | 청구서 15장 납부, 대출이 남은 경우만 | yoon | 청구서는 끝났고 대출 잔액만 남았습니다. | All bills are paid; only the loan balance remains. | 신규 `st1118_loan_left` |
| S48 | 106.89 | 15장 납부·대출 0·캠페인 완료 모두 확인 | yoon | 청소선 소유자는 이제 주식회사 궤도 청소부입니다. | The salvage ship now belongs to Orbit Sweeper Inc. | `b15` 수정 |
| S49 | 완납 직후, 별도 미측정 | 완납 장면 다음 줄 | go | 이제 이 배가 잘되면 네 덕이다. | From now on, this ship's success is your doing. | 신규 `st1118_owned` |
| S50 | 완납 뒤~109.39 이전 | 청산 출동 버튼 선택 후 실제 출발 | yoon | 이번 출동은 채권자의 지시가 아닙니다. | This sortie is not an order from your creditor. | 신규 `st1118_clean_launch` |
| S51 | 109.39 | 청산 출동 종료 | anc | 궤도 청소부가 자기 배로 마지막 청산 작업을 마쳤습니다. | Orbit Sweeper has finished the final cleanup in its own ship. | 신규 `st1118_clean_return`, `clean` 연결 |
| S52 | 청산 종료 다음 줄 | 엔딩 통신, 축하 그림 뒤 | yoon | 다음에는 금융 창구 밖에서 뵙겠습니다. | Next time, I will see you outside the finance office. | `b15` 마지막 줄 수정·이동 |

장치 발동 시각 별도 미집계 행은 구매 시각을 발동 시각처럼 쓰지 않는다. 드론 26.07분은 구매이고, 블랙홀 29.39분은 공개 활성화이며, 각성 41.92분은 구매다. 특정 형태를 고르지 않은 플레이어에게 서리·작살 효과를 단정하지 않는다. C의 서리 구매 표본을 여섯 형태 공통 시각으로 보장하지 않는다.

## 3. 첫 20분의 붙잡는 대사

아래는 편집상 목표 구간이다. 실제 작은 목표 달성·정비 진입·미해금 상태를 함께 검사한다. 목표 달성에 별도 화폐를 지급하지 않는다. S03·S04·S06·S07과 같은 자리에서는 더 짧은 한 장면만 선택한다.

| 장면 | 분(C에 맞춘 편집 구간) | 계기 | 화자 | 한국어 대사 | 영어 한 줄 | ID·처리 |
|---|---|---|---|---|---|---|
| H01 | 0.37~3 | 조각 열 개 첫 회수 완료 | go | 열 개를 주웠으니 다음은 연료비에 보태면 된다. | Ten scraps collected; put the next haul toward fuel. | 신규 `st1118_ten` |
| H02 | 3~6.49 | 첫 납부 전 정비, 단단한 표적에 막힘 | go | 안 깨지는 로켓은 두고 작은 조각으로 연료비부터 벌면 된다. | Leave the stubborn rockets and earn fuel money from small scraps. | 신규 `st1118_small_target` |
| H03 | 6.49~7.14 | 첫 납부 뒤 관문 재도전 | yoon | 연료비를 냈으니 이제 첫 관문의 방어막이 풀렸다. | Fuel is paid, so the first gate's shield is down. | 신규 `st1118_first_shield` |
| H04 | 7.79~12.47 | 월면 금고 한 개 첫 회수 성공 | go | 금고 하나를 끝냈으니 첫 할부금에 한 걸음 가까워졌다. | One vault cleared brings you a step closer to the first installment. | 신규 `st1118_vault_done` |
| H05 | 12.47 이후 첫 정비 | 2장 납부·3장 미납 | yoon | 궤도 사용료 납부 뒤 주포 형태 개조 허가가 나온다. | Main gun form modifications are authorized after the orbital access fee is paid. | 신규 `st1118_form_tease` |
| H06 | 14.53~18 | 탐사차 관찰 뒤 정비 | go | 만든 지 일 년도 안 된 물건이 벌써 고철이다. | It is already scrap before its first year is up. | `b3` 고 영감 상표 대사 수정·분리 |
| H07 | 18~20 | 아직 형태 잠금·다음 정비 | go | 주포 형태는 화성과 청구서 세 장이 조건이다. | Main gun forms require reaching Mars and paying three bills. | 신규 `st1118_form_condition` |
| H08 | 20 전후, 미납이면 이후 | 형태 잠금 유지·동일 예고 재생 전 | go | 지금은 궤도 사용료만 보고 한 판씩 채우면 된다. | For now, work toward the orbital access fee one run at a time. | 신규 `st1118_one_run` |

| 상황 | 표시·재생 처리 |
|---|---|
| 작은 목표 완료 | 조각 묶음 그림에 체크 형태의 도장, 축하 글자 없음 |
| 형태 예고 UI | `다음 허가 · 주포 형태 개조`, `화성 도착 · 청구서 3장 납부` |
| 20분에 아직 미해금 | 시간 약속 없이 H08, 이미 들었으면 반복 생략 |
| 빠른 경로 18분대 구매 | H07·H08 폐기, S10·S11로 전환 |
| 구매 자금 부족 | UI `개조 허가 · 구매 자금 부족`, 무료 장비 지급 대사 없음 |
| 세 판째 목표 변화 없음 | 가장 가까운 미완료 목표 하나만 재안내, 남은 판 수는 실제 수입 계산 없이는 단정 금지 |

## 4. 관문 14개 첫 등장 대사

각 행은 해당 관문을 처음 실제로 봤을 때 한 번만 재생한다. 분은 출발 행성 도착 P50을 기준으로 한 배치 구간이며 관문 등장 실측값이 아니다. 방어막이 있어도 성립하는 대사로 구성한다. 납부·돌파 성공을 미리 선언하지 않는다. 성간 공간에는 15번째 관문이 없다.

| 장면 | 분(C 배치 기준, 등장 미측정) | 계기·관문·다음 목적지 | 화자 | 한국어 대사 | 영어 한 줄 | ID·처리 |
|---|---|---|---|---|---|---|
| G01 | 지구 0.37 이후, 첫 돌파 7.13 전 | 관문 0 폐우주정거장 → 달 | yoon | 저 폐우주정거장이 달로 가는 길을 막고 있다. | That abandoned station blocks the route to the Moon. | 신규 `st1118_gate00` |
| G02 | 달 7.14 이후 | 관문 1 달 착륙선 잔해 → 화성 | go | 저 착륙선도 처음엔 누군가의 새 배였다. | That lander was somebody's new ship once. | 신규 `st1118_gate01` |
| G03 | 화성 13.88 이후 | 관문 2 궤도 엘리베이터 → 소행성대 | go | 저 엘리베이터를 치우면 광맥으로 가는 길이다. | Clear that elevator and the ore fields lie ahead. | 신규 `st1118_gate02` |
| G04 | 소행성대 25.71 이후 | 관문 3 소행성 채굴기 → 케레스 | anc | 저 채굴기에도 같은 금융사의 담보 번호가 있습니다. | That mining rig carries the same finance company's collateral number. | 신규 `st1118_gate03` |
| G05 | 케레스 35.96 이후 | 관문 4 케레스 채굴 거점 → 목성 | go | 돈 받던 거점도 멈추면 우리가 치울 고철이다. | Once it stops, even a toll-taking outpost becomes our scrap to clear. | 신규 `st1118_gate04` |
| G06 | 목성 41.62 이후 | 관문 5 두 동강 난 화물선 → 유로파 | anc | 두 동강 난 화물선에도 청구서는 한 장 더 붙었습니다. | Even a ship split in two has another bill attached. | 신규 `st1118_gate05` |
| G07 | 유로파 48.62 이후 | 관문 6 얼음 시추선 잔해 → 토성 | go | 얼음 파던 배가 이제는 길을 막은 얼음 신세다. | The ship that drilled ice is now another frozen obstacle. | 신규 `st1118_gate06` |
| G08 | 토성 51.85 이후 | 관문 7 얼음 요새 → 타이탄 | yoon | 대표님 앞을 막은 것은 저 얼음 요새입니다. | That ice fortress is what stands in your way. | 신규 `st1118_gate07` |
| G09 | 타이탄 56.37 이후 | 관문 8 메탄 정제 플랫폼 → 천왕성 | anc | 연료를 팔던 플랫폼이 마지막까지 통행을 막습니다. | The platform that sold fuel still blocks passage to the end. | 신규 `st1118_gate08` |
| G10 | 천왕성 62.07 이후 | 관문 9 탐사 모선 → 해왕성 | go | 저 모선 너머도 네가 벌어 놓은 항로다. | Beyond that mothership lies more of the route you have earned. | 신규 `st1118_gate09` |
| G11 | 해왕성 63.34 이후 | 관문 10 폭풍 관측소 → 카이퍼 벨트 | yoon | 폭풍 관측소 세 곳이 길을 막고 있습니다. | Three storm observatories are blocking the route. | 신규 `st1118_gate10` |
| G12 | 카이퍼 71.57 이후 | 관문 11 명왕성 탐사선 → 오르트 구름 | anc | 저 탐사선 너머에서도 기록을 계속 받겠습니다. | We will keep receiving your records beyond that probe. | 신규 `st1118_gate11` |
| G13 | 오르트 75.79 이후 | 관문 12 혜성 채굴 기지 → 태양권 계면 | go | 저 기지의 매듭은 계약서보다 눈에 잘 보인다. | That station's knots are easier to see than the ones in a contract. | 신규 `st1118_gate12` |
| G14 | 계면 82.77 이후, 성간 93.69 전 | 관문 13 보이저 탐사선 → 성간 공간 | yoon | 보이저 너머에는 더 이상 관문이 없습니다. | There are no more gates beyond Voyager. | 신규 `st1118_gate13` |

해왕성에서 관측소가 둘 남았을 때 첫 등장 대사를 다시 틀지 않는다. 공통 `gate` 안내는 최초 정비에서만 별도 재생하며 관문 보상 코어는 2개로 정정한다.

## 5. 뉴스 연결과 영어 원고

새 장면 대사와 기사 본문을 구분한다. 아래 각 행은 기사 본문 교체안 또는 유지 문장이다. 제목이 필요한 교체 기사는 같은 행에서 본문과 구분한다. 기존 기사 플래그 `n:id`는 유지하고 노출 조건만 옮긴다. 특종은 필수 수집 퀘스트나 새로운 선택 창을 만들지 않고 확보한 기록과 기존 기사 공개 흐름에 연결한다.

| 장면 | 분·조건 | 화자 | 기사 문구 | 영어 한 줄 | ID·처리 |
|---|---|---|---|---|---|
| N01 | 0분 첫 계약 | anc | 폐업한 궤도 청소부의 배와 할부 계약서가 새 주인에게 넘어갔다. | The closed Orbit Sweeper company's ship and installment contract have passed to a new owner. | `first_run` 수정 |
| N02 | 6.49분, 1장 납부 | anc | 제목: 청소업체가 중고 드론 두 대를 예약했다.<br>본문: 드론은 아직 인도되지 않았고 회수 작업은 조종사가 맡는다. | A salvage company has reserved two used drones; delivery is pending and the pilot still handles collection. | `bill1` 수정 |
| N03 | 12.47분, 2장 납부 | anc | 제목: 중력 장치의 민간 판매가 예고됐다.<br>본문: 재고는 케슬러 금융 담보 창고에 있으며 장착 뒤 공격 중 자동으로 발동한다. | Civilian sales of gravity devices have been announced; stock is in Kessler Finance's collateral warehouse and activates during attacks once fitted. | `bill2` 수정 |
| N04 | 21.67분, 3장 납부 | anc | 궤도 사용료를 낸 화성 청소선에 주포 형태 개조가 허가됐다. | Main gun form modifications have been authorized for a Mars salvage ship that paid its orbital access fee. | `bill3` 수정 |
| N05 | 30.42분, 4장 납부 | anc | 케레스 광구의 담보권자는 케슬러 금융이다. | Kessler Finance holds the collateral rights to the Ceres mines. | `bill_ceres` 수정 |
| N06 | 40.75분, 5장 납부 | anc | 케레스 임차료 뒤에는 케슬러 보험의 보험료가 기다린다. | After the Ceres lease payment, a premium from Kessler Insurance awaits. | `bill4` 수정, 다음 청구 예고 |
| N07 | 48.05분, 6장 납부 | anc | 유로파의 다음 청구 항목은 빙하 시추 환경부담금이다. | The next charge at Europa is the environmental levy for ice drilling. | `bill_europa` 수정, 다음 청구 예고 |
| N08 | 55.69분, 8장 납부 | anc | 타이탄에서 메탄을 옮기려면 운송 면허료를 내야 한다. | Moving methane at Titan requires a transport license fee. | `bill_titan` 수정, 다음 청구 예고 |
| N09 | 61.17분, 9장 납부 | anc | 먼 궤도의 금고 위성에도 소유자 대신 담보 번호가 적혀 있다. | Even distant orbital vaults carry collateral numbers instead of owners' names. | `bill6` 수정 |
| N10 | 62.36분, 10장 납부 | anc | 조종사 한 명짜리 회사가 법인세를 냈다. | A company with one pilot has paid corporate tax. | `bill7` 본문 첫 문장 유지 |
| N11 | 70.41분, 11장 납부 | anc | 이미 외행성을 누비는 청소선에도 외행성 면허세 고지서가 도착했다. | A ship already working the outer planets has received an outer-planet license tax bill. | `bill9` 수정 |
| N12 | 74.63분, 12장 납부 | anc | 케슬러 금융이 할부 금리 인상 방침을 발표했다. | Kessler Finance has announced a plan to raise installment interest rates. | `bill12` 수정, 소문과 실제 잔액 분리 |
| N13 | 106.89분, 완납 조건 충족 | anc | 열다섯 청구서와 대출을 모두 갚은 청소선이 조종사의 소유가 됐다. | With all fifteen bills and loans paid, the salvage ship now belongs to its pilot. | `bill_done` 수정 |
| N14 | 109.39분, 청산 종료 | anc | 제목: 궤도 청소부가 청산 출동을 마쳤다.<br>본문: 청소율 100%를 기록한 뒤 케슬러 금융은 청소선 할부 사업 철수 검토를 밝혔다. | Orbit Sweeper has completed its cleanup sortie; after the 100% cleanup record, Kessler Finance announced a review of its ship installment business. | `clean` 수정 |

| 기존 특종 | 본편 연결 | 편집 처리 |
|---|---|---|
| `run6` | 6번째 출동 기사 | 출동 횟수 조건 유지, 분 시각 고정 금지 |
| `s1` | 목성 S24 | 확보된 투기 영상, 기사 공개 전에는 확인 사실만 언급 |
| `s2` | 유로파 S29 | 같은 주소와 엘리베이터 하나라는 풍자 유지 |
| `s3` | 9장 납부 전후 신문함 | 이전 사장 인터뷰 유지, 고 영감 정체로 단정 금지 |
| `s4` | 천왕성 S34 | 담보 서류 발견 유지 |
| `s5` | 카이퍼 S38 | 회의록 확보 시 연결, 실제 이자 수치 변경의 알림으로 사용 금지 |
| `s6` | 오르트 S40 | 익명 선장 증언 유지, 플레이어 파산 경험과 무관 |

표의 N02·N03·N14 영어는 제목과 본문을 한 줄로 병기한 번역 원고다. loc_en 적용 때는 한국어 제목·본문 각각의 키로 분리한다. 나머지도 실제 `Loc.T` 키 단위로 연결하고, 원문을 바꾼 키에 예전 영어를 남기지 않는다.

## 6. 연체·파산 갈래

C의 파산은 0/10으로 분 시각이 없다. 아래는 조건부 갈래다. 6.49분의 연체 기록은 즉시 납부로 끝날 수 있으므로 실제 추심 출동이 없으면 X01을 생략한다.

| 장면 | 분 | 계기 | 화자 | 한국어 대사 | 영어 한 줄 | ID·처리 |
|---|---|---|---|---|---|---|
| X01 | 미측정 | 실제 추심 출동 첫 발생 | yoon | 압류 딱지가 붙은 잔해를 부수면 빚이 줄어든다. | Breaking debris with seizure tags reduces your debt. | `overdue1` 연결, 신규 `st1118_collection` |
| X02 | 미측정 | 첫 파산 확정 | anc | 회사는 문을 닫았지만 조종사의 경력은 남았습니다. | The company has closed, but the pilot's experience remains. | `bankrupt1` 수정 |
| X03 | 미측정 | 파산 뒤 경력 화면 | go | 손에 익은 조종까지 경매에 넘길 수는 없다. | They cannot auction off the skill in your hands. | 신규 `st1118_career` |
| X04 | 미측정 | 둘째 회사 재계약 | yoon | 같은 배와 같은 조건으로 도장만 새로 받는다. | Same ship and terms; I just need a fresh signature. | `re1` 수정 |
| X05 | 미측정 | 재계약 후 출발 준비 | yoon | 사은품은 이번에도 공짜 복권 세 장이다. | The welcome gift is three free lottery tickets again. | `re2` 수정 |
| X06 | 미측정 | 두 번째 파산 확정 | anc | 같은 배가 또 경매에 나왔고 금융사는 논평을 거부했습니다. | The same ship is up for auction again, and the finance company declined to comment. | `bankrupt2` 수정 |
| X07 | 미측정 | 둘째 회사 기사 공개 | anc | 궤도 청소부가 같은 이름과 더 익숙한 조종사로 다시 문을 열었습니다. | Orbit Sweeper has reopened under the same name with a more experienced pilot. | `company2` 수정 |

재계약 때 이미 배운 조작 설명은 재생하지 않는다. 첫 회사의 답답한 20분을 대사로 다시 강요하지 않는다. 현금·부품 보존은 경력 효과에 따라 달라지므로 전부 보존된다는 말은 넣지 않는다.

## 7. 고칠 기존 대사 목록

수정 수는 아래 C 번호 단위다. 한 ID의 여러 줄과 그에 대응하는 loc_en 키는 하나로 계산한다. `RadioLines`는 실제 배열 항목별로 계산한다. 신규 장면은 수정 수에서 제외한다. 이 문서는 적용안이며 다른 파일은 수정하지 않는다.

| 번호 | 위치·기존 ID | 현재 문제·찾을 문구 | 교체·이동 원칙 |
|---|---|---|---|
| C01 | loc_en 튜토리얼 키, 고정 장면 ID 없음 | `yoon\|왼쪽 단추를 *누르고 있는 동안* 쏴. 전탄 발사는 한 번에 연료를 크게 먹고.` | `왼쪽 단추를 누르면 주포가 나가고 전탄은 추가 연료를 쓰지 않는다.` / `Hold the left button to fire the main gun; Full Salvo costs no additional fuel.`; 현재 소스에서 같은 문자열이 없어도 잔존 번역 키 정리 대상으로 명시 |
| C02 | Dialogue `fuel` | 모든 사격이 연료를 먹는다는 포괄 표현 | 주포 발사와 대기 소모만 설명, 전탄 추가 연료 0 예외 명시 |
| C03 | Dialogue `pro` | 긴 계약 설명과 여러 종결 | S01·S02로 축약, 케슬러 현상 설명은 신문함으로 이동 |
| C04 | Dialogue `bay` | `누르면 바로 산다`, 모든 행성에 보조 하나씩 열린다는 일반화 | 선택 후 구매 안내, 포격 화성·채찍 소행성대·기뢰 케레스 명시; UI 라벨은 실제 화면과 대조 |
| C05 | Dialogue `gate` | `코어 하나랑 보너스` | `첫 돌파 보상은 코어 두 개와 인양품이다.` / `The first clear rewards two cores and salvage.` |
| C06 | Dialogue `b1` | `첫 청구서를 제때 갚는 사람` | 연체 뒤 납부에도 성립하는 S04로 교체 |
| C07 | Dialogue `voy2` | 달 도착을 장치 구매 완료처럼 읽을 가능성 | S05 예약 안내, 구매 때 S14 별도 |
| C08 | Dialogue `b2` | 궤도가 더러워졌다는 말만 있어 다음 목표 부족 | S07 뒤 H05 중 하나, 3장·궤도 사용료 조건 연결 |
| C09 | Dialogue `b3` | 상표 제보가 형태 반전보다 길고 늦음 | 고 영감 줄은 H06으로 앞당김, 납부 때 S10, 이미 본 상표 대사 중복 금지 |
| C10 | Dialogue `b4` | 초기 수명 제보를 중반에도 반복 | S17 담보 광구로 진전, 별도 증거 수집 퀘스트 암시 제거 |
| C11 | Dialogue `b6` | 호칭 전환 세 줄 반복 | S27 한 줄, 6장 납부 조건 유지 |
| C12 | Dialogue `b8` | 그룹 설명 장문 | S31 한 줄, 반 소유권 수치 주장 제외 |
| C13 | Dialogue `b10` | 한 주임 주식 설명, 이번 인물 셋의 흐름과 불일치 | S35 서 기자 세금 기사로 대체 |
| C14 | Dialogue `b11` | 취재 방해와 필요 기록 설명 장문 | S37, 공개한 기사와 모순되게 증거 전무라고 말하지 않음 |
| C15 | Dialogue `b12` | 위협 전달 여러 줄 | S39, 실제 금리 변경으로 오인할 말 제외 |
| C16 | Dialogue `b13` | 발사 칩과 설계도 설명 장문 | S41, 증거 선택은 기존 공개 흐름으로만 연결 |
| C17 | Dialogue `b14` | 칩 소지 확정과 편 선언 | S44, 앞 장면을 건너뛰어도 성립하는 귀환 요청 |
| C18 | Dialogue `b15` | 15장만으로 완납·그룹 전면 철수·퇴사 선언 | S48·S52로 분리, 대출 0 확인 뒤 소유권, 철수는 검토까지만 |
| C19 | Dialogue `news` | 시세·1면 설명과 제보가 한 장면에 집중 | 첫 인사 1줄, 현재 사용 가능한 신문 기능만 별도 안내, 삭제 기능 설명 제거 |
| C20 | Radio `[5]` | 광구 납부 뒤 다음 목표 약함 | S23, 5장 조건 유지 |
| C21 | Radio `[9]` | 운송 면허료 확인 장문 | S33으로 축약 |
| C22 | Radio `[12]` | `목성 너머라니`가 카이퍼 시점과 불일치 | `외행성 면허세 납부를 확인했습니다.` / `Your outer-planet license tax has been paid.` |
| C23 | Radio `[15]` | `그동안 고생하셨습니다` 축하 글자, 대출 잔액 무시 가능성 | S47 또는 S48 조건 분기, 축하는 명판 그림 |
| C24 | Stories `first_run` | 장문 첫 기사 | N01, 할부 회사 전제 유지 |
| C25 | Stories `bill1` | 1장만 납부했는데 드론 실림 | N02 예약, 실물 인도는 구매 확인 |
| C26 | Stories `bill2` | `누르고 있으면 모이고, 놓으면 터진다` 수동 중력 폭탄 | N03 출시 예고·공격 중 자동 발동, 보유 선언 제외 |
| C27 | Stories `bill3` | 중궤도 탱크 기사만 있고 형태 허가 누락 | N04, 화성·3장 조건 일치 |
| C28 | Stories `bill_ceres` | 광구 등기 주인과 담보권자 혼용 | N05 담보권 표현으로 통일 |
| C29 | Stories `bill4` | 5장 뒤 보험 기사, 보험 납부 완료 오인 | N06 다음 청구 예고 |
| C30 | Stories `bill_europa` | 6장 뒤 환경부담금 기사 시점 혼동 | N07, 실제 7장 납부와 분리 |
| C31 | Stories `bill_titan` | 8장 뒤 면허 기사 시점 혼동 | N08, 실제 9장 납부와 분리 |
| C32 | Stories `bill6` | 정지궤도 설명이 외행성 장면과 어긋남 | N09 먼 궤도 금고 |
| C33 | Stories `bill9` | 목성 너머 진입 전 면허 설명이 11장 뒤에 노출 | N11 이미 외행성에 진입한 회사의 고지서 |
| C34 | Stories `bill12` | 무파산 회사에도 `망해도 다시 오는 회사` | N12, 실제 이자 효과 추가 금지 |
| C35 | Stories `bill_done` | 15장 납부 시 기사 발행, 대출 잔액 가능 | N13, 완납 판정 뒤 기사 공개 |
| C36 | Stories `clean` | 전 우주의 잔해가 사라졌다는 확장 해석 가능 | N14, 청산 완료 기록과 철수 검토로 한정 |
| C37 | Stories `bankrupt1` | 첫 파산 장문 | X02, 경력 존속 명시 |
| C38 | Stories `bankrupt2` | 실패 조롱 장문 | X06, 반복 계약 구조 풍자 |
| C39 | Stories `company2` | 여러 문장과 인용 종결 혼합 | X07 한 문장 |
| C40 | Dialogue `re1` | 여러 단문 재계약 농담 | X04 한 문장, 조건 유지 |
| C41 | Dialogue `re2` | 실패 시 복권 영업 장문 | X05 한 문장, 실제 사은품 조건 유지 |

`b1` 등에서 호출하는 `Y(n)`과 납부 무전은 같은 정보를 공유한다. 교체 시 장면 본문만 바꾸고 기존 무전을 덧붙여 중복시키지 않는다. 기사 `bill7`은 실제 BillNews 기준 10장 납부에 연결하고, 이름의 숫자를 청구 순번으로 해석하지 않는다. `bill12`는 현재 12장 뒤 발행이므로 계획서의 13장 배치와 혼동하지 않는다.

## 8. 재생·엔딩 연출 규칙

| 상황 | 처리 |
|---|---|
| 전투 중 도착·관문·장치 | 한 줄 통신, 전투 정지 없음, 자동 닫힘 약 3초 |
| 정비 대화 | 한 번에 중요 장면 하나, 한 장면 1~3줄, 건너뛰기·기록 열람 |
| 같은 순간 여러 조건 | 완납·파산 → 형태 허가 → 납부 → 도착 → 장치 순, 나머지는 기록함 |
| 사실이 바뀐 대기 대사 | 구매 후 잠금 예고, 완납 후 납부 독촉, 파산 전 회사의 예약 대사 폐기 |
| 연체 즉시 해소 | 추심 설명 생략, 기한 준수 칭찬도 생략 |
| 납부·허가 축하 | 숫자 상태 UI와 그림, 축하·대박·성공 문구 없음 |
| 완납 순서 | 15장·대출 0·완료 판정 → S48·S49 → `bill_done` → 청산 출동 |
| 완납 그림 | 채권 사슬이 벗겨진 선박 명판, 서류가 접히는 손, 대사 없는 짧은 여백 |
| 청산 출동 | S50, 청산용 플레이 유지, 적대 세력과 새 우주 전쟁 추가 없음 |
| 청산 종료 | S51 → `clean` → S52, 고 영감의 기름 묻은 손과 세 인물의 귀환 그림 |
| 후속 선택 UI | `무한 궤도`, `기록`, `마침`; 선택 전 자동 출동 없음 |
| 번역 검수 | 화자 접두어·서식 별표·변수 보존, 한국어 교체와 영어 키 변경 동시 적용 예정 |

## 집계

| 항목 | 수 |
|---|---:|
| 본편 S | 52 |
| 첫 20분 보완 H | 8 |
| 관문 G | 14 |
| 뉴스 N | 14 |
| 예외 X | 7 |
| 장면 합계 | 95 |
| 고칠 기존 대사 C | 41 |

장면 수는 장면 번호가 붙은 행 기준이며, 조건부 갈래와 뉴스 포함이다. 한 회차에 95개 전부를 강제로 재생하지 않는다.
