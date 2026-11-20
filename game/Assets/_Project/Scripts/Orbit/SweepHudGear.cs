using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 11-20 장비 화면 (사장님 승인 시안 gear-mock.html · 「디자인만 손보면」) — 정비고 스킬 창에서 「장비」로 들어온다
    //    맨 위 돈 + 일곱 탭 (주포 · 보조 무기 · 부품 다섯) · 왼쪽 위 끼는 칸 · 아래 보관함 격자 · 오른쪽 카드 (낀 것과 비교 ▲▼) · 끼기 · 분해 · 잠금
    //    끌어다 놓기 (칸에 놓으면 끼기 · 보관함에 놓으면 빼기) · 새것 점 · 더 셈 ▲ · 정렬 단추 하나 · 튜토리얼 없음
    //    강화 · 돌파 · 재련 · 합성 = SweepHudGearForge.cs · 보급 상자 · 카드 깔기 · 얻는 순간 = SweepHudGacha.cs
    //    11-21 나눔: 그림 = SweepHudGearArt.cs · 이름 · 숫자 = SweepHudGearInfo.cs · 카드 = SweepHudGearCard.cs · 보관함 칸 · 끼는 칸 = SweepHudGearTile.cs · 보관함 격자 = SweepHudGearInventory.cs · 끌어다 놓기 = SweepHudGearDrag.cs · 오른쪽 카드 · 단추 = SweepHudGearDetail.cs · 보관함 가득 · 분해 = SweepHudGearSalvage.cs
    public partial class SweepHud
    {
        public bool gearOpen;
        int gearMode, gearTab, gearSel, gearSort; bool gearMulti, gearCarry = true;                 // 0 보관함 · 1 강화 · 2 재련 · 3 합성 · 4 보급 상자 · 6 보관함 가득
        readonly HashSet<int> gearMarks = new HashSet<int>();
        readonly float[] gearScroll = new float[8];
        int gDownId, gDragId; Vector2 gDownPos; bool gDownSlot;
        readonly Rect[] gSlotR = new Rect[9]; Rect gGridR, gFuseDropR;
        readonly List<GearItem> gList = new List<GearItem>();
        readonly List<Rect> gLineR = new List<Rect>();
        readonly List<(string t, Vector2 p, float t0)> gFly = new List<(string, Vector2, float)>();
        string gToast; float gToastT = -9;
        const float GX = 14, GW = 932;
        const int GTitleSize = 17, GBodySize = 14, GSmallSize = 12;
        const float GGridGap = 10;
        const float GListTile = 98, GWorkTile = 110, GCompactTile = 88;
        const string GDim = "c5cede";
        bool GearWorkshop => sim.GearWorkshopOpen;

        // ───────────────────────── 창
        public void GearOpenWin(int tab = -1)
        {
            gearOpen = true; gearMode = sim.S.gearInbox.Count > 0 && GearWorkshop ? 6 : 0; gearMulti = false; gearCarry = true; gearMarks.Clear(); gDownId = gDragId = 0;
            if (tab >= 0) gearTab = tab;
            gearSel = 0; skMoney = sim.S.cash; OrbitSfx.Play("tick", 0.6f);
        }
        void GearClose() { gearOpen = false; gDragId = gDownId = 0; gfxKind = null; OrbitSfx.Play("tick", 0.45f); }
        static readonly string[] GModeKo = { "보관함", "강화", "재련", "합성", "보급 상자", "", "보관함 가득" };
        void GearWindow()
        {
            SkStyles();
            var ev = Event.current; bool modal = ModalUp;
            if (ev.type == EventType.Repaint) { double cash = sim.S.cash; skMoney += (cash - skMoney) * (1 - Mathf.Exp(-Time.unscaledDeltaTime * 9f)); if (System.Math.Abs(cash - skMoney) < 1) skMoney = cash; }
            if (gearMode == 6 && sim.S.gearInbox.Count == 0) gearMode = 0;
            if (!GearWorkshop && gearMode != 0) gearMode = 0;
            float X0 = ox + GX, LW = 170, MX = X0 + LW + 14, MW = GW - LW - 14;
            GUI.color = SkBg; GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); GUI.color = Color.white;
            SkMoneyHead(new Rect(X0, 6, LW, 44));
            if (gearMode == 0) GTabs(new Rect(MX, 8, MW, 40), modal);
            else
            {   // 작업 화면 — 이름표 하나
                string mt = "<size=17><b>" + Col(HInk, Loc.T(GModeKo[gearMode])) + "</b></size>"; float mw = skC.CalcSize(new GUIContent(mt)).x + 60;
                var tr = new Rect(MX, 8, mw, 40); SkRect(tr, SkTile, SkLine, 1); SkFill(new Rect(tr.x, tr.yMax - 3, tr.width, 3), SkGold); Lbl(tr, mt, skC);
            }
            var body = new Rect(X0, 58, GW, 488);
            bool block = modal || gfxKind != null && gfxBlock;
            switch (gearMode)
            {
                case 1: GForgeEnhance(body, block); break;
                case 2: GForgeReforge(body, block); break;
                case 3: GForgeFuse(body, block); break;
                case 4: GBoxPanel(body, sim.ShopOpen, block); break;
                case 6: GFull(body, block); break;
                default: GInventory(body, block); break;
            }
            GFooter(new Rect(X0, 556, GW, 34), block);
            GDragDraw(ev);
            for (int i = gFly.Count - 1; i >= 0; i--)
            {   // 분해 돈 — 돈 칸으로 날아감
                var f = gFly[i]; float k = (Time.unscaledTime - f.t0) / 0.8f; if (k >= 1) { gFly.RemoveAt(i); continue; }
                float e = k * k * (3 - 2 * k); var to = new Vector2(X0 + 70, 20);
                var p = Vector2.Lerp(f.p, to, e) + Vector2.up * (-Mathf.Sin(k * Mathf.PI) * 50);
                string t = "<size=" + Mathf.RoundToInt(Mathf.Lerp(22, 14, e)) + "><b>" + Col(HGold, f.t) + "</b></size>"; float w = skL.CalcSize(new GUIContent(t)).x;
                GUI.color = new Color(1, 1, 1, 1 - k * 0.6f); Lbl(new Rect(p.x - w / 2, p.y - 14, w + 4, 30), t, skL); GUI.color = Color.white;
            }
            float te = Time.unscaledTime - gToastT;
            if (te < 1.4f && gToast != null)
            {
                float a = Mathf.Clamp01((1.4f - te) / 0.3f); string t = Col("ffdf95", gToast); float tw = skC.CalcSize(new GUIContent(t)).x + 28; var tr = new Rect(X0 + GW / 2 - tw / 2, 512, tw, 30);
                GUI.color = new Color(0.04f, 0.06f, 0.1f, 0.94f * a); GUI.DrawTexture(tr, white); Frame(tr, new Color(SkAmber.r, SkAmber.g, SkAmber.b, a), 1); GUI.color = new Color(1, 1, 1, a); Lbl(tr, t, skC); GUI.color = Color.white;
            }
        }
        void GTabs(Rect r, bool modal)
        {
            float gap = 6, w = (r.width - gap * 6) / 7;
            for (int t = 0; t < 7; t++)
            {
                var b = new Rect(r.x + t * (w + gap), r.y, w, r.height); bool act = t == gearTab, hov = !modal && b.Contains(Event.current.mousePosition);
                SkRect(b, act ? SkTile : SkPanel, SkLine, 1); SkFill(new Rect(b.x, b.yMax - 3, b.width, 3), act ? SkGold : SkLine);
                int nn = GearNewIn(t); string nm = Col(act || hov ? HInk : "a9b4c6", GTabName(t));
                float bw = nn > 0 ? Mathf.Max(18, SkW(nn.ToString(), 12, true) + 10) : 0;
                string fn = Fit(nm, 15, b.width - 12 - (bw > 0 ? bw + 5 : 0), skL, 10); float nw = skL.CalcSize(new GUIContent(fn)).x, x = b.x + (b.width - nw - (bw > 0 ? bw + 5 : 0)) / 2;
                Lbl(new Rect(x, b.y, nw + 4, b.height - 2), fn, skLM);
                if (bw > 0) { var br = new Rect(x + nw + 5, b.center.y - 10, bw, 18); SkFill(br, SkGold); Lbl(br, "<size=12><b>" + Col(HDark, nn.ToString()) + "</b></size>", skC); }
                if (!modal && Bt(b, GUIContent.none, GUIStyle.none) && t != gearTab) { gearTab = t; gearSel = 0; gearMulti = false; gearMarks.Clear(); OrbitSfx.Play("tick", 0.45f); }
            }
        }
        void GFooter(Rect r, bool modal)
        {
            SkFill(new Rect(r.x, r.y - 6, r.width, 1), SkLine);
            float x = r.x;
            bool Btn(string t, bool hot, bool on = false)
            {
                string s = "<size=14>" + t + "</size>"; float bw = skC.CalcSize(new GUIContent(s)).x + 26; var b = new Rect(x, r.y, bw, r.height); x += bw + 8;
                bool hit = BpBtn(b, s, hot) && !modal;
                if (on) SkFill(new Rect(b.x, b.yMax - 3, b.width, 3), SkGold);
                return hit;
            }
            if (Btn(Loc.T("스킬 창"), false)) { GearClose(); return; }
            x += 8;
            if (Btn(Col(gearMode == 0 ? HGold : HInk, Loc.T("보관함")), false, gearMode == 0)) GSetMode(0);
            if (GearWorkshop)
            {
                for (int m = 1; m <= 4; m++) if (Btn(Col(gearMode == m ? HGold : HInk, Loc.T(GModeKo[m])) + (m == 4 && sim.ShopOpen && !sim.S.gearMerchantUsed ? "  " + Col(HAmber, Loc.T("특가")) : ""), false, gearMode == m)) GSetMode(m);
            }
            else Lbl(new Rect(x + 4, r.y, 360, r.height), Col(GDim, Loc.T("강화 · 합성 · 보급 상자")) + "  " + Col(HAmber, string.Format(Loc.T("{0}에서 열림"), SweepSim.ZoneName[2])), skLM);
            bool due = sim.S.overdue && !sim.M.cleanReady;
            var gr = new Rect(r.xMax - 140, r.y, 140, r.height); bool gh = !modal && gr.Contains(Event.current.mousePosition);
            SkRect(gr, gh ? new Color(0.12f, 0.18f, 0.27f) : SkTabBg, gh ? new Color(1f, 0.87f, 0.58f) : new Color(0.5f, 0.56f, 0.64f), 1);
            Lbl(gr, "<size=15><b>" + Col(HInk, (due ? Loc.T("납부 먼저") : sim.M.cleanReady ? Loc.T("청산") : Loc.T("출동")) + " ▸") + "</b></size>", skC);
            if (!modal && Bt(gr, GUIContent.none, GUIStyle.none)) { gearOpen = false; SkLaunch(due); }
        }
        void GSetMode(int m)
        {
            if (m == gearMode) return;
            if (gearMode == 2 && rfPhase == 1) return;
            gearMode = m; gearMulti = false; gearMarks.Clear(); gfxKind = null; fuseIds.Clear(); rfLine = -1; rfPhase = 0; OrbitSfx.Play("tick", 0.45f);
        }

        // ───────────────────────── 키 · 시험
        /// <summary>Esc — 깔린 카드 · 작업 화면 · 창 순서로 닫음. 썼으면 true</summary>
        bool GearKeys(UnityEngine.InputSystem.Keyboard kb)
        {
            if (kb == null) return false;
            if (GearOverlayUp)
            {
                if (kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) GOverlayKey();
                return true;
            }
            if (!gearOpen || flow != 3 || !sim.R.over) return false;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (gfxKind != null && gfxBlock) { if (Time.unscaledTime - gfxT0 > 0.6f) gfxKind = null; }
                else if (gearMode == 2 && rfPhase == 1) { }
                else if (gearMode != 0) GSetMode(0);
                else if (gearMulti) { gearMulti = false; gearMarks.Clear(); }
                else GearClose();
                return true;
            }
            return false;
        }
        public void TestGear(int mode, int tab, int sel) { flow = 3; gearOpen = true; gearMode = mode; gearTab = tab; gearSel = sel; gearMulti = false; gearMarks.Clear(); gfxKind = null; rfPhase = 0; rfLine = -1; fuseIds.Clear(); gdItems = null; skMoney = sim.S.cash; gSeenMax = GMaxId(); }   // 에디터 캡처용
        public void TestGearMulti(int n) { gearMulti = true; gearMarks.Clear(); GListFor(gearTab); foreach (var it in gList) { if (gearMarks.Count >= n) break; if (!it.locked) gearMarks.Add(it.id); } }   // 에디터 캡처용
    }
}
