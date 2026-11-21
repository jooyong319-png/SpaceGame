using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;
using Card = SalvageRun.Orbit.Sim.SweepSim.SkillCard;
using CSt = SalvageRun.Orbit.Sim.SweepSim.CardSt;

namespace SalvageRun.Orbit
{
    // 🃏 정비소 스킬 창 (사장님 승인 시안 skills-ux.html 11-18)
    //    맨 위 돈 + 6탭(지금 살 수 있는 수 점) · 왼쪽 현재 빌드 · 가운데 카드 격자 하나 (추천 1장 금테 → 살 수 있음 싼 순 → 돈 모자람 → 잠김) · 보유 줄 · 다른 행성에서 열림 줄
    //    카드 한 번 누르면 바로 구매 (BuyTile 그대로 · 매핑은 Sim/SweepSim.Cards.cs) · 마우스 올리면 두 줄 툴팁
    //    키보드 (Tab 구역 · Q E · 1~6 탭 · 방향키 카드 · Enter 구매)
    //    나눈 파일: 상태 · 글 = SweepHudSkillsText.cs · 왼쪽 빌드 = SweepHudSkillsBuild.cs · 가운데 카드 = SweepHudSkillsCards.cs · 아래 = SweepHudSkillsFooter.cs · 키보드 = SweepHudSkillsKeys.cs · 전체 스킬 = SweepHudSkillsAll.cs
    public partial class SweepHud
    {
        // 색 — 시안 팔레트
        static readonly Color SkBg = new Color(0.039f, 0.055f, 0.094f), SkPanel = new Color(0.067f, 0.094f, 0.153f), SkLine = new Color(0.173f, 0.227f, 0.353f),
            SkTile = new Color(0.078f, 0.11f, 0.18f), SkLowBg = new Color(0.063f, 0.09f, 0.165f), SkAmber = new Color(1f, 0.71f, 0.28f), SkGold = new Color(1f, 0.81f, 0.353f),
            SkInk = new Color(0.9f, 0.92f, 0.96f), SkDim = new Color(0.514f, 0.565f, 0.659f), SkBox = new Color(0.039f, 0.055f, 0.094f), SkCanEdge = new Color(0.353f, 0.416f, 0.549f),
            SkLowBtn = new Color(0.145f, 0.184f, 0.278f), SkTabBg = new Color(0.078f, 0.11f, 0.18f);
        /// <summary>아래 가운데 알림 띠 — 금색 글 · 어두운 바탕 · 호박색 테 (스킬 · 장비 화면 같이)</summary>
        void SkToast(string msg, float cx, float y, float a)
        {
            string t = Col("ffdf95", msg); float tw = skC.CalcSize(new GUIContent(t)).x + 28; var tr = new Rect(cx - tw / 2, y, tw, 30);
            GUI.color = new Color(0.04f, 0.06f, 0.1f, 0.94f * a); GUI.DrawTexture(tr, white); Frame(tr, new Color(SkAmber.r, SkAmber.g, SkAmber.b, a), 1); GUI.color = new Color(1, 1, 1, a); Lbl(tr, t, skC); GUI.color = Color.white;
        }
        static readonly string[] SkTabHex = { "5fd0ff", "ffb547", "7cf29c", "b28cff", "ffcf5a", "5fd0ff" };
        const string HInk = "e6ebf5", HDim = "b4bfd0", HAmber = "ffb547", HGold = "ffcf5a", HDark = "1a1405";
        static readonly string[] SkStHex = { "f5b653", "a9b4c6", "bda1df", "8ba1bc", "b4ad96", "83c7ac" };   // 구매 가능 · 돈 부족 · 코어 부족 · 행성 잠금 · 부모 잠금 · 완료 (전체 스킬 목록 표시)
        static readonly string[] SkStKo = { "구매 가능", "돈 부족", "코어 부족", "행성 잠금", "부모 잠금", "완료" };
        static Color SkStCol(CSt s) { ColorUtility.TryParseHtmlString("#" + SkStHex[(int)s], out var c); return c; }
        static Color SkTabCol(int t) { ColorUtility.TryParseHtmlString("#" + SkTabHex[t], out var c); return c; }

        int skTab, skFocus = 1, skChild = -1, skLastFrame = -9, skStFrame = -1, skModalFrame = -9;
        Card skSel, skTipCard; Rect skTipR; bool skKeyMode, skAllOpen; Vector2 skLastMouse; float skAllScroll, skToastT, skBigT = -9, skGridH;
        string skToast; Card skDenyCard; float skDenyT = -9; double skMoney;
        string skSpentTxt; float skSpentT = -9;
        float skCardH = 156;                                                   // 이번 그림의 카드 높이 (격자가 낮으면 줄어든다)
        string skPartTip, skTabTip; Rect skPartTipR, skTabTipR;               // 마우스 올린 부품 칸 · 탭 배지 — 창 맨 끝에 작은 이름표
        readonly float[] skScroll = new float[SweepSim.CardTabs];
        readonly List<Card>[] skOrder = new List<Card>[SweepSim.CardTabs]; readonly Card[] skRec = new Card[SweepSim.CardTabs];   // 탭에 들어올 때 한 번 정한 순서 (사는 동안 자리 고정 · 연타가 다른 카드를 사지 않게)
        readonly List<Card> skRecOrder = new List<Card>(), skGridBuf = new List<Card>(), skOwnBuf = new List<Card>(), skNextBuf = new List<Card>();
        readonly Dictionary<Card, (CSt st, int n)> skSt = new Dictionary<Card, (CSt, int)>();
        readonly Dictionary<Card, CSt> skPrevSt = new Dictionary<Card, CSt>();
        readonly Dictionary<Card, float> skBuyAt = new Dictionary<Card, float>(), skFreshAt = new Dictionary<Card, float>();
        readonly List<(Card c, string txt, float t0)> skPops = new List<(Card, string, float)>();
        readonly List<(Card c, Rect r)> skCardRects = new List<(Card, Rect)>();            // 이번 그림의 카드 자리 (격자 안 좌표) — 키보드 이동 · 자동 스크롤
        readonly Dictionary<Card, Rect> skCardScr = new Dictionary<Card, Rect>();          // 화면 좌표 — 구매 연출
        readonly Dictionary<string, string> skWrapCache = new Dictionary<string, string>(), skFxCache = new Dictionary<string, string>();
        GUIStyle skL, skC, skR, skLM;
        Rect skInvestR, skGridR, skRecR;
        public string TestSkillsSel;                                           // 에디터 시험용 — 이 노드(id)의 카드를 고른 채로
        public void TestSkillsReset() { skLastFrame = -9; skAllOpen = false; for (int t = 0; t < skScroll.Length; t++) { skScroll[t] = 0; skOrder[t] = null; } }   // 에디터 시험용 — 다시 들어온 셈
        public void TestSkillsGo(string id) { var c = SweepSim.CardOfNode(SweepSim.NodeAt(id)); if (c == null) return; SkGo(c); if (c.Multi && c.nodes[0] != SweepSim.NodeAt(id)) skChild = SweepSim.NodeAt(id); }   // 에디터 시험용
        public void TestSkillsBuy() { if (skSel != null) SkTryBuy(skSel, SkBuyNode(skSel), false); }   // 에디터 시험용
        public void TestSkillsAll(bool on) { skAllOpen = on; skAllScroll = 0; }   // 에디터 시험용

        // ───────────────────────── 들어올 때 · 탭 순서
        void SkEnter()
        {
            skRecOrder.Clear(); foreach (var (c, _) in sim.CardRecommend()) skRecOrder.Add(c);
            for (int t = 0; t < skOrder.Length; t++) skOrder[t] = null;
            skStFrame = -1; skPrevSt.Clear(); skFreshAt.Clear(); skFxCache.Clear(); skPops.Clear();
            try { skTab = Mathf.Clamp(PlayerPrefs.GetInt("orbit.cardTab", 0), 0, SweepSim.CardTabs - 1); } catch { skTab = 0; }
            if (!SkTabOpen(skTab)) skTab = 0;
            if (skRecOrder.Count > 0 && SkBuyN(skTab) == 0 && SkTabOpen(skRecOrder[0].tab)) skTab = skRecOrder[0].tab;   // 이 탭에 살 게 없으면 첫 추천 탭으로
            skSel = null; skChild = -1; skKeyMode = false; skMoney = sim.S.cash; skSpentT = -9;
            if (!string.IsNullOrEmpty(TestSkillsSel)) { var tc = SweepSim.CardOfNode(SweepSim.NodeAt(TestSkillsSel)); if (tc != null) { skTab = tc.tab; skSel = tc; } }
        }
        int SkBuyN(int t) { int k = 0; foreach (var c in SweepSim.Cards) if (c.tab == t && sim.CardShown(c) && SkState(c).st == CSt.Buy) k++; return k; }
        double SkCost(Card c) { var (_, n) = SkState(c); return n >= 0 ? sim.TileCost(n) : double.MaxValue; }
        bool SkTabOpen(int t) { foreach (var c in SweepSim.Cards) if (c.tab == t && sim.CardShown(c) && SkState(c).st != CSt.Planet) return true; return false; }
        /// <summary>탭 격자 순서 — 추천 1장 → 살 수 있음(싼 순) → 돈 모자람(싼 순) → 코어 · 부모 잠금. 심화 묶음은 각 무리 끝</summary>
        List<Card> SkOrderOf(int t)
        {
            if (skOrder[t] != null) return skOrder[t];
            var buy = new List<Card>(); var cash = new List<Card>(); var lk = new List<Card>();
            foreach (var c in SweepSim.Cards)
            {
                if (c.tab != t || !sim.CardShown(c)) continue;
                var st = SkState(c).st;
                if (st == CSt.Buy) buy.Add(c); else if (st == CSt.Cash) cash.Add(c); else if (st == CSt.Core || st == CSt.Parent) lk.Add(c);
            }
            int Cheap(Card a, Card b) { if (a.extra != b.extra) return a.extra ? 1 : -1; int k = SkCost(a).CompareTo(SkCost(b)); return k != 0 ? k : a.order.CompareTo(b.order); }
            buy.Sort(Cheap); cash.Sort(Cheap);
            lk.Sort((a, b) => { bool ca = SkState(a).st == CSt.Core, cb = SkState(b).st == CSt.Core; if (ca != cb) return ca ? -1 : 1; if (a.extra != b.extra) return a.extra ? 1 : -1; return a.order.CompareTo(b.order); });
            Card rec = null; foreach (var c in skRecOrder) if (c.tab == t && buy.Contains(c)) { rec = c; break; }
            if (rec == null) foreach (var c in buy) if (!c.extra) { rec = c; break; }
            var o = new List<Card>(); if (rec != null) { o.Add(rec); buy.Remove(rec); }
            o.AddRange(buy); o.AddRange(cash); o.AddRange(lk);
            skRec[t] = rec;
            return skOrder[t] = o;
        }
        /// <summary>지금 그릴 격자 · 보유 · 다음 행성 — 순서는 들어올 때 그대로 · 사는 동안 새로 열린 카드는 끝에 · 다 산 카드는 그 자리에 「보유 중」</summary>
        void SkLists(int t)
        {
            var o = SkOrderOf(t); skGridBuf.Clear(); skOwnBuf.Clear(); skNextBuf.Clear();
            foreach (var c in o) { if (!sim.CardShown(c) || SkState(c).st == CSt.Planet) continue; skGridBuf.Add(c); }
            foreach (var c in SweepSim.Cards)
            {
                if (c.tab != t || !sim.CardShown(c) || o.Contains(c)) continue;
                var st = SkState(c).st;
                if (st == CSt.Done) skOwnBuf.Add(c); else if (st == CSt.Planet) skNextBuf.Add(c); else skGridBuf.Add(c);
            }
            skNextBuf.Sort((a, b) => { int za = sim.CardZone(a), zb = sim.CardZone(b); if (za != zb) return za.CompareTo(zb); if (a.extra != b.extra) return a.extra ? 1 : -1; return a.order.CompareTo(b.order); });
        }

        // ───────────────────────── 구매
        void SkTryBuy(Card c, int n, bool key)
        {
            if (c == null) return;
            if (n < 0 || sim.State(n) != NodeSt.Can)
            {
                OrbitSfx.Play("clank", 0.35f, 0.05f, 0f); skDenyCard = c; skDenyT = Time.unscaledTime;
                var st = SkCardSt(c, n);
                if (st == CSt.Done) return;
                skToast = st == CSt.Cash ? Loc.T("돈 부족") + " · " + SkStVal(c, st, n, out _) : SkWhy(c, st, n); skToastT = 1.6f;
                return;
            }
            bool big = c.grp == 'A' || c.grp == 'X' || SweepSim.KeyNodes.Contains(SweepSim.Nodes[n].id);
            if (big) { if (Time.unscaledTime - skBigT < 0.6f) return; skBigT = Time.unscaledTime; }   // 큰 각성은 연타로 두 번 사지 않게
            if (BranchAskNeeded(n))
            {   // 🔀 주포 형태 · 예비 포신 — 확인 창(시험 사격 포함)을 쓴다
                if (gtiles == null) { graphForm = sim.FormShip; graphSpare = sim.M.company >= 2; BuildGraph(); builtForm = sim.FormShip * 4 + (sim.M.company >= 2 ? 100 : 0); }
                int k = TileOfNode(SweepSim.Nodes[n].id); if (k >= 0) { branchAsk = k; OrbitSfx.Play("tick", 0.6f); }
                return;
            }
            SkDoBuy(c, n);
        }
        void SkDoBuy(Card c, int n)
        {
            var nd = SweepSim.Nodes[n]; int lv0 = sim.S.lv[n]; double cash0 = sim.S.cash;
            string a0 = SkEff(nd.id, lv0);
            if (!sim.BuyTile(n)) return;
            skStFrame = -1; skFxCache.Clear(); int lv1 = sim.S.lv[n];
            if (lv1 >= nd.max) skChild = -1;
            PlayerPrefs.SetString("orbit.lastTile", nd.id);
            nodePulse[n] = 1; OrbitSfx.Play("buy", 0.7f, 0.01f, 0.15f);
            skBuyAt[c] = Time.unscaledTime;
            if (cash0 - sim.S.cash >= 1) { skSpentTxt = "-" + KNum.ShortDec(cash0 - sim.S.cash); skSpentT = Time.unscaledTime; }
            // 숫자 튐 — 새 값 (머리가 같으면 바뀐 끝만)
            string a1 = SkEff(nd.id, lv1), pop = "Lv " + lv1;
            if (a1 != null)
            {
                pop = a1;
                if (a0 != null) { int sp = 0; for (int k = 0; k < a0.Length && k < a1.Length && a0[k] == a1[k]; k++) if (a0[k] == ' ') sp = k + 1; pop = a1.Substring(sp); }
                if (SkW(pop, 16, true) > 140) pop = "Lv " + lv1;
            }
            skPops.Add((c, pop, Time.unscaledTime));
            if (nd.id == "e_shop") { roomGo = 5; roomGoAt = Time.unscaledTime + 0.5f; }
            else if (nd.id == "v_volley" && lv1 == 1) Guide(Loc.T("전탄 발사 해금 · 게이지가 차면 우클릭 자리로 (무기 2개부터)"));
            if (SweepSim.KeyNodes.Contains(nd.id)) BuyFx(skCardScr.TryGetValue(c, out var cr) ? cr.center : skGridR.center, new Color(0.71f, 0.61f, 1f), true, Loc.T("핵심 해금!"));
        }
        /// <summary>카드를 누르면 살 노드 — 묶음은 전체 스킬에서 고른 줄 · 아니면 카드가 다음에 살 노드</summary>
        int SkBuyNode(Card c)
        {
            if (c == null) return -1;
            var ns = sim.CardNodes(c);
            if (c.Multi && skChild >= 0 && skSel == c && ns.Contains(skChild) && sim.S.lv[skChild] < SweepSim.Nodes[skChild].max) return skChild;
            return SkState(c).n;
        }

        // ───────────────────────── 그리기
        void SkillsWindow()
        {
            SkStyles();
            var ev = Event.current;
            bool entering = Time.frameCount - skLastFrame > 2; skLastFrame = Time.frameCount;
            if (entering) SkEnter();
            bool modal = branchAsk >= 0 || ModalUp; if (modal) skModalFrame = Time.frameCount;
            if (pendingBuy >= 0)
            {   // 🔀 확인 창에서 「예」 — 그 노드를 산다
                int pb = pendingBuy; bool ok = branchOk; pendingBuy = -1; branchOk = false;
                if (ok && gtiles != null && pb < gtiles.Count && gtiles[pb].stat >= 0) { int n = gtiles[pb].stat; var c = SweepSim.CardOfNode(n); if (c != null && sim.State(n) == NodeSt.Can) SkDoBuy(c, n); }
            }
            if (ev.type == EventType.Repaint)
            {   // 돈 — 줄어들 때도 굴러 내려간다
                double cash = sim.S.cash; skMoney += (cash - skMoney) * (1 - Mathf.Exp(-Time.unscaledDeltaTime * 9f));
                if (System.Math.Abs(cash - skMoney) < 1) skMoney = cash;
                foreach (var c in SweepSim.Cards)
                {   // 돈이 모여 살 수 있게 된 카드 — 한 번 빛남
                    if (c.tab != skTab || !sim.CardShown(c)) continue;
                    var st = SkState(c).st;
                    if (skPrevSt.TryGetValue(c, out var p) && p == CSt.Cash && st == CSt.Buy) skFreshAt[c] = Time.unscaledTime;
                    skPrevSt[c] = st;
                }
            }
            if ((Mp - skLastMouse).sqrMagnitude > 9) { skKeyMode = false; skLastMouse = Mp; }
            skTipCard = null; skPartTip = null; skTabTip = null;
            float X0 = ox + 14, W = 932, LW = 170, MX = X0 + LW + 14, MW = W - LW - 14;
            Shade(SkBg);
            bool chip = BillChipShown;                                          // 🧾 할부 덩어리 — 탭 줄 오른쪽 끝 (시안 bills-ux v2)
            var tabsR = new Rect(MX, 8, MW - (chip ? BillChipW + 8 : 0), 40);
            SkMoneyHead(new Rect(X0, 6, LW, 44));
            SkTabs(tabsR, modal);
            if (chip) BillChip(new Rect(MX + MW - BillChipW, 8, BillChipW, 40), modal);
            var leftR = new Rect(X0, 58, LW, 488);
            SkBuild(leftR);
            SkMain(new Rect(MX, 58, MW, 488), modal);
            SkFooter(new Rect(X0, 556, W, 34), modal);
            tutTileK = skRecR.width > 0 ? 0 : -1; tutTile = skRecR;
            tutFam = skInvestR; tutBayInfo = tabsR; tutBayPanel = skGridR;
            if (skTipCard != null && !modal && !skAllOpen) SkTip(X0, W);
            if (!modal && !skAllOpen) { if (skPartTip != null) SkSmallTip(skPartTip, skPartTipR, X0); if (skTabTip != null) SkSmallTip(skTabTip, skTabTipR, X0); }
            if (skAllOpen) SkAll(modal);
            if (!modal && !skAllOpen && Time.frameCount - skModalFrame > 1) SkKeys(ev);
            if (skToastT > 0)
            {
                skToastT -= UiDt * 0.5f;
                SkToast(skToast, MX + MW / 2, 516, Mathf.Clamp01(skToastT / 0.3f));
            }
        }

        // ───────────────────────── 맨 위 — 돈 · 탭
        void SkMoneyHead(Rect r)
        {
            float iw = 28; OrbIco(r.x + 9, r.y + (r.height - 18) / 2, 18);   // 11-21 「현금」 → 오르브 아이콘 + 「오르브」 (값 단추 「6 오르브」와 같은 돈으로 안 읽혔다 · GPT 시험 플레이)
            string lb = "<size=15>" + Col(HDim, Loc.T("오르브")) + "</size>"; float lw = Mathf.Max(iw + 46, iw + skL.CalcSize(new GUIContent(lb)).x + 8);   // 영어 「Orbs」가 짧아도 쓴 돈 자리는 남긴다
            float e =Time.unscaledTime - skSpentT; bool spent = e < 0.9f && skSpentTxt != null;
            float sa = spent ? Mathf.Clamp01((0.9f - e) / 0.4f) : 0;
            if (sa < 1) { GUI.color = new Color(1, 1, 1, 1 - sa); Lbl(new Rect(r.x + 2 + iw, r.y + 2, lw - iw, r.height), lb, skLM); GUI.color = Color.white; }
            if (spent)
            {   // 11-22 쓴 돈 — 「오르브」 이름표 자리에 잠깐 (금액 옆에 띄우면 굴러가는 숫자와 겹쳤다)
                string st = Fit("<b>" + Col(HAmber, skSpentTxt) + "</b>", 15, lw - iw - 2, skL, 10);
                GUI.color = new Color(1, 1, 1, sa); Lbl(new Rect(r.x + 2 + iw, r.y + 2 - 5 * e, lw - iw + 2, r.height), st, skLM); GUI.color = Color.white;
            }
            string mt = "<b>" + Col(HGold, KNum.ShortDec(skMoney)) + "</b>";
            string fm = Fit(mt, 26, r.width - lw - 4, skL, 18);
            Lbl(new Rect(r.x + 2 + lw, r.y, r.width - lw, r.height), fm, skLM);
            { var cp = RoomPt(new Vector2(r.x + 30, r.y + 30)); CreditScreen = new Vector2(cp.x * scale, Screen.height - (cp.y + oy) * scale); }
        }
        /// <summary>작은 이름표 — 칸 r 바로 아래 (부품 칸 이름 · 탭 배지 뜻)</summary>
        void SkSmallTip(string t, Rect r, float X0)
        {
            float tw = skL.CalcSize(new GUIContent(t)).x + 16;
            var b = new Rect(Mathf.Max(X0, r.center.x - tw / 2), r.yMax + 4, tw, 22);
            SkFill(b, new Color(0.02f, 0.03f, 0.06f, 0.97f)); Frame(b, SkLine, 1);
            Lbl(b, t, skC);
        }
        void SkTabs(Rect r, bool modal)
        {
            float gap = 6, w = (r.width - gap * 5) / 6;
            for (int t = 0; t < SweepSim.CardTabs; t++)
            {
                var b = new Rect(r.x + t * (w + gap), r.y, w, r.height);
                bool open = SkTabOpen(t), act = t == skTab, hov = !modal && b.Contains(Mp);
                int nBuy = open ? SkBuyN(t) : 0;
                SkRect(b, act ? SkTile : SkPanel, SkLine, 1);
                SkFill(new Rect(b.x, b.yMax - 3, b.width, 3), act ? SkTabCol(t) : SkLine);
                if (skFocus == 0 && act && skKeyMode) Frame(new Rect(b.x - 3, b.y - 3, b.width + 6, b.height + 6), Color.white, 2);
                string nm = Loc.T(SweepSim.CardTabKo[t]);
                string nhex = act || hov && open ? HInk : open ? "a9b4c6" : "91a2bb";
                string bt = nBuy.ToString(); float bw = nBuy > 0 ? Mathf.Max(16, SkW(bt, 11, true) + 8) : 0;
                float lockW = open ? 0 : 14;
                string fn = "<size=12>" + Col(nhex, nm) + "</size>";
                float nw = skL.CalcSize(new GUIContent(fn)).x, x = b.x + (b.width - bw - nw - lockW) / 2;
                if (!open) { Padlock(new Vector2(x + 1, b.center.y - 6), 1.4f, new Color(0.36f, 0.41f, 0.5f)); x += lockW; }
                Lbl(new Rect(x, b.y, nw + 4, b.height - 2), fn, skLM);
                if (bw > 0)
                {
                    var br = new Rect(b.xMax - bw + 2, b.y - 6, bw, 17); SkFill(br, SkAmber);   // 11-22 가격 단추와 같은 호박색 (= 지금 살 수 있는 카드 수) · 모서리를 깎아 둥근 배지로
                    SkFill(new Rect(br.x, br.y, 1, 1), SkBg); SkFill(new Rect(br.xMax - 1, br.y, 1, 1), SkBg); SkFill(new Rect(br.x, br.yMax - 1, 1, 1), SkBg); SkFill(new Rect(br.xMax - 1, br.yMax - 1, 1, 1), SkBg);
                    Lbl(br, "<size=11><b>" + Col(HDark, bt) + "</b></size>", skC);
                    if (hov) { skTabTip = Col(HInk, string.Format(Loc.T("구매 가능 {0}장"), nBuy)); skTabTipR = b; }   // 마우스 올리면 배지 뜻
                }
                if (!modal && Bt(b, GUIContent.none, GUIStyle.none)) { SkSetTab(t); skFocus = 0; OrbitSfx.Play("tick", 0.45f); }
            }
        }
        void SkSetTab(int t)
        {
            if (t == skTab) return;
            skTab = t; skOrder[t] = null; skSel = null; skChild = -1;   // 탭을 바꾸면 그 탭 순서를 다시 (추천 · 싼 순)
            try { PlayerPrefs.SetInt("orbit.cardTab", t); } catch { }
        }
    }
}
