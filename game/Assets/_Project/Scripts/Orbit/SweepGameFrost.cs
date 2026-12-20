using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        Material frostSurface, frozenScrapSurface;
        MaterialPropertyBlock frostProperties;
        static readonly int FrostFrameId = Shader.PropertyToID("_FrostFrame");
        static readonly int FrostPhaseId = Shader.PropertyToID("_FrostPhase");

        // The origin is the point of the spear. Its faces use the same virtual pixels as debris.
        Sprite lanceSprite;
        Sprite IceLanceSprite()
        {
            if (lanceSprite) return lanceSprite;
            const int width=19, height=54;
            var pixels=new Color32[width*height];
            var edge=new Color32(13,46,94,255);
            var shade=new Color32(33,105,177,255);
            var blue=new Color32(49,186,236,255);
            var light=new Color32(138,241,255,255);
            var frost=new Color32(236,255,255,255);
            for(int y=0;y<height;y++)
            {
                int half=y<40 ? (y+2)/5 : (height-y)*8/14;
                for(int x=-half;x<=half;x++)
                {
                    int dx=Mathf.Abs(x);
                    Color32 ink=dx==half ? edge : x<=-half+1 ? frost :
                        x>=half-1 ? shade : x<0 ? light : x==0 ? frost : blue;
                    if(y>40 && dx<half && dx<y-40)ink=x<0?blue:shade;
                    if(y>=28 && y<=38 && x==y-34 && dx<half)ink=frost;
                    if(y<8)ink=light;
                    pixels[y*width+9+x]=ink;
                }
            }
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,false)
                {name="Icefall", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp};
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            lanceSprite=Sprite.Create(texture,new Rect(0,0,width,height),new Vector2(.5f,0),100,0,SpriteMeshType.FullRect);
            return lanceSprite;
        }

        void DrawIcefall()
        {
            var run=sim.R;
            if(run==null || run.over || run.frostLances.Count==0)return;
            float px=EffectPixel;
            foreach(var lance in run.frostLances)
            {
                Vector3 at=EffectSnap(PxToWorld(lance.x,lance.y));
                float until=(float)(lance.arrival-run.t);
                float age=(float)(run.t-lance.started);
                float form=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.055f,.24f,age));
                if(form<=0)continue;
                float travel=1-Mathf.Clamp01(until/(float)SweepSim.FrostLanceFlight);
                float burst=Mathf.Clamp01(-until/(float)SweepSim.FrostLanceAfter);
                float lean=GentleHazards?0:(lance.slot%3-1)*.15f;
                Vector3 axis=new Vector3(Mathf.Sin(lean),Mathf.Cos(lean),0);
                float height=GentleHazards ? 42 : 68+6*(lance.slot%3);
                var tip=EffectSnap(at+axis*px*(height*(1-travel*travel)-burst*16));
                if(!lance.landed)
                {
                    if(!GentleHazards)
                    {
                        AwakePiece(glow,tip+axis*px*28,46,85,-lean*Mathf.Rad2Deg,new Color(.08f,.65f,1,.5f*form),-21);
                        for(int i=-1;i<=1;i++)
                        {
                            float length=6+38*travel+i*4;
                            var start=tip+axis*px*(44+length*.5f)+new Vector3(7*i*px,0);
                            AwakePiece(square,start,2,length,-lean*Mathf.Rad2Deg,
                                new Color(.52f,.94f,1,form*(.25f+travel*.5f)),-20);
                        }
                    }
                    AwakePiece(IceLanceSprite(),tip,19*form,54*form,-lean*Mathf.Rad2Deg,new Color(1,1,1,form),-18);
                    continue;
                }
                float opacity=1-burst;
                if(burst<.33f)AwakePiece(IceLanceSprite(),tip,19,54,-lean*Mathf.Rad2Deg,new Color(1,1,1,1-burst*3),-18);
                if(!GentleHazards)
                {
                    var flashColor=new Color(.55f,.93f,1,opacity*opacity*FrostMotion);
                    AwakePiece(glow,at,94,80,0,flashColor,-19);
                    AwakePiece(square,at,60*opacity,3,0,flashColor,-17);
                }
                int count=GentleHazards?4:9;
                for(int j=0;j<count;j++)
                {
                    float angle=(j+.37f*lance.slot)*Mathf.PI*2/count;
                    float spread=GentleHazards?12:8+(1-opacity*opacity)*(21+8*(j%3));
                    Vector3 direction=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
                    AwakePiece(IceLanceSprite(),at+direction*(spread*px),4+j%3,8+8*opacity,
                        90+Mathf.Rad2Deg*angle,new Color(1,1,1,opacity),-17);
                }
            }
        }

        float FrostMotion => hud != null && hud.reduceMotion ? 0 : Mathf.Clamp01(FlashMul);

        bool HasFrostSurface()
        {
            if (frostProperties == null)
            {
                frostProperties = new MaterialPropertyBlock();
                frostSurface = LoadSurface("vfx/FrostSurface");
                if (frostSurface) frozenScrapSurface = new Material(frostSurface);
            }
            return frostSurface != null;
        }

        // Both sheets have their first intact, full-radius crystal at index 2.
        // Keep the original atlas, VFX budget, duration and world-space damage radius.
        void BindFrost(VfxRun run, bool awakened)
        {
            if (run.s.f.Length < 3 || sim?.R == null || !HasFrostSurface()) return;
            var crystal = run.s.f[2];
            var center = crystal.rect.center;
            float w = crystal.texture.width, h = crystal.texture.height;
            run.frostFrame = new Vector4(center.x / w, center.y / h, run.s.radiusPx / w, run.s.radiusPx / h);
            run.frostOwner = sim.R;
            run.frostAwake = awakened;
            run.previousMaterial = run.sr.sharedMaterial;
            run.sr.sharedMaterial = frostSurface;
            run.sr.sprite = crystal;
            ShadeFrost(run);
        }

        void ShadeFrost(VfxRun run)
        {
            float age = Mathf.Clamp01(run.t * run.s.fps / run.s.f.Length);
            float radius = run.sr.transform.localScale.x * run.s.radiusPx / (run.sr.sprite.pixelsPerUnit * EffectPixel);
            frostProperties.SetVector(FrostFrameId, run.frostFrame);
            frostProperties.SetVector(FrostPhaseId, new Vector4(age, radius, run.frostAwake ? 1 : 0, FrostMotion));
            run.sr.SetPropertyBlock(frostProperties);
        }

        // The regular VFX pool also evicts live effects when a higher priority shot arrives.
        static void UnbindFrost(VfxRun run)
        {
            if (run.frostOwner == null) return;
            if (run.sr != null)
            {
                run.sr.SetPropertyBlock(null);
                run.sr.sharedMaterial = run.previousMaterial;
            }
            run.previousMaterial = null;
            run.frostOwner = null;
        }

        // One shared material follows the existing debris sprites and their freeze timers.
        Material FrozenScrapSurface()
        {
            if (!HasFrostSurface()) return null;
            frozenScrapSurface.SetVector(FrostPhaseId, new Vector4((float)sim.R.t, 0, 2, FrostMotion));
            return frozenScrapSurface;
        }
    }
}
