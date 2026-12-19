using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        Material gravitySurface;
        SpriteRenderer gravityView;
        MaterialPropertyBlock gravityProps;
        readonly SpriteRenderer[] jetBodies = new SpriteRenderer[24], jetFlares = new SpriteRenderer[24], jetTails = new SpriteRenderer[24];
        static readonly int GravityPhaseId=Shader.PropertyToID("_Phase");
        static readonly int GravityShapeId=Shader.PropertyToID("_Shape");
        static readonly int GravityGridId=Shader.PropertyToID("_Grid");
        SweepRun gravityAudioRun;
        double gravityLastAge = -1;

        bool DrawGravityEvolution(SweepRun r)
        {
            var g=r.gravity;
            double elapsed=r.t-g.released;
            bool live=!r.over && g.mode!=0 && (r.holding || elapsed>=0 && elapsed<SweepSim.GravityEcho);
            if (gravityView) gravityView.enabled=live;
            if (!live)
            {
                if(gravityAudioRun!=null) { HideEjecta(0);gravityAudioRun=null; }
                return false;
            }
            if(gravityProps==null)
            {
                gravityProps=new MaterialPropertyBlock();
                gravitySurface=LoadSurface("vfx/GravityEvolution");
            }
            if (r.holding && (gravityAudioRun!=r || r.holdT < gravityLastAge))
                OrbitSfx.Play("gravity_wind",g.Binary?.63f:.4f,.4f,.02f);
            gravityAudioRun=r;
            gravityLastAge=r.holding?r.holdT:SweepSim.HoleDur;
            DrawEjecta(r);
            if(!gravitySurface) return false;
            if(!gravityView)
            {
                gravityView=Make(square,Vector3.zero,1,Color.white,7);
                gravityView.sharedMaterial=gravitySurface;
            }
            // Keep the holes behind the junk. The short release wave crosses it below the boss telegraphs.
            gravityView.gameObject.layer=r.holding ? sceneryLayer : 0;
            gravityView.sortingOrder=r.holding ? 7 : 126;
            float u=EffectPixel;
            Vector3 center=PxToWorld(r.hx,r.hy), delta=Vector3.zero;
            if(g.Binary && r.holding)
            {
                var first=PxToWorld(g.ax,g.ay);
                var second=PxToWorld(g.bx,g.by);
                center=(first+second)*.5f;
                delta=(first-second)*(.5f/u);
            }
            float load=HoleLoad(r);
            float core=(g.Binary?16:22)+load*(g.Binary?7:12);
            float radius=(float)g.radius/(PxPerUnit*u);
            float margin=r.holding?core*5.7f:Mathf.Max(165,radius+78);
            float w=2*Mathf.Ceil(margin+Mathf.Abs(delta.x)),h=2*Mathf.Ceil(margin+Mathf.Abs(delta.y));
            gravityView.transform.position=EffectSnap(center);
            gravityView.transform.localScale=new Vector3(w,h,1)*(u/square.bounds.size.x);
            float power=Calm?.34f:Mathf.Min(1,FlashMul);
            gravityProps.SetVector(GravityGridId,new Vector4(w,h,delta.x,delta.y));
            gravityProps.SetVector(GravityPhaseId,new Vector4((float)r.holdT,r.holding?-1:(float)elapsed,g.White?1:0,power));
            gravityProps.SetVector(GravityShapeId,new Vector4(core,radius,Calm?.28f:1,sim.Boss.phase==2?.5f:1));
            gravityView.SetPropertyBlock(gravityProps);
            return true;
        }

        void HideEjecta(int first)
        {
            for(int i=first;i<jetBodies.Length && jetBodies[i];i++)
                jetBodies[i].enabled=jetFlares[i].enabled=jetTails[i].enabled=false;
        }

        void DrawEjecta(SweepRun r)
        {
            var g=r.gravity;
            float age=(float)(r.t-g.released);
            int count=g.White && !r.holding ? g.count : 0;
            HideEjecta(count);
            for(int i=0;i<count;i++)
            {
                var f=g.shots[i];
                if(!jetBodies[i])
                {
                    jetBodies[i]=Make(junkArt[0],Vector3.zero,1,Color.white,131);
                    jetFlares[i]=NovaPixel(130);jetTails[i]=NovaPixel(129);
                }
                float flight=age-(float)f.delay;
                if(flight<=0)
                {
                    jetBodies[i].enabled=jetTails[i].enabled=jetFlares[i].enabled=false;
                    continue;
                }
                Sprite icon=f.species>=0 ? SpeciesPx(f.species) : null;
                if(!icon)icon=JunkPx(f.kind,f.id);
                if(!icon)icon=junkArt[Mathf.Abs(f.id%junkArt.Length)];
                float u=EffectPixel,fade=Mathf.Clamp01(((float)SweepSim.EjectLife-age)*7);
                var head=EffectSnap(PxToWorld(f.x,f.y));
                var dir=new Vector3((float)f.dx,-(float)f.dy,0);
                var body=jetBodies[i];body.enabled=true;body.sprite=icon;
                body.transform.SetPositionAndRotation(head,Quaternion.Euler(0,0,i*67+age*(i%2==0?440:-440)));
                body.transform.localScale=Vector3.one*((16+i%5)*u/Mathf.Max(.001f,FullW(icon)));
                body.color=new Color(1,1,1,fade);
                float length=Mathf.Min((float)g.speed*flight/PxPerUnit,(31+i%5*4)*u);
                NovaSegment(jetTails[i],head,head-dir*length,3*u,new Color(.08f,.72f,1,.76f*fade));
                NovaSegment(jetFlares[i],head+dir*5*u,head-dir*length*.58f,5*u,new Color(.8f,1,1,.94f*fade));
            }
        }
    }
}
