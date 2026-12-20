using System;
using System.Collections.Generic;
using System.Linq;
using SalvageRun.Orbit.Sim;

// These are pilot decisions only. The simulation owns prices, cooldowns, HP and hits.
static partial class Program
{
    static readonly string[] Profiles = { "laser", "drone", "hole", "cheap" };

    static double Priority(SweepSim sim, int i, string profile)
    {
        if (profile == "cheap") return 1;
        int route = SweepSim.SkillRoute(i);
        if (route < 0)
            return SweepSim.Nodes[i].id switch
            {
                "c_pow" => 4, "c_rad" => 2.6, "c_fuel" or "boss_runs" => 1.4,
                "e_val" => 1.8, "o_wide" => .8, "prep_runs" => .65, _ => 1
            };
        bool preferred = profile switch
        {
            "drone" => route is 0 or 6 or 7,
            "hole" => route is 1 or 2 or 8,
            _ => route is 3 or 4 or 9
        };
        bool first = sim.S.lv[i] == 0 && SweepSim.SkillRoutes[route][0] == SweepSim.Nodes[i].id;
        return (preferred ? 3.2 : 1) * (first ? 1.4 : 1);
    }

    // Rank visible steps, including unaffordable ones. Save up for the preferred next purchase.
    static List<string> Shop(SweepSim sim, string profile, out int affordable, string audit = null)
    {
        var bought = new List<string>();
        affordable = 0;
        int auto = Array.FindIndex(SweepSim.Nodes, n => n.id == "auto_pilot");
        while (true)
        {
            int best = -1;
            double score = double.PositiveInfinity;
            for (int i = 0; i < SweepSim.NodeCount; i++)
            {
                var state = sim.State(i);
                if (state != NodeSt.Can && state != NodeSt.Poor) continue;
                if (bought.Count == 0 && state == NodeSt.Can) affordable++;
                double price = sim.TileCost(i);
                double rank = price / Priority(sim, i, profile);
                if (i == auto && profile != "cheap" && price <= sim.S.cash + 3 * sim.S.runAvg) rank = 0;
                if (audit != null)
                {
                    string id=SweepSim.Nodes[i].id;
                    if(sim.Frontier==1 && (audit=="power"&&id=="c_pow" || audit=="fuel"&&id=="c_fuel"))rank=-1;
                    if(audit=="save" && (sim.Frontier==10 && SweepSim.SkillRoute(i)==1 ||
                        sim.Frontier==11 && SweepSim.SkillRoute(i)==2))rank=-1;
                }
                if (rank < score) { best = i; score = rank; }
            }
            if (best < 0 || sim.State(best) != NodeSt.Can) return bought;
            double cost = sim.TileCost(best);
            if (cost <= 0 || !sim.BuyTile(best)) throw new InvalidOperationException("Cannot purchase " + SweepSim.Nodes[best].id);
            bought.Add(SweepSim.Nodes[best].id + ":" + sim.S.lv[best]);
        }
    }

    // Resolve the same visible objects the player can shoot. Do not force a pattern result.
    internal static (double x, double y) AimAtBoss(SweepSim sim, Junk gate, double delay = .45)
    {
        var b = sim.Boss;
        if (b.phase == 2 && b.t >= delay)
        {
            if (sim.IsOuterSignature)
            {
                foreach (var h in sim.R.hazards)
                    if (h.CanAim(sim.R.t)) return (h.x, h.y);
            }
            else if (sim.SignatureActive)
            {
                foreach (var q in b.targets)
                    if (!q.done) return (q.x, q.y);
            }
            else
            {
                if (b.kind == BossPatternKind.Replica && b.replica?.body is Junk copy && !copy.dead)
                    return (copy.x, copy.y);
                foreach (var q in b.targets)
                    if (!q.done && !q.absorbed && q.junk is Junk target && !target.dead && target.fade >= .5)
                        return (target.x, target.y);
            }
        }
        return (gate.x, gate.y);
    }

    static void Fly(SweepSim sim, Random rng, bool ignoreSignatures, BossPilot pilot = null, double dt = Dt, int skipCues = 0, int holdCues = 0)
    {
        var run = sim.R;
        var auto = new SweepAutoAim();
        double x = SweepSim.EX, y = SweepSim.EY + 90, tx = x, ty = y, retarget = 0;
        sim.ManualFire = true;
        for (int tick = 0; !run.over; tick++)
        {
            if (tick >= 20000) throw new InvalidOperationException("Sortie timeout " + sim.Frontier);
            Junk gate = sim.GateJunk;
            bool manual = !sim.AutoUnlocked || gate != null;
            sim.SetAutoInput(sim.AutoUnlocked, gate != null);
            bool fire;
            if (!manual)
                fire = auto.Tick(sim, dt, ref x, ref y);
            else
            {
                if (gate != null && pilot != null)
                    (tx, ty) = pilot.Aim(sim, gate, tick);
                else if (gate != null)
                    (tx, ty) = ((ignoreSignatures && sim.SignatureActive) || sim.Boss.failures + sim.Boss.successes < skipCues) ? (gate.x, gate.y) : AimAtBoss(sim, gate);
                else if ((retarget -= dt) <= 0)
                {
                    Densest(sim, rng, ref tx, ref ty);
                    retarget = .5;
                }
                double dx = tx - x, dy = ty - y;
                double step = (gate != null && pilot != null ? pilot.Speed : 600) * (sim.ViewHalf * 100 / 540) * dt;
                double k = Math.Min(1, step / Math.Max(.001, Math.Sqrt(dx * dx + dy * dy)));
                x += dx * k;
                y += dy * k;
                fire = run.t % 3.7 >= .18;
                if (holdCues > 0 && gate != null && sim.Boss.phase == 2 &&
                    sim.Boss.failures + sim.Boss.successes < holdCues) fire = false;
            }
            if (sim.VolleyReady && (!sim.VolleyManual || manual)) sim.FireVolley();
            sim.BossPointer(x, y, manual && fire, manual && fire && !sim.MouseHeld);
            sim.MouseHeld = manual && fire;
            sim.FireHeld = fire;
            sim.Tick(dt, x, y, fire, false);
            if (gate != null && pilot != null) pilot.ActiveSeconds += dt;
            sim.Events.Clear();
        }
    }
}
