using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 🧩 규칙에서 쓰는 데이터 모양 — 잔해 · 저장(회사 · 경력) · 한 판 · 사건 (09-28 SweepSim.cs 에서 나눔)

    public enum Att { None, FuelPod, Pouch, Beacon, Magnet, Det, Ice, Cable, Armor, BBox, Gold, Rock }

    public class Junk
    {
        public int id, k, hp, max, sp = -1;                                   // sp = 종 (모습 · 등급) — SweepSim.Spc
        [NonSerialized] public bool solarHeated; // Paid once on destruction, even after repeated pulses.
        public bool charged;
        [NonSerialized] public double chargeLightUntil; // Temporarily attached to Neptune's electrical chain.
        public bool bossProjectile,bossClone,bossRelay; public double bossProjectileRadius,bossCloneRadius,bossRelayRadius;
        public bool BossConstruct => bossProjectile||bossClone||bossRelay;
        public Att att;
        public int p53AliveBefore;
        public double speed, p53MarkAt; public bool speedKnown;
        public double trailNext, netNext, armorOpenUntil, markUntil, markX, markY; public int armorHits, wedgeHits; public int patrolCycle = -1;   // 임시값
        public double a, rr, ws, x, y, vx, vy, capT, fade, hit, rot, vr, tr, frz;   // frz = 얼어 있는 시간 (냉동 빔)
        public bool free, dead, cargoCache, fuelDrop, mainHit, resonating; public double beamHitAt = -9, laserHitAt = -9;   // 임시값
        public Junk link1, link2;
        public int sig, grp, orePaid; public double sigCd; public bool sigQueued, spotHeld;                               // 🪐 행성 특성 (SweepTraits.cs) — 특성 번호 · 무리 · 광석 흘리기 간격
    }

    [Serializable]
    public class NewsItem { public string id, kind, head, body; public int run, company; public bool read; }

    [Serializable]
    public class PastCompany { public int company, reached, runs, broke, chain; public double minutes, earned; public bool won; }

    [Serializable]
    public class SweepState
    {
        public const int CurrentVersion = 56;
        public int version = CurrentVersion;
        public double[] skillPaid;
        public int skillLedgerVersion;
        public int gateRuns = SweepSim.GateRunsFirst, gateWait = SweepSim.GateWaitN, main = -1; public bool dead;
        // One-based boss ID. Keep the last opponent between checkpoints to avoid repeats.
        public int endlessBoss;
        public int endlessLook; // Zero selects Möbius, otherwise one plus a campaign planet ID.
        public bool endlessRetired; // Voluntary settlement is not a game over.
        // Kept with the result so reopening the report never grants its reward twice.
        public bool tapesSettled;
        public int tapeReward;
        public double earnedAll; public int brokeAll, chainAll;                     // 📺 12-04 이번 번호 결산 (번 돈 · 치운 잔해 · 최고 연쇄)
        public int weapon, weapon2 = -1;                               // ⚔ 무기 · 보조 무기 · 🔑 열쇠
        public int[] parts = { -1, -1, -1, -1, -1 };                           // 🔩 부품 칸 다섯
        public List<int> shop = new List<int>();
        public int shopSale = -1, nFuel, nDmg, nVal; public bool freeRoll = true;
        public double runAvg; public int rolls;
        public double gateFrac = 1, gateMax, dmgAvg; public int gateNext, gateLines, gateLinesV;   // 👾 gateLines = HP 바 줄 수 (관문이 뜰 때 정함) · gateLinesV = 줄 수 셈법 판 (3 = 줄 하나 주포 세 방 · 옛 저장은 다시 셈)   // gateMax = 이 관문 체력(처음 뜰 때 정한다) · dmgAvg = 판당 준 피해 평균                           // 🛰 관문 — 남은 체력(판을 넘어 남는다) · 부순 판이 끝나면 열 행성 (09-26)                                   // 💰 최근 판당 수입(가게 값 기준) · 이번 판 새로고침 횟수 (09-26)
        public int layout;                                               // 칸 배치 판 — 2 = 새 칸 12개가 맨 뒤 (09-25). 0 이면 옮겨 준다   // 🔩 가게 v2 — 오늘의 반값 칸 · 판마다 공짜 새로고침 · 🧃 소모품(다음 판)                             // 가게 진열 (Parts.Key = 열쇠)                                                   // ⚔ 장착한 무기 (0 집게 빔 · 1 레이저 · 2 번개)
        public double cash, startedAt, savedShellBudget;
        public int gateNailHits, gateNailUses;
        public double gateShellUsed, gateCutUsed;
        public int runs, orbit, contract = -1;
        public bool rerolled;
        public bool treeIntro;
        public string pendingRadio;
        public int[] lv = new int[SweepSim.NodeCount];
        public int planets = 1;                                          // 연 행성 (비트) — 지구는 늘
        public List<double> runEarn = new List<double>();                 // 최근 출동 벌이 (조종실 브라운관 막대 · 6개)
        public double lastClaw, lastDrone, lastBlast; public int lastBroke = -1, lastChain, lastContract;   // 조종실 출동 보고 — 껐다 켜도 남게 (lastContract 0 없음 · 1 성공 · 2 실패)
    }

    [Serializable]
    public class SweepMeta
    {
        public double playSeconds, broken;
        public long keepsakes, wornKeepsakes, freshKeepsakes;
        public int earnedTapes, spentTapes; // Shop currency. "tapes" below counts archived broadcasts.
        public int clone = 1, bestZone, tapes, lastFail = -1, bestChain, bestPack, totalRuns, scoops;
        public int legend, depth, bestDepth; public bool endless;          // ★ 전설 경력(청산마다) · ∞ 무한 궤도 층 (09-24 사장님 12 · 26번)
        public double bestAuc;                                           // 고철 경매 최고 배수
        public bool won, cleanReady;
        // Zero/false also describes an old save. Never retroactively interrupt a finished game.
        public int seasonStart = 1, diaryPage;
        public int pendingEpisode; // gate rank + 1
        public bool awaitingSignOff;
        public List<NewsItem> news = new List<NewsItem>();
        public List<string> flags = new List<string>();
        public List<PastCompany> history = new List<PastCompany>();
    }

    // Visual role travels with the delayed hit. Several fragments may share a target.
    public enum ClusterPart : byte { None, Shell, Shard, Splinter }
    public class Blast { public double launchX, launchY; public TeslaCast tesla; public ClusterPart cluster; public Junk attached; public double stickTime,chainDelay=-1; public bool laserSweep; public double powerScale = 1; public bool orbAfter; public double x, y, t, R, dk; public bool w, red, awake, after, beamEcho, p5Charge; public int gen; public int wid = -1; }   // wid = 피해를 세어 줄 곳 (DmgCat) — 기뢰 · 분열탄처럼 늦게 터져도 제 무기로     // w = 무기가 낸 폭발 (이것만 또 번진다 — 09-24 사장님 「연쇄 반응도 무기 특성으로」)
    public class Drone { public double lastShot = -1; public Junk branchTarget; public double a, cd, x, y, gateAttackUntil; public bool merged; }
    public class NovaStar { public double x, y, t, eatR, radius; public int eaten, lane; public double vx, vy, combTime; }
    public class P5Line { public double x, y, x2, y2, until, next; public int damage, source; public bool grid; public readonly HashSet<Junk> hit = new HashSet<Junk>(); }   // 임시값
    public class Missile { public double x, y, vx, vy, life, mul = 1, aimX, aimY; public Junk tg; public bool smite, manualLock, awakened; }   // 🚀 미사일선 (09-27) · mul = 각성 한 방 배수
    // Visual state captured at launch. Normal and awakened orbs can coexist.
    public enum TeslaCast : byte { None, Upgraded, Awakened }
    public class Orb { public double launchX, launchY; public TeslaCast tesla; public double x, y, tx, ty, vx, vy, t, zap, mul = 1; public bool there; public int gridCell = int.MinValue; }   // 보조 전격 구체
    public class Pod { public int kind; public double t, x, y, a, rr; public bool up, got; }     // 지구 보급 — kind 0 연료 · 1 폭탄

    // The same strike record drives both the simulation and the on-screen spear.
    public sealed class FrostLance
    {
        public Junk target;
        public int damage, slot;
        public double started, arrival, x, y;
        public bool landed;
    }

    public class SweepRun
    {
        // Settlement-only presentation. Never restored on retry or save load.
        public int clearedFloor;
        public bool newFloorRecord;
        public bool FloorMilestone => clearedFloor == 50 || clearedFloor == 100;
        public readonly double[] chan = new double[9], chanNext = new double[9], chanX = new double[9], chanY = new double[9];   // 이어서 쏘는 확률 효과 · 그 무기의 목표
        public readonly double[] dmgBy = new double[SweepSim.DmgCatN];     // 📊 이번 판 피해 — 곳별 (결과 화면 원그래프 · 09-27)
        public double volley, volleyT, volleyNext; public int consDmg, consVal;   // 🧃 이번 판 소모품                          // 🚀 전탄 발사 게이지 · 퍼붓는 중
        public double shipA = -1.57, heat = 1, next2, idleT, rockT = -1, fenceT; public int vacAmmo; public readonly List<Blast> mines = new List<Blast>(); public bool bhRepeat, lazyDone; public int meteorAt = 80, meteors, weaponKills;                            // 청소선 — 궤도 바깥에서 조준 방향으로 따라온다 · 레이저 열
        public double hx, hy, holeCd, clickCd, fuelGot, refill, fuel, max, t, next = 0.3, endT, formT = 9, rushT, rushX, rushY, chainT, holdT, ax = 480, ay = 310, refillT;
        public int pullCaptured, pullCrossed, pullOverflow, suckKills; public int patrolCycle = -1, patrolHits;   // 임시값
        public double lensFxNext, armorEventAt, prisonUntil, shellUntil, heatNext, heatUntil, heatDamage, suckNext, verticalUntil, comboAt, highlightUntil, audience; public int comboKills, chargeKills, blastKills; public readonly Dictionary<int, int> gridVisits = new Dictionary<int, int>(); public bool p5LinkBusy, p5IceBusy, p5BlastActive, previousWeakOpen; public readonly List<P5Line> p5Lines = new List<P5Line>(); public readonly List<Junk> falling = new List<Junk>();   // 임시값
        public double aimStill, oldAx = 480, oldAy = 310, trailX, trailY, trailT, aimDirX = 1, aimDirY;
        public double awkG;                                                     // ✨ 각성 게이지 (11-08 원본)
        public double ev1T = -1, ev2T = -1, stormT; public int ev1 = -1, ev2 = -1, stormLeft; public bool ev1Warn, ev2Warn;
        public bool holeTriggered; // First successful black-hole activation this run.
        public int shots, maxShots, chain, chainBest, packBest, broke, tier, idc, mainHits;
        public bool collapseRepeat; public double beamCurtainT;
        public Junk spotTarget;
        public int presses; public double heldT, gateT, gateAimT;              // 🖱 09-29 사장님 손 기록 — 누른 횟수 · 누르고 있던 초 · 관문이 떠 있던 초 · 관문을 노린 초 (봇이 따라 한다)
        public bool over, holding, clean, contractOk;
        public double earnClaw, earnDrone, earnBlast, bonus, interest;
        public string contractText; public int contractProg, contractTarget;     // 지난 판 의뢰 — 결산에 성공/실패를 보여 준다
        public int cVault, cFuel, cChip, cSat, cTank, cBig, cTag;
        public double dmgDone, gateDmgDone, lastShot = -9; // 시험용 관문 피해 누적
        public int tapCombo; public double lastPress = -9, spin; public bool brinkSaid;
        public double chainBank, chainX = 480, chainY = 300; // Display tally of the chain bonus already paid on each hit.
        public int chainBankPeak; // Opening a black hole can reset chain before the tally is shown.
        // Hits can append debris, but removals happen only after combat in Tick.
        // Each nested attack keeps its own upper bound and never hits its own spawns.
        internal struct AttackTargets
        {
            readonly List<Junk> source;
            readonly int count;
            int index;

            internal AttackTargets(List<Junk> source)
            {
                this.source = source;
                count = source.Count;
                index = -1;
            }
            public AttackTargets GetEnumerator() => this;
            public bool MoveNext() => ++index < count;
            public Junk Current => source[index];
        }
        internal AttackTargets CurrentTargets => new AttackTargets(junk);

        System.Predicate<Junk> spent;
        internal void RemoveSpentDebris()
        {
            if (spent == null) spent = d => d.dead && !packed.Contains(d);
            junk.RemoveAll(spent);
        }

        public readonly List<Junk> junk = new List<Junk>();
        public readonly List<Junk> packed = new List<Junk>();
        public readonly List<Blast> pend = new List<Blast>();
        public readonly List<FrostLance> frostLances = new List<FrostLance>(6);
        public readonly List<Drone> drones = new List<Drone>();
        public readonly SweepSim.GravityEvolution gravity = new SweepSim.GravityEvolution();
        public readonly SweepSim.NovaEvolution stellar = new SweepSim.NovaEvolution();
        public readonly List<NovaStar> novas = new List<NovaStar>(); public double novaCd = 12;
        public readonly List<Pod> pods = new List<Pod>();
        public double teslaReadyAt, stormReadyAt;
        public readonly List<Orb> orbs = new List<Orb>();                        // 보조 전격 구체
        public readonly List<Missile> missiles = new List<Missile>();            // 🚀 미사일선
        public double spotRewardAt; public int spotCount;
        public readonly List<FlightHazard> hazards = new List<FlightHazard>(4);
        public double hazardLoss, hazardHitAt = -10;
        public int hazardWaves;
        public double sigT, spotA; public bool roverUp; public int grpId, spotEaten;   // 🪐 행성 특성
        public readonly List<SigKill> sigKills = new List<SigKill>();
        public int launchOrbit;
        public readonly List<Junk> crackedCaches = new List<Junk>();
        public Junk launchGate;
        public Junk unstable, linkedThreat;
        public double disturbanceAt=10, deadline, warningLength, weatherEnd=-5, weatherFuel;
        public int weatherCount;
        public bool eitherTarget, weatherStopped;
        public bool WarningActive => unstable!=null && !over;
        public bool WeatherResultVisible => !over && !WarningActive && weatherEnd>=0 && t>=weatherEnd && t-weatherEnd<1.55;
        public bool WeatherHit => WeatherResultVisible && !weatherStopped && weatherFuel<0;
        public Junk ThreatTarget => unstable!=null && !unstable.dead ? unstable : linkedThreat;
        public double autoSeconds, lostToHazards, lostToBoss;
        public double launchCash, payout, firstGrant, refitGrant, armorSalvage;
        public double Earned => earnClaw + earnDrone + earnBlast;
    }

    public enum SwEv { Supply, SupplyGet, Strike, Broke, Coin, Pop, Beam, Ring, Blast, Tier, Crit, Collapse, Warn, EventGo, Shatter, Release, RunEnd, News, Won, SkillReady, NodeBought, Laser, Bolt, Meteor, Vac, Shell, Rail , Proc, Act, Volley, TraitFx, ChainPay, Orb, Awake, GateFx, Nova, GameOver, Record, ForkChosen, BeamEcho, BeamCurtain, HoleCore, WeaponB, Eclipse, WeakHit, WeakMove, P5Burst, P5Cash, P5Mark, P5Combo, P5Highlight, P5Edge, P53Donation, P53Sector, TrailHit, VerticalSweep, PierceTrace, ReflectedLaser, TargetMark, LinkedPulse, ChainBloom, OrbAfter, LaserContact, HazardAlert, HazardImpact, HazardBreak, HazardPulse, SideShot, Weather }

    public struct SwEvent
    {
        public ClusterPart cluster;
        public TeslaCast tesla;
        public Orb zapEmitter; // The fading end of a bolt can follow the orb after its hit.
        public bool clusterAwake;
        public int shot; // Presentation only: 1 extra shot, 2 twin barrel.
        public SwEv kind;
        public double x, y, x2, y2, v;
        public int k;
        public string text;
    }

    public enum NodeSt { Hidden, Locked, Poor, Can, Max }

}
