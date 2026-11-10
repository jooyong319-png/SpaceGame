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
static class Program
{
    const double ShopSec = 22;       // 정비소에서 보내는 시간 (판마다)
    const double Dt = 0.05;

    // 🔫 10-10 무기 8개가 무기고에서 바로 뻗는다 — 사람처럼 무기는 둘까지만 골라 판다 (싼 것부터 다 사면 돈이 흩어진다)
    public static readonly string[] GateDmgNodes = { "c_pow", "c_spd", "c_crit", "c_double", "m2_pow", "m_claw", "k_claw", "i_claw" };
    static bool BotWeaponOk(SweepSim sim, int i)
    {
        var id = SweepSim.Nodes[i].id;
        if (int.TryParse(Environment.GetEnvironmentVariable("FORM"), out int form))
        {   // 🔫 11-08 FORM=2~7 — 주포 특화 + 그 형태로만 (어떤 형태든 완주하나)
            if (id == "t_main" || id == SweepSim.FormNode[form]) return true;
            if (SweepSim.IsForm(id) || SweepSim.IsGeneralCombat(id)) return false;
            var fo = SweepSim.FormOf(id); if (fo != null) return fo == SweepSim.FormNode[form];
            return true;
        }
        if (id == "t_main") return false;   // 🌳 11-07 봇은 종합 장비로
        if (Array.IndexOf(SweepSim.WeaponNode, id) <= 0) return true;
        int own = 0; foreach (var w in SweepSim.WeaponNode) if (w != null && sim.S.lv[Array.FindIndex(SweepSim.Nodes, x => x.id == w)] > 0) own++;
        return own < (Environment.GetEnvironmentVariable("BOTW") is string bw ? int.Parse(bw) : 2);
    }
    static void BotPickOffer(SweepSim sim)
    {   // 🎁 10-10 스테이지 보상 — 제일 높은 등급 (NOOFFER=1 이면 건너뛰기)
        if (sim.S.offer == null || sim.S.offer.Count == 0) return;
        int best = -1; double bs = -1e9;
        for (int k = 0; k < sim.S.offer.Count; k++)
        {   // 빈 칸 먼저 · 높은 등급 · 연료를 깎는 부품은 피한다 · 지금 것보다 낮은 등급과는 안 바꾼다
            var d = Parts.Defs[sim.S.offer[k]]; int old = sim.S.parts[d.slot];
            double sc = d.rar * 10 + (old < 0 ? 25 : -10 * Parts.Defs[old].rar);
            for (int j = 0; j < d.k.Length; j++) if (d.k[j] == "fuel" && d.v[j] < 0) sc -= 30;
            if (sc > bs) { bs = sc; best = k; }
        }
        if (bs < 0) best = -1;
        sim.PickOffer(Environment.GetEnvironmentVariable("NOOFFER") == "1" ? -1 : best);
    }

    static void Main(string[] args)
    { { var infl = Environment.GetEnvironmentVariable("INFL"); if (infl != null) SweepSim.InflateK = double.Parse(infl, System.Globalization.CultureInfo.InvariantCulture); } { var bv = Environment.GetEnvironmentVariable("BILLV"); if (bv != null) { var q = bv.Split(','); for (int k = 0; k < q.Length && k < SweepSim.BillK.Length; k++) SweepSim.BillK[k] = double.Parse(q[k]); } } { var duev = Environment.GetEnvironmentVariable("DUEV"); if (duev != null) { var q = duev.Split(','); for (int k = 0; k < q.Length && k < SweepSim.Bills.Length; k++) SweepSim.Bills[k].due = int.Parse(q[k]); } }   // 🎓 11-08 청구서 BillK 통째 실험 if (double.TryParse(Environment.GetEnvironmentVariable("BILLK"), out double bk)) for (int q = 0; q < SweepSim.BillK.Length; q++) SweepSim.BillK[q] *= bk;   // 🎓 11-08 청구서 배율 · 첫 회사 빚 배수 실험
        { string e;   // 🏹 작살 숫자 맞추기용 — HARP=첫방,감소,반경,더튀기
          if ((e = Environment.GetEnvironmentVariable("HARP")) != null) { var p = e.Split(','); SweepSim.HarpoonFirst = double.Parse(p[0]); SweepSim.HarpoonDecay = double.Parse(p[1]); SweepSim.HarpoonHopBase = double.Parse(p[2]); SweepSim.HarpoonExtraN = double.Parse(p[3]); if (p.Length > 5) { SweepSim.HarpoonPerLv = double.Parse(p[4]); SweepSim.HarpoonPerPlanet = double.Parse(p[5]); } if (p.Length > 6) SweepSim.HarpoonBoomK = double.Parse(p[6]); } }
        SweepSim.BotEarn = double.TryParse(Environment.GetEnvironmentVariable("EARN"), out double be) ? be : 1;   // 🤖 10-18 사장님 「×3 말고 공속(연타)이 더 정확」 — 벌이 곱은 1, 대신 사장님 빌드 기록의 초당 누름으로 쏜다 (예전 ×3 · 09-26 첫 청구서 기록)
        if (Environment.GetEnvironmentVariable("RELAYOUT") == "1") Worth.Apply();                     // 📐 10-20 새 배치 시안 비교
        Hand.Load();                                                                                     // 🖱 playlog 에 사장님 손 기록이 있으면 봇이 따라 한다 (09-29)
        if (double.TryParse(Environment.GetEnvironmentVariable("DVAL"), out double dv)) SweepSim.DroneValK = dv;   // 🛸 드론 값 몫 맞춤용
        if (double.TryParse(Environment.GetEnvironmentVariable("FROSTK"), out double fk)) SweepSim.FrostK = fk;   // ❄ 냉동선 맞춤용
        if (double.TryParse(Environment.GetEnvironmentVariable("FHOLD"), out double fh)) SweepSim.FrostHold = fh;
        if (double.TryParse(Environment.GetEnvironmentVariable("BPOW"), out double bp)) SweepSim.BlastPowK = bp;
        if (double.TryParse(Environment.GetEnvironmentVariable("TANKR"), out double tr)) SweepSim.TankR = tr;   // 💥 폭발 탱크 · 기폭 장치 반경 맞춤
        if (double.TryParse(Environment.GetEnvironmentVariable("DETR"), out double dr)) SweepSim.DetR = dr;
        if (double.TryParse(Environment.GetEnvironmentVariable("REDV"), out double rv)) SweepSim.RedBlastVal = rv;   // 💥 빨간 폭발 값 배수
        if (double.TryParse(Environment.GetEnvironmentVariable("POUCH"), out double pk)) SweepSim.PouchK = pk;   // 💰 돈 주머니 배수
        { var zk = Environment.GetEnvironmentVariable("ZK"); if (!string.IsNullOrEmpty(zk)) { var p = zk.Split(','); for (int i = 0; i < p.Length && i < SweepSim.ZoneCostK.Length; i++) SweepSim.ZoneCostK[i] = double.Parse(p[i]); } }   // 💰 행성 배수 맞춤 (09-27)
        if (double.TryParse(Environment.GetEnvironmentVariable("DRONEC"), out double dcc)) SweepSim.DroneCostK = dcc;   // 💰 드론 줄 칸 값
        if (double.TryParse(Environment.GetEnvironmentVariable("BHC"), out double bhc)) SweepSim.BhCostK = bhc;   // 💰 블랙홀 줄 칸 값
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        if (double.TryParse(Environment.GetEnvironmentVariable("FORMVAL"), out double fv)) SweepSim.FormValK = fv;
        if (double.TryParse(Environment.GetEnvironmentVariable("LOANMULT"), out double lm)) SweepSim.LoanMult = lm;
        if (args.Length > 0 && args[0] == "zones") { for (int z = 0; z < 6; z++) { double sum = 0; var ids = new List<string>(); for (int i = 0; i < SweepSim.NodeCount; i++) if (SweepSim.Zone[i] == z && SweepSim.ZoneNeed(i)) { sum += SweepSim.Nodes[i].first; ids.Add(SweepSim.Nodes[i].id + ":" + SweepSim.Nodes[i].first); } Console.WriteLine($"구역 {z} {SweepSim.ZoneName[z]} 칸 {ids.Count} 합 {sum:0}"); Console.WriteLine("   " + string.Join(" ", ids)); } return; }
        if (args.Length > 0 && args[0] == "zonecost")
        {   // 💸 11-08 행성(구역)별 칸 값 — 첫 단계 싼 것 · 가운데 · 비싼 것 · 끝까지 가운데 · 끝까지 최대 (무한 칸 · 항로 칸 빼고)
            for (int z = 0; z < SweepSim.OrbitOrder.Length; z++)
            {
                var sim = new SweepSim(null, null, 1); sim.S.planets = 0; for (int q = 0; q <= z; q++) sim.S.planets |= 1 << SweepSim.OrbitOrder[q];
                var first = new List<double>(); var full = new List<double>();
                for (int i = 0; i < SweepSim.NodeCount; i++) { var nd = SweepSim.Nodes[i]; if (nd.id.StartsWith("p_") || SweepSim.Retired(i)) continue; double t = 0; for (int l = 0; l < nd.max; l++) t += sim.CostOf(i, l); first.Add(sim.CostOf(i, 0)); full.Add(t); }
                first.Sort(); full.Sort();
                Console.WriteLine($"{z}	{SweepSim.Orbits[SweepSim.OrbitOrder[z]].name}	{first[0]:0.###e+0}	{first[first.Count / 2]:0.###e+0}	{first[first.Count - 1]:0.###e+0}	{full[full.Count / 2]:0.###e+0}	{full[full.Count - 1]:0.###e+0}	{first.Count}");
            }
            return;
        }
        if (Environment.GetEnvironmentVariable("ZONEK") is string zoneKs) { var parts = zoneKs.Split(','); for (int q = 0; q < parts.Length && q < SweepSim.ZoneCostK.Length; q++) SweepSim.ZoneCostK[q] = double.Parse(parts[q], System.Globalization.CultureInfo.InvariantCulture); }   // 💸 11-10 행성 배수 시험
        if (double.TryParse(Environment.GetEnvironmentVariable("INFLATE"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var infk)) SweepSim.InflateK = infk;   // 💸 11-10 물가 상승 시험 (예: INFLATE=0.004)
        if (args.Length > 0 && args[0] == "count")
        {   // 🔢 11-10 칸 수 · 단계 합 (항로 · 없앤 칸 빼고 · 무한 칸은 따로)
            int nodes = 0, routes = 0, inf = 0; long lv = 0; var big = new List<string>();
            for (int i = 0; i < SweepSim.NodeCount; i++) { var nd = SweepSim.Nodes[i]; if (SweepSim.Retired(i)) continue; if (nd.id.StartsWith("p_")) { routes++; continue; } if (nd.max >= 100) { inf++; big.Add(nd.id + ":" + nd.max); continue; } nodes++; lv += nd.max; }
            Console.WriteLine($"칸 {nodes} · 단계 합 {lv} · 항로 {routes} · 무한(100단계+) {inf} {string.Join(",", big)}");
            return;
        }
        if (args.Length > 0 && args[0] == "zoneprice")
        {   // 💸 11-10 그 행성에서 새로 열리는 칸(Zone == z)만 — 첫 단계 값 가운데 · 가장 싼 · 가장 비싼 · 칸 수 · 그 행성 칸 끝까지 합
            for (int z = 0; z < SweepSim.OrbitOrder.Length; z++)
            {
                var sim = new SweepSim(null, null, 1); sim.S.planets = 0; for (int q = 0; q <= z; q++) sim.S.planets |= 1 << SweepSim.OrbitOrder[q];
                var first = new List<double>(); double sum = 0;
                for (int i = 0; i < SweepSim.NodeCount; i++) { var nd = SweepSim.Nodes[i]; if (SweepSim.Zone[i] != z || nd.id.StartsWith("p_") || SweepSim.Retired(i)) continue; first.Add(sim.CostOf(i, 0)); for (int l = 0; l < Math.Min(nd.max, 30); l++) sum += sim.CostOf(i, l); }
                if (first.Count == 0) continue; first.Sort();
                Console.WriteLine($"ZP	{z}	{SweepSim.Orbits[SweepSim.OrbitOrder[z]].name}	{first.Count}	{first[0]:0}	{first[first.Count / 2]:0}	{first[first.Count - 1]:0}	{sum:0}");
            }
            return;
        }
        if (args.Length > 0 && args[0] == "maxcost")
        {   // 💸 11-08 사장님 「사면 살수록 비싸지는 것 빼면 제일 비싼 스킬」 — 물가 1배 · 구역 z 기준 · 칸 하나 끝까지(무한 칸은 20단계까지)
            for (int z = 0; z < SweepSim.OrbitOrder.Length; z++)
            {
                var sim = new SweepSim(null, null, 1); sim.S.planets = 0; for (int q = 0; q <= z; q++) sim.S.planets |= 1 << SweepSim.OrbitOrder[q];
                var rows = new List<(double tot, double one, string id, int n)>();
                for (int i = 0; i < SweepSim.NodeCount; i++) { var nd = SweepSim.Nodes[i]; if (nd.id.StartsWith("p_")) continue; int mx = nd.max; double t = 0, top = 0; for (int l = 0; l < mx; l++) { double c = sim.CostOf(i, l); t += c; top = Math.Max(top, c); } rows.Add((t, top, nd.id + " " + nd.name, mx)); }
                rows.Sort((a, b) => b.tot.CompareTo(a.tot));
                Console.WriteLine($"== 구역 {z} {SweepSim.Orbits[SweepSim.OrbitOrder[z]].name}");
                foreach (var r in rows.Take(5)) Console.WriteLine($"   {r.id,-24} 단계 {r.n,2}  끝까지 {r.tot:0.###e+0}  한 단계 최대 {r.one:0.###e+0}");
            }
            return;
        }
        if (args.Length > 0 && args[0] == "prices")
        {   // 💰 10-18 행성 구역마다 칸 화면 값 (첫 단계 · 마지막 단계) — 물가는 산 칸 0
            var sim = new SweepSim(null, null, 1);
            foreach (int zi in new[] { 0, 3, 4, 7, 11 })
            {
                sim.S.planets = 0; for (int q = 1; q <= zi; q++) sim.S.planets |= 1 << SweepSim.OrbitOrder[q];
                var list = new List<(double first, double last, string name)>();
                for (int i = 0; i < SweepSim.NodeCount; i++) { var n = SweepSim.Nodes[i]; if (n.id.StartsWith("p_") || SweepSim.Retired(i)) continue; int mx = Math.Min(n.max, 30); list.Add((sim.CostOf(i, 0), sim.CostOf(i, mx - 1), n.name + " (" + n.max + ")")); }
                Console.WriteLine($"## {SweepSim.ZoneName[zi]} 구역");
                foreach (var x in list.OrderByDescending(x => x.last).Take(5)) Console.WriteLine($"   마지막 {x.last,22:N0}   첫 {x.first,20:N0}   {x.name}");
                Console.WriteLine("   무기 첫 값: " + string.Join(" · ", SweepSim.WeaponNode.Where(w => w != null).Select(w => { int wi = Array.FindIndex(SweepSim.Nodes, n => n.id == w); return SweepSim.Nodes[wi].name + " " + sim.CostOf(wi, 0).ToString("N0"); })));   // 🔫 10-19 8종 같은 값인지
            }
            return;
        }
        if (args.Length > 0 && args[0] == "cells")
        {   // 🌳 10-17 트리 빈자리 찾기 — 칸이 차지한 자리를 격자로 (. = 빈 곳)
            var occ = new Dictionary<(int, int), string>();
            for (int i = 0; i < SweepSim.NodeCount; i++) { var id = SweepSim.Nodes[i].id; if (!SweepSim.Layout.TryGetValue(id, out var pl)) continue; int n = SweepSim.Tiles(i); for (int j = 1; j <= n; j++) occ[(pl.x + pl.dx * (j - 1), pl.y + pl.dy * (j - 1))] = id; }
            for (int y = -14; y <= 14; y++) { var sb = new System.Text.StringBuilder(); sb.Append(y.ToString().PadLeft(3) + " "); for (int x = -13; x <= 11; x++) sb.Append(occ.TryGetValue((x, y), out var o) ? (o.Length > 6 ? o.Substring(0, 6) : o).PadRight(7) : ".      "); Console.WriteLine(sb); }
            return;
        }
        if (args.Length > 0 && args[0] == "econ") { Econ(args.Length > 1 && int.TryParse(args[1], out int en) ? en : 10); return; }   // 💰 경제 진단 — 돈이 남는지 · 칸이 싼지 · 판 길이
        if (args.Length > 0 && args[0] == "movecost") { Worth.Costs(); return; }
        if (args.Length > 0 && args[0] == "worth") { Worth.Run(args.Length > 1 && int.TryParse(args[1], out int wn) ? wn : 6); return; }   // 📐 10-20 칸마다 효과 대비 값
        if (args.Length > 0 && args[0] == "forms") { Worth.Forms(args.Length > 1 && int.TryParse(args[1], out int fn) ? fn : 4); return; }   // 🔫 11-10 형태별 세기
        if (args.Length > 0 && args[0] == "bal") { Balance(args.Length > 1 && int.TryParse(args[1], out int bn) ? bn : 20); return; }   // 📊 밸런스 보고서
        if (args.Length > 0 && args[0] == "test") { Environment.ExitCode = Tests.RunAll(args.Length > 1 && int.TryParse(args[1], out int tn) ? tn : 12); return; }   // 🧪 헤드리스 테스트
        var seeds = args.Length > 0 && int.TryParse(args[0], out int one) ? new[] { one } : new[] { 3, 7, 11 };
        bool verbose = args.Contains("verbose");
        foreach (var s in seeds) Run(s, verbose);
    }

    public class Result { public double skill, route, billPaid; public bool won; public double minutes; public int bankrupt, bill; public double[] billAt = new double[13], planetAt = new double[12]; public List<double> bankAt = new List<double>(); public List<int> bankBill = new List<int>(); public double tree; public List<int>[] slack = Enumerable.Range(0, 13).Select(_ => new List<int>()).ToArray(), win = Enumerable.Range(0, 13).Select(_ => new List<int>()).ToArray(); }
    public static double TreePct(SweepSim sim) { double h = 0, m = 0; for (int i = 0; i < SweepSim.NodeCount; i++) { var nd = SweepSim.Nodes[i]; if (nd.id.StartsWith("p_") || nd.id == "e_quest") continue; h += Math.Min(sim.S.lv[i], nd.max); m += nd.max; } return m > 0 ? h / m * 100 : 0; }
    static bool quiet;
    public static Func<SweepSim, bool> ShopHook;
    public static Result RunQuiet(int seed) { quiet = true; try { return Run(seed, false); } finally { quiet = false; } }

    static Result Run(int seed, bool verbose)
    {
        var sim = new SweepSim(null, null, seed);
        bool hire = Environment.GetEnvironmentVariable("HIRE") != "0";   // HIRE=0 → 사은품 없이 (전후 비교용)
        if (int.TryParse(Environment.GetEnvironmentVariable("SHIP"), out int forceShip)) { sim.M.shipsOwned = 255; sim.M.ship = forceShip; }   // 🚀 배 비교용 (SHIP=0 빔 · 1 산탄 · 2 작살)
        var rng = new Random(seed * 31 + 1);
        double ax = 600, ay = 360, tx = 600, ty = 360, retarget = 0, shopClock = 0, revWait = 0;
        var log = new List<string>();
        double earnX = double.TryParse(Environment.GetEnvironmentVariable("EARNX"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ex0) ? ex0 : 1;   // 🖱 11-08 사장님 「x3 도 필요 없을 것 같다 · 못하는 사람 기준」 — 기본 봇 = 못하는 사람(×1) · 사장님 봇은 EARNX=3 (관문 판단 넣고 몇 판째 몇 장 기준)
        double lastMain = 0;   // 🛰 11-08 지난 판 주포 피해 — 관문을 한 판에 깰 수 있나 판단
        var earnHist = new List<double>(); bool oldSave = Environment.GetEnvironmentVariable("SAVE") != "1";   // 💰 11-08 최근 판 벌이 · SAVE=1 이면 사람처럼 모으기 (해 보니 파산 2.5 → 7.4 · 키우는 게 훨씬 이득이라 기본은 예전 방식)
        var segEarn = new double[9]; var segRuns = new int[9]; var segSplit = new double[9, 3];
        double Min() => (sim.M.playSeconds + shopClock) / 60; bool nopay = Environment.GetEnvironmentVariable("NOPAY") == "1";

        var rec = new Result(); for (int k = 0; k < 13; k++) rec.billAt[k] = -1; for (int k = 0; k < 12; k++) rec.planetAt[k] = -1;
        void Mark() { if (rec.billAt[sim.S.bill] < 0) for (int k = 0; k <= sim.S.bill; k++) if (rec.billAt[k] < 0) rec.billAt[k] = Min(); for (int pi = 0; pi < 12; pi++) if (rec.planetAt[pi] < 0 && sim.Open(pi)) rec.planetAt[pi] = Min(); }
        for (int guard = 0; guard < 400 && !sim.M.won; guard++)
        {
            if (hire && !sim.S.hired) sim.SignHire();                       // ✍ 새 회사 — 할부 계약서 사은품
            Mark();
            if (ShopHook != null && ShopHook(sim)) break;                   // 📐 10-20 칸 값어치 재기 — 상태를 떠 가면 멈춘다
            // ── 정비소
            if (sim.M.careerOpen)
            {
                bool bought = true;
                while (bought) { bought = false; int best = -1, bc = 999; for (int i = 0; i < SweepSim.UpCount; i++) { int c = sim.UpCost(i); if (c > 0 && c <= sim.M.credit && c < bc) { bc = c; best = i; } } if (best >= 0) { sim.BuyUp(best); bought = true; } }   // 🛠 격납고 — 싼 영구 강화부터
                sim.CloseCareer();
            }
            if (nopay && sim.S.overdue && !sim.M.cleanReady) { sim.S.cash += sim.BillAmount; sim.PayBill(); }   // 🎓 11-08 기준 봇 — 청구서는 기한 날 공짜로 넘어간다 (성장만 잰다)
            if (!sim.M.cleanReady)
            {
                int dueWas = sim.S.billDue, billWas = sim.S.bill; bool overWas = sim.S.overdue;
                if (!nopay && sim.PayBill()) { rec.slack[billWas].Add(overWas ? -1 : dueWas); rec.win[billWas].Add(overWas ? -1 : dueWas); }
                BotPickOffer(sim);
                if (sim.S.bill != billWas) log.Add($"{Min(),6:0.0}분  {sim.M.company}대  청구서 {sim.S.bill} 갚음  (출동 {sim.S.runs})");
                // 납부일 — 모자라면 대출받아 갚는다. 한도가 모자라면 파산
                if (sim.S.overdue && sim.S.cash < sim.BillAmount)
                {
                    double need = sim.BillAmount - sim.S.cash;
                    int lb = sim.S.bill;
                    if (sim.LoanAndPay()) { rec.slack[lb].Add(-2); rec.win[lb].Add(-2); }
                    BotPickOffer(sim);
                    if (sim.S.bill != lb) log.Add($"{Min(),6:0.0}분  {sim.M.company}대  🏦 대출 {need:0} 받아 청구서 {sim.S.bill} 갚음 · 빚 {sim.S.debt:0}");
                }
                if (sim.CanBankrupt && sim.S.overdue)
                {
                    log.Add($"{Min(),6:0.0}분  {sim.M.company}대  💥 파산 (청구서 {sim.S.bill} · 출동 {sim.S.runs} · 신용 +{sim.S.creditPending} · 돈 {sim.S.cash:0} · 빚 {sim.S.debt:0} · 파산보험 {sim.Lv("x_bh_eco")} · 남은 신용 {sim.M.credit:0})");   // 10-08 끝나지 않음 진단
                    rec.bankAt.Add(Min()); rec.bankBill.Add(sim.S.bill); rec.slack[sim.S.bill].Add(-9); foreach (var w in rec.win) w.Clear();
                    sim.Bankrupt(); earnHist.Clear();
                    continue;
                }
                if (sim.S.bill >= SweepSim.Bills.Length && sim.RepayDebt()) log.Add($"{Min(),6:0.0}분  {sim.M.company}대  🏦 빚 갚는 중 · 남은 빚 {sim.S.debt:0}");
                sim.SetOrbit(sim.MaxOrbit);
                // 사기 — 청구서 몫은 남겨 두고 싼 것부터
                // 기한이 한 판 남았거나 연체 중이면 모은다 (사람도 그렇게 한다)
                double reserve = sim.S.overdue || sim.S.billDue <= 1 ? double.MaxValue : Math.Min(sim.BillAmount, sim.S.cash * 0.35);
                if (!oldSave && earnHist.Count > 0)
                {   // 💰 11-08 사장님 「한 판 벌이로 못 내면 스킬 찍고 돈 또 다 없어지는 방식」 → 사람처럼: 남은 판 벌이로 모자랄 만큼은 남긴다 (SAVE=1 일 때만)
                    double avg = 0; foreach (var e in earnHist) avg += e; avg = earnHist.Count > 0 ? avg / earnHist.Count : 0;
                    reserve = sim.S.overdue ? double.MaxValue : Math.Max(0, Math.Min(sim.BillAmount, sim.BillAmount - 0.85 * avg * sim.S.billDue));
                }   // 첫 청구서 전엔 아끼지 않는다 (자동 집게부터)
                // 🪐 사람처럼 — 「지구 구역 3/6 — 다 찍으면 달 항로」 안내를 따라 구역 칸부터 채운다 (09-25 밸런스: 가장 싼 것만 사면 빔 위력만 올리다 달이 22분)
                if (sim.GateReady && sim.HasGate && lastMain * 0.9 < (sim.GateMulti ? sim.GateMax1 : sim.GateMax) && Environment.GetEnvironmentVariable("OLDGATE") != "1")
                    for (int loop = 0; loop < 20; loop++)
                    {   // 🛰 11-08 관문이 풀렸는데 못 깨면 — 관문 피해 칸(빔 위력 · 증폭 · 치명 · 두 번 · 주포 위력 · 과충전)부터
                        int gb = -1; double gc = double.MaxValue;
                        for (int i = 0; i < SweepSim.NodeCount; i++) if (Array.IndexOf(GateDmgNodes, SweepSim.Nodes[i].id) >= 0 && sim.State(i) == NodeSt.Can && sim.TileCost(i) < gc) { gc = sim.TileCost(i); gb = i; }
                        if (gb < 0 || reserve == double.MaxValue || sim.S.cash - gc < reserve) break;
                        sim.Buy(gb);
                    }
                if (Environment.GetEnvironmentVariable("FORM") == null) sim.PickGeneral();   // 🌳 11-10 강화 방향 — 봇은 보조 무기 쪽
                for (int loop = 0; loop < 30 && sim.ZoneLeft(sim.ZoneOpen) > 0; loop++)
                {
                    int zb = -1; double zc = double.MaxValue;
                    for (int i = 0; i < SweepSim.NodeCount; i++) if (SweepSim.Zone[i] == sim.ZoneOpen && SweepSim.ZoneNeed(i) && sim.S.lv[i] == 0 && sim.State(i) == NodeSt.Can && sim.TileCost(i) < zc) { zc = sim.TileCost(i); zb = i; }
                    if (zb < 0 || reserve == double.MaxValue || sim.S.cash - zc < reserve) break;
                    sim.Buy(zb);
                }
                for (int loop = 0; loop < 60; loop++)
                {
                    int best = -1; double bc = double.MaxValue;
                    for (int i = 0; i < SweepSim.NodeCount; i++) if (!SweepSim.Nodes[i].id.StartsWith("p_") && SweepSim.Nodes[i].id != "e_shop" && BotWeaponOk(sim, i) && sim.State(i) == NodeSt.Can && sim.TileCost(i) < bc) { bc = sim.TileCost(i); best = i; }
                    if (best < 0 || reserve == double.MaxValue || sim.S.cash - bc < reserve) break;
                    sim.Buy(best);
                }
            }
            if (econOn)
            {   // 💰 가게를 나설 때 — 열린 칸(항로 제외)이 얼마나 남았고 얼마인가
                int cn = 0; double cmin = double.MaxValue, csum = 0, own = 0;
                for (int i = 0; i < SweepSim.NodeCount; i++)
                {
                    if (sim.S.lv[i] > 0) own++;
                    if (SweepSim.Nodes[i].id.StartsWith("p_") || SweepSim.Nodes[i].id == "e_shop" || SweepSim.Nodes[i].id == "t_main" || sim.State(i) != NodeSt.Can) continue;
                    double c = sim.TileCost(i); cn++; csum += c; if (c < cmin) cmin = c;
                }
                eb = Math.Min(11, sim.S.bill); eCanMin = cn > 0 ? cmin : -1; eCanSum = csum;
                E[eb, 9] += sim.ZoneOpen; E[eb, 0] += 1; E[eb, 1] += cn == 0 ? 1 : 0; E[eb, 2] += own / SweepSim.NodeCount;
            }
            shopClock += ShopSec;
            if (Environment.GetEnvironmentVariable("DBG") == "shop") { int si = Array.FindIndex(SweepSim.Nodes, x => x.id == "e_shop"); double b = sim.ShopBase; Console.WriteLine($"SHOP	{Min():0.0}	{sim.M.company}	{sim.S.bill}	{Array.IndexOf(SweepSim.OrbitOrder, sim.S.orbit)}	{sim.S.cash:0}	{sim.S.runAvg:0}	{b:0}	{sim.State(si)}	{sim.TileCost(si):0}	{SweepSim.Zone[si]}	{sim.ZoneOpen}"); }   // 🔩 가게 값 재기 (09-27)
            if (Environment.GetEnvironmentVariable("DBG") == "2" && Min() > 90) Console.WriteLine($"  {Min(),5:0.0}분 돈 {sim.S.cash,12:0} 청구서 {sim.S.bill}({sim.BillAmount:0}) 기한 {sim.S.billDue}{(sim.S.overdue ? " 연체" : "")} 구역 {sim.ZoneOpen} 남음 {sim.ZoneLeft(sim.ZoneOpen)} 해왕성 {sim.State(Array.FindIndex(SweepSim.Nodes, x => x.id == "p_nep"))} 빚 {sim.S.debt:0} 궤도 {SweepSim.Orbits[sim.S.orbit].name}");

            // ── 출동
            int seg = Math.Min(8, sim.S.bill + 1);
            sim.StartRun();
            var R = sim.R;
            int hb = Math.Min(12, sim.S.bill);
            bool gateRun = sim.GateJunk != null && sim.GateReady && !sim.S.overdue && sim.S.billDue >= 3 && (Environment.GetEnvironmentVariable("OLDGATE") == "1" ? rng.NextDouble() < (Hand.On ? Hand.GateAim[hb] : 0.35) : lastMain * 0.9 >= (sim.GateMulti ? sim.GateMax1 : sim.GateMax));   // 🛰 11-08 사장님 「깰 수 있는지 판단도 못하고」 — 지난 판 주포 피해로 한 판에 깰 수 있을 때만 (OLDGATE=1 이면 예전 확률)   // 🖱 사장님이 관문을 노린 비율   // 🛰 청구서 기한이 넉넉할 때 가끔 관문만 노린다   // 🛰 사람처럼 — 트리에서 한도까지 다 샀고 청구서가 급하지 않으면 관문만 노린다
            long h0 = SweepSim.DbgHits, o0 = SweepSim.DbgOneShot, k0 = SweepSim.DbgKills;
            long ticks = 0; double handSeg = 0, tapHold = 0; bool segHeld = true;
            sim.ManualFire = Hand.On; sim.FireHeld = true;                    // 🖱 손 기록이 있으면 게임처럼 수동 사격 — 누르고 있을 때만 빔
            while (!R.over)
            {
                if (Hand.On)
                {
                    handSeg -= Dt; if (handSeg <= 0) { handSeg = 1; segHeld = rng.NextDouble() < Hand.Held[hb]; }   // 1초마다 「누르고 있나」를 사장님 비율로
                    tapHold -= Dt;
                    if (rng.NextDouble() < Hand.Rate[hb] * Dt) { tapHold = 0.1; sim.FireHeld = true; sim.PressFire(); }   // 사장님 초당 누름만큼 — 누르는 순간은 누르고 있는 것
                    sim.FireHeld = segHeld || tapHold > 0;
                }
                else sim.MouseHeld = ((int)R.t) % 2 == 0;                     // 🔥 10-19 손 기록이 없으면 사장님처럼 절반쯤 누르고 있다 (1초씩 번갈아 · 난수는 안 씀)
                if (++ticks > 20000) { if (!quiet) Console.WriteLine($"  ⚠ 판이 안 끝난다: 연료 {R.fuel:0.0} 붙잡음 {R.holding} 연쇄대기 {R.pend.Count} 잔해 {R.junk.Count}"); break; }
                retarget -= Dt;
                var gj = gateRun ? sim.GateJunk : null;
                if (gj != null) { tx = gj.x; ty = gj.y; double kg = Math.Min(1, Dt * 8); ax += (tx - ax) * kg; ay += (ty - ay) * kg; }
                else if (sim.ClawR <= 0)
                {
                    // 범위가 없을 땐 가까운 것 하나에 커서를 올려 둔다 (집게는 저절로 친다)
                    if (retarget <= 0) { retarget = 0.4; Nearest(sim, ax, ay, ref tx, ref ty); }
                    double kk = Math.Min(1, Dt * 12); ax += (tx - ax) * kk; ay += (ty - ay) * kk;
                }
                else
                {
                    if (retarget <= 0) { retarget = 1.5; Densest(sim, rng, ref tx, ref ty); }
                    double k = Math.Min(1, Dt * 3); ax += (tx - ax) * k; ay += (ty - ay) * k;
                }
                // 블랙홀 스킬 — 칸이 있으면 가끔 빽빽한 곳에 연다 (3초 뒤 저절로 터진다)
                bool cast = false;
                if (!R.holding && R.shots > 0 && R.t > 3 && R.fuel > 4 && rng.NextDouble() < Dt / 2.5) { Densest(sim, rng, ref tx, ref ty); ax = tx; ay = ty; cast = true; }
                if (Environment.GetEnvironmentVariable("BOTLATE") != "0")
                {   // 🪐 11-10 후반 특성에 반응 (BOTLATE=0 이면 무반응 — 비교용)
                    if (sim.KnotOn && !R.holding) { ax += (R.knotX - ax) * Math.Min(1, Dt * 10); ay += (R.knotY - ay) * Math.Min(1, Dt * 10); }   // 오르트 — 매듭을 겨눠 블랙홀이 거기서 열리길 (블랙홀은 쏠 때 확률로 조준점에 열린다)
                    if (sim.EarlyOn) { ax += (R.emX - ax) * Math.Min(1, Dt * 10); ay += (R.emY - ay) * Math.Min(1, Dt * 10); }   // 🎯 앞쪽 표식
                    if (sim.CalOn) { ax += (R.calX - ax) * Math.Min(1, Dt * 10); ay += (R.calY - ay) * Math.Min(1, Dt * 10); }   // 성간 — 표식을 잠깐 겨눈다
                    if (sim.Trait == 11)
                    {   // 태양권 계면 — 전탄을 들고 있다가 반전 때 (7초 넘게 기다리면 그냥)
                        sim.VolleyManual = true;
                        if (sim.VolleyReady) { revWait += Dt; if (sim.RevOn || revWait > 7) { sim.FireVolley(); revWait = 0; } } else revWait = 0;
                    }
                    else sim.VolleyManual = false;
                }
                sim.Tick(Dt, ax, ay, true, cast);
                while (sim.Events.Count > 0) sim.Events.Dequeue();
            }
            if (Environment.GetEnvironmentVariable("DBG") == "gate" && sim.S.bill < 4) Console.WriteLine($"  {Min(),5:0.0}분 청구서 {sim.S.bill} 관문판 {gateRun} 관문 {(sim.GateJunk != null ? sim.GateJunk.hp + "/" + sim.GateJunk.max : "-")} max {sim.S.gateMax:0} 돈 {sim.S.cash:0} 청구 {sim.BillAmount:0} 살칸없음 {CappedOut(sim)} 화력 {sim.Pow:0.0}");
            if (R.clean) { log.Add($"{Min(),6:0.0}분  ✨ 청산 출동 끝 — 빚 청산"); break; }
            if (Environment.GetEnvironmentVariable("DBG") == "first" && sim.M.company == 1 && sim.S.bill < 3) { int canN = 0, ownN = 0; double cmin = 0; for (int i = 0; i < SweepSim.NodeCount; i++) { if (sim.S.lv[i] > 0) ownN++; if (sim.State(i) == NodeSt.Can) { canN++; double c = sim.TileCost(i); if (cmin == 0 || c < cmin) cmin = c; } } Console.WriteLine($"FIRST	{seed}	{sim.S.runs}	{Min():0.0}	{R.t:0}	{R.Earned:0}	{sim.S.cash:0}	{sim.S.bill}	{sim.BillAmount:0}	{sim.S.billDue}	{ownN}	{canN}	{cmin:0}"); }   // 🧭 11-01 첫 30분 실측
            if (earnX != 1 && R.Earned > 0) sim.S.cash += R.Earned * (earnX - 1);   // 🖱 11-08 EARNX — 사장님 벌이 배율 (봇보다 잘 맞히고 잘 산다)
            lastMain = R.dmgBy[0];
            segEarn[seg] += R.Earned; segRuns[seg]++; earnHist.Add(R.Earned); if (earnHist.Count > 3) earnHist.RemoveAt(0);
            if (econOn && R.Earned > 0)
            {
                E[eb, 3] += 1; E[eb, 4] += R.t; E[eb, 5] += R.Earned;
                H[eb, 0] += SweepSim.DbgHits - h0; H[eb, 1] += SweepSim.DbgOneShot - o0; H[eb, 2] += SweepSim.DbgKills - k0;
                if (eCanMin > 0) { E[eb, 6] += eCanMin / R.Earned; E[eb, 7] += 1; }
                E[eb, 8] += eCanSum / R.Earned;
            }
            segSplit[seg, 0] += R.earnClaw; segSplit[seg, 1] += R.earnDrone; segSplit[seg, 2] += R.earnBlast;
            if (!sim.M.won) rec.tree = TreePct(sim);
            if (Environment.GetEnvironmentVariable("DBG") == "gmax") Console.WriteLine($"  {Min(),5:0.0}분 청구서 {sim.S.bill} 관문 {sim.ZoneOpen} max {sim.S.gateMax:0} 판피해 {sim.GateShotDmg * sim.FuelMax / sim.Gap:0} 트리 {TreePct(sim):0}% 판수입 {sim.S.runAvg:0}");
            if (verbose) Console.WriteLine($"{Min(),6:0.0}분    출동 {sim.S.runs,2}  구간 {seg}  {SweepSim.Orbits[sim.S.orbit].name}  +{R.Earned,8:0}  연쇄 {R.chainBest,3}  압축 {R.packBest,3}  돈 {sim.S.cash,8:0}  청구서 {sim.BillAmount,7:0}{(sim.S.overdue ? " 연체" : " 기한 " + sim.S.billDue)}");
        }

        Mark();
        rec.skill = sim.Spend.skill; rec.route = sim.Spend.route; rec.billPaid = sim.Spend.bill;   // 💸 11-10 스킬 · 항로 · 청구서에 쓴 돈 (회사 여럿 합)
        var res = rec; res.won = sim.M.won; res.minutes = Min(); res.bankrupt = sim.M.bankrupt; res.bill = sim.S.bill;
        if (quiet) return res;
        if (Environment.GetEnvironmentVariable("DBG") == "late") Console.WriteLine($"  🪐 매듭 {SweepSim.DbgKnot} · 반전 전탄 {SweepSim.DbgRevVolley} · 교정 {SweepSim.DbgCal} · 앞쪽 표식 {SweepSim.DbgEarly}");
        if (Environment.GetEnvironmentVariable("DBG") == "boss") Console.WriteLine($"  👾 보스 판 {SweepSim.DbgBossRuns} · 생성기 {SweepSim.DbgGenSpawn} · 해제 {SweepSim.DbgBreach}");
        Console.WriteLine($"── 씨앗 {seed} ── 끝 {Min():0}분 · 출동 {sim.M.totalRuns} · 파산 {sim.M.bankrupt} · 최대 연쇄 {sim.M.bestChain} · 최대 압축 {sim.M.bestPack} · 특종 {sim.M.scoops}");
        foreach (var l in log) Console.WriteLine(l);
        Console.WriteLine("   구간   판   판당 수입    집게/드론/폭발");
        for (int s = 1; s <= 8; s++)
        {
            if (segRuns[s] == 0) continue;
            double tot = segEarn[s];
            Console.WriteLine($"   {s}     {segRuns[s],3}  {tot / segRuns[s],10:0}    {Pct(segSplit[s, 0], tot)}/{Pct(segSplit[s, 1], tot)}/{Pct(segSplit[s, 2], tot)}");
        }
        Console.WriteLine();
        return res;
    }

    static bool CappedOut(SweepSim sim)
    {   // 한도 안에서 더 살 칸이 없다 (항로 · 가게 · 열쇠 칸 제외)
        for (int i = 0; i < SweepSim.NodeCount; i++) { var id = SweepSim.Nodes[i].id; if (id.StartsWith("p_") || id == "e_shop") continue; var st = sim.State(i); if (st == NodeSt.Can) return false; }   // 지금 살 수 있는 칸이 없다
        return true;
    }
    // 💰 경제 진단 (09-26 사장님 「돈이 전혀 안 모자라 · 스킬이 너무 싸 · 한 판이 너무 길어」)
    static bool econOn; static int eb; static double eCanMin, eCanSum;
    static double[,] E = new double[12, 10], H = new double[12, 3];   // H: 맞은 수 · 한 방 · 부서진 수   // 0 가게 수 · 1 살 게 없음 · 2 트리 보유율 · 3 판 수 · 4 판 길이 합 · 5 수입 합 · 6 싼 칸/판 수입 합 · 7 그 수 · 8 열린 칸 전부/판 수입 합
    static void Econ(int n)
    {
        econOn = true; E = new double[12, 10]; H = new double[12, 3];
        for (int i = 1; i <= n; i++) RunQuiet(i * 7 + 1);
        econOn = false;
        Console.WriteLine($"💰 경제 — 씨앗 {n} · 청구서 구간별 평균 (판 길이 = 시뮬 초)");
        Console.WriteLine("  구간 청구서             판수  판길이   판당수입   싼칸=판  열린칸전부=판  살게없음  트리보유  한방비율  부서짐당맞음");
        for (int b = 0; b < 12; b++)
        {
            if (E[b, 3] == 0) continue;
            double shops = Math.Max(1, E[b, 0]), runs = E[b, 3];
            Console.WriteLine($"  {b + 1,2} z{E[b, 9] / shops:0.0} {SweepSim.Bills[b].t,-12} {runs / n,5:0.0}  {E[b, 4] / runs,5:0}초  {E[b, 5] / runs,10:0}  {(E[b, 7] > 0 ? E[b, 6] / E[b, 7] : -1),6:0.00}  {E[b, 8] / runs,10:0.0}  {E[b, 1] / shops * 100,6:0}%  {E[b, 2] / shops * 100,6:0}%  {(H[b, 0] > 0 ? H[b, 1] / Math.Max(1, H[b, 2]) * 100 : 0),6:0}%  {(H[b, 2] > 0 ? H[b, 0] / H[b, 2] : 0),8:0.00}");
        }
    }

    // 📊 씨앗 n개 — 청구서 k장 첫 도달 · 행성 첫 도달 · 파산 시각 · 끝, 가운데값(과 10% · 90%)
    static void Balance(int n)
    {
        var rs = new List<Result>(); for (int i = 1; i <= n; i++) rs.Add(RunQuiet(i * 7 + 1));
        string Q(IEnumerable<double> xs) { var a = xs.Where(x => x >= 0).OrderBy(x => x).ToList(); if (a.Count == 0) return "   -"; return $"{a[a.Count / 2],5:0}분 ({a[a.Count / 10],3:0}~{a[a.Count * 9 / 10],3:0}) {(a.Count < n ? a.Count + "/" + n : "")}"; }
        Console.WriteLine($"📊 밸런스 — 씨앗 {n}   (가운데값 · 10%~90%)");
        Console.WriteLine("  " + Hand.Summary());
        Console.WriteLine($"  🏹 작살 쏨 {SweepSim.DbgHarpShot} · 맞힘 {SweepSim.DbgHarpHit} · 빗나감 {SweepSim.DbgHarpMiss} · 쉼 {SweepSim.DbgRest} · 발사 {SweepSim.DbgFire}");
        Console.WriteLine("  ☠ 종류별 부숨 " + string.Join(" ", SweepSim.DbgKillK.Take(8)) + "  💰 " + string.Join(" ", SweepSim.DbgPayK.Take(8).Select(x => x.ToString("0"))));
        Console.WriteLine($"  🚀 미사일 호출 {SweepSim.DbgMisCall} · 발사 {SweepSim.DbgMisF} · 명중 {SweepSim.DbgMisH} · 맞음 {SweepSim.DbgHits} · 부숨 {SweepSim.DbgKills}");
        { double tw = SweepSim.DbgCat.Sum(); Console.WriteLine("  🔫 피해 몫  " + string.Join("  ", Enumerable.Range(0, SweepSim.DmgCatN).Select(i => SweepSim.DmgCatName[i] + " " + (SweepSim.DbgCat[i] / Math.Max(1, tw) * 100).ToString("0.0") + "%"))); }
        Console.WriteLine("  끝(빚 청산)      " + Q(rs.Select(r => r.won ? r.minutes : -1)));
        { string M(IEnumerable<double> xs) { var a = xs.OrderBy(x => x).ToList(); return a.Count == 0 ? "-" : $"{a[a.Count / 2]:0.##e+0} ({a[a.Count / 10]:0.#e+0}~{a[a.Count * 9 / 10]:0.#e+0})"; } Console.WriteLine("  스킬에 쓴 돈     " + M(rs.Select(r => r.skill)) + "  · 항로 " + M(rs.Select(r => r.route)) + "  · 청구서 " + M(rs.Select(r => r.billPaid)) + "  · 스킬/청구서 " + M(rs.Select(r => r.skill / Math.Max(1, r.billPaid)))); }
        Console.WriteLine("  끝낼 때 트리 %     " + Q(rs.Where(r => r.won).Select(r => r.tree)).Replace("분", "%"));
        Console.WriteLine($"  파산 수 평균     {rs.Average(r => r.bankrupt):0.0}  · 첫 파산 " + Q(rs.Select(r => r.bankAt.Count > 0 ? r.bankAt[0] : -1)) + " · 둘째 " + Q(rs.Select(r => r.bankAt.Count > 1 ? r.bankAt[1] : -1)));
        for (int c = 0; c < 3; c++) { var bb = rs.Where(r => r.bankBill.Count > c).Select(r => r.bankBill[c]).OrderBy(x => x).ToList(); if (bb.Count > 0) Console.WriteLine($"  {c + 1}대 파산 — 갚은 청구서 가운데 {bb[bb.Count / 2]}장 ({bb[0]}~{bb[bb.Count - 1]}) · {bb.Count}/{n}판"); }
        for (int k = 0; k < 12; k++) { var sl = rs.SelectMany(r => r.slack[k]).ToList(); int tot = sl.Count; if (tot == 0) continue; var paid = sl.Where(x => x >= 0).OrderBy(x => x).ToList(); Console.WriteLine($"  🧾 {k + 1,2}장 {SweepSim.Bills[k].t,-10} 기한 {SweepSim.Bills[k].due}  남긴 판(가운데) {(paid.Count > 0 ? paid[paid.Count / 2].ToString() : "-"),2}  제때 {paid.Count,3}  연체후 {sl.Count(x => x == -1),3}  대출 {sl.Count(x => x == -2),3}  파산 {sl.Count(x => x == -9),3}   ║ 완납한 회사: 남긴 판 {string.Join(",", rs.Where(r => r.won).Select(r => r.win[k].Count > 0 ? r.win[k].Max() : -3).OrderBy(x => x).Select(x => x == -2 ? "빚" : x == -1 ? "늦" : x == -3 ? "·" : x.ToString()))}"); }
        for (int k = 1; k <= 12; k++) Console.WriteLine($"  청구서 {k,2}장 갚음 {Q(rs.Select(r => r.billAt[k]))}   {SweepSim.Bills[k - 1].t} {Math.Round(SweepSim.Bills[k - 1].m * SweepSim.BillMul * SweepSim.BillK[k - 1]):0}");
        foreach (int pi in SweepSim.OrbitOrder) if (pi > 0) Console.WriteLine($"  🪐 {SweepSim.Orbits[pi].name,-6} {Q(rs.Select(r => r.planetAt[pi]))}   관문 {SweepSim.GateNames[Math.Max(0, Array.IndexOf(SweepSim.OrbitOrder, pi) - 1)]}");
    }

    static string Pct(double a, double t) => t <= 0 ? "-" : Math.Round(a / t * 100).ToString();

    internal static void Nearest(SweepSim sim, double ax, double ay, ref double tx, ref double ty)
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
