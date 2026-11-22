using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 장비 강화 (11-23 하나뿐) — +0 → +10 · 누르면 오름(실패 없음) · 돈 + 재료 · 재련 · 합성 · 돌파는 없앰
    public partial class SweepHud
    {
        string gfxKind; float gfxT0; GearItem gfxItem;

        void GFxStart(string kind) { gfxKind = kind; gfxT0 = Time.unscaledTime; }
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
        /// <summary>픽셀 파편 — 네모 점 n개가 곧게 흩어짐 (거리 · 방향 제각각 · 동그란 번짐 그림 대신 11-22)</summary>
        void GSparks(Vector2 c, Color col, float t, int n, float dist, float size = 6)
        {
            if (t < 0 || t > 1 || reduceMotion) return;
            float e = 1 - (1 - t) * (1 - t), a = Mathf.Clamp01(t * 8) * Mathf.Clamp01((1 - t) * 2.5f);
            float s = Mathf.Max(2, Mathf.Round(size * 0.45f));
            for (int i = 0; i < n; i++)
            {
                int h = (i * 2654435 + 977) & 1023;
                float an = (i + h / 1024f * 0.8f) / n * Mathf.PI * 2, dd = dist * (0.35f + 0.65f * ((h * 7) % 101) / 100f) * e;
                var p = c + new Vector2(Mathf.Cos(an), Mathf.Sin(an) * 0.7f) * dd;
                float ps = i % 3 == 0 ? s : s - 1;
                GUI.color = new Color(Mathf.Lerp(col.r, 1, 0.3f), Mathf.Lerp(col.g, 1, 0.3f), Mathf.Lerp(col.b, 1, 0.3f), a);
                GUI.DrawTexture(new Rect(Mathf.Round(p.x - ps / 2), Mathf.Round(p.y - ps / 2), ps, ps), white);
            }
            GUI.color = Color.white;
        }
        // ───────────────────────── 강화
        void GForgeEnhance(Rect body, bool modal)
        {
            GWorkList(); var cur = GWorkSel(_ => true);
            var gr = new Rect(body.x, body.y, 400, body.height); gGridR = gr;
            GGrid(gr, gList, 5, GWorkTile, modal, 4, (it, cr) => GItemTile(cr, it, it == cur, false, GEquipped(it) ? Loc.T("장착") : null, true));
            if (cur == null) return;
            float ax = body.x + 416, aw = body.xMax - ax, t = GfxT; string fk = gfxItem == cur ? gfxKind : null;
            bool max = cur.enhance >= 10;
            float cw = 226, ch = 314, gap = 46;
            float tot = max ? cw : cw * 2 + gap, cx = ax + (aw - tot) / 2, cy = body.y + 8;
            var r1 = new Rect(cx, cy, cw, ch);
            if (fk == "ok") GSparks(new Vector2(r1.center.x, r1.y + r1.height * 0.65f), SkGold, (t - 0.7f) / 1.0f, 12, 80);
            GCard(r1, cur, null);
            if (fk == "ok") GTrace(r1, SkGold, (t - 0.05f) / 0.5f);   // 오름 — 테를 따라 빛이 한 바퀴 (원형 빛 대신)
            if (fk == "ok" && t > 0.7f && t < 1.6f)
            {   // 새 +N 이 튐
                float q = (t - 0.7f) / 0.9f, s = q < 0.35f ? Mathf.Lerp(0.4f, 1.8f, q / 0.35f) : Mathf.Lerp(1.8f, 1f, Mathf.Clamp01((q - 0.35f) / 0.3f));
                float a = q < 0.8f ? 1 : 1 - (q - 0.8f) / 0.2f;
                string pt = "<size=" + Mathf.RoundToInt(24 * s) + "><b>" + Col(HInk, "+" + Mathf.Max(0, cur.enhance - 1) + " → ") + "</b></size><size=" + Mathf.RoundToInt(44 * s) + "><b>" + Col(HGold, "+" + cur.enhance) + "</b></size>";   // 「+5 → +6」 (검수 3차 11-22)
                var pc0 = new Vector2(r1.x + r1.width * 0.5f, r1.y + r1.height * 0.64f);
                GUI.color = new Color(1, 1, 1, a); Lbl(new Rect(pc0.x - 160, pc0.y - 50, 320, 100), pt, skC); GUI.color = Color.white;
            }
            if (!max)
            {
                Lbl(new Rect(r1.xMax, cy + ch / 2 - 20, gap, 40), "<size=24>" + Col(GDim, "▶") + "</size>", skC);
                GCard(new Rect(r1.xMax + gap, cy, cw, ch), cur, null, 0.92f, cur.enhance + 1);
            }
            // 비용 · 단추
            float by = body.yMax - 56, bw = 250; var b = new Rect(ax + (aw - bw) / 2, by, bw, 56);
            int block = sim.GearEnhanceBlock(cur);
            if (!max) GCostLine(new Rect(b.x - 40, by - 34, bw + 80, 28), sim.GearEnhancePrice(cur), sim.GearEnhanceMat(cur));
            string label = block == 1 ? Loc.T("최대") : block == 2 ? Loc.T("돈 부족") : block == 3 ? Loc.T("재료 부족") : Loc.T("강화");
            GBtn(b, label, block == 0 ? 3 : 0, modal, () =>
            {
                if (!sim.GearEnhance(cur.id)) return;
                gfxItem = cur; GFxStart("ok"); OrbitSfx.Play("buy", 0.85f, 0.01f, 0.12f);
                skSpentTxt = null; GSave();
            }, 20);
        }
        /// <summary>강화 비용 한 줄 — 오르브 · 재료 (모자라면 빨강)</summary>
        void GCostLine(Rect r, double price, int mat)
        {
            string pt = "<size=18><b>" + Col(sim.S.cash >= price ? HGold : HRed, KNum.ShortDec(price)) + "</b></size>", mt = "<size=18><b>" + Col(sim.S.gearMat >= mat ? HInk : HRed, mat.ToString()) + "</b></size>";
            float pw = skL.CalcSize(new GUIContent(pt)).x, mw = skL.CalcSize(new GUIContent(mt)).x, ic = 18, g = 26, tot = ic + 8 + pw + g + ic + 8 + mw, x = r.center.x - tot / 2;
            OrbIco(x, r.y + (r.height - ic) / 2, ic); Lbl(new Rect(x + ic + 8, r.y, pw + 4, r.height), pt, skLM); x += ic + 8 + pw + g;
            MatIco(x, r.y + (r.height - ic) / 2, ic); Lbl(new Rect(x + ic + 8, r.y, mw + 4, r.height), mt, skLM);
        }

        // ───────────────────────── 시험
        public void TestGearEnhanceFx() { gfxItem = sim.GearById(gearSel); GFxStart("ok"); if (gfxItem != null && sim.GearEnhance(gfxItem.id)) skSpentTxt = null; }   // 에디터 캡처용
        public void TestGearFxEnd() { gfxKind = null; gdItems = null; }   // 에디터 캡처용
    }
}
