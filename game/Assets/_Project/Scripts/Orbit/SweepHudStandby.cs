using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        // One timetable for the CCTV reveal, the relay clicks and the first live reaction.
        const float LabFirstLight = .48f, LabStep = .245f, LabChatAt = LabFirstLight+4*LabStep;
        const float LabLastLight = LabFirstLight+StandbyPods*LabStep;
        float labAge = -1;
        SweepState labOwner;
        bool labReply;

        void TickStandby()
        {
            if (!sim.M.cleanReady || sim.S != labOwner)
            {
                labOwner = sim.S;
                labAge = -1;
                labReply = false;
            }
            // Keep the shot where it was while the player is in an overlay or another room.
            if (!sim.M.cleanReady || !RadioVisible || radioT>0 || sim.M.pendingEpisode!=0 ||
                !string.IsNullOrEmpty(sim.S.pendingRadio)) return;
            float prev = labAge;
            labAge = prev<0 ? 0 : prev+Mathf.Min(Time.unscaledDeltaTime,.1f);
            if (prev<0) OrbitSfx.PlayPitch("screen_tune",.47f,.74f);
            if (prev<LabFirstLight && labAge>=LabFirstLight) OrbitSfx.PlayPitch("lab_valve",.62f,1);
            if (prev>=LabLastLight+.6f) return;
            for (int i=0;i<=StandbyPods;i++)
            {
                float at=LabFirstLight+i*LabStep;
                if (prev<at && labAge>=at)
                {
                    if (i<StandbyPods) OrbitSfx.PlayPitch("tape_click",.26f,.70f+.035f*i);
                    else OrbitSfx.PlayPitch("glass_ping",.48f,.62f);
                }
            }
            if (labReply && labAge>=LabChatAt)
            {
                labReply=false;
                if (ChatMode==ChatFull)
                {
                    PublishChat(new ChatLine {who=Loc.T("청소부"),text=DockLines.Text("J05"),color="73dfff"});
                    React(new Remark(Viewer.Night,DockLines.Text("J06")),1.25f);
                    chatNext=Time.unscaledTime+6;
                }
            }
        }

        void StandbyMonitor()
        {
            if (labAge<0 || radioT>0 || Event.current.type!=EventType.Repaint) return;
            var frame = new Rect(Mathf.Round(ox)+219,42,520,245);
            var picture = new Rect(frame.x+4,frame.y+30,512,211);
            CastBox(frame,new Color(.012f,.042f,.064f));
            CastBox(InsetDeck(frame,3),new Color(.032f,.09f,.122f));
            ReportText(new Rect(frame.x+17,frame.y+5,395,22),UiText("관문 너머    /    대기실","Beyond the gate    /    Standby"),14,"b2eede");
            CastBox(new Rect(frame.xMax-72,frame.y+13,6,6),ReportAlert);
            ReportText(new Rect(frame.xMax-59,frame.y+5,46,22),"LIVE",13,"ff9681");
            CastBox(picture,AirDark);
            if (labAge>.10f || reduceMotion) LabView(picture,true,labAge);
            if (!reduceMotion && labAge<.46f)
            {
                float a=1-Mathf.SmoothStep(0,1,labAge/.46f);
                int tick=Mathf.FloorToInt(labAge*20);
                for(int i=0;i<29;i++)
                {
                    float x=(i*197+tick*43)%378, y=(i*47+tick*97)%207;
                    CastBox(new Rect(picture.x+x,picture.y+y,36+(i*27)%95,1+i%3),
                        new Color(.49f,.89f,.91f,a*(.22f+.06f*(i%4))));
                }
                CastBox(new Rect(picture.x,picture.y+Mathf.Round(labAge*445),512,3),new Color(.83f,1,.96f,a*.54f));
            }
            MonitorLight(picture,CloneTeal,0,.32f);
            Brackets(frame,CloneTeal,11,2);
        }

        // Baked at native pixel size by tools/standby-lab. Only load this set on the last orbit.
        sealed class StandbyArt
        {
            public readonly Texture2D wall=Layer("wall"), tank=Layer("tank"), glass=Layer("glass"),
                sleepers=Layer("sleepers"), rig=Layer("rig"), shade=Layer("shade");
            static Texture2D Layer(string name) => Resources.Load<Texture2D>("cast/standby_"+name);
        }
        StandbyArt lab;

        // World origin is the left edge of the CCTV frame. All seven sockets share a 120px pitch.
        // Clip to the camera using UVs, never the surrounding cockpit or the letterbox area.
        void LabView(Rect view, bool live, float age)
        {
            lab ??= new StandbyArt();
            const int pitch=120, first=120;
            float camera=reduceMotion ? 1 : Mathf.SmoothStep(0,1,(age-.26f)/7.22f);
            float zoom=live ? view.height/344 : view.height/318;
            float focus=live ? 480 : Mathf.Lerp(289,708,camera);
            float top=live ? 0 : 7;
            // Snap the rail once, so each column keeps exactly the same width in screen pixels.
            float pitchPx=Mathf.Round(pitch*zoom*scale);
            float rail=Mathf.Round(view.center.x*scale-focus*pitchPx/pitch);
            float clock=reduceMotion ? 0 : Mathf.Floor(age*30)/30;
            float X(float x) => (rail+Mathf.Round(x*pitchPx/pitch))/scale;
            float Y(float y) => Mathf.Round((view.y+(y-top)*zoom)*scale)/scale;
            void Blit(Texture2D texture, float x,float y,float brightness,int slot=-1)
            {
                int cut=slot<0?0:slot*pitch;
                int w=slot<0?texture.width:pitch;
                float x0=X(x), x1=X(x+w), y0=Y(y), y1=Y(y+texture.height);
                float l=Mathf.Max(x0,view.x), r=Mathf.Min(x1,view.xMax);
                float t=Mathf.Max(y0,view.y), b=Mathf.Min(y1,view.yMax);
                if (r<=l || b<=t) return;
                float sx=w/(texture.width*(x1-x0)), sy=1/(y1-y0);
                GUI.color=new Color(brightness,brightness,Mathf.Min(1,.075f+brightness),1);
                GUI.DrawTextureWithTexCoords(Rect.MinMaxRect(l,t,r,b),texture,
                    new Rect((float)cut/texture.width+(l-x0)*sx,(y1-b)*sy,(r-l)*sx,(b-t)*sy));
                GUI.color=Color.white;
            }

            float power=live ? Mathf.SmoothStep(.34f,1,(age-.3f)/2) : 1;
            Blit(lab.wall,-160+(focus-480)*.34f,0,power);
            for (int i=0;i<=StandbyPods;i++)
            {
                bool empty=i==StandbyPods;
                int x=first+pitch*i, origin=x-pitch/2;
                if (X(origin)>=view.xMax || X(origin+pitch)<=view.x) continue;
                float on;
                if(live) on=Mathf.SmoothStep(0,1,(age-LabFirstLight-i*LabStep)/.38f);
                else if(empty) on=Mathf.SmoothStep(.27f,1,(age-6.03f)/1.18f);
                else on=1-.64f*Mathf.SmoothStep(0,1,(age-5.7f-i*.31f)/.91f);
                float intensity=.14f+.86f*on;
                Blit(lab.tank,origin,0,intensity,i);
                if(!empty)
                {
                    float drift=reduceMotion?0:Mathf.Round(2.2f*Mathf.Sin(clock*1.63f+i*2.1f));
                    Blit(lab.sleepers,origin,drift,intensity,i);
                    if (on>0 && !reduceMotion)
                    {
                        for(int j=0;j<9;j++)
                        {
                            float phase=Mathf.Repeat(clock*(.14f+.029f*(j%4))+i*.136f+j*.39f,1);
                            float px=X(x+(j%2==0?1:-1)*(16+j%6+Mathf.Round(2*Mathf.Sin(phase*12+i+j))));
                            float py=Y(223-Mathf.Round(phase*137));
                            float size=Mathf.Max(1,Mathf.Round(zoom*(j%4==0?2:1)));
                            if(px<view.x || px+size>view.xMax) continue;
                            CastBox(new Rect(px,py,size,size),new Color(.65f,1,.94f,on*Mathf.Sin(phase*Mathf.PI)*.77f));
                        }
                    }
                }
                Blit(lab.glass,origin,0,intensity,i);
            }
            Blit(lab.rig,-240-(focus-480)*.39f,0,.84f);
        }

        bool EndCredits(float t)
        {
            CastFill(AirDark);
            LabView(new Rect(0,0,vw,RefH),false,t);
            float cx=Mathf.Round(vw*.5f);
            // Leave the service lamps visible, even when the writing has faded out.
            float edge=cx-510;
            if (edge>0) CastBox(new Rect(0,0,edge,RefH),new Color(.012f,.035f,.086f,.90f));
            GUI.DrawTexture(new Rect(edge,0,595,RefH),lab.shade);
            float x=cx-427;
            float creditAlpha=Mathf.SmoothStep(0,1,(t-.14f)/.52f)*(1-Mathf.SmoothStep(0,1,(t-6.38f)/.95f));
            if (creditAlpha>0)
            {
                void Credit(float y,string role,string name)
                {
                    ReportText(new Rect(x,y,131,33),role,15,"87c9c2",cost);
                    ReportText(new Rect(x+158,y,260,33),name,19,"e2ecfa");
                }
                GUI.color=new Color(1,1,1,creditAlpha);
                Credit(166,UiText("출연","On camera"),Loc.T("청소부")+"  #"+sim.M.clone);
                Credit(208,UiText("정비","Maintenance"),UiText("고 영감","Go"));
                Credit(250,UiText("인사팀","Personnel"),Loc.T("윤 대리"));
                Credit(292,UiText("연출","Production"),UiText("서 PD","Producer Seo"));
                ReportText(new Rect(x+9,358,385,25),UiText("함께한 시청자들","With our viewers"),15,"87c9c2",center);
                ReportText(new Rect(x-10,389,423,30),UiText("야간근무 · 애아빠 · 토성까지 외","NightShift, BabyDad, ToSaturn & more"),17,"e2ecfa",center);
                GUI.color=Color.white;
            }
            if(t>=.36f) FilmSound(1,"lab_valve",.73f,.86f);
            if(t>=3.28f) FilmSound(2,"lab_valve",.50f,1.13f);
            if(t>=6.13f) FilmSound(3,"tape_click",.44f,.71f);
            if(t>=7.63f)
            {
                FilmSound(4,"radio_ready",.63f,.76f);
                float open=Mathf.SmoothStep(0,1,(t-7.63f)/.28f);
                var msg=new Rect(cx-317,Mathf.Round(270+(reduceMotion?0:10*(1-open))),275,83);
                if(ChatMode==ChatFull)
                {
                    FeedFrame(msg,0,false);
                    ReportText(new Rect(msg.x+23,msg.y+3,231,18),UiText("방송 채팅","Stream chat"),12,"afcedb");
                }
                GUI.color=new Color(1,1,1,open);
                ReportText(new Rect(msg.x+22,msg.y+30,243,45),"<color=#ff9588>#0</color>    "+DockLines.Text("E04"),23,"fff2d0");
                GUI.color=Color.white;
            }
            FadeBroadcast(Mathf.Max(1-Mathf.SmoothStep(0,1,t/.58f),Mathf.SmoothStep(0,1,(t-10.35f)/.8f)));
            return t>=11.15f;
        }
    }
}
