using System;
using System.Collections.Generic;
namespace SalvageRun.Orbit.Sim {
    // Shared by the live player and deterministic review tools. No save-state ownership.
    public sealed class SweepAutoAim {
        SweepRun run;
        Junk target, banned;
        double retarget, banTime, stalled;
        int lastHp;
        readonly List<Junk> candidates = new List<Junk>();
        public Junk Target => target;
        public void Reset() { run=null;target=banned=null;retarget=banTime=stalled=0; }
        public bool Tick(SweepSim sim, double dt, ref double x, ref double y) {
            if (sim.R != run) { Reset();run=sim.R; }
            if (run==null || run.over) return false;
            dt=Math.Max(0,dt);
            if(sim.GateUp && sim.GateJunk!=null) {double gx=sim.GateJunk.x,gy=sim.GateJunk.y;Move(ref x,ref y,gx,gy,dt);return true;}
            retarget-=dt;banTime-=dt;
            if(target!=null && !target.dead) {
                double dx=target.x-x,dy=target.y-y;
                if(target.hp<lastHp){lastHp=target.hp;stalled=0;}
                else if(dx*dx+dy*dy<24*24)stalled+=dt;
                if(stalled>2){banned=target;banTime=4;target=null;retarget=0;}
            }
            if(retarget<=0 || target==null || target.dead || target.fade<.5) {
                retarget=.6;candidates.Clear();
                Junk nearest=null;double near=double.MaxValue;
                foreach(var d in run.junk) {
                    if(d.dead || d.fade<.5 || banTime>0 && d==banned)continue;
                    candidates.Add(d);double dx=d.x-x,dy=d.y-y,dist=dx*dx+dy*dy;
                    if(dist<near){near=dist;nearest=d;}
                }
                Junk best=nearest;double score=best==null?-1:Score(best,x,y);
                // Sample only living debris, evenly. Always include nearest: sparse fields cannot be missed.
                int stride=Math.Max(1,(candidates.Count+39)/40);
                for(int i=0;i<candidates.Count;i+=stride){double value=Score(candidates[i],x,y);if(value>score){score=value;best=candidates[i];}}
                if(target!=null && !target.dead && target.fade>=.5 && target!=banned && score<Score(target,x,y)*1.35)best=target;
                if(target!=best){target=best;stalled=0;lastHp=target==null?0:target.hp;}
            }
            if(target==null)return false;
            Move(ref x,ref y,target.x,target.y,dt);return true;
        }
        double Score(Junk c,double x,double y){
            int count=0;foreach(var d in candidates){double dx=d.x-c.x,dy=d.y-c.y;if(dx*dx+dy*dy<3600)count++;}
            double ax=c.x-x,ay=c.y-y;return count/(1+Math.Sqrt(ax*ax+ay*ay)/160);
        }
        static void Move(ref double x,ref double y,double tx,double ty,double dt){double dx=tx-x,dy=ty-y,d=Math.Sqrt(dx*dx+dy*dy),k=d<.001?1:Math.Min(1,380*dt/d);x+=dx*k;y+=dy*k;}
    }
}
