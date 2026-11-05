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
        class TutStep { public string who; public Func<string> text; public Func<Rect> hole, hole2; public Action enter; }
        string tutId; int tutStep; List<TutStep> tutSteps; Rect tutHoleNow, tutHole2Now, tutBoxNow;
        Rect tutTop, tutList, tutNews, tutChart, tutOrder, tutHold, tutFrozen, tutBayPanel, tutBayInfo, tutTile; int tutTileK = -1;
        public bool TutOn => tutId != null;

        Rect TabRect(bool right) { float w = 42, x = right ? Mathf.Min(vw - w, ox + 960 + 4) : Mathf.Max(0, ox - w - 4); return new Rect(x, 170, w, 260); }
        double SharesSum() { double s = 0; if (sim.Mk != null) foreach (var st in sim.Mk.M.st) s += st.shares; return s; }
        double LvSum() { double s = 0; foreach (var l in sim.S.lv) s += l; return s; }

        void TutStart(string id)
        {
            tutId = id; tutStep = 0; tutSteps = new List<TutStep>();
            if (id == "stock")
            {
                tutSteps.Add(new TutStep { who = "han", hole = () => tutHold, text = () => SharesSum() > 0 ? Loc.T("대표님 사은품 고철이 여기 있어요. 숫자는 들고 있는 양이에요.") : Loc.T("산 고철은 여기 쌓여요. 숫자는 들고 있는 양이에요.") });
                tutSteps.Add(new TutStep { who = "han", hole = () => tutList, text = () => Loc.T("고철을 누르면 오른쪽 판에 그 고철 시세가 떠요.") });
                tutSteps.Add(new TutStep { who = "han", hole = () => tutChart, hole2 = () => tutFrozen, text = () => Loc.T("시세는 *대표님이 출동해 있을 때만* 움직여요. 지금은 오른쪽 위처럼 멈춰 있어요.") });
                tutSteps.Add(new TutStep { who = "han", hole = () => tutNews, text = () => Loc.T("*▲ 속보*가 붙은 고철이 올라요. 대표님이 목성을 많이 치우면 *목성 고철*이 오르는 식이에요.") });
                tutSteps.Add(new TutStep { who = "han", hole = () => tutOrder,
                    text = () => sim.S.cash >= 1 ? Loc.T("*[구매]*에서 *25%*를 고르고 *[창구에 내기]*를 누르면 가진 돈의 4분의 1로 사요.") : Loc.T("돈이 없으면 *[판매]*로 사은품 고철을 팔아 돈으로 바꿀 수 있어요."),
                    enter = () => { ordSide = sim.S.cash >= 1 ? 0 : 1; ordFrac = 0.25f; } });
                tutSteps.Add(new TutStep { who = "han", hole = () => TabRect(false), text = () => TutChain ? Loc.T("출동하고 돌아와서 *오른 만큼 팔면* 그게 돈이에요. 이제 조종실로 모셔다 드릴게요!") : Loc.T("출동하고 돌아와서 *오른 만큼 팔면* 그게 돈이에요. 청구서에 보태도 되고요.") });
            }
            else
            {
                tutSteps.Add(new TutStep { who = "go", hole = () => tutTileK >= 0 ? tutTile : tutBayPanel,
                    text = () => tutTileK >= 0 ? Loc.T("노란 틀이 붙은 칸이 *지금 살 수 있는 칸*이다. *누르면 바로 산다*.") : Loc.T("고철이 모이면 노란 틀이 붙은 칸이 생겨. 그걸 *누르면 바로 산다*.") });
                tutSteps.Add(new TutStep { who = "go", hole = () => tutBayPanel, text = () => Loc.T("칸을 사면 *계열 점수*가 쌓여. 3 · 6 · 9점마다 보너스가 붙는다.") });
                tutSteps.Add(new TutStep { who = "go", hole = () => tutBayInfo, text = () => Loc.T("이 행성에선 *한 줄에 찍을 칸 수*가 정해져 있어. 관문을 깨면 더 찍을 수 있지.") });
                tutSteps.Add(new TutStep { who = "go", hole = () => TabRect(true), text = () => TutChain ? Loc.T("다음은 *거래소*이다. 한 주임한테 데려다주지.") : Loc.T("다 봤으면 *오른쪽 탭*으로 나가서 다시 출동해.") });
            }
            tutSteps[0].enter?.Invoke();
        }

        void TutEnd()
        {
            void Flag(string f) { if (!sim.M.flags.Contains(f)) sim.M.flags.Add(f); }
            if (tutId == "stock") { Flag("dlg:stock"); Flag("tour:done"); }
            else if (tutId == "bay") Flag("dlg:bay");
            tutId = null; tutSteps = null; tutTalkKey = null;
            if (!TutChain) return;                                              // 🎓 11-04 첫 시작 이어 보기 — 정비고 → 증권 → 조종실
            if (!sim.M.flags.Contains("dlg:stock")) GoFlow(4);
            else { sim.M.flags.Remove("tour:chain"); GoFlow(2); }
        }
        /// <summary>11-04 사장님 「처음 NPC 말 끝나고 자연스럽게 스킬 → 증권」 — 첫 회사 계약 대사(pro2)가 끝나면 정비고로 데려간다</summary>
        bool TutChain => sim.M.flags.Contains("tour:chain");
        void TutChainBegin()
        {
            if (sim.M.company > 1 || sim.S.runs > 0 || sim.M.flags.Contains("dlg:bay") && sim.M.flags.Contains("dlg:stock")) return;
            sim.M.flags.Add("tour:chain"); GoFlow(sim.M.flags.Contains("dlg:bay") ? 4 : 3);
        }
        /// <summary>건너뛰기 — 이어 보기 중이면 남은 튜토리얼까지 다 넘기고 조종실로</summary>
        void TutSkip()
        {
            bool chain = TutChain; TutEnd();
            if (!chain) return;
            foreach (var f in new[] { "dlg:bay", "dlg:stock", "tour:done" }) if (!sim.M.flags.Contains(f)) sim.M.flags.Add(f);
            sim.M.flags.Remove("tour:chain"); GoFlow(2);
        }

        bool TutSettled => tutId != null && Mathf.Abs(ViewX - RoomX(tutId == "stock" ? 4 : 3)) < 0.01f;

        /// <summary>11-04 사장님 「아무 데나 눌러도 넘어가게 · 너무 불편해」 — 튜토리얼 중 마우스는 전부 튜토리얼 몫 · 누르면 다음 (건너뛰기 글자 위면 끝)</summary>
        bool tutNextReq, tutSkipReq; Rect tutSkipRect; int tutKeyFrame = -1; string tutTalkKey; float tutTalkEnd;
        void TutHoldBegin(Event ev)
        {
            if (!TutSettled || !(ev.isMouse || ev.type == EventType.ScrollWheel)) return;
            if (ev.type == EventType.MouseDown) { if (tutSkipRect.Contains(ev.mousePosition)) tutSkipReq = true; else tutNextReq = true; }
            ev.Use();
        }
        void TutAdvance() { tutStep++; OrbitSfx.Play("tick", 0.6f); if (tutStep >= tutSteps.Count) TutEnd(); else tutSteps[tutStep].enter?.Invoke(); }

        void TutDraw()
        {
            var ev = Event.current;
            if (tutId == null) { tutNextReq = tutSkipReq = false; return; }
            if ((tutId == "stock" && flow != 4 || tutId == "bay" && flow != 3) && tutStep < tutSteps.Count - 1) { TutEnd(); return; }   // 다른 길로 방을 나갔다
            if (!TutSettled && flow == (tutId == "stock" ? 4 : 3)) return;   // 방이 미끄러져 들어오는 중
            var s = tutSteps[tutStep];
            var kbd = UnityEngine.InputSystem.Keyboard.current;
            if (kbd != null && !settingsOpen && tutKeyFrame != Time.frameCount && (kbd.spaceKey.wasPressedThisFrame || kbd.enterKey.wasPressedThisFrame)) { tutKeyFrame = Time.frameCount; tutNextReq = true; }
            if (tutSkipReq) { tutNextReq = tutSkipReq = false; OrbitSfx.Play("tick", 0.4f); TutSkip(); return; }
            int tLen = DlgLen(s.text());
            if (tutNextReq) { tutNextReq = false; if (tutShown < tLen && !reduceMotion) tutShown = tLen; else { TutAdvance(); if (tutId == null) return; s = tutSteps[tutStep]; tLen = DlgLen(s.text()); } }   // 💬 다 나오기 전에 누르면 먼저 다 보여 준다
            {   // 💬 11-05 사장님 「튜토리얼도 NPC 가 말하는 것처럼 따따따딱」 — 한 글자씩 · 글자마다 말소리
                string tk = tutId + tutStep; if (tk != tutTalkKey) { tutTalkKey = tk; tutShown = 0; }
                if (reduceMotion) tutShown = tLen;
                if (ev.type == EventType.Repaint && tutShown < tLen)
                {
                    int before = Mathf.FloorToInt(tutShown); tutShown = Mathf.Min(tLen, tutShown + Time.unscaledDeltaTime * 32);
                    var vis = s.text().Replace("*", ""); int ci = Mathf.Clamp(Mathf.FloorToInt(tutShown), 0, vis.Length - 1);
                    if (Mathf.FloorToInt(tutShown) > before && !char.IsWhiteSpace(vis[ci])) TalkBlip(s.who, 0.06f);
                }
            }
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
            Frame(h, Color.Lerp(SweepGame.Amber, new Color(1f, 0.95f, 0.78f), p * 0.5f), 2);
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
            { var sb = new System.Text.StringBuilder(); bool on = false; int vis = 0, lim = Mathf.FloorToInt(tutShown); foreach (char ch in t) { if (ch == '\u0001') { sb.Append(on ? "</color>" : "<color=" + w.hex + ">"); on = !on; } else { if (vis >= lim) break; sb.Append(ch); vis++; } } if (on) sb.Append("</color>"); t = sb.ToString(); }   // 보인 글자까지만 · 열린 색은 닫는다
            if (tutBody == null) tutBody = new GUIStyle(label) { fontSize = 15, wordWrap = true, richText = true, alignment = TextAnchor.UpperLeft };
            tutBody.normal.textColor = new Color(0.91f, 0.93f, 0.95f);
            Lbl(new Rect(box.x + 92, box.y + 10, bw - 104, 64), "<size=15>" + t + "</size>", tutBody);
            Lbl(new Rect(box.x + 92, box.yMax - 24, 80, 18), "<size=11><color=#5f6878>" + (tutStep + 1) + " / " + tutSteps.Count + "</color></size>", label);
            float blink = reduceMotion ? 1 : 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4f);
            GUI.color = new Color(1, 1, 1, blink);
            Lbl(new Rect(box.x + 260, box.yMax - 25, bw - 272, 20), Loc.T("<size=12><color=#ffdf95>아무 데나 눌러 넘기기 ▸</color></size>"), cost);
            GUI.color = Color.white;
            var kb = new Rect(box.x + 132, box.yMax - 25, 120, 20); tutSkipRect = kb;
            Lbl(kb, Loc.T("<size=11><color=#8a93a3>튜토리얼 건너뛰기</color></size>"), label);
        }
        GUIStyle tutBody; float tutShown;
        public string TestTut => tutId == null ? "-" : tutId + ":" + tutStep;                 // 에디터 시험용
        public void TestTutNext() { if (tutId != null) TutAdvance(); }

        /// <summary>설정 「튜토리얼 다시 보기」 — 다음에 그 방에 들어가면 다시 시작</summary>
        public void TutReset() { sim.M.flags.Remove("tour:chain"); sim.M.flags.Remove("dlg:bay"); sim.M.flags.Remove("dlg:stock"); sim.M.flags.Remove("tour:done"); }
    }
}
