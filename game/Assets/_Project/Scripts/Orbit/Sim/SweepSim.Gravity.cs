using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        public const int BinaryWell = 1, WhiteWell = 2;
        public const double EjectLife = 1.15, GravityEcho = 1.3;
        public sealed class GravityEvolution
        {
            public int mode, count;
            public double midX, midY, startAngle, separation, ax, ay, bx, by;
            public double released = -99, radius, speed;
            public readonly GravityShot[] shots = new GravityShot[24];
            public readonly HashSet<Junk> pierced = new HashSet<Junk>();
            public bool Binary => mode == BinaryWell;
            public bool White => mode == WhiteWell;
            public double PullScale => Binary ? .84 : White ? 1.12 : 1;
            public double ForceScale => Binary ? 1.09 : White ? 1.21 : 1;
            // White splits the boss bonus between the blast and a single piercing hit.
            public double GateBonus => Binary ? .045 : White ? .0225 : 0;

            public double Nearest(double x,double y,out double tx,out double ty)
            {
                double da=(x-ax)*(x-ax)+(y-ay)*(y-ay);
                double db=(x-bx)*(x-bx)+(y-by)*(y-by);
                tx=da<=db?ax:bx; ty=da<=db?ay:by;
                return Math.Min(da,db);
            }

            // Both the force field and the lens use these positions, including the final plunge.
            public void Orbit(double x,double y,double age)
            {
                double t=Math.Min(1,age/HoleDur);
                double collapse=1-t*t*(3-2*t);
                double a=startAngle + 2.25*t + 6.7*t*t*t;
                double distance=separation * (1-Math.Pow(t,2.35)) * (1-.23*t);
                double cx=x+(midX-x)*collapse, cy=y+(midY-y)*collapse;
                double u=Math.Cos(a)*distance, v=Math.Sin(a)*distance*.68;
                ax=cx+u; ay=cy+v; bx=cx-u; by=cy-v;
            }
        }

        public struct GravityShot
        {
            public int kind, id, species;
            public double x, y, dx, dy, delay;
        }

        void StartGravity()
        {
            var r=R; var g=r.gravity;
            g.mode=Lv("b_binary")>0 ? BinaryWell : Lv("b_white")>0 ? WhiteWell : 0;
            if (!g.Binary) return;
            // Prefer dense groups within reach. Sample at most 32 anchors even in endless mode.
            double x=r.hx,y=r.hy, size=RadK, range=PullR;
            bool Anchor(Junk d) => !d.dead && d.sig==0 && !d.BossConstruct && !d.charged && d.fade>=.35;
            double x1=x,y1=y,x2=x,y2=y;
            for(int side=0;side<2;side++)
            {
                double best=double.NegativeInfinity;
                int step=Math.Max(1,(r.junk.Count+31)/32);
                for(int i=0;i<r.junk.Count;i+=step)
                {
                    var d=r.junk[i]; if(!Anchor(d)) continue;
                    double dx=d.x-x,dy=d.y-y, distance=dx*dx+dy*dy;
                    if (distance>range*range) continue;
                    double gap=(d.x-x1)*(d.x-x1)+(d.y-y1)*(d.y-y1);
                    if (side==1 && gap<140*140*size*size) continue;
                    double score=-distance/(range*range)*(side==0?12:2);
                    foreach(var q in r.junk)
                    {
                        if (!Anchor(q)) continue;
                        double u=q.x-d.x,v=q.y-d.y;
                        if (u*u+v*v<80*80*size*size) score++;
                    }
                    if (score<=best) continue;
                    best=score;
                    if(side==0) { x1=d.x; y1=d.y; } else { x2=d.x; y2=d.y; }
                }
                if (double.IsNegativeInfinity(best)) { x1=x-92*size;y1=y+27*size;x2=x+92*size;y2=y-27*size;break; }
            }
            g.midX=(x1+x2)*.5;g.midY=(y1+y2)*.5;
            double vertical=(y1-y2)/.68;
            g.startAngle=Math.Atan2(vertical,x1-x2);
            g.separation=Math.Min(148*size,.5*Math.Sqrt((x1-x2)*(x1-x2)+vertical*vertical));
            g.Orbit(x,y,0);
        }

        void EjectCaptured()
        {
            var r=R;var g=r.gravity;
            g.count=Math.Min(g.shots.Length,r.packed.Count);
            if(g.count==0)return;
            g.speed=Math.Max(480,Bo*2.1)/EjectLife;
            g.pierced.Clear();
            var boss=GateJunk;
            double angle=boss!=null ? Math.Atan2(boss.y-r.hy,boss.x-r.hx) : r.t*1.91;
            for(int i=0;i<g.count;i++)
            {
                var d=r.packed[i*r.packed.Count/g.count];
                double a=angle+(i*2*Math.PI+(i==0?0:.44*Math.Sin(i*3.7)))/g.count;
                g.shots[i]=new GravityShot {kind=d.k,species=d.sp,id=d.id,x=r.hx,y=r.hy,dx=Math.Cos(a),dy=Math.Sin(a),delay=(i%4)*.055};
            }
        }

        void AdvanceEjecta(double dt)
        {
            var r=R;var g=r.gravity;
            if(g.count==0)return;
            double age=r.t-g.released;
            if (age<=0)return;
            int previous=dmgCat; dmgCat=HoleCat;
            for(int i=0;i<g.count;i++)
            {
                ref var f=ref g.shots[i];
                if (age <= f.delay) continue;
                double length=(Math.Min(age,EjectLife)-f.delay)*g.speed*EjectLife/(EjectLife-f.delay);
                double x=f.x,y=f.y;
                f.x=r.hx+f.dx*length;f.y=r.hy+f.dy*length;
                // Sweep the actual rendered segment. A large target can only be struck once per volley.
                foreach(var d in r.CurrentTargets)
                {
                    if(d.dead || d.fade<.35 || d.charged || BossObjective(d) || g.pierced.Contains(d))continue;
                    if(d.sig==GateSig && (!GateReady || SignatureArmor))continue;
                    double rr=JR(d)+8*RadK;
                    if(SegmentDistance2(d.x,d.y,x,y,f.x,f.y)>rr*rr)continue;
                    g.pierced.Add(d);
                    double damage = Pow * (16 + Math.Min(g.count,18)) * (1 + .35 * Lv("b_br"));
                    if (d.sig == GateSig) damage += g.GateBonus * d.max;
                    Hit(d, Math.Max(1,RoundP(damage)), 2, false);
                }
            }
            dmgCat=previous;
            if(age>=EjectLife){g.count=0;g.pierced.Clear();}
        }
    }
}
