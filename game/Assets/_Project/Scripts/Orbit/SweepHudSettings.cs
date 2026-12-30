using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // ⚙ 설정 창 — 소리 · 언어 · 흔들림 · 화면 (09-28 SweepHud.cs 에서 나눔)
    public partial class SweepHud
    {
        // ⚙ 설정 — 늘 오른쪽 위 (09-24 사장님 18번 「소리 설정 버튼 · 항상 오른쪽 위」). 시안 https://claude.ai/artifact/CthkM2c8KDnFcaxG8m5zJt
        public bool settingsOpen;
        int flightLighting = 1;
        internal bool FlightLighting => flightLighting == 1;
        float vol = -1, sfxVol = 1; int shakeLv, flashLv, perspLv;
        static readonly float[] ShakeLvMul = { 1f, 0.4f, 0f }, FlashLvMul = { 1f, 0.35f };
        void LoadSettings()
        {
            flightLighting = Mathf.Clamp(PlayerPrefs.GetInt("orbit.flightLighting", 1), 0, 1);
            deckLighting = Mathf.Clamp(PlayerPrefs.GetInt("orbit.deckLighting", 1), 0, 1);
            vol = PlayerPrefs.GetFloat("orbit.vol", 0.7f); sfxVol = PlayerPrefs.GetFloat("orbit.sfx", 1f);
            shakeLv = PlayerPrefs.GetInt("orbit.shake", 0); flashLv = PlayerPrefs.GetInt("orbit.flash", 0); perspLv = PlayerPrefs.GetInt("orbit.persp", 1);
            manualFire = true;                                                 // 👆 수동 공격으로 확정 (09-26 사장님 「아싸리 수동으로 하자」)
            ApplySettings();
        }
        void ApplySettings()
        {
            AudioListener.volume = vol; OrbitSfx.SfxVol = sfxVol;
            SweepGame.ShakeMul = ShakeLvMul[Mathf.Clamp(shakeLv, 0, 2)]; SweepGame.FlashMul = FlashLvMul[Mathf.Clamp(flashLv, 0, 1)];
            if (game != null) game.SetPerspective(perspLv != 0);
            reduceMotion = shakeLv == 2;
        }
        // 🖥 화면 — 저장한 대로 (0 전체 화면 · 1 창). 창 크기는 모니터보다 크면 들어가는 가장 큰 것으로. Alt+Enter 는 껐다 (09-27)
        // 📐 09-29 사장님 「대표적인 비율 다 테스트하고 화면에도 넣어」 — 창 모드는 비율(16:9 · 16:10 · 21:9 · 4:3) × 크기(높이 720 · 900 · 1080)
        public static readonly float[] WinRatio = { 16f / 9f, 16f / 10f, 21f / 9f, 4f / 3f };
        public static readonly string[] WinRatioName = { "16:9", "16:10", "21:9", "4:3" };
        static readonly int[] WinH = { 720, 900, 1080 };
        public static Vector2Int WinSize(int ratio, int size, int sw, int sh)
        {   // 모니터보다 크면 한 단계씩 줄이고, 가장 작은 것도 크면 모니터에 들어가게 맞춘다
            float r = WinRatio[Mathf.Clamp(ratio, 0, WinRatio.Length - 1)];
            int k = Mathf.Clamp(size, 0, WinH.Length - 1), h = WinH[k], w = Mathf.RoundToInt(h * r);
            while (k > 0 && (w > sw || h > sh - 60)) { k--; h = WinH[k]; w = Mathf.RoundToInt(h * r); }
            if (w > sw || h > sh - 60) { h = Mathf.Min(sh - 60, Mathf.FloorToInt(sw / r)); w = Mathf.RoundToInt(h * r); }
            return new Vector2Int(Mathf.Max(640, w), Mathf.Max(360, h));
        }
        public static void ApplyScreen()
        {
            if (Application.isEditor) return;
            int sw = Display.main.systemWidth, sh = Display.main.systemHeight;
            if (PlayerPrefs.GetInt("orbit.screen", 0) == 0) { Screen.SetResolution(sw, sh, FullScreenMode.FullScreenWindow); return; }
            var s = WinSize(PlayerPrefs.GetInt("orbit.winRatio", 0), PlayerPrefs.GetInt("orbit.win", 1), sw, sh);
            Screen.SetResolution(s.x, s.y, FullScreenMode.Windowed);
        }
        void SaveSettings()
        {
            PlayerPrefs.SetInt("orbit.flightLighting", flightLighting);
            PlayerPrefs.SetInt("orbit.deckLighting", deckLighting);
            PlayerPrefs.SetFloat("orbit.vol", vol); PlayerPrefs.SetFloat("orbit.sfx", sfxVol); PlayerPrefs.SetFloat("orbit.bgm", OrbitMusic.Vol);
            PlayerPrefs.SetInt("orbit.shake", shakeLv); PlayerPrefs.SetInt("orbit.flash", flashLv); PlayerPrefs.SetInt("orbit.persp", perspLv); PlayerPrefs.SetInt("orbit.manual", manualFire ? 1 : 0); PlayerPrefs.Save();
            ApplySettings();
        }
        bool SettingsOnDeck=>flow==2&&sim.R.over&&!sim.M.won&&!sim.S.dead&&!lobby&&!CastOn&&sim.S.main>=0;
        Rect SettingsButtonRect()
        {
            if(SettingsOnDeck)return Loc.En ? DeckSlot(846,2,96,22) : DeckSlot(856,2,86,22);
            if(!sim.R.over&&!BossArrivalActive)return new Rect(vw-65,6,57,44);
            if(flow==1&&sim.R.over&&!sim.S.dead)return new Rect(vw-83,22,76,31);
            float sw = Mathf.Max(50, center.CalcSize(new GUIContent("<size=12>" + Loc.T("설정") + "</size>")).x + 12);   // 🌐 영어 Settings 는 넓다
            float sx = vw - 8 - sw; if (flow == 3 && sim.R.over && monTex != null) sx = Mathf.Min(vw - 2 - sw, Mathf.Max(sx, MonRight + 3));   // 🖥 11-25 정비고 모니터 테 오른쪽 위와 겹치지 않게 테 바깥으로
            var r = new Rect(sx, 8, sw, 22);
            // Reserve a separate header slot beside Close, including narrow 4:3 screens.
            if(flow==3&&sim.R.over&&sim.S.main>=0&&!sim.M.won)
            {
                sw = Mathf.Max(sw, Loc.En ? 76 : 58);
                r=new Rect(MonRight-8-89-sw,21,sw,31);
            }
            return r;
        }

        internal bool FlightSettingsAt(Vector2 screen)
        {
            if(sim.R.over||scale<=0)return false;
            return SettingsButtonRect().Contains(new Vector2(screen.x/scale,(Screen.height-screen.y)/scale-oy));
        }

        void VolumeButton()
        {
            if (vol < 0) LoadSettings();
            if (lobby) { if (settingsOpen) SettingsWin(); return; }
            var r = SettingsButtonRect();
            bool flying=!sim.R.over&&!BossArrivalActive;
            bool consolePage=sim.R.over&&!sim.M.won&&!sim.S.dead&&(flow==1||flow==3);
            if(SettingsOnDeck||flying||consolePage){
                EnsureDeckGlyphs();
                if(DeckKey(r,flying?"":Loc.T("설정"),flying||SettingsOnDeck?deckCog:null,settingsOpen)){
                    settingsOpen=!settingsOpen;
                    OrbitSfx.Play("tick",.8f);
                }
                if(settingsOpen)SettingsWin();
                return;
            }
            bool ov = r.Contains(Event.current.mousePosition);
            GUI.color = settingsOpen || ov ? new Color(0.24f, 0.19f, 0.08f, 0.95f) : new Color(0.08f, 0.1f, 0.13f, 0.85f); GUI.DrawTexture(r, white);
            Frame(r, settingsOpen ? SweepGame.Amber : new Color(0.3f, 0.34f, 0.42f), 1); GUI.color = Color.white;
            Lbl(r, "<size=12><color=" + (settingsOpen ? "#ffdf95" : "#c8d0dc") + Loc.T(">설정</color></size>"), center);
            if (Bt(r, GUIContent.none, GUIStyle.none)) { settingsOpen = !settingsOpen; OrbitSfx.Play("tick", 0.8f); }
            if (settingsOpen) SettingsWin();
        }
        public void TestSettings() => settingsOpen = true;   // 에디터 캡처용
        int roomGo; float roomGoAt;                                         // 🧭 새 방을 사면 그 방으로 (0.5초 뒤)
        void RoomGoTick() { if (roomGoAt > 0 && Time.unscaledTime >= roomGoAt) { roomGoAt = 0; if (sim.R.over) GoFlow(roomGo); } }
        void SettingsWin()
        {
            var previous = GUI.matrix;
            GUI.matrix = ReadableModalMatrix(540);
            try { SettingsContents(); }
            finally { GUI.matrix = previous; }
        }
        void SettingsContents()
        {
            GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); GUI.color = Color.white;
            var w = new Rect(vw / 2 - 250, 20, 500, 560);                      // 09-29 창 비율 줄이 늘어 키웠다
            GUI.color = new Color(0.043f, 0.063f, 0.09f, 0.98f); GUI.DrawTexture(w, white); Frame(w, SweepGame.Amber, 2); GUI.color = Color.white;
            Lbl(new Rect(w.x + 22, w.y + 14, 200, 30), Loc.T("<size=20><b><color=#ffdf95>설정</color></b></size>"), label);
            if (Bt(new Rect(w.xMax - 104, w.y + 14, 88, 26), Loc.T("<size=12>닫기 Esc</size>"), btn)) settingsOpen = false;
            if ((lobby || sim.M.won) && HasProgress &&
                Bt(new Rect(w.xMax-252,w.y+14,136,26),UiText("<size=12><color=#ffb494>기록 초기화</color></size>","<size=12><color=#ffb494>Reset save</color></size>"),btnOff))
            {
                settingsOpen=false;
                wipeAsk=true;
                OrbitSfx.Play("tick",.6f);
            }
            if (!lobby && sim.CanExitEndless &&
                DeckKey(new Rect(w.xMax-282,w.y+11,166,32),ExitEndlessLabel,deckStop))
                AskExitEndless();
            string detail=null;
            float y = w.y + 54;
            void Divider()
            {
                CastBox(new Rect(w.x+22,y,456,1),new Color(.18f,.26f,.36f));
                y+=8;
            }
            bool changed = false;
            void Slider(string name, ref float v)
            {
                Lbl(new Rect(w.x + 24, y, 140, 24), "<size=14>" + name + "</size>", label);
                var sr = new Rect(w.x + 170, y + 9, 230, 8);
                GUI.DrawTexture(sr, texBar); GUI.color = SweepGame.Amber; GUI.DrawTexture(new Rect(sr.x, sr.y, sr.width * v, sr.height), white);
                GUI.color = new Color(1f, 0.87f, 0.58f); GUI.DrawTexture(new Rect(sr.x + sr.width * v - 6, sr.y - 4, 12, 16), white); GUI.color = Color.white;
                Lbl(new Rect(sr.xMax + 10, y, 60, 24), "<size=13>" + Mathf.RoundToInt(v * 100) + "%</size>", label);
                var hit = new Rect(sr.x - 8, y, sr.width + 16, 26); var e = Event.current;
                if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0 && hit.Contains(e.mousePosition)) { v = Mathf.Clamp01((e.mousePosition.x - sr.x) / sr.width); v = Mathf.Round(v * 20) / 20f; changed = true; e.Use(); }
                y += 33;
            }
            int Pick(string name, int cur, string[] opts,string tip=null)
            {
                Lbl(new Rect(w.x + 24, y, 140, 24), "<size=14>" + name + "</size>", label);
                float bw = Mathf.Min(80, (w.width - 190) / opts.Length - 4);   // 단추가 넷이어도 창 안에
                for (int k = 0; k < opts.Length; k++)
                {
                    var key = new Rect(w.x+170+k*(bw+4),y,bw,26);
                    if (Bt(key,Fit(k==cur?"<color=#ffdf95><b>"+opts[k]+"</b></color>":"<color=#dbe5f2>"+opts[k]+"</color>",13,bw-7,btn,10),btn))
                    {
                        cur=k; changed=true; OrbitSfx.Play("tick",.6f);
                    }
                    if(k==cur) CastBox(new Rect(key.x+3,key.yMax-3,key.width-6,2),TrinketGold);
                }
                if(tip!=null && new Rect(w.x+16,y,w.width-32,28).Contains(Event.current.mousePosition))detail=tip;
                y+=33; return cur;
            }
            Slider(Loc.T("전체 소리"), ref vol);
            Slider(Loc.T("효과음"), ref sfxVol);
            Slider(Loc.T("배경음"), ref OrbitMusic.Vol);
            Divider();
            {   // 🌐 언어 — 09-28부터 고르면 바로 바뀐다 (Loc.SetLang 이 표의 글자를 갈아 끼운다)
                int sl = Loc.En ? 1 : 0, nl = Pick("언어 · Language", sl, new[] { "한국어", "English" });
                if (nl != sl) { LocBoot.Apply(nl); OrbitSfx.Play("tick", 0.6f); }
            }
            shakeLv = Pick(Loc.T("화면 흔들림"), shakeLv, new[] { Loc.T("켬"), Loc.T("줄임"), Loc.T("끔") },UiText("조종석 기울기, 키링 흔들림과 피격 진동을 조절합니다.","Cabin tilt, swaying charms and impact shake."));
            flashLv = Pick(Loc.T("번쩍임"), flashLv, new[] { Loc.T("켬"), Loc.T("줄임") },UiText("피격과 연쇄가 터질 때 빛의 세기를 줄입니다.","Reduces bright flashes from hits and chains."));
            perspLv = Pick(Loc.T("원근감"), perspLv, new[] { Loc.T("끔"), Loc.T("켬") },UiText("가까운 파편과 멀리 있는 별의 속도 차이를 표현합니다.","Nearby debris passes faster than distant stars."));
            deckLighting = Pick(UiText("계기판 조명", "Panel lights"), deckLighting, new[] { Loc.T("끔"), Loc.T("켬") },UiText("조종석에 비치는 행성 빛과 계기판의 반사광입니다.","Planet light and reflections on the dashboard."));
            flightLighting = Pick(UiText("전투 연출", "Combat FX"), flightLighting, new[] { UiText("기본","Classic"), UiText("강화","Enhanced") },UiText("무기와 잔해에 비치는 빛의 표현을 바꿉니다.","Changes weapon lighting on nearby debris."));
            int chatMode = ChatMode;
            int selectedChat = Pick(Loc.T("시청자 채팅"), chatMode, new[] {
                Loc.T("끔"), UiText("전체","Full"), UiText("핵심만","Key only") });
            if (selectedChat != chatMode)
            {
                PlayerPrefs.SetInt("orbit.chat", selectedChat);
                PlayerPrefs.Save();
                ClearConversation();
                chatWasOff = true;
            }
            Divider();
            int fs = PlayerPrefs.GetInt("orbit.screen", 0);
            int nf = Pick(Loc.T("화면"), fs, new[] { Loc.T("전체 화면"), Loc.T("창") });
            if (nf != fs) { PlayerPrefs.SetInt("orbit.screen", nf); PlayerPrefs.Save(); ApplyScreen(); }
            if (nf == 1)
            {   // 🖥 창 비율 · 크기 (09-27 창 크기 · 09-29 비율)
                int wr = PlayerPrefs.GetInt("orbit.winRatio", 0);
                int nr = Pick(Loc.T("창 비율"), wr, WinRatioName);
                if (nr != wr) { PlayerPrefs.SetInt("orbit.winRatio", nr); PlayerPrefs.Save(); ApplyScreen(); }
                int ws = PlayerPrefs.GetInt("orbit.win", 1);
                string[] sizes = new string[3];
                for (int k = 0; k < 3; k++) { var s = WinSize(nr, k, 99999, 99999); sizes[k] = s.x + "×" + s.y; }   // 이름에 실제 크기
                int nw = Pick(Loc.T("창 크기"), ws, sizes);
                if (nw != ws) { PlayerPrefs.SetInt("orbit.win", nw); PlayerPrefs.Save(); ApplyScreen(); }
            }
            float helpWidth=!lobby && sim.R.over ? 327 : 451;
            string help=detail ?? UiText("자동 저장  ·  M 음소거  ·  Esc 닫기","Auto-save  ·  M mute  ·  Esc close");
            ReportText(new Rect(w.x+22,w.yMax-35,helpWidth,24),help,13,detail==null?"b0c7df":"8fead8");
            if (!lobby && sim.R.over && Bt(new Rect(w.xMax - 134, w.yMax - 36, 118, 26), Loc.T("<size=12>로비로 나가기</size>"), btnOff)) { game.Save(); settingsOpen = false; lobby = true; lobbyT = 0; }
            if (changed) SaveSettings();
        }

    }
}
