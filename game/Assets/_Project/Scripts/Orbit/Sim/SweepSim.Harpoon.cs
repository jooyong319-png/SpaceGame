using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        /// <summary>10-18 사장님 「욘두 화살처럼」 — 가까운 잔해를 따라 도약하고, 도약마다 피해가 줄어든다.</summary>
        public static double HarpoonHopBase = 150, HarpoonExtraN = 0, HarpoonPerLv = 1, HarpoonPerPlanet = 1;   // 도약 횟수 증가를 범위 단계당 하나로 제한한다.
        public double HarpoonHop => (HarpoonHopBase + 15 * GearMainLevel) * (1 + Part("rad")) * (1 + 0.04 * Up(2)) * RadK;   // 🗺 맵 √배   // 다음 표적까지 튀는 반경
        public double HarpoonGrab => HarpoonHop;                                // 조준점에서 첫 표적을 찾는 반경 (+ 잔해 크기) — 찾아가는 화살이라 튀는 반경과 같게
        public int HarpoonN => 3 + (int)HarpoonExtraN + (int)(HarpoonPerLv * GearMainLevel) + (int)(HarpoonPerPlanet * Rank);   // 🏹 튀는 횟수 — 칸 단계 · 먼 행성일수록 늘어난다 (10-18 사장님 「반경보다 횟수」)                                    // 한 번에 맞히는 수 (관문에 닿으면 거기서 끝)
        public static double HarpoonDecay = 0.86, HarpoonFirst = 1.6;   // 11-15 사장님 「작살은 좀 너프」 — 첫 타격 1.6배, 도약마다 피해 0.86배.
        public readonly List<double> HarpoonPath = new List<double>();
        public readonly List<double[]> HarpoonLog = new List<double[]>();   // 그림용 — 쏜 차례대로 경로 (한 프레임 여러 발 · 작살 폭우)
        public static long DbgHarpShot, DbgHarpHit, DbgHarpMiss, DbgRest, DbgFire;               // 📊 봇 진단 — 쏜 수 · 맞힌 수 · 빗나감          // 그림용 — 배 · 맞힌 자리들 (x, y 차례로). 쏠 때마다 새로
        /// <summary>작살이 고를 표적 점수 — 가까울수록 · 비쌀수록 · 깎였을수록 (가장 가까운 것만 고르면 흔한 작은 파편만 맞히고, 단단한 금고엔 피해를 흩뿌렸다 · 봇 10-18)</summary>
        public static double HarpoonBoomK = 4;                                    // 폭발 탱크와 기폭 장치는 연쇄 이익을 반영해 표적 점수를 높인다.
        double HarpoonScore(Junk d, double dist) => Math.Sqrt(Types[d.k].val) / (1 + dist / 60) * (1 + 3.0 * (1 - (double)d.hp / Math.Max(1, d.max))) * (d.k == Tank || d.att == Att.Det || d.k == Fuel || d.att == Att.FuelPod ? HarpoonBoomK : 1);   // 폭발물 · 연료는 먼저
        void Harpoon()
        {
            var r = R;
            double sx = ShipX, sy = ShipY;
            HarpoonPath.Clear(); HarpoonPath.Add(sx); HarpoonPath.Add(sy);
            Junk cur = null; double bd = 0;
            {   // 🎯 10-18 사장님 「위에 연료선 이런 걸 못 먹네」 — 커서 바로 아래 잔해는 값과 상관없이 첫 방 (겨눈 걸 맞힌다)
                Junk under = null; double ud = double.MaxValue;
                var uq = Near(r.ax, r.ay, 12);                                  // 🗺 격자
                for (Junk d; (d = uq.Next()) != null; )
                {
                    if (d.dead || (d.sig == GateSig && !GateReady)) continue;
                    double dx = d.x - r.ax, dy = d.y - r.ay, dd = Math.Sqrt(dx * dx + dy * dy);
                    if (dd <= Rad(d) + 12 && dd < ud) { ud = dd; under = d; }
                }
                Done(uq);
                cur = under;
            }
            var gq = cur == null ? Near(r.ax, r.ay, HarpoonGrab) : null;      // 🗺 격자
            if (gq != null) for (Junk d; (d = gq.Next()) != null; )
            {
                if (d.dead) continue;
                double dx = d.x - r.ax, dy = d.y - r.ay, dd = Math.Sqrt(dx * dx + dy * dy), gr = HarpoonGrab + Rad(d);
                if (d.sig == GateSig) { if (GateReady && dd <= gr) { cur = d; break; } continue; }   // 깰 수 있는 관문이 근처면 먼저 공격한다.
                if (dd > gr) continue;
                double sc = HarpoonScore(d, Math.Max(0, dd - Rad(d)));   // 🎯 찾아가는 화살 — 조준점 근처에서 가깝고 · 비싸고 · 깎인 것
                if (sc > bd) { bd = sc; cur = d; }
            }
            if (gq != null) Done(gq);
            var hits = new List<Junk>();
            bool crit = Rnd() < Crit;
            double hop = HarpoonHop, dec = 1 - (1 - HarpoonDecay) * Math.Max(0, 1 - 0.25 * FLv('b')); int keep = FLv('a') + (int)GearCurrentLine("chain");
            int n = 0;                                                          // 관문은 도약 횟수에 넣지 않는다.
            while (cur != null && hits.Count < HarpoonN + 2)
            {
                bool gate = cur.sig == GateSig, ice = cur.frz > 0;   // 🔗 11-09 맞물림 — 언 잔해는 꺾이는 기점: 튀는 수 · 감쇠를 안 씀 (GPT 규칙 2)
                Hit(cur, Math.Max(1, RoundP(Pow * (hits.Count == 0 ? HarpoonFirst : gate ? 1 : Math.Pow(dec, Math.Max(0, n - keep))) * (crit ? CritX : 1))), 0, true);   // 🎯 첫 방은 세게 · 튈수록 약하게 · 🛰 관문은 늘 제 위력
                hits.Add(cur); HarpoonPath.Add(cur.x); HarpoonPath.Add(cur.y);
                if (!gate && !ice) n++;
                if (n >= HarpoonN) break;
                Junk nx = null; double ns = 0;
                var hq = Near(cur.x, cur.y, hop);                               // 🗺 격자
                for (Junk d; (d = hq.Next()) != null; )
                {
                    if (d.dead || hits.Contains(d) || d.sig == GateSig) continue;   // 튀는 대상에 관문은 없다
                    double dx = d.x - cur.x, dy = d.y - cur.y, dd = Math.Sqrt(dx * dx + dy * dy);
                    if (dd > hop) continue;
                    double sc = HarpoonScore(d, dd);       // 거리뿐 아니라 잔해 값도 표적 점수에 반영한다.
                    if (sc > ns) { ns = sc; nx = d; }
                }
                Done(hq);
                cur = nx;
            }
            for (int q = 0; q < FLv('c') && hits.Count > 0 && !hits[0].dead; q++) { Hit(hits[0], Math.Max(1, RoundP(Pow * 1.2)), 0, true); HarpoonPath.Add(hits[0].x); HarpoonPath.Add(hits[0].y); }   // 🔫 귀환 작살
            DbgHarpShot++; DbgHarpHit += hits.Count; if (hits.Count == 0) DbgHarpMiss++;
            if (hits.Count == 0) { HarpoonPath.Add(r.ax); HarpoonPath.Add(r.ay); }   // 빗나감 — 조준점까지 갔다 돌아온다
            int lp = HarpoonPath.Count - 2;
            if (HarpoonLog.Count >= 32) HarpoonLog.RemoveAt(0);
            HarpoonLog.Add(HarpoonPath.ToArray());
            Emit(SwEv.Strike, r.ax, r.ay, hits.Count, hits.Count > 0 ? 1 : 0, null, HarpoonPath[lp], HarpoonPath[lp + 1]);
            if (hits.Count > 0 && crit) Emit(SwEv.Crit, hits[0].x, hits[0].y - 20);
            if (hits.Count > 0) OnHit(1);
        }
    }
}
