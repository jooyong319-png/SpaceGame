using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SalvageRun.Orbit;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Tests
{
    public class PlanetSkillLayoutTests
    {
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void RuntimeUsesPrecomputedLayoutAndReusesIt(int ship)
        {
            var sim = new SweepSim(new SweepState { main = ship }, new SweepMeta(), 3);
            var map = PlanetSkillLayout.ForShip(sim);
            Assert.That(map.LoadedFromBake, Is.True, "Runtime must not optimize the graph on first entry");
            Assert.That(PlanetSkillLayout.ForShip(sim), Is.SameAs(map));
            foreach(var n in map.stages)
                Assert.That(map.RouteStage(n, map.byStat[n.stat].previous).Length, Is.GreaterThan(0));
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void FocusedTreeCannotBeDraggedOrZoomedBehindChatRail(int ship)
        {
            var map = new PlanetSkillLayout(new SweepSim(new SweepState { main = ship }, new SweepMeta(), 3));
            foreach (float width in new[] { 580f, 720f }) for (int zone = 0; zone < 12; zone++)
            foreach (float x in new[] { -1800f, 0f, 1800f }) foreach (float y in new[] { -1600f, 0f, 1600f })
            {
                var size = new Vector2(width, 437); float zoom = 1.5f;
                Vector2 offset = PlanetSkillLayout.ConstrainFocus(map.ZoneBounds(zone), size, ref zoom, new Vector2(x, y));
                foreach (var node in map.stages) if (node.zone == zone)
                {
                    var center = size / 2 + node.position * zoom + offset;
                    Assert.That(center.x, Is.InRange(37.9f, width - 37.9f));
                    Assert.That(center.y, Is.InRange(37.9f, size.y - 37.9f));
                }
                var again = PlanetSkillLayout.ConstrainFocus(map.ZoneBounds(zone), size, ref zoom, offset);
                Assert.That(Vector2.Distance(again, offset), Is.LessThan(.01f), "A settled view must not drift on purchase/repaint");
            }
        }
        [Test]
        public void RevealCanReverseAndReducedMotionSettlesImmediately()
        {
            var motion = new PlanetTreeMotion(); motion.Set(1, 0, false);
            Assert.That(motion.Value(0, 0), Is.EqualTo(0));
            float midway = motion.Value(0, .11f); Assert.That(midway, Is.InRange(.49f, .51f));
            motion.Set(0, .11f, false); Assert.That(motion.Value(0, .11f), Is.EqualTo(midway));
            Assert.That(motion.Value(0, .26f), Is.EqualTo(0));
            motion.Set(2, .3f, true); Assert.That(motion.Value(1, .3f), Is.EqualTo(1));
        }
        [Test]
        public void ReplacementWaitsForOldTreeToClose()
        {
            var motion = new PlanetTreeMotion(); motion.Set(1, 0, true); motion.Set(2, 1, false);
            Assert.That(motion.Value(0, 1.07f), Is.GreaterThan(0));
            Assert.That(motion.Value(1, 1.07f), Is.EqualTo(0));
            Assert.That(motion.Value(0, 1.15f), Is.EqualTo(0));
            Assert.That(motion.Value(1, 1.37f), Is.EqualTo(1));
            motion.Set(6, 2, false); Assert.That(motion.Value(1, 2), Is.EqualTo(1), "Nonconflicting tree moved");
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void WiresAvoidOtherSkillBodiesAndLabels(int ship)
        {
            var sim = new SweepSim(new SweepState { main = ship }, new SweepMeta(), 3); var map = new PlanetSkillLayout(sim);
            foreach (var n in map.stages)
            {
                var route = map.RouteStage(n, map.byStat[n.stat].previous);
                for (int r = 1; r < route.Length; r++)
                {
                    int steps = Mathf.CeilToInt(Vector2.Distance(route[r - 1], route[r]));
                    for (int s = 0; s <= steps; s++)
                    {
                        Vector2 p = Vector2.Lerp(route[r - 1], route[r], steps == 0 ? 0 : s / (float)steps);
                        foreach (var other in map.stages)
                        {
                            if (other.zone != n.zone || other == n || n.stage > 1 && other.key == n.key - 1 || n.stage == 1 && other.stat == map.byStat[n.stat].previous && other.stage == 1) continue;
                            Vector2 d = p - other.position;
                            Assert.That((PlanetSkillLayout.Representative(other) && (Mathf.Abs(d.x) < 26 && Mathf.Abs(d.y) < 12 || Mathf.Abs(d.x) < 2 && d.y > -24 && d.y < -16)) || (Mathf.Abs(d.x) < 16 && Mathf.Abs(d.y) < 16) || (PlanetSkillLayout.StageCount(other.stat) > 1 && Mathf.Abs(d.x) < 12 && d.y > 14 && d.y < 29), Is.False, SweepSim.Nodes[n.stat].id + " crosses " + SweepSim.Nodes[other.stat].id);
                        }
                    }
                }
            }
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void EveryEligibleSkillHasAUniqueCompactTarget(int ship)
        {
            var sim = new SweepSim(new SweepState { main = ship }, new SweepMeta(), 3);
            var map = new PlanetSkillLayout(sim); var ids = new HashSet<int>();
            foreach (var n in map.nodes)
            {
                Assert.That(ids.Add(n.stat), Is.True, "Duplicate skill");
                Assert.That(sim.OtherShipNode(n.stat), Is.False);
                Assert.That(n.position.magnitude, Is.GreaterThanOrEqualTo(82), "Ship obstructed");
            }
            for (int i = 0; i < SweepSim.NodeCount; i++)
                if (!SweepSim.Retired(i) && !sim.OtherShipNode(i) && !SweepSim.Nodes[i].id.StartsWith("p_")) Assert.That(ids.Contains(i), Is.True, SweepSim.Nodes[i].id);
            for (int z = 0; z < 12; z++)
                for (int a = 0; a < map.zones[z].Count; a++) for (int b = a + 1; b < map.zones[z].Count; b++)
                {
                    Vector2 d = map.FirstAtZone(map.zones[z][a], z).position - map.FirstAtZone(map.zones[z][b], z).position;
                    Assert.That(Mathf.Abs(d.x) >= 56 || Mathf.Abs(d.y) >= 56, Is.True, "Overlapping click targets");
                }
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void StagesAreCompleteCompactAndKeepExistingPurchaseRules(int ship)
        {
            var sim = new SweepSim(new SweepState { main = ship, cash = 1e25 }, new SweepMeta(), 3);
            var map = new PlanetSkillLayout(sim);
            foreach (var n in map.stages)
            {
                if (n.stage > 1 && map.byStage[n.key - 1].zone == n.zone) Assert.That(Vector2.Distance(n.position, map.byStage[n.key - 1].position), Is.EqualTo(42));
                foreach (var other in map.stages)
                    if (other.zone == n.zone && other.key != n.key)
                    {
                        Vector2 d = n.position - other.position;
                        Assert.That(Mathf.Abs(d.x) >= 42 || Mathf.Abs(d.y) >= 42, Is.True, "Stage targets overlap");
                    }
                sim.S.lv[n.stat] = n.from;
                Assert.That(map.IsNext(sim, n), Is.True);
                Assert.That(n.level, Is.EqualTo(sim.PurchaseLevel(n.stat)));
                Assert.That(sim.StageCost(n.stat, n.from, n.level), Is.EqualTo(sim.TileCost(n.stat)));
                sim.S.lv[n.stat] = n.level;
                Assert.That(map.IsNext(sim, n), Is.False, "Completed target can buy again");
                if (n.stage > 1) { sim.S.lv[n.stat] = 0; Assert.That(map.IsNext(sim, n), Is.False, "Future target can skip stages"); }
                sim.S.lv[n.stat] = 0;
            }
            foreach (var n in map.nodes)
                Assert.That(map.byStage[n.stat * 32 + PlanetSkillLayout.StageCount(n.stat) - 1].level, Is.EqualTo(SweepSim.Nodes[n.stat].max));
        }
        [Test]
        public void OrbitExpansionIsDistributedAndRequiresDestinationDiscovery()
        {
            var sim = new SweepSim(new SweepState { main = 0, cash = 1e12 }, new SweepMeta(), 3);
            int wide = System.Array.FindIndex(SweepSim.Nodes, n => n.id == "o_wide");
            for (int i = 0; i < SweepSim.NodeCount; i++) if (SweepSim.Zone[i] == 0 && !SweepSim.Retired(i) && !sim.OtherShipNode(i)) sim.S.lv[i] = SweepSim.Nodes[i].max;
            var map = new PlanetSkillLayout(sim);
            var expected = new[] { 0, 0, 1, 1, 1, 3, 3, 3, 3, 6, 6, 6, 6, 6, 9, 9, 9, 9, 9, 9 };
            for (int stage = 1; stage <= 20; stage++)
            {
                var n = map.byStage[wide * 32 + stage - 1]; Assert.That(n.zone, Is.EqualTo(expected[stage - 1]));
                sim.S.lv[wide] = stage - 1; sim.S.planets = 0;
                for (int z = 0; z < n.zone; z++) sim.S.planets |= 1 << SweepSim.OrbitOrder[z];
                if (n.zone > 0) { Assert.That(sim.State(wide), Is.EqualTo(NodeSt.Locked)); Assert.That(sim.BuyTile(wide), Is.False); }
                sim.S.planets |= 1 << SweepSim.OrbitOrder[n.zone];
                double cash = sim.S.cash, cost = sim.TileCost(wide), width = sim.Widen;
                Assert.That(sim.BuyTile(wide), Is.True, "Stage " + stage);
                Assert.That(sim.S.lv[wide], Is.EqualTo(stage));
                Assert.That(sim.S.cash, Is.EqualTo(cash - cost));
                Assert.That(sim.Widen - width, Is.EqualTo(SweepSim.WideStep).Within(1e-9));
                if (stage > 1 && expected[stage - 2] != n.zone)
                    Assert.That(map.RouteStage(n, -1)[0], Is.EqualTo(map.planets[n.zone]), "Long interplanetary wire");
            }
            sim.S.planets = 1; Assert.That(sim.State(wide), Is.EqualTo(NodeSt.Max), "Legacy completion lost");
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void SkillsSurroundTheirPlanetAndLeaveTheCentralReserveClear(int ship)
        {
            var sim = new SweepSim(new SweepState { main = ship }, new SweepMeta(), 3);
            var map = new PlanetSkillLayout(sim);
            for (int zone = 0; zone < 12; zone++)
            {
                bool left = false, right = false, above = false, below = false;
                foreach (var n in map.stages) if (n.zone == zone)
                {
                    Vector2 offset = n.position - map.planets[zone];
                    Assert.That(n.position.magnitude, Is.GreaterThanOrEqualTo(PlanetSkillLayout.CentralReserve));
                    Assert.That(offset.magnitude, Is.InRange(76f, 238f));
                    left |= offset.x < -30; right |= offset.x > 30; above |= offset.y < -30; below |= offset.y > 30;
                    var route = map.RouteStage(n, map.byStat[n.stat].previous);
                    foreach (var point in route) Assert.That(point.magnitude, Is.GreaterThanOrEqualTo(PlanetSkillLayout.CentralReserve - 20));
                }
                Assert.That(left && right && above && below, Is.True, "One-sided planet " + zone);
            }
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void DependencyGroupingShortensActualRoutesWithoutWideningSlots(int ship)
        {
            var sim = new SweepSim(new SweepState { main = ship }, new SweepMeta(), 3);
            var before = new PlanetSkillLayout(sim, false); var after = new PlanetSkillLayout(sim);
            float oldLength = 0, newLength = 0;
            for (int zone = 0; zone < 12; zone++)
            {
                Assert.That(after.WireLength(zone), Is.LessThanOrEqualTo(before.WireLength(zone) + .01f));
                oldLength += before.WireLength(zone); newLength += after.WireLength(zone);
                var footprint = new HashSet<Vector2>(); foreach (var n in before.stages) if (n.zone == zone) footprint.Add(n.position);
                foreach (var n in after.stages) if (n.zone == zone) Assert.That(footprint.Contains(n.position), Is.True, "Expanded the footprint");
            }
            Assert.That(newLength, Is.LessThan(oldLength * .95f), "Grouping should meaningfully shorten wiring");
            TestContext.WriteLine("Ship " + ship + ": " + oldLength + " -> " + newLength);
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void PowerPreviewUsesTheSameMultipliersAsCombat(int ship)
        {
            var sim = new SweepSim(new SweepState { main = ship }, new SweepMeta(), 3);
            int stat = System.Array.FindIndex(SweepSim.Nodes, n => n.id == "c_pow");
            double original = sim.DmgMul;
            var expected = new[] { 1.0, 1.5, 2.0, 2.6 };
            for (int level = 0; level <= 3; level++)
            {
                sim.S.lv[stat] = level;
                Assert.That(sim.DmgMul / original, Is.EqualTo(expected[level]).Within(1e-9));
                Assert.That(SweepSim.PowerUpgradeAt(level), Is.EqualTo(sim.DmgMul / original).Within(1e-9));
            }
            Assert.That(sim.SkillReadout("c_pow", 3), Does.Contain("2"));
            Assert.That(sim.NodeDesc(stat), Is.Not.Empty);
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void SatelliteWingsRemainClickableWithoutOverlappingModuleTargets(int ship)
        {
            var sim = new SweepSim(new SweepState { main = ship }, new SweepMeta(), 3); var map = new PlanetSkillLayout(sim);
            foreach (var n in map.stages)
            {
                float half = PlanetSkillLayout.HitSize(n) / 2;
                if (PlanetSkillLayout.Representative(n)) Assert.That(half, Is.GreaterThanOrEqualTo(26));
                foreach (var other in map.stages)
                {
                    if (other.key <= n.key || other.zone != n.zone && map.conflicts[n.zone, other.zone]) continue;
                    Vector2 d = n.position - other.position; float separation = half + PlanetSkillLayout.HitSize(other) / 2;
                    Assert.That(Mathf.Abs(d.x) >= separation || Mathf.Abs(d.y) >= separation, Is.True, "Ambiguous satellite click target");
                }
                if (n.stage > 1 && map.byStage[n.key - 1].zone == n.zone)
                    Assert.That(Vector2.Distance(n.position, map.byStage[n.key - 1].position), Is.EqualTo(42), "Widened module spacing");
            }
        }
        [Test]
        public void ProgressAndForkChoicesDoNotRearrangeTheMap()
        {
            var sim = new SweepSim(new SweepState { main = 0 }, new SweepMeta(), 3);
            var before = new PlanetSkillLayout(sim);
            sim.S.cash = 1e25; sim.S.planets = (1 << 12) - 1;
            for (int i = 0; i < SweepSim.NodeCount; i++) if (sim.ForkOf(i) < 0 || sim.SideOf(i) == 0) sim.S.lv[i] = SweepSim.Nodes[i].max;
            var after = new PlanetSkillLayout(sim);
            foreach (var n in before.nodes) Assert.That(after.byStat[n.stat].position, Is.EqualTo(n.position), SweepSim.Nodes[n.stat].id);
            for (int z = 0; z < 12; z++) Assert.That(after.planets[z], Is.EqualTo(before.planets[z]));
        }
        [Test]
        public void DisjointTreesCanCoexistWithoutTargetOrShipOverlap()
        {
            var sim = new SweepSim(new SweepState { main = 0 }, new SweepMeta(), 3); var map = new PlanetSkillLayout(sim);
            int clearPairs = 0, collisions = 0;
            for (int a = 0; a < 12; a++) for (int b = a + 1; b < 12; b++)
            {
                Assert.That(map.conflicts[a, b], Is.EqualTo(map.conflicts[b, a]));
                if (map.conflicts[a, b]) { collisions++; continue; }
                clearPairs++;
                foreach (int x in map.zones[a]) foreach (int y in map.zones[b])
                {
                    Vector2 d = map.FirstAtZone(x, a).position - map.FirstAtZone(y, b).position;
                    Assert.That(Mathf.Abs(d.x) >= 54 || Mathf.Abs(d.y) >= 54, Is.True);
                }
            }
            Assert.That(clearPairs, Is.GreaterThan(0)); Assert.That(collisions, Is.GreaterThan(0));
        }
    }
}
