using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    /// <summary>⏩ 11-07 사장님 「출발 후 시세 반영되는 연출을 좀 더」 — 돌려 보기 동안 차트 위 빨리 감기 줄 · 배속 ·
    /// 속보가 뜨면 차트 가운데 속보 띠(▲/▼ · 덜컹) · 끝나면 「출동 중 내 주식」 결과 카드 (결과 화면에서 뺀 걸 여기로)</summary>
    public partial class SweepHud
    {
        float ctStart = -1, ctDoneT = -1, ctNewsT = -1; double ctV0, ctIdx0, ctD, ctPct, ctIdxPct; bool ctHad; MarketNews ctNews; int ctTick;
        public bool CatchFresh => ctStart < 0 && mkCatch > 0;

        public void CatchBegin()
        {
            ctStart = Time.unscaledTime; ctDoneT = -1; ctNewsT = -1; ctTick = 0;
            ctV0 = sim.Mk.TotalValue(); ctIdx0 = IndexAt(0);
            OrbitSfx.Play("whoosh", 0.7f);
        }
        public void CatchNews(MarketNews n)
        {
            ctNews = n; ctNewsT = Time.unscaledTime;
            OrbitSfx.Play(n.dir >= 0 ? "zap" : "warn", 0.75f);
        }
        public void CatchDone()
        {
            if (ctStart < 0 || sim.Mk == null) return;
            double v1 = sim.Mk.TotalValue();
            ctHad = ctV0 > 0; ctD = v1 - ctV0; ctPct = ctHad ? v1 / ctV0 - 1 : 0; ctIdxPct = ctIdx0 > 0 ? IndexAt(0) / ctIdx0 - 1 : 0;
            ctStart = -1; ctDoneT = Time.unscaledTime; ctNewsT = -1;
            OrbitSfx.Play(ctHad && ctD > 0 ? "buy" : "clank", 0.7f);
        }

        /// <summary>StockRoomIn 맨 끝 — 차트(tutChart) 위에 그린다</summary>
        void CatchFxDraw()
        {
            var cb = tutChart; if (cb.width <= 0) return;
            float now = Time.unscaledTime;
            if (mkCatch > 0 && ctStart >= 0)
            {   // 빨리 감기 — 위에서 아래로 흐르는 주황 줄 · 오른쪽 끝 재생 막대 · 큰 ▶▶ · 배속
                float pr = 1 - mkCatch / Mathf.Max(0.01f, mkCatchTotal);
                int tk = Mathf.FloorToInt(pr * 12); if (tk > ctTick) { ctTick = tk; OrbitSfx.Play("tick", 0.25f, 0.05f, 0f); }
                bool hold = mkHold > 0;
                for (int k = 0; k < 3; k++)
                {
                    float yy = cb.y + Mathf.Repeat((reduceMotion ? 0 : now * 260f) + k * cb.height / 3f, cb.height);
                    GUI.color = new Color(1f, 0.75f, 0.3f, hold ? 0.03f : 0.07f); GUI.DrawTexture(new Rect(cb.x + 1, yy, cb.width - 2, 10), white);
                    GUI.color = new Color(1f, 0.8f, 0.4f, hold ? 0.06f : 0.14f); GUI.DrawTexture(new Rect(cb.x + 1, yy, cb.width - 2, 1), white);
                }
                float bl = reduceMotion ? 1 : 0.55f + 0.45f * Mathf.Sin(now * 9f);
                GUI.color = new Color(1, 1, 1, hold ? 0.35f : bl);
                float sp = Mathf.Max(1f, mkCatchTotal / 4f);
                Lbl(new Rect(cb.x, cb.y + cb.height * 0.42f, cb.width, 60), "<size=44><b><color=#ffcf6e33>▶▶</color></b></size>", center);
                GUI.color = Color.white;
                Lbl(new Rect(cb.x + 8, cb.yMax - 28, cb.width - 16, 22), "<size=13><b><color=#ffcf6e>▶▶ ×" + Mathf.RoundToInt(sp) + "</color></b></size>", rR ?? label);
                Frame(cb, new Color(1f, 0.75f, 0.3f, 0.35f + 0.3f * bl), 2);
            }
            if (ctNewsT >= 0 && ctNews != null)
            {   // 속보 띠 — 멈춘 동안(1.6초) 차트 가운데
                float t = now - ctNewsT;
                if (t > 1.7f) ctNewsT = -1;
                else
                {
                    bool up = ctNews.dir >= 0; Color c = up ? new Color(1f, 0.36f, 0.36f) : new Color(0.33f, 0.58f, 1f);
                    float k = Mathf.Clamp01(t / 0.18f), a = Mathf.Clamp01((1.7f - t) / 0.3f);
                    float sc = reduceMotion ? 1 : Mathf.Lerp(1.25f, 1f, k);
                    float jx = reduceMotion || t > 0.35f ? 0 : Mathf.Sin(t * 80f) * 6f * (1 - t / 0.35f);
                    float bw = (cb.width - 40) * sc, bh = 70 * sc;
                    var br = new Rect(cb.center.x - bw / 2 + jx, cb.y + cb.height * 0.5f - bh / 2, bw, bh);
                    GUI.color = new Color(c.r * 0.15f, c.g * 0.15f, c.b * 0.15f, 0.93f * a); GUI.DrawTexture(br, white);
                    Frame(br, new Color(c.r, c.g, c.b, a), 3); GUI.color = new Color(c.r, c.g, c.b, a); GUI.DrawTexture(new Rect(br.x, br.y, 64 * sc, br.height), white);   // Frame 이 색을 흰색으로 돌려놔 ▼ 칸이 하얗게 나왔다
                    GUI.color = new Color(1, 1, 1, a);
                    Lbl(new Rect(br.x, br.y, 64 * sc, br.height), "<size=" + Mathf.RoundToInt(30 * sc) + "><b><color=#ffffff>" + (up ? "▲" : "▼") + "</color></b></size>", center);
                    string hx = up ? "#ff8a8a" : "#8ab4ff";
                    Lbl(new Rect(br.x + 74 * sc, br.y + 8 * sc, br.width - 84 * sc, 22), "<size=12><b><color=" + hx + ">" + Loc.T("속보") + "</color></b></size>", label);
                    Lbl(new Rect(br.x + 74 * sc, br.y + 28 * sc, br.width - 84 * sc, 30), Fit("<color=#ffffff>" + Loc.TC(ctNews.head) + "</color>", 16, br.width - 84 * sc, label, 10), label);
                    GUI.color = Color.white;
                }
            }
            if (ctDoneT >= 0)
            {   // 결과 카드 — 2.8초 (누르면 닫힘)
                float t = now - ctDoneT;
                if (t > 2.8f || t > 0.4f && Event.current.type == EventType.MouseDown) { ctDoneT = -1; return; }
                float k = Mathf.Clamp01(t / 0.22f), a = Mathf.Clamp01((2.8f - t) / 0.4f);
                float e = 1 + 2.70158f * Mathf.Pow(k - 1, 3) + 1.70158f * Mathf.Pow(k - 1, 2);
                float sc = reduceMotion ? 1 : Mathf.Lerp(0.6f, 1f, e);
                bool good = ctHad ? ctD >= 0 : ctIdxPct >= 0; Color c = good ? new Color(1f, 0.36f, 0.36f) : new Color(0.33f, 0.58f, 1f);
                float bw = 330 * sc, bh = 112 * sc;
                var br = new Rect(cb.center.x - bw / 2, cb.center.y - bh / 2, bw, bh);
                GUI.color = new Color(0.03f, 0.04f, 0.06f, 0.95f * a); GUI.DrawTexture(br, white);
                GUI.color = new Color(c.r, c.g, c.b, a); Frame(br, GUI.color, 3);
                GUI.color = new Color(1, 1, 1, a);
                string hx = good ? "#ff5c5c" : "#5494ff";
                Lbl(new Rect(br.x, br.y + 10 * sc, br.width, 22), "<size=" + Mathf.RoundToInt(13 * sc) + "><color=#c8b88a>" + Loc.T("출동 중 시세 반영 완료") + "</color></size>", center);
                string big = ctHad
                    ? Loc.T("내 주식") + "  <color=" + hx + ">" + (ctD >= 0 ? "+" : "") + KNum.Fmt(ctD) + "</color>"
                    : Loc.T("궤도 종합") + "  <color=" + hx + ">" + (ctIdxPct >= 0 ? "▲ " : "▼ ") + System.Math.Abs(ctIdxPct * 100).ToString("0.0") + "%</color>";
                Lbl(new Rect(br.x, br.y + 36 * sc, br.width, 40 * sc), "<size=" + Mathf.RoundToInt(26 * sc) + "><b><color=#ffffff>" + big + "</color></b></size>", center);
                if (ctHad) Lbl(new Rect(br.x, br.y + 76 * sc, br.width, 22), "<size=" + Mathf.RoundToInt(14 * sc) + "><color=" + hx + ">" + (ctPct >= 0 ? "+" : "") + (ctPct * 100).ToString("0.0") + "%</color></size>", center);
                GUI.color = Color.white;
            }
        }
    }
}
