using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    /// <summary>
    /// 🎰 11-06 결산 쇼다운 — 결산 오른쪽 판. 「걸기」 하나만 (안 걸면 그냥 조종실로).
    /// 걸면 차트가 오르며 큰 배수가 올라가고 · 정해진 결과에서 멈추거나(지급) · 폭락(청산). 누르면 건너뜀.
    /// 결과는 sim.SdBet 이 이미 정했다 (돈도 이미 들어감) — 여기는 보여 주기만.
    /// </summary>
    public partial class SweepHud
    {
        Vector2 sdFxAt; float sdFxT = -9; readonly System.Collections.Generic.List<Vector4> sdCoins = new System.Collections.Generic.List<Vector4>(); static Texture2D sdCoinTex; static Texture2D[] sdShard;
        float sdT0 = -1; bool sdSkip, sdDoneFx; float[] sdPath; float sdLastTick; SweepRun sdRun;
        static readonly Color SdUp = new Color(1f, 0.36f, 0.36f), SdDown = new Color(0.33f, 0.58f, 1f), SdGold = new Color(1f, 0.82f, 0.36f);   // 오르면 빨강 · 내리면 파랑 (국내 증권)

        public void TestSdBet(int k) { sim.SdForce = k; sim.SdBet(); sdT0 = Time.unscaledTime; sdSkip = false; sdDoneFx = false; sdPath = null; }   // 에디터 캡처용
        float SdDur(SweepRun R) => Mathf.Min(4f, 1.6f + 0.55f * Mathf.Log((float)R.sdPeak + 1, 2));

        /// <summary>오른쪽 판을 쇼다운으로 썼으면 true (피해 그래프 대신)</summary>
        bool ShowdownPanel(Rect P, SweepRun R)
        {
            if (R == null || sim.Mk == null) return false;
            if (sdRun != R) { sdRun = R; sdT0 = -1; sdSkip = false; sdDoneFx = false; sdPath = null; }
            bool can = sim.SdCan;
            if (R.sdState != 2 && !can) return false;
            Panel2(P, null);
            var title = "<size=16><b><color=#ffdf95>" + Loc.T("쇼다운") + "</color></b></size>";
            Lbl(new Rect(P.x + 16, P.y + 8, P.width - 32, 24), title, label);
            var chart = new Rect(P.x + 14, P.y + 36, P.width - 28, P.height - (R.sdState == 2 ? 50 : 104));
            GUI.color = new Color(0.03f, 0.05f, 0.08f, 0.9f); GUI.DrawTexture(chart, white); GUI.color = Color.white;
            for (int g = 1; g < 4; g++) { GUI.color = new Color(0.16f, 0.2f, 0.27f, 0.6f); GUI.DrawTexture(new Rect(chart.x, chart.y + chart.height * g / 4f, chart.width, 1), white); }
            GUI.color = Color.white;

            if (R.sdState != 2)
            {   // 고르는 중 — 가운데 큰 「×?」 · 결과 칩 · 걸기 단추
                Lbl(new Rect(chart.x, chart.y + chart.height / 2 - 34, chart.width, 50), "<size=44><color=#ffdf95>×?</color></size>", center);
                double[] muls = { 0, 1.5, 2, 3, 5, sim.SdTopMul };
                float cw = (chart.width - 16) / muls.Length;
                for (int i = 0; i < muls.Length; i++)
                {
                    var cr = new Rect(chart.x + 8 + i * cw + 2, chart.yMax - 26, cw - 4, 20);
                    Color cc = i == 0 ? SdDown : i >= 4 ? SdGold : SdUp;
                    Lbl(cr, "<size=12><color=#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(cc, new Color(0.3f, 0.33f, 0.4f), 0.45f)) + ">" + (i == 0 ? Loc.T("청산") : "×" + muls[i]) + "</color></size>", center);
                }
                double q = sim.SdQuote();
                var bb = new Rect(P.x + 14, P.yMax - 62, P.width - 28, 40);
                float pu = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
                GUI.color = Color.Lerp(SweepGame.Amber, new Color(1f, 0.9f, 0.6f), pu * 0.35f); GUI.DrawTexture(bb, white); GUI.color = Color.white;
                Lbl(bb, Fit("<color=#1c1405><b>" + KNum.Fmt(q) + " " + Loc.T("걸기") + "</b></color>", 18, bb.width - 12, center, 11), center);
                var ic = ScrapIcon(Mathf.Clamp(sim.S.orbit, 0, 11));
                string sub = "<size=12><color=#8a93a3>" + Loc.T("고철") + " " + Mathf.RoundToInt((float)(1 - sim.SdFrac) * 100) + "% " + Loc.T("보관") + "</color></size>";   // 11-06 GPT — 남는 쪽을 말한다
                float sw = label.CalcSize(new GUIContent(sub)).x; float sx = P.center.x - (sw + 20) / 2;
                if (ic != null) GUI.DrawTexture(new Rect(sx, P.yMax - 19, 16, 16), ic);
                Lbl(new Rect(sx + 20, P.yMax - 20, sw + 4, 18), sub, label);
                if (Bt(bb, GUIContent.none, GUIStyle.none)) { sim.SdBet(); sdT0 = Time.unscaledTime; OrbitSfx.Play("launch", 0.6f); }
                return true;
            }

            // 걸었음 — 차트가 오른다
            if (sdT0 < 0) { sdT0 = Time.unscaledTime - 99; sdSkip = true; }   // 화면을 다시 열면 결과만
            if (sdPath == null) sdPath = SdMakePath(R);
            float dur = SdDur(R), t = sdSkip ? 1 : Mathf.Clamp01((Time.unscaledTime - sdT0) / dur);
            if (t < 1 && Event.current.type == EventType.MouseDown && chart.Contains(Event.current.mousePosition)) { sdSkip = true; t = 1; Event.current.Use(); }
            int n = sdPath.Length, shown = Mathf.Max(2, Mathf.CeilToInt(t * (n - 1)) + 1);
            float cur = sdPath[shown - 1], top = 0;
            for (int i = 0; i < shown; i++) top = Mathf.Max(top, sdPath[i]);
            float yMax = Mathf.Max(2f, top * 1.25f);
            var plot = new Rect(chart.x + 6, chart.y + 118, chart.width - 12, chart.height - 124);   // 위 118 은 큰 숫자 자리 (선과 겹치지 않게)
            Vector2 Pt(int i) => new Vector2(plot.x + plot.width * i / (n - 1f), plot.yMax - plot.height * Mathf.Clamp01(sdPath[i] / yMax));
            {   // ×1 기준선
                float y1 = plot.yMax - plot.height / yMax;
                GUI.color = new Color(1, 1, 1, 0.18f); GUI.DrawTexture(new Rect(chart.x, y1, chart.width, 1), white); GUI.color = Color.white;
            }
            for (int i = 1; i < shown; i++) { bool upSeg = sdPath[i] >= sdPath[i - 1]; Line(Pt(i - 1), Pt(i), upSeg ? SdUp : SdDown, 2.5f); }
            var head = Pt(shown - 1);
            GUI.color = t < 1 ? Color.white : (R.sdMul > 0 ? SdGold : SdDown); GUI.DrawTexture(new Rect(head.x - 3, head.y - 3, 6, 6), white); GUI.color = Color.white;
            if (t < 1 && Time.unscaledTime - sdLastTick > 0.09f) { sdLastTick = Time.unscaledTime; OrbitSfx.Play("tick", 0.35f + 0.1f * Mathf.Min(4, cur)); }

            if (t < 1)
            {
                Lbl(new Rect(chart.x, chart.y + 8, chart.width, 50), "<size=40><color=#ffffff>×" + cur.ToString("0.00") + "</color></size>", center);
            }
            else
            {
                if (!sdDoneFx)
                {
                    sdDoneFx = true;
                    sdFxAt = head; sdFxT = Time.unscaledTime; sdCoins.Clear();
                    if (R.sdMul > 0) { int nc = Mathf.Clamp(Mathf.RoundToInt((float)R.sdMul * 5), 8, 48); for (int c = 0; c < nc; c++) sdCoins.Add(new Vector4(head.x, head.y, Random.Range(-300f, -30f), Random.Range(-420f, -200f))); }   // 🪙 PixelLab 금화 분수
                    if (R.sdMul > 0) { OrbitSfx.Play("coin", 1f); OrbitSfx.Play("buy", 0.8f); if (R.sdMul >= 5) { game.shake = Mathf.Max(game.shake, 0.25f); game.flash = Mathf.Max(game.flash, 0.5f); OrbitSfx.Play("ending", 0.7f); } }
                    else { OrbitSfx.Play("break", 0.8f); game.shake = Mathf.Max(game.shake, 0.08f); }
                }
                float since = sdSkip ? 1 : Mathf.Clamp01((Time.unscaledTime - sdT0 - dur) / 0.25f);
                int big = Mathf.RoundToInt(Mathf.Lerp(58, 44, since));
                if (R.sdMul > 0)
                {
                    string col = R.sdMul >= 5 ? "#ffd25c" : "#ff6b6b";
                    Lbl(new Rect(chart.x, chart.y + 6, chart.width, 60), "<size=" + big + "><b><color=" + col + ">×" + R.sdMul + "</color></b></size>", center);
                    Lbl(new Rect(chart.x, chart.y + 62, chart.width, 30), "<size=22><color=#ffdf95>+" + KNum.Fmt(R.sdPay) + "</color></size>", center);
                }
                else
                {
                    Lbl(new Rect(chart.x, chart.y + 6, chart.width, 60), "<size=" + big + "><b><color=#5494ff>" + Loc.T("청산") + "</color></b></size>", center);
                    Lbl(new Rect(chart.x, chart.y + 62, chart.width, 30), "<size=18><color=#8a93a3>+" + KNum.Fmt(R.sdPay) + "</color></size>", center);   // 11-06 GPT — 받은 돈 기준으로 통일 (청산은 +0 · 보험이면 회수분)
                    SdKeptLine(new Rect(chart.x, chart.y + 92, chart.width, 22));
                }
            }
            SdFx();
            return true;
        }

        void SdFx()
        {   // 🪙 당첨 = 금화가 튀어 오르고 떨어진다 · 💥 청산 = 차트 끝이 깨진다 (PixelLab 11-06)
            if (sdCoinTex == null) sdCoinTex = Pix("showdown/coin");
            if (sdShard == null) { sdShard = new Texture2D[11]; for (int i = 0; i < 11; i++) sdShard[i] = Pix("showdown/shard_" + i); }
            float age = Time.unscaledTime - sdFxT, dt = Mathf.Min(0.05f, UiDt);
            if (sdRun != null && sdRun.sdMul <= 0 && age < 0.75f && sdShard[0] != null)
            {
                int f = Mathf.Clamp(Mathf.FloorToInt(age / 0.75f * 11), 0, 10); var tx = sdShard[f] ?? sdShard[0];
                GUI.DrawTexture(new Rect(sdFxAt.x - 52, sdFxAt.y - 70, 72, 72), tx);   // 판 안쪽 · 끝점 바로 위
            }
            if (sdCoinTex == null) return;
            for (int i = sdCoins.Count - 1; i >= 0; i--)
            {
                var c = sdCoins[i]; c.w += 620 * dt; c.x += c.z * dt; c.y += c.w * dt; sdCoins[i] = c;
                if (age > 2.2f || c.y > sdFxAt.y + 260) { sdCoins.RemoveAt(i); continue; }
                float a = Mathf.Clamp01((2.2f - age) / 0.5f), sz = 18 + (i % 3) * 3, flip = Mathf.Abs(Mathf.Sin((age * 9 + i) * 1.3f));
                GUI.color = new Color(1, 1, 1, a); GUI.DrawTexture(new Rect(c.x - sz * flip / 2, c.y - sz / 2, sz * Mathf.Max(0.2f, flip), sz), sdCoinTex); GUI.color = Color.white;
            }
        }

        void SdKeptLine(Rect r)
        {   // 청산이어도 남은 고철은 보인다 (GPT)
            double kept = 0; for (int i = 0; i < sdRun.haul.Length; i++) kept += System.Math.Max(0, sdRun.haul[i] - sdRun.sdSold[i]);
            if (kept < 1) return; var ic = ScrapIcon(Mathf.Clamp(sim.S.orbit, 0, 11));
            string t = "<size=14><color=#c9c3b6>" + KNum.Fmt(kept) + " " + Loc.T("보관") + "</color></size>"; float w = label.CalcSize(new GUIContent(t)).x; float x = r.center.x - (w + 20) / 2;
            if (ic != null) GUI.DrawTexture(new Rect(x, r.y + 2, 16, 16), ic); Lbl(new Rect(x + 20, r.y, w + 4, r.height), t, label);
        }
        /// <summary>차트 길 — 결과(sdMul) · 꼭대기(sdPeak)에 맞춘 점들 (같은 판이면 같은 모양)</summary>
        float[] SdMakePath(SweepRun R)
        {
            int n = 64; var p = new float[n]; var rnd = new System.Random((int)(R.sdStake % 100000) * 31 + (int)(R.sdMul * 10));
            float peak = (float)R.sdPeak; bool lose = R.sdMul <= 0; int crashAt = lose ? n - 1 - rnd.Next(4, 9) : n;
            for (int i = 0; i < n; i++)
            {
                float k = i / (n - 1f);
                if (lose && i >= crashAt) { float c = (i - crashAt + 1f) / (n - crashAt); p[i] = Mathf.Lerp(p[crashAt - 1], 0, c * c); continue; }
                float kk = lose ? Mathf.Clamp01(i / (float)(crashAt - 1)) : k;
                float ease = Mathf.Pow(kk, 1.7f);   // 점점 빨라진다 (치솟는 맛)
                float baseV = 1 + (peak - 1) * ease;
                float noise = (float)(rnd.NextDouble() - 0.5) * 0.18f * Mathf.Max(0.6f, baseV) * (0.4f + 0.6f * (1 - kk));
                p[i] = Mathf.Max(0.05f, baseV + noise);
            }
            if (!lose) p[n - 1] = peak;
            p[0] = 1;
            return p;
        }
    }
}
