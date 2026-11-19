using System;
using System.Reflection;
using SalvageRun.Orbit.Sim;

static class LaserChecks
{
    public static void Run(Action<string> fail)
    {
        var s = new SweepSim(null, null, 71118);
        s.S.lv[SweepSim.NodeAt("t_main")] = 1;
        s.S.lv[SweepSim.NodeAt("f_laser")] = 1; s.S.lv[SweepSim.NodeAt("c_pow")] = 10;
        s.StartRun(); s.R.junk.Clear(); s.R.fuel = 100;
        s.ManualFire = false; s.FireHeld = s.MouseHeld = false; s.LzAuto = false;
        var tick = typeof(SweepSim).GetMethod("LaserShipTick", BindingFlags.Instance | BindingFlags.NonPublic);
        void Step(double dt) { s.R.t += dt; try { tick.Invoke(s, new object[] { dt }); } catch (TargetInvocationException e) { throw new Exception(e.InnerException.ToString(), e.InnerException); } }
        Junk Add(double x, double y) { var j = new Junk { x = x, y = y, hp = 1000000, max = 1000000, fade = 1 }; s.R.junk.Add(j); return j; }
        var a = Add(480, 300); var b = Add(600, 300); s.R.ax = a.x; s.R.ay = a.y;
        Step(.1);
        if (!s.LzBeaming || s.R.lzTarget != a || a.hp == a.max) fail("레이저 자동 모드 즉시 명중");
        s.R.ax = b.x; Step(.1);
        if (s.R.lzTarget != a) fail("레이저 생존 표적 고정");
        for (int i = 0; i < 30; i++) Step(.1);
        if (Math.Abs(s.LzHeat - 5) > .001 || Math.Abs(s.LzCharge - 1) > .001) fail("레이저 최대 열");
        a.dead = true; Step(.001);
        if (s.R.lzTarget != b || Math.Abs(s.LzHeat - 3) > .01) fail("레이저 파괴 직후 잔열 절반 계승");
        var gate = Add(200, 200); gate.sig = SweepSim.GateSig; SweepSim.GateHold = _ => true; Step(.1);   // 🧾 11-19 청구서 방어막이 없어져 잠금은 시험 훅으로
        if (s.R.lzTarget == gate) fail("레이저 잠긴 관문 제외");
        SweepSim.GateHold = null; s.S.bill = 1;   // 지구 관문은 할부 1차 뒤
        Step(.1);
        if (!s.GateReady || s.R.lzTarget != gate) fail("레이저 준비된 관문 우선");
        s.R.lzAwkT = 3; var c = Add(700, 300); int before = c.hp; Step(.1);
        if (c.hp >= before) fail("레이저 각성 갈래 명중");
        s.R.lzProc = 10; double fuel = s.R.fuel; Step(.05);
        if (Math.Abs(s.R.lzProc - 9.95) > .0001 || Math.Abs(s.R.fuel - (fuel - SweepSim.ShotFuel * .05)) > .0001) fail("레이저 독립 발동 주기와 초당 연료");
        s.ManualFire = true; Step(.1);
        if (s.LzBeaming || s.R.lzCharge != 0) fail("레이저 수동 입력 중단");
        s.LzAuto = true; Step(.1);
        if (!s.LzBeaming) fail("레이저 자동 입력 독립");
        s.R.fuel = 0; Step(.1);
        if (s.LzBeaming) fail("레이저 연료 소진 중단");
        s.R.fuel = 100; s.R.junk.Clear(); s.R.lzTarget = null; Step(.1);
        if (s.LzBeaming || s.LzReach != 0 || s.R.fuel != 100) fail("레이저 빈 판 연료 보존");
        a = Add(480, 300); b = Add(490, 300); a.hp = 1; s.R.ax = a.x; s.R.ay = a.y;
        before = b.hp; Step(.1);
        if (!a.dead || b.hp >= before || s.R.lzTarget != b) fail("레이저 용융 방울과 즉시 재고정");
    }
}
