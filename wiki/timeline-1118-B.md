# Timeline B — 1118 0~20분 답답 (형태 전 빔 약화 · 형태 = 청구서 3장 뒤 · 초반 청구서/관문/칸 값)
seed=8,15,22,29,36,43,50,57,64,71; FORM=5; BOTW=3; BOT_POLICY=core
경제/실험 옵션 (미설정은 코드 기본값):
HIRE=기본; NOPAY=기본; EARN=기본; EARNX=기본; INFL=기본; INFLATE=기본; BILLV=기본; BILLAMT=기본; DUEV=기본; INC=기본; SHARE=기본; GATEHP=기본; RANKHP=기본; CARE=기본; FORMPOW=기본; FORMGAP=기본; FORMVAL=기본; LOANMULT=기본; NOOFFER=기본; NOSHOP=기본; SHOPALL=기본; SHOPRUNS=기본; BOTPRI=기본; FORCEW=기본; SHIP=기본; VOYAGE=기본; RELAYOUT=기본; DVAL=기본; DRONEC=기본; BHC=기본; POUCH=기본; REDV=기본; OLDREWARD=기본; GATETIER=기본; GATEFROM=기본; GATEODDS=기본; HARP=기본; FROSTK=기본; FHOLD=기본; BPOW=기본; TANKR=기본; DETR=기본; LZP=기본; LZG=기본; MINER=기본; MINEP=기본; HOLOK=기본; FRAGR=기본; FRAGK=기본; FRAGN=기본; ORBK=기본; MINEPROC=기본; ORBPROC=기본; ORBRK=기본; FRAGBIG=기본; LZK=기본
유효값: BotEarn=1; InflateK=0.001; LoanMult=3; BillK=[1.08932,1.1329,0.87146,128.999,228.795,300.195,470.61,605.535,1330.35,1638,2140.95,3058.65,8823.15,79657.2,157576]; 정비=22초

씨앗 10개 (8부터 7 간격), 전투 시계 + 출동마다 정비소 22초. 청산 완료 10/10.
분위수: bal과 같은 정렬 인덱스 floor(도달 수 × p), 미도달 제외. 구매·납부는 정비소 시작 시각. 행성 도착은 실제 출동 궤도 진입, 기믹은 공개 상태의 첫 등장/활성화(성공 여부 아님). 완납은 청구서 전부와 대출 상환 완료.
| 사건 | 가운데값(분) | 10%(분) | 90%(분) | 도달 씨앗 |
|---|---:|---:|---:|---:|
| 행성 도착: 지구 | 0.37 | 0.37 | 0.37 | 10/10 |
| 기믹: 지구 / 위성 줄 | 0.45 | 0.45 | 0.45 | 10/10 |
| 청구서 1장 납부 | 6.49 | 6.47 | 7.19 | 10/10 |
| 연체 | 6.49 | 6.47 | 7.19 | 10/10 |
| 관문 첫 돌파 | 7.13 | 7.05 | 7.87 | 10/10 |
| 행성 도착: 달 | 7.14 | 7.06 | 7.88 | 10/10 |
| 기믹: 달 / 월면 금고 | 7.79 | 7.15 | 7.97 | 10/10 |
| 청구서 2장 납부 | 12.43 | 11.48 | 14.51 | 10/10 |
| 행성 도착: 화성 | 13.88 | 11.98 | 15.26 | 10/10 |
| 기믹: 화성 / 폭풍 속 탐사차 | 14.53 | 11.98 | 15.26 | 10/10 |
| 보조 무기 구매: 궤도 포격 | 20.84 | 10.37 | 26.13 | 10/10 |
| 청구서 3장 납부 | 21.51 | 14.89 | 24.16 | 10/10 |
| 주포 형태 구매: ◇ 주포 형태 · 서리 포 | 21.51 | 14.89 | 25.12 | 10/10 |
| 행성 도착: 소행성대 | 23.88 | 15.72 | 27.03 | 10/10 |
| 기믹: 소행성대 / 광맥 소행성 | 23.96 | 15.81 | 27.11 | 10/10 |
| 보조 무기 구매: 전자 채찍 | 26.40 | 21.80 | 39.11 | 10/10 |
| 청구서 4장 납부 | 32.59 | 26.73 | 36.29 | 10/10 |
| 드론 첫 구매 | 33.10 | 26.40 | 40.24 | 10/10 |
| 블랙홀 | 34.82 | 27.82 | 40.85 | 10/10 |
| 보조 무기 구매: 기뢰 | 35.93 | 30.32 | 44.72 | 10/10 |
| 행성 도착: 케레스 | 39.21 | 32.84 | 48.03 | 10/10 |
| 기믹: 케레스 / 보급 기지 | 39.22 | 32.85 | 48.15 | 10/10 |
| 청구서 5장 납부 | 44.60 | 37.14 | 55.08 | 10/10 |
| 행성 도착: 목성 | 45.46 | 37.76 | 56.26 | 10/10 |
| 기믹: 목성 / 대적점 | 45.46 | 37.76 | 56.26 | 10/10 |
| 각성 첫 구매 | 48.48 | 38.83 | 75.37 | 10/10 |
| 청구서 6장 납부 | 54.99 | 43.70 | 64.42 | 10/10 |
| 행성 도착: 유로파 | 55.56 | 44.27 | 65.65 | 10/10 |
| 기믹: 유로파 / 균열 얼음 금고 | 55.57 | 44.28 | 65.66 | 10/10 |
| 청구서 7장 납부 | 58.37 | 45.40 | 75.37 | 10/10 |
| 행성 도착: 토성 | 59.09 | 46.01 | 81.78 | 10/10 |
| 기믹: 토성 / 고리 얼음 덩이 | 59.17 | 46.09 | 81.87 | 10/10 |
| 청구서 8장 납부 | 63.25 | 52.58 | 91.55 | 10/10 |
| 행성 도착: 타이탄 | 63.91 | 53.24 | 92.28 | 10/10 |
| 기믹: 타이탄 / 점화 구름 | 63.92 | 53.25 | 92.39 | 10/10 |
| 청구서 9장 납부 | 69.22 | 58.22 | 96.50 | 10/10 |
| 행성 도착: 천왕성 | 70.16 | 59.08 | 97.44 | 10/10 |
| 청구서 10장 납부 | 72.09 | 60.09 | 97.90 | 10/10 |
| 행성 도착: 해왕성 | 72.95 | 61.04 | 98.86 | 10/10 |
| 기믹: 해왕성 / 돌풍 | 73.09 | 61.18 | 98.99 | 10/10 |
| 기믹: 천왕성 / 결정 공명 | 75.85 | 60.07 | 97.87 | 8/10 |
| 청구서 11장 납부 | 77.76 | 66.46 | 104.13 | 10/10 |
| 행성 도착: 카이퍼 벨트 | 78.88 | 67.66 | 105.38 | 10/10 |
| 기믹: 카이퍼 벨트 / 혜성 통과 | 80.31 | 67.75 | 106.58 | 10/10 |
| 청구서 12장 납부 | 81.97 | 70.46 | 108.96 | 10/10 |
| 행성 도착: 오르트 구름 | 83.09 | 71.86 | 110.17 | 10/10 |
| 기믹: 오르트 구름 / 중력 매듭 | 83.16 | 71.93 | 110.24 | 10/10 |
| 청구서 13장 납부 | 90.00 | 74.57 | 114.06 | 10/10 |
| 행성 도착: 태양권 계면 | 91.31 | 80.17 | 115.49 | 10/10 |
| 기믹: 태양권 계면 / 압력 반전 | 91.42 | 80.29 | 115.61 | 10/10 |
| 청구서 14장 납부 | 99.19 | 88.27 | 124.36 | 10/10 |
| 행성 도착: 성간 공간 | 100.47 | 89.54 | 126.05 | 10/10 |
| 기믹: 성간 공간 / 심우주 교정 | 100.54 | 89.61 | 126.12 | 10/10 |
| 청구서 15장 납부 | 116.65 | 96.00 | 187.47 | 10/10 |
| 완납 | 116.65 | 96.00 | 187.47 | 10/10 |
| 청산 출동 끝 | 119.09 | 98.45 | 189.97 | 10/10 |
| 파산 | 150.68 | 150.68 | 150.68 | 1/10 |
| 전탄 발사 | — | — | — | 0/10 |
| 주포 형태 구매: ◇ 주포 형태 · 작살 | — | — | — | 0/10 |
| 주포 형태 구매: ◇ 주포 형태 · 전기 구체 | — | — | — | 0/10 |
| 주포 형태 구매: ◇ 주포 형태 · 유도 미사일 | — | — | — | 0/10 |
| 주포 형태 구매: ◇ 주포 형태 · 분열 포탄 | — | — | — | 0/10 |
| 주포 형태 구매: ◇ 주포 형태 · 충전 레이저 | — | — | — | 0/10 |
| 보조 무기 구매: 진공 청소기 | — | — | — | 0/10 |
| 보조 무기 구매: 홀로 포대 | — | — | — | 0/10 |
| 보조 무기 구매: 분열탄 | — | — | — | 0/10 |
| 보조 무기 구매: 자석 펄스 | — | — | — | 0/10 |
| 보조 무기 구매: 레일건 | — | — | — | 0/10 |

새 사건 사이 20분 초과 구간 (씨앗별 실제 첫 사건 순서, 시작/관측 종료 포함):
| 씨앗 | 앞 사건 | 다음 사건 | 시작(분) | 끝(분) | 간격(분) |
|---:|---|---|---:|---:|---:|
| 29 | 기믹: 성간 공간 / 심우주 교정 | 파산 | 126.12 | 150.68 | 24.56 |
| 29 | 파산 | 청구서 15장 납부 · 완납 | 150.68 | 187.47 | 36.80 |

## 씨앗별 완료
| seed | 완납 분 | 종료 분 | 청산 완료 |
|---:|---:|---:|---|
| 8 | 124.58 | 127.07 | True |
| 15 | 96.00 | 98.45 | True |
| 22 | 116.65 | 119.09 | True |
| 29 | 187.47 | 189.97 | True |
| 36 | 69.70 | 72.18 | True |
| 43 | 111.52 | 113.96 | True |
| 50 | 139.28 | 141.76 | True |
| 57 | 136.15 | 138.61 | True |
| 64 | 112.08 | 114.56 | True |
| 71 | 112.43 | 114.92 | True |

경제 감사 로그 합계 (각 seed 전 관측기간, E의 회수 수입과 구분):
| seed | 항목 | 금액 |
|---:|---|---:|
| 8 | arrival_reward | 4564088438285.00 |
| 8 | bill_finished | 0.00 |
| 8 | bill_paid | -56159337662290.10 |
| 8 | direct_drop | 1875662427680.00 |
| 8 | ending | 0.00 |
| 8 | interest | 25668995900169.00 |
| 8 | legacy_shop | -32080.00 |
| 8 | loan | 6273128.00 |
| 8 | regional_recovery | 0.00 |
| 8 | run_end | 49398213335140.10 |
| 8 | run_start | 0.00 |
| 8 | skill_purchase | -12954500456511.00 |
| 8 | trait_drop | 431651941500.00 |
| 8 | voyage_arrival | 0.00 |
| 8 | voyage_leg | 0.00 |
| 15 | arrival_reward | 7705814257126.00 |
| 15 | bill_finished | 0.00 |
| 15 | bill_paid | -56159337662290.10 |
| 15 | ending | 0.00 |
| 15 | interest | 14637504945067.00 |
| 15 | legacy_shop | -2340.00 |
| 15 | loan | 5503127.00 |
| 15 | regional_recovery | 0.00 |
| 15 | run_end | 46131403027250.20 |
| 15 | run_start | 0.00 |
| 15 | skill_purchase | -12937393139627.00 |
| 15 | trait_drop | 312951329523.00 |
| 15 | voyage_arrival | 0.00 |
| 15 | voyage_leg | 0.00 |
| 22 | arrival_reward | 4358083945994.00 |
| 22 | bill_finished | 0.00 |
| 22 | bill_paid | -56159337662290.10 |
| 22 | direct_drop | 3195212004564.00 |
| 22 | ending | 0.00 |
| 22 | interest | 28089299590081.00 |
| 22 | legacy_shop | -12965511380.00 |
| 22 | loan | 3064715.00 |
| 22 | regional_recovery | 0.00 |
| 22 | run_end | 44668639452910.90 |
| 22 | run_start | 0.00 |
| 22 | skill_purchase | -12955212557760.00 |
| 22 | trait_drop | 1079002462788.00 |
| 22 | voyage_arrival | 0.00 |
| 22 | voyage_leg | 0.00 |
| 29 | arrival_reward | 7882975011877.00 |
| 29 | bankrupt | 0.00 |
| 29 | bill_finished | 0.00 |
| 29 | bill_paid | -68560596981419.80 |
| 29 | direct_drop | 4441413251356.00 |
| 29 | ending | 0.00 |
| 29 | interest | 38573700325045.70 |
| 29 | legacy_shop | -123283842250.00 |
| 29 | loan | 2395893955920.00 |
| 29 | regional_recovery | 0.00 |
| 29 | run_end | 79273978527014.20 |
| 29 | run_start | 0.00 |
| 29 | skill_purchase | -15799793671078.00 |
| 29 | trait_drop | 797962340976.00 |
| 29 | voyage_arrival | 0.00 |
| 29 | voyage_leg | 0.00 |
| 36 | arrival_reward | 4477861995996.00 |
| 36 | bill_finished | 0.00 |
| 36 | bill_paid | -56159326639129.70 |
| 36 | direct_drop | 1802042935248.00 |
| 36 | ending | 0.00 |
| 36 | interest | 20151709913032.00 |
| 36 | legacy_shop | -15419814410.00 |
| 36 | regional_recovery | 0.00 |
| 36 | run_end | 43102689196200.40 |
| 36 | run_start | 0.00 |
| 36 | skill_purchase | -12954212122716.00 |
| 36 | trait_drop | 802409004444.00 |
| 36 | voyage_arrival | 0.00 |
| 36 | voyage_leg | 0.00 |
| 43 | arrival_reward | 5377006610974.00 |
| 43 | bill_finished | 0.00 |
| 43 | bill_paid | -56159294087624.30 |
| 43 | direct_drop | 2469395108632.00 |
| 43 | ending | 0.00 |
| 43 | interest | 18055444623165.00 |
| 43 | legacy_shop | -9584456030340.00 |
| 43 | loan | 55.00 |
| 43 | regional_recovery | 0.00 |
| 43 | run_end | 51076046523669.40 |
| 43 | run_start | 0.00 |
| 43 | skill_purchase | -12955591460564.00 |
| 43 | trait_drop | 553008664980.00 |
| 43 | voyage_arrival | 0.00 |
| 43 | voyage_leg | 0.00 |
| 50 | arrival_reward | 3608882104554.00 |
| 50 | bill_finished | 0.00 |
| 50 | bill_paid | -56159294087624.30 |
| 50 | direct_drop | 1468547441876.00 |
| 50 | ending | 0.00 |
| 50 | interest | 26231413408854.00 |
| 50 | legacy_shop | -18351194650.00 |
| 50 | loan | 7321526.00 |
| 50 | regional_recovery | 0.00 |
| 50 | run_end | 42257194551403.40 |
| 50 | run_start | 0.00 |
| 50 | skill_purchase | -12910565718448.00 |
| 50 | trait_drop | 873550301136.00 |
| 50 | voyage_arrival | 0.00 |
| 50 | voyage_leg | 0.00 |
| 57 | arrival_reward | 3861972523664.00 |
| 57 | bill_finished | 0.00 |
| 57 | bill_paid | -56159326639129.70 |
| 57 | direct_drop | 4819095777264.00 |
| 57 | ending | 0.00 |
| 57 | interest | 26289054006621.00 |
| 57 | legacy_shop | -2528544600.00 |
| 57 | loan | 2288861.00 |
| 57 | regional_recovery | 0.00 |
| 57 | run_end | 44539889333495.80 |
| 57 | run_start | 0.00 |
| 57 | skill_purchase | -12941480603128.00 |
| 57 | trait_drop | 423866811144.00 |
| 57 | voyage_arrival | 0.00 |
| 57 | voyage_leg | 0.00 |
| 64 | arrival_reward | 5723180702836.00 |
| 64 | bill_finished | 0.00 |
| 64 | bill_paid | -56159337662290.10 |
| 64 | direct_drop | 522450484648.00 |
| 64 | ending | 0.00 |
| 64 | interest | 19085882090778.00 |
| 64 | legacy_shop | -13077154890.00 |
| 64 | loan | 1358385.00 |
| 64 | regional_recovery | 0.00 |
| 64 | run_end | 49056807070968.60 |
| 64 | run_start | 0.00 |
| 64 | skill_purchase | -12948218654076.00 |
| 64 | trait_drop | 416387301384.00 |
| 64 | voyage_arrival | 0.00 |
| 64 | voyage_leg | 0.00 |
| 71 | arrival_reward | 3706353031203.00 |
| 71 | bill_finished | 0.00 |
| 71 | bill_paid | -56159337662290.10 |
| 71 | direct_drop | 3581551638372.00 |
| 71 | ending | 0.00 |
| 71 | interest | 24108391432231.00 |
| 71 | legacy_shop | -304353917980.00 |
| 71 | loan | 5365.00 |
| 71 | regional_recovery | 0.00 |
| 71 | run_end | 45372465119431.50 |
| 71 | run_start | 0.00 |
| 71 | skill_purchase | -12950301377914.00 |
| 71 | trait_drop | 658857125523.00 |
| 71 | voyage_arrival | 0.00 |
| 71 | voyage_leg | 0.00 |

## §6.3 P50 판정
구매와 효과를 구분한다. 각성 전용 피해 귀속은 공개 상태로 확인 불가하여 미측정. P50은 도달 표본만, 도달 수를 반드시 병기한다.
| 사건 | 목표 | 허용 분 | P50 | 도달 | 판정 |
|---|---:|---|---:|---:|---|
| 지구 도착 | .37 | 0.30~0.50 | 0.37 | 10/10 | 안 |
| 청구1 | 6 | 5.00~7.00 | 6.49 | 10/10 | 안 |
| 달 | 7 | 6.00~8.00 | 7.14 | 10/10 | 안 |
| 청구2 | 14 | 12.00~15.00 | 12.43 | 10/10 | 안 |
| 화성 | 15 | 14.00~17.00 | 13.88 | 10/10 | 밖 |
| 첫 형태 구매 | 20 | 18.00~23.00 | 21.51 | 10/10 | 안 |
| 드론 구매 | 22 | 21.00~25.00 | 33.10 | 10/10 | 밖 |
| 청구3 | 23 | 21.00~25.00 | 21.51 | 10/10 | 안 |
| 소행성대 | 24 | 23.00~27.00 | 23.88 | 10/10 | 안 |
| 채찍 구매 | 26 | 24.00~29.00 | 26.40 | 10/10 | 안 |
| 전탄 발사 | 28 | 26.00~31.00 | — | 0/10 | 미도달 |
| 호송 구매 | 29 | 27.00~32.00 | 34.40 | 10/10 | 밖 |
| 청구4 | 31 | 29.00~33.00 | 32.59 | 10/10 | 안 |
| 케레스 | 32 | 30.00~35.00 | 39.21 | 10/10 | 밖 |
| 블랙홀 실제 효과 | 35 | 33.00~38.00 | 34.82 | 10/10 | 안 |
| 청구5 | 38 | 36.00~40.00 | 44.60 | 10/10 | 밖 |
| 목성 | 39 | 37.00~42.00 | 45.46 | 10/10 | 밖 |
| 각성 구매 | 42 | 40.00~45.00 | 48.48 | 10/10 | 밖 |
| 각성 실제 효과 | 43 | 41.00~46.00 | — | 0/10 | 미측정 |
| 청구6 | 46 | 44.00~48.00 | 54.99 | 10/10 | 밖 |
| 유로파 | 47 | 45.00~50.00 | 55.56 | 10/10 | 밖 |
| 청구7 | 53 | 51.00~55.00 | 58.37 | 10/10 | 밖 |
| 토성 | 54 | 52.00~57.00 | 59.09 | 10/10 | 밖 |
| 청구8 | 60 | 58.00~62.00 | 63.25 | 10/10 | 밖 |
| 타이탄 | 61 | 59.00~64.00 | 63.91 | 10/10 | 안 |
| 청구9 | 67 | 65.00~69.00 | 69.22 | 10/10 | 밖 |
| 천왕성 | 68 | 66.00~71.00 | 70.16 | 10/10 | 안 |
| 청구10 | 75 | 73.00~77.00 | 72.09 | 10/10 | 밖 |
| 해왕성 | 76 | 74.00~79.00 | 72.95 | 10/10 | 밖 |
| 청구11 | 83 | 81.00~85.00 | 77.76 | 10/10 | 밖 |
| 카이퍼 | 84 | 82.00~87.00 | 78.88 | 10/10 | 밖 |
| 청구12 | 91 | 89.00~93.00 | 81.97 | 10/10 | 밖 |
| 오르트 | 92 | 90.00~95.00 | 83.09 | 10/10 | 밖 |
| 노심 구매 | 92 | 90.00~96.00 | 85.30 | 10/10 | 밖 |
| 두줄호송 구매 | 98 | 95.00~101.00 | 52.91 | 10/10 | 밖 |
| 청구13 | 99 | 97.00~101.00 | 90.00 | 10/10 | 밖 |
| 계면 | 100 | 98.00~103.00 | 91.31 | 10/10 | 밖 |
| 청구14 | 108 | 105.00~110.00 | 99.19 | 10/10 | 밖 |
| 성간 | 109 | 107.00~112.00 | 100.47 | 10/10 | 밖 |
| 청구15 | 118 | 110.00~125.00 | 116.65 | 10/10 | 안 |
| 완납 | 118 | 110.00~125.00 | 116.65 | 10/10 | 안 |
| 청산 출동 끝 | 120~123 | 112.00~128.00 | 119.09 | 10/10 | 안 |
| 첫 관문 성공 | 7 | 6.00~8.00 | 7.13 | 10/10 | 안 |
| 첫 포격 구매 | 24 | 22.00~26.00 | 20.84 | 10/10 | 밖 |
| 기뢰 구매 | 32 | 29.00~35.00 | 35.93 | 10/10 | 밖 |
| 블랙홀 구매 | 34 | 32.00~36.00 | 34.40 | 10/10 | 안 |
| 진공 구매 | 39 | 36.00~42.00 | — | 0/10 | 미도달 |
| 홀로 구매 | 54 | 51.00~57.00 | — | 0/10 | 미도달 |
| 레일 구매 | 76 | 73.00~79.00 | — | 0/10 | 미도달 |

## 5분 D/E (24칸)
D: 구간 종료 직전 장비, 비치명·비각성·무상태 일반 표적 대표 타격의 기대값. 주포 형태별 분리, 다른 형태 표본은 섞지 않는다. 전격=단독 표적 첫 방전, 레이저=일반 충전 일격, 분열=중심 폭발, 서리=첫 타. 다타격 총피해는 표적 수·체류에 의존하여 미측정. 치명·각성·관문·일시 상태 보너스 제외.
E=(Earned+cut+direct_drop+trait_drop)/300: 대출 원천공제 전 회수총수입. 청구서 태그(toBill)는 현금이 아니므로 제외. 대출·도착 지급·복권 제외. 회수잔액=(Earned+direct_drop+trait_drop)/300, 순현금=구간말 cash−구간초 cash/300(정비 구매·납부 포함). 경계 틱 수입은 경과초 비례 분할. 종료된 표본의 불완전 칸은 제외하고 수를 표시한다.
첫 칸 D 배율은 초기 장비, E 배율은 첫 출동 총수입/(전투+22초) 기준이다. 초기 장비 고정 5분 E는 공개 상태만으로 식별할 수 없으므로 첫 출동을 대용 기준으로 명시한다.
| 분 | 형태 | n | D P50 | D 직전비 | E P50 | E 직전비 | 회수잔액/초 | 순현금/초 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 0~5 | 0 | 10/10 | 1.35 | 1.35 | 1.47 | 1.64 | 1.47 | 0.35 |
| 5~10 | 0 | 10/10 | 1.35 | 1.00 | 5.69 | 3.87 | 5.27 | 3.85 |
| 10~15 | 0 | 7/10 | 1.35 | 1.00 | 6.83 | 2.02 | 5.65 | -0.43 |
| 10~15 | 5 | 3/10 | 5.44 | 1.92 | 83.39 | 11.94 | 83.39 | -0.31 |
| 15~20 | 0 | 7/10 | 1.35 | 1.00 | 14.66 | 2.15 | 10.26 | 10.26 |
| 15~20 | 5 | 3/10 | 5.71 | 1.05 | 5743.86 | 68.88 | 5743.86 | 4837.40 |
| 20~25 | 0 | 1/10 | 1.35 | 1.00 | 7.97 | 0.87 | 6.02 | -5.81 |
| 20~25 | 5 | 9/10 | 4.79 | 3.06 | 3042.94 | 159.38 | 3042.94 | 3042.94 |
| 25~30 | 5 | 10/10 | 6.58 | 1.38 | 9599.38 | 3.15 | 8968.20 | 3241.04 |
| 30~35 | 5 | 10/10 | 8.62 | 1.31 | 13867.77 | 1.44 | 13867.77 | 11683.59 |
| 35~40 | 5 | 10/10 | 16.35 | 1.90 | 94456.99 | 6.81 | 75565.59 | 39625.73 |
| 40~45 | 5 | 10/10 | 17.72 | 1.08 | 179425.68 | 1.90 | 176228.62 | 49445.91 |
| 45~50 | 5 | 10/10 | 27.16 | 1.53 | 458327.31 | 2.55 | 448956.40 | 53842.67 |
| 50~55 | 5 | 10/10 | 32.26 | 1.19 | 943382.81 | 2.06 | 943382.81 | 367856.60 |
| 55~60 | 5 | 10/10 | 71.24 | 2.21 | 2822617.28 | 2.99 | 2822617.28 | 489468.71 |
| 60~65 | 5 | 10/10 | 102.34 | 1.44 | 13107790.24 | 4.64 | 13107790.24 | 1224267.06 |
| 65~70 | 5 | 10/10 | 230.83 | 2.26 | 39804935.13 | 3.04 | 39804935.13 | 6804765.17 |
| 70~75 | 5 | 9/10 | 440.66 | 4.17 | 148760059.88 | 4.82 | 148760059.88 | 11624105.38 |
| 75~80 | 5 | 9/10 | 646.39 | 1.47 | 390583669.71 | 2.63 | 390583669.71 | 75405286.77 |
| 80~85 | 5 | 9/10 | 4616.66 | 7.14 | 2227467741.56 | 5.70 | 2227467741.56 | 631105898.29 |
| 85~90 | 5 | 9/10 | 4830.51 | 1.05 | 4622551013.31 | 2.08 | 4622551013.31 | 624350671.40 |
| 90~95 | 5 | 9/10 | 11251.12 | 2.33 | 11827624428.44 | 2.56 | 11827624428.44 | 9084886318.35 |
| 95~100 | 5 | 8/10 | 19957.09 | 1.77 | 16715373093.91 | 1.41 | 16715373093.91 | 1456621258.25 |
| 100~105 | 5 | 8/10 | 21553.66 | 1.08 | 23046623942.65 | 1.38 | 23046623942.65 | 24981022003.71 |
| 105~110 | 5 | 8/10 | 364672.26 | 16.92 | 30459000998.99 | 1.32 | 30459000998.99 | 17793695001.40 |
| 110~115 | 5 | 5/10 | 8135.42 | 1.38 | 8679334880.44 | 0.98 | 8679334880.44 | 12001806662.89 |
| 115~120 | 5 | 4/10 | 24425.10 | 3.00 | 17191240511.91 | 1.98 | 17191240511.91 | 19698367761.97 |

0~20분 누적 (같은 표본의 비율 P50): D=1.56배; E=30.35배 (첫 출동 기준); E 15~20/0~5=11.71배.

## 원시 사건
unlock=재화 제외 접근 가능(정비 시작·구매 후 관측), buy=첫 구매, first_proc=실제 피해, first_success=명시 성공, repeat_success=두 번째 성공. trigger/appearance는 실제 효과·성공과 별도다. 전탄/각성 전용 피해와 드론 처치 귀속은 공개 카운터 부족으로 미측정. 블랙홀은 packed와 Release.v로 흡수/회수를 확인한다. 관문 rank는 이벤트 배출 후 현재 rank이므로 id도 함께 사용한다.
| seed | id | 단계 | rank | run | 분 | 근거 |
|---:|---|---|---:|---:|---:|---|
| 8 | c_fuel | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | c_pow | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | e_val | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | planet:0 | arrival | 0 | 1 | 0.37 | 실제 궤도 진입 |
| 8 | form:0 | first_proc | 0 | 1 | 0.37 | dmgBy[0] 증가 |
| 8 | trait:1 | appearance | 0 | 1 | 0.45 | 공개 활성/잔해: 성공 아님 |
| 8 | trait:1 | first_success | 0 | 1 | 0.69 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 8 | damage:12 | first_proc | 0 | 1 | 0.69 | dmgBy[12] 증가 |
| 8 | c_pow | buy | 0 | 1 | 0.72 | NodeBought |
| 8 | c_rad | unlock | 0 | 1 | 0.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | trait:1 | repeat_success | 0 | 2 | 1.25 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 8 | c_rad | buy | 0 | 2 | 1.44 | NodeBought |
| 8 | convoy | first_success | 0 | 10 | 7.01 | Broke: 호송 잔해 회수 |
| 8 | gate | first_success | 0 | 10 | 7.13 | GateDie k=1 |
| 8 | gate:0 | first_success | 0 | 10 | 7.13 | GateDie k=1 |
| 8 | c_first | unlock | 1 | 10 | 7.14 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | c_spd | unlock | 1 | 10 | 7.14 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | k_supply | unlock | 1 | 10 | 7.14 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | planet:1 | arrival | 1 | 10 | 7.14 | 실제 궤도 진입 |
| 8 | w_orb | unlock | 1 | 10 | 7.14 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | trait:2 | appearance | 1 | 10 | 7.22 | 공개 활성/잔해: 성공 아님 |
| 8 | gate:0 | repeat_success | 0 | 11 | 7.87 | GateDie k=1 |
| 8 | gate:1 | first_success | 1 | 18 | 13.86 | GateDie k=1 |
| 8 | b_n | unlock | 2 | 18 | 13.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | c_big | unlock | 2 | 18 | 13.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | m2_lens | unlock | 2 | 18 | 13.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | m2_pow | unlock | 2 | 18 | 13.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | mg_push | unlock | 2 | 18 | 13.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | planet:2 | arrival | 2 | 18 | 13.88 | 실제 궤도 진입 |
| 8 | v_volley | unlock | 2 | 18 | 13.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | w_whip | unlock | 2 | 18 | 13.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | gate:1 | repeat_success | 1 | 19 | 14.55 | GateDie k=1 |
| 8 | trait:3 | appearance | 2 | 19 | 14.65 | 공개 활성/잔해: 성공 아님 |
| 8 | trait:3 | first_success | 2 | 24 | 18.99 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 8 | f_clus | unlock | 2 | 27 | 21.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | f_frost | unlock | 2 | 27 | 21.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | f_harpoon | unlock | 2 | 27 | 21.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | f_laser | unlock | 2 | 27 | 21.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | f_missile | unlock | 2 | 27 | 21.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | f_tesla | unlock | 2 | 27 | 21.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | trait:3 | repeat_success | 2 | 28 | 22.45 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 8 | c_find | unlock | 2 | 28 | 22.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | c_fuel | buy | 2 | 28 | 22.53 | NodeBought |
| 8 | d_n | unlock | 2 | 28 | 22.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | f_frost | buy | 2 | 28 | 22.53 | NodeBought |
| 8 | ff_a | unlock | 2 | 28 | 22.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | form | buy | 2 | 28 | 22.53 | NodeBought:f_frost |
| 8 | m3_gate | unlock | 2 | 28 | 22.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | m3_heat | unlock | 2 | 28 | 22.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | o_wide | unlock | 2 | 28 | 22.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | v_legfuel | unlock | 2 | 28 | 22.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | form | first_proc | 0 | 29 | 22.91 | 주포 피해 증가 (각성·연계 포함) |
| 8 | form:5 | first_proc | 0 | 29 | 22.91 | dmgBy[0] 증가 |
| 8 | convoy | repeat_success | 2 | 29 | 23.13 | Broke: 호송 잔해 회수 |
| 8 | c_crit | unlock | 2 | 29 | 23.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | c_double | unlock | 2 | 29 | 23.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | c_first | buy | 2 | 29 | 23.46 | NodeBought |
| 8 | c_spd | buy | 2 | 29 | 23.46 | NodeBought |
| 8 | c_spin | unlock | 2 | 29 | 23.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | d_mag | unlock | 2 | 29 | 23.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | e_att | unlock | 2 | 29 | 23.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | e_chip | unlock | 2 | 29 | 23.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | e_chip | buy | 2 | 29 | 23.46 | NodeBought |
| 8 | e_moonv | unlock | 2 | 29 | 23.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | e_moonv | buy | 2 | 29 | 23.46 | NodeBought |
| 8 | e_storm | unlock | 2 | 29 | 23.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | e_talk | unlock | 2 | 29 | 23.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | e_val | buy | 2 | 29 | 23.46 | NodeBought |
| 8 | e_vault | unlock | 2 | 29 | 23.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | e_vault | buy | 2 | 29 | 23.46 | NodeBought |
| 8 | o_wide | buy | 2 | 29 | 23.46 | NodeBought |
| 8 | t_line | unlock | 2 | 29 | 23.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | v_launch | unlock | 2 | 29 | 23.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | v_launch | buy | 2 | 29 | 23.46 | NodeBought |
| 8 | w_orb | buy | 2 | 29 | 23.46 | NodeBought |
| 8 | w_orb_p | unlock | 2 | 29 | 23.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | w_orb_u | unlock | 2 | 29 | 23.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | damage:1 | first_proc | 2 | 30 | 23.95 | dmgBy[1] 증가 |
| 8 | gate:2 | first_success | 2 | 30 | 24.28 | GateDie k=1 |
| 8 | planet:5 | arrival | 3 | 30 | 24.29 | 실제 궤도 진입 |
| 8 | w_mine | unlock | 3 | 30 | 24.29 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | w_orb_q | unlock | 3 | 30 | 24.29 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | w_slot2 | unlock | 3 | 30 | 24.29 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | z_belt | unlock | 3 | 30 | 24.29 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | gate:2 | repeat_success | 2 | 31 | 25.05 | GateDie k=1 |
| 8 | trait:4 | appearance | 3 | 31 | 25.14 | 공개 활성/잔해: 성공 아님 |
| 8 | ff_a | buy | 3 | 40 | 33.49 | NodeBought |
| 8 | ff_b | unlock | 3 | 40 | 33.49 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | ff_b | buy | 3 | 40 | 33.49 | NodeBought |
| 8 | ff_c | unlock | 3 | 40 | 33.49 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | m2_fuel | unlock | 3 | 40 | 33.49 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | m2_lens | buy | 3 | 40 | 33.49 | NodeBought |
| 8 | m2_pow | buy | 3 | 40 | 33.49 | NodeBought |
| 8 | m2_rate | unlock | 3 | 40 | 33.49 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | m2_rate | buy | 3 | 40 | 33.49 | NodeBought |
| 8 | w_whip | buy | 3 | 40 | 33.49 | NodeBought |
| 8 | w_whip_p | unlock | 3 | 40 | 33.49 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | w_whip_u | unlock | 3 | 40 | 33.49 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | damage:2 | first_proc | 0 | 41 | 33.87 | dmgBy[2] 증가 |
| 8 | b_br | unlock | 3 | 41 | 34.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | b_br | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | b_cap | unlock | 3 | 41 | 34.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | b_cap | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | b_chain | unlock | 3 | 41 | 34.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | b_ignite | unlock | 3 | 41 | 34.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | b_n | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | b_tank | unlock | 3 | 41 | 34.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | c_big | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | c_crit | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | c_double | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | c_find | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | c_over | unlock | 3 | 41 | 34.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | c_over | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | c_spin | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | d_mag | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | d_n | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | e_att | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | e_brink | unlock | 3 | 41 | 34.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | e_brink | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | e_convoy | unlock | 3 | 41 | 34.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | e_convoy | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | e_guard | unlock | 3 | 41 | 34.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | e_guard | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | e_save | unlock | 3 | 41 | 34.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | e_save | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | e_storm | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | e_talk | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | e_used | unlock | 3 | 41 | 34.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | e_used | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | h_markhop | unlock | 3 | 41 | 34.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | h_salvo | unlock | 3 | 41 | 34.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | k_supply | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | m2_fuel | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | m3_gate | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | m3_heat | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | mg_chill | unlock | 3 | 41 | 34.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | mg_chill | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | mg_gold | unlock | 3 | 41 | 34.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | mg_gold | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | mg_mark | unlock | 3 | 41 | 34.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | mg_mark | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | mg_push | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | t_line | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | t_rover | unlock | 3 | 41 | 34.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | t_rover | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | v_legfuel | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | v_volley | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | w_orb_p | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | w_orb_u | buy | 3 | 41 | 34.40 | NodeBought |
| 8 | damage:9 | first_proc | 1 | 42 | 34.79 | dmgBy[9] 증가 |
| 8 | drone | first_success | 1 | 42 | 34.79 | 드론 회수 수입>0 (처치 귀속은 미측정) |
| 8 | blackhole | first_proc | 2 | 42 | 34.82 | dmgBy[11] 증가: 실제 피해 |
| 8 | damage:11 | first_proc | 2 | 42 | 34.82 | dmgBy[11] 증가 |
| 8 | blackhole | first_success | 3 | 42 | 35.04 | Release: 흡수 잔해 44개 회수 |
| 8 | trait:4 | first_success | 3 | 42 | 35.13 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 8 | blackhole | repeat_success | 3 | 42 | 35.24 | Release: 흡수 잔해 80개 회수 |
| 8 | b_rock | unlock | 3 | 42 | 35.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | t_ore | unlock | 3 | 42 | 35.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | v_arrive | unlock | 3 | 42 | 35.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | v_chase | unlock | 3 | 42 | 35.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | y_weapval | unlock | 3 | 42 | 35.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | z_belt | buy | 3 | 42 | 35.37 | NodeBought |
| 8 | trait:4 | repeat_success | 3 | 43 | 36.04 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 8 | b_rock | buy | 3 | 43 | 36.42 | NodeBought |
| 8 | ff_c | buy | 3 | 43 | 36.42 | NodeBought |
| 8 | mg_crush | unlock | 3 | 43 | 36.42 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | mg_link | unlock | 3 | 43 | 36.42 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | w_mine | buy | 3 | 43 | 36.42 | NodeBought |
| 8 | w_whip_u | buy | 3 | 43 | 36.42 | NodeBought |
| 8 | damage:4 | first_proc | 2 | 44 | 36.84 | dmgBy[4] 증가 |
| 8 | t_ore | buy | 3 | 44 | 37.54 | NodeBought |
| 8 | t_vein | unlock | 3 | 44 | 37.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | v_arrive | buy | 3 | 44 | 37.54 | NodeBought |
| 8 | v_chase | buy | 3 | 44 | 37.54 | NodeBought |
| 8 | w_orb_q | buy | 3 | 44 | 37.54 | NodeBought |
| 8 | w_whip_p | buy | 3 | 44 | 37.54 | NodeBought |
| 8 | mg_crush | buy | 3 | 45 | 38.69 | NodeBought |
| 8 | mg_link | buy | 3 | 45 | 38.69 | NodeBought |
| 8 | t_vein | buy | 3 | 45 | 38.69 | NodeBought |
| 8 | w_slot2 | buy | 3 | 45 | 38.69 | NodeBought |
| 8 | y_weapval | buy | 3 | 45 | 38.69 | NodeBought |
| 8 | gate:5 | first_success | 3 | 46 | 39.51 | GateDie k=1 |
| 8 | planet:12 | arrival | 4 | 46 | 39.52 | 실제 궤도 진입 |
| 8 | x_route_claw | unlock | 4 | 46 | 39.52 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | trait:13 | appearance | 4 | 46 | 39.54 | 공개 활성/잔해: 성공 아님 |
| 8 | trait:13 | first_success | 4 | 46 | 39.54 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 8 | trait:13 | repeat_success | 4 | 46 | 39.54 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 8 | gate:5 | repeat_success | 3 | 47 | 40.61 | GateDie k=1 |
| 8 | b_chain | buy | 4 | 48 | 42.26 | NodeBought |
| 8 | b_ignite | buy | 4 | 49 | 43.46 | NodeBought |
| 8 | b_tank | buy | 4 | 49 | 43.46 | NodeBought |
| 8 | k_eco | unlock | 4 | 49 | 43.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | mg_ember | unlock | 4 | 49 | 43.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | mg_ember | buy | 4 | 49 | 43.46 | NodeBought |
| 8 | damage:10 | first_proc | 2 | 50 | 43.86 | dmgBy[10] 증가 |
| 8 | b_pf | unlock | 4 | 50 | 44.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | b_pf | buy | 4 | 50 | 44.67 | NodeBought |
| 8 | b_pr | unlock | 4 | 50 | 44.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | b_pr | buy | 4 | 50 | 44.67 | NodeBought |
| 8 | c_magnet | unlock | 4 | 50 | 44.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | c_magnet | buy | 4 | 50 | 44.67 | NodeBought |
| 8 | d_escort | unlock | 4 | 50 | 44.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | d_escort | buy | 4 | 50 | 44.67 | NodeBought |
| 8 | d_grade | unlock | 4 | 50 | 44.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | d_grade | buy | 4 | 50 | 44.67 | NodeBought |
| 8 | d_reach | unlock | 4 | 50 | 44.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | d_reach | buy | 4 | 50 | 44.67 | NodeBought |
| 8 | d_sig | unlock | 4 | 50 | 44.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | d_sig | buy | 4 | 50 | 44.67 | NodeBought |
| 8 | d_spd | unlock | 4 | 50 | 44.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | d_spd | buy | 4 | 50 | 44.67 | NodeBought |
| 8 | s_tanker | unlock | 4 | 50 | 44.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | s_tanker | buy | 4 | 50 | 44.67 | NodeBought |
| 8 | x_arm_drone | unlock | 4 | 50 | 44.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | x_claw_arm | unlock | 4 | 50 | 44.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | e_shop | unlock | 4 | 51 | 45.89 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | e_shop | buy | 4 | 51 | 45.89 | NodeBought |
| 8 | gate:12 | first_success | 4 | 52 | 46.64 | GateDie k=1 |
| 8 | b_pack | unlock | 5 | 52 | 46.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | d_fix | unlock | 5 | 52 | 46.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | ff_x | unlock | 5 | 52 | 46.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | k_claw | unlock | 5 | 52 | 46.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | planet:3 | arrival | 5 | 52 | 46.65 | 실제 궤도 진입 |
| 8 | trait:5 | appearance | 5 | 52 | 46.65 | 공개 활성/잔해: 성공 아님 |
| 8 | w_mine_p | unlock | 5 | 52 | 46.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | w_mine_u | unlock | 5 | 52 | 46.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | w_orb_a | unlock | 5 | 52 | 46.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | w_whip_q | unlock | 5 | 52 | 46.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | x_bh_eco | unlock | 5 | 52 | 46.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | z_jup | unlock | 5 | 52 | 46.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | b_long | unlock | 5 | 52 | 47.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | t_spot | unlock | 5 | 52 | 47.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | v_sweep | unlock | 5 | 52 | 47.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | y_holeval | unlock | 5 | 52 | 47.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | z_jup | buy | 5 | 52 | 47.13 | NodeBought |
| 8 | gate:12 | repeat_success | 4 | 53 | 47.77 | GateDie k=1 |
| 8 | awaken | buy | 5 | 53 | 48.48 | AwkOwned |
| 8 | ff_x | buy | 5 | 53 | 48.48 | NodeBought |
| 8 | v_sweep | buy | 5 | 53 | 48.48 | NodeBought |
| 8 | w_mine_p | buy | 5 | 53 | 48.48 | NodeBought |
| 8 | w_mine_u | buy | 5 | 53 | 48.48 | NodeBought |
| 8 | w_whip_q | buy | 5 | 53 | 48.48 | NodeBought |
| 8 | awaken | trigger | 5 | 54 | 49.18 | awakenCount 증가: 피해 귀속은 미측정 |
| 8 | k_claw | buy | 5 | 54 | 49.83 | NodeBought |
| 8 | t_spot | buy | 5 | 54 | 49.83 | NodeBought |
| 8 | w_orb_a | buy | 5 | 54 | 49.83 | NodeBought |
| 8 | y_holeval | buy | 5 | 54 | 49.83 | NodeBought |
| 8 | b_det | unlock | 5 | 55 | 51.02 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | b_det | buy | 5 | 55 | 51.02 | NodeBought |
| 8 | convoy2 | buy | 5 | 55 | 51.02 | e_convoy>=3 |
| 8 | l_luck | unlock | 5 | 55 | 51.02 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | s_recycle | unlock | 5 | 55 | 51.02 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | s_recycle | buy | 5 | 55 | 51.02 | NodeBought |
| 8 | s_speed | unlock | 5 | 55 | 51.02 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | s_speed | buy | 5 | 55 | 51.02 | NodeBought |
| 8 | b_long | buy | 5 | 56 | 52.31 | NodeBought |
| 8 | b_pack | buy | 5 | 56 | 52.31 | NodeBought |
| 8 | d_fix | buy | 5 | 56 | 52.31 | NodeBought |
| 8 | k_eco | buy | 5 | 56 | 52.31 | NodeBought |
| 8 | l_again | unlock | 5 | 56 | 52.31 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | l_luck | buy | 5 | 56 | 52.31 | NodeBought |
| 8 | q_gold | unlock | 5 | 56 | 52.31 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | q_gold | buy | 5 | 56 | 52.31 | NodeBought |
| 8 | x_arm_drone | buy | 5 | 56 | 52.31 | NodeBought |
| 8 | x_claw_arm | buy | 5 | 56 | 52.31 | NodeBought |
| 8 | x_drone_bh | unlock | 5 | 56 | 52.31 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | x_route_claw | buy | 5 | 56 | 52.31 | NodeBought |
| 8 | l_free | unlock | 5 | 57 | 53.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | l_jack | unlock | 5 | 57 | 53.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | x_drone_bh | buy | 5 | 57 | 53.65 | NodeBought |
| 8 | gate:3 | first_success | 5 | 59 | 55.55 | GateDie k=1 |
| 8 | d_pair | unlock | 6 | 59 | 55.56 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | i_claw | unlock | 6 | 59 | 55.56 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | i_eco | unlock | 6 | 59 | 55.56 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | planet:13 | arrival | 6 | 59 | 55.56 | 실제 궤도 진입 |
| 8 | trait:14 | appearance | 6 | 59 | 55.57 | 공개 활성/잔해: 성공 아님 |
| 8 | trait:14 | first_success | 6 | 59 | 55.59 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 8 | trait:14 | repeat_success | 6 | 59 | 55.69 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 8 | d_pair | buy | 6 | 59 | 56.35 | NodeBought |
| 8 | i_drone | unlock | 6 | 59 | 56.35 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | l_again | buy | 6 | 59 | 56.35 | NodeBought |
| 8 | l_free | buy | 6 | 59 | 56.35 | NodeBought |
| 8 | l_jack | buy | 6 | 59 | 56.35 | NodeBought |
| 8 | l_wild | unlock | 6 | 59 | 56.35 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | q_debt | unlock | 6 | 59 | 56.35 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | q_debt | buy | 6 | 59 | 56.35 | NodeBought |
| 8 | x_bh_eco | buy | 6 | 59 | 56.35 | NodeBought |
| 8 | gate:3 | repeat_success | 5 | 60 | 56.89 | GateDie k=1 |
| 8 | i_claw | buy | 6 | 60 | 57.75 | NodeBought |
| 8 | i_drone | buy | 6 | 60 | 57.75 | NodeBought |
| 8 | i_eco | buy | 6 | 60 | 57.75 | NodeBought |
| 8 | l_wild | buy | 6 | 60 | 57.75 | NodeBought |
| 8 | gate:13 | first_success | 6 | 62 | 59.71 | GateDie k=1 |
| 8 | k_after | unlock | 7 | 62 | 59.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | k_bh | unlock | 7 | 62 | 59.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | k_drone | unlock | 7 | 62 | 59.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | m3_awk | unlock | 7 | 62 | 59.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | m3_twin | unlock | 7 | 62 | 59.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | mg_arc | unlock | 7 | 62 | 59.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | mg_collapse | unlock | 7 | 62 | 59.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | mg_shard | unlock | 7 | 62 | 59.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | planet:4 | arrival | 7 | 62 | 59.72 | 실제 궤도 진입 |
| 8 | w_mine_q | unlock | 7 | 62 | 59.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | w_orb_e | unlock | 7 | 62 | 59.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | w_whip_a | unlock | 7 | 62 | 59.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | z_sat | unlock | 7 | 62 | 59.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | trait:6 | appearance | 7 | 62 | 59.96 | 공개 활성/잔해: 성공 아님 |
| 8 | trait:6 | first_success | 7 | 62 | 59.97 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 8 | trait:6 | repeat_success | 7 | 62 | 60.13 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 8 | gate:13 | repeat_success | 6 | 63 | 61.08 | GateDie k=1 |
| 8 | gate:4 | first_success | 7 | 63 | 61.13 | GateDie k=1 |
| 8 | d_fact | unlock | 8 | 63 | 61.14 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | k_route | unlock | 8 | 63 | 61.14 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | mg_drone | unlock | 8 | 63 | 61.14 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | planet:14 | arrival | 8 | 63 | 61.14 | 실제 궤도 진입 |
| 8 | q_meteor | unlock | 8 | 63 | 61.14 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | trait:15 | appearance | 8 | 63 | 61.16 | 공개 활성/잔해: 성공 아님 |
| 8 | trait:15 | first_success | 8 | 63 | 61.16 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 8 | trait:15 | repeat_success | 8 | 63 | 61.16 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 8 | c_frzx | unlock | 8 | 63 | 61.90 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | c_frzx | buy | 8 | 63 | 61.90 | NodeBought |
| 8 | m3_awk | buy | 8 | 63 | 61.90 | NodeBought |
| 8 | m3_twin | buy | 8 | 63 | 61.90 | NodeBought |
| 8 | mg_omen | unlock | 8 | 63 | 61.90 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | s_cell | unlock | 8 | 63 | 61.90 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | t_ice | unlock | 8 | 63 | 61.90 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | v_front | unlock | 8 | 63 | 61.90 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | w_mine_q | buy | 8 | 63 | 61.90 | NodeBought |
| 8 | w_orb_e | buy | 8 | 63 | 61.90 | NodeBought |
| 8 | w_whip_a | buy | 8 | 63 | 61.90 | NodeBought |
| 8 | y_dronecrit | unlock | 8 | 63 | 61.90 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | y_dronecrit | buy | 8 | 63 | 61.90 | NodeBought |
| 8 | z_sat | buy | 8 | 63 | 61.90 | NodeBought |
| 8 | gate:4 | repeat_success | 7 | 64 | 62.50 | GateDie k=1 |
| 8 | mg_arc | buy | 8 | 64 | 63.35 | NodeBought |
| 8 | mg_collapse | buy | 8 | 64 | 63.35 | NodeBought |
| 8 | mg_shard | buy | 8 | 64 | 63.35 | NodeBought |
| 8 | t_ice | buy | 8 | 64 | 63.35 | NodeBought |
| 8 | v_front | buy | 8 | 64 | 63.35 | NodeBought |
| 8 | d_fact | buy | 8 | 65 | 64.82 | NodeBought |
| 8 | i_bh | unlock | 8 | 65 | 64.82 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | i_bh | buy | 8 | 65 | 64.82 | NodeBought |
| 8 | k_after | buy | 8 | 65 | 64.82 | NodeBought |
| 8 | k_bh | buy | 8 | 65 | 64.82 | NodeBought |
| 8 | k_drone | buy | 8 | 65 | 64.82 | NodeBought |
| 8 | mg_drone | buy | 8 | 65 | 64.82 | NodeBought |
| 8 | mg_omen | buy | 8 | 65 | 64.82 | NodeBought |
| 8 | q_meteor | buy | 8 | 65 | 64.82 | NodeBought |
| 8 | s_cell | buy | 8 | 65 | 64.82 | NodeBought |
| 8 | i_route | unlock | 8 | 66 | 66.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | i_route | buy | 8 | 66 | 66.37 | NodeBought |
| 8 | k_route | buy | 8 | 66 | 66.37 | NodeBought |
| 8 | gate:14 | first_success | 8 | 69 | 70.37 | GateDie k=1 |
| 8 | planet:6 | arrival | 9 | 69 | 70.38 | 실제 궤도 진입 |
| 8 | w_mine_a | unlock | 9 | 69 | 70.38 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | w_whip_e | unlock | 9 | 69 | 70.38 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | z_ura | unlock | 9 | 69 | 70.38 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | b_echo | unlock | 9 | 69 | 70.96 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | b_echo | buy | 9 | 69 | 70.96 | NodeBought |
| 8 | c_shard | unlock | 9 | 69 | 70.96 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | c_shard | buy | 9 | 69 | 70.96 | NodeBought |
| 8 | t_cryst | unlock | 9 | 69 | 70.96 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | t_cryst | buy | 9 | 69 | 70.96 | NodeBought |
| 8 | v_reclaim | unlock | 9 | 69 | 70.96 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | v_reclaim | buy | 9 | 69 | 70.96 | NodeBought |
| 8 | w_mine_a | buy | 9 | 69 | 70.96 | NodeBought |
| 8 | w_whip_e | buy | 9 | 69 | 70.96 | NodeBought |
| 8 | y_chainval | unlock | 9 | 69 | 70.96 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | y_chainval | buy | 9 | 69 | 70.96 | NodeBought |
| 8 | z_ura | buy | 9 | 69 | 70.96 | NodeBought |
| 8 | gate:14 | repeat_success | 8 | 70 | 71.69 | GateDie k=1 |
| 8 | trait:7 | appearance | 9 | 72 | 75.85 | 공개 활성/잔해: 성공 아님 |
| 8 | gate:6 | first_success | 9 | 74 | 78.36 | GateDie k=1 |
| 8 | k_vault | unlock | 10 | 74 | 78.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | planet:7 | arrival | 10 | 74 | 78.37 | 실제 궤도 진입 |
| 8 | q_sling | unlock | 10 | 74 | 78.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | w_mine_e | unlock | 10 | 74 | 78.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | z_nep | unlock | 10 | 74 | 78.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | trait:8 | appearance | 10 | 74 | 78.50 | 공개 활성/잔해: 성공 아님 |
| 8 | gate:6 | repeat_success | 9 | 75 | 79.89 | GateDie k=1 |
| 8 | d_gate | unlock | 10 | 75 | 80.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | g_tri | unlock | 10 | 75 | 80.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | t_gust | unlock | 10 | 75 | 80.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | t_gust | buy | 10 | 75 | 80.63 | NodeBought |
| 8 | w_mine_e | buy | 10 | 75 | 80.63 | NodeBought |
| 8 | y_blastgate | unlock | 10 | 75 | 80.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | z_nep | buy | 10 | 75 | 80.63 | NodeBought |
| 8 | d_gate | buy | 10 | 76 | 82.27 | NodeBought |
| 8 | g_tri | buy | 10 | 76 | 82.27 | NodeBought |
| 8 | k_vault | buy | 10 | 76 | 82.27 | NodeBought |
| 8 | q_sling | buy | 10 | 76 | 82.27 | NodeBought |
| 8 | y_blastgate | buy | 10 | 76 | 82.27 | NodeBought |
| 8 | gate:7 | first_success | 10 | 79 | 86.75 | GateDie k=1 |
| 8 | mg_echo | unlock | 11 | 79 | 86.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | planet:8 | arrival | 11 | 79 | 86.76 | 실제 궤도 진입 |
| 8 | q_rock | unlock | 11 | 79 | 86.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | w_orb_x | unlock | 11 | 79 | 86.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | z_kui | unlock | 11 | 79 | 86.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | trait:9 | appearance | 11 | 79 | 86.85 | 공개 활성/잔해: 성공 아님 |
| 8 | trait:9 | first_success | 11 | 79 | 86.86 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 8 | trait:9 | repeat_success | 11 | 79 | 87.04 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 8 | gate:7 | repeat_success | 10 | 80 | 88.32 | GateDie k=1 |
| 8 | c_pierce | unlock | 11 | 80 | 88.70 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | e_relic | unlock | 11 | 80 | 88.70 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | t_comet | unlock | 11 | 80 | 88.70 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | z_kui | buy | 11 | 80 | 88.70 | NodeBought |
| 8 | c_pierce | buy | 11 | 81 | 90.38 | NodeBought |
| 8 | e_relic | buy | 11 | 81 | 90.38 | NodeBought |
| 8 | t_comet | buy | 11 | 81 | 90.38 | NodeBought |
| 8 | w_orb_x | buy | 11 | 81 | 90.38 | NodeBought |
| 8 | mg_echo | buy | 11 | 82 | 92.12 | NodeBought |
| 8 | q_rock | buy | 11 | 82 | 92.12 | NodeBought |
| 8 | gate:8 | first_success | 11 | 84 | 95.02 | GateDie k=1 |
| 8 | m3_core | unlock | 12 | 84 | 95.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | mg_core | unlock | 12 | 84 | 95.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | o_mega | unlock | 12 | 84 | 95.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | planet:9 | arrival | 12 | 84 | 95.03 | 실제 궤도 진입 |
| 8 | w_whip_x | unlock | 12 | 84 | 95.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | z_oort | unlock | 12 | 84 | 95.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | trait:10 | appearance | 12 | 84 | 95.10 | 공개 활성/잔해: 성공 아님 |
| 8 | gate:8 | repeat_success | 11 | 85 | 96.64 | GateDie k=1 |
| 8 | b_knot | unlock | 12 | 85 | 97.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | m3_core | buy | 12 | 85 | 97.25 | NodeBought |
| 8 | t_knot | unlock | 12 | 85 | 97.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | w_mine_x | unlock | 12 | 85 | 97.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | w_whip_x | buy | 12 | 85 | 97.25 | NodeBought |
| 8 | y_holegate | unlock | 12 | 85 | 97.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | y_holegate | buy | 12 | 85 | 97.25 | NodeBought |
| 8 | z_oort | buy | 12 | 85 | 97.25 | NodeBought |
| 8 | trait:10 | first_success | 12 | 86 | 99.04 | DbgKnot 증가 |
| 8 | b_knot | buy | 12 | 86 | 99.11 | NodeBought |
| 8 | mg_core | buy | 12 | 86 | 99.11 | NodeBought |
| 8 | o_mega | buy | 12 | 86 | 99.11 | NodeBought |
| 8 | t_knot | buy | 12 | 86 | 99.11 | NodeBought |
| 8 | w_mine_x | buy | 12 | 86 | 99.11 | NodeBought |
| 8 | gate:9 | first_success | 12 | 88 | 102.34 | GateDie k=1 |
| 8 | planet:10 | arrival | 13 | 88 | 102.36 | 실제 궤도 진입 |
| 8 | z_helio | unlock | 13 | 88 | 102.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | trait:11 | appearance | 13 | 88 | 102.47 | 공개 활성/잔해: 성공 아님 |
| 8 | gate:9 | repeat_success | 12 | 89 | 104.16 | GateDie k=1 |
| 8 | b_nova | unlock | 13 | 90 | 106.35 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | e_wave | unlock | 13 | 90 | 106.35 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | t_rev | unlock | 13 | 90 | 106.35 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | z_helio | buy | 13 | 90 | 106.35 | NodeBought |
| 8 | b_nova | buy | 13 | 91 | 108.23 | NodeBought |
| 8 | e_wave | buy | 13 | 91 | 108.23 | NodeBought |
| 8 | t_rev | buy | 13 | 91 | 108.23 | NodeBought |
| 8 | gate:10 | first_success | 13 | 93 | 111.58 | GateDie k=1 |
| 8 | planet:11 | arrival | 14 | 93 | 111.59 | 실제 궤도 진입 |
| 8 | z_inter | unlock | 14 | 93 | 111.59 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | trait:12 | appearance | 14 | 93 | 111.66 | 공개 활성/잔해: 성공 아님 |
| 8 | trait:12 | first_success | 14 | 93 | 111.71 | DbgCal 증가 |
| 8 | trait:12 | repeat_success | 14 | 93 | 111.91 | DbgCal 증가 |
| 8 | gate:10 | repeat_success | 13 | 94 | 113.34 | GateDie k=1 |
| 8 | c_final | unlock | 14 | 95 | 115.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | c_final | buy | 14 | 95 | 115.88 | NodeBought |
| 8 | e_final | unlock | 14 | 95 | 115.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | t_cal | unlock | 14 | 95 | 115.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 8 | z_inter | buy | 14 | 95 | 115.88 | NodeBought |
| 8 | e_final | buy | 14 | 96 | 117.91 | NodeBought |
| 8 | t_cal | buy | 14 | 96 | 117.91 | NodeBought |
| 15 | c_fuel | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | c_pow | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | e_val | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | planet:0 | arrival | 0 | 1 | 0.37 | 실제 궤도 진입 |
| 15 | form:0 | first_proc | 0 | 1 | 0.37 | dmgBy[0] 증가 |
| 15 | trait:1 | appearance | 0 | 1 | 0.45 | 공개 활성/잔해: 성공 아님 |
| 15 | trait:1 | first_success | 0 | 1 | 0.61 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 15 | damage:12 | first_proc | 0 | 1 | 0.61 | dmgBy[12] 증가 |
| 15 | c_pow | buy | 0 | 1 | 0.72 | NodeBought |
| 15 | c_rad | unlock | 0 | 1 | 0.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | trait:1 | repeat_success | 0 | 2 | 1.33 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 15 | c_rad | buy | 0 | 2 | 1.44 | NodeBought |
| 15 | gate | first_success | 0 | 10 | 7.14 | GateDie k=1 |
| 15 | gate:0 | first_success | 0 | 10 | 7.14 | GateDie k=1 |
| 15 | c_first | unlock | 1 | 10 | 7.15 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | c_spd | unlock | 1 | 10 | 7.15 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | k_supply | unlock | 1 | 10 | 7.15 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | planet:1 | arrival | 1 | 10 | 7.15 | 실제 궤도 진입 |
| 15 | w_orb | unlock | 1 | 10 | 7.15 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | gate:0 | repeat_success | 0 | 11 | 7.70 | GateDie k=1 |
| 15 | trait:2 | appearance | 1 | 11 | 7.79 | 공개 활성/잔해: 성공 아님 |
| 15 | trait:2 | first_success | 1 | 11 | 8.05 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 15 | trait:2 | repeat_success | 1 | 12 | 8.96 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 15 | damage:10 | first_proc | 1 | 12 | 8.96 | dmgBy[10] 증가 |
| 15 | c_fuel | buy | 1 | 12 | 9.26 | NodeBought |
| 15 | c_spd | buy | 1 | 12 | 9.26 | NodeBought |
| 15 | o_wide | unlock | 1 | 12 | 9.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | v_launch | unlock | 1 | 12 | 9.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | convoy | first_success | 1 | 13 | 9.93 | Broke: 호송 잔해 회수 |
| 15 | c_first | buy | 1 | 13 | 10.37 | NodeBought |
| 15 | e_chip | unlock | 1 | 13 | 10.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | e_val | buy | 1 | 13 | 10.37 | NodeBought |
| 15 | e_vault | unlock | 1 | 13 | 10.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | t_line | unlock | 1 | 13 | 10.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | w_orb | buy | 1 | 13 | 10.37 | NodeBought |
| 15 | damage:1 | first_proc | 0 | 14 | 10.81 | dmgBy[1] 증가 |
| 15 | convoy | repeat_success | 1 | 14 | 10.89 | Broke: 호송 잔해 회수 |
| 15 | e_chip | buy | 1 | 14 | 11.53 | NodeBought |
| 15 | e_moonv | unlock | 1 | 14 | 11.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | e_moonv | buy | 1 | 14 | 11.53 | NodeBought |
| 15 | e_vault | buy | 1 | 14 | 11.53 | NodeBought |
| 15 | o_wide | buy | 1 | 14 | 11.53 | NodeBought |
| 15 | t_line | buy | 1 | 14 | 11.53 | NodeBought |
| 15 | v_launch | buy | 1 | 14 | 11.53 | NodeBought |
| 15 | gate:1 | first_success | 1 | 15 | 12.03 | GateDie k=1 |
| 15 | b_n | unlock | 2 | 15 | 12.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | c_big | unlock | 2 | 15 | 12.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | c_find | unlock | 2 | 15 | 12.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | d_mag | unlock | 2 | 15 | 12.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | d_n | unlock | 2 | 15 | 12.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | e_att | unlock | 2 | 15 | 12.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | e_storm | unlock | 2 | 15 | 12.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | e_talk | unlock | 2 | 15 | 12.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | m2_lens | unlock | 2 | 15 | 12.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | m2_pow | unlock | 2 | 15 | 12.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | mg_push | unlock | 2 | 15 | 12.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | planet:2 | arrival | 2 | 15 | 12.04 | 실제 궤도 진입 |
| 15 | v_legfuel | unlock | 2 | 15 | 12.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | v_volley | unlock | 2 | 15 | 12.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | w_orb_p | unlock | 2 | 15 | 12.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | w_orb_u | unlock | 2 | 15 | 12.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | w_whip | unlock | 2 | 15 | 12.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | trait:3 | appearance | 2 | 15 | 12.04 | 공개 활성/잔해: 성공 아님 |
| 15 | gate:1 | repeat_success | 1 | 16 | 13.09 | GateDie k=1 |
| 15 | k_supply | buy | 2 | 16 | 13.75 | NodeBought |
| 15 | f_frost | buy | 2 | 17 | 14.89 | NodeBought |
| 15 | f_frost | unlock | 2 | 17 | 14.89 | 구매 성공으로 접근 가능 확인 (이전 관측 없을 때 상한 시각) |
| 15 | ff_a | unlock | 2 | 17 | 14.89 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | form | buy | 2 | 17 | 14.89 | NodeBought:f_frost |
| 15 | m3_gate | unlock | 2 | 17 | 14.89 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | m3_heat | unlock | 2 | 17 | 14.89 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | form | first_proc | 0 | 18 | 15.27 | 주포 피해 증가 (각성·연계 포함) |
| 15 | form:5 | first_proc | 0 | 18 | 15.27 | dmgBy[0] 증가 |
| 15 | gate:2 | first_success | 2 | 18 | 15.74 | GateDie k=1 |
| 15 | planet:5 | arrival | 3 | 18 | 15.75 | 실제 궤도 진입 |
| 15 | w_mine | unlock | 3 | 18 | 15.75 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | w_orb_q | unlock | 3 | 18 | 15.75 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | w_slot2 | unlock | 3 | 18 | 15.75 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | z_belt | unlock | 3 | 18 | 15.75 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | trait:4 | appearance | 3 | 18 | 15.83 | 공개 활성/잔해: 성공 아님 |
| 15 | gate:2 | repeat_success | 2 | 19 | 16.84 | GateDie k=1 |
| 15 | trait:3 | first_success | 2 | 20 | 17.91 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 15 | trait:3 | repeat_success | 2 | 22 | 20.27 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 15 | trait:4 | first_success | 3 | 28 | 27.70 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 15 | b_ignite | unlock | 3 | 28 | 27.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | c_big | buy | 3 | 28 | 27.88 | NodeBought |
| 15 | c_crit | unlock | 3 | 28 | 27.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | c_crit | buy | 3 | 28 | 27.88 | NodeBought |
| 15 | c_double | unlock | 3 | 28 | 27.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | c_double | buy | 3 | 28 | 27.88 | NodeBought |
| 15 | c_over | unlock | 3 | 28 | 27.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | c_spin | unlock | 3 | 28 | 27.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | ff_a | buy | 3 | 28 | 27.88 | NodeBought |
| 15 | ff_b | unlock | 3 | 28 | 27.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | ff_b | buy | 3 | 28 | 27.88 | NodeBought |
| 15 | ff_c | unlock | 3 | 28 | 27.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | m2_fuel | unlock | 3 | 28 | 27.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | m2_fuel | buy | 3 | 28 | 27.88 | NodeBought |
| 15 | m2_lens | buy | 3 | 28 | 27.88 | NodeBought |
| 15 | m2_pow | buy | 3 | 28 | 27.88 | NodeBought |
| 15 | m2_rate | unlock | 3 | 28 | 27.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | m2_rate | buy | 3 | 28 | 27.88 | NodeBought |
| 15 | m3_gate | buy | 3 | 28 | 27.88 | NodeBought |
| 15 | m3_heat | buy | 3 | 28 | 27.88 | NodeBought |
| 15 | mg_chill | unlock | 3 | 28 | 27.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | mg_mark | unlock | 3 | 28 | 27.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | w_orb_u | buy | 3 | 28 | 27.88 | NodeBought |
| 15 | w_whip | buy | 3 | 28 | 27.88 | NodeBought |
| 15 | w_whip_p | unlock | 3 | 28 | 27.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | w_whip_u | unlock | 3 | 28 | 27.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | damage:2 | first_proc | 1 | 29 | 28.27 | dmgBy[2] 증가 |
| 15 | trait:4 | repeat_success | 3 | 29 | 28.72 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 15 | e_storm | buy | 3 | 29 | 29.12 | NodeBought |
| 15 | mg_chill | buy | 3 | 29 | 29.12 | NodeBought |
| 15 | mg_gold | unlock | 3 | 29 | 29.12 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | mg_gold | buy | 3 | 29 | 29.12 | NodeBought |
| 15 | mg_mark | buy | 3 | 29 | 29.12 | NodeBought |
| 15 | mg_push | buy | 3 | 29 | 29.12 | NodeBought |
| 15 | t_rover | unlock | 3 | 29 | 29.12 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | t_rover | buy | 3 | 29 | 29.12 | NodeBought |
| 15 | w_orb_p | buy | 3 | 29 | 29.12 | NodeBought |
| 15 | b_br | unlock | 3 | 30 | 30.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | b_br | buy | 3 | 30 | 30.36 | NodeBought |
| 15 | b_cap | unlock | 3 | 30 | 30.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | b_cap | buy | 3 | 30 | 30.36 | NodeBought |
| 15 | b_chain | unlock | 3 | 30 | 30.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | b_n | buy | 3 | 30 | 30.36 | NodeBought |
| 15 | b_tank | unlock | 3 | 30 | 30.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | c_find | buy | 3 | 30 | 30.36 | NodeBought |
| 15 | c_over | buy | 3 | 30 | 30.36 | NodeBought |
| 15 | c_spin | buy | 3 | 30 | 30.36 | NodeBought |
| 15 | d_mag | buy | 3 | 30 | 30.36 | NodeBought |
| 15 | d_n | buy | 3 | 30 | 30.36 | NodeBought |
| 15 | e_att | buy | 3 | 30 | 30.36 | NodeBought |
| 15 | e_brink | unlock | 3 | 30 | 30.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | e_brink | buy | 3 | 30 | 30.36 | NodeBought |
| 15 | e_convoy | unlock | 3 | 30 | 30.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | e_convoy | buy | 3 | 30 | 30.36 | NodeBought |
| 15 | e_guard | unlock | 3 | 30 | 30.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | e_guard | buy | 3 | 30 | 30.36 | NodeBought |
| 15 | e_save | unlock | 3 | 30 | 30.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | e_save | buy | 3 | 30 | 30.36 | NodeBought |
| 15 | e_talk | buy | 3 | 30 | 30.36 | NodeBought |
| 15 | e_used | unlock | 3 | 30 | 30.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | e_used | buy | 3 | 30 | 30.36 | NodeBought |
| 15 | h_markhop | unlock | 3 | 30 | 30.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | h_salvo | unlock | 3 | 30 | 30.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | v_legfuel | buy | 3 | 30 | 30.36 | NodeBought |
| 15 | v_volley | buy | 3 | 30 | 30.36 | NodeBought |
| 15 | damage:9 | first_proc | 0 | 31 | 30.73 | dmgBy[9] 증가 |
| 15 | drone | first_success | 0 | 31 | 30.73 | 드론 회수 수입>0 (처치 귀속은 미측정) |
| 15 | blackhole | first_proc | 2 | 31 | 30.78 | dmgBy[11] 증가: 실제 피해 |
| 15 | damage:11 | first_proc | 2 | 31 | 30.78 | dmgBy[11] 증가 |
| 15 | blackhole | first_success | 3 | 31 | 31.17 | Release: 흡수 잔해 29개 회수 |
| 15 | blackhole | repeat_success | 3 | 31 | 31.31 | Release: 흡수 잔해 21개 회수 |
| 15 | b_rock | unlock | 3 | 31 | 31.71 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | ff_c | buy | 3 | 31 | 31.71 | NodeBought |
| 15 | t_ore | unlock | 3 | 31 | 31.71 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | v_arrive | unlock | 3 | 31 | 31.71 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | v_chase | unlock | 3 | 31 | 31.71 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | y_weapval | unlock | 3 | 31 | 31.71 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | z_belt | buy | 3 | 31 | 31.71 | NodeBought |
| 15 | b_rock | buy | 3 | 32 | 33.06 | NodeBought |
| 15 | mg_crush | unlock | 3 | 32 | 33.06 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | mg_link | unlock | 3 | 32 | 33.06 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | v_arrive | buy | 3 | 32 | 33.06 | NodeBought |
| 15 | v_chase | buy | 3 | 32 | 33.06 | NodeBought |
| 15 | w_mine | buy | 3 | 32 | 33.06 | NodeBought |
| 15 | w_orb_q | buy | 3 | 32 | 33.06 | NodeBought |
| 15 | w_whip_p | buy | 3 | 32 | 33.06 | NodeBought |
| 15 | w_whip_u | buy | 3 | 32 | 33.06 | NodeBought |
| 15 | damage:4 | first_proc | 2 | 33 | 33.47 | dmgBy[4] 증가 |
| 15 | t_ore | buy | 3 | 33 | 34.54 | NodeBought |
| 15 | t_vein | unlock | 3 | 33 | 34.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | t_vein | buy | 3 | 33 | 34.54 | NodeBought |
| 15 | w_slot2 | buy | 3 | 33 | 34.54 | NodeBought |
| 15 | y_weapval | buy | 3 | 33 | 34.54 | NodeBought |
| 15 | gate:5 | first_success | 3 | 34 | 35.45 | GateDie k=1 |
| 15 | planet:12 | arrival | 4 | 34 | 35.46 | 실제 궤도 진입 |
| 15 | x_route_claw | unlock | 4 | 34 | 35.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | trait:13 | appearance | 4 | 34 | 35.47 | 공개 활성/잔해: 성공 아님 |
| 15 | trait:13 | first_success | 4 | 34 | 35.48 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 15 | trait:13 | repeat_success | 4 | 34 | 35.48 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 15 | mg_crush | buy | 4 | 34 | 36.12 | NodeBought |
| 15 | mg_link | buy | 4 | 34 | 36.12 | NodeBought |
| 15 | gate:5 | repeat_success | 3 | 35 | 37.01 | GateDie k=1 |
| 15 | b_chain | buy | 4 | 36 | 39.34 | NodeBought |
| 15 | b_ignite | buy | 4 | 36 | 39.34 | NodeBought |
| 15 | b_pf | unlock | 4 | 36 | 39.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | b_pf | buy | 4 | 36 | 39.34 | NodeBought |
| 15 | b_pr | unlock | 4 | 36 | 39.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | b_pr | buy | 4 | 36 | 39.34 | NodeBought |
| 15 | b_tank | buy | 4 | 36 | 39.34 | NodeBought |
| 15 | c_magnet | unlock | 4 | 36 | 39.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | c_magnet | buy | 4 | 36 | 39.34 | NodeBought |
| 15 | d_escort | unlock | 4 | 36 | 39.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | d_escort | buy | 4 | 36 | 39.34 | NodeBought |
| 15 | d_grade | unlock | 4 | 36 | 39.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | d_grade | buy | 4 | 36 | 39.34 | NodeBought |
| 15 | d_reach | unlock | 4 | 36 | 39.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | d_reach | buy | 4 | 36 | 39.34 | NodeBought |
| 15 | d_sig | unlock | 4 | 36 | 39.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | d_sig | buy | 4 | 36 | 39.34 | NodeBought |
| 15 | d_spd | unlock | 4 | 36 | 39.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | d_spd | buy | 4 | 36 | 39.34 | NodeBought |
| 15 | e_shop | unlock | 4 | 36 | 39.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | e_shop | buy | 4 | 36 | 39.34 | NodeBought |
| 15 | k_eco | unlock | 4 | 36 | 39.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | mg_ember | unlock | 4 | 36 | 39.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | mg_ember | buy | 4 | 36 | 39.34 | NodeBought |
| 15 | s_tanker | unlock | 4 | 36 | 39.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | s_tanker | buy | 4 | 36 | 39.34 | NodeBought |
| 15 | x_arm_drone | unlock | 4 | 36 | 39.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | x_claw_arm | unlock | 4 | 36 | 39.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | b_det | unlock | 4 | 38 | 42.83 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | b_det | buy | 4 | 38 | 42.83 | NodeBought |
| 15 | l_luck | unlock | 4 | 38 | 42.83 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | s_recycle | unlock | 4 | 38 | 42.83 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | s_recycle | buy | 4 | 38 | 42.83 | NodeBought |
| 15 | s_speed | unlock | 4 | 38 | 42.83 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | s_speed | buy | 4 | 38 | 42.83 | NodeBought |
| 15 | gate:12 | first_success | 4 | 39 | 43.56 | GateDie k=1 |
| 15 | b_pack | unlock | 5 | 39 | 43.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | d_fix | unlock | 5 | 39 | 43.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | ff_x | unlock | 5 | 39 | 43.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | k_claw | unlock | 5 | 39 | 43.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | planet:3 | arrival | 5 | 39 | 43.57 | 실제 궤도 진입 |
| 15 | trait:5 | appearance | 5 | 39 | 43.57 | 공개 활성/잔해: 성공 아님 |
| 15 | w_mine_p | unlock | 5 | 39 | 43.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | w_mine_u | unlock | 5 | 39 | 43.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | w_orb_a | unlock | 5 | 39 | 43.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | w_whip_q | unlock | 5 | 39 | 43.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | x_bh_eco | unlock | 5 | 39 | 43.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | z_jup | unlock | 5 | 39 | 43.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | awaken | buy | 5 | 39 | 44.52 | AwkOwned |
| 15 | b_long | unlock | 5 | 39 | 44.52 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | ff_x | buy | 5 | 39 | 44.52 | NodeBought |
| 15 | t_spot | unlock | 5 | 39 | 44.52 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | v_sweep | unlock | 5 | 39 | 44.52 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | v_sweep | buy | 5 | 39 | 44.52 | NodeBought |
| 15 | w_mine_p | buy | 5 | 39 | 44.52 | NodeBought |
| 15 | w_mine_u | buy | 5 | 39 | 44.52 | NodeBought |
| 15 | w_whip_q | buy | 5 | 39 | 44.52 | NodeBought |
| 15 | y_holeval | unlock | 5 | 39 | 44.52 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | z_jup | buy | 5 | 39 | 44.52 | NodeBought |
| 15 | gate:12 | repeat_success | 4 | 40 | 45.15 | GateDie k=1 |
| 15 | awaken | trigger | 5 | 40 | 45.22 | awakenCount 증가: 피해 귀속은 미측정 |
| 15 | k_claw | buy | 5 | 40 | 46.37 | NodeBought |
| 15 | t_spot | buy | 5 | 40 | 46.37 | NodeBought |
| 15 | w_orb_a | buy | 5 | 40 | 46.37 | NodeBought |
| 15 | y_holeval | buy | 5 | 40 | 46.37 | NodeBought |
| 15 | b_long | buy | 5 | 41 | 48.12 | NodeBought |
| 15 | b_pack | buy | 5 | 41 | 48.12 | NodeBought |
| 15 | convoy2 | buy | 5 | 41 | 48.12 | e_convoy>=3 |
| 15 | d_fix | buy | 5 | 41 | 48.12 | NodeBought |
| 15 | k_eco | buy | 5 | 41 | 48.12 | NodeBought |
| 15 | l_again | unlock | 5 | 41 | 48.12 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | q_gold | unlock | 5 | 41 | 48.12 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | q_gold | buy | 5 | 41 | 48.12 | NodeBought |
| 15 | x_arm_drone | buy | 5 | 41 | 48.12 | NodeBought |
| 15 | x_claw_arm | buy | 5 | 41 | 48.12 | NodeBought |
| 15 | x_drone_bh | unlock | 5 | 41 | 48.12 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | x_drone_bh | buy | 5 | 41 | 48.12 | NodeBought |
| 15 | x_route_claw | buy | 5 | 41 | 48.12 | NodeBought |
| 15 | l_free | unlock | 5 | 42 | 49.96 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | l_jack | unlock | 5 | 42 | 49.96 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | l_luck | buy | 5 | 42 | 49.96 | NodeBought |
| 15 | gate:3 | first_success | 5 | 43 | 50.56 | GateDie k=1 |
| 15 | d_pair | unlock | 6 | 43 | 50.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | i_claw | unlock | 6 | 43 | 50.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | i_eco | unlock | 6 | 43 | 50.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | planet:13 | arrival | 6 | 43 | 50.57 | 실제 궤도 진입 |
| 15 | trait:14 | appearance | 6 | 43 | 50.58 | 공개 활성/잔해: 성공 아님 |
| 15 | trait:14 | first_success | 6 | 43 | 50.58 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 15 | trait:14 | repeat_success | 6 | 43 | 50.84 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 15 | l_free | buy | 6 | 43 | 51.83 | NodeBought |
| 15 | l_jack | buy | 6 | 43 | 51.83 | NodeBought |
| 15 | q_debt | unlock | 6 | 43 | 51.83 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | q_debt | buy | 6 | 43 | 51.83 | NodeBought |
| 15 | gate:3 | repeat_success | 5 | 44 | 52.42 | GateDie k=1 |
| 15 | gate:13 | first_success | 6 | 44 | 52.50 | GateDie k=1 |
| 15 | k_after | unlock | 7 | 44 | 52.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | k_bh | unlock | 7 | 44 | 52.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | k_drone | unlock | 7 | 44 | 52.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | m3_awk | unlock | 7 | 44 | 52.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | m3_twin | unlock | 7 | 44 | 52.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | mg_arc | unlock | 7 | 44 | 52.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | mg_collapse | unlock | 7 | 44 | 52.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | mg_shard | unlock | 7 | 44 | 52.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | planet:4 | arrival | 7 | 44 | 52.51 | 실제 궤도 진입 |
| 15 | w_mine_q | unlock | 7 | 44 | 52.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | w_orb_e | unlock | 7 | 44 | 52.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | w_whip_a | unlock | 7 | 44 | 52.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | z_sat | unlock | 7 | 44 | 52.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | trait:6 | appearance | 7 | 44 | 52.59 | 공개 활성/잔해: 성공 아님 |
| 15 | trait:6 | first_success | 7 | 44 | 52.60 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 15 | trait:6 | repeat_success | 7 | 44 | 52.60 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 15 | c_frzx | unlock | 7 | 44 | 53.66 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | c_frzx | buy | 7 | 44 | 53.66 | NodeBought |
| 15 | m3_awk | buy | 7 | 44 | 53.66 | NodeBought |
| 15 | m3_twin | buy | 7 | 44 | 53.66 | NodeBought |
| 15 | s_cell | unlock | 7 | 44 | 53.66 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | t_ice | unlock | 7 | 44 | 53.66 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | v_front | unlock | 7 | 44 | 53.66 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | w_mine_q | buy | 7 | 44 | 53.66 | NodeBought |
| 15 | w_orb_e | buy | 7 | 44 | 53.66 | NodeBought |
| 15 | y_dronecrit | unlock | 7 | 44 | 53.66 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | y_dronecrit | buy | 7 | 44 | 53.66 | NodeBought |
| 15 | z_sat | buy | 7 | 44 | 53.66 | NodeBought |
| 15 | gate:13 | repeat_success | 6 | 45 | 54.26 | GateDie k=1 |
| 15 | t_ice | buy | 7 | 45 | 55.45 | NodeBought |
| 15 | v_front | buy | 7 | 45 | 55.45 | NodeBought |
| 15 | w_whip_a | buy | 7 | 45 | 55.45 | NodeBought |
| 15 | x_bh_eco | buy | 7 | 45 | 55.45 | NodeBought |
| 15 | d_pair | buy | 7 | 46 | 57.23 | NodeBought |
| 15 | i_claw | buy | 7 | 46 | 57.23 | NodeBought |
| 15 | i_drone | unlock | 7 | 46 | 57.23 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | i_drone | buy | 7 | 46 | 57.23 | NodeBought |
| 15 | i_eco | buy | 7 | 46 | 57.23 | NodeBought |
| 15 | l_again | buy | 7 | 46 | 57.23 | NodeBought |
| 15 | l_wild | unlock | 7 | 46 | 57.23 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | l_wild | buy | 7 | 46 | 57.23 | NodeBought |
| 15 | mg_arc | buy | 7 | 46 | 57.23 | NodeBought |
| 15 | mg_shard | buy | 7 | 46 | 57.23 | NodeBought |
| 15 | mg_collapse | buy | 7 | 47 | 59.01 | NodeBought |
| 15 | s_cell | buy | 7 | 47 | 59.01 | NodeBought |
| 15 | gate:4 | first_success | 7 | 48 | 59.68 | GateDie k=1 |
| 15 | d_fact | unlock | 8 | 48 | 59.69 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | k_route | unlock | 8 | 48 | 59.69 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | mg_drone | unlock | 8 | 48 | 59.69 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | mg_omen | unlock | 8 | 48 | 59.69 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | planet:14 | arrival | 8 | 48 | 59.69 | 실제 궤도 진입 |
| 15 | q_meteor | unlock | 8 | 48 | 59.69 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | trait:15 | appearance | 8 | 48 | 59.82 | 공개 활성/잔해: 성공 아님 |
| 15 | trait:15 | first_success | 8 | 48 | 59.82 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 15 | trait:15 | repeat_success | 8 | 48 | 59.82 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 15 | d_fact | buy | 8 | 48 | 60.86 | NodeBought |
| 15 | i_bh | unlock | 8 | 48 | 60.86 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | i_bh | buy | 8 | 48 | 60.86 | NodeBought |
| 15 | k_after | buy | 8 | 48 | 60.86 | NodeBought |
| 15 | k_bh | buy | 8 | 48 | 60.86 | NodeBought |
| 15 | k_drone | buy | 8 | 48 | 60.86 | NodeBought |
| 15 | mg_drone | buy | 8 | 48 | 60.86 | NodeBought |
| 15 | mg_omen | buy | 8 | 48 | 60.86 | NodeBought |
| 15 | q_meteor | buy | 8 | 48 | 60.86 | NodeBought |
| 15 | gate:4 | repeat_success | 7 | 49 | 61.51 | GateDie k=1 |
| 15 | i_route | unlock | 8 | 49 | 62.75 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | i_route | buy | 8 | 49 | 62.75 | NodeBought |
| 15 | k_route | buy | 8 | 49 | 62.75 | NodeBought |
| 15 | gate:14 | first_success | 8 | 50 | 63.71 | GateDie k=1 |
| 15 | planet:6 | arrival | 9 | 50 | 63.72 | 실제 궤도 진입 |
| 15 | w_mine_a | unlock | 9 | 50 | 63.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | w_whip_e | unlock | 9 | 50 | 63.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | z_ura | unlock | 9 | 50 | 63.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | trait:7 | appearance | 9 | 50 | 64.49 | 공개 활성/잔해: 성공 아님 |
| 15 | trait:7 | first_success | 9 | 50 | 64.50 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 15 | b_echo | unlock | 9 | 50 | 64.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | c_shard | unlock | 9 | 50 | 64.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | t_cryst | unlock | 9 | 50 | 64.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | v_reclaim | unlock | 9 | 50 | 64.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | w_whip_e | buy | 9 | 50 | 64.57 | NodeBought |
| 15 | y_chainval | unlock | 9 | 50 | 64.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | z_ura | buy | 9 | 50 | 64.57 | NodeBought |
| 15 | gate:14 | repeat_success | 8 | 51 | 65.27 | GateDie k=1 |
| 15 | gate:6 | first_success | 9 | 51 | 65.41 | GateDie k=1 |
| 15 | k_vault | unlock | 10 | 51 | 65.42 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | planet:7 | arrival | 10 | 51 | 65.42 | 실제 궤도 진입 |
| 15 | q_sling | unlock | 10 | 51 | 65.42 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | z_nep | unlock | 10 | 51 | 65.42 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | trait:8 | appearance | 10 | 51 | 65.55 | 공개 활성/잔해: 성공 아님 |
| 15 | d_gate | unlock | 10 | 51 | 66.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | g_tri | unlock | 10 | 51 | 66.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | t_gust | unlock | 10 | 51 | 66.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | y_blastgate | unlock | 10 | 51 | 66.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | z_nep | buy | 10 | 51 | 66.46 | NodeBought |
| 15 | gate:6 | repeat_success | 9 | 52 | 67.24 | GateDie k=1 |
| 15 | gate:7 | first_success | 10 | 52 | 67.65 | GateDie k=1 |
| 15 | mg_echo | unlock | 11 | 52 | 67.66 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | planet:8 | arrival | 11 | 52 | 67.66 | 실제 궤도 진입 |
| 15 | q_rock | unlock | 11 | 52 | 67.66 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | w_orb_x | unlock | 11 | 52 | 67.66 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | z_kui | unlock | 11 | 52 | 67.66 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | trait:9 | appearance | 11 | 52 | 67.75 | 공개 활성/잔해: 성공 아님 |
| 15 | trait:9 | first_success | 11 | 52 | 67.75 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 15 | trait:9 | repeat_success | 11 | 52 | 67.94 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 15 | c_pierce | unlock | 11 | 52 | 68.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | c_pierce | buy | 11 | 52 | 68.36 | NodeBought |
| 15 | d_gate | buy | 11 | 52 | 68.36 | NodeBought |
| 15 | e_relic | unlock | 11 | 52 | 68.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | g_tri | buy | 11 | 52 | 68.36 | NodeBought |
| 15 | t_comet | unlock | 11 | 52 | 68.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | t_cryst | buy | 11 | 52 | 68.36 | NodeBought |
| 15 | t_gust | buy | 11 | 52 | 68.36 | NodeBought |
| 15 | v_reclaim | buy | 11 | 52 | 68.36 | NodeBought |
| 15 | w_mine_a | buy | 11 | 52 | 68.36 | NodeBought |
| 15 | w_mine_e | unlock | 11 | 52 | 68.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | w_mine_e | buy | 11 | 52 | 68.36 | NodeBought |
| 15 | y_blastgate | buy | 11 | 52 | 68.36 | NodeBought |
| 15 | y_chainval | buy | 11 | 52 | 68.36 | NodeBought |
| 15 | z_kui | buy | 11 | 52 | 68.36 | NodeBought |
| 15 | gate:7 | repeat_success | 10 | 53 | 69.23 | GateDie k=1 |
| 15 | b_echo | buy | 11 | 53 | 70.46 | NodeBought |
| 15 | c_shard | buy | 11 | 53 | 70.46 | NodeBought |
| 15 | t_comet | buy | 11 | 53 | 70.46 | NodeBought |
| 15 | gate:8 | first_success | 11 | 54 | 71.85 | GateDie k=1 |
| 15 | m3_core | unlock | 12 | 54 | 71.86 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | mg_core | unlock | 12 | 54 | 71.86 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | o_mega | unlock | 12 | 54 | 71.86 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | planet:9 | arrival | 12 | 54 | 71.86 | 실제 궤도 진입 |
| 15 | w_whip_x | unlock | 12 | 54 | 71.86 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | z_oort | unlock | 12 | 54 | 71.86 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | trait:10 | appearance | 12 | 54 | 71.93 | 공개 활성/잔해: 성공 아님 |
| 15 | trait:10 | first_success | 12 | 54 | 72.28 | DbgKnot 증가 |
| 15 | b_knot | unlock | 12 | 54 | 72.48 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | e_relic | buy | 12 | 54 | 72.48 | NodeBought |
| 15 | q_sling | buy | 12 | 54 | 72.48 | NodeBought |
| 15 | t_knot | unlock | 12 | 54 | 72.48 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | y_holegate | unlock | 12 | 54 | 72.48 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | z_oort | buy | 12 | 54 | 72.48 | NodeBought |
| 15 | gate:8 | repeat_success | 11 | 55 | 73.60 | GateDie k=1 |
| 15 | trait:10 | repeat_success | 12 | 55 | 74.31 | DbgKnot 증가 |
| 15 | k_vault | buy | 12 | 56 | 76.53 | NodeBought |
| 15 | m3_core | buy | 12 | 56 | 76.53 | NodeBought |
| 15 | t_knot | buy | 12 | 56 | 76.53 | NodeBought |
| 15 | w_mine_x | unlock | 12 | 56 | 76.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | w_mine_x | buy | 12 | 56 | 76.53 | NodeBought |
| 15 | w_orb_x | buy | 12 | 56 | 76.53 | NodeBought |
| 15 | w_whip_x | buy | 12 | 56 | 76.53 | NodeBought |
| 15 | y_holegate | buy | 12 | 56 | 76.53 | NodeBought |
| 15 | b_knot | buy | 12 | 57 | 78.83 | NodeBought |
| 15 | mg_core | buy | 12 | 57 | 78.83 | NodeBought |
| 15 | mg_echo | buy | 12 | 57 | 78.83 | NodeBought |
| 15 | o_mega | buy | 12 | 57 | 78.83 | NodeBought |
| 15 | q_rock | buy | 12 | 57 | 78.83 | NodeBought |
| 15 | gate:9 | first_success | 12 | 58 | 80.16 | GateDie k=1 |
| 15 | planet:10 | arrival | 13 | 58 | 80.17 | 실제 궤도 진입 |
| 15 | z_helio | unlock | 13 | 58 | 80.17 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | trait:11 | appearance | 13 | 58 | 80.29 | 공개 활성/잔해: 성공 아님 |
| 15 | b_nova | unlock | 13 | 58 | 81.05 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | e_wave | unlock | 13 | 58 | 81.05 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | t_rev | unlock | 13 | 58 | 81.05 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | z_helio | buy | 13 | 58 | 81.05 | NodeBought |
| 15 | gate:9 | repeat_success | 12 | 59 | 82.19 | GateDie k=1 |
| 15 | b_nova | buy | 13 | 59 | 83.37 | NodeBought |
| 15 | e_wave | buy | 13 | 59 | 83.37 | NodeBought |
| 15 | t_rev | buy | 13 | 59 | 83.37 | NodeBought |
| 15 | gate:10 | first_success | 13 | 62 | 89.53 | GateDie k=1 |
| 15 | planet:11 | arrival | 14 | 62 | 89.54 | 실제 궤도 진입 |
| 15 | z_inter | unlock | 14 | 62 | 89.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | trait:12 | appearance | 14 | 62 | 89.61 | 공개 활성/잔해: 성공 아님 |
| 15 | trait:12 | first_success | 14 | 62 | 89.64 | DbgCal 증가 |
| 15 | trait:12 | repeat_success | 14 | 62 | 89.84 | DbgCal 증가 |
| 15 | c_final | unlock | 14 | 62 | 90.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | c_final | buy | 14 | 62 | 90.64 | NodeBought |
| 15 | e_final | unlock | 14 | 62 | 90.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | e_final | buy | 14 | 62 | 90.64 | NodeBought |
| 15 | t_cal | unlock | 14 | 62 | 90.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 15 | t_cal | buy | 14 | 62 | 90.64 | NodeBought |
| 15 | z_inter | buy | 14 | 62 | 90.64 | NodeBought |
| 15 | gate:10 | repeat_success | 13 | 63 | 91.31 | GateDie k=1 |
| 22 | c_fuel | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | c_pow | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | e_val | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | planet:0 | arrival | 0 | 1 | 0.37 | 실제 궤도 진입 |
| 22 | form:0 | first_proc | 0 | 1 | 0.37 | dmgBy[0] 증가 |
| 22 | trait:1 | appearance | 0 | 1 | 0.45 | 공개 활성/잔해: 성공 아님 |
| 22 | trait:1 | first_success | 0 | 1 | 0.70 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 22 | damage:12 | first_proc | 0 | 1 | 0.70 | dmgBy[12] 증가 |
| 22 | c_pow | buy | 0 | 1 | 0.72 | NodeBought |
| 22 | c_rad | unlock | 0 | 1 | 0.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | trait:1 | repeat_success | 0 | 2 | 1.32 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 22 | c_rad | buy | 0 | 2 | 1.44 | NodeBought |
| 22 | c_fuel | buy | 0 | 7 | 5.03 | NodeBought |
| 22 | o_wide | unlock | 0 | 7 | 5.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | gate | first_success | 0 | 10 | 7.11 | GateDie k=1 |
| 22 | gate:0 | first_success | 0 | 10 | 7.11 | GateDie k=1 |
| 22 | c_first | unlock | 1 | 10 | 7.12 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | c_spd | unlock | 1 | 10 | 7.12 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | k_supply | unlock | 1 | 10 | 7.12 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | planet:1 | arrival | 1 | 10 | 7.12 | 실제 궤도 진입 |
| 22 | w_orb | unlock | 1 | 10 | 7.12 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | trait:2 | appearance | 1 | 10 | 7.21 | 공개 활성/잔해: 성공 아님 |
| 22 | gate:0 | repeat_success | 0 | 11 | 7.73 | GateDie k=1 |
| 22 | trait:2 | first_success | 1 | 11 | 7.98 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 22 | damage:10 | first_proc | 1 | 11 | 7.98 | dmgBy[10] 증가 |
| 22 | trait:2 | repeat_success | 1 | 12 | 9.09 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 22 | c_spd | buy | 1 | 12 | 9.32 | NodeBought |
| 22 | e_chip | unlock | 1 | 12 | 9.32 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | e_val | buy | 1 | 12 | 9.32 | NodeBought |
| 22 | t_line | unlock | 1 | 12 | 9.32 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | v_launch | unlock | 1 | 12 | 9.32 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | c_first | buy | 1 | 13 | 10.37 | NodeBought |
| 22 | e_chip | buy | 1 | 13 | 10.37 | NodeBought |
| 22 | e_moonv | unlock | 1 | 13 | 10.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | e_moonv | buy | 1 | 13 | 10.37 | NodeBought |
| 22 | e_vault | unlock | 1 | 13 | 10.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | e_vault | buy | 1 | 13 | 10.37 | NodeBought |
| 22 | o_wide | buy | 1 | 13 | 10.37 | NodeBought |
| 22 | v_launch | buy | 1 | 13 | 10.37 | NodeBought |
| 22 | w_orb | buy | 1 | 13 | 10.37 | NodeBought |
| 22 | damage:1 | first_proc | 1 | 14 | 10.91 | dmgBy[1] 증가 |
| 22 | convoy | first_success | 1 | 14 | 10.95 | Broke: 호송 잔해 회수 |
| 22 | t_line | buy | 1 | 14 | 11.48 | NodeBought |
| 22 | gate:1 | first_success | 1 | 15 | 11.97 | GateDie k=1 |
| 22 | b_n | unlock | 2 | 15 | 11.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | c_big | unlock | 2 | 15 | 11.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | c_find | unlock | 2 | 15 | 11.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | d_mag | unlock | 2 | 15 | 11.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | d_n | unlock | 2 | 15 | 11.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | e_att | unlock | 2 | 15 | 11.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | e_storm | unlock | 2 | 15 | 11.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | e_talk | unlock | 2 | 15 | 11.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | m2_lens | unlock | 2 | 15 | 11.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | m2_pow | unlock | 2 | 15 | 11.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | mg_push | unlock | 2 | 15 | 11.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | planet:2 | arrival | 2 | 15 | 11.98 | 실제 궤도 진입 |
| 22 | v_legfuel | unlock | 2 | 15 | 11.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | v_volley | unlock | 2 | 15 | 11.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | w_orb_p | unlock | 2 | 15 | 11.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | w_orb_u | unlock | 2 | 15 | 11.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | w_whip | unlock | 2 | 15 | 11.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | trait:3 | appearance | 2 | 15 | 11.98 | 공개 활성/잔해: 성공 아님 |
| 22 | k_supply | buy | 2 | 15 | 12.57 | NodeBought |
| 22 | gate:1 | repeat_success | 1 | 16 | 13.04 | GateDie k=1 |
| 22 | convoy | repeat_success | 2 | 17 | 14.39 | Broke: 호송 잔해 회수 |
| 22 | c_crit | unlock | 2 | 17 | 14.97 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | c_double | unlock | 2 | 17 | 14.97 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | c_spin | unlock | 2 | 17 | 14.97 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | f_frost | buy | 2 | 17 | 14.97 | NodeBought |
| 22 | f_frost | unlock | 2 | 17 | 14.97 | 구매 성공으로 접근 가능 확인 (이전 관측 없을 때 상한 시각) |
| 22 | ff_a | unlock | 2 | 17 | 14.97 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | form | buy | 2 | 17 | 14.97 | NodeBought:f_frost |
| 22 | m3_gate | unlock | 2 | 17 | 14.97 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | m3_heat | unlock | 2 | 17 | 14.97 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | form | first_proc | 0 | 18 | 15.35 | 주포 피해 증가 (각성·연계 포함) |
| 22 | form:5 | first_proc | 0 | 18 | 15.35 | dmgBy[0] 증가 |
| 22 | gate:2 | first_success | 2 | 18 | 15.71 | GateDie k=1 |
| 22 | planet:5 | arrival | 3 | 18 | 15.72 | 실제 궤도 진입 |
| 22 | w_mine | unlock | 3 | 18 | 15.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | w_orb_q | unlock | 3 | 18 | 15.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | w_slot2 | unlock | 3 | 18 | 15.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | z_belt | unlock | 3 | 18 | 15.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | trait:4 | appearance | 3 | 18 | 15.81 | 공개 활성/잔해: 성공 아님 |
| 22 | trait:3 | first_success | 2 | 19 | 16.68 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 22 | gate:2 | repeat_success | 2 | 19 | 16.79 | GateDie k=1 |
| 22 | trait:3 | repeat_success | 2 | 20 | 17.88 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 22 | trait:4 | first_success | 3 | 28 | 28.02 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 22 | b_ignite | unlock | 3 | 28 | 28.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | c_big | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | c_crit | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | c_double | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | c_over | unlock | 3 | 28 | 28.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | c_over | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | d_mag | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | d_n | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | e_storm | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | ff_a | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | ff_b | unlock | 3 | 28 | 28.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | ff_b | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | ff_c | unlock | 3 | 28 | 28.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | h_markhop | unlock | 3 | 28 | 28.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | m2_fuel | unlock | 3 | 28 | 28.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | m2_fuel | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | m2_lens | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | m2_pow | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | m2_rate | unlock | 3 | 28 | 28.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | m2_rate | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | m3_gate | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | m3_heat | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | mg_chill | unlock | 3 | 28 | 28.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | mg_chill | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | mg_gold | unlock | 3 | 28 | 28.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | mg_gold | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | mg_mark | unlock | 3 | 28 | 28.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | mg_mark | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | mg_push | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | t_rover | unlock | 3 | 28 | 28.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | t_rover | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | w_orb_p | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | w_orb_u | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | w_whip | buy | 3 | 28 | 28.09 | NodeBought |
| 22 | w_whip_p | unlock | 3 | 28 | 28.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | w_whip_u | unlock | 3 | 28 | 28.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | damage:9 | first_proc | 0 | 29 | 28.46 | dmgBy[9] 증가 |
| 22 | drone | first_success | 0 | 29 | 28.46 | 드론 회수 수입>0 (처치 귀속은 미측정) |
| 22 | damage:2 | first_proc | 0 | 29 | 28.46 | dmgBy[2] 증가 |
| 22 | trait:4 | repeat_success | 3 | 29 | 28.99 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 22 | b_rock | unlock | 3 | 29 | 29.33 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | t_ore | unlock | 3 | 29 | 29.33 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | v_arrive | unlock | 3 | 29 | 29.33 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | v_chase | unlock | 3 | 29 | 29.33 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | y_weapval | unlock | 3 | 29 | 29.33 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | z_belt | buy | 3 | 29 | 29.33 | NodeBought |
| 22 | b_br | unlock | 3 | 30 | 30.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | b_br | buy | 3 | 30 | 30.65 | NodeBought |
| 22 | b_cap | unlock | 3 | 30 | 30.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | b_cap | buy | 3 | 30 | 30.65 | NodeBought |
| 22 | b_chain | unlock | 3 | 30 | 30.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | b_n | buy | 3 | 30 | 30.65 | NodeBought |
| 22 | b_tank | unlock | 3 | 30 | 30.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | c_find | buy | 3 | 30 | 30.65 | NodeBought |
| 22 | c_spin | buy | 3 | 30 | 30.65 | NodeBought |
| 22 | e_att | buy | 3 | 30 | 30.65 | NodeBought |
| 22 | e_brink | unlock | 3 | 30 | 30.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | e_brink | buy | 3 | 30 | 30.65 | NodeBought |
| 22 | e_convoy | unlock | 3 | 30 | 30.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | e_convoy | buy | 3 | 30 | 30.65 | NodeBought |
| 22 | e_guard | unlock | 3 | 30 | 30.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | e_guard | buy | 3 | 30 | 30.65 | NodeBought |
| 22 | e_save | unlock | 3 | 30 | 30.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | e_save | buy | 3 | 30 | 30.65 | NodeBought |
| 22 | e_talk | buy | 3 | 30 | 30.65 | NodeBought |
| 22 | e_used | unlock | 3 | 30 | 30.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | e_used | buy | 3 | 30 | 30.65 | NodeBought |
| 22 | ff_c | buy | 3 | 30 | 30.65 | NodeBought |
| 22 | h_salvo | unlock | 3 | 30 | 30.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | v_legfuel | buy | 3 | 30 | 30.65 | NodeBought |
| 22 | v_volley | buy | 3 | 30 | 30.65 | NodeBought |
| 22 | blackhole | first_proc | 3 | 31 | 31.12 | dmgBy[11] 증가: 실제 피해 |
| 22 | damage:11 | first_proc | 3 | 31 | 31.12 | dmgBy[11] 증가 |
| 22 | blackhole | first_success | 3 | 31 | 31.17 | Release: 흡수 잔해 11개 회수 |
| 22 | blackhole | repeat_success | 3 | 31 | 31.29 | Release: 흡수 잔해 3개 회수 |
| 22 | b_rock | buy | 3 | 31 | 32.11 | NodeBought |
| 22 | mg_crush | unlock | 3 | 31 | 32.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | mg_link | unlock | 3 | 31 | 32.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | t_ore | buy | 3 | 31 | 32.11 | NodeBought |
| 22 | t_vein | unlock | 3 | 31 | 32.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | t_vein | buy | 3 | 31 | 32.11 | NodeBought |
| 22 | v_arrive | buy | 3 | 31 | 32.11 | NodeBought |
| 22 | v_chase | buy | 3 | 31 | 32.11 | NodeBought |
| 22 | w_mine | buy | 3 | 31 | 32.11 | NodeBought |
| 22 | w_orb_q | buy | 3 | 31 | 32.11 | NodeBought |
| 22 | w_slot2 | buy | 3 | 31 | 32.11 | NodeBought |
| 22 | w_whip_p | buy | 3 | 31 | 32.11 | NodeBought |
| 22 | w_whip_u | buy | 3 | 31 | 32.11 | NodeBought |
| 22 | y_weapval | buy | 3 | 31 | 32.11 | NodeBought |
| 22 | damage:4 | first_proc | 2 | 32 | 32.51 | dmgBy[4] 증가 |
| 22 | gate:5 | first_success | 3 | 32 | 32.83 | GateDie k=1 |
| 22 | planet:12 | arrival | 4 | 32 | 32.84 | 실제 궤도 진입 |
| 22 | x_route_claw | unlock | 4 | 32 | 32.84 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | trait:13 | appearance | 4 | 32 | 32.85 | 공개 활성/잔해: 성공 아님 |
| 22 | trait:13 | first_success | 4 | 32 | 32.87 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 22 | trait:13 | repeat_success | 4 | 32 | 32.87 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 22 | gate:5 | repeat_success | 3 | 33 | 34.26 | GateDie k=1 |
| 22 | b_chain | buy | 4 | 33 | 35.37 | NodeBought |
| 22 | b_ignite | buy | 4 | 33 | 35.37 | NodeBought |
| 22 | b_pf | unlock | 4 | 33 | 35.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | b_pf | buy | 4 | 33 | 35.37 | NodeBought |
| 22 | b_pr | unlock | 4 | 33 | 35.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | b_pr | buy | 4 | 33 | 35.37 | NodeBought |
| 22 | b_tank | buy | 4 | 33 | 35.37 | NodeBought |
| 22 | c_magnet | unlock | 4 | 33 | 35.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | c_magnet | buy | 4 | 33 | 35.37 | NodeBought |
| 22 | d_escort | unlock | 4 | 33 | 35.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | d_escort | buy | 4 | 33 | 35.37 | NodeBought |
| 22 | d_grade | unlock | 4 | 33 | 35.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | d_grade | buy | 4 | 33 | 35.37 | NodeBought |
| 22 | d_reach | unlock | 4 | 33 | 35.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | d_reach | buy | 4 | 33 | 35.37 | NodeBought |
| 22 | d_sig | unlock | 4 | 33 | 35.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | d_sig | buy | 4 | 33 | 35.37 | NodeBought |
| 22 | d_spd | unlock | 4 | 33 | 35.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | d_spd | buy | 4 | 33 | 35.37 | NodeBought |
| 22 | e_shop | unlock | 4 | 33 | 35.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | e_shop | buy | 4 | 33 | 35.37 | NodeBought |
| 22 | k_eco | unlock | 4 | 33 | 35.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | mg_crush | buy | 4 | 33 | 35.37 | NodeBought |
| 22 | mg_ember | unlock | 4 | 33 | 35.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | mg_ember | buy | 4 | 33 | 35.37 | NodeBought |
| 22 | mg_link | buy | 4 | 33 | 35.37 | NodeBought |
| 22 | s_tanker | unlock | 4 | 33 | 35.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | s_tanker | buy | 4 | 33 | 35.37 | NodeBought |
| 22 | x_arm_drone | unlock | 4 | 33 | 35.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | x_claw_arm | unlock | 4 | 33 | 35.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | gate:12 | first_success | 4 | 35 | 37.75 | GateDie k=1 |
| 22 | b_pack | unlock | 5 | 35 | 37.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | d_fix | unlock | 5 | 35 | 37.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | ff_x | unlock | 5 | 35 | 37.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | k_claw | unlock | 5 | 35 | 37.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | planet:3 | arrival | 5 | 35 | 37.76 | 실제 궤도 진입 |
| 22 | trait:5 | appearance | 5 | 35 | 37.76 | 공개 활성/잔해: 성공 아님 |
| 22 | w_mine_p | unlock | 5 | 35 | 37.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | w_mine_u | unlock | 5 | 35 | 37.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | w_orb_a | unlock | 5 | 35 | 37.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | w_whip_q | unlock | 5 | 35 | 37.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | x_bh_eco | unlock | 5 | 35 | 37.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | z_jup | unlock | 5 | 35 | 37.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | awaken | buy | 5 | 35 | 38.83 | AwkOwned |
| 22 | b_long | unlock | 5 | 35 | 38.83 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | ff_x | buy | 5 | 35 | 38.83 | NodeBought |
| 22 | t_spot | unlock | 5 | 35 | 38.83 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | v_sweep | unlock | 5 | 35 | 38.83 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | v_sweep | buy | 5 | 35 | 38.83 | NodeBought |
| 22 | w_mine_p | buy | 5 | 35 | 38.83 | NodeBought |
| 22 | w_mine_u | buy | 5 | 35 | 38.83 | NodeBought |
| 22 | w_whip_q | buy | 5 | 35 | 38.83 | NodeBought |
| 22 | y_holeval | unlock | 5 | 35 | 38.83 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | z_jup | buy | 5 | 35 | 38.83 | NodeBought |
| 22 | gate:12 | repeat_success | 4 | 36 | 39.41 | GateDie k=1 |
| 22 | awaken | trigger | 5 | 36 | 39.54 | awakenCount 증가: 피해 귀속은 미측정 |
| 22 | k_claw | buy | 5 | 36 | 40.43 | NodeBought |
| 22 | t_spot | buy | 5 | 36 | 40.43 | NodeBought |
| 22 | w_orb_a | buy | 5 | 36 | 40.43 | NodeBought |
| 22 | y_holeval | buy | 5 | 36 | 40.43 | NodeBought |
| 22 | b_det | unlock | 5 | 37 | 42.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | b_det | buy | 5 | 37 | 42.00 | NodeBought |
| 22 | b_long | buy | 5 | 37 | 42.00 | NodeBought |
| 22 | b_pack | buy | 5 | 37 | 42.00 | NodeBought |
| 22 | convoy2 | buy | 5 | 37 | 42.00 | e_convoy>=3 |
| 22 | d_fix | buy | 5 | 37 | 42.00 | NodeBought |
| 22 | k_eco | buy | 5 | 37 | 42.00 | NodeBought |
| 22 | l_again | unlock | 5 | 37 | 42.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | l_luck | unlock | 5 | 37 | 42.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | q_gold | unlock | 5 | 37 | 42.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | q_gold | buy | 5 | 37 | 42.00 | NodeBought |
| 22 | s_recycle | unlock | 5 | 37 | 42.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | s_recycle | buy | 5 | 37 | 42.00 | NodeBought |
| 22 | s_speed | unlock | 5 | 37 | 42.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | s_speed | buy | 5 | 37 | 42.00 | NodeBought |
| 22 | x_arm_drone | buy | 5 | 37 | 42.00 | NodeBought |
| 22 | x_claw_arm | buy | 5 | 37 | 42.00 | NodeBought |
| 22 | x_drone_bh | unlock | 5 | 37 | 42.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | x_route_claw | buy | 5 | 37 | 42.00 | NodeBought |
| 22 | l_free | unlock | 5 | 38 | 43.70 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | l_jack | unlock | 5 | 38 | 43.70 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | l_luck | buy | 5 | 38 | 43.70 | NodeBought |
| 22 | gate:3 | first_success | 5 | 39 | 44.26 | GateDie k=1 |
| 22 | d_pair | unlock | 6 | 39 | 44.27 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | i_claw | unlock | 6 | 39 | 44.27 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | i_eco | unlock | 6 | 39 | 44.27 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | planet:13 | arrival | 6 | 39 | 44.27 | 실제 궤도 진입 |
| 22 | trait:14 | appearance | 6 | 39 | 44.28 | 공개 활성/잔해: 성공 아님 |
| 22 | trait:14 | first_success | 6 | 39 | 44.30 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 22 | trait:14 | repeat_success | 6 | 39 | 44.41 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 22 | x_drone_bh | buy | 6 | 39 | 45.40 | NodeBought |
| 22 | gate:3 | repeat_success | 5 | 40 | 45.94 | GateDie k=1 |
| 22 | gate:13 | first_success | 6 | 40 | 46.00 | GateDie k=1 |
| 22 | k_after | unlock | 7 | 40 | 46.01 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | k_bh | unlock | 7 | 40 | 46.01 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | m3_awk | unlock | 7 | 40 | 46.01 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | m3_twin | unlock | 7 | 40 | 46.01 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | mg_arc | unlock | 7 | 40 | 46.01 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | mg_collapse | unlock | 7 | 40 | 46.01 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | mg_shard | unlock | 7 | 40 | 46.01 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | planet:4 | arrival | 7 | 40 | 46.01 | 실제 궤도 진입 |
| 22 | w_mine_q | unlock | 7 | 40 | 46.01 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | w_orb_e | unlock | 7 | 40 | 46.01 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | w_whip_a | unlock | 7 | 40 | 46.01 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | z_sat | unlock | 7 | 40 | 46.01 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | trait:6 | appearance | 7 | 40 | 46.09 | 공개 활성/잔해: 성공 아님 |
| 22 | trait:6 | first_success | 7 | 40 | 46.09 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 22 | trait:6 | repeat_success | 7 | 40 | 46.29 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 22 | c_frzx | unlock | 7 | 40 | 47.10 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | c_frzx | buy | 7 | 40 | 47.10 | NodeBought |
| 22 | k_drone | unlock | 7 | 40 | 47.10 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | l_free | buy | 7 | 40 | 47.10 | NodeBought |
| 22 | l_jack | buy | 7 | 40 | 47.10 | NodeBought |
| 22 | m3_awk | buy | 7 | 40 | 47.10 | NodeBought |
| 22 | m3_twin | buy | 7 | 40 | 47.10 | NodeBought |
| 22 | q_debt | unlock | 7 | 40 | 47.10 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | q_debt | buy | 7 | 40 | 47.10 | NodeBought |
| 22 | s_cell | unlock | 7 | 40 | 47.10 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | t_ice | unlock | 7 | 40 | 47.10 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | v_front | unlock | 7 | 40 | 47.10 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | w_mine_q | buy | 7 | 40 | 47.10 | NodeBought |
| 22 | w_orb_e | buy | 7 | 40 | 47.10 | NodeBought |
| 22 | y_dronecrit | unlock | 7 | 40 | 47.10 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | y_dronecrit | buy | 7 | 40 | 47.10 | NodeBought |
| 22 | z_sat | buy | 7 | 40 | 47.10 | NodeBought |
| 22 | gate:13 | repeat_success | 6 | 41 | 47.69 | GateDie k=1 |
| 22 | t_ice | buy | 7 | 41 | 48.91 | NodeBought |
| 22 | v_front | buy | 7 | 41 | 48.91 | NodeBought |
| 22 | w_whip_a | buy | 7 | 41 | 48.91 | NodeBought |
| 22 | x_bh_eco | buy | 7 | 41 | 48.91 | NodeBought |
| 22 | d_pair | buy | 7 | 42 | 50.74 | NodeBought |
| 22 | i_claw | buy | 7 | 42 | 50.74 | NodeBought |
| 22 | i_drone | unlock | 7 | 42 | 50.74 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | i_drone | buy | 7 | 42 | 50.74 | NodeBought |
| 22 | i_eco | buy | 7 | 42 | 50.74 | NodeBought |
| 22 | l_again | buy | 7 | 42 | 50.74 | NodeBought |
| 22 | l_wild | unlock | 7 | 42 | 50.74 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | l_wild | buy | 7 | 43 | 52.58 | NodeBought |
| 22 | mg_shard | buy | 7 | 43 | 52.58 | NodeBought |
| 22 | gate:4 | first_success | 7 | 44 | 53.23 | GateDie k=1 |
| 22 | d_fact | unlock | 8 | 44 | 53.24 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | k_route | unlock | 8 | 44 | 53.24 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | mg_drone | unlock | 8 | 44 | 53.24 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | mg_omen | unlock | 8 | 44 | 53.24 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | planet:14 | arrival | 8 | 44 | 53.24 | 실제 궤도 진입 |
| 22 | q_meteor | unlock | 8 | 44 | 53.24 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | trait:15 | appearance | 8 | 44 | 53.25 | 공개 활성/잔해: 성공 아님 |
| 22 | trait:15 | first_success | 8 | 44 | 53.26 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 22 | trait:15 | repeat_success | 8 | 44 | 53.26 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 22 | d_fact | buy | 8 | 44 | 54.37 | NodeBought |
| 22 | i_bh | unlock | 8 | 44 | 54.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | i_bh | buy | 8 | 44 | 54.37 | NodeBought |
| 22 | k_after | buy | 8 | 44 | 54.37 | NodeBought |
| 22 | k_bh | buy | 8 | 44 | 54.37 | NodeBought |
| 22 | k_drone | buy | 8 | 44 | 54.37 | NodeBought |
| 22 | mg_arc | buy | 8 | 44 | 54.37 | NodeBought |
| 22 | mg_collapse | buy | 8 | 44 | 54.37 | NodeBought |
| 22 | mg_drone | buy | 8 | 44 | 54.37 | NodeBought |
| 22 | mg_omen | buy | 8 | 44 | 54.37 | NodeBought |
| 22 | q_meteor | buy | 8 | 44 | 54.37 | NodeBought |
| 22 | s_cell | buy | 8 | 44 | 54.37 | NodeBought |
| 22 | gate:4 | repeat_success | 7 | 45 | 55.01 | GateDie k=1 |
| 22 | i_route | unlock | 8 | 45 | 56.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | i_route | buy | 8 | 45 | 56.25 | NodeBought |
| 22 | k_route | buy | 8 | 45 | 56.25 | NodeBought |
| 22 | gate:14 | first_success | 8 | 47 | 59.07 | GateDie k=1 |
| 22 | planet:6 | arrival | 9 | 47 | 59.08 | 실제 궤도 진입 |
| 22 | w_mine_a | unlock | 9 | 47 | 59.08 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | w_whip_e | unlock | 9 | 47 | 59.08 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | z_ura | unlock | 9 | 47 | 59.08 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | trait:7 | appearance | 9 | 47 | 60.07 | 공개 활성/잔해: 성공 아님 |
| 22 | trait:7 | first_success | 9 | 47 | 60.07 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 22 | trait:7 | repeat_success | 9 | 47 | 60.07 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 22 | b_echo | unlock | 9 | 47 | 60.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | c_shard | unlock | 9 | 47 | 60.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | t_cryst | unlock | 9 | 47 | 60.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | v_reclaim | unlock | 9 | 47 | 60.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | y_chainval | unlock | 9 | 47 | 60.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | z_ura | buy | 9 | 47 | 60.09 | NodeBought |
| 22 | gate:14 | repeat_success | 8 | 48 | 60.85 | GateDie k=1 |
| 22 | gate:6 | first_success | 9 | 48 | 61.03 | GateDie k=1 |
| 22 | k_vault | unlock | 10 | 48 | 61.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | planet:7 | arrival | 10 | 48 | 61.04 | 실제 궤도 진입 |
| 22 | q_sling | unlock | 10 | 48 | 61.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | z_nep | unlock | 10 | 48 | 61.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | trait:8 | appearance | 10 | 48 | 61.18 | 공개 활성/잔해: 성공 아님 |
| 22 | d_gate | unlock | 10 | 48 | 61.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | d_gate | buy | 10 | 48 | 61.94 | NodeBought |
| 22 | g_tri | unlock | 10 | 48 | 61.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | g_tri | buy | 10 | 48 | 61.94 | NodeBought |
| 22 | t_cryst | buy | 10 | 48 | 61.94 | NodeBought |
| 22 | t_gust | unlock | 10 | 48 | 61.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | t_gust | buy | 10 | 48 | 61.94 | NodeBought |
| 22 | w_mine_a | buy | 10 | 48 | 61.94 | NodeBought |
| 22 | w_mine_e | unlock | 10 | 48 | 61.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | w_mine_e | buy | 10 | 48 | 61.94 | NodeBought |
| 22 | w_whip_e | buy | 10 | 48 | 61.94 | NodeBought |
| 22 | y_blastgate | unlock | 10 | 48 | 61.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | z_nep | buy | 10 | 48 | 61.94 | NodeBought |
| 22 | gate:6 | repeat_success | 9 | 49 | 62.71 | GateDie k=1 |
| 22 | b_echo | buy | 10 | 49 | 63.94 | NodeBought |
| 22 | c_shard | buy | 10 | 49 | 63.94 | NodeBought |
| 22 | q_sling | buy | 10 | 49 | 63.94 | NodeBought |
| 22 | v_reclaim | buy | 10 | 49 | 63.94 | NodeBought |
| 22 | y_blastgate | buy | 10 | 49 | 63.94 | NodeBought |
| 22 | y_chainval | buy | 10 | 49 | 63.94 | NodeBought |
| 22 | k_vault | buy | 10 | 50 | 65.99 | NodeBought |
| 22 | gate:7 | first_success | 10 | 53 | 71.24 | GateDie k=1 |
| 22 | mg_echo | unlock | 11 | 53 | 71.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | planet:8 | arrival | 11 | 53 | 71.25 | 실제 궤도 진입 |
| 22 | q_rock | unlock | 11 | 53 | 71.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | w_orb_x | unlock | 11 | 53 | 71.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | z_kui | unlock | 11 | 53 | 71.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | trait:9 | appearance | 11 | 53 | 71.34 | 공개 활성/잔해: 성공 아님 |
| 22 | trait:9 | first_success | 11 | 53 | 71.35 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 22 | trait:9 | repeat_success | 11 | 53 | 71.53 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 22 | c_pierce | unlock | 11 | 53 | 72.05 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | c_pierce | buy | 11 | 53 | 72.05 | NodeBought |
| 22 | e_relic | unlock | 11 | 53 | 72.05 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | t_comet | unlock | 11 | 53 | 72.05 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | w_orb_x | buy | 11 | 53 | 72.05 | NodeBought |
| 22 | z_kui | buy | 11 | 53 | 72.05 | NodeBought |
| 22 | gate:7 | repeat_success | 10 | 54 | 72.83 | GateDie k=1 |
| 22 | e_relic | buy | 11 | 54 | 74.17 | NodeBought |
| 22 | mg_echo | buy | 11 | 54 | 74.17 | NodeBought |
| 22 | q_rock | buy | 11 | 54 | 74.17 | NodeBought |
| 22 | t_comet | buy | 11 | 54 | 74.17 | NodeBought |
| 22 | gate:8 | first_success | 11 | 56 | 77.42 | GateDie k=1 |
| 22 | m3_core | unlock | 12 | 56 | 77.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | mg_core | unlock | 12 | 56 | 77.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | o_mega | unlock | 12 | 56 | 77.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | planet:9 | arrival | 12 | 56 | 77.43 | 실제 궤도 진입 |
| 22 | w_whip_x | unlock | 12 | 56 | 77.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | z_oort | unlock | 12 | 56 | 77.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | trait:10 | appearance | 12 | 56 | 77.49 | 공개 활성/잔해: 성공 아님 |
| 22 | b_knot | unlock | 12 | 56 | 78.42 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | m3_core | buy | 12 | 56 | 78.42 | NodeBought |
| 22 | t_knot | unlock | 12 | 56 | 78.42 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | y_holegate | unlock | 12 | 56 | 78.42 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | y_holegate | buy | 12 | 56 | 78.42 | NodeBought |
| 22 | z_oort | buy | 12 | 56 | 78.42 | NodeBought |
| 22 | gate:8 | repeat_success | 11 | 57 | 79.29 | GateDie k=1 |
| 22 | b_knot | buy | 12 | 57 | 80.65 | NodeBought |
| 22 | mg_core | buy | 12 | 57 | 80.65 | NodeBought |
| 22 | o_mega | buy | 12 | 57 | 80.65 | NodeBought |
| 22 | t_knot | buy | 12 | 57 | 80.65 | NodeBought |
| 22 | w_mine_x | unlock | 12 | 57 | 80.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | w_mine_x | buy | 12 | 57 | 80.65 | NodeBought |
| 22 | w_whip_x | buy | 12 | 57 | 80.65 | NodeBought |
| 22 | gate:9 | first_success | 12 | 60 | 86.71 | GateDie k=1 |
| 22 | planet:10 | arrival | 13 | 60 | 86.72 | 실제 궤도 진입 |
| 22 | z_helio | unlock | 13 | 60 | 86.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | trait:11 | appearance | 13 | 60 | 86.83 | 공개 활성/잔해: 성공 아님 |
| 22 | gate:9 | repeat_success | 12 | 61 | 88.92 | GateDie k=1 |
| 22 | b_nova | unlock | 13 | 63 | 94.22 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | b_nova | buy | 13 | 63 | 94.22 | NodeBought |
| 22 | e_wave | unlock | 13 | 63 | 94.22 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | e_wave | buy | 13 | 63 | 94.22 | NodeBought |
| 22 | t_rev | unlock | 13 | 63 | 94.22 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | t_rev | buy | 13 | 63 | 94.22 | NodeBought |
| 22 | z_helio | buy | 13 | 63 | 94.22 | NodeBought |
| 22 | gate:10 | first_success | 13 | 66 | 100.28 | GateDie k=1 |
| 22 | planet:11 | arrival | 14 | 66 | 100.29 | 실제 궤도 진입 |
| 22 | z_inter | unlock | 14 | 66 | 100.29 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | trait:12 | appearance | 14 | 66 | 100.36 | 공개 활성/잔해: 성공 아님 |
| 22 | trait:12 | first_success | 14 | 66 | 100.37 | DbgCal 증가 |
| 22 | trait:12 | repeat_success | 14 | 66 | 100.58 | DbgCal 증가 |
| 22 | gate:10 | repeat_success | 13 | 67 | 102.58 | GateDie k=1 |
| 22 | c_final | unlock | 14 | 68 | 106.08 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | c_final | buy | 14 | 68 | 106.08 | NodeBought |
| 22 | e_final | unlock | 14 | 68 | 106.08 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | t_cal | unlock | 14 | 68 | 106.08 | State=Can/Poor (재화·열쇠 부족 허용) |
| 22 | z_inter | buy | 14 | 68 | 106.08 | NodeBought |
| 22 | e_final | buy | 14 | 69 | 108.66 | NodeBought |
| 22 | t_cal | buy | 14 | 69 | 108.66 | NodeBought |
| 29 | c_fuel | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | c_pow | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | e_val | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | planet:0 | arrival | 0 | 1 | 0.37 | 실제 궤도 진입 |
| 29 | form:0 | first_proc | 0 | 1 | 0.37 | dmgBy[0] 증가 |
| 29 | trait:1 | appearance | 0 | 1 | 0.45 | 공개 활성/잔해: 성공 아님 |
| 29 | trait:1 | first_success | 0 | 1 | 0.54 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 29 | damage:12 | first_proc | 0 | 1 | 0.54 | dmgBy[12] 증가 |
| 29 | c_pow | buy | 0 | 1 | 0.72 | NodeBought |
| 29 | c_rad | unlock | 0 | 1 | 0.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | trait:1 | repeat_success | 0 | 2 | 1.38 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 29 | c_rad | buy | 0 | 2 | 1.44 | NodeBought |
| 29 | convoy | first_success | 0 | 10 | 7.03 | Broke: 호송 잔해 회수 |
| 29 | gate | first_success | 0 | 10 | 7.08 | GateDie k=1 |
| 29 | gate:0 | first_success | 0 | 10 | 7.08 | GateDie k=1 |
| 29 | c_first | unlock | 1 | 10 | 7.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | c_spd | unlock | 1 | 10 | 7.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | k_supply | unlock | 1 | 10 | 7.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | planet:1 | arrival | 1 | 10 | 7.09 | 실제 궤도 진입 |
| 29 | w_orb | unlock | 1 | 10 | 7.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | trait:2 | appearance | 1 | 10 | 7.17 | 공개 활성/잔해: 성공 아님 |
| 29 | gate:0 | repeat_success | 0 | 11 | 7.81 | GateDie k=1 |
| 29 | c_fuel | buy | 1 | 19 | 13.83 | NodeBought |
| 29 | o_wide | unlock | 1 | 19 | 13.83 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | gate:1 | first_success | 1 | 20 | 14.42 | GateDie k=1 |
| 29 | b_n | unlock | 2 | 20 | 14.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | c_big | unlock | 2 | 20 | 14.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | c_find | unlock | 2 | 20 | 14.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | d_n | unlock | 2 | 20 | 14.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | m2_lens | unlock | 2 | 20 | 14.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | m2_pow | unlock | 2 | 20 | 14.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | mg_push | unlock | 2 | 20 | 14.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | planet:2 | arrival | 2 | 20 | 14.43 | 실제 궤도 진입 |
| 29 | v_legfuel | unlock | 2 | 20 | 14.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | v_volley | unlock | 2 | 20 | 14.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | w_whip | unlock | 2 | 20 | 14.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | trait:3 | appearance | 2 | 20 | 14.53 | 공개 활성/잔해: 성공 아님 |
| 29 | gate:1 | repeat_success | 1 | 21 | 15.29 | GateDie k=1 |
| 29 | f_clus | unlock | 2 | 29 | 21.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | f_frost | unlock | 2 | 29 | 21.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | f_harpoon | unlock | 2 | 29 | 21.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | f_laser | unlock | 2 | 29 | 21.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | f_missile | unlock | 2 | 29 | 21.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | f_tesla | unlock | 2 | 29 | 21.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | f_frost | buy | 2 | 30 | 22.76 | NodeBought |
| 29 | ff_a | unlock | 2 | 30 | 22.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | form | buy | 2 | 30 | 22.76 | NodeBought:f_frost |
| 29 | m3_gate | unlock | 2 | 30 | 22.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | m3_heat | unlock | 2 | 30 | 22.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | form | first_proc | 0 | 31 | 23.13 | 주포 피해 증가 (각성·연계 포함) |
| 29 | form:5 | first_proc | 0 | 31 | 23.13 | dmgBy[0] 증가 |
| 29 | trait:3 | first_success | 2 | 31 | 23.28 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 29 | convoy | repeat_success | 2 | 31 | 23.32 | Broke: 호송 잔해 회수 |
| 29 | trait:3 | repeat_success | 2 | 31 | 23.51 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 29 | c_first | buy | 2 | 31 | 23.63 | NodeBought |
| 29 | c_spd | buy | 2 | 31 | 23.63 | NodeBought |
| 29 | d_mag | unlock | 2 | 31 | 23.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | e_att | unlock | 2 | 31 | 23.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | e_chip | unlock | 2 | 31 | 23.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | e_chip | buy | 2 | 31 | 23.63 | NodeBought |
| 29 | e_storm | unlock | 2 | 31 | 23.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | e_val | buy | 2 | 31 | 23.63 | NodeBought |
| 29 | e_vault | unlock | 2 | 31 | 23.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | t_line | unlock | 2 | 31 | 23.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | t_line | buy | 2 | 31 | 23.63 | NodeBought |
| 29 | v_launch | unlock | 2 | 31 | 23.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | v_launch | buy | 2 | 31 | 23.63 | NodeBought |
| 29 | w_orb | buy | 2 | 31 | 23.63 | NodeBought |
| 29 | w_orb_p | unlock | 2 | 31 | 23.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | w_orb_u | unlock | 2 | 31 | 23.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | damage:1 | first_proc | 0 | 32 | 24.01 | dmgBy[1] 증가 |
| 29 | c_crit | unlock | 2 | 32 | 24.56 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | c_double | unlock | 2 | 32 | 24.56 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | c_spin | unlock | 2 | 32 | 24.56 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | e_moonv | unlock | 2 | 32 | 24.56 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | e_moonv | buy | 2 | 32 | 24.56 | NodeBought |
| 29 | e_talk | unlock | 2 | 32 | 24.56 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | e_vault | buy | 2 | 32 | 24.56 | NodeBought |
| 29 | ff_a | buy | 2 | 32 | 24.56 | NodeBought |
| 29 | ff_b | unlock | 2 | 32 | 24.56 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | k_supply | buy | 2 | 32 | 24.56 | NodeBought |
| 29 | o_wide | buy | 2 | 32 | 24.56 | NodeBought |
| 29 | ff_b | buy | 2 | 33 | 25.46 | NodeBought |
| 29 | m2_fuel | unlock | 2 | 33 | 25.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | m2_lens | buy | 2 | 33 | 25.46 | NodeBought |
| 29 | m2_pow | buy | 2 | 33 | 25.46 | NodeBought |
| 29 | m2_rate | unlock | 2 | 33 | 25.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | m2_rate | buy | 2 | 33 | 25.46 | NodeBought |
| 29 | c_big | buy | 2 | 34 | 26.40 | NodeBought |
| 29 | c_crit | buy | 2 | 34 | 26.40 | NodeBought |
| 29 | c_double | buy | 2 | 34 | 26.40 | NodeBought |
| 29 | c_over | unlock | 2 | 34 | 26.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | c_over | buy | 2 | 34 | 26.40 | NodeBought |
| 29 | d_mag | buy | 2 | 34 | 26.40 | NodeBought |
| 29 | d_n | buy | 2 | 34 | 26.40 | NodeBought |
| 29 | e_storm | buy | 2 | 34 | 26.40 | NodeBought |
| 29 | h_markhop | unlock | 2 | 34 | 26.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | m2_fuel | buy | 2 | 34 | 26.40 | NodeBought |
| 29 | m3_gate | buy | 2 | 34 | 26.40 | NodeBought |
| 29 | m3_heat | buy | 2 | 34 | 26.40 | NodeBought |
| 29 | mg_chill | unlock | 2 | 34 | 26.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | mg_chill | buy | 2 | 34 | 26.40 | NodeBought |
| 29 | mg_gold | unlock | 2 | 34 | 26.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | mg_gold | buy | 2 | 34 | 26.40 | NodeBought |
| 29 | mg_mark | unlock | 2 | 34 | 26.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | mg_mark | buy | 2 | 34 | 26.40 | NodeBought |
| 29 | mg_push | buy | 2 | 34 | 26.40 | NodeBought |
| 29 | t_rover | unlock | 2 | 34 | 26.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | t_rover | buy | 2 | 34 | 26.40 | NodeBought |
| 29 | w_orb_p | buy | 2 | 34 | 26.40 | NodeBought |
| 29 | w_orb_u | buy | 2 | 34 | 26.40 | NodeBought |
| 29 | w_whip | buy | 2 | 34 | 26.40 | NodeBought |
| 29 | damage:9 | first_proc | 0 | 35 | 26.76 | dmgBy[9] 증가 |
| 29 | drone | first_success | 0 | 35 | 26.76 | 드론 회수 수입>0 (처치 귀속은 미측정) |
| 29 | damage:2 | first_proc | 0 | 35 | 26.77 | dmgBy[2] 증가 |
| 29 | gate:2 | first_success | 2 | 35 | 26.90 | GateDie k=1 |
| 29 | b_ignite | unlock | 3 | 35 | 26.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | ff_c | unlock | 3 | 35 | 26.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | planet:5 | arrival | 3 | 35 | 26.91 | 실제 궤도 진입 |
| 29 | w_mine | unlock | 3 | 35 | 26.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | w_orb_q | unlock | 3 | 35 | 26.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | w_slot2 | unlock | 3 | 35 | 26.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | w_whip_p | unlock | 3 | 35 | 26.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | w_whip_u | unlock | 3 | 35 | 26.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | z_belt | unlock | 3 | 35 | 26.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | trait:4 | appearance | 3 | 35 | 27.00 | 공개 활성/잔해: 성공 아님 |
| 29 | gate:2 | repeat_success | 2 | 36 | 27.82 | GateDie k=1 |
| 29 | trait:4 | first_success | 3 | 36 | 28.25 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 29 | trait:4 | repeat_success | 3 | 37 | 29.13 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 29 | b_br | unlock | 3 | 44 | 36.15 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | b_br | buy | 3 | 44 | 36.15 | NodeBought |
| 29 | b_cap | unlock | 3 | 44 | 36.15 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | b_cap | buy | 3 | 44 | 36.15 | NodeBought |
| 29 | b_chain | unlock | 3 | 44 | 36.15 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | b_n | buy | 3 | 44 | 36.15 | NodeBought |
| 29 | b_tank | unlock | 3 | 44 | 36.15 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | c_find | buy | 3 | 44 | 36.15 | NodeBought |
| 29 | c_spin | buy | 3 | 44 | 36.15 | NodeBought |
| 29 | e_att | buy | 3 | 44 | 36.15 | NodeBought |
| 29 | e_brink | unlock | 3 | 44 | 36.15 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | e_brink | buy | 3 | 44 | 36.15 | NodeBought |
| 29 | e_convoy | unlock | 3 | 44 | 36.15 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | e_convoy | buy | 3 | 44 | 36.15 | NodeBought |
| 29 | e_guard | unlock | 3 | 44 | 36.15 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | e_guard | buy | 3 | 44 | 36.15 | NodeBought |
| 29 | e_save | unlock | 3 | 44 | 36.15 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | e_save | buy | 3 | 44 | 36.15 | NodeBought |
| 29 | e_talk | buy | 3 | 44 | 36.15 | NodeBought |
| 29 | e_used | unlock | 3 | 44 | 36.15 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | e_used | buy | 3 | 44 | 36.15 | NodeBought |
| 29 | h_salvo | unlock | 3 | 44 | 36.15 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | v_legfuel | buy | 3 | 44 | 36.15 | NodeBought |
| 29 | v_volley | buy | 3 | 44 | 36.15 | NodeBought |
| 29 | blackhole | first_proc | 0 | 45 | 36.52 | dmgBy[11] 증가: 실제 피해 |
| 29 | damage:11 | first_proc | 0 | 45 | 36.52 | dmgBy[11] 증가 |
| 29 | blackhole | first_success | 3 | 45 | 36.66 | Release: 흡수 잔해 63개 회수 |
| 29 | blackhole | repeat_success | 3 | 45 | 36.87 | Release: 흡수 잔해 71개 회수 |
| 29 | b_rock | unlock | 3 | 45 | 37.18 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | ff_c | buy | 3 | 45 | 37.18 | NodeBought |
| 29 | t_ore | unlock | 3 | 45 | 37.18 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | v_arrive | unlock | 3 | 45 | 37.18 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | v_chase | unlock | 3 | 45 | 37.18 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | y_weapval | unlock | 3 | 45 | 37.18 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | z_belt | buy | 3 | 45 | 37.18 | NodeBought |
| 29 | b_rock | buy | 3 | 46 | 38.26 | NodeBought |
| 29 | mg_crush | unlock | 3 | 46 | 38.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | mg_link | unlock | 3 | 46 | 38.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | t_ore | buy | 3 | 46 | 38.26 | NodeBought |
| 29 | t_vein | unlock | 3 | 46 | 38.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | v_arrive | buy | 3 | 46 | 38.26 | NodeBought |
| 29 | v_chase | buy | 3 | 46 | 38.26 | NodeBought |
| 29 | w_mine | buy | 3 | 46 | 38.26 | NodeBought |
| 29 | w_orb_q | buy | 3 | 46 | 38.26 | NodeBought |
| 29 | w_slot2 | buy | 3 | 46 | 38.26 | NodeBought |
| 29 | w_whip_p | buy | 3 | 46 | 38.26 | NodeBought |
| 29 | w_whip_u | buy | 3 | 46 | 38.26 | NodeBought |
| 29 | damage:4 | first_proc | 3 | 47 | 38.70 | dmgBy[4] 증가 |
| 29 | gate:5 | first_success | 3 | 47 | 39.20 | GateDie k=1 |
| 29 | planet:12 | arrival | 4 | 47 | 39.21 | 실제 궤도 진입 |
| 29 | x_route_claw | unlock | 4 | 47 | 39.21 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | trait:13 | appearance | 4 | 47 | 39.22 | 공개 활성/잔해: 성공 아님 |
| 29 | trait:13 | first_success | 4 | 47 | 39.22 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 29 | trait:13 | repeat_success | 4 | 47 | 39.22 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 29 | gate:5 | repeat_success | 3 | 48 | 40.19 | GateDie k=1 |
| 29 | t_vein | buy | 4 | 49 | 41.45 | NodeBought |
| 29 | y_weapval | buy | 4 | 49 | 41.45 | NodeBought |
| 29 | mg_link | buy | 4 | 51 | 43.54 | NodeBought |
| 29 | b_chain | buy | 4 | 52 | 44.60 | NodeBought |
| 29 | b_ignite | buy | 4 | 52 | 44.60 | NodeBought |
| 29 | b_tank | buy | 4 | 52 | 44.60 | NodeBought |
| 29 | k_eco | unlock | 4 | 52 | 44.60 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | mg_crush | buy | 4 | 52 | 44.60 | NodeBought |
| 29 | damage:10 | first_proc | 0 | 53 | 44.97 | dmgBy[10] 증가 |
| 29 | b_pf | unlock | 4 | 53 | 45.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | b_pr | unlock | 4 | 53 | 45.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | b_pr | buy | 4 | 53 | 45.63 | NodeBought |
| 29 | d_escort | unlock | 4 | 53 | 45.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | d_escort | buy | 4 | 53 | 45.63 | NodeBought |
| 29 | d_grade | unlock | 4 | 53 | 45.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | d_grade | buy | 4 | 53 | 45.63 | NodeBought |
| 29 | d_reach | unlock | 4 | 53 | 45.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | d_reach | buy | 4 | 53 | 45.63 | NodeBought |
| 29 | d_sig | unlock | 4 | 53 | 45.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | d_sig | buy | 4 | 53 | 45.63 | NodeBought |
| 29 | d_spd | unlock | 4 | 53 | 45.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | d_spd | buy | 4 | 53 | 45.63 | NodeBought |
| 29 | mg_ember | unlock | 4 | 53 | 45.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | mg_ember | buy | 4 | 53 | 45.63 | NodeBought |
| 29 | s_tanker | unlock | 4 | 53 | 45.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | s_tanker | buy | 4 | 53 | 45.63 | NodeBought |
| 29 | x_arm_drone | unlock | 4 | 53 | 45.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | b_pf | buy | 4 | 54 | 46.70 | NodeBought |
| 29 | c_magnet | unlock | 4 | 54 | 46.70 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | c_magnet | buy | 4 | 54 | 46.70 | NodeBought |
| 29 | e_shop | unlock | 4 | 54 | 46.70 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | e_shop | buy | 4 | 54 | 46.70 | NodeBought |
| 29 | x_claw_arm | unlock | 4 | 54 | 46.70 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | gate:12 | first_success | 4 | 55 | 47.46 | GateDie k=1 |
| 29 | b_pack | unlock | 5 | 55 | 47.47 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | d_fix | unlock | 5 | 55 | 47.47 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | ff_x | unlock | 5 | 55 | 47.47 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | k_claw | unlock | 5 | 55 | 47.47 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | planet:3 | arrival | 5 | 55 | 47.47 | 실제 궤도 진입 |
| 29 | trait:5 | appearance | 5 | 55 | 47.47 | 공개 활성/잔해: 성공 아님 |
| 29 | w_mine_p | unlock | 5 | 55 | 47.47 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | w_mine_u | unlock | 5 | 55 | 47.47 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | w_orb_a | unlock | 5 | 55 | 47.47 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | w_whip_q | unlock | 5 | 55 | 47.47 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | x_bh_eco | unlock | 5 | 55 | 47.47 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | z_jup | unlock | 5 | 55 | 47.47 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | gate:12 | repeat_success | 4 | 56 | 48.36 | GateDie k=1 |
| 29 | b_long | unlock | 5 | 56 | 48.69 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | t_spot | unlock | 5 | 56 | 48.69 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | v_sweep | unlock | 5 | 56 | 48.69 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | y_holeval | unlock | 5 | 56 | 48.69 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | z_jup | buy | 5 | 56 | 48.69 | NodeBought |
| 29 | awaken | buy | 5 | 57 | 50.44 | AwkOwned |
| 29 | ff_x | buy | 5 | 57 | 50.44 | NodeBought |
| 29 | v_sweep | buy | 5 | 57 | 50.44 | NodeBought |
| 29 | w_mine_p | buy | 5 | 57 | 50.44 | NodeBought |
| 29 | w_mine_u | buy | 5 | 57 | 50.44 | NodeBought |
| 29 | w_whip_q | buy | 5 | 57 | 50.44 | NodeBought |
| 29 | awaken | trigger | 5 | 58 | 51.15 | awakenCount 증가: 피해 귀속은 미측정 |
| 29 | k_claw | buy | 5 | 58 | 51.38 | NodeBought |
| 29 | t_spot | buy | 5 | 58 | 51.38 | NodeBought |
| 29 | w_orb_a | buy | 5 | 58 | 51.38 | NodeBought |
| 29 | y_holeval | buy | 5 | 58 | 51.38 | NodeBought |
| 29 | b_det | unlock | 5 | 59 | 52.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | b_det | buy | 5 | 59 | 52.91 | NodeBought |
| 29 | convoy2 | buy | 5 | 59 | 52.91 | e_convoy>=3 |
| 29 | d_fix | buy | 5 | 59 | 52.91 | NodeBought |
| 29 | k_eco | buy | 5 | 59 | 52.91 | NodeBought |
| 29 | l_again | unlock | 5 | 59 | 52.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | l_luck | unlock | 5 | 59 | 52.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | l_luck | buy | 5 | 59 | 52.91 | NodeBought |
| 29 | q_gold | unlock | 5 | 59 | 52.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | q_gold | buy | 5 | 59 | 52.91 | NodeBought |
| 29 | s_recycle | unlock | 5 | 59 | 52.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | s_recycle | buy | 5 | 59 | 52.91 | NodeBought |
| 29 | s_speed | unlock | 5 | 59 | 52.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | s_speed | buy | 5 | 59 | 52.91 | NodeBought |
| 29 | x_arm_drone | buy | 5 | 59 | 52.91 | NodeBought |
| 29 | x_claw_arm | buy | 5 | 59 | 52.91 | NodeBought |
| 29 | x_drone_bh | unlock | 5 | 59 | 52.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | x_route_claw | buy | 5 | 59 | 52.91 | NodeBought |
| 29 | b_long | buy | 5 | 60 | 53.84 | NodeBought |
| 29 | b_pack | buy | 5 | 60 | 53.84 | NodeBought |
| 29 | x_drone_bh | buy | 5 | 60 | 53.84 | NodeBought |
| 29 | l_free | unlock | 5 | 61 | 55.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | l_free | buy | 5 | 61 | 55.54 | NodeBought |
| 29 | l_jack | unlock | 5 | 61 | 55.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | q_debt | unlock | 5 | 61 | 55.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | q_debt | buy | 5 | 61 | 55.54 | NodeBought |
| 29 | l_again | buy | 5 | 62 | 57.23 | NodeBought |
| 29 | l_jack | buy | 5 | 62 | 57.23 | NodeBought |
| 29 | l_wild | unlock | 5 | 62 | 57.23 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | l_wild | buy | 5 | 62 | 57.23 | NodeBought |
| 29 | x_bh_eco | buy | 5 | 62 | 57.23 | NodeBought |
| 29 | gate:3 | first_success | 5 | 63 | 57.77 | GateDie k=1 |
| 29 | d_pair | unlock | 6 | 63 | 57.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | i_claw | unlock | 6 | 63 | 57.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | i_eco | unlock | 6 | 63 | 57.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | planet:13 | arrival | 6 | 63 | 57.78 | 실제 궤도 진입 |
| 29 | trait:14 | appearance | 6 | 63 | 57.79 | 공개 활성/잔해: 성공 아님 |
| 29 | trait:14 | first_success | 6 | 63 | 57.81 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 29 | trait:14 | repeat_success | 6 | 63 | 57.92 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 29 | gate:3 | repeat_success | 5 | 64 | 58.97 | GateDie k=1 |
| 29 | gate:13 | first_success | 6 | 64 | 59.08 | GateDie k=1 |
| 29 | k_after | unlock | 7 | 64 | 59.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | k_bh | unlock | 7 | 64 | 59.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | k_drone | unlock | 7 | 64 | 59.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | m3_awk | unlock | 7 | 64 | 59.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | m3_twin | unlock | 7 | 64 | 59.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | mg_arc | unlock | 7 | 64 | 59.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | mg_collapse | unlock | 7 | 64 | 59.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | mg_shard | unlock | 7 | 64 | 59.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | planet:4 | arrival | 7 | 64 | 59.09 | 실제 궤도 진입 |
| 29 | w_mine_q | unlock | 7 | 64 | 59.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | w_orb_e | unlock | 7 | 64 | 59.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | w_whip_a | unlock | 7 | 64 | 59.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | z_sat | unlock | 7 | 64 | 59.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | trait:6 | appearance | 7 | 64 | 59.17 | 공개 활성/잔해: 성공 아님 |
| 29 | trait:6 | first_success | 7 | 64 | 59.17 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 29 | trait:6 | repeat_success | 7 | 64 | 59.37 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 29 | c_frzx | unlock | 7 | 64 | 60.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | m3_awk | buy | 7 | 64 | 60.07 | NodeBought |
| 29 | m3_twin | buy | 7 | 64 | 60.07 | NodeBought |
| 29 | s_cell | unlock | 7 | 64 | 60.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | t_ice | unlock | 7 | 64 | 60.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | v_front | unlock | 7 | 64 | 60.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | y_dronecrit | unlock | 7 | 64 | 60.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | z_sat | buy | 7 | 64 | 60.07 | NodeBought |
| 29 | gate:13 | repeat_success | 6 | 65 | 60.75 | GateDie k=1 |
| 29 | c_frzx | buy | 7 | 65 | 61.85 | NodeBought |
| 29 | w_mine_q | buy | 7 | 65 | 61.85 | NodeBought |
| 29 | w_orb_e | buy | 7 | 65 | 61.85 | NodeBought |
| 29 | y_dronecrit | buy | 7 | 65 | 61.85 | NodeBought |
| 29 | d_pair | buy | 7 | 66 | 62.99 | NodeBought |
| 29 | i_claw | buy | 7 | 66 | 62.99 | NodeBought |
| 29 | i_drone | unlock | 7 | 66 | 62.99 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | i_drone | buy | 7 | 66 | 62.99 | NodeBought |
| 29 | i_eco | buy | 7 | 66 | 62.99 | NodeBought |
| 29 | t_ice | buy | 7 | 66 | 62.99 | NodeBought |
| 29 | v_front | buy | 7 | 66 | 62.99 | NodeBought |
| 29 | w_whip_a | buy | 7 | 66 | 62.99 | NodeBought |
| 29 | mg_arc | buy | 7 | 67 | 64.12 | NodeBought |
| 29 | mg_collapse | buy | 7 | 67 | 64.12 | NodeBought |
| 29 | mg_shard | buy | 7 | 67 | 64.12 | NodeBought |
| 29 | s_cell | buy | 7 | 67 | 64.12 | NodeBought |
| 29 | gate:4 | first_success | 7 | 69 | 66.82 | GateDie k=1 |
| 29 | d_fact | unlock | 8 | 69 | 66.83 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | k_route | unlock | 8 | 69 | 66.83 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | mg_drone | unlock | 8 | 69 | 66.83 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | mg_omen | unlock | 8 | 69 | 66.83 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | planet:14 | arrival | 8 | 69 | 66.83 | 실제 궤도 진입 |
| 29 | q_meteor | unlock | 8 | 69 | 66.83 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | trait:15 | appearance | 8 | 69 | 66.84 | 공개 활성/잔해: 성공 아님 |
| 29 | trait:15 | first_success | 8 | 69 | 66.85 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 29 | trait:15 | repeat_success | 8 | 69 | 66.85 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 29 | d_fact | buy | 8 | 69 | 67.31 | NodeBought |
| 29 | i_bh | unlock | 8 | 69 | 67.31 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | i_bh | buy | 8 | 69 | 67.31 | NodeBought |
| 29 | k_after | buy | 8 | 69 | 67.31 | NodeBought |
| 29 | k_bh | buy | 8 | 69 | 67.31 | NodeBought |
| 29 | k_drone | buy | 8 | 69 | 67.31 | NodeBought |
| 29 | mg_drone | buy | 8 | 69 | 67.31 | NodeBought |
| 29 | mg_omen | buy | 8 | 69 | 67.31 | NodeBought |
| 29 | q_meteor | buy | 8 | 69 | 67.31 | NodeBought |
| 29 | gate:4 | repeat_success | 7 | 70 | 67.96 | GateDie k=1 |
| 29 | i_route | unlock | 8 | 70 | 69.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | i_route | buy | 8 | 70 | 69.28 | NodeBought |
| 29 | k_route | buy | 8 | 70 | 69.28 | NodeBought |
| 29 | gate:14 | first_success | 8 | 73 | 73.04 | GateDie k=1 |
| 29 | planet:6 | arrival | 9 | 73 | 73.05 | 실제 궤도 진입 |
| 29 | w_mine_a | unlock | 9 | 73 | 73.05 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | w_whip_e | unlock | 9 | 73 | 73.05 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | z_ura | unlock | 9 | 73 | 73.05 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | b_echo | unlock | 9 | 73 | 73.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | c_shard | unlock | 9 | 73 | 73.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | t_cryst | unlock | 9 | 73 | 73.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | t_cryst | buy | 9 | 73 | 73.40 | NodeBought |
| 29 | v_reclaim | unlock | 9 | 73 | 73.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | v_reclaim | buy | 9 | 73 | 73.40 | NodeBought |
| 29 | w_mine_a | buy | 9 | 73 | 73.40 | NodeBought |
| 29 | w_whip_e | buy | 9 | 73 | 73.40 | NodeBought |
| 29 | y_chainval | unlock | 9 | 73 | 73.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | z_ura | buy | 9 | 73 | 73.40 | NodeBought |
| 29 | gate:14 | repeat_success | 8 | 74 | 74.12 | GateDie k=1 |
| 29 | b_echo | buy | 9 | 74 | 74.47 | NodeBought |
| 29 | c_shard | buy | 9 | 74 | 74.47 | NodeBought |
| 29 | y_chainval | buy | 9 | 74 | 74.47 | NodeBought |
| 29 | trait:7 | appearance | 9 | 75 | 76.37 | 공개 활성/잔해: 성공 아님 |
| 29 | trait:7 | first_success | 9 | 75 | 76.37 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 29 | trait:7 | repeat_success | 9 | 75 | 76.37 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 29 | gate:6 | first_success | 9 | 78 | 80.94 | GateDie k=1 |
| 29 | k_vault | unlock | 10 | 78 | 80.95 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | planet:7 | arrival | 10 | 78 | 80.95 | 실제 궤도 진입 |
| 29 | q_sling | unlock | 10 | 78 | 80.95 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | w_mine_e | unlock | 10 | 78 | 80.95 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | z_nep | unlock | 10 | 78 | 80.95 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | trait:8 | appearance | 10 | 78 | 81.08 | 공개 활성/잔해: 성공 아님 |
| 29 | gate:6 | repeat_success | 9 | 79 | 82.18 | GateDie k=1 |
| 29 | d_gate | unlock | 10 | 79 | 83.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | d_gate | buy | 10 | 79 | 83.25 | NodeBought |
| 29 | g_tri | unlock | 10 | 79 | 83.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | g_tri | buy | 10 | 79 | 83.25 | NodeBought |
| 29 | q_sling | buy | 10 | 79 | 83.25 | NodeBought |
| 29 | t_gust | unlock | 10 | 79 | 83.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | t_gust | buy | 10 | 79 | 83.25 | NodeBought |
| 29 | w_mine_e | buy | 10 | 79 | 83.25 | NodeBought |
| 29 | y_blastgate | unlock | 10 | 79 | 83.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | y_blastgate | buy | 10 | 79 | 83.25 | NodeBought |
| 29 | z_nep | buy | 10 | 79 | 83.25 | NodeBought |
| 29 | k_vault | buy | 10 | 80 | 84.60 | NodeBought |
| 29 | gate:7 | first_success | 10 | 83 | 89.42 | GateDie k=1 |
| 29 | mg_echo | unlock | 11 | 83 | 89.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | planet:8 | arrival | 11 | 83 | 89.43 | 실제 궤도 진입 |
| 29 | q_rock | unlock | 11 | 83 | 89.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | w_orb_x | unlock | 11 | 83 | 89.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | z_kui | unlock | 11 | 83 | 89.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | trait:9 | appearance | 11 | 83 | 89.52 | 공개 활성/잔해: 성공 아님 |
| 29 | trait:9 | first_success | 11 | 83 | 89.52 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 29 | trait:9 | repeat_success | 11 | 83 | 89.68 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 29 | c_pierce | unlock | 11 | 83 | 90.08 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | c_pierce | buy | 11 | 83 | 90.08 | NodeBought |
| 29 | e_relic | unlock | 11 | 83 | 90.08 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | t_comet | unlock | 11 | 83 | 90.08 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | z_kui | buy | 11 | 83 | 90.08 | NodeBought |
| 29 | gate:7 | repeat_success | 10 | 84 | 91.06 | GateDie k=1 |
| 29 | e_relic | buy | 11 | 84 | 91.26 | NodeBought |
| 29 | t_comet | buy | 11 | 84 | 91.26 | NodeBought |
| 29 | w_orb_x | buy | 11 | 84 | 91.26 | NodeBought |
| 29 | mg_echo | buy | 11 | 85 | 93.55 | NodeBought |
| 29 | q_rock | buy | 11 | 85 | 93.55 | NodeBought |
| 29 | gate:8 | first_success | 11 | 87 | 96.32 | GateDie k=1 |
| 29 | m3_core | unlock | 12 | 87 | 96.33 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | mg_core | unlock | 12 | 87 | 96.33 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | o_mega | unlock | 12 | 87 | 96.33 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | planet:9 | arrival | 12 | 87 | 96.33 | 실제 궤도 진입 |
| 29 | w_whip_x | unlock | 12 | 87 | 96.33 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | z_oort | unlock | 12 | 87 | 96.33 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | trait:10 | appearance | 12 | 87 | 96.39 | 공개 활성/잔해: 성공 아님 |
| 29 | gate:8 | repeat_success | 11 | 88 | 97.30 | GateDie k=1 |
| 29 | trait:10 | first_success | 12 | 90 | 102.24 | DbgKnot 증가 |
| 29 | b_knot | unlock | 12 | 90 | 102.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | m3_core | buy | 12 | 90 | 102.43 | NodeBought |
| 29 | t_knot | unlock | 12 | 90 | 102.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | w_mine_x | unlock | 12 | 90 | 102.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | y_holegate | unlock | 12 | 90 | 102.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | y_holegate | buy | 12 | 90 | 102.43 | NodeBought |
| 29 | z_oort | buy | 12 | 90 | 102.43 | NodeBought |
| 29 | w_whip_x | buy | 12 | 91 | 103.71 | NodeBought |
| 29 | w_mine_x | buy | 12 | 92 | 105.06 | NodeBought |
| 29 | b_knot | buy | 12 | 93 | 106.52 | NodeBought |
| 29 | mg_core | buy | 12 | 93 | 106.52 | NodeBought |
| 29 | o_mega | buy | 12 | 93 | 106.52 | NodeBought |
| 29 | t_knot | buy | 12 | 93 | 106.52 | NodeBought |
| 29 | gate:9 | first_success | 12 | 95 | 109.92 | GateDie k=1 |
| 29 | planet:10 | arrival | 13 | 95 | 109.93 | 실제 궤도 진입 |
| 29 | z_helio | unlock | 13 | 95 | 109.93 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | trait:11 | appearance | 13 | 95 | 110.04 | 공개 활성/잔해: 성공 아님 |
| 29 | gate:9 | repeat_success | 12 | 97 | 112.56 | GateDie k=1 |
| 29 | b_nova | unlock | 13 | 105 | 123.47 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | e_wave | unlock | 13 | 105 | 123.47 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | t_rev | unlock | 13 | 105 | 123.47 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | z_helio | buy | 13 | 105 | 123.47 | NodeBought |
| 29 | gate:10 | first_success | 13 | 107 | 126.04 | GateDie k=1 |
| 29 | planet:11 | arrival | 14 | 107 | 126.05 | 실제 궤도 진입 |
| 29 | z_inter | unlock | 14 | 107 | 126.05 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | trait:12 | appearance | 14 | 107 | 126.12 | 공개 활성/잔해: 성공 아님 |
| 29 | gate:10 | repeat_success | 13 | 110 | 130.14 | GateDie k=1 |
| 29 | trait:12 | first_success | 14 | 110 | 130.23 | DbgCal 증가 |
| 29 | trait:12 | repeat_success | 14 | 110 | 130.42 | DbgCal 증가 |
| 29 | r_spare | unlock | 0 | 0 | 150.68 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | r_spare | buy | 0 | 0 | 150.68 | NodeBought |
| 29 | trait:2 | first_success | 1 | 1 | 151.16 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 29 | trait:2 | repeat_success | 1 | 1 | 151.36 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 29 | e_wave | buy | 13 | 13 | 170.85 | NodeBought |
| 29 | t_rev | buy | 13 | 13 | 170.85 | NodeBought |
| 29 | b_nova | buy | 13 | 14 | 173.45 | NodeBought |
| 29 | c_final | unlock | 14 | 16 | 178.74 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | c_final | buy | 14 | 16 | 178.74 | NodeBought |
| 29 | e_final | unlock | 14 | 16 | 178.74 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | e_final | buy | 14 | 16 | 178.74 | NodeBought |
| 29 | t_cal | unlock | 14 | 16 | 178.74 | State=Can/Poor (재화·열쇠 부족 허용) |
| 29 | t_cal | buy | 14 | 16 | 178.74 | NodeBought |
| 29 | z_inter | buy | 14 | 16 | 178.74 | NodeBought |
| 36 | c_fuel | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | c_pow | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | e_val | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | planet:0 | arrival | 0 | 1 | 0.37 | 실제 궤도 진입 |
| 36 | form:0 | first_proc | 0 | 1 | 0.37 | dmgBy[0] 증가 |
| 36 | trait:1 | appearance | 0 | 1 | 0.45 | 공개 활성/잔해: 성공 아님 |
| 36 | trait:1 | first_success | 0 | 1 | 0.57 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 36 | damage:12 | first_proc | 0 | 1 | 0.57 | dmgBy[12] 증가 |
| 36 | trait:1 | repeat_success | 0 | 1 | 0.70 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 36 | c_pow | buy | 0 | 1 | 0.72 | NodeBought |
| 36 | c_rad | unlock | 0 | 1 | 0.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | c_rad | buy | 0 | 2 | 1.44 | NodeBought |
| 36 | c_fuel | buy | 0 | 6 | 4.31 | NodeBought |
| 36 | o_wide | unlock | 0 | 6 | 4.31 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | gate | first_success | 0 | 10 | 7.05 | GateDie k=1 |
| 36 | gate:0 | first_success | 0 | 10 | 7.05 | GateDie k=1 |
| 36 | c_first | unlock | 1 | 10 | 7.06 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | c_spd | unlock | 1 | 10 | 7.06 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | k_supply | unlock | 1 | 10 | 7.06 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | planet:1 | arrival | 1 | 10 | 7.06 | 실제 궤도 진입 |
| 36 | w_orb | unlock | 1 | 10 | 7.06 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | trait:2 | appearance | 1 | 10 | 7.15 | 공개 활성/잔해: 성공 아님 |
| 36 | gate:0 | repeat_success | 0 | 11 | 7.82 | GateDie k=1 |
| 36 | convoy | first_success | 1 | 14 | 10.06 | Broke: 호송 잔해 회수 |
| 36 | c_spd | buy | 1 | 14 | 10.26 | NodeBought |
| 36 | v_launch | unlock | 1 | 14 | 10.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | w_orb | buy | 1 | 14 | 10.26 | NodeBought |
| 36 | damage:1 | first_proc | 0 | 15 | 10.67 | dmgBy[1] 증가 |
| 36 | trait:2 | first_success | 1 | 15 | 11.00 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 36 | damage:10 | first_proc | 1 | 15 | 11.00 | dmgBy[10] 증가 |
| 36 | c_first | buy | 1 | 15 | 11.02 | NodeBought |
| 36 | o_wide | buy | 1 | 15 | 11.02 | NodeBought |
| 36 | gate:1 | first_success | 1 | 16 | 11.53 | GateDie k=1 |
| 36 | b_n | unlock | 2 | 16 | 11.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | c_big | unlock | 2 | 16 | 11.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | c_find | unlock | 2 | 16 | 11.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | d_n | unlock | 2 | 16 | 11.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | m2_lens | unlock | 2 | 16 | 11.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | m2_pow | unlock | 2 | 16 | 11.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | mg_push | unlock | 2 | 16 | 11.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | planet:2 | arrival | 2 | 16 | 11.54 | 실제 궤도 진입 |
| 36 | v_legfuel | unlock | 2 | 16 | 11.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | v_volley | unlock | 2 | 16 | 11.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | w_orb_p | unlock | 2 | 16 | 11.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | w_orb_u | unlock | 2 | 16 | 11.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | w_whip | unlock | 2 | 16 | 11.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | trait:3 | appearance | 2 | 16 | 11.54 | 공개 활성/잔해: 성공 아님 |
| 36 | d_mag | unlock | 2 | 16 | 11.79 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | e_att | unlock | 2 | 16 | 11.79 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | e_chip | unlock | 2 | 16 | 11.79 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | e_chip | buy | 2 | 16 | 11.79 | NodeBought |
| 36 | e_moonv | unlock | 2 | 16 | 11.79 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | e_moonv | buy | 2 | 16 | 11.79 | NodeBought |
| 36 | e_storm | unlock | 2 | 16 | 11.79 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | e_talk | unlock | 2 | 16 | 11.79 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | e_val | buy | 2 | 16 | 11.79 | NodeBought |
| 36 | e_vault | unlock | 2 | 16 | 11.79 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | e_vault | buy | 2 | 16 | 11.79 | NodeBought |
| 36 | k_supply | buy | 2 | 16 | 11.79 | NodeBought |
| 36 | t_line | unlock | 2 | 16 | 11.79 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | t_line | buy | 2 | 16 | 11.79 | NodeBought |
| 36 | v_launch | buy | 2 | 16 | 11.79 | NodeBought |
| 36 | gate:1 | repeat_success | 1 | 17 | 12.31 | GateDie k=1 |
| 36 | c_crit | unlock | 2 | 18 | 13.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | c_double | unlock | 2 | 18 | 13.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | c_spin | unlock | 2 | 18 | 13.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | f_frost | buy | 2 | 18 | 13.34 | NodeBought |
| 36 | f_frost | unlock | 2 | 18 | 13.34 | 구매 성공으로 접근 가능 확인 (이전 관측 없을 때 상한 시각) |
| 36 | ff_a | unlock | 2 | 18 | 13.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | form | buy | 2 | 18 | 13.34 | NodeBought:f_frost |
| 36 | m3_gate | unlock | 2 | 18 | 13.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | m3_heat | unlock | 2 | 18 | 13.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | form | first_proc | 0 | 19 | 13.72 | 주포 피해 증가 (각성·연계 포함) |
| 36 | form:5 | first_proc | 0 | 19 | 13.72 | dmgBy[0] 증가 |
| 36 | ff_a | buy | 2 | 19 | 14.13 | NodeBought |
| 36 | ff_b | unlock | 2 | 19 | 14.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | ff_b | buy | 2 | 19 | 14.13 | NodeBought |
| 36 | m2_fuel | unlock | 2 | 19 | 14.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | m2_fuel | buy | 2 | 19 | 14.13 | NodeBought |
| 36 | m2_lens | buy | 2 | 19 | 14.13 | NodeBought |
| 36 | m2_pow | buy | 2 | 19 | 14.13 | NodeBought |
| 36 | m2_rate | unlock | 2 | 19 | 14.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | m2_rate | buy | 2 | 19 | 14.13 | NodeBought |
| 36 | m3_gate | buy | 2 | 19 | 14.13 | NodeBought |
| 36 | m3_heat | buy | 2 | 19 | 14.13 | NodeBought |
| 36 | mg_chill | unlock | 2 | 19 | 14.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | mg_mark | unlock | 2 | 19 | 14.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | trait:3 | first_success | 2 | 20 | 14.68 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 36 | trait:3 | repeat_success | 2 | 20 | 14.85 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 36 | b_br | unlock | 2 | 20 | 15.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | b_br | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | b_cap | unlock | 2 | 20 | 15.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | b_cap | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | b_n | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | c_big | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | c_crit | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | c_double | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | c_find | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | c_over | unlock | 2 | 20 | 15.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | c_over | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | c_spin | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | d_mag | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | d_n | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | e_att | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | e_brink | unlock | 2 | 20 | 15.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | e_brink | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | e_convoy | unlock | 2 | 20 | 15.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | e_convoy | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | e_guard | unlock | 2 | 20 | 15.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | e_guard | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | e_save | unlock | 2 | 20 | 15.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | e_save | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | e_storm | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | e_talk | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | e_used | unlock | 2 | 20 | 15.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | e_used | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | h_markhop | unlock | 2 | 20 | 15.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | mg_chill | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | mg_gold | unlock | 2 | 20 | 15.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | mg_gold | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | mg_mark | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | mg_push | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | t_rover | unlock | 2 | 20 | 15.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | t_rover | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | v_legfuel | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | v_volley | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | w_orb_p | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | w_orb_u | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | w_whip | buy | 2 | 20 | 15.03 | NodeBought |
| 36 | damage:9 | first_proc | 1 | 21 | 15.42 | dmgBy[9] 증가 |
| 36 | drone | first_success | 1 | 21 | 15.42 | 드론 회수 수입>0 (처치 귀속은 미측정) |
| 36 | damage:2 | first_proc | 2 | 21 | 15.47 | dmgBy[2] 증가 |
| 36 | gate:2 | first_success | 2 | 21 | 15.52 | GateDie k=1 |
| 36 | b_chain | unlock | 3 | 21 | 15.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | b_ignite | unlock | 3 | 21 | 15.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | b_tank | unlock | 3 | 21 | 15.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | ff_c | unlock | 3 | 21 | 15.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | h_salvo | unlock | 3 | 21 | 15.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | planet:5 | arrival | 3 | 21 | 15.53 | 실제 궤도 진입 |
| 36 | w_mine | unlock | 3 | 21 | 15.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | w_orb_q | unlock | 3 | 21 | 15.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | w_slot2 | unlock | 3 | 21 | 15.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | w_whip_p | unlock | 3 | 21 | 15.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | w_whip_u | unlock | 3 | 21 | 15.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | z_belt | unlock | 3 | 21 | 15.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | blackhole | first_proc | 3 | 21 | 15.54 | dmgBy[11] 증가: 실제 피해 |
| 36 | damage:11 | first_proc | 3 | 21 | 15.54 | dmgBy[11] 증가 |
| 36 | convoy | repeat_success | 3 | 21 | 15.56 | Broke: 호송 잔해 회수 |
| 36 | blackhole | first_success | 3 | 21 | 15.59 | Release: 흡수 잔해 39개 회수 |
| 36 | trait:4 | appearance | 3 | 21 | 15.61 | 공개 활성/잔해: 성공 아님 |
| 36 | blackhole | repeat_success | 3 | 21 | 15.73 | Release: 흡수 잔해 24개 회수 |
| 36 | trait:4 | first_success | 3 | 21 | 15.91 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 36 | trait:4 | repeat_success | 3 | 21 | 15.96 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 36 | b_rock | unlock | 3 | 21 | 15.99 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | b_rock | buy | 3 | 21 | 15.99 | NodeBought |
| 36 | ff_c | buy | 3 | 21 | 15.99 | NodeBought |
| 36 | mg_crush | unlock | 3 | 21 | 15.99 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | mg_link | unlock | 3 | 21 | 15.99 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | t_ore | unlock | 3 | 21 | 15.99 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | v_arrive | unlock | 3 | 21 | 15.99 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | v_arrive | buy | 3 | 21 | 15.99 | NodeBought |
| 36 | v_chase | unlock | 3 | 21 | 15.99 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | w_mine | buy | 3 | 21 | 15.99 | NodeBought |
| 36 | w_whip_u | buy | 3 | 21 | 15.99 | NodeBought |
| 36 | y_weapval | unlock | 3 | 21 | 15.99 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | z_belt | buy | 3 | 21 | 15.99 | NodeBought |
| 36 | damage:4 | first_proc | 2 | 22 | 16.40 | dmgBy[4] 증가 |
| 36 | gate:2 | repeat_success | 2 | 22 | 16.42 | GateDie k=1 |
| 36 | t_ore | buy | 3 | 22 | 17.10 | NodeBought |
| 36 | t_vein | unlock | 3 | 22 | 17.10 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | t_vein | buy | 3 | 22 | 17.10 | NodeBought |
| 36 | v_chase | buy | 3 | 22 | 17.10 | NodeBought |
| 36 | w_orb_q | buy | 3 | 22 | 17.10 | NodeBought |
| 36 | w_slot2 | buy | 3 | 22 | 17.10 | NodeBought |
| 36 | w_whip_p | buy | 3 | 22 | 17.10 | NodeBought |
| 36 | y_weapval | buy | 3 | 22 | 17.10 | NodeBought |
| 36 | gate:5 | first_success | 3 | 23 | 17.99 | GateDie k=1 |
| 36 | planet:12 | arrival | 4 | 23 | 18.00 | 실제 궤도 진입 |
| 36 | x_route_claw | unlock | 4 | 23 | 18.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | trait:13 | appearance | 4 | 23 | 18.13 | 공개 활성/잔해: 성공 아님 |
| 36 | trait:13 | first_success | 4 | 23 | 18.15 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 36 | trait:13 | repeat_success | 4 | 23 | 18.15 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 36 | gate:5 | repeat_success | 3 | 24 | 19.09 | GateDie k=1 |
| 36 | b_chain | buy | 4 | 25 | 20.64 | NodeBought |
| 36 | b_ignite | buy | 4 | 25 | 20.64 | NodeBought |
| 36 | b_pf | unlock | 4 | 25 | 20.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | b_pf | buy | 4 | 25 | 20.64 | NodeBought |
| 36 | b_pr | unlock | 4 | 25 | 20.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | b_pr | buy | 4 | 25 | 20.64 | NodeBought |
| 36 | b_tank | buy | 4 | 25 | 20.64 | NodeBought |
| 36 | c_magnet | unlock | 4 | 25 | 20.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | c_magnet | buy | 4 | 25 | 20.64 | NodeBought |
| 36 | d_escort | unlock | 4 | 25 | 20.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | d_escort | buy | 4 | 25 | 20.64 | NodeBought |
| 36 | d_grade | unlock | 4 | 25 | 20.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | d_grade | buy | 4 | 25 | 20.64 | NodeBought |
| 36 | d_reach | unlock | 4 | 25 | 20.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | d_reach | buy | 4 | 25 | 20.64 | NodeBought |
| 36 | d_sig | unlock | 4 | 25 | 20.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | d_sig | buy | 4 | 25 | 20.64 | NodeBought |
| 36 | d_spd | unlock | 4 | 25 | 20.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | d_spd | buy | 4 | 25 | 20.64 | NodeBought |
| 36 | e_shop | unlock | 4 | 25 | 20.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | e_shop | buy | 4 | 25 | 20.64 | NodeBought |
| 36 | k_eco | unlock | 4 | 25 | 20.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | mg_crush | buy | 4 | 25 | 20.64 | NodeBought |
| 36 | mg_ember | unlock | 4 | 25 | 20.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | mg_ember | buy | 4 | 25 | 20.64 | NodeBought |
| 36 | mg_link | buy | 4 | 25 | 20.64 | NodeBought |
| 36 | s_tanker | unlock | 4 | 25 | 20.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | s_tanker | buy | 4 | 25 | 20.64 | NodeBought |
| 36 | x_arm_drone | unlock | 4 | 25 | 20.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | x_claw_arm | unlock | 4 | 25 | 20.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | gate:12 | first_success | 4 | 26 | 21.40 | GateDie k=1 |
| 36 | b_pack | unlock | 5 | 26 | 21.41 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | d_fix | unlock | 5 | 26 | 21.41 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | ff_x | unlock | 5 | 26 | 21.41 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | k_claw | unlock | 5 | 26 | 21.41 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | planet:3 | arrival | 5 | 26 | 21.41 | 실제 궤도 진입 |
| 36 | trait:5 | appearance | 5 | 26 | 21.41 | 공개 활성/잔해: 성공 아님 |
| 36 | w_mine_p | unlock | 5 | 26 | 21.41 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | w_mine_u | unlock | 5 | 26 | 21.41 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | w_orb_a | unlock | 5 | 26 | 21.41 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | w_whip_q | unlock | 5 | 26 | 21.41 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | x_bh_eco | unlock | 5 | 26 | 21.41 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | z_jup | unlock | 5 | 26 | 21.41 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | awaken | buy | 5 | 26 | 21.88 | AwkOwned |
| 36 | b_long | unlock | 5 | 26 | 21.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | ff_x | buy | 5 | 26 | 21.88 | NodeBought |
| 36 | t_spot | unlock | 5 | 26 | 21.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | v_sweep | unlock | 5 | 26 | 21.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | v_sweep | buy | 5 | 26 | 21.88 | NodeBought |
| 36 | w_mine_p | buy | 5 | 26 | 21.88 | NodeBought |
| 36 | w_mine_u | buy | 5 | 26 | 21.88 | NodeBought |
| 36 | w_whip_q | buy | 5 | 26 | 21.88 | NodeBought |
| 36 | y_holeval | unlock | 5 | 26 | 21.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | z_jup | buy | 5 | 26 | 21.88 | NodeBought |
| 36 | gate:12 | repeat_success | 4 | 27 | 22.54 | GateDie k=1 |
| 36 | awaken | trigger | 5 | 27 | 22.59 | awakenCount 증가: 피해 귀속은 미측정 |
| 36 | b_det | unlock | 5 | 27 | 23.20 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | b_det | buy | 5 | 27 | 23.20 | NodeBought |
| 36 | k_claw | buy | 5 | 27 | 23.20 | NodeBought |
| 36 | l_luck | unlock | 5 | 27 | 23.20 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | s_recycle | unlock | 5 | 27 | 23.20 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | s_recycle | buy | 5 | 27 | 23.20 | NodeBought |
| 36 | s_speed | unlock | 5 | 27 | 23.20 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | s_speed | buy | 5 | 27 | 23.20 | NodeBought |
| 36 | t_spot | buy | 5 | 27 | 23.20 | NodeBought |
| 36 | w_orb_a | buy | 5 | 27 | 23.20 | NodeBought |
| 36 | y_holeval | buy | 5 | 27 | 23.20 | NodeBought |
| 36 | gate:3 | first_success | 5 | 29 | 25.14 | GateDie k=1 |
| 36 | d_pair | unlock | 6 | 29 | 25.15 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | i_claw | unlock | 6 | 29 | 25.15 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | planet:13 | arrival | 6 | 29 | 25.15 | 실제 궤도 진입 |
| 36 | trait:14 | appearance | 6 | 29 | 25.16 | 공개 활성/잔해: 성공 아님 |
| 36 | trait:14 | first_success | 6 | 29 | 25.18 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 36 | trait:14 | repeat_success | 6 | 29 | 25.30 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 36 | convoy2 | buy | 6 | 29 | 25.68 | e_convoy>=3 |
| 36 | l_luck | buy | 6 | 29 | 25.68 | NodeBought |
| 36 | gate:3 | repeat_success | 5 | 30 | 26.26 | GateDie k=1 |
| 36 | b_long | buy | 6 | 30 | 26.98 | NodeBought |
| 36 | b_pack | buy | 6 | 30 | 26.98 | NodeBought |
| 36 | d_fix | buy | 6 | 30 | 26.98 | NodeBought |
| 36 | d_pair | buy | 6 | 30 | 26.98 | NodeBought |
| 36 | i_claw | buy | 6 | 30 | 26.98 | NodeBought |
| 36 | i_drone | unlock | 6 | 30 | 26.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | i_drone | buy | 6 | 30 | 26.98 | NodeBought |
| 36 | i_eco | unlock | 6 | 30 | 26.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | i_eco | buy | 6 | 30 | 26.98 | NodeBought |
| 36 | k_eco | buy | 6 | 30 | 26.98 | NodeBought |
| 36 | l_again | unlock | 6 | 30 | 26.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | l_free | unlock | 6 | 30 | 26.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | l_free | buy | 6 | 30 | 26.98 | NodeBought |
| 36 | l_jack | unlock | 6 | 30 | 26.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | l_jack | buy | 6 | 30 | 26.98 | NodeBought |
| 36 | q_debt | unlock | 6 | 30 | 26.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | q_debt | buy | 6 | 30 | 26.98 | NodeBought |
| 36 | q_gold | unlock | 6 | 30 | 26.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | q_gold | buy | 6 | 30 | 26.98 | NodeBought |
| 36 | x_arm_drone | buy | 6 | 30 | 26.98 | NodeBought |
| 36 | x_bh_eco | buy | 6 | 30 | 26.98 | NodeBought |
| 36 | x_claw_arm | buy | 6 | 30 | 26.98 | NodeBought |
| 36 | x_drone_bh | unlock | 6 | 30 | 26.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | x_drone_bh | buy | 6 | 30 | 26.98 | NodeBought |
| 36 | x_route_claw | buy | 6 | 30 | 26.98 | NodeBought |
| 36 | l_again | buy | 6 | 31 | 28.30 | NodeBought |
| 36 | l_wild | unlock | 6 | 31 | 28.30 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | gate:13 | first_success | 6 | 32 | 28.93 | GateDie k=1 |
| 36 | k_after | unlock | 7 | 32 | 28.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | k_bh | unlock | 7 | 32 | 28.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | k_drone | unlock | 7 | 32 | 28.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | m3_awk | unlock | 7 | 32 | 28.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | m3_twin | unlock | 7 | 32 | 28.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | mg_arc | unlock | 7 | 32 | 28.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | mg_collapse | unlock | 7 | 32 | 28.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | mg_shard | unlock | 7 | 32 | 28.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | planet:4 | arrival | 7 | 32 | 28.94 | 실제 궤도 진입 |
| 36 | w_mine_q | unlock | 7 | 32 | 28.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | w_orb_e | unlock | 7 | 32 | 28.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | w_whip_a | unlock | 7 | 32 | 28.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | z_sat | unlock | 7 | 32 | 28.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | trait:6 | appearance | 7 | 32 | 29.02 | 공개 활성/잔해: 성공 아님 |
| 36 | trait:6 | first_success | 7 | 32 | 29.03 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 36 | trait:6 | repeat_success | 7 | 32 | 29.03 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 36 | c_frzx | unlock | 7 | 32 | 29.61 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | c_frzx | buy | 7 | 32 | 29.61 | NodeBought |
| 36 | l_wild | buy | 7 | 32 | 29.61 | NodeBought |
| 36 | m3_awk | buy | 7 | 32 | 29.61 | NodeBought |
| 36 | m3_twin | buy | 7 | 32 | 29.61 | NodeBought |
| 36 | s_cell | unlock | 7 | 32 | 29.61 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | t_ice | unlock | 7 | 32 | 29.61 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | v_front | unlock | 7 | 32 | 29.61 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | w_mine_q | buy | 7 | 32 | 29.61 | NodeBought |
| 36 | w_orb_e | buy | 7 | 32 | 29.61 | NodeBought |
| 36 | y_dronecrit | unlock | 7 | 32 | 29.61 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | y_dronecrit | buy | 7 | 32 | 29.61 | NodeBought |
| 36 | z_sat | buy | 7 | 32 | 29.61 | NodeBought |
| 36 | gate:13 | repeat_success | 6 | 33 | 30.19 | GateDie k=1 |
| 36 | gate:4 | first_success | 7 | 33 | 30.24 | GateDie k=1 |
| 36 | d_fact | unlock | 8 | 33 | 30.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | k_route | unlock | 8 | 33 | 30.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | mg_drone | unlock | 8 | 33 | 30.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | mg_omen | unlock | 8 | 33 | 30.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | planet:14 | arrival | 8 | 33 | 30.25 | 실제 궤도 진입 |
| 36 | q_meteor | unlock | 8 | 33 | 30.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | trait:15 | appearance | 8 | 33 | 30.27 | 공개 활성/잔해: 성공 아님 |
| 36 | trait:15 | first_success | 8 | 33 | 30.27 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 36 | trait:15 | repeat_success | 8 | 33 | 30.27 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 36 | mg_shard | buy | 8 | 33 | 30.78 | NodeBought |
| 36 | t_ice | buy | 8 | 33 | 30.78 | NodeBought |
| 36 | v_front | buy | 8 | 33 | 30.78 | NodeBought |
| 36 | w_whip_a | buy | 8 | 33 | 30.78 | NodeBought |
| 36 | gate:4 | repeat_success | 7 | 34 | 31.43 | GateDie k=1 |
| 36 | d_fact | buy | 8 | 34 | 31.95 | NodeBought |
| 36 | i_bh | unlock | 8 | 34 | 31.95 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | i_bh | buy | 8 | 34 | 31.95 | NodeBought |
| 36 | k_after | buy | 8 | 34 | 31.95 | NodeBought |
| 36 | k_bh | buy | 8 | 34 | 31.95 | NodeBought |
| 36 | k_drone | buy | 8 | 34 | 31.95 | NodeBought |
| 36 | mg_arc | buy | 8 | 34 | 31.95 | NodeBought |
| 36 | mg_collapse | buy | 8 | 34 | 31.95 | NodeBought |
| 36 | mg_drone | buy | 8 | 34 | 31.95 | NodeBought |
| 36 | mg_omen | buy | 8 | 34 | 31.95 | NodeBought |
| 36 | q_meteor | buy | 8 | 34 | 31.95 | NodeBought |
| 36 | s_cell | buy | 8 | 34 | 31.95 | NodeBought |
| 36 | i_route | unlock | 8 | 35 | 33.23 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | i_route | buy | 8 | 35 | 33.23 | NodeBought |
| 36 | k_route | buy | 8 | 35 | 33.23 | NodeBought |
| 36 | gate:14 | first_success | 8 | 37 | 35.42 | GateDie k=1 |
| 36 | planet:6 | arrival | 9 | 37 | 35.43 | 실제 궤도 진입 |
| 36 | w_mine_a | unlock | 9 | 37 | 35.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | w_whip_e | unlock | 9 | 37 | 35.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | z_ura | unlock | 9 | 37 | 35.43 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | b_echo | unlock | 9 | 37 | 35.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | c_shard | unlock | 9 | 37 | 35.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | t_cryst | unlock | 9 | 37 | 35.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | v_reclaim | unlock | 9 | 37 | 35.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | y_chainval | unlock | 9 | 37 | 35.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | z_ura | buy | 9 | 37 | 35.76 | NodeBought |
| 36 | gate:14 | repeat_success | 8 | 38 | 36.53 | GateDie k=1 |
| 36 | gate:6 | first_success | 9 | 38 | 36.72 | GateDie k=1 |
| 36 | k_vault | unlock | 10 | 38 | 36.74 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | planet:7 | arrival | 10 | 38 | 36.74 | 실제 궤도 진입 |
| 36 | q_sling | unlock | 10 | 38 | 36.74 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | z_nep | unlock | 10 | 38 | 36.74 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | trait:8 | appearance | 10 | 38 | 36.87 | 공개 활성/잔해: 성공 아님 |
| 36 | w_whip_e | buy | 10 | 38 | 37.03 | NodeBought |
| 36 | gate:6 | repeat_success | 9 | 39 | 37.86 | GateDie k=1 |
| 36 | b_echo | buy | 10 | 39 | 38.35 | NodeBought |
| 36 | c_shard | buy | 10 | 39 | 38.35 | NodeBought |
| 36 | d_gate | unlock | 10 | 39 | 38.35 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | d_gate | buy | 10 | 39 | 38.35 | NodeBought |
| 36 | g_tri | unlock | 10 | 39 | 38.35 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | g_tri | buy | 10 | 39 | 38.35 | NodeBought |
| 36 | t_cryst | buy | 10 | 39 | 38.35 | NodeBought |
| 36 | t_gust | unlock | 10 | 39 | 38.35 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | t_gust | buy | 10 | 39 | 38.35 | NodeBought |
| 36 | v_reclaim | buy | 10 | 39 | 38.35 | NodeBought |
| 36 | w_mine_a | buy | 10 | 39 | 38.35 | NodeBought |
| 36 | w_mine_e | unlock | 10 | 39 | 38.35 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | w_mine_e | buy | 10 | 39 | 38.35 | NodeBought |
| 36 | y_blastgate | unlock | 10 | 39 | 38.35 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | y_blastgate | buy | 10 | 39 | 38.35 | NodeBought |
| 36 | y_chainval | buy | 10 | 39 | 38.35 | NodeBought |
| 36 | z_nep | buy | 10 | 39 | 38.35 | NodeBought |
| 36 | k_vault | buy | 10 | 40 | 39.73 | NodeBought |
| 36 | q_sling | buy | 10 | 40 | 39.73 | NodeBought |
| 36 | gate:7 | first_success | 10 | 43 | 43.70 | GateDie k=1 |
| 36 | mg_echo | unlock | 11 | 43 | 43.71 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | planet:8 | arrival | 11 | 43 | 43.71 | 실제 궤도 진입 |
| 36 | q_rock | unlock | 11 | 43 | 43.71 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | w_orb_x | unlock | 11 | 43 | 43.71 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | z_kui | unlock | 11 | 43 | 43.71 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | trait:9 | appearance | 11 | 43 | 43.80 | 공개 활성/잔해: 성공 아님 |
| 36 | c_pierce | unlock | 11 | 43 | 43.83 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | c_pierce | buy | 11 | 43 | 43.83 | NodeBought |
| 36 | e_relic | unlock | 11 | 43 | 43.83 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | t_comet | unlock | 11 | 43 | 43.83 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | t_comet | buy | 11 | 43 | 43.83 | NodeBought |
| 36 | w_orb_x | buy | 11 | 43 | 43.83 | NodeBought |
| 36 | z_kui | buy | 11 | 43 | 43.83 | NodeBought |
| 36 | gate:7 | repeat_success | 10 | 44 | 44.63 | GateDie k=1 |
| 36 | trait:9 | first_success | 11 | 44 | 44.73 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 36 | trait:9 | repeat_success | 11 | 44 | 44.92 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 36 | e_relic | buy | 11 | 44 | 45.36 | NodeBought |
| 36 | mg_echo | buy | 11 | 44 | 45.36 | NodeBought |
| 36 | q_rock | buy | 11 | 44 | 45.36 | NodeBought |
| 36 | gate:8 | first_success | 11 | 46 | 47.97 | GateDie k=1 |
| 36 | m3_core | unlock | 12 | 46 | 47.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | mg_core | unlock | 12 | 46 | 47.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | o_mega | unlock | 12 | 46 | 47.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | planet:9 | arrival | 12 | 46 | 47.98 | 실제 궤도 진입 |
| 36 | w_whip_x | unlock | 12 | 46 | 47.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | z_oort | unlock | 12 | 46 | 47.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | trait:10 | appearance | 12 | 46 | 48.05 | 공개 활성/잔해: 성공 아님 |
| 36 | b_knot | unlock | 12 | 46 | 48.29 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | m3_core | buy | 12 | 46 | 48.29 | NodeBought |
| 36 | t_knot | unlock | 12 | 46 | 48.29 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | w_mine_x | unlock | 12 | 46 | 48.29 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | y_holegate | unlock | 12 | 46 | 48.29 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | y_holegate | buy | 12 | 46 | 48.29 | NodeBought |
| 36 | z_oort | buy | 12 | 46 | 48.29 | NodeBought |
| 36 | gate:8 | repeat_success | 11 | 47 | 49.13 | GateDie k=1 |
| 36 | b_knot | buy | 12 | 47 | 49.85 | NodeBought |
| 36 | mg_core | buy | 12 | 47 | 49.85 | NodeBought |
| 36 | o_mega | buy | 12 | 47 | 49.85 | NodeBought |
| 36 | t_knot | buy | 12 | 47 | 49.85 | NodeBought |
| 36 | w_mine_x | buy | 12 | 47 | 49.85 | NodeBought |
| 36 | w_whip_x | buy | 12 | 47 | 49.85 | NodeBought |
| 36 | gate:9 | first_success | 12 | 49 | 52.66 | GateDie k=1 |
| 36 | planet:10 | arrival | 13 | 49 | 52.67 | 실제 궤도 진입 |
| 36 | z_helio | unlock | 13 | 49 | 52.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | trait:11 | appearance | 13 | 49 | 52.79 | 공개 활성/잔해: 성공 아님 |
| 36 | gate:9 | repeat_success | 12 | 50 | 54.18 | GateDie k=1 |
| 36 | b_nova | unlock | 13 | 52 | 57.61 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | b_nova | buy | 13 | 52 | 57.61 | NodeBought |
| 36 | e_wave | unlock | 13 | 52 | 57.61 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | e_wave | buy | 13 | 52 | 57.61 | NodeBought |
| 36 | t_rev | unlock | 13 | 52 | 57.61 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | t_rev | buy | 13 | 52 | 57.61 | NodeBought |
| 36 | z_helio | buy | 13 | 52 | 57.61 | NodeBought |
| 36 | gate:10 | first_success | 13 | 54 | 60.50 | GateDie k=1 |
| 36 | planet:11 | arrival | 14 | 54 | 60.51 | 실제 궤도 진입 |
| 36 | z_inter | unlock | 14 | 54 | 60.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | trait:12 | appearance | 14 | 54 | 60.58 | 공개 활성/잔해: 성공 아님 |
| 36 | trait:12 | first_success | 14 | 54 | 60.61 | DbgCal 증가 |
| 36 | trait:12 | repeat_success | 14 | 54 | 60.82 | DbgCal 증가 |
| 36 | gate:10 | repeat_success | 13 | 55 | 62.13 | GateDie k=1 |
| 36 | c_final | unlock | 14 | 56 | 64.17 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | c_final | buy | 14 | 56 | 64.17 | NodeBought |
| 36 | e_final | unlock | 14 | 56 | 64.17 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | t_cal | unlock | 14 | 56 | 64.17 | State=Can/Poor (재화·열쇠 부족 허용) |
| 36 | t_cal | buy | 14 | 56 | 64.17 | NodeBought |
| 36 | z_inter | buy | 14 | 56 | 64.17 | NodeBought |
| 36 | e_final | buy | 14 | 57 | 66.03 | NodeBought |
| 43 | c_fuel | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | c_pow | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | e_val | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | planet:0 | arrival | 0 | 1 | 0.37 | 실제 궤도 진입 |
| 43 | form:0 | first_proc | 0 | 1 | 0.37 | dmgBy[0] 증가 |
| 43 | trait:1 | appearance | 0 | 1 | 0.45 | 공개 활성/잔해: 성공 아님 |
| 43 | c_pow | buy | 0 | 1 | 0.72 | NodeBought |
| 43 | c_rad | unlock | 0 | 1 | 0.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | trait:1 | first_success | 0 | 2 | 1.34 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 43 | damage:12 | first_proc | 0 | 2 | 1.34 | dmgBy[12] 증가 |
| 43 | trait:1 | repeat_success | 0 | 2 | 1.40 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 43 | c_rad | buy | 0 | 2 | 1.44 | NodeBought |
| 43 | c_fuel | buy | 0 | 7 | 5.03 | NodeBought |
| 43 | o_wide | unlock | 0 | 7 | 5.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | gate | first_success | 0 | 10 | 7.15 | GateDie k=1 |
| 43 | gate:0 | first_success | 0 | 10 | 7.15 | GateDie k=1 |
| 43 | c_first | unlock | 1 | 10 | 7.16 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | c_spd | unlock | 1 | 10 | 7.16 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | k_supply | unlock | 1 | 10 | 7.16 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | planet:1 | arrival | 1 | 10 | 7.16 | 실제 궤도 진입 |
| 43 | w_orb | unlock | 1 | 10 | 7.16 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | gate:0 | repeat_success | 0 | 11 | 7.77 | GateDie k=1 |
| 43 | trait:2 | appearance | 1 | 11 | 7.86 | 공개 활성/잔해: 성공 아님 |
| 43 | convoy | first_success | 1 | 16 | 11.53 | Broke: 호송 잔해 회수 |
| 43 | trait:2 | first_success | 1 | 16 | 11.68 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 43 | damage:10 | first_proc | 1 | 16 | 11.68 | dmgBy[10] 증가 |
| 43 | c_spd | buy | 1 | 17 | 12.48 | NodeBought |
| 43 | v_launch | unlock | 1 | 17 | 12.48 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | gate:1 | first_success | 1 | 18 | 13.03 | GateDie k=1 |
| 43 | b_n | unlock | 2 | 18 | 13.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | c_big | unlock | 2 | 18 | 13.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | c_find | unlock | 2 | 18 | 13.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | d_n | unlock | 2 | 18 | 13.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | m2_lens | unlock | 2 | 18 | 13.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | m2_pow | unlock | 2 | 18 | 13.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | mg_push | unlock | 2 | 18 | 13.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | planet:2 | arrival | 2 | 18 | 13.04 | 실제 궤도 진입 |
| 43 | v_legfuel | unlock | 2 | 18 | 13.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | v_volley | unlock | 2 | 18 | 13.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | w_whip | unlock | 2 | 18 | 13.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | trait:3 | appearance | 2 | 18 | 13.18 | 공개 활성/잔해: 성공 아님 |
| 43 | gate:1 | repeat_success | 1 | 19 | 13.79 | GateDie k=1 |
| 43 | trait:3 | first_success | 2 | 20 | 14.74 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 43 | convoy | repeat_success | 1 | 27 | 19.92 | Broke: 호송 잔해 회수 |
| 43 | c_first | buy | 2 | 27 | 20.17 | NodeBought |
| 43 | f_frost | buy | 2 | 27 | 20.17 | NodeBought |
| 43 | f_frost | unlock | 2 | 27 | 20.17 | 구매 성공으로 접근 가능 확인 (이전 관측 없을 때 상한 시각) |
| 43 | ff_a | unlock | 2 | 27 | 20.17 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | form | buy | 2 | 27 | 20.17 | NodeBought:f_frost |
| 43 | m3_gate | unlock | 2 | 27 | 20.17 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | m3_heat | unlock | 2 | 27 | 20.17 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | o_wide | buy | 2 | 27 | 20.17 | NodeBought |
| 43 | v_launch | buy | 2 | 27 | 20.17 | NodeBought |
| 43 | w_orb | buy | 2 | 27 | 20.17 | NodeBought |
| 43 | w_orb_p | unlock | 2 | 27 | 20.17 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | w_orb_u | unlock | 2 | 27 | 20.17 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | form | first_proc | 0 | 28 | 20.54 | 주포 피해 증가 (각성·연계 포함) |
| 43 | form:5 | first_proc | 0 | 28 | 20.54 | dmgBy[0] 증가 |
| 43 | damage:1 | first_proc | 0 | 28 | 20.55 | dmgBy[1] 증가 |
| 43 | d_mag | unlock | 2 | 28 | 20.95 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | e_att | unlock | 2 | 28 | 20.95 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | e_chip | unlock | 2 | 28 | 20.95 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | e_chip | buy | 2 | 28 | 20.95 | NodeBought |
| 43 | e_moonv | unlock | 2 | 28 | 20.95 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | e_moonv | buy | 2 | 28 | 20.95 | NodeBought |
| 43 | e_storm | unlock | 2 | 28 | 20.95 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | e_talk | unlock | 2 | 28 | 20.95 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | e_val | buy | 2 | 28 | 20.95 | NodeBought |
| 43 | e_vault | unlock | 2 | 28 | 20.95 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | e_vault | buy | 2 | 28 | 20.95 | NodeBought |
| 43 | k_supply | buy | 2 | 28 | 20.95 | NodeBought |
| 43 | t_line | unlock | 2 | 28 | 20.95 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | t_line | buy | 2 | 28 | 20.95 | NodeBought |
| 43 | trait:3 | repeat_success | 2 | 29 | 21.48 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 43 | c_big | buy | 2 | 29 | 21.80 | NodeBought |
| 43 | c_crit | unlock | 2 | 29 | 21.80 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | c_crit | buy | 2 | 29 | 21.80 | NodeBought |
| 43 | c_double | unlock | 2 | 29 | 21.80 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | c_double | buy | 2 | 29 | 21.80 | NodeBought |
| 43 | c_over | unlock | 2 | 29 | 21.80 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | c_spin | unlock | 2 | 29 | 21.80 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | e_storm | buy | 2 | 29 | 21.80 | NodeBought |
| 43 | ff_a | buy | 2 | 29 | 21.80 | NodeBought |
| 43 | ff_b | unlock | 2 | 29 | 21.80 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | ff_b | buy | 2 | 29 | 21.80 | NodeBought |
| 43 | m2_fuel | unlock | 2 | 29 | 21.80 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | m2_fuel | buy | 2 | 29 | 21.80 | NodeBought |
| 43 | m2_lens | buy | 2 | 29 | 21.80 | NodeBought |
| 43 | m2_pow | buy | 2 | 29 | 21.80 | NodeBought |
| 43 | m2_rate | unlock | 2 | 29 | 21.80 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | m2_rate | buy | 2 | 29 | 21.80 | NodeBought |
| 43 | m3_gate | buy | 2 | 29 | 21.80 | NodeBought |
| 43 | m3_heat | buy | 2 | 29 | 21.80 | NodeBought |
| 43 | mg_chill | unlock | 2 | 29 | 21.80 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | mg_mark | unlock | 2 | 29 | 21.80 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | t_rover | unlock | 2 | 29 | 21.80 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | t_rover | buy | 2 | 29 | 21.80 | NodeBought |
| 43 | w_orb_p | buy | 2 | 29 | 21.80 | NodeBought |
| 43 | w_orb_u | buy | 2 | 29 | 21.80 | NodeBought |
| 43 | w_whip | buy | 2 | 29 | 21.80 | NodeBought |
| 43 | damage:2 | first_proc | 0 | 30 | 22.18 | dmgBy[2] 증가 |
| 43 | gate:2 | first_success | 2 | 30 | 22.29 | GateDie k=1 |
| 43 | b_ignite | unlock | 3 | 30 | 22.30 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | ff_c | unlock | 3 | 30 | 22.30 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | planet:5 | arrival | 3 | 30 | 22.30 | 실제 궤도 진입 |
| 43 | w_mine | unlock | 3 | 30 | 22.30 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | w_orb_q | unlock | 3 | 30 | 22.30 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | w_slot2 | unlock | 3 | 30 | 22.30 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | w_whip_p | unlock | 3 | 30 | 22.30 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | w_whip_u | unlock | 3 | 30 | 22.30 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | z_belt | unlock | 3 | 30 | 22.30 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | trait:4 | appearance | 3 | 30 | 22.39 | 공개 활성/잔해: 성공 아님 |
| 43 | trait:4 | first_success | 3 | 30 | 22.62 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 43 | trait:4 | repeat_success | 3 | 30 | 22.68 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 43 | gate:2 | repeat_success | 2 | 31 | 23.20 | GateDie k=1 |
| 43 | b_br | unlock | 3 | 35 | 27.45 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | b_cap | unlock | 3 | 35 | 27.45 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | b_cap | buy | 3 | 35 | 27.45 | NodeBought |
| 43 | b_n | buy | 3 | 35 | 27.45 | NodeBought |
| 43 | b_tank | unlock | 3 | 35 | 27.45 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | c_find | buy | 3 | 35 | 27.45 | NodeBought |
| 43 | c_over | buy | 3 | 35 | 27.45 | NodeBought |
| 43 | c_spin | buy | 3 | 35 | 27.45 | NodeBought |
| 43 | d_mag | buy | 3 | 35 | 27.45 | NodeBought |
| 43 | d_n | buy | 3 | 35 | 27.45 | NodeBought |
| 43 | e_att | buy | 3 | 35 | 27.45 | NodeBought |
| 43 | e_brink | unlock | 3 | 35 | 27.45 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | e_brink | buy | 3 | 35 | 27.45 | NodeBought |
| 43 | e_convoy | unlock | 3 | 35 | 27.45 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | e_convoy | buy | 3 | 35 | 27.45 | NodeBought |
| 43 | e_guard | unlock | 3 | 35 | 27.45 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | e_guard | buy | 3 | 35 | 27.45 | NodeBought |
| 43 | e_save | unlock | 3 | 35 | 27.45 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | e_save | buy | 3 | 35 | 27.45 | NodeBought |
| 43 | e_talk | buy | 3 | 35 | 27.45 | NodeBought |
| 43 | e_used | unlock | 3 | 35 | 27.45 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | e_used | buy | 3 | 35 | 27.45 | NodeBought |
| 43 | h_markhop | unlock | 3 | 35 | 27.45 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | h_salvo | unlock | 3 | 35 | 27.45 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | mg_chill | buy | 3 | 35 | 27.45 | NodeBought |
| 43 | mg_gold | unlock | 3 | 35 | 27.45 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | mg_gold | buy | 3 | 35 | 27.45 | NodeBought |
| 43 | mg_mark | buy | 3 | 35 | 27.45 | NodeBought |
| 43 | mg_push | buy | 3 | 35 | 27.45 | NodeBought |
| 43 | v_legfuel | buy | 3 | 35 | 27.45 | NodeBought |
| 43 | v_volley | buy | 3 | 35 | 27.45 | NodeBought |
| 43 | damage:9 | first_proc | 0 | 36 | 27.82 | dmgBy[9] 증가 |
| 43 | drone | first_success | 0 | 36 | 27.82 | 드론 회수 수입>0 (처치 귀속은 미측정) |
| 43 | blackhole | first_proc | 0 | 36 | 27.82 | dmgBy[11] 증가: 실제 피해 |
| 43 | damage:11 | first_proc | 0 | 36 | 27.82 | dmgBy[11] 증가 |
| 43 | blackhole | first_success | 3 | 36 | 28.05 | Release: 흡수 잔해 24개 회수 |
| 43 | blackhole | repeat_success | 3 | 36 | 28.17 | Release: 흡수 잔해 18개 회수 |
| 43 | b_br | buy | 3 | 36 | 28.41 | NodeBought |
| 43 | b_chain | unlock | 3 | 36 | 28.41 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | b_rock | unlock | 3 | 37 | 29.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | t_ore | unlock | 3 | 37 | 29.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | v_arrive | unlock | 3 | 37 | 29.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | v_chase | unlock | 3 | 37 | 29.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | y_weapval | unlock | 3 | 37 | 29.34 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | z_belt | buy | 3 | 37 | 29.34 | NodeBought |
| 43 | b_rock | buy | 3 | 38 | 30.32 | NodeBought |
| 43 | ff_c | buy | 3 | 38 | 30.32 | NodeBought |
| 43 | mg_crush | unlock | 3 | 38 | 30.32 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | mg_link | unlock | 3 | 38 | 30.32 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | v_arrive | buy | 3 | 38 | 30.32 | NodeBought |
| 43 | v_chase | buy | 3 | 38 | 30.32 | NodeBought |
| 43 | w_mine | buy | 3 | 38 | 30.32 | NodeBought |
| 43 | w_whip_u | buy | 3 | 38 | 30.32 | NodeBought |
| 43 | damage:4 | first_proc | 2 | 39 | 30.74 | dmgBy[4] 증가 |
| 43 | w_orb_q | buy | 3 | 39 | 31.29 | NodeBought |
| 43 | w_whip_p | buy | 3 | 39 | 31.29 | NodeBought |
| 43 | b_chain | buy | 3 | 40 | 32.30 | NodeBought |
| 43 | b_tank | buy | 3 | 40 | 32.30 | NodeBought |
| 43 | mg_crush | buy | 3 | 40 | 32.30 | NodeBought |
| 43 | mg_link | buy | 3 | 40 | 32.30 | NodeBought |
| 43 | t_ore | buy | 3 | 40 | 32.30 | NodeBought |
| 43 | t_vein | unlock | 3 | 40 | 32.30 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | t_vein | buy | 3 | 40 | 32.30 | NodeBought |
| 43 | w_slot2 | buy | 3 | 40 | 32.30 | NodeBought |
| 43 | y_weapval | buy | 3 | 40 | 32.30 | NodeBought |
| 43 | gate:5 | first_success | 3 | 41 | 33.04 | GateDie k=1 |
| 43 | planet:12 | arrival | 4 | 41 | 33.05 | 실제 궤도 진입 |
| 43 | x_route_claw | unlock | 4 | 41 | 33.05 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | trait:13 | appearance | 4 | 41 | 33.06 | 공개 활성/잔해: 성공 아님 |
| 43 | trait:13 | first_success | 4 | 41 | 33.07 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 43 | trait:13 | repeat_success | 4 | 41 | 33.07 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 43 | gate:5 | repeat_success | 3 | 42 | 34.02 | GateDie k=1 |
| 43 | b_ignite | buy | 4 | 42 | 34.39 | NodeBought |
| 43 | k_eco | unlock | 4 | 42 | 34.39 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | mg_ember | unlock | 4 | 44 | 36.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | mg_ember | buy | 4 | 45 | 37.58 | NodeBought |
| 43 | d_escort | unlock | 4 | 46 | 38.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | d_reach | unlock | 4 | 46 | 38.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | d_spd | unlock | 4 | 46 | 38.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | gate:12 | first_success | 4 | 48 | 40.52 | GateDie k=1 |
| 43 | ff_x | unlock | 5 | 48 | 40.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | k_claw | unlock | 5 | 48 | 40.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | planet:3 | arrival | 5 | 48 | 40.53 | 실제 궤도 진입 |
| 43 | trait:5 | appearance | 5 | 48 | 40.53 | 공개 활성/잔해: 성공 아님 |
| 43 | w_mine_p | unlock | 5 | 48 | 40.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | w_mine_u | unlock | 5 | 48 | 40.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | w_orb_a | unlock | 5 | 48 | 40.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | w_whip_q | unlock | 5 | 48 | 40.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | x_bh_eco | unlock | 5 | 48 | 40.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | z_jup | unlock | 5 | 48 | 40.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | gate:12 | repeat_success | 4 | 49 | 41.58 | GateDie k=1 |
| 43 | d_grade | unlock | 5 | 50 | 42.93 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | d_reach | buy | 5 | 50 | 42.93 | NodeBought |
| 43 | d_sig | unlock | 5 | 50 | 42.93 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | d_spd | buy | 5 | 50 | 42.93 | NodeBought |
| 43 | x_arm_drone | unlock | 5 | 50 | 42.93 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | b_long | unlock | 5 | 52 | 45.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | b_pr | unlock | 5 | 52 | 45.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | d_escort | buy | 5 | 52 | 45.07 | NodeBought |
| 43 | d_fix | unlock | 5 | 52 | 45.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | d_grade | buy | 5 | 52 | 45.07 | NodeBought |
| 43 | d_sig | buy | 5 | 52 | 45.07 | NodeBought |
| 43 | s_tanker | unlock | 5 | 52 | 45.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | s_tanker | buy | 5 | 52 | 45.07 | NodeBought |
| 43 | t_spot | unlock | 5 | 52 | 45.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | v_sweep | unlock | 5 | 52 | 45.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | y_holeval | unlock | 5 | 52 | 45.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | z_jup | buy | 5 | 52 | 45.07 | NodeBought |
| 43 | awaken | buy | 5 | 53 | 46.19 | AwkOwned |
| 43 | b_pack | unlock | 5 | 53 | 46.19 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | b_pf | unlock | 5 | 53 | 46.19 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | b_pf | buy | 5 | 53 | 46.19 | NodeBought |
| 43 | b_pr | buy | 5 | 53 | 46.19 | NodeBought |
| 43 | c_magnet | unlock | 5 | 53 | 46.19 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | c_magnet | buy | 5 | 53 | 46.19 | NodeBought |
| 43 | ff_x | buy | 5 | 53 | 46.19 | NodeBought |
| 43 | x_claw_arm | unlock | 5 | 53 | 46.19 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | awaken | trigger | 5 | 54 | 46.90 | awakenCount 증가: 피해 귀속은 미측정 |
| 43 | v_sweep | buy | 5 | 54 | 47.31 | NodeBought |
| 43 | w_mine_u | buy | 5 | 54 | 47.31 | NodeBought |
| 43 | w_whip_q | buy | 5 | 54 | 47.31 | NodeBought |
| 43 | t_spot | buy | 5 | 55 | 48.46 | NodeBought |
| 43 | w_mine_p | buy | 5 | 55 | 48.46 | NodeBought |
| 43 | gate:3 | first_success | 5 | 56 | 49.30 | GateDie k=1 |
| 43 | d_pair | unlock | 6 | 56 | 49.31 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | planet:13 | arrival | 6 | 56 | 49.31 | 실제 궤도 진입 |
| 43 | trait:14 | appearance | 6 | 56 | 49.32 | 공개 활성/잔해: 성공 아님 |
| 43 | trait:14 | first_success | 6 | 56 | 49.35 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 43 | trait:14 | repeat_success | 6 | 56 | 49.47 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 43 | gate:3 | repeat_success | 5 | 57 | 50.43 | GateDie k=1 |
| 43 | e_shop | unlock | 6 | 57 | 50.74 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | e_shop | buy | 6 | 57 | 50.74 | NodeBought |
| 43 | i_claw | unlock | 6 | 58 | 51.89 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | k_claw | buy | 6 | 58 | 51.89 | NodeBought |
| 43 | w_orb_a | buy | 6 | 58 | 51.89 | NodeBought |
| 43 | y_holeval | buy | 6 | 58 | 51.89 | NodeBought |
| 43 | s_speed | unlock | 6 | 59 | 52.96 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | b_det | unlock | 6 | 60 | 54.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | b_det | buy | 6 | 60 | 54.03 | NodeBought |
| 43 | l_luck | unlock | 6 | 60 | 54.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | s_recycle | unlock | 6 | 60 | 54.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | s_recycle | buy | 6 | 60 | 54.03 | NodeBought |
| 43 | s_speed | buy | 6 | 60 | 54.03 | NodeBought |
| 43 | convoy2 | buy | 6 | 62 | 56.21 | e_convoy>=3 |
| 43 | i_eco | unlock | 6 | 63 | 57.31 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | k_eco | buy | 6 | 63 | 57.31 | NodeBought |
| 43 | q_gold | unlock | 6 | 63 | 57.31 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | q_gold | buy | 6 | 63 | 57.31 | NodeBought |
| 43 | x_arm_drone | buy | 6 | 63 | 57.31 | NodeBought |
| 43 | x_claw_arm | buy | 6 | 63 | 57.31 | NodeBought |
| 43 | x_route_claw | buy | 6 | 63 | 57.31 | NodeBought |
| 43 | gate:13 | first_success | 6 | 64 | 57.89 | GateDie k=1 |
| 43 | k_after | unlock | 7 | 64 | 57.90 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | k_bh | unlock | 7 | 64 | 57.90 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | m3_awk | unlock | 7 | 64 | 57.90 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | m3_twin | unlock | 7 | 64 | 57.90 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | mg_arc | unlock | 7 | 64 | 57.90 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | mg_collapse | unlock | 7 | 64 | 57.90 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | mg_shard | unlock | 7 | 64 | 57.90 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | planet:4 | arrival | 7 | 64 | 57.90 | 실제 궤도 진입 |
| 43 | w_mine_q | unlock | 7 | 64 | 57.90 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | w_orb_e | unlock | 7 | 64 | 57.90 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | w_whip_a | unlock | 7 | 64 | 57.90 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | z_sat | unlock | 7 | 64 | 57.90 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | trait:6 | appearance | 7 | 64 | 57.98 | 공개 활성/잔해: 성공 아님 |
| 43 | trait:6 | first_success | 7 | 64 | 57.98 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 43 | trait:6 | repeat_success | 7 | 64 | 57.99 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 43 | c_frzx | unlock | 7 | 64 | 58.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | l_luck | buy | 7 | 64 | 58.44 | NodeBought |
| 43 | m3_awk | buy | 7 | 64 | 58.44 | NodeBought |
| 43 | m3_twin | buy | 7 | 64 | 58.44 | NodeBought |
| 43 | s_cell | unlock | 7 | 64 | 58.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | t_ice | unlock | 7 | 64 | 58.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | v_front | unlock | 7 | 64 | 58.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | w_orb_e | buy | 7 | 64 | 58.44 | NodeBought |
| 43 | y_dronecrit | unlock | 7 | 64 | 58.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | z_sat | buy | 7 | 64 | 58.44 | NodeBought |
| 43 | gate:13 | repeat_success | 6 | 65 | 59.00 | GateDie k=1 |
| 43 | b_long | buy | 7 | 65 | 59.61 | NodeBought |
| 43 | b_pack | buy | 7 | 65 | 59.61 | NodeBought |
| 43 | c_frzx | buy | 7 | 65 | 59.61 | NodeBought |
| 43 | d_fix | buy | 7 | 65 | 59.61 | NodeBought |
| 43 | l_again | unlock | 7 | 65 | 59.61 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | t_ice | buy | 7 | 65 | 59.61 | NodeBought |
| 43 | w_mine_q | buy | 7 | 65 | 59.61 | NodeBought |
| 43 | x_drone_bh | unlock | 7 | 65 | 59.61 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | y_dronecrit | buy | 7 | 65 | 59.61 | NodeBought |
| 43 | d_pair | buy | 7 | 66 | 60.79 | NodeBought |
| 43 | i_claw | buy | 7 | 66 | 60.79 | NodeBought |
| 43 | i_drone | unlock | 7 | 66 | 60.79 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | i_drone | buy | 7 | 66 | 60.79 | NodeBought |
| 43 | l_free | unlock | 7 | 66 | 60.79 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | l_free | buy | 7 | 66 | 60.79 | NodeBought |
| 43 | l_jack | unlock | 7 | 66 | 60.79 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | q_debt | unlock | 7 | 66 | 60.79 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | v_front | buy | 7 | 66 | 60.79 | NodeBought |
| 43 | w_whip_a | buy | 7 | 66 | 60.79 | NodeBought |
| 43 | x_drone_bh | buy | 7 | 66 | 60.79 | NodeBought |
| 43 | i_eco | buy | 7 | 67 | 61.99 | NodeBought |
| 43 | k_drone | unlock | 7 | 67 | 61.99 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | l_again | buy | 7 | 67 | 61.99 | NodeBought |
| 43 | l_jack | buy | 7 | 67 | 61.99 | NodeBought |
| 43 | l_wild | unlock | 7 | 67 | 61.99 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | l_wild | buy | 7 | 67 | 61.99 | NodeBought |
| 43 | mg_arc | buy | 7 | 67 | 61.99 | NodeBought |
| 43 | mg_collapse | buy | 7 | 67 | 61.99 | NodeBought |
| 43 | mg_shard | buy | 7 | 67 | 61.99 | NodeBought |
| 43 | q_debt | buy | 7 | 67 | 61.99 | NodeBought |
| 43 | s_cell | buy | 7 | 67 | 61.99 | NodeBought |
| 43 | x_bh_eco | buy | 7 | 67 | 61.99 | NodeBought |
| 43 | gate:4 | first_success | 7 | 69 | 63.90 | GateDie k=1 |
| 43 | d_fact | unlock | 8 | 69 | 63.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | k_route | unlock | 8 | 69 | 63.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | mg_drone | unlock | 8 | 69 | 63.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | mg_omen | unlock | 8 | 69 | 63.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | planet:14 | arrival | 8 | 69 | 63.91 | 실제 궤도 진입 |
| 43 | q_meteor | unlock | 8 | 69 | 63.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | trait:15 | appearance | 8 | 69 | 63.92 | 공개 활성/잔해: 성공 아님 |
| 43 | trait:15 | first_success | 8 | 69 | 63.92 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 43 | trait:15 | repeat_success | 8 | 69 | 63.92 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 43 | d_fact | buy | 8 | 69 | 64.51 | NodeBought |
| 43 | i_bh | unlock | 8 | 69 | 64.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | i_bh | buy | 8 | 69 | 64.51 | NodeBought |
| 43 | k_after | buy | 8 | 69 | 64.51 | NodeBought |
| 43 | k_bh | buy | 8 | 69 | 64.51 | NodeBought |
| 43 | k_drone | buy | 8 | 69 | 64.51 | NodeBought |
| 43 | mg_drone | buy | 8 | 69 | 64.51 | NodeBought |
| 43 | mg_omen | buy | 8 | 69 | 64.51 | NodeBought |
| 43 | q_meteor | buy | 8 | 69 | 64.51 | NodeBought |
| 43 | gate:4 | repeat_success | 7 | 70 | 65.11 | GateDie k=1 |
| 43 | gate:14 | first_success | 8 | 71 | 66.83 | GateDie k=1 |
| 43 | planet:6 | arrival | 9 | 71 | 66.84 | 실제 궤도 진입 |
| 43 | w_mine_a | unlock | 9 | 71 | 66.84 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | w_whip_e | unlock | 9 | 71 | 66.84 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | z_ura | unlock | 9 | 71 | 66.84 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | b_echo | unlock | 9 | 71 | 67.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | c_shard | unlock | 9 | 71 | 67.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | t_cryst | unlock | 9 | 71 | 67.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | t_cryst | buy | 9 | 71 | 67.44 | NodeBought |
| 43 | v_reclaim | unlock | 9 | 71 | 67.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | v_reclaim | buy | 9 | 71 | 67.44 | NodeBought |
| 43 | w_mine_a | buy | 9 | 71 | 67.44 | NodeBought |
| 43 | w_whip_e | buy | 9 | 71 | 67.44 | NodeBought |
| 43 | y_chainval | unlock | 9 | 71 | 67.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | y_chainval | buy | 9 | 71 | 67.44 | NodeBought |
| 43 | z_ura | buy | 9 | 71 | 67.44 | NodeBought |
| 43 | gate:14 | repeat_success | 8 | 72 | 68.12 | GateDie k=1 |
| 43 | trait:7 | appearance | 9 | 72 | 68.93 | 공개 활성/잔해: 성공 아님 |
| 43 | trait:7 | first_success | 9 | 72 | 68.93 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 43 | trait:7 | repeat_success | 9 | 72 | 68.93 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 43 | b_echo | buy | 9 | 72 | 68.97 | NodeBought |
| 43 | c_shard | buy | 9 | 72 | 68.97 | NodeBought |
| 43 | i_route | unlock | 9 | 72 | 68.97 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | i_route | buy | 9 | 72 | 68.97 | NodeBought |
| 43 | k_route | buy | 9 | 72 | 68.97 | NodeBought |
| 43 | gate:6 | first_success | 9 | 75 | 72.94 | GateDie k=1 |
| 43 | k_vault | unlock | 10 | 75 | 72.95 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | planet:7 | arrival | 10 | 75 | 72.95 | 실제 궤도 진입 |
| 43 | q_sling | unlock | 10 | 75 | 72.95 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | w_mine_e | unlock | 10 | 75 | 72.95 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | z_nep | unlock | 10 | 75 | 72.95 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | trait:8 | appearance | 10 | 75 | 73.09 | 공개 활성/잔해: 성공 아님 |
| 43 | d_gate | unlock | 10 | 75 | 73.60 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | d_gate | buy | 10 | 75 | 73.60 | NodeBought |
| 43 | g_tri | unlock | 10 | 75 | 73.60 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | g_tri | buy | 10 | 75 | 73.60 | NodeBought |
| 43 | t_gust | unlock | 10 | 75 | 73.60 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | t_gust | buy | 10 | 75 | 73.60 | NodeBought |
| 43 | w_mine_e | buy | 10 | 75 | 73.60 | NodeBought |
| 43 | y_blastgate | unlock | 10 | 75 | 73.60 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | y_blastgate | buy | 10 | 75 | 73.60 | NodeBought |
| 43 | z_nep | buy | 10 | 75 | 73.60 | NodeBought |
| 43 | gate:6 | repeat_success | 9 | 76 | 74.37 | GateDie k=1 |
| 43 | k_vault | buy | 10 | 76 | 74.97 | NodeBought |
| 43 | q_sling | buy | 10 | 76 | 74.97 | NodeBought |
| 43 | gate:7 | first_success | 10 | 79 | 78.87 | GateDie k=1 |
| 43 | mg_echo | unlock | 11 | 79 | 78.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | planet:8 | arrival | 11 | 79 | 78.88 | 실제 궤도 진입 |
| 43 | q_rock | unlock | 11 | 79 | 78.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | w_orb_x | unlock | 11 | 79 | 78.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | z_kui | unlock | 11 | 79 | 78.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | c_pierce | unlock | 11 | 79 | 79.06 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | c_pierce | buy | 11 | 79 | 79.06 | NodeBought |
| 43 | e_relic | unlock | 11 | 79 | 79.06 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | t_comet | unlock | 11 | 79 | 79.06 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | t_comet | buy | 11 | 79 | 79.06 | NodeBought |
| 43 | z_kui | buy | 11 | 79 | 79.06 | NodeBought |
| 43 | gate:7 | repeat_success | 10 | 80 | 80.02 | GateDie k=1 |
| 43 | trait:9 | appearance | 11 | 80 | 80.31 | 공개 활성/잔해: 성공 아님 |
| 43 | trait:9 | first_success | 11 | 80 | 80.32 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 43 | e_relic | buy | 11 | 80 | 80.50 | NodeBought |
| 43 | mg_echo | buy | 11 | 80 | 80.50 | NodeBought |
| 43 | q_rock | buy | 11 | 80 | 80.50 | NodeBought |
| 43 | w_orb_x | buy | 11 | 80 | 80.50 | NodeBought |
| 43 | trait:9 | repeat_success | 11 | 81 | 81.58 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 43 | gate:8 | first_success | 11 | 82 | 83.08 | GateDie k=1 |
| 43 | m3_core | unlock | 12 | 82 | 83.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | mg_core | unlock | 12 | 82 | 83.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | o_mega | unlock | 12 | 82 | 83.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | planet:9 | arrival | 12 | 82 | 83.09 | 실제 궤도 진입 |
| 43 | w_whip_x | unlock | 12 | 82 | 83.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | z_oort | unlock | 12 | 82 | 83.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | trait:10 | appearance | 12 | 82 | 83.16 | 공개 활성/잔해: 성공 아님 |
| 43 | gate:8 | repeat_success | 11 | 83 | 84.37 | GateDie k=1 |
| 43 | trait:10 | first_success | 12 | 83 | 84.79 | DbgKnot 증가 |
| 43 | b_knot | unlock | 12 | 83 | 84.87 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | m3_core | buy | 12 | 83 | 84.87 | NodeBought |
| 43 | t_knot | unlock | 12 | 83 | 84.87 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | t_knot | buy | 12 | 83 | 84.87 | NodeBought |
| 43 | w_mine_x | unlock | 12 | 83 | 84.87 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | y_holegate | unlock | 12 | 83 | 84.87 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | y_holegate | buy | 12 | 83 | 84.87 | NodeBought |
| 43 | z_oort | buy | 12 | 83 | 84.87 | NodeBought |
| 43 | b_knot | buy | 12 | 84 | 86.39 | NodeBought |
| 43 | mg_core | buy | 12 | 84 | 86.39 | NodeBought |
| 43 | o_mega | buy | 12 | 84 | 86.39 | NodeBought |
| 43 | w_mine_x | buy | 12 | 84 | 86.39 | NodeBought |
| 43 | w_whip_x | buy | 12 | 84 | 86.39 | NodeBought |
| 43 | gate:9 | first_success | 12 | 86 | 89.29 | GateDie k=1 |
| 43 | planet:10 | arrival | 13 | 86 | 89.30 | 실제 궤도 진입 |
| 43 | z_helio | unlock | 13 | 86 | 89.30 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | trait:11 | appearance | 13 | 86 | 89.42 | 공개 활성/잔해: 성공 아님 |
| 43 | gate:9 | repeat_success | 12 | 87 | 90.80 | GateDie k=1 |
| 43 | b_nova | unlock | 13 | 88 | 93.87 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | e_wave | unlock | 13 | 88 | 93.87 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | t_rev | unlock | 13 | 88 | 93.87 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | z_helio | buy | 13 | 88 | 93.87 | NodeBought |
| 43 | b_nova | buy | 13 | 89 | 96.18 | NodeBought |
| 43 | e_wave | buy | 13 | 89 | 96.18 | NodeBought |
| 43 | t_rev | buy | 13 | 89 | 96.18 | NodeBought |
| 43 | gate:10 | first_success | 13 | 91 | 99.84 | GateDie k=1 |
| 43 | planet:11 | arrival | 14 | 91 | 99.85 | 실제 궤도 진입 |
| 43 | z_inter | unlock | 14 | 91 | 99.85 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | trait:12 | appearance | 14 | 91 | 99.92 | 공개 활성/잔해: 성공 아님 |
| 43 | trait:12 | first_success | 14 | 91 | 99.94 | DbgCal 증가 |
| 43 | trait:12 | repeat_success | 14 | 91 | 100.14 | DbgCal 증가 |
| 43 | c_final | unlock | 14 | 91 | 100.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | c_final | buy | 14 | 91 | 100.94 | NodeBought |
| 43 | e_final | unlock | 14 | 91 | 100.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | t_cal | unlock | 14 | 91 | 100.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 43 | z_inter | buy | 14 | 91 | 100.94 | NodeBought |
| 43 | gate:10 | repeat_success | 13 | 92 | 101.87 | GateDie k=1 |
| 43 | e_final | buy | 14 | 92 | 103.45 | NodeBought |
| 43 | t_cal | buy | 14 | 92 | 103.45 | NodeBought |
| 50 | c_fuel | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | c_pow | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | e_val | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | planet:0 | arrival | 0 | 1 | 0.37 | 실제 궤도 진입 |
| 50 | form:0 | first_proc | 0 | 1 | 0.37 | dmgBy[0] 증가 |
| 50 | trait:1 | appearance | 0 | 1 | 0.45 | 공개 활성/잔해: 성공 아님 |
| 50 | trait:1 | first_success | 0 | 1 | 0.52 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 50 | damage:12 | first_proc | 0 | 1 | 0.52 | dmgBy[12] 증가 |
| 50 | c_pow | buy | 0 | 1 | 0.72 | NodeBought |
| 50 | c_rad | unlock | 0 | 1 | 0.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | trait:1 | repeat_success | 0 | 2 | 1.42 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 50 | c_rad | buy | 0 | 2 | 1.52 | NodeBought |
| 50 | c_fuel | buy | 0 | 7 | 5.55 | NodeBought |
| 50 | o_wide | unlock | 0 | 7 | 5.55 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | gate | first_success | 0 | 10 | 7.87 | GateDie k=1 |
| 50 | gate:0 | first_success | 0 | 10 | 7.87 | GateDie k=1 |
| 50 | c_first | unlock | 1 | 10 | 7.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | c_spd | unlock | 1 | 10 | 7.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | k_supply | unlock | 1 | 10 | 7.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | planet:1 | arrival | 1 | 10 | 7.88 | 실제 궤도 진입 |
| 50 | w_orb | unlock | 1 | 10 | 7.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | trait:2 | appearance | 1 | 10 | 7.97 | 공개 활성/잔해: 성공 아님 |
| 50 | gate:0 | repeat_success | 0 | 11 | 8.65 | GateDie k=1 |
| 50 | gate:1 | first_success | 1 | 18 | 15.25 | GateDie k=1 |
| 50 | b_n | unlock | 2 | 18 | 15.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | c_big | unlock | 2 | 18 | 15.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | c_find | unlock | 2 | 18 | 15.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | d_n | unlock | 2 | 18 | 15.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | m2_lens | unlock | 2 | 18 | 15.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | m2_pow | unlock | 2 | 18 | 15.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | mg_push | unlock | 2 | 18 | 15.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | planet:2 | arrival | 2 | 18 | 15.26 | 실제 궤도 진입 |
| 50 | v_legfuel | unlock | 2 | 18 | 15.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | v_volley | unlock | 2 | 18 | 15.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | w_whip | unlock | 2 | 18 | 15.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | trait:3 | appearance | 2 | 18 | 15.26 | 공개 활성/잔해: 성공 아님 |
| 50 | gate:1 | repeat_success | 1 | 19 | 16.18 | GateDie k=1 |
| 50 | convoy | first_success | 1 | 23 | 20.00 | Broke: 호송 잔해 회수 |
| 50 | f_clus | unlock | 2 | 27 | 24.16 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | f_frost | unlock | 2 | 27 | 24.16 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | f_harpoon | unlock | 2 | 27 | 24.16 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | f_laser | unlock | 2 | 27 | 24.16 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | f_missile | unlock | 2 | 27 | 24.16 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | f_tesla | unlock | 2 | 27 | 24.16 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | f_frost | buy | 2 | 28 | 25.12 | NodeBought |
| 50 | ff_a | unlock | 2 | 28 | 25.12 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | form | buy | 2 | 28 | 25.12 | NodeBought:f_frost |
| 50 | m3_gate | unlock | 2 | 28 | 25.12 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | m3_heat | unlock | 2 | 28 | 25.12 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | form | first_proc | 0 | 29 | 25.49 | 주포 피해 증가 (각성·연계 포함) |
| 50 | form:5 | first_proc | 0 | 29 | 25.49 | dmgBy[0] 증가 |
| 50 | trait:3 | first_success | 2 | 29 | 25.62 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 50 | convoy | repeat_success | 2 | 29 | 25.81 | Broke: 호송 잔해 회수 |
| 50 | trait:3 | repeat_success | 2 | 29 | 25.87 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 50 | c_first | buy | 2 | 29 | 26.13 | NodeBought |
| 50 | c_spd | buy | 2 | 29 | 26.13 | NodeBought |
| 50 | d_mag | unlock | 2 | 29 | 26.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | e_att | unlock | 2 | 29 | 26.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | e_chip | unlock | 2 | 29 | 26.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | e_chip | buy | 2 | 29 | 26.13 | NodeBought |
| 50 | e_storm | unlock | 2 | 29 | 26.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | e_val | buy | 2 | 29 | 26.13 | NodeBought |
| 50 | e_vault | unlock | 2 | 29 | 26.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | o_wide | buy | 2 | 29 | 26.13 | NodeBought |
| 50 | t_line | unlock | 2 | 29 | 26.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | t_line | buy | 2 | 29 | 26.13 | NodeBought |
| 50 | v_launch | unlock | 2 | 29 | 26.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | v_launch | buy | 2 | 29 | 26.13 | NodeBought |
| 50 | w_orb | buy | 2 | 29 | 26.13 | NodeBought |
| 50 | w_orb_p | unlock | 2 | 29 | 26.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | w_orb_u | unlock | 2 | 29 | 26.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | damage:1 | first_proc | 2 | 30 | 26.57 | dmgBy[1] 증가 |
| 50 | gate:2 | first_success | 2 | 30 | 27.02 | GateDie k=1 |
| 50 | planet:5 | arrival | 3 | 30 | 27.03 | 실제 궤도 진입 |
| 50 | w_mine | unlock | 3 | 30 | 27.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | w_orb_q | unlock | 3 | 30 | 27.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | w_slot2 | unlock | 3 | 30 | 27.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | z_belt | unlock | 3 | 30 | 27.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | trait:4 | appearance | 3 | 30 | 27.11 | 공개 활성/잔해: 성공 아님 |
| 50 | gate:2 | repeat_success | 2 | 31 | 27.92 | GateDie k=1 |
| 50 | e_moonv | unlock | 3 | 40 | 37.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | e_moonv | buy | 3 | 40 | 37.13 | NodeBought |
| 50 | e_talk | unlock | 3 | 40 | 37.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | e_vault | buy | 3 | 40 | 37.13 | NodeBought |
| 50 | k_supply | buy | 3 | 40 | 37.13 | NodeBought |
| 50 | c_crit | unlock | 3 | 41 | 38.10 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | c_double | unlock | 3 | 41 | 38.10 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | c_spin | unlock | 3 | 41 | 38.10 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | ff_a | buy | 3 | 41 | 38.10 | NodeBought |
| 50 | ff_b | unlock | 3 | 41 | 38.10 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | ff_b | buy | 3 | 41 | 38.10 | NodeBought |
| 50 | ff_c | unlock | 3 | 41 | 38.10 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | m2_fuel | unlock | 3 | 41 | 38.10 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | m2_lens | buy | 3 | 41 | 38.10 | NodeBought |
| 50 | m2_pow | buy | 3 | 41 | 38.10 | NodeBought |
| 50 | m2_rate | unlock | 3 | 41 | 38.10 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | m2_rate | buy | 3 | 41 | 38.10 | NodeBought |
| 50 | b_ignite | unlock | 3 | 42 | 39.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | c_big | buy | 3 | 42 | 39.11 | NodeBought |
| 50 | c_crit | buy | 3 | 42 | 39.11 | NodeBought |
| 50 | c_double | buy | 3 | 42 | 39.11 | NodeBought |
| 50 | c_over | unlock | 3 | 42 | 39.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | e_storm | buy | 3 | 42 | 39.11 | NodeBought |
| 50 | m2_fuel | buy | 3 | 42 | 39.11 | NodeBought |
| 50 | m3_gate | buy | 3 | 42 | 39.11 | NodeBought |
| 50 | m3_heat | buy | 3 | 42 | 39.11 | NodeBought |
| 50 | mg_chill | unlock | 3 | 42 | 39.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | mg_mark | unlock | 3 | 42 | 39.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | t_rover | unlock | 3 | 42 | 39.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | t_rover | buy | 3 | 42 | 39.11 | NodeBought |
| 50 | w_orb_p | buy | 3 | 42 | 39.11 | NodeBought |
| 50 | w_orb_u | buy | 3 | 42 | 39.11 | NodeBought |
| 50 | w_whip | buy | 3 | 42 | 39.11 | NodeBought |
| 50 | w_whip_p | unlock | 3 | 42 | 39.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | w_whip_u | unlock | 3 | 42 | 39.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | damage:2 | first_proc | 2 | 43 | 39.59 | dmgBy[2] 증가 |
| 50 | trait:4 | first_success | 3 | 43 | 40.13 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 50 | b_br | unlock | 3 | 43 | 40.24 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | b_br | buy | 3 | 43 | 40.24 | NodeBought |
| 50 | b_cap | unlock | 3 | 43 | 40.24 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | b_cap | buy | 3 | 43 | 40.24 | NodeBought |
| 50 | b_chain | unlock | 3 | 43 | 40.24 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | b_n | buy | 3 | 43 | 40.24 | NodeBought |
| 50 | b_tank | unlock | 3 | 43 | 40.24 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | c_find | buy | 3 | 43 | 40.24 | NodeBought |
| 50 | c_over | buy | 3 | 43 | 40.24 | NodeBought |
| 50 | c_spin | buy | 3 | 43 | 40.24 | NodeBought |
| 50 | d_mag | buy | 3 | 43 | 40.24 | NodeBought |
| 50 | d_n | buy | 3 | 43 | 40.24 | NodeBought |
| 50 | e_att | buy | 3 | 43 | 40.24 | NodeBought |
| 50 | e_brink | unlock | 3 | 43 | 40.24 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | e_brink | buy | 3 | 43 | 40.24 | NodeBought |
| 50 | e_convoy | unlock | 3 | 43 | 40.24 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | e_convoy | buy | 3 | 43 | 40.24 | NodeBought |
| 50 | e_guard | unlock | 3 | 43 | 40.24 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | e_guard | buy | 3 | 43 | 40.24 | NodeBought |
| 50 | e_save | unlock | 3 | 43 | 40.24 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | e_save | buy | 3 | 43 | 40.24 | NodeBought |
| 50 | e_talk | buy | 3 | 43 | 40.24 | NodeBought |
| 50 | e_used | unlock | 3 | 43 | 40.24 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | e_used | buy | 3 | 43 | 40.24 | NodeBought |
| 50 | h_markhop | unlock | 3 | 43 | 40.24 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | h_salvo | unlock | 3 | 43 | 40.24 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | mg_chill | buy | 3 | 43 | 40.24 | NodeBought |
| 50 | mg_gold | unlock | 3 | 43 | 40.24 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | mg_gold | buy | 3 | 43 | 40.24 | NodeBought |
| 50 | mg_mark | buy | 3 | 43 | 40.24 | NodeBought |
| 50 | mg_push | buy | 3 | 43 | 40.24 | NodeBought |
| 50 | v_legfuel | buy | 3 | 43 | 40.24 | NodeBought |
| 50 | v_volley | buy | 3 | 43 | 40.24 | NodeBought |
| 50 | damage:9 | first_proc | 0 | 44 | 40.61 | dmgBy[9] 증가 |
| 50 | drone | first_success | 0 | 44 | 40.61 | 드론 회수 수입>0 (처치 귀속은 미측정) |
| 50 | trait:4 | repeat_success | 3 | 44 | 40.83 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 50 | blackhole | first_proc | 3 | 44 | 40.85 | dmgBy[11] 증가: 실제 피해 |
| 50 | damage:11 | first_proc | 3 | 44 | 40.85 | dmgBy[11] 증가 |
| 50 | blackhole | first_success | 3 | 44 | 40.89 | Release: 흡수 잔해 44개 회수 |
| 50 | blackhole | repeat_success | 3 | 44 | 41.06 | Release: 흡수 잔해 75개 회수 |
| 50 | b_rock | unlock | 3 | 45 | 42.50 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | ff_c | buy | 3 | 45 | 42.50 | NodeBought |
| 50 | t_ore | unlock | 3 | 45 | 42.50 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | v_arrive | unlock | 3 | 45 | 42.50 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | v_chase | unlock | 3 | 45 | 42.50 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | y_weapval | unlock | 3 | 45 | 42.50 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | z_belt | buy | 3 | 45 | 42.50 | NodeBought |
| 50 | mg_link | unlock | 3 | 46 | 43.56 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | b_rock | buy | 3 | 47 | 44.72 | NodeBought |
| 50 | mg_crush | unlock | 3 | 47 | 44.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | t_ore | buy | 3 | 47 | 44.72 | NodeBought |
| 50 | t_vein | unlock | 3 | 47 | 44.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | v_arrive | buy | 3 | 47 | 44.72 | NodeBought |
| 50 | v_chase | buy | 3 | 47 | 44.72 | NodeBought |
| 50 | w_mine | buy | 3 | 47 | 44.72 | NodeBought |
| 50 | w_orb_q | buy | 3 | 47 | 44.72 | NodeBought |
| 50 | w_whip_p | buy | 3 | 47 | 44.72 | NodeBought |
| 50 | w_whip_u | buy | 3 | 47 | 44.72 | NodeBought |
| 50 | damage:4 | first_proc | 2 | 48 | 45.14 | dmgBy[4] 증가 |
| 50 | t_vein | buy | 3 | 49 | 47.15 | NodeBought |
| 50 | w_slot2 | buy | 3 | 49 | 47.15 | NodeBought |
| 50 | y_weapval | buy | 3 | 49 | 47.15 | NodeBought |
| 50 | gate:5 | first_success | 3 | 50 | 48.02 | GateDie k=1 |
| 50 | planet:12 | arrival | 4 | 50 | 48.03 | 실제 궤도 진입 |
| 50 | x_route_claw | unlock | 4 | 50 | 48.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | trait:13 | appearance | 4 | 50 | 48.15 | 공개 활성/잔해: 성공 아님 |
| 50 | trait:13 | first_success | 4 | 50 | 48.15 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 50 | trait:13 | repeat_success | 4 | 50 | 48.15 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 50 | gate:5 | repeat_success | 3 | 51 | 49.30 | GateDie k=1 |
| 50 | mg_link | buy | 4 | 52 | 51.09 | NodeBought |
| 50 | b_chain | buy | 4 | 53 | 52.42 | NodeBought |
| 50 | mg_crush | buy | 4 | 53 | 52.42 | NodeBought |
| 50 | b_tank | buy | 4 | 54 | 53.75 | NodeBought |
| 50 | damage:10 | first_proc | 1 | 55 | 54.14 | dmgBy[10] 증가 |
| 50 | b_ignite | buy | 4 | 55 | 55.08 | NodeBought |
| 50 | k_eco | unlock | 4 | 55 | 55.08 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | mg_ember | unlock | 4 | 55 | 55.08 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | mg_ember | buy | 4 | 55 | 55.08 | NodeBought |
| 50 | gate:12 | first_success | 4 | 56 | 56.25 | GateDie k=1 |
| 50 | ff_x | unlock | 5 | 56 | 56.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | k_claw | unlock | 5 | 56 | 56.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | planet:3 | arrival | 5 | 56 | 56.26 | 실제 궤도 진입 |
| 50 | trait:5 | appearance | 5 | 56 | 56.26 | 공개 활성/잔해: 성공 아님 |
| 50 | w_mine_p | unlock | 5 | 56 | 56.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | w_mine_u | unlock | 5 | 56 | 56.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | w_orb_a | unlock | 5 | 56 | 56.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | w_whip_q | unlock | 5 | 56 | 56.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | x_bh_eco | unlock | 5 | 56 | 56.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | z_jup | unlock | 5 | 56 | 56.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | gate:12 | repeat_success | 4 | 57 | 57.59 | GateDie k=1 |
| 50 | b_long | unlock | 5 | 61 | 63.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | d_escort | unlock | 5 | 61 | 63.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | d_grade | unlock | 5 | 61 | 63.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | d_reach | unlock | 5 | 61 | 63.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | d_spd | unlock | 5 | 61 | 63.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | d_spd | buy | 5 | 61 | 63.03 | NodeBought |
| 50 | t_spot | unlock | 5 | 61 | 63.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | v_sweep | unlock | 5 | 61 | 63.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | y_holeval | unlock | 5 | 61 | 63.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | z_jup | buy | 5 | 61 | 63.03 | NodeBought |
| 50 | d_reach | buy | 5 | 62 | 64.42 | NodeBought |
| 50 | d_sig | unlock | 5 | 62 | 64.42 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | x_arm_drone | unlock | 5 | 62 | 64.42 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | gate:3 | first_success | 5 | 63 | 65.64 | GateDie k=1 |
| 50 | planet:13 | arrival | 6 | 63 | 65.65 | 실제 궤도 진입 |
| 50 | trait:14 | appearance | 6 | 63 | 65.66 | 공개 활성/잔해: 성공 아님 |
| 50 | trait:14 | first_success | 6 | 63 | 65.67 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 50 | gate:3 | repeat_success | 5 | 67 | 71.20 | GateDie k=1 |
| 50 | trait:14 | repeat_success | 6 | 67 | 71.23 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 50 | d_escort | buy | 5 | 69 | 73.97 | NodeBought |
| 50 | d_grade | buy | 5 | 69 | 73.97 | NodeBought |
| 50 | d_pair | unlock | 5 | 69 | 73.97 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | d_sig | buy | 5 | 69 | 73.97 | NodeBought |
| 50 | s_tanker | unlock | 5 | 69 | 73.97 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | w_mine_u | buy | 5 | 69 | 73.97 | NodeBought |
| 50 | awaken | buy | 6 | 70 | 75.37 | AwkOwned |
| 50 | ff_x | buy | 6 | 70 | 75.37 | NodeBought |
| 50 | s_tanker | buy | 6 | 70 | 75.37 | NodeBought |
| 50 | awaken | trigger | 4 | 71 | 76.07 | awakenCount 증가: 피해 귀속은 미측정 |
| 50 | v_sweep | buy | 6 | 71 | 76.76 | NodeBought |
| 50 | w_mine_p | buy | 6 | 71 | 76.76 | NodeBought |
| 50 | w_whip_q | buy | 6 | 71 | 76.76 | NodeBought |
| 50 | b_pack | unlock | 6 | 72 | 78.18 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | b_pf | unlock | 6 | 72 | 78.18 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | b_pf | buy | 6 | 72 | 78.18 | NodeBought |
| 50 | b_pr | unlock | 6 | 72 | 78.18 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | b_pr | buy | 6 | 72 | 78.18 | NodeBought |
| 50 | c_magnet | unlock | 6 | 72 | 78.18 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | c_magnet | buy | 6 | 72 | 78.18 | NodeBought |
| 50 | d_fix | unlock | 6 | 72 | 78.18 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | i_claw | unlock | 6 | 72 | 78.18 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | k_claw | buy | 6 | 72 | 78.18 | NodeBought |
| 50 | t_spot | buy | 6 | 72 | 78.18 | NodeBought |
| 50 | w_orb_a | buy | 6 | 72 | 78.18 | NodeBought |
| 50 | x_claw_arm | unlock | 6 | 72 | 78.18 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | y_holeval | buy | 6 | 72 | 78.18 | NodeBought |
| 50 | e_shop | unlock | 6 | 73 | 79.52 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | e_shop | buy | 6 | 73 | 79.52 | NodeBought |
| 50 | b_det | unlock | 6 | 74 | 80.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | b_det | buy | 6 | 74 | 80.91 | NodeBought |
| 50 | l_luck | unlock | 6 | 74 | 80.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | l_luck | buy | 6 | 74 | 80.91 | NodeBought |
| 50 | s_recycle | unlock | 6 | 74 | 80.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | s_recycle | buy | 6 | 74 | 80.91 | NodeBought |
| 50 | s_speed | unlock | 6 | 74 | 80.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | s_speed | buy | 6 | 74 | 80.91 | NodeBought |
| 50 | gate:13 | first_success | 6 | 75 | 81.77 | GateDie k=1 |
| 50 | k_after | unlock | 7 | 75 | 81.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | k_bh | unlock | 7 | 75 | 81.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | m3_awk | unlock | 7 | 75 | 81.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | m3_twin | unlock | 7 | 75 | 81.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | mg_arc | unlock | 7 | 75 | 81.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | mg_collapse | unlock | 7 | 75 | 81.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | mg_shard | unlock | 7 | 75 | 81.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | planet:4 | arrival | 7 | 75 | 81.78 | 실제 궤도 진입 |
| 50 | w_mine_q | unlock | 7 | 75 | 81.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | w_orb_e | unlock | 7 | 75 | 81.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | w_whip_a | unlock | 7 | 75 | 81.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | z_sat | unlock | 7 | 75 | 81.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | trait:6 | appearance | 7 | 75 | 81.87 | 공개 활성/잔해: 성공 아님 |
| 50 | trait:6 | first_success | 7 | 75 | 81.87 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 50 | trait:6 | repeat_success | 7 | 75 | 81.87 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 50 | c_frzx | unlock | 7 | 75 | 82.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | convoy2 | buy | 7 | 75 | 82.28 | e_convoy>=3 |
| 50 | i_eco | unlock | 7 | 75 | 82.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | k_eco | buy | 7 | 75 | 82.28 | NodeBought |
| 50 | q_gold | unlock | 7 | 75 | 82.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | q_gold | buy | 7 | 75 | 82.28 | NodeBought |
| 50 | s_cell | unlock | 7 | 75 | 82.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | t_ice | unlock | 7 | 75 | 82.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | v_front | unlock | 7 | 75 | 82.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | x_arm_drone | buy | 7 | 75 | 82.28 | NodeBought |
| 50 | x_claw_arm | buy | 7 | 75 | 82.28 | NodeBought |
| 50 | x_route_claw | buy | 7 | 75 | 82.28 | NodeBought |
| 50 | y_dronecrit | unlock | 7 | 75 | 82.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | z_sat | buy | 7 | 75 | 82.28 | NodeBought |
| 50 | gate:13 | repeat_success | 6 | 76 | 82.94 | GateDie k=1 |
| 50 | b_pack | buy | 7 | 76 | 83.76 | NodeBought |
| 50 | c_frzx | buy | 7 | 76 | 83.76 | NodeBought |
| 50 | d_fix | buy | 7 | 76 | 83.76 | NodeBought |
| 50 | l_again | unlock | 7 | 76 | 83.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | l_free | unlock | 7 | 76 | 83.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | l_jack | unlock | 7 | 76 | 83.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | m3_awk | buy | 7 | 76 | 83.76 | NodeBought |
| 50 | m3_twin | buy | 7 | 76 | 83.76 | NodeBought |
| 50 | w_orb_e | buy | 7 | 76 | 83.76 | NodeBought |
| 50 | x_drone_bh | unlock | 7 | 76 | 83.76 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | b_long | buy | 7 | 77 | 85.28 | NodeBought |
| 50 | l_free | buy | 7 | 77 | 85.28 | NodeBought |
| 50 | q_debt | unlock | 7 | 77 | 85.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | t_ice | buy | 7 | 77 | 85.28 | NodeBought |
| 50 | w_mine_q | buy | 7 | 77 | 85.28 | NodeBought |
| 50 | y_dronecrit | buy | 7 | 77 | 85.28 | NodeBought |
| 50 | k_drone | unlock | 7 | 78 | 86.79 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | l_jack | buy | 7 | 78 | 86.79 | NodeBought |
| 50 | q_debt | buy | 7 | 78 | 86.79 | NodeBought |
| 50 | v_front | buy | 7 | 78 | 86.79 | NodeBought |
| 50 | w_whip_a | buy | 7 | 78 | 86.79 | NodeBought |
| 50 | x_bh_eco | buy | 7 | 78 | 86.79 | NodeBought |
| 50 | x_drone_bh | buy | 7 | 78 | 86.79 | NodeBought |
| 50 | d_pair | buy | 7 | 79 | 88.32 | NodeBought |
| 50 | i_claw | buy | 7 | 79 | 88.32 | NodeBought |
| 50 | i_drone | unlock | 7 | 79 | 88.32 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | i_drone | buy | 7 | 79 | 88.32 | NodeBought |
| 50 | i_eco | buy | 7 | 79 | 88.32 | NodeBought |
| 50 | l_again | buy | 7 | 79 | 88.32 | NodeBought |
| 50 | l_wild | unlock | 7 | 79 | 88.32 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | l_wild | buy | 7 | 79 | 88.32 | NodeBought |
| 50 | mg_arc | buy | 7 | 80 | 89.87 | NodeBought |
| 50 | mg_collapse | buy | 7 | 80 | 89.87 | NodeBought |
| 50 | mg_shard | buy | 7 | 80 | 89.87 | NodeBought |
| 50 | s_cell | buy | 7 | 80 | 89.87 | NodeBought |
| 50 | gate:4 | first_success | 7 | 82 | 92.27 | GateDie k=1 |
| 50 | d_fact | unlock | 8 | 82 | 92.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | k_route | unlock | 8 | 82 | 92.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | mg_drone | unlock | 8 | 82 | 92.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | mg_omen | unlock | 8 | 82 | 92.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | planet:14 | arrival | 8 | 82 | 92.28 | 실제 궤도 진입 |
| 50 | q_meteor | unlock | 8 | 82 | 92.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | trait:15 | appearance | 8 | 82 | 92.39 | 공개 활성/잔해: 성공 아님 |
| 50 | trait:15 | first_success | 8 | 82 | 92.39 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 50 | trait:15 | repeat_success | 8 | 82 | 92.39 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 50 | i_bh | unlock | 8 | 82 | 93.16 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | i_bh | buy | 8 | 82 | 93.16 | NodeBought |
| 50 | k_after | buy | 8 | 82 | 93.16 | NodeBought |
| 50 | k_bh | buy | 8 | 82 | 93.16 | NodeBought |
| 50 | k_drone | buy | 8 | 82 | 93.16 | NodeBought |
| 50 | mg_drone | buy | 8 | 82 | 93.16 | NodeBought |
| 50 | q_meteor | buy | 8 | 82 | 93.16 | NodeBought |
| 50 | gate:4 | repeat_success | 7 | 83 | 93.82 | GateDie k=1 |
| 50 | d_fact | buy | 8 | 83 | 94.78 | NodeBought |
| 50 | i_route | unlock | 8 | 83 | 94.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | i_route | buy | 8 | 83 | 94.78 | NodeBought |
| 50 | k_route | buy | 8 | 83 | 94.78 | NodeBought |
| 50 | mg_omen | buy | 8 | 83 | 94.78 | NodeBought |
| 50 | gate:14 | first_success | 8 | 85 | 97.43 | GateDie k=1 |
| 50 | planet:6 | arrival | 9 | 85 | 97.44 | 실제 궤도 진입 |
| 50 | w_mine_a | unlock | 9 | 85 | 97.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | w_whip_e | unlock | 9 | 85 | 97.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | z_ura | unlock | 9 | 85 | 97.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | trait:7 | appearance | 9 | 85 | 97.87 | 공개 활성/잔해: 성공 아님 |
| 50 | trait:7 | first_success | 9 | 85 | 97.87 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 50 | trait:7 | repeat_success | 9 | 85 | 97.87 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 50 | b_echo | unlock | 9 | 85 | 97.90 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | c_shard | unlock | 9 | 85 | 97.90 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | t_cryst | unlock | 9 | 85 | 97.90 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | v_reclaim | unlock | 9 | 85 | 97.90 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | w_whip_e | buy | 9 | 85 | 97.90 | NodeBought |
| 50 | y_chainval | unlock | 9 | 85 | 97.90 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | z_ura | buy | 9 | 85 | 97.90 | NodeBought |
| 50 | gate:14 | repeat_success | 8 | 86 | 98.66 | GateDie k=1 |
| 50 | gate:6 | first_success | 9 | 86 | 98.85 | GateDie k=1 |
| 50 | k_vault | unlock | 10 | 86 | 98.86 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | planet:7 | arrival | 10 | 86 | 98.86 | 실제 궤도 진입 |
| 50 | q_sling | unlock | 10 | 86 | 98.86 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | z_nep | unlock | 10 | 86 | 98.86 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | trait:8 | appearance | 10 | 86 | 98.99 | 공개 활성/잔해: 성공 아님 |
| 50 | d_gate | unlock | 10 | 86 | 99.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | d_gate | buy | 10 | 86 | 99.37 | NodeBought |
| 50 | g_tri | unlock | 10 | 86 | 99.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | g_tri | buy | 10 | 86 | 99.37 | NodeBought |
| 50 | t_cryst | buy | 10 | 86 | 99.37 | NodeBought |
| 50 | t_gust | unlock | 10 | 86 | 99.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | t_gust | buy | 10 | 86 | 99.37 | NodeBought |
| 50 | v_reclaim | buy | 10 | 86 | 99.37 | NodeBought |
| 50 | w_mine_a | buy | 10 | 86 | 99.37 | NodeBought |
| 50 | w_mine_e | unlock | 10 | 86 | 99.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | w_mine_e | buy | 10 | 86 | 99.37 | NodeBought |
| 50 | y_blastgate | unlock | 10 | 86 | 99.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | y_blastgate | buy | 10 | 86 | 99.37 | NodeBought |
| 50 | y_chainval | buy | 10 | 86 | 99.37 | NodeBought |
| 50 | z_nep | buy | 10 | 86 | 99.37 | NodeBought |
| 50 | gate:6 | repeat_success | 9 | 87 | 100.14 | GateDie k=1 |
| 50 | b_echo | buy | 10 | 87 | 100.95 | NodeBought |
| 50 | c_shard | buy | 10 | 87 | 100.95 | NodeBought |
| 50 | k_vault | buy | 10 | 87 | 100.95 | NodeBought |
| 50 | q_sling | buy | 10 | 87 | 100.95 | NodeBought |
| 50 | gate:7 | first_success | 10 | 90 | 105.37 | GateDie k=1 |
| 50 | mg_echo | unlock | 11 | 90 | 105.38 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | planet:8 | arrival | 11 | 90 | 105.38 | 실제 궤도 진입 |
| 50 | q_rock | unlock | 11 | 90 | 105.38 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | w_orb_x | unlock | 11 | 90 | 105.38 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | z_kui | unlock | 11 | 90 | 105.38 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | c_pierce | unlock | 11 | 90 | 105.58 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | c_pierce | buy | 11 | 90 | 105.58 | NodeBought |
| 50 | e_relic | unlock | 11 | 90 | 105.58 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | t_comet | unlock | 11 | 90 | 105.58 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | z_kui | buy | 11 | 90 | 105.58 | NodeBought |
| 50 | gate:7 | repeat_success | 10 | 91 | 106.48 | GateDie k=1 |
| 50 | trait:9 | appearance | 11 | 91 | 106.58 | 공개 활성/잔해: 성공 아님 |
| 50 | trait:9 | first_success | 11 | 91 | 106.58 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 50 | trait:9 | repeat_success | 11 | 91 | 106.94 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 50 | e_relic | buy | 11 | 91 | 107.24 | NodeBought |
| 50 | mg_echo | buy | 11 | 91 | 107.24 | NodeBought |
| 50 | q_rock | buy | 11 | 91 | 107.24 | NodeBought |
| 50 | t_comet | buy | 11 | 91 | 107.24 | NodeBought |
| 50 | w_orb_x | buy | 11 | 91 | 107.24 | NodeBought |
| 50 | gate:8 | first_success | 11 | 93 | 110.16 | GateDie k=1 |
| 50 | m3_core | unlock | 12 | 93 | 110.17 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | mg_core | unlock | 12 | 93 | 110.17 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | o_mega | unlock | 12 | 93 | 110.17 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | planet:9 | arrival | 12 | 93 | 110.17 | 실제 궤도 진입 |
| 50 | w_whip_x | unlock | 12 | 93 | 110.17 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | z_oort | unlock | 12 | 93 | 110.17 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | trait:10 | appearance | 12 | 93 | 110.24 | 공개 활성/잔해: 성공 아님 |
| 50 | b_knot | unlock | 12 | 93 | 110.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | t_knot | unlock | 12 | 93 | 110.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | y_holegate | unlock | 12 | 93 | 110.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | y_holegate | buy | 12 | 93 | 110.53 | NodeBought |
| 50 | z_oort | buy | 12 | 93 | 110.53 | NodeBought |
| 50 | gate:8 | repeat_success | 11 | 94 | 111.41 | GateDie k=1 |
| 50 | b_knot | buy | 12 | 94 | 112.28 | NodeBought |
| 50 | m3_core | buy | 12 | 94 | 112.28 | NodeBought |
| 50 | mg_core | buy | 12 | 94 | 112.28 | NodeBought |
| 50 | o_mega | buy | 12 | 94 | 112.28 | NodeBought |
| 50 | t_knot | buy | 12 | 94 | 112.28 | NodeBought |
| 50 | w_mine_x | unlock | 12 | 94 | 112.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | w_mine_x | buy | 12 | 94 | 112.28 | NodeBought |
| 50 | w_whip_x | buy | 12 | 94 | 112.28 | NodeBought |
| 50 | gate:9 | first_success | 12 | 96 | 115.48 | GateDie k=1 |
| 50 | planet:10 | arrival | 13 | 96 | 115.49 | 실제 궤도 진입 |
| 50 | z_helio | unlock | 13 | 96 | 115.49 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | trait:11 | appearance | 13 | 96 | 115.61 | 공개 활성/잔해: 성공 아님 |
| 50 | gate:9 | repeat_success | 12 | 97 | 117.12 | GateDie k=1 |
| 50 | b_nova | unlock | 13 | 100 | 122.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | e_wave | unlock | 13 | 100 | 122.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | t_rev | unlock | 13 | 100 | 122.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | z_helio | buy | 13 | 100 | 122.51 | NodeBought |
| 50 | e_wave | buy | 13 | 101 | 124.36 | NodeBought |
| 50 | t_rev | buy | 13 | 101 | 124.36 | NodeBought |
| 50 | gate:10 | first_success | 13 | 102 | 125.85 | GateDie k=1 |
| 50 | planet:11 | arrival | 14 | 102 | 125.86 | 실제 궤도 진입 |
| 50 | z_inter | unlock | 14 | 102 | 125.86 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | trait:12 | appearance | 14 | 102 | 125.93 | 공개 활성/잔해: 성공 아님 |
| 50 | trait:12 | first_success | 14 | 102 | 125.96 | DbgCal 증가 |
| 50 | gate:10 | repeat_success | 13 | 103 | 127.56 | GateDie k=1 |
| 50 | trait:12 | repeat_success | 14 | 103 | 127.68 | DbgCal 증가 |
| 50 | b_nova | buy | 14 | 107 | 135.11 | NodeBought |
| 50 | c_final | unlock | 14 | 107 | 135.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | c_final | buy | 14 | 107 | 135.11 | NodeBought |
| 50 | e_final | unlock | 14 | 107 | 135.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | e_final | buy | 14 | 107 | 135.11 | NodeBought |
| 50 | t_cal | unlock | 14 | 107 | 135.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 50 | t_cal | buy | 14 | 107 | 135.11 | NodeBought |
| 50 | z_inter | buy | 14 | 107 | 135.11 | NodeBought |
| 57 | c_fuel | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | c_pow | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | e_val | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | planet:0 | arrival | 0 | 1 | 0.37 | 실제 궤도 진입 |
| 57 | form:0 | first_proc | 0 | 1 | 0.37 | dmgBy[0] 증가 |
| 57 | trait:1 | appearance | 0 | 1 | 0.45 | 공개 활성/잔해: 성공 아님 |
| 57 | c_pow | buy | 0 | 1 | 0.72 | NodeBought |
| 57 | c_rad | unlock | 0 | 1 | 0.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | trait:1 | first_success | 0 | 2 | 1.29 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 57 | damage:12 | first_proc | 0 | 2 | 1.29 | dmgBy[12] 증가 |
| 57 | c_rad | buy | 0 | 2 | 1.44 | NodeBought |
| 57 | trait:1 | repeat_success | 0 | 3 | 1.96 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 57 | c_fuel | buy | 0 | 7 | 5.03 | NodeBought |
| 57 | o_wide | unlock | 0 | 7 | 5.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | gate | first_success | 0 | 10 | 7.05 | GateDie k=1 |
| 57 | gate:0 | first_success | 0 | 10 | 7.05 | GateDie k=1 |
| 57 | c_first | unlock | 1 | 10 | 7.06 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | c_spd | unlock | 1 | 10 | 7.06 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | k_supply | unlock | 1 | 10 | 7.06 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | planet:1 | arrival | 1 | 10 | 7.06 | 실제 궤도 진입 |
| 57 | w_orb | unlock | 1 | 10 | 7.06 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | trait:2 | appearance | 1 | 10 | 7.15 | 공개 활성/잔해: 성공 아님 |
| 57 | gate:0 | repeat_success | 0 | 11 | 7.78 | GateDie k=1 |
| 57 | gate:1 | first_success | 1 | 18 | 13.08 | GateDie k=1 |
| 57 | b_n | unlock | 2 | 18 | 13.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | c_big | unlock | 2 | 18 | 13.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | c_find | unlock | 2 | 18 | 13.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | d_n | unlock | 2 | 18 | 13.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | m2_lens | unlock | 2 | 18 | 13.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | m2_pow | unlock | 2 | 18 | 13.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | mg_push | unlock | 2 | 18 | 13.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | planet:2 | arrival | 2 | 18 | 13.09 | 실제 궤도 진입 |
| 57 | v_legfuel | unlock | 2 | 18 | 13.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | v_volley | unlock | 2 | 18 | 13.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | w_whip | unlock | 2 | 18 | 13.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | trait:3 | appearance | 2 | 18 | 13.14 | 공개 활성/잔해: 성공 아님 |
| 57 | gate:1 | repeat_success | 1 | 19 | 13.74 | GateDie k=1 |
| 57 | trait:3 | first_success | 2 | 20 | 14.69 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 57 | c_spd | buy | 2 | 27 | 20.07 | NodeBought |
| 57 | f_frost | buy | 2 | 27 | 20.07 | NodeBought |
| 57 | f_frost | unlock | 2 | 27 | 20.07 | 구매 성공으로 접근 가능 확인 (이전 관측 없을 때 상한 시각) |
| 57 | ff_a | unlock | 2 | 27 | 20.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | form | buy | 2 | 27 | 20.07 | NodeBought:f_frost |
| 57 | m3_gate | unlock | 2 | 27 | 20.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | m3_heat | unlock | 2 | 27 | 20.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | v_launch | unlock | 2 | 27 | 20.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | form | first_proc | 0 | 28 | 20.44 | 주포 피해 증가 (각성·연계 포함) |
| 57 | form:5 | first_proc | 0 | 28 | 20.44 | dmgBy[0] 증가 |
| 57 | d_mag | unlock | 2 | 28 | 20.84 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | e_att | unlock | 2 | 28 | 20.84 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | e_chip | unlock | 2 | 28 | 20.84 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | e_storm | unlock | 2 | 28 | 20.84 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | e_val | buy | 2 | 28 | 20.84 | NodeBought |
| 57 | e_vault | unlock | 2 | 28 | 20.84 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | t_line | unlock | 2 | 28 | 20.84 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | w_orb | buy | 2 | 28 | 20.84 | NodeBought |
| 57 | w_orb_p | unlock | 2 | 28 | 20.84 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | w_orb_u | unlock | 2 | 28 | 20.84 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | damage:1 | first_proc | 2 | 29 | 21.31 | dmgBy[1] 증가 |
| 57 | trait:3 | repeat_success | 2 | 29 | 21.36 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 57 | convoy | first_success | 2 | 29 | 21.36 | Broke: 호송 잔해 회수 |
| 57 | c_crit | unlock | 2 | 29 | 21.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | c_double | unlock | 2 | 29 | 21.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | c_first | buy | 2 | 29 | 21.67 | NodeBought |
| 57 | c_spin | unlock | 2 | 29 | 21.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | e_chip | buy | 2 | 29 | 21.67 | NodeBought |
| 57 | e_moonv | unlock | 2 | 29 | 21.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | e_moonv | buy | 2 | 29 | 21.67 | NodeBought |
| 57 | e_talk | unlock | 2 | 29 | 21.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | e_vault | buy | 2 | 29 | 21.67 | NodeBought |
| 57 | k_supply | buy | 2 | 29 | 21.67 | NodeBought |
| 57 | o_wide | buy | 2 | 29 | 21.67 | NodeBought |
| 57 | t_line | buy | 2 | 29 | 21.67 | NodeBought |
| 57 | v_launch | buy | 2 | 29 | 21.67 | NodeBought |
| 57 | ff_a | buy | 2 | 30 | 22.52 | NodeBought |
| 57 | ff_b | unlock | 2 | 30 | 22.52 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | ff_b | buy | 2 | 30 | 22.52 | NodeBought |
| 57 | m2_pow | buy | 2 | 30 | 22.52 | NodeBought |
| 57 | m2_rate | unlock | 2 | 30 | 22.52 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | m2_rate | buy | 2 | 30 | 22.52 | NodeBought |
| 57 | c_big | buy | 2 | 31 | 23.30 | NodeBought |
| 57 | c_crit | buy | 2 | 31 | 23.30 | NodeBought |
| 57 | c_double | buy | 2 | 31 | 23.30 | NodeBought |
| 57 | c_over | unlock | 2 | 31 | 23.30 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | e_storm | buy | 2 | 31 | 23.30 | NodeBought |
| 57 | m2_fuel | unlock | 2 | 31 | 23.30 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | m2_fuel | buy | 2 | 31 | 23.30 | NodeBought |
| 57 | m2_lens | buy | 2 | 31 | 23.30 | NodeBought |
| 57 | m3_gate | buy | 2 | 31 | 23.30 | NodeBought |
| 57 | m3_heat | buy | 2 | 31 | 23.30 | NodeBought |
| 57 | mg_chill | unlock | 2 | 31 | 23.30 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | mg_mark | unlock | 2 | 31 | 23.30 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | t_rover | unlock | 2 | 31 | 23.30 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | t_rover | buy | 2 | 31 | 23.30 | NodeBought |
| 57 | w_orb_p | buy | 2 | 31 | 23.30 | NodeBought |
| 57 | w_orb_u | buy | 2 | 31 | 23.30 | NodeBought |
| 57 | w_whip | buy | 2 | 31 | 23.30 | NodeBought |
| 57 | damage:2 | first_proc | 0 | 32 | 23.68 | dmgBy[2] 증가 |
| 57 | gate:2 | first_success | 2 | 32 | 23.83 | GateDie k=1 |
| 57 | b_ignite | unlock | 3 | 32 | 23.84 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | ff_c | unlock | 3 | 32 | 23.84 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | planet:5 | arrival | 3 | 32 | 23.84 | 실제 궤도 진입 |
| 57 | w_mine | unlock | 3 | 32 | 23.84 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | w_orb_q | unlock | 3 | 32 | 23.84 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | w_slot2 | unlock | 3 | 32 | 23.84 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | w_whip_p | unlock | 3 | 32 | 23.84 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | w_whip_u | unlock | 3 | 32 | 23.84 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | z_belt | unlock | 3 | 32 | 23.84 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | trait:4 | appearance | 3 | 32 | 23.93 | 공개 활성/잔해: 성공 아님 |
| 57 | gate:2 | repeat_success | 2 | 33 | 24.60 | GateDie k=1 |
| 57 | convoy | repeat_success | 3 | 33 | 24.72 | Broke: 호송 잔해 회수 |
| 57 | trait:4 | first_success | 3 | 34 | 25.86 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 57 | trait:4 | repeat_success | 3 | 40 | 31.23 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 57 | b_cap | unlock | 3 | 42 | 33.10 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | b_n | buy | 3 | 42 | 33.10 | NodeBought |
| 57 | b_tank | unlock | 3 | 42 | 33.10 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | c_find | buy | 3 | 42 | 33.10 | NodeBought |
| 57 | c_over | buy | 3 | 42 | 33.10 | NodeBought |
| 57 | d_mag | buy | 3 | 42 | 33.10 | NodeBought |
| 57 | d_n | buy | 3 | 42 | 33.10 | NodeBought |
| 57 | e_save | unlock | 3 | 42 | 33.10 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | h_markhop | unlock | 3 | 42 | 33.10 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | mg_chill | buy | 3 | 42 | 33.10 | NodeBought |
| 57 | mg_gold | unlock | 3 | 42 | 33.10 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | mg_gold | buy | 3 | 42 | 33.10 | NodeBought |
| 57 | mg_mark | buy | 3 | 42 | 33.10 | NodeBought |
| 57 | mg_push | buy | 3 | 42 | 33.10 | NodeBought |
| 57 | damage:9 | first_proc | 0 | 43 | 33.47 | dmgBy[9] 증가 |
| 57 | drone | first_success | 0 | 43 | 33.47 | 드론 회수 수입>0 (처치 귀속은 미측정) |
| 57 | blackhole | first_proc | 3 | 43 | 33.57 | dmgBy[11] 증가: 실제 피해 |
| 57 | damage:11 | first_proc | 3 | 43 | 33.57 | dmgBy[11] 증가 |
| 57 | blackhole | first_success | 3 | 43 | 33.62 | Release: 흡수 잔해 31개 회수 |
| 57 | blackhole | repeat_success | 3 | 43 | 33.71 | Release: 흡수 잔해 38개 회수 |
| 57 | b_br | unlock | 3 | 43 | 34.01 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | b_br | buy | 3 | 43 | 34.01 | NodeBought |
| 57 | b_cap | buy | 3 | 43 | 34.01 | NodeBought |
| 57 | b_chain | unlock | 3 | 43 | 34.01 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | c_spin | buy | 3 | 43 | 34.01 | NodeBought |
| 57 | e_att | buy | 3 | 43 | 34.01 | NodeBought |
| 57 | e_brink | unlock | 3 | 43 | 34.01 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | e_brink | buy | 3 | 43 | 34.01 | NodeBought |
| 57 | e_convoy | unlock | 3 | 43 | 34.01 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | e_convoy | buy | 3 | 43 | 34.01 | NodeBought |
| 57 | e_guard | unlock | 3 | 43 | 34.01 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | e_guard | buy | 3 | 43 | 34.01 | NodeBought |
| 57 | e_save | buy | 3 | 43 | 34.01 | NodeBought |
| 57 | e_talk | buy | 3 | 43 | 34.01 | NodeBought |
| 57 | e_used | unlock | 3 | 43 | 34.01 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | e_used | buy | 3 | 43 | 34.01 | NodeBought |
| 57 | h_salvo | unlock | 3 | 43 | 34.01 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | v_legfuel | buy | 3 | 43 | 34.01 | NodeBought |
| 57 | v_volley | buy | 3 | 43 | 34.01 | NodeBought |
| 57 | b_rock | unlock | 3 | 44 | 34.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | ff_c | buy | 3 | 44 | 34.94 | NodeBought |
| 57 | t_ore | unlock | 3 | 44 | 34.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | v_arrive | unlock | 3 | 44 | 34.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | v_chase | unlock | 3 | 44 | 34.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | y_weapval | unlock | 3 | 44 | 34.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | z_belt | buy | 3 | 44 | 34.94 | NodeBought |
| 57 | b_rock | buy | 3 | 45 | 35.81 | NodeBought |
| 57 | mg_crush | unlock | 3 | 45 | 35.81 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | mg_link | unlock | 3 | 45 | 35.81 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | v_arrive | buy | 3 | 45 | 35.81 | NodeBought |
| 57 | v_chase | buy | 3 | 45 | 35.81 | NodeBought |
| 57 | w_mine | buy | 3 | 45 | 35.81 | NodeBought |
| 57 | w_whip_u | buy | 3 | 45 | 35.81 | NodeBought |
| 57 | damage:4 | first_proc | 2 | 46 | 36.22 | dmgBy[4] 증가 |
| 57 | w_orb_q | buy | 3 | 46 | 36.70 | NodeBought |
| 57 | w_whip_p | buy | 3 | 46 | 36.70 | NodeBought |
| 57 | mg_link | buy | 3 | 47 | 37.70 | NodeBought |
| 57 | t_ore | buy | 3 | 47 | 37.70 | NodeBought |
| 57 | t_vein | unlock | 3 | 47 | 37.70 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | t_vein | buy | 3 | 47 | 37.70 | NodeBought |
| 57 | w_slot2 | buy | 3 | 47 | 37.70 | NodeBought |
| 57 | y_weapval | buy | 3 | 47 | 37.70 | NodeBought |
| 57 | gate:5 | first_success | 3 | 48 | 38.52 | GateDie k=1 |
| 57 | planet:12 | arrival | 4 | 48 | 38.53 | 실제 궤도 진입 |
| 57 | x_route_claw | unlock | 4 | 48 | 38.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | trait:13 | appearance | 4 | 48 | 38.55 | 공개 활성/잔해: 성공 아님 |
| 57 | trait:13 | first_success | 4 | 48 | 38.55 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 57 | trait:13 | repeat_success | 4 | 48 | 38.55 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 57 | gate:5 | repeat_success | 3 | 49 | 39.52 | GateDie k=1 |
| 57 | mg_crush | buy | 4 | 49 | 39.78 | NodeBought |
| 57 | b_chain | buy | 4 | 50 | 40.82 | NodeBought |
| 57 | b_tank | buy | 4 | 50 | 40.82 | NodeBought |
| 57 | damage:10 | first_proc | 2 | 51 | 41.23 | dmgBy[10] 증가 |
| 57 | b_ignite | buy | 4 | 52 | 42.93 | NodeBought |
| 57 | k_eco | unlock | 4 | 52 | 42.93 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | mg_ember | unlock | 4 | 52 | 42.93 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | mg_ember | buy | 4 | 52 | 42.93 | NodeBought |
| 57 | d_escort | unlock | 4 | 53 | 43.99 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | d_escort | buy | 4 | 53 | 43.99 | NodeBought |
| 57 | d_grade | unlock | 4 | 53 | 43.99 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | d_grade | buy | 4 | 53 | 43.99 | NodeBought |
| 57 | d_reach | unlock | 4 | 53 | 43.99 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | d_reach | buy | 4 | 53 | 43.99 | NodeBought |
| 57 | d_sig | unlock | 4 | 53 | 43.99 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | d_sig | buy | 4 | 53 | 43.99 | NodeBought |
| 57 | d_spd | unlock | 4 | 53 | 43.99 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | d_spd | buy | 4 | 53 | 43.99 | NodeBought |
| 57 | s_tanker | unlock | 4 | 53 | 43.99 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | s_tanker | buy | 4 | 53 | 43.99 | NodeBought |
| 57 | x_arm_drone | unlock | 4 | 53 | 43.99 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | gate:12 | first_success | 4 | 54 | 44.90 | GateDie k=1 |
| 57 | ff_x | unlock | 5 | 54 | 44.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | k_claw | unlock | 5 | 54 | 44.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | planet:3 | arrival | 5 | 54 | 44.91 | 실제 궤도 진입 |
| 57 | trait:5 | appearance | 5 | 54 | 44.91 | 공개 활성/잔해: 성공 아님 |
| 57 | w_mine_p | unlock | 5 | 54 | 44.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | w_mine_u | unlock | 5 | 54 | 44.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | w_orb_a | unlock | 5 | 54 | 44.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | w_whip_q | unlock | 5 | 54 | 44.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | x_bh_eco | unlock | 5 | 54 | 44.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | z_jup | unlock | 5 | 54 | 44.91 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | gate:12 | repeat_success | 4 | 55 | 45.86 | GateDie k=1 |
| 57 | b_long | unlock | 5 | 57 | 48.23 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | b_pack | unlock | 5 | 57 | 48.23 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | b_pf | unlock | 5 | 57 | 48.23 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | b_pf | buy | 5 | 57 | 48.23 | NodeBought |
| 57 | b_pr | unlock | 5 | 57 | 48.23 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | b_pr | buy | 5 | 57 | 48.23 | NodeBought |
| 57 | c_magnet | unlock | 5 | 57 | 48.23 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | c_magnet | buy | 5 | 57 | 48.23 | NodeBought |
| 57 | d_fix | unlock | 5 | 57 | 48.23 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | t_spot | unlock | 5 | 57 | 48.23 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | v_sweep | unlock | 5 | 57 | 48.23 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | x_claw_arm | unlock | 5 | 57 | 48.23 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | y_holeval | unlock | 5 | 57 | 48.23 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | z_jup | buy | 5 | 57 | 48.23 | NodeBought |
| 57 | v_sweep | buy | 5 | 58 | 49.34 | NodeBought |
| 57 | w_mine_u | buy | 5 | 58 | 49.34 | NodeBought |
| 57 | awaken | buy | 5 | 59 | 50.48 | AwkOwned |
| 57 | e_shop | unlock | 5 | 59 | 50.48 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | e_shop | buy | 5 | 59 | 50.48 | NodeBought |
| 57 | ff_x | buy | 5 | 59 | 50.48 | NodeBought |
| 57 | w_mine_p | buy | 5 | 59 | 50.48 | NodeBought |
| 57 | w_whip_q | buy | 5 | 59 | 50.48 | NodeBought |
| 57 | awaken | trigger | 5 | 60 | 51.19 | awakenCount 증가: 피해 귀속은 미측정 |
| 57 | gate:3 | first_success | 5 | 61 | 52.36 | GateDie k=1 |
| 57 | d_pair | unlock | 6 | 61 | 52.37 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | planet:13 | arrival | 6 | 61 | 52.37 | 실제 궤도 진입 |
| 57 | trait:14 | appearance | 6 | 61 | 52.39 | 공개 활성/잔해: 성공 아님 |
| 57 | trait:14 | first_success | 6 | 61 | 52.40 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 57 | trait:14 | repeat_success | 6 | 61 | 52.52 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 57 | i_claw | unlock | 6 | 61 | 52.79 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | k_claw | buy | 6 | 61 | 52.79 | NodeBought |
| 57 | t_spot | buy | 6 | 61 | 52.79 | NodeBought |
| 57 | w_orb_a | buy | 6 | 61 | 52.79 | NodeBought |
| 57 | y_holeval | buy | 6 | 61 | 52.79 | NodeBought |
| 57 | gate:3 | repeat_success | 5 | 62 | 53.43 | GateDie k=1 |
| 57 | b_det | unlock | 6 | 62 | 53.86 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | b_det | buy | 6 | 62 | 53.86 | NodeBought |
| 57 | l_luck | unlock | 6 | 62 | 53.86 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | s_recycle | unlock | 6 | 62 | 53.86 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | s_speed | unlock | 6 | 62 | 53.86 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | s_speed | buy | 6 | 62 | 53.86 | NodeBought |
| 57 | s_recycle | buy | 6 | 64 | 56.03 | NodeBought |
| 57 | b_long | buy | 6 | 65 | 57.13 | NodeBought |
| 57 | b_pack | buy | 6 | 65 | 57.13 | NodeBought |
| 57 | convoy2 | buy | 6 | 65 | 57.13 | e_convoy>=3 |
| 57 | d_fix | buy | 6 | 65 | 57.13 | NodeBought |
| 57 | i_eco | unlock | 6 | 65 | 57.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | k_eco | buy | 6 | 65 | 57.13 | NodeBought |
| 57 | l_again | unlock | 6 | 65 | 57.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | l_luck | buy | 6 | 65 | 57.13 | NodeBought |
| 57 | q_gold | unlock | 6 | 65 | 57.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | q_gold | buy | 6 | 65 | 57.13 | NodeBought |
| 57 | x_arm_drone | buy | 6 | 65 | 57.13 | NodeBought |
| 57 | x_claw_arm | buy | 6 | 65 | 57.13 | NodeBought |
| 57 | x_drone_bh | unlock | 6 | 65 | 57.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | x_route_claw | buy | 6 | 65 | 57.13 | NodeBought |
| 57 | d_pair | buy | 6 | 66 | 58.26 | NodeBought |
| 57 | i_drone | unlock | 6 | 66 | 58.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | l_again | buy | 6 | 66 | 58.26 | NodeBought |
| 57 | l_free | unlock | 6 | 66 | 58.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | l_free | buy | 6 | 66 | 58.26 | NodeBought |
| 57 | l_jack | unlock | 6 | 66 | 58.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | l_jack | buy | 6 | 66 | 58.26 | NodeBought |
| 57 | l_wild | unlock | 6 | 66 | 58.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | q_debt | unlock | 6 | 66 | 58.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | q_debt | buy | 6 | 66 | 58.26 | NodeBought |
| 57 | x_bh_eco | buy | 6 | 66 | 58.26 | NodeBought |
| 57 | x_drone_bh | buy | 6 | 66 | 58.26 | NodeBought |
| 57 | i_claw | buy | 6 | 67 | 59.40 | NodeBought |
| 57 | i_drone | buy | 6 | 67 | 59.40 | NodeBought |
| 57 | i_eco | buy | 6 | 67 | 59.40 | NodeBought |
| 57 | l_wild | buy | 6 | 67 | 59.40 | NodeBought |
| 57 | gate:13 | first_success | 6 | 69 | 61.10 | GateDie k=1 |
| 57 | k_after | unlock | 7 | 69 | 61.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | k_bh | unlock | 7 | 69 | 61.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | k_drone | unlock | 7 | 69 | 61.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | m3_awk | unlock | 7 | 69 | 61.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | m3_twin | unlock | 7 | 69 | 61.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | mg_arc | unlock | 7 | 69 | 61.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | mg_collapse | unlock | 7 | 69 | 61.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | mg_shard | unlock | 7 | 69 | 61.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | planet:4 | arrival | 7 | 69 | 61.11 | 실제 궤도 진입 |
| 57 | w_mine_q | unlock | 7 | 69 | 61.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | w_orb_e | unlock | 7 | 69 | 61.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | w_whip_a | unlock | 7 | 69 | 61.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | z_sat | unlock | 7 | 69 | 61.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | trait:6 | appearance | 7 | 69 | 61.19 | 공개 활성/잔해: 성공 아님 |
| 57 | trait:6 | first_success | 7 | 69 | 61.19 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 57 | trait:6 | repeat_success | 7 | 69 | 61.20 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 57 | c_frzx | unlock | 7 | 69 | 61.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | c_frzx | buy | 7 | 69 | 61.67 | NodeBought |
| 57 | m3_awk | buy | 7 | 69 | 61.67 | NodeBought |
| 57 | m3_twin | buy | 7 | 69 | 61.67 | NodeBought |
| 57 | s_cell | unlock | 7 | 69 | 61.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | t_ice | unlock | 7 | 69 | 61.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | v_front | unlock | 7 | 69 | 61.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | w_mine_q | buy | 7 | 69 | 61.67 | NodeBought |
| 57 | w_orb_e | buy | 7 | 69 | 61.67 | NodeBought |
| 57 | y_dronecrit | unlock | 7 | 69 | 61.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | y_dronecrit | buy | 7 | 69 | 61.67 | NodeBought |
| 57 | z_sat | buy | 7 | 69 | 61.67 | NodeBought |
| 57 | gate:13 | repeat_success | 6 | 70 | 62.24 | GateDie k=1 |
| 57 | t_ice | buy | 7 | 70 | 62.87 | NodeBought |
| 57 | v_front | buy | 7 | 70 | 62.87 | NodeBought |
| 57 | w_whip_a | buy | 7 | 70 | 62.87 | NodeBought |
| 57 | mg_arc | buy | 7 | 71 | 64.06 | NodeBought |
| 57 | mg_collapse | buy | 7 | 71 | 64.06 | NodeBought |
| 57 | mg_shard | buy | 7 | 71 | 64.06 | NodeBought |
| 57 | s_cell | buy | 7 | 71 | 64.06 | NodeBought |
| 57 | i_bh | unlock | 7 | 72 | 65.33 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | i_bh | buy | 7 | 72 | 65.33 | NodeBought |
| 57 | k_after | buy | 7 | 72 | 65.33 | NodeBought |
| 57 | k_bh | buy | 7 | 72 | 65.33 | NodeBought |
| 57 | k_drone | buy | 7 | 72 | 65.33 | NodeBought |
| 57 | gate:4 | first_success | 7 | 75 | 68.50 | GateDie k=1 |
| 57 | d_fact | unlock | 8 | 75 | 68.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | k_route | unlock | 8 | 75 | 68.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | mg_drone | unlock | 8 | 75 | 68.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | mg_omen | unlock | 8 | 75 | 68.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | planet:14 | arrival | 8 | 75 | 68.51 | 실제 궤도 진입 |
| 57 | q_meteor | unlock | 8 | 75 | 68.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | trait:15 | appearance | 8 | 75 | 68.52 | 공개 활성/잔해: 성공 아님 |
| 57 | trait:15 | first_success | 8 | 75 | 68.53 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 57 | trait:15 | repeat_success | 8 | 75 | 68.53 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 57 | d_fact | buy | 8 | 75 | 69.15 | NodeBought |
| 57 | mg_drone | buy | 8 | 75 | 69.15 | NodeBought |
| 57 | mg_omen | buy | 8 | 75 | 69.15 | NodeBought |
| 57 | q_meteor | buy | 8 | 75 | 69.15 | NodeBought |
| 57 | gate:4 | repeat_success | 7 | 76 | 69.76 | GateDie k=1 |
| 57 | i_route | unlock | 8 | 76 | 70.45 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | i_route | buy | 8 | 76 | 70.45 | NodeBought |
| 57 | k_route | buy | 8 | 76 | 70.45 | NodeBought |
| 57 | gate:14 | first_success | 8 | 80 | 75.21 | GateDie k=1 |
| 57 | planet:6 | arrival | 9 | 80 | 75.22 | 실제 궤도 진입 |
| 57 | w_mine_a | unlock | 9 | 80 | 75.22 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | w_whip_e | unlock | 9 | 80 | 75.22 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | z_ura | unlock | 9 | 80 | 75.22 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | gate:14 | repeat_success | 8 | 81 | 76.41 | GateDie k=1 |
| 57 | gate:6 | first_success | 9 | 81 | 76.62 | GateDie k=1 |
| 57 | k_vault | unlock | 10 | 81 | 76.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | planet:7 | arrival | 10 | 81 | 76.63 | 실제 궤도 진입 |
| 57 | q_sling | unlock | 10 | 81 | 76.63 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | gate:6 | repeat_success | 9 | 82 | 77.77 | GateDie k=1 |
| 57 | trait:8 | appearance | 10 | 82 | 77.92 | 공개 활성/잔해: 성공 아님 |
| 57 | b_echo | unlock | 10 | 85 | 81.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | c_shard | unlock | 10 | 85 | 81.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | t_cryst | unlock | 10 | 85 | 81.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | v_reclaim | unlock | 10 | 85 | 81.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | y_chainval | unlock | 10 | 85 | 81.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | z_nep | unlock | 10 | 85 | 81.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | z_ura | buy | 10 | 85 | 81.53 | NodeBought |
| 57 | d_gate | unlock | 10 | 86 | 82.82 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | g_tri | unlock | 10 | 86 | 82.82 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | t_gust | unlock | 10 | 86 | 82.82 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | y_blastgate | unlock | 10 | 86 | 82.82 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | z_nep | buy | 10 | 86 | 82.82 | NodeBought |
| 57 | trait:7 | appearance | 9 | 87 | 83.62 | 공개 활성/잔해: 성공 아님 |
| 57 | trait:7 | first_success | 9 | 87 | 83.62 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 57 | trait:7 | repeat_success | 9 | 87 | 83.62 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 57 | t_cryst | buy | 10 | 87 | 84.05 | NodeBought |
| 57 | t_gust | buy | 10 | 87 | 84.05 | NodeBought |
| 57 | v_reclaim | buy | 10 | 87 | 84.05 | NodeBought |
| 57 | w_mine_a | buy | 10 | 87 | 84.05 | NodeBought |
| 57 | w_mine_e | unlock | 10 | 87 | 84.05 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | w_mine_e | buy | 10 | 87 | 84.05 | NodeBought |
| 57 | w_whip_e | buy | 10 | 87 | 84.05 | NodeBought |
| 57 | y_chainval | buy | 10 | 87 | 84.05 | NodeBought |
| 57 | d_gate | buy | 10 | 88 | 85.39 | NodeBought |
| 57 | g_tri | buy | 10 | 88 | 85.39 | NodeBought |
| 57 | y_blastgate | buy | 10 | 88 | 85.39 | NodeBought |
| 57 | gate:7 | first_success | 10 | 89 | 86.50 | GateDie k=1 |
| 57 | mg_echo | unlock | 11 | 89 | 86.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | planet:8 | arrival | 11 | 89 | 86.51 | 실제 궤도 진입 |
| 57 | q_rock | unlock | 11 | 89 | 86.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | w_orb_x | unlock | 11 | 89 | 86.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | z_kui | unlock | 11 | 89 | 86.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | trait:9 | appearance | 11 | 89 | 86.59 | 공개 활성/잔해: 성공 아님 |
| 57 | trait:9 | first_success | 11 | 89 | 86.61 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 57 | gate:7 | repeat_success | 10 | 90 | 87.81 | GateDie k=1 |
| 57 | trait:9 | repeat_success | 11 | 90 | 87.91 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 57 | b_echo | buy | 11 | 90 | 88.56 | NodeBought |
| 57 | c_shard | buy | 11 | 90 | 88.56 | NodeBought |
| 57 | c_pierce | unlock | 11 | 92 | 92.31 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | c_pierce | buy | 11 | 92 | 92.31 | NodeBought |
| 57 | e_relic | unlock | 11 | 92 | 92.31 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | t_comet | unlock | 11 | 92 | 92.31 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | z_kui | buy | 11 | 92 | 92.31 | NodeBought |
| 57 | gate:8 | first_success | 11 | 93 | 93.97 | GateDie k=1 |
| 57 | m3_core | unlock | 12 | 93 | 93.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | mg_core | unlock | 12 | 93 | 93.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | o_mega | unlock | 12 | 93 | 93.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | planet:9 | arrival | 12 | 93 | 93.98 | 실제 궤도 진입 |
| 57 | z_oort | unlock | 12 | 93 | 93.98 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | trait:10 | appearance | 12 | 93 | 94.05 | 공개 활성/잔해: 성공 아님 |
| 57 | gate:8 | repeat_success | 11 | 94 | 95.91 | GateDie k=1 |
| 57 | trait:10 | first_success | 12 | 94 | 96.34 | DbgKnot 증가 |
| 57 | q_sling | buy | 12 | 94 | 96.42 | NodeBought |
| 57 | b_knot | unlock | 12 | 95 | 98.41 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | t_knot | unlock | 12 | 95 | 98.41 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | y_holegate | unlock | 12 | 95 | 98.41 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | z_oort | buy | 12 | 95 | 98.41 | NodeBought |
| 57 | trait:10 | repeat_success | 12 | 96 | 99.53 | DbgKnot 증가 |
| 57 | e_relic | buy | 12 | 97 | 102.57 | NodeBought |
| 57 | k_vault | buy | 12 | 97 | 102.57 | NodeBought |
| 57 | m3_core | buy | 12 | 97 | 102.57 | NodeBought |
| 57 | t_comet | buy | 12 | 97 | 102.57 | NodeBought |
| 57 | t_knot | buy | 12 | 97 | 102.57 | NodeBought |
| 57 | w_mine_x | unlock | 12 | 97 | 102.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | w_mine_x | buy | 12 | 97 | 102.57 | NodeBought |
| 57 | w_orb_x | buy | 12 | 97 | 102.57 | NodeBought |
| 57 | w_whip_x | unlock | 12 | 97 | 102.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | w_whip_x | buy | 12 | 97 | 102.57 | NodeBought |
| 57 | y_holegate | buy | 12 | 97 | 102.57 | NodeBought |
| 57 | b_knot | buy | 12 | 98 | 104.88 | NodeBought |
| 57 | mg_core | buy | 12 | 98 | 104.88 | NodeBought |
| 57 | mg_echo | buy | 12 | 98 | 104.88 | NodeBought |
| 57 | o_mega | buy | 12 | 98 | 104.88 | NodeBought |
| 57 | q_rock | buy | 12 | 98 | 104.88 | NodeBought |
| 57 | gate:9 | first_success | 12 | 99 | 106.03 | GateDie k=1 |
| 57 | planet:10 | arrival | 13 | 99 | 106.04 | 실제 궤도 진입 |
| 57 | z_helio | unlock | 13 | 99 | 106.04 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | trait:11 | appearance | 13 | 99 | 106.16 | 공개 활성/잔해: 성공 아님 |
| 57 | gate:9 | repeat_success | 12 | 100 | 108.45 | GateDie k=1 |
| 57 | b_nova | unlock | 13 | 103 | 116.06 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | b_nova | buy | 13 | 103 | 116.06 | NodeBought |
| 57 | e_wave | unlock | 13 | 103 | 116.06 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | e_wave | buy | 13 | 103 | 116.06 | NodeBought |
| 57 | t_rev | unlock | 13 | 103 | 116.06 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | t_rev | buy | 13 | 103 | 116.06 | NodeBought |
| 57 | z_helio | buy | 13 | 103 | 116.06 | NodeBought |
| 57 | gate:10 | first_success | 13 | 105 | 119.78 | GateDie k=1 |
| 57 | planet:11 | arrival | 14 | 105 | 119.79 | 실제 궤도 진입 |
| 57 | z_inter | unlock | 14 | 105 | 119.79 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | trait:12 | appearance | 14 | 105 | 119.86 | 공개 활성/잔해: 성공 아님 |
| 57 | trait:12 | first_success | 14 | 105 | 119.89 | DbgCal 증가 |
| 57 | trait:12 | repeat_success | 14 | 105 | 120.08 | DbgCal 증가 |
| 57 | gate:10 | repeat_success | 13 | 106 | 122.12 | GateDie k=1 |
| 57 | c_final | unlock | 14 | 107 | 125.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | e_final | unlock | 14 | 107 | 125.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | t_cal | unlock | 14 | 107 | 125.53 | State=Can/Poor (재화·열쇠 부족 허용) |
| 57 | z_inter | buy | 14 | 107 | 125.53 | NodeBought |
| 57 | c_final | buy | 14 | 108 | 127.99 | NodeBought |
| 57 | e_final | buy | 14 | 108 | 127.99 | NodeBought |
| 57 | t_cal | buy | 14 | 108 | 127.99 | NodeBought |
| 64 | c_fuel | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | c_pow | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | e_val | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | planet:0 | arrival | 0 | 1 | 0.37 | 실제 궤도 진입 |
| 64 | form:0 | first_proc | 0 | 1 | 0.37 | dmgBy[0] 증가 |
| 64 | trait:1 | appearance | 0 | 1 | 0.45 | 공개 활성/잔해: 성공 아님 |
| 64 | trait:1 | first_success | 0 | 1 | 0.56 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 64 | damage:12 | first_proc | 0 | 1 | 0.56 | dmgBy[12] 증가 |
| 64 | c_pow | buy | 0 | 1 | 0.72 | NodeBought |
| 64 | c_rad | unlock | 0 | 1 | 0.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | trait:1 | repeat_success | 0 | 2 | 1.25 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 64 | c_rad | buy | 0 | 2 | 1.52 | NodeBought |
| 64 | c_fuel | buy | 0 | 7 | 5.55 | NodeBought |
| 64 | o_wide | unlock | 0 | 7 | 5.55 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | gate | first_success | 0 | 10 | 7.85 | GateDie k=1 |
| 64 | gate:0 | first_success | 0 | 10 | 7.85 | GateDie k=1 |
| 64 | c_first | unlock | 1 | 10 | 7.86 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | c_spd | unlock | 1 | 10 | 7.86 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | k_supply | unlock | 1 | 10 | 7.86 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | planet:1 | arrival | 1 | 10 | 7.86 | 실제 궤도 진입 |
| 64 | w_orb | unlock | 1 | 10 | 7.86 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | trait:2 | appearance | 1 | 10 | 7.94 | 공개 활성/잔해: 성공 아님 |
| 64 | gate:0 | repeat_success | 0 | 11 | 8.65 | GateDie k=1 |
| 64 | convoy | first_success | 0 | 13 | 10.21 | Broke: 호송 잔해 회수 |
| 64 | gate:1 | first_success | 1 | 18 | 14.55 | GateDie k=1 |
| 64 | b_n | unlock | 2 | 18 | 14.56 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | c_big | unlock | 2 | 18 | 14.56 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | c_find | unlock | 2 | 18 | 14.56 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | d_n | unlock | 2 | 18 | 14.56 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | m2_lens | unlock | 2 | 18 | 14.56 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | m2_pow | unlock | 2 | 18 | 14.56 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | mg_push | unlock | 2 | 18 | 14.56 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | planet:2 | arrival | 2 | 18 | 14.56 | 실제 궤도 진입 |
| 64 | v_legfuel | unlock | 2 | 18 | 14.56 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | v_volley | unlock | 2 | 18 | 14.56 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | w_whip | unlock | 2 | 18 | 14.56 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | trait:3 | appearance | 2 | 18 | 14.56 | 공개 활성/잔해: 성공 아님 |
| 64 | gate:1 | repeat_success | 1 | 19 | 15.31 | GateDie k=1 |
| 64 | c_spd | buy | 2 | 23 | 18.93 | NodeBought |
| 64 | v_launch | unlock | 2 | 23 | 18.93 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | c_first | buy | 2 | 25 | 20.65 | NodeBought |
| 64 | v_launch | buy | 2 | 25 | 20.65 | NodeBought |
| 64 | w_orb | buy | 2 | 25 | 20.65 | NodeBought |
| 64 | w_orb_p | unlock | 2 | 25 | 20.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | w_orb_u | unlock | 2 | 25 | 20.65 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | damage:1 | first_proc | 0 | 26 | 21.07 | dmgBy[1] 증가 |
| 64 | d_mag | unlock | 2 | 26 | 21.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | e_att | unlock | 2 | 26 | 21.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | e_chip | unlock | 2 | 26 | 21.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | e_chip | buy | 2 | 26 | 21.51 | NodeBought |
| 64 | e_moonv | unlock | 2 | 26 | 21.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | e_moonv | buy | 2 | 26 | 21.51 | NodeBought |
| 64 | e_storm | unlock | 2 | 26 | 21.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | e_talk | unlock | 2 | 26 | 21.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | e_val | buy | 2 | 26 | 21.51 | NodeBought |
| 64 | e_vault | unlock | 2 | 26 | 21.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | e_vault | buy | 2 | 26 | 21.51 | NodeBought |
| 64 | f_frost | buy | 2 | 26 | 21.51 | NodeBought |
| 64 | f_frost | unlock | 2 | 26 | 21.51 | 구매 성공으로 접근 가능 확인 (이전 관측 없을 때 상한 시각) |
| 64 | ff_a | unlock | 2 | 26 | 21.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | form | buy | 2 | 26 | 21.51 | NodeBought:f_frost |
| 64 | m3_gate | unlock | 2 | 26 | 21.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | m3_heat | unlock | 2 | 26 | 21.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | o_wide | buy | 2 | 26 | 21.51 | NodeBought |
| 64 | t_line | unlock | 2 | 26 | 21.51 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | form | first_proc | 0 | 27 | 21.88 | 주포 피해 증가 (각성·연계 포함) |
| 64 | form:5 | first_proc | 0 | 27 | 21.88 | dmgBy[0] 증가 |
| 64 | k_supply | buy | 2 | 27 | 22.38 | NodeBought |
| 64 | convoy | repeat_success | 2 | 28 | 22.98 | Broke: 호송 잔해 회수 |
| 64 | trait:3 | first_success | 2 | 28 | 23.12 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 64 | c_big | buy | 2 | 28 | 23.35 | NodeBought |
| 64 | c_crit | unlock | 2 | 28 | 23.35 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | c_crit | buy | 2 | 28 | 23.35 | NodeBought |
| 64 | c_double | unlock | 2 | 28 | 23.35 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | c_double | buy | 2 | 28 | 23.35 | NodeBought |
| 64 | c_over | unlock | 2 | 28 | 23.35 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | c_spin | unlock | 2 | 28 | 23.35 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | ff_a | buy | 2 | 28 | 23.35 | NodeBought |
| 64 | ff_b | unlock | 2 | 28 | 23.35 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | ff_b | buy | 2 | 28 | 23.35 | NodeBought |
| 64 | m2_fuel | unlock | 2 | 28 | 23.35 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | m2_fuel | buy | 2 | 28 | 23.35 | NodeBought |
| 64 | m2_lens | buy | 2 | 28 | 23.35 | NodeBought |
| 64 | m2_pow | buy | 2 | 28 | 23.35 | NodeBought |
| 64 | m2_rate | unlock | 2 | 28 | 23.35 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | m2_rate | buy | 2 | 28 | 23.35 | NodeBought |
| 64 | m3_gate | buy | 2 | 28 | 23.35 | NodeBought |
| 64 | m3_heat | buy | 2 | 28 | 23.35 | NodeBought |
| 64 | mg_chill | unlock | 2 | 28 | 23.35 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | mg_mark | unlock | 2 | 28 | 23.35 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | w_orb_p | buy | 2 | 28 | 23.35 | NodeBought |
| 64 | w_orb_u | buy | 2 | 28 | 23.35 | NodeBought |
| 64 | w_whip | buy | 2 | 28 | 23.35 | NodeBought |
| 64 | damage:2 | first_proc | 1 | 29 | 23.75 | dmgBy[2] 증가 |
| 64 | gate:2 | first_success | 2 | 29 | 23.87 | GateDie k=1 |
| 64 | b_ignite | unlock | 3 | 29 | 23.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | ff_c | unlock | 3 | 29 | 23.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | planet:5 | arrival | 3 | 29 | 23.88 | 실제 궤도 진입 |
| 64 | w_mine | unlock | 3 | 29 | 23.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | w_orb_q | unlock | 3 | 29 | 23.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | w_slot2 | unlock | 3 | 29 | 23.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | w_whip_p | unlock | 3 | 29 | 23.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | w_whip_u | unlock | 3 | 29 | 23.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | z_belt | unlock | 3 | 29 | 23.88 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | trait:4 | appearance | 3 | 29 | 23.96 | 공개 활성/잔해: 성공 아님 |
| 64 | gate:2 | repeat_success | 2 | 30 | 24.88 | GateDie k=1 |
| 64 | trait:4 | first_success | 3 | 30 | 25.42 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 64 | trait:4 | repeat_success | 3 | 31 | 26.50 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 64 | trait:3 | repeat_success | 2 | 34 | 29.18 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 64 | b_br | unlock | 3 | 39 | 34.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | b_br | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | b_cap | unlock | 3 | 39 | 34.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | b_cap | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | b_chain | unlock | 3 | 39 | 34.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | b_n | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | b_tank | unlock | 3 | 39 | 34.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | c_find | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | c_over | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | c_spin | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | d_mag | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | d_n | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | e_att | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | e_brink | unlock | 3 | 39 | 34.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | e_brink | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | e_convoy | unlock | 3 | 39 | 34.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | e_convoy | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | e_guard | unlock | 3 | 39 | 34.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | e_guard | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | e_save | unlock | 3 | 39 | 34.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | e_save | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | e_storm | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | e_talk | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | e_used | unlock | 3 | 39 | 34.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | e_used | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | h_markhop | unlock | 3 | 39 | 34.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | h_salvo | unlock | 3 | 39 | 34.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | mg_chill | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | mg_gold | unlock | 3 | 39 | 34.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | mg_gold | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | mg_mark | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | mg_push | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | t_line | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | t_rover | unlock | 3 | 39 | 34.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | t_rover | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | v_legfuel | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | v_volley | buy | 3 | 39 | 34.78 | NodeBought |
| 64 | damage:9 | first_proc | 0 | 40 | 35.15 | dmgBy[9] 증가 |
| 64 | drone | first_success | 0 | 40 | 35.15 | 드론 회수 수입>0 (처치 귀속은 미측정) |
| 64 | blackhole | first_proc | 3 | 40 | 35.35 | dmgBy[11] 증가: 실제 피해 |
| 64 | damage:11 | first_proc | 3 | 40 | 35.35 | dmgBy[11] 증가 |
| 64 | blackhole | first_success | 3 | 40 | 35.40 | Release: 흡수 잔해 51개 회수 |
| 64 | blackhole | repeat_success | 3 | 40 | 35.50 | Release: 흡수 잔해 21개 회수 |
| 64 | b_rock | unlock | 3 | 40 | 35.93 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | ff_c | buy | 3 | 40 | 35.93 | NodeBought |
| 64 | t_ore | unlock | 3 | 40 | 35.93 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | v_arrive | unlock | 3 | 40 | 35.93 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | v_chase | unlock | 3 | 40 | 35.93 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | w_mine | buy | 3 | 40 | 35.93 | NodeBought |
| 64 | y_weapval | unlock | 3 | 40 | 35.93 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | z_belt | buy | 3 | 40 | 35.93 | NodeBought |
| 64 | damage:4 | first_proc | 2 | 41 | 36.35 | dmgBy[4] 증가 |
| 64 | b_rock | buy | 3 | 41 | 37.07 | NodeBought |
| 64 | mg_crush | unlock | 3 | 41 | 37.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | mg_link | unlock | 3 | 41 | 37.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | v_arrive | buy | 3 | 41 | 37.07 | NodeBought |
| 64 | v_chase | buy | 3 | 41 | 37.07 | NodeBought |
| 64 | w_orb_q | buy | 3 | 41 | 37.07 | NodeBought |
| 64 | w_whip_p | buy | 3 | 41 | 37.07 | NodeBought |
| 64 | w_whip_u | buy | 3 | 41 | 37.07 | NodeBought |
| 64 | b_chain | buy | 3 | 42 | 38.24 | NodeBought |
| 64 | b_ignite | buy | 3 | 42 | 38.24 | NodeBought |
| 64 | b_tank | buy | 3 | 42 | 38.24 | NodeBought |
| 64 | mg_crush | buy | 3 | 42 | 38.24 | NodeBought |
| 64 | mg_ember | unlock | 3 | 42 | 38.24 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | mg_link | buy | 3 | 42 | 38.24 | NodeBought |
| 64 | t_ore | buy | 3 | 42 | 38.24 | NodeBought |
| 64 | t_vein | unlock | 3 | 42 | 38.24 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | t_vein | buy | 3 | 42 | 38.24 | NodeBought |
| 64 | w_slot2 | buy | 3 | 42 | 38.24 | NodeBought |
| 64 | y_weapval | buy | 3 | 42 | 38.24 | NodeBought |
| 64 | damage:10 | first_proc | 0 | 43 | 38.61 | dmgBy[10] 증가 |
| 64 | gate:5 | first_success | 3 | 43 | 39.24 | GateDie k=1 |
| 64 | k_eco | unlock | 4 | 43 | 39.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | planet:12 | arrival | 4 | 43 | 39.25 | 실제 궤도 진입 |
| 64 | x_route_claw | unlock | 4 | 43 | 39.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | trait:13 | appearance | 4 | 43 | 39.26 | 공개 활성/잔해: 성공 아님 |
| 64 | trait:13 | first_success | 4 | 43 | 39.27 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 64 | trait:13 | repeat_success | 4 | 43 | 39.27 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 64 | mg_ember | buy | 4 | 43 | 39.47 | NodeBought |
| 64 | gate:5 | repeat_success | 3 | 44 | 40.21 | GateDie k=1 |
| 64 | b_pf | unlock | 4 | 45 | 42.02 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | b_pf | buy | 4 | 45 | 42.02 | NodeBought |
| 64 | b_pr | unlock | 4 | 45 | 42.02 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | b_pr | buy | 4 | 45 | 42.02 | NodeBought |
| 64 | c_magnet | unlock | 4 | 45 | 42.02 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | d_escort | unlock | 4 | 45 | 42.02 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | d_escort | buy | 4 | 45 | 42.02 | NodeBought |
| 64 | d_grade | unlock | 4 | 45 | 42.02 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | d_grade | buy | 4 | 45 | 42.02 | NodeBought |
| 64 | d_reach | unlock | 4 | 45 | 42.02 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | d_reach | buy | 4 | 45 | 42.02 | NodeBought |
| 64 | d_sig | unlock | 4 | 45 | 42.02 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | d_sig | buy | 4 | 45 | 42.02 | NodeBought |
| 64 | d_spd | unlock | 4 | 45 | 42.02 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | d_spd | buy | 4 | 45 | 42.02 | NodeBought |
| 64 | s_tanker | unlock | 4 | 45 | 42.02 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | s_tanker | buy | 4 | 45 | 42.02 | NodeBought |
| 64 | x_arm_drone | unlock | 4 | 45 | 42.02 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | c_magnet | buy | 4 | 46 | 43.29 | NodeBought |
| 64 | e_shop | unlock | 4 | 46 | 43.29 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | e_shop | buy | 4 | 46 | 43.29 | NodeBought |
| 64 | x_claw_arm | unlock | 4 | 46 | 43.29 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | gate:12 | first_success | 4 | 48 | 45.45 | GateDie k=1 |
| 64 | b_pack | unlock | 5 | 48 | 45.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | d_fix | unlock | 5 | 48 | 45.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | ff_x | unlock | 5 | 48 | 45.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | k_claw | unlock | 5 | 48 | 45.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | planet:3 | arrival | 5 | 48 | 45.46 | 실제 궤도 진입 |
| 64 | trait:5 | appearance | 5 | 48 | 45.46 | 공개 활성/잔해: 성공 아님 |
| 64 | w_mine_p | unlock | 5 | 48 | 45.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | w_mine_u | unlock | 5 | 48 | 45.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | w_orb_a | unlock | 5 | 48 | 45.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | w_whip_q | unlock | 5 | 48 | 45.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | x_bh_eco | unlock | 5 | 48 | 45.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | z_jup | unlock | 5 | 48 | 45.46 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | awaken | buy | 5 | 48 | 45.96 | AwkOwned |
| 64 | b_long | unlock | 5 | 48 | 45.96 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | ff_x | buy | 5 | 48 | 45.96 | NodeBought |
| 64 | t_spot | unlock | 5 | 48 | 45.96 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | v_sweep | unlock | 5 | 48 | 45.96 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | y_holeval | unlock | 5 | 48 | 45.96 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | z_jup | buy | 5 | 48 | 45.96 | NodeBought |
| 64 | awaken | trigger | 4 | 49 | 46.65 | awakenCount 증가: 피해 귀속은 미측정 |
| 64 | gate:12 | repeat_success | 4 | 49 | 46.68 | GateDie k=1 |
| 64 | t_spot | buy | 5 | 49 | 47.33 | NodeBought |
| 64 | v_sweep | buy | 5 | 49 | 47.33 | NodeBought |
| 64 | w_mine_p | buy | 5 | 49 | 47.33 | NodeBought |
| 64 | w_mine_u | buy | 5 | 49 | 47.33 | NodeBought |
| 64 | w_whip_q | buy | 5 | 49 | 47.33 | NodeBought |
| 64 | k_claw | buy | 5 | 50 | 48.70 | NodeBought |
| 64 | w_orb_a | buy | 5 | 50 | 48.70 | NodeBought |
| 64 | y_holeval | buy | 5 | 50 | 48.70 | NodeBought |
| 64 | b_det | unlock | 5 | 51 | 49.89 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | b_det | buy | 5 | 51 | 49.89 | NodeBought |
| 64 | convoy2 | buy | 5 | 51 | 49.89 | e_convoy>=3 |
| 64 | l_luck | unlock | 5 | 51 | 49.89 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | s_recycle | unlock | 5 | 51 | 49.89 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | s_recycle | buy | 5 | 51 | 49.89 | NodeBought |
| 64 | s_speed | unlock | 5 | 51 | 49.89 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | s_speed | buy | 5 | 51 | 49.89 | NodeBought |
| 64 | b_long | buy | 5 | 52 | 51.20 | NodeBought |
| 64 | b_pack | buy | 5 | 52 | 51.20 | NodeBought |
| 64 | d_fix | buy | 5 | 52 | 51.20 | NodeBought |
| 64 | k_eco | buy | 5 | 52 | 51.20 | NodeBought |
| 64 | l_again | unlock | 5 | 52 | 51.20 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | q_gold | unlock | 5 | 52 | 51.20 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | q_gold | buy | 5 | 52 | 51.20 | NodeBought |
| 64 | x_arm_drone | buy | 5 | 52 | 51.20 | NodeBought |
| 64 | x_claw_arm | buy | 5 | 52 | 51.20 | NodeBought |
| 64 | x_drone_bh | unlock | 5 | 52 | 51.20 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | x_route_claw | buy | 5 | 52 | 51.20 | NodeBought |
| 64 | l_free | unlock | 5 | 53 | 52.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | l_jack | unlock | 5 | 53 | 52.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | l_luck | buy | 5 | 53 | 52.57 | NodeBought |
| 64 | x_drone_bh | buy | 5 | 53 | 52.57 | NodeBought |
| 64 | l_again | buy | 5 | 54 | 53.92 | NodeBought |
| 64 | l_free | buy | 5 | 54 | 53.92 | NodeBought |
| 64 | l_jack | buy | 5 | 54 | 53.92 | NodeBought |
| 64 | l_wild | unlock | 5 | 54 | 53.92 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | l_wild | buy | 5 | 54 | 53.92 | NodeBought |
| 64 | q_debt | unlock | 5 | 54 | 53.92 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | q_debt | buy | 5 | 54 | 53.92 | NodeBought |
| 64 | x_bh_eco | buy | 5 | 54 | 53.92 | NodeBought |
| 64 | gate:3 | first_success | 5 | 56 | 55.88 | GateDie k=1 |
| 64 | d_pair | unlock | 6 | 56 | 55.89 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | i_claw | unlock | 6 | 56 | 55.89 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | i_eco | unlock | 6 | 56 | 55.89 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | planet:13 | arrival | 6 | 56 | 55.89 | 실제 궤도 진입 |
| 64 | trait:14 | appearance | 6 | 56 | 56.01 | 공개 활성/잔해: 성공 아님 |
| 64 | trait:14 | first_success | 6 | 56 | 56.02 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 64 | trait:14 | repeat_success | 6 | 56 | 56.15 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 64 | gate:3 | repeat_success | 5 | 57 | 57.21 | GateDie k=1 |
| 64 | gate:13 | first_success | 6 | 57 | 57.27 | GateDie k=1 |
| 64 | k_after | unlock | 7 | 57 | 57.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | k_bh | unlock | 7 | 57 | 57.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | k_drone | unlock | 7 | 57 | 57.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | m3_awk | unlock | 7 | 57 | 57.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | m3_twin | unlock | 7 | 57 | 57.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | mg_arc | unlock | 7 | 57 | 57.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | mg_collapse | unlock | 7 | 57 | 57.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | mg_shard | unlock | 7 | 57 | 57.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | planet:4 | arrival | 7 | 57 | 57.28 | 실제 궤도 진입 |
| 64 | w_mine_q | unlock | 7 | 57 | 57.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | w_orb_e | unlock | 7 | 57 | 57.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | w_whip_a | unlock | 7 | 57 | 57.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | z_sat | unlock | 7 | 57 | 57.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | trait:6 | appearance | 7 | 57 | 57.37 | 공개 활성/잔해: 성공 아님 |
| 64 | trait:6 | first_success | 7 | 57 | 57.37 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 64 | trait:6 | repeat_success | 7 | 57 | 57.54 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 64 | c_frzx | unlock | 7 | 57 | 58.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | c_frzx | buy | 7 | 57 | 58.07 | NodeBought |
| 64 | m3_awk | buy | 7 | 57 | 58.07 | NodeBought |
| 64 | m3_twin | buy | 7 | 57 | 58.07 | NodeBought |
| 64 | s_cell | unlock | 7 | 57 | 58.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | t_ice | unlock | 7 | 57 | 58.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | v_front | unlock | 7 | 57 | 58.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | w_orb_e | buy | 7 | 57 | 58.07 | NodeBought |
| 64 | y_dronecrit | unlock | 7 | 57 | 58.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | y_dronecrit | buy | 7 | 57 | 58.07 | NodeBought |
| 64 | z_sat | buy | 7 | 57 | 58.07 | NodeBought |
| 64 | gate:13 | repeat_success | 6 | 58 | 58.64 | GateDie k=1 |
| 64 | gate:4 | first_success | 7 | 59 | 60.14 | GateDie k=1 |
| 64 | k_route | unlock | 8 | 59 | 60.15 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | mg_drone | unlock | 8 | 59 | 60.15 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | mg_omen | unlock | 8 | 59 | 60.15 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | planet:14 | arrival | 8 | 59 | 60.15 | 실제 궤도 진입 |
| 64 | q_meteor | unlock | 8 | 59 | 60.15 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | trait:15 | appearance | 8 | 59 | 60.16 | 공개 활성/잔해: 성공 아님 |
| 64 | trait:15 | first_success | 8 | 59 | 60.16 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 64 | trait:15 | repeat_success | 8 | 59 | 60.16 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 64 | d_fact | unlock | 8 | 59 | 60.95 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | d_pair | buy | 8 | 59 | 60.95 | NodeBought |
| 64 | i_claw | buy | 8 | 59 | 60.95 | NodeBought |
| 64 | i_drone | unlock | 8 | 59 | 60.95 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | i_drone | buy | 8 | 59 | 60.95 | NodeBought |
| 64 | i_eco | buy | 8 | 59 | 60.95 | NodeBought |
| 64 | t_ice | buy | 8 | 59 | 60.95 | NodeBought |
| 64 | v_front | buy | 8 | 59 | 60.95 | NodeBought |
| 64 | w_mine_q | buy | 8 | 59 | 60.95 | NodeBought |
| 64 | w_whip_a | buy | 8 | 59 | 60.95 | NodeBought |
| 64 | gate:4 | repeat_success | 7 | 60 | 61.56 | GateDie k=1 |
| 64 | d_fact | buy | 8 | 60 | 62.42 | NodeBought |
| 64 | i_bh | unlock | 8 | 60 | 62.42 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | i_bh | buy | 8 | 60 | 62.42 | NodeBought |
| 64 | k_after | buy | 8 | 60 | 62.42 | NodeBought |
| 64 | k_bh | buy | 8 | 60 | 62.42 | NodeBought |
| 64 | k_drone | buy | 8 | 60 | 62.42 | NodeBought |
| 64 | mg_arc | buy | 8 | 60 | 62.42 | NodeBought |
| 64 | mg_collapse | buy | 8 | 60 | 62.42 | NodeBought |
| 64 | mg_drone | buy | 8 | 60 | 62.42 | NodeBought |
| 64 | mg_omen | buy | 8 | 60 | 62.42 | NodeBought |
| 64 | mg_shard | buy | 8 | 60 | 62.42 | NodeBought |
| 64 | q_meteor | buy | 8 | 60 | 62.42 | NodeBought |
| 64 | s_cell | buy | 8 | 60 | 62.42 | NodeBought |
| 64 | gate:14 | first_success | 8 | 62 | 64.93 | GateDie k=1 |
| 64 | planet:6 | arrival | 9 | 62 | 64.94 | 실제 궤도 진입 |
| 64 | w_mine_a | unlock | 9 | 62 | 64.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | w_whip_e | unlock | 9 | 62 | 64.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | z_ura | unlock | 9 | 62 | 64.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | b_echo | unlock | 9 | 62 | 65.52 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | c_shard | unlock | 9 | 62 | 65.52 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | t_cryst | unlock | 9 | 62 | 65.52 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | t_cryst | buy | 9 | 62 | 65.52 | NodeBought |
| 64 | v_reclaim | unlock | 9 | 62 | 65.52 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | v_reclaim | buy | 9 | 62 | 65.52 | NodeBought |
| 64 | w_mine_a | buy | 9 | 62 | 65.52 | NodeBought |
| 64 | w_whip_e | buy | 9 | 62 | 65.52 | NodeBought |
| 64 | y_chainval | unlock | 9 | 62 | 65.52 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | y_chainval | buy | 9 | 62 | 65.52 | NodeBought |
| 64 | z_ura | buy | 9 | 62 | 65.52 | NodeBought |
| 64 | gate:14 | repeat_success | 8 | 63 | 66.25 | GateDie k=1 |
| 64 | b_echo | buy | 9 | 63 | 67.03 | NodeBought |
| 64 | c_shard | buy | 9 | 63 | 67.03 | NodeBought |
| 64 | i_route | unlock | 9 | 63 | 67.03 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | i_route | buy | 9 | 63 | 67.03 | NodeBought |
| 64 | k_route | buy | 9 | 63 | 67.03 | NodeBought |
| 64 | trait:7 | appearance | 9 | 65 | 69.40 | 공개 활성/잔해: 성공 아님 |
| 64 | trait:7 | first_success | 9 | 65 | 69.40 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 64 | trait:7 | repeat_success | 9 | 65 | 69.40 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 64 | gate:6 | first_success | 9 | 67 | 72.53 | GateDie k=1 |
| 64 | k_vault | unlock | 10 | 67 | 72.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | planet:7 | arrival | 10 | 67 | 72.54 | 실제 궤도 진입 |
| 64 | q_sling | unlock | 10 | 67 | 72.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | w_mine_e | unlock | 10 | 67 | 72.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | z_nep | unlock | 10 | 67 | 72.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | trait:8 | appearance | 10 | 67 | 72.67 | 공개 활성/잔해: 성공 아님 |
| 64 | d_gate | unlock | 10 | 67 | 73.14 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | d_gate | buy | 10 | 67 | 73.14 | NodeBought |
| 64 | g_tri | unlock | 10 | 67 | 73.14 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | g_tri | buy | 10 | 67 | 73.14 | NodeBought |
| 64 | t_gust | unlock | 10 | 67 | 73.14 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | t_gust | buy | 10 | 67 | 73.14 | NodeBought |
| 64 | w_mine_e | buy | 10 | 67 | 73.14 | NodeBought |
| 64 | y_blastgate | unlock | 10 | 67 | 73.14 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | y_blastgate | buy | 10 | 67 | 73.14 | NodeBought |
| 64 | z_nep | buy | 10 | 67 | 73.14 | NodeBought |
| 64 | gate:6 | repeat_success | 9 | 68 | 73.89 | GateDie k=1 |
| 64 | k_vault | buy | 10 | 68 | 75.18 | NodeBought |
| 64 | q_sling | buy | 10 | 68 | 75.18 | NodeBought |
| 64 | gate:7 | first_success | 10 | 70 | 78.20 | GateDie k=1 |
| 64 | mg_echo | unlock | 11 | 70 | 78.21 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | planet:8 | arrival | 11 | 70 | 78.21 | 실제 궤도 진입 |
| 64 | q_rock | unlock | 11 | 70 | 78.21 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | w_orb_x | unlock | 11 | 70 | 78.21 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | z_kui | unlock | 11 | 70 | 78.21 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | trait:9 | appearance | 11 | 70 | 78.30 | 공개 활성/잔해: 성공 아님 |
| 64 | trait:9 | first_success | 11 | 70 | 78.30 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 64 | trait:9 | repeat_success | 11 | 70 | 78.48 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 64 | gate:7 | repeat_success | 10 | 71 | 80.34 | GateDie k=1 |
| 64 | c_pierce | unlock | 11 | 71 | 81.02 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | c_pierce | buy | 11 | 71 | 81.02 | NodeBought |
| 64 | e_relic | unlock | 11 | 71 | 81.02 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | t_comet | unlock | 11 | 71 | 81.02 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | t_comet | buy | 11 | 71 | 81.02 | NodeBought |
| 64 | z_kui | buy | 11 | 71 | 81.02 | NodeBought |
| 64 | gate:8 | first_success | 11 | 72 | 82.39 | GateDie k=1 |
| 64 | m3_core | unlock | 12 | 72 | 82.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | mg_core | unlock | 12 | 72 | 82.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | o_mega | unlock | 12 | 72 | 82.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | planet:9 | arrival | 12 | 72 | 82.40 | 실제 궤도 진입 |
| 64 | z_oort | unlock | 12 | 72 | 82.40 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | trait:10 | appearance | 12 | 72 | 82.47 | 공개 활성/잔해: 성공 아님 |
| 64 | b_knot | unlock | 12 | 72 | 83.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | e_relic | buy | 12 | 72 | 83.13 | NodeBought |
| 64 | t_knot | unlock | 12 | 72 | 83.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | y_holegate | unlock | 12 | 72 | 83.13 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | z_oort | buy | 12 | 72 | 83.13 | NodeBought |
| 64 | gate:8 | repeat_success | 11 | 73 | 84.15 | GateDie k=1 |
| 64 | b_knot | buy | 12 | 73 | 85.30 | NodeBought |
| 64 | m3_core | buy | 12 | 73 | 85.30 | NodeBought |
| 64 | mg_core | buy | 12 | 73 | 85.30 | NodeBought |
| 64 | mg_echo | buy | 12 | 73 | 85.30 | NodeBought |
| 64 | o_mega | buy | 12 | 73 | 85.30 | NodeBought |
| 64 | q_rock | buy | 12 | 73 | 85.30 | NodeBought |
| 64 | t_knot | buy | 12 | 73 | 85.30 | NodeBought |
| 64 | w_mine_x | unlock | 12 | 73 | 85.30 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | w_mine_x | buy | 12 | 73 | 85.30 | NodeBought |
| 64 | w_orb_x | buy | 12 | 73 | 85.30 | NodeBought |
| 64 | w_whip_x | unlock | 12 | 73 | 85.30 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | w_whip_x | buy | 12 | 73 | 85.30 | NodeBought |
| 64 | y_holegate | buy | 12 | 73 | 85.30 | NodeBought |
| 64 | trait:10 | first_success | 12 | 74 | 86.75 | DbgKnot 증가 |
| 64 | gate:9 | first_success | 12 | 76 | 91.30 | GateDie k=1 |
| 64 | planet:10 | arrival | 13 | 76 | 91.31 | 실제 궤도 진입 |
| 64 | z_helio | unlock | 13 | 76 | 91.31 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | trait:11 | appearance | 13 | 76 | 91.42 | 공개 활성/잔해: 성공 아님 |
| 64 | gate:9 | repeat_success | 12 | 77 | 93.55 | GateDie k=1 |
| 64 | b_nova | unlock | 13 | 77 | 94.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | e_wave | unlock | 13 | 77 | 94.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | e_wave | buy | 13 | 77 | 94.44 | NodeBought |
| 64 | t_rev | unlock | 13 | 77 | 94.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | t_rev | buy | 13 | 77 | 94.44 | NodeBought |
| 64 | z_helio | buy | 13 | 77 | 94.44 | NodeBought |
| 64 | b_nova | buy | 13 | 78 | 96.78 | NodeBought |
| 64 | gate:10 | first_success | 13 | 80 | 100.46 | GateDie k=1 |
| 64 | planet:11 | arrival | 14 | 80 | 100.47 | 실제 궤도 진입 |
| 64 | z_inter | unlock | 14 | 80 | 100.47 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | trait:12 | appearance | 14 | 80 | 100.54 | 공개 활성/잔해: 성공 아님 |
| 64 | trait:12 | first_success | 14 | 80 | 100.58 | DbgCal 증가 |
| 64 | trait:12 | repeat_success | 14 | 80 | 100.78 | DbgCal 증가 |
| 64 | gate:10 | repeat_success | 13 | 81 | 102.77 | GateDie k=1 |
| 64 | c_final | unlock | 14 | 81 | 104.02 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | c_final | buy | 14 | 81 | 104.02 | NodeBought |
| 64 | e_final | unlock | 14 | 81 | 104.02 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | e_final | buy | 14 | 81 | 104.02 | NodeBought |
| 64 | t_cal | unlock | 14 | 81 | 104.02 | State=Can/Poor (재화·열쇠 부족 허용) |
| 64 | t_cal | buy | 14 | 81 | 104.02 | NodeBought |
| 64 | z_inter | buy | 14 | 81 | 104.02 | NodeBought |
| 71 | c_fuel | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | c_pow | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | e_val | unlock | 0 | 0 | 0.00 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | planet:0 | arrival | 0 | 1 | 0.37 | 실제 궤도 진입 |
| 71 | form:0 | first_proc | 0 | 1 | 0.37 | dmgBy[0] 증가 |
| 71 | trait:1 | appearance | 0 | 1 | 0.45 | 공개 활성/잔해: 성공 아님 |
| 71 | c_pow | buy | 0 | 1 | 0.72 | NodeBought |
| 71 | c_rad | unlock | 0 | 1 | 0.72 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | trait:1 | first_success | 0 | 2 | 1.38 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 71 | damage:12 | first_proc | 0 | 2 | 1.38 | dmgBy[12] 증가 |
| 71 | trait:1 | repeat_success | 0 | 3 | 2.08 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 71 | c_rad | buy | 0 | 3 | 2.15 | NodeBought |
| 71 | gate | first_success | 0 | 10 | 7.11 | GateDie k=1 |
| 71 | gate:0 | first_success | 0 | 10 | 7.11 | GateDie k=1 |
| 71 | c_first | unlock | 1 | 10 | 7.12 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | c_spd | unlock | 1 | 10 | 7.12 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | k_supply | unlock | 1 | 10 | 7.12 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | planet:1 | arrival | 1 | 10 | 7.12 | 실제 궤도 진입 |
| 71 | w_orb | unlock | 1 | 10 | 7.12 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | gate:0 | repeat_success | 0 | 11 | 7.79 | GateDie k=1 |
| 71 | trait:2 | appearance | 1 | 11 | 7.89 | 공개 활성/잔해: 성공 아님 |
| 71 | c_fuel | buy | 1 | 19 | 13.82 | NodeBought |
| 71 | o_wide | unlock | 1 | 19 | 13.82 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | gate:1 | first_success | 1 | 20 | 14.43 | GateDie k=1 |
| 71 | b_n | unlock | 2 | 20 | 14.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | c_big | unlock | 2 | 20 | 14.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | c_find | unlock | 2 | 20 | 14.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | d_n | unlock | 2 | 20 | 14.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | m2_lens | unlock | 2 | 20 | 14.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | m2_pow | unlock | 2 | 20 | 14.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | mg_push | unlock | 2 | 20 | 14.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | planet:2 | arrival | 2 | 20 | 14.44 | 실제 궤도 진입 |
| 71 | v_legfuel | unlock | 2 | 20 | 14.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | v_volley | unlock | 2 | 20 | 14.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | w_whip | unlock | 2 | 20 | 14.44 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | trait:3 | appearance | 2 | 20 | 14.53 | 공개 활성/잔해: 성공 아님 |
| 71 | gate:1 | repeat_success | 1 | 21 | 15.36 | GateDie k=1 |
| 71 | convoy | first_success | 1 | 28 | 21.28 | Broke: 호송 잔해 회수 |
| 71 | convoy | repeat_success | 1 | 29 | 22.17 | Broke: 호송 잔해 회수 |
| 71 | f_clus | unlock | 2 | 29 | 22.41 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | f_frost | unlock | 2 | 29 | 22.41 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | f_harpoon | unlock | 2 | 29 | 22.41 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | f_laser | unlock | 2 | 29 | 22.41 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | f_missile | unlock | 2 | 29 | 22.41 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | f_tesla | unlock | 2 | 29 | 22.41 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | f_frost | buy | 2 | 30 | 23.26 | NodeBought |
| 71 | ff_a | unlock | 2 | 30 | 23.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | form | buy | 2 | 30 | 23.26 | NodeBought:f_frost |
| 71 | m3_gate | unlock | 2 | 30 | 23.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | m3_heat | unlock | 2 | 30 | 23.26 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | form | first_proc | 0 | 31 | 23.63 | 주포 피해 증가 (각성·연계 포함) |
| 71 | form:5 | first_proc | 0 | 31 | 23.63 | dmgBy[0] 증가 |
| 71 | trait:3 | first_success | 2 | 31 | 23.78 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 71 | trait:3 | repeat_success | 2 | 31 | 23.98 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 71 | c_first | buy | 2 | 31 | 24.22 | NodeBought |
| 71 | c_spd | buy | 2 | 31 | 24.22 | NodeBought |
| 71 | d_mag | unlock | 2 | 31 | 24.22 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | e_att | unlock | 2 | 31 | 24.22 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | e_chip | unlock | 2 | 31 | 24.22 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | e_chip | buy | 2 | 31 | 24.22 | NodeBought |
| 71 | e_moonv | unlock | 2 | 31 | 24.22 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | e_storm | unlock | 2 | 31 | 24.22 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | e_talk | unlock | 2 | 31 | 24.22 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | e_val | buy | 2 | 31 | 24.22 | NodeBought |
| 71 | e_vault | unlock | 2 | 31 | 24.22 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | e_vault | buy | 2 | 31 | 24.22 | NodeBought |
| 71 | o_wide | buy | 2 | 31 | 24.22 | NodeBought |
| 71 | t_line | unlock | 2 | 31 | 24.22 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | v_launch | unlock | 2 | 31 | 24.22 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | v_launch | buy | 2 | 31 | 24.22 | NodeBought |
| 71 | w_orb | buy | 2 | 31 | 24.22 | NodeBought |
| 71 | w_orb_p | unlock | 2 | 31 | 24.22 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | w_orb_u | unlock | 2 | 31 | 24.22 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | damage:1 | first_proc | 0 | 32 | 24.60 | dmgBy[1] 증가 |
| 71 | c_crit | unlock | 2 | 32 | 25.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | c_double | unlock | 2 | 32 | 25.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | c_spin | unlock | 2 | 32 | 25.09 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | e_moonv | buy | 2 | 32 | 25.09 | NodeBought |
| 71 | k_supply | buy | 2 | 32 | 25.09 | NodeBought |
| 71 | t_line | buy | 2 | 32 | 25.09 | NodeBought |
| 71 | c_big | buy | 2 | 33 | 26.07 | NodeBought |
| 71 | c_crit | buy | 2 | 33 | 26.07 | NodeBought |
| 71 | c_double | buy | 2 | 33 | 26.07 | NodeBought |
| 71 | c_over | unlock | 2 | 33 | 26.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | e_storm | buy | 2 | 33 | 26.07 | NodeBought |
| 71 | ff_a | buy | 2 | 33 | 26.07 | NodeBought |
| 71 | ff_b | unlock | 2 | 33 | 26.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | ff_b | buy | 2 | 33 | 26.07 | NodeBought |
| 71 | m2_fuel | unlock | 2 | 33 | 26.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | m2_fuel | buy | 2 | 33 | 26.07 | NodeBought |
| 71 | m2_lens | buy | 2 | 33 | 26.07 | NodeBought |
| 71 | m2_pow | buy | 2 | 33 | 26.07 | NodeBought |
| 71 | m2_rate | unlock | 2 | 33 | 26.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | m2_rate | buy | 2 | 33 | 26.07 | NodeBought |
| 71 | m3_gate | buy | 2 | 33 | 26.07 | NodeBought |
| 71 | m3_heat | buy | 2 | 33 | 26.07 | NodeBought |
| 71 | mg_chill | unlock | 2 | 33 | 26.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | mg_chill | buy | 2 | 33 | 26.07 | NodeBought |
| 71 | mg_gold | unlock | 2 | 33 | 26.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | mg_mark | unlock | 2 | 33 | 26.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | mg_mark | buy | 2 | 33 | 26.07 | NodeBought |
| 71 | mg_push | buy | 2 | 33 | 26.07 | NodeBought |
| 71 | t_rover | unlock | 2 | 33 | 26.07 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | t_rover | buy | 2 | 33 | 26.07 | NodeBought |
| 71 | w_orb_p | buy | 2 | 33 | 26.07 | NodeBought |
| 71 | w_orb_u | buy | 2 | 33 | 26.07 | NodeBought |
| 71 | w_whip | buy | 2 | 33 | 26.07 | NodeBought |
| 71 | damage:2 | first_proc | 2 | 34 | 26.49 | dmgBy[2] 증가 |
| 71 | gate:2 | first_success | 2 | 34 | 26.63 | GateDie k=1 |
| 71 | b_ignite | unlock | 3 | 34 | 26.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | ff_c | unlock | 3 | 34 | 26.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | planet:5 | arrival | 3 | 34 | 26.64 | 실제 궤도 진입 |
| 71 | w_mine | unlock | 3 | 34 | 26.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | w_orb_q | unlock | 3 | 34 | 26.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | w_slot2 | unlock | 3 | 34 | 26.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | w_whip_p | unlock | 3 | 34 | 26.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | w_whip_u | unlock | 3 | 34 | 26.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | z_belt | unlock | 3 | 34 | 26.64 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | trait:4 | appearance | 3 | 34 | 26.73 | 공개 활성/잔해: 성공 아님 |
| 71 | trait:4 | first_success | 3 | 34 | 26.82 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 71 | gate:2 | repeat_success | 2 | 35 | 27.59 | GateDie k=1 |
| 71 | trait:4 | repeat_success | 3 | 42 | 35.26 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 71 | c_over | buy | 3 | 43 | 36.29 | NodeBought |
| 71 | h_markhop | unlock | 3 | 43 | 36.29 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | mg_gold | buy | 3 | 43 | 36.29 | NodeBought |
| 71 | b_br | unlock | 3 | 44 | 37.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | b_br | buy | 3 | 44 | 37.25 | NodeBought |
| 71 | b_cap | unlock | 3 | 44 | 37.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | b_cap | buy | 3 | 44 | 37.25 | NodeBought |
| 71 | b_chain | unlock | 3 | 44 | 37.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | b_n | buy | 3 | 44 | 37.25 | NodeBought |
| 71 | b_tank | unlock | 3 | 44 | 37.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | c_find | buy | 3 | 44 | 37.25 | NodeBought |
| 71 | c_spin | buy | 3 | 44 | 37.25 | NodeBought |
| 71 | d_mag | buy | 3 | 44 | 37.25 | NodeBought |
| 71 | d_n | buy | 3 | 44 | 37.25 | NodeBought |
| 71 | e_att | buy | 3 | 44 | 37.25 | NodeBought |
| 71 | e_brink | unlock | 3 | 44 | 37.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | e_brink | buy | 3 | 44 | 37.25 | NodeBought |
| 71 | e_convoy | unlock | 3 | 44 | 37.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | e_convoy | buy | 3 | 44 | 37.25 | NodeBought |
| 71 | e_guard | unlock | 3 | 44 | 37.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | e_guard | buy | 3 | 44 | 37.25 | NodeBought |
| 71 | e_save | unlock | 3 | 44 | 37.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | e_save | buy | 3 | 44 | 37.25 | NodeBought |
| 71 | e_talk | buy | 3 | 44 | 37.25 | NodeBought |
| 71 | e_used | unlock | 3 | 44 | 37.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | e_used | buy | 3 | 44 | 37.25 | NodeBought |
| 71 | h_salvo | unlock | 3 | 44 | 37.25 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | v_legfuel | buy | 3 | 44 | 37.25 | NodeBought |
| 71 | v_volley | buy | 3 | 44 | 37.25 | NodeBought |
| 71 | damage:9 | first_proc | 0 | 45 | 37.62 | dmgBy[9] 증가 |
| 71 | drone | first_success | 0 | 45 | 37.62 | 드론 회수 수입>0 (처치 귀속은 미측정) |
| 71 | b_rock | unlock | 3 | 45 | 38.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | ff_c | buy | 3 | 45 | 38.28 | NodeBought |
| 71 | t_ore | unlock | 3 | 45 | 38.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | v_arrive | unlock | 3 | 45 | 38.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | v_chase | unlock | 3 | 45 | 38.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | y_weapval | unlock | 3 | 45 | 38.28 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | z_belt | buy | 3 | 45 | 38.28 | NodeBought |
| 71 | blackhole | first_proc | 2 | 46 | 38.69 | dmgBy[11] 증가: 실제 피해 |
| 71 | damage:11 | first_proc | 2 | 46 | 38.69 | dmgBy[11] 증가 |
| 71 | blackhole | first_success | 3 | 46 | 38.87 | Release: 흡수 잔해 43개 회수 |
| 71 | blackhole | repeat_success | 3 | 46 | 38.98 | Release: 흡수 잔해 22개 회수 |
| 71 | b_rock | buy | 3 | 46 | 39.33 | NodeBought |
| 71 | mg_crush | unlock | 3 | 46 | 39.33 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | mg_link | unlock | 3 | 46 | 39.33 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | v_arrive | buy | 3 | 46 | 39.33 | NodeBought |
| 71 | v_chase | buy | 3 | 46 | 39.33 | NodeBought |
| 71 | w_mine | buy | 3 | 46 | 39.33 | NodeBought |
| 71 | w_orb_q | buy | 3 | 46 | 39.33 | NodeBought |
| 71 | w_whip_u | buy | 3 | 46 | 39.33 | NodeBought |
| 71 | damage:4 | first_proc | 2 | 47 | 39.74 | dmgBy[4] 증가 |
| 71 | mg_link | buy | 3 | 47 | 40.45 | NodeBought |
| 71 | t_ore | buy | 3 | 47 | 40.45 | NodeBought |
| 71 | t_vein | unlock | 3 | 47 | 40.45 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | t_vein | buy | 3 | 47 | 40.45 | NodeBought |
| 71 | w_slot2 | buy | 3 | 47 | 40.45 | NodeBought |
| 71 | w_whip_p | buy | 3 | 47 | 40.45 | NodeBought |
| 71 | y_weapval | buy | 3 | 47 | 40.45 | NodeBought |
| 71 | gate:5 | first_success | 3 | 48 | 41.53 | GateDie k=1 |
| 71 | planet:12 | arrival | 4 | 48 | 41.54 | 실제 궤도 진입 |
| 71 | x_route_claw | unlock | 4 | 48 | 41.54 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | trait:13 | appearance | 4 | 48 | 41.55 | 공개 활성/잔해: 성공 아님 |
| 71 | trait:13 | first_success | 4 | 48 | 41.56 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 71 | trait:13 | repeat_success | 4 | 48 | 41.56 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 71 | gate:5 | repeat_success | 3 | 49 | 42.55 | GateDie k=1 |
| 71 | b_chain | buy | 4 | 50 | 43.78 | NodeBought |
| 71 | b_tank | buy | 4 | 50 | 43.78 | NodeBought |
| 71 | mg_crush | buy | 4 | 50 | 43.78 | NodeBought |
| 71 | damage:10 | first_proc | 0 | 51 | 44.15 | dmgBy[10] 증가 |
| 71 | b_ignite | buy | 4 | 51 | 44.94 | NodeBought |
| 71 | k_eco | unlock | 4 | 51 | 44.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | mg_ember | unlock | 4 | 51 | 44.94 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | mg_ember | buy | 4 | 51 | 44.94 | NodeBought |
| 71 | d_escort | unlock | 4 | 53 | 47.32 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | d_escort | buy | 4 | 53 | 47.32 | NodeBought |
| 71 | d_grade | unlock | 4 | 53 | 47.32 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | d_grade | buy | 4 | 53 | 47.32 | NodeBought |
| 71 | d_reach | unlock | 4 | 53 | 47.32 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | d_reach | buy | 4 | 53 | 47.32 | NodeBought |
| 71 | d_sig | unlock | 4 | 53 | 47.32 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | d_sig | buy | 4 | 53 | 47.32 | NodeBought |
| 71 | d_spd | unlock | 4 | 53 | 47.32 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | d_spd | buy | 4 | 53 | 47.32 | NodeBought |
| 71 | s_tanker | unlock | 4 | 53 | 47.32 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | x_arm_drone | unlock | 4 | 53 | 47.32 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | b_pf | unlock | 4 | 54 | 48.47 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | b_pf | buy | 4 | 54 | 48.47 | NodeBought |
| 71 | b_pr | unlock | 4 | 54 | 48.47 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | b_pr | buy | 4 | 54 | 48.47 | NodeBought |
| 71 | c_magnet | unlock | 4 | 54 | 48.47 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | c_magnet | buy | 4 | 54 | 48.47 | NodeBought |
| 71 | e_shop | unlock | 4 | 54 | 48.47 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | e_shop | buy | 4 | 54 | 48.47 | NodeBought |
| 71 | s_tanker | buy | 4 | 54 | 48.47 | NodeBought |
| 71 | x_claw_arm | unlock | 4 | 54 | 48.47 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | gate:12 | first_success | 4 | 56 | 50.57 | GateDie k=1 |
| 71 | b_pack | unlock | 5 | 56 | 50.58 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | d_fix | unlock | 5 | 56 | 50.58 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | ff_x | unlock | 5 | 56 | 50.58 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | k_claw | unlock | 5 | 56 | 50.58 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | planet:3 | arrival | 5 | 56 | 50.58 | 실제 궤도 진입 |
| 71 | trait:5 | appearance | 5 | 56 | 50.58 | 공개 활성/잔해: 성공 아님 |
| 71 | w_mine_p | unlock | 5 | 56 | 50.58 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | w_mine_u | unlock | 5 | 56 | 50.58 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | w_orb_a | unlock | 5 | 56 | 50.58 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | w_whip_q | unlock | 5 | 56 | 50.58 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | x_bh_eco | unlock | 5 | 56 | 50.58 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | z_jup | unlock | 5 | 56 | 50.58 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | b_long | unlock | 5 | 56 | 50.92 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | t_spot | unlock | 5 | 56 | 50.92 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | v_sweep | unlock | 5 | 56 | 50.92 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | y_holeval | unlock | 5 | 56 | 50.92 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | z_jup | buy | 5 | 56 | 50.92 | NodeBought |
| 71 | gate:12 | repeat_success | 4 | 57 | 51.66 | GateDie k=1 |
| 71 | awaken | buy | 5 | 57 | 52.19 | AwkOwned |
| 71 | ff_x | buy | 5 | 57 | 52.19 | NodeBought |
| 71 | s_speed | unlock | 5 | 57 | 52.19 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | v_sweep | buy | 5 | 57 | 52.19 | NodeBought |
| 71 | w_mine_p | buy | 5 | 57 | 52.19 | NodeBought |
| 71 | w_mine_u | buy | 5 | 57 | 52.19 | NodeBought |
| 71 | w_whip_q | buy | 5 | 57 | 52.19 | NodeBought |
| 71 | awaken | trigger | 4 | 58 | 52.89 | awakenCount 증가: 피해 귀속은 미측정 |
| 71 | b_det | unlock | 5 | 58 | 53.48 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | b_det | buy | 5 | 58 | 53.48 | NodeBought |
| 71 | k_claw | buy | 5 | 58 | 53.48 | NodeBought |
| 71 | l_luck | unlock | 5 | 58 | 53.48 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | s_recycle | unlock | 5 | 58 | 53.48 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | s_speed | buy | 5 | 58 | 53.48 | NodeBought |
| 71 | t_spot | buy | 5 | 58 | 53.48 | NodeBought |
| 71 | s_recycle | buy | 5 | 59 | 54.59 | NodeBought |
| 71 | w_orb_a | buy | 5 | 59 | 54.59 | NodeBought |
| 71 | y_holeval | buy | 5 | 59 | 54.59 | NodeBought |
| 71 | convoy2 | buy | 5 | 60 | 55.81 | e_convoy>=3 |
| 71 | k_eco | buy | 5 | 60 | 55.81 | NodeBought |
| 71 | q_gold | unlock | 5 | 60 | 55.81 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | q_gold | buy | 5 | 60 | 55.81 | NodeBought |
| 71 | x_arm_drone | buy | 5 | 60 | 55.81 | NodeBought |
| 71 | x_claw_arm | buy | 5 | 60 | 55.81 | NodeBought |
| 71 | x_route_claw | buy | 5 | 60 | 55.81 | NodeBought |
| 71 | b_long | buy | 5 | 61 | 57.06 | NodeBought |
| 71 | b_pack | buy | 5 | 61 | 57.06 | NodeBought |
| 71 | d_fix | buy | 5 | 61 | 57.06 | NodeBought |
| 71 | l_again | unlock | 5 | 61 | 57.06 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | l_luck | buy | 5 | 61 | 57.06 | NodeBought |
| 71 | x_drone_bh | unlock | 5 | 61 | 57.06 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | l_free | unlock | 5 | 62 | 58.31 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | l_jack | unlock | 5 | 62 | 58.31 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | x_drone_bh | buy | 5 | 62 | 58.31 | NodeBought |
| 71 | l_free | buy | 5 | 63 | 59.57 | NodeBought |
| 71 | l_jack | buy | 5 | 63 | 59.57 | NodeBought |
| 71 | q_debt | unlock | 5 | 63 | 59.57 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | q_debt | buy | 5 | 63 | 59.57 | NodeBought |
| 71 | x_bh_eco | buy | 5 | 63 | 59.57 | NodeBought |
| 71 | gate:3 | first_success | 5 | 64 | 60.21 | GateDie k=1 |
| 71 | d_pair | unlock | 6 | 64 | 60.22 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | i_claw | unlock | 6 | 64 | 60.22 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | i_eco | unlock | 6 | 64 | 60.22 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | planet:13 | arrival | 6 | 64 | 60.22 | 실제 궤도 진입 |
| 71 | trait:14 | appearance | 6 | 64 | 60.23 | 공개 활성/잔해: 성공 아님 |
| 71 | trait:14 | first_success | 6 | 64 | 60.23 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 71 | trait:14 | repeat_success | 6 | 64 | 60.33 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 71 | l_again | buy | 6 | 64 | 60.83 | NodeBought |
| 71 | l_wild | unlock | 6 | 64 | 60.83 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | l_wild | buy | 6 | 64 | 60.83 | NodeBought |
| 71 | gate:3 | repeat_success | 5 | 65 | 61.41 | GateDie k=1 |
| 71 | d_pair | buy | 6 | 65 | 62.11 | NodeBought |
| 71 | i_claw | buy | 6 | 65 | 62.11 | NodeBought |
| 71 | i_drone | unlock | 6 | 65 | 62.11 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | gate:13 | first_success | 6 | 66 | 62.79 | GateDie k=1 |
| 71 | k_after | unlock | 7 | 66 | 62.80 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | k_bh | unlock | 7 | 66 | 62.80 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | k_drone | unlock | 7 | 66 | 62.80 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | m3_awk | unlock | 7 | 66 | 62.80 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | m3_twin | unlock | 7 | 66 | 62.80 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | mg_arc | unlock | 7 | 66 | 62.80 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | mg_collapse | unlock | 7 | 66 | 62.80 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | mg_shard | unlock | 7 | 66 | 62.80 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | planet:4 | arrival | 7 | 66 | 62.80 | 실제 궤도 진입 |
| 71 | w_mine_q | unlock | 7 | 66 | 62.80 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | w_orb_e | unlock | 7 | 66 | 62.80 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | w_whip_a | unlock | 7 | 66 | 62.80 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | z_sat | unlock | 7 | 66 | 62.80 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | trait:6 | appearance | 7 | 66 | 62.88 | 공개 활성/잔해: 성공 아님 |
| 71 | trait:6 | first_success | 7 | 66 | 62.88 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 71 | trait:6 | repeat_success | 7 | 66 | 62.89 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 71 | c_frzx | unlock | 7 | 66 | 63.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | i_drone | buy | 7 | 66 | 63.36 | NodeBought |
| 71 | s_cell | unlock | 7 | 66 | 63.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | t_ice | unlock | 7 | 66 | 63.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | v_front | unlock | 7 | 66 | 63.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | y_dronecrit | unlock | 7 | 66 | 63.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | z_sat | buy | 7 | 66 | 63.36 | NodeBought |
| 71 | gate:13 | repeat_success | 6 | 67 | 63.98 | GateDie k=1 |
| 71 | gate:4 | first_success | 7 | 67 | 64.05 | GateDie k=1 |
| 71 | d_fact | unlock | 8 | 67 | 64.06 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | k_route | unlock | 8 | 67 | 64.06 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | mg_drone | unlock | 8 | 67 | 64.06 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | planet:14 | arrival | 8 | 67 | 64.06 | 실제 궤도 진입 |
| 71 | q_meteor | unlock | 8 | 67 | 64.06 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | trait:15 | appearance | 8 | 67 | 64.08 | 공개 활성/잔해: 성공 아님 |
| 71 | trait:15 | first_success | 8 | 67 | 64.08 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 71 | trait:15 | repeat_success | 8 | 67 | 64.08 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 71 | c_frzx | buy | 8 | 67 | 64.67 | NodeBought |
| 71 | m3_awk | buy | 8 | 67 | 64.67 | NodeBought |
| 71 | m3_twin | buy | 8 | 67 | 64.67 | NodeBought |
| 71 | mg_omen | unlock | 8 | 67 | 64.67 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | t_ice | buy | 8 | 67 | 64.67 | NodeBought |
| 71 | w_mine_q | buy | 8 | 67 | 64.67 | NodeBought |
| 71 | w_orb_e | buy | 8 | 67 | 64.67 | NodeBought |
| 71 | w_whip_a | buy | 8 | 67 | 64.67 | NodeBought |
| 71 | y_dronecrit | buy | 8 | 67 | 64.67 | NodeBought |
| 71 | gate:4 | repeat_success | 7 | 68 | 65.31 | GateDie k=1 |
| 71 | i_bh | unlock | 8 | 68 | 66.12 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | i_bh | buy | 8 | 68 | 66.12 | NodeBought |
| 71 | i_eco | buy | 8 | 68 | 66.12 | NodeBought |
| 71 | k_after | buy | 8 | 68 | 66.12 | NodeBought |
| 71 | k_bh | buy | 8 | 68 | 66.12 | NodeBought |
| 71 | k_drone | buy | 8 | 68 | 66.12 | NodeBought |
| 71 | mg_arc | buy | 8 | 68 | 66.12 | NodeBought |
| 71 | mg_collapse | buy | 8 | 68 | 66.12 | NodeBought |
| 71 | mg_shard | buy | 8 | 68 | 66.12 | NodeBought |
| 71 | q_meteor | buy | 8 | 68 | 66.12 | NodeBought |
| 71 | s_cell | buy | 8 | 68 | 66.12 | NodeBought |
| 71 | v_front | buy | 8 | 68 | 66.12 | NodeBought |
| 71 | d_fact | buy | 8 | 69 | 67.66 | NodeBought |
| 71 | i_route | unlock | 8 | 69 | 67.66 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | i_route | buy | 8 | 69 | 67.66 | NodeBought |
| 71 | k_route | buy | 8 | 69 | 67.66 | NodeBought |
| 71 | mg_drone | buy | 8 | 69 | 67.66 | NodeBought |
| 71 | mg_omen | buy | 8 | 69 | 67.66 | NodeBought |
| 71 | gate:14 | first_success | 8 | 71 | 70.15 | GateDie k=1 |
| 71 | planet:6 | arrival | 9 | 71 | 70.16 | 실제 궤도 진입 |
| 71 | w_mine_a | unlock | 9 | 71 | 70.16 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | w_whip_e | unlock | 9 | 71 | 70.16 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | z_ura | unlock | 9 | 71 | 70.16 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | b_echo | unlock | 9 | 71 | 70.66 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | c_shard | unlock | 9 | 71 | 70.66 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | t_cryst | unlock | 9 | 71 | 70.66 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | t_cryst | buy | 9 | 71 | 70.66 | NodeBought |
| 71 | v_reclaim | unlock | 9 | 71 | 70.66 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | w_mine_a | buy | 9 | 71 | 70.66 | NodeBought |
| 71 | w_whip_e | buy | 9 | 71 | 70.66 | NodeBought |
| 71 | y_chainval | unlock | 9 | 71 | 70.66 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | z_ura | buy | 9 | 71 | 70.66 | NodeBought |
| 71 | gate:14 | repeat_success | 8 | 72 | 71.39 | GateDie k=1 |
| 71 | gate:6 | first_success | 9 | 72 | 71.57 | GateDie k=1 |
| 71 | k_vault | unlock | 10 | 72 | 71.58 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | planet:7 | arrival | 10 | 72 | 71.58 | 실제 궤도 진입 |
| 71 | q_sling | unlock | 10 | 72 | 71.58 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | w_mine_e | unlock | 10 | 72 | 71.58 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | z_nep | unlock | 10 | 72 | 71.58 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | trait:8 | appearance | 10 | 72 | 71.71 | 공개 활성/잔해: 성공 아님 |
| 71 | d_gate | unlock | 10 | 72 | 72.17 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | d_gate | buy | 10 | 72 | 72.17 | NodeBought |
| 71 | g_tri | unlock | 10 | 72 | 72.17 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | g_tri | buy | 10 | 72 | 72.17 | NodeBought |
| 71 | t_gust | unlock | 10 | 72 | 72.17 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | t_gust | buy | 10 | 72 | 72.17 | NodeBought |
| 71 | v_reclaim | buy | 10 | 72 | 72.17 | NodeBought |
| 71 | w_mine_e | buy | 10 | 72 | 72.17 | NodeBought |
| 71 | y_blastgate | unlock | 10 | 72 | 72.17 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | y_blastgate | buy | 10 | 72 | 72.17 | NodeBought |
| 71 | y_chainval | buy | 10 | 72 | 72.17 | NodeBought |
| 71 | z_nep | buy | 10 | 72 | 72.17 | NodeBought |
| 71 | gate:6 | repeat_success | 9 | 73 | 72.96 | GateDie k=1 |
| 71 | b_echo | buy | 10 | 73 | 73.76 | NodeBought |
| 71 | c_shard | buy | 10 | 73 | 73.76 | NodeBought |
| 71 | k_vault | buy | 10 | 73 | 73.76 | NodeBought |
| 71 | q_sling | buy | 10 | 73 | 73.76 | NodeBought |
| 71 | gate:7 | first_success | 10 | 76 | 78.35 | GateDie k=1 |
| 71 | mg_echo | unlock | 11 | 76 | 78.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | planet:8 | arrival | 11 | 76 | 78.36 | 실제 궤도 진입 |
| 71 | q_rock | unlock | 11 | 76 | 78.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | w_orb_x | unlock | 11 | 76 | 78.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | z_kui | unlock | 11 | 76 | 78.36 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | trait:9 | appearance | 11 | 76 | 78.44 | 공개 활성/잔해: 성공 아님 |
| 71 | trait:9 | first_success | 11 | 76 | 78.44 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 71 | c_pierce | unlock | 11 | 76 | 78.60 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | c_pierce | buy | 11 | 76 | 78.60 | NodeBought |
| 71 | e_relic | unlock | 11 | 76 | 78.60 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | e_relic | buy | 11 | 76 | 78.60 | NodeBought |
| 71 | t_comet | unlock | 11 | 76 | 78.60 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | t_comet | buy | 11 | 76 | 78.60 | NodeBought |
| 71 | w_orb_x | buy | 11 | 76 | 78.60 | NodeBought |
| 71 | z_kui | buy | 11 | 76 | 78.60 | NodeBought |
| 71 | gate:7 | repeat_success | 10 | 77 | 79.42 | GateDie k=1 |
| 71 | trait:9 | repeat_success | 11 | 77 | 79.53 | Broke: 특성 잔해 처치 (연계 전체 성공 아님) |
| 71 | gate:8 | first_success | 11 | 78 | 81.57 | GateDie k=1 |
| 71 | m3_core | unlock | 12 | 78 | 81.58 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | mg_core | unlock | 12 | 78 | 81.58 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | o_mega | unlock | 12 | 78 | 81.58 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | planet:9 | arrival | 12 | 78 | 81.58 | 실제 궤도 진입 |
| 71 | w_whip_x | unlock | 12 | 78 | 81.58 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | z_oort | unlock | 12 | 78 | 81.58 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | trait:10 | appearance | 12 | 78 | 81.65 | 공개 활성/잔해: 성공 아님 |
| 71 | gate:8 | repeat_success | 11 | 79 | 83.17 | GateDie k=1 |
| 71 | trait:10 | first_success | 12 | 79 | 83.59 | DbgKnot 증가 |
| 71 | b_knot | unlock | 12 | 79 | 83.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | m3_core | buy | 12 | 79 | 83.78 | NodeBought |
| 71 | mg_echo | buy | 12 | 79 | 83.78 | NodeBought |
| 71 | q_rock | buy | 12 | 79 | 83.78 | NodeBought |
| 71 | t_knot | unlock | 12 | 79 | 83.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | t_knot | buy | 12 | 79 | 83.78 | NodeBought |
| 71 | w_mine_x | unlock | 12 | 79 | 83.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | w_mine_x | buy | 12 | 79 | 83.78 | NodeBought |
| 71 | w_whip_x | buy | 12 | 79 | 83.78 | NodeBought |
| 71 | y_holegate | unlock | 12 | 79 | 83.78 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | y_holegate | buy | 12 | 79 | 83.78 | NodeBought |
| 71 | z_oort | buy | 12 | 79 | 83.78 | NodeBought |
| 71 | b_knot | buy | 12 | 80 | 85.65 | NodeBought |
| 71 | mg_core | buy | 12 | 80 | 85.65 | NodeBought |
| 71 | o_mega | buy | 12 | 80 | 85.65 | NodeBought |
| 71 | gate:9 | first_success | 12 | 82 | 88.96 | GateDie k=1 |
| 71 | planet:10 | arrival | 13 | 82 | 88.97 | 실제 궤도 진입 |
| 71 | z_helio | unlock | 13 | 82 | 88.97 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | trait:11 | appearance | 13 | 82 | 89.09 | 공개 활성/잔해: 성공 아님 |
| 71 | gate:9 | repeat_success | 12 | 83 | 90.69 | GateDie k=1 |
| 71 | b_nova | unlock | 13 | 85 | 94.59 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | e_wave | unlock | 13 | 85 | 94.59 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | t_rev | unlock | 13 | 85 | 94.59 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | z_helio | buy | 13 | 85 | 94.59 | NodeBought |
| 71 | b_nova | buy | 13 | 87 | 98.24 | NodeBought |
| 71 | e_wave | buy | 13 | 87 | 98.24 | NodeBought |
| 71 | t_rev | buy | 13 | 87 | 98.24 | NodeBought |
| 71 | gate:10 | first_success | 13 | 88 | 99.95 | GateDie k=1 |
| 71 | planet:11 | arrival | 14 | 88 | 99.96 | 실제 궤도 진입 |
| 71 | z_inter | unlock | 14 | 88 | 99.96 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | trait:12 | appearance | 14 | 88 | 100.03 | 공개 활성/잔해: 성공 아님 |
| 71 | trait:12 | first_success | 14 | 88 | 100.05 | DbgCal 증가 |
| 71 | gate:10 | repeat_success | 13 | 89 | 101.68 | GateDie k=1 |
| 71 | trait:12 | repeat_success | 14 | 89 | 101.81 | DbgCal 증가 |
| 71 | c_final | unlock | 14 | 91 | 105.89 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | c_final | buy | 14 | 91 | 105.89 | NodeBought |
| 71 | e_final | unlock | 14 | 91 | 105.89 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | t_cal | unlock | 14 | 91 | 105.89 | State=Can/Poor (재화·열쇠 부족 허용) |
| 71 | t_cal | buy | 14 | 91 | 105.89 | NodeBought |
| 71 | z_inter | buy | 14 | 91 | 105.89 | NodeBought |
| 71 | e_final | buy | 14 | 92 | 108.08 | NodeBought |
