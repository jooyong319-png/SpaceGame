using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        void HomeGauge()
        {
            float now = (float)sim.R.t;
            int rank = sim.HomeRank;
            float cx = Mathf.Round(Mathf.Min(vw*.5f,FlightAutoRect.x-127));
            var panel = new Rect(cx-118,6,236,44);
            var aqua = new Color(.46f,.96f,.98f);
            Instrument(panel,aqua);
            int count = SweepSim.OrbitOrder.Length;
            float gap = 204f / (count-1);
            float passed = count-1-rank;
            ReportText(new Rect(cx-109,9,218,21),SweepSim.ZoneName[rank],15,"d2fcff",center);
            CastBox(new Rect(cx-102,36,204,2),MetalEdge);
            CastBox(new Rect(cx-102,36,gap*passed,2),aqua);
            for(int i=0;i<count;i++)
            {
                float size = i==passed ? 8 : 4;
                CastBox(new Rect(Mathf.Round(cx-102+i*gap-size/2),37-size/2,size,size),
                    i==passed ? new Color(1,.82f,.43f) : i<passed ? aqua : MetalEdge);
            }
            var right = new Rect(vw-291,6,219,44);
            Instrument(right,aqua);
            bool closing = now >= SweepSim.SweepAt;
            string task = closing ? UiText("남은 잔해","Debris left") :
                rank>0 ? UiText("지구로 귀환 중","Heading home") : UiText("지구 궤도 청소","Earth cleanup");
            string value = closing ? sim.HomeRemaining.ToString() : Mathf.CeilToInt((float)SweepSim.ClearAt-now)+UiText("초","s");
            ReportText(new Rect(right.x+12,10,149,21),task,14,"c2eaff");
            ReportText(new Rect(right.x+160,10,46,21),value,15,"ffdc92",cost);
            CastBox(new Rect(right.x+12,34,195,6),MetalEdge);
            CastBox(new Rect(right.x+12,34,Mathf.Round(195*now/(float)SweepSim.ClearAt),6),aqua);
        }

        int homeLine;
        void HomeChat()
        {
            if (sim.R.t>=SweepSim.ClearAt) return;
            SupportTick();
            int beat = sim.R.t switch { >=29 => 6, >=23 => 5, >=19 => 4, >=11 => 3, >=6 => 2, >=2 => 1, _ => 0 };
            if (beat<=homeLine) return;
            homeLine = beat;
            Say(beat switch {
                1 => new Remark(Viewer.Orbit,"잠깐, 이거 왔던 길이잖아","Wait, we came this way!"),
                2 => new Remark(Viewer.Night,"올 땐 한참 걸렸는데","Took us forever to get here"),
                3 => new Remark(Viewer.Saturn,"토성 지나갔다! 저기 우리 집 ㅋㅋ","Saturn! You just flew past my place"),
                4 => new Remark(Viewer.Dad,"얘들아 창문 봐 봐","Kids, look out the window!"),
                5 => new Remark(Viewer.Orbit,"지상에서도 저거 보여요?","Can you see it from down there?"),
                _ => new Remark(Viewer.Dad,"응. 하늘이 반짝거려","Yeah. The whole sky’s sparkling.")
            },force:true);
        }

        void HomeSweepLight()
        {
            if (Event.current.type!=EventType.Repaint || sim.R.t<SweepSim.SweepAt) return;
            float cx = vw*.5f, front = (float)sim.HomeFront;
            float time = (float)sim.R.t;
            // Same coordinate space as the two fronts removing the remaining debris.
            for (int side=-1;side<=1;side+=2)
            {
                float x = Mathf.Round(cx+side*(1-front)*500*(RefH/540));
                float y = 229+96*(1-front)*(1-front);
                for (int j=0;j<3;j++)
                    CastBox(new Rect(x-j,Mathf.Round(y-112+j*25),1+2*j,224-50*j),
                        new Color(.75f,1,1,.44f-j*.11f));
                if (reduceMotion) continue;
                for (int i=0;i<52;i++)
                {
                    float age = Mathf.Repeat(i*.618f+time*(1.8f+i%5*.22f),1);
                    float px = x+side*age*(16+i%8*10);
                    float py = y-96+i*71%188+age*(i%3-1)*64;
                    CastBox(new Rect(Mathf.Round(px),Mathf.Round(py),1+Mathf.Round(10*age),1+i%2),
                        new Color(.64f,.95f,1,1-age));
                }
            }
            if (front>.9f && flashLv==0 && !reduceMotion)
                CastFill(new Color(.81f,.99f,1,Mathf.Pow((front-.9f)*10,3)*.77f));
        }

        // A single feed, initially full screen, that recedes into the sign-off monitor.
        void HomeFeed(float t, float inset)
        {
            var window = new Rect(Mathf.Round((vw-916)*.5f*inset),Mathf.Round(62*inset),
                Mathf.Round(Mathf.Lerp(vw,916,inset)),Mathf.Round(Mathf.Lerp(RefH,260,inset)));
            GUI.BeginGroup(window);
            try
            {
                var sky = CastArt("cast/home_horizon");
                float zoom = reduceMotion ? 1 : 1+.05f*Mathf.Exp(-t*.65f);
                float w = window.width*zoom, h = w*9/16;
                GUI.DrawTexture(new Rect(Mathf.Round((window.width-w)*.5f),Mathf.Round((window.height-h)*.5f),w,h),sky);
                float flight = reduceMotion ? 1 : Mathf.SmoothStep(0,1,(t-.08f)/3.86f);
                float x = window.width*(.5f+.078f*flight);
                float y = window.height*.5f+Mathf.Lerp(386,-55,flight);
                if (!reduceMotion) y += Mathf.Sin(t*1.27f)*3;
                float size = Mathf.Lerp(220,78,flight);
                float power = reduceMotion ? .48f : .85f-.47f*flight+.08f*Mathf.Sin(26*t);
                float exhaust = Mathf.Round(y+size*.305f);
                for(int side=-1;side<=1;side+=2)
                {
                    float px = Mathf.Round(x+side*size*.085f);
                    for(int j=0;j<5;j++)
                    {
                        float width = Mathf.Max(1, Mathf.Round(size*(.078f-.014f*j)));
                        float length = Mathf.Round((.25f-.044f*j)*size*power);
                        var tint = j<3 ? new Color(.1f,.67f,1,.18f+j*.1f) : new Color(.71f,1,1,.84f);
                        CastBox(new Rect(px-Mathf.Floor(width*.5f),exhaust-2,width,length+2),tint);
                    }
                }
                FilmShip(x,y,size,Color.white);
                if (!reduceMotion && t<2.7f)
                {
                    for (int i=0;i<85;i++)
                    {
                        float a=i*2.4f, u=1-Mathf.Exp(-t*(1.8f+i%5*.23f));
                        float rad=(55+i*37%450)*u;
                        float alpha=Mathf.Clamp01((2.7f-t-i%6*.27f)*.84f);
                        CastBox(new Rect(Mathf.Round(window.width*.5f+Mathf.Cos(a)*rad),
                            Mathf.Round(223+Mathf.Sin(a)*rad*.63f),1+i%3,1+i%3),new Color(.87f,.96f,1,alpha));
                    }
                }
                float bars = Mathf.Round(38*(1-inset)*Mathf.SmoothStep(0,1,t/.81f));
                CastBox(new Rect(0,0,window.width,bars),Color.black);
                CastBox(new Rect(0,window.height-bars,window.width,bars),Color.black);
            }
            finally { GUI.EndGroup(); }
            if (inset>.96f)
            {
                Brackets(window,CloneTeal,14,2);
                MonitorLight(InsetDeck(window,2),CloneTeal,0,.82f);
            }
        }

        void HomeFinalShot()
        {
            if (Event.current.type!=EventType.Repaint) return;
            float age = (float)(sim.R.t-SweepSim.ClearAt);
            HomeFeed(age,0);
            if (age<1.2f)
                CastFill(flashLv>0 || reduceMotion ? new Color(.012f,.036f,.064f,Mathf.Exp(-age*6)) :
                    new Color(.86f,.98f,1,Mathf.Exp(-age*4.1f)));
        }
    }
}
