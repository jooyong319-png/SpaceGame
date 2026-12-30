using System;
using System.Collections.Generic;
using System.Linq;

namespace SalvageRun.Orbit.Sim
{
    // 🔴 rev17 「궤도 청소부」 규칙 전부 (2026-09-23). 정본 = wiki/rev17-detail.md. UnityEngine 을 안 쓴다 — tools/pacing 봇이 그대로 컴파일한다.
    //    도구 셋: 집게(커서에 대면 저절로 친다) · 드론(알아서 줍는다) · 블랙홀 폭탄(누르면 모으고 떼면 터진다)
    //    흐름: 출동 → 결산 → 정비소(트리 24칸) → 청구서 8장 → 파산 → 빚 청산 → 청산 출동
    //    좌표는 시안과 같은 960×600 「화면 점」 — 지구 (480,310), 궤도는 세로로 0.6 눌린 타원.

    public sealed partial class SweepSim
    {
        public const double EX = 480, EY = 310, Tilt = 0.6;
        public const int GateRunsFirst = 2, GateRunsN = 2, GateWaitN = 3;   // 🛰 12-05 사장님 「2판 동안 보스 잡기 · 못 잡으면 게임 오버」
        public double RecordBonus => M.bestZone > Frontier ? 0.30 - 0.20 * Frontier / Math.Max(1, M.bestZone) : 0;   // 임시값
        public static readonly int[] MainUnlockZone = { 0, 2, 5 };   // 임시값: 주포 해금 = 기록(가장 먼 행성 순위) · 빔 처음부터 · 미사일 화성 · 작살 토성 (사장님 12-04)
        public bool MainOpen(int i) => i >= 0 && i < Ships.Length && M.bestZone >= MainUnlockZone[i];
        public bool PickMain(int i) { if (S.main >= 0 || !MainOpen(i)) return false; S.main = i; return true; }
        public void NextClone()
        {
            // A successful cleaner was already archived in FinishCleanup.
            if (!M.won && !M.endless)
            {
                M.history.Add(new PastCompany { company = M.clone, reached = Frontier, runs = S.runs, minutes = (M.playSeconds - S.startedAt) / 60, broke = S.brokeAll, chain = S.chainAll, earned = S.earnedAll });
                M.lastFail = Frontier;
            }
            if (M.won || M.endless) DockStory.NewSeason(M);
            M.endless = false;
            M.depth = 0;
            M.tapes++; M.clone++;
            CompletedRun = null;
            S = new SweepState { startedAt = M.playSeconds, layout = 2 };
            InitializeSkillPayments(S.version);
            CheckKeepsakes();
            Preview();
        }

        public SweepState S;
        public SweepMeta M;
        public SweepRun R = new SweepRun { over = true };
        public readonly Queue<SwEvent> Events = new Queue<SwEvent>();
        Random rng;
        readonly Random p53Random;
        public static double Econ = 0.096;             // 봇 · 시험용 값 배율
        public static double RefillRate = 0.5;     // 1초에 목표 수의 절반씩 스며든다 — 초반엔 도구가, 후반엔 이 속도가 천장

        static SweepSim()
        {
            for (int i = 0; i < Nodes.Length; i++) NodeIx[Nodes[i].id] = i;
            AutoPilotStat = NodeIx["auto_pilot"];
            ConfigureEarlySkills();
            ConfigureExpandedSkills();
            ConfigureRouteBranches();
            // The catalog is final here. Check retirement once, but always read live save levels.
            retiredByNode = new bool[Nodes.Length];
            for (int i = 0; i < Nodes.Length; i++)
            {
                string id = Nodes[i].id;
                retiredByNode[i] = id.EndsWith("_weak", StringComparison.Ordinal) || RetiredIds.Contains(id);
            }
            IndexRoutes();
            ApplyPlanetChains();
        }

        public SweepSim(SweepState s = null, SweepMeta m = null, int seed = 0)
        {
            rng = seed == 0 ? new Random() : new Random(seed);
            p53Random = new Random(seed ^ 5353);
            M = s != null && s.version < 35 ? new SweepMeta() : m ?? new SweepMeta();
            if (s == null || s.version < 35) { S = new SweepState(); S.startedAt = M.playSeconds; }   // 새 회사에서만 첫 트리 연출 대기 · 옛 저장의 누락 필드는 false
            else S = s;
            int savedVersion = S.version;
            S.version = SweepState.CurrentVersion;
            S.layout = 2;
            if (S.lv == null) S.lv = new int[NodeCount];
            else if (S.lv.Length < NodeCount) { var lv = S.lv; Array.Resize(ref lv, NodeCount); S.lv = lv; }   // 칸이 늘면 산 것은 그대로 두고 뒤에 붙인다 (경매 줄기 · 09-23)
            else if (S.lv.Length > NodeCount) { var lv = S.lv; Array.Resize(ref lv, NodeCount); S.lv = lv; }
            if (savedVersion < 40) MigrateTree40();
            for (int i = 0; i < NodeCount; i++) if (S.lv[i] > Nodes[i].max) S.lv[i] = Nodes[i].max;   // 예전 ∞ 칸 — 5단계로
            for (int pi = 1; pi < PlanetNode.Length; pi++) if ((S.planets & (1 << pi)) != 0 && S.lv[NodeIx[PlanetNode[pi]]] == 0) S.lv[NodeIx[PlanetNode[pi]]] = 1;
            int removedShop = NodeIx["e_shop"];
            if (S.lv[removedShop] > 0) { S.cash += CostAt(removedShop, 0); S.lv[removedShop] = 0; } // Refund once; do not erase equipped legacy parts.
            if (S.parts == null || S.parts.Length != 5) S.parts = new[] { -1, -1, -1, -1, -1 };
            if (M.news.Count == 0) AddNews("first_run");
            RecordArrivalStory();
            if (ContractsOn && (S.contract < 0 || S.contract < Contracts.Length && Contracts[S.contract].orbit < 0)) RollContract();     // 의뢰가 비었거나 이제 없는 압류 딱지 의뢰면 새로
            InitializeSkillPayments(savedVersion);
            // Old Auto included these behaviors. Keep the original payment and grant no new priorities.
            if (savedVersion < 51 && S.lv[AutoPilotStat] > 0)
                foreach (string id in new[] { "auto_speed", "auto_scan", "auto_cluster", "auto_boss", "auto_volley" })
                    S.lv[NodeIx[id]] = 1;
            if(savedVersion<50){S.gateWait=Math.Min(S.gateWait,PreparationRuns);S.gateRuns=Math.Min(S.gateRuns,BossAttemptRuns);}
            if (M.endless)
            {
                // Old saves may be parked on any planet. The floor and drawn boss survive.
                S.orbit = Mobius;
                if (S.endlessLook < 0 || S.endlessLook > OrbitOrder.Length) S.endlessLook = 0;
                // Older endless saves have no boss ID, even on a multiple of five.
                M.depth = Math.Max(1, M.depth);
                M.bestDepth = Math.Max(M.bestDepth, M.depth);
                if (S.endlessBoss < 0 || S.endlessBoss > GateNames.Length) S.endlessBoss = 0;
                if (EndlessBossFloor && S.endlessBoss == 0) PrepareEndlessBoss();
            }
            PreserveOwnedResearch();
            RestoreTapeAccount(savedVersion);
            // Retain the previous milestones on existing profiles, including saves from before the locker.
            if (!M.flags.Contains("locker:challengeRules"))
            {
                M.flags.Add("locker:challengeRules");
                long legacy = (M.totalRuns>=100 ? 1L<<18 : 0) | (M.totalRuns>=5 ? 1L<<28 : 0) | (M.bestZone>=2 ? 1L<<29 : 0);
                M.freshKeepsakes |= legacy & ~M.keepsakes;
                M.keepsakes |= legacy;
            }
            CheckKeepsakes();
            Preview();
        }

        double Rnd() => rng.NextDouble();
        double Rnd(double a, double b) => a + rng.NextDouble() * (b - a);
        public int Lv(string id)
        {
            int stat = NodeIx[id];
            return retiredByNode[stat] ? 0 : SkillLevel(stat);
        }
        void Emit(SwEv k, double x = 0, double y = 0, double v = 0, int kk = 0, string text = null, double x2 = 0, double y2 = 0,
                  ClusterPart cluster = ClusterPart.None, TeslaCast tesla = TeslaCast.None, Orb zapEmitter = null)
        {
            if (Events.Count >= 4000) return;
            Events.Enqueue(new SwEvent {
                kind = k, shot = k == SwEv.Strike ? visualShot : 0, x = x, y = y, v = v,
                k = kk, text = text, x2 = x2, y2 = y2, cluster = cluster,
                tesla = zapEmitter?.tesla ?? tesla, zapEmitter = zapEmitter,
                clusterAwake = cluster != ClusterPart.None && (k == SwEv.Shell ? awakening : sideAwakeDamage)
            });
        }

        // ───────────────────────── 파생 숫자
        public int Seg => Math.Min(8, Frontier + 1);
        public bool DronesOn => Lv("d_n") > 0;                        // 해금은 전부 정비고 (09-24) — 드론 격납고
        public bool BombsOn => Lv("b_n") > 0;
        public bool WeaponOwned(int w) => w == 0 || (w < WeaponNode.Length && Lv(WeaponNode[w]) > 0);
        public int Weapon => 0;                                                // 🔫 늘 기본 공격 (09-24 사장님 「기본 공격에 효과가 붙는 방식 · % 확률로」). S.weapon 은 옛 저장용
        public static readonly double[] ProcBase = { 0, 0.12, 0.10, 0.08, 0.08, 0.08, 0.06, 0.04, 0.05 };   // ☄ 9 궤도 포격 0.05 임시값
        public const double ProcK = 1.8;                                          // 🔫 09-26 밤 사장님 「무기들이 너무 약한 것 같아」 — 발동 확률 ×1.8 (0.5초 한 발 · 한 판 30초면 몇 번 안 터졌다)
        static readonly string[] ProcUp = { null, "w_laser_u", "w_chain_u", "w_vac_u", "w_mine_u", "w_frz_u", "w_clus_u", "w_rail_u", "w_orb_u" };
        public double ProcChance(int w) => w <= 0 || w >= ProcBase.Length || !WeaponOwned(w) ? 0 : ExpandedProc(w) * ProcK * ProcBase[w] * UpgradeProcScale(Lv(ProcUp[w]));   // 임시값
        void FireW(int w) { wMul = (w > 0 ? UpgradeDamageScale(Lv(ProcUp[w])) : 1)*volleyModePower; int sv = dmgCat; dmgCat = WCat(w); Fire(w); if(w==1)FirePairedLaser(); dmgCat = sv; wMul = 1; }   // 임시값
        // 피해 집계 — 0 주포 · 1~8 보조 무기 · 9 드론 · 10 폭발·연쇄 · 11 블랙홀 · 12 행성 특성
        public const int DmgCatN = 14;   // 초신성 씨앗은 13번 피해 분류
        public const int TeslaCat = 2, OrbCat = 8, DroneCat = 9, BlastCat = 10, HoleCat = 11, TraitCat = 12;
        public const int NovaCat = 13;
        static int WCat(int w) => w == 8 ? OrbCat : w;
        public static readonly string[] DmgCatName = { Loc.T("주 무기"), Loc.T("레이저"), Loc.T("번개"), Loc.T("진공"), Loc.T("기뢰"), Loc.T("냉동"), Loc.T("분열탄"), Loc.T("레일건"), Loc.T("궤도 포격"), Loc.T("드론"), Loc.T("폭발·연쇄"), Loc.T("블랙홀"), Loc.T("행성 특성"), Loc.T("초신성 씨앗") };
        int dmgCat = -1;                                                         // 지금 피해를 주는 곳 (-1 = src 로 정한다)
        public static readonly double[] DbgCat = new double[DmgCatN];           // 봇 진단 — 모든 판 합
        void Tally(double amt, int src)
        {
            if (amt <= 0 || R == null) return;
            int c = dmgCat >= 0 ? dmgCat : src == 1 ? DroneCat : src == 2 ? BlastCat : 0;
            R.dmgBy[c] += amt; DbgCat[c] += amt;
        }
        public int OwnedWeapons { get { int n = 0; for (int w = 1; w < ProcBase.Length; w++) if (WeaponOwned(w)) n++; return n; } }
        public int VolleyLv => Math.Min(3, Lv("v_volley"));
        static readonly double[] VolleyDur = { 0, 0.5, 0.8, 1.1 }, VolleyGap = { 0, 0.16, 0.12, 0.09 }, VolleyFill = { 0, 0.8, 0.9, 1 };   // 3단계 = 09-26 전의 세기
        public bool VolleyOn => OwnedWeapons >= 2 && VolleyLv > 0;                            // 🚀 전탄 발사 — 무기 둘부터
        public double VolleyGain => Factor(KeepsakeEffect.Salvo) * (0.012 + 0.006 * OwnedWeapons * (Lv("w_slot2") > 0 ? 1.3 : 1)) * VolleyFill[VolleyLv] * (1+.25*Lv("salvo_charge"));
        bool PickNear(double cx, double cy, double rad, out double x, out double y)
        {
            x = cx; y = cy; Junk best = null; int seen = 0;
            foreach (var j in R.junk)
            {
                if (j.dead || j.hp <= 0) continue;
                double dx = j.x - cx, dy = j.y - cy, d2 = dx * dx + dy * dy;
                if (d2 > rad * rad || d2 < 28 * 28) continue;
                if (Rnd() * ++seen < 1) best = j;                                  // 고르게 하나
            }
            if (best == null) return false;
            x = best.x; y = best.y; return true;
        }
        void FireAt(int w, double x, double y) { var r = R; double ox = r.ax, oy = r.ay; r.ax = x; r.ay = y; FireW(w); r.ax = ox; r.ay = oy; }
        /// <summary>🚀 전탄 발사를 스킬로 (09-26 사장님 「수동으로 누르게」) — 게이지가 차면 멈춰 기다리고, Space · 단추로 쏜다. 봇 · 자동은 false</summary>
        public bool AutoControlling;
        public void SetAutoInput(bool enabled, bool takingControl)
        {
            bool on = enabled && AutoUnlocked;
            AutoControlling = on && !takingControl;
            VolleyManual = !on || Lv("auto_volley")==0;
        }
        public bool VolleyManual;
        public bool VolleyReady => VolleyOn && R != null && !R.over && R.volleyT <= 0 && R.volley >= 1;
        public bool FireVolley()
        {
            if (!VolleyReady) return false;
            var r = R; r.fuel = Math.Max(0, r.fuel - VolleyFuel); r.volley = 0; r.volleyT = VolleyDur[VolleyLv]+.4*Lv("salvo_duration"); r.volleyNext = 0; Emit(SwEv.Volley, r.ax, r.ay, OwnedWeapons, 0, Loc.T("전탄 발사!"));
            salvoTargets.Clear();
            P53Volley();
            return true;
        }
        void VolleyTick(double dt)
        {
            var r = R;
            if (r.volleyT <= 0) return;
            r.volleyT -= dt; r.volleyNext -= dt;
            if (r.volleyNext > 0) return;
            r.volleyNext = VolleyGap[VolleyLv]*(Lv("path_salvo_spread_up")>0?.8:1);
            for (int w = 0; w < ProcBase.Length; w++)
            {
                if ((w > 0 && !WeaponOwned(w)) || (w == TeslaCat && r.t < r.teslaReadyAt)) continue;
                double tx = p53LastX, ty = p53LastY;
                if (!p53LastUsed && !PickBranchedSalvo(out tx, out ty)) continue;   // 🗺 11-13 넓어진 맵 끝까지
                if (w == 0 && !TargetNear(tx, ty)) continue;
                Emit(SwEv.Proc, tx, ty - 20, w, 1);                                  // kk 1 = 전탄 (글자 없이 포대만 번쩍)
                volleyModePower=Lv("path_salvo_focus_up")>0?1.3:1;
                try{FireAt(w, tx, ty);}finally{volleyModePower=1;}
            }
        }

        void Procs()                                                           // 기본 공격 한 번마다 산 무기들이 각자 굴린다
        {
            var r = R;
            if (VolleyOn && r.volleyT <= 0 && r.volley < 1)
            {
                r.volley += VolleyGain;
                if (r.volley >= 1) { r.volley = 1; if (VolleyManual) Emit(SwEv.SkillReady, r.ax, r.ay, 0, 1); else FireVolley(); }   // 차면 기다린다 — 사람이 누른다 (봇 · 자동은 바로)
            }
            for (int w = 1; w < ProcBase.Length; w++)
            {
                if (w == TeslaCat && r.t < r.teslaReadyAt) continue;
                double p = ProcChance(w) * (r.clean ? 1.35 : 1); if (p <= 0 || Rnd() >= p) continue;
                // 🎯 포대마다 다른 목표 (09-24 사장님 전탄 B안) — 조준점 둘레의 다른 쓰레기를 골라 친다
                if (!PickNear(r.ax, r.ay, 170 * RadK, out double tx, out double ty)) { tx = r.ax; ty = r.ay; }
                Emit(SwEv.Proc, tx, ty - 26, w, 0);                                   // 먼저 알린다 — 화면이 그 무기 포대에서 쏘게
                if (w == 1 || w == 3) { r.chan[w] = 0.7; r.chanNext[w] = 0; r.chanX[w] = tx; r.chanY[w] = ty; }   // 레이저 · 청소기 · 냉동 = 0.7초 동안 이어서
                else FireAt(w, tx, ty);
            }
        }
        public bool Equip(int w) { if (!WeaponOwned(w) || R != null && !R.over) return false; S.weapon = w; if (S.weapon2 == w) S.weapon2 = -1; return true; }
        public bool Equip2(int w) { if (Lv("w_slot2") <= 0 || w >= 0 && (!WeaponOwned(w) || w == S.weapon) || R != null && !R.over) return false; S.weapon2 = w; return true; }
        public bool ContractsOn => false;                                       // 의뢰는 없앴다 (09-26 사장님 「의미 없다」) — e_quest 칸은 트리에서 뺀다
        static readonly bool[] retiredByNode;
        public static bool Retired(int i) => retiredByNode[i];
        static readonly HashSet<string> RetiredIds = new HashSet<string> { "z7_mark", "c_magnet", "z3_fan", "z4_lens", "e_shop", "e_quest", "c_spd", "h_pow1", "h_pow2", "h_pow3", "i_claw", "m_claw", "k_claw", "m_crit", "h_luck", "h_fuel", "m_fuel", "h_gate2", "h_gate3", "h_gate4", "d_fact", "h_dr", "m_dcount", "k_drone", "i_drone", "m_drone", "s_speed", "i_bh", "k_bh", "h_chain", "h_val", "i_eco", "m_val", "k_eco", "i_route", "m_route", "k_route", "h_shop", "w_slot2", "q_lazy", "g_beam_r", "w_laser_e", "w_laser_x", "w_laser_be", "w_laser_bx", "w_chain_be", "w_chain_bx", "w_vac_e", "w_vac_x", "w_vac_be", "w_vac_bx", "w_mine_e", "w_mine_x", "w_mine_be", "w_mine_bx", "w_frz_be", "w_frz_bx", "w_clus_be", "w_clus_bx", "w_rail_e", "w_rail_x", "w_rail_be", "w_rail_bx", "w_orb_e", "w_orb_x", "w_orb_be", "w_orb_bx" };
        static readonly Dictionary<string, int> OldMax40 = new Dictionary<string, int> { ["c_pow"] = 12, ["c_crit"] = 6, ["c_fuel"] = 10, ["d_n"] = 8, ["d_mag"] = 5, ["b_n"] = 4, ["b_br"] = 6, ["e_val"] = 10, ["c_rad"] = 8, ["c_double"] = 5, ["d_spd"] = 6, ["d_reach"] = 5, ["c_find"] = 5, ["b_pr"] = 6, ["b_cap"] = 6, ["b_pf"] = 5, ["b_chain"] = 8, ["b_pack"] = 5, ["e_vault"] = 6, ["e_att"] = 5, ["e_save"] = 5, ["n_rate"] = 4, ["n_feed"] = 4, ["n_blast"] = 4 };   // 임시값
        int EffectLevel(string id) => EffectLevelAt(id, Lv(id));   // 임시값
        void MigrateTree40()
        {
            for (int i = 0; i < NodeCount; i++)
            {
                if (Retired(i)) { S.lv[i] = 0; continue; }
                if (OldMax40.TryGetValue(Nodes[i].id, out int oldMax) && Nodes[i].max < oldMax) S.lv[i] = (int)Math.Ceiling(Math.Min(S.lv[i], oldMax) * (double)Nodes[i].max / oldMax);
            }
        }
        public bool BigsOn => S.orbit >= 2;                              // 큰 잔해는 화성부터 (행성의 성격)
        public int MaxOrbit { get { if (M.endless) return Mobius; int m = 0; foreach (int i in OrbitOrder) if (Open(i)) m = i; return m; } }   // 가장 먼 (순위)
        public bool Open(int i) => i == Mobius ? M.endless : i == 0 || (S.planets & (1 << i)) != 0 || Lv(PlanetNode[i]) > 0;
        public bool OnSale(int i) => false;                                      // 🛰 허가증은 없앴다 — 관문을 부숴야 열린다
        public static readonly double[] PlanetFuel = { 18, 23, 28, 33, 38, 43, 48, 53, 58, 63, 68, 73 };
        public double FuelMax => Math.Max(10, (PlanetFuel[Math.Min(Frontier, PlanetFuel.Length - 1)] + 2 * Lv("c_fuel")) * (1 + 0.05 * Lv("d_fix")) + Part("fuel") + KeepsakeBonus(KeepsakeEffect.Tank));
        public const double FuelTankPct = 0.03;   // ⛽ 09-26 사장님 「30초도 김」 — 한 판은 20초 남짓으로 묶는다
        public const double FuelCap = 22;
        double FuelRaw => Math.Max(12, 20.0 * 1 * (Lv("k_claw") > 0 ? 0.85 : 1)) * (1 + 0.25 * Lv("m_fuel"));   // ⚠ 트리 연료 칸은 상한에 막혀 거의 안 듣는다 — 트리 압축 때 다른 효과로
        public double Gap => Ship == MissileShip ? MissileGap : Ship == HarpoonShip ? 0.4 : 0.5;   // 임시값
        public double ClawR => (EffectLevel("c_rad") + (Ship == 0 ? Lv("g_beam_r") : 0) > 0 ? (20 + 5 * (EffectLevel("c_rad") + (Ship == 0 ? Lv("g_beam_r") : 0))) * (1 + Part("rad")) : 0) * RadK * (R != null && Lv("z2_storm") > 0 && R.stormLeft > 0 ? 1.3 : 1);   // 임시값
        public bool AutoClaw => true;        // 🔴 자동이 기본 (사장님 09-23: "클릭은 빼자 오토는 기본으로")
        public const double PickR = 30;      // 범위 강화 전 — 커서 밑 하나를 잡는 거리
        public int ClawDmg => 1;
        public double Part(string k) => Parts.Sum(S.parts, k);
        static readonly string[] OutputIds = { "z7_output", "z8_output", "z9_output", "z10_output", "z11_output" };
        static readonly string[] MarketIds = { "z7_market", "z8_market", "z9_market", "z10_market", "z11_market" };
        static readonly double[][] OutputSteps = { new[] { 1.0, 1.10, 1.20, 1.30 }, new[] { 1.0, 1.10, 1.20, 1.30 }, new[] { 1.0, 1.08, 1.14, 1.20 }, new[] { 1.0, 1.15, 1.30, 1.50 }, new[] { 1.0, 1.50, 2.00, 3.00 } };   // 임시값
        static readonly double[][] MarketSteps = { new[] { 1.0, 1.15, 1.30, 1.50 }, new[] { 1.0, 1.15, 1.30, 1.50 }, new[] { 1.0, 1.15, 1.30, 1.50 }, new[] { 1.0, 1.15, 1.30, 1.50 }, new[] { 1.0, 1.15, 1.30, 1.50 } };   // 임시값
        public double OutputK { get { double k = 1; for (int z = 0; z < OutputIds.Length; z++) k *= OutputSteps[z][Lv(OutputIds[z])]; return k; } }
        public double MarketK { get { double k = 1; for (int z = 0; z < MarketIds.Length; z++) k *= MarketSteps[z][Lv(MarketIds[z])]; return k; } }
        static readonly double[] PowerUpgradeSteps = { 1.0, 1.5, 2.0, 2.6 };
        public static double PowerUpgradeAt(int level) => PowerUpgradeSteps[Math.Max(0, Math.Min(PowerUpgradeSteps.Length - 1, level))];
        public double DmgMul => PowerUpgradeAt(Lv("c_pow")) * wMul * RawDmgMul * OutputK * (R != null ? 1 + R.consDmg / 100.0 : 1);   // 임시값
        static readonly double[] routeDamageSteps = { 0, 0.05, 0.1, 0.2, 0.35 };
        static readonly double[] criticalChanceSteps = { 0.0, 0.12, 0.24, 0.4 };
        static readonly int[] droneCountSteps = { 0, 3, 6, 10 };
        static readonly double[] droneValueSteps = { 1.0, 1.5, 2.0, 3.0 };
        static readonly double[] blastRadiusSteps = { 1.0, 1.25, 1.5, 1.85 };
        double wMul = 1;
        double RawDmgMul => 1 + 0.08 * Lv("c_spd") + Part("dmg") + Part("spd") + (Lv("k_claw") > 0 ? 0.4 : 0) + TapBonus + 0.10 * Lv("i_claw") + (Lv("x_route_claw") > 0 ? routeDamageSteps[Math.Min(4, S.orbit)] : 0);
        public double TapBonus => Lv("q_lazy") > 0 && R != null ? 0.03 * R.tapCombo : 0;   // ★ 연타 장인 (예전 자리 · id 는 q_lazy 그대로 — 저장 호환)
        public double Pow => ClawDmg * DmgMul * clickMul * awkPow;                         // 무기 화력 (소수는 확률로) · awkPow = 배 전용 각성 한 방
        int RoundP(double v) => (int)v + (Rnd() < v - (int)v ? 1 : 0);
        // Long runs must fit 30-HP debris and multiplied drone hits in an Int32.
        public double HpMul => Math.Min(10000000d, (1 + 0.35 * Frontier) * Orbits[S.orbit].hp * (Lv("k_route") > 0 ? 1.2 : 1) * (M.endless ? Math.Pow(1.15, M.depth) : 1));   // 잔해 체력 배율 — 청구서 한 장마다 +35% (09-26 사장님 「너무 쉽게 부서진다」 — 한 방 비율 80~97% 였다)
        public int BlastDmg => 2 + (int)Math.Round(2 * ClawDmg * Math.Pow(DmgMul / OutputK, BlastPowK) * OutputK);   // 모든 무기 출력 배율 한 번 · 임시값
        public static double BlastPowK = 1;
        public double Crit => .01 * KeepsakeBonus(KeepsakeEffect.Crit) + criticalChanceSteps[Lv("c_crit")] + Part("crit") + (Lv("x_claw_arm") > 0 ? 0.1 : 0);   // 임시값
        public double CritX => .01 * KeepsakeBonus(KeepsakeEffect.CriticalDamage) + (Lv("x_claw_arm") > 0 ? 4 : 3) + (Lv("c_crit") == 3 ? 1 : 0);   // 임시값
        public int DroneCount => DronesOn ? (int)Math.Ceiling(droneCountSteps[Lv("d_n")] * (Lv("x_horde") > 0 ? 1.5 : 1)) : 0;   // 임시값
        public double DroneCd => 1 / Factor(KeepsakeEffect.DroneSpeed) * Math.Max(0.4, 1 - 0.1 * EffectLevel("d_spd")) * (Lv("x_drone_bh") > 0 && R != null && R.holding ? 0.5 : 1);
        public double Reach => Factor(KeepsakeEffect.Reach) * (80 + 15 * EffectLevel("d_reach")) * MapK;   // 🗺 11-13 띠가 넓어진 만큼 — 멀어서 놀지 않게
        public int Grade => 1 + Lv("d_grade");
        public int DroneDmg => (int)Math.Ceiling(2 * Grade * HpMul * OutputK) * (Lv("x_arm_drone") > 0 ? 2 : 1) * (Lv("x_elite") > 0 ? 2 : 1);   // 임시값
        // Salvage drones keep pace with debris armor; boss damage grows with bought upgrades instead.
        public int DroneBossDmg => (int)Math.Ceiling(2 * Grade * PowerUpgradeAt(Lv("c_pow")) * (1 + .2 * Frontier));
        public double DroneMag => droneValueSteps[Lv("d_mag")] * (1 + Part("drone"));   // 임시값
        public static double DroneValK = 0.4;                                     // 🛸 09-27 드론이 부순 값 몫 — 드론이 다시 일하게 되면서 난이도를 지키려고 (봇 끝 시간 맞춤)
        public int Bombs => BombsOn ? Math.Min(6, 2 + Lv("b_n") + (Frontier >= 7 ? 1 : 0)) : 0;
        public double PullR => Factor(KeepsakeEffect.Pull) * (260 + 30 * EffectLevel("b_pr")) * (1 + 0.15 * Lv("m_bh")) * RadK;   // 🗺 11-13 맵 배율                // 🌀 09-26 밤 「뭐든지 다 빨아들이게」 → 「범위가 너무 넓어」 — 260 + 30×칸 (예전 90 + 14 · 한때 화면 전체)
        public double PullBase => 500;                                                         // 원 가장자리에서도 끌려오는 기본 힘
        public double PullF => (1 + 0.25 * EffectLevel("b_pf")) * (1+.4*Lv("bh_pull"));
        public int Cap => (int)Math.Round((40 + 15 * EffectLevel("b_cap")) * MapK);   // 🗺 11-13 빨아들이는 넓이만큼 — 큰 맵에선 더 많이
        public double BlastK => blastRadiusSteps[Lv("b_br")];   // 임시값
        public double ChainP => Math.Min(0.85, (0.3 + 0.07 * EffectLevel("b_chain")) * (1 + 0.05 * Lv("h_luck")));    // 무기 폭발이 또 번질 확률
        public double HoleCd => 16 - 1.5 * Lv("s_speed");     // (옛 시간 충전 — 이제 안 쓴다)
        public double HoleChance => R.clean ? 0.05 : Lv("b_n") <= 0 ? 0 : (0.02 * Lv("b_n") + Part("hole")) * (1 + 0.3 * Lv("m_bh"));   // 임시값
        public const double HoleDur = 3;                           // 열려 있는 시간 — 끝나면 저절로 터진다
        public double PackK => 0.02 + 0.012 * EffectLevel("b_pack");
        // 🔴 한 번 터질 때 이어지는 연쇄의 한계 — 도파민 사다리(§5)가 구간마다 한 단계씩 열리게
        public static double TankR = 30, DetR = 26;   // 09-27 저녁 「아무것도 안 해도 계속 폭발」 — 58 · 50 → 40 · 35                              // 💥 폭발 탱크 · 기폭 장치 반경 (09-27 75 · 65 로 넓혔다가 「너무 터진다」 — 되돌림)
        public const int RedGenMax = 1;                                         // 09-27 밤 「그래도 너무 셈」 — 휩쓸린 폭탄은 안 터진다 (직접 쏜 것만)                                         // 빨간 폭발이 옆 폭탄을 터뜨리는 대 — 직접 부순 것 1 · 그 폭발로 2 · 한 번 더 3 (09-27 「너무 터진다 · 말이 안 된다」)
        public const int PendCap = 80;
        public static double RedBlastVal = 1.5;
        public static double PouchK = 2.5;                                      // 봇 24판: ×4 는 82분 · 파산 2.1, ×2.5 는 137분 · 3.1
        static string KFmt(double v) => Loc.En ? Loc.Num(v) : v >= 1e12 ? (v / 1e12).ToString("0.#") + Loc.T("조") : v >= 1e8 ? (v / 1e8).ToString("0.#") + Loc.T("억") : v >= 1e4 ? (v / 1e4).ToString("0.#") + Loc.T("만") : Math.Round(v).ToString("0");                                 // 봇 24판: ×2 는 파산 2.8 · ×1.5 는 3.3 (바꾸기 전과 같음)                                          // 터질 차례를 기다리는 폭발 한도 — 렉 막기
        public int ChainMax => R.clean ? 5000 : (int)(Math.Pow(MapK, 1.5) * (40 + (S.orbit >= 1 ? 20 : 0) + (S.orbit >= 2 ? 40 : 0) + 15 * EffectLevel("b_chain")));   // 🗺 11-13 잔해가 늘어난 만큼
        // 🌪 모래 폭풍 (화성 · 해왕성) — 22초마다 4.5초. 값 ×1.5 · 왼쪽에서 고철이 몰려온다 (09-24 사장님 36번 「무의미함」)
        public bool StormOn => R != null && !R.over && !R.clean && Orbits[S.orbit].storm && R.t % 13.0 >= 6 && R.t % 13.0 < 10.5;   // 09-26 판이 20초 남짓 — 판 중간에 한 번
        public const double ValBase = 1.8 * 1.1;   // 임시값: 11-30 사장님 「살짝 빡세 · 벌이 10% 늘려볼까」
        // 📈 09-26 사장님 「행성을 넘어갈수록 벌이를 기하급수로 · 스킬도 넘어갈 때 기하급수로 올려 막는다」
        public const double PlanetBase = 3, ZoneCostBase = 2.3;
        public static readonly double[] ZoneCostK = { 1.2, 1.7, 7.4, 51, 100, 175, 400, 3400, 22560, 76500, 139000, 199000 };   // 🪜 09-27 밤 사장님 「싸지는 구간」 — 소행성대 16→51 (목성 앞에서 확 싸졌다) · 카이퍼부터 3600~6000 → 2.3만~20만 (벌이는 행성마다 열 배 넘게 느는데 배수는 거의 그대로라 트리가 공짜처럼). 봇 24판 128분 · 파산 4.3 · 트리 97%
          // 💰 09-27 칸 값 배수 — 열린 관문 수마다 (봇으로 「가장 싼 칸 ≈ 판 벌이 0.6판」에 맞춤 · 예전 2.3^관문)                   // 행성 한 칸 = 벌이 ×3 · 관문을 부술 때마다 아직 안 산 칸 값 ×3 (봇으로 맞춤)
        public static double PlanetMul(int rank) => Math.Pow(PlanetBase, rank);
        public static double PlanetMulOf(int orbit) => PlanetMul(EconomyRank(orbit));                                   // 💰 09-26 고철 시세 묶음 · 의뢰 폐지로 줄어든 벌이를 되돌린다 (봇으로 맞춤)
        public double ValMult => Factor(KeepsakeEffect.Value) * JunkCapMul * ValBase * (1 + 0.1 * M.legend) * (M.endless ? Math.Pow(1.15, M.depth) : 1) * (StormOn ? 1.5 : 1) * (R != null ? 1 + R.consVal / 100.0 : 1) * SalvageValueAt(Lv("e_val")) * PlanetMul(Rank) * ProgressionIncomeScale(Rank, M.endless) * Econ * MarketK * (1 + Part("val"));   // 임시값
    }
}
