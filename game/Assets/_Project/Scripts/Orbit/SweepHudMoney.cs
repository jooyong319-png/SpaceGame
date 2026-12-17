using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        void RecordBonusLabel(Rect r)
        {
            if (sim.RecordBonus <= 0) return;
            int rank = Mathf.Clamp(sim.M.bestZone, 0, SweepSim.OrbitOrder.Length - 1);
            string planet = SweepSim.Orbits[SweepSim.OrbitOrder[rank]].name;
            int percent = Mathf.RoundToInt((float)(sim.RecordBonus * 100));
            string a = "<color=#f2c14e>" + Loc.T("수익 +") + percent + "%</color>", b = "<color=#f2c14e>" + planet + Loc.T("까지") + "</color>";
            float wa = label.CalcSize(new GUIContent(a)).x, fx = r.x + wa + 5, fy = r.y + r.height / 2 - 6;
            Lbl(r, a, label);
            GUI.color = new Color(0.95f, 0.76f, 0.31f); GUI.DrawTexture(new Rect(fx, fy, 1, 12), white); GUI.DrawTexture(new Rect(fx + 1, fy, 7, 5), white); GUI.color = Color.white;   // 깃발 (글꼴에 ⚑ 없음 · 코드로)
            var bounds = new Rect(fx + 11, r.y, Mathf.Max(10, r.width - wa - 16), r.height);
            Lbl(bounds, Fit(b, label.fontSize, bounds.width-2, label, 10), label);
        }
    }
}
