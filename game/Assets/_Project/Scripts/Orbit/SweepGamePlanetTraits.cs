using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        readonly List<SpriteRenderer> traitLines = new List<SpriteRenderer>();
        int traitLineCount;
        static readonly Color CrystalLink = new Color(.38f, .78f, .92f, .48f);
        static readonly Color CrystalHot = new Color(.72f, .96f, 1f, 1f);

        void TraitStroke(Vector3 a, Vector3 b, Color color, int width = 1, int order = 8)
        {
            if (traitLineCount >= 360) return;
            a = EffectSnap(a); b = EffectSnap(b);
            while (traitLines.Count <= traitLineCount) traitLines.Add(Make(square, Vector3.zero, 1, Color.white, order));
            var sr = traitLines[traitLineCount++]; var delta = b-a;
            sr.enabled = true; sr.color = color; sr.sortingOrder = order;
            sr.transform.position = (a+b)*.5f;
            sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x)*Mathf.Rad2Deg);
            sr.transform.localScale = new Vector3(Mathf.Max(EffectPixel,delta.magnitude)/square.bounds.size.x, EffectPixel*width/square.bounds.size.y, 1);
        }

        Color PlanetTraitColor(Junk d, Color color, bool hit)
        {
            if (d.sig == 7) return Color.Lerp(color, CrystalHot, d.sigQueued ? .65f : .12f);
            if (d.spotHeld) return Color.Lerp(color, new Color(1f,.82f,.53f), .24f);
            return color;
        }

        void DrawPlanetTraits(SweepRun run)
        {
            traitLineCount=0;
            if (run != null && !run.over && (hud == null || !hud.lobby))
            {
                // Quiet physical links explain the group before the first shot.
                foreach (var d in run.junk)
                {
                    if (!d.dead && d.sig == 7)
                    {
                        var center=PxToWorld(d.x,d.y); float u=EffectPixel;
                        var c=new Color(.58f,.94f,1f,(float)d.fade*(d.sigQueued?1f:.8f));
                        // Small cut corners distinguish the connected crystals from ordinary ice.
                        for(int side=-1;side<=1;side+=2)
                        {
                            TraitStroke(center+new Vector3(side*7*u,3*u),center+new Vector3(side*5*u,5*u),c,1,113);
                            TraitStroke(center+new Vector3(side*7*u,-3*u),center+new Vector3(side*5*u,-5*u),c,1,113);
                        }
                    }
                    if (d.dead || d.sig != 7 || d.link1 == null || d.link1.dead) continue;
                    var a=PxToWorld(d.link1.x,d.link1.y); var b=PxToWorld(d.x,d.y);
                    var dir=(b-a).normalized; float trim=Mathf.Min((b-a).magnitude*.3f,EffectPixel*9);
                    a+=dir*trim; b-=dir*trim;
                    TraitStroke(a,b,new Color(CrystalLink.r,CrystalLink.g,CrystalLink.b,.75f*(float)d.fade),1,112);
                    float p=Mathf.Repeat((float)run.t*.65f-d.id*.1f,1);
                    var tip=Vector3.Lerp(a,b,p);
                    TraitStroke(tip,tip+dir*EffectPixel*2,new Color(.64f,.9f,1f,.7f),1,9);
                }
                // The bright pulse actually arrives when the next crystal breaks.
                foreach (var q in run.sigKills)
                {
                    if (q.j.dead || q.t > .14 || q.from == null) continue;
                    var a=PxToWorld(q.from.x,q.from.y); var b=PxToWorld(q.j.x,q.j.y);
                    float p=1-Mathf.Clamp01((float)q.t/.14f);
                    TraitStroke(a,b,new Color(.3f,.7f,1f,.3f),1,114);
                    TraitStroke(Vector3.Lerp(a,b,Mathf.Max(0,p-.32f)),Vector3.Lerp(a,b,p),CrystalHot,2,115);
                }
                foreach (var d in run.junk)
                {
                    if (d.dead || d.sig != 4) continue;
                    // Only an attacked vein shows its remaining material. No permanent labels.
                    if (d.hp >= d.max) continue;
                    var at=PxToWorld(d.x,d.y)+Vector3.down*EffectPixel*27;
                    for(int i=0;i<6;i++)
                    {
                        var p=at+Vector3.right*EffectPixel*(i*5-14);
                        TraitStroke(p,p+Vector3.right*EffectPixel*3,new Color(.08f,.1f,.14f,.95f),4,116);
                        TraitStroke(p,p+Vector3.right*EffectPixel*3,i<6-d.orePaid?new Color(1f,.65f,.24f):new Color(.28f,.3f,.34f),2,117);
                    }
                }
                if (sim.SpotOn)
                {
                    // Broken spiral filaments, in the same one-pixel grid as debris.
                    // Their outer edge matches the simulated collection radius.
                    float radius=(float)sim.SpotRadius/PxPerUnit, t=(float)run.t;
                    var center=PxToWorld(sim.SpotX,sim.SpotY);
                    for(int arm=0;arm<3;arm++) for(int i=0;i<42;i++)
                    {
                        if ((i+arm*3)%11==0) continue;
                        float p=i/42f,p2=(i+1)/42f;
                        float a=arm*Mathf.PI*2/3+t*.65f-p*4.4f;
                        float b=arm*Mathf.PI*2/3+t*.65f-p2*4.4f;
                        float r=radius*Mathf.Lerp(.13f,1,p),r2=radius*Mathf.Lerp(.13f,1,p2);
                        var v=center+new Vector3(Mathf.Cos(a)*r,-Mathf.Sin(a)*r*(float)SweepSim.Tilt);
                        var w=center+new Vector3(Mathf.Cos(b)*r2,-Mathf.Sin(b)*r2*(float)SweepSim.Tilt);
                        float pulse=.5f+.5f*Mathf.Sin(p*9+t*3+arm);
                        TraitStroke(v,w,new Color(1f,.58f,.25f,(.32f+.3f*pulse)*(1-p*.35f)),i%5==0?2:1,9);
                    }
                    for(int i=0;i<18;i++)
                    {
                        float p=Mathf.Repeat(i/18f-t*.16f,1),a=i*2.39996f+t*.8f+(1-p)*3;
                        var v=center+new Vector3(Mathf.Cos(a)*radius*p,-Mathf.Sin(a)*radius*p*(float)SweepSim.Tilt);
                        var dir=(center-v).normalized;
                        TraitStroke(v,v+dir*EffectPixel*3,new Color(1f,.84f,.5f,.45f+.35f*p),1,111);
                    }
                    // A compact reward marker, not an instruction panel.
                    var tag=center+Vector3.up*(radius*(float)SweepSim.Tilt+EffectPixel*10)-Vector3.right*EffectPixel*7;
                    string[] glyph={"1010111","0100001","1010111","0000100","0000111"};
                    for(int y=0;y<5;y++)for(int x=0;x<7;x++)if(glyph[y][x]=='1')
                    {
                        var p=tag+new Vector3(x*2*EffectPixel,-y*2*EffectPixel);
                        TraitStroke(p,p+Vector3.right*EffectPixel,new Color(1f,.82f,.49f,.9f),2,114);
                    }
                }
            }
            for(int i=traitLineCount;i<traitLines.Count;i++)traitLines[i].enabled=false;
        }

        void PlanetTraitEvent(SwEvent e)
        {
            var at=EffectSnap(PxToWorld(e.x,e.y)); float u=EffectPixel;
            if(e.k==72)
            {
                int hop=(int)e.v;
                PixelStroke(at-Vector3.right*u*3,at+Vector3.right*u*3,CrystalHot,.12f,2,121);
                for(int i=0;i<6;i++)
                {
                    float angle=(i+hop*.13f)*Mathf.PI/3;
                    var dir=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle));
                    var p=PixelStroke(at+dir*u*3,at+dir*u*5,new Color(.4f,.86f,1f,.9f),.23f,1,120);
                    if(p!=null)p.v=dir*u*24;
                }
                SurfaceFlash(at,u*21,LightElectric,.65f,.16f);
                OrbitSfx.PlayPitch("tick",.35f,1.25f+hop*.12f);
            }
            else if(e.k==4)
            {
                int count=1;int.TryParse(e.text,out count);count=Mathf.Clamp(count,1,6);
                if(sim.R!=tallyRun){tallyRun=sim.R;runTally=0;}runTally+=e.v;
                var label=pops.FindLast(p=>p.baseText=="ore" && p.age<1.15f && (p.px-new Vector2((float)e.x,(float)e.y-34)).sqrMagnitude<120*120);
                if(label==null){label=new Pop {baseText="ore",c=new Color(1f,.83f,.5f),size=17};while(pops.Count>=6)pops.RemoveAt(0);pops.Add(label);}
                label.val+=e.v;label.text=(Loc.En?"Ore +":"광석 +")+KNum.Fmt(label.val);label.age=0;
                label.px=new Vector2((float)e.x,(float)e.y-34);
                for(int i=0;i<count*3;i++)
                {
                    float a=(i+.3f)*2.39996f;
                    var dir=new Vector3(Mathf.Cos(a),Mathf.Sin(a));
                    var p=Add(square,at+dir*u*4,u*(i%3==0?3:2),i%2==0?new Color(1f,.68f,.2f):new Color(1f,.94f,.65f),2,1.6f+i*.025f);
                    p.v=dir*u*(75+i%4*12);p.sr.sortingOrder=123;
                }
                for(int i=0;i<5;i++)
                {
                    float a=i*Mathf.PI*2/5;var dir=new Vector3(Mathf.Cos(a),Mathf.Sin(a));
                    var p=PixelStroke(at+dir*u*5,at+dir*u*9,new Color(1f,.75f,.4f),.16f,1,122);
                    if(p!=null)p.v=dir*u*30;
                }
                SurfaceFlash(at,u*30,LightGold,.65f,.16f);
                OrbitSfx.PlayPitch("pick",.55f,1f+count*.08f);
            }
            else if(e.k==5)
            {
                PopAt(e.x,e.y-17,Loc.En?"Salvage ×2":"고철 ×2",new Color(1f,.78f,.46f),14);
            }
        }
    }
}
