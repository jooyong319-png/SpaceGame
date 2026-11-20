using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // ───────────────────────── 🧾 우주선 할부 여섯 (11-19 사장님 「청구서를 다 내면 완납 · 우주선이 내 것」 · wiki/plan-bills-1119.md)
        //    전: 청구서 15장(행성마다 한 장 · 관문 방어막) → 할부 6장 · 언제든 일부 납부(PayPart) · 기한에 남으면 대출(회사마다 3번) · 넘기면 파산
        //    기한(출동 판 수)은 봇 기준 1차 10분 · 2차 30 · 3차 50 · 4차 70 · 5차 90 · 6차 115분 근처 · 금액은 그 구간 벌이의 대부분 (BillK 로 맞춤)
        public struct Bill { public string t, perk; public double m, credit; public int due; }
        public static readonly Bill[] Bills =
        {
            new Bill { t = Loc.T("우주선 할부 1차"),        m = 40,      due = 13, credit = 5,  perk = Loc.T("우주선 지분 1/6") },   // 204 · 첫 회사 기한은 FirstBillDue
            new Bill { t = Loc.T("우주선 할부 2차"),        m = 300000,  due = 22, credit = 11, perk = Loc.T("우주선 지분 2/6") },   // 153만
            new Bill { t = Loc.T("우주선 할부 3차"),        m = 6.5e7,   due = 14, credit = 24, perk = Loc.T("우주선 지분 3/6") },   // 3.3억
            new Bill { t = Loc.T("우주선 할부 4차"),        m = 1.57e9,  due = 13, credit = 34, perk = Loc.T("우주선 지분 4/6") },   // 80억
            new Bill { t = Loc.T("우주선 할부 5차"),        m = 9.8e10,  due = 10, credit = 60, perk = Loc.T("우주선 지분 5/6") },   // 5000억
            new Bill { t = Loc.T("우주선 할부 6차 · 완납"), m = 3.14e12, due = 10, credit = 0,  perk = Loc.T("우주선 지분 6/6 · 청산 출동") },   // 16조 · 대출 안 됨
        };
        /// <summary>🧾 11-19 전 청구서 15장 수 (옛 저장 이관 · 행성 순위로 정하던 「몇 장째」 대신 RouteBill)</summary>
        public const int OldBillCount = 15;

    }
}
