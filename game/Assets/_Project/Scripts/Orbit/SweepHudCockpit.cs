using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🕹 조종실 — 선체 그림 · 명판 · 조종대 (09-28 나눔)
    public partial class SweepHud
    {
        // ───────────────────────────────── 조종실 — 판과 판 사이의 집. 출동은 여기서만
        // 시안(cockpit.html 1600×1000)을 960×600 으로 — 사다리꼴 창 · 양옆 선체 판 · 아래 조종대
        static readonly Vector2[] WinPoly = { new Vector2(198, 42), new Vector2(762, 42), new Vector2(834, 336), new Vector2(126, 336) };
        static Texture2D hullTex, launchTex;
        static bool InQuad(Vector2[] q, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = q.Length - 1; i < q.Length; j = i++)
                if ((q[i].y > y) != (q[j].y > y) && x < (q[j].x - q[i].x) * (y - q[i].y) / (q[j].y - q[i].y) + q[i].x) inside = !inside;
            return inside;
        }
        static Vector2[] Grow(Vector2[] q, float d) => new[] { q[0] + new Vector2(-d * 1.1f, -d), q[1] + new Vector2(d * 1.1f, -d), q[2] + new Vector2(d * 1.1f, d), q[3] + new Vector2(-d * 1.1f, d) };
        // 🪢 밧줄 — 비스듬한 꼬임이 번갈아 밝고 어둡다
        static Color32 Rope(float fx, float fy, Color32 rim)
        {
            int k = ((int)(fx * 0.7f + fy) / 5) % 3;
            return k == 0 ? new Color32(214, 176, 112, 255) : k == 1 ? new Color32(168, 128, 74, 255) : rim;
        }
        // 🎖 군용 — 남색 틀 가운데 하늘색 선 한 줄 · 일정한 간격의 볼트
        static Color32 Mil(float fx, float fy, Color32 rim, Vector2[] outer)
        {
            float d = Mathf.Min(Mathf.Abs(fy - (outer[0].y + 6)), Mathf.Abs(fy - (outer[2].y - 6)));
            if (d < 1.2f) return new Color32(110, 210, 255, 255);
            return ((int)fx % 40 < 3 && ((int)fy % 40 < 3)) ? new Color32(80, 110, 160, 255) : rim;
        }
        // 🔺 붉은 화살 — 회색 틀에 일정한 간격으로 붉은 꺾쇠
        static Color32 Chevron(float fx, float fy, Color32 rim)
        {
            int m = ((int)(fx + Mathf.Abs(fy % 24 - 12)) % 28);
            return m < 5 ? new Color32(210, 60, 52, 255) : rim;
        }
        // ❄ 성에 — 하늘빛 틀에 흰 서리 알갱이가 드문드문 (냉동선)
        static Color32 Frost(float fx, float fy, Color32 rim)
        {
            int h = ((int)fx * 73856093) ^ ((int)fy * 19349663);
            int m = (h >> 3) & 63;
            return m < 3 ? new Color32(235, 248, 255, 255) : m < 9 ? new Color32(150, 200, 230, 255) : rim;
        }
        // 🎆 주황 띠 — 올리브 틀에 굵은 주황 사선 띠가 드문드문 (분열탄선)
        static Color32 Stripe(float fx, float fy, Color32 rim)
        {
            int m = ((int)(fx - fy)) % 44; if (m < 0) m += 44;
            return m < 6 ? new Color32(240, 120, 40, 255) : rim;
        }
        static void BuildHull(ShipTheme t)
        {
            const int W = 960, H = 600;
            hullTex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[W * H];
            Color32 bg = t.bg, plate = t.plate, rim = t.rim, edge = t.edge;   // 🎨 배 테마 (09-26)
            Vector2[] outer = Grow(WinPoly, t.rimW), inner = Grow(WinPoly, 1.4f);
            var leftPlate = new[] { new Vector2(0, 0), new Vector2(198, 42), new Vector2(126, 336), new Vector2(0, 384) };
            var rightPlate = new[] { new Vector2(W, 0), new Vector2(762, 42), new Vector2(834, 336), new Vector2(W, 384) };
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    Color32 c;
                    if (InQuad(WinPoly, fx, fy)) c = new Color32(0, 0, 0, 0);
                    else if (InQuad(inner, fx, fy)) c = edge;
                    else if (InQuad(outer, fx, fy)) c = t.deco == 2 ? Rope(fx, fy, rim) : t.deco == 3 ? Mil(fx, fy, rim, outer) : t.deco == 4 ? Chevron(fx, fy, rim) : t.deco == 5 ? Frost(fx, fy, rim) : t.deco == 6 ? Stripe(fx, fy, rim) : rim;   // 창틀 무늬 — 작살선 밧줄
                    else if (fy > 336 && (fy > 384 || InQuad(new[] { new Vector2(0, 384), new Vector2(126, 336), new Vector2(834, 336), new Vector2(W, 384) }, fx, fy) || fy >= 384))
                    {
                        float k = Mathf.InverseLerp(336, H, fy);   // 조종대 — 위가 밝고 아래로 어두워진다
                        c = Color32.Lerp(t.deskTop, t.deskBot, k);
                    }
                    else if (InQuad(leftPlate, fx, fy) || InQuad(rightPlate, fx, fy)) c = plate;
                    else c = bg;
                    px[(H - 1 - y) * W + x] = c;
                }
            hullTex.SetPixels32(px); hullTex.Apply();
        }

        // 계기판 — 테두리(베젤) · 제목줄 · 안쪽 어두운 화면
        Color PlateCol => Th.plateCol; Color Bezel => Th.bezel; Color ScreenCol => Th.screen;   // 🎨 배 테마
        bool Plate(Rect r, string cap, string right, Color hot, bool clickable)
        {
            bool hover = clickable && r.Contains(Event.current.mousePosition);
            GUI.color = new Color(0, 0, 0, 0.45f); GUI.DrawTexture(new Rect(r.x + 3, r.y + 5, r.width, r.height), white);
            GUI.color = PlateCol; GUI.DrawTexture(r, white); GUI.color = Color.white;
            Frame(r, hover ? hot : Bezel, hover ? 2.5f : 2f);
            Lbl(new Rect(r.x + 10, r.y + 6 - 3, r.width - 20, 22), "<size=11><color=#8a9bb3>" + cap + "</color></size>", label);
            if (!string.IsNullOrEmpty(right)) Lbl(new Rect(r.x + 10, r.y + 6 - 3, r.width - 20, 22), "<size=11>" + right + "</size>", cost);
            return clickable && Bt(r, GUIContent.none, GUIStyle.none);
        }
        Rect Scr(Rect r, float top, float h) { var sr = new Rect(r.x + 8, r.y + top, r.width - 16, h); GUI.color = ScreenCol; GUI.DrawTexture(sr, white); GUI.color = Color.white; return sr; }
        string Led(Color c) => "<color=#" + ColorUtility.ToHtmlStringRGB(c) + ">●</color> ";

        // Instrument openings are measured on the 960 x 540 console artwork.
        Rect DeckSlot(float x,float y,float width,float height)
        {
            float y0=Mathf.Round(y*RefH/540);
            return new Rect(ox+x,y0,width,Mathf.Round((y+height)*RefH/540)-y0);
        }
        Rect ShipScreen=>DeckSlot(23,31,132,104);
        Rect PressScreen=>DeckSlot(805,31,132,104);
        Rect RouteScreen=>DeckSlot(684,352,182,162);
        Rect ChatScreen=>DeckSlot(20,358,251,131);
        Rect UpgradeKey=>DeckSlot(384,418,192,36);
        Rect LaunchKey=>DeckSlot(384,459,192,49);
        Rect CollectionKey=>DeckSlot(20,493,147,28);
        Rect ReportKey=>DeckSlot(171,493,100,28);
        static readonly Color DeckInk=new Color(.025f,.046f,.078f),DeckBlue=new Color(.46f,.83f,.96f);
        static Texture2D deckChip,deckCrate,deckBars,deckMoney,deckCog,deckForward,deckStop;
        static void EnsureDeckGlyphs()
        {
            if(deckChip)return;
            deckChip=HudGlyph("Upgrade module",11,0x154,0x154,0x1fc,0x707,0x104,0x717,0x104,0x707,0x1fc,0x154,0x154);
            deckCrate=HudGlyph("Collection",11,0x3fe,0x401,0x7ff,0x471,0x451,0x471,0x401,0x401,0x7ff);
            deckBars=HudGlyph("Sortie history",11,0x01c,0x01c,0x0dc,0x0dc,0x6dc,0x6dc,0x6dc,0,0x7ff);
            deckMoney=HudGlyph("Salvage",11,0x1fc,0x602,0x401,0x7ff,0x401,0x7ff,0x401,0x602,0x1fc);
            deckCog=HudGlyph("Cockpit settings",11,0x070,0x272,0x3fe,0x18c,0x707,0x707,0x707,0x18c,0x3fe,0x272,0x070);
            deckStop=HudGlyph("End transmission",9,511,511,511,511,511,511,511,511,511);
            deckForward=HudGlyph("Ignition",11,0x630,0x318,0x18c,0x0c6,0x063,0x0c6,0x18c,0x318,0x630);
        }
        void DeckIcon(Texture2D tex,float x,float y,int unit,Color ink)
        {
            GUI.color=ink;
            GUI.DrawTexture(new Rect(Mathf.Round(x-tex.width*unit*.5f),Mathf.Round(y-tex.height*unit*.5f),tex.width*unit,tex.height*unit),tex);
            GUI.color=Color.white;
        }
        // Stepped corners and a bottom lip keep the keys legible with point sampling.
        void KeyPlate(Rect r,Color color)
        {
            CastBox(new Rect(r.x+4,r.y,r.width-8,2),color);
            CastBox(new Rect(r.x+2,r.y+2,r.width-4,2),color);
            CastBox(new Rect(r.x,r.y+4,r.width,r.height-8),color);
            CastBox(new Rect(r.x+2,r.yMax-4,r.width-4,2),color);
            CastBox(new Rect(r.x+4,r.yMax-2,r.width-8,2),color);
        }
        bool DeckKey(Rect r,string text,Texture2D icon,bool lit=false,bool gold=false,bool enabled=true,string tag=null,bool launch=false,bool dimmed=false)
        {
            EnsureDeckGlyphs();
            bool hot=enabled&&!dimmed&&GUI.enabled&&r.Contains(Event.current.mousePosition);
            bool pressed=hot&&Mouse.current!=null&&Mouse.current.leftButton.isPressed;
            if(launch&&zoomInT>0&&flow==0)pressed=true;
            int travel=launch?5:3;
            float offset=pressed?travel-1:0;
            var surface=new Rect(r.x+2,r.y+2+offset,r.width-4,r.height-travel-4);
            var face=gold?new Color(1,.693f,.16f):lit?new Color(.075f,.275f,.34f):new Color(.124f,.202f,.292f);
            var ink=gold?new Color(.15f,.078f,.035f):lit?new Color(.66f,1,.99f):new Color(.78f,.875f,.94f);
            if(!enabled){face=new Color(.10f,.14f,.18f);ink=new Color(.5f,.58f,.63f);}
            if(hot)face=Color.Lerp(face,Color.white,gold?.18f:.1f);
            KeyPlate(r,DeckInk);
            var lower=surface;lower.y=r.y+2+travel;
            KeyPlate(lower,gold?new Color(.54f,.232f,.06f):new Color(.056f,.094f,.14f));
            KeyPlate(surface,face);
            if (enabled && !dimmed && (gold || lit))
                Illuminate(Lens.KeyCap,InsetDeck(surface,2),gold?TrinketGold:DeckBlue,pressed?.36f:1,new Vector4(hot?1:0,0,0,0));
            var edge=gold?new Color(1,.92f,.52f):lit?DeckBlue:new Color(.3f,.43f,.55f);
            CastBox(new Rect(surface.x+4,surface.y,surface.width-8,2),hot?Color.white:edge);
            CastBox(new Rect(surface.x+4,surface.yMax-2,surface.width-8,2),Color.Lerp(face,DeckInk,.24f));
            float cy=surface.center.y, left=r.x+7, right=r.xMax-7;
            if(icon){
                int unit=r.height>36?2:1;
                DeckIcon(icon,string.IsNullOrEmpty(text)?surface.center.x:r.x+(unit==2?22:15),cy,unit,!enabled||gold?ink:lit?ReportMint:DeckBlue);
                left+=unit==2?27:16;
            }
            if(!string.IsNullOrEmpty(tag)){
                int w=launch?48:Mathf.Clamp(Mathf.CeilToInt(center.CalcSize(new GUIContent("<size=11>"+tag+"</size>")).x)+11,24,77);
                var badge=new Rect(right-w-3,Mathf.Round(cy)-9,w,18);
                CastBox(badge,gold?new Color(.31f,.16f,.026f):DeckInk);
                ReportText(badge,tag,11,gold?"ffe09b":"88f5da",center);
                right=badge.x-4;
            }
            if(!string.IsNullOrEmpty(text))ReportText(new Rect(left,surface.y,right-left,surface.height),text,launch?21:r.height>36 ? (Loc.En && right-left<84 ? 14 : 15) : 12,ColorUtility.ToHtmlStringRGB(ink),center);
            if(dimmed)
            {
                KeyPlate(r,new Color(DeckInk.r,DeckInk.g,DeckInk.b,.32f));
                return false;
            }
            return enabled&&Bt(r,GUIContent.none,GUIStyle.none);
        }

        int alertRun=-1;
        float standbyAt=-10;
        bool BossStandby => sim.GateUp && !CoreRequired && !sim.M.cleanReady && !sim.S.dead;
        Texture2D standbyRim;

        // Put most of the red at the corners. The readouts along the centre line stay clear.
        Texture2D StandbyRim()
        {
            if (standbyRim) return standbyRim;
            const int width = 240, height = 135;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float dx = Mathf.Min(x, width - 1 - x);
                float dy = Mathf.Min(y, height - 1 - y);
                float side = Mathf.Clamp01(1 - dx / 36);
                float cap = Mathf.Clamp01(1 - dy / 20);
                float corner = Mathf.Clamp01(1 - dx / 85) * Mathf.Clamp01(1 - dy / 52);
                float a = .74f * side * side;
                float b = (.24f + .44f * side) * cap * cap;
                float intensity = 1 - (1 - a) * (1 - b) * (1 - .76f * corner * corner);
                Color ink = Color.Lerp(new Color(.63f, .006f, .045f), new Color(1, .08f, .025f), intensity);
                ink.a = intensity;
                pixels[y * width + x] = ink;
            }
            standbyRim = new Texture2D(width, height, TextureFormat.RGBA32, false) {
                name = "Boss standby rim", hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            standbyRim.SetPixels32(pixels);
            standbyRim.Apply(false, true);
            return standbyRim;
        }

        float StandbyPulse => reduceMotion || flashLv > 0 ? 0 : Mathf.Cos((Time.unscaledTime - standbyAt) * 2.7f);

        void DrawStandbyRim()
        {
            if (Event.current.type != EventType.Repaint || flow != 2 || !sim.R.over ||
                ModalUp || !BossStandby || zoomOutT > 0 || zoomInT > 0) return;

            if (alertRun != sim.S.runs && radioT <= 0)
            {
                standbyAt = Time.unscaledTime;
                alertRun = sim.S.runs;
                OrbitSfx.Play("boss_alarm", .44f);
            }
            float onset = reduceMotion || flashLv > 0 ? 1 : Ease((Time.unscaledTime - standbyAt) / .32f);
            float alpha = (.67f + .14f * StandbyPulse) * onset;
            var previous = GUI.color;
            GUI.color = new Color(1, 1, 1, alpha);
            GUI.DrawTexture(new Rect(0, 0, vw, RefH), StandbyRim());
            GUI.color = previous;
        }

        void BattleStandby()
        {
            if(!BossStandby)return;
            float pulse = .7f + .22f * StandbyPulse;
            var red = new Color(1,.26f,.15f,pulse);
            for (int i=0; i<2; i++)
            {
                // Stay on the bezel above the text on the ship and news displays.
                float x=ox+(i==0?12:863);
                for (int j=0; j<6; j++)
                    CastBox(new Rect(x+14*j,26,10,3),new Color(1,.33f,.15f,pulse*(.45f+.09f*j)));
            }
            var warning=DeckSlot(318,32,324,32);
            float beat=reduceMotion || flashLv>0 ? 0 : Mathf.Clamp01(1-(Time.unscaledTime-standbyAt)/.82f);
            CastBox(new Rect(warning.x-27,warning.y-7,warning.width+54,54),new Color(.02f,.01f,.02f,.44f));
            for(int side=-1;side<=1;side+=2)
            {
                float lx=side<0 ? warning.x-18 : warning.xMax+8;
                CastBox(new Rect(lx,warning.y+5,10,22),Color.Lerp(new Color(.55f,.09f,.07f),new Color(1,.65f,.23f),beat));
            }
            CastBox(warning,new Color(.12f,.032f,.034f,.94f));
            Brackets(warning,red,9,2);
            ReportText(new Rect(warning.x+10,warning.y+4,77,24),UiText("보스전","BOSS"),15,"ff7060",center);
            ReportText(new Rect(warning.x+88,warning.y+4,150,24),sim.GateName,14,"fff2de",center);
            ReportText(new Rect(warning.xMax-84,warning.y+4,76,24),UiText("기회 ","TRIES ")+sim.S.gateRuns,13,"ffc99e",center);
        }

        void Cockpit()
        {
            var S=sim.S; var M=sim.M;
            EnsureDeckGlyphs();
            CastBox(new Rect(0,0,ox+1,RefH),DeckInk);
            CastBox(new Rect(ox+959,0,vw-ox-959,RefH),DeckInk);
            PassingStars();
            DrawDeckArt();
            DrawStandbyRim();
            DiaryStar(Mathf.Round(ox+202),46,2);
            var day=DeckSlot(20,2,86,22);
            KeyPlate(day,DeckInk);
            ReportText(day,"DAY  "+(S.runs+1).ToString("00"),12,"acd3e4",center);
            var wallet=DeckSlot(415,2,130,20);
            DeckIcon(deckMoney,wallet.x+11,wallet.center.y,1,TrinketGold);
            ReportText(new Rect(wallet.x+22,wallet.y,wallet.width-26,wallet.height),KNum.Fmt(shown),16,"ffdb8c",center);
            CreditScreen=new Vector2(wallet.center.x*scale,Screen.height-(wallet.center.y+oy)*scale);
            RecordBonusLabel(DeckSlot(195,1,201,18));
            if(showDockReport&&flow==2&&GUI.enabled&&!ModalUp)CrtReport(ShipScreen);
            else DrawShipDock();
            LedNews(PressScreen);
            string record=M.bestDepth>0?UiText("최고  ","Best  ")+FloorLabel(M.bestDepth):sim.GateUp?UiText("교전 대기","Battle ready"):SweepSim.Orbits[S.orbit].name;
            ReportText(DeckSlot(801,280,139,16),record,11,"ffdc8d",center);
            ReportText(DeckSlot(437,309,86,16),"SR - "+M.clone.ToString("00"),12,"b4cde4",center);
            LockerEntry();
            RouteHolo();
            BattleStandby();
            if (M.cleanReady && flow==2 && !CastOn) StandbyMonitor();
            DrawDepartureKeys();
            DeckSignals();
        }

        void DrawDepartureKeys()
        {
            bool core=CoreRequired;
            bool ready=!core&&!sim.S.dead&&sim.S.main>=0;
            bool boss=!core&&sim.GateUp;
            int can=0;
            if(!core)CountUpgrades(out _,out can);
            string heading=core?UiText("첫 출동 준비","Preflight"):GateCount();
            string line1,line2;
            if(core){
                line1=UiText("함선 강화에서 무료 코어를","Open Upgrades to install");
                line2=UiText("장착하세요","the free ship core");
            }else if(sim.M.cleanReady){
                line1=UiText("지구로 돌아가는 길","Heading home to Earth");
                line2=UiText("36초 동안 잔해 청소","36-second return flight");
            }else if(boss){
                bool lastTry=sim.S.gateRuns<=1;
                line1=lastTry?UiText("마지막 기회","Final attempt"):UiText("보스를 직접 조준하세요","Aim at the boss");
                line2=lastTry?UiText("실패하면 GAME OVER","Failure means GAME OVER"):UiText("입힌 피해는 유지됩니다","Damage carries over");
            }else if(sim.M.endless){
                heading=FloorLabel(sim.M.depth)+"  →  "+FloorLabel(sim.M.depth+sim.FloorsToBoss);
                line1=UiText("다음 보스   ","Next boss   ")+FloorLabel(sim.M.depth+sim.FloorsToBoss);
                line2=PrepRemaining(sim.FloorsToBoss);
            }else{
                line1=UiText("이번 출동  ·  ","Launch  ·  ")+SweepSim.Orbits[sim.LaunchOrbit].name;
                line2=UiText($"준비 후 보스 도전 {sim.BossAttemptRuns}회",$"{sim.BossAttemptRuns} boss attempts after prep");
            }
            var titleRect=DeckSlot(384,357,192,20);
            ReportText(titleRect,heading,15,boss?"ff9781":"ffe2a3",center);
            int steps=core||sim.M.cleanReady?1:boss?sim.BossAttemptRuns:sim.M.endless?SweepSim.EndlessBossInterval-1:sim.PreparationRuns;
            int left=core?1:sim.M.cleanReady?0:boss?sim.S.gateRuns:sim.M.endless?sim.FloorsToBoss:sim.S.gateWait;
            float w=Mathf.Floor((182-(steps-1)*5)/(float)steps);
            for(int k=0;k<steps;k++){
                bool active=k==steps-left;
                Color c=boss?ReportAlert:TrinketGold;
                if(active&&!reduceMotion)c=Color.Lerp(c,Color.white,.12f+.12f*Mathf.Sin(Time.unscaledTime*3));
                CastBox(new Rect(ox+389+k*(w+5),422,w,3),active?c:k<steps-left?ReportMint:ReportEdge);
            }
            ReportText(new Rect(ox+383,428,194,17),line1,11,"daebf3",center);
            ReportText(new Rect(ox+383,445,194,17),line2,11,boss&&sim.S.gateRuns<=1?"ff9885":"a2bece",center);
            string tag=core?"SPACE":can>0?UiText($"{can}개 가능",$"{can} ready"):null;
            bool onRadio=Talking;
            if(DeckKey(UpgradeKey,UiText("함선 강화","Upgrades"),deckChip,can>0,core,true,tag,dimmed:onRadio))GoFlow(3);
            if(DeckKey(LaunchKey,ready?Loc.T("출동"):UiText("출동 잠김","Locked"),deckForward,false,ready,ready,ready?"SPACE":null,true,dimmed:onRadio))Go();
        }

        bool ConsoleButton(string word,bool ready)
        {
            float cxm = ox + 480, fy0 = 458, fw = 150, fh = 62, side = 16;
            var hit = new Rect(cxm - fw / 2, fy0, fw, fh + side);
            bool hover = ready && hit.Contains(Event.current.mousePosition);
            bool press = hover && (GUIUtility.hotControl != 0 || Mouse.current != null && Mouse.current.leftButton.isPressed);
            float dip = press ? 10 : 0;                                   // 누르면 몸통이 받침 속으로
            float glow = !ready ? 0 : 0.5f + 0.5f * Mathf.Sin(Time.time * 2.4f);
            Color face = !ready ? new Color(0.24f, 0.28f, 0.32f) : hover ? Th.btnHover : Th.btnFace;
            Color wall = !ready ? new Color(0.13f, 0.16f, 0.20f) : Th.btnWall;
            // 빛 번짐 — 둥근 빛 대신 단추 둘레 사각 테 · 꺾쇠가 숨 쉼 (사장님 「원 번짐 밤티」 11-22)
            float glowA = !ready ? 0 : (reduceMotion ? 0.45f : 0.3f + 0.35f * glow) + (hover ? 0.25f : 0);
            // 받침 (어두운 테 + 그림자)
            if (launchTex == null) launchTex = Resources.Load<Texture2D>("cockpit/launch_base");
            if (launchTex != null)
            {   // 🖼 10-07 픽셀랩 도트 받침 — 리벳 · 붉은 등 · 경고 줄 (홀로그램 투사기와 같은 화풍)
                float bw = 192, bh = bw * launchTex.height / launchTex.width;
                GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(new Rect(cxm - bw * 0.52f, fy0 + side + fh / 2 - bh * 0.4f, bw * 1.04f, bh * 0.95f), texDisc);
                GUI.color = Color.white; GUI.DrawTexture(new Rect(cxm - bw / 2, fy0 + side + fh / 2 - bh * 0.49f, bw, bh), launchTex);
            }
            else
            {
                GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(new Rect(cxm - 92, fy0 + 24, 184, 76), texDisc);
                GUI.color = new Color(0.1f, 0.13f, 0.18f); GUI.DrawTexture(new Rect(cxm - 88, fy0 + 16, 176, 76), texDisc);
                GUI.color = new Color(0.17f, 0.22f, 0.3f); GUI.DrawTexture(new Rect(cxm - 84, fy0 + 14, 168, 72), texDisc);
            }
            GUI.color = new Color(0.05f, 0.07f, 0.1f); GUI.DrawTexture(new Rect(cxm - fw / 2 - 4, fy0 + side + 2, fw + 8, fh + 4), texDisc);
            // 몸통 옆면
            float fy = fy0 + dip, sh = side - dip * 0.8f;
            GUI.color = wall; GUI.DrawTexture(new Rect(cxm - fw / 2, fy + sh, fw, fh), texDisc);
            GUI.DrawTexture(new Rect(cxm - fw / 2, fy + fh / 2, fw, sh), white);
            // 윗면 + 반사
            GUI.color = face; GUI.DrawTexture(new Rect(cxm - fw / 2, fy, fw, fh), texDisc);
            GUI.color = new Color(1, 1, 1, !ready ? 0.05f : 0.22f); GUI.DrawTexture(new Rect(cxm - fw * 0.32f, fy + 6, fw * 0.5f, fh * 0.32f), texDisc);
            GUI.color = Color.white;
            // 윗면 글자
            Lbl(new Rect(cxm - fw / 2, fy + 2, fw, fh - 4), Fit("<b><color=" + (!ready ? "#afbfcc" : Th.btnInk) + ">" + word + "</color></b>", ready ? 28 : 20, fw-12, center, 11), center);
            if (glowA > 0)
            {   // 단추 둘레 꺾쇠 두 겹이 숨 쉼 (받침 그림을 테로 가로지르지 않게 꺾쇠만)
                var gr = new Rect(cxm - fw / 2 - 12, fy0 - 8, fw + 24, fh + side + 12);
                Brackets(gr, new Color(Th.btnGlow.r, Th.btnGlow.g, Th.btnGlow.b, Mathf.Min(1, glowA)), 12, 2);
                Brackets(new Rect(gr.x - 5, gr.y - 5, gr.width + 10, gr.height + 10), new Color(Th.btnGlow.r, Th.btnGlow.g, Th.btnGlow.b, glowA * 0.45f), 8, 1);
            }
            return ready && Bt(hit, GUIContent.none, GUIStyle.none);
        }
    }
}
