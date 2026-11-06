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
            if (exBg == null) { exBg = Pix("exchange/bg_clean"); exNpc = new Texture2D[9]; for (int i = 0; i < 9; i++) exNpc[i] = Pix("exchange/npc_" + i); }
            float bgW = 1032, bgH = 576;   // 688x384 의 1.5배 — 양옆은 조금 잘린다
            if (exBg != null) GUI.DrawTexture(new Rect(X0 + 480 - bgW / 2, 0, bgW, bgH), exBg);
            {   // 🖼 11-06 직원은 따로 — 몇 초마다 숨 쉬고 눈을 깜빡인다 · 납품 중엔 계속
                exIdle -= UiDt; if (exIdle <= 0) { exIdle = Random.Range(2.6f, 5f); exNpcT = 0; }
                exNpcT += UiDt * (exPour >= 0 ? 16f : 9f); int nf = exPour >= 0 ? (int)exNpcT % 9 : Mathf.Min(8, (int)exNpcT);
                if (reduceMotion || nf >= 8) nf = 0;
                var nt = exNpc[nf]; float ns = bgW / 688f; if (nt != null) GUI.DrawTexture(new Rect(X0 + 480 - bgW / 2 + 284 * ns, 142 * ns - (exPour >= 0 ? 2 : 0), 120 * ns, 148 * ns), nt);
            }

            // 🧭 11-06 사장님 「너무 불편 · 도파민 · 최대한 미니멀 · 설명 없이」 + GPT 「한 번에 쏟아붓기」 — 위 청구서 막대 · 아래 내 고철 · 큰 단추 하나
            exList.Clear(); for (int i = 0; i < MS.st.Count; i++) if (MS.st[i].shares >= 1 || ordSide == 0 && sim.StockListed(i)) exList.Add(i);
            bool buying = ordSide == 0;
            if (exList.Count > 0 && !exList.Contains(MS.sel)) MS.sel = exList[0];
            if (exList.Count > 0) ExChart(new Rect(X0 + 22, 84, 318, 268), MS.sel);
            ExTicker(new Rect(X0 + 780, 146, 166, 222));   // 📈 오른쪽 벽 시세판 — 상장된 고철 전부   // 📈 11-06 사장님 「증권처럼 다시」 — 고른 종목 봉 차트
            bool hasBill = S.bill < SweepSim.Bills.Length;
            double bill = hasBill ? sim.BillAmount : 0, need = System.Math.Max(0, bill - S.cash);

            // 돈이 차오르는 숫자 — 연출 동안만 천천히
            if (exPour >= 0) { exPour += UiDt / exPourDur; if (exPour >= 1) { exPour = -1; if (hasBill && S.cash >= bill && exCash0 < bill) { exBarHit = 1; OrbitSfx.Play("unit", 0.9f); game.shake = Mathf.Max(game.shake, 0.12f); } } }
            double cashShow = exPour >= 0 ? exCash0 + (S.cash - exCash0) * (1 - (1 - exPour) * (1 - exPour)) : S.cash;

            // 위 — 청구서 막대 (돈이 차면 끝)
            var barR = new Rect(X0 + 270, 10, 420, 58);
            GUI.color = new Color(0.05f, 0.04f, 0.03f, 0.94f); GUI.DrawTexture(barR, white); Frame(barR, new Color(0.43f, 0.35f, 0.2f), 2); GUI.color = Color.white;
            if (hasBill)
            {
                float prog = Mathf.Clamp01((float)(cashShow / System.Math.Max(1, bill))); bool full = cashShow >= bill;
                Lbl(new Rect(barR.x + 12, barR.y + 5, 250, 20), Fit("<color=#a89a84>" + SweepSim.Bills[S.bill].t + "</color>  <color=#ffc35a>" + Loc.RunsLeft(S.billDue) + "</color>", 13, 250, label, 9), label);
                Lbl(new Rect(barR.xMax - 212, barR.y + 5, 200, 20), Fit((full ? "<color=#9ff0bf>" : "<color=#ffdf95>") + KNum.Fmt(cashShow) + "</color><color=#8a7a5e> / " + KNum.Fmt(bill) + "</color>", 14, 200, rRStyle(), 9), rRStyle());
                var track = new Rect(barR.x + 12, barR.y + 30, barR.width - 24, 18);
                GUI.color = new Color(0.17f, 0.13f, 0.08f); GUI.DrawTexture(track, white);
                GUI.color = full ? new Color(0.45f, 0.9f, 0.6f) : new Color(1f, 0.72f, 0.28f); GUI.DrawTexture(new Rect(track.x, track.y, track.width * prog, track.height), white);
                if (exPour >= 0) { GUI.color = new Color(1, 1, 1, 0.5f); GUI.DrawTexture(new Rect(track.x + track.width * prog - 3, track.y, 3, track.height), white); }
                if (exBarHit > 0) { exBarHit -= UiDt * 1.6f; GUI.color = new Color(1, 1, 1, Mathf.Clamp01(exBarHit)); GUI.DrawTexture(new Rect(track.x - 3, track.y - 3, track.width + 6, track.height + 6), white); Frame(new Rect(barR.x - 2, barR.y - 2, barR.width + 4, barR.height + 4), new Color(0.6f, 1f, 0.75f, Mathf.Clamp01(exBarHit)), 3); }
                GUI.color = Color.white; tutTop = barR;
            }
            else Lbl(barR, "<color=#ffdf95>" + KNum.Fmt(cashShow) + "</color>", center);

            // 아래 — 내 고철 카드: 그림 · 몇 개 · 지금 값. 누르면 잠금(안 팖)
            const float cw = 112, chh = 60, cgap = 6; int perRow = 8, rows = (exList.Count + perRow - 1) / perRow;
            float btnY = 526, rowsTop = btnY - 8 - rows * (chh + cgap) + cgap;
            for (int k = 0; k < exList.Count; k++)
            {
                int i = exList[k], row = k / perRow, inRow = row < rows - 1 ? perRow : exList.Count - row * perRow, col = k % perRow; var st = MS.st[i];
                var c = new Rect(X0 + 480 - (inRow * (cw + cgap) - cgap) / 2 + col * (cw + cgap), rowsTop + row * (chh + cgap), cw, chh);
                stockRowPos[i] = c.center;
                bool locked = !buying && (exLock & (1 << i)) != 0, sel = MS.sel == i, ov = c.Contains(Event.current.mousePosition);
                double c30 = mk.Change(i, 30), val = st.shares * st.price;
                GUI.color = locked ? new Color(0.05f, 0.05f, 0.06f, 0.97f) : sel ? new Color(0.24f, 0.18f, 0.1f, 0.98f) : ov ? new Color(0.17f, 0.13f, 0.08f, 0.98f) : new Color(0.1f, 0.075f, 0.045f, 0.98f); GUI.DrawTexture(c, white);
                Frame(c, sel ? new Color(1f, 0.76f, 0.35f) : locked ? new Color(0.3f, 0.32f, 0.36f) : c30 >= 0.05 ? new Color(0.45f, 0.9f, 0.6f, 0.9f) : new Color(0.35f, 0.26f, 0.16f), sel ? 2 : 1); GUI.color = locked ? new Color(1, 1, 1, 0.35f) : Color.white;
                var ic = ScrapIcon(i); if (ic != null) GUI.DrawTexture(new Rect(c.x + 3, c.y + 7, 46, 46), ic);
                Lbl(new Rect(c.x + 50, c.y + 6, cw - 54, 24), Fit("<color=#fff0cf>" + KNum.Short(st.shares) + "</color>", 17, cw - 56, rRStyle(), 9), rRStyle());
                Lbl(new Rect(c.x + 50, c.y + 31, cw - 54, 22), Fit("<color=#ffc35a>" + KNum.Short(val) + "</color>", 13, cw - 56, rRStyle(), 8), rRStyle());   // 📈 11-06 증권 시세판 — 등락 (빨강 오름 · 파랑 내림)
                GUI.color = Color.white;
                var lk = new Rect(c.x + 2, c.y + 2, 18, 18);   // 🔒 자물쇠는 구석 — 카드를 누르면 차트
                if (locked) Padlock(new Vector2(c.x + 15, c.y + 15), 4, new Color(0.95f, 0.97f, 1f));   // 잠근 카드 — 그림 위에 큰 자물쇠 (GPT)
                else if (!buying && ov) { GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(lk, white); GUI.color = Color.white; Padlock(new Vector2(lk.x + 3.5f, lk.y + 3.5f), 1.6f, locked ? new Color(0.95f, 0.97f, 1f) : new Color(0.6f, 0.62f, 0.66f)); }
                if (!buying && Bt(lk, GUIContent.none, GUIStyle.none) && exPour < 0) { exLock ^= 1 << i; OrbitSfx.Play("lock", 0.5f); }
                else if (Bt(c, GUIContent.none, GUIStyle.none) && exPour < 0) { MS.sel = i; OrbitSfx.Play("tick", 0.4f); }
            }

            // 큰 단추 — 판매 모드: 필요한 만큼 · 전부 / 구매 모드: 절반 · 전부
            var tabS = new Rect(X0 + 90, btnY, 74, 27); var tabB = new Rect(X0 + 90, btnY + 29, 74, 27);
            for (int k = 0; k < 2; k++)
            {
                var tb = k == 0 ? tabS : tabB; bool on = buying == (k == 1);
                GUI.color = on ? new Color(0.27f, 0.2f, 0.11f) : new Color(0.08f, 0.06f, 0.04f, 0.95f); GUI.DrawTexture(tb, white); Frame(tb, on ? new Color(0.85f, 0.59f, 0.17f) : new Color(0.29f, 0.23f, 0.15f), 1); GUI.color = Color.white;
                Lbl(tb, "<size=12>" + (on ? "<color=#ffdf95>" : "<color=#8a7a5e>") + (k == 0 ? Loc.T("판매") : Loc.T("구매")) + "</color></size>", center);
                if (Bt(tb, GUIContent.none, GUIStyle.none)) { ordSide = k == 0 ? 1 : 0; OrbitSfx.Play("tick", 0.3f); }
            }
            var mainB = new Rect(X0 + 170, btnY, 460, 56); var allB = new Rect(X0 + 636, btnY, 240, 56);
            if (!buying)
            {
                double all = sim.BulkQuote(-1, exLock), needGot = need > 0 ? sim.BulkQuote(need, exLock) : 0;
                bool canPay = hasBill && S.cash >= bill;
                string mainTxt = canPay ? Loc.T("조종실로 · 청구서 납부") : need > 0 && all > 0 ? (all >= need ? Loc.T("부족한 만큼 판매") : Loc.T("전부 판매")) + "  +" + KNum.Short(all >= need ? needGot : all) : Loc.T("판매할 고철 없음");
                bool mainOn = (canPay || need > 0 && all > 0) && exPour < 0;
                if (ExBtn(mainB, mainTxt, mainOn, canPay ? new Color(0.2f, 0.55f, 0.35f) : new Color(0.78f, 0.35f, 0.17f), 20))
                {
                    if (canPay) GoFlow(2); else ExPour(all >= need ? need : -1);
                }
                if (ExBtn(allB, Loc.T("모두 판매") + "  +" + KNum.Short(all), all > 0 && exPour < 0, new Color(0.42f, 0.26f, 0.13f), 16)) ExPour(-1);
            }
            else
            {
                if (ExBtn(mainB, Loc.T("돈 절반으로 구매") + "  +" + KNum.Short(Market.BuyQty(MS.st[MS.sel].price, S.cash * 0.5, sim.StockFee, sim.ScrapRef)), S.cash >= 2, new Color(0.25f, 0.38f, 0.58f), 20)) TradeBuy(MS.sel, 0.5f, mainB.center);
                if (ExBtn(allB, Loc.T("돈 전부") + "  +" + KNum.Short(Market.BuyQty(MS.st[MS.sel].price, S.cash, sim.StockFee, sim.ScrapRef)), S.cash >= 1, new Color(0.18f, 0.27f, 0.42f), 16)) TradeBuy(MS.sel, 1f, allB.center);
            }

            // 쏟아붓는 연출 — 카드에서 고철이 창구로 날아간다
            for (int k = exFly.Count - 1; k >= 0; k--)
            {
                var f = exFly[k]; f.t += UiDt;
                if (f.t < 0) continue;
                float u = f.t / 0.42f; if (u >= 1) { exFly.RemoveAt(k); exHits++; OrbitSfx.PlayPitch("tick", 0.35f, 0.9f + Mathf.Min(0.9f, exHits * 0.035f)); continue; }
                float eu = u * u; var at = Vector2.Lerp(f.from, f.to, eu) + new Vector2(0, -Mathf.Sin(u * Mathf.PI) * 70);
                float z = Mathf.Lerp(30, 16, eu); var tx = ScrapIcon(f.i); if (tx != null) GUI.DrawTexture(new Rect(X0 * 0 + at.x - z / 2, at.y - z / 2, z, z), tx);
            }
            if (exSayT > 0)
            {   // 받은 돈 — 창구에 크게
                exSayT -= UiDt; float pp = Mathf.Clamp01(exSayT / 0.5f); GUI.color = new Color(1, 1, 1, pp);
                Lbl(new Rect(X0 + 280, 172 - (1 - pp) * 22, 400, 60), "<size=44><b><color=#ffdf95>+" + KNum.Fmt(exGot) + "</color></b></size>", center); GUI.color = Color.white;
            }
            if (NavTab(false, Loc.T("조종실로"), "", SweepGame.Amber)) GoFlow(2);
        }
        static string ExPlanet(int i) { string n = Market.Defs[i].name; int sp = n.LastIndexOf(' '); return sp > 0 ? n.Substring(0, sp) : n; }   // 「토성 고철」 → 「토성」 (업종 이름은 「관광」이었다)
        /// <summary>📈 벽 시세판 — 이름 · 시세 · 등락. 누르면 왼쪽 차트가 그 종목</summary>
        void ExTicker(Rect r)
        {
            var mk = sim.Mk; var MS = mk.M; var ids = new List<int>(); for (int i = 0; i < MS.st.Count; i++) if (sim.StockListed(i)) ids.Add(i);
            if (ids.Count == 0) return;
            GUI.color = new Color(0.01f, 0.015f, 0.02f, 0.9f); GUI.DrawTexture(r, white); Frame(r, new Color(0.25f, 0.27f, 0.3f), 1); GUI.color = Color.white;
            float rh = Mathf.Min(28, (r.height - 8) / ids.Count);
            for (int k = 0; k < ids.Count; k++)
            {
                int i = ids[k]; var st = MS.st[i]; double ch = mk.Change(i, 30); var row = new Rect(r.x + 4, r.y + 4 + k * rh, r.width - 8, rh - 2);
                bool sel = MS.sel == i, ov = row.Contains(Event.current.mousePosition);
                if (sel || ov) { GUI.color = sel ? new Color(0.35f, 0.26f, 0.12f, 0.8f) : new Color(1, 1, 1, 0.06f); GUI.DrawTexture(row, white); GUI.color = Color.white; }
                var ic = ScrapIcon(i); if (ic != null) GUI.DrawTexture(new Rect(row.x + 2, row.center.y - 9, 18, 18), ic);
                Lbl(new Rect(row.x + 24, row.y, 70, row.height), Fit("<color=#e8dcc4>" + ExPlanet(i) + "</color>", 12, 66, label, 8), label);
                Lbl(new Rect(row.x, row.y, row.width - 4, row.height), "<size=12><color=" + (ch >= 0 ? "#ff6b6b>▲" : "#5494ff>▼") + System.Math.Abs(ch * 100).ToString("0.0") + "%</color></size>", rRStyle());
                if (Bt(row, GUIContent.none, GUIStyle.none)) { MS.sel = i; OrbitSfx.Play("tick", 0.4f); }
            }
        }
        /// <summary>📈 고른 고철 종목 — 이름 · 시세 · 등락 · 봉 차트 (6초 봉 40개)</summary>
        void ExChart(Rect r, int i)
        {
            var mk = sim.Mk; if (mk == null || i < 0 || i >= mk.M.st.Count) return; var st = mk.M.st[i];
            GUI.color = new Color(0.02f, 0.025f, 0.035f, 0.93f); GUI.DrawTexture(r, white); Frame(r, new Color(0.35f, 0.27f, 0.16f), 2); GUI.color = Color.white;
            var ic = ScrapIcon(i); if (ic != null) GUI.DrawTexture(new Rect(r.x + 10, r.y + 8, 34, 34), ic);
            double ch = mk.Change(i, 30); string cc = ch >= 0 ? "#ff6b6b" : "#5494ff";
            Lbl(new Rect(r.x + 50, r.y + 6, r.width - 60, 22), Fit("<color=#e8dcc4>" + Market.Defs[i].name + "</color>", 14, r.width - 60, label, 9), label);
            Lbl(new Rect(r.x + 50, r.y + 24, r.width - 60, 22), "<size=12><color=#8a93a3>" + Loc.T("개당") + " </color><size=18><color=#fff0cf>" + st.price.ToString("0.00") + "</color></size>  <size=14><color=" + cc + ">" + (ch >= 0 ? "▲" : "▼") + System.Math.Abs(ch * 100).ToString("0.0") + "%</color></size>", label);
            var g = new Rect(r.x + 8, r.y + 52, r.width - 16, r.height - 60);
            GUI.color = new Color(0.015f, 0.02f, 0.03f); GUI.DrawTexture(g, white); GUI.color = Color.white;
            int n = Mathf.Min(st.hist.Count, 40); float lo = st.cl, hi = st.ch;
            for (int k = st.hist.Count - n; k < st.hist.Count; k++) { lo = Mathf.Min(lo, st.hist[k].l); hi = Mathf.Max(hi, st.hist[k].h); }
            lo *= 0.98f; hi *= 1.02f; if (hi - lo < 0.01f) hi = lo + 0.01f;
            for (int gl = 1; gl < 4; gl++) { GUI.color = new Color(0.16f, 0.2f, 0.27f, 0.45f); GUI.DrawTexture(new Rect(g.x, g.y + g.height * gl / 4f, g.width, 1), white); }
            float Yp(float v) => g.yMax - 6 - (g.height - 12) * (v - lo) / (hi - lo);
            float cw = (g.width - 8) / (n + 1f);
            void Cd(int slot, float o, float h, float l, float c)
            {
                float cx = g.x + 4 + slot * cw + cw / 2; GUI.color = c >= o ? UpCol : DnCol;
                GUI.DrawTexture(new Rect(cx - 0.75f, Yp(h), 1.5f, Mathf.Max(1, Yp(l) - Yp(h))), white);
                float yt = Yp(Mathf.Max(o, c)), yb = Yp(Mathf.Min(o, c));
                GUI.DrawTexture(new Rect(cx - cw * 0.35f, yt, cw * 0.7f, Mathf.Max(1.5f, yb - yt)), white); GUI.color = Color.white;
            }
            for (int k = 0; k < n; k++) { var c = st.hist[st.hist.Count - n + k]; Cd(k, c.o, c.h, c.l, c.c); }
            Cd(n, st.co, st.ch, st.cl, (float)st.price);
            float py = Yp((float)st.price); GUI.color = new Color(1f, 0.87f, 0.58f, 0.5f); GUI.DrawTexture(new Rect(g.x, py, g.width, 1), white); GUI.color = Color.white;   // 지금 값 선
        }
        // ── 거래소 상태
        class ExFly { public int i; public Vector2 from, to; public float t; }
        readonly List<ExFly> exFly = new List<ExFly>();
        static Texture2D[] exNpc; float exIdle = 1.5f, exNpcT = 99, exBarHit;
        int exLock, exHits; float exPour = -1, exPourDur = 1f, exSayT; double exCash0, exGot;
        readonly List<(int i, double qty)> exSold = new List<(int i, double qty)>();
        public void TestExPour(double want) => ExPour(want);   // 에디터 캡처용
        bool ExBtn(Rect r, string text, bool on, Color col, int size)
        {
            bool ov = on && r.Contains(Event.current.mousePosition);
            GUI.color = !on ? new Color(0.13f, 0.11f, 0.09f, 0.97f) : ov ? Color.Lerp(col, Color.white, 0.14f) : col; GUI.DrawTexture(r, white);
            Frame(r, on ? Color.Lerp(col, Color.black, 0.45f) : new Color(0.25f, 0.2f, 0.14f), 3); GUI.color = Color.white;
            Lbl(r, Fit((on ? "<color=#fff4e2>" : "<color=#6d6152>") + text + "</color>", size, r.width - 16, center, 9), center);
            return Bt(r, GUIContent.none, GUIStyle.none) && on;
        }
        /// <summary>한 번에 납품 — 거래는 바로 끝나고, 화면은 양에 따라 0.7~1.3초 동안 쏟아진다 (적게 팔면 달그락 · 많이 팔면 폭포)</summary>
        void ExPour(double want)
        {
            if (sim.R != null && !sim.R.over) return;
            exCash0 = sim.S.cash; exSold.Clear(); var pos = new Dictionary<int, Vector2>();
            foreach (int i in sim.SellOrder(exLock)) pos[i] = stockRowPos[i];
            exGot = sim.BulkSell(want, exLock, exSold); if (exGot <= 0) return;
            double tq = 0; foreach (var q in exSold) tq += q.qty;
            int n = Mathf.Clamp(4 + Mathf.RoundToInt(5 * Mathf.Log10((float)exGot + 1)), 6, 40);   // 많이 팔수록 많이
            exFly.Clear(); exHits = 0; int made = 0;
            var to = new Vector2(ox + 480, 370);
            foreach (var q in exSold)
            {
                int m = Mathf.Max(1, Mathf.RoundToInt(n * (float)(q.qty / System.Math.Max(1, tq))));
                for (int k = 0; k < m && made < 40; k++, made++)
                    exFly.Add(new ExFly { i = q.i, from = pos[q.i] + new Vector2(Random.Range(-18f, 18f), Random.Range(-10f, 10f)), to = to + new Vector2(Random.Range(-26f, 26f), Random.Range(-8f, 8f)), t = -made * 0.022f });
            }
            exPourDur = Mathf.Clamp(0.5f + made * 0.022f, 0.7f, 1.3f); exPour = 0; exSayT = exPourDur + 1.1f;
            OrbitSfx.Play("grab", 0.7f); OrbitSfx.PlayPitch("whoosh", 0.3f, 0.8f);
            Coins(Mathf.Min(26, made), to, new Vector2(ox + 480, 40), 0.03f);
        }
        GUIStyle RRSt;
        GUIStyle rRStyle() { if (RRSt == null) RRSt = new GUIStyle(label) { alignment = TextAnchor.MiddleRight }; return RRSt; }
    }
}
