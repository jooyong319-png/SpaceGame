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

        // Headlines are drawn on every IMGUI pass. Only the read flag changes after publication.
        readonly Dictionary<NewsItem,(string head,string body)> archiveText = new();
        SweepMeta archiveOwner;
        bool archiveEnglish;
        (string head,string body) ArchiveCopy(NewsItem item)
        {
            if (archiveOwner != sim.M || archiveEnglish != Loc.En)
            {
                archiveText.Clear();
                archiveOwner = sim.M;
                archiveEnglish = Loc.En;
            }
            if (!archiveText.TryGetValue(item, out var text))
                archiveText[item] = text = SweepSim.NewsCopy(item);
            return text;
        }

        void Ticker()
        {
            string line;
            bool breaking = breakingT > 0 && breakingHead != null;
            if (breaking) line = breakingHead;
            else
            {
                var heads = new List<string>();
                for (int i = sim.M.news.Count - 1; i >= 0 && heads.Count < 3; i--) heads.Add(ArchiveCopy(sim.M.news[i]).head);
                int k = tickI % (heads.Count + 2);
                line = k < heads.Count ? heads[k] : SweepSim.World[(tickI * 7) % SweepSim.World.Length];
            }
            float y = RefH - 22;
            float x = sim.R.over ? ox + 14 : 14;
            if (breaking) { string bk = Loc.T("<color=#ffffff>속보</color>"); float bw = Mathf.Max(34, center.CalcSize(new GUIContent(bk)).x + 8); GUI.DrawTexture(new Rect(x, y + 2, bw, 15), texRed); Lbl(new Rect(x, y, bw, 18), bk, center); x += bw + 6; }   // 🌐 영어 Breaking 은 딱지보다 넓다
            Lbl(new Rect(x, y, 700, 18), Loc.T("궤도일보 · ") + line, dim);
        }

        GUIStyle headlineStyle;

        // Measure the full, localized headline. Long headlines get another row.
        void News()
        {
            var items = sim.M.news;
            int total = items.Count;
            if (newsSel < 0 || newsSel >= total)
            {
                newsSel = total - 1;
                newsScroll = Vector2.zero;
                if (newsSel >= 0) items[newsSel].read = true;
            }
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0, 0, vw, RefH), texDim);
            var box = new Rect(ox + 40, 30, 880, 540);
            ReportCard(box, CloneTeal);
            ReportText(new Rect(box.x+16,box.y+10,327,28), Loc.T("궤도일보 — 기사 목록"), 17, "d7e9f5");
            if (DiaryAvailable && ReportButton(new Rect(box.xMax-279,box.y+8,143,32),UiText("서 PD의 일기","Seo’s diary"),false)) OpenDiary();
            if (ReportButton(new Rect(box.xMax-126,box.y+8,114,32),UiText("닫기  Esc","Close  Esc"),false)) newsOpen = false;

            var list = new Rect(box.x+12,box.y+48,310,box.height-92);
            const float rowW=288, titleW=211;
            headlineStyle ??= new GUIStyle(label) { fontSize=13, wordWrap=true, richText=false, alignment=TextAnchor.MiddleLeft };
            float RowHeight(string title) => Mathf.Max(52, Mathf.Ceil(headlineStyle.CalcHeight(new GUIContent(title),titleW))+16);
            float height=0, targetY=0;
            int scoops=0, unread=0, target=-1;
            for(int i=total-1;i>=0;i--)
            {
                var item=items[i];
                if(!item.read)
                {
                    unread++;
                    if(target<0){ target=i; targetY=height; }
                }
                height+=RowHeight(ArchiveCopy(item).head)+4;
                if(item.kind=="scoop")scoops++;
            }
            if(target>=0 && ReportButton(new Rect(box.x+353,box.y+8,229,32),
                UiText($"다음 미확인 기사 · {unread}",$"Next unread · {unread}"),false))
            {
                newsSel=target; items[target].read=true;
                newsScroll.y=Mathf.Clamp(targetY,0,Mathf.Max(0,height-list.height));
                OrbitSfx.Play("tick",.5f);
            }
            newsScroll=GUI.BeginScrollView(list, newsScroll, new Rect(0,0,rowW,height));
            float top=0;
            for (int i=total-1;i>=0;i--)
            {
                var item=items[i];
                string headline=ArchiveCopy(item).head;
                var row=new Rect(0,top,rowW,RowHeight(headline));
                top=row.yMax+4;
                // Keep the full headline and click area together at both scroll edges.
                if(row.yMin<newsScroll.y || row.yMax>newsScroll.y+list.height) continue;
                bool chosen=i==newsSel, hover=row.Contains(Event.current.mousePosition);
                string kind=item.kind switch {
                    "scoop"=>UiText("특종","Scoop"), "world"=>UiText("세상","World"),
                    "extra"=>UiText("호외","Extra"), _=>UiText("우리","Crew")
                };
                CastBox(row,chosen?new Color(.085f,.235f,.28f):hover?new Color(.11f,.18f,.24f):new Color(.063f,.104f,.157f));
                if (chosen) CastBox(new Rect(0,row.y,3,row.height), CloneTeal);
                if (!item.read) CastBox(new Rect(8,row.center.y-2,4,4), CastGold);
                ReportText(new Rect(15,row.y,48,row.height),kind,12,item.kind=="scoop"?"ff958c":item.kind=="world"?"92c9ed":"ffcf76",center);
                headlineStyle.normal.textColor=chosen?Color.white:new Color(.8f,.88f,.95f);
                Lbl(new Rect(68,row.y+4,titleW,row.height-8),headline,headlineStyle);
                if(Bt(row,GUIContent.none,GUIStyle.none)) { newsSel=i; item.read=true; }
            }
            GUI.EndScrollView();
            string count=UiText($"기사 {total}건   ·   특종 {scoops} / 6",$"{total} {(total==1?"article":"articles")}   ·   Scoops {scoops} / 6");
            ReportText(new Rect(box.x+18,box.yMax-39,300,26),count,13,"a7c9e3");

            var page = new Rect(box.x+327,box.y+48,box.width-340,box.height-62);
            GUI.DrawTexture(page,texPaper);
            if (newsSel<0) {
                ReportText(page,UiText("아직 도착한 기사가 없습니다.","No articles yet."),16,"46505b",center);
                return;
            }
            var it=items[newsSel];
            float x=page.x+22, w=page.width-44, y=page.y+16;
            paperHead.fontSize=26;
            Lbl(new Rect(x,y-3,240,36),Loc.T("궤도일보"),paperHead);
            string date=UiText($"청소부 #{it.company}  ·  출동 {it.run}일째",$"Sweeper #{it.company}  ·  Day {it.run}");
            ReportText(new Rect(x+239,y+5,w-239,22),date,13,"4b5055",cost);
            y+=36;
            GUI.DrawTexture(new Rect(x,y,w,3),texInk);
            y+=16;
            string section=it.kind=="scoop"?Loc.T("특종"):it.kind=="world"?Loc.T("세상 소식"):it.kind=="extra"?Loc.T("호외"):Loc.T("우리 소식");
            float badge=Mathf.Ceil(center.CalcSize(new GUIContent(section)).x)+24;
            var ribbon=new Rect(x,y,badge,24);
            CastBox(ribbon,it.kind=="scoop"?new Color(.69f,.16f,.13f):it.kind=="world"?new Color(.27f,.36f,.44f):new Color(.55f,.35f,.04f));
            Lbl(ribbon,"<color=#ffffff>"+section+"</color>",center);
            y+=34;
            var (title,article)=ArchiveCopy(it);
            paperHead.fontSize=22;
            float hh=Mathf.Ceil(paperHead.CalcHeight(new GUIContent(title),w));
            Lbl(new Rect(x,y,w,hh),title,paperHead); y+=hh+14;
            float bh=Mathf.Ceil(paperBody.CalcHeight(new GUIContent(article),w));
            Lbl(new Rect(x,y,w,bh),article,paperBody); y+=bh+16;
            Lbl(new Rect(x,y,w,22),Loc.T("— 궤도일보 궤도부"),paperSmall);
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
                Stat(3,UiText("최대 연쇄 · 압축","Best chain · most pulled in"),M.bestChain+" · "+M.bestPack);
                Stat(4,UiText("기사 · 특종","Stories · scoops"),M.news.Count+" · "+M.scoops+" / 6");
                int first = Mathf.Max(0,M.history.Count-8);
                for (int i=first;i<M.history.Count;i++)
                {
                    var h = M.history[i];
                    string stage = h.won ? Loc.T("완주") : ReachedOrbit(h.reached);
                    string stats = UiText("출동 "+h.runs+"회",h.runs==1 ? "1 run" : h.runs+" runs")+"   ·   "+
                        Mathf.RoundToInt((float)h.minutes)+UiText("분"," min");
                    string ink = h.won ? "ffda87" : "c9d9e9";
                    float y = 168+(i-first)*23;
                    ReportText(new Rect(x+388,y,54,22),"#"+h.company,14,ink);
                    ReportText(new Rect(x+445,y,164,22),stage,14,ink);
                    ReportText(new Rect(x+610,y,143,22),stats,13,ink,cost);
                }
                TapeSettlement(new Rect(x,380,776,74));
                bool endlessHover=new Rect(x+230,499,256,46).Contains(Event.current.mousePosition);
                bool seasonHover=new Rect(x+498,499,278,46).Contains(Event.current.mousePosition);
                string hint=endlessHover?UiText("현재 함선과 강화, 장식을 그대로 가지고 뫼비우스 1층부터 출동합니다.","Keep your ship, upgrades and decor. Start on floor 1 of Möbius.") :
                    seasonHover?UiText("지구에서 함선을 다시 고릅니다. 강화와 자금은 초기화되고 장식과 기록은 남습니다.","Choose a ship on Earth. Credits and upgrades reset. Decor and records stay.") :
                    UiText("무한 궤도는 지금 함선으로, 다음 시즌은 지구에서 새 함선으로 시작합니다.","Keep your ship in Endless or start a new season on Earth.");
                ReportText(new Rect(x,462,776,26),hint,16,endlessHover?"80f3d0":seasonHover?"ffda87":"afc6da",center);
                if (DiaryAvailable && ReportButton(new Rect(x,499,218,46),UiText("서 PD의 일기","Seo’s diary"),false)) OpenDiary();
                if (ReportButton(new Rect(x+230,499,256,46),UiText("무한 궤도 · 뫼비우스 ▸","Endless · Möbius ▸"),false))
                {
                    sim.EnterEndless(); game.Save(); flow = 2; lobby = false;
                    OrbitSfx.Play("launch",.8f);
                }
                if (ReportButton(new Rect(x+498,499,278,46),UiText("다음 시즌 출근","Start next season"),true))
                    StartNextShift();
                ReportText(new Rect(x+170,557,436,26),UiText("두 선택 모두 장식과 방송 기록은 유지됩니다.","Both choices keep your decor and broadcast history."),13,"9ab6cd",center);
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
