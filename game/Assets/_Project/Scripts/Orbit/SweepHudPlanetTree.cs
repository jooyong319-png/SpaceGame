using System;
using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        [Serializable] sealed class PlanetMapView
        {
            public int clone, ship, known, opened, seen, layout, focus;
            public float zoom = 1, x, y;
        }
        const string PlanetViewKey = "orbit.planetTree.v1";
        PlanetSkillLayout planetLayout;
        PlanetMapView planetView;
        SweepState planetState;
        int planetShip = -1, planetHover = -1, planetHoverZone = -1, planetSelected = -1;
        int planetHoverStage = -1, planetSelectedStage = -1;
        readonly Dictionary<int, Rect> planetStageRects = new Dictionary<int, Rect>();
        float planetHoverAt;
        Rect planetArea, planetTipRect;
        bool planetTipPlaced, planetDragging, planetDragMoved;
        float planetTipTitleHeight, planetTipDescriptionHeight, planetTipValueHeight;
        Vector2 planetDragStart, planetDragLast;
        int planetDragButton;
        int planetForkPurchase = -1;
        GUIStyle planetBody, planetSmall;
        public bool PlanetMapActive => flow == 3 && !lobby && !settingsOpen && !ModalUp;
        readonly Dictionary<int, Rect> planetNodeRects = new Dictionary<int, Rect>();
        readonly Dictionary<int, Rect> planetHubRects = new Dictionary<int, Rect>();
        readonly Dictionary<int, Rect> planetNavRects = new Dictionary<int, Rect>();
        GUIStyle planetNavName, planetNavBadge;
        readonly List<int> planetPath = new List<int>();
        readonly PlanetTreeMotion planetMotion = new PlanetTreeMotion();
        int planetBought = -1, planetBoughtFrom;
        float planetBoughtAt;
        bool planetCameraMoving;
        Vector2 planetCameraFrom, planetCameraTo;
        float planetZoomFrom, planetZoomTo, planetCameraAt, planetCameraDuration;
        float PlanetReveal(int zone) => zone <= sim.ZoneOpen ? planetMotion.Value(zone, Time.unscaledTime) : 0;
        Vector2 PlanetOffset(int zone) => planetLayout.planets[zone].normalized * (18 * (1 - PlanetReveal(zone)));

        void EnsurePlanetMap()
        {
            if (planetLayout == null || planetShip != sim.Ship)
            {
                planetLayout = PlanetSkillLayout.ForShip(sim); planetShip = sim.Ship;
            }
            if (planetState != sim.S || planetView == null || planetView.clone != sim.M.clone || planetView.ship != sim.Ship || sim.ZoneOpen < planetView.known)
            {
                planetCameraMoving = false; planetState = sim.S; planetView = null;
                try { if (PlayerPrefs.HasKey(PlanetViewKey)) planetView = JsonUtility.FromJson<PlanetMapView>(PlayerPrefs.GetString(PlanetViewKey)); } catch (Exception) { }
                if (planetView == null || planetView.clone != sim.M.clone || planetView.ship != sim.Ship || planetView.known > sim.ZoneOpen || !Finite(planetView.zoom) || !Finite(planetView.x) || !Finite(planetView.y))
                {
                    planetView = new PlanetMapView { layout = 5, focus = sim.ZoneOpen, clone = sim.M.clone, ship = sim.Ship, known = sim.ZoneOpen, opened = 1 << sim.ZoneOpen, seen = (1 << (sim.ZoneOpen + 1)) - 1, zoom = 1.05f };
                    var p = PlanetFocusPosition(sim.ZoneOpen, out float fit); planetView.zoom = fit;
                    planetView.x = -p.x * planetView.zoom; planetView.y = -p.y * planetView.zoom;
                }
                if (planetView.layout != 5)
                {
                    planetView.layout = 5; planetView.focus = sim.ZoneOpen; planetView.zoom = 1.05f;
                    Vector2 focus = PlanetFocusPosition(sim.ZoneOpen, out float fit); planetView.zoom = fit;
                    planetView.x = -focus.x * planetView.zoom; planetView.y = -focus.y * planetView.zoom;
                }
                planetView.zoom = Mathf.Clamp(planetView.zoom, .4f, 1.5f);
                planetView.opened &= (1 << (sim.ZoneOpen + 1)) - 1;
                int retained = 0;
                for (int z = 0; z <= sim.ZoneOpen; z++) if ((planetView.opened & (1 << z)) != 0)
                {
                    bool clear = true; for (int a = 0; a < z; a++) if ((retained & (1 << a)) != 0 && planetLayout.conflicts[a, z]) clear = false;
                    if (clear) retained |= 1 << z;
                }
                planetView.opened = retained; planetSelected = -1; planetHover = -1; planetHoverZone = -1; planetTipPlaced = false; planetForkPurchase = -1;
                planetMotion.Set(retained, Time.unscaledTime, true); planetBought = -1;
            }
            if (sim.ZoneOpen > planetView.known)
            {
                planetView.known = sim.ZoneOpen;
                Guide(UiText("새 행성 발견 · ", "New destination · ") + SweepSim.ZoneName[sim.ZoneOpen]);
                SavePlanetView(); // Discovery does not alter open trees, camera or zoom.
            }
        }
        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        void SavePlanetView()
        {
            if (planetView == null) return;
            PlayerPrefs.SetString(PlanetViewKey, JsonUtility.ToJson(planetView)); PlayerPrefs.Save();
        }
        bool PlanetExpanded(int z) => z <= sim.ZoneOpen && (planetView.opened & (1 << z)) != 0;
        void ExpandPlanet(int z, bool toggle)
        {
            if (z < 0 || z > sim.ZoneOpen) return;
            if (toggle && PlanetExpanded(z)) planetView.opened &= ~(1 << z);
            else
            {
                for (int old = 0; old <= sim.ZoneOpen; old++) if (old != z && planetLayout.conflicts[z, old]) planetView.opened &= ~(1 << old);
                planetView.opened |= 1 << z;
            }
            planetView.seen |= 1 << z; planetHover = planetHoverZone = -1; planetTipPlaced = false; SavePlanetView();
            planetMotion.Set(planetView.opened, Time.unscaledTime, reduceMotion);
        }
        Vector2 PlanetScreen(Vector2 p) => planetArea.center + new Vector2(planetView.x, planetView.y) + p * planetView.zoom;
        void MovePlanetCamera(Vector2 center, float zoom)
        {
            UpdatePlanetCamera();
            planetCameraFrom = -new Vector2(planetView.x, planetView.y) / planetView.zoom;
            planetCameraTo = center; planetZoomFrom = planetView.zoom; planetZoomTo = zoom;
            planetCameraDuration = Mathf.Lerp(.32f, .62f, Mathf.Clamp01(Vector2.Distance(planetCameraFrom, center) / 900));
            planetCameraAt = Time.unscaledTime; planetCameraMoving = true;
            planetHover = planetHoverZone = planetHoverStage = -1; planetTipPlaced = false;
            if (reduceMotion) UpdatePlanetCamera();
        }
        void UpdatePlanetCamera()
        {
            if (!planetCameraMoving || planetView == null) return;
            float t = reduceMotion ? 1 : Mathf.Clamp01((Time.unscaledTime - planetCameraAt) / planetCameraDuration);
            float eased = t * t * (3 - 2 * t);
            var center = Vector2.Lerp(planetCameraFrom, planetCameraTo, eased);
            planetView.zoom = Mathf.Lerp(planetZoomFrom, planetZoomTo, eased);
            planetView.x = -center.x * planetView.zoom; planetView.y = -center.y * planetView.zoom;
            planetTipPlaced = false;
            if (t >= 1) { planetCameraMoving = false; SavePlanetView(); }
        }
        void FocusPlanet(int z)
        {
            EnsurePlanetMap(); if (z < 0 || z > sim.ZoneOpen) return;
            ExpandPlanet(z, false); planetView.focus = z;
            planetDragging = planetDragMoved = false;
            Vector2 p = PlanetFocusPosition(z, out float fit);
            MovePlanetCamera(p, fit);
        }
        Vector2 PlanetFocusPosition(int zone, out float fit)
        {
            Vector2 min = planetLayout.planets[zone], max = min;
            foreach (var n in planetLayout.stages) if (n.zone == zone) { min = Vector2.Min(min, n.position); max = Vector2.Max(max, n.position); }
            Rect safe = PlanetMapViewport();
            fit = Mathf.Min(1f, (safe.height - 76) / Mathf.Max(1, max.y - min.y), (safe.width - 64) / Mathf.Max(1, max.x - min.x));
            return (min + max) / 2;
        }
        // Only an explicit expand click can nudge the view; purchases never move it.
        void KeepPlanetVisible(int zone)
        {
            planetCameraMoving = false;
            PlanetFocusPosition(zone, out float fit);
            planetView.zoom = planetView.zoom < .85f ? fit : Mathf.Min(planetView.zoom, fit);
            Vector2 min = PlanetScreen(planetLayout.planets[zone]) - new Vector2(34, 34), max = min + new Vector2(68, 80);
            foreach (var n in planetLayout.stages) if (n.zone == zone)
            {
                var p = PlanetScreen(n.position); float half = PlanetSkillLayout.HitSize(n) / 2; min = Vector2.Min(min, p - new Vector2(Mathf.Max(24, half), Mathf.Max(24, half))); max = Vector2.Max(max, p + new Vector2(Mathf.Max(28, half), Mathf.Max(26, half)));
            }
            float Shift(float low, float high, float edge, float extent)
            {
                if (high - low > extent) return edge + extent / 2 - (low + high) / 2;
                return low < edge ? edge - low : high > edge + extent ? edge + extent - high : 0;
            }
            planetView.x += Shift(min.x, max.x, planetArea.xMin + 6, planetArea.width - 12);
            planetView.y += Shift(min.y, max.y, planetArea.yMin + 6, planetArea.height - 12);
            planetTipPlaced = false; SavePlanetView();
        }
        public int PlanetUpgradeCount(int zone)
        {
            EnsurePlanetMap(); if (zone < 0 || zone > sim.ZoneOpen) return 0;
            int count = 0; foreach (var n in planetLayout.stages) if (n.zone == zone && planetLayout.IsNext(sim, n) && sim.State(n.stat) == NodeSt.Can && sim.R.over) count++;
            return count;
        }
        string PlanetSummary(int zone)
        {
            int count = PlanetUpgradeCount(zone); if (count > 0) return UiText("지금 ", "Ready: ") + count + UiText("개 강화 가능\n각각 구매 가능한 수입니다.", " upgrades\nCounted individually, not as a bundle.");
            bool complete = true; double cheapest = double.MaxValue;
            foreach (var n in planetLayout.stages)
            {
                if (n.zone != zone) continue; int i = n.stat;
                var state = sim.State(i); if (sim.S.lv[i] < n.level && !sim.ForkLocked(i)) complete = false;
                if (planetLayout.IsNext(sim, n) && state == NodeSt.Poor) cheapest = Math.Min(cheapest, sim.TileCost(i) - sim.S.cash);
            }
            if (complete) return UiText("선택한 경로 강화 완료", "All upgrades on your chosen paths are complete");
            if (cheapest < double.MaxValue) return UiText("다음 강화까지 ", "Next upgrade: ") + KNum.Fmt(cheapest) + UiText(" 필요", " more needed");
            return UiText("선행 스킬이나 진행 조건을 확인하세요.", "Check prerequisite skills or progression requirements.");
        }
        bool PlanetComplete(int zone)
        {
            if (planetLayout.zones[zone].Count == 0) return false;
            foreach (var n in planetLayout.stages) if (n.zone == zone && sim.S.lv[n.stat] < n.level && !sim.ForkLocked(n.stat)) return false;
            return true;
        }
        string PlanetSkillReason(int i)
        {
            var state = sim.State(i);
            if (state == NodeSt.Max) return UiText("최대 강화 완료", "Fully upgraded");
            if (state == NodeSt.Can) return UiText("클릭하여 강화 · ", "Click to upgrade · ") + KNum.Fmt(sim.TileCost(i));
            if (state == NodeSt.Poor) return UiText("가격 ", "Cost ") + KNum.Fmt(sim.TileCost(i)) + UiText(" · 보유 ", " · Have ") + KNum.Fmt(sim.S.cash) + "\n" + KNum.Fmt(Math.Max(0, sim.TileCost(i) - sim.S.cash)) + UiText(" 부족", " more needed");
            if (sim.ForkLocked(i)) return UiText("반대 분기 선택으로 잠김", "Locked by the opposite branch choice");
            if (state == NodeSt.Hidden)
            {
                int parent = sim.ChainParentIndex(i);
                if (parent >= 0 && sim.S.lv[parent] == 0) return sim.NodeName(parent) + UiText(" 1단계 필요", " level 1 required");
                foreach (string id in sim.ChainExternal(i)) if (sim.Lv(id) == 0) return sim.NodeName(NodeIndex(id)) + UiText(" 먼저 필요", " required first");
                foreach (string id in SweepSim.Nodes[i].par) if (sim.Lv(id) == 0) return sim.NodeName(NodeIndex(id)) + UiText(" 먼저 필요", " required first");
            }
            return WhyNot(i);
        }
        void PlanetStagePurchase(int key)
        {
            if (!planetLayout.byStage.TryGetValue(key, out var stage) || stage.zone > sim.ZoneOpen || !planetLayout.IsNext(sim, stage)) return;
            PlanetPurchase(stage.stat);
        }
        void PlanetPurchase(int i, bool confirmed = false)
        {
            if (sim.State(i) != NodeSt.Can || !sim.R.over) return;
            int fork = sim.ForkOf(i);
            if (!confirmed && fork >= 0 && sim.ForkChosen(fork) < 0) { EnsureGraph(); OpenForkComparison(fork); planetForkPurchase = i; return; }
            int before = sim.S.lv[i]; if (!sim.BuyTile(i)) return;
            planetBought = i; planetBoughtFrom = before; planetBoughtAt = Time.unscaledTime;
            planetSelected = i; nodePulse[i] = 1; OrbitSfx.Play("buy", .7f, .01f, .15f);
            ChatSkillPurchased(i);
            // Do not reposition nodes/tooltips, close other planets, or navigate away after buying.
            if (SweepSim.Nodes[i].id == "v_volley") Guide(Loc.T("전탄 발사 해금 — 출동 중 게이지가 차면 Space · 계기판 가운데 단추 (무기 2개부터)"));
        }
        // GUI.matrix rotation inside a clipped IMGUI group displaces the old line helper.
        // Axis-aligned pixels retain the group's clip and coordinate origin.
        void PlanetWire(Vector2 a, Vector2 b, Color color, bool dotted, float width = 1)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!dotted && (Mathf.Abs(a.x - b.x) < .01f || Mathf.Abs(a.y - b.y) < .01f))
            {
                GUI.color = color;
                GUI.DrawTexture(new Rect(Mathf.Round(Mathf.Min(a.x, b.x)), Mathf.Round(Mathf.Min(a.y, b.y)), Mathf.Abs(b.x-a.x)+width, Mathf.Abs(b.y-a.y)+width), white);
                GUI.color = Color.white;
                return;
            }
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b)));
            GUI.color = color;
            for (int s = 0; s <= steps; s++)
            {
                if (dotted && s % 8 >= 3) continue;
                Vector2 p = Vector2.Lerp(a, b, s / (float)steps);
                GUI.DrawTexture(new Rect(Mathf.Round(p.x), Mathf.Round(p.y), width, width), white);
            }
            GUI.color = Color.white;
        }
        readonly Texture2D[] planetFrameFill = new Texture2D[2], planetFrameStroke = new Texture2D[2];
        GUIStyle planetOrdinal;
        static int PlanetNodeKind(PlanetSkillLayout.Node n)
        {
            if (PlanetSkillLayout.Representative(n)) return 2;
            return PlanetSkillLayout.StageCount(n.stat) == 1 ? 1 : 0;
        }
        string PlanetKindName(PlanetSkillLayout.Node n) => PlanetNodeKind(n) == 2 ? UiText("핵심 능력", "Key ability") : PlanetNodeKind(n) == 1 ? UiText("새 능력", "New ability") : UiText("단계 강화", "Upgrade stage");
        Texture2D PlanetFrame(int kind, bool stroke)
        {
            if (kind == 0) return stroke ? texRing : texDisc;
            int index = kind - 1;
            if (planetFrameFill[index] == null)
            {
                const int size = 64;
                var fill = new Color[size * size]; var border = new Color[size * size];
                for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                {
                    float xx = Mathf.Abs((x + .5f) / size * 2 - 1), yy = Mathf.Abs((y + .5f) / size * 2 - 1);
                    float distance = kind == 2 ? Mathf.Max(yy, xx + yy * .5f) : Mathf.Max(Mathf.Max(xx, yy), (xx + yy) / 1.75f);
                    float alpha = Mathf.Clamp01((1 - distance) * size / 2);
                    fill[y * size + x] = new Color(1, 1, 1, alpha);
                    border[y * size + x] = new Color(1, 1, 1, alpha * (1 - Mathf.Clamp01((.90f - distance) * size / 2)));
                }
                Texture2D Make(Color[] pixels) { var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; texture.SetPixels(pixels); texture.Apply(false, true); return texture; }
                planetFrameFill[index] = Make(fill); planetFrameStroke[index] = Make(border);
            }
            return stroke ? planetFrameStroke[index] : planetFrameFill[index];
        }
        void OnDestroy()
        {
            foreach (var texture in previewCache.Values) if (texture != null) Resources.UnloadAsset(texture);
            if (previewRequest != null)
            {
                var pending = previewRequest;
                if (pending.isDone) { if (pending.asset != null) Resources.UnloadAsset(pending.asset); }
                else pending.completed += _ => { if (pending.asset != null) Resources.UnloadAsset(pending.asset); };
            }
            foreach (var texture in planetFrameFill) if (texture != null) Destroy(texture);
            foreach (var texture in planetFrameStroke) if (texture != null) Destroy(texture);
        }
        // Wide representative satellites and compact modules share the unchanged 42-unit stage pitch.
        // Hit rectangles cover the wings; neighboring module targets remain disjoint.
        void PlanetSatellite(Vector2 p, int kind, string branch, Color outline, float reveal)
        {
            if (planetView.zoom < .8f) return;
            float scale = Mathf.Min(1, planetView.zoom);
            Color Ink(Color color) { color.a *= reveal; return color; }
            Vector2 Point(float x, float y) => p + new Vector2(x, y) * scale;
            void Bar(float x, float y, float w, float h, Color color)
            {
                GUI.color = Ink(color); GUI.DrawTexture(new Rect(p.x + x * scale, p.y + y * scale, w * scale, h * scale), white);
            }
            void Stroke(float x, float y, float xx, float yy, Color color) => PlanetWire(Point(x, y), Point(xx, yy), Ink(color), false);
            Color metal = Color.Lerp(outline, new Color(.25f, .36f, .44f), .35f);
            if (kind == 2)
            {
                // Paired solar wings with a short antenna distinguish the representative satellite.
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side < 0 ? -26 : 17;
                    Bar(x, -12, 9, 24, Color.Lerp(new Color(.06f, .13f, .20f), outline, .20f));
                    Stroke(x, -12, x + 8, -12, metal); Stroke(x, 12, x + 8, 12, metal);
                    Stroke(x, -12, x, 12, metal); Stroke(x + 8, -12, x + 8, 12, metal);
                    // Two broad cells remain readable without a dense solar-panel grid.
                    Stroke(x + 1, 0, x + 7, 0, metal);
                    Stroke(side * 14, 0, side * 18, 0, metal);
                }
                Stroke(0, -16, 0, -23, metal); Bar(-1, -24, 2, 2, outline);
                Stroke(-4, -22, 0, -20, metal); Stroke(0, -20, 4, -22, metal);
            }
            else if (kind == 1)
            {
                if (branch == "claw" || branch == "arm")
                {
                    Bar(-1, -19, 2, 5, metal); Bar(-3, -19, 6, 1, metal);
                }
                else
                {
                    Stroke(0, -15, 0, -19, metal);
                    Stroke(-4, -18, 0, -16, metal); Stroke(0, -16, 4, -18, metal);
                }
                Bar(-17, -3, 2, 6, metal); Bar(15, -3, 2, 6, metal);
            }
            else
            {
                // Small couplings make ordinary upgrades read as modules, with no extra wings.
                Bar(-15, -3, 2, 6, metal); Bar(13, -3, 2, 6, metal);
            }
            GUI.color = Color.white;
        }
        void PlanetNodeIcon(Vector2 p, string id, float iconScale = 1)
        {
            if (id == "c_pow")
            {
                Color ink = GUI.color; float scale = iconScale * Mathf.Min(1, planetView.zoom);
                void Stroke(float x, float y, float xx, float yy) => PlanetWire(p + new Vector2(x, y) * scale, p + new Vector2(xx, yy) * scale, ink, false, 1.5f);
                if (sim.Ship == 0)
                {
                    Stroke(-9, -4, -5, -4); Stroke(-9, -4, -9, 4); Stroke(-9, 4, -5, 4);
                    Stroke(-5, -4, -5, 4); Stroke(-3, 0, 10, 0);
                    Stroke(-1, -4, 7, -4); Stroke(-1, 4, 7, 4);
                }
                else if (sim.Ship == 1)
                {
                    Stroke(-6, 6, 4, -4); Stroke(4, -4, 9, -8); Stroke(9, -8, 5, 1);
                    Stroke(5, 1, -3, 9); Stroke(-6, 6, -3, 9);
                    Stroke(-7, 1, -10, 5); Stroke(1, 7, -3, 11);
                }
                else
                {
                    Stroke(-9, 9, 7, -7); Stroke(-1, -7, 7, -7); Stroke(7, -7, 7, 1);
                    Stroke(-7, 4, -4, 7);
                }
                GUI.color = ink; return;
            }
            // Distinct local glyphs for the branch skills whose atlas cells are empty.
            if (id == "c_spin" || id == "c_first" || id == "z1_lock" || id == "z1_cross" || id == "z1_ruler" || id == "z1_reflect" || id == "z1_slow")
            {
                Color ink = GUI.color;
                void Stroke(float x, float y, float xx, float yy) => PlanetWire(p + new Vector2(x, y), p + new Vector2(xx, yy), ink, false, 1.5f);
                if (id == "z1_ruler")
                {
                    Stroke(-8, -9, -8, 8); Stroke(-8, 8, 9, 8);
                    for (int tick = -4; tick <= 5; tick += 4) { Stroke(-8, tick, -4, tick); Stroke(tick, 8, tick, 4); }
                }
                else if (id == "z1_reflect") { Stroke(-9, 7, 0, -7); Stroke(0, -7, 9, 7); Stroke(-10, -9, 10, -9); Stroke(9, 7, 4, 5); }
                else if (id == "z1_slow") { GUI.color = ink; GUI.DrawTexture(new Rect(p.x - 9, p.y - 9, 18, 18), texRing); Stroke(0, -6, 0, 0); Stroke(0, 0, 5, 3); }
                else if (id == "c_spin")
                {
                    for (int j = -1; j <= 1; j++) { Stroke(-8, j * 6, 5, j * 6); Stroke(2, j * 6 - 3, 6, j * 6); Stroke(6, j * 6, 2, j * 6 + 3); }
                }
                else if (id == "c_first")
                {
                    Stroke(-9, 8, 2, -3); Stroke(-6, 8, 4, -2); Stroke(2, -9, 2, -5); Stroke(7, -6, 4, -3); Stroke(6, -1, 10, -1);
                }
                else
                {
                    Stroke(-10, 0, 10, 0); Stroke(0, -10, 0, 10);
                    if (id == "z1_cross") { Stroke(-7, -7, -3, -7); Stroke(7, 7, 3, 7); Stroke(-7, -7, -7, -3); Stroke(7, 7, 7, 3); }
                    else { GUI.color = ink; GUI.DrawTexture(new Rect(p.x - 6, p.y - 6, 12, 12), texRing); }
                }
                GUI.color = ink; return;
            }
            string key = id;
            for (int hop = 0; hop < 4 && SweepSim.IconAlias.TryGetValue(key, out var alias); hop++) key = alias;
            int cell = Array.IndexOf(SweepSim.IconOrder, key); if (cell >= 46) cell++;
            // The atlas preserves empty cells for removed skills; use a real family icon there.
            if (iconTex == null) iconTex = Resources.Load<Texture2D>("tree_icons");
            bool missing = cell < 0 || iconTex == null || cell >= 8 * (iconTex.height / 96) || cell >= 42 && cell <= 45 || cell >= 99 && cell <= 102;
            if (missing)
            {
                switch (SweepSim.VisBranch(id))
                {
                    case "drone": key = "d_n"; break;
                    case "bh": key = "b_n"; break;
                    case "nova": key = "n_blast"; break;
                    case "eco": key = "e_val"; break;
                    default: key = "c_pow"; break;
                }
                if (id.EndsWith("_weak")) key = "c_rad";
            }
            float iconSize = 26 * iconScale * Mathf.Min(1, planetView.zoom);
            DrawIcon(new Rect(p.x - iconSize / 2, p.y - iconSize / 2, iconSize, iconSize), missing ? key : id);
        }
        void PlanetNavigation(float left, float right)
        {
            planetNavRects.Clear();
            if (planetNavName == null) planetNavName = new GUIStyle(center) { fontSize = 11, richText = false, clipping = TextClipping.Clip, padding = new RectOffset() };
            if (planetNavBadge == null) planetNavBadge = new GUIStyle(center) { fontSize = 10, richText = false, padding = new RectOffset() };
            int count = Mathf.Clamp(sim.ZoneOpen + 1, 1, 12);
            const float gap = 5;
            float width = Mathf.Min(80, (right - left - 12 - gap * (count - 1)) / count);
            float start = (left + right - (width * count + gap * (count - 1))) / 2;
            for (int z = 0; z < count; z++)
            {
                var rect = new Rect(start + z * (width + gap), 48, width, 49);
                planetNavRects[z] = rect;
                bool selected = planetView.focus == z, hovered = rect.Contains(Event.current.mousePosition);
                Color mint = new Color(.50f, .90f, .75f);
                GUI.color = selected ? new Color(.07f, .19f, .20f) : hovered ? new Color(.10f, .16f, .23f) : new Color(.045f, .085f, .13f);
                GUI.DrawTexture(rect, white); GUI.color = Color.white;
                Frame(rect, selected ? mint : hovered ? new Color(.55f, .66f, .75f) : BpTile, 1);
                var art = PlanetArt.Icon(SweepSim.OrbitOrder[z]);
                if (art != null) GUI.DrawTextureWithTexCoords(new Rect(rect.x + 8, rect.y + 5, 25, 25), art.texture, SprUV(art));
                int upgrades = PlanetUpgradeCount(z);
                planetNavBadge.normal.textColor = mint;
                if (upgrades > 0) Lbl(new Rect(rect.xMax - 32, rect.y + 4, 29, 15), "↑ " + upgrades, planetNavBadge);
                else if (PlanetComplete(z)) Lbl(new Rect(rect.xMax - 28, rect.y + 4, 24, 15), "✓", planetNavBadge);
                if ((planetView.seen & (1 << z)) == 0)
                {
                    planetNavBadge.normal.textColor = SweepGame.Amber;
                    Lbl(new Rect(rect.xMax - 33, rect.y + 18, 30, 13), "NEW", planetNavBadge);
                }
                string navName = Loc.En && z == 11 ? "Interstellar" : SweepSim.ZoneName[z];
                planetNavName.fontSize = 11;
                while (planetNavName.fontSize > 8 && planetNavName.CalcSize(new GUIContent(navName)).x > width - 6) planetNavName.fontSize--;
                planetNavName.normal.textColor = selected ? mint : new Color(.78f, .85f, .91f);
                Lbl(new Rect(rect.x + 3, rect.y + 31, width - 6, 16), navName, planetNavName);
                if (Bt(rect, GUIContent.none, GUIStyle.none)) { FocusPlanet(z); OrbitSfx.Play("tick", .3f); }
            }
            GUI.color = Color.white;
        }
        Rect PlanetMapViewport()
        {
            float left = ox + MonBd + 6, right = (monTex != null ? MonRight : ox + 960) - 12;
            if (PlanetChatReserved) left = Mathf.Max(left, DockChatRect.xMax + 12);
            return new Rect(left, 104, right - left, 437);
        }
        void ConstrainFocusedPlanet()
        {
            int zone = planetView.focus;
            if (zone < 0 || zone > sim.ZoneOpen || !PlanetExpanded(zone) || planetCameraMoving) return;
            Vector2 p = PlanetSkillLayout.ConstrainFocus(planetLayout.ZoneBounds(zone), planetArea.size, ref planetView.zoom, new Vector2(planetView.x, planetView.y));
            planetView.x = p.x; planetView.y = p.y;
        }
        void Bay()
        {
            if (sim.S.main < 0) { MainChoice(); return; }
            EnsureGraph(); EnsurePlanetMap();
            UpdatePlanetCamera();
            if (reduceMotion) planetMotion.Set(planetView.opened, Time.unscaledTime, true);
            if (sim.S.treeIntro) sim.S.treeIntro = false;
            if (OpeningOn) return;
            float left = ox + MonBd + 6, right = (monTex != null ? MonRight : ox + 960) - 12;
            Rect previousArea = planetArea;
            planetArea = PlanetMapViewport();
            if (previousArea.width > 0 && previousArea != planetArea)
            {
                planetTipPlaced = false;
                if (planetView.focus >= 0 && !settingsOpen) FocusPlanet(planetView.focus);
            }
            // Keep the chat rail translucent so the stationary cockpit remains visible.
            GUI.color = new Color(BpBg.r, BpBg.g, BpBg.b, .24f);
            GUI.DrawTexture(new Rect(left - 6, 8, right - left + 12, 568), white);
            GUI.color = BpBg;
            GUI.DrawTexture(new Rect(left - 6, 8, right - left + 12, 96), white);
            GUI.DrawTexture(new Rect(planetArea.xMin - 6, 104, right - planetArea.xMin + 12, 437), white);
            GUI.DrawTexture(new Rect(left - 6, 541, right - left + 12, 35), white);
            GUI.color = Color.white;
            var ev = Event.current; Vector2 mouse = ev.mousePosition;

            if (GUI.enabled && planetArea.Contains(mouse))
            {
                if (ev.type == EventType.ScrollWheel)
                {
                    planetCameraMoving = false;
                    float next = Mathf.Clamp(planetView.zoom * Mathf.Pow(1.09f, -ev.delta.y), .4f, 1.5f);
                    var offset = new Vector2(planetView.x, planetView.y);
                    offset = mouse - planetArea.center - (mouse - planetArea.center - offset) * (next / planetView.zoom);
                    planetView.x = offset.x; planetView.y = offset.y; planetView.zoom = next; ConstrainFocusedPlanet(); planetTipPlaced = false; ev.Use(); SavePlanetView();
                }
                if (ev.type == EventType.MouseDown && (ev.button == 0 || ev.button == 1)) { if (planetCameraMoving) { planetCameraMoving = false; SavePlanetView(); } planetDragging = true; planetDragMoved = false; planetDragButton = ev.button; planetDragStart = planetDragLast = mouse; }
            }
            if (ev.type == EventType.MouseDrag && planetDragging)
            {
                if ((mouse - planetDragStart).sqrMagnitude > 36) planetDragMoved = true;
                if (planetDragMoved) { planetView.x += mouse.x - planetDragLast.x; planetView.y += mouse.y - planetDragLast.y; ConstrainFocusedPlanet(); planetDragLast = mouse; planetTipPlaced = false; ev.Use(); }
            }
            if (ev.type == EventType.MouseUp && planetDragging && ev.button == planetDragButton) { planetDragging = false; if (planetDragMoved) { ev.Use(); SavePlanetView(); } }
            // Keep a recoverable bounded camera, but never fit automatically after a purchase/discovery.
            planetView.x = Mathf.Clamp(planetView.x, -900, 900); planetView.y = Mathf.Clamp(planetView.y, -750, 750);
            ConstrainFocusedPlanet();
            planetNodeRects.Clear(); planetStageRects.Clear(); planetHubRects.Clear(); tileScr.Clear();
            foreach (var n in planetLayout.stages) if (PlanetReveal(n.zone) > .001f)
            {
                Vector2 p = PlanetScreen(n.position + PlanetOffset(n.zone)); float hitSize = PlanetSkillLayout.HitSize(n) * Mathf.Min(1, planetView.zoom); var r = new Rect(p.x - hitSize / 2, p.y - hitSize / 2, hitSize, hitSize);
                planetStageRects[n.key] = r;
                if (n.stage == 1 || planetLayout.IsNext(sim, n)) { planetNodeRects[n.stat] = r; tileScr[n.stat] = r; }
            }
            for (int z = 0; z <= sim.ZoneOpen; z++) { Vector2 p = PlanetScreen(planetLayout.planets[z]); planetHubRects[z] = new Rect(p.x - 30, p.y - 30, 60, 60); }
            int hover = -1, hoverZone = -1, hoverStage = -1;
            if (planetArea.Contains(mouse) && !planetDragMoved && !planetCameraMoving && GUI.enabled)
            {
                foreach (var kv in planetStageRects) { var n = planetLayout.byStage[kv.Key]; if (PlanetExpanded(n.zone) && PlanetReveal(n.zone) >= .999f && kv.Value.Contains(mouse)) { hover = n.stat; hoverStage = n.key; break; } }
                foreach (var kv in planetHubRects) if (kv.Value.Contains(mouse)) { hoverZone = kv.Key; hover = hoverStage = -1; break; }
            }
            if (TestTip >= 0 && TestTip < gtiles.Count && planetNodeRects.ContainsKey(gtiles[TestTip].stat)) { hover = gtiles[TestTip].stat; hoverZone = -1; hoverStage = planetLayout.byStat[hover].key; foreach (var n in planetLayout.stages) if (n.stat == hover && planetLayout.IsNext(sim, n)) { hoverStage = n.key; break; } }
            if (hover != planetHover || hoverZone != planetHoverZone || hoverStage != planetHoverStage) { planetHoverStage = hoverStage; planetHover = hover; planetHoverZone = hoverZone; planetHoverAt = Time.unscaledTime; planetTipPlaced = false; }
            planetPath.Clear(); int ancestor = planetSelected;
            for (int guard = 0; ancestor >= 0 && guard < SweepSim.NodeCount; guard++) { planetPath.Add(ancestor); ancestor = sim.ChainParentIndex(ancestor); }
            // Keep the circuit backdrop continuous; only the interactive map is clipped to the safe viewport.
            var backdrop = planetArea;
            var board = TreeArt("board_tile");
            if (board != null)
            {
                board.wrapMode = TextureWrapMode.Repeat;
                float tileSize = 128f * planetView.zoom;
                GUI.color = Color.white;
                GUI.DrawTextureWithTexCoords(backdrop, board,
                    new Rect(-planetView.x / tileSize, (planetView.y - backdrop.height) / tileSize,
                        backdrop.width / tileSize, backdrop.height / tileSize));
                GUI.color = Color.white;
            }
            if (PlanetChatReserved)
            {
                CastBox(new Rect(left, 104, planetArea.xMin - left - 8, 437), new Color(.025f, .04f, .065f, .25f));
                CastBox(new Rect(planetArea.xMin - 6, 104, 1, 437), new Color(.15f, .24f, .31f));

            }
            GUI.BeginGroup(planetArea);
            Vector2 Local(Vector2 p) => PlanetScreen(p) - planetArea.position;
            foreach (var n in planetLayout.stages) if (PlanetReveal(n.zone) > .001f)
            {
                int parent = sim.ChainParentIndex(n.stat);
                bool membership = planetLayout.StageParent(n, parent) == null;
                bool acquired = sim.S.lv[n.stat] >= n.level;
                Color c = acquired ? new Color(.33f, .31f, .25f) : new Color(.15f, .21f, .27f);
                if (membership) c = PlanetRegionColors[n.zone]; c.a = PlanetReveal(n.zone) * (membership ? .25f : 1f);
                bool moduleLink = n.stage > 1 && planetLayout.StageParent(n, parent) != null;
                if (moduleLink) c = acquired ? new Color(.53f, .44f, .28f, PlanetReveal(n.zone)) : new Color(.22f, .30f, .36f, PlanetReveal(n.zone));
                var route = planetLayout.RouteStage(n, parent); Vector2 shift = PlanetOffset(n.zone);
                for (int r = 1; r < route.Length; r++) PlanetWire(Local(route[r - 1] + (membership && r == 1 ? Vector2.zero : shift)), Local(route[r] + shift), c, false, moduleLink ? 2 : 1);
            }
            Vector2 ship = Local(Vector2.zero);
            var hull = CastArt(sim.Ship == 1 ? "ship/hull_missile" : sim.Ship == 2 ? "ship/hull_harpoon" : "ship/hull");
            GUI.color = Color.white; if (hull != null) GUI.DrawTexture(new Rect(ship.x - 38, ship.y - 28, 76, 56), hull, ScaleMode.ScaleToFit);
            foreach (var n in planetLayout.stages) if (PlanetReveal(n.zone) > .001f)
            {
                int i = n.stat; float reveal = PlanetReveal(n.zone); var p = Local(n.position + PlanetOffset(n.zone)); var global = planetStageRects[n.key]; var hit = new Rect(global.position - planetArea.position, global.size);
                var state = sim.State(i); bool owned = sim.S.lv[i] >= n.level, nextStage = planetLayout.IsNext(sim, n), can = nextStage && state == NodeSt.Can && sim.R.over;
                bool poor = nextStage && state == NodeSt.Poor, pointed = hoverStage == n.key;
                int kind = PlanetNodeKind(n);
                bool module = n.stage > 1;
                int frameKind = kind == 2 ? 2 : module || kind > 0 ? 1 : 0;
                float size = (kind == 2 ? 36 : kind == 1 ? 32 : module ? 26 : 30) * Mathf.Min(1, planetView.zoom);
                var r = new Rect(p.x - size / 2, p.y - size / 2, size, size);
                Color Fade(Color col) { col.a *= reveal; return col; }
                Color fill = owned ? new Color(.23f, .19f, .12f) : can ? new Color(.08f, .25f, .23f) : kind == 2 ? new Color(.09f, .14f, .19f) : new Color(.045f, .075f, .105f);
                GUI.color = Fade(pointed ? Color.Lerp(fill, new Color(.28f, .36f, .43f), .3f) : fill); GUI.DrawTexture(r, PlanetFrame(frameKind, false));
                Color outline = can ? new Color(.50f, .90f, .75f) : owned ? new Color(.76f, .63f, .39f) : poor ? new Color(.55f, .64f, .71f) : new Color(.28f, .38f, .47f);
                if (pointed) outline = Color.Lerp(outline, Color.white, .65f);
                GUI.color = Fade(outline); GUI.DrawTexture(r, PlanetFrame(frameKind, true));
                if (can) { var inner = new Rect(r.x + 1.5f, r.y + 1.5f, r.width - 3, r.height - 3); GUI.color = Fade(new Color(.27f, .60f, .50f)); GUI.DrawTexture(inner, PlanetFrame(frameKind, true)); }
                PlanetSatellite(p, kind, SweepSim.Nodes[i].branch, outline, reveal);
                GUI.color = Fade(pointed || can ? new Color(.91f, .97f, 1) : owned ? new Color(.93f, .82f, .60f) : poor ? new Color(.72f, .80f, .86f) : new Color(.42f, .53f, .62f));
                PlanetNodeIcon(p, SweepSim.Nodes[i].id, module ? 22f / 26 : 1); GUI.color = Fade(Color.white);
                float purchaseAge = Time.unscaledTime - planetBoughtAt;
                bool feedback = planetBought == i && sim.S.lv[i] == n.level && planetBoughtFrom < n.level && purchaseAge < .7f;
                if (feedback)
                {
                    float t = Mathf.Clamp01(purchaseAge / .7f);
                    // Local confirmation stays inside the node target; no branching glow or spacing change.
                    float flash = reduceMotion ? .24f : .65f * (1 - t) * (1 - t);
                    GUI.color = Fade(new Color(1f, .84f, .46f, flash)); GUI.DrawTexture(r, PlanetFrame(frameKind, false));
                    float inset = reduceMotion ? 1 : 1 + 2 * t;
                    var rim = new Rect(r.x + inset, r.y + inset, r.width - inset * 2, r.height - inset * 2);
                    GUI.color = Fade(new Color(1f, .87f, .53f, 1 - t)); GUI.DrawTexture(rim, PlanetFrame(frameKind, true));
                    float checkAlpha = Mathf.Clamp01(t * 8) * Mathf.Clamp01((1 - t) * 4);
                    var badge = new Rect(p.x - 8, p.y - 8, 16, 16);
                    GUI.color = Fade(new Color(.09f, .14f, .13f, checkAlpha)); GUI.DrawTexture(badge, texDisc);
                    Color check = Fade(new Color(.70f, 1f, .80f, checkAlpha));
                    PlanetWire(p + new Vector2(-5, 0), p + new Vector2(-1, 4), check, false, 2);
                    PlanetWire(p + new Vector2(-1, 4), p + new Vector2(6, -5), check, false, 2);
                }
                if (planetSelectedStage == n.key || feedback)
                {
                    float selectionSize = (kind == 2 ? 58 : kind == 1 ? 38 : module ? 32 : 36) * Mathf.Min(1, planetView.zoom);
                    Brackets(new Rect(p.x - selectionSize / 2, p.y - selectionSize / 2, selectionSize, selectionSize), Fade(SweepGame.Amber), 5, 1);
                }
                GUI.color = Fade(Color.white);
                // No rank fractions or opaque plates; single-purchase abilities need no ordinal.
                if ((PlanetSkillLayout.StageCount(i) > 1 || owned || can) && planetView.zoom >= .8f)
                {
                    if (planetOrdinal == null) planetOrdinal = new GUIStyle(center) { fontSize = 10, richText = false, padding = new RectOffset(0, 0, 0, 0) };
                    planetOrdinal.normal.textColor = owned ? new Color(.88f, .76f, .52f) : can ? new Color(.61f, .95f, .80f) : new Color(.47f, .58f, .67f);
                    Lbl(new Rect(p.x - 12, p.y + size / 2 - 4, 24, 16), owned ? "✓" : can ? "+" : n.stage.ToString(), planetOrdinal);
                }
                bool eligibleClick = PlanetExpanded(n.zone) && reveal >= .999f && planetArea.Contains(mouse) && !planetDragMoved;
                if (eligibleClick && Bt(hit, GUIContent.none, GUIStyle.none)) { planetSelected = i; planetSelectedStage = n.key; if (can) PlanetStagePurchase(n.key); else OrbitSfx.Play("tick", .3f); }
                if (eligibleClick && GUI.enabled && ev.type == EventType.MouseUp && ev.button == 1 && hit.Contains(ev.mousePosition) && sim.ForkOf(i) >= 0) { OpenForkComparison(sim.ForkOf(i)); planetForkPurchase = -1; ev.Use(); }
                GUI.color = Color.white;
            }
            for (int z = 0; z <= sim.ZoneOpen; z++)
            {
                Vector2 p = Local(planetLayout.planets[z]); var r = new Rect(p.x - 24, p.y - 24, 48, 48);
                var art = PlanetArt.Icon(SweepSim.OrbitOrder[z]); GUI.color = Color.white;
                if (art != null) GUI.DrawTextureWithTexCoords(r, art.texture, SprUV(art));
                if (PlanetExpanded(z)) { GUI.color = new Color(.63f, .68f, .59f); GUI.DrawTexture(new Rect(r.x - 3, r.y - 3, 54, 54), texRing); GUI.color = Color.white; }
                float nameY = p.y + 29;
                if (planetView.zoom < .8f && PlanetReveal(z) > .001f)
                {
                    float edge = p.y;
                    foreach (var node in planetLayout.stages) if (node.zone == z)
                    {
                        float sy = Local(node.position + PlanetOffset(z)).y;
                        edge = planetLayout.planets[z].y < 0 ? Mathf.Min(edge, sy) : Mathf.Max(edge, sy);
                    }
                    nameY = Mathf.Clamp(edge + (planetLayout.planets[z].y < 0 ? -26 : 10), 2, planetArea.height - 21);
                }
                Lbl(new Rect(p.x - 65, nameY, 130, 19), "<size=11>" + SweepSim.ZoneName[z] + "</size>", center);
                int count = PlanetUpgradeCount(z); string badge = count > 0 ? "↑ " + count : PlanetComplete(z) ? "✓" : "";
                if (badge.Length > 0 && (planetView.zoom >= .8f || !PlanetExpanded(z))) { var br = new Rect(p.x + 15, p.y - 29, 35, 18); GUI.color = BpStrip; GUI.DrawTexture(br, white); GUI.color = Color.white; Lbl(br, "<size=11><color=#9bd2b3>" + badge + "</color></size>", center); }
                if ((planetView.seen & (1 << z)) == 0) Lbl(new Rect(p.x - 50, p.y + 46, 100, 16), UiText("<size=10>새로 발견</size>", "<size=10>New</size>"), center);
                var hit = new Rect(p.x - 30, p.y - 30, 60, 60);
                if (planetArea.Contains(mouse) && !planetDragMoved && Bt(hit, GUIContent.none, GUIStyle.none)) { ExpandPlanet(z, true); planetView.focus = z; if (PlanetExpanded(z)) KeepPlanetVisible(z); SavePlanetView(); }
            }
            ShipAbilityPreview(ship);
            ShipAutoControl(ship);
            GUI.EndGroup(); GUI.color = Color.white;
            PlanetNavigation(left, right);
            // Header and navigation are outside the map's clip; no persistent detail panel.
            Lbl(new Rect(left + 4, 13, 250, 30), UiText("<size=14>함선 강화</size>  ", "<size=14>UPGRADES</size>  ") + "<size=18><color=#ffdf95>" + KNum.Fmt(sim.S.cash) + "</color></size>", label);
            if (BpBtn(new Rect(right - 474, 12, 122, 28), UiText("우주선 · AUTO", "Ship · AUTO"))) { planetView.focus = -1; MovePlanetCamera(Vector2.zero, 1.1f); }
            if (BpBtn(new Rect(right - 346, 12, 100, 28), UiText("전체 지도", "Overview"))) { planetView.focus = -1; MovePlanetCamera(Vector2.zero, .4f); }
            if (BpBtn(new Rect(right - 240, 12, 100, 28), UiText("현재 행성", "Current"))) FocusPlanet(sim.ZoneOpen);
            if (BpBtn(new Rect(right - 134, 12, 130, 28), UiText("닫기 · Esc", "Close · Esc"))) GoFlow(2);
            Lbl(new Rect(left + 4, 550, right - left, 22), UiText("상단 행성: 바로 이동   스킬: 강화   휠: 확대   전체 지도: 자유 이동", "Top planets: jump   Skill: upgrade   Wheel: zoom   Overview: free pan"), small);
            if (GUI.enabled && !ModalUp && !planetCameraMoving && Time.unscaledTime - planetHoverAt >= .2f)
            {
                if (planetHover >= 0 && planetStageRects.TryGetValue(planetHoverStage, out var cr)) PlanetTooltip(planetHover, -1, cr);
                else if (planetHoverZone >= 0 && planetHubRects.TryGetValue(planetHoverZone, out var hr)) PlanetTooltip(-1, planetHoverZone, hr);
            }
            if (ev.type == EventType.Repaint && !planetDragging) planetDragMoved = false;
        }
        void PlanetTooltip(int i, int zone, Rect target)
        {
            if (planetBody == null) planetBody = new GUIStyle(label) { fontSize = 14, wordWrap = true, richText = true };
            if (planetSmall == null) planetSmall = new GUIStyle(label) { fontSize = 13, wordWrap = true, richText = true };
            planetBody.normal.textColor = new Color(.88f, .92f, .97f);
            planetSmall.normal.textColor = new Color(.83f, .89f, .95f);
            int descriptionLevel = i >= 0 && planetLayout.byStage.TryGetValue(planetHoverStage, out var descriptionStage) ? descriptionStage.level : 1;
            string description = i >= 0 ? sim.SkillStageDescription(i, descriptionLevel) : "";
            float w = 340, h = 116, column = (w - 40) / 2;
            if (!planetTipPlaced)
            {
                if (i >= 0)
                {
                    var titleStyle = new GUIStyle(planetBody) { fontSize = 18 };
                    planetTipTitleHeight = Mathf.Max(26, titleStyle.CalcHeight(new GUIContent(sim.NodeName(i)), w - 28));
                    planetTipDescriptionHeight = Mathf.Max(20, planetBody.CalcHeight(new GUIContent(description), w - 28));
                    planetTipValueHeight = 20;
                    // Reserve against every level so repeat purchases never resize/reposition the tip.
                    for (int level = 0; level <= SweepSim.Nodes[i].max; level++)
                        planetTipValueHeight = Mathf.Max(planetTipValueHeight, planetSmall.CalcHeight(new GUIContent(Val(SweepSim.Nodes[i].id, level)), column));
                    h = 28 + planetTipTitleHeight + 24 + planetTipDescriptionHeight + 12 + 20 + planetTipValueHeight + 12 + 42 + (sim.ForkOf(i) >= 0 ? 36 : 0);
                    planetPreviewHeight = PreviewKey(i) == null ? 0 : Mathf.Clamp(planetArea.height - 8 - h, 0, 158);
                    h = Mathf.Min(h + planetPreviewHeight, planetArea.height - 8);
                }
                planetTipRect = TipSpot(target, w, h, planetArea, i); planetTipPlaced = true;
            }
            var r = planetTipRect;
            GUI.color = new Color(.027f, .045f, .068f, 1); GUI.DrawTexture(r, white); GUI.color = Color.white; Frame(r, BpTile, 1);
            float x = r.x + 14, y = r.y + 14, tw = r.width - 28;
            PlanetSkillLayout.Node stage = null;
            if (i >= 0) planetLayout.byStage.TryGetValue(planetHoverStage, out stage);
            string name = i < 0 ? SweepSim.ZoneName[zone] : sim.NodeName(i) + (stage == null ? "" : " · " + stage.stage);
            float titleHeight = i < 0 ? 26 : planetTipTitleHeight;
            Lbl(new Rect(x, y, tw, titleHeight), "<color=#ffdf95>" + name + "</color>", new GUIStyle(planetBody) { fontSize = 18 }); y += titleHeight + 6;
            if (i < 0) { Lbl(new Rect(x, y, tw, 60), PlanetSummary(zone), planetBody); return; }
            if (stage != null) { Lbl(new Rect(x, y, tw, 24), "<color=#9baebe>" + PlanetKindName(stage) + "</color>", planetSmall); y += 24; }
            Lbl(new Rect(x, y, tw, planetTipDescriptionHeight), description, planetBody); y += planetTipDescriptionHeight + 6;
            GUI.color = BpTile; GUI.DrawTexture(new Rect(x, y, tw, 1), white); GUI.color = Color.white; y += 6;
            if (planetPreviewHeight > 20) { DrawSkillPreview(i, new Rect(x, y, tw, planetPreviewHeight - 6)); y += planetPreviewHeight; }
            int lv = stage == null ? sim.S.lv[i] : stage.from, next = stage == null ? sim.PurchaseLevel(i) : stage.level;
            bool acquired = sim.S.lv[i] >= next, available = stage == null || planetLayout.IsNext(sim, stage);
            Lbl(new Rect(x, y, column, 20), UiText("이 단계 전", "Before this stage"), planetSmall);
            Lbl(new Rect(x + column + 12, y, column, 20), UiText("이 단계 효과", "After this stage"), planetSmall); y += 20;
            Lbl(new Rect(x, y, column, planetTipValueHeight), Val(SweepSim.Nodes[i].id, lv), planetSmall);
            Lbl(new Rect(x + column + 12, y, column, planetTipValueHeight), "<color=#b4e8ca>" + Val(SweepSim.Nodes[i].id, next) + "</color>", planetSmall); y += planetTipValueHeight + 6;
            GUI.color = BpTile; GUI.DrawTexture(new Rect(x, y, tw, 1), white); GUI.color = Color.white; y += 6;
            string reason = acquired ? UiText("획득 완료", "Acquired") : available ? PlanetSkillReason(i) : UiText("앞 단계 먼저 획득 · 가격 ", "Acquire the previous stage first · Cost ") + KNum.Fmt(sim.StageCost(i, lv, next));
            if (!acquired && !available && stage != null && stage.stage > 1)
            {
                var previous = planetLayout.byStage[stage.key - 1];
                if (previous.zone != stage.zone) reason = SweepSim.ZoneName[previous.zone] + " · " + previous.stage + UiText("단계 먼저 획득", " stage required first") + "\n" + UiText("가격 ", "Cost ") + KNum.Fmt(sim.StageCost(i, lv, next));
            }
            string statusColor = acquired || available && sim.State(i) == NodeSt.Can ? "b4e8ca" : available && sim.State(i) == NodeSt.Poor ? "ffb4a8" : "d5dfe9";
            Lbl(new Rect(x, y, tw, 42), "<color=#" + statusColor + ">" + reason + "</color>", planetSmall); y += 42;
            int fork = sim.ForkOf(i);
            if (fork >= 0) Lbl(new Rect(x, y, tw, 36), sim.ForkChosen(fork) < 0 ? UiText("첫 구매 전 양쪽 비교·확인\n우클릭: 갈림길 비교", "Compare before choosing\nRight-click: compare branches") : UiText("우클릭: 갈림길 비교", "Right-click: compare branches"), planetSmall);
        }
    }
}
