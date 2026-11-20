using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        public static double HoleBlastR = 90, HoleBlastK = 2; bool holeBlast;   // 🌀 11-15 2차 블랙홀이 터질 때 폭발 — 반경 60 → 90 · 피해 ×2 (폭발당 11개 · 잔해 몫 0.5%)
        public static double WeapBlastK = 4;   // 💣 11-15 기뢰 · 자석 폭발 피해 배수 — 폭발 한 번이 연쇄 폭발의 1/20 (봇 잔해 몫 0.5% · 0%) 이라 「찍어도 모름」
        public static readonly long[] DbgBlastN = new long[DmgCatN], DbgBlastHit = new long[DmgCatN]; public static long DbgMineLay, DbgMineDrop; public static readonly double[] DbgBlastD = new double[DmgCatN];
        void DoBlast(double x, double y, double Rb, bool chainable = true)
        {
            Rb *= RadK;                                                         // 🗺 11-13 맵 √배 — 폭발 R 은 기본 값으로 넣는다 (탱크 · 기뢰 · 블랙홀 · 연쇄 …)
            Emit(SwEv.Blast, x, y, Rb, redBlast ? 2 : 0);                    // k 2 = 빨간 폭발 — 그림 하나로
            int bd = BlastDmg; if (blastW && (dmgCat == 4 || dmgCat == 7)) bd = (int)Math.Min(DmgCap, (double)bd * WeapBlastK); if (holeBlast) bd = (int)Math.Min(DmgCap, (double)bd * HoleBlastK); if (dmgCat >= 0 && dmgCat < DbgBlastN.Length) { DbgBlastN[dmgCat]++; DbgBlastD[dmgCat] += bd; }   // 📊 봇 진단 — 폭발 수 · 한 번 피해
            var nq = Near(x, y, Rb);                                            // 🗺 격자 — 잔해 1000개 · 폭발 수십 개/틱
            for (Junk d; (d = nq.Next()) != null; )
            {
                if (d.dead || d.fade < 0.35) continue;              // 막 스며든 것은 아직 안 맞는다
                double dx = d.x - x, dy = d.y - y, rr = Rb + Rad(d);
                if (dx * dx + dy * dy > rr * rr) continue;
                if (d.sig == GateSig && !GateReady) continue;                        // 🛡 방어막
                if (dmgCat >= 0 && dmgCat < DmgCatN) DbgBlastHit[dmgCat]++;   // 📊 11-15 폭발 한 번에 맞은 수
                if (Types[d.k].big) { tallyGate = d.sig == GateSig; int bh = d.sig == GateSig && GateBoost ? 5 : 3; if (d.sig == GateSig && GatePatK != 1) bh = Math.Max(1, (int)Math.Round(bh * GatePatK)); Tally(Math.Min(bh, Math.Max(0, d.hp)), 2); d.hp -= bh; d.hit = 0.15; if (d.hp <= 0) Kill(d, 2, 1); }   // 🪐 대적점 · 돌풍 중 관문은 폭발도 ×1.5 (3 → 5)
                else { Tally(Math.Min(bd, Math.Max(0, d.hp)), 2); StopAdd(d, bd); d.hp -= bd; d.hit = 0.15; if (d.hp <= 0) Kill(d, 2, 1); }
            }
            Done(nq);
        }

    }
}
