using System;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        // Native-pixel coordinates are shared by the drawn projectile and its spill
        // on nearby debris. Reuse the scene's light budget and honour reduced flashes.
        struct AttackReflection
        {
            public Vector2Int from,to;
            public float width,strength;
        }
        readonly AttackReflection[] attackReflections=new AttackReflection[4];
        int reflectionCount;
        void ReflectAttack(Vector2Int p,double width,double power,Vector2Int? from=null)
        {
            if(reflectionCount==attackReflections.Length || !laserSurfaceLighting || power<=.01)return;
            float strength=(float)power*(GentleHazards?.38f:1)*Mathf.Min(1,FlashMul);
            if(strength<.01f)return;
            attackReflections[reflectionCount++]=new AttackReflection {
                from=from??p,to=p,width=(float)width,strength=strength
            };
        }
        void LightNearbyScrap(ref int slot)
        {
            float unit=cam.orthographicSize*2/bpH;
            var origin=cam.transform.position-new Vector3(bpW*.5f*unit,bpH*.5f*unit,0);
            Vector3 World(Vector2Int p)=>origin+new Vector3(p.x*unit,p.y*unit,0);
            for(int i=0;i<reflectionCount && slot<LaserLightLimit;i++){
                ref var lamp=ref attackReflections[i];
                var tint=sim.PatrolVisible ? SignatureInk[sim.BossRank] : SignatureColor;
                WriteSurfaceLight(slot++,World(lamp.from),World(lamp.to),unit*lamp.width,tint,lamp.strength,.06f);
            }
        }

        SpriteRenderer signatureShade;
        Sprite signatureShadeSprite;

        // Put the dimmer behind the animated hull and the reticle. A single reusable
        // quad also avoids repainting the entire 960 x 540 effect buffer a second time.
        void DrawSignatureBackdrop()
        {
            if(signatureShade==null) {
                var white=Texture2D.whiteTexture;
                signatureShadeSprite=Sprite.Create(white,new Rect(0,0,white.width,white.height),
                    new Vector2(.5f,.5f),white.width,0,SpriteMeshType.FullRect);
                signatureShade=Make(signatureShadeSprite,Vector3.zero,1,Color.white,178);
            }
            var b=sim.Boss;
            float focus=b.phase==1?Ramp(b.t,0,SweepSim.BossEntrySeconds):1;
            if(b.phase==3) {
                // Do not let background debris return to full contrast in front of a diving attack.
                double hold=b.success?.12:sim.IsOuterSignature?.04:sim.BossImpactAt;
                focus=1-Ramp(b.t,hold,hold+.68);
            }
            signatureShade.enabled=focus>0;
            signatureShade.color=new Color(.012f,.029f,.071f,.40f*focus);
            float height=cam.orthographicSize*2.12f;
            var view=cam.transform.position;
            signatureShade.transform.position=new Vector3(view.x,view.y,0);
            signatureShade.transform.localScale=new Vector3(height*cam.aspect,height,1);
        }

        // Short, intermittent shorts on the disabled hull. The centre stays free to aim at.
        void DrawStagger(Vector2Int c,BossPatternState b)
        {
            double age=b.t;
            if(age<.23 || age>SweepSim.StunSeconds-.035)return;
            float radius=Mathf.Clamp(GateVisHalf*270/cam.orthographicSize,39,88);
            for(int side=0;side<2;side++){
                double beat=(age-.23+side*.21)/.54;
                int index=(int)beat;
                double t=beat-index;
                if(t>.63)continue;
                double a=side*Math.PI+(.72-index*.59);
                int x=c.x+RoundPx(Math.Cos(a)*radius*.60),y=c.y+RoundPx(Math.Sin(a)*radius*.51);
                var origin=new Vector2Int(x,y);
                var dest=new Vector2Int(c.x+RoundPx(Math.Cos(a+.56)*radius*.82),
                    c.y+RoundPx(Math.Sin(a+.56)*radius*.77));
                double alpha=(1-t/.63)*Math.Min(1,(SweepSim.StunSeconds-age)*4);
                int seed=side*117+index*13+(GentleHazards?0:(int)(t*5));
                BrokenWire(origin,dest,seed,BPOk,alpha);
                if(!GentleHazards)MetalSparks(origin,a,t*.54,BPOk,seed/8,6,34);
            }
        }

        void BrokenWire(Vector2Int a,Vector2Int b,int seed,Color32 ink,double alpha)
        {
            if(alpha<=0)return;
            int x=a.x,y=a.y;
            for(int i=1;i<=7;i++){
                int u=a.x+(b.x-a.x)*i/7,v=a.y+(b.y-a.y)*i/7;
                if(i<7){
                    u+=Fleck(i,seed)%11-5;
                    v+=Fleck(seed,i+3)%11-5;
                }
                BLine(x,y,u,v,FadeInk(BPInk,alpha*.85),4);
                BLine(x,y,u,v,FadeInk(ink,alpha),2);
                if(i%2!=0)BLine(x,y,u,v,FadeInk(BPWhite,alpha));
                x=u;y=v;
            }
        }

        // Fragments keep their direction and decelerate between frames instead of re-rolling.
        void MetalSparks(Vector2Int p,double angle,double age,Color32 ink,int seed,int count,int reach)
        {
            if(age<0 || age>.42)return;
            double t=age/.42;
            double speed=1-(1-t)*(1-t);
            for(int i=0;i<count;i++) {
                int hash=Fleck(i,seed);
                double a=angle+((hash%99)-49)*.022;
                double d=reach*(.44+(hash%59)*.01)*speed;
                int x=p.x+RoundPx(d*Math.Cos(a)),y=p.y+RoundPx(d*Math.Sin(a)-t*t*reach*.28);
                double len=(1-t)*(4+hash%13);
                BLine(x,y,x-RoundPx(len*Math.Cos(a)),y-RoundPx(len*Math.Sin(a)),FadeInk(ink,1-t),1+hash%2);
                BRect(x-1,y-1,2,2,FadeInk(BPWhite,1-t));
            }
        }
    }
}
