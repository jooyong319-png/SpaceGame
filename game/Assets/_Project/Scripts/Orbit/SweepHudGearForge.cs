using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 장비 작업 — 강화(+0 → +10 · 실패는 돈만) · 돌파(+10 → 윗등급 + 효과 줄) · 재련(줄 하나 다시 굴림 · 옛 값 유지 가능) · 합성(같은 등급 3~5 → 확률로 윗등급)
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
                bool hv = !modal && b.Contains(Mp);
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
            int frame = Mathf.Clamp(Mathf.FloorToInt(t * 4), 0, 3);
            var tex = GTex("fx_spark_" + frame);
            if (tex == null) return;
            float span = dist * (0.85f + 0.3f * t), a = Mathf.Clamp01(t * 5) * Mathf.Clamp01((1 - t) * 3);
            GUI.color = new Color(1, 1, 1, a * Mathf.Clamp01(n / 18f));
            GUI.DrawTexture(new Rect(c.x - span, c.y - span, span * 2, span * 2), tex);
            GUI.color = Color.white;
        }
        Vector2 GFailSparkPos(Rect r, int i, float t)
        {
            float angle = (i + 0.35f) * Mathf.PI * 2f / 10f;
            var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var tangent = new Vector2(-dir.y, dir.x);
            float edge = Mathf.Min(r.width * 0.5f / Mathf.Max(0.01f, Mathf.Abs(dir.x)), r.height * 0.5f / Mathf.Max(0.01f, Mathf.Abs(dir.y)));
            if (t <= 0.26f)
            {
                float q = Mathf.Clamp01(t / 0.26f);
                return r.center + dir * (edge + 76f * (1f - q * q));
            }
            float bounce = Mathf.Clamp01((t - 0.26f) / 0.42f);
            float spread = (i % 2 == 0 ? 1f : -1f) * (14f + i % 3 * 5f);
            return r.center + dir * (edge + 66f * (1f - (1f - bounce) * (1f - bounce))) + tangent * (spread * bounce);
        }
        void GFailSparks(Rect r, float t)
        {
            if (t < 0 || t >= 0.68f || reduceMotion) return;
            int frame = Mathf.Clamp(Mathf.FloorToInt(t * 12), 0, 3);
            var tex = GTex("fx_spark_" + frame);
            if (tex == null) return;
            float fade = Mathf.Clamp01(t / 0.07f) * Mathf.Clamp01((0.68f - t) / 0.22f);
            for (int i = 0; i < 10; i++)
            {
                var pos = GFailSparkPos(r, i, t);
                for (int j = 3; j >= 1; j--)
                {
                    var trail = GFailSparkPos(r, i, Mathf.Max(0, t - j * 0.024f));
                    float w = 2.5f - j * 0.4f;
                    GUI.color = new Color(0.56f, 0.72f, 0.82f, fade * (0.21f - j * 0.04f));
                    GUI.DrawTexture(new Rect(trail.x - w * 0.5f, trail.y - w * 0.5f, w, w), white);
                }
                GUI.color = new Color(0.68f, 0.83f, 0.92f, fade * 0.88f);
                GUI.DrawTexture(new Rect(pos.x - 42f, pos.y - 42f, 84f, 84f), tex);
                GUI.color = new Color(0.8f, 0.92f, 1f, fade);
                GUI.DrawTexture(new Rect(pos.x - 2f, pos.y - 2f, 4f, 4f), white);
            }
            GUI.color = Color.white;
        }
        void GRays(Vector2 c, Color col, float a, float len = 520)
        {
            if (a <= 0) return;
            var tex = GTex("fx_ray_gold"); if (tex == null) return;
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(reduceMotion ? 0 : Time.unscaledTime * 7, c);
            GUI.color = new Color(1, 1, 1, 0.48f * a);
            GUI.DrawTexture(new Rect(c.x - len, c.y - len, len * 2, len * 2), tex);
            GUI.color = Color.white; GUI.matrix = matrix;
        }
        void GRing(Vector2 c, int rarity, float q, float radius, float alpha = 1)
        {
            if (q < 0 || q > 1) return;
            var tex = GTex("fx_ring_" + Mathf.Clamp(rarity, 0, 3)); if (tex == null) return;
            float r = Mathf.Lerp(16, radius, q);
            GUI.color = new Color(1, 1, 1, (1 - q) * alpha);
            GUI.DrawTexture(new Rect(c.x - r, c.y - r, r * 2, r * 2), tex);
            GUI.color = Color.white;
        }
        // ───────────────────────── 강화 · 돌파
        void GForgeEnhance(Rect body, bool modal)
        {
            GWorkList(); var cur = GWorkSel(_ => true);
            var gr = new Rect(body.x, body.y, 400, body.height); gGridR = gr;
            GGrid(gr, gList, 5, GWorkTile, modal, 4, (it, cr) => GItemTile(cr, it, it == cur, false, GEquipped(it) ? Loc.T("장착") : null, false, true));
            if (cur == null) return;
            float ax = body.x + 416, aw = body.xMax - ax, t = GfxT; string fk = gfxItem == cur ? gfxKind : null;
            bool max = cur.enhance >= 10, top = cur.rarity >= 3;
            float cw = 226, ch = 314, gap = 46;
            bool next = !(max && top);
            float tot = next ? cw * 2 + gap : cw, cx = ax + (aw - tot) / 2, cy = body.y + 8;
            var r1 = new Rect(cx, cy, cw, ch);
            if (fk == "break") GRays(r1.center, SkGold, 0.35f * Mathf.Clamp01((t - 0.3f) / 0.4f) * Mathf.Clamp01((2.2f - t) / 0.4f), 108);
            if (fk == "ok") GSparks(new Vector2(r1.center.x, r1.y + r1.height * 0.65f), SkGold, (t - 0.7f) / 1.0f, 12, 80);
            if (fk == "break") GSparks(new Vector2(r1.center.x, r1.y + r1.height * 0.65f), SkGold, (t - 0.6f) / 1.1f, 16, 95, 7);
            if (fk == "ok" || fk == "break") GAbsorb(r1, SkGold, t);
            var card = r1;
            if (fk == "fail" && t < 0.8f)
            {
                float press = Mathf.Clamp01(1f - Mathf.Abs((t - 0.32f) / 0.07f));
                float scale = 1f - 0.06f * press;
                float shake = 0f;
                if (t >= 0.27f && t < 0.49f)
                {
                    float q = (t - 0.27f) / 0.22f;
                    shake = 3f * Mathf.Sin(q * Mathf.PI * 4f) * Mathf.Sin(q * Mathf.PI);
                }
                card = new Rect(r1.center.x - cw * scale * 0.5f + shake, r1.center.y - ch * scale * 0.5f, cw * scale, ch * scale);
            }
            GCard(card, cur, null);
            if (fk == "fail" && t < 0.8f)
            {
                float cool = Mathf.Clamp01((t - 0.26f) / 0.04f) * Mathf.Clamp01((0.56f - t) / 0.07f);
                if (cool > 0) Frame(card, new Color(0.38f, 0.47f, 0.54f, cool * 0.9f), 6);
                float flash = Mathf.Clamp01((t - 0.25f) / 0.015f) * Mathf.Clamp01((0.35f - t) / 0.085f);
                if (flash > 0) Frame(new Rect(card.x - 3f, card.y - 3f, card.width + 6f, card.height + 6f), new Color(0.68f, 0.83f, 0.91f, flash * 0.85f), 3);
                GFailSparks(r1, t);
            }
            if (fk == "fail" && t >= 0.29f && t < 2.2f)
            {   // 실패 글 · 단계는 그대로 (돈만 나감) · 크고 밝게 오래 (작고 어두워 확률 · 단추에 묻혔다 11-22)
                float a = Mathf.Clamp01((t - 0.29f) / 0.05f) * Mathf.Clamp01((2.2f - t) / 0.4f), rise = 10f * (1f - Mathf.Clamp01((t - 0.29f) / 0.3f));
                GUI.color = new Color(1f, 1f, 1f, a);
                string ft = "<size=22><b>" + Col(HRed, Loc.T("실패")) + "</b></size>  <size=18><b>" + Col(HInk, string.Format(Loc.T("+{0} 유지"), cur.enhance)) + "</b></size>" + "<size=16>" + Col(GDim, " · " + Loc.T("비용만 소모")) + "</size>";   // 오르브는 나감 (Sim GearEnhance) · 단계만 말해 비용이 안 보였다 (검수 2차 11-22)
                Lbl(new Rect(ax, r1.yMax + 6f + rise, aw, 34f), ft, skC);
                GUI.color = Color.white;
            }
            if ((fk == "ok") && t > 0.7f && t < 1.6f)
            {   // 성공 — 새 +N 이 튐
                float q = (t - 0.7f) / 0.9f, s = q < 0.35f ? Mathf.Lerp(0.4f, 1.8f, q / 0.35f) : Mathf.Lerp(1.8f, 1f, Mathf.Clamp01((q - 0.35f) / 0.3f));
                float a = q < 0.8f ? 1 : 1 - (q - 0.8f) / 0.2f;
                string pt = "<size=" + Mathf.RoundToInt(20 * s) + "><b>" + Col(HGold, Loc.T("강화")) + "</b></size> <size=" + Mathf.RoundToInt(44 * s) + "><b>" + Col(HGold, "+" + cur.enhance) + "</b></size>";   // 「+6」 만으론 무슨 수치인지 몰랐다 → 강화 단계 (11-22)
                var pc0 = new Vector2(r1.x + r1.width * 0.5f, r1.y + r1.height * 0.64f);
                GUI.color = new Color(1, 1, 1, a); Lbl(new Rect(pc0.x - 160, pc0.y - 50, 320, 100), pt, skC); GUI.color = Color.white;
            }
            if (next)
            {
                Lbl(new Rect(r1.xMax, cy + ch / 2 - 20, gap, 40), "<size=24>" + Col(GDim, "▶") + "</size>", skC);
                var r2 = new Rect(r1.xMax + gap, cy, cw, ch);
                if (max) GCard(r2, cur, null, 0.92f, 0, cur.rarity + 1, true);
                else GCard(r2, cur, null, 0.92f, cur.enhance + 1);
                if (max) Lbl(new Rect(r2.x - 10, r2.yMax + 6, r2.width + 20, 22), GFitPlain(Loc.T("강화 +0부터 · 위력 유지"), GDim, 13, r2.width + 20, skC, 9), skC);   // 돌파 = 강화 단계를 위력에 녹이고 +0 (Sim GearBreakthrough) · +10 이 +1 로 보여 초기화로 읽혔다 (11-22)
            }
            if (fk == "break" && t < 2.8f) Lbl(new Rect(r1.x - 10, r1.yMax + 6, r1.width + 20, 22), GFitPlain(Loc.T("강화 +0부터 · 위력 유지"), GDim, 13, r1.width + 20, skC, 9), skC);
            // 결과 글
            if (fk != null && fk != "fail" && t > 0.85f && t < 2.8f)
            {
                float a = Mathf.Clamp01((t - 0.85f) / 0.2f) * Mathf.Clamp01((2.8f - t) / 0.4f);
                string rt = fk == "ok" ? Col(UpHex.TrimStart('#'), Loc.T("성공")) : Col(HGold, Loc.T("돌파"));
                GUI.color = new Color(1, 1, 1, a); Lbl(new Rect(ax, cy + ch + 4, aw, 40), "<size=30><b>" + rt + "</b></size>", skC); GUI.color = Color.white;
            }
            // 확률 · 단추
            float yb = body.yMax - 84;
            int pct = max ? 100 : Mathf.RoundToInt((float)SweepSim.GearEnhanceOdds[Mathf.Clamp(cur.enhance, 0, 9)] * 100);
            string pc = pct >= 90 ? UpHex.TrimStart('#') : pct >= 60 ? HAmber : HRed;
            if (next)
            {
                var ps = new GUIStyle(skLM) { alignment = TextAnchor.MiddleRight }; float pw = aw / 2 - 20;
                string pl = "<size=18><b>" + Col(HInk, Loc.T("성공")) + "</b></size>  ";   // 큰 숫자 바로 왼쪽 같은 줄 · 위에 작게 두면 안 읽혔다 (검수 2차 11-22)
                string pt = pl + "<size=64><b>" + Col(pc, pct + "%") + "</b></size>";
                if (ps.CalcSize(new GUIContent(pt)).x > pw) pt = pl + "<size=52><b>" + Col(pc, pct + "%") + "</b></size>";   // 영어 「Success」 · 100% 일 때 폭 모자람
                Lbl(new Rect(ax, yb, pw, 82), pt, ps);
            }
            var b = new Rect(ax + aw / 2 + 4, yb + 12, 250, 56);
            if (!next) { b.x = ax + (aw - 250) / 2; GBtn(b, Loc.T("최대"), 0, modal, () => { }, 20); return; }
            if (max) GPriceBtn(b, Loc.T("돌파"), sim.GearBreakPrice(cur), true, true, modal, () =>
            {
                if (!sim.GearBreakthrough(cur.id)) { GToast(Loc.T("돈 부족")); return; }
                gfxItem = cur; GFxStart("break", false); OrbitSfx.Play("launch", 0.7f); OrbitSfx.Play("supply", 0.8f); game.shake = Mathf.Max(game.shake, 0.12f); GSave();
            });
            else GPriceBtn(b, Loc.T("강화"), sim.GearEnhancePrice(cur), true, false, modal || fk == "break" && t < 0.8f, () =>   // 돌파 직후 같은 자리 강화 단추 — 두 번 누름에 강화까지 되던 것 막음 (11-21)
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
            GGrid(gr, gList, 5, GWorkTile, modal, 5, (it, cr) => GItemTile(cr, it, it == cur, it.lines.Count == 0, GEquipped(it) ? Loc.T("장착") : null, false, true));
            if (cur == null) { var er = new Rect(body.x + 416, body.y + 8, 300, 100); SkDash(er, new Color(0.2f, 0.26f, 0.36f)); Lbl(er, Col(GDim, Loc.T("효과 줄 있는 장비 없음")), skC); return; }
            if (rfLine >= cur.lines.Count) rfLine = -1;
            float t = Time.unscaledTime - rfT0;
            if (rfPhase == 1 && t >= 1.3f) { rfPhase = 2; OrbitSfx.Play("buy", 0.7f, 0.01f, 0.1f); }
            string over = null; bool green = false;
            if (rfLine >= 0 && rfPhase == 1)
            {   // 슬롯 — 값이 빠르게 돈다
                var ln = cur.lines[rfLine]; int tick = Mathf.FloorToInt(t / 0.07f);
                float f = 0.45f + ((tick * 37) % 23) / 23f * 1.2f;
                over = SweepSim.GearLineText(cur.kind, new GearLine { key = ln.key, value = System.Math.Max(ln.value * f, 0.001) });
                over = Col("7d8ba0", over);   // 도는 값은 흐린 회색 · 금색이면 결과로 읽혔다 (fx3 11-22)
            }
            else if (rfLine >= 0 && rfPhase == 2)
            {   // 결과 · 좋아지면 초록 · 나빠지면 빨강 글 (테는 고른 줄 금테) · 낮은 값에 초록 테가 둘렸다 (11-22)
                var ol = cur.lines[rfLine]; over = SweepSim.GearLineText(cur.kind, new GearLine { key = ol.key, value = rfNewV });
                int sg = GReforgeSign(cur, ol, rfNewV); green = sg > 0; if (sg < 0) over = Col(DownHex.TrimStart('#'), over);
            }
            float mx = body.x + 416, cw = 250, ch = 328;
            var cr0 = new Rect(mx, body.y + 8, cw, ch);
            GCard(cr0, cur, null, 1, -1, -1, false, rfLine, over, green);
            if (rfPhase == 0 && !modal && Et == EventType.MouseDown && ev.button == 0)
                for (int i = 0; i < gLineR.Count; i++) if (gLineR[i].Contains(Mp)) { rfLine = i; OrbitSfx.Play("tick", 0.45f); ev.Use(); break; }
            if (rfPhase == 0) for (int i = 0; i < gLineR.Count; i++) if (i != rfLine && gLineR[i].Contains(Mp)) Frame(gLineR[i], SkLine, 1);
            if (cur.rarity == 3) Lbl(new Rect(mx, cr0.yMax + 8, cw, 23), "<size=12>" + Col(GDim, Loc.T("고유 효과는 재련 불가")) + "</size>", skC);
            // 오른쪽
            float rx = cr0.xMax + 22, rw = body.xMax - rx, y = body.y + 8;
            if (rfPhase == 2 && rfLine >= 0)
            {
                var ln = cur.lines[rfLine];
                string nt = SweepSim.GearLineText(cur.kind, new GearLine { key = ln.key, value = rfNewV }), ot = SweepSim.GearLineText(cur.kind, ln);
                string dd = GDeltaShown(cur.kind, ln.key, rfNewV, ln.value) ?? Col(GDim, Loc.T("같음")); int sg = GReforgeSign(cur, ln, rfNewV);
                Lbl(new Rect(rx, y, rw, 22), "<size=14>" + Col(GDim, Loc.T("하나 선택")) + "</size>", skL); y += 28;
                bool Opt(Rect o, string main, string sub, bool nw)
                {   // 테 = 마우스 올림만 (금) · 좋고 나쁨은 글 색 (새 값만)
                    bool hv = !modal && o.Contains(Mp);
                    SkRect(o, hv ? SkTile : SkPanel, hv ? SkGold : SkLine, 2);
                    string mc = !nw || sg == 0 ? HInk : sg > 0 ? UpHex.TrimStart('#') : DownHex.TrimStart('#');
                    Lbl(new Rect(o.x + 16, o.y + 10, o.width - 32, 30), Fit("<b>" + Col(mc, main) + "</b>", 20, o.width - 32, skL, 11), skL);
                    Lbl(new Rect(o.x + 16, o.y + 42, o.width - 32, 20), Fit(sub, 13, o.width - 32, skL, 9), skL);
                    return !modal && Bt(o, GUIContent.none, GUIStyle.none);
                }
                if (Opt(new Rect(rx, y, rw, 72), nt, Col(GDim, Loc.T("새 값")) + "  " + dd, true)) { sim.GearReforgeResolve(true); rfPhase = 0; OrbitSfx.Play("buy", 0.8f); GSave(); return; }
                y += 84;
                if (Opt(new Rect(rx, y, rw, 72), ot, Col(GDim, Loc.T("옛 값 유지")), false)) { sim.GearReforgeResolve(false); rfPhase = 0; OrbitSfx.Play("tick", 0.6f); GSave(); return; }
                return;
            }
            if (rfLine < 0) { var sb = new Rect(rx, y, rw, 96); SkDash(sb, new Color(0.24f, 0.31f, 0.43f)); Lbl(sb, Col(GDim, Loc.T("효과 줄 선택")), skC); y += 108; }
            else { Lbl(new Rect(rx, y, rw, 20), "<size=13>" + Col(GDim, Loc.T("재련할 줄")) + "</size>", skL); Lbl(new Rect(rx, y + 30, rw, 44), Fit("<b>" + (over ?? Col(HInk, SweepSim.GearLineText(cur.kind, cur.lines[rfLine]))) + "</b>", 26, rw, skC, 12), skC); y += 108; }
            var b = new Rect(rx, y, rw, 56);
            if (rfPhase == 1) { GBtn(b, Loc.T("재련 중"), 0, true, () => { }, 20); return; }
            GPriceBtn(b, Loc.T("재련"), sim.GearReforgePrice(cur), rfLine >= 0, false, modal, () =>
            {
                var nl = sim.GearReforgePreview(cur.id, rfLine);
                if (nl == null) { GToast(Loc.T("돈 부족")); return; }
                rfNewV = nl.value; rfPhase = 1; rfT0 = Time.unscaledTime; OrbitSfx.Play("tick", 0.6f); GSave();
            });
        }

        /// <summary>재련 새 값이 보이는 값으로 좋아졌는지 (+1 · 같음 0 · -1)</summary>
        static int GReforgeSign(GearItem it, GearLine ol, double nv)
        {
            string d = GDeltaShown(it.kind, ol.key, nv, ol.value);
            return d == null ? 0 : nv > ol.value ? 1 : -1;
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
            GGrid(gr, gList, 5, GWorkTile, modal, 6, (it, cr) =>
            {
                bool inn = fuseIds.Contains(it.id), ok = FuseCanAdd(it);
                GItemTile(cr, it, false, !inn && !ok, GEquipped(it) ? Loc.T("장착") : it.locked ? Loc.T("잠금") : null, false, true, 1);
                if (inn) { SkFill(cr, new Color(0.02f, 0.03f, 0.05f, 0.72f)); SkDash(cr, SkGold); var tg = new Rect(cr.center.x - 30, cr.y + 4, 60, 22); SkFill(tg, SkGold); Lbl(tg, Fit("<b>" + Col(HDark, Loc.T("재료")) + "</b>", GSmallSize, tg.width - 4, skC, 9), skC); }
            });
            float rx = body.x + 576, rw = body.xMax - rx, y = body.y;
            var mats = new List<GearItem>(); foreach (int id in fuseIds) mats.Add(sim.GearById(id));
            int n = mats.Count, rar = n > 0 ? mats[0].rarity : -1;
            // 틀 다섯
            float sw = (rw - 4 * 8) / 5, sh = 96; gFuseDropR = new Rect(rx - 8, y - 8, rw + 16, sh + 16);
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
            Lbl(new Rect(rx, y + sh, rw, 22), Fit(Col(GDim, Loc.T("재료 3~5개")), 13, rw, skR, 9), skR);   // 다섯 칸을 다 채워야 하는 걸로 읽혔다 (검수 2차 11-22)
            y += sh + 20;
            // 등급 방향
            {
                string ra = rar < 0 ? Col(GDim, "?") : Col(RarHex(rar), GRar(rar)), rb = rar < 0 ? "" : Col(RarHex(Mathf.Min(3, rar + 1)), GRar(Mathf.Min(3, rar + 1)));
                string dt = rar < 0 ? ra : ra + "  " + Col(GDim, "→") + "  " + rb;
                Lbl(new Rect(rx, y, rw, 28), "<size=18><b>" + dt + "</b></size>", skC); y += 30;
            }
            int pct = rar < 0 ? 0 : Mathf.RoundToInt((float)sim.GearFusionChance(rar, n) * 100);
            string ph = pct <= 0 ? "2c3a5a" : RarHex(Mathf.Min(3, rar + 1));
            Lbl(new Rect(rx, y, rw, 120), "<size=96><b>" + Col(ph, pct + "%") + "</b></size>", skC); y += 120;
            if (rar >= 0 && n >= 3)
            {
                Lbl(new Rect(rx, y, rw, 22), "<size=14>" + Col(GDim, string.Format(Loc.T("실패 · 같은 등급 {0}개"), 1)) + "</size>", skC);
                y += 24;
            }
            if (rar >= 0)
            {   // 보정 — 실패할수록 오름
                int fails = Mathf.Clamp(sim.S.gearFusionFails[Mathf.Clamp(rar, 0, 2)], 0, 99);
                Lbl(new Rect(rx, y, 74, 23), Fit(Col(GDim, Loc.T("실패 보정")), 13, 72, skL, 9), skL);   // 실패할 때마다 확률 +10% (Sim gearFusionFails) · 「보정」 만으론 뜻을 몰랐다 (11-22)
                float bx = rx + 78, bw = rw - 78 - 56, segW = (bw - 5 * 4) / 6;
                for (int i = 0; i < 6; i++) { var sr = new Rect(bx + i * (segW + 4), y + 3, segW, 12); SkRect(sr, i < fails ? SkGold : SkBox, i < fails ? SkGold : SkLine, 1); }
                Lbl(new Rect(rx, y, rw, 23), "<size=13><b>" + Col(fails > 0 ? HGold : GDim, "+" + fails * 10 + "%") + "</b></size>", skR);
            }
            y += 30;
            if (n > 0)
            {
                bool same = true; foreach (var m in mats) if (GGroup(m) != GGroup(mats[0])) same = false;
                string gname = !same ? Loc.T("무작위") : GGroup(mats[0]) == 0 ? Loc.T("주포") : GGroup(mats[0]) == 1 ? Loc.T("보조 무기") : Parts.SlotName[GGroup(mats[0]) - 2];
                Lbl(new Rect(rx, y, rw, 22), "<size=15>" + Col(GDim, Loc.T("결과")) + "  " + Col(HInk, "<b>" + gname + "</b>") + "</size>", skC);
            }
            var b = new Rect(rx, body.yMax - 56, rw, 56);
            GBtn(b, n >= 3 ? Loc.T("합성") : string.Format(Loc.T("재료 {0}/3"), n), n >= 3 ? 3 : 0, modal, () => DoFuse(), 20);   // 3~5개 · 많을수록 확률 ↑ · 「4/5」 는 5개가 필요한 걸로 읽혀 뺌 (규칙은 칸 아래 「재료 3~5개」 · 검수 2차 11-22)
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
            if (leg && t > 2.15f && t < 2.85f) GRays(c, SkGold, 0.28f * Mathf.Clamp01((t - 2.15f) / 0.15f) * Mathf.Clamp01((2.85f - t) / 0.35f), 105);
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
            if (gfxOk && t > 2.15f && t < 2.95f) GRing(c, res.rarity, (t - 2.15f) / 0.8f, leg ? 150 : 120, 0.45f);
            if (gfxOk) GSparks(c, rc, (t - 2.15f) / 1.2f, leg ? 14 : res.rarity == 2 ? 12 : 8, leg ? 105 : 90, 5);
            if (leg && t > 2.15f && t < 2.2f) game.shake = Mathf.Max(game.shake, 0.08f);
            if (t > 2.15f)
            {
                float q = Mathf.Clamp01((t - 2.15f) / 0.6f), s = q < 0.7f ? Mathf.Lerp(0.3f, 1.08f, q / 0.7f) : Mathf.Lerp(1.08f, 1f, (q - 0.7f) / 0.3f);
                float cw = 236 * s, ch = 310 * s;
                GCard(new Rect(c.x - cw / 2, c.y - ch / 2, cw, ch), res, null, Mathf.Clamp01(q * 2));
            }
            if (t > 2.5f)
            {
                float a = Mathf.Clamp01((t - 2.5f) / 0.3f);
                GUI.color = new Color(1, 1, 1, a); Lbl(new Rect(body.x, body.yMax - 76, body.width, 32), "<size=24><b>" + (gfxOk ? Col(RarHex(res.rarity), Loc.T("합성 성공")) : Col(GDim, Loc.T("합성 실패"))) + "</b></size>", skC); GUI.color = Color.white;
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
