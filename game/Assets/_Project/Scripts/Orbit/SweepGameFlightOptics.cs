using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        // All positions below are in world units. The texture grid follows the camera's
        // 960 x 540 render target, not the resolution of the monitor.
        enum Finish { Sky, Thruster, Return, Shield, Wear, Canister, Temper, Acquired, Range }
        static readonly int SurfaceGrid = Shader.PropertyToID("_Grid");
        static readonly int SurfaceCrop = Shader.PropertyToID("_Crop");
        static readonly int SurfaceFx = Shader.PropertyToID("_Fx");
        static readonly int SurfaceInk = Shader.PropertyToID("_Ink");
        static readonly int GlassDisplay = Shader.PropertyToID("_Display");
        static readonly int GlassImpact = Shader.PropertyToID("_Impact");
        Material flightSurface, flightGlass;
        MaterialPropertyBlock surfaceBlock;
        bool flightTried;
        bool Lit => hud != null && hud.FlightLighting;
        bool Calm => hud != null && hud.reduceMotion;
        float LightLevel => FlashMul < .9f ? .55f : 1f;
        SweepRun lightRun;
        readonly List<SpriteRenderer> lightPool = new List<SpriteRenderer>();
        int lightCount, previousLights, wearCount;
        struct Plate
        {
            public Sprite sprite;
            public Vector3 scale;
            public Quaternion rotation;
            public Color color;
            public float seed, radius;
            public int layer;
        }
        struct Split { public Plate plate; public Vector3 center; public float start; }
        struct Link { public Vector3 source, target; public float start; }
        readonly Dictionary<int,Plate> plates = new Dictionary<int,Plate>();
        readonly List<Split> splits = new List<Split>(5);
        readonly List<Link> links = new List<Link>(8);
        readonly float[] heat = new float[22];
        readonly float[] firedAt = new float[22];
        float glassAge = 1, glassPower;
        Vector4 glassOrigin;
        bool hadShield;
        float lastShield, waveTime = -9, breakTime = -9;
        Vector2 strikeAt;
        Vector3 fieldCenter;
        float fieldRadius;

        void OpticalRun()
        {
            if (lightRun == sim.R) return;
            lightRun = sim.R;
            plates.Clear(); links.Clear(); splits.Clear();
            System.Array.Clear(heat,0,heat.Length);
            System.Array.Clear(firedAt,0,firedAt.Length);
            lastShield = 0; hadShield = false; glassPower = 0;
            waveTime = breakTime = -9;
        }

        void BeginOptics(int orbit)
        {
            OpticalRun();
            previousLights=lightCount;
            lightCount=wearCount=0;
            glassPower=0; glassAge=1;
            plates.Clear();
            if (!flightTried)
            {
                flightTried=true;
                flightSurface=LoadSurface("vfx/FlightOptics");
                flightGlass=LoadSurface("vfx/FlightGlass");
                surfaceBlock=new MaterialPropertyBlock();
            }
            if (flightSurface == null) return;
            var center=cam.transform.position; center.z=0;
            var sky=DebrisLights[Mathf.Clamp(orbit,0,DebrisLights.Length-1)].face;
            var tint=new Color(sky.x,sky.y,sky.z);
            var extent=new Vector2(PixW+8,PixH+8);
            var background=Quad(Finish.Sky,center,extent,0,-48,tint,new Vector4(orbit,0,0,0),.95f);
            if(background!=null)background.gameObject.layer=sceneryLayer;
            if(!Lit || sim.R.over){splits.Clear();links.Clear();hadShield=false;return;}
            DrawSplits();
            DrawRecovery();
        }

        void EndOptics()
        {
            // The first lightCount surfaces keep their renderers between frames.
            for(int i=lightCount;i<previousLights;i++)lightPool[i].enabled=false;
        }

        SpriteRenderer LightSprite(Finish kind,Sprite art,Vector3 pos,Vector3 size,Quaternion angle,
                                   int order,int layer,Color tint,Vector4 data,float strength)
        {
            if ((!Lit && kind != Finish.Sky && kind != Finish.Range && kind != Finish.Acquired) || !flightSurface || !art || strength<=.001f) return null;
            if (lightCount>=lightPool.Count)
            {
                var r=Make(square,pos,1,Color.white,order);
                r.name="Flight light";
                r.sharedMaterial=flightSurface;
                lightPool.Add(r);
            }
            var sr=lightPool[lightCount++];
            if(lightCount>previousLights)sr.enabled=true;
            sr.sprite=art;
            sr.gameObject.layer=layer;
            sr.sortingOrder=order;
            var tr=sr.transform;
            tr.localScale=size; tr.SetPositionAndRotation(pos,angle);
            Vector2 grid=new Vector2(Mathf.Max(1,Mathf.Round(art.bounds.size.x*size.x/EffectPixel)),
                                     Mathf.Max(1,Mathf.Round(art.bounds.size.y*size.y/EffectPixel)));
            var rect=art.rect;
            float iw=1f/art.texture.width, ih=1f/art.texture.height;
            surfaceBlock.SetVector(SurfaceGrid,new Vector4(grid.x,grid.y,(int)kind,Calm?0:t));
            surfaceBlock.SetVector(SurfaceCrop,new Vector4(rect.x*iw,rect.y*ih,rect.width*iw,rect.height*ih));
            surfaceBlock.SetVector(SurfaceFx,data);
            surfaceBlock.SetVector(SurfaceInk,new Vector4(tint.r,tint.g,tint.b,strength));
            sr.SetPropertyBlock(surfaceBlock);
            return sr;
        }

        SpriteRenderer Quad(Finish kind,Vector3 pos,Vector2 pixels,float angle,int order,Color tint,Vector4 data,float strength)
        {
            var size=new Vector3(pixels.x*EffectPixel,pixels.y*EffectPixel,1);
            return LightSprite(kind,square,pos,size,Quaternion.Euler(0,0,angle),order,0,tint,data,strength);
        }
        void Coat(Finish kind,SpriteRenderer sr,Color tint,Vector4 data,float strength)
        {
            var tr=sr.transform;
            LightSprite(kind,sr.sprite,tr.position,tr.localScale,tr.rotation,sr.sortingOrder+1,
                sr.gameObject.layer,tint,data,strength*sr.color.a);
        }

        static readonly Color SightInk = new Color(.52f, 1f, .88f);
        float DrawPrimaryRange()
        {
            var aim = new SweepSim.PrimaryAim(sim, aimPx.x, aimPx.y);
            if (aim.Counter) return 0; // Direct interrupts have their own marker and ignore beam size.
            float rx = (float)aim.Radius / (PxPerUnit * EffectPixel), ry = rx * (float)aim.Stretch;
            var pixels = new Vector2(2 * Mathf.Ceil(rx + 2), 2 * Mathf.Ceil(ry + 2));
            float ticks = 4 * Mathf.Max(3, Mathf.Round((rx + ry) * Mathf.PI / 32));
            Quad(Finish.Range, PxToWorld(aimPx.x, aimPx.y), pixels, 0, 294, SightInk,
                 new Vector4(rx, ry, ticks, 0), sim.Ship == 0 ? .85f : .56f);
            return rx;
        }

        void HighlightScrap(Junk d, SpriteRenderer v, float size, float damage, bool hit)
        {
            if (!Lit || !flightSurface || sim.R.over || d.sig!=0 || d.charged || d.cargoCache) return;
            float seed=(d.id*137%360)*Mathf.Deg2Rad;
            float focus=sim.SignatureActive ? 1-.72f*(float)sim.BossFocus : 1;
            if (d.k==SweepSim.Fuel || d.fuelDrop || d.k==SweepSim.Tank)
            {
                Coat(Finish.Canister,v,Color.white,new Vector4(d.k==SweepSim.Tank?1:0,seed,0,0),focus);
                return;
            }
            if(d.k==SweepSim.Chip || size<EffectPixel*13 || d.max<=1)return;
            bool cold=d.frz>0 || d.att==Att.Ice;
            float electric=Mathf.Clamp01((float)(d.chargeLightUntil-sim.R.t)*4);
            var ink=cold?new Color(.19f,.73f,1):electric>0?new Color(.26f,.65f,1):new Color(1,.23f,.021f);
            if(size>EffectPixel*20){
                var tr=v.transform;
                plates[d.id]=new Plate{sprite=v.sprite,scale=tr.localScale,rotation=tr.rotation,color=ink,
                    seed=seed,radius=size*.5f,layer=v.gameObject.layer};
            }
            if((damage<.14f && electric<=0) || wearCount>=64)return;
            wearCount++;
            float amount=Mathf.Lerp(.50f,1,Mathf.InverseLerp(14,36,size/EffectPixel));
            Coat(Finish.Wear,v,ink,new Vector4(damage,hit?LightLevel:0,seed,electric*.98f),amount*focus);
        }

        void SplitScrap(int id,Vector3 center)
        {
            OpticalRun();
            if(!Lit || Calm || splits.Count>=5 || !plates.TryGetValue(id,out var plate))return;
            splits.Add(new Split{plate=plate,center=center,start=Time.time});
        }

        void DrawSplits()
        {
            for(int i=splits.Count-1;i>=0;i--)
            {
                var s=splits[i];float life=(Time.time-s.start)/.33f;
                if(life>=1 || Calm){splits.RemoveAt(i);continue;}
                var a=s.plate;
                for(int piece=0;piece<3;piece++)
                {
                    float angle=a.seed+Mathf.PI*(piece*2f/3-1);
                    var outward=a.rotation*new Vector3(Mathf.Cos(angle),Mathf.Sin(angle));
                    var offset=outward*(a.radius*(1.8f+piece*.23f)*life*(1.55f-life*.55f));
                    var spin=a.rotation*Quaternion.Euler(0,0,(piece==1?42:-36)*life);
                    LightSprite(Finish.Wear,a.sprite,s.center+offset,a.scale*(1-.38f*life),spin,
                        114,a.layer,a.color,new Vector4(piece,0,a.seed,1+life),.91f*LightLevel);
                }
            }
        }

        void Warm(int slot,float gain)
        {
            OpticalRun();
            heat[slot]=Mathf.Clamp01(HeatAt(slot)+gain);
            firedAt[slot]=Time.time;
        }
        float HeatAt(int slot) => heat[slot]*Mathf.Clamp01(1-(Time.time-firedAt[slot])/1.6f);
        void HotTurret(Sprite art,Vector3 pos,float width,float angle,int slot,int weapon,int beamTier=0)
        {
            TSprite(art,pos,width,angle,2);
            float h=HeatAt(slot);
            if(!Lit || h<.035f)return;
            float flash=Calm?0:Mathf.Clamp01(1-(Time.time-firedAt[slot])/.19f);
            Coat(Finish.Temper,turPool[turN-1],weapon==0?new Color(.16f,.81f,1f):WeaponCol(weapon),new Vector4(h,flash,beamTier,0),LightLevel);
        }
        void DroneWake(SpriteRenderer drone, float pixels, float fired)
        {
            if(!Lit || Calm || !flightSurface)return;
            var tr=drone.transform;
            Quad(Finish.Thruster,tr.position,new Vector2(pixels+40,pixels),tr.eulerAngles.z,124,Cyan,
                new Vector4(fired,.5f+.5f*Mathf.Sin(t*15),pixels*.30f,0),.90f*LightLevel);
        }
        void ReturnLight(Vector3 drone,Vector3 target)
        {
            OpticalRun();
            if(Lit && !Calm && links.Count<8)links.Add(new Link{source=target,target=drone,start=Time.time});
        }
        void DrawRecovery()
        {
            for(int i=links.Count-1;i>=0;i--)
            {
                var l=links[i];float k=(Time.time-l.start)/.33f;
                if(k>=1 || Calm){links.RemoveAt(i);continue;}
                var v=l.source-l.target;
                Quad(Finish.Return,(l.target+l.source)*.5f,new Vector2(v.magnitude/EffectPixel+2,12),
                    Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg,127,Cyan,new Vector4(k,0,0,0),LightLevel);
            }
        }

        void FieldLighting()
        {
            if(!Lit || !flightSurface || sim.R.over)return;
            var gate=sim.GateJunk;
            float remaining=(float)sim.Boss.shield;
            bool present=gate!=null && !gate.dead && (!sim.GateUp || remaining>0 || sim.SignatureArmor);
            if (present)
            {
                fieldCenter=PxToWorld(gate.x,gate.y);
                fieldRadius=GateVisHalf*1.33f;
                if (hadShield && (remaining<lastShield || shieldHitT>waveTime && shieldHitT>0))
                {
                    Vector3 d=PxToWorld(sim.R.ax,sim.R.ay)-fieldCenter;
                    strikeAt=Vector2.ClampMagnitude((Vector2)d/Mathf.Max(.01f,fieldRadius),.88f);
                    waveTime=Time.time;
                }
            }
            else if(hadShield){breakTime=Time.time;waveTime=Time.time;}
            hadShield=present;lastShield=remaining;
            float breaking=present?0:Mathf.Clamp01((Time.time-breakTime)/.42f);
            if(!present && (breaking>=1 || Calm))return;
            float age=Calm?1:Mathf.Clamp01((Time.time-waveTime)/.39f);
            float diameter=fieldRadius*2*(1+.33f*breaking)/EffectPixel;
            Quad(Finish.Shield,fieldCenter,Vector2.one*diameter,0,114,
                remaining>0?new Color(.59f,.77f,1):new Color(.18f,.83f,1),
                new Vector4(age,strikeAt.x,strikeAt.y,breaking),LightLevel*(present&&remaining<=0?.62f:.90f));
        }

        void GlassStrike(int x,int y,float age,float power,float radius)
        {
            if(!Lit || Calm || FlashMul<.9f || age<0 || age>=.46f || power<=glassPower)return;
            glassOrigin=new Vector4(x*PixW/(float)bpW,y*PixH/(float)bpH,age,radius);
            glassPower=power; glassAge=age;
        }
        void GlassView()
        {
            if(!Lit || !flightGlass || glassPower<=0 || glassAge>=.46f || sim.R.over || Calm || FlashMul<.9f)return;
            flightGlass.SetVector(GlassDisplay,new Vector4(PixW,PixH,t,glassPower));
            flightGlass.SetVector(GlassImpact,glassOrigin);
            Graphics.DrawTexture(ViewRect,pixRT,flightGlass,0);
        }
        internal bool BroadcastSurface(Rect rect,float age,bool closing)
        {
            if(!Lit || !flightGlass || Calm || FlashMul<.9f)return false;
            if(Event.current.type!=EventType.Repaint)return true;
            flightGlass.SetVector(GlassDisplay,new Vector4(PixW,PixH,age,.8f));
            Graphics.DrawTexture(rect,Texture2D.whiteTexture,flightGlass,closing?2:1);
            return true;
        }
    }
}
