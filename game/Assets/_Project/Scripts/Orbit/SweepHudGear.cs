using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 장비 화면 — 정비고 스킬 창에서 「장비」로 들어온다 (사장님 승인 시안 gear-mock.html 11-20)
    //    맨 위 돈 · 한 페이지 (11-22 탭 없앰): 왼쪽 끼는 칸 아홉 · 가운데 보관함 칸 전부(스크롤 없음) · 오른쪽 카드 (낀 것과 비교 ▲▼) · 끼기 · 분해 · 잠금
    //    끌어다 놓기 (칸에 놓으면 끼기 · 보관함에 놓으면 빼기) · 새것 점 · 더 셈 ▲ · 정렬 단추 하나 · 튜토리얼 없음
    //    강화 (돈 + 재료 · 실패 없음 · 11-23 재련 · 합성 · 돌파 삭제) = SweepHudGearForge.cs · 보급 상자 (1개짜리만) · 카드 깔기 · 얻는 순간 = SweepHudGacha.cs
    //    나눈 파일: 그림 = SweepHudGearArt.cs · 이름 · 숫자 = SweepHudGearInfo.cs · 카드 = SweepHudGearCard.cs · 보관함 칸 · 끼는 칸 = SweepHudGearTile.cs · 보관함 격자 = SweepHudGearInventory.cs · 끌어다 놓기 = SweepHudGearDrag.cs · 오른쪽 카드 · 단추 = SweepHudGearDetail.cs
    public partial class SweepHud
    {
        public bool gearOpen;
        int gearMode, gearTab, gearSel, gearSort; bool gearCarry = true;                 // 0 보관함 · 1 강화 · 4 보급 상자
        readonly HashSet<int> gBulkIds = new HashSet<int>(); float gBulkArmT = -9;   // 「안 쓰는 것 분해」 첫 누름 시각 (두 번 눌러야 분해)
        readonly float[] gearScroll = new float[8];
        int gDownId, gDragId; Vector2 gDownPos; bool gDownSlot;
        readonly Rect[] gSlotR = new Rect[9]; Rect gGridR;
        readonly List<GearItem> gList = new List<GearItem>();
        readonly List<(string t, Vector2 p, float t0)> gFly = new List<(string, Vector2, float)>();
        string gToast; float gToastT = -9;
        const float GX = 14, GW = 932;
        const int GTitleSize = 17, GBodySize = 14, GSmallSize = 12;
        const float GGridGap = 10;
        const float GWorkTile = 110;
        const string GDim = "c5cede";
        bool GearWorkshop => sim.GearWorkshopOpen;

        // ───────────────────────── 창
        public void GearOpenWin(int tab = -1)
        {
            gearOpen = true; gearMode = 0; gearCarry = true; gBulkArmT = -9; gDownId = gDragId = 0;
            if (tab >= 0) gearTab = tab;
            gearSel = 0; skMoney = sim.S.cash; OrbitSfx.Play("tick", 0.6f);
        }
        void GearClose() { gearOpen = false; gDragId = gDownId = 0; gfxKind = null; OrbitSfx.Play("tick", 0.45f); }
        static readonly string[] GModeKo = { "보관함", "강화", "", "", "보급 상자" };
        void GearWindow()
        {
            SkStyles();
            var ev = Event.current; bool modal = ModalUp; gTipIt = null;
            if (ev.type == EventType.Repaint) { double cash = sim.S.cash; skMoney += (cash - skMoney) * (1 - Mathf.Exp(-Time.unscaledDeltaTime * 9f)); if (System.Math.Abs(cash - skMoney) < 1) skMoney = cash; }
            if (!GearWorkshop && gearMode != 0) gearMode = 0;
            float X0 = ox + GX, LW = 170, MX = X0 + LW + 14;
            Shade(SkBg);
            SkMoneyHead(new Rect(X0, 6, LW, 44));
            GMatHead(new Rect(X0 + LW + 4, 6, 130, 44)); MX += 134;
            {   // 이름표 하나 — 보관함은 「장비」 (일곱 탭 → 한 페이지 11-22)
                string mt = "<size=17><b>" + Col(HInk, gearMode == 0 ? Loc.T("장비") : Loc.T(GModeKo[gearMode])) + "</b></size>"; float mw = skC.CalcSize(new GUIContent(mt)).x + 60;
                var tr = new Rect(MX, 8, mw, 40); SkRect(tr, SkTile, SkLine, 1); SkFill(new Rect(tr.x, tr.yMax - 3, tr.width, 3), SkGold); Lbl(tr, mt, skC);
            }
            var body = new Rect(X0, 58, GW, RefH - 112);   // 📐 화면 높이만큼 (600 기준 488) · 아래 줄은 화면 바닥에
            bool block = modal;
            switch (gearMode)
            {
                case 1: GForgeEnhance(body, block); break;
                case 4: GBoxPanel(body, block); break;
                default: GInventory(body, block); break;
            }
            GFooter(new Rect(X0, RefH - 44, GW, 34), block);
            GDragDraw(ev);
            GTipDraw();
            for (int i = gFly.Count - 1; i >= 0; i--)
            {   // 분해 재료 — 재료 칸으로 날아감
                var f = gFly[i]; float k = (Time.unscaledTime - f.t0) / 0.8f; if (k >= 1) { gFly.RemoveAt(i); continue; }
                float e = k * k * (3 - 2 * k); var to = new Vector2(X0 + LW + 30, 20);
                var p = Vector2.Lerp(f.p, to, e) + Vector2.up * (-Mathf.Sin(k * Mathf.PI) * 50);
                string t = "<size=" + Mathf.RoundToInt(Mathf.Lerp(22, 14, e)) + "><b>" + Col(HGold, f.t) + "</b></size>"; float w = skL.CalcSize(new GUIContent(t)).x;
                GUI.color = new Color(1, 1, 1, 1 - k * 0.6f); Lbl(new Rect(p.x - w / 2, p.y - 14, w + 4, 30), t, skL); GUI.color = Color.white;
            }
            float te = Time.unscaledTime - gToastT;
            if (te < 1.4f && gToast != null)
            {
                SkToast(gToast, X0 + GW / 2, 512, Mathf.Clamp01((1.4f - te) / 0.3f));
            }
        }
        static Texture2D matTex;
        void MatIco(float x, float y, float s = 18) { ResTex(ref matTex, "junk/junk_chip_a", true); if (matTex != null) { var c = GUI.color; GUI.color = new Color(1, 1, 1, c.a); GUI.DrawTexture(new Rect(x, y, s, s), matTex); GUI.color = c; } }   // 장비 재료 아이콘 — 기존 부품 조각 그림 재사용
        /// <summary>맨 위 돈 옆 재료 — 그림 + 숫자 (작게)</summary>
        void GMatHead(Rect r)
        {
            MatIco(r.x + 4, r.center.y - 9, 18);
            Lbl(new Rect(r.x + 28, r.y, r.width - 28, r.height), Fit("<b>" + Col(HInk, string.Format(Loc.T("재료 {0}"), sim.S.gearMat)) + "</b>", 17, r.width - 30, skL, 12), skLM);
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
                foreach (int m in new[] { 1, 4 }) if (Btn(Col(gearMode == m ? HGold : HInk, Loc.T(GModeKo[m])), false, gearMode == m)) GSetMode(m);
            }
            else Lbl(new Rect(x + 4, r.y, 360, r.height), Col(GDim, Loc.T("강화 · 보급 상자")) + "  " + Col(HAmber, string.Format(Loc.T("{0}에서 열림"), SweepSim.ZoneName[2])), skLM);

            var gr = new Rect(r.xMax - 140, r.y, 140, r.height); bool gh = !modal && gr.Contains(Mp);
            SkRect(gr, gh ? new Color(0.12f, 0.18f, 0.27f) : SkTabBg, gh ? new Color(1f, 0.87f, 0.58f) : new Color(0.5f, 0.56f, 0.64f), 1);
            Lbl(gr, "<size=15><b>" + Col(HInk, (sim.M.cleanReady ? Loc.T("청산") : Loc.T("출동")) + " ▸") + "</b></size>", skC);
            if (!modal && Bt(gr, GUIContent.none, GUIStyle.none)) { gearOpen = false; Go(); }
        }
        void GSetMode(int m)
        {
            if (m == gearMode) return;
            gearMode = m; gfxKind = null; gBulkArmT = -9; OrbitSfx.Play("tick", 0.45f);
        }

        // ───────────────────────── 키 · 시험
        /// <summary>Esc — 깔린 카드 · 작업 화면 · 창 순서로 닫음. 썼으면 true</summary>
        bool GearKeys(UnityEngine.InputSystem.Keyboard kb)
        {
            if (kb == null) return false;
            if (GearOverlayUp)
            {
                if (ChoiceUp && kb.escapeKey.wasPressedThisFrame) GearClose();   // 보조 무기 고르기는 나중에 해도 된다 (11-23)
                else if (kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) GOverlayKey();
                return true;
            }
            if (!gearOpen || flow != 3 || !sim.R.over) return false;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (gearMode != 0) GSetMode(0);
                else GearClose();
                return true;
            }
            return false;
        }
        public void TestGear(int mode, int tab, int sel) { flow = 3; gearOpen = true; gearMode = mode; gearTab = tab; gearSel = sel; gBulkArmT = -9; gfxKind = null; gdItems = null; skMoney = sim.S.cash; }   // 에디터 캡처용
        public void TestGearBulkArm() { gBulkArmT = Time.unscaledTime; }   // 에디터 캡처용 — 「N개 분해 · 재료 +M」 확인 줄
    }
}
