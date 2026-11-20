using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // ───────────────────────── 🛠 격납고 (09-26 사장님 「파산에 힘을 — 신용으로 배 기본 무기 + 뱀서처럼 패시브」 · 시안 QmnALcrcZVthDjXqeWCY21)
        public struct Upg { public string id, name, desc; public int max; public double cost; }
        public static readonly Upg[] Ups =
        {
            new Upg { id = "dmg",   name = Loc.T("화력"),      desc = Loc.T("모든 무기 피해 +8%"),            max = 8, cost = 2 },
            new Upg { id = "fuel",  name = Loc.T("연료"),      desc = Loc.T("연료 용량 +5%"),                 max = 6, cost = 2 },
            new Upg { id = "rad",   name = Loc.T("범위"),      desc = Loc.T("주포 범위 +4%"),              max = 6, cost = 2 },
            new Upg { id = "cash",  name = Loc.T("시작 오르브"),   desc = Loc.T("새 회사 시작 오르브 +60"),   max = 3, cost = 3 },
            new Upg { id = "luck",  name = Loc.T("행운"),      desc = Loc.T("치명타 확률 +3%"),               max = 6, cost = 3 },
            new Upg { id = "val",   name = Loc.T("시세"),      desc = Loc.T("잔해 값 +6%"),                   max = 8, cost = 3 },
            new Upg { id = "due",   name = Loc.T("청구 기한"), desc = Loc.T("첫 할부 기한 +1판"),             max = 2, cost = 6 },
            new Upg { id = "loan",  name = Loc.T("대출 한도"), desc = Loc.T("대출 한도 +20%"),                max = 3, cost = 3 },
            new Upg { id = "shop",  name = Loc.T("가게 할인"), desc = Loc.T("가게 값 −5%"),                   max = 3, cost = 3 },
            new Upg { id = "gate",  name = Loc.T("관문 파쇄"), desc = Loc.T("관문에 주는 피해 +10%"),         max = 6, cost = 3 },
            new Upg { id = "chain", name = Loc.T("연쇄 반경"), desc = Loc.T("폭발 · 연쇄 반경 +6%"),          max = 6, cost = 3 },
            new Upg { id = "key",   name = Loc.T("예비 코어"), desc = Loc.T("새 회사 시작 코어 +1"),  max = 2, cost = 8 },
        };
        public const int UpCount = 12;
        public const double UpGrow = 1.5, CreditK = 2;                          // 단계마다 값 ×1.5 · 파산 신용 = 쌓인 신용 × 2 (봇으로 맞춤)
        public int Up(int i) => M.up != null && i < M.up.Length ? M.up[i] : 0;
        public static int UpCostAt(int i, int l) => (int)Math.Round(Ups[i].cost * Math.Pow(UpGrow, l));
        public int UpCost(int i) => Up(i) < Ups[i].max ? UpCostAt(i, Up(i)) : -1;
        public bool BuyUp(int i) { int c = UpCost(i); if (c < 0 || M.credit < c) return false; M.credit -= c; M.up[i]++; GrantStartUps(); return true; }
        /// <summary>🛠 10-31 파산 직후 산 시작 강화도 이번 회사에 — 출동 전이면 아직 안 준 단계만 준다 (환불 뒤 다시 사도 두 번 받지 않는다)</summary>
        void GrantStartUps()
        {
            var g = S.startUp; if (S.runs > 0 || g == null || g.Length != 3) return;
            if (Up(3) > g[0]) { S.cash += 60 * (Up(3) - g[0]); g[0] = Up(3); }
            if (Up(11) > g[1]) { S.keys += Up(11) - g[1]; g[1] = Up(11); }
            if (Up(6) > g[2]) { S.billDue += Up(6) - g[2]; g[2] = Up(6); }
        }
        public int UpSpent { get { int t = 0; for (int i = 0; i < UpCount; i++) for (int l = 0; l < Up(i); l++) t += UpCostAt(i, l); return t; } }
        public void RefundUps() { M.credit += UpSpent; for (int i = 0; i < UpCount; i++) M.up[i] = 0; }   // 언제든 전부 돌려받아 다시 짠다

    }
}
