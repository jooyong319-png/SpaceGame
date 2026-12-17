using UnityEngine;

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

        void LostSignal(float t)
        {
            CastFill(AirDark);
            float cx = Mathf.Round(vw/2);
            AirBadge(0);
            float cut = Mathf.SmoothStep(0,1,(t-1.52f)/.35f);
            float call = Mathf.SmoothStep(0,1,(t-2.2f)/.35f);
            for (int i=0;i<2;i++)
            {
                float x = cx + (i==0 ? -121 : 121);
                bool next = i==1;
                float lit = next ? call : 1-cut;
                var r = new Rect(x-63,91,126,252);
                var glass = ClonePod(r);
                CloneBodyArt(BodyIn(glass),1,new Color(.67f,.79f,.87f),false);
                PodFront(glass,.84f,!next && cut>.5f,i);
                CastBox(r,new Color(.012f,.021f,.038f,.83f*(1-lit)));
                CastBox(new Rect(x-22,351,44,3),Color.Lerp(new Color(.14f,.19f,.23f),next?CloneTeal:SweepGame.Red,lit));
                ReportText(new Rect(x-108,362,216,32),"#"+(castClone+i),21,next ? "91f3d6" : "ff9181",center);
                ReportText(new Rect(x-114,397,228,27),next ? call>.1f ? UiText("다음 출연자 호출","Next sweeper called") :
                    UiText("대기","Standby") : UiText("송출 중단","Signal lost"),15,next ? "bbddd7" : "e4908a",center);
            }
            float change = Mathf.Clamp01((t-1.55f)/.9f);
            for (int i=0;i<15;i++)
                CastBox(new Rect(cx-74+i*10,211,6,3),i < change*15 ? CloneTeal : new Color(.13f,.22f,.3f));
            if (ChatMode == ChatFull)
                TransmissionChat(cx-161,550,t-.13f,UiText("끊기기 직전의 채팅","Last messages"),
                    Viewer.Night,UiText("또야?","Again?"),Viewer.Saturn,UiText("다음 사람 온다","Next one's coming."),2.13f,null,322);
            else ReportText(new Rect(cx-390,469,780,36),UiText("곧 다음 청소부의 방송이 시작됩니다.","The next sweeper will be on air shortly."),20,"f6d487",center);
            FadeBroadcast(Mathf.Max(1-Mathf.SmoothStep(0,1,t/.28f),Mathf.SmoothStep(0,1,(t-4)/.35f)));
        }

        // Winning is already settled. The explicit action only turns off the transmitter.
        void ConfirmSignOff()
        {
            if (endStage != 9 || !sim.M.won || !sim.M.awaitingSignOff) return;
            sim.M.awaitingSignOff = false;
            game.Save();
            EndGo(10);
            OrbitSfx.PlayPitch("lock",.54f,1.35f);
        }

        void SignOffConsole(float t)
        {
            float cx = Mathf.Round(vw/2);
            CastFill(AirDark);
            AirBadge(1);
            ReportText(new Rect(vw-326,22,296,23),UiText("송출 중   /   지구 궤도","On air   /   Earth orbit"),14,"9edfcf",cost);
            var window = new Rect(cx-458,62,916,260);
            GUI.BeginGroup(window);
            try
            {
                EpisodeStars(reduceMotion ? 0 : t);
                var earth = PlanetArt.Icon(0);
                GUI.DrawTextureWithTexCoords(new Rect(364,32,188,188),earth.texture,SprUV(earth));
                float shipX = reduceMotion ? 600 : 598+Mathf.Sin(t*.38f)*16;
                float shipY = reduceMotion ? 152 : 152+Mathf.Sin(t*.9f)*5;
                FilmShip(shipX,shipY,80,Color.white);
                for (int i=0;i<12;i++)
                    CastBox(new Rect(362+i*16,235,12,3),i < Mathf.Min(12,t*14) || reduceMotion ? CloneTeal : new Color(.12f,.22f,.29f));
            }
            finally { GUI.EndGroup(); }
            Brackets(window,CloneTeal,14,2);
            ReportText(new Rect(cx-436,347,872,43),UiText("궤도 청소율 100%","All orbits clear"),28,"ffda88",center);
            ReportText(new Rect(cx-355,396,710,31),UiText("다음 청소부를 깨우기 전에 송출을 종료하자.",
                "End the broadcast before the next sweeper wakes up."),17,"d7e6ee",center);
            TransmissionChat(ox+10,570,t-.12f,UiText("시청자 채팅","Live chat"),
                Viewer.Saturn,UiText("나 끝까지 봤어","I stayed to the end."),Viewer.Orbit,UiText("이제 집에 가자","Let's go home."),1.4f,
                UiText("녹화는 내가 갖고 있을게","I'll keep the tape."));
            bool armed = t >= .65f;
            bool press = ConsoleButton(UiText("방송 종료","End show"),armed);
            ReportText(new Rect(cx-184,555,368,26),UiText("버튼을 직접 눌러 송출을 종료합니다.","Click to go off air."),13,"95b5c4",center);
            FadeBroadcast(1-Mathf.SmoothStep(0,1,t/.38f));
            if (press) ConfirmSignOff();
        }
    }
}
