using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        // 임시값: 폭발 0.7, 번쩍임 0.15, 잡음 1.4, 컬러바 2, 회수 2.5, 출근 2.2초.
        const float CrashBoom = 1.75f, CrashFlash = 0.15f, CrashStatic = .75f;
        const float CrashBars = 1.4f;
        int castPhase = -1, castClone, castZone;
        float castAt;
        bool castAdvanced, castBoomed;
        public bool CastOn => castPhase >= 0;

        public void OnGameOverCast()
        {
            castClone = sim.M.clone; castZone = sim.Frontier;
            castAdvanced = false; castBoomed = false; castPhase = 0; castAt = Time.unscaledTime; ChatEvent(3);
        }

        void CastTick()
        {
            if (castPhase == -2) return;
            if (castPhase < 0)
            {
                if (lobby || !sim.R.over) return;   // 로비 · 출동 중엔 시작 안 함
                if (sim.S.dead) { castClone = sim.M.clone; castZone = sim.Frontier; castPhase = 6; castAt = Time.unscaledTime; castAdvanced = false; }   // 껐다 켜거나 로비에서 돌아오면 결산부터
                else if (sim.S.main < 0) { castAdvanced = true; castPhase = 10; castAt = Time.unscaledTime; } // Existing clone needs its first weapon; only death advances the clone.
                return;
            }
            float t = Time.unscaledTime - castAt;
            float limit = castPhase == 0 ? CrashBoom : castPhase == 1 ? CrashFlash : castPhase == 2 ? CrashStatic : castPhase == 3 ? CrashBars : castPhase == 4 ? CloneQueueLen + CloneBodyLen : castPhase == 11 ? CloneBodyLen : castPhase == 10 ? 1f : 0;
            if (castPhase == 4 && !castAdvanced && t >= CloneQueueLen) { sim.NextClone(); game.Save(); castAdvanced = true; }   // 대기열이 밀린 순간 다음 번호
            if (castPhase >= 12 || castPhase == 6 || t < limit) return;   // 6 결산은 단추로 넘어간다   // 12 주포 고르기 · 13 확정 자막은 화면 쪽이 끝낸다
            castAt = Time.unscaledTime;
            if (castPhase == 4 || castPhase == 11)
            {
                if (!castAdvanced) { sim.NextClone(); game.Save(); castAdvanced = true; }
                castPhase = 12;
            }
            else castPhase = castPhase == 10 ? 11 : castPhase == 3 ? 6 : castPhase + 1;   // 컬러바 → 결산
        }

        void ClonePanel()
        {
            float t = Time.unscaledTime - castAt;
            if (castPhase != 0 && castPhase != 1 && castPhase != 12) CastFill(new Color(0.02f, 0.025f, 0.04f, 0.96f));   // 폭발 단계는 판 화면이 보이게
            if (castPhase == 0)
            {
                float k = Mathf.Clamp01(t / 0.95f), tb = t - 0.95f;   // 관문이 화면 쪽으로 다가온다 (0.95초) · 꽉 차는 순간 폭발 (폭발도 맨 위층에 · 사장님 12-04 「뒤에서 터져」)
                CastFill(new Color(0, 0, 0, tb < 0 ? 0.5f * k : Mathf.Max(0, 0.5f - tb * 1.2f)));
                var gt = CastArt("gate/gate_" + Mathf.Clamp(castZone, 0, 10));
                float gcx = vw / 2, gcy = RefH * 0.42f;
                if (gt != null && tb >= 0 && tb < 0.75f && !reduceMotion)
                {   // 관문이 4x4 조각으로 깨져 날아간다
                    float sz = 1150, pc = sz / 4, rot0 = 0.95f * 35, rad = rot0 * Mathf.Deg2Rad, e = 1 - Mathf.Pow(1 - Mathf.Clamp01(tb / 0.75f), 2);
                    for (int i = 0; i < 16; i++)
                    {
                        int px = i % 4, py = i / 4; float h = ((i * 37) % 11) / 11f;
                        var off = new Vector2((px - 1.5f) * pc, (py - 1.5f) * pc);
                        var ro = new Vector2(off.x * Mathf.Cos(rad) - off.y * Mathf.Sin(rad), off.x * Mathf.Sin(rad) + off.y * Mathf.Cos(rad));
                        var c = new Vector2(gcx, gcy) + ro + ro.normalized * (500 + h * 500) * e;
                        var pr = new Rect(c.x - pc / 2, c.y - pc / 2, pc, pc);
                        var old = GUI.matrix; Vector2 pv = old.MultiplyPoint3x4(pr.center);
                        GUIUtility.RotateAroundPivot(rot0 + (h - 0.5f) * 400 * tb, pv);
                        GUI.color = new Color(1, 1, 1, 1 - tb / 0.75f); GUI.DrawTextureWithTexCoords(pr, gt, new Rect(px / 4f, 1 - (py + 1) / 4f, 0.25f, 0.25f)); GUI.color = Color.white;
                        GUI.matrix = old;
                    }
                }
                if (tb >= 0 && tb < 0.7f)
                {   // 파편 사각형 (동그란 빛 없이)
                    for (int i = 0; i < 70; i++)
                    {
                        float h1 = ((i * 73) % 97) / 97f, h2 = ((i * 131) % 89) / 89f, ang = h1 * 6.283f, d = (200 + h2 * 700) * tb * (1 - tb * 0.5f), sq = 3 + ((i * 17) % 5) * 2;
                        Color col = i % 3 == 0 ? Color.white : new Color(1f, 0.55f, 0.25f); col.a = Mathf.Clamp01(1 - tb / 0.7f);
                        CastBox(new Rect(gcx + Mathf.Cos(ang) * d - sq / 2, gcy + Mathf.Sin(ang) * d - sq / 2, sq, sq), col);
                    }
                    if (tb < 0.18f) CastFill(new Color(1, 1, 1, (1 - tb / 0.18f) * (SweepGame.FlashMul > 0 ? 0.9f : 0.3f)));   // 꽉 찬 순간 번쩍
                }
                if (gt != null && tb < 0)
                {
                    float sz = Mathf.Lerp(90, 1150, k * k); var gr = new Rect(vw / 2 - sz / 2, RefH * 0.42f - sz / 2, sz, sz);
                    var old = GUI.matrix; Vector2 pv = old.MultiplyPoint3x4(gr.center);
                    if (!reduceMotion) GUIUtility.RotateAroundPivot(t * 35, pv);
                    GUI.DrawTexture(gr, gt); GUI.matrix = old;
                }
                if (t >= 0.95f && !castBoomed) { castBoomed = true; game.CastBoomFx(); }
                if (reduceMotion || Mathf.FloorToInt(t * 8) % 2 == 0) Frame(new Rect(1, 1, vw - 2, RefH - 2), SweepGame.Red, 1);
                LowerThird(Loc.T("방송 사고"), Loc.T("관문 충돌"), false, t);
            }
            else if (castPhase == 1) { GUI.color = new Color(.88f, .93f, 1f, (reduceMotion || flashLv > 0 ? .08f : .30f) * (1 - Mathf.Clamp01(t / CrashFlash))); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); GUI.color = Color.white; }
            else if (castPhase == 2)
            {
                Static(t);
                CastBox(new Rect(22, 20, 128, 28), new Color(0.22f, 0.24f, 0.28f));
                CastBox(new Rect(32, 29, 9, 9), new Color(0.75f, 0.77f, 0.8f));
                Lbl(new Rect(48, 23, 96, 22), Loc.T("송출 중단"), label);
            }
            else if (castPhase == 3)
            {
                string planet = SweepSim.Orbits[SweepSim.OrbitOrder[Mathf.Clamp(castZone, 0, SweepSim.OrbitOrder.Length - 1)]].name;
                ColorBars(Loc.T("잠시 후 다시 찾아뵙겠습니다"), "EP." + castClone + " · " + Loc.T("청소부") + " #" + castClone + " · " + planet + Loc.T("에서 송출 중단"));
            }
            else if (castPhase == 6) RecapPanel(t);
            else if (castPhase == 4) CloneScene(t, true, castClone + 1);
            else if (castPhase == 11) CloneScene(t, false, sim.M.clone);
            else if (castPhase == 10) ColorBars(Loc.T("방송 준비 중"), "");
            else if (castPhase == 12) MainChoice();
        }

        public void TestCastBoom() { OnGameOverCast(); }
        public void TestCastPick() { castPhase = 11; castAt = Time.unscaledTime; castAdvanced = true; }
        public void TestCastChoose(int i) { if (castPhase == 12 && castPick < 0) { castPick = i; castPickAt = Time.unscaledTime; } }   // 촬영용 — 주포 칩 누르기
    }
}
