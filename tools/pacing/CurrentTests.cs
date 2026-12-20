using System;
using System.Linq;
using System.IO;
using SalvageRun.Orbit.Sim;

static partial class Tests
{
    static SweepSim AtZone(int zone, int wait, int ship = 0)
    {
        int mask = SweepSim.OrbitOrder.Take(zone + 1).Aggregate(0, (m, id) => m | (1 << id));
        return new SweepSim(new SweepState {
            planets = mask, orbit = SweepSim.OrbitOrder[zone], main = ship, gateWait = wait, gateRuns = 2
        }, new SweepMeta { bestZone = zone }, 1215 + zone);
    }

    static void LockedOrbit()
    {
        for (int z = 1; z < SweepSim.OrbitOrder.Length; z++)
        {
            int destination = SweepSim.OrbitOrder[z];
            var sim = AtZone(z, 1);
            sim.SetOrbit(0);
            sim.StartRun();
            if (sim.R.launchOrbit != 0 || sim.R.launchGate != null) Fail($"준비 출동 항로 {z}");
            EndRunNow(sim);
            if (!sim.GateUp || sim.S.orbit != destination || sim.CompletedRun.launchOrbit != 0 || sim.S.gateRuns != 2)
                Fail($"준비 정산과 도전 전환 {z}");
            foreach (int prev in SweepSim.OrbitOrder.Take(z))
            {
                sim.SetOrbit(prev);
                if (sim.S.orbit != destination) Fail($"도전 중 항로 이탈 {z} → {prev}");
            }
            sim.S.orbit = 0; // Older saves can be on a previous planet at the deadline.
            sim = new SweepSim(sim.S, sim.M, z);
            if (sim.S.orbit != destination) Fail($"이전 저장 복구 {z}");
            sim.S.orbit = 0; // A caller bypassed the UI.
            sim.StartRun();
            if (sim.R.launchOrbit != destination || sim.R.launchGate == null) Fail($"보스 없는 출동 {z}");
            EndRunNow(sim);
            if (sim.S.dead || sim.S.gateRuns != 1) Fail($"첫 도전 차감 {z}");
            sim.StartRun();
            sim.R.launchGate = null; // Defensive case: an unspawned boss cannot consume the last try.
            EndRunNow(sim);
            if (sim.S.dead || sim.S.gateRuns != 1) Fail($"보스 없이 마지막 기회 소진 {z}");
            sim.StartRun();
            EndRunNow(sim);
            if (!sim.S.dead) Fail($"실제 마지막 도전 실패 {z}");
        }

        var extra = AtZone(4, 0);
        extra.S.lv[Ix("boss_runs")] = 1;
        extra.S.gateRuns = extra.BossAttemptRuns;
        for (int left = 3; left > 0; left--)
        {
            extra.SetOrbit(0);
            extra.StartRun();
            if (extra.R.launchOrbit != SweepSim.OrbitOrder[4] || extra.R.launchGate == null)
                Fail("추가 도전에서 항로 이탈");
            EndRunNow(extra);
            if (extra.S.gateRuns != left - 1 || extra.S.dead != (left == 1))
                Fail("추가 도전 차감 " + left);
        }

        var last = AtZone(11, 0);
        last.StartRun();
        if (!last.DebugBreakGate()) Fail("성간 관문 격파");
        EndRunNow(last);
        last.SetOrbit(0);
        last.StartRun();
        if (!last.R.clean || last.R.launchOrbit != last.MaxOrbit || last.R.launchGate != null) Fail("청소 출동 항로");
        EndRunNow(last);
        last.EnterEndless();
        last.SetOrbit(0);
        last.SetEndlessLook(0);
        last.StartRun();
        if (last.GateUp || last.R.launchGate != null || last.R.launchOrbit != SweepSim.Mobius ||
            last.DisplayOrbit != 0 || last.Rank != 11) Fail("무한 궤도 외형과 실제 출동지 분리");
    }

    static void EnglishTooltips()
    {
        bool original = Loc.En;
        var rows = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "loc_en.txt"));
        Loc.Source = () => rows;
        Loc.Reset();
        Loc.En = false;
        Loc.Track(typeof(SweepSim), typeof(Parts));
        var keys = new System.Collections.Generic.HashSet<(int, int)>();
        bool Korean(string text) => text != null && text.Any(c => c >= '가' && c <= '힣');
        try
        {
            Loc.SetLang(true);
            CheckCircuit((sim, stat, level) =>
            {
                string id = SweepSim.Nodes[stat].id;
                keys.Add((stat, level));
                string name = sim.NodeName(stat), desc = sim.SkillStageDescription(stat, level);
                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(desc) ||
                    Korean(name) || Korean(desc) || Korean(sim.SkillReadout(id, level)))
                    Fail($"Untranslated stage {id} {level} ship {sim.Ship} / {name} / {desc}");
            });
            foreach (int zone in SweepSim.OrbitOrder.Skip(1))
            {
                int type = SweepSim.TraitOf(zone);
                if (Korean(SweepSim.TraitLabel(type)) || Korean(SweepSim.TraitDesc[type]))
                    Fail("Untranslated trait " + type);
            }
            Loc.SetLang(false);
            var pilot = AtZone(11, 1);
            if (pilot.NodeName(Ix("prep_runs")) != "준비 출동 추가") Fail("KO restore");
            Loc.SetLang(true);
            if (Korean(pilot.NodeName(Ix("prep_runs")))) Fail("EN restore");
            Console.WriteLine($"   중복 제외 {keys.Count}단계 · 함선 3종 양쪽 갈래 · 언어 재전환");
        }
        finally { Loc.SetLang(original); }
    }

    static void Circuit() => CheckCircuit(null);
    static void CheckCircuit(Action<SweepSim,int,int> inspect)
    {
        int[] expected = { 159, 164, 165 };
        for (int ship = 0; ship < expected.Length; ship++)
        for (int branch = 0; branch < 2; branch++)
        {
            var sim = AtZone(11, 1, ship);
            sim.S.cash = 1e15;
            int count = 0;
            void Buy(int i)
            {
                double price = sim.TileCost(i), cash = sim.S.cash;
                int level = sim.S.lv[i];
                if (price <= 0 || !sim.BuyTile(i) || sim.S.lv[i] <= level || cash - sim.S.cash != price)
                    throw new InvalidOperationException($"구매 실패 {ship}/{branch} {SweepSim.Nodes[i].id} Lv{level}");
                inspect?.Invoke(sim, i, sim.S.lv[i]);
                count++;
            }
            foreach (string id in SweepSim.CommonSkills)
            {
                if (id == "fm_a" && ship != SweepSim.MissileShip) continue;
                int i = Ix(id);
                while (sim.State(i) == NodeSt.Can) Buy(i);
            }
            double commonCash = sim.S.cash;
            for (int route = 0; route < SweepSim.SkillRoutes.Length; route++)
            {
                var steps = sim.RouteSteps(route);
                if (steps.Count > 1 && sim.BuyTile(steps[^1].stat)) Fail("선행 없이 끝 칸 구매 " + route);
                foreach (var step in steps)
                {
                    int slot = SweepSim.RouteBranchSlot(step.stat);
                    if (slot >= 0 && SweepSim.ExclusiveRouteBranches(route) && slot / (SweepSim.RouteBranches[route].Length / 2) != branch) continue;
                    Buy(step.stat);
                }
                foreach (var step in steps)
                    if (sim.BuyTile(step.stat)) Fail("갈래 또는 한도 초과 " + route);
            }
            if (sim.Lv("o_density") != 3 || sim.JunkTarget != 320)
                Fail($"잔해 밀집 {ship}/{branch} {sim.JunkTarget}");
            if (count != expected[ship] || sim.PreparationRuns != 5 || sim.BossAttemptRuns != 3)
                Fail($"구매 수·출동 한도 {ship}/{branch} {count}");
            sim = new SweepSim(sim.S, sim.M, 80);
            for (int r = 0; r < SweepSim.SkillRoutes.Length; r++)
            {
                double cash = sim.S.cash, refund = sim.RouteRefund(r);
                if (refund <= 0 || !sim.ResetSkillRoute(r) || sim.S.cash != cash + refund || sim.ResetSkillRoute(r))
                    Fail($"루트 환불 {ship}/{branch}/{r}");
            }
            if (sim.S.cash != commonCash || !sim.AutoUnlocked) Fail("공통 강화·원금 보존 " + ship);
        }
    }

    static void Discovery()
    {
        int[] zones = { 2, 3, 4, 1, 7, 8, 4, 5, 6, 3, 3, 5, 5 };
        if (zones.Length != SweepSim.SkillRoutes.Length) Fail("연구 루트 수");
        for (int z = 0; z < SweepSim.OrbitOrder.Length; z++)
        {
            var sim = AtZone(z, 3);
            sim.S.cash = 1e12;
            for (int r = 0; r < zones.Length; r++)
            {
                int first = sim.RouteSteps(r)[0].stat;
                if (sim.ResearchVisible(r) != (z >= zones[r]) || (z < zones[r] && sim.BuyTile(first)))
                    Fail($"구역별 공개 {z}/{r}");
            }
            for (int i = 0; i < SweepSim.NodeCount; i++)
                if (SweepSim.Retired(i) && sim.BuyTile(i)) Fail("폐기된 칸 구매 " + i);
            if (sim.BuyTile(Ix("auto_speed"))) Fail("AUTO 없이 추적 가속");
            int pilot = Ix("auto_pilot");
            if (sim.TileCost(pilot) != 900000 || sim.BuyTile(pilot) != (z >= 4) || sim.AutoUnlocked != (z >= 4))
                Fail("AUTO 가격·구역 " + z);
            if (sim.BuyTile(Ix("auto_scan"))) Fail("선행 없이 고속 탐색");
            if (sim.BuyTile(Ix("auto_speed")) != (z >= 5) || sim.BuyTile(Ix("auto_scan")) != (z >= 5))
                Fail("AUTO 강화 공개 " + z);
            foreach (string id in new[] { "auto_cluster", "auto_value", "auto_boss", "auto_volley", "auto_fuel", "auto_hazard" })
                if (sim.BuyTile(Ix(id)) != (z >= (id == "auto_hazard" ? 7 : 6))) Fail($"AUTO 강화 공개 {id}/{z}");
        }
    }

    static void Traits()
    {
        for (int z = 0; z < SweepSim.OrbitOrder.Length; z++)
        {
            var sim = AtZone(z, 1);
            sim.StartRun();
            var run = sim.R;
            run.fuel = run.max = 60;
            bool special = false;
            double weatherLoss = 0;
            for (int i = 0; i < 600; i++)
            {
                sim.Tick(.05, 480, 270, false, false);
                special |= sim.SpotOn || run.junk.Any(j => j.sig > 0 && j.sig == sim.Trait);
                foreach (var ev in sim.Events)
                    if (ev.kind == SwEv.Weather && ev.v < 0) weatherLoss -= ev.v;
                if (Math.Abs(run.lostToHazards - weatherLoss) > 1e-6)
                    Fail("일반 출동 환경 피해 불일치 " + z);
                if (run.hazards.Count != 0 || run.lostToBoss > 0 || sim.Boss.hitsTaken != 0 || sim.SignatureActive)
                {
                    Fail("일반 출동에 보스 공격 " + z);
                    break;
                }
                sim.Events.Clear();
            }
            if (special != (z >= 1 && z <= 6)) Fail("일반 특성 " + z);
        }
    }

    static void Counters()
    {
        double[] hitFraction = { .10, 0, .10, .10, .10, .10, .10, .15, .165, .18, .195, .21 };
        for (int z = 0; z < SweepSim.OrbitOrder.Length; z++)
        foreach (bool unattended in new[] { false, true })
        {
            var sim = AtZone(z, 0);
            sim.ManualFire = true;
            sim.StartRun();
            sim.R.ev1T = sim.R.ev2T = -1;
            sim.R.fuel = sim.R.max = 70;
            var b = sim.Boss;
            for (int i = 0; i < 360 && b.phase != 2; i++) sim.Tick(1.0 / 60, 480, 270, true, false);
            if (b.phase != 2 || b.kind != SweepSim.SignatureFor(z)) { Fail("첫 고유 패턴 " + z); continue; }
            if (sim.WeakVisible || sim.WeakOpen || sim.WeakDamageK != 1) Fail("폐기된 약점 규칙 " + z);
            sim.AutoControlling = unattended;
            for (int i = 0; i < 620 && (b.phase == 2 || unattended && b.phase != 0); i++)
            {
                bool fire = b.phase == 2 && b.t >= .48;
                var (x, y) = fire ? Program.AimAtBoss(sim, sim.GateJunk) : (480d, 270d);
                sim.BossPointer(x, y, fire, fire && !sim.FireHeld);
                sim.MouseHeld = sim.FireHeld = fire;
                sim.Tick(1.0 / 60, x, y, true, false);
            }
            if (!unattended)
            {
                if (!sim.BossStunned || b.hitsTaken != 0 || sim.R.lostToBoss != 0) Fail("수동 저지 " + z);
            }
            else if (b.failures != 1 || sim.BossStunned || b.hitsTaken != (z == 1 ? 0 : 1) ||
                     Math.Abs(sim.R.lostToBoss - 70 * hitFraction[z]) > .00001 ||
                     z == 1 && b.shield != Math.Ceiling(sim.GateJunk.max * .12)) Fail("무인 저지·피해 " + z);
        }
    }

    static void UpgradeSaves()
    {
        int[] sizes = { 130, 145, 166, 190, 194, 194, 221, 247, 272, 273, 283, 285, 286, 309, 329, 331, 339 };
        // v45 has two valid layouts, before and after the two Moon stats.
        var versions = sizes.Select((length, i) => (version: 35 + i, length)).Append((45, 285));
        foreach (var (version, length) in versions)
        {
            var state = new SweepState { main = 0, version = version, lv = new int[length] };
            var meta = new SweepMeta();
            state.lv[Ix("c_pow")] = 1;
            if (version == 50) state.lv[Ix("auto_pilot")] = 1;
            SweepSaveValidation.Validate(state, meta);
            var sim = new SweepSim(state, meta, 8);
            SweepSaveValidation.Validate(sim.S, sim.M);
            if (sim.S.version != SweepState.CurrentVersion || sim.S.lv.Length != SweepSim.NodeCount || sim.Lv("c_pow") != 1 ||
                sim.S.skillPaid.Length != SweepSim.NodeCount || sim.S.skillLedgerVersion != 1) Fail("저장 확장 " + version);
            if (version == 50)
            {
                foreach (string id in new[] { "auto_speed", "auto_scan", "auto_cluster", "auto_boss", "auto_volley" })
                    if (sim.Lv(id) != 1) Fail("기존 AUTO 호환 " + id);
                foreach (string id in new[] { "auto_value", "auto_fuel", "auto_hazard" })
                    if (sim.Lv(id) != 0) Fail("신규 AUTO 무상 지급 " + id);
            }
        }
    }
}
