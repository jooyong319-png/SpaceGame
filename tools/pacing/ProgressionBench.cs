using System;
using System.Collections.Generic;
using SalvageRun.Orbit.Sim;

// Controlled fixtures, not an estimate of human play time. No economy multiplier,
// no automated purchases: a documented build and deterministic aim for each region.
static class ProgressionBench
{
    public static SweepSim Build(int rank, int form, int seed)
    {
        var sim = new SweepSim(null, null, seed);
        for (int z = 0; z <= rank; z++)
        {
            int orbit = SweepSim.OrbitOrder[z]; sim.S.planets |= 1 << orbit;
            sim.S.expeditionWork[z] = SweepSim.ExpeditionQuota[z]; // Combat fixture: regional work already completed.
            if (SweepSim.PlanetNode[orbit] != null) sim.S.lv[SweepSim.NodeAt(SweepSim.PlanetNode[orbit])] = 1;
        }
        sim.S.orbit = SweepSim.OrbitOrder[rank]; sim.S.bill = rank + 1; sim.S.billDue = 99;
        var ids = new HashSet<string> { "c_pow", "c_rad", "c_spd", "c_fuel", "c_crit", "c_double", "o_wide", "e_val", "c_find", "c_spin", "c_over", "k_claw", "i_claw" };
        if (form >= 2)
        {
            ids.Add("t_main"); ids.Add(SweepSim.FormNode[form]);
            foreach (string id in new[] { "m2_pow", "m2_rate", "m2_lens", "m2_fuel", "m3_gate", "m3_twin", "m3_heat", "m3_awk", "m3_core", "mg_push", "mg_mark", "mg_core" }) ids.Add(id);
            foreach (char suffix in "abcx") ids.Add(SweepSim.FormKey[form] + "_" + suffix);
        }
        else
        {
            sim.S.genPick = true;
            foreach (string prefix in rank < 2 ? new[] { "w_orb" } : rank < 3 ? new[] { "w_orb", "w_whip" } : new[] { "w_orb", "w_whip", "w_rail" })
                foreach (string suffix in new[] { "", "_u", "_a", "_e", "_x" }) ids.Add(prefix + suffix);
            ids.Add("v_volley");
            ids.Add("w_slot2");
        }
        foreach (string id in ids)
        {
            int i = SweepSim.NodeAt(id); if (i < 0) continue;
            for (int tile = 1; tile <= SweepSim.Tiles(i); tile++)
                if (SweepSim.TileZone(i, tile) <= rank) sim.S.lv[i] = SweepSim.TileLv(i, tile);
            if (SweepSim.LevelPlanned(i)) { int lv = 0; while (lv < SweepSim.Nodes[i].max && SweepSim.LevelZone(i, lv) <= rank) lv++; sim.S.lv[i] = lv; }   // 🪙 11-13 단계 칸은 레벨별 해금표대로
        }
        return new SweepSim(sim.S, sim.M, seed);
    }
    public static void Run()
    {
        Console.WriteLine("rank\tform\tseed\tseconds\tearned\tgateDamage\tawakens\tfuelRecovered");
        for (int rank = 0; rank < 11; rank++)
        for (int form = rank == 0 ? 0 : 2; form <= (rank == 0 ? 0 : 7); form++)
        for (int seed = 1; seed <= 3; seed++)
        {
            var sim = Build(rank, form, seed); sim.StartRun(); var r = sim.R;
            var gates = new List<Junk>(); foreach (var d in r.junk) if (d.sig == SweepSim.GateSig) { d.hp = 200000000; d.max = 1; gates.Add(d); }
            sim.ManualFire = true; sim.FireHeld = true;
            for (int tick = 0; tick < 4000 && !r.over; tick++)
            {
                var g = gates.Count > 0 ? gates[0] : null;
                double x = g != null ? g.x : 600, y = g != null ? g.y : 300;
                sim.Tick(.05, x, y, true, false);
                if (rank < 4 && tick % 7 == 0) sim.PressFire();
                sim.Events.Clear();
            }
            double damage = 0; foreach (var g in gates) damage += 200000000 - Math.Max(0, g.hp);
            Console.WriteLine(FormattableString.Invariant($"{rank}\t{form}\t{seed}\t{r.t:0.0}\t{r.Earned:0}\t{damage:0}\t{r.awakenCount}\t{r.fuelRecovered:0.00}"));
        }
    }
    public static void Gates()
    {
        Console.WriteLine("rank\tform\tseed\truns\tcleared\tseconds\tawakens");
        for (int rank = 0; rank < 11; rank++)
        foreach (int form in rank == 0 ? new[] { 0 } : new[] { 0, 2, 3, 4, 5, 6, 7 })
        for (int seed = 1; seed <= 3; seed++)
        {
            var sim = Build(rank, form, seed); int runs = 0, awaken = 0; double seconds = 0;
            while (runs < 3 && sim.ZoneOpen == rank)
            {
                sim.StartRun(); var r = sim.R; sim.ManualFire = true; sim.FireHeld = true;
                for (int tick = 0; tick < 4000 && !r.over; tick++)
                {
                    var g = sim.GateJunk;
                    sim.Tick(.05, g != null ? g.x : 600, g != null ? g.y : 300, true, false);
                    if (rank < 4 && tick % 7 == 0 && !r.over) sim.PressFire();
                    sim.Events.Clear();
                }
                runs++; seconds += r.t; awaken += r.awakenCount;
            }
            Console.WriteLine(FormattableString.Invariant($"{rank}\t{form}\t{seed}\t{runs}\t{(sim.ZoneOpen > rank ? 1 : 0)}\t{seconds:0.0}\t{awaken}"));
        }
    }
}
