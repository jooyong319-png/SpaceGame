using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        void ShipAutoControl(Vector2 ship)
        {
            if (TestShipAbilityPreview) return;
            var r = new Rect(ship.x - 70, ship.y + 44, 140, 34);
            bool unlocked = sim.AutoUnlocked;
            string text = unlocked ? "AUTO · " + (game.autoMode ? UiText("켜짐", "ON") : UiText("꺼짐", "OFF")) : UiText("AUTO · 잠김", "AUTO · LOCKED");
            if (BpBtn(r, text, unlocked && game.autoMode) && unlocked) game.ToggleAuto();
            if (!r.Contains(Event.current.mousePosition) || planetCameraMoving) return;
            float width = Mathf.Min(300, planetArea.width - 16);
            var tip = new Rect(Mathf.Clamp(r.center.x - width / 2, 8, planetArea.width - width - 8), Mathf.Clamp(r.yMax + 8, 8, planetArea.height - 112), width, 104);
            CastBox(tip, new Color(.025f, .045f, .065f)); Frame(tip, BpTile, 1);
            var body = new GUIStyle(label) { fontSize = 13, wordWrap = true };
            string description = unlocked
                ? UiText("출동 중 자동으로 조준하고 공격합니다.\n마우스를 누르면 잠시 직접 조작합니다.\n출동과 강화 구매는 직접 선택하세요.", "Aims and fires automatically during a run.\nHold the mouse to take control temporarily.\nYou still choose upgrades and when to launch.")
                : UiText("목성부터 스킬창 왼쪽 위에서 구매합니다.\n구매 후 자동 조준·공격을 켜고 끌 수 있습니다.\n루트를 초기화해도 유지됩니다.", "Available from Jupiter in the skill circuit.\nToggle automatic aim and fire after purchase.\nKept when resetting a route.");
            Lbl(new Rect(tip.x + 12, tip.y + 10, width - 24, 84), description, body);
        }
    }
}
