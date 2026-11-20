using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        public static double MineTrig = 22, MineR = 120, MineSpot = 140;   // 💣 11-15 2차 — 기뢰가 터지는 거리 (전 18) · 폭발 반경 45 → 120 (90 = 폭발당 3.8개 · 잔해 몫 3.8% · 120 = 5.2% · 150 + 발동 0.24 = 5.7% 지만 봇 완납 116 → 132분 · 파산 2 → 3/20 · 60 에서도 폭발당 맞음 2.8개 · 판이 성겨 궤도 포격도 2.9개 · 대신 포격은 폭발 수가 기뢰의 10배)
        void MineLay()
        {
            var r = R; int u = Lv("w_mine_u");
            int cap = 3 + (u >= 1 ? 2 : 0) + We("mine");
            if (r.mines.Count >= cap) { var old = r.mines[0]; r.mines.RemoveAt(0); DbgMineDrop++; if (old.t <= 0) r.pend.Add(new Blast { mul = old.mul, wid = 4, x = old.x, y = old.y, t = 0.01, R = old.R, w = true }); }   // 💣 11-15 2차 — 밀려난 기뢰는 그 자리에서 터진다 (전: 그냥 사라져 깔린 것의 61%가 헛것 · 잔해 몫 0.5%)
            DenseSpot(r.ax, r.ay, MineSpot * Math.Max(1, RadK), 40 * Math.Max(1, RadK), 6, out double mx, out double my);   // 💣 11-15 2차 — 조준점(주포가 이미 쓸어 빈 곳) 대신 둘레 빽빽한 곳에 깐다 (폭발당 맞음 2.4개 · 연쇄 폭발 12~15개)
            DbgMineLay++; r.mines.Add(new Blast { mul = wMul, x = mx, y = my, t = 0.4, life = 18 + GearWeaponLine(4, "duration"), R = (MineR + 0.25 * ClawR / RadK) * (u >= 2 ? 1.4 : 1) * (1 + 0.15 * We("mine")) });
            Emit(SwEv.Ring, mx, my, 18, 3);
        }
        public static double MineFragR = 2.4, MineFragK = 0.6, MineFragBigK = 0.5; public static int MineFragN = 12;   // 💣 11-15 3차 파편 기뢰 — 터질 때 폭발 반경 ×2.4 안 (폭발에 안 닿은) 잔해 12개에 파편 · 한 개 폭발 피해의 60% (2차: 반경 · 발동률만 올리면 판이 성겨 폭발당 맞음 5.5개 · 잔해 몫 5.2% · 끌어당김 · 터짐 지연 · 연쇄 기폭은 시험해 보니 끌어 모은 덩어리를 포격 · 주포가 먼저 가져가 2.6~5.6% · 파편 6개 7.0% · 12개 7.4% · 피해 ×1.7 이나 발동률 0.24 는 그대로(이미 한 번에 부숨) · 포격 범위 ×0.85 와 같이 bal 20 8.1% · 형태별 5~10%)
        readonly List<(double dd, Junk d)> fragPick = new List<(double dd, Junk d)>();
        /// <summary>💣 11-15 3차 — 기뢰가 터질 때 둘레로 파편이 튄다. 폭발 원 밖 · 파편 원 안에서 가까운 것부터 (관문 · 생성기 · 막 스며드는 것은 빼고)</summary>
        void MineFrag(double x, double y, double R0, double mul)
        {
            if (MineFragN <= 0 || MineFragK <= 0) return;
            var r = R; double rb = R0 * RadK * BlastK, rf = rb * MineFragR;
            fragPick.Clear();
            var nq = Near(x, y, rf);
            for (Junk d; (d = nq.Next()) != null; )
            {
                if (d.dead || d.sig >= GateSig || d.fade < 0.35) continue;
                double dx = d.x - x, dy = d.y - y, dd = dx * dx + dy * dy, rin = rb + Rad(d);
                if (dd <= rin * rin || dd > rf * rf) continue;
                fragPick.Add((dd, d));
            }
            Done(nq);
            if (fragPick.Count == 0) return;
            fragPick.Sort((p, q) => p.dd.CompareTo(q.dd));
            int dmg = (int)Math.Max(1, Math.Min(DmgCap, BlastDmg * WeapBlastK * MineFragK * mul)), sv = dmgCat; dmgCat = 4;
            for (int k = 0; k < Math.Min(MineFragN, fragPick.Count); k++)
            {
                var tg = fragPick[k].d; if (tg.dead) continue;
                Hit(tg, Types[tg.k].big ? Math.Max(1, (int)(dmg * MineFragBigK)) : dmg, 2, false);   // 큰 잔해엔 줄여서 (GPT 「바깥 파편이 큰 잔해를 본체 폭발보다 잘 부숨」 · 아예 빼면 기뢰 몫 9 → 6.9%)
                Emit(SwEv.Shell, x, y, 0, 2, null, tg.x, tg.y);                  // 화면: 기뢰 자리 → 맞은 잔해로 튀는 불똥 (k 2)
            }
            dmgCat = sv;
        }
        /// <summary>🔗 11-09 맞물림 — 주포 분열 포탄 폭발에 닿은 기뢰는 바로 터진다 (GPT 규칙 4 · 예비 포신 분열 + 기뢰)</summary>
        void MinesDetonate(double x, double y, double rad)
        {
            var r = R;
            for (int i = r.mines.Count - 1; i >= 0; i--)
            {
                var m = r.mines[i]; double dx = m.x - x, dy = m.y - y; if (dx * dx + dy * dy > (rad + 18) * (rad + 18)) continue;
                r.mines.RemoveAt(i);
                r.pend.Add(new Blast { mul = m.mul, wid = 4, x = m.x, y = m.y, t = 0.06, R = m.R, w = true });
            }
        }
        void Mines(double dt)
        {
            var r = R; if (r.mines.Count == 0) return;
            bool awk = Lv("w_mine_a") > 0;
            for (int i = r.mines.Count - 1; i >= 0; i--)
            {
                var m = r.mines[i];
                if (m.life > 0) { m.life -= dt; if (m.life <= 0) { r.mines.RemoveAt(i); continue; } }
                if (m.t > 0) { m.t -= dt; continue; }
                bool boom = false;
                { double tr = MineTrig * Math.Max(1, RadK); var nq = Near(m.x, m.y, tr); for (Junk d; (d = nq.Next()) != null; ) { if (d.dead || d.fade < 0.35) continue; double dx = d.x - m.x, dy = d.y - m.y, lim = tr + 0.5 * Rad(d); if (dx * dx + dy * dy < lim * lim) { boom = true; break; } } Done(nq); }   // 🗺 격자   // 💣 11-15 2차 — 닿는 거리 18 → 22 · 맵 배율 · 잔해 크기 반 (큰 맵에서 잔해가 기뢰 옆을 스쳐 지나갔다)
                if (!boom) continue;
                r.mines.RemoveAt(i);
                r.pend.Add(new Blast { mul = m.mul, wid = 4, x = m.x, y = m.y, t = 0.01, R = m.R, w = true });
                OnHit(1);
            }
            // 각성 — 기뢰끼리 레이저 울타리 (지나가는 것을 태운다)
            if (awk && r.mines.Count >= 2)
            {
                r.fenceT -= dt; if (r.fenceT > 0) return; r.fenceT = 0.2;
                for (int i = 0; i + 1 < r.mines.Count; i++)
                {
                    var a = r.mines[i]; var b = r.mines[i + 1];
                    double ux = b.x - a.x, uy = b.y - a.y, L = Math.Sqrt(ux * ux + uy * uy); if (L < 1) continue; ux /= L; uy /= L;
                    for (int ji = 0, jn = r.junk.Count; ji < jn && ji < r.junk.Count; ji++)
                    {
                        var d = r.junk[ji]; if (d.dead) continue;
                        double px = d.x - a.x, py = d.y - a.y, t = px * ux + py * uy; if (t < 0 || t > L) continue;
                        if (Math.Abs(px * uy - py * ux) > 8 + Rad(d)) continue;
                        Hit(d, Math.Max(1, RoundP(Pow * 0.5)), 0, true);
                    }
                    Emit(SwEv.Laser, a.x, a.y, 3, 16, null, b.x, b.y);
                }
            }
        }

    }
}
