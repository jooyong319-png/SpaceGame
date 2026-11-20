using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        void HoleRoll() { if (Rnd() < HoleChance * (KnotAim || EarlyAim ? 8 : 1)) OpenHole(); }   // 🪐 오르트 매듭을 겨누고 있으면 블랙홀이 잘 열린다
        /// <summary>무기가 맞았다 — 블랙홀 · ★ 내부자 거래 (share = 레이저처럼 자주 쏘는 무기는 몫을 나눈다)</summary>
        void OnHit(double share)
        {
            if (Rnd() < share) HoleRoll();
            var r = R;
        }
        /// <summary>블랙홀이 저절로 열린다 — 조준점에서 3초 빨아들이고 터진다 (하나씩만)</summary>
        void OpenHole()
        {
            var r = R;
            if (r.holding || r.holeCd > 0 || r.fuel <= 0 || (!BombsOn && !r.clean)) return;
            r.holding = true; r.holdT = 0; r.hx = r.ax; r.hy = r.ay; r.shots++;   // Release 가 하나 뺀다   // 🌀 11-15 2차 — 열릴 때 연쇄를 지우지 않는다 (전: r.chain = 0 · 연쇄 값 ×2 까지가 블랙홀마다 날아가 블랙홀을 자주 열수록 벌이가 줄었다 · 봇 bal 20 123 → 152분)
            if (!KnotAim && !EarlyAim && !r.clean) HoleSpot(r);   // 🌀 11-15 2차 — 조준점 둘레에서 잔해가 가장 빽빽한 곳 (오르트 매듭 · 첫 블랙홀 안내는 조준점 그대로)
            Emit(SwEv.SkillReady, r.hx, r.hy, 1);
        }
        readonly List<Junk> spotCand = new List<Junk>();
        public static double HoleSpotR = 1.4;   // 🌀 11-15 2차 — 조준점에서 끌어당김 반경 × 이만큼 안에서 고른다
        /// <summary>🌀 11-15 2차 사장님 「블랙홀 아쉬움」 — 조준점은 주포 · 포격이 이미 쓸고 있어 끌려오던 잔해가 도중에 다 부서졌다 (한 번에 2.7개 · 잔해 몫 0.4%) → 둘레에서 가장 빽빽한 곳에 연다</summary>
        void HoleSpot(SweepRun r)
        {
            double pr = PullR; DenseSpot(r.ax, r.ay, pr * HoleSpotR, pr * 0.45, 12, out r.hx, out r.hy);
        }
        /// <summary>🎯 11-15 2차 — (x0, y0) 에서 lim 안 잔해 몇 개를 뽑아 둘레 cr 안에 잔해가 가장 많은 자리 (없으면 그 자리). 블랙홀 · 기뢰 · 홀로 포대가 이미 쓸린 조준점 대신 빽빽한 곳에</summary>
        void DenseSpot(double x0, double y0, double lim, double cr, int tries, out double bx, out double by)
        {
            var r = R; bx = x0; by = y0; if (r.junk.Count == 0) return;
            spotCand.Clear();
            { var cq = Near(x0, y0, lim); for (Junk d; (d = cq.Next()) != null; ) { if (d.dead || d.sig >= GateSig || d.fade < 0.6) continue; double ex = d.x - x0, ey = d.y - y0; if (ex * ex + ey * ey <= lim * lim) spotCand.Add(d); } Done(cq); }   // 조준점 둘레 후보만
            int bestN = -1;
            for (int t = 0; t < tries && spotCand.Count > 0; t++)
            {
                var q = spotCand[rng.Next(spotCand.Count)];
                int c = 0; var nq = Near(q.x, q.y, cr); for (Junk d; (d = nq.Next()) != null; ) { if (d.dead || d.sig >= GateSig) continue; double dx = d.x - q.x, dy = d.y - q.y; if (dx * dx + dy * dy < cr * cr) c++; } Done(nq);
                if (c > bestN) { bestN = c; bx = q.x; by = q.y; }
            }
        }

    }
}
