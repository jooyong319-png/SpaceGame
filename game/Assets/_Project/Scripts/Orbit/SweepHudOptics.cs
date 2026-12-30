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
            if (deckLighting != 0 && Cruise.Motion > 0 && !previewingMount)
                BridgeReflection(tint);
        }

        Texture2D bridgeGleam;
        void BridgeReflection(Color sky)
        {
            if (!bridgeGleam)
            {
                bridgeGleam = new Texture2D(192,1,TextureFormat.RGBA32,false) {
                    name="Reflected orbit",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Point,
                    hideFlags=HideFlags.HideAndDontSave
                };
                for (int i=0;i<192;i++)
                {
                    float v = 1-Mathf.Abs(i-96)/96f;
                    float a = .67f*v*v + (i>=94 && i<99 || i==108 ? .28f : 0);
                    bridgeGleam.SetPixel(i,0,new Color(1,1,1,Mathf.Round(32*a)/32));
                }
                bridgeGleam.Apply(false,true);
            }
            var old=GUI.color;
            float t=Cruise.Seconds;
            float centre=480+421*Mathf.Cos(.41f*t)+18*Cruise.Roll;
            float strength=Cruise.Motion*(flashLv>0?.46f:1);
            Color tint=Color.Lerp(sky,Color.white,.19f);
            void Sweep(float x,float y,float width,float height,float alpha)
            {
                float a=centre+(y-300)*.26f;
                tint.a=alpha*strength;
                GUI.color=tint;
                GUI.DrawTextureWithTexCoords(new Rect(ox+x,y,width,height),bridgeGleam,
                    new Rect(.5f+(x-a)/354,0,width/354,1));
            }
            // Reflections stop at the mechanical boundaries of the console.
            Sweep(12,335,936,4,.55f);
            Sweep(12,339,936,7,.21f);
            Sweep(12,358,936,2,.32f);
            Sweep(20,384,920,4,.23f);
            for (int side=-1;side<=1;side+=2)
            {
                float jet = Cruise.Direction==side ? Cruise.Jet : 0;
                for (int j=0;j<14;j++)
                {
                    float x=480+side*(270+j*2)-7;
                    Sweep(x,27+j*22,14,22,.34f);
                    Sweep(x+(side>0?-3:14),27+j*22,3,22,.59f);
                }
                if(jet>0.01f)
                {
                    var hot=new Color(.58f,.87f,1,jet*strength*.68f);
                    for(int j=0;j<5;j++)
                        CastBox(new Rect(ox+480+side*(288+j*2)-3,221+j*21,6,19),hot);
                }
            }
            GUI.color=old;
        }
    }
}
