using System;

namespace SalvageRun.Orbit.Sim
{
    // 🌳 11-13 스킬 세분화 · 새 스킬 68 (사장님 「세분화만 하면 안 되고 더 많이 · 다양화」 「초반은 천천히 · 점점 도파민」 「강해지는 스킬이 초반에만 몰림」)
    //    설계: scratchpad/skill-granularity-plan.md · 적용 기록: scratchpad/skills-applied.md
    //    공식에 붙는 배수(SkDmgK · SkValK · SkHpK · SkGapK · SkFuelK · SkRadK · SkProcK)와 판 안 동작(SkillHit · SkillKill · SkillTick · SkillArrive)
    //    🔴 Weapons.cs 는 건드리지 않는다 — 타격 덤 피해는 Hit → TraitOnHit 에서, 처치 효과는 Kill → TraitOnKill 에서 받는다
    public sealed partial class SweepSim
    {
        // ───────── 칸 단계 묶음 (살 때 · 판 시작 때 다시 읽는다 — 타격마다 사전 찾기를 안 하게)
        object skFor; bool skDirty = true;
        int kFirst, kBig, kFrz, kRock, kPierce, kTri, kBlastGate, kHoleGate, kDroneCrit, kDroneGate, kLegFuel, kChase, kEcho, kArrive, kCell, kSweep, kFront, kReclaim, kChainVal, kWave, kStorm, kLaunch, kGust, kFinalV;
        int kLine, kMoonV, kChip, kRover, kOre, kVein, kSpot, kIce, kCryst, kComet, kRelic, kWeapVal, kHoleVal;
        int kSalvo, kSalvoGate, kMarkHop, kMarkChain, kMarkDrone;   // 🖱 11-14 손 조작 연계 (SweepSim.Manual.cs)
        double skDmgBase = 1, skValBase = 1, skGapBase = 1, skFuelK = 1, skRadK = 1;
        readonly int[] kWPow = new int[9];
        static readonly string[] WPowNode = { null, "w_orb_p", "w_whip_p", "w_vac_p", "w_mine_p", "w_holo_p", null, "w_mag_p", "w_rail_p" };   // 무기 번호 (WeaponNode 순서) → 전용 위력 칸
        static readonly string[] WProcNode = { null, "w_orb_q", "w_whip_q", "w_vac_q", "w_mine_q", "w_holo_q", null, "w_mag_q", "w_rail_q" };   // → 전용 발동률 칸
        // 행성 정비 — 뒤 행성일수록 한 단계가 크다 (소행성대 5% → 성간 10% · 「점점 도파민」)
        static readonly string[] PlanetCare = { "z_belt", "z_jup", "z_sat", "z_ura", "z_nep", "z_kui", "z_oort", "z_helio", "z_inter" };
        public static readonly double[] PlanetCareK = { 1.265, 1.265, 1.277, 1.277, 1.289, 1.289, 1.301, 1.301, 1.313 };   // 🪨 11-15 사장님 「새 행성에서도 잘 부서진다」 — 그 행성 정비 3단계를 다 사면 ×1.8 더 (전 값 ×1.216/단계) · 대신 그 행성 잔해 체력(RankHp)도 ×1.8 → 도착하면 단단 · 정비 칸을 사며 회복. 관문엔 늘어난 몫을 빼 관문표는 그대로 (SkCareGateK)
        static readonly double[] PlanetCareOld = { 1.04, 1.04, 1.05, 1.05, 1.06, 1.06, 1.07, 1.07, 1.08 };   // 11-13 값 — 관문 피해는 이 값 기준   // 11-13 첫 값 5~10% 는 봇 완납 107분 (목표 110~140) → 4~8%
        static int oreSp = -2, ancientSp = -2, relicSp = -2;

        int SL(string id) => NodeIx.TryGetValue(id, out int i) && i < S.lv.Length ? S.lv[i] : 0;   // 칸 단계 그대로 (옛 최대로 자르지 않음)
        void SkCache()
        {
            if (!skDirty && skFor == S) return;
            skDirty = false; skFor = S;
            kFirst = SL("c_first"); kBig = SL("c_big"); kFrz = SL("c_frzx"); kRock = SL("b_rock"); kPierce = SL("c_pierce"); kTri = SL("g_tri"); kBlastGate = SL("y_blastgate"); kHoleGate = SL("y_holegate");
            kDroneCrit = SL("y_dronecrit"); kDroneGate = SL("d_gate"); kLegFuel = SL("v_legfuel"); kChase = SL("v_chase"); kEcho = SL("b_echo"); kArrive = SL("v_arrive"); kCell = SL("s_cell");
            kSweep = SL("v_sweep"); kFront = SL("v_front"); kReclaim = SL("v_reclaim"); kChainVal = SL("y_chainval"); kWave = SL("e_wave"); kStorm = SL("e_storm"); kLaunch = SL("v_launch"); kGust = SL("t_gust"); kFinalV = SL("e_final");
            kLine = SL("t_line"); kMoonV = SL("e_moonv"); kChip = SL("e_chip"); kRover = SL("t_rover"); kOre = SL("t_ore"); kVein = SL("t_vein"); kSpot = SL("t_spot"); kIce = SL("t_ice"); kCryst = SL("t_cryst"); kComet = SL("t_comet"); kRelic = SL("e_relic"); kWeapVal = SL("y_weapval"); kHoleVal = SL("y_holeval");
            kSalvo = SL("h_salvo"); kSalvoGate = SL("h_salvogate"); kMarkHop = SL("h_markhop"); kMarkChain = SL("h_markchain"); kMarkDrone = SL("h_markdrone");
            for (int w = 1; w < kWPow.Length; w++) kWPow[w] = WPowNode[w] != null ? SL(WPowNode[w]) : 0;
            double care = 1, careOld = 1; for (int p = 0; p < PlanetCare.Length; p++) { care *= Math.Pow(PlanetCareK[p], SL(PlanetCare[p])); careOld *= Math.Pow(PlanetCareOld[p], SL(PlanetCare[p])); }
            skCareGate = careOld / care;
            // 🌳 세분화 뒤 단계 — 위력 ×1.08 · 증폭 ×1.06 · 출력 증폭 ×1.05 (11-13 · 옛 단계는 덧셈 그대로)
            skDmgBase = Math.Pow(1.08, Deep("c_pow")) * Math.Pow(1.06, Deep("c_spd")) * Math.Pow(1.05, Deep("m2_pow")) * care * Math.Pow(1.10, SL("c_final"));
            skValBase = Math.Pow(1.05, Deep("e_val")) * Math.Pow(1.06, kFinalV);   // 11-13 값 뒤 단계 ×1.08 → 1.05 · 성간 시세 ×1.10 → 1.06 (봇 완납 106분 · 벌이가 청구서를 앞질러)
            skGapBase = Math.Pow(0.97, Deep("m2_rate"));
            skFuelK = 1 + 0.025 * Deep("m2_fuel");
            skRadK = Math.Pow(1.02, Deep("c_rad"));
            if (oreSp == -2) { oreSp = SpcIx("junk_ore"); ancientSp = SpcIx("junk_ancient"); relicSp = SpcIx("junk_big_relic"); }
        }
        void SkMarkDirty() => skDirty = true;

        // ───────── 공식 배수 (SweepSim.cs · Money.cs 가 곱한다)
        double skCareGate = 1;
        /// <summary>🪨 11-15 관문에 가는 피해 — 정비 칸의 늘어난 몫(11-15)을 뺀다 (관문표는 11-14 그대로 맞춰져 있음)</summary>
        double SkCareGateK { get { SkCache(); return skCareGate; } }
        double SkDmgK { get { SkCache(); return skDmgBase * (skChaseT > 0 ? 1 + 0.2 * kChase : 1); } }
        double SkValK
        {
            get
            {
                SkCache(); double v = skValBase;
                if (R == null) return v;
                if (kStorm > 0 && StormOn) v *= (1.5 + 0.25 * kStorm) / 1.5;                     // 폭풍 시세 — ×1.5 → +0.25
                if (!M.endless && Rank == Frontier) v *= 1 + 0.06 * kFront;   /* 11-13 0.10 → 0.06 */                       // 최전선 시세
                if (!M.endless && Rank < Frontier) v *= 1 + 0.08 * kReclaim;   /* 11-13 0.15 → 0.08 */                     // 귀환 인양 — 지나온 행성
                if (kChainVal > 0 && R.chain >= 100) v *= 1 + 0.15 * kChainVal;                   // 연쇄 시세
                if (kWave > 0 && RevOn) v *= 1 + 0.30 * kWave;                                     // 태양풍 시세
                return v;
            }
        }
        double SkHpK { get { SkCache(); return kSweep > 0 && !M.endless && R != null && Rank < Frontier ? Math.Max(0.4, 1 - 0.12 * kSweep) : 1; } }   // 통과 청소 — 지나온 행성 잔해만 (관문 체력은 따로)
        double SkGapK
        {
            get
            {
                SkCache(); double g = skGapBase;
                if (R != null && !R.over)
                {
                    if (kLaunch > 0 && R.t < 4) g /= 1 + 0.25 * kLaunch;                           // 출발 가속
                    if (kGust > 0 && GustOn) g /= 1 + 0.20 * kGust;                                // 돌풍 편승
                }
                return g;
            }
        }
        double SkFuelK { get { SkCache(); return skFuelK; } }
        double SkRadK { get { SkCache(); return skRadK; } }
        double SkProcK(int w) { var id = w > 0 && w < WProcNode.Length ? WProcNode[w] : null; return id == null ? 1 : 1 + 0.15 * SL(id); }
        public double HoleDurNow => HoleDur + 0.5 * SL("b_long");                                    // 긴 블랙홀
        double NovaK => 1 + 0.12 * SL("b_nova");                                                     // 초신성 고리 — 블랙홀 폭발만

        // ───────── 판 안 상태 (SweepRun 은 안 고친다 — 판 시작에 비운다)
        double skLastAmt; int skLastCat, skLastSrc;
        double skChaseT, skArriveT, skDroneGateT; int skArriveN, skGatesAlive = 3; bool skCellUsed;
        void SkillRunStart() { SkMarkDirty(); SkCache(); skLastAmt = 0; skChaseT = 0; skArriveT = 0; skArriveN = 0; skDroneGateT = 1; skCellUsed = false; skGatesAlive = 3; mSalvoN = 0; mSalvoT = 0; HopFrom = HopTo = null; mLost = null; }
        /// <summary>새 행성 도착 (TraitStart 가 판 도중에 불리면) — 잔해가 깔린 뒤 쏘도록 조금 늦춘다</summary>
        void SkillArrive() { SkCache(); if (kArrive > 0) { skArriveN = kArrive; skArriveT = 0.35; } }

        void SkillTick(double dt)
        {
            var r = R; if (r == null || r.over) return;
            ManualTick(dt);   // 🖱 11-14 손 조작 연계
            if (skChaseT > 0) skChaseT -= dt;
            if (skArriveN > 0 && (skArriveT -= dt) <= 0)
            {   // 도착 포격 — 띠 아무 곳 잔해에 궤도 포격 한 발씩
                skArriveN--; skArriveT = 0.25;
                if (PickNear(EX, EY, Math.Max(420, Bo), out double tx, out double ty)) { Emit(SwEv.Proc, tx, ty - 20, 1, 1); FireAt(1, tx, ty); }
            }
            if (kTri > 0 && GateMulti) { int n = 0; foreach (var q in r.junk) if (q.sig == GateSig && !q.dead) n++; skGatesAlive = n; }
            if (kDroneGate > 0 && r.drones.Count > 0 && GateReady && (skDroneGateT -= dt) <= 0)
            {   // 드론 공성 — 드론마다 관문에 주포 한 방의 30% × 단계 (드론 피해라 관문엔 1/6)
                skDroneGateT = Math.Max(0.4, DroneCd);
                var g = GateJunk;
                if (g != null && g.hp > 0)
                {
                    int dmg = (int)Math.Max(1, Math.Min(DmgCap, GateShotDmg * 0.3 * kDroneGate)), sv = dmgCat; dmgCat = 9;
                    foreach (var dr in r.drones) { if (g.dead || g.hp <= 0) break; Emit(SwEv.Beam, dr.x, dr.y, 0, 0, null, g.x, g.y); Hit(g, dmg, 1, false); }
                    dmgCat = sv;
                }
            }
        }

        /// <summary>타격 덤 피해 — Hit 이 피해를 넣은 바로 뒤 (TraitOnHit). 이번 타격 피해는 Tally 가 남긴 skLastAmt</summary>
        void SkillHit(Junk d)
        {
            double amt = skLastAmt; skLastAmt = 0;
            if (amt <= 0 || d.dead || R == null) return;
            SkCache();
            int cat = skLastCat, src = skLastSrc; bool gate = d.sig == GateSig;
            double k = 0, extra = 0;
            if (!gate)
            {
                if (kFirst > 0 && d.hp > 0 && d.hp + amt >= d.max) k += 0.15 * kFirst;                 // 첫 타 강화 — 멀쩡하던 잔해
                if (kBig > 0 && Types[d.k].big) k += 0.20 * kBig;                                        // 큰 잔해 파쇄
                if (kFrz > 0 && d.frz > 0) k += 0.20 * kFrz;                                             // 빙결 타격
                if (kRock > 0 && src == 2 && (Types[d.k].heavy || Types[d.k].big)) k += 0.25 * kRock;    // 암석 폭파
                if (kPierce > 0 && src == 0 && d.att == Att.Armor) extra += Pow * 0.25 * kPierce;        // 장갑 관통 — 장갑판은 주포가 1씩만 들어간다
            }
            else
            {
                if (kTri > 0 && GateMulti && skGatesAlive < 3) k += 0.15 * kTri;                         // 삼중 관문 공략
                if (kBlastGate > 0 && cat == 10) k += 0.30 * kBlastGate;                                 // 폭발 공성
                if (kHoleGate > 0 && cat == 11) k += 0.40 * kHoleGate;                                   // 블랙홀 공성
            }
            if (cat >= 1 && cat < kWPow.Length && kWPow[cat] > 0) k += 0.25 * kWPow[cat];               // 보조 무기 전용 위력
            if (src == 1 && kMarkDrone > 0 && d == R.markJ) k += MarkDroneDmg * kMarkDrone;   // 🖱 11-14 표식 집결 — 표식 잔해 드론 피해
            if (src == 1 && kDroneCrit > 0 && Rnd() < Crit * (0.2 + 0.2 * kDroneCrit)) k += CritX - 1;   // 드론 치명타
            if (k <= 0 && extra <= 0) return;
            double raw = amt * k + extra; if (raw < 1 && Rnd() >= raw) return;
            int bonus = (int)Math.Min(DmgCap, Math.Max(1, Math.Round(raw)));
            int real = Math.Min(bonus, Math.Max(0, d.hp));
            if (!gate) R.dmgDone += real;
            Tally(real, src); skLastAmt = 0;
            d.hp -= bonus;
        }

        /// <summary>처치 뒤 (TraitOnKill) — 관문이면 항해 연계, 아니면 연쇄 메아리</summary>
        void SkillKill(Junk d)
        {
            var r = R; if (r == null) return;
            SkCache();
            ManualKill(d);   // 🖱 11-14 표식 기폭 · 이어 붙기 (관문 포함)
            if (d.sig == GateSig)
            {
                if (GateMulti && GateOthers(d) > 0) return;                                             // 셋 중 하나 — 끝난 게 아니다
                if (kLegFuel > 0) { double got = AddFuel(0.4 * kLegFuel); if (got > 0) Emit(SwEv.Pop, d.x, d.y - 46, 0, 1, Loc.T("연료 +") + got.ToString("0.#") + Loc.T("초")); }   // 구간 연료
                if (kChase > 0 && !M.endless && Rank < Frontier) { skChaseT = 3; Emit(SwEv.Pop, EX, EY - 120, 0, 4, Loc.T("추격 사격 · 화력 +") + (20 * kChase) + "%"); }   // 추격 사격 — 지나온 관문
                return;
            }
            if (kEcho > 0 && r.chain > 0 && r.chain % 40 == 0 && r.pend.Count < PendCap)
            {   // 연쇄 메아리 — 연쇄 40 · 80 · 120 … 마다 그 자리 폭발
                r.pend.Add(new Blast { x = d.x, y = d.y, t = 0.05, R = 45 + 15 * kEcho, w = true, wid = 10 });
                Emit(SwEv.Ring, d.x, d.y, (45 + 15 * kEcho) * RadK, 2);
            }
        }

        /// <summary>행성 테마 값 배수 (TraitMult 가 곱한다)</summary>
        double SkTraitMult(Junk d)
        {
            SkCache(); double m = 1;
            if (kChip > 0 && d.k == Chip) m *= 1 + 0.20 * kChip;                                         // 조각 선별
            if (kLine > 0 && (d.sig == 1 || d.sig == 10 && Trait == 1)) m *= 1 + 0.30 * kLine;          // 위성 줄 끊기
            if (kMoonV > 0 && d.sig == 2) m *= 1 + 0.40 * kMoonV;                                        // 월면 금고 감별
            if (kRover > 0 && d.sig == 3) m *= 1 + 0.50 * kRover;                                        // 탐사차 추적
            if (kOre > 0 && d.sp == oreSp && oreSp >= 0) m *= 1 + 0.40 * kOre;                           // 광석 감별
            if (kCryst > 0 && (d.sig == 7 || d.sig == 10 && Trait == 7)) m *= 1 + 0.40 * kCryst;        // 공명 증폭
            if (kComet > 0 && d.sig == 9) m *= 1 + 0.50 * kComet;                                        // 혜성 추적
            if (kRelic > 0 && (d.sp == ancientSp || d.sp == relicSp) && d.sp >= 0) m *= 1 + 0.50 * kRelic;   // 유물 감별
            if (kWeapVal > 0 && (dmgCat >= 1 && dmgCat <= 8 || dmgCat >= DmgWorm && dmgCat <= DmgNova)) m *= 1 + 0.15 * kWeapVal;   // 무기 회수 (🌌 11-18 특수 무기 포함)
            if (kHoleVal > 0 && dmgCat == 11) m *= 1 + 0.20 * kHoleVal;                                  // 블랙홀 시세
            return m;
        }
        double SpotValK { get { SkCache(); return 2 + 0.5 * kSpot; } }                                  // 대적점 증폭
        double LineGapK { get { SkCache(); return Math.Max(0.4, 1 - 0.25 * kLine); } }
        double MoonVaultR { get { SkCache(); return 80 * (1 + 0.15 * kMoonV); } }
        double RoverChipK { get { SkCache(); return 0.05 + 0.01 * kRover; } }
        double VeinCd { get { SkCache(); return 0.18 / (1 + 0.3 * kVein); } }
        double IceR { get { SkCache(); return 95 * (1 + 0.2 * kIce); } }
        double IceT { get { SkCache(); return 3 + kIce; } }
        double CometCoreP { get { SkCache(); return 0.35 + 0.08 * kComet; } }

        /// <summary>예비 전지 — 판마다 한 번, 연료가 바닥나면 (Run.cs Tick)</summary>
        void SkillCell()
        {
            var r = R; SkCache();
            if (kCell <= 0 || skCellUsed || r.clean || Trial || r.endT > 0) return;
            skCellUsed = true; double add = 1 + kCell; r.fuel = add; r.fuelRecovered += add;
            Emit(SwEv.Pop, EX, EY - 140, 0, 1, Loc.T("예비 전지 · 연료 +") + add.ToString("0") + Loc.T("초"));
        }

        /// <summary>🌳 세분화 칸 뒤 단계 설명 한 줄 (NodeDesc 가 붙인다)</summary>
        static string DeepLine(string id)
        {
            switch (id)
            {
                case "c_pow": return Loc.T("13단계부터 피해 ×1.08씩");
                case "c_spd": return Loc.T("8단계부터 피해 ×1.06씩");
                case "c_rad": return Loc.T("9단계부터 모든 범위 +2%씩");
                case "e_val": return Loc.T("11단계부터 잔해 값 ×1.05씩");
                case "m2_pow": return Loc.T("5단계부터 피해 ×1.05씩");
                case "m2_rate": return Loc.T("5단계부터 발사 간격 −3%씩");
                case "m2_lens": return Loc.T("5단계부터 굵기 +3씩");
                case "m2_fuel": return Loc.T("5단계부터 연료 +2.5%씩");
            }
            return null;
        }
    }
}
