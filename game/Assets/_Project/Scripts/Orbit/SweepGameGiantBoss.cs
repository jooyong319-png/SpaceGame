using System;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        SpriteRenderer gasCanister;
        readonly SpriteRenderer[] vortexScrap=new SpriteRenderer[8];
        void HideVortexScrap()
        {
            if(gasCanister!=null)gasCanister.enabled=false;
            for(int i=0;i<vortexScrap.Length;i++)
                if(vortexScrap[i]!=null)vortexScrap[i].enabled=false;
        }
        void DrawVortexScrap(int i,double a,double r,float zoom)
        {
            if(zoom<.03f)return;
            var scrap=vortexScrap[i];
            if(scrap==null){
                var item=JunkPx(i%3==0?SweepSim.Sat:SweepSim.Chip,i);
                if(item==null)return;
                vortexScrap[i]=scrap=Make(item,Vector3.zero,1,Color.white,189);
            }
            float unit=cam.orthographicSize*2/bpH;
            var mid=PxToWorld(sim.GateJunk.x,sim.GateJunk.y);
            var offset=new Vector3(RoundPx(Math.Cos(a)*r),RoundPx(Math.Sin(a)*r*.66),0);
            scrap.enabled=true;
            scrap.transform.SetPositionAndRotation(mid+unit*offset,Quaternion.Euler(0,0,(float)(a*138)));
            float width=zoom*(i%3==0?33:26);
            scrap.transform.localScale=Vector3.one*(unit*width/scrap.sprite.bounds.size.x);
        }
        void DrawGreatSpot(BossPatternState b,Vector2Int c)
        {
            if(b.phase==3&&b.success){
                CoreBurst(c.x,c.y,(float)b.t,78);
                Shards(c.x,c.y,b.t,ReactorHeat,67);return;
            }
            if(b.phase==3&&b.t>sim.BossImpactAt)return;
            double time=sim.R.t,k=Ramp(SectorPose(b),.36,1);
            double shot=Incoming(b),pressure=b.phase==2?b.t/b.duration:b.phase==3?1:0;
            double collapse=b.signature.progress;
            if(k==0)return;
            // Hydraulic rails bridge the halves. Locking collars stay outside the eye.
            float unlock=b.phase==3?Ramp(b.t,0,.25):0;
            for(int side=-1;side<=1;side+=2) {
                for(int row=-1;row<=1;row+=2) {
                    int x=c.x+side*RoundPx(k*(68+pressure*12))+row*10;
                    int y=c.y-side*RoundPx(k*(35+pressure*6))+row*18;
                    int u=c.x+row*10+side*RoundPx(58*unlock);
                    int v=c.y+row*18-side*RoundPx(29*unlock);
                    BLine(x,y,u,v,BPInk,12);BLine(x,y,u,v,Alloy,8);
                    BLine(x,y+2,u,v,BPLight,2);
                    BLine(x,y,x-side*17,y+side*9,Carbon,14);
                    BLine(x,y,x-side*17,y+side*9,Rust,9);
                    BLine(x,y+2,x-side*17,y+side*9+2,BPGold,2);
                }
            }
            // Three interleaved streams. The eye contracts as sustained fire cuts the intake.
            for(int i=0;i<121*(1-unlock);i++){
                double f=(i*.618-time*.54)%1;if(f<0)f+=1;
                double a=time*3+i%3*2.094+f*4+(i%7)*.075;
                double r=(24+f*f*125)*k*(1-.39*collapse);
                int x=c.x+RoundPx(Math.Cos(a)*r);
                int y=c.y+RoundPx(Math.Sin(a)*r*.64);
                int u=c.x+RoundPx(Math.Cos(a+.24)*r*.9);
                int v=c.y+RoundPx(Math.Sin(a+.24)*r*.58);
                var ink=i%5==0?BPGold:i%3==0?Rust:ReactorHeat;
                BLine(x,y,u,v,FadeInk(ink,k*(.93-f*.65)),1+i%3);
            }
            for(int i=0;i<vortexScrap.Length;i++){
                double f=(time*.44+i*.381)%1;
                double angle=i*2.4+time*2.6+f*2;
                double radius=(44+(1-f)*125)*k*(1-.44*collapse);
                float scale=Ramp(f,0,.13)*(1-Ramp(f,.61,1));
                DrawVortexScrap(i,angle,radius,(float)k*scale*(1-unlock));
            }
            // Keep the intake off-axis like the split hull. Broken bands move into the
            // throat and run faster as it spools up. Firing constricts the entire funnel.
            double radiusPx=(37+pressure*11-collapse*24)*k*(1-unlock);
            if(radiusPx>2) {
                double turn=time*2.7+pressure*pressure*2.6;
                DrawStormEye(c,radiusPx,turn,collapse,pressure);
            }
            if(b.targets[0].hit>0)Shards(c.x,c.y,.14-b.targets[0].hit,BPGold,21);
            if(b.phase!=3)return;
            // Eject the Jupiter salvage sprite, with the same instant of contact as fuel loss.
            if(gasCanister==null){
                var item=Resources.Load<Sprite>("junk/junk_big_gas");
                if(item==null)return;
                gasCanister=Make(item,Vector3.zero,1,Color.white,189);
            }
            gasCanister.enabled=true;
            ReflectAttack(c,66+shot*50,.45+.48*shot);
            float unit=cam.orthographicSize*2/bpH;
            float tankSize=RoundPx(16+Ramp(b.t,0,.4)*42+shot*(GentleHazards?48:172));
            float tilt=(float)(-18+Math.Sin(b.t*3)*26+shot*78);
            var gate=sim.GateJunk;
            var root=PxToWorld(gate.x,gate.y);
            var contact=new Vector3(cam.transform.position.x,cam.transform.position.y,0);
            gasCanister.transform.SetPositionAndRotation(Vector3.Lerp(root,contact,(float)shot),Quaternion.Euler(0,0,tilt));
            gasCanister.transform.localScale=Vector3.one*(unit*tankSize/gasCanister.sprite.bounds.size.x);
            for(int side=-1;side<=1;side+=2) {
                var vent=c+new Vector2Int(side*51,-side*25);
                Jet(vent,side==1?-.48:2.66,7,RoundPx(88*Math.Sin(Math.PI*Ramp(b.t,0,.54))),ReactorHeat,side+4);
            }
        }

        void DrawStormEye(Vector2Int c,double radius,double turn,double choke,double pressure)
        {
            Vector2Int At(double a,double r) {
                double x=Math.Cos(a)*radius*r,y=Math.Sin(a)*radius*r;
                return c+new Vector2Int(RoundPx(x+.24*y),RoundPx(.53*y-.36*x));
            }
            for(int j=-31;j<=31;j++) {
                double h=j/31.0,a=Math.Asin(h);
                var left=At(Math.PI-a,.98);var right=At(a,.98);
                BLine(left.x,left.y,right.x,right.y,Math.Abs(j)>18?Rust:Carbon,3);
            }
            for(int arm=0;arm<4;arm++){
                double head=turn+arm*Math.PI*.5;
                var prev=At(head,.18);
                Color32 core=choke>.55?BPOk:arm%2==0?BPGold:ReactorGlow;
                for(int j=1;j<=44;j++) {
                    double f=j/44.0,r=.18+.97*f*f;
                    var next=At(head-4.2*f,r);
                    int width=Math.Max(1,RoundPx(radius*.19*(1.13-f*f)));
                    BLine(prev.x,prev.y,next.x,next.y,arm%2==0?ReactorHeat:Rust,width+2);
                    BLine(prev.x,prev.y+1,next.x,next.y+1,core,width);
                    if((j+RoundPx(turn*6)+arm*3)%13<4)
                        BLine(prev.x,prev.y+1,next.x,next.y+1,BPWhite,1);
                    prev=next;
                }
            }
            if(pressure>.64 && choke<.65) {
                var spark=At(turn*2,.92);
                MetalSparks(spark,turn*2,turn%1*.34,ReactorHeat,53,8,31);
            }
        }

        // These projectiles keep their angular order when they leave the orbit.
        // The same final centres drive the glass fractures, regardless of starting phase.
        Vector2Int IceImpact(int i)
        {
            var q=sim.Boss.targets[i];
            return new Vector2Int(bpW/2+RoundPx(q.startX*1.28),bpH/2-RoundPx(q.startY*.94));
        }

        void DrawFrostOrbit(BossPatternState b,Vector2Int c)
        {
            float k=Ramp(SectorPose(b),.55,1);
            if(k<=0)return;
            double depth=Incoming(b);
            bool released=b.phase==3;
            for(int i=0;i<b.targets.Count;i++){
                var q=b.targets[i];
                var p=q.done?BPos(q.endX,q.endY):BPos(q.x,q.y);
                if(q.done||b.success){
                    double age=q.done?sim.R.t-q.resolvedAt:b.t;
                    if(age<.51){
                        IceScatter(p.x,p.y,24,i,age);
                        MetalSparks(p,Math.Atan2(p.y-c.y,p.x-c.x),age,BPWhite,i,11,66);
                    }
                    continue;
                }
                if(released && b.t>=sim.BossImpactAt)continue;
                double dx=q.startX,dy=-q.startY;
                double a=Math.Atan2(dy,dx);
                int x=c.x+RoundPx(k*dx),y=c.y+RoundPx(k*dy);
                double power=b.phase==1?0:released?1:b.t/b.duration;
                if(!released) {
                    if(b.phase==2){x=p.x;y=p.y;}
                    var socket=c+new Vector2Int(RoundPx(45*Math.Cos(a)),RoundPx(45*Math.Sin(a)));
                    BLine(socket.x,socket.y,x,y,FadeInk(GlassInk,.94*k),5);
                    BLine(socket.x,socket.y,x,y,FadeInk(HazardBlue,.86*k),3);
                    BLine(socket.x,socket.y,x,y,FadeInk(BPIce,.96*k));
                    Prism(socket.x,socket.y,6,9,a,false);
                    if(b.phase==2) {
                        double pulse=(b.t*(1.46+.50*power)+i*.31)%1;
                        Prism(socket.x+RoundPx((x-socket.x)*pulse),socket.y+RoundPx((y-socket.y)*pulse),3,7,a,false);
                        // A short, tapering wake indicates the direction of rotation.
                        int px=x,py=y;
                        for(int j=1;j<=16;j++) {
                            double theta=sim.RingPhase(i)-j*.034;
                            int u=c.x+RoundPx(sim.RingSize*Math.Cos(theta));
                            int v=c.y-RoundPx(sim.RingSize*.83*Math.Sin(theta));
                            double alpha=1-j/17.0;
                            BLine(px,py,u,v,FadeInk(HazardBlue,.7*alpha),1+RoundPx(alpha*4));
                            if(j<10)BLine(px,py,u,v,FadeInk(HazardIce,alpha));
                            if(j%4==1)BRect(u+2,v+4,2,2,FadeInk(BPWhite,alpha));
                            px=u;py=v;
                        }
                    }
                }
                var to=IceImpact(i);
                x+=RoundPx((to.x-x)*depth);y+=RoundPx((to.y-y)*depth);
                int size=RoundPx(k*(25+depth*(GentleHazards?10:54)));
                if(size<3)continue;
                if(released)ReflectAttack(new Vector2Int(x,y),size+42,.68+.24*depth);
                if(depth>.04&&!GentleHazards)IceWake(x,y,size,depth,i);
                FrostSpear(new Vector2Int(x,y),a-.58*(1-power),size,i,power);
            }
        }

        void FrostSpear(Vector2Int c,double angle,int size,int slot,double power)
        {
            double dx=Math.Cos(angle),dy=Math.Sin(angle);
            Vector2Int At(double u,double v)=>c+new Vector2Int(RoundPx(size*(dx*u-dy*v)),RoundPx(size*(dy*u+dx*v)));
            var tip=At(1.24,0);var foot=At(-.85,0);var spine=At(-.02,.12);
            var edge=At(-.15,.58);var shadow=At(-.21,-.53);
            void Ridge(Vector2Int p,Vector2Int q,Color32 color,int w)=>BLine(p.x,p.y,q.x,q.y,color,w);
            Ridge(tip,edge,GlassInk,5);Ridge(tip,shadow,GlassInk,5);
            Ridge(foot,edge,GlassInk,5);Ridge(foot,shadow,GlassInk,5);
            Facet(tip,edge,spine,HazardIce);Facet(tip,shadow,spine,HazardBlue);
            Facet(foot,edge,spine,BPIce);Facet(foot,shadow,spine,GlassInk);
            Ridge(tip,edge,BPWhite,2);Ridge(foot,edge,HazardIce,2);
            Ridge(tip,shadow,BPIce,2);Ridge(foot,shadow,HazardBlue,2);
            Ridge(tip,spine,BPWhite,3);Ridge(spine,foot,BPIce,2);
            for(int j=0;j<4;j++){
                var root=At(-.62+j*.27,.05);
                var v=At(-.51+j*.30,(j%2==0?.35:-.29));
                Ridge(root,v,FadeInk(j%2==0?HazardBlue:BPWhite,.72),1);
            }
            for(int j=-1;j<=1;j+=2){
                var extra=At(-.46,j*.43);
                Prism(extra.x,extra.y,Math.Max(1,size/6),Math.Max(2,size/2),angle+j*.45,false);
            }
            double t=(sim.R.t*1.86+slot*.31)%1;
            if(t<.50&&!GentleHazards){
                var glint=At(-.61+3*t,.17);
                int d=2+RoundPx(Math.Sin(t*Math.PI*2)*(5+5*power));
                BLine(glint.x-d,glint.y,glint.x+d,glint.y,BPWhite,2);
                BLine(glint.x,glint.y-d,glint.x,glint.y+d,BPWhite);
            }
        }

        float EngineTurn(BossPatternState b)
        {
            float start=b.targets[0].startX<0 ? 180:0;
            if(b.step==0)return start;
            if(b.success)return start+360;
            double stamp=b.phase==3?b.signature.resolvedTime:b.t;
            float u=Ramp(stamp,b.signature.ready-SweepSim.EngineTransit,b.signature.ready);
            return start+180*(b.step-1+u);
        }
        void DrawEngineJump(BossPatternState b,Vector2Int c)
        {
            float k=Ramp(SectorPose(b),.57,1);
            if(k<=0)return;
            for(int i=0;i<b.step;i++){
                var prev=b.targets[i];var p=BPos(prev.x,prev.y);
                float age=(float)(sim.R.t-prev.resolvedAt);
                CoreBurst(p.x,p.y,age,35);Shards(p.x,p.y,age,SignatureColor,28);
                if(age<.43f && !b.success && !GentleHazards) {
                    for(int j=-2;j<=2;j++){
                        var color=FadeInk(j==0?BPWhite:SignatureColor,(1-age/.43f)*.79);
                        BLine(p.x,p.y+j*3,c.x,c.y+j*6,color,j==0?3:1);
                    }
                }
            }
            if(b.success)return;
            if(b.phase==3) {
                if(b.t>=sim.BossImpactAt)return;
                double f=Incoming(b);
                for(int j=-1;j<=1;j++)EngineBolt(c,j,f,b.t);
                return;
            }
            if(b.phase==2&&!sim.EngineVisible)return;
            double t=sim.R.t;
            int side=Math.Cos(EngineTurn(b)*Mathf.Deg2Rad)>0?1:-1;
            double power=b.phase==2?b.t/b.duration:0;
            float open=b.phase==2&&b.step>0?.58f+.42f*Ramp(b.t,b.signature.ready,b.signature.ready+.16):k;
            // The two afterburners open as a single target. Vanes peel away from
            // their white-hot seams, then clamp shut the instant the ship moves.
            for(int j=-1;j<=1;j+=2) {
                int x=c.x+side*j*RoundPx(4*open);
                int y=c.y+RoundPx(j*9*open);
                int len=RoundPx(open*(36+power*42+Math.Sin(t*15+j)*6));
                Jet(new Vector2Int(x+side*8,y),side==1?0:Math.PI,7,len,SignatureColor,j+5);
                BLine(x-side*14,y,x+side*6,y,BPInk,15);
                BLine(x-side*10,y,x+side*6,y,SignatureColor,11);
                BLine(x-side*6,y,x+side*6,y,BPWhite,6);
                int u=x-side*19,v=y+j*RoundPx(11*open);
                BLine(u,y+j*5,x,v,BPInk,8);
                BLine(u,y+j*5,x,v,Alloy,6);
                BLine(x,v,x+side*11,v,Carbon,8);
                BLine(x,v,x+side*12,v,SignatureColor,4);
                BLine(x,v,x+side*9,v,BPWhite,1);
                for(int m=0;m<3;m++){
                    int a=x-side*(14+5*m);
                    BLine(a,y+j*3,a-side*4,y-j*3,m==RoundPx(t*9)%3?BPWhite:SignatureColor,2);
                }
            }
        }
        void EngineBolt(Vector2Int c,int slot,double f,double age)
        {
            var to=EngineGlass(slot);
            Vector2Int Path(double u) {
                double arc=Math.Sin(u*Math.PI);
                return new Vector2Int(
                    c.x+RoundPx((to.x-c.x)*u+arc*slot*100),
                    c.y+RoundPx((to.y-c.y)*u+arc*(slot==0?101:-71)+slot*(1-u)*13));
            }
            var tip=Path(f);
            var dir=Path(f+.02)-Path(f-.02);
            double a=Math.Atan2(dir.y,dir.x),dx=Math.Cos(a),dy=Math.Sin(a);
            int r=RoundPx((6+f*(GentleHazards?11:24))*Ramp(age,0,.16));
            if(r<=0)return;
            for(int k=11;k>=1;k--) {
                var tail=Path(Math.Max(0,f-k*.029));
                var next=Path(Math.Max(0,f-(k-1)*.029));
                BLine(tail.x,tail.y,next.x,next.y,FadeInk(SignatureColor,(12-k)*.045),2+RoundPx(r*(12-k)*.13));
                BLine(tail.x,tail.y,next.x,next.y,FadeInk(BPWhite,(12-k)*.064),1+RoundPx(r*(12-k)*.035));
            }
            // Short, swept-back fins hold their silhouette even against a white hull.
            Vector2Int At(double u,double v)=>tip+new Vector2Int(RoundPx((dx*u-dy*v)*r),RoundPx((dx*v+dy*u)*r));
            var nose=At(1.44,0);var rear=At(-.96,0);
            ReflectAttack(nose,45+f*37,.62+f*.23,rear);
            for(int j=-1;j<=1;j+=2) {
                var wing=At(-1.33,1.09*j);
                Facet(nose,wing,rear,VioletInk);
                Facet(nose,At(-.96,.77*j),rear,SignatureColor);
                BLine(nose.x,nose.y,wing.x,wing.y,SignatureColor,2);
            }
            BLine(nose.x,nose.y,rear.x,rear.y,BPWhite,Math.Max(1,r/3));
            if(!GentleHazards)Jet(rear,a+Math.PI,Math.Max(1,r/3),r*4,SignatureColor,4+slot);
        }
        Vector2Int EngineGlass(int j) => new Vector2Int(bpW/2+j*146,bpH/2+47-90*j*j);
    }
}
