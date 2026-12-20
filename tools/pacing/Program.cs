using System;
using System.Collections.Generic;
using System.Linq;
using SalvageRun.Orbit.Sim;

// dotnet run --project tools/pacing -c Release -- test 12
// dotnet run --project tools/pacing -c Release -- balance <new.csv> [seed count] [--ignore-signatures]
// All flight and purchase rules come from Sim. Menu time is a separate estimate.
static partial class Program
{
    const double ShopSec = 22;       // 정비소에서 보내는 시간 (판마다)
    const double ShopBuySec = 6;   // 칸 한 단계 선택 시간 · 임시값
    const double RepeatBuySec = 2;   // 재도전에서 익숙한 칸 재구매 시간 · 임시값
    const double Dt = 0.05;

    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        SweepSim.BotEarn = double.TryParse(Environment.GetEnvironmentVariable("EARN"), out double be) ? be : 1;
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
        if (args.Length > 0 && args[0] == "audit") { Audit(args); return; }
        if (args.Length > 0 && args[0] == "challenge") { Challenge(args); return; }
        if (args.Length > 0 && args[0] == "review-auto") { ReviewAuto(args.Length > 1 ? args[1] : "tools/auto.tsv"); return; }
        if (args.Length > 0 && args[0] == "review-feel") { ReviewFeel(args.Length > 1 ? args[1] : "tools/feel.tsv"); return; }
        if (args.Length > 0 && args[0] == "review-catalog") { ReviewCatalog(args.Length > 1 ? args[1] : "tools/progression-1208"); return; }
        if (args.Length > 0 && args[0] == "review-loop") { ReviewLoop(args.Length > 1 ? args[1] : "tools/progression-1208/loop.tsv"); return; }
        if (args.Length > 0 && args[0] == "zones") { for (int z = 0; z < 12; z++) { double sum = 0; var ids = new List<string>(); for (int i = 0; i < SweepSim.NodeCount; i++) if (SweepSim.Zone[i] == z && !SweepSim.Retired(i) && !SweepSim.Nodes[i].id.StartsWith("p_") && SweepSim.ShipOfNode(SweepSim.Nodes[i].id) <= 0) { sum += SweepSim.Nodes[i].first; ids.Add(SweepSim.Nodes[i].id + " " + SweepSim.Nodes[i].name); } Console.WriteLine($"구역 {z} {SweepSim.ZoneName[z]} 칸 {ids.Count} 합 {sum:0}"); Console.WriteLine("   " + string.Join(" · ", ids)); } return; }
        if (args.Length > 0 && args[0] == "test")
        {
            int count = args.Length > 1 ? int.Parse(args[1]) : 12;
            if (count < 0 || args.Length > 2) throw new ArgumentException("test [nonnegative seed count]");
            Environment.ExitCode = Tests.RunAll(count);
            return;
        }
        if (args.Length > 0 && args[0] == "worth") { if (args.Length > 1 && args[1] == "p5pull") Worth.P5Pull(); else if (args.Length > 1 && args[1] == "p5") Worth.P5(); else Worth.Run(args.Length > 1 && int.TryParse(args[1], out int wn) && wn > 0 ? wn : 24); return; }
        if (args.Length > 0 && args[0] == "ladder") { if (args.Length > 1 && args[1] == "fit") RunLadderFit(args.Length > 2 && int.TryParse(args[2], out int fs) ? fs : 3); else if (args.Length > 1 && args[1] == "explain") RunLadder(args.Length > 2 && int.TryParse(args[2], out int es) ? es : 3, true); else RunLadder(args.Length > 1 && int.TryParse(args[1], out int ln) ? ln : 3); return; }
        if (args.Length > 0 && args[0] == "balance")
        {
            bool ignoreSignatures = args[^1] == "--ignore-signatures";
            int end = args.Length - (ignoreSignatures ? 1 : 0);
            if (end < 2 || end > 3)
                throw new ArgumentException("balance <new.csv> [seeds per profile] [--ignore-signatures]");
            Balance(args[1], end == 3 ? int.Parse(args[2]) : 3, ignoreSignatures);
            return;
        }
        if (args.Length > 0 && args[0] == "measure")
        {
            quiet = true;
            foreach (int main in new[] { 0, 1, 2 }) foreach (int seed in new[] { 3, 7, 11 })
            {
                var r = Run(seed, false, main);
                Console.WriteLine($"MEASURE\t{main}\t{seed}\t{r.gameOvers}\t{r.won}\t{r.minutes:0.0}\t{string.Join(",", r.gateUsed)}\tfight={r.combatMinutes:0.0}\tauto={r.autoSeconds:0}s");
            }
            return;
        }
        var seeds = args.Length > 0 && int.TryParse(args[0], out int one) ? new[] { one } : new[] { 3, 7, 11 };
        foreach (var seed in seeds) Run(seed, args.Contains("verbose"));
    }

    public class Result
    {
        public bool won;
        public double minutes, combatMinutes, autoSeconds;
        public int gameOvers, frontier, flights;
        public int[] gateUsed = new int[SweepSim.GateHp.Length];
        public List<int> gameOverZones = new List<int>();
    }
    internal static bool quiet;
    public static Result RunQuiet(int seed)
    {
        bool old = quiet;
        quiet = true;
        try { return Run(seed, false); }
        finally { quiet = old; }
    }

    // Default runs start with a fresh pilot. Only explicit ship comparisons unlock a ship.
    internal static Result Run(int seed, bool verbose, int? selectedMain = null, Action<SweepSim> opened = null,
        Ladder ladder = null, string profile = "laser", System.IO.TextWriter log = null, bool ignoreSignatures = false)
    {
        var sim = new SweepSim(null, null, seed);
        int main = selectedMain ?? (int.TryParse(Environment.GetEnvironmentVariable("MAIN"), out int forced) ? forced : 0);
        if (selectedMain.HasValue) sim.M.bestZone = SweepSim.MainUnlockZone[main];
        if (!sim.PickMain(main)) sim.PickMain(0);
        var rng = new Random(seed * 31 + 1);
        var result = new Result();
        double shopClock = 0;
        double Min() => (sim.M.playSeconds + shopClock) / 60;
        for (int guard = 0; guard < 400 && !sim.M.won; guard++)
        {
            if (sim.S.dead)
            {
                result.gameOvers++;
                result.gameOverZones.Add(sim.Frontier);
                if (!quiet) Console.WriteLine($"GAME OVER #{sim.M.clone} · {SweepSim.ZoneName[sim.Frontier]} · {sim.S.runs}출동");
                if (log != null) break; // Balance compares first lives, including failed ones.
                sim.NextClone();
                if (!sim.PickMain(main)) sim.PickMain(0);
                continue;
            }
            ladder?.BeforeShop(sim, Min());
            opened?.Invoke(sim);
            var bought = Shop(sim, profile, out int affordable);
            ladder?.AfterShop(sim, Min());
            shopClock += ShopSec + (sim.M.clone == 1 ? ShopBuySec : RepeatBuySec) * bought.Count;
            int zone = sim.Frontier;
            bool hadGate = sim.GateUp;
            sim.StartRun();
            var run = sim.R;
            if (run.over || hadGate != (run.launchGate != null) || run.launchOrbit != SweepSim.OrbitOrder[zone])
                throw new InvalidOperationException($"Unexpected launch: seed {seed}, orbit {run.launchOrbit}, zone {zone}");
            if (hadGate) result.gateUsed[zone]++;
            Fly(sim, rng, ignoreSignatures);
            result.flights++;
            result.autoSeconds += run.autoSeconds;
            ladder?.AfterRun(sim, zone, hadGate, run, Min());
            if (verbose && !quiet) Console.WriteLine($"#{sim.M.clone} {Min():0.0}분 · {sim.S.runs}출동 · {SweepSim.ZoneName[zone]} · 도전 {sim.S.gateRuns} · {string.Join(" ", bought)}");
            if (log != null)
            {
                var boss = sim.Boss;
                var gate = run.launchGate;
                double left = gate == null || gate.dead ? 0 : (double)gate.hp / gate.max;
                log.WriteLine(FormattableString.Invariant($"{profile},{seed},{result.flights},{zone},{hadGate},{run.clean},{run.t:F3},{run.payout:F0},{sim.S.cash:F0},{affordable},{bought.Count},{run.autoSeconds:F3},{boss.serial},{boss.successes},{boss.failures},{run.lostToBoss:F2},{left:F4},{sim.S.dead},{sim.M.won},{string.Join(";", bought)}"));
            }
        }
        result.won = sim.M.won;
        result.minutes = Min();
        result.combatMinutes = sim.M.playSeconds / 60;
        result.frontier = sim.Frontier;
        if (!quiet)
            Console.WriteLine($"seed={seed} profile={profile} won={result.won} flights={result.flights} combat={result.combatMinutes:F1}m total={result.minutes:F1}m gameOver={result.gameOvers} last={SweepSim.ZoneName[result.frontier]}");
        return result;
    }

    static void Balance(string path, int count, bool ignoreSignatures)
    {
        if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
        using var log = new System.IO.StreamWriter(System.IO.File.Open(path, System.IO.FileMode.CreateNew));
        log.WriteLine("profile,seed,run,zone,boss,cleanup,seconds,income,cash,affordable,purchases,autoSeconds,patterns,stopped,missed,fuelLost,bossLeft,dead,won,boughtBeforeFlight");
        Console.WriteLine($"Fresh saves, first life only, income x{SweepSim.BotEarn}, {count} seeds per profile, ignoreSignatures={ignoreSignatures}");
        foreach (string profile in Profiles)
        for (int n = 0; n < count; n++)
        {
            var result = Run(3 + 4 * n, false, profile: profile, log: log, ignoreSignatures: ignoreSignatures);
            if (!result.won && result.gameOvers == 0) throw new InvalidOperationException("Campaign did not resolve");
            log.Flush();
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
