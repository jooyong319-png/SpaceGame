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
        static string TierTxt(int t) => Loc.En ? "Tier " + t : t + "단계";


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
