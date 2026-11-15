using System;
using System.Collections.Generic;
using System.Linq;
using SalvageRun.Orbit.Sim;

// 🌳 11-13 스킬 세분화 · 새 스킬 점검 도구 — treemap (트리 자리 그림) · zonebuy (행성별 구매 수 · 강해지는 구매 수)
static class SkillAudit
{
    public static bool Run(string[] args)
    {
        if (args.Length == 0) return false;
        if (args[0] == "treemap") { TreeMap(); return true; }
        if (args[0] == "zonebuy") { ZoneBuy(); return true; }
        if (args[0] == "treedump") { TreeDump(args.Length > 1 ? args[1] : "treedump.tsv"); return true; }   // 🌳 11-15 배치 다시 — 칸 목록을 파일로 (tools/pacing/treelayout.py 가 읽는다)
        return false;
    }

    /// <summary>트리 자리 — 칸마다 첫 글자 · 겹치면 # · 새 칸(NodeCount 208 뒤)은 대문자</summary>
    static void TreeMap()
    {
        var cell = new Dictionary<(int, int), char>();
        for (int i = 0; i < SweepSim.NodeCount; i++)
        {
            var id = SweepSim.Nodes[i].id; if (SweepSim.Retired(i) || id == "t_main" || !SweepSim.Layout.TryGetValue(id, out var p)) continue;
            if (p.x > 200) continue;
            char ch = i >= 208 ? char.ToUpper(id[0]) : id[0];
            for (int j = 1; j <= SweepSim.Tiles(i); j++)
            {
                var c = (p.x + p.dx * (j - 1), p.y + p.dy * (j - 1));
                cell[c] = cell.ContainsKey(c) && SweepSim.FormOf(id) == null ? '#' : ch;
            }
        }
        int x0 = cell.Keys.Min(k => k.Item1), x1 = cell.Keys.Max(k => k.Item1), y0 = cell.Keys.Min(k => k.Item2), y1 = cell.Keys.Max(k => k.Item2);
        Console.WriteLine($"x {x0}..{x1} · y {y0}..{y1}");
        for (int y = y0; y <= y1; y++)
        {
            var sb = new System.Text.StringBuilder(); sb.Append($"{y,4} ");
            for (int x = x0; x <= x1; x++) sb.Append(x == 0 && y == 0 ? '@' : cell.TryGetValue((x, y), out char c) ? c : '.');
            Console.WriteLine(sb.ToString());
        }
    }

    /// <summary>🌳 11-15 트리 칸 목록 — 번호 · id · 칸 수 · 자리 · 다른 부모 · 가지 · 형태 · 첫 칸 행성 순위 · 없앤 칸</summary>
    static void TreeDump(string path)
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < SweepSim.NodeCount; i++)
        {
            var n = SweepSim.Nodes[i]; if (!SweepSim.Layout.TryGetValue(n.id, out var p)) continue;
            int z; try { z = SweepSim.TileZone(i, 1); } catch { z = -1; }
            sb.Append(string.Join("|", i, n.id, SweepSim.Tiles(i), p.par, p.tile, p.x, p.y, p.dx, p.dy, string.Join(",", n.par.Where(q => q != p.par)), SweepSim.VisBranch(n.id), SweepSim.FormOf(n.id) ?? "-", z, SweepSim.Retired(i) ? 1 : 0, SweepSim.IsForm(n.id) ? 1 : 0)).AppendLine();
        }
        System.IO.File.WriteAllText(path, sb.ToString());
        Console.WriteLine($"{path} 에 칸 {SweepSim.NodeCount}개");
    }

    /// <summary>행성별 — 살 수 있는 구매 수(한 회사 몫 · 형태 1/6 · 보조 무기 3/7) · 그중 화력 · 범위 · 값이 커지는 구매</summary>
    static void ZoneBuy()
    {
        var buy = new double[SweepSim.EndlessZone + 1]; var newBuy = new double[SweepSim.EndlessZone + 1];
        for (int i = 0; i < SweepSim.NodeCount; i++)
        {
            var n = SweepSim.Nodes[i]; if (SweepSim.Retired(i) || n.id.StartsWith("p_") || n.id == "t_main") continue;
            double share = SweepSim.IsForm(n.id) || SweepSim.FormOf(n.id) != null ? 1.0 / 6 : SweepSim.WeaponNode.Any(w => w != null && (n.id == w || n.id.StartsWith(w + "_"))) ? 3.0 / 7 : n.id.StartsWith("l_") ? 0 : 1;
            if (share <= 0) continue;
            int lv = 0;
            while (lv < n.max)
            {
                int z = SweepSim.EndlessNode(i) ? SweepSim.EndlessZone : SweepSim.PurchaseZone(i, lv);
                int to = SweepSim.PurchaseLevelAt(i, lv);
                buy[z] += share; if (i >= 208 || lv >= SweepSim.BaseMax(i)) newBuy[z] += share;
                lv = to;
            }
        }
        Console.WriteLine("행성        구매   그중 새 칸 · 새 단계");
        for (int z = 0; z <= SweepSim.EndlessZone; z++) Console.WriteLine($"{(z < SweepSim.EndlessZone ? SweepSim.ZoneName[z] : "무한"),-8} {buy[z],6:0.0}   {newBuy[z],6:0.0}");
    }
}
