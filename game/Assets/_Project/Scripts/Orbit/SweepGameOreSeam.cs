using System;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        static readonly Color32 OreWall=new Color32(86,57,52,255);
        static readonly Color32 OreFace=new Color32(174,117,61,255);
        static readonly Color32 OreShadow=new Color32(46,32,40,255);
        static readonly Color32 OreQuartz=new Color32(255,245,185,255);
        readonly SpriteRenderer[] oreRocks=new SpriteRenderer[3];
        void HideOreRocks()
        {
            for(int i=0;i<oreRocks.Length;i++)
                if(oreRocks[i]!=null)oreRocks[i].enabled=false;
        }

        Vector2Int OreGlass(int i) => new Vector2Int(bpW/2+(i-1)*154,bpH/2+(i==1?-45:33+i*18));

        // Follow the ship until it is seated. Once active, the visual samples exactly
        // the same polyline as the drag trace and the two entrance hitboxes.
        Vector2Int OrePoint(BossPatternTarget q,Vector2Int c,BossPatternState b) =>
            b.phase==2 ? BPos(q.x,q.y) : c+new Vector2Int(RoundPx(q.startX),-RoundPx(q.startY));

        void DrawOreSeam(BossPatternState b,Vector2Int c)
        {
            float reveal=Ramp(SectorPose(b),.77,1);
            if(reveal<=0)return;
            bool release=b.phase==3,failed=release&&!b.success;
            double now=sim.R.t;
            int last=b.targets.Count-1;
            for(int i=0;i<=last;i++){
                var q=b.targets[i];
                var p=OrePoint(q,c,b);
                bool cut=q.done || failed&&b.t>.23;
                var tint=cut?OreShadow:BPGold;
                // Thin faults first. The gold path and its ends stay on top.
                for(int j=-1;j<=1;j+=2){
                    int a=p.x+Fleck(i,j)%16-7,d=p.y+j*(10+Fleck(i+1,j)%13);
                    BLine(p.x,p.y,a,d,FadeInk(OreShadow,reveal),4);
                    BLine(p.x,p.y,a,d,FadeInk(cut?OreWall:BPGold,reveal),2);
                    BLine(a,d,a+j*9,d+j*4,FadeInk(tint,reveal));
                }
                if(i==0)continue;
                var prev=b.targets[i-1];var v=OrePoint(prev,c,b);
                bool opened=cut && (prev.done||failed);
                int u=(v.x+p.x)/2+Fleck(i,4)%6-3;
                int y=(v.y+p.y)/2+Fleck(i,9)%9-4;
                for(int pass=0;pass<3;pass++){
                    int w=pass==0?9:pass==1?6:2;
                    var metal=pass==0?OreShadow:opened?(pass==1?Carbon:BPInk):pass==1?OreFace:BPGold;
                    BLine(v.x,v.y,u,y,FadeInk(metal,reveal),w);
                    BLine(u,y,p.x,p.y,FadeInk(metal,reveal),w);
                }
                if(opened){
                    double age=now-Math.Max(prev.resolvedAt,q.resolvedAt);
                    if(age<.24)BLine(v.x,v.y,p.x,p.y,FadeInk(BPOk,1-age/.24),3);
                }
            }
            for(int i=0;i<=last;i++){
                var q=b.targets[i];var p=OrePoint(q,c,b);
                bool end=i==0||i==last;
                bool active=b.phase==2 && sim.NextSeamPoint(i);
                if(q.done){
                    double age=now-q.resolvedAt;
                    MetalSparks(p,1.57,age,BPGold,i,8,28);
                    if(age<.16)BLine(p.x-7,p.y,p.x+7,p.y,FadeInk(OreQuartz,1-age/.16),4);
                    if(b.success) {
                        double lag=(b.signature.direction>0?i:last-i)*.022;
                        OreReward(p,b.t-lag,i);
                    }
                    continue;
                }
                if(failed && b.t>.23)continue;
                int r=end?13:4+Fleck(i)%4;
                if(active && !end)r=10;
                Gem(p,r,i,reveal);
                if(!active)continue;
                // A lost drag can resume on this facet. Show the direction, not a second path.
                double travel=GentleHazards?.42:(b.t*1.55)%1;
                int dir=b.step==0?(i==0?1:-1):b.signature.direction;
                int x=p.x+dir*(r+2+RoundPx(travel*8));
                for(int j=-1;j<=1;j+=2) {
                    BLine(x,p.y+6*j,x+dir*5,p.y,Carbon,5);
                    BLine(x,p.y+6*j,x+dir*5,p.y,BPWhite,2);
                }
                int sparkle=RoundPx((1-travel)*9)+2;
                int a=p.x-r/3,y=p.y+r/2;
                BLine(a-sparkle,y,a+sparkle,y,BPWhite);
                BLine(a,y-sparkle,a,y+sparkle,BPWhite);
            }
            if(failed)DrawOreVolley(b,c);
        }

        void Gem(Vector2Int p,int r,int seed,double alpha)
        {
            int tilt=Fleck(seed)%5-2;
            for(int i=-r;i<=r;i++){
                int w=r-Math.Abs(i)*2/3,shift=i*tilt/r;
                int x=p.x+shift,y=p.y+i;
                BRect(x-w-2,y,w*2+4,1,FadeInk(OreShadow,alpha));
                BRect(x-w,y,w*2,1,FadeInk(i>0?BPGold:OreFace,alpha));
                BRect(x-w,y,w+i/3,1,FadeInk(i>0?OreQuartz:BPGold,alpha));
                BPixel(x+w-1,y,FadeInk(i>0?OreQuartz:ReactorHeat,alpha));
            }
        }

        void OreReward(Vector2Int p,double age,int id)
        {
            if(age<0 || age>.47)return;
            double t=age/.47;
            for(int j=0;j<3;j++){
                int hash=Fleck(id,j);
                int x=p.x+RoundPx(t*(hash%70-35));
                int y=p.y+RoundPx(t*(73+hash%65)-133*t*t);
                int r=1+RoundPx((1-t)*(2+j));
                Gem(new Vector2Int(x,y),r,hash,1-t*t);
            }
        }

        void DrawOreVolley(BossPatternState b,Vector2Int c)
        {
            if(b.t>=sim.BossImpactAt)return;
            for(int i=0;i<3;i++) {
                var p=OrePoint(b.targets[1+i*3],c,b);
                double u=Math.Max(0,(b.t-.16)/(sim.BossImpactAt-.16));
                double f=u*u;
                var to=OreGlass(i);
                int x=p.x+RoundPx((to.x-p.x)*f+(i-1)*29*Math.Sin(u*Math.PI));
                int y=p.y+RoundPx((to.y-p.y)*f+(GentleHazards?12:50)*Math.Sin(u*Math.PI));
                int r=RoundPx(9+u*13+f*(GentleHazards?13:i==1?50:34));
                MetalSparks(p,1.57,b.t-.11,BPGold,14+i,13,48);
                OreBoulder(new Vector2Int(x,y),r,i,u);
                ReflectAttack(new Vector2Int(x,y),r+37,u*.56);
                for(int j=0;j<8;j++) {
                    int seed=Fleck(i,j);
                    double a=seed*.01+u*2;
                    double range=(.86+seed%70*.01)*r;
                    int px=x+RoundPx(range*Math.Cos(a)),py=y+RoundPx(range*Math.Sin(a));
                    BLine(px,py,px-RoundPx((x-p.x)*.11),py-RoundPx((y-p.y)*.11),
                        FadeInk(j%3==0?OreQuartz:BPGold,.25+u*.58),1+j%2);
                }
            }
        }

        // Use the orbit's actual ore sprite. Keep it behind the sparkling fragments, and
        // separate from live salvage so the projectile cannot yield money on contact.
        void OreBoulder(Vector2Int p,int r,int id,double t)
        {
            if(r<=0)return;
            var rock=oreRocks[id];
            if(rock==null) {
                var ore=Resources.Load<Sprite>("junk/junk_sig_ore");
                if(ore==null)return;
                rock=oreRocks[id]=Make(ore,Vector3.zero,1,Color.white,189);
            }
            float unit=cam.orthographicSize*2/bpH;
            var centre=new Vector3(cam.transform.position.x,cam.transform.position.y,0);
            var at=centre+unit*new Vector3(p.x-bpW/2,p.y-bpH/2,0);
            float size=2*r*unit/rock.sprite.bounds.size.x;
            float spin=(float)(137*id+(GentleHazards?28:id==1?134:-81)*t);
            rock.enabled=true;
            rock.color=new Color(1,.88f,.76f);
            rock.transform.SetPositionAndRotation(at,Quaternion.Euler(0,0,spin));
            rock.transform.localScale=new Vector3(size*(id==1?1:.86f),size,1);
        }
    }
}
