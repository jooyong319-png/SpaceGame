using System;
using System.Linq;
using SalvageRun.Orbit.Sim;

// 🧪 11-21 리팩토링 5단계 — 우주선 할부 6장 시험 (wiki/plan-bills-1119.md)
//    일부 납부 정확히 0 · 남은 금액보다 많이 · 대출 3번 뒤 6차 미납 파산 · 대출금 떼기 · 지분 n/6 · 납부일 판 수
static class BillChecks
{
    static SweepSim AtBill(int seed, int bill, double cash)
    {
        var s = new SweepSim(null, null, seed);
        s.S.bill = bill; s.S.billAmount = -1; s.S.billDue = bill < SweepSim.Bills.Length ? SweepSim.Bills[bill].due : 0; s.S.cash = cash;
        return s;
    }

    public static void Run(Action<string> fail)
    {
        PartsExact(fail); Overpay(fail); LoansThenBankrupt(fail); DebtCut(fail); Share(fail); DueRuns(fail); NextCompanyDue(fail);
    }

    // ── 일부 납부를 여러 번 해서 정확히 0 → 다음 할부 (k_eco 1.1배 소수 금액 포함)
    static void PartsExact(Action<string> fail)
    {
        double[] w = { .1, .2, .05, .15, .3, .1 };
        foreach (bool eco in new[] { false, true })
            for (int bill = 0; bill < SweepSim.Bills.Length; bill++)
            {
                var s = AtBill(900 + bill, bill, 0);
                if (eco) s.S.lv[SweepSim.NodeAt("k_eco")] = 1;
                double full = s.BillFull, paid = 0; s.S.cash = Math.Ceiling(full);
                string tag = $"일부 납부 {bill + 1}차{(eco ? " k_eco" : "")}";
                foreach (double f in w)
                {
                    double amt = Math.Floor(full * f);
                    if (!s.PayPart(amt)) { fail(tag + ": 조각 납부 거절"); break; }
                    paid += amt;
                    if (s.S.bill != bill || Math.Abs(s.BillLeft - (full - paid)) > 1e-6 * Math.Max(1, full) || Math.Abs(s.BillPaid + s.BillLeft - full) > 1e-6 * Math.Max(1, full)) fail($"{tag}: 남은 금액 {s.BillLeft} (기대 {full - paid})");
                }
                double rest = Math.Ceiling(s.BillLeft);
                if (!s.PayPart(rest)) { fail(tag + ": 마지막 조각 거절"); continue; }
                if (s.S.bill != bill + 1 || s.S.billAmount != -1 || s.S.cash < -1e-9 || s.S.cash >= 1) fail($"{tag}: 마지막 조각 뒤 할부 {s.S.bill} · 남은 표시 {s.S.billAmount} · 돈 {s.S.cash}");
                double nextFull = bill + 1 < SweepSim.Bills.Length ? s.BillFull : 0;
                if (s.BillLeft != nextFull || s.BillPaid != 0) fail($"{tag}: 다음 할부가 새로 시작하지 않음 (남음 {s.BillLeft} · 낸 것 {s.BillPaid})");
            }
    }

    // ── 남은 금액보다 많이 · 가진 돈보다 많이 · 0 · 판 중 · 완납 뒤
    static void Overpay(Action<string> fail)
    {
        var s = AtBill(910, 2, 0); double full = s.BillFull; s.S.cash = full * 5;
        s.PayPart(Math.Floor(full * .25)); double left = s.BillLeft, cash0 = s.S.cash;
        if (!s.PayPart(full * 4) || s.S.bill != 3 || Math.Abs(s.S.cash - (cash0 - Math.Ceiling(left))) > 1e-6 || s.S.billAmount != -1 || s.BillLeft != s.BillFull)
            fail($"많이 내기: 남은 만큼만 · 다음 할부는 손 안 댐 (할부 {s.S.bill} · 돈 {s.S.cash} · 남음 {s.BillLeft}/{s.BillFull})");
        s.S.cash = 1000.7; double l3 = s.BillLeft;
        if (!s.PayPart(1e30) || Math.Abs(s.S.cash - 0.7) > 1e-9 || s.BillLeft != l3 - 1000 || s.S.bill != 3) fail("많이 내기: 가진 돈(정수)만큼만");
        s.S.cash = 500; double l4 = s.BillLeft;
        if (s.PayPart(0) || s.PayPart(-5) || s.PayPart(0.9) || s.S.cash != 500 || s.BillLeft != l4) fail("0 · 음수 · 1 미만 납부는 거절");
        s.S.cash = 0; if (s.PayPart(100)) fail("돈 0 인데 납부");
        s.S.cash = 500;
        foreach (double bad in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
            if (s.PayPart(bad) || s.S.cash != 500 || s.BillLeft != l4 || double.IsNaN(s.S.cash)) fail($"NaN · 무한대 납부는 거절 ({bad} → 돈 {s.S.cash} · 남음 {s.BillLeft})");   // 11-21
        s.S.cash = 500; s.StartRun();
        if (!s.R.over && (s.PayPart(100) || s.S.cash != 500)) fail("출동 중 납부");
        int n = 0; while (!s.R.over && n++ < 200000) s.Tick(.1, 600, 360, true, false);
        var done = AtBill(911, SweepSim.Bills.Length, 1e20);
        if (done.PayPart(100) || done.BillLeft != 0 || done.BillFull != 0 || done.S.cash != 1e20) fail("완납 뒤 납부");
    }

    // ── 대출은 회사마다 3번 · 마지막(6차)엔 대출 없음 → 다 쓰고 6차 미납이면 파산
    static void LoansThenBankrupt(Action<string> fail)
    {
        var s = AtBill(920, 1, 0);
        for (int b = 1; b <= 3; b++)
        {
            s.S.overdue = true; s.S.billDue = 0; s.S.cash = Math.Floor(s.BillFull * .25);
            double need = s.BillLeft - s.S.cash, debt0 = s.S.debt;
            if (s.LoanCap < need) fail($"대출 {b}번째: 한도 {s.LoanCap} < 모자란 {need}");
            if (!s.LoanAndPay()) { fail($"대출 {b}번째: 대출로 납부 실패"); return; }
            if (s.S.bill != b + 1 || s.S.loanN != b || s.LoansLeft != 3 - b || Math.Abs(s.S.debt - (debt0 + Math.Ceiling(need) * SweepSim.LoanMult)) > 1e-6 * s.S.debt || s.S.cash < 0 || s.S.cash >= 1 || s.S.overdue || s.S.billDue != SweepSim.Bills[b + 1].due + s.Lv("e_talk"))
                fail($"대출 {b}번째: 할부 {s.S.bill} · 대출 {s.S.loanN} · 빚 {s.S.debt} · 돈 {s.S.cash} · 연체 {s.S.overdue} · 기한 {s.S.billDue}");
        }
        s.S.overdue = true; s.S.billDue = 0; s.S.cash = Math.Floor(s.BillFull * .25);
        if (s.LoanCap != 0 || s.LoanAndPay() || s.S.bill != 4 || s.S.loanN != 3 || !s.CanBankrupt) fail("대출 3번 뒤 5차: 더 못 빌림 · 파산 가능");
        s.S.cash = s.BillFull; s.PayPart(s.S.cash);
        if (s.S.bill != 5) { fail("대출 3번 뒤 5차 납부 준비"); return; }
        s.S.overdue = true; s.S.billDue = 0; s.S.cash = Math.Floor(s.BillFull * .9);
        int company = s.M.company;
        if (s.LoanCap != 0 || s.LoanAndPay() || s.S.bill != 5 || !s.CanBankrupt) fail("6차 미납: 대출 없음 · 납부 실패 · 파산 가능");
        if (!s.Bankrupt()) { fail("6차 미납: 파산 안 됨"); return; }
        var h = s.M.history.LastOrDefault();
        if (s.M.company != company + 1 || s.M.bankrupt != 1 || h == null || h.bill != 5 || h.won) fail($"6차 미납 파산: 회사 {s.M.company} · 기록 할부 {h?.bill}");
        if (s.S.bill != 0 || s.S.loanN != 0 || s.S.debt != 0 || s.S.overdue || s.GearMain == null || s.S.gearV != 1) fail("파산 뒤 새 회사: 할부 0 · 대출 0 · 빚 0 · 주포");

        var last = AtBill(921, 5, 0);
        last.S.overdue = true; last.S.billDue = 0; last.S.cash = 1;
        if (last.LoanCap != 0 || last.LoanAndPay() || last.S.loanN != 0) fail("6차: 대출을 안 썼어도 대출 없음");
        last.S.cash = last.BillFull;
        if (!last.LoanAndPay() || last.S.bill != 6 || last.CanBankrupt || last.S.loanN != 0) fail("6차: 돈 있으면 대출 없이 완납 · 파산 불가");
        var rich = AtBill(922, 2, 0); rich.S.overdue = true; rich.S.cash = rich.BillFull + 10;
        if (!rich.LoanAndPay() || rich.S.loanN != 0 || rich.S.debt != 0 || rich.S.cash != 10) fail("돈이 넉넉하면 LoanAndPay 는 대출 없이 납부");
    }

    // ── 대출금 떼기 — 빚이 있으면 판 벌이에서 CutRate 만큼 (빚보다 많이 안 뗌)
    static void DebtCut(Action<string> fail)
    {
        var s = AtBill(930, 0, 0); s.S.debt = 1e6; double d0 = s.S.debt;
        GearEdgeChecks.RunToEnd(s);
        var r = s.R;
        if (r.cut <= 0) fail("대출금 떼기: 빚이 있는데 안 뗌");
        if (Math.Abs(d0 - s.S.debt - r.cut) > 1e-6 * Math.Max(1, r.cut)) fail($"대출금 떼기: 뗀 돈 {r.cut} ≠ 준 빚 {d0 - s.S.debt}");
        double ratio = r.cut / Math.Max(1e-9, r.Earned + r.cut);
        if (Math.Abs(ratio - s.CutRate) > 1e-9) fail($"대출금 떼기: 비율 {ratio:0.######} (기대 {s.CutRate})");
        if (!s.S.loanLog.Exists(l => l.kind == 1 && Math.Abs(l.amt - r.cut) < 1e-6)) fail("대출금 떼기: 대출 내역에 남음");

        var t = AtBill(931, 0, 0); t.S.debt = 1;
        GearEdgeChecks.RunToEnd(t);
        if (t.R.Earned + t.R.cut < 5) fail("대출금 떼기 준비: 판 벌이가 너무 작음");
        else if (t.S.debt < 0 || t.S.debt > 1e-9 || Math.Abs(t.R.cut - 1) > 1e-9) fail($"대출금 떼기: 빚 1 은 1 만 뗌 (뗀 {t.R.cut} · 남은 빚 {t.S.debt})");

        var u = AtBill(932, 0, 0);
        GearEdgeChecks.RunToEnd(u);
        if (u.R.cut != 0 || u.S.debt != 0) fail("대출금 떼기: 빚 없으면 0");

        var v = AtBill(933, 1, 40); v.S.debt = 100;
        if (!v.RepayDebt() || v.S.debt != 60 || v.S.cash != 0) fail("직접 상환: 가진 만큼");
        v.S.cash = 1000;
        if (!v.RepayDebt() || v.S.debt != 0 || v.S.cash != 940 || v.RepayDebt()) fail("직접 상환: 빚만큼만 · 빚 0 이면 거절");
    }

    // ── 지분 n/6 · 낼 때마다 장비 보상 · 완납 뒤 상태
    static void Share(Action<string> fail)
    {
        if (SweepSim.Bills.Length != 6) fail("할부는 6장");
        var s = AtBill(940, 0, 0);
        for (int k = 1; k <= 6; k++)
        {
            double full = s.BillFull; s.S.cash = full;
            s.PayPart(Math.Floor(full / 2));
            if (Math.Abs(s.BillPaid / full - Math.Floor(full / 2) / full) > 1e-9) fail($"지분 {k}/6: 절반 낸 비율");
            int items = s.S.gear.Count + s.S.gearInbox.Count, nextId = s.S.gearNextId;
            if (!s.PayPart(s.S.cash) || s.S.bill != k) { fail($"지분 {k}/6: 납부 실패"); return; }
            if (!SweepSim.Bills[k - 1].perk.Contains($"{k}/6")) fail($"지분 {k}/6: 문구 「{SweepSim.Bills[k - 1].perk}」");
            var reward = s.S.gear.Concat(s.S.gearInbox).FirstOrDefault(g => g.id >= nextId);
            if (s.S.gear.Count + s.S.gearInbox.Count != items + 1 || reward == null || reward.rarity < 1) fail($"지분 {k}/6: 납부 보상 장비 (희귀 이상 하나)");
            if (k < 6 && (s.BillRunsLeft != SweepSim.Bills[k].due + s.Lv("e_talk") || s.S.overdue)) fail($"지분 {k}/6: 다음 기한 {s.BillRunsLeft}");
        }
        if (s.BillFull != 0 || s.BillLeft != 0 || s.LoanCap != 0 || s.CanBankrupt || s.BillRunsLeft != 0 || s.PayPart(1)) fail("완납 뒤: 금액 0 · 대출 0 · 파산 불가 · 기한 없음");
    }

    // ── 납부일 판 수 — 첫 회사 16판 · 판마다 1 줄고 0 이면 납부일 · 납부하면 다음 기한 · 출동 중 꺼지면 한 판
    static void DueRuns(Action<string> fail)
    {
        var s = new SweepSim(null, null, 950);
        if (s.S.billDue != SweepSim.FirstBillDue || s.BillRunsLeft != SweepSim.FirstBillDue) fail($"첫 회사 첫 할부 기한 {s.S.billDue} (기대 {SweepSim.FirstBillDue})");
        s.S.billDue = 2;
        GearEdgeChecks.RunToEnd(s);
        if (s.S.billDue != 1 || s.S.overdue || s.BillRunsLeft != 1) fail($"납부일: 한 판 뒤 기한 {s.S.billDue}");
        GearEdgeChecks.RunToEnd(s);
        if (s.S.billDue != 0 || !s.S.overdue || s.BillRunsLeft != 0) fail($"납부일: 두 판 뒤 기한 {s.S.billDue} · 연체 {s.S.overdue}");
        GearEdgeChecks.RunToEnd(s);
        if (s.S.billDue != 0 || !s.S.overdue || s.S.overRuns != 1) fail($"납부일 지나서: 기한 {s.S.billDue} · 넘긴 판 {s.S.overRuns}");
        if (s.S.bill == 0)
        {
            s.S.cash = Math.Ceiling(s.BillLeft); s.PayPart(s.S.cash);
            if (s.S.bill != 1 || s.S.overdue || s.S.overRuns != 0 || s.S.billDue != SweepSim.Bills[1].due + s.Lv("e_talk")) fail($"납부 뒤 다음 기한 {s.S.billDue} (기대 {SweepSim.Bills[1].due})");
        }
        foreach (int due in new[] { 4, 1 })
        {
            var st = new SweepSim(null, null, 951).S; st.bill = 2; st.billDue = due; st.inRun = true;
            var b = new SweepSim(st, null, 951);
            if (b.S.inRun || b.S.billDue != due - 1 || b.S.overdue != (due - 1 <= 0)) fail($"출동 중 꺼진 저장: 기한 {due} → {b.S.billDue} · 연체 {b.S.overdue}");
        }
    }
    // ── 11-21 둘째 회사부터 1차 기한 = Bills[0].due (13) · 첫 회사만 FirstBillDue · 영구 강화 「첫 기한」은 그 위에
    static void NextCompanyDue(Action<string> fail)
    {
        foreach (int up6 in new[] { 0, 2 })
        {
            var s = new SweepSim(null, null, 970 + up6); s.M.up[6] = up6;
            for (int c = 2; c <= 3; c++)
            {
                s.S.overdue = true; s.S.billDue = 0; s.S.cash = 0;
                if (!s.Bankrupt()) { fail($"다음 회사 기한: 파산 안 됨 (회사 {s.M.company})"); break; }
                int want = SweepSim.Bills[0].due + up6;
                if (s.M.company != c || s.S.bill != 0 || s.S.billDue != want || s.BillRunsLeft != want) fail($"회사 {c} 1차 기한 {s.S.billDue} (기대 {want} · 강화 {up6})");
            }
        }
        var m = new SweepSim(null, null, 975).M; m.company = 2;
        var fresh = new SweepSim(null, m, 975);
        if (fresh.S.billDue != SweepSim.Bills[0].due) fail($"둘째 회사 새 저장 1차 기한 {fresh.S.billDue} (기대 {SweepSim.Bills[0].due})");
    }
}
