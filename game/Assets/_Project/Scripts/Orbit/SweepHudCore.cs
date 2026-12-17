using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        const string CorePending = "ship:needs-core";
        bool CoreRequired => sim.S.main >= 0 && sim.S.runs == 0 && sim.M.flags.Contains(CorePending);
        SweepState corePreview;
        bool CoreRevealing => corePreview != null && corePreview == sim.S;
        float coreAge, corePrevTime;
        int coreChime;
        Rect coreExtent;
        readonly Dictionary<int, float> coreTimes = new Dictionary<int, float>();
        const float CoreIgnition = .22f, CoreDuration = 3.35f;

        void CoreNavPrompt()
        {
            var tab = new Rect(Mathf.Max(0, ox - 46), 170, 42, 260);
            var button = new Rect(tab.xMax + 12, 279, 162, 42);
            bool hover = button.Contains(Event.current.mousePosition) || tab.Contains(Event.current.mousePosition);
            float beat = reduceMotion || flashLv > 0 ? .7f : .5f + .5f * Mathf.Sin(Time.unscaledTime * 4);
            var gold = Color.Lerp(CastGold, new Color(1,.93f,.69f), hover ? 1 : beat * .7f);
            Brackets(tab, gold, 12, 3);
            CastBox(button, hover ? new Color(.25f,.18f,.05f) : new Color(.067f,.069f,.071f));
            Frame(button, gold, 1);
            float ax = button.x + 14 - Mathf.Round(beat * 4);
            for (int i = -5; i <= 5; i++)
                CastBox(new Rect(ax + Mathf.Abs(i), button.center.y + i, 3, 1), gold);
            Lbl(new Rect(button.x + 23, button.y, 134, 42),
                Fit("<color=#ffda83>" + UiText("함선 강화 열기", "Open upgrades") + "</color>", 15, 130, center), center);
            if (Bt(button, GUIContent.none, GUIStyle.none)) GoFlow(3);
        }

        void DrawCorePurchase()
        {
            var p = CircuitScreen(Vector2.zero);
            float side = 80 * circuitZoom;
            var hit = CircuitSquare(p, side + 22);
            var buy = new Rect(p.x - 108, hit.yMax + 29, 216, 42);
            bool hover = hit.Contains(circuitMouse) || buy.Contains(circuitMouse);
            GUI.BeginGroup(planetArea);
            DrawCircuitBlueprint(planetArea);
            DrawCircuitCpu(planetArea, 0f);
            GUI.EndGroup();
            float pulse = reduceMotion || flashLv > 0 ? 0 : Mathf.Sin(Time.unscaledTime * 4);
            Brackets(CircuitSquare(p, side + 25 + 3 * pulse), hover ? Color.white : new Color(.66f,.70f,.75f), 15, 2);
            Lbl(new Rect(p.x - 200, hit.y - 57, 400, 32),
                "<size=19><color=#d6dbe1>" + UiText("함선 코어", "Ship core") + "</color></size>", center);
            CastBox(buy, hover ? new Color(.37f,.25f,.065f) : new Color(.21f,.15f,.046f));
            Frame(buy, hover ? Color.white : CastGold, 2);
            Lbl(buy, "<size=17><color=#ffe099>" + UiText("코어 구매 · 무료", "Get core · Free") + "</color></size>", center);
            Lbl(new Rect(p.x - 180, buy.yMax + 10, 360, 25),
                UiText("코어를 장착하면 출동할 수 있습니다.", "Install the core to enable launch."), center);
            bool chipClicked = Bt(hit, GUIContent.none, GUIStyle.none);
            bool buttonClicked = Bt(buy, GUIContent.none, GUIStyle.none);
            if (chipClicked || buttonClicked) BuyShipCore();
        }

        void BuyShipCore()
        {
            if (!CoreRequired || !sim.M.flags.Remove(CorePending)) return;
            game.Save();
            OrbitSfx.Play("buy", 1f);
            corePreview = sim.S;
            coreAge = 0; corePrevTime = Time.unscaledTime; coreChime = 0;
            // Precompute the timings from the real ship-specific wires. Never grant or mark a skill as seen.
            coreExtent = new Rect(-58, -58, 116, 116);
            coreTimes.Clear();
            int deepest = 1;
            foreach (var entry in circuitPoints)
            {
                var p = entry.Value;
                coreExtent = Rect.MinMaxRect(Mathf.Min(coreExtent.x, p.x - 24), Mathf.Min(coreExtent.y, p.y - 24),
                    Mathf.Max(coreExtent.xMax, p.x + 24), Mathf.Max(coreExtent.yMax, p.y + 24));
                int depth = 1, parent = circuitParents[entry.Key];
                while (parent >= 0 && depth <= circuitPoints.Count && circuitParents.TryGetValue(parent, out parent)) depth++;
                coreTimes[entry.Key] = depth;
                deepest = Mathf.Max(deepest, depth);
            }
            foreach (int key in circuitPoints.Keys)
                coreTimes[key] = CoreIgnition + 1.55f * Mathf.Pow(coreTimes[key] / deepest, .6f);
        }

        void FinishCoreReveal()
        {
            corePreview = null;
            coreTimes.Clear();
            circuitBoardInitialized = false;
            routeNotice = UiText("코어 가동 완료 · 창을 닫고 첫 출동을 시작하세요.", "Core online · Close the panel to launch.");
            routeNoticeUntil = Time.unscaledTime + 8f;
        }

        void DrawCoreReveal()
        {
            var e = Event.current;
            var skip = new Rect(planetArea.xMax - 174, 537, 174, 28);
            if (GUI.enabled && e.type == EventType.MouseDown && e.button == 0
                && (planetArea.Contains(circuitMouse) || skip.Contains(circuitMouse)))
            { e.Use(); FinishCoreReveal(); return; }
            if (e.type != EventType.Repaint) return;
            float now = Time.unscaledTime;
            if (!settingsOpen) coreAge += Mathf.Clamp(now - corePrevTime, 0, .08f);
            corePrevTime = now;
            float t = coreAge;
            if (t >= (reduceMotion ? 1.45f : CoreDuration)) { FinishCoreReveal(); return; }
            if (!reduceMotion && coreChime < 4 && t >= CoreIgnition + coreChime * .39f)
            {
                OrbitSfx.PlayPitch("tick", .52f, .9f + coreChime * .25f);
                coreChime++;
            }
            // Keep the normal camera intact, including the player's wheel and drag settings.
            float zoom = circuitZoom;
            var pan = circuitPan;
            var safe = planetArea;
            if (PlanetChatReserved) safe.xMin = circuitBottomClip.x;
            float fit = Mathf.Min(zoom, (safe.width - 24) / coreExtent.width, (safe.height - 20) / coreExtent.height);
            var focus = new Vector2(
                Mathf.Clamp(circuitOrigin.x, safe.x + 12 - coreExtent.xMin * fit, safe.xMax - 12 - coreExtent.xMax * fit),
                safe.center.y - coreExtent.center.y * fit);
            float spread = reduceMotion ? 1 : Ease((t - .15f) / .82f) * (1 - Ease((t - 2.53f) / .82f));
            circuitZoom = Mathf.Lerp(zoom, fit, spread);
            circuitPan = Vector2.Lerp(pan, focus - circuitOrigin, spread);
            GUI.BeginGroup(planetArea);
            try
            {
                DrawCircuitBlueprint(planetArea);
                DrawCoreTraces(reduceMotion ? 2.3f : t);
                DrawCircuitCpu(planetArea, reduceMotion ? 1f : Mathf.Clamp01(t / CoreIgnition));
                float wave = (t - CoreIgnition) / .28f;
                if (!reduceMotion && flashLv == 0 && wave >= 0 && wave < 1)
                {
                    var at = CircuitScreen(Vector2.zero) - planetArea.position;
                    Frame(CircuitSquare(at, (80 + 42 * wave) * circuitZoom), new Color(1,.91f,.60f,1 - wave), 3);
                }
            }
            finally
            {
                GUI.EndGroup();
                circuitZoom = zoom; circuitPan = pan;
            }
            Lbl(new Rect(planetArea.x + 6, 58, 460, 25), UiText("전체 회로 미리보기", "Circuit preview"), label);
            Lbl(skip, UiText("클릭해서 넘기기", "Click to skip"), center);
        }

        void DrawCoreTraces(float t)
        {
            var clip = planetArea;
            float retract = Ease((t - 2.38f) / .49f);
            float settle = Ease((t - 2.64f) / .69f);
            foreach (var entry in circuitWires)
            {
                int key = entry.Key, parent = circuitParents[key];
                float end = coreTimes[key], begin = parent < 0 ? CoreIgnition : coreTimes[parent];
                if (t <= begin) continue;
                float a = circuitVisible.Contains(key) ? 1 : 1 - retract;
                if (a <= 0) continue;
                float u = Mathf.InverseLerp(begin, end, t);
                var path = entry.Value;
                float total = 0;
                for (int j = 1; j < path.Length; j++) total += Vector2.Distance(path[j - 1], path[j]);
                float remaining = u * total;
                var wire = CircuitInk(planetLayout.byStage[key].stat);
                wire = Color.Lerp(wire, BpWire, settle * .78f);
                wire.a = a * (u < 1 ? 1 : .65f);
                for (int j = 1; j < path.Length && remaining > 0; j++)
                {
                    float len = Vector2.Distance(path[j - 1], path[j]);
                    if (len <= 0) continue;
                    var at = CircuitScreen(Vector2.Lerp(path[j - 1], path[j], remaining / len)) - clip.position;
                    PlanetWire(CircuitScreen(path[j - 1]) - clip.position, at, wire, false, Mathf.Max(1, circuitZoom * 1.5f));
                    if (remaining < len && flashLv == 0) CastBox(CircuitSquare(at, 3), Color.white);
                    remaining -= len;
                }
            }
            foreach (var entry in circuitPoints)
            {
                int key = entry.Key;
                float age = t - coreTimes[key];
                if (age < 0) continue;
                float a = circuitVisible.Contains(key) ? 1 : 1 - retract;
                if (a <= 0) continue;
                var n = planetLayout.byStage[key];
                var p = CircuitScreen(entry.Value) - clip.position;
                float pulse = flashLv > 0 ? 0 : 1 - Ease(age / .24f);
                float size = (24 + 5 * pulse) * circuitZoom;
                var box = CircuitSquare(p, size);
                var ink = Color.Lerp(CircuitInk(n.stat), Color.white, pulse * .85f);
                bool locked = settle > 0 && CircuitStepState(n) == 1;
                ink = Color.Lerp(ink, locked ? new Color(.14f,.28f,.44f) : BpTile, settle);
                ink.a = a;
                var fill = Color.Lerp(BpBox, ink, (.18f + pulse * .56f) * (1 - settle)); fill.a = a;
                CastBox(box, fill); Frame(box, ink, 1);
                var glyph = Color.Lerp(new Color(1, .96f, .88f), locked ? new Color(.16f,.22f,.30f) : new Color(.50f,.57f,.66f), settle);
                glyph.a = a; GUI.color = glyph;
                PlanetNodeIcon(p, SweepSim.Nodes[n.stat].id, .76f * circuitZoom, size * .42f);
                GUI.color = Color.white;
            }
        }
    }
}
