using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 11-20 장비 화면 (사장님 승인 시안 gear-mock.html · 「디자인만 손보면」) — 정비고 스킬 창에서 「장비」로 들어온다
    //    맨 위 돈 + 일곱 탭 (주포 · 보조 무기 · 부품 다섯) · 왼쪽 위 끼는 칸 · 아래 보관함 격자 · 오른쪽 카드 (낀 것과 비교 ▲▼) · 끼기 · 분해 · 잠금
    //    끌어다 놓기 (칸에 놓으면 끼기 · 보관함에 놓으면 빼기) · 새것 점 · 더 셈 ▲ · 정렬 단추 하나 · 튜토리얼 없음
    //    강화 · 돌파 · 재련 · 합성 = SweepHudGearForge.cs · 보급 상자 · 카드 깔기 · 얻는 순간 = SweepHudGacha.cs
    public partial class SweepHud
    {
        public bool gearOpen;
        int gearMode, gearTab, gearSel, gearSort; bool gearMulti, gearCarry = true;                 // 0 보관함 · 1 강화 · 2 재련 · 3 합성 · 4 보급 상자 · 6 보관함 가득
        readonly HashSet<int> gearMarks = new HashSet<int>();
        readonly float[] gearScroll = new float[8];
        int gDownId, gDragId; Vector2 gDownPos; bool gDownSlot;
        readonly Rect[] gSlotR = new Rect[9]; Rect gGridR, gFuseDropR;
        readonly List<GearItem> gList = new List<GearItem>();
        readonly List<Rect> gLineR = new List<Rect>();
        readonly List<(string t, Vector2 p, float t0)> gFly = new List<(string, Vector2, float)>();
        string gToast; float gToastT = -9;
        const float GX = 14, GW = 932;
        const int GTitleSize = 17, GBodySize = 14, GSmallSize = 12;
        const float GGridGap = 10;
        const float GListTile = 98, GWorkTile = 110, GCompactTile = 88;
        const string GDim = "c5cede";
        bool GearWorkshop => sim.GearWorkshopOpen;

        // ───────────────────────── 그림
        static readonly string[] GIcoMain = { "gun_harpoon", "gun_tesla", "gun_missile", "gun_frost", "gun_clus", "gun_laser" };
        static readonly string[] GIcoSub = { "sub_orb", "sub_whip", "sub_vac", "sub_mine", "sub_holo", "sub_mag", "sub_rail" };
        static readonly Dictionary<string, Texture2D> gTex = new Dictionary<string, Texture2D>();
        static readonly int[] gPartIco = { -2, -2, -2, -2, -2 };
        static Texture2D GTex(string n)
        {
            if (gTex.TryGetValue(n, out var t)) return t;
            t = Resources.Load<Texture2D>("gear/" + n); if (t != null) t.filterMode = FilterMode.Point;
            gTex[n] = t; return t;
        }
        string GTileName(GearItem it, float width, string hex = "b5bfcc", bool bold = false)
        {
            string name = GName(it);
            string Mark(string value) => bold ? "<b>" + Col(hex, value) + "</b>" : Col(hex, value);
            string shown = Fit(Mark(name), bold ? 14 : 11, width, skC, 8);
            if (skC.CalcSize(new GUIContent(shown)).x <= width) return shown;
            for (int n = name.Length - 1; n >= 0; n--)
            {
                shown = "<size=8>" + Mark(name.Substring(0, n).TrimEnd() + "…") + "</size>";
                if (skC.CalcSize(new GUIContent(shown)).x <= width) return shown;
            }
            return "<size=8>" + Mark("…") + "</size>";
        }
        string GFitPlain(string value, string hex, int size, float width, GUIStyle style, int min = 9, bool bold = false)
        {
            string Mark(string text) => bold ? "<b>" + Col(hex, text) + "</b>" : Col(hex, text);
            string shown = Fit(Mark(value), size, width, style, min);
            if (style.CalcSize(new GUIContent(shown)).x <= width) return shown;
            while (value.Length > 0)
            {
                value = value.Substring(0, value.Length - 1);
                shown = "<size=" + min + ">" + Mark(value + "…") + "</size>";
                if (style.CalcSize(new GUIContent(shown)).x <= width) return shown;
            }
            return "";
        }
        string GTileNameTwo(GearItem it, float width)
        {
            string name = GName(it);
            if (skC.CalcSize(new GUIContent("<size=11>" + name + "</size>")).x <= width) return GTileName(it, width);
            for (int cut = name.LastIndexOf(' '); cut > 0; cut = name.LastIndexOf(' ', cut - 1))
            {
                string first = name.Substring(0, cut).TrimEnd(), rest = name.Substring(cut + 1).TrimStart();
                if (skC.CalcSize(new GUIContent("<size=10>" + first + "</size>")).x <= width && skC.CalcSize(new GUIContent("<size=10>" + rest + "</size>")).x <= width)
                    return "<size=10>" + Col("d2dbe8", first + "\n" + rest) + "</size>";
            }
            return GTileName(it, width);
        }
        static readonly int[,] GFrameBox = { { 8, 5, 80, 115 }, { 2, 2, 92, 124 }, { 0, 2, 96, 125 }, { 2, 2, 92, 124 } };   // 테두리 그림의 실제 칸 (frame_0 만 안쪽으로 작다 · 같은 크기로 보이게 잘라 그림)
        static readonly int[,] GBackBox = { { 0, 0, 96, 128 }, { 6, 3, 84, 122 }, { 6, 4, 84, 121 }, { 7, 4, 82, 121 } };
        static void GCrop(Rect r, Texture2D t, int[,] box, int i)
        {
            if (t == null) return;
            float tw = t.width, th = t.height, x = box[i, 0], y = box[i, 1], w = box[i, 2], h = box[i, 3];
            GUI.DrawTextureWithTexCoords(r, t, new Rect(x / tw, (th - y - h) / th, w / tw, h / th));
        }
        Texture2D GIcon(GearItem it)
        {
            if (it == null) return null;
            if (it.kind < SweepSim.GearSubFirst) return GTex(GIcoMain[Mathf.Clamp(it.kind, 0, 5)]);
            if (it.kind < SweepSim.GearPartFirst) return GTex(GIcoSub[Mathf.Clamp(it.kind - SweepSim.GearSubFirst, 0, 6)]);
            int slot = Mathf.Clamp(it.kind - SweepSim.GearPartFirst, 0, 4), t = it.template;
            if (t < 0 || t >= Parts.Defs.Length)
            {
                if (gPartIco[slot] == -2) { gPartIco[slot] = -1; for (int i = 0; i < Parts.Defs.Length; i++) if (Parts.Defs[i].slot == slot && !Parts.Retired(i)) { gPartIco[slot] = i; break; } }
                t = gPartIco[slot];
            }
            return t >= 0 ? ItemTex(t) : null;
        }
        void GIconAt(Rect r, GearItem it, float a = 1)
        {
            var t = GIcon(it); if (t == null) return;
            float s = Mathf.Min(r.width, r.height); var c = GUI.color; GUI.color = new Color(1, 1, 1, a * c.a);
            GUI.DrawTexture(new Rect(r.center.x - s / 2, r.center.y - s / 2, s, s), t, ScaleMode.ScaleToFit); GUI.color = c;
        }

        // ───────────────────────── 이름 · 숫자
        static string RarHex(int r) => Hex(RarCol[Mathf.Clamp(r, 0, 3)]);
        static string GRar(int r) => Parts.RarName[Mathf.Clamp(r, 0, 3)];
        static string GName(GearItem it)
        {
            if (it == null) return "";
            if (it.kind >= SweepSim.GearPartFirst) return it.template >= 0 && it.template < Parts.Defs.Length ? Parts.Defs[it.template].name : Parts.SlotName[Mathf.Clamp(it.kind - SweepSim.GearPartFirst, 0, 4)];
            return SweepSim.GearName(it.kind);
        }
        static string GType(int kind) => kind < SweepSim.GearSubFirst ? Loc.T("주포") : kind < SweepSim.GearPartFirst ? Loc.T("보조 무기") : Parts.SlotName[Mathf.Clamp(kind - SweepSim.GearPartFirst, 0, 4)];
        static string GTabName(int t) => t == 0 ? Loc.T("주포") : t == 1 ? Loc.T("보조 무기") : Parts.SlotName[t - 2];
        static string GPlanet(GearItem it) => SweepSim.ZoneName[Mathf.Clamp(it.level - 1, 0, SweepSim.ZoneName.Length - 1)];
        static bool GIsWeapon(GearItem it) => it.kind < SweepSim.GearPartFirst;
        static bool GInTab(GearItem it, int t) => t == 0 ? it.kind < SweepSim.GearSubFirst : t == 1 ? it.kind >= SweepSim.GearSubFirst && it.kind < SweepSim.GearPartFirst : it.kind == SweepSim.GearPartFirst + t - 2;
        static int GTabOf(GearItem it) => it.kind < SweepSim.GearSubFirst ? 0 : it.kind < SweepSim.GearPartFirst ? 1 : 2 + it.kind - SweepSim.GearPartFirst;
        static readonly string[] GPartKey = { "dmg", "rad", "fuel", "val", "wproc" };
        static readonly double[] GPartK = { 0.06, 0.05, 1.5, 0.06, 0.04 };
        double GPowV(GearItem it) => it == null ? 0 : GIsWeapon(it) ? System.Math.Round(sim.GearBase(it) * 100) : GPartK[it.kind - SweepSim.GearPartFirst] * sim.GearBase(it);
        string GPowLabel(GearItem it) => GIsWeapon(it) ? Loc.T("위력") : SweepSim.GearLineName(it.kind, GPartKey[it.kind - SweepSim.GearPartFirst]);
        string GPowNum(GearItem it) => GIsWeapon(it) ? GPowV(it).ToString("0") : GValText(it.kind, GPartKey[it.kind - SweepSim.GearPartFirst], GPowV(it));
        static string GValText(int kind, string key, double v)   // 「+12%」 「+1」 「+3초」 (이름 뺀 값)
        {
            string full = SweepSim.GearLineText(kind, new GearLine { key = key, value = v }), nm = SweepSim.GearLineName(kind, key);
            return full.StartsWith(nm) ? full.Substring(nm.Length).Trim() : full;
        }
        /// <summary>차이 글 「▲ +3%」 「▼ 2」 — 반올림해 0 이면 null</summary>
        static string GDelta(int kind, string key, double dv)
        {
            string t = GValText(kind, key, System.Math.Abs(dv)); string z = GValText(kind, key, 0);
            if (t == z || System.Math.Abs(dv) < 1e-9) return null;
            return dv > 0 ? Col(UpHex.TrimStart('#'), "▲ " + t) : Col(DownHex.TrimStart('#'), "▼ " + t.TrimStart('+'));
        }
        string GPowDelta(GearItem it, GearItem cmp)
        {
            if (cmp == null) return null;
            if (GIsWeapon(it))
            {
                if (it.kind >= SweepSim.GearSubFirst && it.kind != cmp.kind) return null;
                double d = it.kind < SweepSim.GearSubFirst ? sim.GearUpgradeOver(it) : GPowV(it) - GPowV(cmp);
                if (System.Math.Abs(d) < 0.5) return Col(GDim, Loc.T("같음"));
                return d > 0 ? Col(UpHex.TrimStart('#'), "▲ +" + d.ToString("0")) : Col(DownHex.TrimStart('#'), "▼ " + (-d).ToString("0"));
            }
            return GDelta(it.kind, GPartKey[it.kind - SweepSim.GearPartFirst], GPowV(it) - GPowV(cmp)) ?? Col(GDim, Loc.T("같음"));
        }
        static readonly string[] GPartUq = { "엔진 폭주", "반사탄", "비상 연료", "금고 값 +50%", "전탄 충전 +30%" };
        /// <summary>전설 고유 효과 — 주포는 형태 각성 · 보조는 각성(배수는 ×1.5) · 부품은 칸마다 하나</summary>
        (string t, string d) GUnique(GearItem it)
        {
            if (it.kind >= SweepSim.GearPartFirst) return (Loc.T(GPartUq[it.kind - SweepSim.GearPartFirst]), "");
            string node = it.kind < SweepSim.GearSubFirst ? SweepSim.FormKey[it.kind + 2] + "_x" : SweepSim.WeaponNode[SweepSim.GearSubWeapon[it.kind - SweepSim.GearSubFirst]] + "_x";
            int n = SweepSim.NodeAt(node); if (n < 0) return (Loc.T("각성"), "");
            string d = sim.NodeDesc(n).Split('\n')[0]; int p = d.IndexOf(" ("); if (p > 0) d = d.Substring(0, p);
            if (it.kind < SweepSim.GearSubFirst) { string nm = SkPlain(sim.NodeName(n)); int q = nm.LastIndexOf("· "); if (q >= 0) nm = nm.Substring(q + 2); return (nm.Trim(), d); }
            return (SweepSim.GearName(it.kind) + " " + Loc.T("각성"), d.Replace("×2", "×1.5"));
        }
        bool GEquipped(GearItem it) => it != null && System.Array.IndexOf(sim.S.gearEquipped, it.id) >= 0;
        bool GSlotOpen(int slot) => slot == 0 || slot >= 4 || slot <= sim.WeaponMax;
        static int GSlotZone(int slot) => slot == 1 ? 1 : slot == 2 ? 2 : 5;   // 보조 칸이 열리는 행성 (Sim WeaponMax 와 같이)
        /// <summary>비교 상대 — 같은 자리에 낀 것 · 보조는 같은 종류 → 빈 칸이면 없음 → 가장 약한 것</summary>
        GearItem GCounter(GearItem it)
        {
            if (it == null || GEquipped(it)) return null;
            int s = GTargetSlot(it); return s >= 0 ? sim.GearAt(s) : null;
        }
        int GTargetSlot(GearItem it)
        {
            if (it == null) return -1;
            if (it.kind < SweepSim.GearSubFirst) return 0;
            if (it.kind >= SweepSim.GearPartFirst) return it.kind - 9;
            for (int s = 1; s <= 3; s++) if (sim.GearAt(s)?.kind == it.kind) return s;
            for (int s = 1; s <= sim.WeaponMax; s++) if (sim.GearAt(s) == null) return s;
            int best = -1; double low = double.MaxValue;
            for (int s = 1; s <= sim.WeaponMax; s++) { double sc = sim.GearScore(sim.GearAt(s)); if (sc < low) { low = sc; best = s; } }
            return best;
        }
        int GearNewIn(int t) { int n = 0; foreach (var it in sim.S.gear) if (it.isNew && GInTab(it, t)) n++; return n; }
        void GToast(string s) { gToast = s; gToastT = Time.unscaledTime; OrbitSfx.Play("clank", 0.35f, 0.05f, 0f); }
        void GFlyMoney(double v, Vector2 from) { if (v >= 1) gFly.Add(("+" + KNum.ShortDec(v), from, Time.unscaledTime)); }
        void GSave() { try { game.Save(); } catch (System.Exception ex) { Debug.LogWarning("Gear save failed: " + ex); GToast(Loc.T("저장 실패")); } }
        void GSaveWarning()
        {
            if (gToast != Loc.T("저장 실패") || Time.unscaledTime - gToastT >= 2f) return;
            var r = new Rect(ox + 370, 74, 220, 36);
            SkRect(r, SkPanel, BlRed, 2);
            Lbl(r, "<size=18><b>" + Col(HRed, gToast) + "</b></size>", skC);
        }

        // ───────────────────────── 카드 (등급 테두리 · 아이콘 · 위력 큰 숫자 · +N · 효과 줄 · 출처 행성)
        /// <summary>카드 한 장. cmp = 비교 상대 (▲▼) · plus/rar = 미리 보기 값 · newLine = 돌파로 생길 줄 자리 · hi = 고른 줄 · over = 그 줄을 바꿔 쓴 글</summary>
        void GCard(Rect r, GearItem it, GearItem cmp, float a = 1, int plus = -1, int rar = -1, bool newLine = false, int hi = -1, string over = null, bool overGreen = false)
        {
            gLineR.Clear(); if (it == null) return;
            int rr = rar >= 0 ? rar : it.rarity, pl = plus >= 0 ? plus : it.enhance; var rc = RarCol[rr]; string rh = RarHex(rr);
            float k = r.width / 96f, now = Time.unscaledTime;
            var c0 = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.45f * a); GUI.DrawTexture(new Rect(r.x + 4, r.y + 6, r.width, r.height), white);
            if (rr >= 2)
            {   // 영웅 · 전설 — 뒤에 은은한 빛
                float p = 0.5f + 0.5f * Mathf.Sin(now * 2.2f);
                GUI.color = new Color(rc.r, rc.g, rc.b, (rr == 3 ? 0.14f + 0.07f * p : 0.1f) * a);
                GUI.DrawTexture(new Rect(r.x - r.width * 0.05f, r.y - r.height * 0.04f, r.width * 1.1f, r.height * 1.08f), texDisc);
            }
            var inner = new Rect(r.x + 3 * k, r.y + 3 * k, r.width - 6 * k, r.height - 6 * k);
            GUI.color = new Color(0.055f, 0.078f, 0.13f, a); GUI.DrawTexture(inner, white);
            GUI.color = new Color(rc.r, rc.g, rc.b, 0.09f * a); GUI.DrawTexture(new Rect(inner.x, inner.y, inner.width, inner.height * 0.3f), white);
            GUI.color = new Color(1, 1, 1, a); GCrop(r, GTex("frame_" + rr), GFrameBox, rr);
            var c = new Rect(r.x + r.width * 0.155f, r.y + r.height * 0.105f, r.width * 0.69f, r.height * (rr == 3 ? 0.745f : 0.82f));
            if (r.width < 180) { GCardSmall(c, it, rr, pl, a); GUI.color = c0; return; }
            float s = Mathf.Clamp(c.width / 214f, 0.72f, 1.15f); int F(float v) => Mathf.RoundToInt(v * s);
            float y = c.y, ic = Mathf.Round(44 * s);
            SkFill(new Rect(c.x, y, ic, ic), new Color(0.03f, 0.045f, 0.08f, a)); Frame(new Rect(c.x, y, ic, ic), new Color(rc.r, rc.g, rc.b, 0.55f * a), 1);
            GUI.color = new Color(1, 1, 1, a); GIconAt(new Rect(c.x + 3, y + 3, ic - 6, ic - 6), it, a);
            float nx = c.x + ic + 8, nw = c.xMax - nx;
            if (pl > 0)
            {   // +N — 아이콘 아래 모서리에 금 딱지 (틀 장식과 이름을 피해)
                string pt = "<size=" + F(13) + "><b>" + Col(HDark, "+" + pl) + "</b></size>"; float pw = skC.CalcSize(new GUIContent(pt)).x + 6;
                var pb = new Rect(c.x + ic - pw + 4, y + ic - F(15), pw, F(22)); SkFill(pb, new Color(SkGold.r, SkGold.g, SkGold.b, a)); Lbl(pb, pt, skC);
            }
            var nameRect = new Rect(nx, y - 2, nw + 4, F(28)); string nameText = Fit("<b>" + Col(HInk, GName(it)) + "</b>", F(GTitleSize), nw, skL, 9);
            Lbl(nameRect, nameText, skL); ProbeIn(c, nameRect, nameText, skL);
            Lbl(new Rect(nx, y + F(23), nw + 4, F(24)), Fit(Col(rh, GRar(rr) + " " + GType(it.kind)), F(GSmallSize), nw, skL, 8), skL);
            Lbl(new Rect(nx, y + F(41), nw + 4, F(20)), Fit(Col(GDim, GPlanet(it)), F(GSmallSize), nw, skL, 8), skL);
            y += Mathf.Max(ic + F(12), F(66));
            string dl = GPowDelta(it, cmp);
            float deltaW = dl == null ? 0 : Mathf.Max(F(44), skR.CalcSize(new GUIContent("<size=" + F(12) + "><b>" + dl + "</b></size>")).x + 4);
            string lab = "<size=" + F(GSmallSize) + ">" + Col(GDim, GPowLabel(it)) + "</size>"; float lw = Mathf.Min(skL.CalcSize(new GUIContent(lab)).x, c.width * (dl == null ? 0.45f : 0.34f));
            Lbl(new Rect(c.x, y + F(18), lw + 4, F(24)), GFitPlain(GPowLabel(it), GDim, F(GSmallSize), lw, skL), skL);
            float numberW = Mathf.Max(20, c.width - lw - 8 - deltaW);
            string shownNum = GFitPlain(rar > it.rarity ? GPowNumBreak(it) : plus >= 0 && plus != it.enhance ? GPowNumAt(it, pl) : GPowNum(it), rh, F(38), numberW, skL, F(18), true);
            var numberRect = new Rect(c.x + lw + 6, y, numberW, F(51)); Lbl(numberRect, shownNum, skL); ProbeIn(c, numberRect, shownNum, skL);
            if (dl != null) Lbl(new Rect(c.xMax - deltaW, y + F(18), deltaW, F(24)), Fit("<b>" + dl + "</b>", F(GBodySize), deltaW, skR, 9), skR);
            y += F(52);
            SkFill(new Rect(c.x, y, c.width, 1), new Color(SkLine.r, SkLine.g, SkLine.b, a)); y += F(7);
            float rh2 = F(25);
            float uniqueH = rr == 3 ? (GUnique(it).d.Length > 0 ? F(58) : F(34)) : 0;
            float lineBottom = c.yMax - uniqueH - F(10);
            bool clippedLines = false;
            if (it.lines.Count == 0 && rr < 3 && !newLine) { Lbl(new Rect(c.x, y, c.width, rh2), "<size=" + F(13) + ">" + Col(GDim, Loc.T("효과 없음")) + "</size>", skL); y += rh2; }
            for (int i = 0; i < it.lines.Count; i++)
            {
                if (y + rh2 > lineBottom) { clippedLines = true; break; }
                var ln = it.lines[i]; var row = new Rect(c.x - 4, y - 1, c.width + 8, rh2); gLineR.Add(row);
                if (i == hi) { SkFill(row, new Color(SkGold.r, SkGold.g, SkGold.b, 0.12f * a)); Frame(row, new Color(overGreen ? 0.48f : SkGold.r, overGreen ? 0.95f : SkGold.g, overGreen ? 0.61f : SkGold.b, a), 1); }
                string t = i == hi && over != null ? over : SweepSim.GearLineText(it.kind, ln);
                string d = null;
                if (cmp != null)
                {
                    double cv = 0; bool has = false; foreach (var q in cmp.lines) if (q.key == ln.key) { cv += q.value; has = true; }
                    d = has ? GDelta(it.kind, ln.key, ln.value - cv) ?? Col(GDim, Loc.T("같음")) : GDelta(it.kind, ln.key, ln.value) ?? Col(UpHex.TrimStart('#'), "▲");
                }
                float dw = d != null ? skR.CalcSize(new GUIContent("<size=" + F(13) + ">" + d + "</size>")).x + 4 : 0;
                Lbl(new Rect(c.x, y, Mathf.Max(20, c.width - dw), rh2), Fit(Col(i == hi && overGreen ? UpHex.TrimStart('#') : HInk, t), F(GBodySize), Mathf.Max(20, c.width - dw - 2), skL, 9), skL);
                if (d != null) Lbl(new Rect(c.x, y + 1, c.width, rh2), "<size=" + F(13) + ">" + d + "</size>", skR);
                y += rh2;
            }
            if (newLine && y + rh2 <= lineBottom) { Lbl(new Rect(c.x, y, c.width, rh2), "<size=" + F(15) + ">" + Col(HInk, Loc.T("새 효과 줄")) + "</size>", skL); Lbl(new Rect(c.x, y + 1, c.width, rh2), "<size=" + F(13) + ">" + Col(UpHex.TrimStart('#'), Loc.T("▲ 추가")) + "</size>", skR); y += rh2; }
            else if (newLine) clippedLines = true;
            if (cmp != null)
                foreach (var q in cmp.lines)
                {
                    bool has = false; foreach (var ln in it.lines) if (ln.key == q.key) has = true; if (has) continue;
                    if (y + rh2 > lineBottom) { clippedLines = true; break; }
                    string t = SweepSim.GearLineText(cmp.kind, q);
                    Lbl(new Rect(c.x, y, c.width, rh2), Fit(Col(GDim, t), F(GBodySize), c.width - 50, skL, 9), skL);
                    float tw = Mathf.Min(c.width - 50, skL.CalcSize(new GUIContent(Fit(t, F(15), c.width - 50, skL, 9))).x);
                    SkFill(new Rect(c.x, y + rh2 * 0.5f, tw, 1), new Color(0.36f, 0.41f, 0.5f, a));
                    Lbl(new Rect(c.x, y + 1, c.width, rh2), "<size=" + F(13) + ">" + Col(DownHex.TrimStart('#'), Loc.T("▼ 잃음")) + "</size>", skR);
                    y += rh2;
                }
            if (clippedLines) Lbl(new Rect(c.x, lineBottom - rh2, c.width, rh2), Col(GDim, "…"), skR);
            if (rr == 3)
            {   // 전설 고유 — 금테 상자
                var (ut, ud) = GUnique(it);
                float bh = ud.Length > 0 ? F(58) : F(34); var b = new Rect(c.x - 4, y, c.width + 8, bh);
                b.y = c.yMax - bh - F(4);
                SkFill(b, new Color(1f, 0.81f, 0.35f, 0.08f * a)); Frame(b, new Color(SkGold.r, SkGold.g, SkGold.b, a), 1);
                Lbl(new Rect(b.x + 12, b.y + 5, b.width - 24, F(25)), Fit("<b>" + Col(HGold, ut) + "</b>", F(GBodySize), b.width - 24, skL, 9), skL);
                if (ud.Length > 0) Lbl(new Rect(b.x + 12, b.y + F(30), b.width - 24, F(23)), GFitPlain(ud, "ead28b", F(GSmallSize), b.width - 24, skL, 9), skL);
            }
            GUI.color = c0;
        }
        string GPowNumAt(GearItem it, int plus) { int e0 = it.enhance; it.enhance = plus; string s = GPowNum(it); it.enhance = e0; return s; }
        string GPowNumBreak(GearItem it) { double b0 = it.breakPower; int e0 = it.enhance; it.breakPower = System.Math.Max(1, b0) * (1 + SweepSim.GearEnhanceK * e0); it.enhance = 0; string s = GPowNum(it); it.breakPower = b0; it.enhance = e0; return s; }
        /// <summary>작은 카드 (깔린 카드 · 보상) — 아이콘 크게 · 이름 · 등급 · 위력</summary>
        void GCardSmall(Rect c, GearItem it, int rr, int pl, float a)
        {
            string rh = RarHex(rr); float ic = Mathf.Round(c.width * 0.62f);
            GUI.color = new Color(RarCol[rr].r, RarCol[rr].g, RarCol[rr].b, 0.16f * a); GUI.DrawTexture(new Rect(c.center.x - ic * 0.75f, c.y + 2 - ic * 0.15f, ic * 1.5f, ic * 1.3f), texDisc);
            GUI.color = new Color(1, 1, 1, a); GIconAt(new Rect(c.center.x - ic / 2, c.y + 4, ic, ic), it, a);
            float y = c.y + ic + 8;
            Lbl(new Rect(c.x - 6, y, c.width + 12, 24), GTileName(it, c.width + 10, HInk, true), skC); y += 23;
            Lbl(new Rect(c.x - 6, y, c.width + 12, 21), GFitPlain(GRar(rr), rh, GSmallSize, c.width + 10, skC, 8), skC); y += 21;
            Lbl(new Rect(c.x - 6, y, c.width + 12, 30), GFitPlain(GPowNum(it), rh, 22, c.width + 10, skC, 10, true), skC);
            if (pl > 0) Lbl(new Rect(c.x, c.y - 4, c.width, 18), "<size=13><b>" + Col(HGold, "+" + pl) + "</b></size>", skR);
            if (rr == 3) Lbl(new Rect(c.x - 6, c.yMax - 23, c.width + 12, 23), GFitPlain(GUnique(it).t, HGold, GSmallSize, c.width + 10, skC, 8), skC);
        }

        // ───────────────────────── 보관함 칸 하나
        void GItemTile(Rect r, GearItem it, bool sel, bool dim, string tag, bool mark, bool plain = false, float a = 1)
        {
            var rc = RarCol[it.rarity]; bool hov = r.Contains(Event.current.mousePosition) && !dim;
            SkFill(r, new Color(sel || hov ? 0.1f : 0.078f, sel || hov ? 0.14f : 0.11f, sel || hov ? 0.22f : 0.18f, a));
            Frame(r, new Color(rc.r, rc.g, rc.b, (dim ? 0.35f : 1) * a), it.rarity == 3 ? 2 : 1.5f);
            if (it.rarity == 3) Frame(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), new Color(rc.r, rc.g, rc.b, 0.35f * a), 1);
            float ic = Mathf.Min(36, r.width * 0.42f, r.height * 0.36f);
            GUI.color = new Color(1, 1, 1, a); GIconAt(new Rect(r.center.x - ic / 2, r.y + Mathf.Max(5, r.height * 0.08f), ic, ic), it, a);
            float ny = r.y + Mathf.Max(5, r.height * 0.08f) + ic + 1; bool nm = r.height >= 78;
            Lbl(new Rect(r.x + 2, ny, r.width - 4, 24), GFitPlain(GPowNum(it), RarHex(it.rarity), r.height >= 70 ? GBodySize : GSmallSize, r.width - 6, skC, 8, true), skC);
            if (nm) Lbl(new Rect(r.x + 2, ny + 22, r.width - 4, r.height >= 108 ? 37 : 21), r.height >= 108 ? GTileNameTwo(it, r.width - 6) : GTileName(it, r.width - 6), skC);
            bool tiny = r.height < 64;
            if (it.enhance > 0 && !tiny) Lbl(new Rect(r.x + 4, r.y + 2, 40, 16), "<size=11><b>" + Col(HGold, "+" + it.enhance) + "</b></size>", skL);
            if (!string.IsNullOrEmpty(tag) && !tiny && !mark) Lbl(new Rect(r.x, r.y + 2, r.width - 4, 21), Fit(Col(tag == Loc.T("장착") ? HGold : GDim, tag), 10, r.width * 0.6f, skR, 8), skR);
            if (!plain && sim.GearUpgradeOver(it) > 1e-4) Lbl(new Rect(r.x + 4, r.yMax - 21, 20, 21), "<size=12><b>" + Col(UpHex.TrimStart('#'), "▲") + "</b></size>", skL);
            if (!plain && it.isNew) { float p = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 5); GUI.color = new Color(SkGold.r, SkGold.g, SkGold.b, 0.4f * p * a); GUI.DrawTexture(new Rect(r.xMax - 16, r.yMax - 16, 12, 12), texDisc); SkFill(new Rect(r.xMax - 13, r.yMax - 13, 6, 6), SkGold); }
            if (mark)
            {
                SkFill(r, new Color(1f, 0.42f, 0.37f, 0.12f)); Frame(r, BlRed, 2);
                string mt = "<size=10><b>" + Col("1a0806", Loc.T("분해")) + "</b></size>"; float mw = skC.CalcSize(new GUIContent(mt)).x + 8;
                var m = new Rect(r.xMax - mw - 2, r.y + 2, mw, 15); SkFill(m, BlRed); Lbl(m, mt, skC);
            }
            if (dim) SkFill(r, new Color(0.02f, 0.03f, 0.05f, 0.62f * a));
            if (sel) Frame(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(1, 1, 1, a), 2);
            GUI.color = Color.white;
        }
        /// <summary>끼는 칸 — 주포 · 부품은 크게 하나 · 보조는 셋 (잠긴 칸은 열리는 행성만)</summary>
        void GSlotCell(Rect r, int slot, bool big)
        {
            gSlotR[slot] = r;
            var drag = gDragId != 0 ? sim.GearById(gDragId) : null; bool fits = drag != null && sim.GearFits(drag, slot);
            if (!GSlotOpen(slot))
            {
                SkFill(r, new Color(0.05f, 0.07f, 0.11f)); SkDash(r, new Color(0.22f, 0.28f, 0.38f));
                string zt = Col("7d8ba0", SweepSim.ZoneName[GSlotZone(slot)]); float zw = skL.CalcSize(new GUIContent(zt)).x;
                float x0 = r.center.x - (zw + 18) / 2; Padlock(new Vector2(x0, r.center.y - 6), 1.4f, new Color(0.45f, 0.5f, 0.6f));
                Lbl(new Rect(x0 + 18, r.y, zw + 4, r.height), zt, skLM);
                return;
            }
            var it = sim.GearAt(slot); float p = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7);
            if (it == null)
            {
                SkFill(r, new Color(0.05f, 0.07f, 0.11f)); SkDash(r, fits ? SkGold : new Color(0.22f, 0.28f, 0.38f));
                Lbl(r, Col(fits ? HGold : GDim, Loc.T("빈 칸")), skC);
                if (fits) Frame(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(SkGold.r, SkGold.g, SkGold.b, 0.4f + 0.5f * p), 2);
                return;
            }
            var rc = RarCol[it.rarity]; bool sel = gearSel == it.id && !gearMulti;
            SkFill(r, sel ? new Color(0.1f, 0.14f, 0.22f) : SkTile);
            GUI.color = new Color(rc.r, rc.g, rc.b, 0.07f); GUI.DrawTexture(new Rect(r.x, r.y, r.width, r.height * 0.45f), white); GUI.color = Color.white;
            Frame(r, rc, it.rarity == 3 ? 3 : 2);
            if (fits) Frame(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(SkGold.r, SkGold.g, SkGold.b, 0.4f + 0.5f * p), 2);
            float ic = big ? Mathf.Min(76, r.height - 24) : Mathf.Min(50, r.height - 22), ix = r.x + (big ? 26 : 12);
            GUI.color = new Color(rc.r, rc.g, rc.b, 0.18f); GUI.DrawTexture(new Rect(ix - ic * 0.25f, r.center.y - ic * 0.75f, ic * 1.5f, ic * 1.5f), texDisc); GUI.color = Color.white;
            GIconAt(new Rect(ix, r.center.y - ic / 2, ic, ic), it);
            float tx = ix + ic + (big ? 22 : 10), tw = r.xMax - tx - 8;
            if (big)
            {
                Lbl(new Rect(tx, r.y + 12, tw, 31), Fit("<b>" + Col(HInk, GName(it)) + "</b>", 20, tw, skL, 12), skL);
                Lbl(new Rect(tx, r.y + 40, tw, 46), "<size=13>" + Col(GDim, GPowLabel(it)) + "</size> <size=34><b>" + Col(RarHex(it.rarity), GPowNum(it)) + "</b></size>", skL);
                Lbl(new Rect(tx, r.yMax - 28, tw, 20), Fit(Col(RarHex(it.rarity), GRar(it.rarity)) + (it.lines.Count > 0 ? Col(GDim, "  ·  " + SweepSim.GearLineText(it.kind, it.lines[0]) + (it.lines.Count > 1 ? "  " + string.Format(Loc.T("외 {0}"), it.lines.Count - 1) : "")) : ""), 13, tw, skL, 9), skL);
            }
            else
            {
                Lbl(new Rect(tx, r.y + 6, tw, 25), Fit("<b>" + Col(HInk, GName(it)) + "</b>", 15, tw, skL, 9), skL);
                Lbl(new Rect(tx, r.y + 28, tw, 36), Fit("<b>" + Col(RarHex(it.rarity), GPowNum(it)) + "</b>", 24, tw, skL, 12), skL);
                Lbl(new Rect(tx, r.yMax - 22, tw, 18), Fit(Col(RarHex(it.rarity), GRar(it.rarity)), 12, tw, skL, 8), skL);
            }
            if (it.enhance > 0) Lbl(new Rect(r.x + 6, r.y + 3, 40, 23), "<size=13><b>" + Col(HGold, "+" + it.enhance) + "</b></size>", skL);
            Lbl(new Rect(r.x, r.y + 4, r.width - 8, 16), "<size=11>" + Col(HGold, Loc.T("장착")) + "</size>", skR);
            if (sel) Frame(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), Color.white, 2);
        }

        // ───────────────────────── 창
        public void GearOpenWin(int tab = -1)
        {
            gearOpen = true; gearMode = sim.S.gearInbox.Count > 0 && GearWorkshop ? 6 : 0; gearMulti = false; gearCarry = true; gearMarks.Clear(); gDownId = gDragId = 0;
            if (tab >= 0) gearTab = tab;
            gearSel = 0; skMoney = sim.S.cash; OrbitSfx.Play("tick", 0.6f);
        }
        void GearClose() { gearOpen = false; gDragId = gDownId = 0; gfxKind = null; OrbitSfx.Play("tick", 0.45f); }
        static readonly string[] GModeKo = { "보관함", "강화", "재련", "합성", "보급 상자", "", "보관함 가득" };
        void GearWindow()
        {
            SkStyles();
            var ev = Event.current; bool modal = ModalUp;
            if (ev.type == EventType.Repaint) { double cash = sim.S.cash; skMoney += (cash - skMoney) * (1 - Mathf.Exp(-Time.unscaledDeltaTime * 9f)); if (System.Math.Abs(cash - skMoney) < 1) skMoney = cash; }
            if (gearMode == 6 && sim.S.gearInbox.Count == 0) gearMode = 0;
            if (!GearWorkshop && gearMode != 0) gearMode = 0;
            float X0 = ox + GX, LW = 170, MX = X0 + LW + 14, MW = GW - LW - 14;
            GUI.color = SkBg; GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); GUI.color = Color.white;
            SkMoneyHead(new Rect(X0, 6, LW, 44));
            if (gearMode == 0) GTabs(new Rect(MX, 8, MW, 40), modal);
            else
            {   // 작업 화면 — 이름표 하나
                string mt = "<size=17><b>" + Col(HInk, Loc.T(GModeKo[gearMode])) + "</b></size>"; float mw = skC.CalcSize(new GUIContent(mt)).x + 60;
                var tr = new Rect(MX, 8, mw, 40); SkRect(tr, SkTile, SkLine, 1); SkFill(new Rect(tr.x, tr.yMax - 3, tr.width, 3), SkGold); Lbl(tr, mt, skC);
            }
            var body = new Rect(X0, 58, GW, 488);
            bool block = modal || gfxKind != null && gfxBlock;
            switch (gearMode)
            {
                case 1: GForgeEnhance(body, block); break;
                case 2: GForgeReforge(body, block); break;
                case 3: GForgeFuse(body, block); break;
                case 4: GBoxPanel(body, sim.ShopOpen, block); break;
                case 6: GFull(body, block); break;
                default: GInventory(body, block); break;
            }
            GFooter(new Rect(X0, 556, GW, 34), block);
            GDragDraw(ev);
            for (int i = gFly.Count - 1; i >= 0; i--)
            {   // 분해 돈 — 돈 칸으로 날아감
                var f = gFly[i]; float k = (Time.unscaledTime - f.t0) / 0.8f; if (k >= 1) { gFly.RemoveAt(i); continue; }
                float e = k * k * (3 - 2 * k); var to = new Vector2(X0 + 70, 20);
                var p = Vector2.Lerp(f.p, to, e) + Vector2.up * (-Mathf.Sin(k * Mathf.PI) * 50);
                string t = "<size=" + Mathf.RoundToInt(Mathf.Lerp(22, 14, e)) + "><b>" + Col(HGold, f.t) + "</b></size>"; float w = skL.CalcSize(new GUIContent(t)).x;
                GUI.color = new Color(1, 1, 1, 1 - k * 0.6f); Lbl(new Rect(p.x - w / 2, p.y - 14, w + 4, 30), t, skL); GUI.color = Color.white;
            }
            float te = Time.unscaledTime - gToastT;
            if (te < 1.4f && gToast != null)
            {
                float a = Mathf.Clamp01((1.4f - te) / 0.3f); string t = Col("ffdf95", gToast); float tw = skC.CalcSize(new GUIContent(t)).x + 28; var tr = new Rect(X0 + GW / 2 - tw / 2, 512, tw, 30);
                GUI.color = new Color(0.04f, 0.06f, 0.1f, 0.94f * a); GUI.DrawTexture(tr, white); Frame(tr, new Color(SkAmber.r, SkAmber.g, SkAmber.b, a), 1); GUI.color = new Color(1, 1, 1, a); Lbl(tr, t, skC); GUI.color = Color.white;
            }
        }
        void GTabs(Rect r, bool modal)
        {
            float gap = 6, w = (r.width - gap * 6) / 7;
            for (int t = 0; t < 7; t++)
            {
                var b = new Rect(r.x + t * (w + gap), r.y, w, r.height); bool act = t == gearTab, hov = !modal && b.Contains(Event.current.mousePosition);
                SkRect(b, act ? SkTile : SkPanel, SkLine, 1); SkFill(new Rect(b.x, b.yMax - 3, b.width, 3), act ? SkGold : SkLine);
                int nn = GearNewIn(t); string nm = Col(act || hov ? HInk : "a9b4c6", GTabName(t));
                float bw = nn > 0 ? Mathf.Max(18, SkW(nn.ToString(), 12, true) + 10) : 0;
                string fn = Fit(nm, 15, b.width - 12 - (bw > 0 ? bw + 5 : 0), skL, 10); float nw = skL.CalcSize(new GUIContent(fn)).x, x = b.x + (b.width - nw - (bw > 0 ? bw + 5 : 0)) / 2;
                Lbl(new Rect(x, b.y, nw + 4, b.height - 2), fn, skLM);
                if (bw > 0) { var br = new Rect(x + nw + 5, b.center.y - 10, bw, 18); SkFill(br, SkGold); Lbl(br, "<size=12><b>" + Col(HDark, nn.ToString()) + "</b></size>", skC); }
                if (!modal && Bt(b, GUIContent.none, GUIStyle.none) && t != gearTab) { gearTab = t; gearSel = 0; gearMulti = false; gearMarks.Clear(); OrbitSfx.Play("tick", 0.45f); }
            }
        }
        void GFooter(Rect r, bool modal)
        {
            SkFill(new Rect(r.x, r.y - 6, r.width, 1), SkLine);
            float x = r.x;
            bool Btn(string t, bool hot, bool on = false)
            {
                string s = "<size=14>" + t + "</size>"; float bw = skC.CalcSize(new GUIContent(s)).x + 26; var b = new Rect(x, r.y, bw, r.height); x += bw + 8;
                bool hit = BpBtn(b, s, hot) && !modal;
                if (on) SkFill(new Rect(b.x, b.yMax - 3, b.width, 3), SkGold);
                return hit;
            }
            if (Btn(Loc.T("스킬 창"), false)) { GearClose(); return; }
            x += 8;
            if (Btn(Col(gearMode == 0 ? HGold : HInk, Loc.T("보관함")), false, gearMode == 0)) GSetMode(0);
            if (GearWorkshop)
            {
                for (int m = 1; m <= 4; m++) if (Btn(Col(gearMode == m ? HGold : HInk, Loc.T(GModeKo[m])) + (m == 4 && sim.ShopOpen && !sim.S.gearMerchantUsed ? "  " + Col(HAmber, Loc.T("특가")) : ""), false, gearMode == m)) GSetMode(m);
            }
            else Lbl(new Rect(x + 4, r.y, 360, r.height), Col(GDim, Loc.T("강화 · 합성 · 보급 상자")) + "  " + Col(HAmber, string.Format(Loc.T("{0}에서 열림"), SweepSim.ZoneName[2])), skLM);
            bool due = sim.S.overdue && !sim.M.cleanReady;
            var gr = new Rect(r.xMax - 140, r.y, 140, r.height); bool gh = !modal && gr.Contains(Event.current.mousePosition);
            SkRect(gr, gh ? new Color(0.12f, 0.18f, 0.27f) : SkTabBg, gh ? new Color(1f, 0.87f, 0.58f) : new Color(0.5f, 0.56f, 0.64f), 1);
            Lbl(gr, "<size=15><b>" + Col(HInk, (due ? Loc.T("납부 먼저") : sim.M.cleanReady ? Loc.T("청산") : Loc.T("출동")) + " ▸") + "</b></size>", skC);
            if (!modal && Bt(gr, GUIContent.none, GUIStyle.none)) { gearOpen = false; SkLaunch(due); }
        }
        void GSetMode(int m)
        {
            if (m == gearMode) return;
            if (gearMode == 2 && rfPhase == 1) return;
            gearMode = m; gearMulti = false; gearMarks.Clear(); gfxKind = null; fuseIds.Clear(); rfLine = -1; rfPhase = 0; OrbitSfx.Play("tick", 0.45f);
        }

        // ───────────────────────── 보관함
        void GListFor(int tab)
        {
            gList.Clear();
            var src = sim.GearInventorySorted();
            if (gearSort == 1) src.Sort((a, b) => { int n = b.rarity.CompareTo(a.rarity); if (n != 0) return n; n = sim.GearScore(b).CompareTo(sim.GearScore(a)); return n != 0 ? n : b.level.CompareTo(a.level); });
            foreach (var it in src) if ((tab < 0 || GInTab(it, tab)) && !GEquipped(it)) gList.Add(it);
        }
        void GInventory(Rect body, bool modal)
        {
            var ev = Event.current;
            float lw = 580, rx = body.x + 596, rw = body.xMax - rx;
            GListFor(gearTab);
            // 칸
            float y = body.y;
            int[] slots = gearTab == 0 ? new[] { 0 } : gearTab == 1 ? new[] { 1, 2, 3 } : new[] { gearTab + 2 };
            string sl = gearTab == 1 ? Loc.T("보조 무기 칸") + " " + Col(HInk, sim.OwnedWeapons + "/" + sim.WeaponMax) : GTabName(gearTab) + " " + Loc.T("칸");
            Lbl(new Rect(body.x + 2, y, lw, 20), "<size=14>" + Col(GDim, sl) + "</size>", skL); y += 22;
            for (int i = 0; i < 9; i++) gSlotR[i] = default;
            if (slots.Length == 1) { GSlotCell(new Rect(body.x, y, lw, 108), slots[0], true); y += 108; }
            else { float sw = (lw - 24) / 3; for (int i = 0; i < 3; i++) GSlotCell(new Rect(body.x + i * (sw + 12), y, sw, 88), slots[i], false); y += 88; }
            y += 12;
            // 보관함 머리
            string ct = "<size=15><b>" + Col(HInk, Loc.T("보관함")) + "</b></size>  <size=13>" + Col(GDim, sim.GearStoredCount + " / " + SweepSim.GearCapacity) + "</size>";
            Lbl(new Rect(body.x + 2, y, 260, 24), ct, skLM);
            if (sim.S.gearInbox.Count > 0 && GearWorkshop)
            {
                string it = Col(HAmber, string.Format(Loc.T("대기 {0}"), sim.S.gearInbox.Count) + " ▸"); float iw = skL.CalcSize(new GUIContent(it)).x + 16;
                var ib = new Rect(body.x + 4 + skL.CalcSize(new GUIContent(ct)).x + 12, y + 1, iw, 22); SkRect(ib, new Color(0.18f, 0.13f, 0.06f), SkAmber, 1); Lbl(ib, it, skC);
                if (!modal && Bt(ib, GUIContent.none, GUIStyle.none)) GSetMode(6);
            }
            float bx = body.x + lw;
            bool Mini(string t, bool on)
            {
                float w = skC.CalcSize(new GUIContent("<size=13>" + t + "</size>")).x + 20; bx -= w; var b = new Rect(bx, y, w, 24); bx -= 8;
                bool hv = !modal && b.Contains(ev.mousePosition);
                SkRect(b, on ? new Color(0.2f, 0.08f, 0.08f) : new Color(0, 0, 0, 0), on ? BlRed : hv ? SkGold : SkLine, 1);
                Lbl(b, "<size=13>" + Col(on ? HRed : hv ? HInk : GDim, t) + "</size>", skC);
                return !modal && Bt(b, GUIContent.none, GUIStyle.none);
            }
            if (GearWorkshop && Mini(gearMulti ? Loc.T("선택 끝") : Loc.T("여러 개 분해"), gearMulti)) { gearMulti = !gearMulti; gearMarks.Clear(); OrbitSfx.Play("tick", 0.45f); }
            if (Mini(gearSort == 0 ? Loc.T("새것순") : Loc.T("등급순"), false)) { gearSort = 1 - gearSort; OrbitSfx.Play("tick", 0.45f); }
            y += 32;
            // 격자
            var gr = new Rect(body.x, y, lw, body.yMax - y); gGridR = gr;
            GGrid(gr, gList, 5, GListTile, modal, gearTab, (it, cr) =>
            {
                bool sel = !gearMulti && it.id == gearSel, dim = gearMulti && it.locked, mark = gearMulti && gearMarks.Contains(it.id);
                GItemTile(cr, it, sel, dim, it.locked ? Loc.T("잠금") : null, mark);
            });
            if (gDragId != 0 && GEquipped(sim.GearById(gDragId)) && gr.Contains(ev.mousePosition)) Frame(new Rect(gr.x - 2, gr.y - 2, gr.width + 4, gr.height + 4), new Color(SkGold.r, SkGold.g, SkGold.b, 0.6f), 2);
            // 오른쪽 — 카드
            GDetail(new Rect(rx, body.y, rw, body.height), modal);
        }
        /// <summary>격자 공용 — 스크롤 · 칸 누르기(GTileClick) · 끌기 시작. draw 로 칸을 그린다</summary>
        void GGrid(Rect gr, List<GearItem> list, int cols, float th, bool modal, int scrollKey, System.Action<GearItem, Rect> draw, int capShow = 0)
        {
            var ev = Event.current; float gap = GGridGap, sbw = 6;
            float tw = Mathf.Floor((gr.width - sbw - 4 - gap * (cols - 1)) / cols);
            int n = Mathf.Max(list.Count, capShow);
            float pitch = th + gap;
            int visibleRows = Mathf.Max(1, Mathf.FloorToInt((gr.height + gap) / pitch));
            gr.height = Mathf.Min(gr.height, visibleRows * pitch - gap);
            int totalRows = Mathf.Max(1, Mathf.CeilToInt(n / (float)cols));
            float contentH = totalRows * pitch - gap;
            int maxRow = Mathf.Max(0, totalRows - visibleRows);
            if (!modal && ev.type == EventType.ScrollWheel && gr.Contains(ev.mousePosition)) { gearScroll[scrollKey] += Mathf.Sign(ev.delta.y) * pitch; ev.Use(); }
            gearScroll[scrollKey] = Mathf.Clamp(Mathf.Round(gearScroll[scrollKey] / pitch), 0, maxRow) * pitch;
            float sy = gearScroll[scrollKey];
            GUI.BeginGroup(gr);
            for (int i = 0; i < n; i++)
            {
                var cr = new Rect((i % cols) * (tw + gap), (i / cols) * (th + gap) - sy, tw, th);
                if (cr.yMax < 0 || cr.y > gr.height) continue;
                if (i >= list.Count) { SkFill(cr, new Color(0.05f, 0.07f, 0.11f, 0.5f)); SkDash(cr, new Color(0.16f, 0.21f, 0.3f)); continue; }
                var it = list[i]; draw(it, cr);
                if (!modal && ev.type == EventType.MouseDown && ev.button == 0 && cr.Contains(ev.mousePosition) && ev.mousePosition.y >= 0 && ev.mousePosition.y <= gr.height)
                { gDownId = it.id; gDownPos = ev.mousePosition + gr.position; gDownSlot = false; ev.Use(); }
            }
            GUI.EndGroup();
            if (list.Count == 0 && capShow == 0) { var er = new Rect(gr.x, gr.y, gr.width - sbw - 4, 92); SkDash(er, new Color(0.2f, 0.26f, 0.36f)); Lbl(er, Col(GDim, Loc.T("비어 있음")), skC); }
            if (contentH > gr.height)
            {
                var tr = new Rect(gr.xMax - sbw, gr.y, 4, gr.height - 18); SkFill(tr, new Color(0.12f, 0.17f, 0.24f));
                float h = Mathf.Max(30, tr.height * visibleRows / totalRows), ty = tr.y + (tr.height - h) * (sy / Mathf.Max(1, maxRow * pitch));
                SkFill(new Rect(tr.x, ty, 4, h), new Color(0.3f, 0.38f, 0.5f));
                if (sy < maxRow * pitch) Lbl(new Rect(gr.xMax - 14, gr.yMax - 20, 14, 20), "<size=11>" + Col(GDim, "▼") + "</size>", skC);
            }
        }
        /// <summary>끌기 · 놓기 · 누르기 — 칸 위에 놓으면 끼기 · 보관함에 놓으면 빼기 · 합성 틀에 놓으면 재료 · 안 끌었으면 누르기</summary>
        void GDragDraw(Event ev)
        {
            if (ev.type == EventType.MouseDown && ev.button == 0 && gearMode == 0 && !ModalUp && gDownId == 0)
                for (int s = 0; s < 9; s++) if (gSlotR[s].width > 0 && gSlotR[s].Contains(ev.mousePosition) && sim.GearAt(s) != null) { gDownId = sim.GearAt(s).id; gDownPos = ev.mousePosition; gDownSlot = true; ev.Use(); break; }
            if (gDownId != 0 && ev.type == EventType.MouseDrag && gDragId == 0 && (ev.mousePosition - gDownPos).sqrMagnitude > 36 && !gearMulti && (gearMode == 0 || gearMode == 3))
            { var di = sim.GearById(gDownId); if (di != null && (gearMode == 0 || FuseCanAdd(di))) gDragId = gDownId; }
            if (gDownId != 0 && ev.rawType == EventType.MouseUp)
            {
                var it = sim.GearById(gDownId); int dragged = gDragId; gDownId = gDragId = 0;
                if (it != null)
                {
                    if (dragged != 0) GDrop(it, ev.mousePosition);
                    else GTileClick(it, gDownSlot);
                }
                if (ev.type != EventType.Used) ev.Use();
            }
            if (gDragId != 0)
            {
                var it = sim.GearById(gDragId); if (it == null) { gDragId = 0; return; }
                var r = new Rect(ev.mousePosition.x - 40, ev.mousePosition.y - 44, 80, 88);
                GItemTile(r, it, false, false, null, false, true, 0.85f);
            }
        }
        void GDrop(GearItem it, Vector2 mp)
        {
            if (gearMode == 3) { if (gFuseDropR.Contains(mp)) FuseAdd(it); return; }
            for (int s = 0; s < 9; s++)
                if (gSlotR[s].width > 0 && gSlotR[s].Contains(mp))
                {
                    if (sim.GearFits(it, s) && sim.GearAt(s) != it) { GEquipTo(it, s); return; }
                    if (sim.GearAt(s) != it) GToast(GSlotOpen(s) ? Loc.T("맞지 않는 칸") : string.Format(Loc.T("{0}에서 열림"), SweepSim.ZoneName[GSlotZone(s)]));
                    return;
                }
            if (gGridR.Contains(mp) && GEquipped(it))
            {
                int s = System.Array.IndexOf(sim.S.gearEquipped, it.id);
                if (s == 0) GToast(Loc.T("주포는 늘 하나"));
                else if (sim.GearUnequip(s)) { gearSel = it.id; OrbitSfx.Play("tick", 0.6f); GSave(); }
            }
        }
        void GEquipTo(GearItem it, int s)
        {
            if (s < 0 || !sim.GearEquip(it.id, s, gearCarry)) { GToast(Loc.T("맞지 않는 칸")); return; }
            gearSel = it.id; gearCarry = true; OrbitSfx.Play("buy", 0.7f, 0.01f, 0.1f); gEquipFlash = Time.unscaledTime; gEquipSlot = s; GSave();
        }
        float gEquipFlash = -9; int gEquipSlot = -1;
        void GTileClick(GearItem it, bool fromSlot)
        {
            if (gearMode == 0)
            {
                if (gearMulti) { if (fromSlot || it.locked || GEquipped(it)) { GToast(Loc.T("낀 장비 · 잠금 장비 제외")); return; } if (!gearMarks.Remove(it.id)) gearMarks.Add(it.id); OrbitSfx.Play("tick", 0.35f); return; }
                if (gearSel != it.id) gearCarry = true; gearSel = it.id; if (it.isNew) sim.GearSeen(it.id); OrbitSfx.Play("tick", 0.35f); return;
            }
            if (gearMode == 6) { if (it.locked || GEquipped(it)) { GToast(Loc.T("낀 장비 · 잠금 장비 제외")); return; } if (!gearMarks.Remove(it.id)) gearMarks.Add(it.id); OrbitSfx.Play("tick", 0.35f); return; }
            if (gearMode == 3) { if (fuseIds.Contains(it.id)) fuseIds.Remove(it.id); else FuseAdd(it); return; }
            if (gearMode == 2 && it.lines.Count == 0) { GToast(Loc.T("효과 줄 없음")); return; }
            if (gearMode == 1 || gearMode == 2) { if (rfPhase != 0) return; gearSel = it.id; rfLine = -1; gfxKind = null; if (it.isNew) sim.GearSeen(it.id); OrbitSfx.Play("tick", 0.35f); }
        }
        void GDetail(Rect r, bool modal)
        {
            var ev = Event.current;
            if (gearMulti)
            {
                int n = 0; double m = 0; foreach (int id in gearMarks) { var it = sim.GearById(id); if (it != null) { n++; m += sim.GearScrapValue(it); } }
                var sb = new Rect(r.x, r.y + 168, r.width, 140); SkRect(sb, SkPanel, SkLine, 1);
                Lbl(new Rect(sb.x, sb.y + 22, sb.width, 22), Col(GDim, string.Format(Loc.T("선택 {0}개"), n)), skC);
                Lbl(new Rect(sb.x, sb.y + 52, sb.width, 56), "<size=44><b>" + Col(HGold, "+" + KNum.ShortDec(m)) + "</b></size>", skC);
                var b = new Rect(r.x, sb.yMax + 14, r.width, 46); bool ok = n > 0;
                GBtn(b, ok ? string.Format(Loc.T("분해 {0}개"), n) + "  +" + KNum.ShortDec(m) : Loc.T("분해할 장비 선택"), ok ? 2 : 0, modal, () =>
                {
                    var ids = new List<int>(gearMarks); double got = sim.GearSalvage(ids.ToArray());
                    if (got > 0) { GFlyMoney(got, b.center); OrbitSfx.Play("buy", 0.8f); gearMarks.Clear(); gearMulti = false; GSave(); } else GToast(Loc.T("분해 불가"));
                });
                Lbl(new Rect(r.x, b.yMax + 8, r.width, 24), "<size=12>" + Col(GDim, Loc.T("낀 장비 · 잠금 장비 제외")) + "</size>", skC);
                return;
            }
            var cur = sim.GearById(gearSel);
            if (cur == null || !GInTab(cur, gearTab)) { cur = gList.Count > 0 ? gList[0] : null; if (cur == null) foreach (int s in gearTab == 0 ? new[] { 0 } : gearTab == 1 ? new[] { 1, 2, 3 } : new[] { gearTab + 2 }) if (sim.GearAt(s) != null) { cur = sim.GearAt(s); break; } gearSel = cur?.id ?? 0; }
            if (cur == null) { var er = new Rect(r.x, r.y + 22, r.width, 120); SkDash(er, new Color(0.2f, 0.26f, 0.36f)); Lbl(er, Col(GDim, Loc.T("장비 없음")), skC); return; }
            bool eq = GEquipped(cur); var cmp = GCounter(cur);
            string cap = eq ? Col(HGold, Loc.T("장착 중")) : cmp != null ? Col(GDim, Loc.T("비교")) + " " + Col(HInk, GName(cmp)) + " " + Col(RarHex(cmp.rarity), GPowNum(cmp)) : Col(GDim, Loc.T("빈 칸에 끼움"));
            Lbl(new Rect(r.x, r.y, r.width, 20), Fit(cap, 14, r.width, skL, 10), skL);
            float cw = 306, ch = 382; var cr = new Rect(r.x + (r.width - cw) / 2, r.y + 24, cw, ch);
            if (gEquipSlot >= 0 && Time.unscaledTime - gEquipFlash < 0.5f && sim.GearAt(gEquipSlot) == cur) { float k = (Time.unscaledTime - gEquipFlash) / 0.5f; Frame(new Rect(cr.x - 4, cr.y - 4, cr.width + 8, cr.height + 8), new Color(1, 1, 1, 1 - k), 3); }
            GCard(cr, cur, cmp);
            if (!eq && cmp != null && cmp.enhance - 2 > cur.enhance)
            {
                var tb = new Rect(r.x, r.yMax - 88, r.width, 34);
                int after = System.Math.Max(cur.enhance, System.Math.Max(0, cmp.enhance - 2));
                GBtn(tb, string.Format(Loc.T("강화 옮기기 +{0} → +{1}"), cmp.enhance, after), gearCarry ? 4 : 1, modal, () => { gearCarry = !gearCarry; OrbitSfx.Play("tick", 0.45f); }, 14);
            }
            float by = r.yMax - 46, gx = 8;
            if (eq)
            {
                int s = System.Array.IndexOf(sim.S.gearEquipped, cur.id); float w1 = (r.width - gx) / 2;
                GBtn(new Rect(r.x, by, w1, 46), Loc.T("빼기"), s > 0 ? 1 : 0, modal, () => { if (sim.GearUnequip(s)) { OrbitSfx.Play("tick", 0.6f); GSave(); } });
                GBtn(new Rect(r.x + w1 + gx, by, w1, 46), Loc.T("강화") + " ▸", GearWorkshop ? 1 : 0, modal, () => GSetMode(1));
            }
            else
            {
                float lk = 64, w1 = (r.width - lk - gx * 2) * 0.5f;
                int ts = GTargetSlot(cur); bool canEq = ts >= 0 && GSlotOpen(ts);
                GBtn(new Rect(r.x, by, w1, 46), cmp != null ? Loc.T("교체 장착") : Loc.T("끼기"), canEq ? 3 : 0, modal, () => GEquipTo(cur, ts));
                var sr = new Rect(r.x + w1 + gx, by, w1, 46); bool sv = GearWorkshop && !cur.locked;
                GBtn(sr, Loc.T("분해") + " +" + KNum.ShortDec(sim.GearScrapValue(cur)), sv ? 2 : 0, modal, () =>
                {
                    double got = sim.GearSalvage(cur.id); if (got > 0) { GFlyMoney(got, sr.center); OrbitSfx.Play("buy", 0.8f); gearSel = 0; GSave(); } else GToast(Loc.T("분해 불가"));
                });
                var lr = new Rect(r.xMax - lk, by, lk, 46);
                GBtn(lr, cur.locked ? Loc.T("잠금") : Loc.T("잠금"), cur.locked ? 4 : 1, modal, () => { sim.GearLock(cur.id, !cur.locked); OrbitSfx.Play("tick", 0.5f); GSave(); });
                if (cur.locked) Padlock(new Vector2(lr.x + 6, lr.y + 5), 1.1f, SkGold);
            }
        }
        /// <summary>단추 — kind 0 꺼짐 · 1 보통 · 2 빨강(분해) · 3 호박(주 단추) · 4 금테(켜짐)</summary>
        void GBtn(Rect b, string t, int kind, bool modal, System.Action go, int size = 16)
        {
            bool hv = !modal && kind > 0 && b.Contains(Event.current.mousePosition);
            Color bg = kind == 3 ? (hv ? new Color(1f, 0.8f, 0.45f) : SkAmber) : kind == 2 && hv ? new Color(0.22f, 0.08f, 0.08f) : kind == 0 ? new Color(0, 0, 0, 0) : hv ? SkTile : new Color(0, 0, 0, 0);
            Color edge = kind == 3 ? SkAmber : kind == 2 ? BlRed : kind == 4 ? SkGold : kind == 0 ? SkLine : hv ? SkGold : SkCanEdge;
            SkRect(b, bg, edge, kind == 0 ? 1 : 2);
            string hx = kind == 3 ? HDark : kind == 2 ? HRed : kind == 4 ? HGold : kind == 0 ? GDim : HInk;
            Lbl(b, Fit("<b>" + Col(hx, t) + "</b>", size, b.width - 12, skC, 10), skC);
            if (!modal && Bt(b, GUIContent.none, GUIStyle.none)) { if (kind > 0) go(); else OrbitSfx.Play("clank", 0.3f, 0.05f, 0f); }
        }

        // ───────────────────────── 보관함 가득 — 새 장비가 기다림 · 골라 분해하면 들어옴
        void GFull(Rect body, bool modal)
        {
            var ev = Event.current; int inbox = sim.S.gearInbox.Count;
            float lw = 596, rx = body.x + 612, rw = body.xMax - rx;
            var wb = new Rect(body.x, body.y, lw, 46); bool full = sim.GearStoredCount >= SweepSim.GearCapacity;
            SkRect(wb, full ? new Color(0.114f, 0.102f, 0.078f) : SkPanel, full ? new Color(0.48f, 0.35f, 0.14f) : SkLine, 1);
            Lbl(new Rect(wb.x + 16, wb.y, 300, wb.height), "<size=18><b>" + Col(full ? HAmber : HInk, full ? Loc.T("보관함 가득") : Loc.T("보관함")) + "</b></size>", skLM);
            Lbl(new Rect(wb.x, wb.y, wb.width - 16, wb.height), "<size=20><b>" + Col(full ? HAmber : HInk, sim.GearStoredCount + " / " + SweepSim.GearCapacity) + "</b></size>", new GUIStyle(skLM) { alignment = TextAnchor.MiddleRight });
            gList.Clear(); var all = sim.GearInventorySorted(); all.Sort((a, b) => { int n = a.rarity.CompareTo(b.rarity); return n != 0 ? n : sim.GearScore(a).CompareTo(sim.GearScore(b)); }); gList.AddRange(all);
            var gr = new Rect(body.x, wb.yMax + 10, lw, body.yMax - wb.yMax - 10); gGridR = gr;
            GGrid(gr, gList, 6, GCompactTile, modal, 7, (it, cr) =>
            {
                bool eqd = GEquipped(it), dim = it.locked || eqd, mark = gearMarks.Contains(it.id);
                GItemTile(cr, it, false, dim, eqd ? Loc.T("장착") : it.locked ? Loc.T("잠금") : null, mark, true);
            });
            // 오른쪽 — 기다리는 새 장비
            var nw = inbox > 0 ? sim.S.gearInbox[0] : null;
            Lbl(new Rect(rx, body.y, rw, 22), "<size=14>" + Col(HGold, inbox > 0 ? string.Format(Loc.T("새 장비 대기 {0}"), inbox) : Loc.T("대기 없음")) + "</size>", skL);
            if (nw != null) { float cw = 260, ch = 320; GCard(new Rect(rx + (rw - cw) / 2, body.y + 26, cw, ch), nw, null); }
            int n2 = 0; double m = 0; foreach (int id in gearMarks) { var it = sim.GearById(id); if (it != null) { n2++; m += sim.GearScrapValue(it); } }
            var b1 = new Rect(rx, body.yMax - 46, rw * 0.62f, 46);
            GBtn(b1, n2 > 0 ? string.Format(Loc.T("분해 {0}개"), n2) + " +" + KNum.ShortDec(m) : Loc.T("분해할 장비 선택"), n2 > 0 ? 2 : 0, modal, () =>
            {
                double got = sim.GearSalvage(new List<int>(gearMarks).ToArray());
                if (got <= 0) { GToast(Loc.T("분해 불가")); return; }
                gearMarks.Clear(); GFlyMoney(got, b1.center); OrbitSfx.Play("buy", 0.8f);
                while (sim.S.gearInbox.Count > 0 && sim.GearClaimInbox(sim.S.gearInbox[0].id)) { }
                gSeenMax = GMaxId(); GSave();
            });
            var b2 = new Rect(b1.xMax + 8, b1.y, rw - b1.width - 8, 46);
            GBtn(b2, Loc.T("새 장비 포기"), nw != null ? 2 : 0, modal, () => { if (sim.GearDiscardInbox(nw.id)) { gSeenMax = GMaxId(); OrbitSfx.Play("tick", 0.5f); GSave(); } }, 14);
        }

        // ───────────────────────── 키 · 시험
        /// <summary>Esc — 깔린 카드 · 작업 화면 · 창 순서로 닫음. 썼으면 true</summary>
        bool GearKeys(UnityEngine.InputSystem.Keyboard kb)
        {
            if (kb == null) return false;
            if (GearOverlayUp)
            {
                if (kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) GOverlayKey();
                return true;
            }
            if (!gearOpen || flow != 3 || !sim.R.over) return false;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (gfxKind != null && gfxBlock) { if (Time.unscaledTime - gfxT0 > 0.6f) gfxKind = null; }
                else if (gearMode == 2 && rfPhase == 1) { }
                else if (gearMode != 0) GSetMode(0);
                else if (gearMulti) { gearMulti = false; gearMarks.Clear(); }
                else GearClose();
                return true;
            }
            return false;
        }
        public void TestGear(int mode, int tab, int sel) { flow = 3; gearOpen = true; gearMode = mode; gearTab = tab; gearSel = sel; gearMulti = false; gearMarks.Clear(); gfxKind = null; rfPhase = 0; rfLine = -1; fuseIds.Clear(); gdItems = null; skMoney = sim.S.cash; gSeenMax = GMaxId(); }   // 에디터 캡처용
        public void TestGearMulti(int n) { gearMulti = true; gearMarks.Clear(); GListFor(gearTab); foreach (var it in gList) { if (gearMarks.Count >= n) break; if (!it.locked) gearMarks.Add(it.id); } }   // 에디터 캡처용
    }
}
