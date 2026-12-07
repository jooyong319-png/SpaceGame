using System;
using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 👾 11-10 관문 HP 바 (사장님 「실드가 부숴지면 위에 HP 바 · ×100 처럼 피가 파파파박」 · GPT 레시피 · 시안 content/bosshp_mock.html 컨펌)
    //    줄 하나 = 주포 세 방 (SweepSim.GateLines · 관문이 뜰 때 정함 · 11-10 사장님 「한 대에 한 줄씩 닳는다 · 던파처럼」). 맞을 때마다 색 바가 줄고 흰 잔상이 0.12초 뒤 따라온다 · 줄이 넘어가면 ×N 즉시 · 바만 2px 흔들림 · 흰 선 · 파편.
    public partial class SweepHud
    {
        static readonly Color[] BossCols = { new Color(1f, 0.48f, 0.27f), new Color(1f, 0.76f, 0.29f), new Color(0.88f, 0.32f, 0.42f) };   // 밝기가 비슷한 세 색 순환
        double bossShown = -1, bossRealPrev = -1;
        float gateTagA = 1;
        Junk bossGate; int bossLines; string bossNm;
        readonly List<Vector2> bossHist = new List<Vector2>();
        /// <summary>🎯 11-10 탄이 닿을 때 줄게 — 지난 값들 중 「탄 나는 시간」 전 것을 보인다 (GPT · 막타 때 바가 먼저 비던 것)</summary>
        double LateVal(List<Vector2> h, double raw)
        {
            float now = Time.time, d = game.LateDelay;
            if (Event.current.type == EventType.Repaint) { h.Add(new Vector2(now, (float)raw)); while (h.Count > 2 && h[1].x <= now - 0.4f) h.RemoveAt(0); }
            if (d <= 0 || h.Count == 0) return raw;
            for (int i = h.Count - 1; i >= 0; i--) if (h[i].x <= now - d) return h[i].y;
            return h[0].y;
        }
        /// <summary>🛰 관문 이름표 — 조준점이 24px 안이면 0.22, 70px 밖이면 1 (0.15초쯤 걸려 바뀜)</summary>
        float GateTagAlpha(Rect gr)
        {
            var R = sim.R; if (R == null || R.over) return gateTagA = 1;
            Vector3 sp = game.WorldToScreen(game.PxToWorld(R.ax, R.ay)); float mx = sp.x / scale, my = (Screen.height - sp.y) / scale - oy;
            float dx = Mathf.Max(0, Mathf.Max(gr.x - mx, mx - gr.xMax)), dy = Mathf.Max(0, Mathf.Max(gr.y - my, my - gr.yMax)), dd = Mathf.Sqrt(dx * dx + dy * dy);
            if (Event.current.type == EventType.Repaint) gateTagA = Mathf.MoveTowards(gateTagA, Mathf.Lerp(0.22f, 1f, Mathf.InverseLerp(24, 70, dd)), Time.unscaledDeltaTime * 6);
            return gateTagA;
        }
        float bossLag = 1, bossLagHold, bossShake, bossFlash, bossPop, bossIn, bossSndT; int bossSeen = -1, bossBreaks;
        struct BossShard { public Vector2 p, v; public float t; }
        readonly List<BossShard> bossShards = new List<BossShard>();

        /// <summary>👾 위 가운데 큰 HP 바 — 관문이 풀려 있을 때만 (방어막 동안은 관문 위 작은 이름표 그대로)</summary>
        void BossBar()
        {
            var gj = sim.GateJunk; bool dying = false;
            if (gj == null && bossGate != null && game.LateGateDie) { gj = bossGate; dying = true; }   // 막타 — 파괴 연출이 뜰 때까지 바를 남긴다
            if (gj == null || !dying && !sim.GateUp) { bossGate = null; bossHist.Clear(); bossSeen = -1; bossShown = -1; bossRealPrev = -1; bossShards.Clear(); return; }
            if (gj != bossGate) { bossGate = gj; bossHist.Clear(); }
            int lines = dying ? bossLines : (bossLines = sim.GateLines);
            double real = LateVal(bossHist, dying ? 0 : Math.Max(0, (double)gj.hp / Math.Max(1, gj.max)) * lines);
            if (bossShown < 0 || real > bossShown) bossShown = real; else if (Event.current.type == EventType.Repaint) bossShown = Math.Max(real, bossShown - Math.Max(4, (bossShown - real) * 14) * Time.unscaledDeltaTime);   // 👾 11-10 던파처럼 — 색 바는 빠르게 따라가되 한꺼번에 여러 줄이 깎이면 줄이 연달아 넘어가는 게 보인다
            if (Event.current.type == EventType.Repaint) { if (bossRealPrev >= 0 && real < bossRealPrev - 1e-6) bossLagHold = Mathf.Max(bossLagHold, 0.12f); bossRealPrev = real; }   // 맞을 때마다 흰 잔상이 0.12초 머문 뒤 따라온다 (전엔 줄이 넘어갈 때만)
            double left = bossShown;
            int L = Math.Max(1, (int)Math.Ceiling(left - 1e-9)); float f = left <= 0 ? 0 : (float)(left - (L - 1));
            bool rep = Event.current.type == EventType.Repaint; float dt = rep ? Time.unscaledDeltaTime : 0;
            if (bossSeen < 0) { bossSeen = L; bossLag = f; bossIn = 0; bossFlash = 0.08f; }
            if (L < bossSeen)
            {   // 줄이 넘어감
                int broke = bossSeen - L; bool ten = (bossSeen - 1) / 10 != (L - 1) / 10; bossSeen = L; bossBreaks += broke;   // ten = 10줄 경계를 지났나 (여러 줄을 한꺼번에 깎아도 · GPT)
                bossLag = 1; bossLagHold = Mathf.Max(bossLagHold, 0.08f); bossShake = 0.06f; bossFlash = 0.06f; bossPop = 0.12f;
                for (int b = 0; b < Math.Min(3, broke); b++) for (int i = 0; i < 5; i++) bossShards.Add(new BossShard { p = new Vector2(f, UnityEngine.Random.Range(0.2f, 0.8f)), v = new Vector2(UnityEngine.Random.Range(-120f, 120f), UnityEngine.Random.Range(-150f, -60f)), t = 0 });
                if (Time.unscaledTime - bossSndT > 0.125f) { bossSndT = Time.unscaledTime; OrbitSfx.PlayPitch("break", 0.45f, 1f + 0.12f * (bossBreaks % 5)); }   // 줄 소리는 초당 8번까지
                if (ten || L == 1) OrbitSfx.Play("blast", 0.55f);                   // 10줄마다 · 마지막 줄은 묵직하게 — 제한과 따로
            }
            else if (L > bossSeen) { bossSeen = L; bossLag = f; }
            if (bossLagHold > 0) bossLagHold -= dt; else if (bossLag > f) bossLag = Mathf.Max(f, bossLag - dt / 0.45f);
            if (bossLag < f) bossLag = f;
            bossShake -= dt; bossFlash -= dt; bossPop -= dt; bossIn = Mathf.Min(1, bossIn + dt / 0.15f);

            float W = Mathf.Min(440, vw - 560) * bossIn, H = 14, top = 82;
            float sx = bossShake > 0 && !reduceMotion ? (Time.frameCount % 2 == 0 ? -2 : 2) : 0;
            var bar = new Rect(vw / 2 - W / 2 + 30 + sx, top, W, H);   // 왼쪽 연료 바 · 돈과 안 겹치게 조금 오른쪽
            // 이름 · 잔여 체력
            if (!dying) bossNm = "<size=14><color=#ffb36b>" + sim.GateName + "</color></size>" + (sim.NextName.Length > 0 ? " <size=11><color=#8a93a3>→ " + sim.NextName + "</color></size>" : "");   // 막타 뒤엔 다음 관문 이름이 되므로 남겨 둔다
            string nm = bossNm + (L == 1 ? Loc.T("  <size=11><color=#ff8a7a>최종 외피</color></size>") : "");
            if (bossIn >= 1)
            {
                Lbl(new Rect(bar.x, top - 22, W - 134, 22), Fit(System.Text.RegularExpressions.Regex.Replace(nm, "</?size[^>]*>", ""), 14, W - 134, label, 10), label);
                Lbl(new Rect(bar.xMax - 130, top - 21, 130, 20), "<size=12><color=#cfc6b8>" + Loc.T("잔여 체력 ") + KNum.Fmt(Math.Max(0, Math.Ceiling(real / Math.Max(1, lines) * gj.max - 1e-3))) + "</color></size>", cost);
            }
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
            if (!dying) WreckTag(bar);
        }

        // 📺 12-04 보고서 2순위 — 지난 번호가 터진 관문이면 바 아래 「#N · 여기서 송출 중단」 (가장 최근 번호 · 여럿이면 +N)
        void WreckTag(Rect bar)
        {
            var hs = sim.M.history; int last = -1, n = 0;
            for (int i = 0; i < hs.Count; i++) if (!hs[i].won && hs[i].reached == sim.Frontier) { last = hs[i].company; n++; }
            if (last < 0) return;
            float y = bar.yMax + 6;
            var ic = new Rect(bar.x, y + 4, 10, 8);   // 부서진 배 — 회색 네모 둘이 어긋남
            GUI.color = new Color(0.55f, 0.32f, 0.3f); GUI.DrawTexture(new Rect(ic.x, ic.y + 2, 5, 4), white); GUI.DrawTexture(new Rect(ic.x + 6, ic.y, 4, 4), white);
            GUI.color = Color.white;
            Lbl(new Rect(bar.x + 14, y, 320, 16), "<size=11><color=#ff8a7a>#" + last + "</color><color=#8a93a3> · " + Loc.T("여기서 송출 중단") + (n > 1 ? "  +" + (n - 1) : "") + "</color></size>", label);
        }
    }
}
