using System;
using System.IO;
using System.Linq;
using SalvageRun.Orbit.Sim;

// dotnet run --project tools/pacing -c Release -- challenge result.csv 1 8 fresh,trained,expert 0,2,4
// dotnet run --project tools/pacing -c Release -- challenge series.csv 1 8 series 0
// Compare isolated new saves, or play consecutive lives with real settlement purchases.
// Each combination uses the same starting ship, seed and skill buying algorithm.
static partial class Program
{
    // A missed cue leaves the pointer on the boss. The game still decides whether that
    // breaks the pattern. Time spent moving between actual targets is part of the fight.
    sealed class BossPilot
    {
        readonly double recognition, delay;
        readonly int sampleTicks;
        readonly Random cues;
        int serial = -1;
        bool respond;
        (double x, double y) target;
        public readonly double Speed;
        public double ActiveSeconds;

        public BossPilot(string skill, int seed)
        {
            cues = new Random(seed);
            (recognition, delay, sampleTicks, Speed) = skill switch
            {
                // Response probability, reaction delay, frames per aim sample at 60 Hz, pointer speed.
                "fresh" => (.65, .75, 9, 440),
                "learning" => (.75, .65, 8, 480),
                "trained" => (.85, .55, 6, 520),
                "expert" => (1.0, .45, 3, 600),
                _ => throw new ArgumentException("Unknown pilot " + skill)
            };
        }

        public (double x, double y) Aim(SweepSim sim, Junk gate, int tick)
        {
            if (serial != sim.Boss.serial)
            {
                serial = sim.Boss.serial;
                respond = cues.NextDouble() < recognition;
            }
            if (tick % sampleTicks == 0)
                target = respond ? AimAtBoss(sim, gate, delay) : (gate.x, gate.y);
            return target;
        }
    }

    static long GearMask(string kit)
    {
        // Lucky cat + lightning wings, then telescope + tiny rocket. No achievements.
        int[] ids = kit switch
        {
            "0" => Array.Empty<int>(), "2" => new[]{1,11}, "4" => new[]{1,11,0,5},
            _ => throw new ArgumentException("Unknown loadout " + kit)
        };
        return ids.Aggregate(0L, (mask,id) => mask | (1L << id));
    }

    static void Challenge(string[] args)
    {
        int first = int.Parse(args[2]), count = int.Parse(args[3]);
        string[] policies = args[4].Split(','), kits = args[5].Split(',');
        var profiles = args.Length > 6 ? args[6].Split(',') : Profiles;
        if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
        using var log = new StreamWriter(File.Open(args[1], FileMode.CreateNew));
        log.WriteLine("seed,profile,pilot,kit,zone,attempt,limit,hp,remaining,bossSeconds,success,failed,hits,fuelLost,run,seconds,purchased,state,life,tapes,autoZone");
        for (int n=0; n<count; n++)
        foreach (string profile in profiles)
        foreach (string plan in policies)
        foreach (string loadout in kits)
        {
            int seed = first+n;
            bool series = plan == "series";
            if (series && loadout != "0") throw new ArgumentException("Retry series must start with an empty cockpit");
            long gear=GearMask(loadout);
            var sim=new SweepSim(null,new SweepMeta{keepsakes=gear,wornKeepsakes=gear},seed);
            if (!sim.PickMain(0) || sim.WornCount != int.Parse(loadout)) throw new InvalidOperationException();
            var rng=new Random(seed*31+1);
            // "series" models three consecutive lives on one save. Earn the tapes in
            // game, shop at settlement, keep the same build preference and ship.
            for (int life=1; life <= (series ? 3 : 1); life++)
            {
                string policy = series ? (life == 1 ? "fresh" : life == 2 ? "learning" : "trained") : plan;
                int[] attempts=new int[SweepSim.GateHp.Length];
                int bought=0, autoZone=-1;
                while (!sim.M.won && !sim.S.dead)
                {
                    if (sim.S.runs >= 120) throw new InvalidOperationException("Unresolved season");
                    int zone=sim.Frontier;
                    bought+=Shop(sim,profile,out _).Count;
                    if (autoZone<0 && sim.AutoUnlocked) autoZone=zone;
                    bool boss=sim.GateUp;
                    var pilot=boss ? new BossPilot(policy,seed*1009+zone*31+attempts[zone]+(life-1)*7919) : null;
                    int limit=sim.BossAttemptRuns;
                    sim.StartRun();
                    var run=sim.R;
                    var gate=run.launchGate;
                    if (run.over || boss!=(gate!=null)) throw new InvalidOperationException("Invalid sortie");
                    Fly(sim,rng,false,pilot,1f/60);
                    if (!boss && !sim.M.won) continue;
                    if (boss) attempts[zone]++;
                    var b=sim.Boss;
                    string state=sim.M.won ? "ending" : sim.S.dead ? "loss" : gate.dead ? "clear" : "retry";
                    log.WriteLine(FormattableString.Invariant($"{seed},{profile},{policy},{sim.WornCount},{zone},{attempts[zone]},{limit},{gate?.max??0},{Math.Max(0,gate?.hp??0)},{pilot?.ActiveSeconds??0:F2},{b.successes},{b.failures},{b.hitsTaken},{run.lostToBoss:F2},{sim.S.runs},{sim.M.playSeconds:F2},{bought},{state},{life},{sim.TapeBalance},{autoZone}"));
                }
                if (!series || sim.M.won || life==3) break;
                if (!sim.TapeShopOpen) throw new InvalidOperationException("Missing settlement");
                foreach (int id in new[]{1,11,0,5})
                {
                    if (sim.OwnsKeepsake(id)) continue;
                    if (sim.TapeBalance < SweepSim.Keepsakes[id].price) break;
                    if (!sim.BuyKeepsake(id)) throw new InvalidOperationException("Invalid settlement purchase");
                }
                sim.NextClone();
                if (!sim.PickMain(0)) throw new InvalidOperationException("Missing ship on retry");
            }
            log.Flush();
        }
    }
}
