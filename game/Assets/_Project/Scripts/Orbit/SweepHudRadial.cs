using System;
using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // Fixed sockets, in board space (+y down). A purchase only changes visibility.
    public sealed class RadialCircuit
    {
        public const int Pitch = 36;
        public readonly Dictionary<int, Vector2> Points = new Dictionary<int, Vector2>();
        public readonly Dictionary<int, int> Parents = new Dictionary<int, int>();
        public readonly Dictionary<int, Vector2[]> Wires = new Dictionary<int, Vector2[]>();
        public readonly HashSet<int> Accents = new HashSet<int>();

        // Enter at twelve o'clock, follow the outside, then turn inward.
        // The empty centre keeps the two turns legible even at overview scale.
        static readonly (int x, int y)[] Orbit = {
            (0,2), (-1,2), (-2,3), (-2,4), (-2,5), (-1,6),
            (0,6), (1,6), (2,5), (2,4), (2,3), (1,2),
            (1,3), (1,4), (1,5), (0,5), (-1,5), (-1,4), (-1,3), (0,3)
        };

        static (int, int) Common(string id, int i)
        {
            switch (id)
            {
                case "c_pow": return (-2-i,0);
                case "c_rad": return (-2-i,-1);
                case "c_fuel": return (2+i,0);
                case "e_val": return (2+i,-1);
                case "prep_runs": return (-2-i,1);
                case "boss_runs": return (-4,1);
                case "o_density": return (2+i,1);
                case "o_wide": return Orbit[i];
                case "fm_a": return (i == 2 ? -2 : -1, -3-i);
                case "auto_pilot": return (0,-2);
                case "auto_speed": return (0,-3);
                case "auto_scan": return (0,-4);
                case "auto_cluster": return (-1,-5);
                case "auto_value": return (-1,-6);
                case "auto_boss": return (0,-5);
                case "auto_volley": return (0,-6);
                case "auto_fuel": return (1,-5);
                case "auto_hazard": return (1,-6);
                default: throw new ArgumentException("Missing common socket for " + id);
            }
        }

        // The first two steps of a split route are shared. The optional sockets
        // follow the trunk in RouteSteps, even when they branch near the core.
        static readonly (int x, int y)[] Upper = {
            (3,-2), (4,-2), (5,-3), (6,-3), (7,-3), (8,-4), (9,-4), (10,-5), (11,-5),
            (4,-3), (5,-4), (5,-2), (6,-2)
        };
        static readonly (int x, int y)[] Diagonal = {
            (6,1), (7,2), (8,2), (9,2), (10,2), (11,3), (12,4), (13,4)
        };
        static readonly (int x, int y)[] BlackHole = {
            (1,-2), (2,-3), (2,-4), (3,-5), (4,-6), (5,-6), (6,-6), (7,-6), (8,-7), (8,-5)
        };
        static readonly (int x, int y)[] Nova = {
            (1,-2), (2,-3), (2,-4), (3,-5), (3,-6), (4,-6), (5,-6), (6,-6), (7,-6), (8,-7), (8,-5)
        };
        static readonly (int x, int y)[] Salvo = {
            (-3,2), (-4,2), (-5,3), (-6,3), (-7,4), (-8,5), (-9,6),
            (-5,2), (-6,2), (-4,3), (-5,4)
        };
        static readonly (int x, int y)[] Tesla = { (3,2), (4,2), (5,3), (6,4), (7,5) };
        static readonly (int x, int y)[] Specialization = {
            (3,3), (3,4), (4,5), (5,6), (6,6), (7,6), (8,6), (9,6), (10,6)
        };

        static (int, int) Route(string root, int i, int slot)
        {
            switch (root)
            {
                case "b_n": return (-BlackHole[i].x, BlackHole[i].y);
                case "n_seed": return Nova[i];
                case "w_laser": return (-Upper[i].x, Upper[i].y);
                case "d_n": return Upper[i];
                case "w_rail": return (-Diagonal[i].x, -Diagonal[i].y);
                case "w_orb": return (Diagonal[i].x, -Diagonal[i].y);
                case "w_clus": return (-Diagonal[i].x, Diagonal[i].y);
                case "c_spin": return Diagonal[i];
                case "w_frz":
                case "w_mine":
                    int side = root == "w_frz" ? -1 : 1;
                    return slot < 0 ? (side * (5+i), 0) : (side * (7+slot%2), slot < 2 ? -1 : 1);
                case "v_volley": return Salvo[i];
                case "w_chain": return Tesla[i];
                case "g_echo":
                case "fm_c":
                case "fh_a": return Specialization[i];
                default: throw new ArgumentException("Missing spoke for " + root);
            }
        }

        public RadialCircuit(SweepSim sim)
        {
            foreach (string id in SweepSim.CommonSkills)
            {
                if (id == "fm_a" && sim.Ship != SweepSim.MissileShip) continue;
                int stat = Array.FindIndex(SweepSim.Nodes, n => n.id == id);
                int parent = SweepSim.AutoParent(stat);
                int previous = parent < 0 ? -1 : parent * 32;
                for (int i = 0; i < PlanetSkillLayout.StageCount(stat); i++)
                {
                    int key = stat * 32 + i;
                    Add(key, previous, Common(id, i));
                    previous = key;
                }
            }
            for (int route = 0; route < SweepSim.SkillRoutes.Length; route++)
            {
                var steps = sim.RouteSteps(route);
                if (steps.Count == 0) continue;
                string root = SweepSim.Nodes[steps[0].stat].id;
                for (int i = 0; i < steps.Count; i++)
                {
                    var step = steps[i];
                    var parent = sim.PreviousRouteStep(step.stat, step.level);
                    Add(step.key, parent?.key ?? -1, Route(root, i, SweepSim.RouteBranchSlot(step.stat)));
                    string id = SweepSim.Nodes[step.stat].id;
                    if (SweepSim.AwakeningFork(step.stat) || id == "d_king" || id == "g_curtain" ||
                        id == "fm_x" || id == "fh_x" ||
                        (id.StartsWith("w_", StringComparison.Ordinal) && id.EndsWith("_a", StringComparison.Ordinal)))
                        Accents.Add(step.key);
                }
            }
        }

        void Add(int key, int parent, (int x, int y) cell)
        {
            var point = new Vector2(cell.x * Pitch, cell.y * Pitch);
            Points.Add(key, point);
            Parents.Add(key, parent);
            Wires.Add(key, parent < 0 ? Lead(cell.x, cell.y, point) : new[] { Points[parent], point });
        }

        // Dedicated pin lanes between the 24-unit tiles. Every lead starts on
        // the CPU, so the power-on preview and purchase pulses use the same path.
        static Vector2[] Lead(int x, int y, Vector2 p)
        {
            int sx = Math.Sign(x), sy = y < 0 ? -1 : 1;
            Vector2 Pin(int u, int v) => new Vector2(sx * u, sy * v);
            if (x == 0) return new[] { Pin(0,40), p };
            if (y == 0 && Math.Abs(x) == 2) return new[] { Pin(40,0), p };
            // Missile capacity leaves the inner pin and passes between Auto and the black hole.
            if (y == -3) return new[] { Pin(10,40), Pin(10,50), Pin(16,50), Pin(16,108), p };
            if (Math.Abs(x) == 1) return new[] { Pin(20,40), Pin(20,72), p };
            if (y == 3) return new[] { Pin(10,40), Pin(10,50), Pin(54,50), Pin(54,90), Pin(108,90), p };
            if (Math.Abs(y) == 2) return new[] { Pin(30,40), Pin(30,54), Pin(108,54), p };
            if (Math.Abs(x) == 2) return new[] { Pin(40,30), Pin(54,30), Pin(54,36), p };
            if (x == -4) return new[] { Pin(20,40), Pin(20,57), Pin(144,57), p };
            if (y == 0) return new[] { Pin(40,10), Pin(50,10), Pin(50,15), Pin(180,15), p };
            return new[] { Pin(40,20), Pin(216,20), p };
        }
    }
}
