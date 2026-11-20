using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        double AddFuel(double s, int source = 0) { var r = R; if (r.endT > 0 || r.fuel <= 0) return 0;   /* 10-16 사장님 「끝났는데 연료를 먹으면 살아나」 — 바닥난 뒤엔 안 채운다 */ double room = Math.Max(0, r.max * 0.35 - r.fuelRecovered); s = Math.Min(s, Math.Min(room, r.max - r.fuel)); if (s <= 0) return 0; r.fuelGot += s; r.fuelRecovered += s; r.fuelBy[source] += s; r.fuel += s; return s; }

        void Pay(Junk d, int src, double v, double x, double y, bool coin)
        {
            var r = R;
            if (v <= 0) return;
            v *= BotEarn; DbgPayK[d.k] += v;
            if (d.att == Att.Tag && S.bill < Bills.Length)
            {
                double toBill = v * 1.5;
                r.toBill += toBill; r.cTag++;
                SetBillLeft(BillLeft - toBill);   // 🧾 11-19 남은 금액은 k_eco 전 값으로
                Emit(SwEv.Coin, x, y, toBill, 3);
                return;
            }
            double cutAmt = Math.Min(v * Cut, S.debt), got = v - cutAmt;
            S.cash += got; r.cut += cutAmt; S.debt -= cutAmt;
            if (src == 0) r.earnClaw += got; else if (src == 1) r.earnDrone += got; else r.earnBlast += got;
            if (coin) Emit(SwEv.Coin, x, y, got, src + (cutAmt > 0 ? 10 : 0));
        }

        void ChainPay()
        {   // 💰 연쇄가 끝나면 이번 연쇄로 더 붙은 돈을 한꺼번에 보여 준다 (돈은 부술 때 이미 들어갔다)
            var r = R; if (r == null || r.chainBank < 1) { if (r != null) r.chainBank = 0; return; }
            double v = r.chainBank; r.chainBank = 0;
            Emit(SwEv.ChainPay, r.chainX, r.chainY, v, r.chain);
        }
    }
}
