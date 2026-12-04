using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        void ClonePanel()
        {
            var r = new Rect(vw / 2 - 230, 190, 460, 220);
            GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.97f); GUI.DrawTexture(r, white); GUI.color = Color.white;
            Frame(r, SweepGame.Red, 2);
            Lbl(new Rect(r.x, r.y + 20, r.width, 48), Loc.T("방송 사고"), title);
            string planet = SweepSim.Orbits[SweepSim.OrbitOrder[Mathf.Clamp(sim.Frontier, 0, SweepSim.OrbitOrder.Length - 1)]].name;
            Lbl(new Rect(r.x + 18, r.y + 88, r.width - 36, 30), "#" + sim.M.clone + " · " + planet + Loc.T("에서 송출 중단"), center);
            if (Bt(new Rect(r.x + 80, r.yMax - 70, r.width - 160, 46), "#" + (sim.M.clone + 1) + " " + Loc.T("출근"), bigBtn))
            {
                sim.NextClone(); game.Save(); flow = 3; bayOpen = false;
            }
        }
    }
}
