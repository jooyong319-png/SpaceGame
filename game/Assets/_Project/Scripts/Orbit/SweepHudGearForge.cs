using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 11-20 장비 작업 — 강화(+0 → +10 · 실패는 돈만) · 돌파(+10 → 윗등급 + 효과 줄) · 재련(줄 하나 다시 굴림 · 옛 값 유지 가능) · 합성(같은 등급 3~5 → 확률로 윗등급)
    //    시안 그대로 — 확률은 큰 숫자 하나 · 단추 하나 · 왼쪽 격자에서 고름. 연출: 강화 빨려 듦 · 성공 숫자 튐 · 실패 금 · 돌파 금빛 · 재련 슬롯 · 합성 빨려 들어가 뭉침
    public partial class SweepHud
    {
        string gfxKind; float gfxT0; bool gfxBlock, gfxOk; GearItem gfxItem; readonly List<GearItem> gfxMats = new List<GearItem>();
        int rfLine = -1, rfPhase; float rfT0; double rfNewV;
        readonly List<int> fuseIds = new List<int>();

        void GFxStart(string kind, bool block) { gfxKind = kind; gfxT0 = Time.unscaledTime; gfxBlock = block; }
        float GfxT => Time.unscaledTime - gfxT0;
        /// <summary>작업 화면 왼쪽 격자 — 전부 (등급 높은 순 · 낀 것도 포함)</summary>
        void GWorkList(System.Func<GearItem, bool> ok = null)
        {
            gList.Clear(); gList.AddRange(sim.GearInventorySorted());
            gList.Sort((a, b) => { int n = b.rarity.CompareTo(a.rarity); if (n != 0) return n; n = GEquipped(b).CompareTo(GEquipped(a)); return n != 0 ? n : sim.GearScore(b).CompareTo(sim.GearScore(a)); });
        }
        GearItem GWorkSel(System.Func<GearItem, bool> ok)
        {
            var cur = sim.GearById(gearSel);
            if (cur == null || !ok(cur)) { cur = null; foreach (var it in gList) if (ok(it)) { cur = it; break; } gearSel = cur?.id ?? 0; }
            return cur;
        }
        void GPriceBtn(Rect b, string verb, double price, bool on, bool gold, bool modal, System.Action go)
        {
            bool can = on && sim.S.cash >= price;
            string t = can || !on ? verb + "  " + KNum.ShortDec(price) : verb + "  " + KNum.ShortDec(price) + " · " + Loc.T("돈 부족");
            if (gold && can)
            {   // 돌파 — 금빛으로 숨쉬는 단추
                float p = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.5f);
                GUI.color = new Color(SkGold.r, SkGold.g, SkGold.b, 0.25f + 0.3f * p); GUI.DrawTexture(new Rect(b.x - 14, b.y - 12, b.width + 28, b.height + 24), texDisc); GUI.color = Color.white;
                bool hv = !modal && b.Contains(Event.current.mousePosition);
                SkRect(b, hv ? new Color(1f, 0.9f, 0.6f) : SkGold, SkGold, 2); Lbl(b, Fit("<b>" + Col(HDark, t) + "</b>", 20, b.width - 12, skC, 11), skC);
                if (!modal && Bt(b, GUIContent.none, GUIStyle.none)) go();
                return;
            }
            GBtn(b, t, can ? 3 : 0, modal, go, 20);
        }
        /// <summary>빨려 드는 빛 테 (강화) — 바깥에서 카드 테로 줄어듦</summary>
        void GAbsorb(Rect r, Color c, float t)
        {
            if (t < 0 || t > 0.85f) return;
            float k = Mathf.Clamp01(t / 0.65f), s = Mathf.Lerp(1.35f, 1f, k * k), a = t < 0.65f ? k : 1 - (t - 0.65f) / 0.2f;
            for (int i = 0; i < 4; i++)
            {
                float e = s + i * 0.04f; var rr = new Rect(r.center.x - r.width * e / 2, r.center.y - r.height * e / 2, r.width * e, r.height * e);
                Frame(rr, new Color(c.r, c.g, c.b, a * (0.8f - i * 0.18f)), 3);
            }
            GUI.color = new Color(c.r, c.g, c.b, 0.25f * a); GUI.DrawTexture(new Rect(r.x - r.width * 0.2f, r.y - r.height * 0.15f, r.width * 1.4f, r.height * 1.3f), texDisc); GUI.color = Color.white;
        }
        void GSparks(Vector2 c, Color col, float t, int n, float dist, float size = 6)
        {
            if (t < 0 || t > 1 || reduceMotion) return;
            for (int i = 0; i < n; i++)
            {
                float an = (i * 137.5f + n * 11) * Mathf.Deg2Rad, d = dist * (0.6f + 0.4f * ((i * 7) % 5) / 4f) * (1 - (1 - t) * (1 - t));
                GUI.color = new Color(col.r, col.g, col.b, 1 - t); GUI.DrawTexture(new Rect(c.x + Mathf.Cos(an) * d - size / 2, c.y + Mathf.Sin(an) * d - size / 2, size, size), white);
            }
            GUI.color = Color.white;
        }
        void GRays(Vector2 c, Color col, float a, float len = 520)
        {
            if (a <= 0 || reduceMotion) return;
            float rot = Time.unscaledTime * 14;
            for (int i = 0; i < 20; i++) { float an = (i * 18 + rot) * Mathf.Deg2Rad; var d = new Vector2(Mathf.Cos(an), Mathf.Sin(an)); Line(c + d * 30, c + d * len, new Color(col.r, col.g, col.b, 0.08f * a), 24); }
        }
        void GFlash(float t, float at, float len = 1.0f)
        {
            float k = (t - at) / len; if (k < 0 || k > 1 || reduceMotion) return;
            float a = k < 0.12f ? k / 0.12f * 0.45f : 0.45f * (1 - (k - 0.12f) / 0.88f);
            GUI.color = new Color(1f, 0.95f, 0.78f, a); GUI.DrawTexture(new Rect(-4, -oy - 4, vw + 8, RefH + oy * 2 + 8), white); GUI.color = Color.white;
        }

        // ───────────────────────── 강화 · 돌파
        void GForgeEnhance(Rect body, bool modal)
        {
            GWorkList(); var cur = GWorkSel(_ => true);
            var gr = new Rect(body.x, body.y, 400, body.height); gGridR = gr;
            GGrid(gr, gList, 5, 84, modal, 4, (it, cr) => GItemTile(cr, it, it == cur, false, GEquipped(it) ? Loc.T("장착") : null, false, true));
            if (cur == null) return;
            float ax = body.x + 416, aw = body.xMax - ax, t = GfxT; string fk = gfxItem == cur ? gfxKind : null;
            bool max = cur.enhance >= 10, top = cur.rarity >= 3;
            float cw = 226, ch = 296, gap = 46;
            bool next = !(max && top);
            float tot = next ? cw * 2 + gap : cw, cx = ax + (aw - tot) / 2, cy = body.y + 8;
            var r1 = new Rect(cx, cy, cw, ch);
            if (fk == "fail" && t > 0.75f && t < 1.3f && !reduceMotion) { float q = (t - 0.75f) / 0.55f; r1.x += Mathf.Sin(q * 40) * 6 * (1 - q); }
            if (fk == "break") GRays(r1.center, SkGold, Mathf.Clamp01((t - 0.3f) / 0.4f) * Mathf.Clamp01((2.6f - t) / 0.6f));
            GCard(r1, cur, null);
            if (fk == "ok" || fk == "break") GAbsorb(r1, SkGold, t); else if (fk == "fail") GAbsorb(r1, BlRed, t);
            if (fk == "fail" && t > 0.75f && t < 1.7f)
            {   // 금 — 빨간 선이 잠깐
                float a = t < 0.95f ? (t - 0.75f) / 0.2f : 1 - (t - 0.95f) / 0.75f; var red = new Color(1f, 0.42f, 0.37f, a);
                Vector2 P(float x, float y) => new Vector2(r1.x + r1.width * x, r1.y + r1.height * y);
                Vector2[] crack = { P(0.32f, 0.05f), P(0.37f, 0.2f), P(0.29f, 0.35f), P(0.41f, 0.5f), P(0.34f, 0.7f), P(0.42f, 0.95f) };
                var dark = new Color(0.08f, 0.02f, 0.02f, a * 0.9f);
                for (int i = 0; i + 1 < crack.Length; i++) { Line(crack[i], crack[i + 1], dark, 5f); Line(crack[i], crack[i + 1], red, 2.4f); }
                Line(P(0.41f, 0.5f), P(0.62f, 0.58f), dark, 4f); Line(P(0.41f, 0.5f), P(0.62f, 0.58f), red, 2f); Line(P(0.62f, 0.58f), P(0.7f, 0.8f), red, 1.8f);
                GUI.color = new Color(1f, 0.3f, 0.25f, 0.12f * a); GUI.DrawTexture(r1, white); GUI.color = Color.white;
            }
            if ((fk == "ok") && t > 0.7f && t < 1.6f)
            {   // 성공 — 새 +N 이 튐
                float q = (t - 0.7f) / 0.9f, s = q < 0.35f ? Mathf.Lerp(0.4f, 1.8f, q / 0.35f) : Mathf.Lerp(1.8f, 1f, Mathf.Clamp01((q - 0.35f) / 0.3f));
                float a = q < 0.8f ? 1 : 1 - (q - 0.8f) / 0.2f;
                string pt = "<size=" + Mathf.RoundToInt(44 * s) + "><b>" + Col(HGold, "+" + cur.enhance) + "</b></size>";
                var pc0 = new Vector2(r1.x + r1.width * 0.26f, r1.y + r1.height * 0.2f);
                GUI.color = new Color(1, 1, 1, a); Lbl(new Rect(pc0.x - 80, pc0.y - 50, 160, 100), pt, skC); GUI.color = Color.white;
                GSparks(pc0, SkGold, (t - 0.75f) / 0.8f, 12, 120);
            }
            if (fk == "break") { GSparks(r1.center, SkGold, (t - 0.6f) / 1.1f, 26, 240, 7); GFlash(t, 0.55f, 0.9f); }
            if (next)
            {
                Lbl(new Rect(r1.xMax, cy + ch / 2 - 20, gap, 40), "<size=24>" + Col(HDim, "▶") + "</size>", skC);
                var r2 = new Rect(r1.xMax + gap, cy, cw, ch);
                if (max) GCard(r2, cur, null, 0.92f, 0, cur.rarity + 1, true);
                else GCard(r2, cur, null, 0.92f, cur.enhance + 1);
            }
            // 결과 글
            if (fk != null && t > 0.85f && t < 2.8f)
            {
                float a = Mathf.Clamp01((t - 0.85f) / 0.2f) * Mathf.Clamp01((2.8f - t) / 0.4f);
                string rt = fk == "ok" ? Col(UpHex.TrimStart('#'), Loc.T("성공")) : fk == "fail" ? Col(HRed, Loc.T("실패")) : Col(HGold, Loc.T("돌파"));
                GUI.color = new Color(1, 1, 1, a); Lbl(new Rect(ax, cy + ch + 4, aw, 40), "<size=30><b>" + rt + "</b></size>", skC); GUI.color = Color.white;
            }
            // 확률 · 단추
            float yb = body.yMax - 76;
            int pct = max ? 100 : Mathf.RoundToInt((float)SweepSim.GearEnhanceOdds[Mathf.Clamp(cur.enhance, 0, 9)] * 100);
            string pc = pct >= 90 ? UpHex.TrimStart('#') : pct >= 60 ? HAmber : HRed;
            if (next) Lbl(new Rect(ax, yb, aw / 2 - 20, 70), "<size=64><b>" + Col(pc, pct + "%") + "</b></size>", new GUIStyle(skLM) { alignment = TextAnchor.MiddleRight });
            var b = new Rect(ax + aw / 2 + 4, yb + 8, 250, 56);
            if (!next) { b.x = ax + (aw - 250) / 2; GBtn(b, Loc.T("최대"), 0, modal, () => { }, 20); return; }
            if (max) GPriceBtn(b, Loc.T("돌파"), sim.GearBreakPrice(cur), true, true, modal, () =>
            {
                if (!sim.GearBreakthrough(cur.id)) { GToast(Loc.T("돈 부족")); return; }
                gfxItem = cur; GFxStart("break", false); OrbitSfx.Play("launch", 0.7f); OrbitSfx.Play("supply", 0.8f); game.shake = Mathf.Max(game.shake, 0.12f); GSave();
            });
            else GPriceBtn(b, Loc.T("강화"), sim.GearEnhancePrice(cur), true, false, modal, () =>
            {
                var res = sim.GearEnhance(cur.id);
                if (res == null) { GToast(Loc.T("돈 부족")); return; }
                gfxItem = cur; GFxStart(res.Value ? "ok" : "fail", false);
                if (res.Value) OrbitSfx.Play("buy", 0.85f, 0.01f, 0.12f); else OrbitSfx.Play("clank", 0.6f, 0.04f, 0f);
                skSpentTxt = null; GSave();
            });
        }

        // ───────────────────────── 재련
        void GForgeReforge(Rect body, bool modal)
        {
            var ev = Event.current; var S = sim.S;
            GWorkList();
            if (S.gearReforgeId != 0) { gearSel = S.gearReforgeId; rfLine = S.gearReforgeLine; if (rfPhase == 0) rfPhase = 2; rfNewV = S.gearReforgeValue; }
            var cur = GWorkSel(it => it.lines.Count > 0);
            var gr = new Rect(body.x, body.y, 400, body.height); gGridR = gr;
            GGrid(gr, gList, 5, 84, modal, 5, (it, cr) => GItemTile(cr, it, it == cur, it.lines.Count == 0, GEquipped(it) ? Loc.T("장착") : null, false, true));
            if (cur == null) { var er = new Rect(body.x + 416, body.y + 8, 300, 100); SkDash(er, new Color(0.2f, 0.26f, 0.36f)); Lbl(er, Col(HDim, Loc.T("효과 줄 있는 장비 없음")), skC); return; }
            if (rfLine >= cur.lines.Count) rfLine = -1;
            float t = Time.unscaledTime - rfT0;
            if (rfPhase == 1 && t >= 1.3f) { rfPhase = 2; OrbitSfx.Play("buy", 0.7f, 0.01f, 0.1f); }
            string over = null; bool green = false;
            if (rfLine >= 0 && rfPhase == 1)
            {   // 슬롯 — 값이 빠르게 돈다
                var ln = cur.lines[rfLine]; int tick = Mathf.FloorToInt(t / 0.07f);
                float f = 0.45f + ((tick * 37) % 23) / 23f * 1.2f;
                over = SweepSim.GearLineText(cur.kind, new GearLine { key = ln.key, value = System.Math.Max(ln.value * f, 0.001) });
                over = Col(HGold, over);
            }
            else if (rfLine >= 0 && rfPhase == 2) { over = SweepSim.GearLineText(cur.kind, new GearLine { key = cur.lines[rfLine].key, value = rfNewV }); green = true; }
            float mx = body.x + 416, cw = 250, ch = 328;
            var cr0 = new Rect(mx, body.y + 8, cw, ch);
            GCard(cr0, cur, null, 1, -1, -1, false, rfLine, over, green);
            if (rfPhase == 0 && !modal && ev.type == EventType.MouseDown && ev.button == 0)
                for (int i = 0; i < gLineR.Count; i++) if (gLineR[i].Contains(ev.mousePosition)) { rfLine = i; OrbitSfx.Play("tick", 0.45f); ev.Use(); break; }
            if (rfPhase == 0) for (int i = 0; i < gLineR.Count; i++) if (i != rfLine && gLineR[i].Contains(ev.mousePosition)) Frame(gLineR[i], SkLine, 1);
            if (cur.rarity == 3) Lbl(new Rect(mx, cr0.yMax + 8, cw, 18), "<size=12>" + Col("6b7890", Loc.T("고유 효과는 재련 불가")) + "</size>", skC);
            // 오른쪽
            float rx = cr0.xMax + 22, rw = body.xMax - rx, y = body.y + 8;
            if (rfPhase == 2 && rfLine >= 0)
            {
                var ln = cur.lines[rfLine];
                string nt = SweepSim.GearLineText(cur.kind, new GearLine { key = ln.key, value = rfNewV }), ot = SweepSim.GearLineText(cur.kind, ln);
                string dd = GDelta(cur.kind, ln.key, rfNewV - ln.value) ?? Col(HDim, Loc.T("같음"));
                Lbl(new Rect(rx, y, rw, 22), "<size=14>" + Col(HDim, Loc.T("하나 선택")) + "</size>", skL); y += 28;
                bool Opt(Rect o, string main, string sub, bool nw)
                {
                    bool hv = !modal && o.Contains(ev.mousePosition);
                    SkRect(o, hv ? SkTile : SkPanel, nw ? new Color(0.48f, 0.95f, 0.61f) : hv ? SkGold : SkLine, 2);
                    Lbl(new Rect(o.x + 16, o.y + 10, o.width - 32, 30), Fit("<b>" + Col(nw ? UpHex.TrimStart('#') : HInk, main) + "</b>", 20, o.width - 32, skL, 11), skL);
                    Lbl(new Rect(o.x + 16, o.y + 42, o.width - 32, 20), Fit(sub, 13, o.width - 32, skL, 9), skL);
                    return !modal && Bt(o, GUIContent.none, GUIStyle.none);
                }
                if (Opt(new Rect(rx, y, rw, 72), nt, Col(HDim, Loc.T("새 값")) + "  " + dd, true)) { sim.GearReforgeResolve(true); rfPhase = 0; OrbitSfx.Play("buy", 0.8f); GSave(); return; }
                y += 84;
                if (Opt(new Rect(rx, y, rw, 72), ot, Col(HDim, Loc.T("옛 값 유지")), false)) { sim.GearReforgeResolve(false); rfPhase = 0; OrbitSfx.Play("tick", 0.6f); GSave(); return; }
                return;
            }
            if (rfLine < 0) { var sb = new Rect(rx, y, rw, 96); SkDash(sb, new Color(0.24f, 0.31f, 0.43f)); Lbl(sb, Col(HDim, Loc.T("효과 줄 선택")), skC); y += 108; }
            else { Lbl(new Rect(rx, y, rw, 20), "<size=13>" + Col(HDim, Loc.T("고른 줄")) + "</size>", skL); Lbl(new Rect(rx, y + 30, rw, 44), Fit("<b>" + (over ?? Col(HInk, SweepSim.GearLineText(cur.kind, cur.lines[rfLine]))) + "</b>", 26, rw, skC, 12), skC); y += 108; }
            var b = new Rect(rx, y, rw, 56);
            if (rfPhase == 1) { GBtn(b, Loc.T("재련 중"), 0, true, () => { }, 20); return; }
            GPriceBtn(b, Loc.T("재련"), sim.GearReforgePrice(cur), rfLine >= 0, false, modal, () =>
            {
                var nl = sim.GearReforgePreview(cur.id, rfLine);
                if (nl == null) { GToast(Loc.T("돈 부족")); return; }
                rfNewV = nl.value; rfPhase = 1; rfT0 = Time.unscaledTime; OrbitSfx.Play("tick", 0.6f); GSave();
            });
        }

        // ───────────────────────── 합성
        bool FuseCanAdd(GearItem it)
        {
            if (it == null || GEquipped(it) || it.locked || it.rarity >= 3 || fuseIds.Contains(it.id) || fuseIds.Count >= 5) return false;
            var f = fuseIds.Count > 0 ? sim.GearById(fuseIds[0]) : null; return f == null || f.rarity == it.rarity;
        }
        void FuseAdd(GearItem it)
        {
            if (FuseCanAdd(it)) { fuseIds.Add(it.id); OrbitSfx.Play("tick", 0.45f); return; }
            GToast(GEquipped(it) ? Loc.T("낀 장비 제외") : it.locked ? Loc.T("잠금 장비 제외") : it.rarity >= 3 ? Loc.T("전설은 합성 불가") : fuseIds.Count >= 5 ? Loc.T("최대 5개") : Loc.T("같은 등급만"));
        }
        static int GGroup(GearItem it) => it.kind < SweepSim.GearSubFirst ? 0 : it.kind < SweepSim.GearPartFirst ? 1 : it.kind - 11;
        void GForgeFuse(Rect body, bool modal)
        {
            fuseIds.RemoveAll(id => { var it = sim.GearById(id); return it == null || GEquipped(it) || it.locked; });
            if (gfxKind == "fuse") { GFuseFx(body); return; }
            GWorkList();
            var gr = new Rect(body.x, body.y, 560, body.height); gGridR = gr;
            GGrid(gr, gList, 7, 80, modal, 6, (it, cr) =>
            {
                bool inn = fuseIds.Contains(it.id), ok = FuseCanAdd(it);
                GItemTile(cr, it, false, !inn && !ok, GEquipped(it) ? Loc.T("장착") : it.locked ? Loc.T("잠금") : null, false, true, 1);
                if (inn) { SkFill(cr, new Color(0.02f, 0.03f, 0.05f, 0.72f)); SkDash(cr, SkGold); var tg = new Rect(cr.center.x - 24, cr.y + 4, 48, 18); SkFill(tg, SkGold); Lbl(tg, "<size=12><b>" + Col(HDark, Loc.T("재료")) + "</b></size>", skC); }
            });
            float rx = body.x + 576, rw = body.xMax - rx, y = body.y;
            var mats = new List<GearItem>(); foreach (int id in fuseIds) mats.Add(sim.GearById(id));
            int n = mats.Count, rar = n > 0 ? mats[0].rarity : -1;
            // 틀 다섯
            float sw = (rw - 4 * 8) / 5, sh = 80; gFuseDropR = new Rect(rx - 8, y - 8, rw + 16, sh + 16);
            bool drag = gDragId != 0;
            for (int i = 0; i < 5; i++)
            {
                var fr = new Rect(rx + i * (sw + 8), y, sw, sh);
                if (i < n)
                {
                    GItemTile(fr, mats[i], false, false, null, false, true);
                    if (!modal && Bt(fr, GUIContent.none, GUIStyle.none)) { fuseIds.Remove(mats[i].id); OrbitSfx.Play("tick", 0.4f); }
                }
                else
                {
                    SkFill(fr, new Color(0.05f, 0.07f, 0.11f)); SkDash(fr, drag ? SkGold : i < 3 ? new Color(0.29f, 0.36f, 0.53f) : new Color(0.17f, 0.23f, 0.35f));
                    Lbl(fr, "<size=22>" + Col(i < 3 ? "4a5c86" : "2c3a5a", "+") + "</size>", skC);
                }
            }
            y += sh + 16;
            // 등급 방향
            {
                string ra = rar < 0 ? Col(HDim, "?") : Col(RarHex(rar), GRar(rar)), rb = rar < 0 ? "" : Col(RarHex(Mathf.Min(3, rar + 1)), GRar(Mathf.Min(3, rar + 1)));
                string dt = rar < 0 ? ra : ra + "  " + Col(HDim, "→") + "  " + rb;
                Lbl(new Rect(rx, y, rw, 28), "<size=18><b>" + dt + "</b></size>", skC); y += 30;
            }
            int pct = rar < 0 ? 0 : Mathf.RoundToInt((float)sim.GearFusionChance(rar, n) * 100);
            string ph = pct <= 0 ? "2c3a5a" : RarHex(Mathf.Min(3, rar + 1));
            Lbl(new Rect(rx, y, rw, 110), "<size=96><b>" + Col(ph, pct + "%") + "</b></size>", skC); y += 112;
            if (rar >= 0)
            {   // 보정 — 실패할수록 오름
                int fails = Mathf.Clamp(sim.S.gearFusionFails[Mathf.Clamp(rar, 0, 2)], 0, 99);
                Lbl(new Rect(rx, y, 50, 18), "<size=13>" + Col(HDim, Loc.T("보정")) + "</size>", skL);
                float bx = rx + 54, bw = rw - 54 - 56, segW = (bw - 5 * 4) / 6;
                for (int i = 0; i < 6; i++) { var sr = new Rect(bx + i * (segW + 4), y + 3, segW, 12); SkRect(sr, i < fails ? SkGold : SkBox, i < fails ? SkGold : SkLine, 1); }
                Lbl(new Rect(rx, y, rw, 18), "<size=13><b>" + Col(HGold, fails > 0 ? "+" + fails * 10 + "%" : "") + "</b></size>", skR);
            }
            y += 30;
            if (n > 0)
            {
                bool same = true; foreach (var m in mats) if (GGroup(m) != GGroup(mats[0])) same = false;
                string gname = !same ? Loc.T("무작위") : GGroup(mats[0]) == 0 ? Loc.T("주포") : GGroup(mats[0]) == 1 ? Loc.T("보조 무기") : Parts.SlotName[GGroup(mats[0]) - 2];
                Lbl(new Rect(rx, y, rw, 22), "<size=15>" + Col(HDim, Loc.T("결과")) + "  " + Col(HInk, "<b>" + gname + "</b>") + "</size>", skC);
            }
            var b = new Rect(rx, body.yMax - 56, rw, 56);
            GBtn(b, n >= 3 ? Loc.T("합성") : string.Format(Loc.T("재료 {0}/3"), n), n >= 3 ? 3 : 0, modal, () => DoFuse(), 20);
        }
        void DoFuse()
        {
            var ids = fuseIds.ToArray(); int rar = sim.GearById(ids[0]).rarity;
            gfxMats.Clear(); foreach (int id in ids) { var it = sim.GearById(id); gfxMats.Add(new GearItem { id = it.id, kind = it.kind, rarity = it.rarity, level = it.level, enhance = it.enhance, template = it.template, lines = new List<GearLine>(it.lines) }); }
            var res = sim.GearFuse(ids);
            if (res == null) { GToast(Loc.T("합성 불가")); return; }
            fuseIds.Clear(); gfxItem = res; gfxOk = res.rarity > rar; gSeenMax = GMaxId();
            GFxStart("fuse", true); OrbitSfx.Play("tick", 0.7f); GSave();
        }
        /// <summary>합성 연출 — 재료가 돌며 가운데로 빨려 듦 → 뭉침이 떨림 → 고리 · 결과 카드 (성공은 등급 빛 · 전설은 빛살 · 번쩍 · 흔들림)</summary>
        void GFuseFx(Rect body)
        {
            float t = GfxT; var res = gfxItem; if (res == null) { gfxKind = null; return; }
            var c = new Vector2(body.center.x, body.y + body.height * 0.46f);
            bool leg = gfxOk && res.rarity == 3; var rc = gfxOk ? RarCol[res.rarity] : new Color(0.6f, 0.64f, 0.7f);
            SkFill(new Rect(body.x - 4, body.y - 4, body.width + 8, body.height + 8), new Color(0.02f, 0.03f, 0.05f, 0.85f));
            if (leg) GRays(c, SkGold, Mathf.Clamp01((t - 2.15f) / 0.6f), 560);
            int n = gfxMats.Count;
            for (int i = 0; i < n; i++)
            {
                float d = i * 0.07f, k = Mathf.Clamp01((t - d) / 1.5f); if (k >= 1) continue;
                float an = i / (float)n * Mathf.PI * 2 - Mathf.PI / 2 + k * k * 3.2f, e = k < 0.15f ? 1 : 1 - (k - 0.15f) / 0.85f * 0.9f, ee = e * e;
                var p = c + new Vector2(Mathf.Cos(an) * 330 * ee, Mathf.Sin(an) * 150 * ee);
                float sz = Mathf.Lerp(0.2f, 1, Mathf.Sqrt(e)), a = k < 0.12f ? k / 0.12f : k > 0.85f ? (1 - k) / 0.15f : 1;
                GItemTile(new Rect(p.x - 46 * sz, p.y - 52 * sz, 92 * sz, 104 * sz), gfxMats[i], false, false, null, false, true, a);
            }
            if (t > 1.3f && t < 2.35f)
            {   // 뭉침 — 커지며 떨림
                float q = (t - 1.3f) / 1.05f, s = q < 0.25f ? q / 0.25f : 1 + 0.15f * (q - 0.25f) / 0.75f, a = q < 0.85f ? 1 : (1 - q) / 0.15f;
                var off = reduceMotion ? Vector2.zero : new Vector2(Mathf.Sin(t * 70) * 5 * q, Mathf.Cos(t * 53) * 3 * q);
                var lr = new Rect(c.x - 45 * s + off.x, c.y - 56 * s + off.y, 90 * s, 112 * s);
                GUI.color = new Color(rc.r, rc.g, rc.b, 0.55f * a); GUI.DrawTexture(new Rect(lr.x - 40, lr.y - 40, lr.width + 80, lr.height + 80), texDisc);
                SkFill(lr, new Color(0.11f, 0.16f, 0.29f, a));
                for (float yy = lr.y + 4; yy < lr.yMax - 4; yy += 8) SkFill(new Rect(lr.x + 3, yy, lr.width - 6, 3), new Color(0.09f, 0.13f, 0.23f, a));
                Frame(lr, new Color(rc.r, rc.g, rc.b, a), 3);
            }
            if (t > 2.15f && t < 2.95f)
            {   // 고리
                float q = (t - 2.15f) / 0.8f, R = Mathf.Lerp(10, gfxOk ? (leg ? 520 : 300) : 110, q);
                GUI.color = new Color(rc.r, rc.g, rc.b, 1 - q); GUI.DrawTexture(new Rect(c.x - R, c.y - R, R * 2, R * 2), texRing); GUI.color = Color.white;
            }
            if (gfxOk) GSparks(c, rc, (t - 2.15f) / 1.2f, leg ? 32 : res.rarity == 2 ? 18 : 10, leg ? 300 : 200, 7);
            if (leg) { GFlash(t, 2.15f, 1.1f); if (t > 2.15f && t < 2.2f) game.shake = Mathf.Max(game.shake, 0.15f); }
            if (t > 2.15f)
            {
                float q = Mathf.Clamp01((t - 2.15f) / 0.6f), s = q < 0.7f ? Mathf.Lerp(0.3f, 1.08f, q / 0.7f) : Mathf.Lerp(1.08f, 1f, (q - 0.7f) / 0.3f);
                float cw = 236 * s, ch = 310 * s;
                GCard(new Rect(c.x - cw / 2, c.y - ch / 2, cw, ch), res, null, Mathf.Clamp01(q * 2));
            }
            if (t > 2.5f)
            {
                float a = Mathf.Clamp01((t - 2.5f) / 0.3f);
                GUI.color = new Color(1, 1, 1, a); Lbl(new Rect(body.x, body.yMax - 76, body.width, 32), "<size=24><b>" + (gfxOk ? Col(RarHex(res.rarity), Loc.T("합성 성공")) : Col(HDim, Loc.T("합성 실패"))) + "</b></size>", skC); GUI.color = Color.white;
                var b = new Rect(body.center.x - 90, body.yMax - 40, 180, 40);
                GBtn(b, Loc.T("확인"), 1, false, () => { gfxKind = null; if (res.isNew) sim.GearSeen(res.id); });
            }
            if (t > 0.1f && t < 0.15f) OrbitSfx.Play("tick", 0.5f, 0.3f, 0.05f);
        }

        // ───────────────────────── 시험
        public void TestGearEnhanceFx(bool ok) { gfxItem = sim.GearById(gearSel); GFxStart(ok ? "ok" : "fail", false); if (ok && gfxItem != null && gfxItem.enhance < 10) gfxItem.enhance++; }   // 에디터 캡처용
        public void TestGearBreak() { var it = sim.GearById(gearSel); if (it == null) return; sim.S.cash = System.Math.Max(sim.S.cash, sim.GearBreakPrice(it) + 1); if (sim.GearBreakthrough(it.id)) { gfxItem = it; GFxStart("break", false); } }   // 에디터 캡처용
        public void TestGearReforgeLine(int i) { rfLine = i; rfPhase = 0; }   // 에디터 캡처용
        public void TestGearReforgeRoll() { var it = sim.GearById(gearSel); if (it == null || rfLine < 0) return; var nl = sim.GearReforgePreview(it.id, rfLine); if (nl != null) { rfNewV = nl.value; rfPhase = 1; rfT0 = Time.unscaledTime; } }   // 에디터 캡처용
        public void TestGearReforgeKeep() { if (sim.S.gearReforgeId != 0) sim.GearReforgeResolve(false); rfPhase = 0; }   // 에디터 캡처용
        public void TestGearFuseAdd(int[] ids) { fuseIds.Clear(); foreach (int id in ids) { var it = sim.GearById(id); if (FuseCanAdd(it)) fuseIds.Add(id); } }   // 에디터 캡처용
        public void TestGearFuse(bool five) { if (five && fuseIds.Count > 0) { foreach (var it in sim.S.gear) if (fuseIds.Count < 5 && FuseCanAdd(it)) fuseIds.Add(it.id); } if (fuseIds.Count >= 3) DoFuse(); }   // 에디터 캡처용 · 다섯이면 확정
        public void TestGearFxEnd() { gfxKind = null; gdItems = null; }   // 에디터 캡처용
    }
}
