using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        BossPatternTarget patrolView;
        bool patrolArmed, patrolFired, patrolBurst;
        static readonly string[] PatrolLaunchSounds = {
            "boss_shell_launch","mine_set","boss_lock","boss_ore","boss_vortex","boss_ice_split",
            "boss_nozzle","boss_arc","gravity_jet","freeze_cast","boss_solar_cut","boss_tear"
        };
        static readonly Color32[] PatrolInk = {
            BPHot, new Color32(255,171,47,255),new Color32(255,86,50,255),new Color32(255,189,55,255),
            new Color32(255,93,64,255),new Color32(67,244,220,255),new Color32(68,178,255,255),
            new Color32(109,159,255,255),new Color32(255,111,37,255),new Color32(84,228,255,255),
            new Color32(255,190,36,255),new Color32(222,93,255,255)
        };

        void DrawPatrolShot(Junk gate,BossPatternState b)
        {
            var q=b.patrolShot;
            if(patrolView!=q){
                patrolView=q;patrolArmed=patrolFired=patrolBurst=podIgnited=false;
            }
            int z=sim.BossRank;
            var colour=PatrolInk[z];
            double elapsed=sim.R.t-q.launchTime;
            if(q.junk==null){
                if(!patrolArmed){
                    OrbitSfx.PlayPitch("peril_tick",.57f,1.23f-.022f*z);
                    patrolArmed=true;
                }
                float heat=Mathf.Clamp01(1+(float)(elapsed/SweepSim.PatrolWindup));
                var mouth=BPos(gate.x,gate.y);
                float extent=GateVisHalf*bpH/(2*cam.orthographicSize);
                for(int j=0;j<8;j++){
                    float a=j*.7854f+(GentleHazards?0:.78f*heat);
                    float reach=(1.18f-.78f*heat)*extent;
                    var inner=Along(mouth,a,reach);
                    var outer=Along(mouth,a,reach+4+8*heat);
                    StrokeShot(outer,inner,BPInk,4);
                    StrokeShot(outer,inner,colour,2);
                    BRect(inner.x-1,inner.y-1,3,3,BPWhite);
                }
                BDisc(mouth.x,mouth.y,4+RoundPx(heat*14),FadeInk(colour,.31));
                if(heat>.21f)PatrolBody(z,mouth,6+RoundPx(heat*7),-1.57f,heat*.63f,colour);
                ReflectAttack(mouth,38,heat*.60f);
                return;
            }

            var head=BPos(q.x,q.y);
            int radius=Mathf.Max(5,RoundPx(q.radius*bpH/(100*cam.orthographicSize)));
            if(q.done || q.absorbed){
                if(!patrolBurst){
                    patrolBurst=true;
                    OrbitSfx.PlayPitch(z==5||z==9?"ice_crack":z==7?"boss_static":z==11?"stellar_break":
                        z==10?"boss_solar_hit":q.done?"break":"boss_scrap_burst",.65f,q.done?1.24f:1.05f);
                    if(q.absorbed){
                        OrbitSfx.PlayPitch("boss_contact",.74f,.95f);
                        if(!GentleHazards){
                            shake=Mathf.Max(shake,.16f+.006f*z);
                            hitStop=Mathf.Max(hitStop,.038f);
                        }
                    }
                }
                bpHits=b.hitsTaken;
                PatrolBreak(z,head,radius,(float)(sim.R.t-q.resolvedAt),colour,q.absorbed);
                return;
            }
            if(!patrolFired){
                OrbitSfx.PlayPitch(PatrolLaunchSounds[z],.63f,1.09f);
                if(z==1 || z==2 || z==3)OrbitSfx.PlayPitch("boss_shell_launch",.49f,z==3?.8f:1.17f);
                patrolFired=true;
            }
            if(elapsed<.24){
                var at=BPos(q.startX,q.startY);
                BSparks(at.x,at.y,elapsed*3,colour,13);
                ReflectAttack(at,42,.86*(1-elapsed/.24));
            }
            if(z==6 && !podIgnited && q.flight>=.18){
                podIgnited=true;
                OrbitSfx.PlayPitch("boss_charge_rush",.54f,1.08f);
            }
            float angle=PatrolTrail(z,q,head,radius,colour);
            if(z==7){
                for(int j=0;j<4;j++){
                    float a=j*1.571f+(float)elapsed*2.2f;
                    var tip=Along(head,a,radius*(j%2==0?1.4f:1.14f));
                    ForkArc(head.x,head.y,tip.x,tip.y,j+(int)(elapsed*10),GentleHazards?.22:.57,true);
                }
            }
            DrawPatrolHead(z,head,radius,angle,(float)elapsed+.63f,colour,(float)q.flight);
            ReflectAttack(head,21+radius*1.04,.65);
        }

        bool podIgnited;
        Vector2Int PatrolSample(BossPatternTarget q, double progress)
        {
            sim.PatrolPoint(q,System.Math.Clamp(progress,0,1),out double x,out double y);
            return BPos(x,y);
        }

        float PatrolTrail(int z,BossPatternTarget q,Vector2Int head,int radius,Color32 colour)
        {
            // Follow the smooth trajectory before pixel snapping. For tumbling,
            // spiralling and zigzag rounds the path must not abruptly flip the face.
            double ax=q.startX,ay=q.startY,bx=q.endX,by=q.endY;
            if(z==1 || z==2 || z==5 || z==6 || z==9){
                sim.PatrolPoint(q,System.Math.Max(0,q.flight-.05),out ax,out ay);
                sim.PatrolPoint(q,System.Math.Min(1,q.flight+.05),out bx,out by);
            }
            float angle=Mathf.Atan2((float)(ay-by),(float)(bx-ax));
            float pulse=(float)sim.R.t;
            Vector2Int prev=head;
            int seed=(int)(pulse*(GentleHazards?2:15));
            // Sample a short interval of actual travelled positions. The wake never aims
            // at the player and cannot be mistaken for a second incoming projectile.
            double span=z==8||z==9?.28:z==6?.23:z==1?.13:.19;
            for(int i=1;i<=14;i++){
                float u=i/14f;
                var p=PatrolSample(q,q.flight-u*span);
                float strength=1-u;
                if(prev!=p){
                    if(z==2){
                        StrokeShot(prev,p,BPInk,4);StrokeShot(prev,p,i%2==0?BPLight:colour,2);
                    }else if(z==7 && i<10){
                        ForkArc(prev.x,prev.y,p.x,p.y,seed+i,.36f,true);
                    }else{
                        int w=Mathf.Max(1,RoundPx(strength*radius*(z==8||z==10?.95:.53)));
                        StrokeShot(prev,p,FadeInk(colour,strength*.93),w);
                        StrokeShot(prev,p,FadeInk(z==8?BPGold:BPWhite,strength),Mathf.Max(1,w/3));
                    }
                    if(!GentleHazards && (i&1)==1){
                        float offset=Mathf.Sin(pulse*7+i)*.26f;
                        var flake=Along(p,angle+(i%4==1?1.57f:-1.57f)+offset,radius*(.48f+u*.38f));
                        if(z==8 || z==3)Gem(flake,1+i%3,i,strength);
                        else if(z==9||z==5)Prism(flake.x,flake.y,2,4,angle+.21*i,false);
                        else StrokeShot(flake,Along(flake,angle,3+u*5),FadeInk(colour,strength),2);
                    }
                }
                prev=p;
                if(q.flight<=u*span)break;
            }
            if(z==6 && q.flight>.18){
                for(int s=-1;s<=1;s+=2){
                    var src=Along(head,angle+1.571f*s,radius*.65f);
                    var tip=Along(src,angle+Mathf.PI,(radius+21)*(1-Mathf.SmoothStep(0,1,(float)q.flight)));
                    StrokeShot(src,tip,colour,3);StrokeShot(src,tip,BPWhite);
                }
            }
            return angle;
        }

        void PatrolBreak(int z,Vector2Int p,int radius,float age,Color32 colour,bool hit)
        {
            if(age<0 || age>.68f)return;
            if(hit){
                IceDamageRim(age,sim.Boss.lastFuelDamage);
                GlassStrike(p.x,p.y,age,1-age/.68f,.8f);
            }
            float reach=GentleHazards?38:Mathf.Max(hit?94:57,radius*1.46f);
            float life=Mathf.Clamp01(age/(hit?.53f:.38f));
            if(life>=1)return;
            float spread=1-(1-life)*(1-life);
            float alpha=1-life;
            if(z==5||z==9)IceScatter(p.x,p.y,Mathf.RoundToInt(reach*.45f),z,age);
            PatrolFragments(z,p,colour,spread,reach,alpha);
            for(int i=0;i<(hit?12:8);i++){
                float a=i*2.39996f+z;
                float d=reach*spread*(.45f+(Fleck(i,z)%49)*.01f);
                var chip=Along(p,a,d);
                var end=Along(chip,a,alpha*(hit?15:10));
                if(z==7 && i%2==0 && life<.62f)ForkArc(p.x,p.y,end.x,end.y,i+z,.72f,true);
                else StrokeShot(chip,end,FadeInk(i%3==1?BPWhite:colour,alpha),1+i%3);
                if(i%2==0 && life<.73f){
                    if(z==11)Prism(chip.x,chip.y,3,6,a+age*12,true);
                    else if(z==8||z==3)Gem(chip,3,i,alpha);
                    else {
                        var frag=Along(chip,a+1.57f,alpha*6);
                        Facet(chip,end,frag,FadeInk(colour,alpha));
                    }
                }
            }
            PatrolFlash(z,p,radius,life,colour);
            if(hit){
                for(int j=0;j<5;j++){
                    float a=j*1.2566f+z;
                    var mid=Along(p,a,spread*55);
                    var tip=Along(mid,a+.48f,spread*32);
                    StrokeShot(p,mid,FadeInk(BPLight,.62*alpha),2);
                    StrokeShot(mid,tip,FadeInk(BPWhite,.52*alpha));
                }
            }
            ReflectAttack(p,56,alpha);
        }

        void PatrolFlash(int z,Vector2Int p,int radius,float life,Color32 colour)
        {
            if(life>=.48f)return;
            float size=(radius+6)*(1-life/.48f);
            for(int i=0;i<9;i++){
                float a=2.39996f*i+z;
                var ray=Along(p,a,size*(i%2==0?1.53f:.91f));
                var l=Along(p,a-1.57f,size*.22f);var r=Along(p,a+1.57f,size*.22f);
                Facet(l,r,ray,FadeInk(colour,.88f*FlashMul));
                StrokeShot(p,ray,FadeInk(BPWhite,.83f*FlashMul));
            }
            int core=RoundPx(size*.36f);
            BDisc(p.x,p.y,core,FadeInk(BPWhite,.93f*FlashMul));
        }

        // Debris keeps the profile of the round for a few frames after impact.
        void PatrolFragments(int z,Vector2Int p,Color32 ink,float spread,float reach,float fade)
        {
            float d=spread*reach;
            var bright=FadeInk(BPWhite,fade);
            var c=FadeInk(ink,fade);
            if(z==4 || z==5 || z==10){
                int arms=z==4?3:2;
                float curl=z==4?1.9f:z==5?-1.38f:1.1f;
                for(int k=0;k<arms;k++){
                    float a=6.2832f*k/arms+.8f+curl*spread;
                    var prev=Along(p,a,d*.82f);
                    for(int j=1;j<=14;j++){
                        float t=j/14f;
                        var at=Along(p,a+t*curl,d*(.82f-(z==4?.51f:.18f)*t));
                        StrokeShot(prev,at,t<.28f?bright:c,1+RoundPx(4*(1-t)*fade));
                        prev=at;
                    }
                }
            }else if(z==1 || z==2 || z==6){
                // Mine feet, cable splinters and the two spent engines.
                int count=z==1?4:z==6?2:3;
                for(int k=0;k<count;k++){
                    float a=6.2832f*k/count+.56f;
                    var at=Along(p,a,d*.87f);
                    var end=Along(at,a+spread*3,fade*(z==2?24:16));
                    StrokeShot(at,end,FadeInk(BPInk,fade),6);
                    StrokeShot(at,end,c,4);
                    if(z==1)StrokeShot(Along(end,a+spread*3+1.571f,6*fade),Along(end,a+spread*3-1.571f,6*fade),bright,3);
                    else StrokeShot(at,Along(at,a+3.14f,fade*13),bright,2);
                }
            }else if(z==3 || z==8){
                for(int k=0;k<7;k++){
                    var at=Along(p,k*2.4f,d*(.7f+.15f*(k%3)));
                    at.y-=RoundPx(spread*spread*reach*.29f);
                    if(z==3)Gem(at,1+RoundPx(fade*5),k,fade);
                    else {
                        BDisc(at.x,at.y,1+RoundPx(5*fade),FadeInk(BPInk,fade));
                        StrokeShot(at,Along(at,k*2.4f,8*fade),c,3);
                    }
                }
            }else if(z==11){
                for(int k=-2;k<=2;k++){
                    int side=(k&1)==0?-1:1;
                    int x=p.x+RoundPx(side*d*.69f), y=p.y+RoundPx(k*d*.25f);
                    BLine(x,y,x+RoundPx(side*fade*32),y,c,3);
                    BLine(x,y+2,x+RoundPx(side*fade*16),y+2,bright);
                }
            }
        }
    }
}
