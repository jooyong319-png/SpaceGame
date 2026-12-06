using System;
using System.Collections.Generic;
using System.Linq;
using SalvageRun.Orbit.Sim;

// 궤도 청소부 rev17 — 2시간 흐름을 봇으로 잰다 (wiki/rev17-detail.md §6 · §7).
//
// 🔴 재는 것은 「끝까지 가는가, 몇 분에 무엇이 오는가, 수입이 어디서 나는가」뿐이다.
//    재미·난이도는 안 잰다 — 그건 사장님이 해보고 판단하신다.
//
// 사용법:  dotnet run -c Release                 보통 사람 셋 (씨앗 셋)
//          dotnet run -c Release -- 7 verbose    씨앗 7 하나, 판마다 한 줄
static partial class Program
{
    const double ShopSec = 22;       // 정비소에서 보내는 시간 (판마다)
    const double Dt = 0.05;

    static void Main(string[] args)
    {
        SweepSim.BotEarn = double.TryParse(Environment.GetEnvironmentVariable("EARN"), out double be) ? be : 3;   // 🤖 사장님은 연쇄로 봇의 약 3배를 번다 (09-26 첫 청구서 기록)
        if (double.TryParse(Environment.GetEnvironmentVariable("DVAL"), out double dv)) SweepSim.DroneValK = dv;   // 🛸 드론 값 몫 맞춤용
        if (double.TryParse(Environment.GetEnvironmentVariable("FROSTK"), out double fk)) SweepSim.FrostK = fk;   // ❄ 냉동선 맞춤용
        if (double.TryParse(Environment.GetEnvironmentVariable("FHOLD"), out double fh)) SweepSim.FrostHold = fh;
        if (double.TryParse(Environment.GetEnvironmentVariable("BPOW"), out double bp)) SweepSim.BlastPowK = bp;
        if (double.TryParse(Environment.GetEnvironmentVariable("TANKR"), out double tr)) SweepSim.TankR = tr;   // 💥 폭발 탱크 · 기폭 장치 반경 맞춤
        if (double.TryParse(Environment.GetEnvironmentVariable("DETR"), out double dr)) SweepSim.DetR = dr;
        if (double.TryParse(Environment.GetEnvironmentVariable("REDV"), out double rv)) SweepSim.RedBlastVal = rv;   // 💥 빨간 폭발 값 배수
        if (double.TryParse(Environment.GetEnvironmentVariable("POUCH"), out double pk)) SweepSim.PouchK = pk;   // 💰 돈 주머니 배수
        { var zk = Environment.GetEnvironmentVariable("ZK"); if (!string.IsNullOrEmpty(zk)) { var p = zk.Split(','); for (int i = 0; i < p.Length && i < SweepSim.ZoneCostK.Length; i++) SweepSim.ZoneCostK[i] = double.Parse(p[i]); } }   // 💰 행성 배수 맞춤 (09-27)
        { var hp = Environment.GetEnvironmentVariable("GHP"); if (!string.IsNullOrEmpty(hp)) { var p = hp.Split(','); for (int i = 0; i < p.Length && i < SweepSim.GateHp.Length; i++) SweepSim.GateHp[i] = double.Parse(p[i]); } }
        if (double.TryParse(Environment.GetEnvironmentVariable("DRONEC"), out double dcc)) SweepSim.DroneCostK = dcc;   // 💰 드론 줄 칸 값
        if (double.TryParse(Environment.GetEnvironmentVariable("BHC"), out double bhc)) SweepSim.BhCostK = bhc;   // 💰 블랙홀 줄 칸 값
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        if (args.Length > 0 && args[0] == "zones") { for (int z = 0; z < 12; z++) { double sum = 0; var ids = new List<string>(); for (int i = 0; i < SweepSim.NodeCount; i++) if (SweepSim.Zone[i] == z && !SweepSim.Retired(i) && !SweepSim.Nodes[i].id.StartsWith("p_") && SweepSim.ShipOfNode(SweepSim.Nodes[i].id) <= 0) { sum += SweepSim.Nodes[i].first; ids.Add(SweepSim.Nodes[i].id + " " + SweepSim.Nodes[i].name); } Console.WriteLine($"구역 {z} {SweepSim.ZoneName[z]} 칸 {ids.Count} 합 {sum:0}"); Console.WriteLine("   " + string.Join(" · ", ids)); } return; }
        if (args.Length > 0 && args[0] == "test") { Environment.ExitCode = Tests.RunAll(args.Length > 1 && int.TryParse(args[1], out int tn) ? tn : 12); return; }   // 🧪 헤드리스 테스트
        if (args.Length > 0 && args[0] == "worth") { if (args.Length > 1 && args[1] == "p5pull") Worth.P5Pull(); else if (args.Length > 1 && args[1] == "p5") Worth.P5(); else Worth.Run(args.Length > 1 && int.TryParse(args[1], out int wn) && wn > 0 ? wn : 24); return; }
        if (args.Length > 0 && args[0] == "ladder") { RunLadder(args.Length > 1 && int.TryParse(args[1], out int ln) ? ln : 3); return; }
        if (args.Length > 0 && args[0] == "measure")
        {
            quiet = true;
            bool gateAll = Environment.GetEnvironmentVariable("GATEALL") == "1";
            foreach (int main in new[] { 0, 1, 2 }) foreach (int seed in new[] { 3, 7, 11 })
            {
                var r = Run(seed, false, main);
                Console.WriteLine($"MEASURE\t{main}\t{seed}\t{r.gameOvers}\t{r.won}\t{r.minutes:0.0}\t{string.Join(",", r.gateUsed)}\t{r.forkSummary}\t{r.finishes}\t{r.crosses}\tGATEALL={gateAll}");
                Console.WriteLine($"CHOICES\t{main}\t{seed}\t행성별 열린 칸 수 {r.zoneCounts}\t판마다 산 ★ 칸 평균 {r.finishAverage:0.0}\t판마다 살 수 있었던 칸 평균 {r.canAverage:0.0}");
                Console.WriteLine($"CHAIN_WAIT\t{main}\t{seed}\t{r.chainWait}");
            }
            return;
        }
        var seeds = args.Length > 0 && int.TryParse(args[0], out int one) ? new[] { one } : new[] { 3, 7, 11 };
        bool verbose = args.Contains("verbose");
        foreach (var s in seeds) Run(s, verbose);
    }

    public class Result { public bool won; public double minutes; public int gameOvers, frontier; public double tree, canAverage, finishAverage; public string zoneCounts = "", chainWait = ""; public int[] gateUsed = new int[SweepSim.GateHp.Length]; public string forkSummary = "", finishes = "", crosses = ""; }
    public static double TreePct(SweepSim sim) { double h = 0, m = 0; for (int i = 0; i < SweepSim.NodeCount; i++) { var nd = SweepSim.Nodes[i]; if (nd.id.StartsWith("p_") || SweepSim.Retired(i)) continue; h += Math.Min(sim.S.lv[i], nd.max); m += nd.max; } return m > 0 ? h / m * 100 : 0; }
    internal static bool quiet;
    public static Result RunQuiet(int seed) { quiet = true; try { return Run(seed, false); } finally { quiet = false; } }

    internal static Result Run(int seed, bool verbose, int? selectedMain = null, Action<SweepSim> opened = null, Ladder ladder = null)
    {
        var sim = new SweepSim(null, null, seed);
        int main = selectedMain ?? (int.TryParse(Environment.GetEnvironmentVariable("MAIN"), out int forced) ? forced : ((seed % 3) + 3) % 3);
        if (selectedMain.HasValue) sim.M.bestZone = Math.Max(sim.M.bestZone, SweepSim.MainUnlockZone[main]);
        if (!sim.PickMain(main)) sim.PickMain(0);   // 잠긴 주포면 빔
        var rng = new Random(seed * 31 + 1);
        double ax = 600, ay = 360, tx = 600, ty = 360, retarget = 0, shopClock = 0;
        var result = new Result();
        result.zoneCounts = string.Join(",", Enumerable.Range(0, SweepSim.ZoneName.Length).Select(z => Enumerable.Range(0, SweepSim.NodeCount).Count(i => !SweepSim.Retired(i) && !SweepSim.Nodes[i].id.StartsWith("p_") && SweepSim.Zone[i] == z && !sim.OtherShipNode(i))));
        int canSamples = 0, canTotal = 0, finishTotal = 0;
        var finishTimes = new List<string>();
        var crossBought = new List<string>();
        var choiceHistory = new List<string>();
        int[] sides = new int[SweepSim.ForkNames.Length];
        void ChooseSides() { for (int f = 0; f < sides.Length; f++) sides[f] = new Random(seed * 7919 + sim.M.clone * 104729 + f * 73).Next(2); choiceHistory.Add($"#{sim.M.clone}:" + string.Join(",", Enumerable.Range(0, sides.Length).Select(f => SweepSim.ForkNames[f] + ":" + SweepSim.ForkSideNames[f, sides[f]]))); }
        ChooseSides();
        var cloneStart = 0;
        var gateStart = 0;
        double Min() => (sim.M.playSeconds + shopClock) / 60;
        for (int guard = 0; guard < 400 && !sim.M.won; guard++)
        {
            if (sim.S.dead)
            {
                result.gameOvers++;
                if (!quiet) Console.WriteLine($"GAME OVER #{sim.M.clone} · {SweepSim.Orbits[SweepSim.OrbitOrder[sim.Frontier]].name} · {sim.S.runs}출동");
                if (!quiet) Console.WriteLine($"#{sim.M.clone} · {SweepSim.Orbits[SweepSim.OrbitOrder[sim.Frontier]].name} · {(Min() - cloneStart / 60.0):0.0}분 · {sim.S.runs}출동");
                sim.NextClone(); ChooseSides(); if (!sim.PickMain(main)) sim.PickMain(0); cloneStart = (int)(sim.M.playSeconds + shopClock); gateStart = 0;
                continue;
            }
            sim.SetOrbit(sim.MaxOrbit);
            ladder?.BeforeShop(sim, Min());
            opened?.Invoke(sim);
            canTotal += Enumerable.Range(0, SweepSim.NodeCount).Count(i => sim.State(i) == NodeSt.Can);
            canSamples++;
            for (int loop = 0; loop < 60; loop++)
            {
                int best = -1; double cost = double.MaxValue;
                for (int i = 0; i < SweepSim.NodeCount; i++)
                {
                    if (SweepSim.Nodes[i].id.StartsWith("p_") || SweepSim.Nodes[i].id == "e_shop") continue;
                    if (sim.OtherShipNode(i)) continue;
                    int fork = sim.ForkOf(i); if (fork >= 0 && sim.SideOf(i) != sides[fork]) continue;
                    if (sim.State(i) == NodeSt.Can && sim.TileCost(i) < cost) { best = i; cost = sim.TileCost(i); }
                }
                if (best < 0 || cost > sim.S.cash) break;
                bool bought = sim.Buy(best);
                if (bought && SweepSim.Nodes[best].name.StartsWith("★")) finishTotal++;
                if (bought && sim.CrossNeed(best).Length > 0) crossBought.Add($"#{sim.M.clone}:{SweepSim.Nodes[best].id}@{Min():0.0}분");
                if (SweepSim.Nodes[best].id.StartsWith("x_") || SweepSim.Nodes[best].id == "m_bh") if (SweepSim.Nodes[best].name.StartsWith("★")) finishTimes.Add($"#{sim.M.clone}:{SweepSim.Nodes[best].id}@{Min():0.0}분");
            }
            ladder?.AfterShop(sim);
            shopClock += ShopSec;
            int frontier = sim.Frontier;
            bool hadGate = sim.GateUp;
            sim.StartRun();
            var r = sim.R;
            if (r.over) break;
            // 초반에는 드론·블랙홀로 모으고, 남은 출동이 셋 이하이면 관문을 집중 공략한다.
            double aimChance = Environment.GetEnvironmentVariable("GATEALL") == "1" ? 1 : sim.S.gateRuns <= 2 ? 1 : sim.S.gateRuns <= 3 ? .9 : .05;
            bool gateRun = sim.GateJunk != null && rng.NextDouble() < aimChance;
            sim.ManualFire = true; sim.FireHeld = true;
            long ticks = 0;
            while (!r.over)
            {
                if (++ticks > 20000) break;
                retarget -= Dt;
                var gj = gateRun ? sim.GateJunk : null;
                if (gj != null) { tx = gj.x; ty = gj.y; double k = Math.Min(1, Dt * 8); ax += (tx - ax) * k; ay += (ty - ay) * k; }
                else { if (retarget <= 0) { retarget = 0.5; Densest(sim, rng, ref tx, ref ty); } double k = Math.Min(1, Dt * 3); ax += (tx - ax) * k; ay += (ty - ay) * k; }
                bool cast = !r.holding && r.shots > 0 && r.t > 3 && r.fuel > 4 && rng.NextDouble() < Dt / 2.5;
                sim.Tick(Dt, ax, ay, true, cast);
                while (sim.Events.Count > 0) sim.Events.Dequeue();
            }
            ladder?.AfterRun(sim, frontier, hadGate, r, Min());
            if (sim.Frontier > frontier)
            {
                result.gateUsed[frontier] = sim.S.runs - gateStart - SweepSim.GateWaitN;   // 등장 전 대기 3판 제외
                if (!quiet) Console.WriteLine($"관문 {SweepSim.GateNames[frontier]} · {sim.S.runs - gateStart}출동");
                gateStart = sim.S.runs;
            }
            if (verbose && !quiet) Console.WriteLine($"#{sim.M.clone} {Min():0.0}분 · {sim.S.runs}출동 · {SweepSim.Orbits[SweepSim.OrbitOrder[sim.Frontier]].name} · 관문 기한 {sim.S.gateRuns}");
        }
        result.won = sim.M.won; result.minutes = Min(); result.frontier = sim.Frontier; result.tree = TreePct(sim); result.finishAverage = canSamples == 0 ? 0 : (double)finishTotal / canSamples;
        result.canAverage = canSamples == 0 ? 0 : (double)canTotal / canSamples;
        result.forkSummary = string.Join(";", choiceHistory);
        result.finishes = finishTimes.Count == 0 ? "없음" : string.Join(",", finishTimes);
        result.crosses = crossBought.Count == 0 ? "없음" : string.Join(",", crossBought);
        var waiting = Enumerable.Range(0, SweepSim.NodeCount).Where(i => sim.HasChain(i) && !sim.OtherShipNode(i) && sim.CrossReady(i) && !sim.ForkLocked(i) && sim.S.lv[i] == 0 && !sim.ChainParentsBought(i)).Select(i => SweepSim.Nodes[i].id).ToArray();
        result.chainWait = waiting.Length == 0 ? "없음" : string.Join(",", waiting);
        if (!quiet)
        {
            Console.WriteLine($"── 씨앗 {seed} ── GAME OVER {result.gameOvers} · 완주 {(result.won ? result.minutes.ToString("0.0") + "분" : "실패")}");
            Console.WriteLine($"#{sim.M.clone} · {SweepSim.Orbits[SweepSim.OrbitOrder[sim.Frontier]].name} · {(Min() - cloneStart / 60.0):0.0}분 · {sim.S.runs}출동");
            Console.WriteLine($"갈림 {result.forkSummary} · 완성 {result.finishes}");
        }
        return result;
    }

    static void Nearest(SweepSim sim, double ax, double ay, ref double tx, ref double ty)
    {
        double bd = double.MaxValue;
        foreach (var o in sim.R.junk)
        {
            if (o.dead || o.fade < 0.5 || o.sig == SweepSim.GateSig) continue;
            double d = (o.x - ax) * (o.x - ax) + (o.y - ay) * (o.y - ay) - SweepSim.Types[o.k].val * 400;
            if (d < bd) { bd = d; tx = o.x; ty = o.y; }
        }
    }

    internal static void Densest(SweepSim sim, Random rng, ref double tx, ref double ty)
    {
        var list = sim.R.junk; if (list.Count == 0) return;
        double bs = -1;
        for (int i = 0; i < 30; i++)
        {
            var c = list[rng.Next(list.Count)]; if (c.dead || c.sig == SweepSim.GateSig) continue;
            double s = 0;
            foreach (var o in list) if (!o.dead && Math.Abs(o.x - c.x) < 60 && Math.Abs(o.y - c.y) < 60) s += 1 + SweepSim.Types[o.k].val / 8 + (o.k == SweepSim.Tank ? 2 : 0);
            if (s > bs) { bs = s; tx = c.x; ty = c.y; }
        }
    }
}
