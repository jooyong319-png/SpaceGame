using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 🧩 규칙에서 쓰는 데이터 모양 — 잔해 · 저장(회사 · 경력) · 한 판 · 사건 (09-28 SweepSim.cs 에서 나눔)

    public enum Att { None, FuelPod, Pouch, Beacon, Magnet, Det, Ice, Cable, Armor, BBox, Tag, Gold, Rock }

    public class Junk
    {
        public int id, k, hp, max, sp = -1;                                   // sp = 종 (모습 · 등급) — SweepSim.Spc
        public Att att;
        public double a, rr, ws, x, y, vx, vy, capT, fade, hit, rot, vr, tr, frz;   // frz = 얼어 있는 시간 (냉동 빔)
        public int mk, gm;                                                     // 🔫 11-08 표적 낙인(사격 번호) · 회수 표식
        public bool free, dead, convoy, bounty, pulled;   // pulled = 🧲 자석 선체로 한 번 끌려옴   // bounty = 🎯 현상금 표 (10-20)
        public Junk link1, link2;
        public int sig, grp; public double sigCd;                               // 🪐 행성 특성 (SweepTraits.cs) — 특성 번호 · 무리 · 광석 흘리기 간격
    }

    [Serializable]
    public class NewsItem { public string id, kind, head, body; public int run, company; public bool read; }

    [Serializable]
    public class PastCompany { public int company, bill, runs; public double minutes; public bool won; }

    [Serializable]
    public class Milestone { public string key; public double minutes; public int company, run; }   // 📍 11-09 진행 기록 — 처음 한 번 (총 플레이 분 · 몇 대 회사 · 몇 판째)

    [Serializable]
    public class LoanRec { public int kind, run; public double amt; }   // kind 0 대출 · 1 판 수입에서 자동 상환 · 2 직접 상환

    [Serializable]
    public class LottoTicket { public int a, b, c, round; public double price; }   // 🎱 궤도 로또 한 장

    [Serializable]
    public class SweepState
    {
        public int gearV, gearNextId = 1, gearSeed, gearDraws, gearNoRare, gearNoHero, gearNoLegend, gearDropMiss, gearChoiceAt = -1;
        public int[] gearEquipped = { 0, 0, 0, 0, 0, 0, 0, 0, 0 };
        public int[] gearFusionFails = new int[3];
        public List<GearItem> gear = new List<GearItem>();
        public List<GearItem> gearInbox = new List<GearItem>();
        public List<GearItem> gearChoices = new List<GearItem>();
        public List<GearItem> gearDrops = new List<GearItem>();
        public bool gearMerchantUsed;
        public int gearReforgeId, gearReforgeLine;
        public double gearReforgeValue;
        public double[] expeditionWork;
        public int expeditionVersion;
        public int voyageVersion, voyageArrivalMask; public bool voyageComplete;
        public int regionalRecoveryVersion, regionalRecoveryMask;
        public bool[] partOwned;
        public int[] partTune;
        public int materials, salvageTickets;
        public List<EconomyEntry> economy = new List<EconomyEntry>();
        public int economySeq;
        public int version = 22;
        public int weapon, weapon2 = -1, keys, front1 = -1, front2 = -1, frontPick = -1;       // ★ 1면 조작 — 고를 기사 둘                               // ⚔ 무기 · 보조 무기 · 🔑 열쇠
        public int[] parts = { -1, -1, -1, -1, -1 };                           // 🔩 부품 칸 다섯
        public List<int> shop = new List<int>();
        public List<int> offer = new List<int>(); public bool merchant, gateStage;   // 🎁 10-10 스테이지 보상(고를 부품 셋) · 떠돌이 상인이 와 있나 · 이번 스테이지에 관문을 깼나
        public int shopSale = -1, nFuel, nDmg, nVal; public bool freeRoll = true;
        public bool merchantDue; public int merchantStay, nGate, nVolley, shopDone, shopV = 1; public double shopGateLeft = -1;   // 🧳 11-15 가게 개선 — 다음 판 끝에 상인 도착 · 남은 정비 화면 수 · 보급(관문 폭약 % · 전탄 축전지) · 산 칸(비트) · 가게 판(0 = 옛 저장 → ShopMigrate) · 지난 판 최전선 관문 남은 체력
        public double runAvg; public int rolls;
        public int gateFails;   // 11-18 E 최전선 관문을 못 깬 판 수 (관문 균열 · SweepSim.Weapons.cs 판 끝)
        public double gateFrac = 1, gateMax, dmgAvg; public int gateNext, gateLines, gateDown, gateDownAt = -1;   // 👾 gateDown = 관문 셋 중 깬 것(비트) · gateDownAt = 그 기록의 관문 순위   // 👾 gateLines = HP 바 줄 수 (관문이 뜰 때 정함)   // gateMax = 이 관문 체력(처음 뜰 때 정한다) · dmgAvg = 판당 준 피해 평균                           // 🛰 관문 — 남은 체력(판을 넘어 남는다) · 부순 판이 끝나면 열 행성 (09-26)                                   // 💰 최근 판당 수입(가게 값 기준) · 이번 판 새로고침 횟수 (09-26)
        public bool genPick;                                                   // 🌳 11-10 강화 방향에서 보조 무기를 고름 (주포는 t_main 을 산 것)
        public int gateBalanceVersion;
        public int billV = 1;                                                  // 🧾 11-19 할부 판 — 0 = 옛 저장(청구서 15장 · SweepGame 이 저장 글에 없으면 0으로) → SweepSim.BillsMigrate
        public int planetV = 1;                                                // 🪐 11-14 행성 15 판 — 0 = 옛 저장(행성 12 · 청구서 12 · SweepGame 이 저장 글에 없으면 0으로) → SweepSim.PlanetsMigrate
        public int balV = 2;                                                   // 🪨 11-15 밸런스 판 — 0 = 1차(5f0ed78) 전 저장 (SweepGame 이 저장 글에 없으면 0으로) → SweepSim.BalMigrate (11-15 3차 1 → 2)
        public int mapV = 1;                                                   // 🗺 11-13 맵 크기 판 — 0 = 옛 저장(궤도 확장 단계를 새 단계로 옮김 · SweepGame 이 저장 글에 없으면 0으로)
        public int gateLinesV;                                                 // 👾 11-10 줄 수 셈법 판 — 3 = 줄 하나 주포 세 방 (옛 저장은 다시 셈)
        public int layout;                                               // 칸 배치 판 — 2 = 새 칸 12개가 맨 뒤 (09-25). 0 이면 옮겨 준다   // 🔩 가게 v2 — 오늘의 반값 칸 · 판마다 공짜 새로고침 · 🧃 소모품(다음 판)                             // 가게 진열 (Parts.Key = 열쇠)                                                   // ⚔ 장착한 무기 (0 집게 빔 · 1 레이저 · 2 번개)
        public double cash, billAmount = -1, creditPending, startedAt, debt;   // debt = 갚아야 할 빚 (대출 × 배수)
        public int runs, orbit, bill, billDue = 5, overRuns, contract = -1, loanN;
        public double endBill; public int endDue, endD0; public bool endFail, endWaive;   // endWaive = 🕳 심연 관문 완파 — 다음 유지비 한 번 면제 (쌓이지 않음)   // ∞ 11-08 무한 궤도 유지비 — 기준 금액 · 남은 판 · 시작 층 · 못 냄
        public bool sdOn; public int sdStock, sdLev = 2, sdLast, sdSide = 1; public bool sdCatch; public double sdP0, sdStake, sdSpeed = 1, sdLastPay, sdClock, sdCandleT; public int sdCandles;   // 🎰 11-07 숏다운 — 걸려 있는 동안 (저장돼서 껐다 켜도 이어짐)   // loanN = 이 회사에서 받은 대출 횟수 (11-07 회사마다 3번)
        public bool overdue, rerolled;
        public bool hired;                                               // ✍ 할부 계약서에 서명했나 — 사은품 주식 (회사마다 · 10-02)
        public int[] lv = new int[SweepSim.NodeCount];
        public int spare;                                                // ◇ 11-09 예비 포신 형태 (2 작살 … 6 분열 · 0 아직) — 회사마다
        public int planets = 1;                                          // 연 행성 (비트) — 지구는 늘
        public bool inRun;                                               // 출동 중에 저장됐나 — 켤 때 그 판을 끝난 것으로 친다 (10-31 끄면 벌이만 남고 기한이 안 줄었다)
        public int[] startUp;                                          // 🛠 이 회사에 이미 준 시작 강화 단계 — 돈 · 열쇠 · 기한 (10-31 파산 직후 산 강화를 바로 주려고)
        public MarketState market;                                       // 📈 궤도 증권 — 회사마다 (파산하면 새 장)
        public int scratchRun = -1, scratchN, scratchFree;               // 🎟 즉석 복권 — 이번 판에 산 장수(값이 오른다) · 공짜로 쓴 장수 (10-06)
        public int freeTix;                                              // 🎟 공짜 표 (황금 잔해 · 복권 묶음 — 출동해도 남는다 · 09-27)
        public List<LottoTicket> lotto = new List<LottoTicket>();        // 🎱 궤도 로또 — 이번 회 내 표
        public int lottoRound = 1, lottoDrawAt = 3;                      // 다음 추첨 = 출동 번호
        public int[] lottoLast; public int lottoLastRound, lottoLastHit; public double lottoLastWin;
        public List<LoanRec> loanLog = new List<LoanRec>();          // 대출 창에 보이는 내역 (최근 30개)
        public List<double> runEarn = new List<double>();                 // 최근 출동 벌이 (조종실 브라운관 막대 · 6개)
        public double lastClaw, lastDrone, lastBlast; public int lastBroke = -1, lastChain, lastContract;   // 조종실 출동 보고 — 껐다 켜도 남게 (lastContract 0 없음 · 1 성공 · 2 실패)
    }

    [Serializable]
    public class SweepMeta
    {
        public double credit, broken, playSeconds;
        public int[] career = new int[SweepSim.CareerCount];              // 옛 경력 (09-26 영구 강화로 바꿨다 — 불러올 때 신용으로 돌려준다)
        public int[] up = new int[SweepSim.UpCount];                      // 🛠 격납고 영구 강화 (09-26 사장님 「뱀서처럼」)
        public int ship, shipsOwned = 1;                                   // 🚀 고른 청소선 · 가진 배 (비트)
        public int company = 1, bankrupt, loans, bestChain, bestPack, totalRuns, scoops;
        public int abyssN, abyssDown;                                          // 🕳 11-10 심연 관문 — 깬 세트 수 · 지금 세트에서 깬 관문(비트 · 못 깨면 다음 5층으로 이어짐)
        public int legend, depth, bestDepth; public bool endless;          // ★ 전설 경력(청산마다) · ∞ 무한 궤도 층 (09-24 사장님 12 · 26번)
        public double bestAuc;                                           // 고철 경매 최고 배수
        public List<string> perm = new List<string>();                    // 🔑 ◆ 핵심 칸 — 파산해도 남는다 (09-24 사장님 「열쇠가 떡벽」 → 파산하면 강해진다)
        public bool won, careerOpen, cleanReady;
        public List<NewsItem> news = new List<NewsItem>();
        public List<string> flags = new List<string>();
        public List<PastCompany> history = new List<PastCompany>();
        public List<Milestone> milestones = new List<Milestone>();     // 📍 11-09 진행 기록 (GPT 제안 · 사장님 「전부」) — 신규 플레이 테스트용 · milestones.tsv
    }

    public class Blast { public double x, y, t, R, dk, mul = 1, life; public bool w, red, det; public int gen; public int wid = -1; }
    public class Drone { public double a, cd, x, y; }
    public class Missile { public double x, y, vx, vy, life, age, mul = 1; public Junk tg; public bool spare; }   // ◇ spare = 예비 포신이 쏜 것   // 🚀 미사일선 (09-27)
    public class Orb { public double x, y, tx, ty, vx, vy, t, zap, mul = 1; public bool there, spare; }   // ◇ spare = 예비 포신이 쏜 것   // ⚡ 전격선 구체 (09-27)
    public class Pod { public int kind; public double t, x, y, a, rr; public bool up, got; }     // 지구 보급 — kind 0 연료 · 1 폭탄

    public class SweepRun
    {
        public int towCollected;
        public double towValue;
        public double awkBudget = .15, awkBudgetAt;
        public int startOrbit, startBill, startShip, awakenCount, affordableStart, affordableEnd;
        public int legNext = -1, passDown, reachRank; public double legT, frontAt = -1;   // 🚀 11-13 항해 — 다음 행성으로 가는 중(legNext · 남은 이동 시간) · 지나온 관문 셋 기록 · 이번 판 가장 먼 행성 순위
        public readonly int[] lgBroke = new int[SweepSim.PlanetCount]; public readonly double[] lgWork = new double[SweepSim.PlanetCount]; public readonly int[] lgChain = new int[SweepSim.PlanetCount];   // 행성별 이번 판 부순 수 · 인양 작업량 · 최고 연쇄
        public double cheapestStart, cheapestEnd, gateStartHp, gateEndHp, fuelRecovered;
        public readonly double[] fuelBy = new double[3]; // drops / supply capsules / heat

        public double emT = 4, emLeft, emX, emY, emA, emHold, emDoneT = -1; public int emFuelN, emCall = -1; public bool emSaid;   // emFuelN = 이번 판 호출 수 · emCall = 기다리는 호출 사건   // 🎯 11-10 앞쪽 행성 표식 (SweepEarlyMarks.cs)
        public double knotDoneT = -1, calDoneT = -1;                         // 🎯 표식 성공 시각 (화면 연출)
        public double knotT, knotLeft, knotX, knotY, knotBoostT, revT, revWarn, revLeft, calT, calLeft, calX, calY, calHold, mainBoostT; public bool volleyBoost;   // 🪐 11-10 후반 특성 — 매듭 · 압력 반전 · 교정
        public bool abyss;                                               // 🕳 이번 판이 심연 관문 판 (무한 궤도 5층마다)
        public bool gensUp; public int genAlive, breaches; public double genT = -1, genZap, breachT;   // 👾 보호막 생성기 — 깔았나 · 산 수 · 해제 횟수 · 재생성 · 번개 · 해제 남은 시간
        public bool sosUsed;                                             // ◆ 비상 보급로 — 이번 판에 불렀나
        public int spareN;                                               // ◇ 예비 포신 — 주 무기 발 수 (네 발마다)
        public readonly double[] chan = new double[9], chanNext = new double[9], chanX = new double[9], chanY = new double[9];   // 이어서 쏘는 확률 효과 · 그 무기의 목표
        public readonly double[] dmgBy = new double[SweepSim.DmgCatN];     // 📊 이번 판 피해 — 곳별 (결과 화면 원그래프 · 09-27)
        public double vx, vy; public bool vAim; public Junk markJ;          // 🖱 11-13 손 조작 — 전탄 착탄 자리(vAim = 사람이 고름) · 표식 붙은 잔해 (SweepSim.Manual.cs)
        public double volley, volleyT, volleyNext; public int consDmg, consVal, consGate;   // 🧃 이번 판 소모품 (consGate = 관문 피해 +%)                          // 🚀 전탄 발사 게이지 · 퍼붓는 중
        public double shipA = -1.57, heat = 1, next2, idleT, rockT = -1, fenceT, magHole, magX, magY; public int vacAmmo; public readonly List<Blast> mines = new List<Blast>(); public bool twin, lazyDone, tourDone; public int insiderN, meteorAt = 80, meteors, weaponKills, goldN;                            // 청소선 — 궤도 바깥에서 조준 방향으로 따라온다 · 레이저 열
        public double holeGrindT;   // 🌀 11-15 2차 블랙홀 갈림 간격
        public double hx, hy, holeCd, clickCd, fuelGot, refill, fuel, max, t, next = 0.3, endT, rushT, rushX, rushY, chainT, holdT, ax = 480, ay = 310, refillT;
        public double lzCharge, lzBeam, lzTick, lzProc, lzHeat = 1, lzShot, lzMelt; public Junk lzTarget; // 집속 광선의 열과 고정 표적
        public double awkG, gateHitT = -9, heatGot, lzAwkT, lzLinger, lzLTick; public int twinN, gateStack;   // 🔫 11-08 각성 게이지 · 관문 공략 · 잔열 회수 · 레이저 각성 · 잔광                       // 🔴 11-05 레이저선 — 충전(0~1) · 남은 빔 · 다음 태우기 · 다음 보조 무기
        public double ev1T = -1, ev2T = -1, ev3T = -1, ev4T = -1, stormT, stormX = -1; public int ev1 = -1, ev2 = -1, ev3 = -1, ev4 = -1, stormLeft; public bool ev1Warn, ev2Warn, ev3Warn, ev4Warn, collector;
        public int shots, maxShots, chain, chainBest, packBest, broke, tier, idc;
        public int presses; public double heldT, gateT, gateAimT;              // 🖱 09-29 사장님 손 기록 — 누른 횟수 · 누르고 있던 초 · 관문이 떠 있던 초 · 관문을 노린 초 (봇이 따라 한다)
        public bool over, holding, clean;
        public double earnClaw, earnDrone, earnBlast, cut, toBill, bonus, interest;
        public int cVault, cFuel, cChip, cSat, cTank, cBig, cTag;
        public int cleanKills, cleanGoal = 1; public double dmgDone, lastShot = -9;
        public int tapCombo; public double lastPress = -9, spin;
        public Junk bountyJ; public double bountyT, recycleGot; public bool bountyDone, ignite, brinkSaid; public int igniteK = -1, igniteN, manualHoles, diceUp = -1, diceDown = -1; public bool revived;   // 🆕 10-20 새 스킬 — 현상금 · 연쇄 점화 · 연료 재활용 · 벼랑 끝 · 수동 블랙홀   // 🔥 spin = 예열 포신 — 누르고 있던 초 (떼면 식음)
        public double chainBank, chainX = 480, chainY = 300;                     // 💰 연쇄 보너스 — 연쇄 동안 모았다가 끝날 때 한꺼번에 (09-27)                   // ★ 연타 장인 (09-27) — 0.3초 안에 다시 누른 수
        public readonly List<Junk> junk = new List<Junk>();
        public readonly List<Junk> packed = new List<Junk>();
        public readonly List<Blast> pend = new List<Blast>();
        public readonly List<Holo> holos = new List<Holo>();                // 🛰 홀로 포대 (11-05)
        public readonly List<Drone> drones = new List<Drone>();
        public readonly List<Pod> pods = new List<Pod>();
        public readonly List<Orb> orbs = new List<Orb>();                        // ⚡ 전격선 구체
        public readonly List<Missile> missiles = new List<Missile>();            // 🚀 미사일선
        public double sigT, spotA, gustT, gustA, gustLeft; public bool roverUp; public int grpId, spotEaten; public Junk comet;   // 🪐 행성 특성
        public readonly List<SigKill> sigKills = new List<SigKill>();
        public double Earned => earnClaw + earnDrone + earnBlast;
    }

    public enum SwEv { Supply, SupplyGet, Strike, Broke, Coin, Pop, Beam, Ring, Blast, Tier, Crit, Collapse, Warn, EventGo, Collector, Shatter, Release, RunEnd, BillPaid, Overdue, Bankrupt, News, Won, SkillReady, NodeBought, Laser, Bolt, Meteor, Tourist, Vac, Shell, Rail , Proc, Act, Volley, TraitFx, ChainPay, EvWarn, EvAt, Mark, Orb, Whip, Holo, GateDie, Leg, Worm, Stop, Nova }   // 🌌 11-18 특수 무기 (SweepSim.Strange.cs)

    public struct SwEvent
    {
        public SwEv kind;
        public int ship;                                                 // ◇ 11-09 예비 포신이 쏜 것이면 그 형태 (연출용 · 0 이면 지금 주포)
        public double x, y, x2, y2, v;
        public int k;
        public string text;
    }

    public enum NodeSt { Hidden, Locked, Poor, Can, Max }

}
