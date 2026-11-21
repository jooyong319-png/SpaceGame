using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 보급 상자 (가게 진열대 자리 · 장비 화면 「보급 상자」) — 1 · 5 · 10회 · 상인 특가 1회 · 천장 게이지
    //    뽑으면 상자가 흔들리다 열리고 카드가 뒷면으로 깔림 (뒷면 색 = 등급 예고 · 금은은 반짝) → 눌러 한 장씩 · 모두 열기 (낮은 등급부터 · 금은 마지막에 크게)
    //    판 드롭 · 관문 첫 돌파 · 할부 완납 장비도 같은 카드로 (보관함에 새 번호가 생기면) · 보조 칸이 열리면 셋 중 하나
    public partial class SweepHud
    {
        List<GearItem> gdItems; float[] gdOpenAt; float gdT0, gdAllNext; bool gdBox, gdAll; string gdTitle;
        int gSeenMax = -1; SweepSim gSeenSim; SweepState gSeenS; int gChoiceHover = -1; bool starterMainUp, gStorageAfterChoice;
        readonly HashSet<int> gResultShown = new HashSet<int>();
        bool GRewardPending { get { if (sim?.S.gear == null) return false; foreach (var it in sim.S.gear) if (it.id > gSeenMax && !gResultShown.Contains(it.id)) return true; foreach (var it in sim.S.gearInbox) if (it.id > gSeenMax && !gResultShown.Contains(it.id)) return true; return false; } }
        bool ChoiceUp => sim.S.gearChoices != null && sim.S.gearChoices.Count > 0 && sim.R.over && flow >= 2 && !sim.M.careerOpen && !sim.M.won && gdItems == null && !GRewardPending && !BillUp && !OfferUp && !loanOpen && !newsOpen && !settingsOpen;
        bool StarterMainVisible => starterMainUp && sim.S.hired && !hireOpen && openT < 0;
        public bool GearOverlayUp => sim != null && (gdItems != null || ChoiceUp || StarterMainVisible);
        int GMaxId() { int m = 0; foreach (var it in sim.S.gear) m = Mathf.Max(m, it.id); foreach (var it in sim.S.gearInbox) m = Mathf.Max(m, it.id); return m; }
        float GDealDur(int r) => r == 3 ? 1.1f : r == 2 ? 0.7f : r == 1 ? 0.5f : 0.36f;
        static float GAllGap(int r) => r == 3 ? 0.9f : r == 2 ? 0.45f : r == 1 ? 0.32f : 0.22f;

        void GDealStart(List<GearItem> items, string title, bool box)
        {
            if (items == null || items.Count == 0) return;
            var l = new List<GearItem>(items); l.Sort((a, b) => a.rarity != b.rarity ? a.rarity.CompareTo(b.rarity) : a.id.CompareTo(b.id));
            gdItems = l; gdOpenAt = new float[l.Count]; for (int i = 0; i < l.Count; i++) gdOpenAt[i] = -1;
            gdT0 = Time.unscaledTime; gdBox = box && !reduceMotion; gdAll = false; gdTitle = title;
        }
        float GDealStartT => gdT0 + (gdBox ? 1.9f : 0.2f);
        void GOpenCard(int i)
        {
            if (gdItems == null || i < 0 || i >= gdItems.Count || gdOpenAt[i] >= 0) return;
            gdOpenAt[i] = Time.unscaledTime; var it = gdItems[i];
            OrbitSfx.Play(it.rarity >= 2 ? "supply" : "tick", it.rarity >= 2 ? 0.8f : 0.5f, 0.02f, 0.05f * it.rarity);
            if (it.rarity == 3) OrbitSfx.Play("launch", 0.5f);
        }
        bool GDealAllOpen { get { if (gdItems == null) return true; foreach (var t in gdOpenAt) if (t < 0) return false; return true; } }
        /// <summary>다 열렸고 뒤집기 연출도 끝남 · 마지막 금 카드가 열리기 전에 「보관함으로」 가 먼저 떴다 (11-22)</summary>
        bool GDealSettled { get { if (!GDealAllOpen) return false; if (gdItems == null) return true; float now = Time.unscaledTime; for (int i = 0; i < gdItems.Count; i++) if (now - gdOpenAt[i] < GDealDur(gdItems[i].rarity)) return false; return true; } }
        int gNewIdx, gNewTot;   // 새 장비 카드 순서 「1/2」 (한 장씩 이어 뜸)
        void GDealClose()
        {
            int tab = gdItems != null && gdItems.Count > 0 ? gdItems[0].kind < SweepSim.GearSubFirst ? 0 : gdItems[0].kind < SweepSim.GearPartFirst ? 1 : gdItems[0].kind - SweepSim.GearPartFirst + 2 : gearTab;
            gdItems = null; gdAll = false;
            gearTab = tab;
            if (GRewardPending) return;
            if (sim.S.gearChoices.Count > 0) { gStorageAfterChoice = true; return; }
            GOpenStorage();
        }
        void GOpenStorage() { if (flow != 3) GoFlow(3); GearOpenWin(gearTab); gearMode = 0; }
        void GOverlayKey()
        {
            if (gdItems != null)
            {
                if (Time.unscaledTime < GDealStartT) { gdBox = false; gdT0 = Time.unscaledTime - 0.2f; return; }
                if (!GDealAllOpen) { if (!gdAll) GOpenAllStart(); } else GDealClose();
            }
        }
        void GOpenAllStart() { gdAll = true; int nx = GNextClosed(); gdAllNext = Time.unscaledTime + (nx >= 0 ? GAllGap(gdItems[nx].rarity) * 0.5f : 0); }
        int GNextClosed() { if (gdItems == null) return -1; for (int i = 0; i < gdOpenAt.Length; i++) if (gdOpenAt[i] < 0) return i; return -1; }

        /// <summary>새 장비 감시 — 보관함 · 대기함에 처음 보는 번호가 생기면 카드로 보여 줌 (판 드롭 · 관문 첫 돌파 · 할부 완납). 상자 · 합성 · 고르기는 그 자리에서 번호를 올려 겹치지 않게</summary>
        void GearWatch()
        {
            if (sim == null || sim.S.gear == null) return;
            if (gSeenSim != sim || gSeenS != sim.S) { gSeenSim = sim; gSeenS = sim.S; gSeenMax = GMaxId(); gResultShown.Clear(); if (resultGearDrop != null) gResultShown.Add(resultGearDrop.id); return; }
            if (!sim.R.over || flow < 2 || flow == 1 || sim.M.careerOpen || sim.M.won || gdItems != null || starterMainUp || OfferUp || BillUp || loanOpen || newsOpen || settingsOpen || dlgId != null) return;
            int m = GMaxId(); if (m <= gSeenMax) return;   // 기준은 회사(S)마다 새로 — 파산하면 번호가 1부터라 새 장비 카드를 건너뛰었다 (11-21)
            GearItem next = null;
            foreach (var it in sim.S.gear) if (it.id > gSeenMax && !gResultShown.Contains(it.id) && (next == null || it.id < next.id)) next = it;
            foreach (var it in sim.S.gearInbox) if (it.id > gSeenMax && !gResultShown.Contains(it.id) && (next == null || it.id < next.id)) next = it;
            gSeenMax = next?.id ?? m;
            if (next != null)
            {   // 둘 이상 이어 뜨면 순서를 보임 · 파란 장비 뒤 설명 없이 보라 장비로 바뀌었다 (11-22)
                int rem = 0;
                foreach (var it in sim.S.gear) if (it.id > next.id && !gResultShown.Contains(it.id)) rem++;
                foreach (var it in sim.S.gearInbox) if (it.id > next.id && !gResultShown.Contains(it.id)) rem++;
                if (gNewIdx >= gNewTot || gNewIdx + 1 + rem != gNewTot) { gNewIdx = 1; gNewTot = 1 + rem; } else gNewIdx++;   // 이어지는 줄이 아니면 새로 셈
                string tt = gNewTot > 1 ? Loc.T("새 장비") + "  " + gNewIdx + "/" + gNewTot : Loc.T("새 장비");
                GDealStart(new List<GearItem> { next }, tt, false); OrbitSfx.Play("supply", 0.7f);
            }
        }
        void GearOverlay()
        {
            if (sim == null) return;
            SkStyles();
            if (StarterMainVisible) { GStarterMainDraw(); return; }
            if (gdItems != null) { GDealDraw(); return; }
            if (ChoiceUp) GChoiceDraw();
        }

        /// <summary>뽑기 · 개봉 화면 뒤 — 위아래 여백(oy)까지 짙게 덮는다</summary>
        void GachaShade() { GUI.color = new Color(0.016f, 0.024f, 0.045f, 0.95f); GUI.DrawTexture(new Rect(-4, -oy - 4, vw + 8, RefH + oy * 2 + 8), white); GUI.color = Color.white; }
        void GStarterMainDraw()
        {
            var ev = Event.current; float cx = ox + 480, cw = 236, ch = 312, gap = 26;
            GachaShade();
            Lbl(new Rect(cx - 400, 40, 800, 36), "<size=26><b>" + Col(HGold, Loc.T("주포 선택")) + "</b></size>", skC);   // 셋 중 하나 고르는 화면인지 · 고르면 바로 출동 (11-22)
            Lbl(new Rect(cx - 400, 78, 800, 24), "<size=16>" + Col(HInk, Loc.T("하나 선택") + " · " + Loc.T("바로 출동")) + "</size>", skC);
            for (int i = 0; i < 3; i++)
            {
                var it = new GearItem { kind = i, rarity = 0, level = 1 };
                var r = new Rect(cx - (3 * cw + 2 * gap) / 2 + i * (cw + gap), 140, cw, ch);
                bool hov = r.Contains(Mp); if (hov) { r.y -= 6; Frame(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), SkGold, 2); }
                GStarterCard(r, it);
                if (Bt(r, GUIContent.none, GUIStyle.none) && sim.GearChooseStarterMain(i))
                {
                    sim.M.flags.Add("gear:starter"); starterMainUp = false; OrbitSfx.Play("buy", 0.9f); GSave(); Go(); return;
                }
            }
        }

        void GStarterCard(Rect r, GearItem it)
        {
            SkRect(r, SkPanel, RarCol[it.rarity], 2);
            Lbl(new Rect(r.x + 16, r.y + 21, r.width - 32, 30), Fit("<b>" + Col(HInk, GName(it)) + "</b>", 20, r.width - 32, skC, 12), skC);
            float iconSize = 130, iconY = r.y + 71;
            SkFill(new Rect(r.center.x - 71, iconY - 6, 142, 142), new Color(0.03f, 0.045f, 0.08f, 0.94f));
            Frame(new Rect(r.center.x - 71, iconY - 6, 142, 142), RarCol[it.rarity], 1);
            GIconAt(new Rect(r.center.x - iconSize / 2, iconY, iconSize, iconSize), it);
            Lbl(new Rect(r.x + 20, r.y + 220, r.width - 40, 28), Fit(Col(HDim, Loc.T("위력")) + "  <b>" + Col(RarHex(it.rarity), GPowNum(it)) + "</b>", 17, r.width - 40, skC, 11), skC);
            string[] traits = { Loc.T("관통 · 묵직한 한 발"), Loc.T("연쇄 번개"), Loc.T("추적 · 폭발 범위") };
            var b = new Rect(r.x + 20, r.yMax - 50, r.width - 40, 30);
            Lbl(b, Fit(Col(HInk, traits[it.kind]), 16, b.width, skC, 11), skC);
        }

        // ───────────────────────── 카드 뒷면
        void GBack(Rect r, int rar, float a, bool hov)
        {
            var c0 = GUI.color; float now = Time.unscaledTime;
            CardShadow(r, a);
            if (rar >= 2)
            {   // 은 · 금 — 숨쉬는 빛
                float p = 0.5f + 0.5f * Mathf.Sin(now * (rar == 3 ? 4.2f : 3.4f));
                Color gc = rar == 3 ? new Color(1f, 0.81f, 0.35f) : new Color(0.86f, 0.9f, 0.96f);
                GUI.color = new Color(gc.r, gc.g, gc.b, (rar == 3 ? 0.18f + 0.16f * p : 0.12f + 0.12f * p) * a);
                GUI.DrawTexture(r, texDisc);
            }
            GUI.color = new Color(1, 1, 1, a);
            var tex = rar == 3 ? GTex("back_3_shine_" + (Mathf.FloorToInt(now * 7) % 4)) : GTex("back_" + rar);
            GCrop(r, tex, GBackBox, rar);
            if (rar >= 1 && !reduceMotion)
            {   // 빛 줄이 비스듬히 지나감 (동 · 은 · 금)
                float cyc = rar == 3 ? 1.8f : rar == 2 ? 2.2f : 2.8f, k = (now % cyc) / cyc;
                if (k < 0.55f)
                {
                    GUI.BeginGroup(r);
                    float bx = Mathf.Lerp(-r.width * 0.5f, r.width * 1.3f, k / 0.55f), bw = r.width * 0.22f, sa = (rar == 1 ? 0.22f : 0.4f) * a;
                    for (int i = 0; i < 8; i++)
                    {
                        float f = i / 7f, al = sa * (1 - Mathf.Abs(f - 0.5f) * 2);
                        GUI.color = new Color(1, 1, 1, al);
                        for (float yy = 0; yy < r.height; yy += 4) GUI.DrawTexture(new Rect(bx + f * bw - yy * 0.35f, yy, bw / 8 + 1, 4), white);
                    }
                    GUI.EndGroup();
                }
            }
            if (hov) Frame(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(1, 1, 1, 0.8f * a), 2);
            GUI.color = c0;
        }

        // ───────────────────────── 깔린 카드
        void GDealDraw()
        {
            var ev = Event.current; float now = Time.unscaledTime, t = now - gdT0; int n = gdItems.Count;
            GachaShade();
            float cx = ox + 480;
            int best = 0; foreach (var it in gdItems) best = Mathf.Max(best, it.rarity);
            Lbl(new Rect(cx - 400, 26, 800, 32), "<size=22><b>" + Col(HInk, gdTitle) + "</b></size>", skC);
            if (gdBox && now < GDealStartT)
            {   // 상자 — 점점 세게 흔들리다 열림 · 틈으로 가장 좋은 등급 빛이 샘
                float q = Mathf.Clamp01(t / 1.7f); var bc = new Vector2(cx, 300); var col = RarCol[best];
                float amp = 2 + 5 * q, ang = Mathf.Sin(t * (14 + 10 * q)) * amp, lift = -Mathf.Abs(Mathf.Sin(t * 9)) * 8 * q;
                GUI.color = new Color(col.r, col.g, col.b, 0.15f + 0.6f * q * q); float gr = 120 + 160 * q * q; GUI.DrawTexture(new Rect(bc.x - gr, bc.y - gr, gr * 2, gr * 2), texDisc); GUI.color = Color.white;
                var m0 = GUI.matrix; GUIUtility.RotateAroundPivot(t < 1.7f ? ang : 0, bc);
                var bt = t < 0.8f ? GTex("box_closed") : t < 1.5f ? GTex("box_glow") : t < 1.75f ? GTex("box_mid") : GTex("box_open");
                if (bt != null) GUI.DrawTexture(new Rect(bc.x - 128, bc.y - 128 + lift, 256, 256), bt);
                GUI.matrix = m0;
                if (t > 1.7f) GRing(bc, best, (t - 1.7f) / 0.2f, 300);
                if (Bt(new Rect(-4, -oy - 4, vw + 8, RefH + oy * 2 + 8), GUIContent.none, GUIStyle.none)) { gdBox = false; gdT0 = now - 0.2f; }
                return;
            }
            // 자리
            float cw, ch, gap = 14; int cols = n;
            if (n == 1) { cw = 252; ch = 330; }
            else if (n <= 5) { cw = 150; ch = 200; }
            else { cw = 134; ch = 178; cols = 5; gap = 16; }
            int rows = Mathf.CeilToInt(n / (float)cols); float tw = cols * cw + (cols - 1) * gap, th = rows * ch + (rows - 1) * 18;
            float x0 = cx - tw / 2, y0 = 306 - th / 2;
            if (gdAll && now >= gdAllNext) { int nx = GNextClosed(); if (nx < 0) gdAll = false; else { GOpenCard(nx); int n2 = GNextClosed(); gdAllNext = now + (n2 >= 0 ? GAllGap(gdItems[n2].rarity) : 0); } }
            float ds = GDealStartT;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < n; i++)
                {
                    var it = gdItems[i]; float oa = gdOpenAt[i]; float dur = GDealDur(it.rarity), k = oa < 0 ? -1 : (now - oa) / dur;
                    bool big = it.rarity == 3 && k >= 0 && k < 1.6f;
                    if ((pass == 1) != big) continue;                                            // 크게 뒤집히는 금은 맨 위에
                    var r = new Rect(x0 + (i % cols) * (cw + gap), y0 + (i / cols) * (ch + 18), cw, ch);
                    float di = (now - ds - i * 0.07f) / 0.35f; if (di <= 0) continue; di = Mathf.Clamp01(di);
                    float e = 1 - (1 - di) * (1 - di), sc = Mathf.Lerp(0.6f, 1, e); float a = e;
                    r = new Rect(r.center.x - cw * sc / 2, r.center.y - ch * sc / 2 - 70 * (1 - e), cw * sc, ch * sc);
                    bool hov = oa < 0 && r.Contains(Mp) && di >= 1;
                    if (hov) r.y -= 4;
                    if (oa < 0) { GBack(r, it.rarity, a, hov); if (di >= 1 && Bt(r, GUIContent.none, GUIStyle.none)) GOpenCard(i); continue; }
                    // 뒤집기 — 금은 들려 커졌다 내려앉음
                    float kk = Mathf.Clamp01(k), lift = 0, grow = 1;
                    if (it.rarity == 3) { lift = -Mathf.Sin(kk * Mathf.PI) * 28; grow = 1 + 0.08f * Mathf.Sin(kk * Mathf.PI); }
                    else if (it.rarity == 2) { lift = -Mathf.Sin(kk * Mathf.PI) * 30; grow = 1 + 0.2f * Mathf.Sin(kk * Mathf.PI); }
                    var rr = new Rect(r.center.x - r.width * grow / 2, r.center.y - r.height * grow / 2 + lift, r.width * grow, r.height * grow);
                    float sx = Mathf.Abs(Mathf.Cos(kk * Mathf.PI));
                    var fr = new Rect(rr.center.x - rr.width * sx / 2, rr.y, rr.width * sx, rr.height);
                    var col = RarCol[it.rarity];
                    if (kk >= 0.5f && it.rarity >= 1)
                    {
                        float ga = Mathf.Clamp01((k - 0.5f) / 0.4f) * (it.rarity == 3 ? 1 : 0.7f) * (k < 2.5f ? 1 : 0.5f + 0.5f * Mathf.Clamp01(3 - k));
                        if (it.rarity == 3 && k < 1.1f) { GUI.BeginGroup(rr); GRays(new Vector2(rr.width / 2, rr.height / 2), SkGold, 0.28f * ga, 90); GUI.EndGroup(); }
                        GUI.color = new Color(col.r, col.g, col.b, 0.18f * ga); GUI.DrawTexture(new Rect(rr.x - rr.width * 0.05f, rr.y - rr.height * 0.04f, rr.width * 1.1f, rr.height * 1.08f), texDisc); GUI.color = Color.white;
                    }
                    if (k >= 0.5f && k < 1.3f) GRing(rr.center, it.rarity, (k - 0.5f) / 0.8f, it.rarity == 3 ? 260 : 160, 0.8f);
                    if (it.rarity >= 1) GSparks(rr.center, col, (k - 0.5f) / 1.2f, it.rarity == 3 ? 30 : it.rarity == 2 ? 14 : 6, it.rarity == 3 ? 260 : 140, it.rarity == 3 ? 7 : 5);
                    if (kk < 0.5f) GBack(fr, it.rarity, 1, false); else GCard(fr, it, null);
                    if (it.rarity == 3 && k >= 0.5f && k < 0.56f) game.shake = Mathf.Max(game.shake, 0.16f);
                }
            // 아래 단추
            if (now < ds + n * 0.07f + 0.3f) return;
            var br = new Rect(cx - 110, 540, 220, 42);
            if (!GDealAllOpen)
            {
                GBtn(br, gdAll ? Loc.T("여는 중") : n == 1 ? Loc.T("열기") : Loc.T("모두 열기"), gdAll ? 0 : 3, false, () => GOpenAllStart(), 18);
                return;
            }
            if (!GDealSettled) return;   // 마지막 카드 뒤집기가 끝난 뒤 단추
            if (sim.S.gearInbox.Count > 0) Lbl(new Rect(cx - 300, 508, 600, 22), "<size=14>" + Col(HAmber, Loc.T("보관함 가득") + " · " + string.Format(Loc.T("대기 {0}"), sim.S.gearInbox.Count)) + "</size>", skC);
            if (n == 1 && !gdBox && sim.S.gear.Contains(gdItems[0]) && !GEquipped(gdItems[0]))
            {   // 하나 — 바로 끼기
                var it = gdItems[0]; int ts = GTargetSlot(it); bool can = ts >= 0 && GSlotOpen(ts);
                var b1 = new Rect(cx - 226, 540, 220, 42); var b2 = new Rect(cx + 6, 540, 220, 42);
                GBtn(b1, GCounter(it) != null ? Loc.T("교체") : Loc.T("끼기"), can ? 3 : 0, false, () => { if (sim.GearEquip(it.id, ts)) { OrbitSfx.Play("buy", 0.8f); GSave(); } GDealClose(); }, 18);
                GBtn(b2, Loc.T("보관함으로"), 1, false, () => GDealClose(), 18);
                return;
            }
            GBtn(br, Loc.T("보관함으로"), 3, false, () => GDealClose(), 18);
        }

        // ───────────────────────── 보조 칸이 열림 — 셋 중 하나
        void GChoiceDraw()
        {
            var ev = Event.current; var list = sim.S.gearChoices; float now = Time.unscaledTime;
            GachaShade();
            float cx = ox + 480;
            Lbl(new Rect(cx - 400, 26, 800, 34), "<size=24><b>" + Col(HGold, Loc.T("보조 무기 칸 열림")) + "</b></size>", skC);
            Lbl(new Rect(cx - 400, 60, 800, 24), "<size=15>" + Col(HInk, Loc.T("하나 선택")) + "</size>", skC);
            int n = list.Count; float cw = 236, ch = 312, gap = 26, x0 = cx - (n * cw + (n - 1) * gap) / 2, y0 = 112;
            gChoiceHover = -1;
            for (int i = 0; i < n; i++)
            {
                var it = list[i]; var r = new Rect(x0 + i * (cw + gap), y0, cw, ch);
                bool hov = r.Contains(Mp); if (hov) { gChoiceHover = i; r.y -= 6; Frame(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), SkGold, 2); }
                GCard(r, it, null);
                var b = new Rect(r.x + 20, r.yMax + 16, r.width - 40, 40);
                SkRect(b, hov ? SkAmber : SkTile, hov ? SkAmber : SkCanEdge, 2);
                Lbl(b, Fit("<b>" + Col(hov ? HDark : HInk, Loc.T("빈 칸에 장착")) + "</b>", 16, b.width - 10, skC, 10), skC);   // 새로 열린 빈 보조 칸에 들어감 (Sim GearChoose · 바꾸는 것 없음) · 무엇이 바뀌는지 안 읽혔다 (11-22)
                if (Bt(new Rect(r.x, r.y, r.width, b.yMax - r.y), GUIContent.none, GUIStyle.none))
                {
                    int id = it.id;
                    if (sim.GearChoose(id)) { gSeenMax = GMaxId(); OrbitSfx.Play("buy", 0.9f); game.shake = Mathf.Max(game.shake, 0.06f); GSave(); if (gStorageAfterChoice) { gStorageAfterChoice = false; GOpenStorage(); } }
                    return;
                }
            }
        }

        // ───────────────────────── 보급 상자 판 (장비 화면 · 떠돌이 상인 공용)
        float gBoxBuyT = -9;
        void GBoxPanel(Rect a, bool merchant, bool modal)
        {
            var S = sim.S; float now = Time.unscaledTime;
            float lw = a.width * 0.5f; var bc = new Vector2(a.x + lw * 0.5f + 10, a.y + a.height * 0.42f);
            // 상자 — 가만히 숨쉼 · 마우스 올리면 살짝 흔들림
            bool open = GearWorkshop;
            float wob = reduceMotion ? 0 : Mathf.Sin(now * 1.7f) * 1.2f;
            GUI.color = new Color(1f, 0.75f, 0.35f, open ? 0.16f + 0.06f * Mathf.Sin(now * 2) : 0.05f); GUI.DrawTexture(new Rect(bc.x - 190, bc.y - 180, 380, 360), texDisc); GUI.color = Color.white;
            var m0 = GUI.matrix; GUIUtility.RotateAroundPivot(wob, bc);
            var bt = GTex("box_closed"); if (bt != null) { GUI.color = open ? Color.white : new Color(0.45f, 0.48f, 0.55f); GUI.DrawTexture(new Rect(bc.x - 112, bc.y - 120, 224, 224), bt); GUI.color = Color.white; }
            GUI.matrix = m0;
            // 등급 확률 막대 (일반 · 희귀 · 영웅 · 전설)
            {
                float[] w = sim.Frontier < SweepSim.GearLegendFrom ? new[] { 72f, 23f, 5f, 0f } : new[] { 72f, 23f, 4.5f, 0.5f }; float bw = 260, bx = bc.x - bw / 2, by = bc.y + 118, tot = 100, x = bx;
                for (int i = 0; i < 4; i++) { if (w[i] <= 0) continue; float ww = Mathf.Max(6, bw * w[i] / tot) - (i < 3 ? 3 : 0); if (i == 3 || i == 2 && w[3] <= 0) ww = bx + bw - x; SkFill(new Rect(x, by, ww, 10), RarCol[i]); x += ww + 3; }
                bool legLock = sim.Frontier < SweepSim.GearLegendFrom;   // 전설 조건은 전설 확률 자리에 (따로 떨어져 있었다 11-22)
                string P(string v) => "<b>" + Col(HInk, v) + "</b>";   // 확률 숫자 · 작고 어두워 안 읽혔다 (gear-50 · rv-09 검수 2차 11-22)
                string lt = Col(RarHex(0), Parts.RarName[0]) + " " + P("72%") + "   " + Col(RarHex(1), Parts.RarName[1]) + " " + P("23%") + "   " + Col(RarHex(2), Parts.RarName[2]) + " " + P(w[2].ToString("0.#") + "%") + "   " + (legLock ? Col(RarHex(3), Loc.T("전설 · 카이퍼부터")) : Col(RarHex(3), Parts.RarName[3]) + " " + P(w[3].ToString("0.#") + "%"));
                Lbl(new Rect(bx - 60, by + 14, bw + 120, 24), Fit(lt, 16, bw + 120, skC, 11), skC);
            }
            // 천장 게이지 — 전설까지
            {
                var gr = new Rect(bc.x + 160, bc.y - 120, 16, 230); float k = Mathf.Clamp01(S.gearNoLegend / 100f);
                SkRect(gr, SkBox, SkLine, 1); SkFill(new Rect(gr.x + 2, gr.yMax - 2 - (gr.height - 4) * k, gr.width - 4, (gr.height - 4) * k), SkGold);
                Lbl(new Rect(gr.center.x - 50, gr.y - 22, 100, 18), Fit(Col(RarHex(3), Loc.T("전설 보장")), 12, 100, skC, 9), skC);   // 100회 안에 전설 확정 (Sim gearNoLegend) · 막대 뜻을 몰랐다 (11-22)
                Lbl(new Rect(gr.center.x - 40, gr.yMax + 4, 80, 18), "<size=12>" + Col(HDim, S.gearNoLegend + "/100") + "</size>", skC);
            }
            // 오른쪽 — 단추
            float rx = a.x + lw + 30, rw = a.xMax - rx - 10, y = a.y + 30;
            if (!open)
            {
                var lr = new Rect(rx, y + 120, rw, 90); SkDash(lr, new Color(0.24f, 0.31f, 0.43f));
                string zt = Col(HAmber, string.Format(Loc.T("{0}에서 열림"), SweepSim.ZoneName[2])); float zw = skL.CalcSize(new GUIContent("<size=18>" + zt + "</size>")).x;
                Padlock(new Vector2(lr.center.x - zw / 2 - 20, lr.center.y - 7), 1.8f, SkAmber); Lbl(new Rect(lr.center.x - zw / 2, lr.y, zw + 8, lr.height), "<size=18>" + zt + "</size>", skLM);
                return;
            }
            bool sale = merchant && sim.ShopOpen && !S.gearMerchantUsed;
            if (merchant && sim.ShopOpen)
            {
                var sr = new Rect(rx, y, rw, 70);
                SkRect(sr, sale ? new Color(0.114f, 0.102f, 0.078f) : SkPanel, sale ? SkAmber : SkLine, 2);
                Lbl(new Rect(sr.x + 14, sr.y + (sale ? 8 : 0), 120, sale ? 26 : sr.height), Fit("<b>" + Col(sale ? HAmber : HDim, Loc.T("특가 상자")) + "</b>", 17, 120, skLM, 10), skLM);
                if (sale)
                {
                    double p1 = sim.GearBoxPrice(1), ps = sim.GearBoxPrice(1, true);
                    var b = new Rect(sr.x + 138, sr.y + 10, sr.width - 150, 50);
                    GBoxBtn(b, 1, ps, p1, 1, true, modal);   // 정가는 단추 안에 그어 둠 · 아래 1회 단추와 값 차이가 단추만으론 안 보였다 (11-22)
                    Lbl(new Rect(sr.x + 16, sr.y + 36, 120, 20), Fit(Col(HDim, Loc.T("1회 한정")), 13, 118, skL, 9), skL);
                }
                else Lbl(new Rect(sr.x, sr.y, sr.width - 16, sr.height), "<size=14>" + Col(HDim, Loc.T("사용 완료")) + "</size>", new GUIStyle(skLM) { alignment = TextAnchor.MiddleRight });
                y += 86;
            }
            else y += 20;
            GBoxBtn(new Rect(rx, y, rw, 62), 1, sim.GearBoxPrice(1), 0, 1, false, modal); y += 76;
            GBoxBtn(new Rect(rx, y, rw, 62), 5, sim.GearBoxPrice(5), 0, 5, false, modal); y += 64;
            Lbl(new Rect(rx + 4, y, rw, 18), Fit(Col(HDim, string.Format(Loc.T("{0} 이상 1 보장"), Parts.RarName[1])), 12, rw - 4, skL, 9), skL); y += 26;
            GBoxBtn(new Rect(rx, y, rw, 62), 10, sim.GearBoxPrice(10), 0, 10, false, modal); y += 64;
            Lbl(new Rect(rx + 4, y, rw, 18), Fit(Col(HDim, string.Format(Loc.T("{0} 이상 1 보장"), Parts.RarName[2])), 12, rw - 4, skL, 9), skL); y += 26;
            if (sim.GearStoredCount + 10 > SweepSim.GearCapacity) Lbl(new Rect(rx + 4, y, rw, 18), Fit(Col(HAmber, Loc.T("보관함 가득 · 넘친 장비는 대기")), 12, rw - 4, skL, 9), skL);
        }
        void GBoxBtn(Rect b, int cntN, double price, double was, int n, bool merchant, bool modal)
        {
            string cnt = string.Format(Loc.T("{0}회"), cntN);
            bool can = sim.S.cash >= price && price > 0, hv = !modal && can && b.Contains(Mp);
            SkRect(b, can ? (hv ? new Color(1f, 0.8f, 0.45f) : SkAmber) : new Color(0, 0, 0, 0), can ? SkAmber : SkLine, 2);
            string hx = can ? HDark : HDim;
            string pt = KNum.ShortDec(price);
            string t = "<size=20><b>" + Col(hx, cnt) + "</b></size>   <size=20><b>" + Col(hx, pt) + "</b></size>";
            string wt = was > 0 ? "<size=17><b>" + Col(can ? "2e1e03" : "d0d8e4", KNum.ShortDec(was)) + "</b></size>" : null; float ww = wt != null ? skL.CalcSize(new GUIContent(wt)).x : 0;
            var mr = wt != null ? new Rect(b.x, b.y, b.width - ww - 14, b.height) : b;   // 정가가 있으면 본 값은 왼쪽 몫에 (겹치지 않게)
            Lbl(mr, Fit(t, 20, mr.width - 16, skC, 11), skC);
            if (wt != null)
            {   // 원래 값 — 그어 둠 · 14 · 갈색은 금빛 바탕에 묻혀 17 · 진하게 (검토 gear-50 3차 11-22)
                Lbl(new Rect(b.xMax - ww - 12, b.center.y - 14, ww + 4, 28), wt, skL); SkFill(new Rect(b.xMax - ww - 12, b.center.y - 1, ww + 2, 2), can ? new Color(0.18f, 0.12f, 0.02f) : new Color(0.82f, 0.85f, 0.9f));
            }
            if (!can && price > 0) Lbl(new Rect(b.x, b.yMax - 18, b.width - 10, 16), "<size=11>" + Col(HDim, Loc.T("돈 부족")) + "</size>", skR);
            if (!modal && Bt(b, GUIContent.none, GUIStyle.none))
            {
                if (!can) { OrbitSfx.Play("clank", 0.35f, 0.05f, 0f); return; }
                var got = sim.GearDraw(n, merchant);
                if (got == null) { GToast(Loc.T("뽑기 불가")); return; }
                gSeenMax = GMaxId(); gBoxBuyT = Time.unscaledTime;
                skSpentTxt = "-" + KNum.ShortDec(price); skSpentT = Time.unscaledTime;
                GDealStart(got, Loc.T("보급 상자") + " " + cnt, true); OrbitSfx.Play("supply", 0.8f); GSave();
            }
        }
        /// <summary>떠돌이 상인 방 — 진열대 자리에 보급 상자 (특가 1회 포함)</summary>
        void GearShopRoom()
        {
            SkStyles(); var S = sim.S;
            GUI.color = Th.room; GUI.DrawTexture(new Rect(0, 0, vw, RefH), white);
            GUI.color = Th.scan; for (float yy = 0; yy < RefH; yy += 4) GUI.DrawTexture(new Rect(0, yy, vw, 1), white);
            GUI.color = Color.white;
            float X0 = ox + 34, W = 892; bool modal = ModalUp;
            var hd = new Rect(X0, 22, W, 46);
            string ttl = "<size=22><b>" + Col("ffdf95", Loc.T("떠돌이 상인")) + "</b></size>"; float ttlW = skL.CalcSize(new GUIContent(ttl)).x;
            Lbl(new Rect(hd.x, hd.y + 4, ttlW + 4, 34), ttl, skL);
            {
                int mx = Mathf.Max(1, sim.MerchantStayMax), on = Mathf.Clamp(S.merchantStay, 0, mx); float px = hd.x + ttlW + 18, py = hd.y + 16;
                for (int i = 0; i < mx; i++) { var pr = new Rect(px + i * 18, py, 12, 12); if (i < on) SkFill(pr, ShopAmber2); else Frame(pr, new Color(0.25f, 0.32f, 0.54f), 2); }
                string st = on >= 2 ? string.Format(Loc.T("{0}판 뒤 출항"), on) : Loc.T("다음 출동 때 출항");
                Lbl(new Rect(px + mx * 18 + 4, py - 5, 220, 22), "<size=12>" + Col(InkHex.TrimStart('#'), st) + "</size>", skL);
            }
            string money = "<size=20><b>" + Col("ffdf95", KNum.ShortDec(S.cash)) + "</b></size>"; float moneyW = skR.CalcSize(new GUIContent(money)).x;
            Lbl(new Rect(hd.x, hd.y + 8, hd.width, 30), money, skR); OrbIco(hd.xMax - moneyW - 24, hd.y + 15, 16);
            var pr2 = new Rect(X0, 80, W, 430); SkRect(pr2, new Color(0.067f, 0.102f, 0.2f, 0.85f), ShopLine, 2);
            Lbl(new Rect(pr2.x + 18, pr2.y + 12, 400, 24), "<size=17><b>" + Col(HInk, Loc.T("보급 상자")) + "</b></size>", skL);
            GBoxPanel(new Rect(pr2.x + 10, pr2.y + 20, pr2.width - 20, pr2.height - 30), true, modal);
            var bk = new Rect(X0 + W - 140, 520, 140, 38);
            SkRect(bk, new Color(0.059f, 0.184f, 0.2f), ShopTeal2, 2); Lbl(bk, "<size=15>" + Col("5fe0d0", Loc.T("조종실로")) + "</size>", skC);
            if (!modal && Bt(bk, GUIContent.none, GUIStyle.none)) { GoFlow(2); OrbitSfx.Play("tick", 0.6f); }
            var gb = new Rect(X0, 520, 180, 38);
            if (!modal && BpBtn(gb, "<size=15>" + Loc.T("장비") + " ▸" + (sim.GearNewCount > 0 ? "  " + Col(HAmber, "● " + sim.GearNewCount) : "") + "</size>", true)) { GoFlow(3); GearOpenWin(); }
        }

        // ───────────────────────── 시험
        public void TestGearClose() { gearOpen = false; gdItems = null; gfxKind = null; }   // 에디터 캡처용
        public void TestGearDeal(int[] rars, bool box)   // 에디터 캡처용 — 정한 등급으로 상자 한 번
        {
            var l = new List<GearItem>();
            for (int i = 0; i < rars.Length; i++) { var it = sim.GearCreate((i * 5 + 3) % SweepSim.GearNames.Length, rars[i]); sim.GearReceive(it); l.Add(it); }
            gSeenMax = GMaxId(); GDealStart(l, Loc.T("보급 상자") + " " + string.Format(Loc.T("{0}회"), rars.Length), box);
        }
        public void TestGearOpenAll() { if (gdItems != null) { gdBox = false; GOpenAllStart(); } }   // 에디터 캡처용
        public void TestGearFill() { int k = 0; while (sim.GearStoredCount < SweepSim.GearCapacity) { var it = sim.GearCreate(k++ % SweepSim.GearNames.Length, k % 7 == 0 ? 2 : k % 3 == 0 ? 1 : 0); it.isNew = false; sim.GearReceive(it); } for (int i = 0; i < 2; i++) sim.GearReceive(sim.GearCreate(8 + i, 2 + i)); gSeenMax = GMaxId(); }   // 에디터 캡처용
        public void TestGearChoice() { sim.S.gearChoices.Clear(); foreach (int k in new[] { 9, 11, 12 }) sim.S.gearChoices.Add(sim.GearCreate(k, 1)); gSeenSim = sim; gSeenMax = GMaxId(); }   // 에디터 캡처용
        public void TestGearDrop() { gSeenSim = sim; gSeenMax = GMaxId(); var it = sim.GearCreate(4, 2); sim.GearReceive(it); }   // 에디터 캡처용 — 판 드롭 하나 (관문 · 금고)
    }
}
