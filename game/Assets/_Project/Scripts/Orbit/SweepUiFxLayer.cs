using UnityEngine;

namespace SalvageRun.Orbit
{
    /// <summary>🎆 11-27 V6 UI 연출 맨 위 층 — SweepHud 가 붙인다 (GUI.depth 가 낮을수록 위)</summary>
    public class SweepUiFxLayer : MonoBehaviour
    {
        public SweepHud hud;
        void OnGUI()
        {
            GUI.depth = -50;
            if (hud != null && Event.current.type == EventType.Repaint) hud.UiFxDraw();
        }
    }
}
