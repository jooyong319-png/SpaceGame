using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // ───────────────────────── 🧾 우주선 할부 여섯
        public struct Bill { public string t, perk; public double m, credit; }
        public static readonly Bill[] Bills =
        {
            new Bill { t = Loc.T("우주선 할부 1차"),        m = 40, credit = 5,  perk = Loc.T("우주선 지분 1/6") },
            new Bill { t = Loc.T("우주선 할부 2차"),        m = 300000, credit = 11, perk = Loc.T("우주선 지분 2/6") },   // 153만
            new Bill { t = Loc.T("우주선 할부 3차"),        m = 6.5e7, credit = 24, perk = Loc.T("우주선 지분 3/6") },   // 3.3억
            new Bill { t = Loc.T("우주선 할부 4차"),        m = 1.57e9, credit = 34, perk = Loc.T("우주선 지분 4/6") },   // 80억
            new Bill { t = Loc.T("우주선 할부 5차"),        m = 9.8e10, credit = 60, perk = Loc.T("우주선 지분 5/6") },   // 5000억
            new Bill { t = Loc.T("우주선 할부 6차 · 완납"), m = 3.14e12, credit = 0,  perk = Loc.T("우주선 지분 6/6 · 청산 출동") },
        };
        /// <summary>🧾 11-19 전 청구서 15장 수 (옛 저장 이관 · 행성 순위로 정하던 「몇 장째」 대신 RouteBill)</summary>
        public const int OldBillCount = 15;

    }
}
