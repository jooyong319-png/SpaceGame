using System;
using System.Linq;
using SalvageRun.Orbit.Sim;

static class BillChecks
{
    static SweepSim AtBill(int seed, int bill, double cash)
    {
        var sim = new SweepSim(null, null, seed);
        sim.S.bill = bill;
        sim.S.billAmount = -1;
        sim.S.cash = cash;
        return sim;
    }

    public static void Run(Action<string> fail)
    {
        PartsExact(fail);
        Overpay(fail);
        NoDeadline(fail);
        VoluntaryRestart(fail);
        LegacyDebt(fail);
        Shares(fail);
    }

    static void PartsExact(Action<string> fail)
    {
        foreach (bool eco in new[] { false, true })
        for (int bill = 0; bill < SweepSim.Bills.Length; bill++)
        {
            var s = AtBill(900 + bill, bill, 0);
            if (eco) s.S.lv[SweepSim.NodeAt("k_eco")] = 1;
            double full = s.BillFull;
            s.S.cash = Math.Ceiling(full);
            double part = Math.Floor(full * .25);
            if (!s.PayPart(part) || s.S.bill != bill || Math.Abs(s.BillLeft - (full - part)) > 1e-6 * full)
                fail($"{bill + 1}차 일부 납부 금액");
            if (!s.PayPart(Math.Ceiling(s.BillLeft)) || s.S.bill != bill + 1 || s.S.billAmount != -1)
                fail($"{bill + 1}차 완납");
        }
    }

    static void Overpay(Action<string> fail)
    {
        var s = AtBill(910, 2, 0);
        s.S.cash = s.BillFull * 5;
        double full = s.BillFull;
        s.PayPart(Math.Floor(full * .25));
        double left = s.BillLeft, cash = s.S.cash;
        if (!s.PayPart(full * 4) || s.S.bill != 3 || Math.Abs(s.S.cash - (cash - Math.Ceiling(left))) > 1e-6)
            fail("남은 금액을 넘겨 내면 남은 만큼만 차감");
        s.S.cash = 500;
        double now = s.BillLeft;
        foreach (double bad in new[] { 0, -5, .9, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
            if (s.PayPart(bad) || s.S.cash != 500 || s.BillLeft != now) fail("잘못된 납부 금액 거절");
        s.StartRun();
        if (s.PayPart(100)) fail("출동 중 납부 거절");
        var done = AtBill(911, SweepSim.Bills.Length, 1e20);
        if (done.PayPart(100) || done.BillLeft != 0) fail("완납 뒤 납부 거절");
    }

    static void NoDeadline(Action<string> fail)
    {
        var s = AtBill(950, 0, 0);
        s.S.billDue = 1;
        s.S.overdue = true;
        s.S.overRuns = 4;
        var loaded = new SweepSim(s.S, s.M, 950);
        if (loaded.S.overdue || loaded.S.overRuns != 0) fail("옛 연체 저장 정리");
        int due = loaded.S.billDue;
        for (int i = 0; i < 3; i++) GearEdgeChecks.RunToEnd(loaded);
        if (loaded.S.billDue != due || loaded.S.overdue || loaded.S.overRuns != 0 || loaded.S.bill != 0)
            fail("세 판 뒤에도 납부 기한이나 강제 진행 없음");
        loaded.S.inRun = true;
        var reloaded = new SweepSim(loaded.S, loaded.M, 951);
        if (reloaded.S.inRun || reloaded.S.overdue || reloaded.S.billDue != due) fail("출동 중 꺼진 저장에도 기한 없음");
    }

    static void VoluntaryRestart(Action<string> fail)
    {
        var s = AtBill(920, 0, 0);
        if (!s.CanBankrupt || !s.Bankrupt()) { fail("첫 할부 전 자발적 새 회사"); return; }
        if (s.M.company != 2 || !s.M.careerOpen || s.S.bill != 0 || s.S.debt != 0 || s.S.overdue)
            fail("새 회사와 격납고 유지");
        s.CloseCareer();
        if (!s.CanBankrupt) fail("새 회사에서도 자발적 파산 가능");
    }

    static void LegacyDebt(Action<string> fail)
    {
        var s = AtBill(930, 0, 40);
        s.S.debt = 100;
        if (!s.RepayDebt() || s.S.cash != 0 || s.S.debt != 60) fail("옛 빚 일부 상환");
        s.S.cash = 100;
        if (!s.RepayDebt() || s.S.debt != 0 || s.S.cash != 40 || s.RepayDebt()) fail("옛 빚 완납");
    }

    static void Shares(Action<string> fail)
    {
        if (SweepSim.Bills.Length != 6) fail("할부 여섯 장");
        var s = AtBill(940, 0, 0);
        for (int n = 1; n <= 6; n++)
        {
            s.S.cash = Math.Ceiling(s.BillFull);
            int nextId = s.S.gearNextId;
            if (!s.PayPart(s.S.cash) || s.S.bill != n) { fail($"{n}차 납부"); return; }
            var reward = s.S.gear.Concat(s.S.gearInbox).FirstOrDefault(g => g.id >= nextId);
            if (reward == null || reward.rarity < 1) fail($"{n}차 희귀 이상 보상");
        }
        if (s.BillFull != 0 || s.BillLeft != 0 || s.PayPart(1)) fail("완납 상태");
    }
}
