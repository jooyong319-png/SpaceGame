using System;
using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🎓 11-04 사장님 「증권은 모르는 사람이 쓰면 뭔지 모르겠다 하더라」 → 방에 처음 들어가면 직접 만져 보며 배우는 단계형 튜토리얼
    // 시안 https://claude.ai/artifact/GsdDa5aJ5JbxaXkuTWpdjd · 강조 구역 밖은 어둡게 가리고 클릭 · 키를 막는다 · 「눌러 보세요」 단계는 그 조작을 해야 넘어간다
    // 강조 구역은 각 방이 그린 실제 사각형(tut* 필드)을 받아 쓴다 — 좌표를 따로 적지 않는다
    public partial class SweepHud
    {
        class TutStep { public string who; public Func<string> text; public Func<Rect> hole, hole2; public Func<bool> done, actIf; public Action enter; }
        string tutId; int tutStep; List<TutStep> tutSteps; Rect tutHoleNow, tutHole2Now, tutBoxNow; bool tutHeld; EventType tutHeldType;
        Rect tutTop, tutList, tutNews, tutChart, tutOrder, tutHold, tutFrozen, tutBayPanel, tutBayInfo, tutTile; int tutTileK = -1;
        int tutSel0; double tutShares0, tutLv0;
        public bool TutOn => tutId != null;

        Rect TabRect(bool right) { float w = 42, x = right ? Mathf.Min(vw - w, ox + 960 + 4) : Mathf.Max(0, ox - w - 4); return new Rect(x, 170, w, 260); }
        double SharesSum() { double s = 0; if (sim.Mk != null) foreach (var st in sim.Mk.M.st) s += st.shares; return s; }
        double LvSum() { double s = 0; foreach (var l in sim.S.lv) s += l; return s; }

        void TutStart(string id)
        {
            tutId = id; tutStep = 0; tutSteps = new List<TutStep>();
            if (id == "stock")
            {
                tutSteps.Add(new TutStep { who = "han", hole = () => tutHold, text = () => SharesSum() > 0 ? Loc.T("대표님 사은품 주식이 여기 있어요. *평가금액*이 지금 팔면 받는 돈이에요.") : Loc.T("산 주식은 여기 쌓여요. *평가금액*이 지금 팔면 받는 돈이에요.") });
                tutSteps.Add(new TutStep { who = "han", hole = () => tutList, text = () => Loc.T("종목 하나를 *눌러 보세요*. 가운데에 그 종목 시세가 떠요."),
                    enter = () => tutSel0 = sim.Mk.M.sel, done = () => sim.Mk.M.sel != tutSel0 });
                tutSteps.Add(new TutStep { who = "han", hole = () => tutChart, hole2 = () => tutFrozen, text = () => Loc.T("시세는 *대표님이 출동해 있을 때만* 움직여요. 지금은 오른쪽 위처럼 멈춰 있어요.") });
                tutSteps.Add(new TutStep { who = "han", hole = () => tutNews, text = () => Loc.T("*▲ 속보*가 붙은 종목이 올라요. 대표님이 목성을 많이 치우면 *목성 선박*이 오르는 식이에요.") });
                tutSteps.Add(new TutStep { who = "han", hole = () => tutOrder,
                    text = () => sim.S.cash >= 1 ? Loc.T("*25%*를 누르고 *[매수]*. 가진 돈의 4분의 1로 사는 거예요.") : Loc.T("돈이 없으면 *[매도]*로 사은품 주식을 조금 팔아 보세요. 그게 돈이 돼요."),
                    enter = () => { ordSide = sim.S.cash >= 1 ? 0 : 1; ordFrac = 0.25f; tutShares0 = SharesSum(); }, done = () => Math.Abs(SharesSum() - tutShares0) > 1e-9 });
                tutSteps.Add(new TutStep { who = "han", hole = () => TabRect(false), text = () => Loc.T("이제 출동하세요. 돌아와서 *오른 만큼 팔면* 그게 돈이에요. 청구서에 보태도 되고요."),
                    done = () => flow != 4 });
            }
            else
            {
                tutSteps.Add(new TutStep { who = "go", hole = () => tutTileK >= 0 ? tutTile : tutBayPanel,
                    text = () => tutTileK >= 0 ? Loc.T("노란 틀이 붙은 칸이 *지금 살 수 있는 칸*이다. *눌러서* 사 봐.") : Loc.T("돈이 모이면 노란 틀이 붙은 칸이 생겨. 그걸 *누르면 바로 산다*."),
                    enter = () => tutLv0 = LvSum(), done = () => LvSum() != tutLv0, actIf = () => tutTileK >= 0 });
                tutSteps.Add(new TutStep { who = "go", hole = () => tutBayPanel, text = () => Loc.T("칸을 사면 *계열 점수*가 쌓여. 3 · 6 · 9점마다 보너스가 붙는다.") });
                tutSteps.Add(new TutStep { who = "go", hole = () => tutBayInfo, text = () => Loc.T("이 행성에선 *한 줄에 찍을 칸 수*가 정해져 있어. 관문을 깨면 더 찍을 수 있지.") });
                tutSteps.Add(new TutStep { who = "go", hole = () => TabRect(true), text = () => Loc.T("다 됐으면 *오른쪽 탭*으로 나가서 다시 출동해."),
                    done = () => flow != 3 });
            }
            tutSteps[0].enter?.Invoke();
        }

        void TutEnd()
        {
            void Flag(string f) { if (!sim.M.flags.Contains(f)) sim.M.flags.Add(f); }
            if (tutId == "stock") { Flag("dlg:stock"); Flag("tour:done"); }
            else if (tutId == "bay") Flag("dlg:bay");
            tutId = null; tutSteps = null; tutHeld = false;
        }

        bool TutSettled => tutId != null && Mathf.Abs(ViewX - RoomX(tutId == "stock" ? 4 : 3)) < 0.01f;

        /// <summary>강조 구역 · 대사 상자 밖의 마우스는 튜토리얼 그릴 차례까지 숨긴다 (설정창과 같은 방식)</summary>
        void TutHoldBegin(Event ev)
        {
            tutHeld = false;
            if (!TutSettled || !(ev.isMouse || ev.type == EventType.ScrollWheel)) return;
            var m = ev.mousePosition;
            if (tutHoleNow.Contains(m) || tutBoxNow.Contains(m)) return;
            tutHeld = true; tutHeldType = ev.type; ev.type = EventType.Ignore;
        }

        void TutDraw()
        {
            var ev = Event.current;
            if (tutHeld) { ev.type = tutHeldType; tutHeld = false; }
            if (tutId == null) return;
            if ((tutId == "stock" && flow != 4 || tutId == "bay" && flow != 3) && tutStep < tutSteps.Count - 1) { TutEnd(); return; }   // 다른 길로 방을 나갔다
            if (!TutSettled && flow == (tutId == "stock" ? 4 : 3)) return;   // 방이 미끄러져 들어오는 중
            var s = tutSteps[tutStep];
            if (s.done != null && s.done()) { tutStep++; OrbitSfx.Play("tick", 0.6f); if (tutStep >= tutSteps.Count) { TutEnd(); return; } s = tutSteps[tutStep]; s.enter?.Invoke(); }
            Rect h = s.hole(); h = new Rect(h.x - 4, h.y - 4, h.width + 8, h.height + 8);
            Rect h2 = s.hole2 != null ? s.hole2() : Rect.zero;
            tutHoleNow = h; tutHole2Now = h2;

            // 어둡게 — 구멍 둘레 네 장
            float top = -oy - 4, bot = RefH + oy + 4;
            GUI.color = new Color(0.01f, 0.02f, 0.035f, 0.72f);
            GUI.DrawTexture(Rect.MinMaxRect(-4, top, vw + 4, h.y), white);
            GUI.DrawTexture(Rect.MinMaxRect(-4, h.yMax, vw + 4, bot), white);
            GUI.DrawTexture(Rect.MinMaxRect(-4, h.y, h.x, h.yMax), white);
            GUI.DrawTexture(Rect.MinMaxRect(h.xMax, h.y, vw + 4, h.yMax), white);
            float p = reduceMotion ? 1 : 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.5f);
            bool act = s.done != null && (s.actIf == null || s.actIf());
            Frame(h, act ? Color.Lerp(SweepGame.Amber, new Color(1f, 0.95f, 0.78f), p) : SweepGame.Amber, act ? 2 + p : 2);
            if (h2.width > 0) Frame(new Rect(h2.x - 3, h2.y - 3, h2.width + 6, h2.height + 6), SweepGame.Amber, 2);
            GUI.color = Color.white;

            // 대사 상자 — 구멍과 안 겹치는 자리 (아래 → 위 · 구멍 반대쪽)
            var w = Who[s.who]; var c = ColorUtility.TryParseHtmlString(w.hex, out var wc) ? wc : SweepGame.Amber;
            float bw = 520, bh = 104;
            float bx = h.center.x < ox + 480 ? ox + 960 - bw - 24 : ox + 24;
            var box = new Rect(bx, RefH - bh - 22, bw, bh);
            if (box.Overlaps(h)) box.y = 60;
            if (box.Overlaps(h)) box.x = Mathf.Clamp(h.center.x < ox + 480 ? h.xMax + 16 : h.x - bw - 16, 8, vw - bw - 8);
            tutBoxNow = new Rect(box.x, box.y - 26, box.width, box.height + 26);
            GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.97f); GUI.DrawTexture(box, white); Frame(box, c, 2); GUI.color = Color.white;
            var face = DlgFace(w, 0);
            if (face != null) GUI.DrawTexture(new Rect(box.x + 10, box.y + 12, 72, 72), face);
            string nm = "<size=14><b><color=#11151d>" + w.name + "</color></b></size>  <size=11><color=#2a2f3a>" + w.sub + "</color></size>";
            float nw = label.CalcSize(new GUIContent(nm)).x + 22; var nr = new Rect(box.x + 92, box.y - 24, nw, 24);
            GUI.color = c; GUI.DrawTexture(nr, white); GUI.color = Color.white; Lbl(new Rect(nr.x + 11, nr.y + 3, nw, 20), nm, label);
            string t = s.text().Replace("*", "\u0001");
            { var sb = new System.Text.StringBuilder(); bool on = false; foreach (char ch in t) { if (ch == '\u0001') { sb.Append(on ? "</color>" : "<color=" + w.hex + ">"); on = !on; } else sb.Append(ch); } t = sb.ToString(); }
            if (tutBody == null) tutBody = new GUIStyle(label) { fontSize = 15, wordWrap = true, richText = true, alignment = TextAnchor.UpperLeft };
            tutBody.normal.textColor = new Color(0.91f, 0.93f, 0.95f);
            Lbl(new Rect(box.x + 92, box.y + 10, bw - 104, 64), "<size=15>" + t + "</size>", tutBody);
            Lbl(new Rect(box.x + 92, box.yMax - 24, 80, 18), "<size=11><color=#5f6878>" + (tutStep + 1) + " / " + tutSteps.Count + "</color></size>", label);
            if (act)
                Lbl(new Rect(box.x + 260, box.yMax - 25, bw - 272, 20), Loc.T("<size=12><color=#70d4e8>▸ 빛나는 곳을 눌러 보세요</color></size>"), cost);
            else
            {
                var nb = new Rect(box.xMax - 96, box.yMax - 32, 86, 26);
                GUI.color = nb.Contains(ev.mousePosition) ? new Color(1f, 0.82f, 0.4f) : SweepGame.Amber; GUI.DrawTexture(nb, white); GUI.color = Color.white;
                Lbl(nb, Loc.T("<size=13><color=#1c1405>다음 ▸</color></size>"), center);
                if (Bt(nb, GUIContent.none, GUIStyle.none)) { tutStep++; OrbitSfx.Play("tick", 0.6f); if (tutStep >= tutSteps.Count) { TutEnd(); return; } tutSteps[tutStep].enter?.Invoke(); }
            }
            var kb = new Rect(box.x + 132, box.yMax - 25, 120, 20);
            Lbl(kb, Loc.T("<size=11><color=#8a93a3>튜토리얼 건너뛰기</color></size>"), label);
            if (Bt(kb, GUIContent.none, GUIStyle.none)) { OrbitSfx.Play("tick", 0.4f); TutEnd(); }
        }
        GUIStyle tutBody;
        public string TestTut => tutId == null ? "-" : tutId + ":" + tutStep;                 // 에디터 시험용
        public void TestTutNext() { if (tutId == null) return; tutStep++; if (tutStep >= tutSteps.Count) TutEnd(); else tutSteps[tutStep].enter?.Invoke(); }

        /// <summary>설정 「튜토리얼 다시 보기」 — 다음에 그 방에 들어가면 다시 시작</summary>
        public void TutReset() { sim.M.flags.Remove("dlg:bay"); sim.M.flags.Remove("dlg:stock"); sim.M.flags.Remove("tour:done"); }
    }
}
