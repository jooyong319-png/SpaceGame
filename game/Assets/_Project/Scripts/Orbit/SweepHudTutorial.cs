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
        class TutStep { public string who; public Func<string> text; public Func<Rect> hole, hole2; public Action enter; public string face; public bool scare; }
        string tutId; int tutStep; List<TutStep> tutSteps; Rect tutHoleNow, tutHole2Now, tutBoxNow;
        Rect tutBayPanel, tutBayInfo, tutTile, tutNext, tutFam; int tutTileK = -1, tutNextK = -1;

        Rect TabRect(bool right) { float w = 42, x = right ? Mathf.Min(vw - w, ox + 960 + 4) : Mathf.Max(0, ox - w - 4); return new Rect(x, 170, w, 260); }

        void TutStart(string id)
        {
            tutId = id; tutStep = 0; tutSteps = new List<TutStep>();
            tutSteps.Add(new TutStep { who = "go", hole = () => tutTileK >= 0 ? tutTile : tutNextK >= 0 ? tutNext : tutBayPanel,
                text = () => CardSkills ? Loc.T("*추천* 카드부터 봐. 고르고 아래 *구매*를 누르면 산다. 두 번 눌러도 산다.") : tutTileK >= 0 ? Loc.T("노란 틀이 붙은 칸이 *지금 살 수 있는 칸*이다. *누르면 바로 산다*.") : Loc.T("이 칸이 *다음에 살 칸*이다. 오르브가 모이면 노란 틀이 붙어. 그때 *누르면 바로 산다*.") });
            tutSteps.Add(new TutStep { who = "go", hole = () => tutFam, text = () => CardSkills ? Loc.T("왼쪽은 *지금 빌드*와 돈. *투자 가능액*까지는 써도 청구서가 버틴다.") : Loc.T("칸을 사면 *계열 점수*가 쌓여. 3 · 6 · 9점마다 보너스가 붙는다.") });
            tutSteps.Add(new TutStep { who = "go", hole = () => tutBayInfo, text = () => CardSkills ? Loc.T("위 *여섯 탭*이 갈래야. 먼 행성에 닿을수록 탭과 카드가 열린다.") : Loc.T("이 행성에선 *한 줄에 찍을 칸 수*가 정해져 있어. 관문을 깨면 더 찍을 수 있지.") });
            tutSteps.Add(new TutStep { who = "go", hole = () => TabRect(true), text = () => Loc.T("다 봤으면 *오른쪽 탭*으로 나가서 다시 출동해.") });   // 11-07 증권은 정비고 왼쪽
            tutSteps[0].enter?.Invoke();
        }

        void TutEnd()
        {
            void Flag(string f) { if (!sim.M.flags.Contains(f)) sim.M.flags.Add(f); }
            if (tutId == "bay") Flag("dlg:bay");
            tutId = null; tutSteps = null; tutTalkKey = null;
            if (!TutChain) return;                                              // 🎓 11-04 첫 시작 이어 보기 — 정비고 → 조종실 (증권은 11-07 끄고 11-09 뺐다)
            sim.M.flags.Remove("tour:chain"); GoFlow(2);
        }
        /// <summary>11-04 사장님 「처음 NPC 말 끝나고 자연스럽게 스킬 → 증권」 — 첫 회사 계약 대사(pro2)가 끝나면 정비고로 데려간다</summary>
        bool TutChain => sim.M.flags.Contains("tour:chain");
        void TutChainBegin()
        {
            if (sim.M.company > 1 || sim.S.runs > 0 || sim.M.flags.Contains("dlg:bay")) return;
            sim.M.flags.Add("tour:chain"); GoFlow(3);
        }
        /// <summary>건너뛰기 — 이어 보기 중이면 남은 튜토리얼까지 다 넘기고 조종실로</summary>
        void TutSkip()
        {
            bool chain = TutChain; TutEnd();
            if (!chain) return;
            foreach (var f in new[] { "dlg:bay", "dlg:stock", "tour:done" }) if (!sim.M.flags.Contains(f)) sim.M.flags.Add(f);
            sim.M.flags.Remove("tour:chain"); GoFlow(2);
        }

        bool TutSettled => tutId != null && Mathf.Abs(ViewX - RoomX(3)) < 0.01f;

        /// <summary>11-04 사장님 「아무 데나 눌러도 넘어가게 · 너무 불편해」 — 튜토리얼 중 마우스는 전부 튜토리얼 몫 · 누르면 다음 (건너뛰기 글자 위면 끝)</summary>
        bool tutNextReq, tutSkipReq; Rect tutSkipRect; int tutKeyFrame = -1; string tutTalkKey; float tutTalkEnd, tutShown, tutLen, tutStepT;   // 💬 11-07 사장님 「NPC 말하는 방식 통일」 — 대화창처럼 한 글자씩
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
            if (tutId == "bay" && flow != 3 && tutStep < tutSteps.Count - 1) { TutEnd(); return; }   // 다른 길로 방을 나갔다
            if (!TutSettled && flow == 3) return;   // 방이 미끄러져 들어오는 중
            var s = tutSteps[tutStep];
            var kbd = UnityEngine.InputSystem.Keyboard.current;
            if (kbd != null && !settingsOpen && tutKeyFrame != Time.frameCount && (kbd.spaceKey.wasPressedThisFrame || kbd.enterKey.wasPressedThisFrame)) { tutKeyFrame = Time.frameCount; tutNextReq = true; }
            if (tutSkipReq) { tutNextReq = tutSkipReq = false; OrbitSfx.Play("tick", 0.4f); TutSkip(); return; }
            if (tutNextReq) { tutNextReq = false; if (tutShown < tutLen) tutShown = tutLen; else { TutAdvance(); if (tutId == null) return; s = tutSteps[tutStep]; } }   // 다 안 나왔으면 먼저 다 보이기
            if (ev.type == EventType.Repaint) { string tk = tutId + tutStep; if (tk != tutTalkKey) { tutTalkKey = tk; tutShown = 0; tutStepT = Time.unscaledTime; if (s.scare) OrbitSfx.Play("warn", 0.8f); else if (tutStep == 0) { OrbitSfx.Play("unit", 0.75f); OrbitSfx.Play("supply", 0.45f); } else OrbitSfx.Play("pick", 0.5f); } if (tutShown < tutLen) { tutShown += Time.unscaledDeltaTime * 32; TalkBlip(s.who, 0.09f); } }   // 대화창과 같은 빠르기 (초당 32자)   // 🔊 11-08 사장님 「처음 정비소 연출 보여줄 때 사운드」 — 첫 장면은 화음 · 다음 단계는 강조 테가 옮겨 갈 때 짧게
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
            Frame(h, s.scare ? Color.Lerp(new Color(1f, 0.3f, 0.25f), new Color(1f, 0.6f, 0.5f), p) : Color.Lerp(SweepGame.Amber, new Color(1f, 0.95f, 0.78f), p * 0.5f), s.scare ? 3 : 2);   // 😨 겁주는 단계는 빨간 테
            if (h2.width > 0) Frame(new Rect(h2.x - 3, h2.y - 3, h2.width + 6, h2.height + 6), SweepGame.Amber, 2);
            GUI.color = Color.white;

            // 대사 상자 — 구멍과 안 겹치는 자리 (아래 → 위 · 구멍 반대쪽)
            var w = Who[s.who]; var c = ColorUtility.TryParseHtmlString(w.hex, out var wc) ? wc : SweepGame.Amber; if (s.scare) c = new Color(1f, 0.42f, 0.36f);
            float bw = 520, bh = 104;
            float bx = h.center.x < ox + 480 ? ox + 960 - bw - 24 : ox + 24;
            var box = new Rect(bx, RefH - bh - 22, bw, bh);
            if (box.Overlaps(h)) box.y = 60;
            if (box.Overlaps(h)) box.x = Mathf.Clamp(h.center.x < ox + 480 ? h.xMax + 16 : h.x - bw - 16, 8, vw - bw - 8);
            if (s.scare && !reduceMotion) { float st = Time.unscaledTime - tutStepT; if (st < 0.5f) box.x += Mathf.Sin(st * 70f) * 7f * (1 - st / 0.5f); }   // 😨 처음 0.5초 덜덜
            tutBoxNow = new Rect(box.x, box.y - 26, box.width, box.height + 26);
            GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.97f); GUI.DrawTexture(box, white); Frame(box, c, 2); GUI.color = Color.white;
            var face = s.face != null ? (Resources.Load<Texture2D>(s.face) ?? DlgFace(w, 0)) : DlgFace(w, 0);
            if (face != null) GUI.DrawTexture(new Rect(box.x + 10, box.y + 12, 72, 72), face);
            string nm = "<size=14><b><color=#11151d>" + w.name + "</color></b></size>  <size=11><color=#2a2f3a>" + w.sub + "</color></size>";
            float nw = label.CalcSize(new GUIContent(nm)).x + 22; var nr = new Rect(box.x + 92, box.y - 24, nw, 24);
            GUI.color = c; GUI.DrawTexture(nr, white); GUI.color = Color.white; Lbl(new Rect(nr.x + 11, nr.y + 3, nw, 20), nm, label);
            string raw = s.text(); tutLen = DlgLen(raw);
            string t = DlgReveal(raw, s.scare ? "#ff8a7a" : w.hex, reduceMotion ? 9999 : Mathf.FloorToInt(tutShown));   // 💬 대화창과 같은 한 글자씩 · *강조* 색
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
        GUIStyle tutBody;
        public string TestTut => tutId == null ? "-" : tutId + ":" + tutStep;                 // 에디터 시험용
        public void TestTutNext() { if (tutId != null) TutAdvance(); }

        /// <summary>설정 「튜토리얼 다시 보기」 — 다음에 그 방에 들어가면 다시 시작</summary>
        public void TutReset() { sim.M.flags.Remove("tour:chain"); sim.M.flags.Remove("dlg:bay"); sim.M.flags.Remove("dlg:stock"); sim.M.flags.Remove("tour:done"); }
    }
}
