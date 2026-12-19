using System;
using System.Collections.Generic;
namespace SalvageRun.Orbit.Sim {
    // Shared by the live player and deterministic review tools. No save-state ownership.
    public sealed class SweepAutoAim {
        SweepRun run;
        Junk target, banned;
        double retarget, banTime, stalled;
        int lastHp;
        bool clusters, value;
        readonly List<Junk> candidates = new List<Junk>();
        public Junk Target => target;
        public void Reset() { run=null;target=banned=null;retarget=banTime=stalled=0; }
        public bool Tick(SweepSim sim, double dt, ref double x, ref double y) {
            if (sim.R != run) { Reset();run=sim.R; }
            if (run==null || run.over) return false;
            dt=Math.Max(0,dt);
            double step=(sim.Lv("auto_speed")>0?380:290)*dt*sim.AutoAimFactor;
            Junk boss=sim.GateUp && sim.Lv("auto_boss")>0?sim.GateJunk:null;
            if(boss!=null) {
                target=boss; retarget=stalled=0;
                Move(ref x,ref y,boss.x,boss.y,step);
                return true;
            }
            retarget-=dt;banTime-=dt;
            if(target!=null && (target.charged || target.sig==SweepSim.GateSig || sim.BossObjective(target)))target=null;
            if(target!=null && !target.dead) {
                double dx=target.x-x,dy=target.y-y;
                if(target.hp<lastHp){lastHp=target.hp;stalled=0;}
                else if(dx*dx+dy*dy<24*24)stalled+=dt;
                if(stalled>2){banned=target;banTime=4;target=null;retarget=0;}
            }
            if(retarget<=0 || target==null || target.dead || target.fade<.5) {
                retarget=sim.Lv("auto_scan")>0?.6:.9; candidates.Clear();
                clusters=sim.Lv("auto_cluster")>0; value=sim.Lv("auto_value")>0;
                bool low=sim.Lv("auto_fuel")>0 && run.fuel<=run.max*.3;
                bool salvage=sim.Lv("auto_hazard")>0 && !sim.GateUp;
                Junk nearest=null, fuel=null, cache=null, hazard=null;
                double near=double.MaxValue, fuelDist=double.MaxValue, cacheDist=double.MaxValue;
                foreach(var d in run.junk) {
                    if(d.dead || d.charged || d.fade<.5 || d.sig==SweepSim.GateSig || sim.BossObjective(d) || banTime>0 && d==banned)continue;
                    candidates.Add(d);double dx=d.x-x,dy=d.y-y,dist=dx*dx+dy*dy;
                    if(salvage && d==run.ThreatTarget)hazard=d;
                    if(dist<near){near=dist;nearest=d;}
                    if(salvage && (d.cargoCache || d.k==SweepSim.Vault || d.sig==2)) {
                        double score=d.cargoCache?dist:dist+1e9;
                        if(score<cacheDist){cacheDist=score;cache=d;}
                    }
                    if(low && (d.k==SweepSim.Fuel || d.att==Att.FuelPod) && dist<fuelDist){fuelDist=dist;fuel=d;}
                }
                Junk best=fuel??hazard??cache??nearest;
                if(fuel==null && hazard==null && cache==null && best!=null && (clusters||value)) {
                    double score=Score(best,x,y);
                    // Sample dense fields evenly. Keep the nearest candidate in sparse fields.
                    int stride=Math.Max(1,(candidates.Count+39)/40);
                    for(int i=0;i<candidates.Count;i+=stride){double v=Score(candidates[i],x,y);if(v>score){score=v;best=candidates[i];}}
                    if(target!=null && !target.dead && target.fade>=.5 && target!=banned && score<Score(target,x,y)*1.35)best=target;
                }
                if(target!=best){target=best;stalled=0;lastHp=target==null?0:target.hp;}
            }
            if(target==null)return false;
            Move(ref x,ref y,target.x,target.y,step);return true;
        }
        double Score(Junk c,double x,double y){
            int count=1;
            if(clusters) foreach(var d in candidates){if(d==c)continue;double dx=d.x-c.x,dy=d.y-c.y;if(dx*dx+dy*dy<3600)count++;}
            double bonus=value?1+Math.Log(1+SweepSim.Types[c.k].val)*.3:1;
            double ax=c.x-x,ay=c.y-y;return count*bonus/(1+Math.Sqrt(ax*ax+ay*ay)/160);
        }
        static void Move(ref double x,ref double y,double tx,double ty,double step){double dx=tx-x,dy=ty-y,d=Math.Sqrt(dx*dx+dy*dy),k=d<.001?1:Math.Min(1,step/d);x+=dx*k;y+=dy*k;}
    }
}
