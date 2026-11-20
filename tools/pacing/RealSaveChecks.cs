using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using SalvageRun.Orbit.Sim;

static class RealSaveChecks
{
    static readonly JsonSerializerOptions Json = new JsonSerializerOptions { IncludeFields = true };

    static SweepSim Load(string stateJson, string metaJson)
    {
        SweepMeta meta = string.IsNullOrEmpty(metaJson) ? null : JsonSerializer.Deserialize<SweepMeta>(metaJson, Json);
        SweepState state = string.IsNullOrEmpty(stateJson) ? null : JsonSerializer.Deserialize<SweepState>(stateJson, Json);
        if (state != null)
        {
            if (!stateJson.Contains("\"mapV\"")) state.mapV = 0;
            if (!stateJson.Contains("\"planetV\"")) state.planetV = 0;
            if (!stateJson.Contains("\"billV\"")) state.billV = 0;
            if (!stateJson.Contains("\"balV\"")) state.balV = 0;
            if (!stateJson.Contains("\"shopV\"")) state.shopV = 0;
        }
        return new SweepSim(state, meta, 515);
    }

    static string Gear(SweepSim sim)
    {
        return string.Join(", ", sim.S.gear.Select(g =>
        {
            int slot = Array.IndexOf(sim.S.gearEquipped, g.id);
            return $"{g.id}:{g.kind}/R{g.rarity}/L{g.level}/+{g.enhance}/T{g.template}@{(slot < 0 ? "보관" : slot.ToString())}";
        }));
    }

    static void Row(string name, string phase, SweepSim sim, double refund)
    {
        Console.WriteLine($"{name}\t{phase}\t돈={sim.S.cash:R}\t최전선={sim.Frontier}\t행성비트={sim.S.planets}\t관문={sim.S.gateDownAt}:{sim.S.gateDown}\t할부={sim.S.bill + 1}/6\t지분={sim.BillPaid / Math.Max(1, sim.BillFull):P6}\t남음={sim.BillLeft:R}\t환급={refund:R}\t장비({sim.S.gear.Count})={Gear(sim)}");
    }

    static int Frontier(int planets, bool oldPlanets)
    {
        int rank = 0;
        foreach (int orbit in SweepSim.OrbitOrder.Skip(1))
        {
            if (oldPlanets && orbit >= SweepSim.OldPlanetCount) continue;
            if ((planets & (1 << orbit)) == 0) break;
            rank++;
        }
        return rank;
    }

    static void Check(bool condition, string message, List<string> failures)
    {
        if (!condition) failures.Add(message);
    }

    static int Level(SweepState state, string id)
    {
        int i = SweepSim.NodeAt(id);
        return i < 0 || state.lv == null || i >= state.lv.Length || SweepSim.Retired(i) ? 0 : Math.Min(state.lv[i], SweepSim.Nodes[i].max);
    }

    internal static void CheckGear(SweepState before, SweepSim sim, List<string> failures)
    {
        int oldForm = 0;
        if ((before.lv?.Length ?? 0) <= SweepSim.NodeAt(SweepSim.FormNode[2])) Console.WriteLine("원본 주포 형태 노드 없음: 레벨 배열 " + before.lv?.Length + "칸");
        for (int k = 2; k < SweepSim.FormNode.Length; k++) if (Level(before, SweepSim.FormNode[k]) > 0) { oldForm = k; break; }
        int expectedKind = Math.Max(0, oldForm - 2);
        Check(sim.GearMain?.kind == expectedKind, "주포 형태", failures);
        if (oldForm >= 2)
        {
            string key = SweepSim.FormKey[oldForm];
            int rarity = Level(before, key + "_x") > 0 ? 3 : Level(before, key + "_b") > 0 ? 2 : 1;
            int enhance = Math.Min(10, 2 * Level(before, key + "_a") + 2 * Level(before, key + "_c"));
            Check(sim.GearMain?.rarity == rarity && sim.GearMain?.enhance == enhance, "주포 등급·강화", failures);
        }
        int expectedSub = 0, slot = 1;
        foreach (int w in SweepSim.GearSubWeapon)
        {
            string node = SweepSim.WeaponNode[w];
            if (Level(before, node) <= 0) continue;
            expectedSub++;
            int kind = SweepSim.GearSubFirst + Array.IndexOf(SweepSim.GearSubWeapon, w);
            int rarity = Level(before, node + "_x") > 0 ? 3 : Level(before, node + "_a") > 0 ? 2 : 1;
            int enhance = Math.Min(10, 2 * Level(before, node + "_u") + 2 * Level(before, node + "_e"));
            var item = sim.S.gear.Concat(sim.S.gearInbox).FirstOrDefault(g => g.kind == kind);
            Check(item != null && item.rarity == rarity && item.enhance == enhance, "보조 무기 " + node, failures);
            if (slot <= sim.WeaponMax) { Check(sim.GearAt(slot)?.kind == kind, "보조 장착 " + node, failures); slot++; }
            else Check(item == null || Array.IndexOf(sim.S.gearEquipped, item.id) < 0, "보조 보관 " + node, failures);
        }
        int expectedParts = 0;
        for (int part = 0; part < 5; part++)
        {
            int id = before.parts != null && part < before.parts.Length ? before.parts[part] : -1;
            if (id < 0 || id >= Parts.Defs.Length) continue;
            expectedParts++;
            var item = sim.GearAt(part + 4);
            Check(item != null && item.kind == SweepSim.GearPartFirst + part && item.template == id && item.rarity == Parts.Defs[id].rar, "부품 " + part, failures);
            if (item != null)
            {
                var def = Parts.Defs[id];
                int expectedLines = 0;
                for (int j = 0; j < def.k.Length; j++) if (def.k[j] != Parts.RetireKey)
                {
                    Check(item.lines.Exists(line => line.key == def.k[j] && line.value == def.v[j]), "부품 효과 " + part + ":" + def.k[j], failures);
                    expectedLines++;
                }
                Check(item.lines.Count == expectedLines, "부품 효과 개수 " + part, failures);
            }
        }
        Check(sim.S.gear.Count + sim.S.gearInbox.Count == 1 + expectedSub + expectedParts, "장비 개수", failures);
        int moved = 0, retired = 0;
        var retiredNodes = new List<string>();
        for (int i = 0; i < Math.Min(before.lv?.Length ?? 0, SweepSim.NodeCount); i++)
        {
            if (before.lv[i] <= 0) continue;
            if (SweepSim.Retired(i)) { retired += before.lv[i]; retiredNodes.Add(SweepSim.Nodes[i].id + ":" + before.lv[i]); }
            else if (SweepSim.GearMovedNode(SweepSim.Nodes[i].id)) moved += Math.Min(before.lv[i], SweepSim.Nodes[i].max);
        }
        Console.WriteLine($"이동 스킬 레벨={moved}, 이미 은퇴한 스킬 레벨={retired}, 환급={sim.S.cash - before.cash:R}");
        if (retiredNodes.Count > 0) Console.WriteLine("은퇴 스킬=" + string.Join(",", retiredNodes));
    }

    public static int Run(string[] paths)
    {
        if (paths.Length == 0) { Console.Error.WriteLine("사용법: pacing realsave <state.json> [meta.json] [state.json ...]"); return 2; }
        var states = paths.Where(x => x.EndsWith(".state.json", StringComparison.OrdinalIgnoreCase)).ToArray();
        if (states.Length == 0) { Console.Error.WriteLine(".state.json 경로가 필요합니다."); return 2; }
        int failed = 0;
        foreach (string path in states)
        {
            var failures = new List<string>();
            try
            {
                string metaPath = path.Substring(0, path.Length - ".state.json".Length) + ".meta.json";
                if (paths.Length == 2 && paths[1].EndsWith(".meta.json", StringComparison.OrdinalIgnoreCase)) metaPath = paths[1];
                string stateJson = File.ReadAllText(path), metaJson = File.ReadAllText(metaPath);
                var before = JsonSerializer.Deserialize<SweepState>(stateJson, Json);
                bool oldPlanetMap = !stateJson.Contains("\"planetV\"") || before.planetV == 0;
                int oldFrontier = Frontier(before.planets, oldPlanetMap), oldPlanets = before.planets, oldGate = before.gateDown;
                double oldCash = before.cash;
                var sim = Load(stateJson, metaJson);
                string name = Path.GetFileName(path);
                Console.WriteLine($"{name}\t원본\t돈={oldCash:R}\t최전선={oldFrontier}\t행성비트={oldPlanets}\t관문={before.gateDownAt}:{oldGate}\t청구서={before.bill}\t옛청구서남음={before.billAmount:R}\t장비V={before.gearV}\t부품={string.Join(',', before.parts ?? Array.Empty<int>())}");
                double refund = sim.S.cash - oldCash;
                Row(name, "변환", sim, refund);
                Check(sim.S.cash >= oldCash, "돈 감소", failures);
                if (before.gearV == 0) Check(refund <= sim.BillFull + Math.Max(1, sim.BillFull * 1e-9), "변환 환급 상한", failures);
                Check(sim.Frontier >= (oldPlanetMap ? SweepSim.NewRankOf(oldFrontier) : oldFrontier) && (sim.S.planets & oldPlanets) == oldPlanets, "행성 진행 감소", failures);
                Check(sim.S.gateDown >= oldGate || sim.S.gateDownAt != before.gateDownAt, "관문 진행 감소", failures);
                Check(sim.S.gearV == 1 && sim.GearMain != null, "주포 변환 실패", failures);
                if (before.gearV == 0) CheckGear(before, sim, failures);
                if (before.billV == 0 || !stateJson.Contains("\"billV\""))
                {
                    int expectedBill = SweepSim.NewBillOf(before.bill, out double paidRemainder);
                    Check(sim.S.bill == expectedBill, "옛 납부 장수의 할부 차수", failures);
                    if (before.billAmount < 0 && expectedBill < SweepSim.Bills.Length)
                    {
                        double expectedPaid = paidRemainder * sim.BillFull / Math.Round(SweepSim.Bills[expectedBill].m * SweepSim.BillMul * SweepSim.BillK[expectedBill]);
                        Check(Math.Abs(sim.BillPaid - expectedPaid) < Math.Max(1, expectedPaid * 1e-9), "옛 납부액의 할부 지분", failures);
                    }
                }
                string roundState = JsonSerializer.Serialize(sim.S, Json), roundMeta = JsonSerializer.Serialize(sim.M, Json);
                for (int pass = 1; pass <= 2; pass++)
                {
                    var again = Load(roundState, roundMeta);
                    Row(name, "재불러오기" + pass, again, again.S.cash - oldCash);
                    Check(again.S.cash == sim.S.cash && again.S.bill == sim.S.bill && again.BillLeft == sim.BillLeft && Gear(again) == Gear(sim) && JsonSerializer.Serialize(again.S.gear, Json) == JsonSerializer.Serialize(sim.S.gear, Json), "재불러오기 중복 지급 " + pass, failures);
                    roundState = JsonSerializer.Serialize(again.S, Json); roundMeta = JsonSerializer.Serialize(again.M, Json);
                }
                foreach (string f in failures) Console.WriteLine("실패: " + f);
                if (failures.Count == 0) Console.WriteLine("통과: " + name);
                failed += failures.Count;
            }
            catch (Exception e) { Console.WriteLine("예외: " + path + " " + e); failed++; }
        }
        return failed == 0 ? 0 : 1;
    }
}
