using System;
using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 👾 11-10 관문 HP 바 (사장님 「실드가 부숴지면 위에 HP 바 · ×100 처럼 피가 파파파박」 · GPT 레시피 · 시안 content/bosshp_mock.html 컨펌)
    //    줄 하나 = 판 피해 약 0.5초치 (SweepSim.GateLines · 관문이 뜰 때 정함) → 초당 2줄 안팎. 줄이 넘어가면 ×N 즉시 · 흰 잔상 0.08초 뒤 0.18초 추격 · 바만 2px 흔들림 · 흰 선 · 파편.
    public partial class SweepHud
    {
        static readonly Color[] BossCols = { new Color(1f, 0.48f, 0.27f), new Color(1f, 0.76f, 0.29f), new Color(0.88f, 0.32f, 0.42f) };   // 밝기가 비슷한 세 색 순환
        float bossLag = 1, bossLagHold, bossShake, bossFlash, bossPop, bossIn, bossSndT; int bossSeen = -1, bossBreaks;
        struct BossShard { public Vector2 p, v; public float t; }
        readonly List<BossShard> bossShards = new List<BossShard>();

        /// <summary>👾 위 가운데 큰 HP 바 — 관문이 풀려 있을 때만 (방어막 동안은 관문 위 작은 이름표 그대로)</summary>
        void BossBar()
        {
            var gj = sim.GateJunk;
            if (gj == null || !sim.GateReady) { bossSeen = -1; bossShards.Clear(); return; }
            int lines = sim.GateLines;
            double left = Math.Max(0, (double)gj.hp / Math.Max(1, gj.max)) * lines;
            int L = Math.Max(1, (int)Math.Ceiling(left - 1e-9)); float f = left <= 0 ? 0 : (float)(left - (L - 1));
            bool rep = Event.current.type == EventType.Repaint; float dt = rep ? Time.unscaledDeltaTime : 0;
            if (bossSeen < 0) { bossSeen = L; bossLag = f; bossIn = 0; bossFlash = 0.08f; }
            if (L < bossSeen)
            {   // 줄이 넘어감
                int broke = bossSeen - L; bool ten = (bossSeen - 1) / 10 != (L - 1) / 10; bossSeen = L; bossBreaks += broke;   // ten = 10줄 경계를 지났나 (여러 줄을 한꺼번에 깎아도 · GPT)
                bossLag = 1; bossLagHold = 0.08f; bossShake = 0.06f; bossFlash = 0.06f; bossPop = 0.12f;
                for (int b = 0; b < Math.Min(3, broke); b++) for (int i = 0; i < 5; i++) bossShards.Add(new BossShard { p = new Vector2(f, UnityEngine.Random.Range(0.2f, 0.8f)), v = new Vector2(UnityEngine.Random.Range(-120f, 120f), UnityEngine.Random.Range(-150f, -60f)), t = 0 });
                if (Time.unscaledTime - bossSndT > 0.125f) { bossSndT = Time.unscaledTime; OrbitSfx.PlayPitch("break", 0.45f, 1f + 0.12f * (bossBreaks % 5)); }   // 줄 소리는 초당 8번까지
                if (ten || L == 1) OrbitSfx.Play("blast", 0.55f);                   // 10줄마다 · 마지막 줄은 묵직하게 — 제한과 따로
            }
            else if (L > bossSeen) { bossSeen = L; bossLag = f; }
            if (bossLagHold > 0) bossLagHold -= dt; else if (bossLag > f) bossLag = Mathf.Max(f, bossLag - dt / 0.18f);
            if (bossLag < f) bossLag = f;
            bossShake -= dt; bossFlash -= dt; bossPop -= dt; bossIn = Mathf.Min(1, bossIn + dt / 0.15f);

            float W = Mathf.Min(440, vw - 560) * bossIn, H = 14, top = evWarnT > 0 ? 96 : 40;
            float sx = bossShake > 0 && !reduceMotion ? (Time.frameCount % 2 == 0 ? -2 : 2) : 0;
            var bar = new Rect(vw / 2 - W / 2 + 30 + sx, top, W, H);   // 왼쪽 연료 바 · 돈과 안 겹치게 조금 오른쪽
            // 이름 · 잔여 체력
            string nm = "<size=14><color=#ffb36b>" + sim.GateName + "</color></size> <size=11><color=#8a93a3>→ " + sim.NextName + "</color></size>" + (L == 1 ? Loc.T("  <size=11><color=#ff8a7a>최종 외피</color></size>") : "");
            Lbl(new Rect(bar.x, top - 20, W, 20), nm, label);
            Lbl(new Rect(bar.x, top - 19, W, 20), "<size=11><color=#cfc6b8>" + Loc.T("잔여 체력 ") + KNum.Fmt(Math.Max(0, gj.hp)) + "</color></size>", cost);
            // 바 — 검은 테 · 갈색 겉테 · 아래 줄(다음 색 어둡게) · 흰 잔상 · 지금 줄
            GUI.color = new Color(0.42f, 0.29f, 0.21f); GUI.DrawTexture(new Rect(bar.x - 3, bar.y - 3, bar.width + 6, bar.height + 6), white);
            GUI.color = Color.black; GUI.DrawTexture(new Rect(bar.x - 2, bar.y - 2, bar.width + 4, bar.height + 4), white);
            Color c = BossCols[L % 3], nx = BossCols[(L + 2) % 3];
            GUI.color = L > 1 ? new Color(nx.r * 0.5f, nx.g * 0.5f, nx.b * 0.5f) : new Color(0.16f, 0.08f, 0.06f); GUI.DrawTexture(bar, white);
            GUI.color = new Color(1f, 0.96f, 0.9f, 0.8f); GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * bossLag, bar.height), white);   // 흰 잔상 — 지금 줄보다 옅게 (GPT 고칠 점 3)
            GUI.color = c; GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * f, bar.height), white);
            if (f > 0.01f && f < 0.99f) { GUI.color = new Color(0, 0, 0, 0.7f); GUI.DrawTexture(new Rect(bar.x + bar.width * f, bar.y, 1, bar.height), white); }   // 경계 한 줄
            GUI.color = new Color(1, 1, 1, 0.25f); GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * f, 3), white);   // 윗면 빛
            if (bossFlash > 0) { GUI.color = new Color(1, 1, 1, 0.85f); GUI.DrawTexture(bar, white); }
            // 파편
            for (int i = bossShards.Count - 1; i >= 0; i--)
            {
                var s = bossShards[i]; s.t += dt; if (s.t > 0.4f) { bossShards.RemoveAt(i); continue; } bossShards[i] = s;
                float px = bar.x + bar.width * s.p.x + s.v.x * s.t, py = bar.y + bar.height * s.p.y + s.v.y * s.t + 300 * s.t * s.t;
                GUI.color = new Color(1, 1, 1, 1 - s.t / 0.4f); GUI.DrawTexture(new Rect(px, py, 3, 3), white);
            }
            GUI.color = Color.white;
            // ×N — 바 오른쪽 · 넘어갈 때 커졌다 돌아옴
            int fs = 24 + (bossPop > 0 ? Mathf.RoundToInt(8 * bossPop / 0.12f) : 0);
            string cn = "<size=" + fs + "><b>×" + L + "</b></size>";
            for (int k = 0; k < 4; k++) Lbl(new Rect(bar.xMax + 10 + (k == 0 ? 1.5f : k == 1 ? -1.5f : 0), bar.y - 14 + (k == 2 ? 1.5f : k == 3 ? -1.5f : 0), 120, 40), "<color=#000000>" + cn + "</color>", label);
            Lbl(new Rect(bar.xMax + 10, bar.y - 14, 120, 40), "<color=#ffffff>" + cn + "</color>", label);
        }
    }
}
