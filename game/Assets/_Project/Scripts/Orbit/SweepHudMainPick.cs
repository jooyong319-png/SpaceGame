using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        void MainChoice()
        {
            var r = new Rect(vw / 2 - 260, 170, 520, 255);
            GUI.color = new Color(0.03f, 0.05f, 0.08f, 0.98f); GUI.DrawTexture(r, white); GUI.color = Color.white;
            Frame(r, SweepGame.Amber, 2);
            Lbl(new Rect(r.x, r.y + 16, r.width, 50), Loc.T("주포 하나 · 끝까지"), title);
            for (int i = 0; i < 3; i++)
            {
                int pick = i;
                string name = SweepSim.Ships[i].weapon;
                if (Bt(new Rect(r.x + 60, r.y + 80 + i * 52, r.width - 120, 42), name, btnC) && sim.PickMain(pick))
                {
                    sim.S.treeIntro = true; game.Save(); OrbitSfx.Play("buy", 0.8f);
                }
            }
        }
    }
}
