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
        int planetHoverStage = -1;
        readonly Dictionary<int, Rect> planetStageRects = new Dictionary<int, Rect>();
        float planetHoverAt;
        Rect planetArea, planetTipRect;
        bool planetTipPlaced;
        int planetForkPurchase = -1;
        GUIStyle planetBody, planetSmall;
        public bool PlanetMapActive => flow == 3 && !lobby && !settingsOpen && !ModalUp;
        readonly Dictionary<int, Rect> planetNodeRects = new Dictionary<int, Rect>();
        readonly PlanetTreeMotion planetMotion = new PlanetTreeMotion();
        int planetBought = -1, planetBoughtFrom;
        float planetBoughtAt;
        bool planetCameraMoving;
        Vector2 planetCameraFrom, planetCameraTo;
        float planetZoomFrom, planetZoomTo, planetCameraAt, planetCameraDuration;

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
        public int PlanetUpgradeCount(int zone)
        {
            EnsurePlanetMap(); if (zone < 0 || zone > sim.ZoneOpen) return 0;
            int count = 0; foreach (var n in planetLayout.stages) if (n.zone == zone && planetLayout.IsNext(sim, n) && sim.State(n.stat) == NodeSt.Can && sim.R.over) count++;
            return count;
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
        void OnDestroy()
        {
            fireworks?.Release();
            if (standbyRim) Destroy(standbyRim);
            foreach (var edge in chainEdges) if (edge) Destroy(edge);
            foreach(var glyph in skillGlyphs.Values)if(glyph)Destroy(glyph);
            skillGlyphs.Clear();
            if (deckOptics) Destroy(deckOptics);
            if (bridgeGleam) Destroy(bridgeGleam);
            if (autoLetters) Destroy(autoLetters);
            foreach (var texture in previewCache.Values) if (texture != null) Resources.UnloadAsset(texture);
            if (previewRequest != null)
            {
                var pending = previewRequest;
                if (pending.isDone) { if (pending.asset != null) Resources.UnloadAsset(pending.asset); }
                else pending.completed += _ => { if (pending.asset != null) Resources.UnloadAsset(pending.asset); };
            }
        }
        // Alpha extents of the 96px tree_icons cells; transparent padding is not icon geometry.
        static readonly float[] RouteAtlasRadius = {
            0.319793f,0.370122f,0.325177f,0.347127f,0.357293f,0.342723f,0.368358f,0.307336f,0.471462f,0.338902f,0.318092f,0.377954f,
            0.272531f,0.388711f,0.386471f,0.379673f,0.368358f,0.413070f,0.427274f,0.325177f,0.355771f,0.375939f,0.427274f,0.471462f,
            0.346188f,0.362120f,0.352093f,0.394804f,0.394804f,0.494380f,0.389547f,0.411755f,0.325177f,0.337940f,0.362120f,0.427274f,
            0.326176f,0.427274f,0.536484f,0.406183f,0.506094f,0.383653f,0.710000f,0.710000f,0.710000f,0.710000f,0.552427f,0.575703f,
            0.619814f,0.692415f,0.461460f,0.563704f,0.527304f,0.380244f,0.453394f,0.460989f,0.380244f,0.523794f,0.413070f,0.459575f,
            0.540915f,0.567350f,0.478997f,0.459575f,0.552624f,0.482383f,0.451476f,0.594800f,0.380244f,0.486861f,0.497007f,0.584866f,
            0.484403f,0.380244f,0.584866f,0.484403f,0.446643f,0.584866f,0.484403f,0.429048f,0.584866f,0.484403f,0.494380f,0.584866f,
            0.484403f,0.453155f,0.584866f,0.484403f,0.412282f,0.612948f,0.420877f,0.444939f,0.519843f,0.536484f,0.374203f,0.374203f,
            0.374203f,0.374203f,0.374203f,0.710000f,0.710000f,0.710000f,0.710000f,0.605109f,0.590957f,0.590957f,0.590957f,0.590957f,
            0.590957f,0.590957f,0.590957f,0.338902f,0.362120f,0.363615f,0.386471f,0.599524f,0.599524f,0.599524f,0.599524f,0.599524f,
            0.599524f,0.599524f,0.599524f,0.617709f,0.617709f,0.617709f,0.617709f,0.617709f,0.617709f,0.617709f,0.617709f,0.375939f,
            0.363615f,0.362120f,0.340499f,0.542717f,0.461460f,0.444939f,0.458866f,0.484627f,0.434826f,0.557316f,0.480806f,0.540915f,
            0.496133f,0.421907f,0.471232f,0.457207f,0.512908f,0.498098f,0.538502f,0.549078f,
        };
        void PlanetNodeIcon(Vector2 p, string id, float iconScale = 1, float maxRadius = 0)
        {
            var glyph=GlyphForSkill(id);
            if(glyph)
            {
                float side=22*iconScale;
                if(maxRadius>0)side=Mathf.Min(side,2*maxRadius);
                GUI.DrawTexture(new Rect(p.x-side*.5f,p.y-side*.5f,side,side),glyph);
                return;
            }
            if (id == "b_binary" || id == "b_white")
            {
                float unit = Mathf.Min(iconScale, maxRadius > 0 ? maxRadius/11f : iconScale);
                void Line(float x, float y, float a, float b) => PlanetWire(p+new Vector2(x,y)*unit,p+new Vector2(a,b)*unit,GUI.color,false,Mathf.Max(1,1.65f*unit));
                void Halo(float x,float y,float r)
                {
                    for(int i=0;i<8;i++)
                    {
                        float a=i*Mathf.PI/4, b=a+Mathf.PI/4;
                        Line(x+r*Mathf.Cos(a),y+r*Mathf.Sin(a),x+r*Mathf.Cos(b),y+r*Mathf.Sin(b));
                    }
                }
                if(id=="b_binary")
                {
                    Halo(-5,3,3.4f); Halo(5,-3,3.4f);
                    Line(-8,-2,-3,-7); Line(-3,-7,1,-7);
                    Line(8,2,3,7); Line(3,7,-1,7);
                }
                else
                {
                    Halo(0,0,4); Line(-2,0,2,0);
                    for(int i=0;i<6;i++)
                    {
                        float a=i*Mathf.PI/3, dx=Mathf.Cos(a),dy=Mathf.Sin(a);
                        Line(dx*6,dy*6,dx*9+dy*3,dy*9-dx*3);
                    }
                }
                return;
            }
            if (id == "n_hyper" || id == "n_sun")
            {
                float unit = Mathf.Min(iconScale, maxRadius > 0 ? maxRadius/11f : iconScale);
                var ink = GUI.color;
                Vector2 Ray(int i,float r) => p + new Vector2(Mathf.Cos(i*Mathf.PI/4), Mathf.Sin(i*Mathf.PI/4))*r*unit;
                for (int i=0; i<8; i++)
                {
                    bool hyper = id == "n_hyper";
                    float core = hyper ? 3 : 5.4f;
                    PlanetWire(Ray(i,core),Ray(i+1,core),ink,false,Mathf.Max(1,1.6f*unit));
                    PlanetWire(Ray(i,hyper?3:7.5f),Ray(i,hyper && i%2==1?6:10),ink,false,Mathf.Max(1,1.9f*unit));
                }
                return;
            }
            if (id == "auto_pilot" || id == "auto_cluster" || id == "auto_volley" || id == "auto_hazard" || id == "auto_boss")
            {
                float unit = Mathf.Min(iconScale, maxRadius > 0 ? maxRadius/10f : iconScale);
                Color tint = GUI.color;
                void Line(int x,int y,int a,int b) => PlanetWire(p+new Vector2(x,y)*unit,p+new Vector2(a,b)*unit,tint,false,Mathf.Max(1,unit*1.8f));
                void Diamond(int x,int y,int r)
                {
                    Line(x-r,y,x,y-r); Line(x,y-r,x+r,y);
                    Line(x+r,y,x,y+r); Line(x,y+r,x-r,y);
                }
                switch(id)
                {
                    case "auto_pilot":
                        Line(-7,7,0,-7);Line(0,-7,7,7);Line(-4,2,4,2); break;
                    case "auto_cluster":
                        Diamond(0,-4,3);Diamond(-5,4,3);Diamond(5,4,3);break;
                    case "auto_volley":
                        for(int x=-5;x<=5;x+=5){int y=x==0?-8:-4;Line(x,6,x,y);Line(x,y,x-2,y+3);Line(x,y,x+2,y+3);}break;
                    case "auto_hazard":
                        Line(-7,-6,7,-6);Line(-7,6,7,6);Line(-7,-6,-7,6);Line(7,-6,7,6);Diamond(0,0,3);Line(-7,0,-3,0);Line(3,0,7,0);break;
                    case "auto_boss":
                        Diamond(0,0,7); Diamond(0,0,2); Line(-8,-7,-5,-4);Line(8,-7,5,-4);break;
                }
                return;
            }
            if (id == "w_chain" || id == "w_chain_u" || id == "w_chain_a")
            {
                float unit = Mathf.Min(iconScale, maxRadius > 0 ? maxRadius/11f : iconScale);
                Color color = GUI.color;
                void Stroke(int x,int y,int u,int v) => PlanetWire(p+new Vector2(x,y)*unit,p+new Vector2(u,v)*unit,color,false,Mathf.Max(1,unit*1.7f));
                // The broken rim leaves the lightning silhouette legible at minimum zoom.
                Stroke(2,-7,-3,1); Stroke(-3,1,3,0); Stroke(3,0,-2,7);
                Stroke(-4,-7,-8,-3); Stroke(-8,-3,-8,3); Stroke(-8,3,-5,6);
                Stroke(4,7,8,3); Stroke(8,3,8,-3); Stroke(8,-3,5,-6);
                if (id=="w_chain_u") { Stroke(7,-7,11,-7); Stroke(9,-9,9,-5); }
                if (id=="w_chain_a") { Stroke(-6,-8,0,-11); Stroke(0,-11,6,-8); Stroke(-6,8,0,11); Stroke(0,11,6,8); }
                return;
            }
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
                float glyphScale=iconScale*Mathf.Min(1,planetView.zoom);
                if(maxRadius>0)glyphScale=Mathf.Min(glyphScale,maxRadius/14f);
                // Transform points, not GUI.matrix: a matrix inside BeginGroup shifts clipped glyphs.
                void Stroke(float x, float y, float xx, float yy) => PlanetWire(p + new Vector2(x, y)*glyphScale, p + new Vector2(xx, yy)*glyphScale, ink, false, Mathf.Max(1,1.5f*glyphScale));
                void Ring(float radius) { GUI.color=ink;float r=radius*glyphScale;GUI.DrawTexture(new Rect(p.x-r,p.y-r,r*2,r*2),texRing); }
                if (id == "z1_ruler")
                {
                    Stroke(-8, -9, -8, 8); Stroke(-8, 8, 9, 8);
                    for (int tick = -4; tick <= 5; tick += 4) { Stroke(-8, tick, -4, tick); Stroke(tick, 8, tick, 4); }
                }
                else if (id == "z1_reflect") { Stroke(-9, 7, 0, -7); Stroke(0, -7, 9, 7); Stroke(-10, -9, 10, -9); Stroke(9, 7, 4, 5); }
                else if (id == "z1_slow") { Ring(9); Stroke(0, -6, 0, 0); Stroke(0, 0, 5, 3); }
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
                    else { Ring(6); }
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
            if(maxRadius>0)
            {
                int measuredCell=missing?Array.IndexOf(SweepSim.IconOrder,key):cell;
                if(missing&&measuredCell>=46)measuredCell++;
                float extent=key=="b_n"?.5f:measuredCell>=0&&measuredCell<RouteAtlasRadius.Length?RouteAtlasRadius[measuredCell]:.71f;
                iconSize=Mathf.Min(iconSize,maxRadius/Mathf.Max(.01f,extent));
            }
            DrawIcon(new Rect(p.x - iconSize / 2, p.y - iconSize / 2, iconSize, iconSize), missing ? key : id);
        }
        Rect PlanetMapViewport()
        {
            float left = ox + MonBd + 6, right = (monTex != null ? MonRight : ox + 960) - 12;
            if (PlanetChatReserved) left = Mathf.Max(left, DockChatRect.xMax + 12);
            return new Rect(left, 104, right - left, 437);
        }
        void Bay() { RouteBay(); }
    }
}
