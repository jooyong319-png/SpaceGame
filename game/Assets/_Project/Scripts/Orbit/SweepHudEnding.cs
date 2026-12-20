using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        // First turn off the transmitter, then let the viewers' recording play out.
        float endAt;
        int endBeat;
        bool EndingFilm => sim.M.won && (endStage == 0 || endStage >= 9);
        void EndGo(int stage)
        {
            endStage = stage; endAt = Time.unscaledTime; endBeat = 0;
            if (stage==3 && !DockStory.Seen(sim.M,"credits"))
            {
                DockStory.Remember(sim.M,"credits");
                game.Save();
            }
        }

        void FilmSound(int beat, string sound, float volume, float pitch)
        {
            if (beat <= endBeat || Event.current.type != EventType.Repaint) return;
            endBeat = beat;
            OrbitSfx.PlayPitch(sound,volume,pitch);
        }

        bool EndSkip()
        {
            var e = Event.current;
            if (e.type == EventType.MouseDown) return TakeSkipClick();
            if (e.type != EventType.KeyDown ||
                e.keyCode != KeyCode.Space && e.keyCode != KeyCode.Return && e.keyCode != KeyCode.Escape) return false;
            e.Use();
            return true;
        }

        // The ship we chose on the first broadcast makes one final pass over Earth.
        void LastOrbit(float t, float cx, float visible)
        {
            var earth = PlanetArt.Icon(0);
            float cy = 140;
            float path = reduceMotion ? .7f : Mathf.SmoothStep(0,1,t/4.1f);
            float angle = Mathf.Lerp(Mathf.PI*1.14f,Mathf.PI*2.82f,path);
            for (int i=0;i<64;i++)
            {
                float a = Mathf.PI*i/32;
                float x = cx+Mathf.Cos(a)*117;
                float y = cy+Mathf.Sin(a)*27;
                CastBox(new Rect(Mathf.Round(x),Mathf.Round(y),2,2),new Color(.41f,.79f,.86f,.42f*visible));
            }
            void Globe()
            {
                GUI.color = new Color(1,1,1,visible);
                GUI.DrawTextureWithTexCoords(new Rect(cx-58,cy-58,116,116),earth.texture,SprUV(earth));
                GUI.color = Color.white;
            }
            bool front = Mathf.Sin(angle) >= 0;
            if (front) Globe();
            var hull = CastArt("ship/"+DockHulls[Mathf.Clamp(sim.S.main,0,DockHulls.Length-1)]);
            if (hull != null)
            {
                float x = Mathf.Round(cx+Mathf.Cos(angle)*117), y = Mathf.Round(cy+Mathf.Sin(angle)*27);
                GUI.color = new Color(1,1,1,visible);
                GUI.DrawTexture(new Rect(x-16,y-13,32,26),hull,ScaleMode.ScaleToFit);
                GUI.color = Color.white;
            }
            if (!front) Globe();
        }

        void EndFinale(float t)
        {
            float signal = 1-Mathf.SmoothStep(0,1,(t-3.65f)/.58f);
            float centerX = Mathf.Round(vw*.5f);
            // Keep the old combat camera behind an opaque frame as the live signal closes.
            CastFill(AirDark);
            if (!reduceMotion && t < .43f && !game.BroadcastSurface(new Rect(centerX-458,61,916,260),t,true) && t<.36f)
            {
                float close = Mathf.SmoothStep(0,1,t/.36f);
                float half = Mathf.Round(458*(1-close));
                CastBox(new Rect(centerX-half,191,half*2,2),new Color(.57f,.98f,.88f,1-close));
            }
            float visible = Mathf.SmoothStep(0,1,(t-.26f)/.45f)*signal;
            LastOrbit(t,centerX,visible);
            GUI.color = new Color(1,1,1,visible);
            ReportText(new Rect(0,213,vw,30),"EP. "+sim.M.clone,16,"78d9ca",center);
            ReportText(new Rect(0,243,vw,72),"<b>"+UiText("방송 종료","OFF AIR")+"</b>",54,"ffd076",center);
            ReportText(new Rect(0,320,vw,28),UiText("마지막 잔해 수거 완료","Final debris recovered"),16,"c0d3e2",center);
            GUI.color = Color.white;
            if (t > .85f && signal > 0)
            {
                float a = Mathf.SmoothStep(0,1,(t-.85f)/.3f)*signal;
                GUI.color = new Color(1,1,1,a);
                ReportText(new Rect(0,437,vw,22),Loc.T("윤 대리"),13,"ffd076",center);
                ReportText(new Rect(32,465,vw-64,32),UiText("내일은 출근 도장 안 찍으셔도 돼요. 푹 주무세요.",
                    "No need to clock in tomorrow. Sleep in."),18,"e3eef8",center);
                GUI.color = Color.white;
            }
            float width = Mathf.Round(170*(reduceMotion ? 1 : Mathf.SmoothStep(0,1,t/.48f)*signal));
            CastBox(new Rect(centerX-width,369,width*2,2),new Color(.47f,.85f,.78f,.78f*signal));
            if (t >= 3.7f) FilmSound(1,"tick",.65f,.6f);
            AirBadge(reduceMotion ? 0 : 1-Mathf.SmoothStep(0,1,t/.27f));
            FadeBroadcast(Mathf.SmoothStep(0,1,(t-4.32f)/.48f));
        }

        static string ReachedOrbit(int rank) =>
            SweepSim.Orbits[SweepSim.OrbitOrder[Mathf.Clamp(rank,0,SweepSim.OrbitOrder.Length-1)]].name;

        // The live camera and the end credits look into the same seven bays.
        void StandbyRow(float cx,float y,float w,float age)
        {
            bool live=age<0;
            float step=live?68:w+14;
            float width=step*(StandbyPods+1);
            float floor=y+w*2;
            var steel=new Color(.086f,.168f,.23f);
            var back=new Color(.018f,.054f,.082f);
            CastBox(new Rect(cx-width/2,y-8,width,8),steel);
            CastBox(new Rect(cx-width/2,floor,width,5),steel);
            for (int i=0;i<=StandbyPods;i++)
            {
                float x=Mathf.Round(cx+(i-StandbyPods*.5f)*step);
                var pod=new Rect(x-w*.5f,y,w,w*2);
                bool empty=i==StandbyPods;
                float dim=live||empty ? 0 : Mathf.SmoothStep(0,1,(age-1.65f-i*.91f)/.55f);
                if(dim>0)FilmSound(i+1,"tick",.37f,1.12f-i*.082f);
                Color light=empty?CastGold:CloneTeal;
                float pulse=reduceMotion?0:(1+Mathf.Sin(Time.unscaledTime*2.7f+i*.75f))*.5f;
                CastBox(new Rect(x-step/2+1,y,step-2,2*w),back);
                CastBox(new Rect(x-15,y-6,30,13),steel);
                CastBox(new Rect(x-10,y-4,20,2),Color.Lerp(light,steel,dim));
                for(int side=-1;side<=1;side+=2)
                {
                    float edge=x+side*(step*.5f-4);
                    CastBox(new Rect(edge-1,y+5,2,2*w-10),steel);
                    CastBox(new Rect(edge-1,y+26,2,w*.66f),new Color(light.r,light.g,light.b,.29f));
                }
                var glass=ClonePod(pod);
                if(!empty)
                {
                    Rect body=BodyIn(glass);
                    body.y+=Bob(.85f,w/72,i);
                    CloneBodyArt(body,1,new Color(.90f,.97f,1),false);
                    PodFront(glass,.89f,false,i);
                    if(!reduceMotion)
                    {
                        float scan=Mathf.Repeat(Time.unscaledTime*.28f-i*.17f,1);
                        CastBox(new Rect(glass.x,glass.y+Mathf.Round(scan*(glass.height-2)),glass.width,2),
                            new Color(.56f,1,.92f,Mathf.Sin(scan*Mathf.PI)*.46f));
                    }
                }
                else
                {
                    PodFront(glass,0,false,i);
                    CastBox(glass,new Color(.86f,.44f,.08f,.08f+pulse*.08f));
                    Brackets(glass,light,6,2);
                }
                CastBox(new Rect(glass.x,glass.y,1,glass.height),new Color(light.r,light.g,light.b,.7f));
                if(dim>0)CastBox(new Rect(x-step/2,y,step,2*w),new Color(.014f,.029f,.052f,dim*.94f));
                CastBox(new Rect(x-11,floor+1,22,3),Color.Lerp(light,steel,dim));
                if(empty)ReportText(new Rect(x-30,floor+6,60,22),"#0",16,"ffce74",center);
                else if(live)
                {
                    for(int b=-3;b<=3;b++)
                    {
                        float h=reduceMotion?3:Mathf.Round(1+Mathf.Pow(Mathf.Max(0,Mathf.Cos(b*1.6f-Time.unscaledTime*4+i)),6)*6);
                        CastBox(new Rect(x+b*4-1,floor+17-h,2,h*2),light);
                    }
                }
            }
        }

        bool EndCredits(float t)
        {
            CastFill(AirDark);
            float cx = Mathf.Round(vw/2);
            StandbyRow(cx,54,94,t);
            void Credit(float y,string role,string name)
            {
                ReportText(new Rect(cx-324,y,228,32),role,15,"87c9c2",cost);
                ReportText(new Rect(cx-65,y,390,32),name,18,"e2ecfa");
            }
            float start = reduceMotion ? 0 : Mathf.Round(22*(1-Mathf.SmoothStep(0,1,t/1.5f)));
            Credit(295+start,UiText("출연","On camera"),Loc.T("청소부")+"  #"+sim.M.clone);
            Credit(332+start,UiText("정비","Maintenance"),UiText("고 영감","Go"));
            Credit(369+start,UiText("인사팀","Personnel"),Loc.T("윤 대리"));
            Credit(406+start,UiText("연출","Production"),UiText("서 PD","Producer Seo"));
            Credit(443+start,UiText("함께한 시청자들","With our viewers"), UiText("야간근무 · 애아빠 · 토성까지 외","NightShift, BabyDad, ToSaturn & more"));
            if (t>=7.3f)
            {
                FilmSound(7,"talk",.36f,.68f);
                GUI.color = new Color(1,1,1,Mathf.SmoothStep(0,1,(t-7.3f)/.34f));
                ReportText(new Rect(cx-222,497,444,44),"<color=#ff9588>#0</color>     "+DockLines.Text("E04"),22,"ffe3a2",center);
                GUI.color = Color.white;
            }
            FadeBroadcast(Mathf.Max(1-Mathf.SmoothStep(0,1,t/.44f),Mathf.SmoothStep(0,1,(t-10.35f)/.8f)));
            return t>=11.15f;
        }

        void MorningEdition(float t)
        {
            CastFill(AirDark);
            float x = Mathf.Round(vw/2)-393;
            float y = 36+(reduceMotion?0:Mathf.Round(24*(1-Mathf.SmoothStep(0,1,t/.44f))));
            var ink = new Color(.10f,.15f,.18f);
            var warm = new Color(.91f,.876f,.78f);
            CastBox(new Rect(x,y,786,528),warm);
            void Text(float left,float top,float width,float height,string text,int size,string color="1c2830",GUIStyle style=null)
                => ReportText(new Rect(x+left,y+top,width,height),text,size,color,style);
            void Rule(float top,float weight) => CastBox(new Rect(x+31,y+top,724,weight),ink);
            Text(31,15,416,52,UiText("궤도일보","The Orbital Daily"),34);
            Text(457,28,296,29,UiText("11월 25일    /    조간    1면","NOV 25    /    MORNING EDITION"),15,"354550",cost);
            Rule(72,3); Rule(79,1);
            Text(30,94,726,55,DockLines.Text("N01"),31,"121d25",center);
            Rule(159,1);
            var photo = new Rect(x+33,y+183,262,233);
            CastBox(photo,new Color(.05f,.1f,.15f));
            var earth = PlanetArt.Icon(0);
            GUI.DrawTextureWithTexCoords(new Rect(photo.x+50,photo.y+36,162,162),earth.texture,SprUV(earth));
            for (int i=0;i<40;i++)
            {
                float r = i*Mathf.PI/20f + (reduceMotion?0:t*.09f);
                float px = 106*Mathf.Cos(r), py = 97*Mathf.Sin(r);
                CastBox(new Rect(photo.center.x+Mathf.Round(px)-2,photo.center.y+Mathf.Round(py)-2,4,4),CastGold);
            }
            Text(325,183,424,28,UiText("케슬러 그룹    /    기념 행사","KESSLER GROUP    /    CELEBRATION"),16,"864323");
            Text(325,219,424,49,UiText("금빛 위성 10만 기 발사","100,000 gold satellites"),26);
            string copy=KWrap(DockLines.Text("N02"),17,416);
            int row=0;
            foreach(string line in copy.Split('\n'))
                Text(326,284+27*row++,424,26,line,17);
            Rule(440,1);
            if (t>3.15f)
            {
                FilmSound(1,"tick",.38f,.76f);
                GUI.color = new Color(1,1,1,Mathf.SmoothStep(0,1,(t-3.15f)/.42f));
                Text(34,456,720,36,DockLines.Text("N03"),17);
                GUI.color = Color.white;
            }
            FadeBroadcast(Mathf.Max(1-Mathf.SmoothStep(0,1,t/.48f),Mathf.SmoothStep(0,1,(t-9)/.8f)));
        }

        bool EndingNew()
        {
            if (!EndingFilm) return false;
            if (endStage == 0)
            {
                if (!sim.M.awaitingSignOff && DockStory.Seen(sim.M,"credits"))
                {
                    endStage = 3; endAt = -10;
                    return false;
                }
                EndGo(sim.M.awaitingSignOff ? 9 : 10);
            }
            if (endStage == 9) { ReturnSequence(Time.unscaledTime-endAt); return true; }
            float t = Time.unscaledTime-endAt;
            if (t > .32f && EndSkip())
            {
                EndGo(endStage == 12 ? 3 : endStage+1);
                return true;
            }
            if (Event.current.type != EventType.Repaint) return true;
            bool advance;
            if (endStage == 10) { EndFinale(t); advance = t >= 4.8f; }
            else if (endStage == 11) advance = EndCredits(t);
            else { MorningEdition(t); advance = t >= 9.8f; }
            if (t > .32f) SkipHint();
            if (advance) EndGo(endStage == 12 ? 3 : endStage+1);
            return true;
        }
    }
}
