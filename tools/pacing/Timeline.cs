using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using SalvageRun.Orbit.Sim;

// Read-only observers around Program.Run's workshop/tick sequence. Keep the
// private weapon filter and timing constants shared without changing Program's API.
static partial class Timeline
{
    const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;
    static readonly Func<SweepSim, int, bool> WeaponOk =
        (Func<SweepSim, int, bool>)typeof(Program).GetMethod("BotWeaponOk", PrivateStatic)
            .CreateDelegate(typeof(Func<SweepSim, int, bool>));
    static double Constant(string name) => (double)typeof(Program).GetField(name, PrivateStatic).GetRawConstantValue();
    static string Planet(int p) => "행성 도착: " + SweepSim.Orbits[p].name;
    static string Trait(int p) => "기믹: " + SweepSim.Orbits[p].name + " / " + SweepSim.TraitName[SweepSim.TraitOf(p)];
    static string Bill(int b) => "할부 " + b + "차 납부";
    static string Form(string id) => "주포 형태 구매: " + SweepSim.Nodes.First(x => x.id == id).name;
    static string Weapon(string id) => "보조 무기 구매: " + SweepSim.Nodes.First(x => x.id == id).name;
    sealed class Sample
    {
        public int seed;
        public double end;
        public bool won;
        public readonly Dictionary<string, double> first = new Dictionary<string, double>();
        public Observer observer;
    }

    public static void Run(string[] args)
    {
        int n = 10;
        if (args.Length > 2 || (args.Length > 1 && (!int.TryParse(args[1], out n) || n <= 0 || n > (int.MaxValue - 1) / 7)))
        {
            Console.Error.WriteLine("사용법: timeline [양의 씨앗 수, 기본 10]");
            Environment.ExitCode = 1;
            return;
        }
        Header(n);
        var names = new List<string>();
        foreach (int p in SweepSim.OrbitOrder) { names.Add(Planet(p)); names.Add(Trait(p)); }
        names.Add("관문 첫 돌파");
        for (int b = 1; b <= SweepSim.Bills.Length; b++) names.Add(Bill(b));
        names.AddRange(new[] { "연체", "파산", "각성 첫 구매", "전탄 발사", "블랙홀", "드론 첫 구매", "완납", "청산 출동 끝" });
        foreach (var node in SweepSim.Nodes) if (SweepSim.IsForm(node.id)) names.Add(Form(node.id));
        foreach (var id in SweepSim.WeaponNode.Skip(1)) if (id != null) names.Add(Weapon(id));
        foreach (var id in SweepSim.StrangeNode) names.Add(Weapon(id));   // 🌌 11-18 특수 칸 무기
        var samples = new List<Sample>();
        for (int i = 1; i <= n; i++) samples.Add(Measure(i * 7 + 1));
        Console.WriteLine($"씨앗 {n}개 (8부터 7 간격), 전투 시계 + 출동마다 정비소 {Constant("ShopSec"):0}초. 청산 완료 {samples.Count(s => s.won)}/{n}.");
        Console.WriteLine("분위수: bal과 같은 정렬 인덱스 floor(도달 수 × p), 미도달 제외. 구매·납부는 정비소 시작 시각. 행성 도착은 실제 출동 궤도 진입, 기믹은 공개 상태의 첫 등장/활성화(성공 여부 아님). 완납은 청구서 전부와 대출 상환 완료.");
        Console.WriteLine("| 사건 | 가운데값(분) | 10%(분) | 90%(분) | 도달 씨앗 |\n|---|---:|---:|---:|---:|");
        var rows = names.Distinct().Select(name => new { name, times = samples.Where(s => s.first.ContainsKey(name)).Select(s => s.first[name]).OrderBy(x => x).ToArray() })
            .OrderBy(r => r.times.Length == 0 ? double.PositiveInfinity : r.times[r.times.Length / 2]);
        foreach (var r in rows)
            Console.WriteLine($"| {Cell(r.name)} | {Q(r.times, .5)} | {Q(r.times, .1)} | {Q(r.times, .9)} | {r.times.Length}/{n} |");
        Console.WriteLine("\n새 사건 사이 20분 초과 구간 (씨앗별 실제 첫 사건 순서, 시작/관측 종료 포함):");
        Console.WriteLine("| 씨앗 | 앞 사건 | 다음 사건 | 시작(분) | 끝(분) | 간격(분) |\n|---:|---|---|---:|---:|---:|");
        int gaps = 0;
        foreach (var s in samples)
        {
            double previous = 0; string label = "시작";
            var points = s.first.GroupBy(x => x.Value).OrderBy(g => g.Key)
                .Select(g => (time: g.Key, label: string.Join(" · ", g.Select(x => x.Key)))).ToList();
            points.Add((s.end, s.won ? "관측 종료" : "관측 종료(400회 제한)"));
            foreach (var point in points)
            {
                if (point.time - previous > 20) { gaps++; Console.WriteLine($"| {s.seed} | {Cell(label)} | {Cell(point.label)} | {F(previous)} | {F(point.time)} | {F(point.time - previous)} |"); }
                previous = point.time; label = point.label;
            }
        }
        if (gaps == 0) Console.WriteLine("| — | 해당 없음 | — | — | — | — |");
        Report(samples);
    }
    static string Cell(string s) => s.Replace("|", "\\|").Replace("\n", " ").Replace("\r", " ");
    static string F(double x) => x.ToString("0.00", CultureInfo.InvariantCulture);
    static string Q(double[] a, double p) => a.Length == 0 ? "—" : F(a[(int)(a.Length * p)]);

    static Sample Measure(int seed)
    {
        var result = new Sample { seed = seed };
        var sim = new SweepSim(null, null, seed);
        if (int.TryParse(Environment.GetEnvironmentVariable("SHIP"), out int ship)) { sim.M.shipsOwned = 255; sim.M.ship = ship; }
        var pilot = new SweepPilot();
        double shop = 0, dt = Constant("Dt"), shopSec = Constant("ShopSec");
        bool hire = Environment.GetEnvironmentVariable("HIRE") != "0", nopay = Environment.GetEnvironmentVariable("NOPAY") == "1";
        double earnX = double.TryParse(Environment.GetEnvironmentVariable("EARNX"), NumberStyles.Float, CultureInfo.InvariantCulture, out var ex) ? ex : 1;
        double Now() => (sim.M.playSeconds + shop) / 60;
        var observer = result.observer = new Observer(sim, seed, Now);
        void Mark(string name) { if (!result.first.ContainsKey(name)) result.first.Add(name, Now()); }
        void Observe()
        {
            while (sim.Events.Count > 0)
            {
                var e = sim.Events.Dequeue();
                observer.Event(e);
                switch (e.kind)
                {
                    case SwEv.BillPaid: Mark(Bill((int)e.v)); break;
                    case SwEv.Overdue: Mark("연체"); break;
                    case SwEv.Bankrupt: Mark("파산"); break;
                    case SwEv.GateDie: Mark("관문 첫 돌파"); break;
                    case SwEv.Volley: Mark("전탄 발사"); break;
                    case SwEv.SkillReady: if (e.k == 0 && (e.v == 1 || e.v == 2)) Mark("블랙홀"); break;
                    case SwEv.NodeBought:
                        string id = SweepSim.Nodes[(int)e.v].id;
                        if (SweepSim.IsForm(id)) Mark(Form(id));
                        if (Array.IndexOf(SweepSim.WeaponNode, id) > 0 || SweepSim.IsStrangeNode(id)) Mark(Weapon(id));
                        if (id == "d_n") Mark("드론 첫 구매");
                        if (sim.AwkOwned) Mark("각성 첫 구매");
                        break;
                }
            }
            observer.Observe();
            if (sim.M.cleanReady) Mark("완납");
            if (sim.S.overdue) Mark("연체");
            if (!sim.R.over && !sim.R.clean)
            {
                Mark(Planet(sim.S.orbit));
                int tr = sim.Trait;
                if (tr > 0 && (sim.SpotOn || sim.GustOn || sim.KnotOn || sim.RevOn || sim.CalOn || sim.R.junk.Any(j => j.sig == tr))) Mark(Trait(sim.S.orbit));
            }
        }
        for (int guard = 0; guard < 400 && !sim.M.won; guard++)
        {
            observer.Unlocks();
            if (hire && !sim.S.hired) sim.SignHire();
            if (sim.M.careerOpen)
            {
                while (true)
                {
                    int best = -1, cost = 999;
                    for (int i = 0; i < SweepSim.UpCount; i++) { int c = sim.UpCost(i); if (c > 0 && c <= sim.M.credit && c < cost) { best = i; cost = c; } }
                    if (best < 0) break;
                    sim.BuyUp(best);
                }
                sim.CloseCareer();
            }
            if (nopay && sim.S.overdue && !sim.M.cleanReady) { sim.S.cash += sim.BillAmount; sim.PayBill(); }
            if (!sim.M.cleanReady)
            {
                if (!nopay) PacingPolicy.PayPlan(sim);   // 🧾 11-19 일부 납부
                PacingPolicy.Workshop(sim);
                if (sim.S.overdue && sim.S.cash < sim.BillAmount) { sim.LoanAndPay(); PacingPolicy.Workshop(sim); }
                Observe();
                if (sim.CanBankrupt && sim.S.overdue) { sim.Bankrupt(); Observe(); continue; }
                if (sim.S.bill >= SweepSim.Bills.Length) sim.RepayDebt();
                if (!SweepSim.VoyageStart || sim.M.endless) sim.SetOrbit(sim.MaxOrbit);
                double reserve = PacingPolicy.Reserve(sim);
                for (int loop = 0; loop < 60; loop++)
                {
                    int best = PacingPolicy.NextSkill(sim, reserve, i => WeaponOk(sim, i));
                    if (best < 0 || !sim.Buy(best)) break;
                    Observe();
                }
                PacingPolicy.Workshop(sim); PacingPolicy.Shop(sim);
            }
            Observe();
            observer.Unlocks();
            observer.Advance(shopSec, false);
            shop += shopSec;
            sim.StartRun(); Observe();
            int ticks = 0;
            while (!sim.R.over)
            {
                if (++ticks > 20000) throw new InvalidOperationException("Run stalled");
                sim.ManualFire = true; sim.FireHeld = true; sim.MouseHeld = false; sim.VolleyManual = true;
                pilot.Aim(sim, dt, out double ax, out double ay);
                observer.BeforeTick();
                sim.Tick(dt, ax, ay, true, false);
                PacingPolicy.PressVolley(sim, dt);
                observer.AfterTick();
                Observe();
            }
            if (sim.R.clean) { Mark("청산 출동 끝"); break; }
            if (earnX != 1 && sim.R.Earned > 0) sim.S.cash += sim.R.Earned * (earnX - 1);
        }
        result.end = Now(); result.won = sim.M.won;
        return result;
    }
}
