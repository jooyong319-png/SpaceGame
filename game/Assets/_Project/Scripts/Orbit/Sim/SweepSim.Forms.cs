using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 🔫 배 전용 칸 (원본 11-08 a4a9fe48 「주포 형태」 전용 칸 · 11-10 d4dda046 포탑 3단계) — 11-25 사장님 「배는 지금처럼 파산 때 신용으로 · 형태 쪽을 배에 연동」
    //    작살선 fh_ · 전격선 ft_ · 미사일선 fm_ · 냉동선 ff_ · 분열탄선 fc_ · 레이저선 fl_ — a · b · c · x(각성). 고른 배의 칸만 보이고 효과가 켜진다
    //    다른 배 칸에 산 단계는 그대로 남고 꺼질 뿐 (배를 다시 고르면 돌아온다). 낡은 청소선 · 산탄선은 전용 칸 없음
    public sealed partial class SweepSim
    {
        public static readonly string[] FormKey = { null, null, "fh", "ft", "fm", "ff", "fc", "fl" };   // 배 번호 → 전용 칸 머리
        /// <summary>배 전용 칸이면 그 배 번호 · 아니면 -1</summary>
        public static int ShipOfNode(string id)
        {
            if (id == null || id.Length < 4 || id[2] != '_') return -1;
            int k = Array.IndexOf(FormKey, id.Substring(0, 2)); return k > 1 ? k : -1;
        }
        /// <summary>다른 배의 전용 칸 — 안 보이고 · 못 사고 · 효과도 없다</summary>
        public bool OtherShipNode(int i) { int s = ShipOfNode(Nodes[i].id); return s > 0 && s != Ship; }
        /// <summary>지금 배의 전용 칸 단계 (c = 'a' · 'b' · 'c' · 'x')</summary>
        int FLv(char c) { var k = Ship < FormKey.Length ? FormKey[Ship] : null; return k == null ? 0 : Lv(k + "_" + c); }
        /// <summary>🔧 포탑 그림 단계 (d4dda046 원본 규칙) — 전용 둘째 칸(_b) 2 · 각성(_x) 3 · 전용 칸 없는 배는 과부하 2 · ◆ 과열 사격 3</summary>
        public int MainTier { get { var k = Ship < FormKey.Length ? FormKey[Ship] : null; if (k == null) return Lv("k_claw") > 0 ? 3 : Lv("c_over") > 0 ? 2 : 1; return Lv(k + "_x") > 0 ? 3 : Lv(k + "_b") > 0 ? 2 : 1; } }
        public bool AwkOwned => Ship >= 2 && FLv('x') > 0;
        public double AwkGauge => R == null ? 0 : R.awkG;
        public string AwkName => Ship switch { 2 => Loc.T("작살 폭우"), 3 => Loc.T("뇌운 핵"), 4 => Loc.T("포화 발사"), 5 => Loc.T("절대영도"), 6 => Loc.T("파쇄 성운"), 7 => Loc.T("천공광"), _ => "" };
        double awkPow = 1, awkRad = 1; bool awakening;

        /// <summary>각성 게이지 — 주포로 맞히기 · 부수기 · 관문은 하나만 맞혀도 참</summary>
        void AwkCharge(double v)
        {
            if (!AwkOwned || R == null || awakening || R.awkG >= 1) return;
            R.awkG = Math.Min(1, R.awkG + v);
            if (R.awkG >= 1) Emit(SwEv.Pop, R.ax, R.ay - 30, 0, 4, Loc.T("각성 준비!"));
        }
        /// <summary>주포 한 발 뒤 — 게이지가 차 있으면 각성 (다시 터뜨리지 않는다)</summary>
        void MainShotAfter()
        {
            var r = R; if (r == null || awakening) return;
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
        /// <summary>✨ 각성 — 배마다 판을 바꾸는 큰 한 방</summary>
        void Awaken()
        {
            var r = R; double sx = r.ax, sy = r.ay;
            Emit(SwEv.Pop, sx, sy - 44, 0, 6, Loc.T("각성 · ") + AwkName);
            Emit(SwEv.Awake, ShipX, ShipY, 0, 0);                                   // ✨ 11-27 V2 각성 켜짐 — 포탑에서 (옛 Ring k2 는 자석 고리 그림이 떠서 뺌)
            awkPow = 2;
            switch (Ship)
            {
                case 2:   // 작살 폭우 — 둘레 잔해마다 강화 작살
                {
                    var used = new HashSet<Junk>();
                    for (int i = 0; i < 6; i++) { var t = NearTarget(sx, sy, 300, used); if (t == null) break; used.Add(t); Emit(SwEv.Awake, t.x, t.y, i, 2); r.ax = t.x; r.ay = t.y; Harpoon(); }
                    break;
                }
                case 3:   // 뇌운 핵 — 큰 구체 셋이 번개를 뿌리고 터진다
                    Emit(SwEv.Awake, sx, sy, 130, 3);
                    for (int i = 0; i < 3; i++)
                    {
                        double a = i * Math.PI * 2 / 3, tx = sx + Math.Cos(a) * (i == 0 ? 0 : 70), ty = sy + Math.Sin(a) * (i == 0 ? 0 : 50), dx = tx - ShipX, dy = ty - ShipY, L = Math.Sqrt(dx * dx + dy * dy) + 1e-6;
                        r.orbs.Add(new Orb { x = ShipX, y = ShipY, tx = tx, ty = ty, vx = dx / L * OrbSpeed, vy = dy / L * OrbSpeed, zap = 0.05, mul = awkPow });
                    }
                    break;
                case 4: Emit(SwEv.Awake, ShipX, ShipY, 0, 4); for (int i = 0; i < 3; i++) MissileFire(); break;   // 포화 발사
                case 5: awkRad = 2.5; Emit(SwEv.Awake, sx, sy, FrostR, 5); FrostShot(); awkRad = 1; break;   // 절대영도
                case 6:   // 파쇄 성운 — 큰 포탄 하나 + 둘레 고리
                    awkRad = 1.8; Emit(SwEv.Awake, sx, sy, 170, 6); ClusShot();
                    for (int i = 0; i < 3; i++) { double a = i * Math.PI * 2 / 3; r.ax = sx + Math.Cos(a) * 110; r.ay = sy + Math.Sin(a) * 80; ClusShot(); }
                    awkRad = 1; break;
                case 7: r.lzCharge = 1; r.lzBeam = LzBeamT * 1.5; r.lzAwkT = r.lzBeam; r.lzTick = 0; Emit(SwEv.Awake, sx, sy, LzHalfW, 7); break;   // 천공광 — 굵은 빔
            }
            r.ax = sx; r.ay = sy; awkPow = 1;
        }

        /// <summary>✨ 각성 충전 — Hit 에서 (주포 src 0 만 · 관문은 한 번에 더)</summary>
        void MainHitMod(Junk d) => AwkCharge(d.sig == GateSig ? 0.03 : 0.006);
        void MainKill() => AwkCharge(0.012);
    }
}
