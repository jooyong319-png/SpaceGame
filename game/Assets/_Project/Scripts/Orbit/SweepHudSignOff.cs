using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        // Short live reactions during a cut use the same colours, names and frame as dock chat.
        // They never enter the gameplay queue, so they cannot outlive the shot.
        void TransmissionChat(float x,float bottom,float age,string channel,Viewer first,string a,
            Viewer second,string b,float delay,string last=null,float width=286)
        {
            if (ChatMode != ChatFull || age < 0) return;
            float open = reduceMotion ? 1 : Mathf.SmoothStep(0,1,age/.25f);
            float row2 = Mathf.SmoothStep(0,1,(age-delay)/.22f);
            float row3 = last == null ? 0 : Mathf.SmoothStep(0,1,(age-delay-1.33f)/.22f);
            float h = Mathf.Round(66+row2*29+row3*29);
            var frame = new Rect(Mathf.Round(x),Mathf.Round(bottom-h+12*(1-open)),width,h);
            FeedFrame(frame,0,false);
            ReportText(new Rect(frame.x+21,frame.y+6,width-35,17),channel,11,"a9ced9");
            CastBox(new Rect(frame.x+9,frame.y+ChatBar,width-18,1),new Color(.37f,.73f,.81f,.45f));
            void Line(int row, Viewer viewer,string msg,float alpha)
            {
                if (alpha < .68f) return;
                var entry = new Remark(viewer,msg);
                GUI.color = new Color(1,1,1,alpha);
                ReportText(new Rect(frame.x+13,frame.y+34+row*29,width-26,23),
                    "<color=#"+entry.Color+">"+entry.Name+"</color>   "+msg,15,"dfecf3");
                GUI.color = Color.white;
            }
            Line(0,first,a,open); Line(1,second,b,row2); Line(2,Viewer.Night,last,row3);
        }

        void CommercialBreak(float t)
        {
            // The control room cuts to an ordinary sponsor slot.
            float cx = Mathf.Round(vw/2);
            CastFill(new Color(.033f,.19f,.25f));
            for (int i=0; i<19; i++)
            {
                int x = (int)(i*197 + (reduceMotion ? 0 : t*30)) % (int)vw;
                int y = (i * 109) % 570;
                CastBox(new Rect(x,y,22,4),new Color(.45f,.91f,.93f,.21f));
                CastBox(new Rect(x+9,y-9,4,22),new Color(.45f,.91f,.93f,.21f));
            }
            ReportText(new Rect(26,21,194,24),UiText("KSL    /    광고","KSL    /    AD"),15,"a4dee7");
            var tooth = new[]{"01111100111110","11111111111111","11111111111111","11111111111111","11111111111111","01111111111110","01111111111110","01111100111110","00111000011100","00111000011100","00110000001100"};
            for (int i=0;i<tooth.Length;i++)
                for (int j=0;j<14;j++)
                    if (tooth[i][j]=='1') CastBox(new Rect(cx-70+j*10,125+i*10,10,10),i>=8 ? CloneTeal : Color.white);
            ReportText(new Rect(cx-360,277,720,70),UiText("오늘도 깨끗하게!", "A sparkling clean day!"),44,"ffffff",center);
            ReportText(new Rect(cx-350,360,700,40),UiText("케슬러 치약   2 + 1", "KESSLER TOOTHPASTE   2 + 1"),23,"9ffadb",center);
            ReportText(new Rect(cx-350,470,700,36),UiText("잠시 후 방송이 계속됩니다", "The show will resume shortly"),15,"c0dae5",center);
            FadeBroadcast(1-Mathf.SmoothStep(0,1,t/.16f));
        }

        const float ReturnDuration=3.8f, ReplyAt=2.28f, ReplyEnd=3.52f, StopKeyAt=4.65f;

        void ConfirmSignOff()
        {
            if (endStage!=9 || Time.unscaledTime-endAt<ReturnDuration+StopKeyAt || !sim.SignOff())return;
            game.Save();
            EndGo(10);
            OrbitSfx.PlayPitch("lock",.54f,1.35f);
        }

        // Only advance the current beat. A click held over from combat cannot end the broadcast.
        void ReturnSequence(float age)
        {
            if(age<ReturnDuration+StopKeyAt && age>.45f && EndSkip())
            {
                float next=age<ReturnDuration ? ReturnDuration : age<ReturnDuration+ReplyAt ?
                    ReturnDuration+ReplyAt : ReturnDuration+StopKeyAt;
                endAt=Time.unscaledTime-next;
                return;
            }
            if(age<ReturnDuration)ReturnFlight(age);
            else SignOffConsole(age-ReturnDuration);
        }

        void ReturnFlight(float t)
        {
            if(Event.current.type!=EventType.Repaint)return;
            float cx=Mathf.Round(vw*.5f);
            float shutter=Mathf.SmoothStep(0,1,t/.72f);
            CastFill(new Color(AirDark.r,AirDark.g,AirDark.b,shutter));
            AirBadge(1);
            float route=Mathf.SmoothStep(0,1,(t-.75f)/2.9f);
            if(t>.4f)ReturnViewport(cx,t,route);
            float reveal=Mathf.SmoothStep(0,1,(t-.12f)/.28f);
            GUI.color=new Color(1,1,1,reveal);
            ReportText(new Rect(0,345,vw,53),UiText("마지막 궤도 청소 완료","FINAL ORBIT CLEAR"),32,"ffdd8b",center);
            ReportText(new Rect(0,411,vw,32),UiText("모든 관문 돌파","All gates cleared"),17,"abfff1",center);
            GUI.color=Color.white;
            if(t>.7f)
            {
                FilmSound(1,"lock",.42f,1.24f);
                ReportText(new Rect(0,478,vw,38),route<.97f?UiText("지구로 귀환 중","Returning to Earth"):
                    UiText("지구 궤도 진입","Earth orbit reached"),19,"bcdbeb",center);
            }
        }

        void ReturnViewport(float cx,float t,float route)
        {
            var window=new Rect(cx-458,62,916,260);
            GUI.BeginGroup(window);
            try
            {
                EpisodeStars(reduceMotion?0:t-ReturnDuration);
                float x=reduceMotion?598:Mathf.Lerp(184,598,route);
                float y=reduceMotion?152:152-Mathf.Sin(route*Mathf.PI)*88;
                if(!reduceMotion && t>=ReturnDuration)
                {
                    float elapsed=t-ReturnDuration;
                    x+=Mathf.Sin(elapsed*.38f)*16;
                    y+=Mathf.Sin(elapsed*.9f)*5;
                }
                float earthX=reduceMotion?458:Mathf.Lerp(796,458,route);
                float size=reduceMotion?188:Mathf.Lerp(68,188,route);
                if(!reduceMotion && route<.75f)FilmWorld(SweepSim.OrbitOrder.Length-1,66-route*310,160,142);
                FilmWorld(0,earthX,126,size);
                for(int i=0;i<24 && route<1 && !reduceMotion;i++)
                {
                    float tail=route*(1-route)*4;
                    float px=Mathf.Repeat(i*227-1200*route,916);
                    CastBox(new Rect(px,8+i*79%243,2+tail*(8+i%5*5),2),new Color(.53f,.87f,1,.52f*tail));
                }
                FilmShip(x,y,80,Color.white);
                for(int i=0;i<12;i++)
                    CastBox(new Rect(362+i*16,235,12,3),i<route*12?CloneTeal:new Color(.12f,.22f,.29f));
            }
            finally{GUI.EndGroup();}
            Brackets(window,CloneTeal,14,2);
            MonitorLight(InsetDeck(window,2),CloneTeal,0,.82f);
        }

        void SignOffConsole(float t)
        {
            float cx = Mathf.Round(vw/2);
            CastFill(AirDark);
            AirBadge(1);
            ReportText(new Rect(vw-326,22,296,23),UiText("송출 중   /   지구 궤도","On air   /   Earth orbit"),14,"9edfcf",cost);
            ReturnViewport(cx,t+ReturnDuration,1);
            ReportText(new Rect(cx-436,347,872,43),UiText("궤도 청소율 100%","All orbits clear"),28,"ffda88",center);
            // The mic is still open. Give Seo a beat to answer the greeting this time.
            var reply = DockLines.Text("A26");
            int pause = reply.IndexOf('\n');
            var speech = t < ReplyAt ? DockLines.Text("E03") :
                t < ReplyEnd && pause >= 0 ? reply.Substring(0,pause) : reply.Replace('\n',' ');
            var voice = t < ReplyAt ? Loc.T("청소부") : UiText("서 PD","Producer Seo");
            ReportText(new Rect(cx-344,392,688,35),"<color=#90e9d6>"+voice+"</color>    "+speech,18,"e0eaf3",center);
            if (t >= ReplyEnd) FilmSound(4,"talk",.22f,.97f);
            else if (t >= ReplyAt) FilmSound(3,"talk",.29f,1.02f);
            else FilmSound(2,"talk",.24f,1.12f);
            bool family = DockStory.Seen(sim.M,"J03") || DockStory.Seen(sim.M,"A12");
            TransmissionChat(ox+8,570,t-.12f,UiText("시청자 채팅","Live chat"),
                family ? Viewer.Dad : Viewer.Saturn,family ? DockLines.Text("E01") : UiText("토성까지만 본다고 했는데 ㅋㅋ","I said I’d stop at Saturn…"),
                Viewer.Night,DockLines.Text("E02"),1.5f,null,327);
            if(t<StopKeyAt)
            {
                // Microphone meter occupies the controls until Seo finishes speaking.
                for(int i=-11;i<=11;i++)
                {
                    float level=reduceMotion?4:3+7*Mathf.Abs(Mathf.Sin(t*10+i*1.7f))*Mathf.Max(0,1-Mathf.Abs(i)/12f);
                    CastBox(new Rect(cx+i*7-2,501-level,4,level*2),CloneTeal);
                }
                return;
            }
            FilmSound(5,"tick",.27f,1.08f);
            var console=new Rect(cx-135,453,270,130);
            MonitorCase(console);
            var key=LaunchKey;
            var screen=new Rect(key.x,476,key.width,25);
            Recess(screen,DeckDisplay);
            MonitorLight(InsetDeck(screen,3),ReportAlert);
            Lamp(screen.x+16,screen.center.y,ReportAlert,1);
            ReportText(screen,"LIVE   /   SR - "+sim.M.clone.ToString("00"),12,"ff9781",center);
            EnsureDeckGlyphs();
            bool press=DeckKey(key,UiText("방송 종료","End show"),deckStop,false,true,true,null,true);
            if (press) ConfirmSignOff();
        }
    }
}
