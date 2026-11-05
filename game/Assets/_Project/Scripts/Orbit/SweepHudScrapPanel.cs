using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // ♻ 11-05 사장님 「고철 여러 가지 있는 거 계속 표시」 (보내 주신 그림처럼 — 어두운 판 · 왼쪽 아이콘 · 오른쪽 색 숫자, 세로로)
    public partial class SweepHud
    {
        static readonly Color[] ScrapCol =
        {
            new Color(0.50f, 0.83f, 1f), new Color(0.85f, 0.87f, 0.90f), new Color(1f, 0.60f, 0.42f), new Color(1f, 0.81f, 0.54f),
            new Color(0.95f, 0.88f, 0.54f), new Color(0.79f, 0.72f, 0.61f), new Color(0.56f, 0.94f, 0.90f), new Color(0.50f, 0.62f, 1f),
            new Color(0.78f, 0.65f, 1f), new Color(0.63f, 0.72f, 0.85f), new Color(1f, 0.56f, 0.78f), new Color(0.88f, 0.94f, 1f),
        };
        const float ScrapRowW = 104, ScrapRowH = 22, ScrapRowP = 24;
        readonly double[] scrapSeen = new double[12]; readonly float[] scrapPulse = new float[12]; bool scrapSeenOk;
        double RunGain(int i) => runStockSh != null && i < runStockSh.Length && sim.Mk != null ? System.Math.Max(0, sim.Mk.M.st[i].shares - runStockSh[i]) : 0;

        /// <summary>지금 보여 줄 고철 (열린 행성 · 들고 있는 것) — 가까운 행성부터</summary>
        readonly System.Collections.Generic.List<int> scrapList = new System.Collections.Generic.List<int>();
        void ScrapListFill()
        {
            scrapList.Clear(); var mk = sim.Mk; if (mk == null) return;
            foreach (int i in SweepSim.OrbitOrder) if (i < mk.M.st.Count && i < scrapSeen.Length && sim.StockListed(i)) scrapList.Add(i);
        }

        /// <summary>고철 한 칸 — 어두운 판 · 왼쪽 아이콘 · 오른쪽 색 숫자. 늘면 잠깐 밝아진다</summary>
        void ScrapCell(Rect r, int i, bool hi, double val, int fs = 13)
        {
            double have = sim.Mk.M.st[i].shares;
            if (scrapSeenOk && have > scrapSeen[i] + 0.5) scrapPulse[i] = 1f;
            scrapSeen[i] = have; scrapPulse[i] = Mathf.Max(0, scrapPulse[i] - UiDt * 3f);
            GUI.color = Color.Lerp(new Color(0.13f, 0.19f, 0.20f, 0.92f), new Color(0.27f, 0.36f, 0.36f, 0.97f), scrapPulse[i]);   // 도트 느낌 — 네 귀를 깎는다
            GUI.DrawTexture(new Rect(r.x + 2, r.y, r.width - 4, r.height), white);
            GUI.DrawTexture(new Rect(r.x, r.y + 2, r.width, r.height - 4), white);
            GUI.color = Color.white;
            if (hi) Frame(r, new Color(ScrapCol[i].r, ScrapCol[i].g, ScrapCol[i].b, 0.75f), 1);
            float isz = r.height - 2;
            var ic = ScrapIcon(i); if (ic != null) GUI.DrawTexture(new Rect(r.x + 3, r.y + 1, isz, isz), ic);
            float nx = r.x + 3 + isz + 2, nw = r.xMax - 5 - nx;
            Lbl(new Rect(nx, r.y, nw, r.height), Fit("<color=#" + ColorUtility.ToHtmlStringRGB(ScrapCol[i]) + ">" + KNum.Short(val) + "</color>", fs, nw, rRStyle(), 8), rRStyle());
        }

        /// <summary>고철 판 — hi 줄은 테두리 (지금 쓰는 고철). rows 줄마다 옆 칸으로 · tally &lt; 1 이면 이번 판 몫이 올라가는 중</summary>
        void ScrapPanel(float x, float y, int hi, int rows = 99, float w = ScrapRowW, float tally = 1f)
        {
            ScrapListFill();
            for (int k = 0; k < scrapList.Count; k++)
            {
                int i = scrapList[k];
                ScrapCell(new Rect(x + k / rows * (w + 3), y + k % rows * ScrapRowP, w, ScrapRowH), i, i == hi, System.Math.Max(0, sim.Mk.M.st[i].shares - RunGain(i) * (1 - tally)));
            }
            scrapSeenOk = true;
        }

        /// <summary>화면마다 자리 — 거래소는 앞 카운터 · 조종실은 「내 고철」 모니터에 있다</summary>
        void ScrapPanels()
        {
            if (sim.Mk == null || sim.M.won || sim.M.careerOpen) return;
            if (!sim.R.over) { ScrapPanel(8, 170, sim.S.orbit); return; }
            if (flow == 1)
            {   // 결과 — 오른쪽 위, 피해 판 위로 세 줄까지 (많으면 왼쪽으로 칸이 는다)
                ScrapListFill(); int cols = Mathf.Max(1, (scrapList.Count + 2) / 3); const float cw = 76;
                ScrapPanel(vw - 90 - cols * (cw + 3), 8, sim.S.orbit, 3, cw, resultTally);
            }
            else if (flow == 3) ScrapPanel(ox + 62, 90, SweepSim.OrbitOrder[Mathf.Min(sim.ZoneOpen, SweepSim.OrbitOrder.Length - 1)]);
        }
    }
}
