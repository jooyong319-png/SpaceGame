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
        double bossShown = -1, bossRealPrev = -1; readonly double[] b3Shown = { -1, -1, -1 };
        float gateTagA = 1;
        Junk bossGate; int bossLines; string bossNm;
        readonly List<Vector2> bossHist = new List<Vector2>(); readonly List<Vector2>[] b3Hist = { new List<Vector2>(), new List<Vector2>(), new List<Vector2>() };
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
        // 🧱 11-18 G 관문 균열 · 지나온 관문 — 공개 상태만 읽어 이름 옆 짧은 표 + 바 위 표시 (Sim: gateFails · GateCrackAfter/K · PassedGateFrom/K)
        /// <summary>균열 횟수 — 최전선 관문을 못 깬 판이 GateCrackAfter 를 넘은 만큼 (판마다 체력 ×GateCrackK) · 0 이면 없음</summary>
        int GateCracks => !sim.AbyssRun && !sim.M.endless && sim.Rank == sim.Frontier && sim.Frontier >= SweepSim.PassedGateFrom && sim.S.bill > sim.Frontier ? Math.Max(0, sim.S.gateFails - SweepSim.GateCrackAfter) : 0;
        /// <summary>지나온 관문 — 유로파 관문부터 체력 PassedGateK 배</summary>
        bool GatePassed => !sim.AbyssRun && !sim.M.endless && sim.Rank != sim.Frontier && sim.Rank >= SweepSim.PassedGateFrom;
        string GateStateTag()
        {
            int k = GateCracks;
            if (k > 0) return "  <size=13><color=#ffcf8a>" + Loc.T("균열") + " " + k + "</color></size>";
            if (GatePassed) return "  <size=13><color=#9aa6b6>" + Loc.T("통과 구간") + "</color></size>";
            return "";
        }
        /// <summary>바 위 — 균열은 금 간 선(횟수만큼 · 넷까지) · 지나온 관문은 바 전체를 흐리게</summary>
        void GateStateMark(Rect bar)
        {
            int k = Mathf.Min(4, GateCracks);
            for (int i = 0; i < k; i++)
            {   // 번개 모양 금 — 위에서 아래로 세 마디
                float cx = bar.x + bar.width * (0.18f + 0.21f * i), h = bar.height;
                var a = new Vector2(cx, bar.y - 4); var b = new Vector2(cx + 5, bar.y + h * 0.45f); var c = new Vector2(cx - 3, bar.y + h * 0.6f); var d = new Vector2(cx + 4, bar.yMax + 4);
                var dk = new Color(0.06f, 0.03f, 0.02f, 1f); Line(a, b, dk, 3f); Line(b, c, dk, 3f); Line(c, d, dk, 3f);
                var lt = new Color(1f, 0.88f, 0.65f, 0.8f); Line(a + new Vector2(1.5f, 0), b + new Vector2(1.5f, 0), lt, 1f); Line(c + new Vector2(1.5f, 0), d + new Vector2(1.5f, 0), lt, 1f);
            }
            if (GatePassed) { GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.45f); GUI.DrawTexture(bar, white); }
            GUI.color = Color.white;
        }

        void BossBar()
        {
            var gj = sim.GateJunk; bool dying = false;
            if (gj == null && bossGate != null && game.LateGateDie) { gj = bossGate; dying = true; }   // 막타 — 파괴 연출이 뜰 때까지 바를 남긴다
            if (gj == null || !dying && !sim.GateReady) { bossGate = null; bossHist.Clear(); for (int q = 0; q < 3; q++) b3Hist[q].Clear(); bossSeen = -1; bossShown = -1; bossRealPrev = -1; for (int q = 0; q < 3; q++) b3Shown[q] = -1; bossShards.Clear(); for (int q = 0; q < 3; q++) { b3Seen[q] = -1; b3PrevHp[q] = 0; } b3Sel = -1; return; }
            if (!dying && sim.GateMulti) { BossBars3(); return; }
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

            float W = Mathf.Min(440, vw - 560) * bossIn, H = 14, top = (evWarnT > 0 ? 96 : 40) + (sim.M.endless ? 26 : 0);   // 무한 궤도는 위 줄에 층 표시가 붙어 연료 바가 밀린다 — 한 줄 아래
            float sx = bossShake > 0 && !reduceMotion ? (Time.frameCount % 2 == 0 ? -2 : 2) : 0;
            var bar = new Rect(vw / 2 - W / 2 + 30 + sx, top, W, H);   // 왼쪽 연료 바 · 돈과 안 겹치게 조금 오른쪽
            // 이름 · 잔여 체력
            if (!dying) bossNm = "<size=14><color=#ffb36b>" + sim.GateName + "</color></size> <size=11><color=#8a93a3>→ " + sim.NextName + "</color></size>";   // 막타 뒤엔 다음 관문 이름이 되므로 남겨 둔다
            string nm = bossNm + (L == 1 ? Loc.T("  <size=11><color=#ff8a7a>최종 외피</color></size>") : "") + GateStateTag();
            Lbl(new Rect(bar.x, top - 20, W, 20), nm, label);
            Lbl(new Rect(bar.x, top - 19, W, 20), "<size=11><color=#cfc6b8>" + Loc.T("잔여 체력 ") + KNum.Fmt(Math.Max(0, Math.Ceiling(real / Math.Max(1, lines) * gj.max - 1e-3))) + "</color></size>", cost);
            // 바 — 검은 테 · 갈색 겉테 · 아래 줄(다음 색 어둡게) · 흰 잔상 · 지금 줄
            GUI.color = new Color(0.42f, 0.29f, 0.21f); GUI.DrawTexture(new Rect(bar.x - 3, bar.y - 3, bar.width + 6, bar.height + 6), white);
            GUI.color = Color.black; GUI.DrawTexture(new Rect(bar.x - 2, bar.y - 2, bar.width + 4, bar.height + 4), white);
            Color c = BossCols[L % 3], nx = BossCols[(L + 2) % 3];
            GUI.color = L > 1 ? new Color(nx.r * 0.5f, nx.g * 0.5f, nx.b * 0.5f) : new Color(0.16f, 0.08f, 0.06f); GUI.DrawTexture(bar, white);
            GUI.color = new Color(1f, 0.96f, 0.9f, 0.8f); GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * bossLag, bar.height), white);   // 흰 잔상 — 지금 줄보다 옅게 (GPT 고칠 점 3)
            GUI.color = c; GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * f, bar.height), white);
            if (f > 0.01f && f < 0.99f) { GUI.color = new Color(0, 0, 0, 0.7f); GUI.DrawTexture(new Rect(bar.x + bar.width * f, bar.y, 1, bar.height), white); }   // 경계 한 줄
            GUI.color = new Color(1, 1, 1, 0.25f); GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * f, 3), white);   // 윗면 빛
            GateStateMark(bar);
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

        // ───────── 👾 11-10 관문 셋 — 사장님 「피통 3줄이 상단을 너무 가린다 · 다른 대안」 → GPT A안: 위엔 큰 바 1줄(지금 겨누는 관문) + 옆 색 점 셋(아래 작은 줄 수 · 깬 건 회색)
        //    고르기 = 조준점 가까운 관문 · 0.2초 계속 겨눠야 바뀜 · 실제로 맞으면 바로 그 관문 + 0.4초 고정 · 깨면 0.3초 뒤 다음 관문 · 바뀔 때 0.12초 덮개
        readonly float[] b3Lag = new float[3], b3Pop = new float[3]; readonly int[] b3Seen = { -1, -1, -1 }, b3PrevHp = new int[3];
        int b3Sel = -1, b3Cand = -1; float b3CandT, b3Lock, b3Fade, b3DeadT, b3Hold, b3Shake, b3Flash;
        void B3Pick(int k, float[] fs) { if (k != b3Sel) { b3Sel = k; b3Fade = 0.12f; b3Lag[k] = fs[k]; } }   // 바뀔 땐 검은 덮개가 0.12초에 걷힌다
        void BossBars3()
        {
            bool rep = Event.current.type == EventType.Repaint; float dt = rep ? Time.unscaledDeltaTime : 0;
            int lines = sim.GateLines1, down = sim.GateDownCount; var R = sim.R;
            var Ls = new int[3]; var fs = new float[3]; int hit = -1, near = -1; double best = double.MaxValue;
            for (int i = 0; i < 3; i++)
            {   // 1) 상태만 — 줄 수 · 맞음 · 가까움
                var g = sim.GateOf(i); if (g == null) { b3Seen[i] = -1; b3PrevHp[i] = 0; b3Shown[i] = -1; b3Hist[i].Clear(); continue; }
                double real = LateVal(b3Hist[i], Math.Max(0, (double)g.hp / Math.Max(1, g.max)) * lines);
                if (b3Shown[i] < 0 || real > b3Shown[i]) b3Shown[i] = real; else if (rep) b3Shown[i] = Math.Max(real, b3Shown[i] - Math.Max(4, (b3Shown[i] - real) * 14) * dt);   // 👾 던파처럼
                double left = b3Shown[i];
                Ls[i] = Math.Max(1, (int)Math.Ceiling(left - 1e-9)); fs[i] = left <= 0 ? 0 : (float)(left - (Ls[i] - 1));
                if (b3PrevHp[i] > 0 && g.hp < b3PrevHp[i]) hit = i;
                b3PrevHp[i] = g.hp;
                if (R != null) { double dx = g.x - R.ax, dy = g.y - R.ay, dd = dx * dx + dy * dy; if (dd < best) { best = dd; near = i; } }
            }
            // 2) 고르기 — 맞은 관문이 가장 먼저 (깬 뒤 기다리는 중이어도 · GPT)
            if (b3Lock > 0) b3Lock -= dt;
            if (b3Fade > 0) b3Fade -= dt;
            bool selDead = b3Sel < 0 || b3Sel > 2 || Ls[b3Sel] == 0;
            if (hit >= 0 && hit != b3Sel) { B3Pick(hit, fs); b3Lock = 0.4f; b3Cand = -1; b3DeadT = 0; }
            else if (hit >= 0 && hit == b3Sel) { b3Lock = 0.4f; b3Hold = Mathf.Max(b3Hold, 0.12f); }
            else if (selDead)
            {   // 고른 관문이 깨짐 — 0.3초 파괴 연출 뒤 다음
                b3DeadT += dt;
                if (b3Sel < 0 || b3DeadT >= 0.3f) { b3DeadT = 0; int k = near >= 0 ? near : Array.FindIndex(Ls, v => v > 0); if (k >= 0) B3Pick(k, fs); }
            }
            else if (near >= 0 && near != b3Sel && b3Lock <= 0) { if (b3Cand == near) b3CandT += dt; else { b3Cand = near; b3CandT = 0; } if (b3CandT >= 0.2f) { B3Pick(near, fs); b3Cand = -1; } }
            else b3Cand = -1;
            for (int i = 0; i < 3; i++)
            {   // 3) 연출 — 고른 뒤라 첫 타에 줄이 깨져도 큰 바가 흔들린다 (GPT)
                if (Ls[i] == 0) continue;
                int L = Ls[i]; float f = fs[i];
                if (b3Seen[i] < 0) { b3Seen[i] = L; b3Lag[i] = f; }
                if (L < b3Seen[i])
                {
                    bool ten = (b3Seen[i] - 1) / 10 != (L - 1) / 10; b3Seen[i] = L; bossBreaks++; b3Pop[i] = 0.12f; b3Lag[i] = 1;
                    if (i == b3Sel) { b3Hold = Mathf.Max(b3Hold, 0.08f); b3Shake = 0.06f; b3Flash = 0.06f; for (int k = 0; k < 5; k++) bossShards.Add(new BossShard { p = new Vector2(f, UnityEngine.Random.Range(0.2f, 0.8f)), v = new Vector2(UnityEngine.Random.Range(-120f, 120f), UnityEngine.Random.Range(-150f, -60f)), t = 0 }); }
                    if (Time.unscaledTime - bossSndT > 0.125f) { bossSndT = Time.unscaledTime; OrbitSfx.PlayPitch("break", 0.42f, 1f + 0.12f * (bossBreaks % 5)); }
                    if (ten || L == 1) OrbitSfx.Play("blast", 0.5f);
                }
                else if (L > b3Seen[i]) { b3Seen[i] = L; b3Lag[i] = f; }
                if (i == b3Sel) { if (b3Hold > 0) b3Hold -= dt; else if (b3Lag[i] > f) b3Lag[i] = Mathf.Max(f, b3Lag[i] - dt / 0.45f); }
                else b3Lag[i] = f;
                if (b3Lag[i] < f) b3Lag[i] = f;
                b3Pop[i] -= dt;
            }
            b3Shake -= dt; b3Flash -= dt;
            int sel = Mathf.Clamp(b3Sel, 0, 2); bool alive = Ls[sel] > 0; var col = SweepGame.GateCols[sel];
            // 큰 바 1줄 — 테 색 = 고른 관문 색
            float W = Mathf.Min(311, vw - 640), H = 10, top = (evWarnT > 0 ? 96 : 40) + (sim.M.endless ? 26 : 0);
            float sx = b3Shake > 0 && !reduceMotion ? (Time.frameCount % 2 == 0 ? -2 : 2) : 0;
            var bar = new Rect(vw / 2 - W / 2 - 20 + sx, top, W, H);
            int Lsel = Ls[sel]; float fsel = fs[sel];
            string nm = "<size=14><color=#ffb36b>" + sim.GateName + "</color></size> <size=11><color=#8a93a3>→ " + sim.NextName + "</color></size>" + (alive && Lsel == 1 ? Loc.T("  <size=11><color=#ff8a7a>최종 외피</color></size>") : "") + GateStateTag();
            Lbl(new Rect(bar.x, top - 20, W + 200, 20), nm, label);
            GUI.color = Color.Lerp(Color.white, col, 0.5f); GUI.DrawTexture(new Rect(bar.x - 3, bar.y - 3, bar.width + 6, bar.height + 6), white);
            GUI.color = Color.black; GUI.DrawTexture(new Rect(bar.x - 2, bar.y - 2, bar.width + 4, bar.height + 4), white);
            if (alive)
            {
                GUI.color = Lsel > 1 ? new Color(col.r * 0.42f, col.g * 0.42f, col.b * 0.42f) : new Color(0.16f, 0.08f, 0.06f); GUI.DrawTexture(bar, white);
                GUI.color = new Color(1f, 0.96f, 0.9f, 0.8f); GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * b3Lag[sel], bar.height), white);
                GUI.color = (Lsel & 1) == 0 ? col : Color.Lerp(col, Color.white, 0.25f); GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * fsel, bar.height), white);
                GUI.color = new Color(1, 1, 1, 0.25f); GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * fsel, 3), white);
            }
            else { GUI.color = new Color(0.16f, 0.16f, 0.18f); GUI.DrawTexture(bar, white); }
            GateStateMark(bar);
            if (b3Flash > 0) { GUI.color = new Color(1, 1, 1, 0.85f); GUI.DrawTexture(bar, white); }
            if (b3Fade > 0) { GUI.color = new Color(0, 0, 0, b3Fade / 0.12f * 0.6f); GUI.DrawTexture(bar, white); }
            GUI.color = Color.white;
            for (int i = bossShards.Count - 1; i >= 0; i--)
            {
                var s = bossShards[i]; s.t += dt; if (s.t > 0.4f) { bossShards.RemoveAt(i); continue; }
                bossShards[i] = s;
                float px = bar.x + bar.width * s.p.x + s.v.x * s.t, py = bar.y + bar.height * s.p.y + s.v.y * s.t + 300 * s.t * s.t;
                GUI.color = new Color(1, 1, 1, 1 - s.t / 0.4f); GUI.DrawTexture(new Rect(px, py, 3, 3), white);
            }
            GUI.color = Color.white;
            int fz = 20 + (b3Pop[sel] > 0 ? Mathf.RoundToInt(7 * b3Pop[sel] / 0.12f) : 0);
            string cn = alive ? "<size=" + fz + "><b>×" + Lsel + "</b></size>" : "<size=14>" + Loc.T("파괴") + "</size>";
            for (int k = 0; k < 4; k++) Lbl(new Rect(bar.xMax + 8 + (k == 0 ? 1.5f : k == 1 ? -1.5f : 0), bar.y - 12 + (k == 2 ? 1.5f : k == 3 ? -1.5f : 0), 90, 34), "<color=#000000>" + cn + "</color>", label);
            Lbl(new Rect(bar.xMax + 8, bar.y - 12, 90, 34), "<color=#ffffff>" + cn + "</color>", label);
            // 색 점 셋 — 지름 7 · 간격 26 (세 자리 줄 수가 붙지 않게) · 아래 작은 줄 수 · 깬 건 회색 (숫자 없음)
            float dx0 = bar.xMax + 92;
            Lbl(new Rect(dx0 - 2, top - 20, 120, 20), "<size=11><color=#ffb36b>" + Loc.T("파괴 ") + down + "/3</color></size>", label);
            for (int i = 0; i < 3; i++)
            {
                var dot = new Rect(dx0 + i * 26, top + 1, 7, 7); bool isDown = sim.GateIsDown(i) || Ls[i] == 0;
                if (i == sel && alive) { GUI.color = Color.white; GUI.DrawTexture(new Rect(dot.x - 2, dot.y - 2, 11, 11), texDisc); }
                GUI.color = Color.black; GUI.DrawTexture(new Rect(dot.x - 1, dot.y - 1, 9, 9), texDisc);
                GUI.color = isDown ? new Color(0.4f, 0.4f, 0.44f) : SweepGame.GateCols[i]; GUI.DrawTexture(dot, texDisc); GUI.color = Color.white;
                if (!isDown) Lbl(new Rect(dot.x - 9, top + 8, 26, 14), "<size=" + (9 + (b3Pop[i] > 0 ? 3 : 0)) + "><color=#e9e3d6>" + Ls[i] + "</color></size>", center);
            }
        }
    }
}
