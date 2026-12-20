using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 📰 궤도일보 · 신문 · 크레딧 · 엔딩 (09-28 나눔)
    public partial class SweepHud
    {
        // ───────────────────────────────── 궤도일보 (§11)

        void Ticker()
        {
            string line;
            bool breaking = breakingT > 0 && breakingHead != null;
            if (breaking) line = breakingHead;
            else
            {
                var heads = new List<string>();
                for (int i = sim.M.news.Count - 1; i >= 0 && heads.Count < 3; i--) heads.Add(Loc.T(sim.M.news[i].head));
                int k = tickI % (heads.Count + 2);
                line = k < heads.Count ? heads[k] : SweepSim.World[(tickI * 7) % SweepSim.World.Length];
            }
            float y = RefH - 22;
            float x = sim.R.over ? ox + 14 : 14;
            if (breaking) { string bk = Loc.T("<color=#ffffff>속보</color>"); float bw = Mathf.Max(34, center.CalcSize(new GUIContent(bk)).x + 8); GUI.DrawTexture(new Rect(x, y + 2, bw, 15), texRed); Lbl(new Rect(x, y, bw, 18), bk, center); x += bw + 6; }   // 🌐 영어 Breaking 은 딱지보다 넓다
            Lbl(new Rect(x, y, 700, 18), Loc.T("궤도일보 · ") + line, dim);
        }

        void News()
        {
            var M = sim.M;
            GUI.DrawTexture(new Rect(0, 0, vw, RefH), texDim);
            var box = new Rect(ox + 40, 30, 880, 520);
            GUI.DrawTexture(box, texCard);
            // 목록
            var lr = new Rect(box.x + 10, box.y + 34, 300, box.height - 70);
            Lbl(new Rect(box.x + 12, box.y + 8, 300, 20), Loc.T("궤도일보 — 기사 목록"), label);
            int total = M.news.Count;
            newsScroll = GUI.BeginScrollView(lr, newsScroll, new Rect(0, 0, 280, total * 40));
            for (int j = 0; j < total; j++)
            {
                int i = total - 1 - j; var it = M.news[i];
                string kind = it.kind == "scoop" ? Loc.T("<color=#ff6b5a>특종</color>") : it.kind == "world" ? Loc.T("<color=#8a93a3>세상</color>") : it.kind == "extra" ? Loc.T("<color=#ffdf95>호외</color>") : Loc.T("<color=#f2c14e>우리</color>");
                if (Bt(new Rect(0, j * 40, 280, 36), (it.read ? "   " : "<color=#ff6b5a>●</color> ") + kind + "  <size=12>" + Clip(Loc.T(it.head), Loc.En ? 16 : 20) + "</size>", i == newsSel ? btn : btnOff)) { newsSel = i; it.read = true; }
            }
            GUI.EndScrollView();
            int scoops = 0; foreach (var it in M.news) if (it.kind == "scoop") scoops++;
            Lbl(new Rect(box.x + 12, box.yMax - 30, 300, 18), Loc.T("모은 기사 ") + total + Loc.T(" · 특종 ") + scoops + Loc.T(" / 6 · 기록 보관"), small);
            // 전문
            if (newsSel < 0 && total > 0) { newsSel = total - 1; M.news[newsSel].read = true; }
            var pr = new Rect(box.x + 322, box.y + 10, box.width - 332, box.height - 20);
            GUI.DrawTexture(pr, texPaper);
            if (newsSel >= 0 && newsSel < total)
            {
                var it = M.news[newsSel];
                float x = pr.x + 22, w = pr.width - 44, y = pr.y + 16;
                paperHead.fontSize = 26; Lbl(new Rect(x, y - 3, 240, 36), Loc.T("궤도일보"), paperHead);
                paperSmall.alignment = TextAnchor.UpperRight; Lbl(new Rect(x, y + 8, w, 18), Loc.T("출동 ") + it.run + Loc.T("일째 · ") + it.company + Loc.T("대 시절"), paperSmall); paperSmall.alignment = TextAnchor.UpperLeft;
                y += 36; GUI.DrawTexture(new Rect(x, y, w, 3), texInk); y += 12;
                string kn = it.kind == "scoop" ? Loc.T("특종") : it.kind == "world" ? Loc.T("세상 소식") : it.kind == "extra" ? Loc.T("호외") : Loc.T("우리 소식");
                GUI.color = it.kind == "scoop" ? new Color(0.75f, 0.22f, 0.17f) : it.kind == "world" ? new Color(0.42f, 0.39f, 0.34f) : new Color(0.72f, 0.53f, 0.04f);
                GUI.DrawTexture(new Rect(x, y, 70, 18), white); GUI.color = Color.white;
                Lbl(new Rect(x, y, 70, 18), "<color=#ffffff>" + kn + "</color>", center); y += 26;
                paperHead.fontSize = 22; float hh = paperHead.CalcHeight(new GUIContent(Loc.T(it.head)), w);
                Lbl(new Rect(x, y, w, hh), Loc.T(it.head), paperHead); y += hh + 14;
                float bh = paperBody.CalcHeight(new GUIContent(Loc.T(it.body)), w);
                Lbl(new Rect(x, y, w, bh), Loc.T(it.body), paperBody); y += bh + 16;
                Lbl(new Rect(x, y, w, 16), Loc.T("— 궤도일보 궤도부"), paperSmall);
            }
            if (DiaryAvailable && Bt(new Rect(box.xMax-274,box.y+6,154,24),UiText("서 PD의 일기","Seo’s diary"),btnOff)) OpenDiary();
            if (Bt(new Rect(box.xMax - 110, box.y + 6, 100, 24), Loc.T("닫기 (Esc)"), btn)) newsOpen = false;
        }

        // ───────────────────────────────── 엔딩 — 마지막 호외 → 결과판 (§9-5)

        // 🎬 엔딩 크레딧 — 지구 둘레 쓰레기 0, 천천히 올라가는 글 (09-24 사장님 20번 · 시안). 누르거나 Space = 빨리
        float creditT;
        public void TestEnd(int st) { endStage = st; creditT = st == 2 ? 3 : 0; }   // 에디터 시험용
        void Credits()
        {
            var M = sim.M;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            bool fast = !ModalUp && ((kb != null && kb.spaceKey.isPressed) || (UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.isPressed));
            creditT += UiDt * (fast ? 6 : 1);
            GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); GUI.color = Color.white;
            double minutes = 0; foreach (var h in M.history) minutes += h.minutes;
            string[,] rows =
            {
                { "", Loc.T("<size=34><b><color=#ffdf95>궤도 청소부</color></b></size>") },
                { "", Loc.T("<color=#c8d0dc>오늘도 궤도는 깨끗합니다</color>") },
                { Loc.T("만든 사람"), Loc.T("사장님") },
                { Loc.T("함께 만든"), "Claude" },
                { Loc.T("도트"), "PixelLab" },
                { Loc.T("글꼴"), Loc.T("갈무리 (Galmuri)") },
                { Loc.T("엔진"), "Unity" },
                { Loc.T("먼저 해 본 친구들"), Loc.T("고마워") },
                { Loc.T("기록"), Mathf.RoundToInt((float)minutes) + Loc.T("분 · 청소부 #") + M.clone + " · " + UiText("최고 연쇄", "Best chain") + " " + M.bestChain },
            };
            float y = RefH + 20 - creditT * 42;
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                if (rows[i, 0].Length > 0) { Lbl(new Rect(0, y, vw, 18), "<size=11><color=#8a93a3>" + rows[i, 0] + "</color></size>", center); y += 20; }
                Lbl(new Rect(0, y, vw, 40), "<size=20><b>" + rows[i, 1] + "</b></size>", center); y += 70;
            }
            Lbl(new Rect(vw - 320, RefH - 30, 222, 20), Loc.T("<size=11><color=#5f6878>누르고 있으면 빨리</color></size>"), cost);
            if (Bt(new Rect(vw - 90, RefH - 34, 80, 24), Loc.T("<size=11>넘기기</size>"), btnOff) || y < -40) endStage = 1;
        }

        void Ending()
        {
            var M = sim.M;
            GUI.DrawTexture(new Rect(0, 0, vw, RefH), texDim);
            if (EndingNew()) return;
            if (endStage == 2) { Credits(); return; }
            float x = Mathf.Round(vw/2)-388;
            float reveal = endStage == 3 && !reduceMotion ? Mathf.SmoothStep(0,1,(Time.unscaledTime-endAt)/.48f) : 1;
            if (reveal < .72f && (Event.current.isMouse || Event.current.isKey)) { Event.current.Use(); return; }

            var prev = GUI.matrix;
            GUI.matrix = ReadableModalMatrix(864);
            try
            {
                ReportText(new Rect(x,11,776,56),Loc.T("궤도 청소 완료"),37,"ffda87",center);
                ReportText(new Rect(x,69,776,26),Loc.T("청소부 #")+M.clone+"   ·   "+UiText("송출 종료","Off air"),16,"9dd5d8",center);
                ReportCard(new Rect(x,108,350,260),CastGold);
                ReportCard(new Rect(x+366,108,410,260),CloneTeal);
                ReportText(new Rect(x+22,127,300,26),UiText("방송 기록","Broadcast record"),17,"ffda87");
                ReportText(new Rect(x+388,127,362,26),UiText("청소부 기록","Sweeper log"),17,"93e8d4");
                int minutes = Mathf.RoundToInt((float)(M.playSeconds/60));
                void Stat(int i,string name,string value)
                {
                    float y = 176+i*34;
                    ReportText(new Rect(x+22,y,180,24),name,14,"a3b8cb");
                    ReportText(new Rect(x+205,y,120,24),value,15,"f0f6fc",cost);
                }
                Stat(0,UiText("걸린 시간","Total time"),minutes+UiText("분"," min"));
                Stat(1,UiText("출동","Runs"),M.totalRuns.ToString("N0"));
                Stat(2,UiText("부순 잔해","Debris cleared"),KNum.Fmt(M.broken));
                Stat(3,UiText("최대 연쇄 · 압축","Best chain · pack"),M.bestChain+" · "+M.bestPack);
                Stat(4,UiText("기사 · 특종","Stories · scoops"),M.news.Count+" · "+M.scoops+" / 6");
                int first = Mathf.Max(0,M.history.Count-8);
                for (int i=first;i<M.history.Count;i++)
                {
                    var h = M.history[i];
                    string stage = h.won ? Loc.T("완주") : ReachedOrbit(h.reached);
                    string stats = UiText("출동 "+h.runs+"회",h.runs+" runs")+"   ·   "+
                        Mathf.RoundToInt((float)h.minutes)+UiText("분"," min");
                    string ink = h.won ? "ffda87" : "c9d9e9";
                    float y = 168+(i-first)*23;
                    ReportText(new Rect(x+388,y,54,22),"#"+h.company,14,ink);
                    ReportText(new Rect(x+445,y,164,22),stage,14,ink);
                    ReportText(new Rect(x+610,y,143,22),stats,13,ink,cost);
                }
                TapeSettlement(new Rect(x,380,776,74));
                ReportText(new Rect(x,462,776,26),UiText("다음 시즌은 지구에서 새 함선으로 시작합니다. 방송 기록은 남습니다.","Next season starts on Earth with a fresh ship. Broadcast records carry over."),16,"afc6da",center);
                if (DiaryAvailable && ReportButton(new Rect(x,499,218,46),UiText("서 PD의 일기","Seo’s diary"),false)) OpenDiary();
                if (ReportButton(new Rect(x+230,499,256,46),UiText("무한 궤도 · 뫼비우스 ▸","Endless · Möbius ▸"),false))
                {
                    sim.EnterEndless(); game.Save(); flow = 2; lobby = false;
                    OrbitSfx.Play("launch",.8f);
                }
                if (ReportButton(new Rect(x+498,499,278,46),UiText("다음 시즌 출근","Start next season"),true))
                    StartNextShift();
                var erase = new Rect(x+288,557,200,29);
                ReportText(erase,UiText("기록까지 모두 지우기","Erase all save data"),12,
                    erase.Contains(Event.current.mousePosition) ? "ff9a8e" : "99a8bb",center);
                if (Bt(erase,GUIContent.none,GUIStyle.none)) { wipeAsk = true; OrbitSfx.Play("tick",.6f); }
            }
            finally { GUI.matrix = prev; }
            FadeBroadcast(1-reveal);
        }

        void StartNextShift()
        {
            if (!sim.M.won) return;
            sim.M.cleanReady = false; sim.M.endless = false;
            sim.NextClone();
            sim.M.won = false;
            endStage = 0; ClearRadio(); ClearConversation();
            lobby = false; flow = 2; castPick = -1;
            castPhase = -1;
            game.Save();
        }
    }
}
