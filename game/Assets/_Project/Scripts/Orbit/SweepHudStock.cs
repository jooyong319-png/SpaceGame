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
        int stTf; int ordSide = 1; float ordFrac = 0.25f; public void TestStockSide(int side, float frac) { ordSide = side; ordFrac = frac; }   // 에디터 시험용 — 매도 칸 캡처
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

        // 🗑 11-04 옛 주식 방(StockRoom · StockRoomIn) 삭제 — 고철 거래소(SweepHudExchange)로 바뀜. 위 도우미는 거래소가 같이 쓴다


    }
}
