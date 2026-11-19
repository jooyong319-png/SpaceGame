using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    /// <summary>
    /// 🔩 부품 가게 · 🔑 열쇠 · ◆ 핵심 칸 (09-24 설계서 3단계).
    /// 정비고 왼쪽 위 [부품 가게] → 창: 위에 청소선 부품 칸 다섯, 아래 진열 셋 (출동마다 바뀜) · 새로고침. 산 부품은 제 칸으로 날아가 끼워진다.
    /// </summary>
    public partial class SweepHud
    {
        static readonly Color[] RarCol = { new Color(0.72f, 0.76f, 0.82f), new Color(0.44f, 0.83f, 0.91f), new Color(0.8f, 0.45f, 1f), new Color(1f, 0.8f, 0.35f) };   // 일반 · 희귀 · 영웅(진보라 — 열쇠의 옅은 보라와 다르게) · 전설
        static readonly Color KeyCol = new Color(0.71f, 0.61f, 1f);
        struct FlyCard { public Rect a, b; public float t0; public Color c; public string txt; public int id, slot; }
        // 🎨 부품 칸 모양 (11-13 칸 색은 뺐다 — 색은 등급에만)
        static readonly string[] SlotMark = { "▼", "▲", "■", "◆", "●" };
        static readonly Color SlotInk = new Color(0.55f, 0.6f, 0.68f);         // 🎨 11-13 칸 = 모양 + 회색 글자 (색은 등급에만 · 테두리 + 이름)
        const string InkHex = "#8a93a3", UpHex = "#9ff0bf", DownHex = "#ff9b8f";
        static string SlotTxt(int slot) => SlotMark[slot] + " " + Parts.SlotName[slot];
        int shopHot = -1; readonly float[] slotFlash = { -9, -9, -9, -9, -9 }; Rect consRect;
        public int testShopHot = -1;                                         // 에디터 시험용 — 깜빡일 칸 강제로
        readonly List<FlyCard> flyCards = new List<FlyCard>();
        readonly Rect[] slotRects = new Rect[5];
        static readonly System.Collections.Generic.Dictionary<int, Texture2D> itemTex = new System.Collections.Generic.Dictionary<int, Texture2D>();
        static Texture2D ItemTex(int id)                                     // 🖼 가게 물건 도트 (픽셀랩) — shop/part_N · cons_N · key
        {
            if (itemTex.TryGetValue(id, out var t)) return t;
            string n = id == Parts.Key ? "shop/key" : SweepSim.IsCons(id) ? "shop/cons_" + (id - SweepSim.Cons0) : "shop/part_" + id;
            t = Resources.Load<Texture2D>(n); itemTex[id] = t; return t;
        }


        // 🏪 부품 가게 방 — 정비고 오른쪽 (09-24 사장님 24번 · 시안 https://claude.ai/artifact/CthkM2c8KDnFcaxG8m5zJt)
        // 🛒 구입 확인 — 「다음부터 묻지 않고 바로 구매」 체크박스 (09-27). 설정에서 되돌린다
        int buyAsk = -1; Rect buyAskR; bool buyAskChk;
        public void TestBuyAsk(int k) { buyAsk = k; buyAskChk = true; }   // 에디터 캡처용
        public void TestShopBuy(int k) => ShopBuy(k, k >= 0 && k < shopCardR.Length && shopCardR[k].width > 0 ? shopCardR[k] : new Rect(ox + 300, 260, 180, 290), new Rect(ox + 50, 14, 860, 572));   // 에디터 캡처용 — 산 직후 날아가는 카드 · 장착 글자
        void ShopBuy(int k, Rect r, Rect w)
        {
            var S = sim.S; if (S.shop == null || k < 0 || k >= S.shop.Count) return;
            int id = S.shop[k]; bool key = id == Parts.Key, cn = SweepSim.IsCons(id);
            int slot = key || cn ? -1 : Parts.Defs[id].slot;
            Color rc = key ? KeyCol : cn ? new Color(0.44f, 0.81f, 0.59f) : RarCol[Parts.Defs[id].rar];
            string nm = key ? Loc.T("양자 코어") : cn ? SweepSim.ConsName[id - SweepSim.Cons0] : Parts.Defs[id].name;
            var to = key ? new Rect(w.xMax - 120, w.y + 6, 110, 24) : cn ? consRect : slotRects[slot];
            string fl = key ? Loc.T("코어 +1") : nm;
            if (sim.BuyPart(k))
            {
                flyCards.Add(new FlyCard { a = new Rect(r.x + 6, r.y + 26, 52, 52), b = to, t0 = Time.unscaledTime, c = rc, txt = fl, id = id, slot = slot });
                OrbitSfx.Play(key ? "launch" : "buy", key ? 0.5f : 0.8f);
            }
        }
        void BuyAskWin(Rect w)
        {
            var S = sim.S;
            if (S.shop == null || buyAsk >= S.shop.Count) { buyAsk = -1; return; }
            int id = S.shop[buyAsk]; bool key = id == Parts.Key, cn = SweepSim.IsCons(id);
            string nm = key ? Loc.T("양자 코어") : cn ? SweepSim.ConsName[id - SweepSim.Cons0] : Parts.Defs[id].name;
            double price = sim.ShelfPrice(buyAsk); bool can = S.cash >= price;
            GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white);
            var m = new Rect(w.center.x - 200, w.center.y - 90, 400, 180);
            GUI.color = new Color(0.043f, 0.063f, 0.09f, 0.98f); GUI.DrawTexture(m, white); Frame(m, SweepGame.Amber, 2); GUI.color = Color.white;
            Lbl(new Rect(m.x, m.y + 18, m.width, 26), "<size=17><b>" + nm + "</b></size>", center);
            Lbl(new Rect(m.x, m.y + 46, m.width, 22), Loc.T("<size=14>가격 · <color=#ffdf95>") + KNum.Short(price) + "</color></size>", center);   // 10-26 사장님 결정 9A — 카드와 같은 짧은 값 (전엔 「1745억 3176만」)
            var cb = new Rect(m.x + 70, m.y + 84, 18, 18);
            GUI.color = new Color(0.1f, 0.13f, 0.18f); GUI.DrawTexture(cb, white); Frame(cb, SweepGame.Amber, 1); GUI.color = Color.white;
            if (buyAskChk) { GUI.color = SweepGame.Amber; GUI.DrawTexture(new Rect(cb.x + 4, cb.y + 4, 10, 10), white); GUI.color = Color.white; }
            Lbl(new Rect(cb.xMax + 8, cb.y - 2, 260, 22), Loc.T("<size=13>다음부터 묻지 않고 바로 구매</size>"), label);
            if (Bt(new Rect(cb.x - 4, cb.y - 4, 290, 26), GUIContent.none, GUIStyle.none)) { buyAskChk = !buyAskChk; OrbitSfx.Play("tick", 0.5f); }
            if (Bt(new Rect(m.x + 60, m.yMax - 52, 130, 36), can ? Loc.T("<size=15>구매</size>") : Loc.T("<size=12>오르브 부족</size>"), can ? btnC : btnOffC) && can)
            {
                if (buyAskChk) { PlayerPrefs.SetInt("orbit.shopQuick", 1); PlayerPrefs.Save(); }
                int k = buyAsk; buyAsk = -1; ShopBuy(k, buyAskR, w);
            }
            if (Bt(new Rect(m.xMax - 190, m.yMax - 52, 130, 36), Loc.T("<size=15>취소</size>"), btnOffC)) { buyAsk = -1; OrbitSfx.Play("tick", 0.4f); }
        }
        // 🧳 11-15 떠돌이 상인 개선 — 시안 shop-mock.html 배치 그대로 (1280×720 시안 좌표 × 600/720)
        //    위: 내 청소선 5칸 (맞춤 부품이 노리는 칸 = 노란 테두리 · ▼) · 아래 왼쪽: 보급 셋 · 아래 오른쪽: 약한 칸 맞춤 부품 둘 · 맨 아래: 적재 · 조종실로
        static readonly Color ShopLine = new Color(0.173f, 0.227f, 0.4f), ShopPanel = new Color(0.086f, 0.125f, 0.239f), ShopTeal = new Color(0.373f, 0.878f, 0.816f), ShopTeal2 = new Color(0.122f, 0.561f, 0.533f), ShopAmber2 = new Color(0.949f, 0.722f, 0.294f);
        readonly Rect[] shopCardR = new Rect[8];
        void ShopRoom()
        {
            if (sim.S.gearV > 0) { GearShopRoom(); return; }   // 11-20 장비 — 진열대 자리에 보급 상자 (SweepHudGacha.cs)
            var S = sim.S;
            bool askOpen = buyAsk >= 0; if (askOpen) GUI.enabled = false;                // 확인 창이 떠 있으면 뒤 단추는 막는다
            GUI.color = Th.room; GUI.DrawTexture(new Rect(0, 0, vw, RefH), white);   // 🎨 배 테마
            GUI.color = Th.scan; for (float yy = 0; yy < RefH; yy += 4) GUI.DrawTexture(new Rect(0, yy, vw, 1), white);
            GUI.color = Color.white;
            const float K = RefH / 720f; float X0 = (vw - 1280 * K) / 2;
            Rect M(float x, float y, float ww, float hh) => new Rect(X0 + x * K, y * K, ww * K, hh * K);
            var w = M(40, 26, 1200, 672);
            float now = Time.unscaledTime;
            // ── 머리 — 이름 · 머무는 화면(네모) · 돈
            var hd = M(40, 26, 1200, 54);
            string ttl = "<size=22><b><color=#ffdf95>" + Loc.T("떠돌이 상인") + "</color></b></size>";
            float ttlW = label.CalcSize(new GUIContent(ttl)).x;
            Lbl(new Rect(hd.x, hd.y + 6, ttlW + 4, 34), ttl, label);
            {
                int mx = Mathf.Max(1, sim.MerchantStayMax), on = Mathf.Clamp(S.merchantStay, 0, mx); float px = hd.x + ttlW + 18, py = hd.y + 18;
                for (int i = 0; i < mx; i++)
                {
                    var pr = new Rect(px + i * 18, py, 12, 12);
                    if (i < on) { GUI.color = ShopAmber2; GUI.DrawTexture(pr, white); } else Frame(pr, new Color(0.25f, 0.32f, 0.54f), 2);
                    GUI.color = Color.white;
                }
                string st = on >= 2 ? string.Format(Loc.T("{0}판 뒤 출항"), on) : Loc.T("다음 출동 때 출항");
                Lbl(new Rect(px + mx * 18 + 4, py - 5, 220, 22), "<size=12><color=#8a93a3>" + st + "</color></size>", label);
            }
            string money = "<size=18><color=#ffdf95>" + KNum.Fmt(S.cash) + "</color></size>"; float moneyW = cost.CalcSize(new GUIContent(money)).x;
            Lbl(new Rect(hd.x, hd.y + 10, hd.width, 26), money, cost); OrbIco(hd.xMax - moneyW - 24, hd.y + 15, 16);

            // ── 내 청소선 5칸 (09-25 사장님 「어디에 들어가는지 이해가 어렵다」 → 11-15 위 한 줄로)
            if (S.parts == null || S.parts.Length != 5) S.parts = new[] { -1, -1, -1, -1, -1 };
            var target = new bool[5];
            if (S.shop != null) for (int k = 0; k < S.shop.Count; k++) { int id = S.shop[k]; if (id >= 0 && id < Parts.Defs.Length && !sim.ShopSold(k)) target[Parts.Defs[id].slot] = true; }
            int hotNow = testShopHot >= 0 ? testShopHot : shopHot; shopHot = -1;
            var sp = M(40, 96, 1200, 118);
            GUI.color = new Color(0.067f, 0.102f, 0.2f); GUI.DrawTexture(sp, white); Frame(sp, ShopLine, 2); GUI.color = Color.white;
            float sw = (1200 - 28 - 48) / 5f;
            for (int i = 0; i < 5; i++)
            {
                var r = M(54 + i * (sw + 12), 108, sw, 94); slotRects[i] = r;
                int id = S.parts[i]; bool hot = hotNow == i, tg = target[i];
                float fl = Mathf.Clamp01(1 - (now - slotFlash[i]) / 0.5f);
                GUI.color = Color.Lerp(ShopPanel, new Color(0.165f, 0.239f, 0.478f), Mathf.Max(fl, hot ? 0.6f : 0)); GUI.DrawTexture(r, white); GUI.color = Color.white;
                if (fl > 0) Frame(r, ShopTeal, 2); else if (hot || tg) Frame(r, ShopAmber2, hot ? 3 : 2); else if (id >= 0) Frame(r, ShopLine, 2); else DashFrame(r, new Color(0.25f, 0.32f, 0.54f));
                if (tg && fl <= 0) Lbl(new Rect(r.center.x - 10, r.yMax - 3, 20, 14), "<size=11><color=#f2b84b>▼</color></size>", center);
                Lbl(new Rect(r.x + 10, r.y + 6, r.width - 20, 16), "<size=10><color=" + InkHex + ">" + SlotTxt(i) + "</color></size>", label);
                if (id < 0 || id >= Parts.Defs.Length) continue;
                var d = Parts.Defs[id];
                Lbl(new Rect(r.x + 10, r.y + 24, r.width - 20, 20), Fit("<color=#" + ColorUtility.ToHtmlStringRGB(RarCol[d.rar]) + ">" + d.name + "</color>", 13, r.width - 22, label, 9), label);
                Lbl(new Rect(r.x + 10, r.y + 48, r.width - 20, 18), Fit("<color=#5fe0d0>" + d.desc + "</color>", 11, r.width - 22, label, 8), label);
            }

            // ── 아래 두 구역 — 보급 (다음 출동 한 판) · 부품 (약한 칸 맞춤)
            Lbl(M(40, 238, 700, 24), "<size=15>" + Loc.T("보급") + "</size>  <size=12><color=#8a93a3>" + Loc.T("다음 출동 한 판") + "</color></size>", label);
            Lbl(M(770, 238, 470, 24), "<size=15>" + Loc.T("부품") + "</size>  <size=12><color=#8a93a3>" + Loc.T("약한 칸 맞춤") + "</color></size>", label);
            int si = 0, pi = 0;
            for (int k = 0; k < shopCardR.Length; k++) shopCardR[k] = default;
            if (S.shop != null)
                for (int k = 0; k < S.shop.Count && k < shopCardR.Length; k++)
                {
                    int id = S.shop[k]; bool cn = SweepSim.IsCons(id);
                    if (!cn && (id < 0 || id >= Parts.Defs.Length)) continue;
                    Rect r;
                    if (cn) { if (si >= 3) continue; r = M(40 + si * 238, 268, 224, 330); si++; }
                    else { if (pi >= 2) continue; r = M(770 + pi * 242, 268, 228, 330); pi++; }
                    shopCardR[k] = r;
                    ShopCard(k, id, r, w);
                }
            if (pi == 0)
            {
                var r = M(770, 268, 470, 330); DashFrame(r, new Color(0.2f, 0.25f, 0.4f));
                Lbl(r, "<size=13><color=#5a6478>" + Loc.T("더 좋은 부품 없음") + "</color></size>", center);
            }

            // ── 아래 띠 — 적재 · 조종실로
            {
                var ft = M(40, 610, 1200, 44);   // 11-15 맨 아래 뉴스 띠의 어두운 그늘을 피해 위로 (시안 654)
                Lbl(new Rect(ft.x, ft.y + 9, 60, 20), "<size=13><color=#aab3c4>" + Loc.T("적재") + "</color></size>", label);
                var chips = new List<string>();
                if (S.nGate > 0) chips.Add(SweepSim.ConsName[SweepSim.ConsGate - SweepSim.Cons0]);
                if (S.nVolley > 0) chips.Add(SweepSim.ConsName[SweepSim.ConsVolley - SweepSim.Cons0]);
                if (S.nFuel > 0) chips.Add(SweepSim.ConsName[0]);
                if (S.nDmg > 0) chips.Add(SweepSim.ConsName[2]);
                if (S.nVal > 0) chips.Add(SweepSim.ConsName[3]);
                float cx = ft.x + label.CalcSize(new GUIContent("<size=13>" + Loc.T("적재") + "</size>")).x + 12;
                if (chips.Count == 0) Lbl(new Rect(cx, ft.y + 9, 120, 20), "<size=13><color=#8a93a3>" + Loc.T("없음") + "</color></size>", label);
                foreach (var c in chips)
                {
                    string ct = "<size=12><color=#5fe0d0>" + c + "</color></size>"; float cw = label.CalcSize(new GUIContent(ct)).x + 16;
                    var cr = new Rect(cx, ft.y + 6, cw, 24);
                    GUI.color = new Color(0.059f, 0.184f, 0.2f); GUI.DrawTexture(cr, white); Frame(cr, ShopTeal2, 2); GUI.color = Color.white;
                    Lbl(cr, ct, center); cx += cw + 8;
                }
                consRect = new Rect(cx, ft.y + 6, 60, 24);                       // 산 보급이 날아가 붙는 자리
                var bk = new Rect(ft.xMax - 130, ft.y, 130, ft.height);
                GUI.color = new Color(0.059f, 0.184f, 0.2f); GUI.DrawTexture(bk, white); Frame(bk, ShopTeal2, 2); GUI.color = Color.white;
                Lbl(bk, "<size=15><color=#5fe0d0>" + Loc.T("조종실로") + "</color></size>", center);   // 단추 스타일로 그리면 글자가 흐려져 글은 따로
                if (Bt(bk, GUIContent.none, GUIStyle.none) && buyAsk < 0) { GoFlow(2); OrbitSfx.Play("tick", 0.6f); }
            }
            if (askOpen) { GUI.enabled = true; BuyAskWin(w); GUI.enabled = false; }
            // 날아가는 카드
            for (int i = flyCards.Count - 1; i >= 0; i--)
            {
                var f = flyCards[i]; float k = (now - f.t0) / 0.5f;
                if (k >= 1) { flyCards.RemoveAt(i); if (f.slot >= 0) slotFlash[f.slot] = now; BuyFx(f.b.center, f.c, true, f.slot >= 0 ? Parts.SlotName[f.slot] + Loc.T(" 장착!") : Loc.T("적재!")); continue; }
                float e = k * k * (3 - 2 * k);
                var rr = new Rect(Mathf.Lerp(f.a.x, f.b.x, e), Mathf.Lerp(f.a.y, f.b.y, e) - Mathf.Sin(k * Mathf.PI) * 60, Mathf.Lerp(f.a.width, f.b.width, e), Mathf.Lerp(f.a.height, f.b.height, e));
                var ftx = ItemTex(f.id);
                if (ftx != null) { float sz = Mathf.Lerp(52, 30, e); GUI.color = new Color(f.c.r, f.c.g, f.c.b, 0.35f); GUI.DrawTexture(new Rect(rr.center.x - sz * 0.75f, rr.center.y - sz * 0.75f, sz * 1.5f, sz * 1.5f), texDisc); GUI.color = Color.white; GUI.DrawTexture(new Rect(rr.center.x - sz / 2, rr.center.y - sz / 2, sz, sz), ftx); }   // 부품 그림이 제 자리로 날아간다
                else { GUI.color = new Color(f.c.r, f.c.g, f.c.b, 0.3f); GUI.DrawTexture(rr, white); Frame(rr, f.c, 2); GUI.color = Color.white; Lbl(rr, "<size=14><b>" + f.txt + "</b></size>", center); }
            }
        }
        /// <summary>🧳 11-15 진열 카드 하나 — 그림 · 이름 · 꼬리표 · 효과(보급은 큰 한 줄 · 관문 폭약은 관문 이름과 남은 체력 · 부품은 ▲▼ 비교) · 값 단추</summary>
        void ShopCard(int k, int id, Rect r, Rect w)
        {
            var S = sim.S; bool cn = SweepSim.IsCons(id), sold = sim.ShopSold(k), loaded = cn && sim.ConsLoaded(id), done = sold || loaded;
            int slot = cn ? -1 : Parts.Defs[id].slot, rar = cn ? 0 : Parts.Defs[id].rar;
            bool gate = id == SweepSim.ConsGate, hot = false;   // 11-15 PM 「노란 테두리 뜻이 안 읽힘」 — 빼고 글로 (미니멀)
            bool ov = r.Contains(Event.current.mousePosition);
            if (ov && slot >= 0 && !done) shopHot = slot;
            GUI.color = ShopPanel; GUI.DrawTexture(r, white);
            Frame(r, done ? ShopTeal2 : hot ? ShopAmber2 : ShopLine, 2 + (ov && !done ? 1 : 0)); GUI.color = Color.white;
            var ic = new Rect(r.x + 12, r.y + 12, r.width - 24, 77);
            GUI.color = new Color(0.051f, 0.082f, 0.188f); GUI.DrawTexture(ic, white); Frame(ic, done ? ShopTeal2 : ShopLine, 2); GUI.color = Color.white;
            var itx = ItemTex(id); if (itx != null) GUI.DrawTexture(new Rect(ic.center.x - 30, ic.center.y - 30, 60, 60), itx);
            string nm = cn ? SweepSim.ConsName[id - SweepSim.Cons0] : Parts.Defs[id].name;
            Lbl(new Rect(r.x + 12, ic.yMax + 8, r.width - 24, 22), Fit("<color=#" + (cn ? "e8ecf6" : ColorUtility.ToHtmlStringRGB(RarCol[rar])) + ">" + nm + "</color>", 15, r.width - 26, label, 10), label);
            string tag = cn ? "" : Parts.SlotName[slot] + " · " + Parts.RarName[rar];
            if (tag.Length > 0) Lbl(new Rect(r.x + 12, ic.yMax + 30, r.width - 24, 16), Fit("<color=#aab3c4>" + tag + "</color>", 10, r.width - 26, label, 8), label);
            var bb = new Rect(r.x + 12, r.yMax - 12 - 38, r.width - 24, 38);
            var ef = new Rect(r.x + 12, ic.yMax + 52, r.width - 24, bb.y - ic.yMax - 58);
            if (cn)
            {
                Lbl(new Rect(ef.x, ef.y, ef.width, 24), Fit("<color=#5fe0d0>" + SweepSim.ConsDesc[id - SweepSim.Cons0] + "</color>", 16, ef.width - 2, label, 10), label);
                string sub = SweepSim.ConsSub[id - SweepSim.Cons0];
                if (sub.Length > 0) Lbl(new Rect(ef.x, ef.y + 26, ef.width, 18), Fit("<color=#aab3c4>" + sub + "</color>", 11, ef.width - 2, label, 8), label);
                if (gate && sim.ShopGateOn)
                {   // 관문 이름 · 남은 체력 (지난 판 기록이 없으면 체력 숫자)
                    double left = S.shopGateLeft; float gy = ef.y + 32;
                    Lbl(new Rect(ef.x, gy, ef.width, 18), Fit("<color=#aab3c4>" + Loc.T("막힌 관문") + " · " + sim.ShopGateName + "</color>", 12, ef.width - 2, label, 9), label);
                    string rt = left >= 0 ? Loc.T("남은 체력") + " " + Mathf.RoundToInt((float)left * 100) + "%" : Loc.T("체력") + " " + KNum.Short(sim.ShopGateHp);
                    float rw = label.CalcSize(new GUIContent("<size=11>" + rt + "</size>")).x + 4;
                    Lbl(new Rect(ef.x, gy + 20, ef.width, 18), "<size=11><color=#e8ecf6>" + rt + "</color></size>", cost);
                    var bar = new Rect(ef.x, gy + 24, ef.width - rw - 8, 10);
                    GUI.color = new Color(0.051f, 0.082f, 0.188f); GUI.DrawTexture(bar, white);
                    GUI.color = new Color(1f, 0.478f, 0.42f); GUI.DrawTexture(new Rect(bar.x + 2, bar.y + 2, (bar.width - 4) * (float)(left >= 0 ? left : 1), bar.height - 4), white);
                    Frame(bar, new Color(0.25f, 0.32f, 0.54f), 2); GUI.color = Color.white;
                }
            }
            else PartFxRows(id, ef, 13, true);
            // 값 단추 — 살 수 있음(호박색) · 돈 부족(어둡게) · 적재됨/장착됨(청록)
            double price = sim.ShelfPrice(k); bool can = !done && S.cash >= price;
            if (done)
            {
                GUI.color = new Color(0.059f, 0.184f, 0.2f); GUI.DrawTexture(bb, white); Frame(bb, ShopTeal2, 2); GUI.color = Color.white;
                Lbl(bb, "<size=14><color=#5fe0d0>" + (cn ? Loc.T("적재됨") : Loc.T("장착됨")) + "</color></size>", center);
            }
            else
            {
                GUI.color = can ? new Color(0.227f, 0.173f, 0.047f) : new Color(0.086f, 0.11f, 0.188f); GUI.DrawTexture(bb, white); Frame(bb, can ? ShopAmber2 : new Color(0.25f, 0.32f, 0.54f), 2); GUI.color = Color.white;
                string pt = can ? "<size=14><color=#ffdf95>" + KNum.Short(price) + "</color></size>" : "<size=12><color=#6d7690>" + KNum.Short(price) + " · " + Loc.T("돈 부족") + "</color></size>";
                float pw = label.CalcSize(new GUIContent(pt)).x, x0 = bb.center.x - (pw + 20) / 2;
                if (can) OrbIco(x0, bb.center.y - 7, 14); else { var c0 = GUI.color; GUI.color = new Color(1, 1, 1, 0.35f); OrbIco(x0, bb.center.y - 7, 14); GUI.color = c0; }
                float th = label.CalcSize(new GUIContent(pt)).y; Lbl(new Rect(x0 + 20, bb.center.y - th / 2, pw + 4, th), pt, label);   // 11-15 PM 「동전과 숫자가 어긋남」 — 글 높이로 가운데
            }
            bool click = Bt(r, GUIContent.none, GUIStyle.none);                    // 🛒 09-27 사장님 「물건 칸 전체를 클릭하면 구입하시겠습니까?」
            if (click && buyAsk < 0 && !done)
            {
                if (!can) OrbitSfx.Play("clank", 0.35f, 0.05f, 0f);
                else if (PlayerPrefs.GetInt("orbit.shopQuick", 0) == 1) ShopBuy(k, r, w);   // 「다음부터 바로 구매」
                else { buyAsk = k; buyAskR = r; buyAskChk = false; OrbitSfx.Play("tick", 0.6f); }
            }
        }
            void DashFrame(Rect r, Color c)                                      // 점선 테두리 — 빈 칸
        {
            GUI.color = new Color(c.r, c.g, c.b, 0.7f);
            for (float x = r.x; x < r.xMax; x += 6) { float l = Mathf.Min(3, r.xMax - x); GUI.DrawTexture(new Rect(x, r.y, l, 1), white); GUI.DrawTexture(new Rect(x, r.yMax - 1, l, 1), white); }
            for (float y = r.y; y < r.yMax; y += 6) { float l = Mathf.Min(3, r.yMax - y); GUI.DrawTexture(new Rect(r.x, y, 1, l), white); GUI.DrawTexture(new Rect(r.xMax - 1, y, 1, l), white); }
            GUI.color = Color.white;
        }

        // 🔩 11-13 효과 줄 — 한 줄에 하나 · 오른쪽 끝에 지금 낀 것 대비 ▲▼ 차이 (가게 · 보상 공용 · 설계안 4-3)
        struct FxRow { public string t, d; public bool bad, up, dim; }
        static double PartVal(int id, string k) { double v = 0; var d = Parts.Defs[id]; for (int i = 0; i < d.k.Length; i++) if (d.k[i] == k) v += d.v[i]; return v; }
        static bool PartHas(int id, string k) => System.Array.IndexOf(Parts.Defs[id].k, k) >= 0;
        static bool HiddenKey(string k) => k == Parts.RetireKey || k == "div";
        List<FxRow> PartRows(int id)
        {
            var rows = new List<FxRow>(); var np = Parts.Defs[id];
            int cur = sim.S.parts != null && sim.S.parts.Length == 5 ? sim.S.parts[np.slot] : -1;
            bool cmp = cur >= 0 && cur != id && cur < Parts.Defs.Length;              // 빈 칸이면 화살표 없음
            var seen = new HashSet<string>();
            foreach (var ln in Parts.Fx(id))
            {
                var row = new FxRow { t = (ln.bad ? "▼ " : "") + ln.text, bad = ln.bad, d = "" };
                if (cmp && !string.IsNullOrEmpty(ln.k) && seen.Add(ln.k))
                {
                    double nv = PartVal(id, ln.k);
                    if (!PartHas(cur, ln.k)) { row.up = nv >= 0; row.d = row.up ? "▲" : "▼"; }   // 새로 생기는 효과 — 화살표만
                    else
                    {
                        double dv = nv - PartVal(cur, ln.k); string dt = Parts.DeltaText(ln.k, dv);
                        if (System.Math.Abs(dv) > 1e-9 && dt.Length > 0) { row.up = dv > 0; row.d = (row.up ? "▲ " : "▼ ") + dt; }
                    }
                }
                rows.Add(row);
            }
            if (cmp)
            {   // 지금 부품에만 있던 효과 — 사라짐
                var cp = Parts.Defs[cur];
                for (int i = 0; i < cp.k.Length; i++)
                {
                    string k = cp.k[i]; if (HiddenKey(k) || PartHas(id, k) || !seen.Add(k)) continue;
                    double cv = PartVal(cur, k); string dt = Parts.DeltaText(k, cv);
                    if (cv > 0) rows.Add(new FxRow { t = "▼ " + Parts.KeyName(k), bad = true, d = "▼" + (dt.Length > 0 ? " " + dt : "") });
                    else if (cv < 0) rows.Add(new FxRow { t = Parts.KeyName(k), dim = true, up = true, d = "▲" + (dt.Length > 0 ? " " + dt : "") });   // 지금 부품의 대가가 사라짐
                }
            }
            return rows;
        }
        /// <summary>효과 줄을 a 안에 그린다 — 넘치면 줄 높이를 줄임</summary>
        void PartFxRows(int id, Rect a, int fs, bool wrap = false)
        {
            var rows = PartRows(id); if (rows.Count == 0) return;
            float rh = Mathf.Min(fs + 7, a.height / rows.Count), dw = 46, y = a.y;
            var c0 = GUI.color;
            for (int i = 0; i < rows.Count; i++)
            {
                var rw = rows[i];
                string tc = rw.bad ? DownHex : rw.dim ? InkHex : "#e8edf3";
                float dwi = wrap && rw.d.Length == 1 ? 18 : dw;                   // 11-15 가게 — 화살표만 있는 줄은 글자 칸을 넓게
                float tw = a.width - (rw.d.Length > 0 ? dwi : 0);
                string tx = "<size=" + fs + "><color=" + tc + ">" + rw.t + "</color></size>";
                bool two = wrap && label.CalcSize(new GUIContent(tx)).x > tw - 2 && y + rh * 2 <= a.yMax + 2;   // 11-15 PM 「작은 글이 너무 작다」 — 줄이지 말고 두 줄로
                if (two) { var ws = new GUIStyle(label) { wordWrap = true }; Lbl(new Rect(a.x, y, tw, rh * 2 + 2), tx, ws); }
                else Lbl(new Rect(a.x, y, tw, rh + 2), Fit("<color=" + tc + ">" + rw.t + "</color>", fs, tw - 2, label, wrap ? 10 : 8), label);
                if (rw.d.Length > 0) Lbl(new Rect(a.xMax - dwi, y, dwi, rh + 2), "<size=" + (fs - 1) + "><color=" + (rw.up ? UpHex : DownHex) + ">" + rw.d + "</color></size>", cost);
                y += two ? rh * 2 : rh;
            }
            GUI.color = c0;
        }
        public int testShopTip = -1;                                          // 에디터 시험용 (ClipProbeTour) — 11-13 자세히 창 삭제 · 자리만 남김
    }
}
