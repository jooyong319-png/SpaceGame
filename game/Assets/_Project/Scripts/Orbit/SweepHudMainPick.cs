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
            var previous = GUI.matrix;
            GUI.matrix = ReadableModalMatrix(900);
            try { MainChoiceContents(); }
            finally { GUI.matrix = previous; }
        }
        void MainChoiceContents()
        {
            float t = Time.unscaledTime - castPickAt;
            CastFill(new Color(0.01f, 0.015f, 0.025f, 0.72f));   // 뒤는 꺼진 조종실 (사장님 12-04 「뒷배경 조종실로」)
            var st = new GUIStyle(big) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            Lbl(new Rect(vw / 2 - 430, 104, 860, 45), Loc.T("주포 하나. 이번 청소부는 끝까지 이걸로."), st);
            Lbl(new Rect(vw / 2 - 400, 145, 800, 24), UiText("카드를 골라 비교한 뒤 아래에서 확정하세요", "Choose a card, compare, then confirm below"), center);
            for (int i = 0; i < 3; i++)
            {
                var r = new Rect(vw / 2 - 330 + i * 230, 180, 200, 244);
                bool open = sim.MainOpen(i), chosen = castPick == i, locked = !open;
                CastBox(r, new Color(.045f, .057f, .085f, .97f));   // 바탕은 늘 불투명 · 잠긴 칩은 내용만 흐리게
                Frame(r, chosen || open && r.Contains(Event.current.mousePosition) ? CastGold : new Color(.23f, .27f, .35f), chosen ? 2 : 1);
                var name = new GUIStyle(big) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
                GUI.color = locked ? new Color(.55f, .55f, .55f, .35f) : Color.white;
                var hull = CastArt(i == 1 ? "ship/hull_missile" : i == 2 ? "ship/hull_harpoon" : "ship/hull");   // 주포마다 포 앞모습 (Ships 차례)
                if (hull != null) GUI.DrawTexture(new Rect(r.x + 12, r.y + 12, 176, 110), hull, ScaleMode.ScaleToFit);
                Lbl(new Rect(r.x + 5, r.y + 128, r.width - 10, 40), SweepSim.Ships[i].weapon, name);
                GUI.color = Color.white;
                string desc = i == 0 ? UiText("조준한 방향으로 사격\n원하는 잔해를 직접 공략", "Fire where you aim\nPick your targets directly")
                    : i == 1 ? UiText("목표를 따라가는 유도탄\n움직이는 잔해를 추적", "Homing missiles\nTrack moving debris")
                    : UiText("잔해 사이를 튕기는 작살\n가까이 모인 대상을 공략", "A bouncing harpoon\nHit nearby groups of debris");
                Lbl(new Rect(r.x + 8, r.y + 170, r.width - 16, 42), "<size=12>" + desc + "</size>", center);
                if (!open) Lbl(new Rect(r.x, r.y + 216, r.width, 23), "<size=12><color=#ffb36b>" + SweepSim.Orbits[SweepSim.OrbitOrder[SweepSim.MainUnlockZone[i]]].name + Loc.T(" 진입 시 오픈") + "</color></size>", center);
                if (chosen && t >= .05f)
                {
                    float k = reduceMotion ? 1 : Mathf.Lerp(2, 1, Mathf.Clamp01(t / .25f));
                    var old = GUI.matrix;
                    float sw = 88 * k, sh = 34 * k; var sr = new Rect(r.x + r.width / 2 - sw / 2, r.y + 67 - sh / 2, sw, sh); Vector2 pv = old.MultiplyPoint3x4(sr.center);   // 확대는 칸 크기로 · 회전 중심은 화면 좌표
                    GUIUtility.RotateAroundPivot(-9, pv);
                    Frame(sr, CastGold, 2);
                    var stamp = new GUIStyle(label) { fontSize = Mathf.RoundToInt(18 * k), alignment = TextAnchor.MiddleCenter };
                    stamp.normal.textColor = CastGold;
                    Lbl(sr, UiText("선택", "Selected"), stamp);
                    GUI.matrix = old;
                }
                if (open && Event.current.type == EventType.MouseDown && Event.current.button == 0 && r.Contains(Event.current.mousePosition))
                { castPick = i; castPickAt = Time.unscaledTime; OrbitSfx.Play("buy", .8f); Event.current.Use(); }
            }
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && castPick >= 0;
            bool confirm = Bt(new Rect(vw / 2 - 160, 448, 320, 46), castPick < 0 ? UiText("주포를 선택하세요", "Choose a weapon") : SweepSim.Ships[castPick].weapon + UiText(" · 확정", " · Confirm"), bigBtn);
            GUI.enabled = enabled;
            if (!confirm || castPick < 0) return;
            if (sim.S.main < 0 && sim.PickMain(castPick)) game.Save();   // 트리 펼침 대신 조종실이 켜진다
            castPhase = 13; castAt = Time.unscaledTime;
        }

        float bootAt = -10;
        /// <summary>조종실이 블록 단위로 파파박 켜진다 (사장님 12-04 「스킬 파파박 대신 조종실을」 · 1.4초 임시값)</summary>
        void CockpitBoot()
        {
            float t = Time.unscaledTime - bootAt;
            if (t < 0 || t > 1.5f || lobby || reduceMotion || Event.current.type != EventType.Repaint) return;
            int cols = 16, rows = 10; float cw = vw / cols, ch = RefH / rows;
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < cols; x++)
                {
                    float dx = (x + 0.5f) / cols - 0.5f, dy = (y + 0.5f) / rows - 0.5f;
                    float h = ((x * 73 + y * 151) % 17) / 17f, on = 0.1f + Mathf.Sqrt(dx * dx + dy * dy) * 1.3f + h * 0.18f;   // 가운데부터 · 조금씩 엇갈려
                    var cell = new Rect(x * cw, y * ch, cw + 1, ch + 1);
                    if (t < on) CastBox(cell, new Color(0.01f, 0.015f, 0.025f, 0.94f));
                    else if (t < on + .22f) { float fade = 1 - (t - on) / .22f; CastBox(cell, new Color(.25f, .55f, .65f, (flashLv > 0 ? .02f : .08f) * fade)); }
                }
            if (t > 0.6f) { float a = Mathf.Clamp01((t - 0.6f) / 0.3f) * Mathf.Clamp01((1.5f - t) / 0.3f); Lbl(new Rect(0, RefH * 0.08f, vw, 48), "<size=30><b><color=#ffdf95" + Mathf.RoundToInt(a * 255).ToString("X2") + ">" + Loc.T("청소부 #") + sim.M.clone + Loc.T(" · 첫 방송") + "</color></b></size>", center); }
        }

        void PickConfirmed()
        {
            float t = Time.unscaledTime - castAt;
            CastFill(new Color(0.01f, 0.015f, 0.025f, 0.72f));
            LowerThird(Loc.T("주포 확정"), SweepSim.Ships[sim.S.main].weapon, true, t);
            Subtitle(Loc.T("고 영감"), Loc.T("좋아. 그걸로 끝까지 간다."));
            if (sim.RecordBonus > 0 && t > 1.3f)
            {
                string planet = SweepSim.Orbits[SweepSim.OrbitOrder[Mathf.Clamp(sim.M.bestZone, 0, SweepSim.OrbitOrder.Length - 1)]].name;
                LowerThird(Loc.T("지난 방송 기록"), planet + Loc.T("까지 수익 +") + Mathf.RoundToInt((float)(sim.RecordBonus * 100)) + "%", true, t - 1.3f);
            }
            if (t < (sim.RecordBonus > 0 ? 3.2f : 2.0f)) return;
            castPhase = -2; castPick = -1; flow = 2; bayOpen = false; bootAt = Time.unscaledTime;
        }
    }
}
