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
        static readonly Vector2[] SlotAt = { new Vector2(0.5f, 0.92f), new Vector2(0.5f, 0.07f), new Vector2(0.26f, 0.81f), new Vector2(0.5f, 0.33f), new Vector2(0.5f, 0.66f) };   // hull.png 위 자리 — 꼬리 · 코 · 날개 · 창 · 해치
        static readonly Vector2[] SlotTag = { new Vector2(0.66f, 0.95f), new Vector2(0.66f, 0.05f), new Vector2(0.1f, 0.94f), new Vector2(0.72f, 0.33f), new Vector2(0.71f, 0.62f) };
        static Texture2D shipTex; int shopHot = -1; readonly float[] slotFlash = { -9, -9, -9, -9, -9 }; Rect consRect;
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
        public void TestShopBuy(int k) => ShopBuy(k, new Rect(ox + 316 + k % 3 * 196, 74 + k / 3 * 240, 184, 228), new Rect(ox + 50, 14, 860, 572));   // 에디터 캡처용 — 산 직후 날아가는 카드 · 장착 글자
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
        void ShopRoom()
        {
            var S = sim.S;
            bool askOpen = buyAsk >= 0; if (askOpen) GUI.enabled = false;                // 확인 창이 떠 있으면 뒤 단추는 막는다
            GUI.color = Th.room; GUI.DrawTexture(new Rect(0, 0, vw, RefH), white);   // 🎨 배 테마
            GUI.color = Th.scan; for (float yy = 0; yy < RefH; yy += 4) GUI.DrawTexture(new Rect(0, yy, vw, 1), white);
            GUI.color = Color.white;
            var w = new Rect(ox + 50, 14, 860, 572);
            // 제목 · 부제 · 돈 — 부제는 제목과 돈 사이에 맞춤 (10-10 영어 부제가 「Cash 500M · Keys 0」을 덮음)
            string ttl = "<size=24><b><color=#ffdf95>" + (S.merchant ? (Loc.En ? "Traveling Merchant" : "떠돌이 상인") : Loc.T("부품 가게")) + "</color></b></size>";
            string money = "<size=14><color=#ffdf95>" + KNum.Fmt(S.cash) + "</color>        <color=#d8ccff>" + S.keys + "</color></size>";   // 🔮 코어 아이콘이 들어갈 자리 (아래에서 그림)
            float ttlW = label.CalcSize(new GUIContent(ttl)).x, moneyW = cost.CalcSize(new GUIContent(money)).x + 20;
            Lbl(new Rect(w.x, w.y, ttlW + 4, 34), ttl, label);   // 11-13 제목 옆 설명글 삭제 (미니멀 · 설계안 4-4)
            Lbl(new Rect(w.x, w.y + 6, w.width, 24), money, cost); OrbIco(w.xMax - moneyW, w.y + 7); { float kw = cost.CalcSize(new GUIContent("<size=14>" + S.keys + "</size>")).x; CoreIco(w.xMax - kw - 22, w.y + 7, 18); }
            // 🚀 내 청소선 — 그림 위에 부품 칸 다섯 (09-25 사장님 「어디에 들어가는지 이해가 어렵다」 · 시안 https://claude.ai/artifact/6bRbq2eUNE6dXqsSgqvHND)
            if (shipTex == null) shipTex = Resources.Load<Texture2D>("ship/hull");
            var L = new Rect(w.x, w.y + 60, 250, 162);
            Lbl(new Rect(L.x, L.y - 22, L.width, 20), Loc.T("<size=11><color=#8a93a3>내 청소선 · 부품 칸 다섯</color></size>"), label);
            GUI.color = new Color(0.04f, 0.05f, 0.075f); GUI.DrawTexture(L, white); Frame(L, new Color(0.15f, 0.18f, 0.23f), 1);
            var hr = new Rect(L.x + 5, L.y + 4, 240, 150);
            if (shipTex != null) { GUI.color = new Color(1, 1, 1, 0.92f); GUI.DrawTexture(hr, shipTex); }
            int hotNow = testShopHot >= 0 ? testShopHot : shopHot; shopHot = -1;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8);
            for (int i = 0; i < 5; i++)
            {
                bool has = S.parts != null && i < S.parts.Length && S.parts[i] >= 0, hot = hotNow == i; var c = hot ? SweepGame.Amber : SlotInk;
                for (int q = 0; q < (i == 2 ? 2 : 1); q++)
                {
                    var sp = new Vector2(hr.x + hr.width * (i == 2 ? (q == 0 ? 0.26f : 0.74f) : SlotAt[i].x), hr.y + hr.height * SlotAt[i].y);
                    float s = hot ? 30 + 6 * pulse : 24; var sr = new Rect(sp.x - s / 2, sp.y - s / 2, s, s);
                    if (q == 0) slotRects[i] = sr;
                    if (hot) { GUI.color = new Color(c.r, c.g, c.b, 0.25f + 0.2f * pulse); GUI.DrawTexture(new Rect(sr.x - 8, sr.y - 8, sr.width + 16, sr.height + 16), texDisc); }
                    GUI.color = new Color(c.r * 0.2f, c.g * 0.2f, c.b * 0.2f, has ? 0.85f : 0.45f); GUI.DrawTexture(sr, white);
                    if (has || hot) Frame(sr, c, hot ? 2.5f : 2); else DashFrame(sr, c);
                    GUI.color = Color.white; Lbl(sr, "<size=" + (hot ? 15 : 12) + "><b><color=#" + ColorUtility.ToHtmlStringRGB(c) + ">" + SlotMark[i] + "</color></b></size>", center);
                }
                var tp = new Vector2(hr.x + hr.width * SlotTag[i].x, hr.y + hr.height * SlotTag[i].y);
                GUI.color = new Color(0.03f, 0.04f, 0.06f, 0.82f); GUI.DrawTexture(new Rect(tp.x - Parts.SlotName[i].Length * 6 - 5, tp.y - 8, Parts.SlotName[i].Length * 12 + 10, 16), white); GUI.color = Color.white;   // 배 그림 위에서도 읽히게
                Lbl(new Rect(tp.x - 40, tp.y - 8, 80, 16), "<size=10><b><color=#" + ColorUtility.ToHtmlStringRGB(c) + ">" + Parts.SlotName[i] + "</color></b></size>", center);
            }
            // 칸 목록 — 모양 · 지금 끼운 것 (띠 색 = 끼운 부품 등급 · 11-13)
            for (int i = 0; i < 5; i++)
            {
                var r = new Rect(L.x, L.yMax + 8 + i * 43, L.width, 38);
                int id = S.parts != null && i < S.parts.Length ? S.parts[i] : -1; bool hot = hotNow == i;
                var c = hot ? SweepGame.Amber : id >= 0 && id < Parts.Defs.Length ? RarCol[Parts.Defs[id].rar] : new Color(0.25f, 0.28f, 0.33f);
                float fl = Mathf.Clamp01(1 - (Time.unscaledTime - slotFlash[i]) / 0.6f);
                GUI.color = Color.Lerp(hot ? new Color(c.r * 0.12f + 0.06f, c.g * 0.12f + 0.07f, c.b * 0.12f + 0.09f) : new Color(0.08f, 0.1f, 0.14f), new Color(c.r * 0.45f, c.g * 0.45f, c.b * 0.45f), fl); GUI.DrawTexture(r, white);
                Frame(r, hot ? c : new Color(0.15f, 0.18f, 0.23f), hot ? 2 : 1);
                GUI.color = c; GUI.DrawTexture(new Rect(r.x, r.y, 4, r.height), white); GUI.color = Color.white;
                var ic = new Rect(r.x + 8, r.y + 3, 32, 32);
                if (id >= 0 && ItemTex(id) != null) GUI.DrawTexture(ic, ItemTex(id)); else DashFrame(ic, new Color(0.25f, 0.28f, 0.33f));
                string slotTx = "<size=10><b><color=" + InkHex + ">" + SlotTxt(i) + "</color></b></size>";
                float slotW = label.CalcSize(new GUIContent(slotTx)).x;   // 🌐 칸 이름 폭만큼 부품 이름을 민다 (영어 Launcher 는 길다)
                Lbl(new Rect(r.x + 46, r.y - 1, slotW + 4, 20), slotTx, label);
                if (id < 0) { Lbl(new Rect(r.x + 46, r.y + 17, r.width - 50, 18), Loc.T("<size=12><color=#3f4652>비어 있음</color></size>"), label); continue; }
                var d = Parts.Defs[id];
                float nmX = Mathf.Max(100, 46 + slotW + 8);
                Lbl(new Rect(r.x + nmX, r.y - 1, r.width - nmX - 4, 20), Fit("<b><color=#" + ColorUtility.ToHtmlStringRGB(RarCol[d.rar]) + ">" + d.name + "</color></b>", 12, r.width - nmX - 6, label, 9), label);   // 10-10 영어 「Kessler's Gold Tooth」가 칸을 넘었다
                Lbl(new Rect(r.x + 46, r.y + 17, r.width - 50, 20), Fit("<color=#a9b6c9>" + d.desc + "</color>", 10, r.width - 52, label, 8), label);   // 11-13 문구를 짧게 해 8 까지만 줄임
            }
            // 🧃 다음 판 소모품
            string cons = (S.nFuel > 0 ? Loc.T("연료 +") + S.nFuel + Loc.T("초  ") : "") + (S.nDmg > 0 ? Loc.T("화력 +") + S.nDmg + "%  " : "") + (S.nVal > 0 ? Loc.T("값 +") + S.nVal + "%" : "");
            var tray = new Rect(L.x, L.yMax + 8 + 5 * 43 + 2, L.width, 26); consRect = tray;
            DashFrame(tray, new Color(0.2f, 0.24f, 0.3f));
            Lbl(new Rect(tray.x + 8, tray.y + 4, tray.width - 12, 18), Loc.T("<size=11><color=#8a93a3>다음 출동 때 쓰일 것</color>  ") + (cons.Length > 0 ? "<color=#9ff0bf><b>" + cons + "</b></color>" : Loc.T("<color=#3f4652>없음</color>")) + "</size>", label);

            // 진열 여섯 — 3 × 2, 오른쪽
            var RR = new Rect(w.x + 266, w.y + 60, w.width - 266, 0);
            Lbl(new Rect(RR.x, RR.y - 22, RR.width, 20), Loc.T("<size=11><color=#8a93a3>오늘의 진열</color></size>"), label);   // 설명은 제목 줄로 — 「오늘의 반값」 띠에 가려졌다
            float cw = (RR.width - 2 * 12) / 3, ch2 = 228;   // 10-12 222 → 228 — 비교 줄 다섯 줄(교체 · 손익 넷)이 단추 밑으로 들어갔다
            for (int k = 0; k < 6; k++)
            {
                var r = new Rect(RR.x + (k % 3) * (cw + 12), RR.y + (k / 3) * (ch2 + 12), cw, ch2);
                if (S.shop == null || k >= S.shop.Count)
                {
                    GUI.color = new Color(0.045f, 0.05f, 0.065f); GUI.DrawTexture(r, white); Frame(r, new Color(0.13f, 0.14f, 0.17f), 1); GUI.color = Color.white;
                    Lbl(r, Loc.T("<size=13><color=#3f4652>판매 완료</color></size>"), center);
                    continue;
                }
                int id = S.shop[k]; bool key = id == Parts.Key, cn = SweepSim.IsCons(id), sale = k == S.shopSale && sim.ShelfPrice(k) < sim.PartPrice(id);   // 11-01 최저가 10 이면 값이 그대로인데 「반값」이 떴다
                int slot = key || cn ? -1 : Parts.Defs[id].slot, rar = key || cn ? 0 : Parts.Defs[id].rar;
                Color rc = key ? KeyCol : cn ? RarCol[0] : RarCol[rar];
                bool ov = r.Contains(Event.current.mousePosition);
                if (ov && slot >= 0) shopHot = slot;
                // 🎨 11-13 색은 등급에만 — 테두리 + 이름 · 전설은 3px · 깜빡임 · 반값 띠 삭제 (설계안 4-3)
                GUI.color = new Color(0.047f, 0.063f, 0.094f); GUI.DrawTexture(r, white);
                Frame(r, rc, (rar == 3 ? 3 : 2) + (ov ? 1 : 0));
                GUI.color = Color.white;
                string dt = key ? Loc.T("코어 +1 · 핵심 칸 하나") : cn ? Loc.T("다음 출동 한 번용") : SlotTxt(slot);
                Lbl(new Rect(r.x + 8, r.y + 5, r.width - 16, 18), Fit("<color=" + InkHex + ">" + dt + "</color>", 11, r.width - 18, label, 9), label);   // 칸 = 모양 + 회색 글자
                string nm = key ? Loc.T("양자 코어") : cn ? SweepSim.ConsName[id - SweepSim.Cons0] : Parts.Defs[id].name;
                var itx = ItemTex(id);
                if (itx != null) { GUI.color = new Color(1, 1, 1, 0.08f); GUI.DrawTexture(new Rect(r.x + 8, r.y + 28, 48, 48), texDisc); GUI.color = Color.white; GUI.DrawTexture(new Rect(r.x + 6, r.y + 26, 52, 52), itx); }
                Lbl(new Rect(r.x + 62, r.y + 38, r.width - 68, 24), Fit("<b><color=#" + (cn ? "e8edf3" : ColorUtility.ToHtmlStringRGB(rc)) + ">" + nm + "</color></b>", 15, r.width - 70, label, 10), label);   // 이름 = 등급 색
                float ly = r.y + 86, lyMax = r.yMax - 62;
                if (key || cn)
                {   // 소모품 · 열쇠 — 설명 한 줄 + 모아 둔 양
                    string desc = key ? Loc.T("◆ 보라 테두리 핵심 칸 하나 해금") : SweepSim.ConsDesc[id - SweepSim.Cons0];
                    Lbl(new Rect(r.x + 10, ly, r.width - 20, 18), Fit("<color=#e8edf3>" + desc + "</color>", 12, r.width - 22, label, 9), label);
                    string held = key ? Loc.T("<color=#8a93a3>정비고 ◆ 칸에 사용 · 코어 ") + S.keys + (Loc.En ? "" : "개") + "</color>" : ConsHeldLine(id);
                    if (held.Length > 0) Lbl(new Rect(r.x + 10, ly + 22, r.width - 20, 36), "<size=11>" + held + "</size>", small);
                }
                else
                {
                    PartFxRows(id, new Rect(r.x + 10, ly, r.width - 20, lyMax - ly), 12);
                    int cur = S.parts != null && S.parts.Length == 5 ? S.parts[slot] : -1;
                    if (cur >= 0 && cur != id) Lbl(new Rect(r.x + 10, r.yMax - 58, r.width - 20 - (sale ? 56 : 0), 18), Fit("<color=" + InkHex + ">" + string.Format(Loc.T("지금 {0}"), Parts.Defs[cur].name) + "</color>", 11, r.width - 22 - (sale ? 56 : 0), label, 8), label);   // 빈 칸이면 이 줄 없음
                }
                double price = sim.ShelfPrice(k); bool can = S.cash >= price;
                var bb = new Rect(r.x + 10, r.yMax - 38, r.width - 20, 28);
                if (sale)
                {   // 반값 — 옛 값에 줄 긋기 (단추 위 오른쪽)
                    string op = "<size=11><color=#5f6878>" + KNum.Short(sim.PartPrice(id)) + "</color></size>"; float opw = cost.CalcSize(new GUIContent(op)).x;
                    var orr = new Rect(bb.xMax - opw - 2, r.yMax - 58, opw + 2, 18);
                    Lbl(orr, op, cost);
                    GUI.color = new Color(0.37f, 0.41f, 0.47f); GUI.DrawTexture(new Rect(orr.xMax - opw - 1, orr.y + 9, opw + 1, 1), white); GUI.color = Color.white;
                }
                string ptxt = sale || !can ? "<color=" + DownHex + ">" + KNum.Short(price) + "</color>" : KNum.Short(price);
                bool clickBtn = Bt(bb, "<size=14>" + (can ? Loc.T("구매 · ") : "") + ptxt + "</size>", can ? btn : btnOff);   // 살 수 없으면 단추만 어둡게 + 값 빨강
                bool clickCard = Bt(r, GUIContent.none, GUIStyle.none);          // 🛒 09-27 사장님 「물건 칸 전체를 클릭하면 구입하시겠습니까?」
                if ((clickBtn || clickCard) && buyAsk < 0)
                {
                    if (!can) OrbitSfx.Play("clank", 0.35f, 0.05f, 0f);
                    else if (PlayerPrefs.GetInt("orbit.shopQuick", 0) == 1) ShopBuy(k, r, w);   // 「다음부터 바로 구매」
                    else { buyAsk = k; buyAskR = r; buyAskChk = false; OrbitSfx.Play("tick", 0.6f); }
                }
            }
            if (askOpen) { GUI.enabled = true; BuyAskWin(w); GUI.enabled = false; }
            // 새로고침 — 판마다 한 번 공짜
            {
                var rb = new Rect(RR.x + RR.width / 2 - 120, w.yMax - 36, 240, 32);
                bool free = S.freeRoll, can = free || S.cash >= sim.RerollPrice;
                if (Bt(rb, Loc.T("<size=13>진열 새로고침 · ") + (free ? Loc.T("<color=#9ff0bf>공짜</color>") : KNum.Fmt(sim.RerollPrice)) + "</size>", can ? btn : btnOff) && can && sim.RerollShop()) OrbitSfx.Play("tick", 0.7f);
            }
            // 날아가는 카드
            float now = Time.unscaledTime;
            for (int i = flyCards.Count - 1; i >= 0; i--)
            {
                var f = flyCards[i]; float k = (now - f.t0) / 0.5f;
                if (k >= 1) { flyCards.RemoveAt(i); if (f.slot >= 0) slotFlash[f.slot] = now; BuyFx(f.b.center, f.c, true, f.slot >= 0 ? Parts.SlotName[f.slot] + Loc.T(" 장착!") : f.id == Parts.Key ? Loc.T("코어 +1") : Loc.T("적재!")); continue; }   // 10-12 소모품 · 열쇠도 「장착!」이었다 (카드엔 「칸에 장착하지 않음」)
                float e = k * k * (3 - 2 * k);
                var rr = new Rect(Mathf.Lerp(f.a.x, f.b.x, e), Mathf.Lerp(f.a.y, f.b.y, e) - Mathf.Sin(k * Mathf.PI) * 60, Mathf.Lerp(f.a.width, f.b.width, e), Mathf.Lerp(f.a.height, f.b.height, e));
                var ftx = ItemTex(f.id);
                if (ftx != null) { float sz = Mathf.Lerp(52, 30, e); GUI.color = new Color(f.c.r, f.c.g, f.c.b, 0.35f); GUI.DrawTexture(new Rect(rr.center.x - sz * 0.75f, rr.center.y - sz * 0.75f, sz * 1.5f, sz * 1.5f), texDisc); GUI.color = Color.white; GUI.DrawTexture(new Rect(rr.center.x - sz / 2, rr.center.y - sz / 2, sz, sz), ftx); }   // 부품 그림이 제 자리로 날아간다
                else { GUI.color = new Color(f.c.r, f.c.g, f.c.b, 0.3f); GUI.DrawTexture(rr, white); Frame(rr, f.c, 2); GUI.color = Color.white; Lbl(rr, "<size=14><b>" + f.txt + "</b></size>", center); }
            }
        }
            void DashFrame(Rect r, Color c)                                      // 점선 테두리 — 빈 칸
        {
            GUI.color = new Color(c.r, c.g, c.b, 0.7f);
            for (float x = r.x; x < r.xMax; x += 6) { float l = Mathf.Min(3, r.xMax - x); GUI.DrawTexture(new Rect(x, r.y, l, 1), white); GUI.DrawTexture(new Rect(x, r.yMax - 1, l, 1), white); }
            for (float y = r.y; y < r.yMax; y += 6) { float l = Mathf.Min(3, r.yMax - y); GUI.DrawTexture(new Rect(r.x, y, 1, l), white); GUI.DrawTexture(new Rect(r.xMax - 1, y, 1, l), white); }
            GUI.color = Color.white;
        }

        /// <summary>1회용 카드 아래 줄 — 이미 모아 둔 양 (여러 개 사면 합산: BuyPart 의 nFuel · freeTix · nDmg · nVal)</summary>
        string ConsHeldLine(int id)
        {
            var S = sim.S; int c = id - SweepSim.Cons0;
            int v = c == 0 ? S.nFuel : c == 1 ? S.freeTix : c == 2 ? S.nDmg : S.nVal;
            if (v <= 0) return "";   // 10-29 GPT 「카드마다 같은 규칙 글」 — 위 띠 「다음 출동 한 번용」이 말해 준다 · 사 두면 아래 「모아 둔 것」
            string amt = c == 0 ? "+" + v + Loc.T("초") : c == 1 ? v + (Loc.En ? " tickets" : "장") : "+" + v + "%";
            return Loc.T("<color=#8a93a3>더 구매하면 합산</color>\n<color=#9ff0bf>모아 둔 것") + " " + amt + "</color>";   // 다른 카드의 「빈 칸에 끼움 / 크기 +20%」 꼴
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
        void PartFxRows(int id, Rect a, int fs)
        {
            var rows = PartRows(id); if (rows.Count == 0) return;
            float rh = Mathf.Min(fs + 7, a.height / rows.Count), dw = 46;
            var c0 = GUI.color;
            for (int i = 0; i < rows.Count; i++)
            {
                var rw = rows[i]; float y = a.y + i * rh;
                string tc = rw.bad ? DownHex : rw.dim ? InkHex : "#e8edf3";
                float tw = a.width - (rw.d.Length > 0 ? dw : 0);
                Lbl(new Rect(a.x, y, tw, rh + 2), Fit("<color=" + tc + ">" + rw.t + "</color>", fs, tw - 2, label, 8), label);
                if (rw.d.Length > 0) Lbl(new Rect(a.xMax - dw, y, dw, rh + 2), "<size=" + (fs - 1) + "><color=" + (rw.up ? UpHex : DownHex) + ">" + rw.d + "</color></size>", cost);
            }
            GUI.color = c0;
        }
        public int testShopTip = -1;                                          // 에디터 시험용 (ClipProbeTour) — 11-13 자세히 창 삭제 · 자리만 남김
    }
}
