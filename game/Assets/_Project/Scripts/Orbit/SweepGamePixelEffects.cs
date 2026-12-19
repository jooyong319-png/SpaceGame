using UnityEngine;
using SalvageRun.Orbit.Sim;
namespace SalvageRun.Orbit {
    public partial class SweepGame {
        // World size of one pixel in the same render target used by debris and ships.
        public static float EffectPixelSize(float orthographicSize, int height) => 2f * orthographicSize / Mathf.Max(1, height);
        float EffectPixel => EffectPixelSize(cam != null ? cam.orthographicSize : OrthoBase, PixH);
        Vector3 EffectSnap(Vector3 p) {
            float u=EffectPixel;var origin=cam!=null?cam.transform.position:Vector3.zero;
            p.x=origin.x+Mathf.Round((p.x-origin.x)/u)*u;p.y=origin.y+Mathf.Round((p.y-origin.y)/u)*u;return p;
        }
        P PixelStroke(Vector3 a,Vector3 b,Color color,float life,int width=1,int order=118) {
            if(fx.Count>=820)return null;
            var p=FxLine(EffectSnap(a),EffectSnap(b),EffectPixel*width,color,life,order);p.kind=14;return p;
        }
        float lastSupportLaser = -10;
        int supportLaserPulse;
        void SupportLaserFx(SwEvent e) {
            var a=EffectSnap(PxToWorld(e.x,e.y));var b=EffectSnap(PxToWorld(e.x2,e.y2));
            var delta=b-a;float length=delta.magnitude;if(length<EffectPixel)return;
            var dir=delta/length;var side=new Vector3(-dir.y,dir.x);
            float u=EffectPixel,radius=(float)e.v/PxPerUnit;
            AddLaserSurfaceLight(a,b,Mathf.Max(radius+u*22,u*30),1.15f);
            bool start=Time.time-lastSupportLaser>.24f,strong=sim.Lv("moon_laser_power")>0;
            lastSupportLaser=Time.time;int beat=supportLaserPulse++;
            var warm=new Color(1f,.32f,.12f,.28f);
            var hot=strong?new Color(1f,.97f,.78f,1):new Color(1f,.78f,.46f,.95f);
            // Thin fixed-pixel core. Damage width is carried by sparse, dim flecks,
            // never by scaling a white sprite to the full collision diameter.
            PixelStroke(a,b,warm,.13f,3);
            if(start) {
                OrbitSfx.PlayPitch("tick", .12f, 2.2f);
                for(int i=0;i<10;i++)DelayedStroke(Vector3.Lerp(a,b,i/10f),Vector3.Lerp(a,b,(i+1)/10f),hot,.13f,i*.004f,strong?2:1);
                PixelStroke(a-dir*u*2,a+dir*u*5,new Color(1f,.95f,.72f),.09f,2);
                PixelStroke(a-side*u*3,a+side*u*3,new Color(1f,.57f,.22f,.9f),.08f);
            } else PixelStroke(a,b,hot,.13f,strong?2:1);
            int count=Mathf.Clamp(Mathf.CeilToInt(length/(u*8)),8,54);
            for(int i=0;i<count;i++) {
                float t=(i+.35f)/count;
                float offset=(((i*7+beat*3)%17)/8f-1)*radius;
                var p=a+delta*t+side*offset;
                PixelStroke(p,p+dir*u*(i%3==0?2:1),new Color(1f,.36f,.13f,.24f),.10f);
                // Broken one-pixel edge accents keep the actual width legible.
                if(i%4==0)for(int sign=-1;sign<=1;sign+=2) {
                    var edge=a+delta*t+side*radius*sign;
                    PixelStroke(edge,edge+dir*u*3,new Color(1f,.38f,.16f,.17f),.11f);
                }
            }
        }
        void LaserContactFx(SwEvent e) {
            var p=EffectSnap(PxToWorld(e.x,e.y));float u=EffectPixel;
            AddLaserSurfaceLight(p,p,u*17,1.5f);
            bool strong=sim.Lv("moon_laser_power")>0;
            int seed=((int)e.x+(int)e.y+supportLaserPulse)%8;
            for(int i=0;i<(strong?3:2);i++) {
                float angle=(seed+i*3)*Mathf.PI/4;
                var d=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle));
                var spark=PixelStroke(p+d*u,p+d*u*(strong?5:3),new Color(1,.65f,.25f,.95f),.12f);
                if(spark!=null)spark.v=d*u*12;
            }
            PixelStroke(p-Vector3.right*u,p+Vector3.right*u,new Color(1,1,.83f),.065f);
        }
        readonly System.Collections.Generic.List<SpriteRenderer> chargeGridViews = new System.Collections.Generic.List<SpriteRenderer>();
        // Debris-sized pixels travel from collector to target; the flash stays on the hit.
        void DroneCollectFx(SwEvent e) {
            var a=EffectSnap(PxToWorld(e.x,e.y));var b=EffectSnap(PxToWorld(e.x2,e.y2));
            ReturnLight(a,b);
            float u = EffectPixel;
            var aqua = new Color(.13f,.9f,1,.9f);
            var iceWhite = new Color(.88f,1,1);
            PixelStroke(a,b,new Color(.12f,.72f,.98f,.52f),.23f,3,126);
            PixelStroke(a,b,iceWhite,.16f,1,127);
            SurfaceFlash(b,22*u,aqua,1,.18f);
            for(int i=0;i<6;i++)
            {
                float angle = .27f+i*Mathf.PI/3;
                var d = new Vector3(Mathf.Cos(angle),Mathf.Sin(angle));
                var p = PixelStroke(b+d*3*u,b+d*(i%2==0?11:7)*u,i%2==0?iceWhite:aqua,.21f,2,128);
                if(p!=null)p.v=d*(36*u);
            }
            // Collected shards stream back to the drone.
            for(int i=0;i<3;i++)
            {
                var mote = Add(pixel,b,2*u,i==0?iceWhite:aqua,9,.22f+i*.055f);
                mote.a=b; mote.b=a; mote.size=2*u; mote.v.z=1; mote.sr.sortingOrder=127;
            }
            OrbitSfx.Play("drone_collect",.56f,.14f);
        }
        void PixelBlastFront(Vector3 at,float radius,Color color) {
            // A sparse front reaches the simulated radius without magnifying sprite pixels.
            int count=Mathf.Clamp(Mathf.CeilToInt(radius/EffectPixel/3),24,72);
            for(int i=0;i<count;i++) {
                float a=i*Mathf.PI*2/count;var dir=new Vector3(Mathf.Cos(a),Mathf.Sin(a));
                var p=PixelStroke(at+dir*radius*.18f,at+dir*(radius*.18f+EffectPixel*2),color,.32f);
                if(p!=null)p.v=dir*(radius*.82f/.32f);
            }
        }
        readonly System.Collections.Generic.HashSet<string> chargeGridEdges = new System.Collections.Generic.HashSet<string>();
        int chargeGridUsed;
        void ChargeGridStroke(Vector3 a,Vector3 b,Color color,int width=1) {
            if(chargeGridUsed>=160)return;
            while(chargeGridViews.Count<=chargeGridUsed)chargeGridViews.Add(Make(square,Vector3.zero,1,Color.white,115));
            var sr=chargeGridViews[chargeGridUsed++];var d=b-a;
            sr.enabled=true;sr.color=color;sr.transform.position=(a+b)*.5f;
            sr.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
            sr.transform.localScale=new Vector3(d.magnitude/square.bounds.size.x,EffectPixel*width/square.bounds.size.y,1);
        }
        void ChargeGridEdge(double x,double y,double x2,double y2,Color color) {
            string key=x.ToString("R")+","+y.ToString("R")+":"+x2.ToString("R")+","+y2.ToString("R");
            if(chargeGridEdges.Add(key))ChargeGridStroke(PxToWorld(x,y),PxToWorld(x2,y2),color);
        }
        void DrawChargeGrid() {
            chargeGridUsed=0;chargeGridEdges.Clear();var r=sim.R;
            if(r!=null&&!r.over&&(hud==null||!hud.lobby))foreach(var cell in r.p5Lines) {
                if(!cell.grid||r.t>=cell.until)continue;
                float left=(float)(cell.until-r.t),age=1-left;
                float fade=Mathf.Clamp01(left/.16f);
                float flash=Mathf.Clamp01(1-age/.12f);
                var edge=new Color(.32f,.77f,1f,(.5f+.35f*flash)*fade);
                // Consistent edge orientation merges the shared edge of adjacent cells.
                ChargeGridEdge(cell.x,cell.y,cell.x2,cell.y,edge);
                ChargeGridEdge(cell.x,cell.y2,cell.x2,cell.y2,edge);
                ChargeGridEdge(cell.x,cell.y,cell.x,cell.y2,edge);
                ChargeGridEdge(cell.x2,cell.y,cell.x2,cell.y2,edge);
                int beat=(int)(age*10),seed=((int)cell.x/40+(int)cell.y/40)&1;
                if((beat+seed)%3==2)continue;
                var a=PxToWorld(cell.x+7,cell.y+20);var b=PxToWorld(cell.x+17,cell.y+14+seed*12);
                var c=PxToWorld(cell.x+23,cell.y+26-seed*12);var d=PxToWorld(cell.x2-7,cell.y+20);
                var spark=new Color(.85f,.96f,1f,.9f*fade);
                ChargeGridStroke(a,b,spark);ChargeGridStroke(b,c,spark);ChargeGridStroke(c,d,spark);
            }
            for(int i=chargeGridUsed;i<chargeGridViews.Count;i++)chargeGridViews[i].enabled=false;
        }
        readonly System.Collections.Generic.List<SpriteRenderer> mineFenceViews=new System.Collections.Generic.List<SpriteRenderer>();
        void DrawMineFence() {
            int n=0;var r=sim.R;
            if(r!=null&&!r.over&&sim.Lv("w_mine_a")>0)for(int i=0;i+1<r.mines.Count;i++) {
                var a=PxToWorld(r.mines[i].x,r.mines[i].y);var b=PxToWorld(r.mines[i+1].x,r.mines[i+1].y);
                var d=b-a;if(d.sqrMagnitude<.0001f)continue;
                if (HasMineSurface()) {
                    DrawMineWire(a, b, n++);
                    continue;
                }
                for(int layer=0;layer<2;layer++) {
                    while(mineFenceViews.Count<=n)mineFenceViews.Add(Make(square,a,1,Color.white,117));
                    var sr=mineFenceViews[n++];sr.enabled=true;sr.sortingOrder=117+layer;
                    sr.color=layer==0?new Color(.05f,.01f,.02f,.85f):new Color(1f,.42f,.48f,.8f);
                    sr.transform.position=(a+b)*.5f;sr.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
                    sr.transform.localScale=new Vector3(d.magnitude/square.bounds.size.x,EffectPixel*(layer==0?4:2)/square.bounds.size.y,1);
                }
            }
            for(int i=n;i<mineFenceViews.Count;i++)mineFenceViews[i].enabled=false;
        }
        void MissileAwakeMuzzle(Vector3 tip,float angle) {
            var dir=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle));var side=new Vector3(-dir.y,dir.x);
            for(int i=-1;i<=1;i++) {
                var origin=tip+side*i*EffectPixel*5;
                DelayedStroke(origin,origin+dir*EffectPixel*16,new Color(1f,.8f,.4f,1),.12f,(i+1)*.045f,2);
            }
        }
        readonly System.Collections.Generic.List<SpriteRenderer> fallingTrails=new System.Collections.Generic.List<SpriteRenderer>();
        void DrawFallingDebris() {
            int n=0;
            if(sim.R!=null&&!sim.R.over)foreach(var f in sim.R.falling) {
                if(f.dead)continue;
                var b=PxToWorld(f.x,f.y);var a=PxToWorld(f.x-f.vx*.14,f.y-f.vy*.14);
                while(fallingTrails.Count<=n)fallingTrails.Add(Make(square,b,1,Color.white,119));
                var sr=fallingTrails[n++];var d=b-a;sr.enabled=true;sr.color=new Color(1f,.65f,.25f,.85f);
                sr.transform.position=(a+b)*.5f;sr.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
                sr.transform.localScale=new Vector3(d.magnitude/square.bounds.size.x,EffectPixel*2/square.bounds.size.y,1);
            }
            for(int i=n;i<fallingTrails.Count;i++)fallingTrails[i].enabled=false;
        }
        void OrbAfterFx(SwEvent e,Vector3 at) {
            float radius=(float)e.v/PxPerUnit;
            if (UseOrbitalSurface()) StartOrbitalBurst(at, radius, true);
            else
            {
                FireFill(at,radius);
                PixelOutline(at,radius,new Color(1f,.65f,.25f,.8f),.22f,16);
                PixelStroke(at-Vector3.up*EffectPixel*5,at+Vector3.up*EffectPixel*5,Color.white,.1f,2);
            }
            OrbitSfx.PlayPitch("blast",.5f,1.1f);
        }
        void SlingFragmentFx(Vector3 a,Vector3 b) {
            var dir=(b-a).normalized;
            PixelStroke(a,b,new Color(1f,.6f,.2f,.3f),.18f,1);
            for(int n=0;n<3;n++) {
                var fragment=Add(square,a+dir*EffectPixel*n*3,EffectPixel*3,new Color(1f,.78f,.4f,1),0,.22f);
                fragment.v=(b-a)/.22f;
                fragment.sr.sortingOrder=120;
            }
        }
        void VerticalSweepFx(SwEvent e) {
            float radius=(float)e.v;var color=new Color(.5f,.88f,1f,.85f);
            for(int i=0;i<24;i++) {
                float a=i*Mathf.PI*2/24,b=(i+1)*Mathf.PI*2/24;
                var p=PxToWorld(e.x+Mathf.Cos(a)*radius,e.y+Mathf.Sin(a)*radius*1.4f);
                var q=PxToWorld(e.x+Mathf.Cos(b)*radius,e.y+Mathf.Sin(b)*radius*1.4f);
                PixelStroke(p,q,new Color(.015f,.035f,.06f,.85f),.30f,3,117);
                PixelStroke(p,q,color,.30f,Mathf.Abs(Mathf.Sin(a))>.8f?2:1,118);
            }
            var top=PxToWorld(e.x,e.y-radius*1.4);var bottom=PxToWorld(e.x,e.y+radius*1.4);
            PixelStroke(top,bottom,new Color(.85f,1f,1f,.9f),.13f,2,119);
        }
        void ReadableTrace(Vector3 a,Vector3 b,Color color,float delay=0,bool bend=false) {
            var dir=(b-a).normalized;var side=new Vector3(-dir.y,dir.x);
            DelayedStroke(a,b,new Color(.02f,.025f,.04f,.9f),.28f,delay,5);
            DelayedStroke(a,b,color,.27f,delay,2);
            DelayedStroke(a,b,new Color(1,1,1,.95f),.12f,delay,1);
            // A short pulse travels in the real damage direction; no extra hit area.
            for(int i=0;i<5;i++)DelayedStroke(Vector3.Lerp(a,b,i/5f),Vector3.Lerp(a,b,(i+1)/5f),Color.white,.07f,delay+i*.025f,2);
            if(bend) {
                float r=EffectPixel*7;
                DelayedStroke(a-side*r,a+side*r,color,.32f,delay,2);
                DelayedStroke(a-dir*r,a+dir*r,Color.white,.15f,delay,1);
            }
            float arm=EffectPixel*5;
            DelayedStroke(b-side*arm,b+side*arm,color,.18f,delay+.06f,1);
        }
        void RailReadableFx(SwEvent e) {
            var a=PxToWorld(e.x,e.y);var b=PxToWorld(e.x2,e.y2);
            float delay=e.k==0?0:.09f;
            if ((e.k == 0 || e.k == 2) && UseRailSurface())
            {
                StartRailShot(a, b, e.k == 2, delay);
                return;
            }
            AddSurfaceLight(a,b,EffectPixel*26,e.k==1?LightElectric:LightGold,1.15f,.16f,delay);
            var color=e.k==1?new Color(.4f,.9f,1f,1):e.k==2?new Color(1f,.55f,.2f,1):new Color(1f,.8f,.4f,1);
            ReadableTrace(a,b,color,delay,e.k!=0);
            if(e.k==2) {
                var dir=(b-a).normalized;var side=new Vector3(-dir.y,dir.x)*EffectPixel*3;
                DelayedStroke(a+side,b+side,new Color(1f,.6f,.2f,.55f),.18f,delay,1);
                DelayedStroke(a-side,b-side,new Color(1f,.6f,.2f,.55f),.18f,delay,1);
            }
        }
        SpriteRenderer aimTrailView;
        Vector3 trailLastA,trailLastB;
        void DrawAimTrail() {
            var r=sim.R;
            bool visible=r!=null&&!r.over&&sim.Lv("z0_trail")>0&&r.trailT>0;
            if(!visible){if(aimTrailView!=null)aimTrailView.enabled=false;return;}
            // Bright core matches the damage segment; a bounded fading wake shows recent movement.
            if(aimTrailView==null)aimTrailView=Make(square,Vector3.zero,EffectPixel,Color.white,118);
            var a=EffectSnap(PxToWorld(r.trailX,r.trailY));var b=EffectSnap(PxToWorld(r.ax,r.ay));var d=b-a;
            if((a-trailLastA).sqrMagnitude>EffectPixel*EffectPixel||(b-trailLastB).sqrMagnitude>EffectPixel*EffectPixel) {
                PixelStroke(a,b,new Color(.015f,.04f,.09f,1f),.4f,6,116);
                PixelStroke(a,b,new Color(.4f,.85f,1f,.9f),.4f,4,117);trailLastA=a;trailLastB=b;
            }
            aimTrailView.enabled=d.sqrMagnitude>EffectPixel*EffectPixel;
            aimTrailView.transform.position=(a+b)*.5f;
            aimTrailView.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
            aimTrailView.transform.localScale=new Vector3(d.magnitude/square.bounds.size.x,EffectPixel*3/square.bounds.size.y,1);
            aimTrailView.color=new Color(.9f,1f,1f,.95f*Mathf.Clamp01((float)r.trailT/.3f));
        }
        void PixelOutline(Vector3 at,float radius,Color color,float life,int segments=16) {
            for(int i=0;i<segments;i++) {
                float a=i*Mathf.PI*2/segments,b=(i+1)*Mathf.PI*2/segments;
                PixelStroke(at+new Vector3(Mathf.Cos(a),Mathf.Sin(a))*radius,at+new Vector3(Mathf.Cos(b),Mathf.Sin(b))*radius,color,life);
            }
        }
        void EchoFx(SwEvent e,Vector3 at) {
            float r=Mathf.Max(EffectPixel*4,(float)e.v/PxPerUnit);
            var color=e.k==1?new Color(.4f,.75f,1f,.9f):new Color(.8f,.95f,1f,1f);
            if(e.k==1) {
                // A small blue diamond holds the original hit position until the real echo event.
                float mark=Mathf.Max(EffectPixel*9,Mathf.Min(r,EffectPixel*13));
                for(int i=0;i<4;i++){float a=i*Mathf.PI/2,b=(i+1)*Mathf.PI/2;PixelStroke(at+new Vector3(Mathf.Cos(a),Mathf.Sin(a))*mark,at+new Vector3(Mathf.Cos(b),Mathf.Sin(b))*mark,color,.22f,2);}
                return;
            }
            for(int i=0;i<4;i++){
                float a=(i+.5f)*Mathf.PI/2;var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a));
                PixelStroke(at+d*EffectPixel*4,at+d*Mathf.Min(r,EffectPixel*11),new Color(.4f,.7f,1f,.9f),.24f);
            }
            PixelOutline(at,EffectPixel*12,new Color(.3f,.75f,1f,1f),.24f,8);
            float arm=EffectPixel*6;
            PixelStroke(at-Vector3.right*arm,at+Vector3.right*arm,color,.22f,2);
            PixelStroke(at-Vector3.up*arm,at+Vector3.up*arm,color,.22f,2);
            OrbitSfx.PlayPitch("tick",.3f,1.35f);
        }
        void DelayedStroke(Vector3 a,Vector3 b,Color c,float life,float delay,int width=1) {
            var p=PixelStroke(a,b,c,life,width);if(p!=null){p.age=-delay;p.sr.enabled=delay<=0;}
        }
        void TrailHitFx(Vector3 at) {
            float u=EffectPixel;
            PixelOutline(at,u*7,new Color(.3f,.85f,1f),.18f,4);
            PixelStroke(at-Vector3.right*u*5,at+Vector3.right*u*5,Color.white,.12f,2);
            PixelStroke(at-Vector3.up*u*5,at+Vector3.up*u*5,Color.white,.12f,2);
        }
        int frostAwakeFrame = -1;
        Vector3 frostAwakePosition;
        bool FrostAreaSuppressed(Vector3 at) => frostAwakeFrame == Time.frameCount && (at-frostAwakePosition).sqrMagnitude < .0001f;
        // radiusWorld is the simulation's attack radius, not the padded sprite width.
        bool FrostUpgradeFx(Vector3 at, float radiusWorld) {
            if (FrostAreaSuppressed(at)) return true;
            return FrostRadiusFx(Sheet("vfx_frost_upgrade_area",24),at,radiusWorld,114,1,Color.white,false);
        }
        void FrostAwakeFx(Vector3 at, float radiusWorld, float emphasis) {
            SurfaceFlash(at,radiusWorld,LightFrost,1.05f,.35f);
            frostAwakeFrame=Time.frameCount; frostAwakePosition=at;
            FrostRadiusFx(Sheet("vfx_frost_awake_area",24),at,radiusWorld,118,3,new Color(1,1,1,Mathf.Min(1,emphasis+.15f)),true);
        }
        bool FrostRadiusFx(VfxSheet source, Vector3 at, float radiusWorld, int order, int priority, Color tint, bool awakened) {
            if (source == null || source.radiusPx <= 0) return false;
            // Art is calibrated at its visible outer radius. Cancel visual depth scaling:
            // simulation circles are world-space circles and must not grow with perspective.
            float size=radiusWorld*source.f[0].rect.width/source.radiusPx/Mathf.Max(.01f,DepthAt(at));
            int result = PlayVfx(source,at,size,order,0,priority,tint);
            if (result > 0) BindFrost(vfxLive[vfxLive.Count - 1], awakened);
            return result >= 0;
        }
        void ClusterPixelFx(Vector3 at,float radius,float delay=0) {
            SurfaceFlash(at,Mathf.Max(radius,EffectPixel*45),LightFire,1.3f,.25f,delay+.025f);
            float u=EffectPixel;radius=Mathf.Max(u*32,radius);
            int core=Mathf.Clamp(Mathf.RoundToInt(radius/u*.24f),12,26);
            // A filled hot burst restores the original impact mass; scan lines retain fine pixels.
            for(int y=-core;y<=core;y++) {
                float q=1f-Mathf.Abs(y)/(float)core;
                float half=(1+core*q*q)*u;
                DelayedStroke(at+new Vector3(-half,y*u),at+new Vector3(half,y*u),new Color(1,.38f,.07f),.23f,delay+.025f);
                if(Mathf.Abs(y)<core*.75f)DelayedStroke(at+new Vector3(-half*.65f,y*u),at+new Vector3(half*.65f,y*u),new Color(1,.85f,.45f),.16f,delay+.025f);
            }
            for(int y=-5;y<=5;y++) {
                float half=(6-Mathf.Abs(y))*u;
                DelayedStroke(at+new Vector3(-half,y*u),at+new Vector3(half,y*u),new Color(1,1,.8f),.11f,delay);
            }
            for(int i=0;i<8;i++) {
                float a=(i+.25f)*Mathf.PI/4;var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a));
                var end=at+d*Mathf.Min(radius,u*105)*(i%2==0?1f:.65f);
                if(i%2==0)DelayedStroke(at,at+d*core*u*1.5f,new Color(1,.8f,.3f),.18f,delay+.025f,2);
                var p=PixelStroke(at,end,new Color(1,.65f,.2f),.3f,2);
                if(p!=null){p.kind=15;p.age=-delay-.04f;p.sr.enabled=false;}
                DelayedStroke(end-Vector3.right*u*6,end+Vector3.right*u*6,new Color(1,.9f,.55f),.18f,delay+.27f,2);
                DelayedStroke(end-Vector3.up*u*6,end+Vector3.up*u*6,new Color(1,.65f,.2f),.18f,delay+.27f,2);
            }
        }
        void ExtraPrimaryFx(Vector3 at,bool twin,bool hit) {
            var from=ShotFrom();var d=(at-from).normalized;
            var side=new Vector3(-d.y,d.x)*EffectPixel*6;
            float delay=twin?0:.09f;
            // Cosmetic pulse only: damage, fuel and RNG stay on their original simulation tick.
            DelayedStroke(from+side,at,new Color(1,.82f,.4f,hit?1f:.55f),.16f,delay,2);
            if(hit) {
                DelayedStroke(at-Vector3.right*EffectPixel*5,at+Vector3.right*EffectPixel*5,Color.white,.16f,delay,2);
                DelayedStroke(at-Vector3.up*EffectPixel*5,at+Vector3.up*EffectPixel*5,new Color(1,.7f,.2f),.16f,delay,2);
            }
        }
        float pixelVacAt=-1;
        void VacuumPixelFx(Vector3 at,float radius) {
            if(Time.time-pixelVacAt<.065f)return;pixelVacAt=Time.time;
            float phase=Mathf.Repeat(Time.time*2,1);
            for(int i=0;i<12;i++) {
                float a=i*Mathf.PI/6;var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a));
                PixelStroke(at+d*radius,at+d*(radius-EffectPixel*3),new Color(.3f,.8f,.75f,.35f),.09f);
                float r=radius*(1-phase);
                PixelStroke(at+d*r,at+d*Mathf.Max(0,r-EffectPixel*4),new Color(.55f,1f,.9f,.65f),.09f);
            }
        }
        void ElectricAreaFx(Vector3 at,float radius,float emphasis=1) {
            SurfaceFlash(at,Mathf.Max(radius,EffectPixel*40),LightElectric,1.2f*emphasis,.18f);
            // Area increases the reach, never the size of each source pixel.
            var c=new Color(.35f,.75f,1f,.8f*emphasis);
            for(int i=0;i<7;i++){float a=(i+.15f*Mathf.Sin(i*2.3f))*Mathf.PI*2/7;var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a));Zap(at,at+d*radius*(i%2==0?1f:.72f),c,.16f,Mathf.Min(EffectPixel*10,radius*.12f),8);}
            PixelOutline(at,Mathf.Max(EffectPixel*3,radius*.12f),c,.12f,8);
        }
        void AftershockPixelFx(Vector3 at,float radius) {
            for(int i=0;i<12;i++){
                float a=i*Mathf.PI/6;var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a));
                PixelStroke(at+d*radius*.65f,at+d*radius,new Color(.65f,.65f,1f,.75f),.16f);
            }
            PixelStroke(at-Vector3.right*EffectPixel*4,at+Vector3.right*EffectPixel*4,new Color(.85f,.85f,1f),.09f,2);
            OrbitSfx.Play("blast",.3f,.025f,.12f);
        }
    }
}
