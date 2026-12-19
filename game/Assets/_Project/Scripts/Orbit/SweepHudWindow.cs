using UnityEngine;

namespace SalvageRun.Orbit
{
    // 🪟 11-10 창문 A+B — 사장님 「출발 화면을 창문 보는 느낌으로 · 조종석도」 · GPT A+B 시안(content/zoom_mock.html) 컨펌 (4d35e395 · 409f7459)
    //    출동 버튼 → 조종실 그림이 창 가운데로 점점 빨리 커지며 화면을 넘어 지나감(0.8초 · 깜빡임 없음) · 결산 → 조종실(또는 가게)로 넘어갈 때 조종실 그림이 창에서 물러나며 다시 나타남
    //    출동 · 결산 창틀은 409f7459 에서 뺐다(위 · 양옆만 있어 가리고 아래가 비어 어색) · 움직임 줄이기면 줌 없음 · 줌 중엔 누르기 막음
    public partial class SweepHud
    {
        const float ZoomLen = 0.8f;
        float zoomInT, zoomOutT;
        float berthAt=-10, navigationAt=-10;
        int departingOrbit, navigationDirection;
        const float Passage=.46f;

        // Only the view lags behind the dial. Launching, skipping or switching off motion
        // immediately restores the live orbit, and no travel state is persisted.
        internal int NavigationView(int destination,out float slide)
        {
            slide=0;
            float k=(Time.unscaledTime-navigationAt)/Passage;
            if(k>=1||reduceMotion||flow!=2||!sim.R.over||sim.M.won||sim.S.dead||lobby)return destination;
            float gap=k<.42f?-Ease(k/.42f):1-Ease((k-.42f)/.58f);
            slide=navigationDirection*gap;
            return k<.42f?departingOrbit:destination;
        }

        void NavigateTo(int orbit,int direction)
        {
            int source=sim.DisplayOrbit;
            if(sim.M.endless) sim.SetEndlessLook(orbit);
            else sim.SetOrbit(orbit);
            if(sim.DisplayOrbit==source)return;
            departingOrbit=source;
            navigationDirection=direction;
            navigationAt=reduceMotion?-10:Time.unscaledTime;
        }

        void PassingStars()
        {
            float k=(Time.unscaledTime-navigationAt)/Passage;
            if(k>=1||reduceMotion||flow!=2||Event.current.type!=EventType.Repaint)return;
            float speed=Mathf.Sin(Mathf.PI*k);
            for(int i=0;i<39;i++)
            {
                float x=ox+181+Mathf.Repeat(i*79-navigationDirection*k*430,543);
                float y=28+i*113%291;
                CastBox(new Rect(Mathf.Round(x),y,Mathf.Round((7+i%7*3)*speed),i%6==0?2:1),
                    new Color(.62f,.84f,1,.55f*speed));
            }
        }

        void DeckSignals()
        {
            if(reduceMotion||Event.current.type!=EventType.Repaint)return;
            float t=Time.unscaledTime-berthAt;
            if(zoomInT>0)
            {
                float k=(1-zoomInT/ZoomLen);
                for(int side=-1;side<=1;side+=2)
                    for(int i=0;i<7;i++)
                    {
                        float x=ox+480+side*(98+i*14);
                        CastBox(new Rect(x-4,348,9,5),k*25>i?TrinketGold:Steel);
                    }
            }
            else if(t>=.65f&&t<1.95f&&flow==2&&last!=null&&last.payout>0&&!ModalUp)
            {
                float k=(t-.65f)/1.3f;
                float a=Ease(k*7)*Ease((1-k)*4);
                var r=new Rect(ox+425,28-Mathf.Round(6*k),110,25);
                KeyPlate(r,new Color(.02f,.09f,.09f,.94f*a));
                GUI.color=new Color(1,1,1,a);
                ReportText(r,"+"+KNum.Fmt(last.payout),13,"80ffcd",center);
                GUI.color=Color.white;
            }
        }

        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
        Vector2 WinCenter => new Vector2(ox + 480, 190);                       // 조종실 창 가운데 (WinPoly)

        void ZoomAt(float sc) { var m = GUI.matrix; Vector3 p = m.MultiplyPoint3x4(WinCenter); GUI.matrix = Matrix4x4.Translate(p) * Matrix4x4.Scale(new Vector3(sc, sc, 1)) * Matrix4x4.Translate(-p) * m; }   // 창 가운데(화면 좌표)를 기준으로 키움

        /// <summary>🪟 줌 인 — 출동 직후 조종실 그림이 창 가운데로 커지며 지나간다 (조종실 그림은 색을 제가 칠해서 알파로 흐리게 못 한다 · GPT)</summary>
        void ZoomInCockpit()
        {
            if (zoomInT <= 0) return;
            if (!BossArrivalActive && Event.current.type == EventType.Repaint) zoomInT -= Time.unscaledDeltaTime;
            float k = 1 - Mathf.Clamp01(zoomInT / ZoomLen);
            if (k < 1f)
            {   // 11-10 사장님 「출발할 때 화면 깜빡이는 거 거슬림」 — 어둡게 했다 밝히던 단계를 빼고, 창이 화면을 넘을 때까지 점점 빨리 커지며 그대로 지나간다
                var m0 = GUI.matrix; bool en = GUI.enabled; GUI.enabled = false;
                float thrust=Mathf.Clamp01((k-.16f)/.84f);
                ZoomAt(1 + 3.2f*thrust*thrust); Cockpit();
                GUI.matrix = m0; GUI.enabled = en;
            }
            GUI.color = Color.white;
        }

        /// <summary>🪟 줌 아웃 — 결산에서 조종실 · 가게로 넘어올 때: 어둠이 걷히며 조종실 그림이 창에서 물러난다 (Strip 이 부른다)</summary>
        bool ZoomOutBegin(out Matrix4x4 m0)
        {
            m0 = GUI.matrix; if (zoomOutT <= 0) return false;
            float k = 1 - Mathf.Clamp01(zoomOutT / ZoomLen);
            ZoomAt(2.1f - 1.1f * Ease(k)); GUI.enabled = false;
            return true;
        }
        void ZoomOutEnd(Matrix4x4 m0)
        {
            GUI.matrix = m0; GUI.enabled = true;
            if (Event.current.type == EventType.Repaint) zoomOutT -= Time.unscaledDeltaTime;
            float k = 1 - Mathf.Clamp01(zoomOutT / ZoomLen), dark = 1 - Ease(k / 0.4f);
            if (dark > 0) { GUI.color = new Color(0.01f, 0.015f, 0.025f, dark); GUI.DrawTexture(new Rect(-ox - 20, -oy - 20, vw + 2 * ox + 40, RefH + 2 * oy + 40), white); }
            GUI.color = Color.white;
        }
    }
}
