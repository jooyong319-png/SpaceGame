using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 🔫 11-08 주포 특화 개편 (사장님 「배를 없애고 주포 특화에 · 교체 없이 · 어떤 형태든 클리어 · 후반 도파민」 · GPT 합의안 wiki/plan-forms-1108.md)
    //    형태 전용 칸(fh_ 작살 · ft_ 전격 · fm_ 미사일 · ff_ 서리 · fc_ 분열 · fl_ 레이저 — a · b · c · x=각성) · 후기 m3_ · 각성 게이지
    public sealed partial class SweepSim
    {
        /// <summary>🔫 11-08 주포 특화 갈래 칸 (★ 주포 특화 · 기초 · 형태 · 형태 전용 · 후기 · 주포 전용) — 정비고 아래쪽에서 보조 무기 칸과 같은 자리를 나눠 쓴다</summary>
        public static bool IsMainGunNode(string id) => id == "t_main" || id.StartsWith("m2_") || id.StartsWith("m3_") || id.StartsWith("mg_") || IsForm(id) || FormOf(id) != null;
        public static readonly string[] FormKey = { null, null, "fh", "ft", "fm", "ff", "fc", "fl" };   // 배 번호 → 전용 칸 머리
        /// <summary>전용 칸이면 그 형태 칸 id (f_harpoon …) · 아니면 null</summary>
        public static string FormOf(string id)
        {
            if (id == null || id.Length < 4 || id[2] != '_') return null;
            int k = Array.IndexOf(FormKey, id.Substring(0, 2)); return k > 1 ? FormNode[k] : null;
        }
        /// <summary>지금 형태의 전용 칸 단계 (c = 'a' · 'b' · 'c' · 'x')</summary>
        /// <summary>🔧 11-10 무기 외형 단계 (사장님 「스킬 찍을 때마다 외형 · 점점 강화」 · GPT: 본체 3단계) — 보조 무기: 각성(_a) 2 · 3단계(_x) 3 / 주포: 전용 둘째 칸(_b) 2 · 각성(_x) 3 · 전용 칸 없는 형태는 과부하 2 · ◆ 과열 사격 3</summary>
        public int SubTier(int w) { if (w < 1 || w >= WeaponNode.Length) return 1; var p = WeaponNode[w]; return Lv(p + "_x") > 0 ? 3 : Lv(p + "_a") > 0 ? 2 : 1; }
        public int MainTier { get { var k = Ship >= 0 && Ship < FormKey.Length ? FormKey[Ship] : null; if (k == null) return Lv("k_claw") > 0 ? 3 : Lv("c_over") > 0 ? 2 : 1; return Lv(k + "_x") > 0 ? 3 : Lv(k + "_b") > 0 ? 2 : 1; } }
        int FLv(char c) { var k = FormKey[Ship]; return k == null ? 0 : Lv(k + "_" + c); }
        public bool AwkOwned => Ship >= 2 && FLv('x') > 0;
        public double AwkGauge => R == null ? 0 : R.awkG;
        public string AwkName => Ship switch { 2 => Loc.T("작살 폭우"), 3 => Loc.T("뇌운 핵"), 4 => Loc.T("포화 발사"), 5 => Loc.T("절대영도"), 6 => Loc.T("파쇄 성운"), 7 => Loc.T("천공광"), _ => "" };
        double awkPow = 1, awkRad = 1; bool awakening, twinning;

        /// <summary>각성 게이지 — 주포로 맞히기 · 부수기 · 관문은 하나만 맞혀도 참 (GPT 「처치 수에만 묶지 말 것」)</summary>
        void AwkCharge(double v)
        {
            if (!AwkOwned || R == null || awakening || R.awkG >= 1) return;
            double speed = (1 + .5 * Lv("m3_awk")) * (Lv("m3_core") > 0 ? 1.25 : 1);
            R.awkBudget = Math.Min(.2 * speed, R.awkBudget + Math.Max(0, R.t - R.awkBudgetAt) * .05 * speed);   // ⚡ 11-13 사장님 「각성 게이지가 잘 차서 각성 축전 칸이 의미 없음」 충전 0.1 → 0.05 /초 (기본 10초 → 20초 · 축전 2단계면 10초)
            R.awkBudgetAt = R.t;
            double charge = Math.Min(v * speed, R.awkBudget);
            R.awkBudget -= charge;
            R.awkG = Math.Min(1, R.awkG + charge);
            if (R.awkG >= 1) { Emit(SwEv.Pop, R.ax, R.ay - 30, 0, 4, Loc.T("각성 준비!")); MgOmen(); }
        }
        /// <summary>주포 한 발 뒤 — 이중 방출 · 각성 (서로 다시 터뜨리지 않는다)</summary>
        void MainShotAfter()
        {
            var r = R; if (r == null || twinning || awakening) return;
            int tw = Lv("m3_twin");
            if (tw > 0 && ++r.twinN >= 6 - tw) { r.twinN = 0; twinning = true; Fire(0); twinning = false; }
            if (AwkOwned && r.awkG >= 1) { r.awkG = 0; awakening = true; Awaken(); awakening = false; }
        }
        Junk NearTarget(double x, double y, double rad, HashSet<Junk> skip)
        {
            Junk best = null; double bd = rad * rad;
            foreach (var d in R.junk)
            {
                if (d.dead || skip.Contains(d) || d.sig == GateSig && !GateReady) continue;
                double dx = d.x - x, dy = d.y - y, dd = dx * dx + dy * dy + (d.sig == GateSig ? 0 : Rnd(0, 900));
                if (dd < bd) { bd = dd; best = d; }
            }
            return best;
        }
        /// <summary>✨ 각성 — 형태마다 판을 바꾸는 큰 한 방 · 노심 해방이면 더 크게</summary>
        void Awaken()
        {
            Mark("first_awaken");                                               // 📍 진행 기록
            var r = R; r.awakenCount++; bool core = Lv("m3_core") > 0; int k = core ? 2 : 1;
            double sx = r.ax, sy = r.ay;
            Emit(SwEv.Pop, sx, sy - 44, 0, 6, Loc.T("각성 · ") + AwkName + (core ? Loc.T(" · 노심 해방") : ""));
            Emit(SwEv.Ring, sx, sy, core ? 200 : 140, 2);
            awkPow = core ? 3 : 2;
            switch (Ship)
            {
                case 2:   // 작살 폭우 — 둘레 잔해마다 강화 작살
                {
                    var used = new HashSet<Junk>();
                    for (int i = 0; i < 6 * k; i++) { var t = NearTarget(sx, sy, 300, used); if (t == null) break; used.Add(t); r.ax = t.x; r.ay = t.y; Harpoon(); }
                    break;
                }
                case 3:   // 뇌운 핵 — 큰 구체 여럿이 번개를 뿌리고 터진다
                    for (int i = 0; i < 3 * k; i++)
                    {
                        double a = i * Math.PI * 2 / (3 * k), tx = sx + Math.Cos(a) * (i == 0 ? 0 : 70), ty = sy + Math.Sin(a) * (i == 0 ? 0 : 50), dx = tx - ShipX, dy = ty - ShipY, L = Math.Sqrt(dx * dx + dy * dy) + 1e-6;
                        r.orbs.Add(new Orb { x = ShipX, y = ShipY, tx = tx, ty = ty, vx = dx / L * OrbSpeed, vy = dy / L * OrbSpeed, zap = 0.05, mul = awkPow });
                    }
                    break;
                case 4: for (int i = 0; i < 3 * k; i++) MissileFire(); break;   // 포화 발사
                case 5: awkRad = core ? 3.5 : 2.5; FrostShot(); awkRad = 1; break;   // 절대영도
                case 6:   // 파쇄 성운 — 큰 포탄 하나 + 둘레 고리
                    awkRad = core ? 2.2 : 1.8; ClusShot();
                    for (int i = 0; i < 3 * k; i++) { double a = i * Math.PI * 2 / (3 * k); r.ax = sx + Math.Cos(a) * 110; r.ay = sy + Math.Sin(a) * 80; ClusShot(); }
                    awkRad = 1; break;
                case 7: r.lzCharge = 1; r.lzBeam = LzBeamT * (core ? 2 : 1.5); r.lzAwkT = r.lzBeam; r.lzTick = 0; break;   // 천공광 — 굵은 빔
            }
            r.ax = sx; r.ay = sy; awkPow = 1; echoT = r.t + 2;   // ✨ 각성 잔향
        }

        /// <summary>🔫 11-10 사장님 「주포 형태 초반에 너무 셈 · 바꾸는 순간 말이 안 되는 성능」 · GPT — 형태마다 달에서 발사 간격을 늘려 시작해 세 행성에 걸쳐 원래대로 (피해만 깎으면 잔해가 어차피 한 방에 부서져 거의 안 들었다 · 봇 forms)</summary>
        public static readonly double[] FormGap0 = { 1, 1, 2.2, 1.7, 1.35, 1.8, 1, 1.5 };   // 🔫 11-15 작살 2.6 → 2.2 · 미사일 1.5 → 1.35 (형태를 사면 달에서 형태 없이보다 ×0.51 · ×0.81 로 내려가 「새 장난감」이 아니라 손해 · 2.0 = ×1.44 · 미사일 1.2 = ×1.50)   // 🔫 11-15 2차 레이저 1 → 1.5 (1.8 은 봇 레이저 164분 · 첫 회사 파산 3/10 · 1.5 = 121분) (충전이 이제 Gap 을 따른다 · 전엔 감속이 없어 소행성대 13분 · 서리 24분)   // 배 번호 순 — 작살 · 전기 · 미사일 · 서리 · 분열 · 레이저
        public double FormGapK { get { int s = Ship; if (s < 2 || s >= FormGap0.Length) return 1; double g0 = FormGap0[s]; return 1 + (g0 - 1) * (1 - Math.Min(1, Math.Max(0, ZoneOpen - 1) / 3.0)); } }
        /// <summary>🔫 11-15 사장님 「형태 바꾸는 순간 갑자기 팍 강해짐」 — 형태를 막 고른 판의 주포 피해 배수 (손에 익히기). 형태 전용 칸(_a 3단계 · _b 1단계)을 살 때마다 1/4씩 · 화성부터 행성마다 1/3씩 풀려 1로</summary>
        public static readonly double[] FormPow0 = { 1, 1, 1, 1, 1, 1, 0.3, 0.4 };   // GPT 두 번째 눈 「사는 게 손해면 안 됨」 — 전기 0.8 → 1 (×0.77) · 분열 0.3 그대로 (0.4 + 관문 부품 지구부터 = ×2.41)   // 🔫 11-15 배 번호 순 작살 · 전기 · 미사일 · 서리 · 분열 · 레이저 (봇 formjump 달에서 형태 없이 같은 판 대비: 전기 ×1.09 · 분열 ×4.05 · 레이저 ×38.6 → 전기 0.8 · 분열 0.3 · 레이저 0.4 + 꿰뚫기 상한 · 작살 · 미사일 · 서리는 이미 ×0.6~1.2 라 그대로)
        /// <summary>손에 덜 익은 몫 1 → 0 (형태 전용 칸 _a 3단계 · _b 1단계마다 1/4 · 화성부터 행성마다 1/3 · 곱)</summary>
        public double FormRaw { get { if (Ship < 2) return 0; double zone = 1 - Math.Min(1, Math.Max(0, ZoneOpen - 1) / 3.0), node = 1 - Math.Min(1, FormSkill / 4.0); return zone * node; } }
        public double FormPowK { get { int s = Ship; if (s < 2 || s >= FormPow0.Length || FormPow0[s] >= 1) return 1; return 1 - (1 - FormPow0[s]) * FormRaw; } }
        public int FormSkill => Ship < 2 ? 4 : Math.Min(3, FLv('a')) + Math.Min(1, FLv('b'));   // 손에 익힌 단계 0~4
        /// <summary>🛰 관문 공략 · 🔥 잔열 회수 · ✨ 각성 충전 — Hit 에서 (주포 src 0 만)</summary>
        public static readonly double[] FormDmgK = { 1, 1, 1.45, 2.1, 1.6, 1, 1.3, 1.3 };   // 11-18 H 형태별 주포 피해 배수 (배 번호 순 작살 · 전기 · 미사일 · 서리 · 분열 · 레이저 · 서리 = 1 기준) — 후반 관문이 서리 화력으로 맞춰져 다른 형태가 완납 +27~46% (봇 20씨앗) → ≤15% 목표
        int MainHitMod(Junk d, int dmg)
        {
            { int sh = Ship; if (dmgCat <= 0 && sh > 0 && sh < FormDmgK.Length && FormDmgK[sh] != 1) { double v = dmg * FormDmgK[sh]; dmg = (int)Math.Min(DmgCap, Math.Max(1, (int)v + (Rnd() < v - (int)v ? 1 : 0))); } }
            var r = R; { double fk = FormPowK; if (fk < 1 && d.sig != GateSig) { double v = dmg * fk; dmg = Math.Max(1, (int)v + (Rnd() < v - (int)v ? 1 : 0)); } }   // 🔫 11-15 손에 익히기 (관문은 그대로 · 관문 벽이 길어지지 않게)
            dmg = MgHit(d, dmg);   // 🔫 주포 전용 14칸
            if (d.sig == GateSig && Lv("m3_gate") > 0)
            {
                if (r.t - r.gateHitT > 1.2) r.gateStack = 0;
                r.gateHitT = r.t; r.gateStack = Math.Min(20, r.gateStack + 1);
                dmg = (int)Math.Min(DmgCap, Math.Round(dmg * (1 + 0.03 * Lv("m3_gate") * r.gateStack)));
            }
            AwkCharge(d.sig == GateSig ? 0.03 : 0.006);
            return dmg;
        }
        void MainKill()
        {
            var r = R; int h = Lv("m3_heat");
            AwkCharge(0.012);
            if (h > 0 && r.heatGot < 1 + 0.5 * h) { double add = 0.06 * h; double got = AddFuel(add, 2); r.heatGot += got; }
        }
    }
}
