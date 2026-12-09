using System.IO;
using UnityEditor;
using SalvageRun.Orbit;
using SalvageRun.Orbit.Sim;

public static class PlanetLayoutBake
{
    [MenuItem("SalvageRun/Bake skill map layouts")]
    public static void Bake()
    {
        const string folder = "Assets/_Project/Resources/skill_layout";
        Directory.CreateDirectory(folder);
        for (int ship = 0; ship < 3; ship++)
        {
            var sim = new SweepSim(new SweepState { main = ship, planets = 4095 }, new SweepMeta(), 3);
            var map = new PlanetSkillLayout(sim, true, false);
            File.WriteAllText(folder + "/ship_" + ship + ".json", map.BakeJson(ship));
        }
        AssetDatabase.Refresh();
    }
}
