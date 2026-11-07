using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    /// <summary>⏩ 11-07 사장님 「출발 후 시세 반영되는 연출을 좀 더」 → 「연출 하는 줄도 몰랐다」 → 시안 B 「분할 + 합계 그래프」 결정
    /// (https://claude.ai/artifact/5icSicnWuWzrKH4KbcoBJB). 방이 다 미끄러져 들어온 뒤 시작 ·
    /// ① 시작 카드(▶▶ 출동하는 동안의 시세) ② 증권 판 위를 덮어 왼쪽 보유 종목 칸(최대 4) · 오른쪽 내 주식 합계 큰 선 · 위 시계
    /// ③ 속보는 방 번쩍 + 띠 ④ 끝나면 숫자가 세어 올라가는 결과 카드 → 덮개가 걷히며 원래 증권 화면</summary>
    public partial class SweepHud
    {
        float ctStart = -1, ctDoneT = -1, ctNewsT = -1, ctSampT; double ctV0, ctIdx0, ctD, ctPct, ctIdxPct; bool ctHad; MarketNews ctNews; int ctTick, ctCntN;
        readonly List<int> ctIds = new List<int>(); double[] ctPx0; readonly List<float>[] ctHist = new List<float>[4]; readonly List<float> ctTot = new List<float>();
        const float CtIntro = 1.3f, CtEnd = 3.2f;
        public bool CatchFresh => ctStart < 0 && mkCatch > 0;
        public bool StockSettled => Mathf.Abs(ViewX - RoomX(4)) < 0.01f;

        public void CatchBegin()
        {
            ctStart = Time.unscaledTime; ctDoneT = -1; ctNewsT = -1; ctTick = 0; ctSampT = 0;
            var st = sim.Mk.M.st;
            ctV0 = sim.Mk.TotalValue(); ctIdx0 = IndexAt(0);
            ctPx0 = new double[st.Count]; for (int i = 0; i < st.Count; i++) ctPx0[i] = st[i].price;
            ctIds.Clear();
            for (int i = 0; i < st.Count; i++) if (st[i].shares > 0) ctIds.Add(i);
            ctIds.Sort((a, b) => (st[b].shares * st[b].price).CompareTo(st[a].shares * st[a].price));   // 많이 든 종목부터
            ctHad = ctIds.Count > 0;
            if (!ctHad) for (int i = 0; i < st.Count && ctIds.Count < 4; i++) if (sim.StockListed(i)) ctIds.Add(i);   // 주식이 없으면 상장 종목 넷
            if (ctIds.Count > 4) ctIds.RemoveRange(4, ctIds.Count - 4);
            for (int k = 0; k < 4; k++) { if (ctHist[k] == null) ctHist[k] = new List<float>(); ctHist[k].Clear(); }
            ctTot.Clear(); CatchSample();
            mkHold = CtIntro;                                                  // 시작 카드 동안은 멈춰 둔다
            OrbitSfx.Play("ffwd", 0.9f); OrbitSfx.Play("whoosh", 0.5f);
        }
        void CatchSample()
        {
            var st = sim.Mk.M.st;
            for (int k = 0; k < ctIds.Count; k++) ctHist[k].Add((float)st[ctIds[k]].price);
            ctTot.Add((float)CatchPl());
        }
        /// <summary>돌려 보기 시작 뒤 손익 — 주식이 있으면 내 주식 금액 · 없으면 궤도 종합 % (×100)</summary>
        double CatchPl()
        {
            var st = sim.Mk.M.st;
            if (!ctHad) return ctIdx0 > 0 ? (IndexAt(0) / ctIdx0 - 1) * 100 : 0;
            double v = 0; foreach (var i in ctIds) v += st[i].shares * (st[i].price - ctPx0[i]);
            for (int i = 0; i < st.Count; i++) if (st[i].shares > 0 && !ctIds.Contains(i)) v += st[i].shares * (st[i].price - ctPx0[i]);
            return v;
        }
        public void CatchNews(MarketNews n)
        {
            ctNews = n; ctNewsT = Time.unscaledTime;
            OrbitSfx.Play(n.dir >= 0 ? "newsup" : "newsdn", 0.9f); OrbitSfx.Play("clank", 0.45f);
        }
        public void CatchDone()
        {
            if (ctStart < 0 || sim.Mk == null) return;
            CatchSample();
            double v1 = sim.Mk.TotalValue();
            ctD = CatchPl(); ctPct = ctV0 > 0 ? ctD / ctV0 : 0;   // 합계 판과 같은 값 (평가금액은 수수료를 빼서 달랐다) ctIdxPct = ctIdx0 > 0 ? IndexAt(0) / ctIdx0 - 1 : 0;
            ctStart = -1; ctDoneT = Time.unscaledTime; ctNewsT = -1;
            OrbitSfx.Play("tapestop", 0.8f); ctCntN = 0;
        }

        static string Clock(float s) { int t = Mathf.Max(0, Mathf.RoundToInt(s)); return (t / 60) + ":" + (t % 60).ToString("00"); }
        static Color CtUp => new Color(1f, 0.36f, 0.36f);
        static Color CtDn => new Color(0.33f, 0.58f, 1f);
        static string Sgn(double v) => (v >= 0 ? "+" : "") + KNum.Fmt(System.Math.Round(v));

        /// <summary>선 그래프 — 기준선(점선) · 선 · 끝 점 (area 면 채움)</summary>
        void CtLine(Rect g, List<float> h, float baseV, bool area, float th)
        {
            if (h.Count < 1) return;
            float lo = baseV, hi = baseV; foreach (var v in h) { lo = Mathf.Min(lo, v); hi = Mathf.Max(hi, v); }
            float pad = (hi - lo) * 0.12f + Mathf.Abs(baseV) * 0.002f + 0.0001f; lo -= pad; hi += pad;
            float Y(float v) => g.yMax - (v - lo) / (hi - lo) * g.height;
            float yb = Y(baseV);
            GUI.color = new Color(0.87f, 0.89f, 0.92f, 0.3f); for (float xx = g.x; xx < g.xMax; xx += 8) GUI.DrawTexture(new Rect(xx, yb, 4, 1), white);
            bool up = h[h.Count - 1] >= baseV; Color c = up ? CtUp : CtDn;
            int n = h.Count; float dx = g.width / Mathf.Max(1, Mathf.Max(n - 1, 40));   // 처음엔 왼쪽부터 자라난다
            for (int i = 0; i < n; i++)
            {
                float x = g.x + i * dx, y = Y(h[i]);
                if (area) { GUI.color = new Color(c.r, c.g, c.b, 0.12f); float a = Mathf.Min(y, yb), b = Mathf.Max(y, yb); GUI.DrawTexture(new Rect(x, a, Mathf.Max(1, dx + 0.5f), b - a), white); }
                if (i > 0) DotLine(new Vector2(g.x + (i - 1) * dx, Y(h[i - 1])), new Vector2(x, y), c, th);
            }
            float ex = g.x + (n - 1) * dx, ey = Y(h[n - 1]);
            GUI.color = c; GUI.DrawTexture(new Rect(ex - th * 1.6f, ey - th * 1.6f, th * 3.2f, th * 3.2f), texDisc);
            GUI.color = new Color(1f, 0.81f, 0.43f, 0.7f); GUI.DrawTexture(new Rect(ex + 2, g.y, 2, g.height), white);
            GUI.color = Color.white;
        }

        /// <summary>StockRoomIn 맨 끝 — 방 좌표 (tutTop · tutChart 를 쓴다)</summary>
        void CatchFxDraw()
        {
            var cb = tutChart; if (cb.width <= 0 || sim.Mk == null) return;
            float now = Time.unscaledTime;
            bool run = ctStart >= 0 && mkCatch > 0, end = ctDoneT >= 0;
            if (!run && !end && ctNewsT < 0) return;
            var st = sim.Mk.M.st;
            var O = Rect.MinMaxRect(tutTop.x, cb.y, tutTop.xMax, cb.y + 538);
            float t = run ? now - ctStart : 0, te = end ? now - ctDoneT : 0;
            bool intro = run && t < CtIntro;
            float pr = run ? 1 - mkCatch / Mathf.Max(0.01f, mkCatchTotal) : 1;
            if (run && !intro && mkHold <= 0 && Event.current.type == EventType.Repaint && now - ctSampT > 0.04f) { ctSampT = now; CatchSample(); }

            if (run || end)
            {   // 덮개 — 시작 카드 뒤에서 깔리고 · 결과 카드 끝무렵 걷힌다
                float a = run ? Mathf.Clamp01((t - 0.5f) / 0.35f) : 1 - Mathf.Clamp01((te - (CtEnd - 0.5f)) / 0.5f);
                if (reduceMotion) a = a > 0 ? 1 : 0;
                GUI.color = new Color(0.05f, 0.065f, 0.095f, 0.97f * a); GUI.DrawTexture(O, white); GUI.color = Color.white;
                if (a > 0.02f)
                {
                    float gap = 8, LW = O.width * 0.48f;
                    int n = ctIds.Count; int cols = n <= 2 ? 1 : 2, rows = n <= 1 ? 1 : 2;
                    float pw = (LW - gap * (cols + 1)) / cols, ph = (O.height - gap * (rows + 1)) / rows;
                    float slide = reduceMotion ? 1 : Mathf.Clamp01(run ? (t - 0.6f) / 0.45f : 1); float ek = 1 + 2.70158f * Mathf.Pow(slide - 1, 3) + 1.70158f * Mathf.Pow(slide - 1, 2);
                    for (int k = 0; k < n; k++)
                    {   // 왼쪽 — 종목 칸
                        int i = ctIds[k];
                        var r = new Rect(O.x + gap + (k % cols) * (pw + gap), O.y + gap + (k / cols) * (ph + gap), pw, ph);
                        r.x -= (1 - ek) * (LW + 40);
                        GUI.color = new Color(0.07f, 0.09f, 0.135f, a); GUI.DrawTexture(r, white); Frame(r, new Color(0.14f, 0.17f, 0.23f, a), 1);
                        GUI.color = new Color(1, 1, 1, a);
                        double pl = ctHad ? st[i].shares * (st[i].price - ctPx0[i]) : 0, pc = ctPx0[i] > 0 ? st[i].price / ctPx0[i] - 1 : 0;
                        bool up = ctHad ? pl >= 0 : pc >= 0; string hx = up ? "#ff5c5c" : "#5494ff";
                        Lbl(new Rect(r.x + 10, r.y + 6, r.width - 20, 22), Fit("<b><color=#dde3ea>" + Market.Defs[i].name + "</color></b>", 14, r.width * 0.55f, label, 9), label);
                        Lbl(new Rect(r.x + 10, r.y + 6, r.width - 20, 22), "<size=14><b><color=" + hx + ">" + (ctHad ? Sgn(pl) : (pc >= 0 ? "+" : "") + (pc * 100).ToString("0.0") + "%") + "</color></b></size>", rR ?? label);
                        Lbl(new Rect(r.x + 10, r.y + 26, r.width - 20, 18), "<size=11><color=#8a93a3>" + Px((float)st[i].price) + "  " + (pc >= 0 ? "+" : "") + (pc * 100).ToString("0.0") + "%</color></size>", label);
                        CtLine(new Rect(r.x + 10, r.y + 50, r.width - 20, r.height - 60), ctHist[k], (float)ctPx0[i], false, 2);
                        GUI.color = Color.white;
                    }
                    {   // 오른쪽 — 내 주식 합계 (주식이 없으면 궤도 종합)
                        var R = Rect.MinMaxRect(O.x + LW + gap, O.y + gap, O.xMax - gap, O.yMax - gap);
                        R.x += (1 - ek) * (O.width - LW + 40);
                        bool lit = run && !intro;
                        float bl = reduceMotion ? 1 : 0.55f + 0.45f * Mathf.Sin(now * 9f);
                        GUI.color = new Color(0.07f, 0.09f, 0.135f, a); GUI.DrawTexture(R, white);
                        Frame(R, lit ? new Color(1f, 0.75f, 0.3f, (0.45f + 0.45f * bl) * a) : new Color(0.14f, 0.17f, 0.23f, a), lit ? 2 : 1);
                        GUI.color = new Color(1, 1, 1, a);
                        double tv = ctTot.Count > 0 ? ctTot[ctTot.Count - 1] : 0; string hx = tv >= 0 ? "#ff5c5c" : "#5494ff";
                        Lbl(new Rect(R.x + 16, R.y + 12, R.width - 32, 22), "<size=15><b><color=#8a93a3>" + (ctHad ? Loc.T("내 주식 합계") : Loc.T("궤도 종합")) + "</color></b></size>", label);
                        string big = ctHad ? Sgn(tv) : (tv >= 0 ? "▲ " : "▼ ") + System.Math.Abs(tv).ToString("0.0") + "%";
                        Lbl(new Rect(R.x + 16, R.y + 36, R.width - 32, 60), "<size=44><b><color=" + hx + ">" + big + "</color></b></size>", label);
                        CtLine(new Rect(R.x + 16, R.y + 112, R.width - 32, R.height - 128), ctTot, 0, true, 3);
                        GUI.color = Color.white;
                    }
                    if (run && !intro)
                    {   // 시계 — 위 가운데
                        int tk = Mathf.FloorToInt(pr * 24); if (tk > ctTick) { ctTick = tk; OrbitSfx.PlayAt("ffblip", 0.45f, 0.75f + pr * 0.8f, 0f); }
                        var pill = new Rect(O.xMax - 8 - 16 - 300, O.y + 8 + 12, 300, 36);   // 오른쪽 합계 판 위 오른쪽 (머리 줄과 겹쳤다)
                        GUI.color = new Color(0.05f, 0.04f, 0.02f, 0.96f); GUI.DrawTexture(pill, white); Frame(pill, new Color(1f, 0.75f, 0.3f, 0.85f), 2);
                        GUI.color = new Color(1, 1, 1, mkHold > 0 ? 0.6f : 1f);
                        Lbl(pill, "<size=18><b><color=#ffcf6e>▶▶ " + Loc.T("출동하는 동안") + " " + Clock(mkCatchTotal - mkCatch) + "</color><color=#8a7a55> / " + Clock(mkCatchTotal) + "</color></b></size>", center);
                        GUI.color = SweepGame.Amber; GUI.DrawTexture(new Rect(pill.x + 2, pill.yMax - 4, (pill.width - 4) * pr, 2), white); GUI.color = Color.white;
                    }
                }
            }
            if (intro)
            {   // 시작 카드
                float k = Mathf.Clamp01(t / 0.22f), a = Mathf.Clamp01((CtIntro - t) / 0.25f);
                float e = 1 + 2.70158f * Mathf.Pow(k - 1, 3) + 1.70158f * Mathf.Pow(k - 1, 2);
                float sc = reduceMotion ? 1 : Mathf.Lerp(0.5f, 1f, e);
                GUI.color = new Color(0.02f, 0.025f, 0.035f, Mathf.Min(0.8f, t * 3)); GUI.DrawTexture(O, white);
                float bw = 440 * sc, bh = 180 * sc;
                var br = new Rect(O.center.x - bw / 2, O.center.y - bh / 2, bw, bh);
                GUI.color = new Color(0.03f, 0.03f, 0.05f, 0.97f * a); GUI.DrawTexture(br, white);
                Frame(br, new Color(1f, 0.75f, 0.3f, a), 3);
                GUI.color = new Color(1, 1, 1, a);
                Lbl(new Rect(br.x, br.y + 6 * sc, br.width, 74 * sc), "<size=" + Mathf.RoundToInt(58 * sc) + "><b><color=#ffcf6e>▶▶</color></b></size>", center);
                Lbl(new Rect(br.x, br.y + 84 * sc, br.width, 36 * sc), "<size=" + Mathf.RoundToInt(26 * sc) + "><b><color=#ffffff>" + Loc.T("출동하는 동안의 시세") + "</color></b></size>", center);
                Lbl(new Rect(br.x, br.y + 128 * sc, br.width, 26 * sc), "<size=" + Mathf.RoundToInt(15 * sc) + "><color=#c8b88a>" + Loc.T("출동 시간") + " " + Clock(mkCatchTotal) + "  ·  " + Loc.T("빨리 감기") + "</color></size>", center);
                GUI.color = Color.white;
            }
            if (ctNewsT >= 0 && ctNews != null)
            {   // 속보 — 방 전체 번쩍 + 띠
                float tn = now - ctNewsT;
                if (tn > 1.7f) ctNewsT = -1;
                else
                {
                    bool up = ctNews.dir >= 0; Color c = up ? CtUp : CtDn;
                    if (tn < 0.4f && !reduceMotion) { GUI.color = new Color(c.r, c.g, c.b, 0.22f * (1 - tn / 0.4f)); GUI.DrawTexture(new Rect(-8, -8, vw + 16, RefH + 16), white); }
                    float k = Mathf.Clamp01(tn / 0.18f), a = Mathf.Clamp01((1.7f - tn) / 0.3f);
                    float sc = reduceMotion ? 1 : Mathf.Lerp(1.3f, 1f, k);
                    float jx = reduceMotion || tn > 0.4f ? 0 : Mathf.Sin(tn * 80f) * 9f * (1 - tn / 0.4f);
                    float bw = 560 * sc, bh = 84 * sc;
                    var br = new Rect(O.center.x - bw / 2 + jx, O.center.y - bh / 2, bw, bh);
                    GUI.color = new Color(c.r * 0.15f, c.g * 0.15f, c.b * 0.15f, 0.96f * a); GUI.DrawTexture(br, white);
                    Frame(br, new Color(c.r, c.g, c.b, a), 3); GUI.color = new Color(c.r, c.g, c.b, a); GUI.DrawTexture(new Rect(br.x, br.y, 74 * sc, br.height), white);   // Frame 이 색을 흰색으로 돌려놔 ▼ 칸이 하얗게 나왔다
                    GUI.color = new Color(1, 1, 1, a);
                    Lbl(new Rect(br.x, br.y, 74 * sc, br.height), "<size=" + Mathf.RoundToInt(36 * sc) + "><b><color=#ffffff>" + (up ? "▲" : "▼") + "</color></b></size>", center);
                    string hx = up ? "#ff8a8a" : "#8ab4ff";
                    Lbl(new Rect(br.x + 86 * sc, br.y + 10 * sc, br.width - 96 * sc, 22), "<size=13><b><color=" + hx + ">" + Loc.T("속보") + " · " + Clock(mkCatchTotal - mkCatch) + "</color></b></size>", label);
                    Lbl(new Rect(br.x + 86 * sc, br.y + 34 * sc, br.width - 96 * sc, 34), Fit("<color=#ffffff>" + Loc.TC(ctNews.head) + "</color>", 18, br.width - 96 * sc, label, 10), label);
                    GUI.color = Color.white;
                }
            }
            if (end)
            {   // 결과 카드 — 숫자가 세어 올라간다 (누르면 닫힘)
                if (te > CtEnd || te > 0.5f && Event.current.type == EventType.MouseDown) { ctDoneT = -1; return; }
                float k = Mathf.Clamp01(te / 0.22f), a = Mathf.Clamp01((CtEnd - 0.4f - te) / 0.4f), cnt = reduceMotion ? 1 : Mathf.Clamp01((te - 0.15f) / 0.7f);
                if (Event.current.type == EventType.Repaint)
                {   // 🔊 숫자 세는 또르르 → 다 세면 이득 「win」 · 손해 「lose」
                    int cn = Mathf.FloorToInt(cnt * 14); if (cnt < 1 && cn > ctCntN) { ctCntN = cn; OrbitSfx.PlayAt("count", 0.5f, 0.9f + cnt * 0.5f, 0f); }
                    if (cnt >= 1 && ctCntN < 99) { ctCntN = 99; bool g2 = ctHad ? ctD >= 0 : ctIdxPct >= 0; OrbitSfx.Play(g2 ? "win" : "lose", 0.75f); if (g2 && ctHad) OrbitSfx.Play("coin", 0.5f); }
                }
                float e = 1 + 2.70158f * Mathf.Pow(k - 1, 3) + 1.70158f * Mathf.Pow(k - 1, 2);
                float sc = reduceMotion ? 1 : Mathf.Lerp(0.5f, 1f, e);
                bool good = ctHad ? ctD >= 0 : ctIdxPct >= 0; Color c = good ? CtUp : CtDn;
                float bw = 420 * sc, bh = 156 * sc;
                var br = new Rect(O.center.x - bw / 2, O.center.y - bh / 2, bw, bh);
                GUI.color = new Color(0.03f, 0.04f, 0.06f, 0.97f * a); GUI.DrawTexture(br, white);
                Frame(br, new Color(c.r, c.g, c.b, a), 3);
                GUI.color = new Color(1, 1, 1, a);
                string hx = good ? "#ff5c5c" : "#5494ff";
                Lbl(new Rect(br.x, br.y + 12 * sc, br.width, 24), "<size=" + Mathf.RoundToInt(15 * sc) + "><color=#c8b88a>" + Loc.T("출동 중 시세 반영 완료") + "</color></size>", center);
                string big = ctHad
                    ? Loc.T("내 주식") + "  <color=" + hx + ">" + Sgn(ctD * cnt) + "</color>"
                    : Loc.T("궤도 종합") + "  <color=" + hx + ">" + (ctIdxPct >= 0 ? "▲ " : "▼ ") + System.Math.Abs(ctIdxPct * cnt * 100).ToString("0.0") + "%</color>";
                Lbl(new Rect(br.x, br.y + 44 * sc, br.width, 58 * sc), "<size=" + Mathf.RoundToInt(36 * sc) + "><b><color=#ffffff>" + big + "</color></b></size>", center);
                if (ctHad) Lbl(new Rect(br.x, br.y + 108 * sc, br.width, 26), "<size=" + Mathf.RoundToInt(17 * sc) + "><color=" + hx + ">" + (ctPct >= 0 ? "+" : "") + (ctPct * cnt * 100).ToString("0.0") + "%</color></size>", center);
                GUI.color = Color.white;
            }
        }
    }
}
