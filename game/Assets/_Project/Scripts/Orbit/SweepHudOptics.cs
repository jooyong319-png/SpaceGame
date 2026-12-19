using UnityEngine;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        // These light-only passes leave the underlying IMGUI art, text, and hit tests intact.
        enum Lens { Bridge, Display, Gauge, Die, Enamel, KeyCap, Dropout, Bulb }
        static readonly int PaneId = Shader.PropertyToID("_Pane");
        static readonly int LampId = Shader.PropertyToID("_Lamp");
        static readonly int OpticStateId = Shader.PropertyToID("_State");
        Material deckOptics;
        bool triedOptics;
        int deckLighting = 1;

        bool Illuminate(Lens pass, Rect rect, Color color, float amount = 1,
                        Vector4 state = default, Texture art = null, Rect? clip = null)
        {
            if (deckLighting == 0 || Event.current.type != EventType.Repaint || amount <= 0 ||
                rect.width < 1 || rect.height < 1) return false;
            if (!triedOptics)
            {
                triedOptics = true;
                var shader = Resources.Load<Shader>("vfx/DeckOptics");
                if (shader && shader.isSupported)
                    deckOptics = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (!deckOptics) return false;
            var uv = new Rect(0,0,1,1);
            Vector2 grid = rect.size;
            if (pass == Lens.Bridge) grid = new Vector2(960,540);
            if (pass == Lens.Die) grid = new Vector2(80,80);
            if (pass == Lens.Enamel) grid = new Vector2(art.width*state.z,art.height*state.w);
            // The circuit can be panned beneath the header. Keep the original UVs at the cut.
            if (clip.HasValue)
            {
                Rect bounds = clip.Value;
                var cut = Rect.MinMaxRect(Mathf.Max(rect.x,bounds.x),Mathf.Max(rect.y,bounds.y),
                    Mathf.Min(rect.xMax,bounds.xMax),Mathf.Min(rect.yMax,bounds.yMax));
                if (cut.width <= 0 || cut.height <= 0) return false;
                uv = new Rect((cut.x-rect.x)/rect.width,(rect.yMax-cut.yMax)/rect.height,
                    cut.width/rect.width,cut.height/rect.height);
                rect = cut;
            }
            float time = reduceMotion ? 0 : Time.unscaledTime;
            float intensity = (flashLv > 0 ? .68f : 1) * amount * GUI.color.a;
            deckOptics.SetVector(PaneId,new Vector4(grid.x,grid.y,time,intensity));
            deckOptics.SetVector(LampId,new Vector4(color.r,color.g,color.b,reduceMotion?0:1));
            deckOptics.SetVector(OpticStateId,state);
            Graphics.DrawTexture(rect,art?art:Texture2D.whiteTexture,uv,0,0,0,0,Color.white,deckOptics,(int)pass);
            return true;
        }

        void MonitorLight(Rect r, Color ink, float pulse = 0, float strength = 1)
        {
            Illuminate(Lens.Display,r,ink,strength,new Vector4(Mathf.Repeat(r.x*.013f,.95f),pulse,0,0));
        }

        void BridgeLight()
        {
            int orbit = NavigationView(sim.DisplayOrbit,out float slide);
            Color tint = PlanetRegionColors[Mathf.Clamp(orbit,0,PlanetRegionColors.Length-1)];
            if (sim.M.endless) tint = new Color(.18f,.89f,.81f);
            else if (orbit == 0) tint = new Color(.23f,.69f,1);
            float launch = reduceMotion ? 0 : Mathf.Sin(Mathf.PI*Mathf.Clamp01(zoomInT/ZoomLen));
            Illuminate(Lens.Bridge,new Rect(ox,0,960,RefH),tint,1,
                new Vector4(slide,launch,CoreRequired?0:1,0));
        }
    }
}
