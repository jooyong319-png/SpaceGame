using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // ♻ 11-04 고철 거래소 — 환전 창구 (시안 RZdCatBmRb43JQxp9NAPtY). 가운데 직원 · 왼쪽 시세판 · 오른쪽 차트 · 앞 카운터에서 거래
    public partial class SweepHud
    {
        static Texture2D exBg; static readonly Texture2D[] scrapTex = new Texture2D[12];
        static Texture2D Pix(string path) { var t = Resources.Load<Texture2D>(path); if (t != null) t.filterMode = FilterMode.Point; return t; }
        public static Texture2D ScrapIcon(int orbit) { if (orbit < 0 || orbit >= 12) return null; if (scrapTex[orbit] == null) scrapTex[orbit] = Pix("scrap/scrap_" + orbit); return scrapTex[orbit]; }
        int exTop;
        readonly List<int> exList = new List<int>();

        void ExchangeRoom()
        {
            var mk = sim.Mk; if (mk == null) return;
            var MS = mk.M; var S = sim.S;
            float X0 = ox;
            GUI.color = new Color(0.1f, 0.07f, 0.04f); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); GUI.color = Color.white;
            if (exBg == null) exBg = Pix("exchange/bg");
            float bgW = 1032, bgH = 576;   // 688x384 의 1.5배 — 양옆은 조금 잘린다
            if (exBg != null) GUI.DrawTexture(new Rect(X0 + 480 - bgW / 2, 0, bgW, bgH), exBg);

            exList.Clear(); for (int i = 0; i < MS.st.Count; i++) if (sim.StockListed(i)) exList.Add(i);
            if (!sim.StockListed(MS.sel)) MS.sel = exList.Count > 0 ? exList[0] : 0;
            int si = MS.sel; var ss = MS.st[si];
            double ch = mk.Change(si, 30);
            newStockBadge = 0;

            // 위 — 간판 · 시세 멈춤 · 돈
            var sign = new Rect(X0 + 332, 4, 296, 32);
            GUI.color = new Color(0.11f, 0.075f, 0.04f); GUI.DrawTexture(sign, white); Frame(sign, new Color(0.85f, 0.59f, 0.17f), 2); GUI.color = Color.white;
            Lbl(sign, Loc.T("<size=18><color=#ffdf95>고철 거래소</color></size>"), center);
            tutFrozen = new Rect(X0 + 12, 6, 200, 30);
            GUI.color = new Color(0.07f, 0.05f, 0.03f, 0.95f); GUI.DrawTexture(tutFrozen, white); Frame(tutFrozen, new Color(0.35f, 0.26f, 0.16f), 1); GUI.color = Color.white;
            Lbl(tutFrozen, Fit(Loc.T("<color=#ffc35a>시세 멈춤 · 출동 중에만 변동</color>"), 11, 190, center, 8), center);
            var cashR = new Rect(X0 + 700, 6, 200, 30);
            GUI.color = new Color(0.07f, 0.05f, 0.03f, 0.95f); GUI.DrawTexture(cashR, white); Frame(cashR, new Color(0.35f, 0.26f, 0.16f), 1); GUI.color = Color.white;
            Lbl(cashR, Fit(Loc.T("<color=#a89a84>돈</color>  <color=#ffdf95>") + KNum.Fmt(S.cash) + "</color>", 15, 190, center, 9), center);
            tutTop = sign;
            if (S.bill < SweepSim.Bills.Length)
            {   // 🧾 11-05 사장님 「거래소에서 내 청구서가 얼마 남은지 보여야겠어」 — 돈 아래 · 청구서 이름 · 남은 출동 · 부족한 돈 · 막대
                var b = SweepSim.Bills[S.bill]; var br = new Rect(X0 + 700, 40, 200, 50);
                GUI.color = new Color(0.07f, 0.05f, 0.03f, 0.95f); GUI.DrawTexture(br, white); Frame(br, new Color(0.35f, 0.26f, 0.16f), 1); GUI.color = Color.white;
                Lbl(new Rect(br.x + 8, br.y + 3, br.width - 16, 16), Fit("<color=#a89a84>" + Loc.T("청구서") + " · " + b.t + "</color>   <color=#ffc35a>" + Loc.RunsLeft(S.billDue) + "</color>", 10, br.width - 16, label, 7), label);
                double need = sim.BillAmount - S.cash;
                Lbl(new Rect(br.x + 8, br.y + 17, br.width - 16, 20), Fit(need <= 0 ? "<color=#9ff0bf>" + Loc.T("납부 가능") + "  " + KNum.Fmt(sim.BillAmount) + "</color>" : "<color=#ff9b8f>" + KNum.Fmt(need) + Loc.T(" 부족") + "</color>  <color=#7a6c58>/ " + KNum.Fmt(sim.BillAmount) + "</color>", 13, br.width - 16, label, 8), label);
                float prog = Mathf.Clamp01((float)(S.cash / System.Math.Max(1, sim.BillAmount)));
                GUI.color = new Color(0.25f, 0.19f, 0.12f); GUI.DrawTexture(new Rect(br.x + 8, br.yMax - 9, br.width - 16, 4), white);
                GUI.color = prog >= 1 ? new Color(0.62f, 0.94f, 0.75f) : new Color(1f, 0.76f, 0.35f); GUI.DrawTexture(new Rect(br.x + 8, br.yMax - 9, (br.width - 16) * prog, 4), white); GUI.color = Color.white;
            }

            // 왼쪽 시세판
            var bd = new Rect(X0 + 12, 140, 171, 235); tutList = bd;
            GUI.color = new Color(0.035f, 0.04f, 0.05f); GUI.DrawTexture(bd, white); GUI.color = Color.white;
            Lbl(new Rect(bd.x, bd.y + 2, bd.width, 18), Loc.T("<size=11><color=#ffc35a>고철 시세</color></size>"), center);
            int rowsN = 5, maxTop = Mathf.Max(0, exList.Count - rowsN);
            if (Event.current.type == EventType.ScrollWheel && bd.Contains(Event.current.mousePosition)) { exTop += Event.current.delta.y > 0 ? 1 : -1; Event.current.Use(); }
            exTop = Mathf.Clamp(exTop, 0, maxTop);
            for (int k = 0; k < rowsN && exTop + k < exList.Count; k++)
            {
                int i = exList[exTop + k]; var st = MS.st[i]; double c30 = mk.Change(i, 30);
                var rr = new Rect(bd.x + 2, bd.y + 22 + k * 42, bd.width - 4, 41);
                if (MS.sel == i) { GUI.color = new Color(0.2f, 0.15f, 0.08f); GUI.DrawTexture(rr, white); }
                GUI.color = Color.white;
                var ic = ScrapIcon(i); if (ic != null) GUI.DrawTexture(new Rect(rr.x + 2, rr.y + 4, 32, 32), ic);
                Lbl(new Rect(rr.x + 36, rr.y + 2, 90, 18), Fit("<color=#d9cdb7>" + Market.Defs[i].name + "</color>", 11, 90, label, 8), label);
                Lbl(new Rect(rr.x + 36, rr.y + 18, 70, 20), "<size=14><color=#ffc35a>" + Px(st.price) + "</color></size>", label);
                Lbl(new Rect(rr.xMax - 70, rr.y + 20, 66, 18), "<size=10>" + Tone(c30, (c30 >= 0 ? "▲" : "▼") + (System.Math.Abs(c30) * 100).ToString("0.0")) + "</size>", rRStyle());
                if (Bt(rr, GUIContent.none, GUIStyle.none)) { MS.sel = i; OrbitSfx.Play("tick", 0.3f); }
            }

            // 오른쪽 차트판
            var cb = new Rect(X0 + 777, 140, 171, 235); tutChart = cb;
            GUI.color = new Color(0.03f, 0.05f, 0.04f); GUI.DrawTexture(cb, white); GUI.color = Color.white;
            var sic = ScrapIcon(si); if (sic != null) GUI.DrawTexture(new Rect(cb.x + 4, cb.y + 4, 24, 24), sic);
            Lbl(new Rect(cb.x + 30, cb.y + 5, cb.width - 34, 20), Fit("<color=#d9f0df>" + Market.Defs[si].name + "</color>", 12, cb.width - 36, label, 8), label);
            Lbl(new Rect(cb.x + 6, cb.y + 28, cb.width - 12, 24), "<size=16><color=#ffc35a>" + Px(ss.price) + "</color></size>  <size=10>" + Tone(ch, (ch >= 0 ? "▲ " : "▼ ") + (System.Math.Abs(ch) * 100).ToString("0.0") + "%") + "</size>", label);
            var g = new Rect(cb.x + 6, cb.y + 56, cb.width - 12, 134);
            int n = Mathf.Min(24, ss.hist.Count); int start = ss.hist.Count - n;
            float lo = float.MaxValue, hi = float.MinValue;
            for (int k = 0; k < n; k++) { lo = Mathf.Min(lo, ss.hist[start + k].l); hi = Mathf.Max(hi, ss.hist[start + k].h); }
            if (n > 0)
            {
                float pad = Mathf.Max(0.001f, (hi - lo) * 0.08f); lo -= pad; hi += pad;
                float Yp(float v) => g.yMax - (v - lo) / Mathf.Max(0.0001f, hi - lo) * g.height;
                float cw = g.width / n;
                for (int k = 0; k < n; k++)
                {
                    var c = ss.hist[start + k]; bool up = c.c >= c.o; float cx = g.x + (k + 0.5f) * cw;
                    GUI.color = up ? UpCol : DnCol;
                    GUI.DrawTexture(new Rect(cx - 0.5f, Yp(c.h), 1, Mathf.Max(1, Yp(c.l) - Yp(c.h))), white);
                    float yt = Yp(Mathf.Max(c.o, c.c)), yb = Yp(Mathf.Min(c.o, c.c));
                    GUI.DrawTexture(new Rect(cx - cw * 0.35f, yt, cw * 0.7f, Mathf.Max(1.5f, yb - yt)), white);
                }
                GUI.color = Color.white;
            }
            string newsLine = ""; for (int k = MS.news.Count - 1; k >= 0 && newsLine == ""; k--) newsLine = Loc.TC(MS.news[k].head);
            tutNews = new Rect(cb.x + 4, cb.yMax - 42, cb.width - 8, 40);
            Lbl(tutNews, "<size=10><color=#a9c4b3>" + KWrap(newsLine, 10, tutNews.width) + "</color></size>", small);

            // 말풍선 — 직원이 값을 말해 준다
            var bub = new Rect(X0 + 524, 186, 204, 44);
            GUI.color = new Color(1f, 0.957f, 0.886f); GUI.DrawTexture(bub, white); Frame(bub, new Color(0.14f, 0.1f, 0.06f), 2); GUI.color = Color.white;
            string say = ss.shares <= 0 ? Loc.T("어느 고철을 보시겠어요?") : ch >= 0.05 ? Loc.T("오늘 값 좋아요. 파시겠어요?") : ch <= -0.05 ? Loc.T("오늘은 값이 낮아요.") : Loc.T("시세는 평소와 비슷해요.");
            Lbl(new Rect(bub.x + 6, bub.y, bub.width - 12, bub.height), "<color=#241a10>" + KWrap(say, 12, bub.width - 12) + "</color>", center);

            // 앞 카운터 — 내 고철
            float by = 482;
            var tray = new Rect(X0 + 18, by, 338, 110); tutHold = tray;
            GUI.color = new Color(0.094f, 0.066f, 0.04f); GUI.DrawTexture(tray, white); Frame(tray, new Color(0.35f, 0.26f, 0.16f), 2); GUI.color = Color.white;
            int shown = Mathf.Min(4, exList.Count), tTop = Mathf.Clamp(exTop, 0, Mathf.Max(0, exList.Count - 4)); float tw = (tray.width - 12) / 4f;
            for (int k = 0; k < shown; k++)
            {
                int i = exList[tTop + k]; var st = MS.st[i];
                var c = new Rect(tray.x + 4 + k * tw, tray.y + 4, tw - 2, tray.height - 8);
                bool on = MS.sel == i;
                GUI.color = on ? new Color(0.2f, 0.16f, 0.1f) : new Color(0.06f, 0.043f, 0.027f); GUI.DrawTexture(c, white); Frame(c, on ? new Color(1f, 0.76f, 0.35f) : new Color(0.29f, 0.23f, 0.15f), on ? 2 : 1); GUI.color = Color.white;
                var ic = ScrapIcon(i); if (ic != null) GUI.DrawTexture(new Rect(c.center.x - 24, c.y + 4, 48, 48), ic);
                Lbl(new Rect(c.x, c.y + 54, c.width, 18), Fit("<color=#d9cdb7>" + Market.Defs[i].name + "</color>", 10, c.width - 4, center, 7), center);
                Lbl(new Rect(c.x, c.y + 72, c.width, 20), Fit("<color=#fff0cf>" + KNum.Short(st.shares) + "</color>", 13, c.width - 4, center, 8), center);
                if (Bt(c, GUIContent.none, GUIStyle.none)) { MS.sel = i; OrbitSfx.Play("tick", 0.3f); }
            }

            // 가운데 — 구매 · 판매
            double fee = sim.StockFee, money = System.Math.Floor(S.cash * ordFrac), qtyBuy = Market.BuyQty(ss.price, money, fee, sim.ScrapRef);
            var sterm = sim.SellTerms(si, ordFrac);   // 🆕 11-04 견적도 첫 납품 · 분할 출하를 그대로 (실제 판매와 같은 계산)
            double qtySell = ss.shares * ordFrac, got = Market.SellGot(ss.price, qtySell, sterm.fee, sterm.rf);
            var od = new Rect(X0 + 364, by, 308, 110); tutOrder = od;
            GUI.color = new Color(0.094f, 0.066f, 0.04f); GUI.DrawTexture(od, white); Frame(od, new Color(0.43f, 0.35f, 0.2f), 2); GUI.color = Color.white;
            float hw = (od.width - 16) / 2;
            for (int k = 0; k < 2; k++)
            {
                int side = 1 - k;   // 🧭 11-05 GPT 「청구를 내러 온 사람에게 기본이 구매」 — 왼쪽이 판매 · 처음 열면 판매
                var tb = new Rect(od.x + 6 + k * (hw + 4), od.y + 6, hw, 32); bool on = ordSide == side;
                GUI.color = on ? (side == 0 ? new Color(0.2f, 0.28f, 0.4f) : new Color(0.49f, 0.25f, 0.13f)) : new Color(0.14f, 0.1f, 0.06f); GUI.DrawTexture(tb, white); Frame(tb, on ? new Color(0.85f, 0.59f, 0.17f) : new Color(0.35f, 0.26f, 0.16f), 1); GUI.color = Color.white;
                Lbl(tb, "<size=13>" + (on ? "<color=#ffe9cc>" : "<color=#a89a84>") + (side == 0 ? Loc.T("구매") : Loc.T("판매")) + "</color></size>", center);
                if (Bt(tb, GUIContent.none, GUIStyle.none)) { ordSide = side; OrbitSfx.Play("tick", 0.3f); }
            }
            float[] fr = { 0.1f, 0.25f, 0.5f, 1f }; string[] fl = { "10%", "25%", "50%", Loc.T("전부") }; float fw = (od.width - 21) / 4f;
            for (int k = 0; k < 4; k++)
            {
                var fb = new Rect(od.x + 6 + k * (fw + 3), od.y + 42, fw, 32); bool on = Mathf.Approximately(ordFrac, fr[k]);
                GUI.color = on ? new Color(0.2f, 0.16f, 0.1f) : new Color(0.08f, 0.06f, 0.04f); GUI.DrawTexture(fb, white); Frame(fb, on ? new Color(0.85f, 0.59f, 0.17f) : new Color(0.29f, 0.23f, 0.15f), 1); GUI.color = Color.white;
                Lbl(fb, "<size=12>" + (on ? "<color=#ffdf95>" : "<color=#d9cdb7>") + fl[k] + "</color></size>", center);
                if (Bt(fb, GUIContent.none, GUIStyle.none)) ordFrac = fr[k];
            }
            double trade = ordSide == 0 ? money : got, after = ordSide == 0 ? Market.PriceAfter(ss.price, trade, sim.ScrapRef, true) : Market.PriceAfter(ss.price, sterm.sv, sterm.rf, false);
            string info = (ordSide == 0 ? Loc.T("받을 고철 ") + KNum.Short(qtyBuy) : Loc.T("낼 고철 ") + KNum.Short(qtySell)) + "   " + Loc.T("거래 뒤 시세 ") + Px(after);
            if (ordSide != 0 && sterm.sv > 0 && sterm.free > 0) info += "   " + (sterm.first ? Loc.T("첫 납품") : Loc.T("분할 출하"));   // 🆕 하락이 덜한 이유
            if (S.bill < SweepSim.Bills.Length && S.cash < sim.BillAmount)
            {   // 🧭 11-05 GPT 2차 — 거래 뒤 기준 (고른 양을 팔면 청구서까지 얼마 남나)
                double cashAfter = S.cash + (ordSide == 0 ? -money : got), shortAfter = sim.BillAmount - cashAfter;
                info += "   " + (shortAfter <= 0 ? "<color=#9ff0bf>" + Loc.T("거래 후 청구 납부 가능") + "</color>" : "<color=#ff9b8f>" + Loc.T("거래 후 ") + KNum.Short(shortAfter) + Loc.T(" 부족") + "</color>");
            }
            Lbl(new Rect(od.x, od.y + 78, od.width, 26), Fit("<color=#b7a78c>" + info + "</color>", 11, od.width - 10, center, 8), center);

            // 오른쪽 — 금액 · 내기
            var pr = new Rect(X0 + 681, by, 261, 36);
            GUI.color = new Color(0.094f, 0.066f, 0.04f); GUI.DrawTexture(pr, white); Frame(pr, new Color(0.43f, 0.35f, 0.2f), 2); GUI.color = Color.white;
            Lbl(new Rect(pr.x + 8, pr.y + 8, 80, 20), "<size=11><color=#a89a84>" + (ordSide == 0 ? Loc.T("내는 돈") : Loc.T("받는 돈")) + "</color></size>", label);
            Lbl(new Rect(pr.x + 70, pr.y, pr.width - 78, pr.height), Fit("<color=#ffdf95>" + KNum.Fmt(trade) + "</color>", 16, pr.width - 80, rRStyle(), 9), rRStyle());
            var go = new Rect(X0 + 681, by + 42, 261, 68);
            bool can = ordSide == 0 ? money >= 1 : ss.shares > 0;
            bool gov = can && go.Contains(Event.current.mousePosition);
            GUI.color = !can ? new Color(0.16f, 0.13f, 0.1f) : gov ? new Color(0.86f, 0.42f, 0.22f) : new Color(0.78f, 0.35f, 0.17f); GUI.DrawTexture(go, white); Frame(go, !can ? new Color(0.29f, 0.23f, 0.15f) : new Color(0.48f, 0.18f, 0.07f), 3); GUI.color = Color.white;
            Lbl(go, "<size=20>" + (can ? "<color=#fff4e2>" : "<color=#7a6c58>") + (Loc.En ? (ordSide == 0 ? "Buy " + KNum.Short(qtyBuy) + " scrap" : "Sell " + KNum.Short(qtySell) + " scrap") : "고철 " + KNum.Short(ordSide == 0 ? qtyBuy : qtySell) + (ordSide == 0 ? "개 구매" : "개 판매")) + "</color></size>", center);   // 🧭 11-05 GPT 「창구에 내기는 구매인지 판매인지 안 보임」
            if (Bt(go, GUIContent.none, GUIStyle.none) && can)
            {
                if (ordSide == 0) TradeBuy(si, ordFrac, go.center);
                else TradeSell(si, ordFrac, go.center);
            }
            if (NavTab(false, Loc.T("조종실로"), "", SweepGame.Amber)) GoFlow(2);
        }
        GUIStyle RRSt;
        GUIStyle rRStyle() { if (RRSt == null) RRSt = new GUIStyle(label) { alignment = TextAnchor.MiddleRight }; return RRSt; }
    }
}
