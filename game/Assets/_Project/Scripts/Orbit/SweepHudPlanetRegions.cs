using System.Collections.Generic;
using UnityEngine;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        // Only membership connectors use destination colors; skill rings retain purchase states.
        static readonly Color[] PlanetRegionColors = {
            new Color(.25f,.72f,.64f), new Color(.60f,.65f,.88f), new Color(.83f,.46f,.32f),
            new Color(.67f,.57f,.43f), new Color(.81f,.64f,.42f), new Color(.75f,.70f,.46f),
            new Color(.37f,.73f,.78f), new Color(.40f,.54f,.89f), new Color(.69f,.53f,.72f),
            new Color(.54f,.68f,.65f), new Color(.82f,.51f,.55f), new Color(.60f,.47f,.82f)
        };
    }
}
