using UnityEngine;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        static readonly float[] RadialAngles = {-60,195,0,-120,-90,165,120,60,90,218,-30,30,180};
        static Vector2 RadialDirection(int route)
        {
            float a=RadialAngles[route]*Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a),Mathf.Sin(a));
        }
    }
}
