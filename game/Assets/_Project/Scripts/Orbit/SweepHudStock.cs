using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 📈 증권 방 — 종합지수 · 종목표 · 봉 차트 · 호가 · 주문 (09-28 나눔)
    public partial class SweepHud
    {
        // ───────────────────────────────── 📈 증권 방
        public const string UpHex = "#ff5c5c", DnHex = "#5494ff";
        static readonly Color UpCol = new Color(1f, 0.36f, 0.36f), DnCol = new Color(0.33f, 0.58f, 1f);
        static string Pct(double v) => (v >= 0 ? "<color=" + UpHex + ">+" : "<color=" + DnHex + ">") + (v * 100).ToString("0.00") + "%</color>";
        static string Tone(double v, string s) => "<color=" + (v > 0 ? UpHex : v < 0 ? DnHex : "#9aa4b4") + ">" + s + "</color>";
        static string Px(double p) => p >= 20 ? p.ToString("#,0.0") : p.ToString("0.00");
        public void TestStockTf(int k) => stTf = k;   // 에디터 시험용 — 봉 간격 (0 6초 · 1 30초 · 2 1분)
        int stTf; int ordSide; float ordFrac = 0.25f; public void TestStockSide(int side, float frac) { ordSide = side; ordFrac = frac; }   // 에디터 시험용 — 매도 칸 캡처
        static readonly int[] TfN = { 1, 5, 10 };
        static readonly string[] TfName = { Loc.T("6초"), Loc.T("30초"), Loc.T("1분") };
        static readonly Color PanelC = new Color(0.066f, 0.086f, 0.118f), LineC = new Color(0.13f, 0.16f, 0.21f);
        readonly List<StockCandle> cBuf = new List<StockCandle>(); readonly List<float> vBuf = new List<float>();
        GUIStyle rR;

        readonly List<int> newsRows = new List<int>(), newsCnt = new List<int>();
        void Box(Rect r) { GUI.color = PanelC; GUI.DrawTexture(r, white); Frame(r, LineC, 1); }
        void L(float x, float y, float w, string s) => Lbl(new Rect(x, y, w, 22), s, label);
        void Rt(float x, float y, float w, string s) => Lbl(new Rect(x, y, w, 22), s, rR);
        static float Hash(float a) => Mathf.Abs(Mathf.Sin(a * 12.9898f) * 43758.5453f) % 1f;
        static float Vol(StockCandle c) => ((c.h - c.l) / Mathf.Max(0.01f, c.c) * 90000f + 400f) * (0.55f + Hash(c.o));   // 가짜 거래량 — 봉이 클수록 많다
        void DotLine(Vector2 a, Vector2 b, Color c, float th)
        {
            GUI.color = c; int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 1.5f));
            for (int i = 0; i <= n; i++) { var q = Vector2.Lerp(a, b, i / (float)n); GUI.DrawTexture(new Rect(q.x - th / 2, q.y - th / 2, th, th), white); }
            GUI.color = Color.white;
        }
        double IndexAt(int back)
        {
            double s = 0;
            foreach (var st in sim.Mk.M.st) s += back == 0 || st.hist.Count == 0 ? st.price : st.hist[Mathf.Max(0, st.hist.Count - back)].o;
            return s;
        }

        int holdScroll; bool obOpen;
        void StockRoom()
        {
            GUI.color = Th.room; GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); GUI.color = Color.white;   // 🎨 배 테마
            bool fr = RoomFrameBegin(); bool en0 = GUI.enabled;              // 🖥 10-07 모니터 테 안으로
            StockRoomIn();
            GUI.enabled = en0;
            if (fr) RoomFrameEnd(Th.room);
            if (NavTab(true, Loc.T("정비고로"), "", SweepGame.Amber)) GoFlow(3);   // 🧭 11-07 증권은 맨 왼쪽 — 오른쪽 옆이 정비고
        }
        void StockRoomIn()
        {
            if (rR == null) rR = new GUIStyle(label) { alignment = TextAnchor.UpperRight };
            var mk = sim.Mk; if (mk == null) return;
            var MS = mk.M; var S = sim.S;
            bool open = sim.StockOpen, en = GUI.enabled;
            GUI.enabled = en && open;
            float X0 = ox;
            RowTick(); stockCashPos = RoomPt(new Vector2(X0 + 8 + 780, 28));

            // ── 머리 — 종합지수 · 내 계좌 · 돈 · 다음 봉
            var top = new Rect(X0 + 8, 8, 944, 40); Box(top);
            double idx = IndexAt(0), idx0 = IndexAt(20);
            double tv = mk.TotalValue(), tc = 0; foreach (var st in MS.st) tc += st.cost;
            string exT = Loc.T("<size=17><b><color=#dde3ea>궤도 증권</color></b></size>"); float exW = label.CalcSize(new GUIContent(exT)).x;   // 🌐 제목 폭만큼 민다
            Lbl(new Rect(top.x + 12, top.y + 8, exW + 4, 28), exT, label);   // L() 은 높이 22 — 17 크기 제목은 26
            {   // 10-22 변동폭에 쉼표가 없었고(3469513.71) · 값이 크면 「내 주식」 글자를 덮었다 → 쉼표 · 「내 주식」 앞까지 Fit
                float ix = top.x + Mathf.Max(120, 12 + exW + 14), iw = top.x + 420 - 10 - ix;
                string it = Loc.T("<size=12><color=#8a93a3>궤도 종합</color>  <b>").Replace("<size=12>", "") + idx.ToString("#,0.00") + "</b>  " + Tone(idx - idx0, (idx >= idx0 ? "▲ " : "▼ ") + System.Math.Abs(idx - idx0).ToString("#,0.00")) + " " + Pct(idx / idx0 - 1);
                L(ix, top.y + 10, iw, Fit(it, 12, iw, label, 9));
            }
            L(top.x + 420, top.y + 10, mkCatch > 0 ? 134 : 280, Fit((Loc.T("<size=12><color=#8a93a3>내 주식</color>  <b>") + KNum.Fmt(tv) + "</b>" + (tc > 0 ? "  " + Tone(tv - tc, (tv >= tc ? "+" : "") + KNum.Fmt(tv - tc)) + " " + Pct(tv / tc - 1) : "") + "</size>").Replace("<size=12>", "").Replace("</size>", ""), 12, mkCatch > 0 ? 134 : 280, label, 9));   // 11-07 돌려 보는 동안은 진행 막대 자리까지 줄인다 (겹쳤다)   // 10-29 잘림 검사 — 금액 · 변동이 길면 6 넘쳤다
            OrbIco(top.x + 720, top.y + 13); L(top.x + 740, top.y + 10, 140, "<size=12><b><color=#ffdf95>" + KNum.Fmt(S.cash) + "</color></b></size>");
            if (mkCatch > 0 && Event.current.type == EventType.MouseDown && !SdOn) { game.CatchUpNow(); Event.current.Use(); }   // ⏩ 누르면 돌려 보기 바로 끝 (GPT)
            if (mkCatch > 0)
            {   // ⏩ 돌려 보기 — 위 줄 가운데(내 주식과 오르브 사이)에 진행 · 차트 위에 건너뛰기 안내 (11-07 오르브 금액과 겹쳤다)
                float pr = 1 - mkCatch / Mathf.Max(0.01f, mkCatchTotal);
                var pb = new Rect(top.x + 560, top.y + 12, 150, 20);
                GUI.color = new Color(0.2f, 0.16f, 0.06f, 0.9f); GUI.DrawTexture(pb, white); GUI.color = SweepGame.Amber; GUI.DrawTexture(new Rect(pb.x, pb.yMax - 3, pb.width * pr, 3), white); GUI.color = Color.white;
                Lbl(pb, "<size=11><color=#ffcf6e><b>" + Loc.T("▶▶ 출동 중 시세") + " " + Mathf.RoundToInt(100f * pr) + "%</b></color></size>", center);
            }
            Rt(top.x, top.y + 10, top.width - 12, "<size=12>" + (mkCatch > 0 ? Loc.T("<color=#8a93a3>누르면 건너뛰기</color>") : open ? Loc.T("<color=#9ff0bf><b>● 장 열림</b></color>") : Loc.T("<color=#8a93a3>휴장</color>")) + "</size>");   // 조종실에선 시장이 안 흐른다 — 「장중 · 다음 봉」은 틀린 말이었다 (09-25 사장님 「정지돼 있는 걸 보여 줘」)

            // ── 왼쪽 — 종목표 · 속보 · 내부자
            var ls = new Rect(X0 + 8, 54, 214, 538); Box(ls);
            L(ls.x + 8, ls.y + 4, 80, Loc.T("<size=10><color=#5f6878>종목</color></size>"));
            Rt(ls.x, ls.y + 4, ls.width - 62, Loc.T("<size=10><color=#5f6878>현재가</color></size>"));
            Rt(ls.x, ls.y + 4, ls.width - 8, Loc.T("<size=10><color=#5f6878>등락</color></size>"));
            var vis = new List<int>(); for (int i = 0; i < MS.st.Count; i++) if (sim.StockListed(i)) vis.Add(i);   // 상장된 종목만 (10-02)
            if (!sim.StockListed(MS.sel)) MS.sel = 0;
            float rowH = vis.Count <= 8 ? 38 : 32;                                  // 열 줄이면 조금 좁게 — 속보 칸을 남긴다
            for (int vi = 0; vi < vis.Count; vi++)
            {
                int i = vis[vi]; var st = MS.st[i]; var d = Market.Defs[i];
                var row = new Rect(ls.x + 4, ls.y + 24 + vi * rowH, ls.width - 8, rowH - 2);
                if (MS.sel == i) { GUI.color = new Color(0.11f, 0.15f, 0.21f); GUI.DrawTexture(row, white); GUI.color = Color.white; }
                else if (row.Contains(Event.current.mousePosition)) { GUI.color = new Color(1, 1, 1, 0.04f); GUI.DrawTexture(row, white); GUI.color = Color.white; }
                RowFx(i, row); if (MS.sel == i) { GUI.color = SweepGame.Amber; GUI.DrawTexture(new Rect(row.x, row.y, 3, row.height), white); GUI.color = Color.white; }   // 11-01 고른 종목 — 속보 테두리와 헷갈렸다
                if (i < stockRowPos.Length) stockRowPos[i] = RoomPt(new Vector2(row.xMax - 40, row.center.y));
                double ch = mk.Change(i, 20);
                string arrow = st.pushLeft > 0 ? (st.push > 0 ? " <color=" + UpHex + ">▲</color>" : " <color=" + DnHex + ">▼</color>") : "";
                // 10-09 다듬기: 영어 이름 · 설명이 길면 가격 · 작은 차트와 겹쳤다 (Saturn Ring Tours1,017.2) — 가격 앞 · 차트 앞까지만
                string pxT = "<size=12>" + Tone(ch, Px(st.price)) + "</size>";
                string chT = "<size=11>" + Tone(ch, (P1(ch) >= 0 ? "+" : "") + P1(ch).ToString("0.0") + "%") + "</size>"; float pxR = row.width - Mathf.Max(52, rR.CalcSize(new GUIContent(chT)).x + 10);   // 10-21 「+338.3%」처럼 등락률이 길면 가격에 붙었다
                float nameW = pxR - rR.CalcSize(new GUIContent(pxT)).x - 10;
                L(row.x + 4, row.y + 1, nameW, Fit((st.shares > 0 ? "<color=#ffdf95>● </color>" : "") + d.name + arrow, Loc.En ? 10 : 12, nameW, label, 8));
                L(row.x + 4, row.y + Mathf.Max(rowH - 20, 16), row.width - 112, Fit("<color=#5f6878>" + d.sector + " · " + d.desc + "</color>", 9, row.width - 112, label, 6));   // 10-21 열 줄(32)이면 이름과 겹쳤다 — 이름 밑 16 아래로
                Rt(row.x, row.y + 1, pxR, pxT);
                Rt(row.x, row.y + 1, row.width - 4, chT);
                // 작은 선 차트 (최근 20봉)
                float sx = row.x + row.width - 104, sw = 48, sy = row.y + rowH - 18, sh = 12;
                int n0 = Mathf.Max(0, st.hist.Count - 20); float lo = float.MaxValue, hi = float.MinValue;
                for (int k = n0; k < st.hist.Count; k++) { lo = Mathf.Min(lo, st.hist[k].c); hi = Mathf.Max(hi, st.hist[k].c); }
                if (st.hist.Count - n0 > 1 && hi > lo)
                    for (int k = n0 + 1; k < st.hist.Count; k++)
                    {
                        float x1 = sx + sw * (k - 1 - n0) / 19f, x2 = sx + sw * (k - n0) / 19f;
                        DotLine(new Vector2(x1, sy + sh - sh * (st.hist[k - 1].c - lo) / (hi - lo)), new Vector2(x2, sy + sh - sh * (st.hist[k].c - lo) / (hi - lo)), ch >= 0 ? new Color(1f, 0.36f, 0.36f, 0.7f) : new Color(0.33f, 0.58f, 1f, 0.7f), 1f);
                    }
                if (Bt(row, GUIContent.none, GUIStyle.none)) { MS.sel = i; OrbitSfx.Play("tick", 0.4f); }
            }
            float ny = ls.y + 24 + vis.Count * rowH + 6;
            tutTop = top; tutList = Rect.MinMaxRect(ls.x, ls.y, ls.xMax, ny); tutNews = Rect.MinMaxRect(ls.x, ny, ls.xMax, ls.yMax); tutFrozen = new Rect(top.xMax - 122, top.y + 4, 118, 30);   // 🎓 튜토리얼 강조 구역
            GUI.color = LineC; GUI.DrawTexture(new Rect(ls.x + 6, ny, ls.width - 12, 1), white); GUI.color = Color.white;
            L(ls.x + 8, ny + 4, 120, Loc.T("<size=11><b><color=#ff8a7a>속보</color></b></size>"));
            int nShow = Mathf.Max(1, Mathf.FloorToInt((ls.yMax - (sim.Lv("a_read") > 0 && open ? 40 : 4) - (ny + 24)) / 30f));   // 남은 높이만큼 — 내부자 줄 · 종목 열 줄이면 줄어든다
            newsRows.Clear(); newsCnt.Clear();
            for (int j = MS.news.Count - 1, seen = 0; j >= 0 && seen < 60; j--, seen++)   // 10-20 뺄 것 17 — 같은 제목은 한 줄 「×2」
            {
                int f = newsRows.FindIndex(q => MS.news[q].head == MS.news[j].head);
                if (f >= 0) { newsCnt[f]++; continue; }
                if (newsRows.Count >= nShow) break;
                newsRows.Add(j); newsCnt.Add(1);
            }
            for (int k = 0; k < newsRows.Count; k++)
            {
                var nw = MS.news[newsRows[k]];
                float yy = ny + 24 + k * 30;
                string mark = nw.dir > 0 ? "<color=" + UpHex + ">▲</color> " : nw.dir < 0 ? "<color=" + DnHex + ">▼</color> " : "";
                L(ls.x + 8, yy, ls.width - 16, "<size=11>" + mark + (k == 0 ? "<color=#ffdf95>" : "<color=#c8d0dc>") + Clip(Loc.TC(nw.head), newsCnt[k] > 1 ? 12 : 15) + "</color>" + (newsCnt[k] > 1 ? " <color=#8a93a3>×" + newsCnt[k] + "</color>" : "") + "</size>");
                L(ls.x + 20, yy + 14, ls.width - 28, "<size=9><color=#5f6878>" + Mathf.Max(0, Mathf.RoundToInt(MS.clock - nw.t)) + Loc.T("초 전") + (nw.rumor ? Loc.T(" · 소문") : "") + "</color></size>");
            }
            if (MS.news.Count == 0) L(ls.x + 8, ny + 24, ls.width - 16, Loc.T("<size=11><color=#5f6878>아직 속보 없음</color></size>"));
            int il = sim.Lv("a_read");
            if (il > 0 && open)
            {
                var nn = mk.NextNews;
                string tip = Loc.T("다음 출동 중 속보") + (il >= 2 ? " · " + (nn.up != null ? "<color=" + UpHex + Loc.T(">오를</color>") : "<color=" + DnHex + Loc.T(">내릴</color>")) + Loc.T(" 쪽: ") + Clip(SecName(nn), 10) : "");
                Lbl(new Rect(ls.x + 8, ls.yMax - 38, ls.width - 16, 36), Loc.T("<size=10><color=#e8c77e>내부자</color> ") + tip + "</size>", small);
            }

            // ── 가운데 — 봉 차트 · 이동평균 · 거래량
            if (sim.S.sdOn) { MS.sel = sim.S.sdStock; ordSide = 2; stTf = 0; }   // 🎰 걸려 있는 동안 그 종목 · 숏다운 탭 고정
            int si = Mathf.Clamp(MS.sel, 0, MS.st.Count - 1); var ss = MS.st[si]; var sd = Market.Defs[si];
            var cb = new Rect(X0 + 228, 54, 492, 380); Box(cb); tutChart = cb;
            double sch = mk.Change(si, 20), ref0 = ss.price / (1 + sch);
            string cnT = "<size=15><b>" + sd.name + "</b></size>"; float cnW = label.CalcSize(new GUIContent(cnT)).x, pxX = Mathf.Max(136, 10 + cnW + 12);   // 🌐 종목 이름 폭만큼 값을 민다
            L(cb.x + 10, cb.y + 8, cnW + 4, cnT);
            L(cb.x + 10, cb.y + 28, 330, "<size=10><color=#5f6878>" + sd.sector + " · " + sd.desc + (sd.div > 0 && sd.desc.IndexOf("배당") < 0 && sd.desc.IndexOf("ividend") < 0 ? Loc.T(" · 배당") : "") + "</color></size>");   // 설명에 이미 「배당」이 있으면 또 붙이지 않는다
            Lbl(new Rect(cb.x + pxX, cb.y + 2, 130, 36), "<size=24><b>" + Tone(sch, Px(ss.price)) + "</b></size>", label);
            {   // 10-20 영어 종목 이름이 길면 등락 끝이 「6s」 탭 밑에 깔렸다 — 모자라면 퍼센트만
                string chg = "<size=11>" + Tone(sch, (sch >= 0 ? "▲ " : "▼ ") + Px(System.Math.Abs(ss.price - ref0))) + " " + Pct(sch) + "</size>";
                float chX = cb.x + pxX + 110, lim = cb.xMax - 8 - 3 * 38 - 6;
                if (chX + label.CalcSize(new GUIContent(chg)).x > lim) chg = "<size=11>" + Pct(sch) + "</size>";
                L(chX, cb.y + 12, Mathf.Max(40, lim - chX), chg);
            }
            for (int k = 0; k < 3; k++)
            {
                var tb = new Rect(cb.xMax - 8 - (3 - k) * 38, cb.y + 8, 36, 22);
                if (stTf == k) { GUI.color = new Color(0.11f, 0.15f, 0.21f); GUI.DrawTexture(tb, white); GUI.color = Color.white; }
                Lbl(tb, "<size=11>" + (stTf == k ? "<color=#dde3ea>" : "<color=#5f6878>") + TfName[k] + "</color></size>", center);
                if (Bt(tb, GUIContent.none, GUIStyle.none)) { stTf = k; OrbitSfx.Play("tick", 0.3f); }
            }
            // 봉 묶기 (서고 있는 봉 포함)
            int tf = TfN[stTf];
            cBuf.Clear(); vBuf.Clear();
            int total = ss.hist.Count + 1;
            StockCandle At(int k) => k < ss.hist.Count ? ss.hist[k] : new StockCandle { o = ss.co, h = ss.ch, l = ss.cl, c = (float)ss.price };
            for (int end = total; end > 0 && cBuf.Count < 48; end -= tf)
            {
                int s0 = Mathf.Max(0, end - tf);
                var a = new StockCandle { o = At(s0).o, c = At(end - 1).c, h = float.MinValue, l = float.MaxValue }; float vv = 0;
                for (int k = s0; k < end; k++) { var q = At(k); a.h = Mathf.Max(a.h, q.h); a.l = Mathf.Min(a.l, q.l); vv += Vol(q); }
                cBuf.Insert(0, a); vBuf.Insert(0, vv);
            }
            int n = cBuf.Count;
            float lo2 = float.MaxValue, hi2 = float.MinValue, vmax = 1, vsum = 0; int iHi = 0, iLo = 0;
            for (int k = 0; k < n; k++) { if (cBuf[k].h > hi2) { hi2 = cBuf[k].h; iHi = k; } if (cBuf[k].l < lo2) { lo2 = cBuf[k].l; iLo = k; } vmax = Mathf.Max(vmax, vBuf[k]); vsum += vBuf[k]; }
            L(cb.x + 10, cb.y + 44, 480, Loc.T("<size=10><color=#8a93a3>시가 ") + Px(cBuf[0].o) + Loc.T("   고가 <color=") + UpHex + ">" + Px(hi2) + Loc.T("</color>   저가 <color=") + DnHex + ">" + Px(lo2) + Loc.T("</color>   거래량 ") + KNum.Fmt(vsum) + Loc.T("     <color=#f2c14e>— 5이평</color>  <color=#b69cff>— 20이평</color>") + (ss.shares > 0 ? Loc.T("  <color=#ffdf95>- - 내 평균</color>") : "") + "</color></size>");
            float hiC = hi2, loC = lo2;                                         // 11-07 레버리지 선으로 넓히기 전 진짜 최고 · 최저 (숏 목표선이 「최저」로 찍혔다)
            if (sim.S.sdOn && sim.S.sdStock == si) { lo2 = Mathf.Min(lo2, (float)System.Math.Min(sim.SdTgt, sim.SdLiq)); hi2 = Mathf.Max(hi2, (float)System.Math.Max(sim.SdTgt, sim.SdLiq)); }   // 🎰 두 선이 차트 안에
            float pad = (hi2 - lo2) * 0.08f + 0.01f; float plo = lo2 - pad, phi = hi2 + pad;
            var g = new Rect(cb.x + 8, cb.y + 66, cb.width - 66, 212);
            var vr = new Rect(g.x, g.yMax + 8, g.width, 60);
            float Yp(float v) => g.yMax - g.height * (v - plo) / (phi - plo);
            float tagY = Mathf.Clamp(Yp((float)ss.price), g.y + 2, g.yMax - 2);   // 현재가 꼬리표 자리 (아래에서 그린다)
            for (int k = 0; k <= 4; k++)
            {
                float gy = g.y + g.height * k / 4f;
                GUI.color = new Color(1, 1, 1, 0.05f); GUI.DrawTexture(new Rect(g.x, gy, g.width, 1), white); GUI.color = Color.white;
                if (Mathf.Abs(gy - tagY) < 16) continue;   // 10-23 눈금 「78.5」가 현재가 꼬리표 밑에 반쯤 깔렸다 — 겹치면 눈금 글자만 뺀다
                Lbl(new Rect(g.xMax + 4, gy - 9, 54, 18), "<size=10><color=#5f6878>" + Px(phi - (phi - plo) * k / 4f) + "</color></size>", label);
            }
            GUI.color = new Color(1, 1, 1, 0.06f); GUI.DrawTexture(new Rect(vr.x, vr.y - 4, vr.width, 1), white); GUI.color = Color.white;
            float cw = g.width / 48f; int off = 48 - n;
            float Cx(int k) => g.x + (off + k) * cw + cw / 2;
            if (sim.S.sdOn && sim.S.sdStock == si) { int back = sim.S.sdCandles; SdChartLines(g, v => Yp(v), si, Cx(Mathf.Clamp(n - 1 - back, 0, n - 1)) - cw / 2); }   // 🎰 건 봉부터 오른쪽으로만
            for (int k = 0; k < n; k++)
            {
                var c = cBuf[k]; float cx = Cx(k); bool up = c.c >= c.o;
                GUI.color = up ? UpCol : DnCol;
                GUI.DrawTexture(new Rect(cx - 0.6f, Yp(c.h), 1.2f, Mathf.Max(1, Yp(c.l) - Yp(c.h))), white);
                float yt = Yp(Mathf.Max(c.o, c.c)), yb = Yp(Mathf.Min(c.o, c.c));
                GUI.DrawTexture(new Rect(cx - cw * 0.36f, yt, cw * 0.72f, Mathf.Max(1.2f, yb - yt)), white);
                GUI.color = up ? new Color(1f, 0.36f, 0.36f, 0.45f) : new Color(0.33f, 0.58f, 1f, 0.45f);
                float vh = vr.height * vBuf[k] / vmax;
                GUI.DrawTexture(new Rect(cx - cw * 0.36f, vr.yMax - vh, cw * 0.72f, vh), white);
            }
            GUI.color = Color.white;
            // 이동평균선
            void MA(int len, Color col)
            {
                Vector2 prev = Vector2.zero; bool has = false;
                for (int k = len - 1; k < n; k++)
                {
                    float s = 0; for (int j = 0; j < len; j++) s += cBuf[k - j].c;
                    var pt = new Vector2(Cx(k), Yp(s / len));
                    if (has) DotLine(prev, pt, col, 1.4f);
                    prev = pt; has = true;
                }
            }
            MA(5, new Color(0.95f, 0.76f, 0.31f, 0.9f)); MA(20, new Color(0.71f, 0.61f, 1f, 0.9f));
            // 최고 · 최저 표시
            if (n > 0)
            {
                Lbl(new Rect(Mathf.Clamp(Cx(iHi) - 40, g.x, g.xMax - 80), Yp(hiC) - 16, 80, 16), "<size=10><color=" + UpHex + Loc.T(">최고 ") + Px(hiC) + "</color></size>", center);
                Lbl(new Rect(Mathf.Clamp(Cx(iLo) - 40, g.x, g.xMax - 80), Yp(loC) + 1, 80, 16), "<size=10><color=" + DnHex + Loc.T(">최저 ") + Px(loC) + "</color></size>", center);
            }
            // 내 평균가 점선 · 현재가 꼬리표
            if (ss.shares > 0)
            {
                float ay = Yp((float)(ss.cost / ss.shares));
                if (ay > g.y && ay < g.yMax) { GUI.color = new Color(1f, 0.87f, 0.58f, 0.7f); for (float xx = g.x; xx < g.xMax; xx += 8) GUI.DrawTexture(new Rect(xx, ay, 4, 1), white); GUI.color = Color.white; }
            }
            float py = Mathf.Clamp(Yp((float)ss.price), g.y + 2, g.yMax - 2);          // 차트 밖(목록 위)으로 선이 나가지 않게 (09-24 사장님 11번)
            GUI.color = sch >= 0 ? UpCol : DnCol; GUI.DrawTexture(new Rect(g.xMax + 2, py - 8, 54, 16), white);
            GUI.color = new Color(1, 1, 1, 0.25f); for (float xx = g.x; xx < g.xMax; xx += 6) GUI.DrawTexture(new Rect(xx, py, 3, 1), white);
            GUI.color = Color.white;
            Lbl(new Rect(g.xMax + 2, py - 8, 54, 16), "<size=10><b>" + Px(ss.price) + "</b></size>", center);
            float mins = n * tf * Market.CandleSec / 60f;
            Lbl(new Rect(vr.x, vr.yMax, 120, 22), "<size=10><color=#7a8494>" + (mins >= 1 ? Mathf.RoundToInt(mins) + Loc.T("분 전") : Mathf.RoundToInt(mins * 60) + Loc.T("초 전")) + "</color></size>", label);
            Lbl(new Rect(vr.x, vr.yMax, vr.width, 22), Loc.T("<size=10><color=#7a8494>지금</color></size>"), rR);
            Lbl(new Rect(vr.xMax + 4, vr.y + 6, 54, 22), Loc.T("<size=10><color=#7a8494>거래량</color></size>"), label);

            // ── 오른쪽 — 호가 · 주문
            var ob = new Rect(X0 + 726, 54, 226, 380); Box(ob); tutOrder = ob;
            var obh = new Rect(ob.x + 4, ob.y + 2, ob.width - 8, 22);   // 11-01 호가는 분위기용 값 — 기본은 접고 누르면 편다
            L(obh.x + 4, obh.y + 2, 200, Loc.T("<size=11><color=#8a93a3>호가 보기</color></size>")); Rt(obh.x, obh.y + 2, obh.width - 4, "<size=11><color=#8a93a3>" + (obOpen ? "▾" : "▸") + "</color></size>");
            if (Bt(obh, GUIContent.none, GUIStyle.none)) { obOpen = !obOpen; OrbitSfx.Play("tick", 0.3f); }
            double tk = ss.price >= 100 ? 0.5 : ss.price >= 20 ? 0.1 : 0.01;
            var mid = new Rect(ob.x + 4, ob.y + 22 + 5 * 17, ob.width - 8, 20);
            if (obOpen)
            {
            int seed = ss.hist.Count * 31 + si * 7 + Mathf.FloorToInt(Time.unscaledTime * 1.5f);
            float Q(int k) => 120 + Hash(seed * 0.37f + k * 1.91f) * 1880;
            float qmax = 2000;
            for (int k = 0; k < 5; k++)          // 위 = 팔자 (파랑) — 먼 것부터
            {
                int lv = 5 - k; double pp = System.Math.Ceiling(ss.price / tk) * tk + (lv - 1) * tk;
                var rr = new Rect(ob.x + 4, ob.y + 22 + k * 17, ob.width - 8, 16); float q = Q(lv);
                GUI.color = new Color(0.33f, 0.58f, 1f, 0.16f); GUI.DrawTexture(new Rect(rr.xMax - rr.width * 0.6f * q / qmax, rr.y + 1, rr.width * 0.6f * q / qmax, rr.height - 2), white); GUI.color = Color.white;
                L(rr.x + 6, rr.y - 2, 100, "<size=11>" + Tone(pp - ref0, Px(pp)) + "</size>");
                Rt(rr.x, rr.y - 2, rr.width - 6, "<size=11><color=#c8d0dc>" + Mathf.RoundToInt(q) + "</color></size>");
            }
            GUI.color = new Color(1, 1, 1, 0.05f); GUI.DrawTexture(mid, white); Frame(mid, sch >= 0 ? UpCol : DnCol, 1);
            Lbl(mid, "<size=13><b>" + Tone(sch, Px(ss.price)) + "</b></size>", center);
            for (int k = 0; k < 5; k++)          // 아래 = 사자 (빨강)
            {
                int lv = k + 1; double pp = System.Math.Floor(ss.price / tk) * tk - (lv - 1) * tk;
                var rr = new Rect(ob.x + 4, mid.yMax + 2 + k * 17, ob.width - 8, 16); float q = Q(10 + lv);
                GUI.color = new Color(1f, 0.36f, 0.36f, 0.16f); GUI.DrawTexture(new Rect(rr.x, rr.y + 1, rr.width * 0.6f * q / qmax, rr.height - 2), white); GUI.color = Color.white;
                Rt(rr.x, rr.y - 2, rr.width - 6, "<size=11>" + Tone(pp - ref0, Px(pp)) + "</size>");
                L(rr.x + 6, rr.y - 2, 100, "<size=11><color=#c8d0dc>" + Mathf.RoundToInt(q) + "</color></size>");
            }
            }
            // 주문
            float oy = obOpen ? mid.yMax + 2 + 5 * 17 + 8 : ob.y + 32;
            float hw = (ob.width - 16) / 3;   // 🎰 11-07 매수 · 매도 · 숏다운
            for (int k = 0; k < 3; k++)
            {
                var tb = new Rect(ob.x + 8 + k * hw, oy, hw, 26);
                bool on = ordSide == k;
                GUI.color = on ? (k == 0 ? new Color(0.28f, 0.09f, 0.09f) : k == 1 ? new Color(0.08f, 0.14f, 0.3f) : new Color(0.3f, 0.22f, 0.05f)) : new Color(0.09f, 0.11f, 0.15f); GUI.DrawTexture(tb, white); GUI.color = Color.white;
                Lbl(tb, "<size=13><b>" + (on ? (k == 0 ? "<color=#ff8a8a>" : k == 1 ? "<color=#8ab4ff>" : "<color=#ffdf95>") : "<color=#5f6878>") + (k == 0 ? Loc.T("매수") : k == 1 ? Loc.T("매도") : Loc.T("레버리지")) + "</color></b></size>", center);
                if (Bt(tb, GUIContent.none, GUIStyle.none)) { ordSide = k; OrbitSfx.Play("tick", 0.3f); }
            }
            oy += 32;
            if (ordSide == 2) SdOrder(ob, oy, si, ss.price); else {
            double fee = sim.StockFee;
            double money = System.Math.Floor(S.cash * ordFrac), shBuy = money * (1 - fee) / System.Math.Max(0.01, ss.price);
            double shSell = ss.shares * ordFrac, got = shSell * ss.price * (1 - fee);
            L(ob.x + 10, oy, 80, "<size=11><color=#8a93a3>" + (ordSide == 0 ? Loc.T("금액") : Loc.T("수량")) + "</color></size>");
            Rt(ob.x, oy, ob.width - 10, "<size=13><b>" + (ordSide == 0 ? KNum.Fmt(money) : shSell.ToString("#,0.#") + Loc.T("주")) + "</b></size>");   // 10-21 잔고표처럼 쉼표 (3382023546주 → 3,382,023,546주)
            oy += 22;
            float fw = (ob.width - 16 - 9) / 4f; float[] fr = { 0.1f, 0.25f, 0.5f, 1f }; string[] fl = { "10%", "25%", "50%", Loc.T("전부") };
            for (int k = 0; k < 4; k++)
            {
                var fb = new Rect(ob.x + 8 + k * (fw + 3), oy, fw, 24);
                bool on = Mathf.Approximately(ordFrac, fr[k]);
                GUI.color = on ? new Color(0.16f, 0.21f, 0.29f) : new Color(0.09f, 0.11f, 0.15f); GUI.DrawTexture(fb, white); GUI.color = Color.white;
                Lbl(fb, "<size=11>" + (on ? "<color=#dde3ea>" : "<color=#8a93a3>") + fl[k] + "</color></size>", center);
                if (Bt(fb, GUIContent.none, GUIStyle.none)) ordFrac = fr[k];
            }
            oy += 28;
            L(ob.x + 10, oy, ob.width - 20, Loc.T("<size=10><color=#5f6878>수수료 ") + (fee * 100).ToString("0.#") + "%</color></size>");
            Rt(ob.x, oy, ob.width - 10, "<size=10><color=#8a93a3>" + (ordSide == 0 ? Loc.T("약 ") + (shBuy >= 10000 ? KNum.Short(shBuy) : shBuy.ToString("#,0.#")) + Loc.T("주") : Loc.T("받을 오르브 ") + KNum.Fmt(got)) + "</color></size>");
            oy += 18;
            var go = new Rect(ob.x + 8, oy, ob.width - 16, 34);
            newStockBadge = 0;                                                     // 증권을 봤다
            bool buyLock = ordSide == 0 && !sim.StockBuyOpen;                       // 📈 10-19 매수 · 매도 처음부터 — buyLock 은 늘 거짓 (옛 안내 글은 안 나옴)
            bool can = buyLock ? false : ordSide == 0 ? money >= 1 : ss.shares > 0;
            bool gov = can && go.Contains(Event.current.mousePosition);
            GUI.color = !can ? new Color(0.12f, 0.13f, 0.16f) : ordSide == 0 ? (gov ? new Color(0.9f, 0.25f, 0.25f) : new Color(0.77f, 0.17f, 0.17f)) : (gov ? new Color(0.25f, 0.5f, 1f) : new Color(0.18f, 0.4f, 0.85f));
            GUI.DrawTexture(go, white); GUI.color = Color.white;
            Lbl(go, "<size=15><b>" + (can ? "<color=#ffffff>" : "<color=#5f6878>") + (buyLock ? Loc.T("매수 잠김") : ordSide == 0 ? Loc.T("매수") : Loc.T("매도")) + "</color></b></size>", center);
            if (Bt(go, GUIContent.none, GUIStyle.none) && can)
            {
                if (ordSide == 0) TradeBuy(si, ordFrac, go.center);
                else TradeSell(si, ordFrac, go.center);
            }

            if (buyLock) Lbl(new Rect(ob.x + 4, go.yMax + 3, ob.width - 8, 18), Fit(Loc.T("<color=#c8b88a>정비고 [증권 계좌] 칸 구매 시 직접 매수 해금</color>"), 10, ob.width - 8, center, 8), center);
            else if (open) Lbl(new Rect(ob.x + 4, go.yMax + 3, ob.width - 8, 18), Loc.T("<size=10><color=#9ff0bf>●</color> <color=#c8d0dc>출동 시 장 마감</color></size>"), center);
            }   // 🎰 숏다운 탭이 아닐 때만 주문
            // ⏸ 차트 위 — 지금은 멈춰 있다
            if (false && open && new Rect(top.xMax - 150, top.y + 2, 150, 34).Contains(Event.current.mousePosition))   // 11-07 장이 조종실에서 열려 「시세 멈춤」 설명 뺌   // 10-20 뺄 것 16 — 위 「■ 시세 멈춤」과 같은 말이라 마우스 올릴 때만
            {
                var pz = new Rect(g.x + g.width / 2 - 150, g.y + g.height / 2 - 20, 300, 40);   // 10-19 X1 위쪽이면 「최고 ○○」 표시를 가렸다 — 최고는 늘 맨 위 · 최저는 맨 아래라 가운데는 비어 있다
                GUI.color = new Color(0.1f, 0.08f, 0.03f, 0.82f); GUI.DrawTexture(pz, white); Frame(pz, new Color(1f, 0.81f, 0.43f, 0.8f), 1); GUI.color = Color.white;
                Lbl(new Rect(pz.x, pz.y + 1, pz.width, 22), Loc.T("<size=13><b><color=#ffcf6e>■ 시세 멈춤</color></b></size>"), center);
                Lbl(new Rect(pz.x, pz.y + 20, pz.width, 16), Loc.T("<size=10><color=#c8b88a>출동하면 다시 변동 · 지금 매수하면 출동 중 시세 변동</color></size>"), center);
            }

            // ── 아래 — 내 잔고
            var bb = new Rect(X0 + 228, 440, 724, 152); Box(bb); tutHold = bb;
            float[] cx2 = { 10, 230, 305, 380, 470, 550, 624 };
            string[] hd = { Loc.T("내 잔고"), Loc.T("보유"), Loc.T("평균가"), Loc.T("현재가"), Loc.T("평가금액"), Loc.T("손익"), Loc.T("수익률") };
            for (int k = 0; k < hd.Length; k++) { if (k == 0) L(bb.x + cx2[0], bb.y + 4, 120, "<size=10><color=#5f6878>" + hd[0] + "</color></size>"); else Rt(bb.x, bb.y + 4, cx2[k], "<size=10><color=#5f6878>" + hd[k] + "</color></size>"); }
            int rows = 0, more = 0, held = 0, skip;
            for (int i = 0; i < MS.st.Count; i++) if (MS.st[i].shares > 0) held++;
            // 📜 5개 넘으면 휠 · ▲▼ 로 넘긴다 (09-24 사장님 「5개까지만 보이고 더 안 보여」)
            if (Event.current.type == EventType.ScrollWheel && bb.Contains(Event.current.mousePosition)) { holdScroll += Event.current.delta.y > 0 ? 1 : -1; Event.current.Use(); }
            holdScroll = Mathf.Clamp(holdScroll, 0, Mathf.Max(0, held - 5)); skip = holdScroll;
            for (int i = 0; i < MS.st.Count; i++)
            {
                var st = MS.st[i]; if (st.shares <= 0) continue;
                if (skip > 0) { skip--; continue; }
                if (rows >= 5) { more++; continue; }
                float ry = bb.y + 22 + rows * 20; rows++;
                double val = st.shares * st.price, pl = val - st.cost, avg = st.cost / st.shares;
                var rr = new Rect(bb.x + 4, ry, bb.width - 100, 19);
                if (MS.sel == i) { GUI.color = new Color(0.11f, 0.15f, 0.21f); GUI.DrawTexture(rr, white); GUI.color = Color.white; }
                L(bb.x + cx2[0], ry, 200, "<size=11>" + Market.Defs[i].name + "</size>");
                Rt(bb.x, ry, cx2[1], "<size=11>" + (st.shares >= 1e6 ? KNum.ShortDec(st.shares) : st.shares.ToString("#,0.#")) + Loc.T("주</size>"));   // 11-04 후반엔 33,063,441,804,409.3 주까지 자라 영어에서 종목 이름과 겹쳤다
                Rt(bb.x, ry, cx2[2], "<size=11>" + Px(avg) + "</size>");
                Rt(bb.x, ry, cx2[3], "<size=11>" + Tone(st.price - avg, Px(st.price)) + "</size>");
                // 10-09 다듬기: 「+2667만 5973」처럼 길면 옆 칸과 겹쳤다 — 길면 짧은 꼴(2667만)로
                string FitNum(string full, string shortT, float colW) => rR.CalcSize(new GUIContent("<size=11>" + full + "</size>")).x <= colW ? full : shortT;   // 10-21 글자 수로 자르니 「+5조 6900억」은 「+5조」, 「-1조 946억」은 그대로 섞였다 · 칸 폭으로 잰다
                Rt(bb.x, ry, cx2[4], "<size=11>" + FitNum(KNum.Fmt(val), KNum.Short(val), cx2[4] - cx2[3] - 16) + "</size>");
                Rt(bb.x, ry, cx2[5], "<size=11>" + Tone(pl, FitNum((pl >= 0 ? "+" : "-") + KNum.Fmt(System.Math.Abs(pl)), (pl >= 0 ? "+" : "-") + KNum.Short(System.Math.Abs(pl)), cx2[5] - cx2[4] - 16))   /* KNum.Short 는 음수를 0 으로 만든다 */ + "</size>");
                Rt(bb.x, ry, cx2[6], "<size=11>" + Pct(val / st.cost - 1) + "</size>");
                if (Bt(rr, GUIContent.none, GUIStyle.none)) MS.sel = i;
                if (Bt(new Rect(bb.xMax - 90, ry, 82, 18), Loc.T("<size=10><color=#8ab4ff>전부 매도</color></size>"), btnOff)) TradeSell(i, 1, new Vector2(bb.xMax - 49, ry + 9));
            }
            if (rows == 0) L(bb.x + 10, bb.y + 30, 500, Loc.T("<size=12><color=#5f6878>보유 종목 없음 · 왼쪽에서 종목을 고르고 오른쪽에서 매수</color></size>"));
            if (held > 5)
            {
                L(bb.x + 10, bb.y + 22 + 5 * 20, 260, "<size=10><color=#8a93a3>" + (holdScroll + 1) + "–" + (holdScroll + rows) + " / " + held + Loc.T("종목 · 휠로 넘기기</color></size>"));
                if (holdScroll > 0 && Bt(new Rect(bb.x + 200, bb.y + 20 + 5 * 20, 26, 18), "<size=10>▲</size>", btnOff)) holdScroll--;
                if (more > 0 && Bt(new Rect(bb.x + 230, bb.y + 20 + 5 * 20, 26, 18), "<size=10>▼</size>", btnOff)) holdScroll++;
            }
            // 🙏 개미의 기도 · 🍀 행운의 부적 (칸을 사야)
            Rt(bb.x, bb.yMax - 24, bb.width - 10, "<size=11>" + LuckLine() + "</size>");

            GUI.enabled = en;
            // 잠김 — 보이긴 하되 흐리게, 여는 길을 알려 준다
            if (!open)
            {
                GUI.color = new Color(0.02f, 0.025f, 0.035f, 0.72f); GUI.DrawTexture(new Rect(X0 + 8, 54, 944, 538), white); GUI.color = Color.white;
                var card = new Rect(X0 + 480 - 180, 230, 360, 150);
                GUI.color = new Color(0.07f, 0.09f, 0.12f); GUI.DrawTexture(card, white); Frame(card, SweepGame.Amber, 2);
                Lbl(new Rect(card.x, card.y + 14, card.width, 30), Loc.T("<size=20><b><color=#ffdf95>잠김 · 증권 계좌 없음</color></b></size>"), center);
                Lbl(new Rect(card.x, card.y + 48, card.width, 24), Loc.T("<size=12><color=#c8d0dc>정비고에서 [증권 계좌] 칸 구매 시 해금</color></size>"), center);
                if (Bt(new Rect(card.x + 90, card.y + 90, 180, 40), Loc.T("<size=14>‹ 정비고로</size>"), btn)) GoFlow(3);
            }
            CatchFxDraw();                                                     // ⏩ 11-07 돌려 보기 연출
        }

    }
}
