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
        // 🔫 11-13 C안 — 주포 형태 하나 + 보조 무기 3개까지 (FORM=2~7 이면 그 형태 · 없으면 BotForm). BOTW=0 이면 주포만
        int form = BotForm;
        if (id == "t_main") return false;
        if (NoForm && (SweepSim.IsForm(id) || SweepSim.FormOf(id) != null)) return false;   // 🔫 11-15 formjump 대조군 — 형태 없이
        if (SweepSim.IsForm(id)) return id == SweepSim.FormNode[form];
        { var fo = SweepSim.FormOf(id); if (fo != null) return fo == SweepSim.FormNode[form]; }
        if (ForceW != null && Array.IndexOf(SweepSim.WeaponNode, id) > 0) return Array.IndexOf(ForceW, id) >= 0;   // 🔧 11-15 FORCEW=w_holo,w_orb — 봇이 끼울 보조 무기를 정해 준다 (무기별 비교용)
        if (sim.S.lv[i] > 0 || Array.IndexOf(SweepSim.WeaponNode, id) <= 0) return true;
        int own = 0; foreach (var w in SweepSim.WeaponNode) if (w != null && sim.S.lv[Array.FindIndex(SweepSim.Nodes, x => x.id == w)] > 0) own++;
        return own < (Environment.GetEnvironmentVariable("BOTW") is string bw ? int.Parse(bw) : 3);
    }
    static void BotPickOffer(SweepSim sim) => PacingPolicy.Workshop(sim);
    static readonly string[] ForceW = Environment.GetEnvironmentVariable("FORCEW") is string fw && fw != "" ? fw.Split(',') : null;
    /// <summary>봇이 고를 주포 형태 — FORM=2~7 · 없으면 5 서리 포 (11-13 씨앗 7 · 8 형태 + 무기 3: 작살 130~159분 · 전기 구체 300분+ 달 정체 · 미사일 75~85 · 서리 76~94 · 분열 61~71 · 레이저 73~89 → 가운데)</summary>
    public static int BotForm => int.TryParse(Environment.GetEnvironmentVariable("FORM"), out int f) && f >= 2 && f < SweepSim.FormNode.Length ? f : 5;
    public static int BotStarterKind => BotForm <= 4 ? BotForm - 2 : 0;

    static void Main(string[] args)
    { if (Environment.GetEnvironmentVariable("GEAR") == "0") SweepSim.GearEnabled = false; { var g = Environment.GetEnvironmentVariable("GEARK"); if (g != null) { var p = g.Split(',').Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); SweepSim.GearPriceK = p[0]; if (p.Length > 1) SweepSim.GearLevelK = p[1]; if (p.Length > 2) SweepSim.GearEnhanceK = p[2]; if (p.Length > 3) PacingPolicy.GearBudget = p[3]; } }   // 11-20 GEAR=0 이면 장비 전 규칙으로 (전후 비교)
      { var infl = Environment.GetEnvironmentVariable("INFL"); if (infl != null) SweepSim.InflateK = double.Parse(infl, System.Globalization.CultureInfo.InvariantCulture); } { var bv = Environment.GetEnvironmentVariable("BILLV"); if (bv != null) { var q = bv.Split(','); for (int k = 0; k < q.Length && k < SweepSim.BillK.Length; k++) SweepSim.BillK[k] = double.Parse(q[k]); } } { var duev = Environment.GetEnvironmentVariable("DUEV"); if (duev != null) { var q = duev.Split(','); for (int k = 0; k < q.Length && k < SweepSim.Bills.Length; k++) SweepSim.Bills[k].due = int.Parse(q[k]); } }   // 🎓 11-08 청구서 BillK 통째 실험 if (double.TryParse(Environment.GetEnvironmentVariable("BILLK"), out double bk)) for (int q = 0; q < SweepSim.BillK.Length; q++) SweepSim.BillK[q] *= bk;   // 🎓 11-08 청구서 배율 · 첫 회사 빚 배수 실험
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
        void Arr(string env, double[] a) { var v = Environment.GetEnvironmentVariable(env); if (string.IsNullOrEmpty(v)) return; var p = v.Split(','); for (int i = 0; i < p.Length && i < a.Length; i++) if (p[i] != "") a[i] = double.Parse(p[i], System.Globalization.CultureInfo.InvariantCulture); }   // 🪙 11-13 표 맞추기용 — 쉼표 목록 (빈칸은 그대로)
        { var bx = Environment.GetEnvironmentVariable("BILLX"); if (bx != null) for (int k = 0; k < SweepSim.BillK.Length; k++) SweepSim.BillK[k] *= double.Parse(bx.Split(',')[Math.Min(k, bx.Split(',').Length - 1)], System.Globalization.CultureInfo.InvariantCulture); }   // 11-20 할부 배수 곱 (쉼표 목록 · 모자라면 마지막 값)
        { var ba = Environment.GetEnvironmentVariable("BILLAMT"); if (!string.IsNullOrEmpty(ba)) { var q = ba.Split(','); for (int k = 0; k < q.Length && k < SweepSim.BillK.Length; k++) if (q[k] != "") SweepSim.BillK[k] = double.Parse(q[k], System.Globalization.CultureInfo.InvariantCulture) / (SweepSim.Bills[k].m * SweepSim.BillMul); } }   // 🧾 11-13 청구서 금액 직접 (쉼표 목록) · 11-19 할부 6장 (행성 값 배수 없음)
        Arr("INC", SweepSim.RegionIncome); Arr("SHARE", SweepSim.RegionShare); Arr("GATEHP", SweepSim.CampaignGateHp); Arr("RANKHP", SweepSim.RankHp); Arr("CARE", SweepSim.PlanetCareK); Arr("FORMPOW", SweepSim.FormPow0); Arr("GEARFORM", SweepSim.GearFormK); Arr("FUSEK", SweepSim.GearFuseK); Arr("GOFFER", SweepSim.GearOfferOdds); Arr("FORMGAP", SweepSim.FormGap0);   // 🔫 11-15 형태 손에 익히기 · 형태 초반 간격 맞춤
        { if (double.TryParse(Environment.GetEnvironmentVariable("GEARGROW"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double ggr)) SweepSim.GearLevelGrow = ggr; var gx = Environment.GetEnvironmentVariable("GEARX"); if (!string.IsNullOrEmpty(gx)) { var q = gx.Split(',').Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); SweepSim.GearBreakK = q[0]; if (q.Length > 1) SweepSim.GearBreakPow = q[1]; if (q.Length > 2) SweepSim.GearEnhRarK = q[2]; } var glf = Environment.GetEnvironmentVariable("GEARLEG"); if (!string.IsNullOrEmpty(glf)) { var q = glf.Split(',').Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); SweepSim.GearLegendFrom = (int)q[0]; if (q.Length > 1) SweepSim.GearLegendP = q[1]; if (q.Length > 2) SweepSim.GearHeroP = q[2]; if (q.Length > 3) SweepSim.GearRareP = q[3]; } var gdr = Environment.GetEnvironmentVariable("GEARDROP"); if (!string.IsNullOrEmpty(gdr)) { var q = gdr.Split(',').Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); SweepSim.GearDropMax = (int)q[0]; if (q.Length > 1) SweepSim.GearGateDrop = q[1]; if (q.Length > 2) SweepSim.GearVaultDrop = q[2]; } var ll = Environment.GetEnvironmentVariable("LZLATE"); if (!string.IsNullOrEmpty(ll)) { var q = ll.Split(',').Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); SweepSim.LzGearFocus = q[0]; if (q.Length > 1) SweepSim.LzGearGate = q[1]; } }   // 11-20 돌파 · 강화 등급 값 · 레이저 늦은 행성 (장비 규칙)
        { var lp = Environment.GetEnvironmentVariable("LZP"); if (!string.IsNullOrEmpty(lp)) { var q = lp.Split(','); SweepSim.LzPierce0 = double.Parse(q[0], System.Globalization.CultureInfo.InvariantCulture); if (q.Length > 1) SweepSim.LzPierceFull = double.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture); if (q.Length > 2) SweepSim.LzSlow0 = double.Parse(q[2], System.Globalization.CultureInfo.InvariantCulture); } }   // 🔫 11-15 레이저 초반 꿰뚫기 수 (막 쥠,다 익기 직전)   // INC 판당 벌이 · SHARE 몫 판 수 · GATEHP 관문 체력 · RANKHP 잔해 체력 계단
        if (double.TryParse(Environment.GetEnvironmentVariable("LZG"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double lzg)) SweepSim.LzGateK = lzg;   // 🔫 11-15 2차 레이저 관문 배수 맞춤
        { var ci = System.Globalization.CultureInfo.InvariantCulture; var fs = System.Globalization.NumberStyles.Float; if (double.TryParse(Environment.GetEnvironmentVariable("MINER"), fs, ci, out double mr)) SweepSim.MineR = mr; if (double.TryParse(Environment.GetEnvironmentVariable("MINEP"), fs, ci, out double mp)) SweepSim.ProcBase[4] = mp; if (double.TryParse(Environment.GetEnvironmentVariable("HOLOK"), fs, ci, out double hk)) SweepSim.HoloK = hk; }   // 💣 11-15 2차 기뢰 반경 · 발동률 · 홀로 한 발 맞춤
        { var ci = System.Globalization.CultureInfo.InvariantCulture; var fs = System.Globalization.NumberStyles.Float; if (double.TryParse(Environment.GetEnvironmentVariable("FRAGR"), fs, ci, out double v1)) SweepSim.MineFragR = v1; if (double.TryParse(Environment.GetEnvironmentVariable("FRAGK"), fs, ci, out double v2)) SweepSim.MineFragK = v2; if (int.TryParse(Environment.GetEnvironmentVariable("FRAGN"), out int v3)) SweepSim.MineFragN = v3; if (double.TryParse(Environment.GetEnvironmentVariable("ORBK"), fs, ci, out double v4)) SweepSim.OrbK = v4; if (double.TryParse(Environment.GetEnvironmentVariable("MINEPROC"), fs, ci, out double v7)) SweepSim.ProcBase[4] = v7; if (double.TryParse(Environment.GetEnvironmentVariable("ORBPROC"), fs, ci, out double v8)) SweepSim.ProcBase[1] = v8; if (double.TryParse(Environment.GetEnvironmentVariable("ORBRK"), fs, ci, out double v9)) SweepSim.OrbRK = v9; if (double.TryParse(Environment.GetEnvironmentVariable("FRAGBIG"), fs, ci, out double v10)) SweepSim.MineFragBigK = v10; }   // 💣 11-15 3차 파편 기뢰 · 포격 맞춤
        if (double.TryParse(Environment.GetEnvironmentVariable("LZT"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double lzt) && lzt > 0) SweepSim.LzTickT = lzt; // 레이저 틱 간격 실험
        { var ci = System.Globalization.CultureInfo.InvariantCulture; var fs = System.Globalization.NumberStyles.Float; if (double.TryParse(Environment.GetEnvironmentVariable("LZF"), fs, ci, out double lzf)) SweepSim.LzFocusK = lzf; if (double.TryParse(Environment.GetEnvironmentVariable("LZGZ"), fs, ci, out double lzgz)) SweepSim.LzGateZK = lzgz; if (double.TryParse(Environment.GetEnvironmentVariable("LZR"), fs, ci, out double lzr)) SweepSim.LzHeatRamp = lzr; }   // 🔫 11-18 집속 광선 맞춤 (외행성 증폭 · 열 오름)
        if (double.TryParse(Environment.GetEnvironmentVariable("LZK"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double lzk)) SweepSim.LzK = lzk;   // 🔫 11-15 레이저 피해 맞춤
        if (double.TryParse(Environment.GetEnvironmentVariable("DRONEC"), out double dcc)) SweepSim.DroneCostK = dcc;   // 💰 드론 줄 칸 값
        if (double.TryParse(Environment.GetEnvironmentVariable("BHC"), out double bhc)) SweepSim.BhCostK = bhc;   // 💰 블랙홀 줄 칸 값
        if (Environment.GetEnvironmentVariable("OLDREWARD") == "1") { SweepSim.ArrivalParts = true; SweepSim.GateCores = 1; } if (int.TryParse(Environment.GetEnvironmentVariable("GATETIER"), out int gtu)) SweepSim.GateTierUp = gtu; if (int.TryParse(Environment.GetEnvironmentVariable("GATEFROM"), out int gfr)) SweepSim.GateOddsFrom = gfr; { var go = Environment.GetEnvironmentVariable("GATEODDS"); if (!string.IsNullOrEmpty(go)) SweepSim.GateOdds = go.Split(',').Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); }   // 🔧 11-15 부품 합치기 전 비교 · 관문 부품 등급 올림
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        if (args.Length > 0 && args[0] == "realsave") { Environment.ExitCode = RealSaveChecks.Run(args.Skip(1).ToArray()); return; }
        if (SkillAudit.Run(args)) return;   // 🌳 11-13 treemap · zonebuy
        if (args.Length > 0 && args[0] == "progression-bench") { ProgressionBench.Run(); return; }
        if (args.Length > 0 && args[0] == "progression-gates") { ProgressionBench.Gates(); return; }
        if (args.Length > 0 && args[0] == "progression-check") { ProgressionTests.Run(message => throw new InvalidOperationException(message)); return; }
        if (args.Length > 0 && args[0] == "progression") { ProgressionAudit.Dump(); return; }
        if (double.TryParse(Environment.GetEnvironmentVariable("FORMVAL"), out double fv)) SweepSim.FormValK = fv;
        if (double.TryParse(Environment.GetEnvironmentVariable("LOANMULT"), out double lm)) SweepSim.LoanMult = lm;
        if (args.Length > 0 && args[0] == "salvage-check") { SalvageChecks.Run(); return; }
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
        if (Environment.GetEnvironmentVariable("VOYAGE") == "0") SweepSim.VoyageStart = false;   // 🚀 11-13 예전처럼 최전선 출발 (비교용)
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
        if (args.Length > 0 && args[0] == "probe") { probeF = int.Parse(args[1]); SweepSim.CampaignGateHp[probeF] = 2e9; int ns = args.Length > 2 ? int.Parse(args[2]) : 3; for (int k = 1; k <= ns; k++) { probeN = 0; RunQuiet(k * 7 + 1); } return; }   // 🛰 11-13 probe F [씨앗 수] — 행성 F 관문 피해가 사면서 얼마나 크는지
        if (args.Length > 0 && args[0] == "money") { RunQuiet(args.Length > 1 ? int.Parse(args[1]) : 8); foreach (var g in LastSim.S.economy.Where(e => e.company == 1).GroupBy(e => e.bill)) Console.WriteLine($"청구서 {g.Key,2}  " + string.Join("  ", g.GroupBy(e => e.kind).Where(k => k.Sum(e => Math.Abs(e.amount)) > 0).Select(k => $"{k.Key} {k.Sum(e => e.amount):0.##e+0}"))); return; }   // 💰 11-13 돈 들고 남 — 청구서 구간별 종류 합
        if (args.Length > 0 && args[0] == "planet") { planetMode = true; Econ(args.Length > 1 && int.TryParse(args[1], out int pn) ? pn : 10); return; }   // 🪐 11-13 econ 을 최전선 행성별로 · 한방비율은 최전선 / 지나온 행성 따로
        if (args.Length > 0 && args[0] == "econ") { Econ(args.Length > 1 && int.TryParse(args[1], out int en) ? en : 10); return; }   // 💰 경제 진단 — 돈이 남는지 · 칸이 싼지 · 판 길이
        if (args.Length > 0 && args[0] == "movecost") { Worth.Costs(); return; }
        if (args.Length > 0 && args[0] == "worth") { Worth.Run(args.Length > 1 && int.TryParse(args[1], out int wn) ? wn : 6); return; }   // 📐 10-20 칸마다 효과 대비 값
        if (args.Length > 0 && args[0] == "forms") { Worth.Forms(args.Length > 1 && int.TryParse(args[1], out int fn) ? fn : 4); return; }   // 🔫 11-10 형태별 세기
        if (args.Length > 0 && args[0] == "formjump") { FormJump(args.Length > 1 && int.TryParse(args[1], out int fjn) ? fjn : 6); return; }   // 🔫 11-15 형태 고르기 전후
        if (args.Length > 0 && args[0] == "laser-check") { LaserChecks.Run(message => throw new InvalidOperationException(message)); return; }
        if (args.Length > 0 && args[0] == "laser-bal") { LaserBalance.Run(args.Length > 1 && int.TryParse(args[1], out int ln) ? Math.Max(1, ln) : 40); return; }
        if (args.Length > 0 && args[0] == "timeline") { Timeline.Run(args); return; }
        if (args.Length > 0 && args[0] == "gear-one") { var gr = RunQuiet(args.Length > 1 ? int.Parse(args[1]) : 8); var gs = LastSim; Console.WriteLine($"완주 {gr.won} {gr.minutes:0.0}분 파산 {gr.bankrupt} 회사 {gs.M.company} 출동 {gs.S.runs} 돈 {gs.S.cash:0.##e+0} 상자 난수 {gs.S.gearDraws} 장비 {gs.S.gear.Count}"); Console.WriteLine($"분해 돈 {PacingPolicy.ScrapMoney:0.##e+0} · 판 벌이 합 {gs.S.runEarn?.Count} 스킬 지출 {gs.Spend.skill:0.##e+0} 할부 {gs.Spend.bill:0.##e+0} 가게 {gs.Spend.shop:0.##e+0}"); Console.WriteLine($"주포 {gs.GearMain?.kind} 등급 {gs.GearMain?.rarity} 레벨 {gs.GearMain?.level} 강화 {gs.GearMain?.enhance} 보조 {gs.OwnedWeapons}"); foreach (var h in gs.M.history) Console.WriteLine($"회사 {h.company} 청구서 {h.bill} 출동 {h.runs} 시간 {h.minutes:0.0} 완주 {h.won}"); Console.WriteLine("할부 시각 " + string.Join(", ", gr.billAt)); for (int slot = 1; slot < 9; slot++) { var gi = gs.GearAt(slot); if (gi != null) Console.WriteLine($"칸 {slot} {gi.kind} 등급 {gi.rarity} 레벨 {gi.level} 강화 {gi.enhance}"); } return; }
        if (args.Length > 0 && args[0] == "gear-seeds") { int a = int.Parse(args[1]), b = int.Parse(args[2]); for (int i = a; i <= b; i++) { var r = RunQuiet(i * 7 + 1); var gs = LastSim; Console.WriteLine($"{i}\t{BotForm}\t{(r.won ? 1 : 0)}\t{r.minutes:0.0}\t{r.bankrupt}\t{gs.S.gearDraws}\t{gs.GearMain?.rarity}\t{gs.GearMain?.enhance}\t{string.Join(",", r.earnRel.Select(x => x.ToString("0.000")))}	{string.Join(",", r.billAt.Select(x => x.ToString("0.0")))}	{string.Join(",", r.bankAt.Select(x => x.ToString("0.0")))}	{r.heroAt:0.0}	{r.legendAt:0.0}	{r.subLegendAt:0.0}	{string.Join(",", Enumerable.Range(1, 8).Select(q => gs.GearAt(q) is GearItem gq ? gq.rarity + "+" + gq.enhance : "-"))}	{string.Join(",", SweepSim.OrbitOrder.Select(pi => r.planetAt[pi].ToString("0")))}	{string.Join(",", r.bankBill)}	{string.Join(",", new[] { "gear_starter", "gear_drop", "gear_gate", "gear_bill", "gear_offer", "gear_scratch", "gear_merchant", "gear_box", "gear_supply", "box_ready", "gear_enhance", "fuse_ready", "gear_fuse", "gear_choice_ready", "gear_choice" }.Select(k => k + "=" + (r.gearAt.TryGetValue(k, out double at) ? at.ToString("0.0") : "-")))}\t{r.formSwapAt:0.0}"); } return; }   // 11-20 장비 사건 · 목표 주포 첫 장착 시각 추가
        if (args.Length > 0 && args[0] == "gear-forms") { GearForms(args.Length > 1 ? int.Parse(args[1]) : 40); return; }
        if (args.Length > 0 && args[0] == "gear-test") { int failed = 0; GearChecks.Run(message => { Console.WriteLine(message); failed++; }); Console.WriteLine(failed == 0 ? "장비 시험 통과" : $"장비 시험 실패 {failed}"); Environment.ExitCode = failed == 0 ? 0 : 1; return; }
        if (args.Length > 0 && args[0] == "bal") { Balance(args.Length > 1 && int.TryParse(args[1], out int bn) ? bn : 20); return; }   // 📊 밸런스 보고서
        if (args.Length > 0 && args[0] == "test") { Environment.ExitCode = Tests.RunAll(args.Length > 1 && int.TryParse(args[1], out int tn) ? tn : 12); return; }   // 🧪 헤드리스 테스트
        var seeds = args.Length > 0 && int.TryParse(args[0], out int one) ? new[] { one } : new[] { 3, 7, 11 };
        bool verbose = args.Contains("verbose");
        foreach (var s in seeds) Run(s, verbose);
    }

    public class Result { public double skill, route, billPaid; public bool won; public double minutes, combatMinutes, assumedMenuMinutes; public int runs, bankrupt, bill; public double[] billAt = new double[SweepSim.PlanetCount + 1], planetAt = new double[SweepSim.PlanetCount]; public List<double> bankAt = new List<double>(), earnRel = new List<double>(); public List<int> bankBill = new List<int>(); public Dictionary<string, double> gearAt = new Dictionary<string, double>(); public double tree, heroAt = -1, legendAt = -1, subLegendAt = -1, formSwapAt = -1; public List<int>[] slack = Enumerable.Range(0, SweepSim.PlanetCount + 1).Select(_ => new List<int>()).ToArray(), win = Enumerable.Range(0, SweepSim.PlanetCount + 1).Select(_ => new List<int>()).ToArray(); }
    public static double TreePct(SweepSim sim) { double h = 0, m = 0; for (int i = 0; i < SweepSim.NodeCount; i++) { var nd = SweepSim.Nodes[i]; if (nd.id.StartsWith("p_") || nd.id == "e_quest" || PacingPolicy.Manual(nd.id)) continue; h += Math.Min(sim.S.lv[i], nd.max); m += nd.max; } return m > 0 ? h / m * 100 : 0; }
    static bool quiet;
    static List<(int run, int front, bool form, double earn, long one, long kill, double t, double pow)> FJ; static bool NoForm;
    /// <summary>🔫 11-15 formjump N — 형태를 산 판 앞 3판 · 뒤 3판 (판 수입 · 한방 비율 · 초당 처치 · 한 방 세기) · FORM 으로 형태 고름</summary>
    static void FormJump(int n)
    {
        var rows = new List<string>(); var ratio = new List<double>(); var ctl = new List<double>(); var net = new List<double>(); var same = new List<double>(); var buyRun = new List<int>(); var buyF = new List<int>(); var earthN = new List<int>(); var moonN = new List<int>();
        for (int s = 1; s <= n; s++)
        {
            FJ = new List<(int, int, bool, double, long, long, double, double)>(); var res = RunQuiet(s * 7 + 1); var L = FJ;
            FJ = new List<(int, int, bool, double, long, long, double, double)>(); NoForm = true; try { RunQuiet(s * 7 + 1); } finally { NoForm = false; } var C = FJ; FJ = null;
            earthN.Add(L.Count(x => x.front == 0)); moonN.Add(L.Count(x => x.front == 1));
            int k = L.FindIndex(x => x.form); if (k < 0) { rows.Add($"씨앗 {s * 7 + 1}: 형태 안 삼"); continue; }
            var pre = L.Skip(Math.Max(0, k - 3)).Take(k - Math.Max(0, k - 3)).ToList(); var post = L.Skip(k).Take(3).ToList();
            double E(IEnumerable<(int run, int front, bool form, double earn, long one, long kill, double t, double pow)> q) => q.Any() ? q.Average(x => x.earn) : 0;
            double O(IEnumerable<(int run, int front, bool form, double earn, long one, long kill, double t, double pow)> q) => q.Sum(x => x.kill) > 0 ? (double)q.Sum(x => x.one) / q.Sum(x => x.kill) : 0;
            double K(IEnumerable<(int run, int front, bool form, double earn, long one, long kill, double t, double pow)> q) => q.Sum(x => x.t) > 0 ? q.Sum(x => x.kill) / q.Sum(x => x.t) : 0;
            double P(IEnumerable<(int run, int front, bool form, double earn, long one, long kill, double t, double pow)> q) => q.Any() ? q.Average(x => x.pow) : 0;
            double r = E(pre) > 0 ? E(post) / E(pre) : 0; ratio.Add(r); buyRun.Add(L[k].run); buyF.Add(L[k].front);
            var cpre = C.Where(x => x.run >= L[k].run - 3 && x.run < L[k].run).ToList(); var cpost = C.Where(x => x.run >= L[k].run && x.run < L[k].run + 3).ToList();
            double cr = E(cpre) > 0 ? E(cpost) / E(cpre) : 0; ctl.Add(cr); net.Add(cr > 0 ? r / cr : 0); same.Add(E(cpost) > 0 ? E(post) / E(cpost) : 0);
            rows.Add($"씨앗 {s * 7 + 1,3}: {L[k].run,2}판째(행성 {L[k].front}) 수입 {E(pre),8:0} → {E(post),8:0} ×{r:0.00} (형태없이 ×{cr:0.00} · 같은 판 형태/없음 ×{same[same.Count - 1]:0.00})  한방 {O(pre):0.00} → {O(post):0.00}  초당처치 {K(pre):0.00} → {K(post):0.00}  주포세기 {P(pre):0.0} → {P(post):0.0}  판길이 {pre.Average(x => x.t):0} → {post.Average(x => x.t):0}초  앞판 {string.Join("/", pre.Select(x => $"{x.front}:{x.earn:0}"))} 뒤판 {string.Join("/", post.Select(x => $"{x.front}:{x.earn:0}"))}");
        }
        foreach (var l in rows) Console.WriteLine(l);
        double Md(List<double> v) { var w = v.OrderBy(x => x).ToList(); return w.Count > 0 ? w[w.Count / 2] : 0; }
        Console.WriteLine($"FORM {BotForm} · 형태없이 같은 판 배율 가운데 ×{Md(ctl):0.00} · 형태 순효과(배율÷형태없이) 가운데 ×{Md(net):0.00} · 산 뒤 3판 형태/없음 가운데 ×{Md(same):0.00}");
        ratio.Sort(); Console.WriteLine($"FORM {BotForm} · 수입 배율 가운데 ×{(ratio.Count > 0 ? ratio[ratio.Count / 2] : 0):0.00} (최소 {ratio.FirstOrDefault():0.00} 최대 {ratio.LastOrDefault():0.00}) · 산 판 평균 {buyRun.DefaultIfEmpty().Average():0.0} · 행성 평균 {buyF.DefaultIfEmpty().Average():0.0} · 지구 {earthN.Average():0.0}판 · 달 {moonN.Average():0.0}판");
    }
    public static Func<SweepSim, bool> ShopHook; static SweepSim LastSim; static int probeF = -1, probeN, probeMax = 20;
    public static Result RunQuiet(int seed) { quiet = true; try { return Run(seed, false); } finally { quiet = false; } }

    static Result Run(int seed, bool verbose)
    {
        var sim = new SweepSim(null, null, seed); LastSim = sim; sim.GearChooseStarterMain(BotStarterKind);
        bool hire = Environment.GetEnvironmentVariable("HIRE") != "0";   // HIRE=0 → 사은품 없이 (전후 비교용)
        if (int.TryParse(Environment.GetEnvironmentVariable("SHIP"), out int forceShip)) { sim.M.shipsOwned = 255; sim.M.ship = forceShip; }   // 🚀 배 비교용 (SHIP=0 빔 · 1 산탄 · 2 작살)
        var rng = new Random(seed * 31 + 1);
        var pilot = new SweepPilot();
        double ax = 600, ay = 360, shopClock = 0;
        var log = new List<string>();
        double earnX = double.TryParse(Environment.GetEnvironmentVariable("EARNX"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ex0) ? ex0 : 1;   // 🖱 11-08 사장님 「x3 도 필요 없을 것 같다 · 못하는 사람 기준」 — 기본 봇 = 못하는 사람(×1) · 사장님 봇은 EARNX=3 (관문 판단 넣고 몇 판째 몇 장 기준)
        double lastMain = 0;   // 🛰 11-08 지난 판 주포 피해 — 관문을 한 판에 깰 수 있나 판단
        var earnHist = new List<double>(); bool oldSave = Environment.GetEnvironmentVariable("SAVE") != "1";   // 💰 11-08 최근 판 벌이 · SAVE=1 이면 사람처럼 모으기 (해 보니 파산 2.5 → 7.4 · 키우는 게 훨씬 이득이라 기본은 예전 방식)
        var segEarn = new double[9]; var segRuns = new int[9]; var segSplit = new double[9, 3];
        double Min() => (sim.M.playSeconds + shopClock) / 60;
        if (Environment.GetEnvironmentVariable("DBG") == "sched") { double[] arr = { 0, 7.11, 13.11, 25.34, 31.26, 38.31, 46.82, 54.40, 60.20, 69.62, 73.45, 82.46, 90.27, 96.38, 104.85 }; SweepSim.GateHold = s => s.Rank == s.Frontier && s.Frontier + 1 < arr.Length && Min() < arr[s.Frontier + 1]; }   // 🧪 11-19 옛 도착 시각 전엔 관문을 못 깸 (관문 체력 맞춤)
        bool nopay = Environment.GetEnvironmentVariable("NOPAY") == "1";

        var rec = new Result(); for (int k = 0; k < SweepSim.PlanetCount + 1; k++) rec.billAt[k] = -1; for (int k = 0; k < SweepSim.PlanetCount; k++) rec.planetAt[k] = -1;
        int gearAuditSeen = 0;
        void Mark()
        {
            if (sim.S.gearV > 0)
            {
                var gm = sim.GearMain;
                if (BotForm >= 5 && gm?.kind == BotForm - 2 && rec.formSwapAt < 0) rec.formSwapAt = Min();
                if (gm != null && gm.rarity >= 2 && rec.heroAt < 0) rec.heroAt = Min();
                if (gm != null && gm.rarity >= 3 && rec.legendAt < 0) rec.legendAt = Min();
                for (int gs0 = 1; gs0 <= 3; gs0++) if (sim.GearAt(gs0)?.rarity >= 3 && rec.subLegendAt < 0) rec.subLegendAt = Min();
                if (sim.S.economy.Count < gearAuditSeen) gearAuditSeen = 0;
                for (; gearAuditSeen < sim.S.economy.Count; gearAuditSeen++)
                {
                    var e = sim.S.economy[gearAuditSeen];
                    if (e.kind.StartsWith("gear_") && !rec.gearAt.ContainsKey(e.kind)) rec.gearAt[e.kind] = (e.seconds + shopClock) / 60;
                }
                if (!rec.gearAt.ContainsKey("box_ready") && sim.GearWorkshopOpen && sim.R.over && sim.S.cash >= sim.GearBoxPrice(1)) rec.gearAt["box_ready"] = Min();
                if (!rec.gearAt.ContainsKey("fuse_ready") && sim.GearWorkshopOpen && Enumerable.Range(0, 3).Any(rar => sim.S.gear.Count(it => it.rarity == rar && !it.locked && Array.IndexOf(sim.S.gearEquipped, it.id) < 0) >= 3)) rec.gearAt["fuse_ready"] = Min();
                if (!rec.gearAt.ContainsKey("gear_choice_ready") && sim.S.gearChoices.Count > 0) rec.gearAt["gear_choice_ready"] = Min();
            }
            if (rec.billAt[sim.S.bill] < 0) for (int k = 0; k <= sim.S.bill; k++) if (rec.billAt[k] < 0) rec.billAt[k] = Min();
            for (int pi = 0; pi < SweepSim.PlanetCount; pi++) if (rec.planetAt[pi] < 0 && sim.Open(pi)) rec.planetAt[pi] = Min();
        }
        for (int guard = 0; guard < 400 && !sim.M.won; guard++)
        {
            int tracePurchases = sim.Spend.bought.Count, traceAudit = sim.S.economy.Count;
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
                if (!nopay) { PacingPolicy.PayPlan(sim); if (sim.S.bill != billWas) { rec.slack[billWas].Add(overWas ? -1 : dueWas); rec.win[billWas].Add(overWas ? -1 : dueWas); } }   // 🧾 11-19 일부 납부 (PacingPolicy.PayPlan)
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
                if(!SweepSim.VoyageStart || sim.M.endless)sim.SetOrbit(sim.MaxOrbit);
                double reserve = PacingPolicy.Reserve(sim);
                PacingPolicy.GearBuy(sim);
                Mark();
                int avail = 0, boughtN = 0; if (econOn) for (int i = 0; i < SweepSim.NodeCount; i++) { var id0 = SweepSim.Nodes[i].id; if (id0.StartsWith("p_") || PacingPolicy.Manual(id0) || id0 == "t_main" || id0.StartsWith("l_") || !BotWeaponOk(sim, i) || SweepSim.KeyNodes.Contains(id0) && sim.S.keys < 1) continue; var st0 = sim.State(i); if (st0 == NodeSt.Can || st0 == NodeSt.Poor) avail++; }   // 🪐 11-13 봇이 노릴 칸 (열림 · 덜 삼)
                for (int loop=0;loop<60;loop++)
                {
                    int best=PacingPolicy.NextSkill(sim,reserve,i=>BotWeaponOk(sim,i));
                    if(best<0 || !sim.Buy(best)) break;
                    boughtN++;
                }
                if (Environment.GetEnvironmentVariable("DBG") == "avail" && boughtN == 0 && sim.Frontier >= 5) { var ls = new List<string>(); for (int i = 0; i < SweepSim.NodeCount; i++) { var id0 = SweepSim.Nodes[i].id; var st0 = sim.State(i); if ((st0 == NodeSt.Can || st0 == NodeSt.Poor) && !id0.StartsWith("p_")) ls.Add($"{id0}{(BotWeaponOk(sim, i) ? "" : "x")}:{sim.TileCost(i):0.#e+0}"); } Console.WriteLine($"AVAIL F{sim.Frontier} 돈 {sim.S.cash:0.#e+0} 남김 {reserve:0.#e+0} 청구서 {sim.S.bill} 빚 {sim.S.debt:0.#e+0} 열쇠 {sim.S.keys} | {string.Join(" ", ls)}"); }   // 🔍 11-13 못 사는 까닭
                if (econOn) { int pb = Math.Min(SweepSim.PlanetCount - 1, planetMode ? sim.Frontier : sim.S.bill); A[pb, 0] += 1; A[pb, 1] += avail == 0 ? 1 : 0; A[pb, 2] += boughtN == 0 ? 1 : 0; A[pb, 3] += boughtN; }
                PacingPolicy.Workshop(sim); PacingPolicy.Shop(sim);   // 🧳 11-15 스킬 다 산 뒤 남는 돈으로 가게
                Mark();

            }
            if (econOn)
            {   // 💰 가게를 나설 때 — 열린 칸(항로 제외)이 얼마나 남았고 얼마인가
                int cn = 0; double cmin = double.MaxValue, csum = 0, own = 0;
                for (int i = 0; i < SweepSim.NodeCount; i++)
                {
                    if (sim.S.lv[i] > 0) own++;
                    if (SweepSim.Nodes[i].id.StartsWith("p_") || SweepSim.Nodes[i].id == "e_shop" || SweepSim.Nodes[i].id == "t_main" || PacingPolicy.Manual(SweepSim.Nodes[i].id) || sim.State(i) != NodeSt.Can) continue;
                    double c = sim.TileCost(i); cn++; csum += c; if (c < cmin) cmin = c;
                }
                eb = planetMode ? Math.Min(SweepSim.PlanetCount - 1, sim.Frontier) : Math.Min(SweepSim.PlanetCount - 1, sim.S.bill); eCanMin = cn > 0 ? cmin : -1; eCanSum = csum;
                E[eb, 9] += sim.ZoneOpen; E[eb, 0] += 1; E[eb, 1] += cn == 0 ? 1 : 0; E[eb, 2] += own / BotNodeCount;
            }
            shopClock += ShopSec;
            if (Environment.GetEnvironmentVariable("DBG") == "shop") { int si = Array.FindIndex(SweepSim.Nodes, x => x.id == "e_shop"); double b = sim.ShopBase; Console.WriteLine($"SHOP	{Min():0.0}	{sim.M.company}	{sim.S.bill}	{Array.IndexOf(SweepSim.OrbitOrder, sim.S.orbit)}	{sim.S.cash:0}	{sim.S.runAvg:0}	{b:0}	{sim.State(si)}	{sim.TileCost(si):0}	{SweepSim.Zone[si]}	{sim.ZoneOpen}"); }   // 🔩 가게 값 재기 (09-27)
            if (Environment.GetEnvironmentVariable("DBG") == "2" && Min() > 90) Console.WriteLine($"  {Min(),5:0.0}분 돈 {sim.S.cash,12:0} 청구서 {sim.S.bill}({sim.BillAmount:0}) 기한 {sim.S.billDue}{(sim.S.overdue ? " 연체" : "")} 구역 {sim.ZoneOpen} 남음 {sim.ZoneLeft(sim.ZoneOpen)} 해왕성 {sim.State(Array.FindIndex(SweepSim.Nodes, x => x.id == "p_nep"))} 빚 {sim.S.debt:0} 궤도 {SweepSim.Orbits[sim.S.orbit].name}");

            // ── 출동
            int seg = Math.Min(8, sim.S.bill + 1);
            double traceWork = sim.S.expeditionWork[sim.Rank];
            bool formWas = sim.FormChosen;   // 🔫 11-15 이번 판을 형태 들고 나갔나
            double earnBase = sim.S.runAvg;
            sim.StartRun();
            var R = sim.R; int dropId0 = sim.S.gearNextId, dropBag0 = sim.S.gear.Count + sim.S.gearInbox.Count;
            double pw0 = sim.Pow / (SweepSim.Types[SweepSim.Sat].hp * SweepSim.RankHp[Math.Min(SweepSim.RankHp.Length - 1, sim.Frontier)] * SweepSim.Orbits[SweepSim.OrbitOrder[sim.Frontier]].hp);   // 🪨 11-15 주포 한 방 ÷ 최전선 위성 잔해 체력
            int hb = Math.Min(SweepSim.PlanetCount, sim.S.bill);
            bool gateRun = sim.GateJunk != null && sim.GateReady && !sim.S.overdue && sim.S.billDue >= 3 && (Environment.GetEnvironmentVariable("OLDGATE") == "1" ? rng.NextDouble() < (Hand.On ? Hand.GateAim[hb] : 0.35) : lastMain * 0.9 >= (sim.GateMulti ? sim.GateMax1 : sim.GateMax));   // 🛰 11-08 사장님 「깰 수 있는지 판단도 못하고」 — 지난 판 주포 피해로 한 판에 깰 수 있을 때만 (OLDGATE=1 이면 예전 확률)   // 🖱 사장님이 관문을 노린 비율   // 🛰 청구서 기한이 넉넉할 때 가끔 관문만 노린다   // 🛰 사람처럼 — 트리에서 한도까지 다 샀고 청구서가 급하지 않으면 관문만 노린다
            long h0 = SweepSim.DbgHits, o0 = SweepSim.DbgOneShot, k0 = SweepSim.DbgKills;
            long ticks = 0; int f0 = sim.Frontier; double breakT = -1, runOne = 0, runKill = 0, brkOne = 0, brkKill = 0;
            sim.ManualFire = Hand.On; sim.FireHeld = true;                    // 🖱 손 기록이 있으면 게임처럼 수동 사격 — 누르고 있을 때만 빔
            while (!R.over)
            {
                if (++ticks > 20000) throw new InvalidOperationException("Run stalled");
                sim.ManualFire = true; sim.FireHeld = true; sim.MouseHeld = false;
                sim.VolleyManual = true; // Same player AUTO: volley is a manual action.
                pilot.Aim(sim, Dt, out ax, out ay);
                bool cast = false;
                long po = SweepSim.DbgOneShot, pk = SweepSim.DbgKills; bool atFront = sim.Rank == sim.Frontier;
                sim.Tick(Dt, ax, ay, true, cast);
                PacingPolicy.PressVolley(sim, Dt);   // 11-18 C 사람처럼 전탄을 누른다
                if (breakT < 0 && sim.Frontier > f0) breakT = R.t;
                if (econOn) { int q = atFront ? 0 : 2; Q[eb, q] += SweepSim.DbgOneShot - po; Q[eb, q + 1] += SweepSim.DbgKills - pk; if (atFront && sim.Frontier == f0) { runOne += SweepSim.DbgOneShot - po; runKill += SweepSim.DbgKills - pk; } else if (sim.Frontier > f0 && sim.Rank == sim.Frontier) { brkOne += SweepSim.DbgOneShot - po; brkKill += SweepSim.DbgKills - pk; } }   // 🪨 11-15 돌파 직후 — 관문을 깬 그 판에 새 행성으로 들어선 뒤 (정비소에 들르기 전)   // 🪐 11-13 한방비율 — 최전선 · 지나온 행성 따로
                while (sim.Events.Count > 0) sim.Events.Dequeue();
            }
            if (Environment.GetEnvironmentVariable("DBG") == "gate" && sim.S.bill < 4) Console.WriteLine($"  {Min(),5:0.0}분 청구서 {sim.S.bill} 관문판 {gateRun} 관문 {(sim.GateJunk != null ? sim.GateJunk.hp + "/" + sim.GateJunk.max : "-")} max {sim.S.gateMax:0} 돈 {sim.S.cash:0} 청구 {sim.BillAmount:0} 살칸없음 {CappedOut(sim)} 화력 {sim.Pow:0.0}");
            if (Environment.GetEnvironmentVariable("DBG") == "voyage" && !R.clean) Console.WriteLine($"VOY	{Min():0.0}	{sim.S.bill}	{sim.Frontier}	{R.reachRank}	{R.frontAt:0.0}	{R.t:0.0}	{R.max:0.0}	{R.Earned:0}	{R.gateStartHp:0}	{R.gateEndHp:0}");   // 🚀 11-13 항해 진단 — 최전선 · 이번 판 가장 먼 곳 · 최전선 도착 시각 · 판 길이
            RegionTrace.Write(seed, sim, R, traceWork, tracePurchases, traceAudit);
            Mark();
            if (Environment.GetEnvironmentVariable("DBG") == "drops") Console.WriteLine($"DROPS	{Min():0.0}	{sim.Frontier}	{sim.S.gearNextId - dropId0}");
            if (R.clean) { log.Add($"{Min(),6:0.0}분  ✨ 청산 출동 끝 — 빚 청산"); break; }
            if (earnBase > 0) rec.earnRel.Add(R.Earned / earnBase);
            if (Environment.GetEnvironmentVariable("DBG") == "first" && sim.M.company == 1 && sim.S.bill < 3) { int canN = 0, ownN = 0; double cmin = 0; for (int i = 0; i < SweepSim.NodeCount; i++) { if (sim.S.lv[i] > 0) ownN++; if (sim.State(i) == NodeSt.Can) { canN++; double c = sim.TileCost(i); if (cmin == 0 || c < cmin) cmin = c; } } Console.WriteLine($"FIRST	{seed}	{sim.S.runs}	{Min():0.0}	{R.t:0}	{R.Earned:0}	{sim.S.cash:0}	{sim.S.bill}	{sim.BillAmount:0}	{sim.S.billDue}	{ownN}	{canN}	{cmin:0}"); }   // 🧭 11-01 첫 30분 실측
            if (earnX != 1 && R.Earned > 0) sim.S.cash += R.Earned * (earnX - 1);   // 🖱 11-08 EARNX — 사장님 벌이 배율 (봇보다 잘 맞히고 잘 산다)
            if (Environment.GetEnvironmentVariable("PROFILE") is string profile)
                System.IO.File.AppendAllText(profile, string.Join("\t", new object[] { seed, sim.M.company, sim.S.runs, R.startOrbit, sim.ZoneOpen, R.t, R.Earned, R.affordableStart, R.cheapestStart, R.awakenCount, R.fuelRecovered, R.gateStartHp, R.gateEndHp, sim.Spend.bought.Count, string.Join(";", sim.Spend.bought) }) + "\n");
            if (Environment.GetEnvironmentVariable("PROFILE") != null) sim.Spend.bought.Clear();
            if (econOn && planetMode && sim.Frontier < SweepSim.PlanetCount - 1 && sim.S.bill > sim.Frontier) Wt[sim.Frontier]++;   // 🛰 11-13 청구서는 냈는데 관문을 못 깬 판
            if (econOn && planetMode && runKill > 20) { double os = runOne / runKill; if (f0 != lastF || lastComp != sim.M.company) { if (lastF >= 0 && lastComp == sim.M.company) { Dep[lastF].Add(lastOs); DepP[lastF].Add(lastPw); } Arv[f0].Add(os); ArvP[f0].Add(pw0); } lastF = f0; lastComp = sim.M.company; lastOs = os; lastPw = pw0; }   // 🪨 11-13 새 행성 첫 판 한방 · 떠나기 전 마지막 판 한방
            if (econOn && planetMode && f0 < SweepSim.PlanetCount - 1 && R.gateStartHp > 0) { double pot = breakT > 0 ? R.gateStartHp * Math.Max(1, R.t - R.frontAt) / Math.Max(0.5, breakT - R.frontAt) : R.gateStartHp - R.gateEndHp; G[f0].Add(pot / R.gateStartHp); }   // 🛰 11-13 최전선에서 한 판 동안 관문에 넣을 피해 ÷ 관문 체력 (깼으면 깬 시각으로 늘려 잡음)
            if (probeF >= 0 && f0 == probeF && R.gateStartHp > 0) { probeN++; Console.WriteLine($"PROBE	{seed}	{probeF}	{probeN}	{R.gateStartHp - R.gateEndHp:0}	{R.t - R.frontAt:0.0}	{R.Earned:0.##e+0}	{sim.Spend.bought.Count}"); if (probeN >= probeMax) break; }   // 🛰 11-13 관문 재기 — 이 행성 관문은 안 깨지게 두고 판마다 관문에 넣은 피해
            if (econOn && planetMode && brkKill > 5 && sim.Frontier < SweepSim.PlanetCount) Brk[sim.Frontier].Add(brkOne / brkKill);   // 🪨 11-15 돌파 직후 한방
            if (Environment.GetEnvironmentVariable("DBG") == "care" && sim.Frontier > f0) { string[] cz = { "z_belt", "z_jup", "z_sat", "z_ura", "z_nep", "z_kui", "z_oort", "z_helio", "z_inter" }; Console.WriteLine($"CARE\t{seed}\t{f0}\t" + string.Join(" ", cz.Select(z => sim.S.lv[Array.FindIndex(SweepSim.Nodes, n => n.id == z)]))); }   // 🪨 11-15 2차 ⑦ 관문을 깬 순간 정비 칸 단계
            if (FJ != null && sim.S.runs > 45) break;   // 🔫 11-15 formjump 은 초반만 본다
            if (FJ != null && !R.clean && sim.M.company == 1) FJ.Add((sim.S.runs, f0, formWas, R.Earned, SweepSim.DbgOneShot - o0, SweepSim.DbgKills - k0, R.t, sim.Pow));   // 🔫 11-15 형태 고르기 전후 실측 (formjump)
            lastMain = R.dmgBy[0]; if (Environment.GetEnvironmentVariable("DBG") is "main" or "sched") Console.WriteLine($"MAIN	{seed}	{Min():0.0}	{sim.M.company}	{sim.Frontier}	{lastMain:0}	{sim.S.bill}");   // 🧾 11-19 관문 체력 맞춤용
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
        var res = rec; res.runs = sim.M.totalRuns; res.combatMinutes = sim.M.playSeconds / 60; res.assumedMenuMinutes = shopClock / 60; res.won = sim.M.won; res.minutes = Min(); res.bankrupt = sim.M.bankrupt; res.bill = sim.S.bill;
        if (quiet) return res;
        if (Environment.GetEnvironmentVariable("DBG") == "late") Console.WriteLine($"  🪐 매듭 {SweepSim.DbgKnot} · 반전 전탄 {SweepSim.DbgRevVolley} · 교정 {SweepSim.DbgCal} · 앞쪽 표식 {SweepSim.DbgEarly}");
        if (Environment.GetEnvironmentVariable("DBG") == "boss") Console.WriteLine($"  👾 보스 판 {SweepSim.DbgBossRuns} · 생성기 {SweepSim.DbgGenSpawn} · 해제 {SweepSim.DbgBreach}");
        Console.WriteLine($"── 씨앗 {seed} ── 완주 {res.won} · 출동시간 {res.combatMinutes:0.0}분 + 가정 메뉴시간 {res.assumedMenuMinutes:0.0}분 · 출동 {sim.M.totalRuns} · 파산 {sim.M.bankrupt} · 최대 연쇄 {sim.M.bestChain} · 최대 압축 {sim.M.bestPack} · 특종 {sim.M.scoops}");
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

    static readonly int BotNodeCount = SweepSim.Nodes.Count(n => !PacingPolicy.Manual(n.id));   // 🖱 11-14 손 조작 칸 빼고 (트리 % 를 전과 같게)
    static bool CappedOut(SweepSim sim)
    {   // 한도 안에서 더 살 칸이 없다 (항로 · 가게 · 열쇠 칸 제외)
        for (int i = 0; i < SweepSim.NodeCount; i++) { var id = SweepSim.Nodes[i].id; if (id.StartsWith("p_") || id == "e_shop" || PacingPolicy.Manual(id)) continue; var st = sim.State(i); if (st == NodeSt.Can) return false; }   // 지금 살 수 있는 칸이 없다
        return true;
    }
    // 💰 경제 진단 (09-26 사장님 「돈이 전혀 안 모자라 · 스킬이 너무 싸 · 한 판이 너무 길어」)
    static bool econOn; static int eb; static double eCanMin, eCanSum;
    static double[,] E = new double[SweepSim.PlanetCount, 10], H = new double[SweepSim.PlanetCount, 3], Q = new double[SweepSim.PlanetCount, 4], A = new double[SweepSim.PlanetCount, 4]; static bool planetMode; static double[] Wt = new double[SweepSim.PlanetCount]; static List<double>[] Arv = Enumerable.Range(0, SweepSim.PlanetCount).Select(_ => new List<double>()).ToArray(), Dep = Enumerable.Range(0, SweepSim.PlanetCount).Select(_ => new List<double>()).ToArray(); static int lastF = -1, lastComp; static double lastOs; static List<double>[] ArvP = Enumerable.Range(0, SweepSim.PlanetCount).Select(_ => new List<double>()).ToArray(), DepP = Enumerable.Range(0, SweepSim.PlanetCount).Select(_ => new List<double>()).ToArray(); static double lastPw; static List<double>[] Brk = Enumerable.Range(0, SweepSim.PlanetCount).Select(_ => new List<double>()).ToArray(); static List<double>[] G = Enumerable.Range(0, SweepSim.PlanetCount).Select(_ => new List<double>()).ToArray();   // A: 가게 수 · 노릴 칸 없음 · 구매 0 · 구매 수   // H: 맞은 수 · 한 방 · 부서진 수   // 0 가게 수 · 1 살 게 없음 · 2 트리 보유율 · 3 판 수 · 4 판 길이 합 · 5 수입 합 · 6 싼 칸/판 수입 합 · 7 그 수 · 8 열린 칸 전부/판 수입 합
    static void Econ(int n)
    {
        econOn = true; E = new double[SweepSim.PlanetCount, 10]; H = new double[SweepSim.PlanetCount, 3]; Q = new double[SweepSim.PlanetCount, 4]; A = new double[SweepSim.PlanetCount, 4]; foreach (var g in G) g.Clear(); Wt = new double[SweepSim.PlanetCount]; foreach (var a in Arv) a.Clear(); foreach (var a in Dep) a.Clear(); foreach (var a in Brk) a.Clear(); foreach (var a in ArvP) a.Clear(); foreach (var a in DepP) a.Clear(); lastF = -1;
        for (int i = 1; i <= n; i++) RunQuiet(i * 7 + 1);
        econOn = false;
        Console.WriteLine(planetMode ? $"🪐 행성별 — 씨앗 {n} · 최전선 행성 기준 (분 = 판 + 정비소 {ShopSec}초 · 회사 여럿 합)" : $"💰 경제 — 씨앗 {n} · 청구서 구간별 평균 (판 길이 = 시뮬 초)");
        if (!planetMode) Console.WriteLine("  구간 청구서             판수  판길이   판당수입   싼칸=판  열린칸전부=판  살게없음  트리보유  한방비율  부서짐당맞음");
        for (int b = 0; b < SweepSim.PlanetCount; b++)
        {
            if (E[b, 3] == 0) continue;
            double shops = Math.Max(1, E[b, 0]), runs = E[b, 3];
            if (planetMode) { Console.WriteLine($"  {b,2} {SweepSim.Orbits[SweepSim.OrbitOrder[b]].name,-7} 판 {runs / n,5:0.0}  {(E[b, 4] + runs * ShopSec) / 60 / n,5:0}분  판 {E[b, 4] / runs,3:0}초  판당 {E[b, 5] / runs,10:0.##e+0}  싼칸 {(E[b, 7] > 0 ? E[b, 6] / E[b, 7] : -1),5:0.00}판  살게없음 {E[b, 1] / shops * 100,4:0}% · 칸없음 {A[b, 1] / Math.Max(1, A[b, 0]) * 100,4:0}% · 구매0 {A[b, 2] / Math.Max(1, A[b, 0]) * 100,4:0}% · 구매/판 {A[b, 3] / Math.Max(1, A[b, 0]),4:0.0}  트리 {E[b, 2] / shops * 100,3:0}%  한방 최전선 {(Q[b, 1] > 0 ? Q[b, 0] / Q[b, 1] * 100 : -1),4:0}% · 지나온 {(Q[b, 3] > 0 ? Q[b, 2] / Q[b, 3] * 100 : -1),4:0}%  돌파직후 {(Brk[b].Count > 0 ? Brk[b].Average() * 100 : -1),3:0}% · 도착→떠남 한방 {(Arv[b].Count > 0 ? Arv[b].Average() * 100 : -1),3:0}→{(Dep[b].Count > 0 ? Dep[b].Average() * 100 : -1),3:0}%  한방/체력 {(ArvP[b].Count > 0 ? ArvP[b].OrderBy(x => x).ElementAt(ArvP[b].Count / 2) : -1),5:0.00}→{(DepP[b].Count > 0 ? DepP[b].OrderBy(x => x).ElementAt(DepP[b].Count / 2) : -1),5:0.00}  관문막힘 {Wt[b] / n,4:0.0}판  화력/관문 {(G[b].Count > 0 ? G[b].OrderBy(x => x).ElementAt(G[b].Count / 2) : 0),6:0.0}"); continue; }
            Console.WriteLine($"  {b + 1,2} z{E[b, 9] / shops:0.0} {(b < SweepSim.Bills.Length ? SweepSim.Bills[b].t : "-"),-12} {runs / n,5:0.0}  {E[b, 4] / runs,5:0}초  {E[b, 5] / runs,10:0}  {(E[b, 7] > 0 ? E[b, 6] / E[b, 7] : -1),6:0.00}  {E[b, 8] / runs,10:0.0}  {E[b, 1] / shops * 100,6:0}%  {E[b, 2] / shops * 100,6:0}%  {(H[b, 0] > 0 ? H[b, 1] / Math.Max(1, H[b, 2]) * 100 : 0),6:0}%  {(H[b, 2] > 0 ? H[b, 0] / H[b, 2] : 0),8:0.00}");
        }
    }

    // 📊 씨앗 n개 — 청구서 k장 첫 도달 · 행성 첫 도달 · 파산 시각 · 끝, 가운데값(과 10% · 90%)
    static void Balance(int n)
    {
        var rs = new List<Result>(); for (int i = 1; i <= n; i++) { rs.Add(RunQuiet(i * 7 + 1)); if (Environment.GetEnvironmentVariable("BALPROG") == "1" && i % 5 == 0) Console.Error.WriteLine($"측정 {i}/{n}"); }
        string Q(IEnumerable<double> xs) { var a = xs.Where(x => x >= 0).OrderBy(x => x).ToList(); if (a.Count == 0) return "   -"; return $"{a[a.Count / 2],5:0}분 ({a[a.Count / 10],3:0}~{a[a.Count * 9 / 10],3:0}) {(a.Count < n ? a.Count + "/" + n : "")}"; }
        Console.WriteLine($"📊 밸런스 — 씨앗 {n}   (가운데값 · 10%~90%)");
        Console.WriteLine("  파산 없는 회사 완주 " + Q(rs.Where(r => r.won && r.bankrupt == 0).Select(r => r.minutes)) + $" · 첫 회사 파산 {rs.Count(r => r.bankrupt > 0)}/{n}");
        Console.WriteLine("  " + Hand.Summary());
        Console.WriteLine($"  🏹 작살 쏨 {SweepSim.DbgHarpShot} · 맞힘 {SweepSim.DbgHarpHit} · 빗나감 {SweepSim.DbgHarpMiss} · 쉼 {SweepSim.DbgRest} · 발사 {SweepSim.DbgFire}");
        Console.WriteLine("  ☠ 종류별 부숨 " + string.Join(" ", SweepSim.DbgKillK.Take(8)) + "  💰 " + string.Join(" ", SweepSim.DbgPayK.Take(8).Select(x => x.ToString("0"))));
        Console.WriteLine("  💥 폭발 수/평균 피해 " + string.Join(" ", Enumerable.Range(0, SweepSim.DmgCatN).Where(i => SweepSim.DbgBlastN[i] > 0).Select(i => SweepSim.DmgCatName[i] + " " + SweepSim.DbgBlastN[i] + "/" + (SweepSim.DbgBlastD[i] / SweepSim.DbgBlastN[i]).ToString("0.#e+0")))); Console.WriteLine($"  🔫 레이저 태우기 {SweepSim.DbgLzBurn} · 관문 닿음 {SweepSim.DbgLzGateN} · 관문 피해 {SweepSim.DbgLzGateD:0.#e+0}"); Console.WriteLine($"  🛰 홀로 포대 깔림 {SweepSim.DbgHoloS} · 발사 {SweepSim.DbgHoloF} · 빈 곳 {SweepSim.DbgHoloIdle * 100.0 / Math.Max(1, SweepSim.DbgHoloTick):0}% · 옮김 {SweepSim.DbgHoloMove} · 쏠 때 후보 {SweepSim.DbgHoloPick * 1.0 / Math.Max(1, SweepSim.DbgHoloF):0.0} · 스며드는 것까지 {SweepSim.DbgHoloAll * 1.0 / Math.Max(1, SweepSim.DbgHoloTick):0.0}"); Console.WriteLine($"  ☄ 궤도 포격 폭발 {SweepSim.DbgBlastN[1]} · 폭발당 맞음 {SweepSim.DbgBlastHit[1] * 1.0 / Math.Max(1, SweepSim.DbgBlastN[1]):0.0}"); Console.WriteLine($"  💣 기뢰 깔림 {SweepSim.DbgMineLay} · 밀려남 {SweepSim.DbgMineDrop} · 터짐 {SweepSim.DbgBlastN[4]} · 폭발당 맞음 {SweepSim.DbgBlastHit[4] * 1.0 / Math.Max(1, SweepSim.DbgBlastN[4]):0.0} · 블랙홀 폭발당 {SweepSim.DbgBlastHit[11] * 1.0 / Math.Max(1, SweepSim.DbgBlastN[11]):0.0} · 연쇄 폭발당 {SweepSim.DbgBlastHit[10] * 1.0 / Math.Max(1, SweepSim.DbgBlastN[10]):0.0}"); Console.WriteLine($"  🌀 블랙홀 열림 {SweepSim.DbgHoleN} · 한 번에 삼킴 {SweepSim.DbgHolePack * 1.0 / Math.Max(1, SweepSim.DbgHoleN):0.0}"); Console.WriteLine($"  🌌 웜홀 삼킴 {SweepSim.DbgWormEat} (열림 {SweepSim.DbgWormOpen} · 빈손 {SweepSim.DbgWormMiss}) · 탄환 {SweepSim.DbgWormShot} · 정지장 {SweepSim.DbgStopN}번 · 모은 피해 평균 {SweepSim.DbgStopPool / Math.Max(1, SweepSim.DbgStopN):0.#e+0} · 관문 몫 합 {SweepSim.DbgStopGate:0.#e+0} · 초신성 {SweepSim.DbgNovaN}번 · 먹은 평균 {SweepSim.DbgNovaEat / Math.Max(1, SweepSim.DbgNovaN):0.0} · 관문 열림 중 {SweepSim.DbgNovaReady} · 관문 곁 {SweepSim.DbgNovaAtGate} · 관문 되돌림 합 {SweepSim.DbgNovaGate:0.#e+0}"); Console.WriteLine($"  🛡 한 방 한도(5억) 걸림 {SweepSim.DbgCapN} / 맞음 {SweepSim.DbgHits} · 가장 큰 날 피해 {SweepSim.DbgRawMax:0.#e+0} · 행성별 " + string.Join(" ", Enumerable.Range(0, 15).Where(i => SweepSim.DbgCapF[i] > 0).Select(i => i + ":" + SweepSim.DbgCapF[i])));   // 📊 11-15 2차 ④ Console.WriteLine($"  🚀 미사일 호출 {SweepSim.DbgMisCall} · 발사 {SweepSim.DbgMisF} · 명중 {SweepSim.DbgMisH} · 맞음 {SweepSim.DbgHits} · 부숨 {SweepSim.DbgKills}");
        { double tj = SweepSim.DbgCatJ.Sum(); Console.WriteLine("  🔫 잔해 몫  " + string.Join("  ", Enumerable.Range(0, SweepSim.DmgCatN).Select(i => SweepSim.DmgCatName[i] + " " + (SweepSim.DbgCatJ[i] / Math.Max(1, tj) * 100).ToString("0.0") + "%"))); long th = SweepSim.DbgCatHitJ.Sum(); Console.WriteLine("  🔫 맞힌 수 몫  " + string.Join("  ", Enumerable.Range(0, SweepSim.DmgCatN).Where(i => SweepSim.DbgCatHitJ[i] > 0).Select(i => SweepSim.DmgCatName[i] + " " + (SweepSim.DbgCatHitJ[i] * 100.0 / Math.Max(1, th)).ToString("0.0") + "%"))); }   // 📊 11-15 관문 빼고
        { double tg = 0; for (int i = 0; i < SweepSim.DmgCatN; i++) tg += SweepSim.DbgCat[i] - SweepSim.DbgCatJ[i]; Console.WriteLine("  🛰 관문 몫  " + string.Join("  ", Enumerable.Range(0, SweepSim.DmgCatN).Where(i => SweepSim.DbgCat[i] - SweepSim.DbgCatJ[i] > 0).Select(i => SweepSim.DmgCatName[i] + " " + ((SweepSim.DbgCat[i] - SweepSim.DbgCatJ[i]) / Math.Max(1, tg) * 100).ToString("0.0") + "%")) + $"  · 합 {tg:0.#e+0}"); }   // 📊 11-15 2차 관문에 들어간 피해 (무기별)
        { int N = SweepSim.DmgCatN; Console.WriteLine("  🌌 행성별 특수 무기 몫 (웜홀 · 정지장 · 초신성 / 전체)  " + string.Join("  ", SweepSim.OrbitOrder.Skip(9).Select(o => { double t = 0; for (int c = 0; c < N; c++) t += SweepSim.DbgCatOrb[o * N + c]; Func<int, string> P = c => (SweepSim.DbgCatOrb[o * N + c] / Math.Max(1, t) * 100).ToString("0.0"); return SweepSim.Orbits[o].name + " " + P(SweepSim.DmgWorm) + "·" + P(SweepSim.DmgStop) + "·" + P(SweepSim.DmgNova) + "%"; }))); }   { double tw = SweepSim.DbgCat.Sum(); Console.WriteLine("  🔫 피해 몫  " + string.Join("  ", Enumerable.Range(0, SweepSim.DmgCatN).Select(i => SweepSim.DmgCatName[i] + " " + (SweepSim.DbgCat[i] / Math.Max(1, tw) * 100).ToString("0.0") + "%"))); }
        Console.WriteLine("  끝(빚 청산)      " + Q(rs.Select(r => r.won ? r.minutes : -1)));
        { var e = rs.SelectMany(r => r.earnRel).OrderBy(x => x).ToArray(); if (e.Length > 0) Console.WriteLine($"  판 벌이 P10/직전 평균 {e[e.Length / 10]:0.00}배 · 표본 {e.Length}판"); }
        { string M(IEnumerable<double> xs) { var a = xs.OrderBy(x => x).ToList(); return a.Count == 0 ? "-" : $"{a[a.Count / 2]:0.##e+0} ({a[a.Count / 10]:0.#e+0}~{a[a.Count * 9 / 10]:0.#e+0})"; } Console.WriteLine("  스킬에 쓴 돈     " + M(rs.Select(r => r.skill)) + "  · 항로 " + M(rs.Select(r => r.route)) + "  · 청구서 " + M(rs.Select(r => r.billPaid)) + "  · 스킬/청구서 " + M(rs.Select(r => r.skill / Math.Max(1, r.billPaid)))); }
        Console.WriteLine("  " + PacingPolicy.ShopLine(rs.Sum(r => r.skill)));   // 🧳 11-15
        Console.WriteLine("  끝낼 때 트리 %     " + Q(rs.Where(r => r.won).Select(r => r.tree)).Replace("분", "%"));
        Console.WriteLine($"  파산 수 평균     {rs.Average(r => r.bankrupt):0.0}  · 첫 파산 " + Q(rs.Select(r => r.bankAt.Count > 0 ? r.bankAt[0] : -1)) + " · 둘째 " + Q(rs.Select(r => r.bankAt.Count > 1 ? r.bankAt[1] : -1)));
        for (int c = 0; c < 3; c++) { var bb = rs.Where(r => r.bankBill.Count > c).Select(r => r.bankBill[c]).OrderBy(x => x).ToList(); if (bb.Count > 0) Console.WriteLine($"  {c + 1}대 파산 — 갚은 청구서 가운데 {bb[bb.Count / 2]}장 ({bb[0]}~{bb[bb.Count - 1]}) · {bb.Count}/{n}판"); }
        for (int k = 0; k < SweepSim.Bills.Length; k++) { var sl = rs.SelectMany(r => r.slack[k]).ToList(); int tot = sl.Count; if (tot == 0) continue; var paid = sl.Where(x => x >= 0).OrderBy(x => x).ToList(); Console.WriteLine($"  🧾 {k + 1,2}장 {SweepSim.Bills[k].t,-10} 기한 {SweepSim.Bills[k].due}  남긴 판(가운데) {(paid.Count > 0 ? paid[paid.Count / 2].ToString() : "-"),2}  제때 {paid.Count,3}  연체후 {sl.Count(x => x == -1),3}  대출 {sl.Count(x => x == -2),3}  파산 {sl.Count(x => x == -9),3}   ║ 완납한 회사: 남긴 판 {string.Join(",", rs.Where(r => r.won).Select(r => r.win[k].Count > 0 ? r.win[k].Max() : -3).OrderBy(x => x).Select(x => x == -2 ? "빚" : x == -1 ? "늦" : x == -3 ? "·" : x.ToString()))}"); }
        for (int k = 1; k <= SweepSim.Bills.Length; k++) Console.WriteLine($"  할부 {k,2}차 갚음 {Q(rs.Select(r => r.billAt[k]))}   {SweepSim.Bills[k - 1].t} {Math.Round(SweepSim.Bills[k - 1].m * SweepSim.BillMul * SweepSim.BillK[k - 1]):0}");
        if (Environment.GetEnvironmentVariable("BALSEED") == "1") for (int q = 0; q < rs.Count; q++) Console.WriteLine($"  씨앗 {q * 7 + 8,3} 끝 {(rs[q].won ? rs[q].minutes : -1),4:0}분 파산 {rs[q].bankrupt} · 청구서 " + string.Join(" ", Enumerable.Range(1, SweepSim.Bills.Length).Select(k => rs[q].billAt[k].ToString("0"))));   // 🔍 11-14 씨앗마다 (느린 꼬리 찾기)
        foreach (int pi in SweepSim.OrbitOrder) if (pi > 0) Console.WriteLine($"  🪐 {SweepSim.Orbits[pi].name,-6} {Q(rs.Select(r => r.planetAt[pi]))}   관문 {SweepSim.GateNames[Math.Max(0, Array.IndexOf(SweepSim.OrbitOrder, pi) - 1)]}");
    }

    static void GearForms(int n)
    {
        string old = Environment.GetEnvironmentVariable("FORM");
        try
        {
            for (int form = 2; form <= 7; form++)
            {
                Environment.SetEnvironmentVariable("FORM", form.ToString());
                var times = new List<double>(); var clean = new List<double>(); int banks = 0, wins = 0; var earn = new List<double>();
                for (int i = 1; i <= n; i++) { var r = RunQuiet(i * 7 + 1); if (r.won) { wins++; times.Add(r.minutes); if (r.bankrupt == 0) clean.Add(r.minutes); } if (r.bankrupt > 0) banks++; earn.AddRange(r.earnRel); }
                times.Sort(); clean.Sort(); earn.Sort();
                Console.WriteLine($"형태 {form} {SweepSim.GearNames[form - 2]} · 완주 {wins}/{n} · 파산 없는 가운데 {(clean.Count > 0 ? clean[clean.Count / 2] : -1):0.0}분 · 전체 P90 {(times.Count > 0 ? times[times.Count * 9 / 10] : -1):0.0}분 · 첫 파산 {banks}/{n} · 벌이 P10 {(earn.Count > 0 ? earn[earn.Count / 10] : -1):0.00}배");
            }
        }
        finally { Environment.SetEnvironmentVariable("FORM", old); }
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
