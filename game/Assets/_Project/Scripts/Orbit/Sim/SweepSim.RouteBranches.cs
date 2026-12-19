using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // Two optional short branches. Only incompatible firing/targeting modes exclude each other.
        public static readonly Dictionary<int,string[]> RouteBranches = new Dictionary<int,string[]>
        {
            {0,new[]{"path_drone_focus","path_drone_focus_up","path_drone_spread","path_drone_spread_up"}},
            {1,new[]{"b_binary","b_white"}},
            {2,new[]{"n_hyper","n_sun"}},
            {3,new[]{"path_laser_focus","path_laser_focus_up","path_laser_sweep","path_laser_sweep_up"}},
            {6,new[]{"path_mine_stick","path_mine_stick_up","path_mine_chain","path_mine_chain_up"}},
            {7,new[]{"path_frost_hold","path_frost_hold_up","path_frost_spread","path_frost_spread_up"}},
            {11,new[]{"path_salvo_focus","path_salvo_focus_up","path_salvo_spread","path_salvo_spread_up"}}
        };
        public static int RouteBranchSlot(int stat) =>
            stat < 0 || stat >= NodeCount ? -1 : BranchIndex[stat];
        public static bool ExclusiveRouteBranches(int route)=>route==0||route==1||route==2||route==3||route==11;
        public static bool AwakeningFork(int stat) => RouteBranchSlot(stat) >= 0 && RouteBranches[SkillRoute(stat)].Length == 2;
        public bool RouteBranchBlocked(int stat)
        {
            int slot=RouteBranchSlot(stat),route=SkillRoute(stat);
            if (slot < 0 || !ExclusiveRouteBranches(route)) return false;
            var branches = RouteBranches[route];
            int depth = branches.Length / 2;
            return Lv(branches[slot < depth ? depth : 0]) > 0;
        }
        static void ConfigureRouteBranches()
        {
            foreach (string id in RouteBranches[1])
            {
                RetiredIds.Remove(id);
                ZonePlan[id] = 10;
                Layout[id] = new TreeSpot { par="b_after", tile=1 };
                IconAlias[id] = "b_n";
            }
            foreach (string id in RouteBranches[2])
            {
                RetiredIds.Remove(id);
                ZonePlan[id] = 11;
                Layout[id] = new TreeSpot { par="n_twin", tile=1 };
                IconAlias[id] = id == "n_sun" ? "n_seed" : "n_blast";
            }
            foreach(var pair in RouteBranches)
            {
                var ids=new List<string>(SkillRoutes[pair.Key]);ids.AddRange(pair.Value);SkillRoutes[pair.Key]=ids.ToArray();
            }
        }
        Junk branchLaserTarget;
        int branchLaserHits;
        double branchLaserTime=-10,volleyModePower=1;
        bool secondaryLaser;
        readonly HashSet<Junk> salvoTargets=new HashSet<Junk>();
        void ResetBranchCombat(){branchLaserTarget=null;branchLaserHits=0;branchLaserTime=-10;volleyModePower=1;secondaryLaser=false;salvoTargets.Clear();}

        Junk BranchDroneTarget(Drone drone,Junk fallback)
        {
            bool focus=Lv("path_drone_focus")>0,spread=Lv("path_drone_spread")>0;
            if(!focus&&!spread)return fallback;
            Junk best=null;double score=double.MaxValue;
            foreach(var d in R.junk)
            {
                if(d.dead||d.k==Fuel||d.k==Tank||d.att==Att.FuelPod||d.att==Att.Det||d.sig==GateSig&&!GateReady)continue;
                double x=d.x-(focus?R.ax:drone.x),y=d.y-(focus?R.ay:drone.y),dd=x*x+y*y;
                if(dd>(focus?180*180:Reach*Reach))continue;
                if(!focus&&(d.sig==GateSig||Types[d.k].big&&Lv("d_grade")<2||d.hp>DroneDmg&&Lv("d_grade")==0))continue;
                if(spread){bool reserved=false;foreach(var other in R.drones)if(other!=drone&&other.branchTarget==d){reserved=true;break;}if(reserved)continue;}
                double candidate=focus&&Types[d.k].big?dd*.01:dd;
                if(candidate<score){score=candidate;best=d;}
            }
            // Distributed drones wait for a free target rather than wasting an attack on a reserved one.
            drone.branchTarget=best;
            return best;
        }
        double FocusedLaserDamage()
        {
            if(secondaryLaser||Lv("path_laser_focus")==0)return 1;
            Junk target=null;double nearest=double.MaxValue;
            foreach(var d in R.junk){double dx=d.x-R.ax,dy=d.y-R.ay,dd=dx*dx+dy*dy;if(!d.dead&&dd<nearest&&dd<=Math.Pow(LaserR+JR(d),2)){target=d;nearest=dd;}}
            if(target==null){branchLaserTarget=null;branchLaserHits=0;return 1;}
            branchLaserHits=target==branchLaserTarget&&R.t-branchLaserTime<=2?branchLaserHits+1:0;
            branchLaserTarget=target;branchLaserTime=R.t;
            return (Lv("path_laser_focus_up")>0?1.3:1)*(1+Math.Min(1,.2*branchLaserHits));
        }
        void Laser()
        {
            if(Lv("path_laser_sweep")==0||secondaryLaser){LaserCore();return;}
            LaserOrigin(R.ax,R.ay,out double sx,out double sy);
            double dx=R.ax-sx,dy=R.ay-sy;
            for(int i=0;i<3;i++)
            {
                double angle=(i-1)*.14,c=Math.Cos(angle),s=Math.Sin(angle);
                R.pend.Add(new Blast {laserSweep=true,x=sx+dx*c-dy*s,y=sy+dx*s+dy*c,t=.01+i*.09,powerScale=wMul*(Lv("path_laser_sweep_up")>0?.6:.45)});
            }
        }
        void SweepLaserPulse(Blast pulse)
        {
            double x=R.ax,y=R.ay,power=wMul;int category=dmgCat;
            try{R.ax=pulse.x;R.ay=pulse.y;wMul=pulse.powerScale;dmgCat=1;LaserCore();}
            finally{R.ax=x;R.ay=y;wMul=power;dmgCat=category;}
        }
        void QueueMineChain(Blast source)
        {
            if(Lv("path_mine_chain")==0)return;
            double radius=Lv("path_mine_chain_up")>0?130:80;
            foreach(var mine in R.mines)
            {
                double dx=mine.x-source.x,dy=mine.y-source.y;
                if(mine.chainDelay<0&&dx*dx+dy*dy<=radius*radius)mine.chainDelay=MineChainSeconds;
            }
        }
        double ExtendedFreeze(Junk d,double initial)
        {
            if(Lv("path_frost_hold")==0||d.frz<=0)return Math.Max(d.frz,initial);
            double extra=Lv("path_frost_hold_up")>0?1:.6,cap=Lv("path_frost_hold_up")>0?6:4;
            return Math.Max(initial,Math.Min(cap,d.frz+extra));
        }
        void SpreadFreeze(Junk from)
        {
            if(Lv("path_frost_spread")==0||from.frz<=0)return;
            double radius=Lv("path_frost_spread_up")>0?80:55,hold=Lv("path_frost_spread_up")>0?1:.6;
            foreach(var d in R.junk)
            {
                double dx=d.x-from.x,dy=d.y-from.y;
                if(d.dead||d==from||dx*dx+dy*dy>radius*radius)continue;
                if(d.frz<hold){d.frz=hold;Emit(SwEv.Shatter,d.x,d.y,0,1);}
            }
        }
        bool PickBranchedSalvo(out double x,out double y)
        {
            bool focus=Lv("path_salvo_focus")>0;
            if(!focus&&Lv("path_salvo_spread")==0)return PickNear(EX,EY,Math.Max(420,Bo),out x,out y);
            double cx=focus?R.ax:EX,cy=focus?R.ay:EY,rad=focus?100:Math.Max(420,Bo);
            Junk best=null;double score=double.MaxValue;
            for(int pass=0;pass<2&&best==null;pass++)
            {
                foreach(var d in R.junk)
                {
                    double dx=d.x-cx,dy=d.y-cy,dd=dx*dx+dy*dy;
                    if(d.dead||d.sig==GateSig&&!GateReady||dd>rad*rad||!focus&&salvoTargets.Contains(d))continue;
                    if(dd<score){score=dd;best=d;}
                }
                if(best==null&&!focus)salvoTargets.Clear();
            }
            x=best==null?cx:best.x;y=best==null?cy:best.y;
            if(best!=null&&!focus)salvoTargets.Add(best);
            return best!=null;
        }
    }
}
