using System;
using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // Fixed logical coordinates: purchases, discoveries and fork choices never move nodes.
    public sealed class PlanetSkillLayout
    {
        public sealed class Node { public int stat, zone, stage = 1, from, level, previous = -1; public int key => stat * 32 + stage - 1; public Vector2 position; }
        public const float CentralReserve = 140;
        public readonly List<Node> nodes = new List<Node>();
        public readonly List<Node> stages = new List<Node>();
        public readonly Dictionary<int, Node> byStage = new Dictionary<int, Node>();
        public readonly Vector2[] planets = new Vector2[12];
        public readonly List<int>[] zones = new List<int>[12];
        public readonly Dictionary<int, Node> byStat = new Dictionary<int, Node>();
        public readonly bool[,] conflicts = new bool[12, 12];
        public Rect ZoneBounds(int zone)
        {
            Vector2 low = planets[zone], high = low;
            foreach (var n in stages) if (n.zone == zone) { low = Vector2.Min(low, n.position); high = Vector2.Max(high, n.position); }
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }
        // A focused tree is a readable panel, not an unrestricted canvas. The overview remains freely pannable.
        public static Vector2 ConstrainFocus(Rect bounds, Vector2 size, ref float zoom, Vector2 offset)
        {
            const float margin = 38;
            zoom = Mathf.Min(zoom, (size.x - margin * 2) / Mathf.Max(1, bounds.width), (size.y - margin * 2) / Mathf.Max(1, bounds.height));
            float minX = -size.x / 2 + margin - bounds.xMin * zoom, maxX = size.x / 2 - margin - bounds.xMax * zoom;
            float minY = -size.y / 2 + margin - bounds.yMin * zoom, maxY = size.y / 2 - margin - bounds.yMax * zoom;
            return new Vector2(Mathf.Clamp(offset.x, minX, Mathf.Max(minX, maxX)), Mathf.Clamp(offset.y, minY, Mathf.Max(minY, maxY)));
        }
        readonly Dictionary<long, Vector2[]> routes = new Dictionary<long, Vector2[]>();
        public PlanetSkillLayout(SweepSim sim, bool groupDependencies = true)
        {
            for (int z = 0; z < 12; z++)
            {
                float angle = (-90 + z * 30) * Mathf.Deg2Rad;
                planets[z] = new Vector2(Mathf.Cos(angle) * 560, Mathf.Sin(angle) * 350);
                zones[z] = new List<int>();
            }
            for (int i = 0; i < SweepSim.NodeCount; i++)
                if (!SweepSim.Retired(i) && !sim.OtherShipNode(i) && !SweepSim.Nodes[i].id.StartsWith("p_"))
                {
                    for (int stage = 1; stage <= StageCount(i); stage++)
                    {
                        int z = StageZone(i, stage);
                        if (!zones[z].Contains(i)) zones[z].Add(i);
                    }
                }
            for (int z = 0; z < 12; z++)
            {
                var ordered = new List<int>(zones[z]);
                ordered.Sort((a, b) => StageCountAt(a, z) != StageCountAt(b, z) ? StageCountAt(b, z).CompareTo(StageCountAt(a, z)) : a.CompareTo(b));
                var occupied = new List<Vector2>();
                foreach (int i in ordered)
                {
                    int firstStage = 1; while (StageZone(i, firstStage) != z) firstStage++;
                    int count = StageCountAt(i, z), columns = Mathf.Min(count, 5);
                    var shape = new List<Vector2>();
                    for (int k = 0; k < count; k++)
                    {
                        int row = k / columns, col = k % columns;
                        if ((row & 1) != 0) col = columns - 1 - col;
                        shape.Add(new Vector2(col * 42, row * 42));
                    }
                    float best = float.MaxValue; Vector2 origin = Vector2.zero;
                    for (int y = Mathf.CeilToInt((planets[z].y - 238) / 14) * 14; y <= planets[z].y + 238; y += 14)
                    for (int x = Mathf.CeilToInt((planets[z].x - 238) / 14) * 14; x <= planets[z].x + 238; x += 14)
                    {
                        var candidate = new Vector2(x, y); bool clear = true; float score = 0;
                        foreach (var offset in shape)
                        {
                            Vector2 p = candidate + offset;
                            if (p.magnitude < CentralReserve || Vector2.Distance(p, planets[z]) > 238) { clear = false; break; }
                            foreach (var hub in planets) if (Vector2.Distance(p, hub) < 76) { clear = false; break; }
                            if (!clear) break;
                            foreach (var other in occupied) if (Mathf.Abs(p.x - other.x) < 56 && Mathf.Abs(p.y - other.y) < 56) { clear = false; break; }
                            if (!clear) break;
                            score += Vector2.Distance(p, planets[z]);
                        }
                        if (clear && score < best) { best = score; origin = candidate; }
                    }
                    if (best == float.MaxValue) throw new InvalidOperationException("Cannot pack stages: " + SweepSim.Nodes[i].id);
                    for (int k = 0; k < count; k++)
                    {
                        var n = new Node { stat = i, zone = z, stage = firstStage + k, from = firstStage + k == 1 ? 0 : StageLevel(i, firstStage + k - 1), level = StageLevel(i, firstStage + k), position = origin + shape[k] };
                        stages.Add(n); byStage.Add(n.key, n); occupied.Add(n.position);
                        if (n.stage == 1) { nodes.Add(n); byStat.Add(i, n); }
                    }
                }
            }
            var baseline = new SweepSim(new SweepState { main = sim.Ship }, new SweepMeta(), 3);
            foreach (var n in nodes)
            {
                int parent = baseline.ChainParentIndex(n.stat);
                n.previous = parent >= 0 && byStat.TryGetValue(parent, out var p) && p.zone == n.zone ? parent : -1;

            }
            if (groupDependencies) OptimizeFamilies();
            for (int a = 0; a < 12; a++) for (int b = a + 1; b < 12; b++) conflicts[a, b] = conflicts[b, a] = Overlaps(a, b);
        }
        // Exchange whole footprints, never widen gaps or move nodes after purchasing.
        void OptimizeFamilies()
        {
            for (int zone = 0; zone < 12; zone++)
            {
                var groups = new List<List<Node>>();
                foreach (int stat in zones[zone]) { var group = new List<Node>(); foreach (var n in stages) if (n.zone == zone && n.stat == stat) group.Add(n); groups.Add(group); }
                var original = new Dictionary<int, Vector2>(); foreach (var group in groups) foreach (var n in group) original[n.key] = n.position;
                float before = WireLength(zone); routes.Clear();
                float Score()
                {
                    float score = 0;
                    foreach (var group in groups)
                    {
                        Node n = group[0], parent = StageParent(n, byStat[n.stat].previous);
                        Vector2 start = parent == null ? planets[zone] : parent.position;
                        score += Vector2.Distance(start, n.position) * (parent == null ? .45f : 1f);
                        foreach (var other in groups) foreach (var obstacle in other)
                            if (obstacle != n && obstacle != parent && DistanceToLine(obstacle.position, start, n.position) < 24) score += 42;
                    }
                    return score;
                }
                void Swap(List<Node> a, List<Node> b) { for (int k = 0; k < a.Count; k++) { var p = a[k].position; a[k].position = b[k].position; b[k].position = p; } }
                void Reverse(List<Node> group) { for (int a = 0, b = group.Count - 1; a < b; a++, b--) { var p = group[a].position; group[a].position = group[b].position; group[b].position = p; } }
                float best = Score();
                for (int pass = 0; pass < 8; pass++)
                {
                    bool changed = false;
                    foreach (var group in groups) if (group.Count > 1)
                    {
                        Reverse(group); float score = Score();
                        if (score < best - .01f) { best = score; changed = true; } else Reverse(group);
                    }
                    for (int a = 0; a < groups.Count; a++) for (int b = a + 1; b < groups.Count; b++)
                    {
                        if (groups[a].Count != groups[b].Count) continue;
                        Swap(groups[a], groups[b]); float score = Score();
                        if (score < best - .01f) { best = score; changed = true; } else Swap(groups[a], groups[b]);
                    }
                    if (!changed) break;
                }
                routes.Clear();
                // A heuristic must never make the final routed wiring longer.
                if (WireLength(zone) > before) foreach (var group in groups) foreach (var n in group) n.position = original[n.key];
                routes.Clear();
            }
        }
        public float WireLength(int zone)
        {
            float length = 0;
            foreach (var n in stages) if (n.zone == zone)
            {
                var path = RouteStage(n, byStat[n.stat].previous);
                for (int k = 1; k < path.Length; k++) length += Vector2.Distance(path[k - 1], path[k]);
            }
            return length;
        }
        public static bool Representative(Node n) => n.stage == 1 && (SweepSim.BigNodes.Contains(SweepSim.Nodes[n.stat].id) || SweepSim.IsFinish(SweepSim.Nodes[n.stat].id));
        public static float HitSize(Node n) => Representative(n) ? 52 : n.stage > 1 ? 32 : 38;
        public static int StageCount(int stat) => SweepSim.GradualSkill(stat) ? SweepSim.Nodes[stat].max : SweepSim.Tiles(stat);
        public static int StageLevel(int stat, int stage) => SweepSim.GradualSkill(stat) ? stage : SweepSim.TileLv(stat, stage);
        public static int StageZone(int stat, int stage) => SweepSim.GradualSkill(stat) ? SweepSim.WideZoneForLevel(stage) : Mathf.Clamp(SweepSim.Zone[stat], 0, 11);
        static int StageCountAt(int stat, int zone) { int count = 0; for (int stage = 1; stage <= StageCount(stat); stage++) if (StageZone(stat, stage) == zone) count++; return count; }
        public Node FirstAtZone(int stat, int zone) { foreach (var n in stages) if (n.stat == stat && n.zone == zone) return n; return null; }
        public Node StageParent(Node n, int parent)
        {
            if (n.stage > 1) return byStage[n.key - 1].zone == n.zone ? byStage[n.key - 1] : null;
            return byStat.TryGetValue(parent, out var pn) && pn.zone == n.zone ? pn : null;
        }
        public bool IsNext(SweepSim sim, Node n) => sim.S.lv[n.stat] < n.level && (n.stage == 1 || sim.S.lv[n.stat] >= n.from);
        public Vector2 EdgeStart(Node n) => n.previous >= 0 ? byStat[n.previous].position : planets[n.zone];
        // Fixed 42-unit stage links; orthogonal corridors between separate skill groups.
        // Routes are cached per prerequisite, including prerequisites changed by fork selection.
        public Vector2[] Route(int stat, int parent) => RouteStage(byStat[stat], parent);
        public Vector2[] RouteStage(Node n, int parent)
        {
            Node pn = StageParent(n, parent);
            long key = ((long)n.key << 32) | (uint)(pn == null ? 0 : pn.key + 1);
            if (routes.TryGetValue(key, out var cached)) return cached;
            Vector2 start = pn == null ? planets[n.zone] : pn.position, end = n.position;
            if (n.stage > 1 && pn != null) return routes[key] = new[] { start, end };
            const int cols = 39, rows = 39; const float step = 14;
            Vector2 gridOrigin = new Vector2(Mathf.Round(planets[n.zone].x / step) - 19, Mathf.Round(planets[n.zone].y / step) - 19) * step;
            Vector2 Point(int k) => gridOrigin + new Vector2(k % cols * step, k / cols * step);
            int Cell(Vector2 p) => Mathf.Clamp(Mathf.RoundToInt((p.y - gridOrigin.y) / step), 0, rows - 1) * cols + Mathf.Clamp(Mathf.RoundToInt((p.x - gridOrigin.x) / step), 0, cols - 1);
            bool Blocked(Vector2 p)
            {
                if (p.magnitude < CentralReserve - 20) return true;
                for (int z = 0; z < 12; z++) if (!(pn == null && z == n.zone) && Vector2.Distance(p, planets[z]) < 37) return true;
                foreach (var other in stages)
                {
                    if (other.zone != n.zone || other == n || other == pn) continue;
                    Vector2 d = p - other.position;
                    if (Representative(other) && (Mathf.Abs(d.x) < 28 && Mathf.Abs(d.y) < 14 || Mathf.Abs(d.x) < 4 && d.y > -26 && d.y < -15)) return true;
                    if (Mathf.Abs(d.x) < 20 && Mathf.Abs(d.y) < 20 || StageCount(other.stat) > 1 && Mathf.Abs(d.x) < 13 && d.y >= 14 && d.y < 29) return true;
                }
                return false;
            }
            bool ClearSegment(Vector2 a, Vector2 b)
            {
                int steps = Mathf.CeilToInt(Vector2.Distance(a, b));
                for (int k = 0; k <= steps; k++) if (Blocked(Vector2.Lerp(a, b, steps == 0 ? 0 : k / (float)steps))) return false;
                return true;
            }
            if (ClearSegment(start, end)) return routes[key] = new[] { start, end };
            int first = Cell(start), last = Cell(end), count = cols * rows;
            var cost = new float[count]; var prev = new int[count]; var done = new bool[count]; var blocked = new bool[count];
            for (int k = 0; k < count; k++) { cost[k] = float.MaxValue; prev[k] = -1; blocked[k] = Blocked(Point(k)); }
            var open = new List<int> { first }; cost[first] = 0;
            while (open.Count > 0)
            {
                int pick = 0; float best = float.MaxValue;
                for (int j = 0; j < open.Count; j++)
                {
                    Vector2 d = Point(open[j]) - Point(last); float score = cost[open[j]] + Mathf.Abs(d.x) + Mathf.Abs(d.y);
                    if (score < best) { best = score; pick = j; }
                }
                int k = open[pick]; open.RemoveAt(pick); if (k == last) break; if (done[k]) continue; done[k] = true;
                for (int dir = 0; dir < 4; dir++)
                {
                    int x = k % cols + (dir == 0 ? 1 : dir == 1 ? -1 : 0), y = k / cols + (dir == 2 ? 1 : dir == 3 ? -1 : 0);
                    if (x < 0 || x >= cols || y < 0 || y >= rows) continue;
                    int next = y * cols + x; if (done[next] || next != last && blocked[next]) continue;
                    float turn = prev[k] >= 0 && k - prev[k] != next - k ? 4 : 0;
                    float candidate = cost[k] + step + turn;
                    if (candidate >= cost[next]) continue;
                    cost[next] = candidate; prev[next] = k; open.Add(next);
                }
            }
            if (prev[last] < 0) throw new InvalidOperationException("Cannot route skill " + SweepSim.Nodes[n.stat].id);
            var raw = new List<Vector2> { end };
            for (int k = last; k >= 0; k = prev[k]) { raw.Add(Point(k)); if (k == first) break; }
            raw.Add(start); raw.Reverse(); var path = new List<Vector2>();
            foreach (var p in raw)
            {
                if (path.Count > 0 && (p - path[path.Count - 1]).sqrMagnitude < .01f) continue;
                if (path.Count >= 2 && Mathf.Abs(Cross(path[path.Count - 2], path[path.Count - 1], p)) < .01f) path.RemoveAt(path.Count - 1);
                path.Add(p);
            }
            // Remove unnecessary elbows while preserving every obstacle clearance.
            var shortPath = new List<Vector2> { path[0] }; int cursor = 0;
            while (cursor < path.Count - 1)
            {
                int next = path.Count - 1; while (next > cursor + 1 && !ClearSegment(path[cursor], path[next])) next--;
                shortPath.Add(path[next]); cursor = next;
            }
            return routes[key] = shortPath.ToArray();
        }
        static float DistanceToLine(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 d = b - a; float t = d.sqrMagnitude <= .01f ? 0 : Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude);
            return Vector2.Distance(p, a + d * t);
        }
        static float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        bool Overlaps(int a, int b)
        {
            foreach (var an in stages) foreach (var bn in stages)
            {
                if (an.zone != a || bn.zone != b) continue;
                var ap = an.position; var bp = bn.position;
                if (Mathf.Abs(ap.x - bp.x) < 54 && Mathf.Abs(ap.y - bp.y) < 54) return true;
                var ar = RouteStage(an, byStat[an.stat].previous); var br = RouteStage(bn, byStat[bn.stat].previous);
                for (int i = 1; i < ar.Length; i++)
                {
                    if (DistanceToLine(bp, ar[i - 1], ar[i]) < 30) return true;
                    for (int j = 1; j < br.Length; j++)
                    {
                        if (DistanceToLine(ap, br[j - 1], br[j]) < 30) return true;
                        if (Cross(ar[i - 1], ar[i], br[j - 1]) * Cross(ar[i - 1], ar[i], br[j]) < 0 && Cross(br[j - 1], br[j], ar[i - 1]) * Cross(br[j - 1], br[j], ar[i]) < 0) return true;
                        if (DistanceToLine(ar[i], br[j - 1], br[j]) < 4 || DistanceToLine(br[j], ar[i - 1], ar[i]) < 4) return true;
                    }
                }
            }
            return false;
        }
    }

    // Absolute unscaled time avoids IMGUI's multiple Layout/Repaint calls advancing motion twice.
    public sealed class PlanetTreeMotion
    {
        readonly float[] from = new float[12], to = new float[12], start = new float[12], duration = new float[12];
        public float Value(int z, float now)
        {
            float t = duration[z] <= 0 ? 1 : Mathf.Clamp01((now - start[z]) / duration[z]);
            return Mathf.Lerp(from[z], to[z], t * t * (3 - 2 * t));
        }
        public void Set(int mask, float now, bool immediate)
        {
            bool closing = false;
            for (int z = 0; z < 12; z++) if ((mask & (1 << z)) == 0 && Value(z, now) > .01f) closing = true;
            for (int z = 0; z < 12; z++)
            {
                float target = (mask & (1 << z)) != 0 ? 1 : 0;
                if (!immediate && to[z] == target) continue;
                from[z] = immediate ? target : Value(z, now); to[z] = target;
                start[z] = now + (!immediate && target > 0 && closing ? .14f : 0);
                duration[z] = immediate ? 0 : target > 0 ? .22f : .14f;
            }
        }
    }
}
