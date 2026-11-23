using System;

namespace SalvageRun.Orbit.Sim
{
    // 🖱 11-13 손 조작 두 가지 (사장님 승인 · 시안 manual-play-mock.html)
    //   ① 전탄 착탄 지정 — 게이지가 차면 좌클릭 자리 둘레(안 보이는 범위 VolleyR)로 전탄. 범위가 비면 가까운 것부터 (빈 하늘에 안 쏨)
    //   ② 표식 — AUTO 중 좌클릭한 잔해(관문 포함)에 꺾쇠. 드론 · 보조 무기가 그 둘레로 몰리고 받는 피해 ×MarkK
    //   봇 · AUTO 는 둘 다 안 쓴다 (vAim = false · markJ = null 이면 예전과 같은 흐름 · 난수도 같은 순서)
    public sealed partial class SweepSim
    {
        public static double VolleyAimR = 150;                                   // 착탄 원 반경 (시뮬 px · 맵 배율 RadK 곱함 · 임시)
        public static double MarkK = 1.25;                                       // 표식 대상 받는 피해 배수 (임시)
        public double VolleyR => VolleyAimR * RadK * (Part("vfocus") > 0 ? Parts.VolleyFocusR : 1);   // 🔩 집중 조준기 · 원 −30%
        public bool VolleyAimed => R != null && R.volleyT > 0 && R.vAim;

        /// <summary>🚀 전탄 — 사람이 고른 자리로 (좌클릭 · 단추). 인자 없는 FireVolley 는 봇 · 시험 자동 (예전 그대로 화면 가운데)</summary>
        public bool FireVolley(double x, double y)
        {
            if (!FireVolley()) return false;
            var r = R; r.vAim = true; r.vx = x; r.vy = y;
            Emit(SwEv.Ring, x, y, 0, 5);                                        // k 5 = 전탄 착탄 자리 (화면이 별빛 · 흔들림)
            mSalvoN = CountIn(x, y, VolleyR); mSalvoT = 0.3;
            return true;
        }

        // ───────────────────────── 🖱 11-14 손 조작 연계 스킬 5 (트리 칸 · 부품과 다르게 「손을 더 쓰게」)
        //   밀집 착탄(h_salvo) · 관문 정조준(h_salvogate) · 표식 이어 붙기(h_markhop) · 표식 기폭(h_markchain) · 표식 집결(h_markdrone)
        //   봇은 vAim · markJ 를 안 쓰므로 모두 꺼진 채 (난수도 안 씀) · 봇은 안 산다(PacingPolicy · BuyShare 0)
        public const int SalvoCap = 25;                                          // 11-14 밀집 착탄 — 셀 잔해 한도 (임시)
        public const double SalvoPer = 0.01, SalvoGatePer = 0.1, HopR0 = 160, HopRPer = 60, MarkBoomR0 = 50, MarkBoomPer = 20, MarkDroneCd = 0.15, MarkDroneDmg = 0.30;   // 11-14 첫 값 (사장님 손맛 보고 맞춤)
        int mSalvoN; double mSalvoT; Junk mLost;
        /// <summary>표식이 옮겨 간 자리 — AUTO 조종(SweepPilot)이 따라간다</summary>
        public Junk HopFrom, HopTo;
        /// <summary>원 안 잔해 수 (관문 · 투명한 것 빼고)</summary>
        int CountIn(double cx, double cy, double rad)
        {
            int n = 0; var nq = Near(cx, cy, rad);
            for (Junk j; (j = nq.Next()) != null; )
            {
                if (j.dead || j.hp <= 0 || j.fade < 0.35 || j.sig == GateSig) continue;
                double dx = j.x - cx, dy = j.y - cy; if (dx * dx + dy * dy <= rad * rad) n++;
            }
            Done(nq); return n;
        }
        /// <summary>손 조작 판 안 갱신 (SkillTick 이 부른다) — 밀집 수 다시 세기 · 표식 집결 드론</summary>
        void ManualTick(double dt)
        {
            var r = R;
            if (kSalvo > 0 && r.volleyT > 0 && r.vAim && (mSalvoT -= dt) <= 0) { mSalvoT = 0.3; mSalvoN = CountIn(r.vx, r.vy, VolleyR); }
            if (kMarkDrone > 0 && r.drones.Count > 0 && MarkJ != null)
            {   // 간격 −15%/단계 = 쿨이 그만큼 빨리 준다
                double fast = 1 / Math.Max(0.3, 1 - MarkDroneCd * kMarkDrone) - 1;
                foreach (var dr in r.drones) dr.cd -= dt * fast;
            }
        }
        /// <summary>표식 잔해가 부서짐 (SkillKill 맨 앞) — 기폭 · 이어 붙기</summary>
        void ManualKill(Junk d)
        {
            var r = R; if (r.markJ != d && mLost != d) return;
            mLost = null; if (r.markJ == d) r.markJ = null;
            if (kMarkChain > 0 && r.pend.Count < PendCap)
            {
                double br = MarkBoomR0 + MarkBoomPer * kMarkChain;
                r.pend.Add(new Blast { x = d.x, y = d.y, t = 0.05, R = br, w = true, wid = 10 });
                Emit(SwEv.Pop, d.x, d.y - 24, 0, 4, Loc.T("표식 기폭!"));
            }
            if (kMarkHop > 0)
            {
                double hr = (HopR0 + HopRPer * kMarkHop) * RadK, bd = double.MaxValue; Junk best = null;
                var nq = Near(d.x, d.y, hr);
                for (Junk j; (j = nq.Next()) != null; )
                {
                    if (j == d || j.dead || j.hp <= 0 || j.fade < 0.5 || j.sig == GateSig && !GateReady) continue;
                    double dx = j.x - d.x, dy = j.y - d.y, dd = dx * dx + dy * dy;
                    if (dd <= hr * hr && dd < bd) { bd = dd; best = j; }
                }
                Done(nq);
                if (best != null)
                {
                    r.markJ = best; HopFrom = d; HopTo = best;
                    Emit(SwEv.Beam, d.x, d.y, 0, 0, null, best.x, best.y);
                    DronesReact(r);
                }
            }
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
                if (j.dead || j.hp <= 0 || j.sig == GateSig && !GateReady || !r.junk.Contains(j)) { if (j.hp <= 0) mLost = j; r.markJ = null; return null; }   // mLost = 부서지는 중에 풀린 표식 (손 조작 연계가 이어 받음)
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
            DronesReact(r);       // 찍자마자 드론이 반응
            return best;
        }
        /// <summary>표식이 새로 찍히면 드론이 곧바로 쏜다 (찍기 · 이어 붙기 두 곳)</summary>
        static void DronesReact(SweepRun r) { foreach (var dr in r.drones) dr.cd = Math.Min(dr.cd, 0.1); }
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
            double k = 1; var r = R;
            if (r.volleyT > 0) k *= 1 + Part("vfocus");
            if (d.sig == GateSig) k *= 1 + Part("gate") + GearCurrentLine("gate");
            if (r.volleyT > 0 && r.vAim)
            {   // 🖱 11-14 손으로 고른 전탄만 — 밀집 착탄 · 관문 정조준
                SkCache();
                if (kSalvo > 0 && d.sig != GateSig && mSalvoN > 0) k *= 1 + SalvoPer * kSalvo * Math.Min(SalvoCap, mSalvoN);
                if (kSalvoGate > 0 && d.sig == GateSig) { double dx = d.x - r.vx, dy = d.y - r.vy, rr = VolleyR + Rad(d); if (dx * dx + dy * dy <= rr * rr) k *= (VolleyGateK + SalvoGatePer * kSalvoGate) / VolleyGateK; }
            }
            return k == 1 ? dmg : (int)Math.Max(1, Math.Min(DmgCap, Math.Round(dmg * k)));
        }
        /// <summary>🔩 현상금 수첩 — 표식 붙은 잔해 값 (관문 제외). 값 계산(Weapons.cs Kill)이 Pay 앞에서 부른다</summary>
        double MarkVal(Junk d, double v) => R != null && R.markJ == d && d.sig != GateSig ? v * (1 + Part("mkval")) : v;
    }
}
