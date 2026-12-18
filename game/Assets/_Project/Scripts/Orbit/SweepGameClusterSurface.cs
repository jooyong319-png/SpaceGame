using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        // A fully upgraded awakening can hit 212 times. One dynamic mesh keeps the
        // entire salvo on the debris pixel grid without an object per fragment.
        enum ClusterPass { Rocket, Tracer, Split, Hit, Spark }

        struct ClusterPiece
        {
            public ClusterPass pass;
            public Vector3 from, bend, at;
            public double start, duration;
            public float radius, seed;
        }

        readonly List<ClusterPiece> clusterPieces = new List<ClusterPiece>();
        readonly List<Vector3> clusterVertices = new List<Vector3>();
        readonly List<Vector4> clusterCoords = new List<Vector4>();
        readonly List<Vector4> clusterPhases = new List<Vector4>();
        readonly List<int> clusterIndices = new List<int>();
        static readonly Color ClusterRose = new Color(1, .26f, .47f);
        static readonly int ClusterMotion = Shader.PropertyToID("_ClusterMotion");
        Material clusterSurface;
        MeshRenderer clusterView;
        Mesh clusterMesh;
        SweepRun clusterRun;
        bool clusterTried;

        bool UseClusterSurface(bool awake)
        {
            if (sim?.R == null || sim.R.over || (!awake && sim.Lv("w_clus_u") == 0)) return false;
            if (!clusterTried)
            {
                clusterTried = true;
                clusterSurface = LoadSurface("vfx/ClusterSurface");
                if (clusterSurface == null) return false;
                Sprite[] art = OrbitFxArt.Missile;
                clusterSurface.SetTexture("_RocketA", art[0].texture);
                clusterSurface.SetTexture("_RocketB", art[1].texture);
                var obj = new GameObject("Cluster salvo");
                obj.transform.SetParent(transform);
                clusterMesh = new Mesh { name = "Cluster salvo" };
                clusterMesh.MarkDynamic();
                obj.AddComponent<MeshFilter>().sharedMesh = clusterMesh;
                clusterView = obj.AddComponent<MeshRenderer>();
                clusterView.enabled = false;
                clusterView.sharedMaterial = clusterSurface;
                clusterView.sortingOrder = 114;
                clusterView.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                clusterView.receiveShadows = false;
            }
            if (clusterSurface == null) return false;
            if (clusterRun != sim.R)
            {
                clusterPieces.Clear();
                clusterRun = sim.R;
            }
            return true;
        }

        // A signed seed keeps the palette on the original cast even when an
        // ordinary shot and an awakening hit the same target on the same tick.
        float ClusterSeed(Vector3 at, bool awake) =>
            (awake ? 1 : -1) * (1 + Mathf.Repeat(at.x * .37f + at.y * .73f + clusterPieces.Count * .618034f, 1));

        void LaunchCluster(SwEvent e)
        {
            bool shell = e.cluster == ClusterPart.Shell;
            var from = PxToWorld(e.x, e.y);
            var at = PxToWorld(e.x2, e.y2);
            var bend = (from + at) * .5f;
            float seed = ClusterSeed(at, e.clusterAwake);
            if (shell)
            {
                bend.x += (Random.value < .5f ? -1 : 1) * Random.Range(.8f, 1.8f);
                bend.y = Mathf.Max(from.y, at.y) + 1.2f;
                OrbitSfx.PlayPitch("launch", .3f, 2.2f);
            }
            else
            {
                // Give shards headed for the same piece of scrap distinct arcs.
                Vector3 d = (at - from).normalized;
                bend += new Vector3(-d.y, d.x) * ((Mathf.Abs(seed) - 1.5f) * 1.26f);
                bend.y += .3f;
            }
            if (PerspectiveOn) bend.y += .5f;
            clusterPieces.Add(new ClusterPiece {
                pass = shell ? ClusterPass.Rocket : ClusterPass.Tracer,
                from = from, bend = bend, at = at, seed = seed,
                start = sim.R.t + (shell ? 0 : SweepSim.ClusterFlightTime),
                duration = shell ? SweepSim.ClusterFlightTime : System.Math.Max(.08, e.v - SweepSim.ClusterFlightTime)
            });
        }

        void BurstCluster(SwEvent e, Vector3 at)
        {
            bool shell = e.cluster == ClusterPart.Shell, small = e.cluster == ClusterPart.Splinter;
            float radius = (float)e.v / PxPerUnit;
            clusterPieces.Add(new ClusterPiece {
                pass = shell ? ClusterPass.Split : small ? ClusterPass.Spark : ClusterPass.Hit,
                at = at, radius = radius, seed = ClusterSeed(at, e.clusterAwake),
                start = sim.R.t, duration = shell ? .29 : small ? .13 : .19
            });
            if (!small)
                SurfaceFlash(at, radius + EffectPixel * 12, e.clusterAwake ? ClusterRose : LightFire,
                             shell ? 1.2f : .68f, shell ? .22f : .13f);
        }

        void ClusterQuad(Vector3 center, Vector3 dir, float extent, Vector4 data)
        {
            int i = clusterVertices.Count;
            float u = EffectPixel;
            void Corner(float x, float y)
            {
                clusterVertices.Add(center + new Vector3(x * u, y * u));
                clusterCoords.Add(new Vector4(x, y, dir.x, dir.y));
                clusterPhases.Add(data);
            }
            Corner(-extent, -extent); Corner(-extent, extent);
            Corner(extent, extent); Corner(extent, -extent);
            clusterIndices.Add(i); clusterIndices.Add(i + 1); clusterIndices.Add(i + 2);
            clusterIndices.Add(i); clusterIndices.Add(i + 2); clusterIndices.Add(i + 3);
        }

        void DrawClusterSalvos()
        {
            if (clusterView == null) return;
            if (sim.R != clusterRun || sim.R == null || sim.R.over)
            {
                clusterPieces.Clear();
                clusterRun = null;
                clusterView.enabled = false;
                return;
            }
            if (clusterPieces.Count == 0) return;
            clusterVertices.Clear(); clusterCoords.Clear(); clusterPhases.Clear(); clusterIndices.Clear();
            int kept = 0;
            for (int i = 0; i < clusterPieces.Count; i++)
            {
                var piece = clusterPieces[i];
                float t = (float)((sim.R.t - piece.start) / piece.duration);
                if (t >= 1) continue;
                clusterPieces[kept++] = piece;
                if (t < 0) continue;
                var at = piece.at;
                var dir = Vector3.right;
                float size = piece.radius / EffectPixel;
                float extent = Mathf.Ceil(size + 1);
                if (piece.pass == ClusterPass.Rocket || piece.pass == ClusterPass.Tracer)
                {
                    bool rocket = piece.pass == ClusterPass.Rocket;
                    float b = rocket ? t * t * (3 - 2 * t) * .4f + t * .6f : t;
                    at = EffectSnap(Bez(piece.from, piece.bend, piece.at, b));
                    dir = Vector3.Lerp(piece.bend - piece.from, piece.at - piece.bend, b).normalized;
                    if (dir.sqrMagnitude < .1f) dir = Vector3.right;
                    float travelled = Vector3.Distance(piece.from, at) / EffectPixel;
                    size = Mathf.Min(travelled, rocket ? 51 : 26);
                    extent = Mathf.Ceil(Mathf.Max(rocket ? 16 : 6, size + 2));
                }
                ClusterQuad(at, dir, extent, new Vector4(t, size, (int)piece.pass, piece.seed));
            }
            clusterPieces.RemoveRange(kept, clusterPieces.Count - kept);
            clusterView.enabled = clusterVertices.Count != 0;
            if (!clusterView.enabled) return;
            clusterSurface.SetFloat(ClusterMotion, hud != null && hud.reduceMotion ? 0 : Mathf.Clamp01(FlashMul));
            clusterMesh.Clear();
            clusterMesh.SetVertices(clusterVertices);
            clusterMesh.SetUVs(0, clusterCoords);
            clusterMesh.SetUVs(1, clusterPhases);
            clusterMesh.SetTriangles(clusterIndices, 0);
        }
    }
}
