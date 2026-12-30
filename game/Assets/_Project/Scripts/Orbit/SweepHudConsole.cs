using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🟦 조종대 위 — 청구서 · 항로 · 출동 보고 · 궤도일보 전광판 · 명판 · 파산 덮개 · 막 전환 카드 (09-28 SweepHudRooms.cs 에서 나눔)
    public partial class SweepHud
    {
        // ───────────────────────────────── 🟦 홀로그램 청구서 — 조종대 위 발사기에서 떠오른다 (C안)
        static readonly Color Holo = new Color(0.49f, 0.91f, 1f), HoloRed = new Color(1f, 0.55f, 0.48f);


        // ───────────────────────────────── 09-24 조종실 물건들 (사장님 BBA + 홀로그램 셋)
        static readonly Color HoloPink = new Color(1f, 0.66f, 0.94f), Amber3 = new Color(1f, 0.67f, 0.24f);
        float Flick(float seed) => reduceMotion ? 1 : Mathf.PerlinNoise(Time.unscaledTime * 1.7f, seed) > 0.8f ? 0.5f + 0.4f * Mathf.PerlinNoise(Time.unscaledTime * 40, seed + 1) : 1f;

        // 🔷 홀로 판 네 모서리 꺾쇠 — 10-07 PixelLab UI 세트 2에서 따 옴 (판은 반투명 빛 그대로) · 그림 없으면 예전 막대
        static Texture2D holoCornerTex;
        void HoloCorners(Rect p, float fl)
        {
            if (holoCornerTex == null) holoCornerTex = Resources.Load<Texture2D>("cockpit/holo_corner");
            if (holoCornerTex == null)
            {
                foreach (var c in new[] { new Vector2(p.x, p.y), new Vector2(p.xMax - 10, p.y), new Vector2(p.x, p.yMax - 3), new Vector2(p.xMax - 10, p.yMax - 3) }) GUI.DrawTexture(new Rect(c.x, c.y, 10, 3), white);
                return;
            }
            const float s = 16, o = 3;
            GUI.color = new Color(1, 1, 1, fl);
            GUI.DrawTextureWithTexCoords(new Rect(p.x - o, p.y - o, s, s), holoCornerTex, new Rect(0, 0, 1, 1));
            GUI.DrawTextureWithTexCoords(new Rect(p.xMax + o - s, p.y - o, s, s), holoCornerTex, new Rect(1, 0, -1, 1));
            GUI.DrawTextureWithTexCoords(new Rect(p.x - o, p.yMax + o - s, s, s), holoCornerTex, new Rect(0, 1, 1, -1));
            GUI.DrawTextureWithTexCoords(new Rect(p.xMax + o - s, p.yMax + o - s, s, s), holoCornerTex, new Rect(1, 1, -1, -1));
        }

        // 🔷 발사기 — 원반 · 둥근 렌즈 빛 대신 도트 육각 받침판 + 네모 렌즈 + 세로 빛줄 + 주사선 (사장님 「원형 다 개선해」 11-22 5bc3dd69 · 옛 그림 cockpit/holo_base 는 둥근 원반이라 원본 최종처럼 안 씀)
        /// <summary>도트 육각판 — 가운데 줄이 가장 넓고 위아래로 좁아짐 (2px 줄 계단 · 좌우 끝이 뾰족)</summary>
        void HexPlate(float cx, float y, float w, float h, Color c)
        {
            GUI.color = c; int n = Mathf.Max(2, Mathf.RoundToInt(h / 2)); float rh = h / n;
            for (int j = 0; j < n; j++)
            {
                float v = (j + 0.5f) / n, hw = Mathf.Round(w * 0.5f * (0.64f + 0.36f * (1 - Mathf.Abs(2 * v - 1))));
                GUI.DrawTexture(new Rect(Mathf.Round(cx) - hw, Mathf.Round(y + j * rh), hw * 2, Mathf.Round(y + (j + 1) * rh) - Mathf.Round(y + j * rh)), white);
            }
        }
        void Emitter(float ex, float ey, float e, Color hc, float fl)
        {
            float w = Mathf.Round(140 * e), th = Mathf.Max(10, Mathf.Round(28 * e)), fr = Mathf.Max(4, Mathf.Round(7 * e)), ty = Mathf.Round(ey - 8 * e);   // 폭 · 윗면 높이 · 옆면 두께 · 윗면 위
            HexPlate(ex, ty + fr + 4, w + 8, th, new Color(0, 0, 0, 0.45f));                                    // 그림자
            HexPlate(ex, ty + fr, w, th, new Color(0.08f, 0.11f, 0.16f));                                         // 옆면
            HexPlate(ex, ty, w, th, new Color(0.17f, 0.23f, 0.31f));                                              // 윗면
            HexPlate(ex, ty + Mathf.Round(th * 0.18f), Mathf.Round(w * 0.74f), Mathf.Round(th * 0.64f), new Color(hc.r * 0.22f, hc.g * 0.24f, hc.b * 0.3f));   // 안쪽 판
            float topW = Mathf.Round(w * 0.64f);
            GUI.color = new Color(0.36f, 0.46f, 0.6f, 0.9f); GUI.DrawTexture(new Rect(Mathf.Round(ex - topW / 2), ty, topW, 1), white);   // 윗변 1px 반사
            GUI.color = new Color(hc.r, hc.g, hc.b, 0.55f * fl);                                                  // 좌우 끝 네모 픽셀 (홀로 꺾쇠와 같은 청록)
            float tipY = Mathf.Round(ty + th / 2 - 1), tipX = Mathf.Round(w / 2);
            GUI.DrawTexture(new Rect(Mathf.Round(ex) - tipX - 1, tipY, 2, 2), white); GUI.DrawTexture(new Rect(Mathf.Round(ex) + tipX - 1, tipY, 2, 2), white);
            // 렌즈 — 가로 네모 틈 + 가운데 1px 밝은 줄 (홀로그램 따라 지직)
            float lw = Mathf.Round(64 * e), lh = Mathf.Max(3, Mathf.Round(6 * e)), ly = Mathf.Round(ey + 2 * e - lh / 2);
            GUI.color = new Color(hc.r, hc.g, hc.b, 0.75f * fl); GUI.DrawTexture(new Rect(Mathf.Round(ex - lw / 2), ly, lw, lh), white);
            GUI.color = new Color(Mathf.Lerp(hc.r, 1, 0.6f), Mathf.Lerp(hc.g, 1, 0.6f), Mathf.Lerp(hc.b, 1, 0.6f), 0.9f * fl); GUI.DrawTexture(new Rect(Mathf.Round(ex - lw * 0.35f), ly + Mathf.Floor(lh / 2), Mathf.Round(lw * 0.7f), 1), white);
            // 세로 빛줄 — 렌즈에서 위로 1px 선 일곱 줄 (가운데 길고 밝게 · 위로 갈수록 흐림)
            for (int i = -3; i <= 3; i++)
            {
                float x = Mathf.Round(ex + i * 9 * e), L = Mathf.Round((i == 0 ? 46 : 34 - Mathf.Abs(i) * 6) * e), ba = (i == 0 ? 0.42f : 0.3f - Mathf.Abs(i) * 0.06f) * fl;
                for (int s = 0; s < 4; s++) { GUI.color = new Color(hc.r, hc.g, hc.b, ba * (1 - s / 4f)); GUI.DrawTexture(new Rect(x, ly - Mathf.Round(L * (s + 1) / 4), 1, Mathf.Round(L * (s + 1) / 4) - Mathf.Round(L * s / 4)), white); }
                if (!reduceMotion && (i & 1) == 0) { float q = Mathf.Repeat(Time.unscaledTime * 0.9f + i * 0.31f, 1f); GUI.color = new Color(hc.r, hc.g, hc.b, 0.7f * (1 - q) * fl); GUI.DrawTexture(new Rect(x, Mathf.Round(ly - L * q) - 1, 2, 2), white); }   // 위로 올라가는 네모 픽셀
            }
            // 주사선 — 렌즈 바로 위 가로 1px 줄 넷 (위로 갈수록 짧고 흐림)
            for (int k = 1; k <= 4; k++) { float sw = Mathf.Round(w * (0.56f - k * 0.06f)); GUI.color = new Color(hc.r, hc.g, hc.b, (0.16f - k * 0.03f) * fl); GUI.DrawTexture(new Rect(Mathf.Round(ex - sw / 2), ly - k * 4, sw, 1), white); }
            GUI.color = Color.white;
        }

        /// <summary>홀로그램 바탕 — 원반 · 빛기둥 · 반투명 판 · 주사선 · 꺾쇠</summary>
        void HoloBase(Rect p, float ex, float ey, float emW, Color hc, float fl, bool hover)
        {
            const int N = 30; float step = (ey - p.y) / N;
            for (int i = 0; i < N; i++)
            {
                float k = i / (float)(N - 1), y = ey - 2 - step * (i + 1), bwid = Mathf.Lerp(emW * 0.55f, p.width + 16, k);
                GUI.color = new Color(hc.r, hc.g, hc.b, (0.09f - 0.06f * k) * fl);
                GUI.DrawTexture(new Rect(ex - bwid / 2, y, bwid, step + 0.5f), white);
            }
            Emitter(ex, ey, emW / 140f, hc, fl);
            GUI.color = new Color(0.02f, 0.035f, 0.05f, 0.6f * fl); GUI.DrawTexture(p, white);          // 어두운 바탕 — 뒤가 비쳐 글자와 겹치지 않게 (09-24 글자 점검)
            GUI.color = new Color(hc.r * 0.3f, hc.g * 0.4f, hc.b * 0.5f, (hover ? 0.34f : 0.22f) * fl); GUI.DrawTexture(p, white);
            GUI.color = new Color(hc.r, hc.g, hc.b, 0.06f * fl);
            for (float y = p.y + 2; y < p.yMax; y += 4) GUI.DrawTexture(new Rect(p.x, y, p.width, 1), white);
            if (!reduceMotion) { GUI.color = new Color(hc.r, hc.g, hc.b, 0.08f * fl); GUI.DrawTexture(new Rect(p.x, p.y + Mathf.Repeat(Time.unscaledTime * 50 + p.x, p.height - 8), p.width, 8), white); }
            Frame(p, new Color(hc.r, hc.g, hc.b, (hover ? 1f : 0.8f) * fl), hover ? 2f : 1.5f);
            GUI.color = new Color(hc.r, hc.g, hc.b, fl);
            HoloCorners(p, fl);
            GUI.color = Color.white;
        }

        // The right-hand inset stays inside the navigation bezel, leaving the decal rail exposed.
        public void TestRoute(int k) => routeBrowse=k;
        int routeBrowse=-1;
        bool RouteArrow(Rect r,int dir)
        {
            bool hot=GUI.enabled&&r.Contains(Event.current.mousePosition);
            KeyPlate(r,hot?new Color(.16f,.33f,.44f):new Color(.083f,.172f,.24f));
            CastBox(new Rect(r.x+4,r.y,r.width-8,2),hot?Color.white:ReportEdge);
            for(int i=-3;i<=3;i++)
                CastBox(new Rect(r.center.x-2+dir*(3-2*Mathf.Abs(i)),r.center.y+2*i-1,4,2),hot?Color.white:DeckBlue);
            return Bt(r,GUIContent.none,GUIStyle.none);
        }
        void EndlessLookPanel(Rect p)
        {
            // Keep the familiar left/right dial, including on boss floors. No route change.
            int count=SweepSim.OrbitOrder.Length+1;
            int Index() => sim.DisplayOrbit==SweepSim.Mobius ? 0 :
                1+System.Array.IndexOf(SweepSim.OrbitOrder, sim.DisplayOrbit);
            void Pick(int to,int dir)
            {
                if(!GUI.enabled)return;
                int k=(to+count)%count;
                NavigateTo(k==0 ? SweepSim.Mobius : SweepSim.OrbitOrder[k-1], dir);
                OrbitSfx.Play("tick",.5f);
            }
            CastBox(p,new Color(.021f,.065f,.101f));
            MonitorLight(p,ReportMint);
            Frame(p,ReportEdge,1);
            CastBox(new Rect(p.x+1,p.y+1,p.width-2,25),new Color(.036f,.142f,.163f));
            ReportText(new Rect(p.x+10,p.y+5,110,20),UiText("외형만 변경","Appearance only"),12,"78eadf");
            var ev=Event.current;
            if(GUI.enabled&&ev.type==EventType.ScrollWheel&&p.Contains(ev.mousePosition)){
                int dir=ev.delta.y>0?1:-1;
                Pick(Index()+dir,dir); ev.Use();
            }
            if(RouteArrow(new Rect(p.x+10,p.y+36,30,42),-1))Pick(Index()-1,-1);
            if(RouteArrow(new Rect(p.xMax-40,p.y+36,30,42),1))Pick(Index()+1,1);
            int index=Index();
            ReportText(new Rect(p.xMax-74,p.y+5,64,20),(index+1)+" / "+count,11,"adcddc",cost);
            int look=sim.DisplayOrbit;
            var globe=PlanetArt.Icon(look);
            float size=look==SweepSim.Mobius?80:50;
            GUI.color=Color.white;
            if(globe)GUI.DrawTextureWithTexCoords(new Rect(p.center.x-size/2,p.y+56-size/2,size,size),globe.texture,SprUV(globe));
            Rect Row(float y,float h)=>new Rect(p.x+7,p.y+y,p.width-14,h);
            ReportText(Row(83,21),SweepSim.Orbits[look].name,14,"ffe0a0",center);
            for(int i=0;i<count;i++){
                var dot=new Rect(Mathf.Round(p.center.x+(i-(count-1)*.5f)*12)-4,p.y+108,8,4);
                CastBox(dot,i==index?TrinketGold:i==0?ReportMint:ReportEdge);
                if(Bt(new Rect(dot.center.x-6,dot.y-5,12,14),GUIContent.none,GUIStyle.none))Pick(i,i<index?-1:1);
            }
            CastBox(Row(122,1),ReportEdge);
            ReportText(Row(122,16),sim.GateUp?sim.GateName:UiText("난이도와 보상은 그대로","Same difficulty and rewards"),11,sim.GateUp?"ffb79e":"8cf2d5",center);
            if (DeckKey(Row(138,38),ExitEndlessLabel,deckStop,enabled:sim.CanExitEndless && flow==2 && !ModalUp))
                AskExitEndless();
        }

        void RouteHolo()
        {
            var p=RouteScreen;
            if(sim.M.endless){EndlessLookPanel(p);return;}
            bool boss=sim.GateUp,clean=sim.M.cleanReady,locked=boss||clean;
            int count=Mathf.Min(SweepSim.OrbitOrder.Length,sim.Frontier+2);
            int current=Mathf.Max(0,System.Array.IndexOf(SweepSim.OrbitOrder,sim.LaunchOrbit));
            if(locked||routeBrowse<0||routeBrowse>=count||
                (sim.Open(SweepSim.OrbitOrder[routeBrowse])&&routeBrowse!=current))routeBrowse=current;
            void Browse(int index)
            {
                if(!GUI.enabled||locked)return;
                int dir=index>=routeBrowse?1:-1;
                routeBrowse=(index+count)%count;
                int orbit=SweepSim.OrbitOrder[routeBrowse];
                if(sim.Open(orbit)&&orbit!=sim.S.orbit)NavigateTo(orbit,dir);
                OrbitSfx.Play("tick",.5f);
            }
            var ev=Event.current;
            if(!locked&&GUI.enabled&&ev.type==EventType.ScrollWheel&&p.Contains(ev.mousePosition))
            {Browse(routeBrowse+(ev.delta.y>0?1:-1));ev.Use();}
            CastBox(p,new Color(.021f,.065f,.101f));
            MonitorLight(p,DeckBlue);
            Frame(p,ReportEdge,1);
            CastBox(new Rect(p.x+1,p.y+1,p.width-2,25),new Color(.043f,.106f,.165f));
            bool preview=!sim.Open(SweepSim.OrbitOrder[routeBrowse]);
            ReportText(new Rect(p.x+10,p.y+5,94,20),preview?UiText("미리보기","Preview"):UiText("항로","Navigation"),12,preview?"ffd484":"92e7fc");
            ReportText(new Rect(p.xMax-79,p.y+5,69,20),locked?UiText("고정","LOCKED"):(routeBrowse+1)+" / "+count,11,locked?"ffbc75":"adcddc",cost);
            if(!locked){
                if(RouteArrow(new Rect(p.x+10,p.y+36,30,42),-1))Browse(routeBrowse-1);
                if(RouteArrow(new Rect(p.xMax-40,p.y+36,30,42),1))Browse(routeBrowse+1);
            }
            int show=SweepSim.OrbitOrder[routeBrowse];
            var so=SweepSim.Orbits[show];
            bool open=sim.Open(show);
            var globe=new Rect(p.center.x-25,p.y+32,50,50);
            var sprite=PlanetArt.Icon(show);
            GUI.color=open?Color.white:new Color(.31f,.38f,.44f);
            if(sprite)GUI.DrawTextureWithTexCoords(globe,sprite.texture,SprUV(sprite));
            GUI.color=Color.white;
            if(!open)ReportText(globe,"?",21,"f4fbff",center);
            Rect Row(float y,float h)=>new Rect(p.x+7,p.y+y,p.width-14,h);
            ReportText(Row(83,21),so.name,14,open?"ffe0a0":"c2d1da",center);
            float pitch=Mathf.Min(16,162f/count);
            for(int i=0;i<count;i++){
                var dot=new Rect(Mathf.Round(p.center.x+(i-(count-1)*.5f)*pitch)-4,p.y+108,8,4);
                if(!sim.Open(SweepSim.OrbitOrder[i]))Frame(dot,ReportEdge,1);
                else CastBox(dot,i==routeBrowse?TrinketGold:new Color(.18f,.42f,.51f));
                if(!locked&&Bt(new Rect(dot.center.x-pitch/2,dot.y-4,pitch,12),GUIContent.none,GUIStyle.none))Browse(i);
            }
            if(!open){
                ReportText(Row(121,23),UiText("이전 관문 돌파 필요","Clear the previous gate"),12,"ffb79e",center);
                ReportText(Row(146,23),UiText("출동지  ","Launch   ")+SweepSim.Orbits[sim.LaunchOrbit].name,12,"afe9f7",center);
                return;
            }
            if(locked){
                ReportText(Row(120,23),clean?UiText("마지막 출동","Final flight"):sim.GateName,13,"ffbd88",center);
                ReportText(Row(146,22),clean?UiText("귀환 항로의 잔해 제거","Clear the route home"):UiText("보스 도전 중 항로 고정","Route locked during battle"),11,"b1d5e5",center);
                return;
            }
            int trait=SweepSim.TraitOf(show);
            bool detail=GUI.enabled&&globe.Contains(ev.mousePosition);
            if(detail){
                DeckWrap(Row(120,49),so.desc,12,"a4e5f6");
                return;
            }
            string feature=trait>0?(trait>=(int)HazardKind.Lightning?UiText("보스 · ","Boss · "):"")+SweepSim.TraitLabel(trait):so.desc;
            if(trait<(int)HazardKind.Lightning){
                if(so.storm)feature+=UiText(" · 폭풍"," · Storm");
                if(so.pull>0)feature+=UiText(" · 중력"," · Gravity");
                if(so.gap>0)feature+=UiText(" · 고리 틈"," · Ring gap");
            }
            ReportText(Row(117,20),feature,11,"8fd5ee",center);
            CastBox(Row(139,1),ReportEdge);
            for(int j=0;j<3;j++){
                // The late-game multiplier can contain a second group of digits.
                var cell=new Rect(p.x+(j==0?4:j==1?74:128),p.y+142,j==0?70:j==1?54:50,17);
                ReportText(cell,j==0?UiText("가치","Value"):j==1?UiText("체력","HP"):UiText("부착물","Parts"),10,"9bb9cd",center);
                cell.y+=16;
                ReportText(cell,j==0?"×"+KNum.Fmt(SweepSim.PlanetMulOf(show)):j==1?"×"+so.hp:Mathf.RoundToInt((float)so.att*100)+"%",11,j==0?"8cf2c5":j==1?"ffb99d":"d6edff",center);
            }
        }
        // 📺 출동 보고 — 초록 브라운관 (B) · 최근 출동 여섯 번 벌이 막대
        void CrtReport(Rect r)
        {
            var S = sim.S;
            var sc=r;
            GUI.color = new Color(0.045f, 0.07f, 0.045f); GUI.DrawTexture(sc, white);
            GUI.color = new Color(0.55f, 1f, 0.6f, 0.035f); GUI.DrawTexture(new Rect(sc.x + 6, sc.y + 6, sc.width - 12, sc.height - 12), white);   // 둥근 빛 대신 — 안쪽 네모만 살짝 밝게 · 가장자리는 사각 띠로 어둡게 (11-22)
            EdgeShade(sc, new Color(0, 0, 0, 0.45f), 12, 4);
            if (!reduceMotion) { GUI.color = new Color(0.55f, 1f, 0.6f, 0.06f); GUI.DrawTexture(new Rect(sc.x, sc.y + Mathf.Repeat(Time.unscaledTime * 18f, sc.height - 2), sc.width, 2), white); }   // 천천히 내려가는 밝은 주사선 한 줄
            GUI.color = Color.white;
            bool cur = !reduceMotion && Mathf.Repeat(Time.unscaledTime, 1f) < 0.55f;
            float x = sc.x + 6, w = sc.width - 12;
            ReportText(new Rect(x,sc.y+5,w,18),UiText("출동 기록  #","Sortie  #")+S.runs,11,"95f3a6",center);
            if (S.lastBroke < 0) Lbl(new Rect(x, sc.y + 24, w, 40), Loc.T("<size=11><color=#8dff9a>기록 없음") + (cur ? "▮" : "") + "</color></size>", label);
            else
            {
                var h = S.runEarn;
                int n = h.Count;
                double mx = PeakIncome(S);
                var bar = new Rect(x, sc.y + 27, w, 36);
                const float gap = 3;
                float bw = (w - (IncomeBars - 1) * gap) / IncomeBars;
                for (int i = 0; i < IncomeBars; i++)
                {
                    int k = n - IncomeBars + i;
                    if (k < 0) continue;
                    float bh = Mathf.Max(2, bar.height * (float)(h[k] / mx));
                    GUI.color = new Color(0.55f, 1f, 0.6f, k == n - 1 ? 0.95f : 0.45f);
                    GUI.DrawTexture(new Rect(bar.x + i * (bw + gap), bar.yMax - bh, bw, bh), white);
                }
                GUI.color = Color.white;
                double deposit = n > 0 ? h[n-1] : S.lastClaw + S.lastDrone + S.lastBlast;
                string stats = UiText("파괴 ", "Hits ") + KNum.Short(S.lastBroke) + UiText(" · 연쇄 "," · Chain ") + KNum.Short(S.lastChain);
                if (S.lastContract > 0) stats += S.lastContract == 1 ? "  +" : "  -";
                Lbl(new Rect(x, sc.y + 68, w, 18), Fit("<color=#86ed91>"+stats+"</color>",11,w-1,label,9),label);
                string payout = "<b><color=#b8ffc0>+" + KNum.Fmt(deposit) + "</color></b><color=#8dff9a>" + (cur ? " ▮" : "") + "</color>";
                Lbl(new Rect(x, sc.y + 87, w, 22), Fit(payout,14,w-1,label,10), label);
            }
            GUI.color = new Color(0, 0, 0, 0.28f);
            for (float y = sc.y; y < sc.yMax; y += 3) GUI.DrawTexture(new Rect(sc.x, y, sc.width, 1), white);
            GUI.color = Color.white;
        }

        GUIStyle deckWrap;
        string deckHeadline,deckNewsLines;
        void DeckWrap(Rect r,string text,int size,string color)
        {
            if(deckWrap==null||deckWrap.font!=center.font)
                deckWrap=new GUIStyle(center){wordWrap=true,clipping=TextClipping.Clip};
            string line;
            do{
                line="<size="+size+"><color=#"+color+">"+text+"</color></size>";
                if(deckWrap.CalcHeight(new GUIContent(line),r.width)<=r.height)break;
            }while(--size>=10);
            Lbl(r,line,deckWrap);
        }

        void LedNews(Rect r)
        {
            bool hot=GUI.enabled&&r.Contains(Event.current.mousePosition);
            int unread=sim.Unread;
            CastBox(r,new Color(.068f,.05f,.035f));
            MonitorLight(r,TrinketGold);
            if(hot)Frame(r,Amber3,1);
            var row=new Rect(r.x+6,r.y+4,r.width-12,18);
            ReportText(new Rect(row.x,row.y,82,18),"ORBIT NEWS",11,"ffb554");
            if(unread>0)ReportText(new Rect(row.xMax-38,row.y,38,18),"+"+unread,11,"ff8464",cost);
            CastBox(new Rect(row.x,r.y+23,row.width,1),new Color(.35f,.215f,.09f));
            var news=sim.M.news;
            string headline=news.Count>0?ArchiveCopy(news[news.Count-1]).head:UiText("다음 출동 신호 대기 중","Standing by for launch");
            if(deckHeadline!=headline){
                deckHeadline=headline;
                deckNewsLines=headline.Contains(" · ") ? headline.Replace(" · ","\n") : KWrap(headline,13,row.width-1);
                if(deckNewsLines.Split('\n').Length>3)deckNewsLines=KWrap(headline,11,row.width-1);
                if(deckNewsLines.Split('\n').Length>4)
                {
                    // The full article stays available in the archive.
                    string[] lines=KWrap(headline,10,row.width-1).Split('\n');
                    deckNewsLines=lines.Length<=4 ? string.Join("\n",lines) :
                        string.Join("\n",lines,0,3)+"\n…";
                }
            }
            DeckWrap(new Rect(row.x,r.y+27,row.width,r.height-55),deckNewsLines,13,"ffd18a");
            var foot=new Rect(r.x+4,r.yMax-25,r.width-8,21);
            CastBox(foot,hot?new Color(.36f,.195f,.055f):new Color(.155f,.104f,.05f));
            ReportText(foot,UiText("신문 읽기  ›","Read news  ›"),11,hot?"fff0cc":"ffb865",center);
            if(Bt(r,GUIContent.none,GUIStyle.none)){newsOpen=true;newsSel=-1;OrbitSfx.Play("tick",.5f);}
        }

        // 🟨 회사 명판 — 황동판 · 파산은 빨간 안전덮개 (A)
        void BrassPlate(Rect r)
        {
            GUI.color = new Color(0.56f, 0.41f, 0.16f); GUI.DrawTexture(r, white); GUI.color = Color.white;
            Lbl(new Rect(r.x + 12, r.y + 8, r.width - 24, 30), UiText("조종석", "Cockpit"), label);
        }

        // 🧯 유리 덮개 파산 단추 — 유리를 누르면 젖혀 열리고, 빨간 단추를 누르면 파산 (09-24 사장님). 5초 안 누르면 다시 닫힌다


        // 🎬 막 전환 카드 — 화면 가운데 3.5초 (09-24 레벨 설계: 목성 = 2막 · 해왕성 = 3막)
        int actN; float actT;
        string actSub;
        public void ShowAct(int n, string sub = null) { actN = n; actT = 3.5f; actSub = sub; }   // 🎆 11-27 V6 관문 붕괴 → 행성 열림
        void ActCard()
        {
            if (actT <= 0) return;
            actT -= UiDt;
            if (actN == 1)
            {
                if (sim.R.over) { actT=0; return; }
                float age = 3.5f - actT;
                if (age<.46f) return;
                float k1 = Mathf.Clamp01((age-.46f)/.2f)*Mathf.Clamp01(actT/.4f);
                float y = 63 - (reduceMotion ? 0 : (1-k1)*8);
                var r = new Rect(vw*.5f-162, y, 324, 54);
                CastBox(r, new Color(.018f,.053f,.07f,.85f*k1));
                CastBox(new Rect(r.x, y, r.width*k1, 2), new Color(.37f,.95f,.82f,k1));
                GUI.color = new Color(1,1,1,k1);
                Lbl(new Rect(r.x,y+5,r.width,24),"<size=18><color=#88ffe2>"+UiText("항로 확보","ROUTE CLEAR")+"</color></size>",center);
                Lbl(new Rect(r.x+10,y+29,r.width-20,21),Fit(actSub??"",13,r.width-20,center,10),center);
                GUI.color = Color.white;
                return;
            }
            float k = Mathf.Clamp01((3.5f - actT) / 0.35f) * Mathf.Clamp01(actT / 0.6f);      // 들어오고 · 사라지고
            float cy = RefH * 0.42f, h = 150 * k;
            GUI.color = new Color(0, 0, 0, 0.72f * k); GUI.DrawTexture(new Rect(0, cy - h / 2, vw, h), white);
            Color ac = actN == 2 ? new Color(1f, 0.76f, 0.35f) : new Color(0.55f, 0.75f, 1f);
            GUI.color = new Color(ac.r, ac.g, ac.b, k); GUI.DrawTexture(new Rect(0, cy - h / 2, vw, 2), white); GUI.DrawTexture(new Rect(0, cy + h / 2 - 2, vw, 2), white);
            float sweep = (3.5f - actT) * 900 % (vw + 400) - 200;                                  // 지나가는 빛줄기
            GUI.color = new Color(ac.r, ac.g, ac.b, 0.25f * k); GUI.DrawTexture(new Rect(sweep, cy - h / 2, 120, h), white);
            GUI.color = new Color(1, 1, 1, k);
            string hex = ColorUtility.ToHtmlStringRGB(ac);
            string t1 = actN == 2 ? Loc.T("2막 · 외행성") : Loc.T("3막 · 심우주");
            string t2 = actN == 2 ? Loc.T("외행성 면허 — 정비고 바깥 고리 16칸 해금 · 곱하기 칸 · 무기 3단계") : Loc.T("심우주 · 카이퍼 벨트까지");
            Lbl(new Rect(0, cy - 48, vw, 60), "<size=40><b><color=#" + hex + ">" + t1 + "</color></b></size>", center);
   // 12-04 열쇠 삭제
            Lbl(new Rect(0, cy + 16, vw, 26), "<size=15><color=#dfe6ef>" + t2 + "</color></size>", center);
            GUI.color = Color.white;
        }

    }
}
