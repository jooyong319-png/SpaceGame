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
            CastBox(r,DeckInk);
            ReportText(r,UiText($"수익 +{percent}%   ·   {planet}까지",$"+{percent}% scrap   ·   to {planet}"),11,"ffd47e",center);
        }
    }
}
