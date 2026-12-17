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
            if (!reduceMotion && t < .36f)
            {
                float close = Mathf.SmoothStep(0,1,t/.36f);
                float half = Mathf.Round(458*(1-close));
                CastBox(new Rect(centerX-half,191,half*2,2),new Color(.57f,.98f,.88f,1-close));
            }
            float visible = Mathf.SmoothStep(0,1,(t-.26f)/.45f)*signal;
            LastOrbit(t,centerX,visible);
            GUI.color = new Color(1,1,1,visible);
            ReportText(new Rect(0,213,vw,30),"EP. "+sim.M.clone,16,"78d9ca",center);
            ReportText(new Rect(0,243,vw,72),"<b>"+Loc.T("최종화")+"</b>",54,"ffd076",center);
            ReportText(new Rect(0,320,vw,28),UiText("마지막 잔해 수거 완료","Final debris recovered"),16,"c0d3e2",center);
            GUI.color = Color.white;
            if (t > .85f && signal > 0)
            {
                float a = Mathf.SmoothStep(0,1,(t-.85f)/.3f)*signal;
                GUI.color = new Color(1,1,1,a);
                ReportText(new Rect(0,437,vw,22),Loc.T("윤 대리"),13,"ffd076",center);
                ReportText(new Rect(32,465,vw-64,32),UiText("첫 방송부터 함께해 주신 여러분, 여기서 방송을 마칩니다.",
                    "To everyone who's been here since day one, this is our last sign-off."),18,"e3eef8",center);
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

        // Stop the scroll on the censored credit. Its timing follows the actual cast length.
        bool EndCredits(float t)
        {
            CastFill(AirDark);
            var m = sim.M;
            int previous = 0;
            foreach (var h in m.history) if (!h.won) previous++;
            float distance = 340 + previous*34;
            float roll = distance / Mathf.Min(72,51 + previous*.65f);
            float hold = t - roll;
            float y = 324 - distance * Mathf.Clamp01(t/roll);
            if (reduceMotion)
            {
                // Page through long histories at rest.
                int page = Mathf.FloorToInt(t/roll * (previous+10)/9);
                y = Mathf.Max(324-distance, 102 - page*306);
            }
            void Row(string text, float height, int size, string ink, float opacity=1)
            {
                float mid = y + height*.5f;
                if (mid >= 24 && mid <= RefH-28)
                {
                    float edge = Mathf.Min(Mathf.Clamp01((mid-26)/66),Mathf.Clamp01((RefH-30-mid)/65));
                    GUI.color = new Color(1,1,1,opacity*edge);
                    ReportText(new Rect(24,Mathf.Round(y),vw-48,height),text,size,ink,center);
                    GUI.color = Color.white;
                }
                y += height;
            }
            Row(Loc.T("출연"),48,22,"ffce76");
            foreach (var h in m.history)
            {
                if (h.won) continue;
                string pl = ReachedOrbit(h.reached);
                Row(Loc.T("청소부 #")+h.company+"   ·   "+UiText(pl+"에서 송출 중단","Signal lost at "+pl),34,16,"9aafc1");
            }
            Row(Loc.T("청소부 #")+m.clone+"   ·   "+Loc.T("완주"),34,17,"ffdf95");
            y += 24;
            Row(UiText("함께 본 시청자들","Viewers who stayed with us"),38,17,"a5c7d8");
            Row(Loc.T("궤도덕후")+" · "+Loc.T("토성까지")+" · "+Loc.T("야간근무"),34,16,"dfedf6");
            y += 36;
            Row(Loc.T("제작"),48,22,"ffce76");
            bool cut = hold >= .36f;
            float creditTop = y;
            Row(cut ? Loc.T("관리자에 의해 삭제된 메시지입니다") : Loc.T("케슬러 방송"),34,16,cut ? "8596ad":"d4e5f0");
            if (cut)
            {
                FilmSound(1,"tick",.58f,.69f);
                if (!reduceMotion && flashLv == 0 && hold < .72f)
                    CastBox(new Rect(vw/2-155,creditTop+5,310*(1-(hold-.36f)/.36f),24),new Color(.46f,.65f,.72f,.44f));
            }
            if (hold > .79f)
            {
                if (ChatMode == ChatFull) FilmFeed(hold-.79f,true);
                else if (hold >= 2.67f)
                {
                    y += 34;
                    Row("<color=#ff897e>#0</color>   "+Loc.T("고마워"),40,20,"ffe9be",Mathf.SmoothStep(0,1,(hold-2.67f)/.38f));
                }
                if (hold > 2.67f) FilmSound(2,"coin",.28f,.58f);
            }
            FadeBroadcast(Mathf.Max(1-Mathf.SmoothStep(0,1,t/.48f),Mathf.SmoothStep(0,1,(hold-4.9f)/.68f)));
            return hold >= 5.6f;
        }

        void EndPods(float t)
        {
            CloneLab();
            const float gap = 132, pw = 104, ph = 208, y0 = 156;
            const float lastOffset = StandbyPods*gap*.5f;
            float cx = Mathf.Round(vw/2);
            float wake = Mathf.SmoothStep(0,1,(t-3.54f)/.63f);
            for (int i=0; i<=StandbyPods; i++)
            {
                bool last = i == StandbyPods;
                float x = cx-lastOffset+i*gap;
                float dim = last ? 0 : Mathf.SmoothStep(0,1,(t-1.02f-i*.4f)/.46f);
                var pod = new Rect(x-pw/2,y0,pw,ph);
                var glass = ClonePod(pod);
                if (!last)
                {
                    var b = BodyIn(glass);
                    CloneBodyArt(b,1,new Color(.43f,.55f,.61f),false);
                    PodFront(glass,.85f,false,i);
                    if (dim > 0) FilmSound(i+1,"tick",.52f,1.12f-i*.1f);
                    CastBox(glass,new Color(.018f,.026f,.04f,.94f*dim));
                    CastBox(pod,new Color(.016f,.023f,.038f,.62f*dim));
                }
                else
                {
                    CastBox(glass,new Color(.97f,.72f,.24f,.04f+.19f*wake));
                    if (wake > 0) FilmSound(StandbyPods+1,"talk",.52f,.58f);
                }
                Color light = last ? Color.Lerp(new Color(.16f,.2f,.27f),CastGold,wake) :
                    Color.Lerp(CloneTeal,new Color(.1f,.14f,.19f),dim);
                CastBox(new Rect(x-12,y0+ph+6,24,2),light);
                GUI.color = light;
                Lbl(new Rect(x-60,y0+ph+16,120,26),last ? (wake > .08f ? "<size=18>#0</size>" : "") :
                    dim > .7f ? "—" : "#"+(sim.M.clone+1+i),center);
                GUI.color = Color.white;
            }
            if (wake > 0 && !reduceMotion)
            {
                // Pass the last light from the empty pod into the closing message.
                float link = Mathf.SmoothStep(0,1,(t-3.6f)/.85f);
                var color = new Color(.92f,.69f,.3f,.64f*(1-Mathf.SmoothStep(0,1,(t-5.2f)/1.1f)));
                float leg = Mathf.Round(Mathf.Min(1,link*3)*42);
                float line = Mathf.Round(Mathf.Max(0,(link*3-1)*.5f)*lastOffset);
                CastBox(new Rect(cx+lastOffset,414,2,leg),color);
                CastBox(new Rect(cx+lastOffset-line,456,line,2),color);
                CastBox(new Rect(cx+lastOffset-line-2,412+leg,6,6),color);
            }
            if (t > 4.08f)
            {
                float a = Mathf.SmoothStep(0,1,(t-4.08f)/.72f);
                GUI.color = new Color(1,1,1,a);
                ReportText(new Rect(0,492,vw,38),Loc.T("이제 멈춰도 돼"),24,"ffe6ac",center);
                ReportText(new Rect(0,534,vw,24),"#0   →   #"+sim.M.clone,15,"b3c6dd",center);
                GUI.color = Color.white;
            }
            FadeBroadcast(Mathf.Max(1-Mathf.SmoothStep(0,1,t/.72f),Mathf.SmoothStep(0,1,(t-7.18f)/.82f)));
        }

        bool EndingNew()
        {
            if (!EndingFilm) return false;
            if (endStage == 0) EndGo(sim.M.awaitingSignOff ? 9 : 10);
            if (endStage == 9) { SignOffConsole(Time.unscaledTime-endAt); return true; }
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
            else { EndPods(t); advance = t >= 8; }
            if (t > .32f) SkipHint();
            if (advance) EndGo(endStage == 12 ? 3 : endStage+1);
            return true;
        }
    }
}
