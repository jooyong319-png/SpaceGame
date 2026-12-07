using UnityEngine;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        // Design preview only: never serialized, never grants stats or changes Auto.
        [System.NonSerialized] public bool TestShipAbilityPreview;
        float shipPreviewAt = -1;
        static readonly Vector2[] ShipPreviewOffsets = { new Vector2(-86, -56), new Vector2(86, -56), new Vector2(-86, 58), new Vector2(86, 58) };

        [ContextMenu("Preview ship ability layout")]
        public void PreviewShipAbilities()
        {
            GoFlow(3); EnsurePlanetMap(); TestShipAbilityPreview = true;
            planetView.opened = 0; planetView.focus = -1;
            MovePlanetCamera(Vector2.zero, 1.1f); shipPreviewAt = Time.unscaledTime;
        }

        void ShipAbilityPreview(Vector2 ship)
        {
            if (!TestShipAbilityPreview) { shipPreviewAt = -1; return; }
            if (shipPreviewAt < 0) shipPreviewAt = Time.unscaledTime;
            string[] names = { UiText("비상 연료", "Fuel reserve"), UiText("회수 기록", "Salvage memory"), UiText("관문 분석", "Gate analysis"), "AUTO" };
            string[] icons = { "c_fuel", "e_val", "c_crit", "c_find" };
            string[] details = {
                UiText("조건 후보 · 연료가 바닥날 때까지 출동한 기록\n효과 후보 · 다음 청소부의 첫 출동에 예비 연료", "Candidate: complete a run with depleted fuel\nEffect idea: reserve fuel for the next clone's first run"),
                UiText("조건 후보 · 한 출동에서 연쇄 기록 달성\n효과 후보 · 다음 청소부의 초반 회수 보너스", "Candidate: reach a chain milestone in one run\nEffect idea: an early salvage bonus for the next clone"),
                UiText("조건 후보 · 관문에 누적 피해를 남긴 기록\n효과 후보 · 다음 도전에서 약점 정보 표시", "Candidate: record cumulative damage to a gate\nEffect idea: reveal weak-point information on the next attempt"),
                UiText("자동 조준·공격 제어 위치 후보\n해금 시점과 자동화 범위는 미정", "Proposed auto-aim / fire control location\nUnlock timing and automation scope are undecided")
            };
            var caption = new GUIStyle(center) { fontSize = 12, wordWrap = false };
            int hover = -1; Rect target = default;
            for (int i = 0; i < 4; i++)
            {
                float t = reduceMotion ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((Time.unscaledTime - shipPreviewAt - i * .06f) / .28f));
                Vector2 p = ship + ShipPreviewOffsets[i] * planetView.zoom * Mathf.Lerp(.8f, 1, t);
                Rect r = new Rect(p.x - 18, p.y - 18, 36, 36);
                bool over = r.Contains(Event.current.mousePosition) && GUI.enabled && !planetCameraMoving;
                var tint = i == 3 ? new Color(.48f, .76f, .84f, t) : new Color(.86f, .70f, .40f, t);
                PlanetWire(ship + (p - ship).normalized * 42, p, new Color(tint.r, tint.g, tint.b, .35f * t), false, 1);
                GUI.color = new Color(1, 1, 1, t);
                CastBox(r, new Color(.04f, .07f, .10f)); Frame(r, tint, over ? 2 : 1);
                DrawIcon(new Rect(p.x - 12, p.y - 12, 24, 24), icons[i]);
                Lbl(new Rect(p.x - 62, p.y + 22, 124, 22), names[i], caption);
                GUI.color = Color.white;
                if (over) { hover = i; target = r; }
            }
            Lbl(new Rect(0, 8, planetArea.width, 24), UiText("우주선 능력 · 배치 시안", "Ship abilities · layout preview"), caption);
            if (hover < 0) return;
            float w = Mathf.Min(300, planetArea.width - 16), h = 155;
            float x = Mathf.Clamp(target.xMax + 12, 8, planetArea.width - w - 8);
            float y = Mathf.Clamp(target.y, 36, planetArea.height - h - 8);
            Rect tip = new Rect(x, y, w, h); CastBox(tip, new Color(.025f, .045f, .065f)); Frame(tip, new Color(.5f, .59f, .65f), 1);
            var body = new GUIStyle(label) { fontSize = 13, wordWrap = true };
            Lbl(new Rect(x + 12, y + 10, w - 24, 25), names[hover], body);
            Lbl(new Rect(x + 12, y + 39, w - 24, 76), details[hover], body);
            Lbl(new Rect(x + 12, y + 120, w - 24, 24), UiText("기획 미리보기 · 실제 해금 보류", "Design preview · unlock not implemented"), new GUIStyle(body) { fontSize = 11 });
        }
    }
}
