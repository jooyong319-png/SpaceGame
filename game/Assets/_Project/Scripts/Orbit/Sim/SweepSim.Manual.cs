using System;

namespace SalvageRun.Orbit.Sim
{
    // 🖱 11-13 손 조작 두 가지 (사장님 승인 · 시안 manual-play-mock.html)
    //   ① 전탄 착탄 지정 — 게이지가 차면 우클릭 자리 원 안으로 전탄. 원 안이 비면 둘레 가까운 것부터 (빈 하늘에 안 쏨)
    //   ② 표식 — AUTO 중 좌클릭한 잔해(관문 포함)에 꺾쇠. 드론 · 보조 무기가 그 둘레로 몰리고 받는 피해 ×MarkK
    //   봇 · AUTO 는 둘 다 안 쓴다 (vAim = false · markJ = null 이면 예전과 같은 흐름 · 난수도 같은 순서)
    public sealed partial class SweepSim
    {
        public static double VolleyAimR = 150;                                   // 착탄 원 반경 (시뮬 px · 맵 배율 RadK 곱함 · 임시)
        public static double MarkK = 1.25;                                       // 표식 대상 받는 피해 배수 (임시)
        public double VolleyR => VolleyAimR * RadK * (Part("vfocus") > 0 ? Parts.VolleyFocusR : 1);   // 🔩 집중 조준기 · 원 −30%
        public bool VolleyAimed => R != null && R.volleyT > 0 && R.vAim;

        /// <summary>🚀 전탄 — 사람이 고른 자리로 (우클릭 · 단추). 인자 없는 FireVolley 는 봇 · 시험 자동 (예전 그대로 화면 가운데)</summary>
        public bool FireVolley(double x, double y)
        {
            if (!FireVolley()) return false;
            var r = R; r.vAim = true; r.vx = x; r.vy = y;
            Emit(SwEv.Ring, x, y, VolleyR, 5);                                  // k 5 = 전탄 착탄 원 (화면이 원 · 흔들림)
            return true;
        }

        /// <summary>전탄 한 발의 목표 — 고른 자리면 원 안에서 고르게 하나, 비면 둘레. 아니면 예전 그대로</summary>
        bool VolleyPick(out double x, out double y)
        {
            var r = R;
            if (!r.vAim) return PickNear(EX, EY, Math.Max(420, Bo), out x, out y);
            if (PickIn(r.vx, r.vy, VolleyR, out x, out y)) return true;
            return PickNear(r.vx, r.vy, Math.Max(420, Bo), out x, out y);
        }

        /// <summary>원 안 잔해 하나 (가운데도 포함 · 관문은 테두리가 걸치면). PickNear 는 조준점 바로 아래 28px 를 뺀다</summary>
        bool PickIn(double cx, double cy, double rad, out double x, out double y)
        {
            x = cx; y = cy; Junk best = null; int seen = 0;
            var nq = Near(cx, cy, rad);
            for (Junk j; (j = nq.Next()) != null; )
            {
                if (j.dead || j.hp <= 0 || j.fade < 0.35) continue;
                if (j.sig == GateSig && !GateReady) continue;
                double dx = j.x - cx, dy = j.y - cy, rr = rad + (j.sig == GateSig ? Rad(j) : 0);
                if (dx * dx + dy * dy > rr * rr) continue;
                if (Rnd() * ++seen < 1) best = j;
            }
            Done(nq);
            if (best == null) return false;
            x = best.x; y = best.y; return true;
        }

        // ───────────────────────── ② 표식
        /// <summary>표식 붙은 잔해 — 부서졌거나 목록에서 빠졌으면(항해로 판이 바뀜) 지운다</summary>
        public Junk MarkJ
        {
            get
            {
                var r = R; var j = r?.markJ; if (j == null) return null;
                if (j.dead || j.hp <= 0 || j.sig == GateSig && !GateReady || !r.junk.Contains(j)) { r.markJ = null; return null; }
                return j;
            }
        }
        /// <summary>좌클릭 자리 잔해에 표식 — 붙었으면 그 잔해 (없으면 null · 예전 표식 그대로)</summary>
        public Junk MarkAt(double x, double y)
        {
            var r = R; if (r == null || r.over) return null;
            Junk best = null; double bd = double.MaxValue, pad = 22 * RadK;
            foreach (var j in r.junk)
            {
                if (j.dead || j.hp <= 0 || j.fade < 0.5 || j.sig == GateSig && !GateReady) continue;
                double dx = j.x - x, dy = j.y - y, d = Math.Sqrt(dx * dx + dy * dy) - Rad(j);
                if (d < pad && d < bd) { bd = d; best = j; }
            }
            if (best == null) return null;
            r.markJ = best;
            foreach (var dr in r.drones) dr.cd = Math.Min(dr.cd, 0.1);       // 찍자마자 드론이 반응
            return best;
        }
        /// <summary>보조 무기 확률 사격의 중심 — 표식이 있으면 그 잔해 (60% 는 표식 그 자체, 나머지는 둘레)</summary>
        bool MarkProc(out double tx, out double ty)
        {
            var mk = MarkJ; tx = ty = 0; if (mk == null) return false;
            if (Rnd() < 0.6) { tx = mk.x; ty = mk.y; return true; }
            if (!PickNear(mk.x, mk.y, 170 * RadK, out tx, out ty)) { tx = mk.x; ty = mk.y; }
            return true;
        }
        /// <summary>드론 — 표식 둘레를 돈다</summary>
        void MarkDrone(Drone dr, ref double tx, ref double ty)
        {
            var mk = MarkJ; if (mk == null) return;
            double rr = Rad(mk) + 22;
            tx = mk.x + Math.Cos(dr.a * 3) * rr; ty = mk.y + Math.Sin(dr.a * 3) * rr * Tilt;
        }
        /// <summary>드론이 칠 것 — 표식이 닿는 거리면 표식 먼저</summary>
        Junk MarkDroneTarget(Drone dr, double reach)
        {
            var mk = MarkJ; if (mk == null) return null;
            double dx = mk.x - dr.x, dy = mk.y - dr.y, rr = reach + Rad(mk);
            return dx * dx + dy * dy <= rr * rr ? mk : null;
        }
        /// <summary>표식 대상 피해 ×MarkK (+ 표식 레이더) — 작은 수(1~2)도 기대값이 맞게 나머지는 확률로 올림. 끝에 부품 피해 훅(PartHitMod)</summary>
        int MarkDmg(Junk d, int dmg)
        {
            var r = R; if (r == null) return dmg;
            if (r.markJ != null && d == r.markJ) { double v = dmg * (MarkK + Part("mkdmg")); int n = (int)v; dmg = n + (Rnd() < v - n ? 1 : 0); }   // 🔩 표식 레이더 · ×1.25 → ×1.65
            return PartHitMod(d, dmg);
        }
        /// <summary>🔩 11-13 부품 피해 훅 (Hit 이 MarkDmg 로 부른다 · 난수 안 씀) — 집중 조준기 = 전탄 중 피해 · 공성 엔진 = 관문 피해</summary>
        int PartHitMod(Junk d, int dmg)
        {
            double k = 1;
            if (R.volleyT > 0) k *= 1 + Part("vfocus");
            if (d.sig == GateSig) k *= 1 + Part("gate");
            return k == 1 ? dmg : (int)Math.Max(1, Math.Min(DmgCap, Math.Round(dmg * k)));
        }
        /// <summary>🔩 현상금 수첩 — 표식 붙은 잔해 값 (관문 제외). 값 계산(Weapons.cs Kill)이 Pay 앞에서 부른다</summary>
        double MarkVal(Junk d, double v) => R != null && R.markJ == d && d.sig != GateSig ? v * (1 + Part("mkval")) : v;
    }
}
