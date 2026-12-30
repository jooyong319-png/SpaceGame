using UnityEngine;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        // All tips, facets and hot edges are snapped to the native combat grid.
        // The largest solid feature reaches the same radius as the aiming test.
        static Vector2Int Along(Vector2Int centre,float angle,float radius) =>
            centre+new Vector2Int(Mathf.RoundToInt(Mathf.Cos(angle)*radius),Mathf.RoundToInt(Mathf.Sin(angle)*radius));

        void StrokeShot(Vector2Int a,Vector2Int b,Color32 colour,int width=1) =>
            BLine(a.x,a.y,b.x,b.y,colour,width);

        // Isolate just the solid head so the hostile rim doesn't outline sparks or
        // the long tail. Reuse a small scratch patch, never a second full texture.
        // The near shot is 98 px in radius. Include diagonal nozzles, ink and shadow.
        const int HeadPatch = 320;
        readonly Color32[] underShot=new Color32[HeadPatch*HeadPatch];
        readonly byte[] shotMask=new byte[HeadPatch*HeadPatch];
        void DrawPatrolHead(int z,Vector2Int p,int r,float angle,float clock,Color32 ink,float flight,float hit=0)
        {
            int pad=Mathf.Min(HeadPatch/2,Mathf.CeilToInt(1.45f*r)+8);
            int x0=Mathf.Max(0,p.x-pad),y0=Mathf.Max(0,p.y-pad);
            int w=Mathf.Min(bpW,p.x+pad)-x0,h=Mathf.Min(bpH,p.y+pad)-y0;
            if(w<1||h<1)return;
            for(int j=0;j<h;j++){
                int row=(y0+j)*bpW+x0;
                System.Array.Copy(bossPixels,row,underShot,j*w,w);
                System.Array.Clear(bossPixels,row,w);
            }
            PatrolBody(z,p,r,angle,clock,ink,flight);
            for(int j=0;j<h;j++)
            for(int i=0;i<w;i++)shotMask[j*w+i]=bossPixels[(y0+j)*bpW+x0+i].a;
            var danger=new Color32(255,84,54,255);
            var shade=new Color32(25,13,27,255);
            float close=Mathf.InverseLerp(31,86,r);
            for(int j=0;j<h;j++)
            for(int i=0;i<w;i++){
                int k=j*w+i, dst=(y0+j)*bpW+x0+i;
                int dx=i+x0-p.x,dy=j+y0-p.y;
                if(shotMask[k]>0){
                    // Small stepped facets give solid areas the grain of the surrounding debris.
                    int grain=Fleck((dx+67)*139+dy,z)%17;
                    float amount=grain==0?.33f:grain<4?.087f:0;
                    // A stepped glint along the upper left and a shaded underside give
                    // the near face depth without enlarging the individual pixels.
                    int slope=dy*2-dx;
                    if(slope>r || slope<-r)amount+=close*(slope>r?.17f:.29f);
                    if(amount>0)bossPixels[dst]=Color32.Lerp(bossPixels[dst],dy>=0?BPWhite:shade,amount);
                    if(hit>0)bossPixels[dst]=Color32.Lerp(bossPixels[dst],BPWhite,hit*FlashMul*.58f);
                    continue;
                }
                var c=underShot[k];
                if(i>=2 && j>=2 && i<w-2 && j<h-2){
                    if((shotMask[k-1]|shotMask[k+1]|shotMask[k-w]|shotMask[k+w])!=0)c=danger;
                    else if((shotMask[k-1-w]|shotMask[k+1-w]|shotMask[k-1+w]|shotMask[k+1+w]|
                        shotMask[k-2]|shotMask[k+2]|shotMask[k-w-w]|shotMask[k+w+w])!=0)c=shade;
                    else if(c.a==0){
                        int dist=dx*dx+dy*dy;
                        if(dist<r*r*2)c=FadeInk(shade,.62f*(1f-dist/(2f*r*r)));
                    }
                }
                bossPixels[dst]=c;
            }
        }

        void PatrolBody(int zone,Vector2Int p,int r,float angle,float clock,Color32 accent,float flight=0)
        {
            float spin=clock*(GentleHazards?1:3.1f);
            switch(zone)
            {
                case 0:
                case 1:
                case 2:
                case 3:
                case 6:
                case 9:
                    DrawAxialRound(zone,p,r,angle,spin,flight,accent);
                    break;
                case 4:
                case 5:
                    DrawSwirl(new ShotAxis(p,r,angle,flight,.62f),r,spin,accent,zone==5);
                    break;
                case 7:
                    DrawArcCharge(new ShotAxis(p,r,angle,flight,.62f),r,spin,accent);
                    break;
                case 8:
                    DrawMeteor(new ShotAxis(p,r,angle,flight,.62f),r,spin,accent);
                    break;
                case 10:
                    SolarRound(p,r,spin,accent);
                    break;
                case 11:
                    RiftRound(p,r,spin,accent);
                    break;
            }
        }

        // The storm spirals down into a recessed eye. The ice cutters curve
        // forward from behind their hub, exposing their polished inner edges.
        void DrawSwirl(ShotAxis axis,int r,float spin,Color32 ink,bool ice)
        {
            var dark=ice?new Color32(12,45,79,255):new Color32(67,20,33,255);
            var mid=ice?new Color32(19,128,179,255):new Color32(182,43,31,255);
            var light=ice?new Color32(193,255,241,255):new Color32(255,195,124,255);
            int count=ice?2:3;
            float roll=spin*(ice?1.46f:1.12f);
            if(!ice){
                NoseBand(axis,-.66f,.37f,.08f,.73f,18,roll,dark,ink);
                NoseBand(axis,.08f,.73f,.41f,.61f,18,roll,dark,mid);
                NoseBand(axis,.41f,.61f,.13f,.17f,18,roll,mid,dark);
            }
            for(int arm=0;arm<count;arm++){
                float a=roll+arm*6.283185f/count;
                var prev=axis.Rim(-.42f,1,a);
                var outer=prev;
                var inner=prev;
                for(int j=1;j<=30;j++){
                    float u=j/30f;
                    float theta=a+u*(ice?3.37f:4.68f);
                    float d=1-u*(ice?.65f:.86f);
                    float crest=Mathf.Sin(u*Mathf.PI);
                    float h=ice?u-.42f:.71f*crest-.37f+.46f*u;
                    float width=crest*(ice?.205f:.119f+.03f*Mathf.Sin(j*1.33f+arm));
                    var hi=axis.Rim(h,d+width,theta);
                    var lo=axis.Rim(h,d-width,theta);
                    var ridge=axis.Rim(h+.14f*crest,d,theta);
                    var face=ice?(hi.y>lo.y?light:ink):(j%7<3?ink:Color32.Lerp(ink,light,.34f));
                    Facet(outer,hi,ridge,face);Facet(outer,ridge,prev,face);
                    Facet(inner,lo,ridge,mid);Facet(inner,ridge,prev,mid);
                    StrokeShot(inner,lo,dark,2);
                    StrokeShot(outer,hi,j<10?ink:light,1+r/56);
                    StrokeShot(prev,ridge,ice?BPWhite:light,j>9?2:1);
                    if(ice && j%6==3){
                        StrokeShot(ridge,hi,light);
                        StrokeShot(lo,prev,dark);
                    }
                    outer=hi;inner=lo;prev=ridge;
                }
                if(!ice){
                    var last=axis.Rim(-.27f,1.07f,a-.4f);
                    for(int j=1;j<=14;j++){
                        float t=j/14f;
                        var at=axis.Rim(-.27f+.53f*t,1.07f-.43f*t,a-.4f+2.56f*t);
                        StrokeShot(last,at,j<10?ink:light,1+RoundPx(r*.038f*t));
                        last=at;
                    }
                }
            }
            if(ice){
                NoseBand(axis,-.15f,.31f,.41f,.34f,6,roll,dark,mid);
                NoseBand(axis,.41f,.34f,.88f,0,6,roll,mid,BPWhite);
                for(int i=0;i<6;i++){
                    var root=axis.Rim(.41f,.34f,roll+i*1.0472f);
                    StrokeShot(root,axis.Point(.88f),i%2==0?light:mid);
                    var chip=axis.Rim(.23f,.8f,roll+i*1.0472f+.24f);
                    Prism(chip.x,chip.y,1+r/40,2+r/15,roll+i*1.0472f,false);
                }
            }else{
                var eye=axis.Point(.12f);
                int rad=Mathf.Max(3,RoundPx(.19f*r));
                BDisc(eye.x,eye.y,rad+1,light);
                BDisc(eye.x,eye.y,rad,dark);
                BDisc(eye.x,eye.y,rad/2,mid);
                BDisc(eye.x,eye.y,rad/3,BPWhite);
            }
        }

        void DrawArcCharge(ShotAxis axis,int r,float spin,Color32 ink)
        {
            var blue=new Color32(29,74,193,255);
            var dark=new Color32(16,18,59,255);
            float roll=spin*.43f;
            NoseBand(axis,-.82f,.23f,-.3f,.73f,16,roll,dark,blue);
            NoseBand(axis,-.3f,.73f,.13f,.85f,16,roll,blue,ink);
            NoseBand(axis,.13f,.85f,.4f,.63f,16,roll,dark,blue);
            NoseBand(axis,.4f,.63f,.56f,0,16,roll,dark,blue);
            var core=axis.Point(.68f);
            int seed=(int)(spin*(GentleHazards?1:3));
            int rim=RoundPx(r*.44f);
            BDisc(core.x,core.y,rim,blue);
            BDisc(core.x,core.y,RoundPx(r*.33f),Color32.Lerp(blue,ink,.48f));
            // Electrodes turn with the casing. The arc always ends on the moving core.
            for(int k=0;k<4;k++){
                float a=k*1.5708f+roll;
                var start=axis.Rim(.12f,.86f,a);
                var tip=axis.Rim(.52f,.62f,a);
                StrokeShot(start,tip,BPInk,4+r/9);
                StrokeShot(start,tip,ink,2+r/13);
                StrokeShot(start,tip,BPWhite);
                var electrode=axis.Rim(.50f,.62f,a+.32f);
                StrokeShot(tip,electrode,ink,1+r/23);
                StrokeShot(tip,electrode,BPWhite);
                var last=tip;
                for(int i=1;i<=6;i++){
                    float u=i/6f;
                    float bend=(Fleck(i+k*9,seed)%17-8)*.044f;
                    var at=i==6?core:axis.Rim(.52f+.16f*u,.62f*(1-u),a+bend);
                    StrokeShot(last,at,blue,3+r/16);
                    StrokeShot(last,at,Ion,1+r/27);
                    StrokeShot(last,at,BPWhite);
                    if(i==2 || i==4){
                        var branch=axis.Rim(.48f,.72f-.08f*i,a+.45f+bend);
                        StrokeShot(at,branch,ink,2);
                        StrokeShot(branch,axis.Rim(.37f,.55f,a+.74f),Ion);
                    }
                    last=at;
                }
            }
            int size=Mathf.Max(3,RoundPx((.18f+.035f*Mathf.Sin(spin*4))*r));
            BDisc(core.x,core.y,size+2,ink);
            BDisc(core.x,core.y,size,Ion);
            BDisc(core.x,core.y,RoundPx(size*.68f),BPWhite);
        }

        void DrawMeteor(ShotAxis axis,int r,float spin,Color32 ink)
        {
            var iron=new Color32(94,63,63,255);
            var coal=new Color32(38,28,42,255);
            var hot=new Color32(255,209,92,255);
            float turn=spin*.53f;
            // Uneven staggered rock plates tumble past the molten seam. Use the
            // same facet indices at every frame so chips stay on the same plate.
            Vector2Int Crust(int i,bool rim){
                int seed=Fleck(i%11,rim?3:9);
                float a=turn+(i+(rim?0:.42f))*.571199f;
                float height=rim?-.22f+.012f*(seed%29):.4f+.01f*(seed%23);
                float radius=rim?.78f+.01f*(seed%22):.39f+.01f*(seed%19);
                return axis.Rim(height,radius,a);
            }
            var top=axis.Point(.87f,.03f,.12f);
            NoseBand(axis,-.91f,.18f,-.06f,.77f,11,turn,coal,ink);
            for(int i=0;i<11;i++){
                var a=Crust(i,true);var b=Crust(i+1,true);
                var c=Crust(i,false);var d=Crust(i+1,false);
                var stone=Color32.Lerp(iron,BPSteel,.01f*(Fleck(i,8)%68));
                var shade=Color32.Lerp(coal,stone,.48f);
                Facet(a,b,c,shade);Facet(b,c,d,stone);
                Facet(c,d,top,i%2==0?iron:shade);
                StrokeShot(a,b,iron,2);StrokeShot(b,c,coal);
                StrokeShot(c,d,i%3==1?ink:coal,2);
            }
            // Impact pits with a chipped sunward lip. Coordinates stay attached to
            // the rotating rock, including as its rear face disappears from view.
            for(int i=0;i<14;i++){
                int noise=Fleck(i,13);
                float a=turn+i*2.4f;
                float d=.29f+(noise%43)*.01f;
                if(Mathf.Cos(a)<-axis.FaceWidth)continue;
                var pit=axis.Rim(.84f-d*.71f,d,a);
                int size=RoundPx(r*(.028f+(noise%6)*.012f));
                if(size<1)continue;
                BDisc(pit.x,pit.y,size,coal);
                BDisc(pit.x,pit.y,size*2/3,iron);
                StrokeShot(pit+new Vector2Int(0,-size),pit+new Vector2Int(size,-size/2),BPSteel);
            }
            for(int k=0;k<3;k++){
                int i=k*4;
                var chip=Crust(i,false);
                var outcrop=Crust(i+1,true);
                var elbow=Vector2Int.RoundToInt(Vector2.Lerp(top,chip,.54f))+
                    new Vector2Int(RoundPx(r*.09f),RoundPx(-r*.06f));
                StrokeShot(top,elbow,ink,2+r/22);
                StrokeShot(elbow,chip,ink,2+r/35);
                StrokeShot(chip,outcrop,ink,2);
                StrokeShot(top,elbow,hot,1+r/38);
                StrokeShot(elbow,chip,hot);
                var split=Crust(i+1,false);
                StrokeShot(elbow,split,ink,1+r/40);
                StrokeShot(split,Crust(i+2,true),ink);
            }
            BDisc(top.x,top.y,Mathf.Max(2,r/9),ink);
            BDisc(top.x,top.y,Mathf.Max(1,r/16),hot);
        }

        void SolarRound(Vector2Int p,int r,float spin,Color32 ink)
        {
            var ember=new Color32(226,57,22,255);
            var yellow=new Color32(255,230,101,255);
            // Curling jets wrap around the ball, leaving the hot face exposed.
            BDisc(p.x,p.y,RoundPx(.78f*r),ember);
            for(int k=0;k<9;k++){
                float a=k*.69813f+spin*.65f;
                float reach=.94f+.1f*Mathf.Sin(k*2.41f+spin*2);
                var prev=Along(p,a,reach*r);
                for(int i=1;i<=12;i++){
                    float t=i/12f;
                    var next=Along(p,a+t*t*.87f,(reach*(1-t)+.6f*t)*r);
                    StrokeShot(prev,next,i<5?ember:i<10?ink:yellow,1+RoundPx(r*.2f*t));
                    prev=next;
                }
            }
            for(int i=0;i<32;i++){
                float a=i*.19635f;
                float d=r*(.61f+.06f*Mathf.Sin(5*a+spin));
                var hot=Along(p,a,d*.78f);
                BDisc(hot.x,hot.y,RoundPx(.20f*r),ink);
            }
            BDisc(p.x,p.y,RoundPx(.54f*r),yellow);
            BDisc(p.x,p.y,RoundPx(.34f*r),BPWhite);
            for(int i=0;i<5;i++){
                float a=i*1.25664f+spin*.85f;
                var last=Along(p,a,r*.31f);
                for(int j=1;j<=10;j++){
                    float t=j*.1f;
                    var at=Along(p,a+t*t*1.18f,r*(.31f+.27f*t));
                    StrokeShot(last,at,BPWhite,1+RoundPx(r*.14f*(1-t)));
                    last=at;
                }
            }
        }

        void RiftRound(Vector2Int p,int r,float spin,Color32 ink)
        {
            var dark=new Color32(19,9,37,255);
            var violet=new Color32(114,49,197,255);
            var glow=new Color32(248,202,255,255);
            BDisc(p.x,p.y,RoundPx(r*.79f),dark);
            for(int i=0;i<8;i++){
                float a=i*.7854f+spin*.33f;
                float arc=.49f+.12f*Mathf.Sin(i+spin);
                var tip=Along(p,a,r*(.92f+.07f*Mathf.Sin(i*3+spin)));
                var left=Along(p,a-.32f,.66f*r);
                var right=Along(p,a+.52f,.72f*r);
                var inner=Along(p,a+.26f,arc*r);
                Facet(tip,left,inner,tip.y>p.y?ink:violet);
                Facet(tip,inner,right,tip.y>p.y?violet:dark);
                StrokeShot(tip,inner,ink,2);
                StrokeShot(left,inner,glow);
                StrokeShot(inner,right,violet,2);
            }
            // Cracks radiate from the exposed centre to the broken rim.
            for(int i=0;i<3;i++){
                float a=.33f*spin+i*2.0944f;
                var elbow=Along(p,a,r*.27f);
                var end=Along(p,a+.44f,r*.68f);
                var branch=Along(p,a-.32f,r*.46f);
                StrokeShot(p,elbow,violet,2+RoundPx(r*.09f));
                StrokeShot(elbow,end,violet,1+RoundPx(r*.06f));
                StrokeShot(p,elbow,glow,1+RoundPx(.033f*r));
                StrokeShot(elbow,end,ink,2);StrokeShot(elbow,branch,ink);
            }
            BDisc(p.x,p.y,RoundPx(r*.13f),ink);
            BDisc(p.x,p.y,RoundPx(r*.075f),BPWhite);
        }
    }
}
