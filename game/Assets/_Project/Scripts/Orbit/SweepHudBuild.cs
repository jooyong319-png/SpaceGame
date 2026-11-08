using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    /// <summary>
    /// 🧬 10-10 계열(빌드) 화면 — 정비고 오른쪽 판(칸을 안 골랐을 때) · 칸 설명 · 보상 카드의 계열 표시 · 단계가 오르면 알림.
    /// 규칙은 SweepSim.Builds.cs (칸 단계 · 부품 · 배를 세어 3 / 6 / 9 점마다 보너스).
    /// </summary>
    public partial class SweepHud
    {
        public static readonly Color[] FamCol =
        {
            new Color(0.56f, 0.85f, 1f), new Color(1f, 0.91f, 0.4f), new Color(1f, 0.55f, 0.25f),
            new Color(0.7f, 0.48f, 1f), new Color(0.5f, 0.94f, 0.82f), new Color(0.56f, 0.88f, 0.48f),
        };
        static Texture2D[] famTex;
        public static Texture2D FamIcon(int f)
        {
            if (famTex == null) { famTex = new Texture2D[SweepSim.FamCount]; for (int i = 0; i < famTex.Length; i++) famTex[i] = Resources.Load<Texture2D>("fam/fam_" + i); }
            return f >= 0 && f < famTex.Length ? famTex[f] : null;
        }
        static string FamHex(int f) => ColorUtility.ToHtmlStringRGB(FamCol[f]);
        static string Pts(int n) => Loc.En ? n + (n == 1 ? " pt" : " pts") : n + "점";       // 10-10 「단계」는 다른 곳에서 빈칸으로 번역돼 있어 따로
        static string TierTxt(int t) => Loc.En ? "Tier " + t : t + "단계";

        /// <summary>계열 하나 — 아이콘 · 이름 · 점수 막대(9칸, 3 · 6 · 9 마디) · 지금 보너스 또는 다음 보너스</summary>
        float FamRow(float x, float y, float w, int f, int pts)
        {
            int tier = SweepSim.TierOf(pts); var c = FamCol[f];
            var ic = FamIcon(f);
            GUI.color = tier > 0 ? Color.white : new Color(1, 1, 1, 0.55f);
            if (ic != null) GUI.DrawTexture(new Rect(x, y, 24, 24), ic, ScaleMode.ScaleToFit);
            else { GUI.color = c; GUI.DrawTexture(new Rect(x + 4, y + 4, 16, 16), texDisc); }
            GUI.color = Color.white;
            string ptT = "<size=12><color=" + (tier > 0 ? "#ffdf95" : "#6f7a8c") + ">" + Pts(pts) + (tier >= 3 ? " · " + Loc.T("최대") : tier > 0 ? " · " + TierTxt(tier) : "") + "</color></size>";
            float nmW = w - 30 - cost.CalcSize(new GUIContent(ptT)).x - 8;   // 10-22 영어 「Black Hole」이 점수 「14 pts」에 붙었다 · 이름은 점수 앞까지
            Lbl(new Rect(x + 30, y, nmW, 20), Fit("<color=#" + FamHex(f) + ">" + SweepSim.FamName[f] + "</color>", 13, nmW, label, 10), label);
            Lbl(new Rect(x + 30, y, w - 30, 20), ptT, cost);
            float bx = x + 30, bw = w - 30, seg = bw / 9f;
            if (tier >= 3) { GUI.color = new Color(c.r, c.g, c.b, 0.7f); GUI.DrawTexture(new Rect(bx + 1, y + 22, bw - 2, 2), white); }   // 10-29 GPT 「다 채운 계열도 막대가 꽉 차 점수 차이를 못 읽는다」 — 다 채우면 가는 한 줄 · 「최대」
            else for (int i = 0; i < 9; i++)
            {
                bool on = i < pts;
                GUI.color = on ? c : new Color(0.12f, 0.16f, 0.22f); GUI.DrawTexture(new Rect(bx + i * seg + 1, y + 21, seg - 2, 5), white);
                if (i == 2 || i == 5 || i == 8) { GUI.color = on ? Color.white : new Color(0.3f, 0.36f, 0.45f); GUI.DrawTexture(new Rect(bx + i * seg + seg - 2, y + 19, 2, 9), white); }
            }
            GUI.color = Color.white;
            string line = tier >= 3 ? "<color=#" + FamHex(f) + ">" + SweepSim.FamBonus[f][2] + "</color>"
                        : "<color=#8a93a3>" + Loc.T("다음") + " " + Pts(SweepSim.FamStep[tier]) + " · </color><color=#c8d0dc>" + SweepSim.FamBonus[f][tier] + "</color>";
            var lw = Re(ref stFamLw, label); lw.wordWrap = true; lw.fontSize = 10;   // 줄 높이를 글자 크기로 재게 (<size> 로만 주면 큰 글자로 쟀다)
            string wl = KWrapRich(line.Replace(" → ", "→"), 10, bw - 4);
            Lbl(new Rect(bx, y + 27, bw, 30), wl, lw);   // 낱말 단위 (「서 / 리 원」으로 끊겼다) · 화살표는 앞뒤 숫자와 붙여 「×2 → / ×2.5」로 안 끊기게 (10-11)   // 영어 보너스는 두 줄
            return y + (lw.CalcHeight(new GUIContent(wl), bw) > 18 ? 64 : 54);   // 10-26 두 줄이면 다음 계열 이름에 붙었다 — 한 줄은 줄이고 두 줄은 띄움
        }

        /// <summary>🧬 11-08 시안 A — 트리 위에 떠 있는 작은 반투명 카드: 아이콘 · 이름 · 점수 · 막대 (보너스 설명은 칸 말풍선 · 단계 알림으로)</summary>
        void FamMini(Rect r)
        {
            var p = sim.FamPoints();
            GUI.color = new Color(0f, 0f, 0f, 0.35f); GUI.DrawTexture(new Rect(r.x + 3, r.y + 4, r.width, r.height), white);
            GUI.color = new Color(0.043f, 0.07f, 0.125f, 0.86f); GUI.DrawTexture(r, white); Frame(r, new Color(0.17f, 0.24f, 0.36f), 1); GUI.color = Color.white;
            Lbl(new Rect(r.x + 10, r.y + 4, 80, 20), "<size=14><color=#e8f1fb>" + Loc.T("계열") + "</color></size>", label);
            Lbl(new Rect(r.x + 10, r.y + 6, r.width - 20, 18), "<size=10><color=#8a97ad>" + Loc.T("3 · 6 · 9점 보너스") + "</color></size>", cost);
            var order = new int[SweepSim.FamCount]; for (int i = 0; i < order.Length; i++) order[i] = i;
            System.Array.Sort(order, (a, b) => p[b] != p[a] ? p[b].CompareTo(p[a]) : a.CompareTo(b));
            float y = r.y + 26; int hov = -1; float hovY = 0; var mp = Event.current.mousePosition;
            foreach (int f in order)
            {
                if (new Rect(r.x, y - 3, r.width, 27).Contains(mp)) { hov = f; hovY = y - 3; GUI.color = new Color(1, 1, 1, 0.06f); GUI.DrawTexture(new Rect(r.x + 2, y - 3, r.width - 4, 27), white); GUI.color = Color.white; }   // 🧬 11-08 마우스 올린 줄
                int tier = SweepSim.TierOf(p[f]); var c = FamCol[f]; var ic = FamIcon(f);
                GUI.color = p[f] > 0 ? Color.white : new Color(1, 1, 1, 0.45f);
                if (ic != null) GUI.DrawTexture(new Rect(r.x + 8, y, 16, 16), ic, ScaleMode.ScaleToFit); else { GUI.color = c; GUI.DrawTexture(new Rect(r.x + 11, y + 3, 10, 10), texDisc); }
                GUI.color = Color.white;
                Lbl(new Rect(r.x + 28, y - 1, r.width - 70, 18), Fit("<color=#" + FamHex(f) + ">" + SweepSim.FamName[f] + "</color>", 12, r.width - 70, label, 9), label);
                Lbl(new Rect(r.x + 10, y - 1, r.width - 20, 18), "<size=12><color=" + (tier > 0 ? "#ffdf95" : "#6f7a8c") + ">" + Pts(p[f]) + "</color></size>", cost);
                float bx = r.x + 28, bw = r.width - 38, k = Mathf.Clamp01(p[f] / 9f);
                GUI.color = new Color(0.1f, 0.14f, 0.21f); GUI.DrawTexture(new Rect(bx, y + 18, bw, 3), white);
                GUI.color = c; GUI.DrawTexture(new Rect(bx, y + 18, bw * k, 3), white);
                GUI.color = new Color(1, 1, 1, 0.5f); for (int m = 1; m <= 2; m++) GUI.DrawTexture(new Rect(bx + bw * m / 3f - 1, y + 17, 1, 5), white);
                GUI.color = Color.white;
                y += 27;
            }
            if (testFamHover >= 0 && hov < 0) { hov = testFamHover; hovY = r.y + 23 + System.Array.IndexOf(order, hov) * 27; }   // 에디터 시험용
            if (hov >= 0) FamTip(new Vector2(r.xMax + 8, hovY), hov, p[hov]);
        }

        /// <summary>🧬 11-08 사장님 「계열 부분 속성별로 마우스 오버하면 어떤 효과인지」 — 3 · 6 · 9점 보너스 · 받은 단계는 밝게</summary>
        public int testFamHover = -1;
        void FamTip(Vector2 at, int f, int pts)
        {
            int tier = SweepSim.TierOf(pts); float w = 320, h = 34 + 3 * 22;
            var b = new Rect(at.x, Mathf.Min(at.y, RefH - h - 8), w, h);
            GUI.color = new Color(0f, 0f, 0f, 0.4f); GUI.DrawTexture(new Rect(b.x + 3, b.y + 4, w, h), white);
            GUI.color = new Color(0.04f, 0.06f, 0.11f, 0.97f); GUI.DrawTexture(b, white); Frame(b, FamCol[f], 1); GUI.color = Color.white;
            var ic = FamIcon(f); if (ic != null) GUI.DrawTexture(new Rect(b.x + 10, b.y + 8, 18, 18), ic, ScaleMode.ScaleToFit);
            Lbl(new Rect(b.x + 34, b.y + 7, w - 44, 20), "<size=14><color=#" + FamHex(f) + ">" + SweepSim.FamName[f] + "</color></size>", label);
            Lbl(new Rect(b.x + 10, b.y + 8, w - 20, 18), "<size=11><color=" + (tier > 0 ? "#ffdf95" : "#8a93a3") + ">" + Pts(pts) + "</color></size>", cost);
            for (int t = 0; t < 3; t++)
            {
                bool got = tier > t; float yy = b.y + 32 + t * 22;
                string head = "<color=" + (got ? "#ffdf95" : "#6f7a8c") + ">" + Pts(SweepSim.FamStep[t]) + "</color>  ";
                string body = "<color=" + (got ? "#e8f1fb" : "#8a93a3") + ">" + SweepSim.FamBonus[f][t] + "</color>";
                Lbl(new Rect(b.x + 12, yy, w - 24, 20), Fit("<size=12>" + head + body + "</size>", 12, w - 24, label, 9), label);
            }
        }
        void FamBoard(float x, float y, float w)
        {
            var p = sim.FamPoints();
            Lbl(new Rect(x, y, w, 22), "<size=16><color=#e8f1fb>" + Loc.T("빌드 · 계열") + "</color></size>", label); y += 24;
            var ws = Re(ref stFamWs, label); ws.wordWrap = true; ws.fontSize = 10;   // 10-11 줄 높이를 글자 크기로
            Lbl(new Rect(x, y, w, 40), "<size=10><color=#8a93a3>" + string.Join("\n", System.Array.ConvertAll(Loc.T("칸 · 부품마다 점수\n3 · 6 · 9점마다 보너스").Split('\n'), ln => KWrap(ln, 10, w))) + "</color></size>", ws); y += 34;   // 11-07 왼쪽 판으로 옮기며 짧게 (세 줄이 첫 계열에 겹쳤다)
            // 점수 높은 계열부터
            var order = new int[SweepSim.FamCount]; for (int i = 0; i < order.Length; i++) order[i] = i;
            System.Array.Sort(order, (a, b) => p[b] != p[a] ? p[b].CompareTo(p[a]) : a.CompareTo(b));
            foreach (int f in order) y = FamRow(x, y, w, f, p[f]);
        }

        /// <summary>칸 · 부품 · 배에 붙는 작은 계열 딱지</summary>
        void FamChip(Rect r, int f, string tail = null)
        {
            if (f < 0) return;
            var ic = FamIcon(f);
            if (ic != null) GUI.DrawTexture(new Rect(r.x, r.y + (r.height - 16) / 2, 16, 16), ic, ScaleMode.ScaleToFit);
            Lbl(new Rect(r.x + 19, r.y, r.width - 19, r.height), Fit("<color=#" + FamHex(f) + ">" + SweepSim.FamName[f] + "</color>" + (tail != null ? "<color=#8a93a3> " + tail + "</color>" : ""), 11, r.width - 21, label, 8), label);
        }

        // 단계가 오르면 위쪽 띠로 알린다 (칸을 사거나 부품을 끼운 그 순간)
        int[] famSeen;
        void FamWatch()
        {
            if (sim == null || !sim.R.over) return;
            var p = sim.FamPoints();
            if (famSeen == null || famSeen.Length != p.Length) { famSeen = new int[p.Length]; for (int i = 0; i < p.Length; i++) famSeen[i] = SweepSim.TierOf(p[i]); return; }
            for (int f = 0; f < p.Length; f++)
            {
                int t = SweepSim.TierOf(p[f]);
                if (t > famSeen[f]) { Guide("<color=#" + FamHex(f) + ">" + SweepSim.FamName[f] + " " + TierTxt(t) + "</color>   " + SweepSim.FamBonus[f][t - 1]); OrbitSfx.Play("buy", 0.8f); }   // 10-11 이름표는 색으로 · 줄표 겹침(「— 냉동 빔 각성 — …」) 없게
                famSeen[f] = t;
            }
        }
    }
}
