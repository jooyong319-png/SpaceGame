using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;
using Card = SalvageRun.Orbit.Sim.SweepSim.SkillCard;
using CSt = SalvageRun.Orbit.Sim.SweepSim.CardSt;

namespace SalvageRun.Orbit
{
    // 🃏 정비소 스킬 창 (11-22 사장님 승인 시안 treemock · 카드 격자 → 트리)
    //    위 3탭 (11-23 D · 장비 = 장비 화면 그대로 · 전투 · 항해 · 살 수 있는 칸이 있으면 작은 사각 점) · 오른쪽 위 오르브 · 할부 덩어리
    //    탭 하나 = 트리 하나 (왼쪽 뿌리 → 오른쪽 깊이별 열 · 자리 고정 · 스크롤 없음) · 아래 한 줄 설명 띠
    //    칸 한 번 누르면 바로 구매 (BuyTile 그대로 · 매핑은 Sim/SweepSim.Cards.cs)
    //    키보드 (Tab 구역 · Q E · 1~3 탭 · 방향키 가까운 칸 · Enter 구매)
    //    나눈 파일: 상태 · 글 = SweepHudSkillsText.cs · 트리 = SweepHudSkillsTree.cs · 아래 = SweepHudSkillsFooter.cs · 키보드 = SweepHudSkillsKeys.cs · 전체 스킬 = SweepHudSkillsAll.cs
    public partial class SweepHud
    {
        // 색 — 시안 팔레트
        static readonly Color SkBg = new Color(0.039f, 0.055f, 0.094f), SkPanel = new Color(0.067f, 0.094f, 0.153f), SkLine = new Color(0.173f, 0.227f, 0.353f),
            SkTile = new Color(0.078f, 0.11f, 0.18f), SkAmber = new Color(1f, 0.71f, 0.28f), SkGold = new Color(1f, 0.81f, 0.353f),
            SkInk = new Color(0.9f, 0.92f, 0.96f), SkDim = new Color(0.514f, 0.565f, 0.659f), SkBox = new Color(0.039f, 0.055f, 0.094f), SkCanEdge = new Color(0.353f, 0.416f, 0.549f),
            SkLowBtn = new Color(0.145f, 0.184f, 0.278f), SkTabBg = new Color(0.078f, 0.11f, 0.18f);   // SkBox · SkCanEdge · SkLowBtn 은 할부 · 뽑기 창이 같이 쓴다
        /// <summary>아래 가운데 알림 띠 — 금색 글 · 어두운 바탕 · 호박색 테 (스킬 · 장비 화면 같이)</summary>
        void SkToast(string msg, float cx, float y, float a)
        {
            string t = Col("ffdf95", msg); float tw = skC.CalcSize(new GUIContent(t)).x + 28; var tr = new Rect(cx - tw / 2, y, tw, 30);
            GUI.color = new Color(0.04f, 0.06f, 0.1f, 0.94f * a); GUI.DrawTexture(tr, white); Frame(tr, new Color(SkAmber.r, SkAmber.g, SkAmber.b, a), 1); GUI.color = new Color(1, 1, 1, a); Lbl(tr, t, skC); GUI.color = Color.white;
        }
        static readonly string[] SkTabHex = { "ffb547", "7cf29c", "5fd0ff" };
        const string HInk = "e6ebf5", HDim = "b4bfd0", HAmber = "ffb547", HGold = "ffcf5a", HDark = "1a1405";
        static readonly string[] SkStHex = { "f5b653", "a9b4c6", "8ba1bc", "b4ad96", "83c7ac" };   // 구매 가능 · 돈 부족 · 행성 잠금 · 부모 잠금 · 완료 (전체 스킬 목록 표시)
        static readonly string[] SkStKo = { "구매 가능", "돈 부족", "행성 잠금", "부모 잠금", "완료" };
        static Color SkStCol(CSt s) { ColorUtility.TryParseHtmlString("#" + SkStHex[(int)s], out var c); return c; }
        static Color SkTabCol(int t) { ColorUtility.TryParseHtmlString("#" + SkTabHex[t], out var c); return c; }

        int skTab, skFocus = 1, skChild = -1, skLastFrame = -9, skStFrame = -1, skModalFrame = -9, skForceTab = -1;
        Card skSel, skTipCard; bool skKeyMode, skAllOpen; Vector2 skLastMouse; float skAllScroll, skToastT, skBigT = -9;
        string skToast; Card skDenyCard; float skDenyT = -9; double skMoney;
        string skSpentTxt; float skSpentT = -9;
        readonly Dictionary<Card, (CSt st, int n)> skSt = new Dictionary<Card, (CSt, int)>();
        readonly Dictionary<Card, float> skBuyAt = new Dictionary<Card, float>();
        readonly List<(Card c, Rect r)> skCardRects = new List<(Card, Rect)>();            // 이번 그림의 칸 자리 (화면 좌표) — 키보드 이동
        readonly Dictionary<Card, Rect> skCardScr = new Dictionary<Card, Rect>();          // 화면 좌표 — 구매 연출
        readonly Dictionary<string, string> skWrapCache = new Dictionary<string, string>(), skFxCache = new Dictionary<string, string>();
        GUIStyle skL, skC, skR, skLM;
        Rect skTreeR, skTutR;
        public string TestSkillsSel;                                           // 에디터 시험용 — 이 노드(id)의 카드를 고른 채로
        public void TestSkillsReset() { skLastFrame = -9; skAllOpen = false; skForceTab = -1; TestSkillsSel = null; }   // 에디터 시험용 — 다시 들어온 셈
        public void TestSkillsGo(string id) { var c = SweepSim.CardOfNode(SweepSim.NodeAt(id)); if (c == null) return; SkGo(c); skForceTab = c.tab; TestSkillsSel = id; if (c.Multi && c.nodes[0] != SweepSim.NodeAt(id)) skChild = SweepSim.NodeAt(id); }   // 에디터 시험용 · 배치 모드에서 창이 다시 열려도 그 탭 그대로
        public void TestSkillsTab(int t) { t = Mathf.Clamp(t, 0, SweepSim.CardTabs - 1); SkSetTab(t); skForceTab = t; TestSkillsSel = null; skSel = null; }   // 에디터 시험용 — 탭만
        public void TestSkillsBuy() { if (skSel != null) SkTryBuy(skSel, SkBuyNode(skSel), false); }   // 에디터 시험용
        public void TestSkillsAll(bool on) { skAllOpen = on; skAllScroll = 0; }   // 에디터 시험용

        // ───────────────────────── 들어올 때
        void SkEnter()
        {
            skStFrame = -1; skFxCache.Clear();
            bool wantGear = gearOpen;                                                           // 장비를 열라고 하고 들어왔다 (GearOpenWin · 시험)
            try { skTab = Mathf.Clamp(PlayerPrefs.GetInt("orbit.cardTab", 1), 0, SweepSim.CardTabs - 1); } catch { skTab = 1; }
            if (skTab > 0 && !SkTabOpen(skTab)) skTab = 1;
            if (skTab > 0 && SkBuyN(skTab) == 0) for (int t = 1; t < SweepSim.CardTabs; t++) if (SkTabOpen(t) && SkBuyN(t) > 0) { skTab = t; break; }   // 이 탭에 살 게 없으면 살 게 있는 첫 탭으로 (장비 탭은 그대로)
            skSel = null; skChild = -1; skKeyMode = false; skMoney = sim.S.cash; skSpentT = -9;
            if (skForceTab >= 0) skTab = skForceTab;
            if (!string.IsNullOrEmpty(TestSkillsSel)) { var tc = SweepSim.CardOfNode(SweepSim.NodeAt(TestSkillsSel)); if (tc != null) { skTab = tc.tab; skSel = tc; } }
            if (wantGear) skTab = 0;
        }
        int SkBuyN(int t) { int k = 0; foreach (var c in SweepSim.Cards) if (c.tab == t && sim.CardShown(c) && SkState(c).st == CSt.Buy) k++; return k; }
        bool SkTabOpen(int t) { if (t == 0) return true; foreach (var c in SweepSim.Cards) if (c.tab == t && sim.CardShown(c) && SkState(c).st != CSt.Planet) return true; return false; }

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
            var nd = SweepSim.Nodes[n]; double cash0 = sim.S.cash;
            if (!sim.BuyTile(n)) return;
            skStFrame = -1; skFxCache.Clear(); int lv1 = sim.S.lv[n];
            if (lv1 >= nd.max) skChild = -1;
            PlayerPrefs.SetString("orbit.lastTile", nd.id);
            nodePulse[n] = 1; OrbitSfx.Play("buy", 0.7f, 0.01f, 0.15f);
            skBuyAt[c] = Time.unscaledTime;
            if (cash0 - sim.S.cash >= 1) { skSpentTxt = "-" + KNum.ShortDec(cash0 - sim.S.cash); skSpentT = Time.unscaledTime; }
            if (nd.id == "e_shop") { roomGo = 5; roomGoAt = Time.unscaledTime + 0.5f; }
            else if (nd.id == "v_volley" && lv1 == 1) Guide(Loc.T("전탄 발사 해금 · 게이지가 차면 우클릭 자리로 (무기 2개부터)"));
            if (SweepSim.KeyNodes.Contains(nd.id)) BuyFx(skCardScr.TryGetValue(c, out var cr) ? cr.center : skTreeR.center, new Color(0.71f, 0.61f, 1f), true, Loc.T("핵심 해금!"));
        }
        /// <summary>칸을 누르면 살 노드 — 묶음은 전체 스킬에서 고른 줄 · 아니면 카드가 다음에 살 노드 (CardActive)</summary>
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
            gearOpen = skTab == 0;                                              // 11-23 장비는 스킬 창의 첫 탭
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
            }
            if ((Mp - skLastMouse).sqrMagnitude > 9) { skKeyMode = false; skLastMouse = Mp; }
            skTipCard = null;
            float X0 = ox + 14, W = 932, H = RefH, MoneyW = 170;
            Shade(SkBg);
            bool chip = BillChipShown;                                          // 🧾 할부 덩어리 — 위 줄 오른쪽 끝 (시안 bills-ux v2)
            float chipX = X0 + W - (chip ? BillChipW : 0), moneyX = chipX - (chip ? 10 : 0) - MoneyW;
            var tabsR = new Rect(X0, 8, moneyX - 12 - X0, 40);
            SkTabs(tabsR, modal);
            if (gearOpen) GMatHead(GMatRect(X0));                               // 장비 탭 — 탭 바로 오른쪽에 재료
            SkMoneyHead(new Rect(moneyX, 6, MoneyW, 44));
            if (chip) BillChip(new Rect(chipX, 8, BillChipW, 40), modal);
            SkFill(new Rect(X0, 53, W, 1), SkLine);
            float footY = H - 44, bandY = footY - 50;
            skTreeR = new Rect(X0, 58, W, bandY - 64);
            if (gearOpen) { skCardRects.Clear(); skTutR = default; GearTab(X0, modal); }      // 장비 화면 그대로 (SweepHudGear.cs)
            else
            {
                SkTree(skTreeR, modal);
                SkInfoBand(new Rect(X0, bandY, W, 36));
                SkFooter(new Rect(X0, footY, W, 34), modal);
            }
            tutTileK = skTutR.width > 0 ? 0 : -1; tutTile = skTutR;
            tutBayInfo = tabsR; tutBayPanel = skTreeR;
            if (skAllOpen) SkAll(modal);
            if (!modal && !skAllOpen && Time.frameCount - skModalFrame > 1) SkKeys(ev);
            if (skToastT > 0)
            {
                skToastT -= UiDt * 0.5f;
                SkToast(skToast, X0 + W / 2, bandY - 40, Mathf.Clamp01(skToastT / 0.3f));
            }
        }

        // ───────────────────────── 맨 위 — 돈 · 탭
        void SkMoneyHead(Rect r)
        {
            float iw = 28; OrbIco(r.x + 9, r.y + (r.height - 18) / 2, 18);   // 11-21 「현금」 → 오르브 아이콘 + 「오르브」 (값 단추 「6 오르브」와 같은 돈으로 안 읽혔다 · GPT 시험 플레이)
            string lb = "<size=15>" + Col(HDim, Loc.T("오르브")) + "</size>"; float lw = Mathf.Max(iw + 46, iw + skL.CalcSize(new GUIContent(lb)).x + 8);   // 영어 「Orbs」가 짧아도 쓴 돈 자리는 남긴다
            float e = Time.unscaledTime - skSpentT; bool spent = e < 0.9f && skSpentTxt != null;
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
        const float SkTabW = 130, SkTabGap = 4;
        void SkTabs(Rect r, bool modal)
        {
            for (int t = 0; t < SweepSim.CardTabs; t++)
            {
                var b = new Rect(r.x + t * (SkTabW + SkTabGap), r.y, SkTabW, r.height);
                bool open = SkTabOpen(t), act = t == skTab, hov = !modal && b.Contains(Mp);
                SkRect(b, act ? SkTile : SkPanel, act ? SkLine : new Color(SkLine.r, SkLine.g, SkLine.b, 0.5f), 1);
                SkFill(new Rect(b.x, b.yMax - 2, b.width, 2), act ? SkTabCol(t) : SkLine);
                if (skFocus == 0 && act && skKeyMode) Frame(new Rect(b.x - 3, b.y - 3, b.width + 6, b.height + 6), Color.white, 1);
                string nhex = act || hov && open ? HInk : open ? "a9b4c6" : "91a2bb";
                float lockW = open ? 0 : 14;
                int nn = t == 0 ? sim.GearNewCount : 0;
                string fn = Fit(Col(nhex, Loc.T(SweepSim.CardTabKo[t])), 13, b.width - 12 - lockW - (nn > 0 ? 30 : 0), skL, 10) + (nn > 0 ? "  " + Col(HAmber, "● " + nn) : "");   // 장비 탭 — 새것 수
                float nw = skL.CalcSize(new GUIContent(fn)).x, x = b.x + (b.width - nw - lockW) / 2;
                if (!open) { Padlock(new Vector2(x + 1, b.center.y - 6), 1.4f, new Color(0.36f, 0.41f, 0.5f)); x += lockW; }
                Lbl(new Rect(x, b.y, nw + 4, b.height - 2), fn, skLM);
                bool dot = t == 0 ? sim.S.gearChoices != null && sim.S.gearChoices.Count > 0 : open && SkBuyN(t) > 0;   // 살 수 있는 칸 · 보조 무기 고를 것이 있음 — 작은 호박색 사각 점 (11-23 장비 탭 이름 옆)
                if (dot) SkFill(new Rect(b.xMax - 8, b.y + 4, 4, 4), SkAmber);
                if (!modal && Bt(b, GUIContent.none, GUIStyle.none)) { SkSetTab(t); skFocus = 0; OrbitSfx.Play("tick", 0.45f); }
            }
        }
        void SkSetTab(int t)
        {
            if (t == skTab) return;
            skTab = t; skSel = null; skChild = -1; gearOpen = t == 0;
            if (t == 0) GearTabEnter();
            if (skForceTab >= 0) skForceTab = t;
            try { PlayerPrefs.SetInt("orbit.cardTab", t); } catch { }
        }
    }
}
