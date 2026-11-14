using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using SalvageRun.Orbit.Sim;

// 🌌 11-14 무한 궤도 구역 — 5층마다 새 구역 (그림 · 특성 셋 · 유지비 이름) · 구역은 층에서 계산 · 저장 구조 그대로
static class EndSectorChecks
{
    static SweepSim Reload(SweepSim s)
    {
        var o = new JsonSerializerOptions { IncludeFields = true };
        return new SweepSim(JsonSerializer.Deserialize<SweepState>(JsonSerializer.Serialize(s.S, o), o), JsonSerializer.Deserialize<SweepMeta>(JsonSerializer.Serialize(s.M, o), o), 5);
    }
    static void EndNow(SweepSim sim) { var R = sim.R; long t = 0; R.fuel = 0; while (!R.over && ++t < 20000) { sim.Tick(0.05, 480, 300, false, false); sim.Events.Clear(); } }
    static SweepSim Enter(int seed)
    {
        var sim = new SweepSim(null, null, seed);
        sim.S.cash = 1e13; sim.S.keys = 999;
        for (int i = 0; i < 3000; i++) sim.BuyTile(i % SweepSim.NodeCount);
        sim.S.planets = (1 << SweepSim.Orbits.Length) - 1; sim.S.bill = SweepSim.Bills.Length; sim.M.won = true; sim.EnterEndless();   // 완납한 회사 = 행성이 다 열려 있다
        return sim;
    }
    static bool Seen(SweepSim sim, int tr)
    {
        foreach (var d in sim.R.junk) if (d.sig == tr) return true;
        return tr == 5 && sim.SpotOn || tr == 8 && sim.GustOn || tr == 9 && sim.Comet != null || tr == 10 && sim.KnotOn || tr == 11 && (sim.RevWarn || sim.RevOn) || tr == 12 && sim.CalOn;
    }

    public static void Run(Action<string> fail)
    {
        var defs = SweepSim.EndSectors; int n = defs.Length;
        // ① 표 — 이름 · 유지비 이름이 구역마다 다르고 · 특성 셋이 유효하고 · 구역 1 은 전 규칙(10 + 층 % 3) 그대로
        if (defs.Select(d => d.name).Distinct().Count() != n) fail("구역 이름이 겹침");
        if (defs.Select(d => d.fee).Distinct().Count() != n) fail("유지비 이름이 겹침");
        for (int i = 0; i < n; i++)
        {
            var d = defs[i];
            if (d.art < 0 || d.art >= SweepSim.Orbits.Length) fail($"구역 {i + 1}: 그림 id {d.art}");
            if (d.traits == null || d.traits.Length != 3 || d.traits.Distinct().Count() != 3 || d.traits.Any(t => t < 1 || t >= SweepSim.TraitName.Length || t == 3)) fail($"구역 {i + 1}: 특성 셋이 잘못됨");   // 3 탐사차는 모래 폭풍 행성에서만 나온다
            if (i > 0 && d.traits.SequenceEqual(defs[i - 1].traits)) fail($"구역 {i + 1}: 앞 구역과 특성이 같음");
            if (i > 0 && d.art == defs[i - 1].art) fail($"구역 {i + 1}: 앞 구역과 그림이 같음");
        }
        for (int dp = 1; dp <= 5; dp++) if (SweepSim.EndTraitOf(dp) != 10 + dp % 3) fail($"구역 1 의 {dp}층 특성이 전과 다름");
        if (SweepSim.EndSectorOf(0) != 0 || SweepSim.EndSectorOf(1) != 0 || SweepSim.EndSectorOf(5) != 0 || SweepSim.EndSectorOf(6) != 1 || SweepSim.EndSectorOf(10) != 1 || SweepSim.EndSectorOf(11) != 2) fail("구역 경계가 5층마다가 아님");

        // ② 캠페인(완납 전)은 그대로 — 특성 · 그림 · 유지비 이름
        {
            var c = new SweepSim(null, null, 3); bool vs = SweepSim.VoyageStart; SweepSim.VoyageStart = false;
            for (int orbit = 0; orbit < SweepSim.Orbits.Length; orbit++)
            {
                c.S.planets = (1 << SweepSim.Orbits.Length) - 1; c.S.orbit = orbit; c.StartRun();
                if (c.Trait != SweepSim.TraitOf(orbit) || c.ViewPlanet != orbit || c.ViewTinted || c.EndSectorFirst) fail($"캠페인 {SweepSim.Orbits[orbit].name}: 구역 규칙이 새어 들어감");
                EndNow(c);
            }
            SweepSim.VoyageStart = vs;
        }

        // ③ 무한 궤도 진입 → 표 한 바퀴 너머까지 한 층씩 — 구역이 바뀌면 이름 · 유지비 이름 · 특성 셋 · 그림이 바뀜
        var sim = Enter(41);
        if (!sim.M.endless || sim.M.depth != 1 || sim.EndSector != 0 || !sim.EndSectorFirst) fail("진입 직후 구역 1 첫 층이 아님");
        if (sim.S.orbit != SweepSim.OrbitOrder[SweepSim.OrbitOrder.Length - 1] || sim.Rank != SweepSim.OrbitOrder.Length - 1) fail("무한 궤도인데 S.orbit 이 성간이 아님");
        if (sim.ViewPlanet != 11 || sim.ViewTinted) fail("구역 1 그림이 성간 그대로가 아님");
        int prevSec = -1, changes = 0; string prevName = null, prevFee = null; var line = new List<string>();
        var seenTraits = new Dictionary<int, HashSet<int>>();
        while (sim.M.depth <= n * 5 + 3)
        {
            int dp = sim.M.depth, sec = sim.EndSector; var def = sim.EndSectorNow;
            sim.S.cash = Math.Max(sim.S.cash, sim.EndBillAmount * 10);
            sim.StartRun();
            if (sec != (dp - 1) / 5) fail($"{dp}층: 구역 {sec + 1}");
            if (!def.traits.Contains(sim.Trait) || sim.Trait != SweepSim.EndTraitOf(dp)) fail($"{dp}층: 특성 {sim.Trait} 이 구역 {sec + 1} 것이 아님");
            if (sim.AbyssRun != (dp % 5 == 0)) fail($"{dp}층: 심연 관문 판 여부가 틀림");
            if (sim.AbyssRun && SweepSim.EndSectorOf(dp + 1) != sec + 1) fail($"{dp}층: 심연 관문이 구역의 마지막 판이 아님");
            if (sim.EndFeeName != def.fee || sim.ViewPlanet != def.art) fail($"{dp}층: 유지비 이름 · 그림이 구역과 다름");
            if (!sim.EndSectorLabel.Contains((sec + 1).ToString()) || !sim.EndSectorLabel.Contains(def.name)) fail($"{dp}층: 구역 표시 「{sim.EndSectorLabel}」");
            if (!seenTraits.TryGetValue(sec, out var hs)) seenTraits[sec] = hs = new HashSet<int>();
            hs.Add(sim.Trait);
            if (sec != prevSec)
            {
                if (!sim.EndSectorFirst) fail($"{dp}층: 새 구역인데 첫 층 표시가 없음");
                if (prevSec >= 0)
                {
                    changes++;
                    if (def.name == prevName) fail($"{dp}층: 구역이 바뀌었는데 이름이 그대로");
                    if (def.fee == prevFee) fail($"{dp}층: 구역이 바뀌었는데 유지비 이름이 그대로");
                    if (def.traits.SequenceEqual(SweepSim.EndSectors[prevSec % n].traits)) fail($"{dp}층: 구역이 바뀌었는데 특성 셋이 그대로");
                    if (!sim.M.news.Any(x => x.head != null && x.head.Contains(sim.EndSectorLabel))) fail($"{dp}층: 구역 진입 소식이 없음");
                }
                line.Add($"{dp}층 {sim.EndSectorLabel}({def.fee})");
                prevSec = sec; prevName = def.name; prevFee = def.fee;
            }
            else if (sim.EndSectorFirst) fail($"{dp}층: 구역 중간인데 첫 층 표시");
            EndNow(sim);
            if (sim.S.endFail || !sim.M.endless) { fail($"{dp}층: 유지비를 못 내 무한 궤도가 끝남"); break; }
            if (sim.M.depth != dp + 1) { fail($"{dp}층: 층이 안 내려감"); break; }
        }
        if (changes != n) fail($"구역이 {n}번 바뀌어야 하는데 {changes}번");
        foreach (var kv in seenTraits) if (kv.Key < n && kv.Value.Count != 3) fail($"구역 {kv.Key + 1}: 다섯 층에서 특성 셋이 다 안 돎 ({kv.Value.Count})");
        if (SweepSim.EndSectorDefOf(n * 5 + 1).name != defs[0].name || SweepSim.EndSectorOf(n * 5 + 1) != n) fail("표가 끝나면 처음 그림으로 돌되 구역 번호는 이어져야 함");
        Console.WriteLine("   " + string.Join(" → ", line));

        // ④ 저장 → 불러오기 — 구역 중간 · 구역 첫 층 · 심연 관문 층에서 같은 구역 · 같은 특성
        foreach (int dp in new[] { 8, 11, 15, 23, 31 })
        {
            var a = Enter(50 + dp); a.M.depth = dp; a.M.bestDepth = dp;
            var b = Reload(a);
            if (!b.M.endless || b.M.depth != dp) { fail($"{dp}층 저장: 불러오니 무한 궤도 {b.M.endless} · {b.M.depth}층"); continue; }
            if (b.EndSector != a.EndSector || b.EndSectorLabel != a.EndSectorLabel || b.EndFeeName != a.EndFeeName || b.ViewPlanet != a.ViewPlanet || b.EndSectorFirst != a.EndSectorFirst) fail($"{dp}층 저장: 불러오니 구역이 달라짐 ({a.EndSectorLabel} → {b.EndSectorLabel})");
            a.StartRun(); b.StartRun();
            if (a.Trait != b.Trait || b.Trait != SweepSim.EndTraitOf(dp)) fail($"{dp}층 저장: 불러오니 특성 {a.Trait} → {b.Trait}");
            if (b.S.orbit != a.S.orbit) fail($"{dp}층 저장: 불러오니 궤도 {a.S.orbit} → {b.S.orbit}");
        }

        // ⑤ 구역 특성이 성간 궤도 위에서도 실제로 나온다 (30초)
        var shown = new List<string>();
        for (int sec = 0; sec < n; sec++)
            for (int k = 1; k <= 3; k++)
            {
                int dp = sec * 5 + k; var s = Enter(200 + dp); s.M.depth = dp; s.StartRun(); s.R.fuel = s.R.max = 60;
                int tr = s.Trait; bool seen = false; var rng = new Random(dp); double ax = 480, ay = 300;
                for (int t = 0; t < 600 && !s.R.over; t++)
                {
                    if (t % 6 == 0 && s.R.junk.Count > 0) { var j = s.R.junk[rng.Next(s.R.junk.Count)]; if (!j.dead) { ax = j.x; ay = j.y; } }
                    s.Tick(0.05, ax, ay, true, false); s.Events.Clear();
                    if (!seen && Seen(s, tr)) seen = true;
                    if (double.IsNaN(s.S.cash) || double.IsInfinity(s.S.cash)) { fail($"구역 {sec + 1} {dp}층: 돈이 깨짐"); break; }
                }
                if (!seen) fail($"구역 {sec + 1} {dp}층: 「{SweepSim.TraitName[tr]}」이 30초 안에 안 나옴");
                shown.Add($"{sec + 1}:{SweepSim.TraitName[tr]}{(seen ? "○" : "✕")}");
            }
        Console.WriteLine("   " + string.Join(" · ", shown));
    }
}
