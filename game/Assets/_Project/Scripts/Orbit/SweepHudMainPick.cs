using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        int castPick = -1;
        float castPickAt;

        void MainChoice()
        {
            float t = Time.unscaledTime - castPickAt;
            CastFill(new Color(.025f, .035f, .055f));
            var st = new GUIStyle(big) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            Lbl(new Rect(vw / 2 - 430, 140, 860, 45), Loc.T("주포 하나. 이번 청소부는 끝까지 이걸로."), st);
            for (int i = 0; i < 3; i++)
            {
                var r = new Rect(vw / 2 - 330 + i * 230, 200, 200, 196);
                bool chosen = castPick == i, locked = castPick >= 0 && !chosen;
                CastBox(r, new Color(.06f, .075f, .11f, locked ? .4f : 1));
                Frame(r, chosen || castPick < 0 && r.Contains(Event.current.mousePosition) ? CastGold : new Color(.23f, .27f, .35f), 1);
                var name = new GUIStyle(big) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
                GUI.color = locked ? new Color(.55f, .55f, .55f, .35f) : Color.white;
                var hull = CastArt(i == 1 ? "ship/hull_missile" : i == 2 ? "ship/hull_harpoon" : "ship/hull");   // 주포마다 포 앞모습 (Ships 차례)
                if (hull != null) GUI.DrawTexture(new Rect(r.x + 12, r.y + 12, 176, 110), hull, ScaleMode.ScaleToFit);
                Lbl(new Rect(r.x + 5, r.y + 128, r.width - 10, 40), SweepSim.Ships[i].weapon, name);
                GUI.color = Color.white;
                if (locked) Lbl(new Rect(r.x, r.y + 164, r.width, 23), Loc.T("잠김"), center);
                if (chosen && t >= .05f)
                {
                    float k = reduceMotion ? 1 : Mathf.Lerp(2, 1, Mathf.Clamp01(t / .25f));
                    var old = GUI.matrix;
                    float sw = 88 * k, sh = 34 * k; var sr = new Rect(r.x + r.width / 2 - sw / 2, r.y + 67 - sh / 2, sw, sh); Vector2 pv = old.MultiplyPoint3x4(sr.center);   // 확대는 칸 크기로 · 회전 중심은 화면 좌표
                    GUIUtility.RotateAroundPivot(-9, pv);
                    Frame(sr, CastGold, 2);
                    var stamp = new GUIStyle(label) { fontSize = Mathf.RoundToInt(18 * k), alignment = TextAnchor.MiddleCenter };
                    stamp.normal.textColor = CastGold;
                    Lbl(sr, Loc.T("확정"), stamp);
                    GUI.matrix = old;
                }
                if (castPick < 0 && Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition))
                { castPick = i; castPickAt = Time.unscaledTime; OrbitSfx.Play("buy", .8f); Event.current.Use(); }
            }
            if (castPick < 0 || t < .8f) return;
            if (sim.S.main < 0 && sim.PickMain(castPick)) { sim.S.treeIntro = true; game.Save(); }
            castPhase = 13; castAt = Time.unscaledTime;
        }

        void PickConfirmed()
        {
            float t = Time.unscaledTime - castAt;
            CastFill(new Color(.025f, .035f, .055f));
            LowerThird(Loc.T("주포 확정"), SweepSim.Ships[sim.S.main].weapon, true, t);
            Subtitle(Loc.T("고 영감"), Loc.T("좋아. 그걸로 끝까지 간다."));
            if (sim.RecordBonus > 0 && t > 1.3f)
            {
                string planet = SweepSim.Orbits[SweepSim.OrbitOrder[Mathf.Clamp(sim.M.bestZone, 0, SweepSim.OrbitOrder.Length - 1)]].name;
                LowerThird(Loc.T("지난 방송 기록"), planet + Loc.T("까지 수익 +") + Mathf.RoundToInt((float)(sim.RecordBonus * 100)) + "%", true, t - 1.3f);
            }
            if (t < (sim.RecordBonus > 0 ? 4.1f : 2.8f)) return;
            castPhase = -2; castPick = -1; flow = 3; bayOpen = false;
        }
    }
}
