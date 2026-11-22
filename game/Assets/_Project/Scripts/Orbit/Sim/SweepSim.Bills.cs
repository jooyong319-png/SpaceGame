using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 🧾 청구서 · 파산 · 경력 · 항로 · 의뢰 · 궤도일보 (09-28 나눔)
    public sealed partial class SweepSim
    {
        // ───────────────────────── 청구서 · 파산 · 경력
        public bool PayBill()
        {
            if (!R.over || S.bill >= Bills.Length || S.cash < BillAmount) return false;
            Spend.bill += BillAmount;
            double paidAmount = BillAmount; S.cash -= paidAmount; Audit("bill_paid", -paidAmount);
            FinishBill();
            return true;
        }

        void FinishBill()
        {
            var b = Bills[S.bill];
            S.creditPending += b.credit;
            S.bill++; Audit("bill_finished");                                              // Physical rewards come from regional salvage.
            GearReward(1, -1, "gear_bill");
            S.billAmount = -1;
            Emit(SwEv.BillPaid, 0, 0, S.bill, 0, b.t + Loc.T(" 납부 완료 · ") + b.perk);
            CheckClean();
        }

        /// <summary>📍 11-09 진행 기록 — 이 일이 처음이면 총 플레이 분 · 회사 · 판을 남긴다 (회사 기록 history 와 같은 시계 M.playSeconds)</summary>
        public void Mark(string key)
        {
            if (M.milestones == null) M.milestones = new List<Milestone>();
            foreach (var m in M.milestones) if (m.key == key) return;
            M.milestones.Add(new Milestone { key = key, minutes = M.playSeconds / 60, company = M.company, run = S.runs });
        }
        /// <summary>🧾 11-19 옛 「낸 청구서 수」(15장 · 행성마다 한 장) 자리 — 할부가 6장이 된 뒤 잔해 수 · 부품 등급 · 가게 전설처럼 「몇 장째」로 정하던 것은 최전선 행성 순위로 (완납 · 무한 궤도 = 15)</summary>
        public int RouteBill => M.endless || S.bill >= Bills.Length || M.cleanReady ? OldBillCount : Math.Min(OldBillCount, ZoneOpen);
        // 🧾 11-19 옛 저장(청구서 15장) → 할부 6장 — 이미 낸 청구서 돈으로 할부를 앞에서부터 채운다 (남는 돈은 지금 할부에 일부 납부로)
        public const int BillsV = 1;                                             // 저장 판 — 0 옛 15장 · 1 할부 6장 (SweepGame 이 저장 글에 billV 가 없으면 0)
        static readonly double[] OldBillMoney = { 250, 2600, 8000, 1500012, 32380212, 110231604, 325515054, 787498268, 3358468575, 8019648000, 40945668750, 163790707500, 818964783000, 10237543344000, 29835045900000 };   // 11-18 청구서 15장 금액 (행성 값 배수 포함 · k_eco 전)
        static double BillBase(int i) => Math.Round(Bills[i].m * BillMul * BillK[i]);
        /// <summary>옛 청구서 n장 낸 돈으로 채울 수 있는 할부 수 (회사 기록 · 이관)</summary>
        public static int NewBillOf(int oldBill, out double rest)
        {
            rest = 0; if (oldBill >= OldBillCount) return Bills.Length;
            double paid = 0; for (int i = 0; i < Math.Max(0, oldBill) && i < OldBillMoney.Length; i++) paid += OldBillMoney[i];
            int nb = 0; while (nb < Bills.Length - 1 && paid >= BillBase(nb)) { paid -= BillBase(nb); nb++; }
            rest = paid; return nb;
        }
        void BillsMigrate(int paidOldBills)
        {
            if (!M.flags.Contains("bv6"))
            {   // 메타 — 지난 회사 기록의 「몇 장째에서 파산」
                M.flags.Add("bv6");
                if (M.history != null) foreach (var h in M.history) h.bill = h.won ? Bills.Length : NewBillOf(h.bill, out _);
            }
            if (S.billV >= BillsV) return;
            S.billV = BillsV;
            int ob = paidOldBills; double rest; int nb = NewBillOf(ob, out rest);
            if (ob < OldBillCount && ob >= 0 && ob < OldBillMoney.Length && S.billAmount >= 0) rest += Math.Max(0, OldBillMoney[ob] - S.billAmount);   // 압류 딱지로 깎아 둔 몫
            S.bill = nb; S.overdue = false; S.overRuns = 0; S.billAmount = -1;
            if (nb < Bills.Length)
            {
                if (rest > 0) S.billAmount = Math.Max(1, BillBase(nb) - rest);
            }
            Audit("bills6_migrate", 0, "bill=" + ob + "->" + nb + ";rest=" + Math.Round(rest));
        }
        public bool Bankrupt()
        {
            if (!R.over || !CanBankrupt) return false;
            if (S.endFail) { M.endless = false; M.depth = 0; }                   // ∞ 무한 궤도 끝 — 최고 층(bestDepth)은 남긴다
            M.history.Add(new PastCompany { company = M.company, bill = S.bill, runs = S.runs, minutes = (M.playSeconds - S.startedAt) / 60 });
            Mark("first_bankrupt");
            M.credit += S.creditPending * CreditK;
            M.bankrupt++;
            M.company++;
            double carry = Lv("x_bh_eco") > 0 ? Math.Floor(S.cash * 0.1) : 0; int keepPart = -1;
            if (Lv("x_bh_eco") > 0 && S.parts != null) foreach (var pid in S.parts) if (pid >= 0 && (keepPart < 0 || Parts.Defs[pid].rar > Parts.Defs[keepPart].rar)) keepPart = pid;
            Audit("bankrupt"); var pendingEconomy = S.economy; int pendingSequence = S.economySeq;
            S = new SweepState { economy=pendingEconomy, economySeq=pendingSequence, startedAt = M.playSeconds, layout = 2 };
            if (carry > 0) S.cash += carry;
            S.keys += Up(11); S.cash += 60 * Up(3); S.startUp = new[] { Up(3), Up(11), Up(6) }; ApplyPerm();
            if (keepPart >= 0) S.parts[Parts.Defs[keepPart].slot] = keepPart;   // ◆ 파산 보험 — 돈 10% · 제일 좋은 부품 하나
            InitSalvage();
            GearMigrate();
            InitExpedition(false);
            M.careerOpen = true;
            Preview();
            Emit(SwEv.Bankrupt, 0, 0, M.company, 0, Loc.T("주식회사 궤도 청소부 (") + (M.company - 1) + Loc.T("대) · 파산 · 신용 ") + M.credit);
            return true;
        }


        public void CloseCareer() { M.careerOpen = false; }

        public void SetOrbit(int i) { if (R.over && i >= 0 && i < Orbits.Length && Open(i) && i != S.orbit) { S.orbit = i; RollContract(); Preview(); } }

        public void RollContract() => S.contract = -1;                         // 의뢰를 사용하지 않아 저장 상태를 '없음'으로 둔다.


    }
}
