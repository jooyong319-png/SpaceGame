using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 💸 빚 청산 연출 — 동전 줄기 · 명세서
    public partial class SweepHud
    {
        // ───────────────────────────────── 💸 빚 갚기 연출
        // 돈 → 빚 명세서로 동전 줄기 (닿을 때마다 짤랑 · 숫자 도르르) → 「상환」 도장 쾅 → 다 갚으면 「완납」 + 명세서가 부서지고 번쩍 · 큰 「완납!」
        // 판 끝 자동 상환(수입 30%)은 결산 화면에서 작은 명세서로 짧게
        float rpAt = -1; double rpFrom, rpTo, rpOwed; bool rpFull, rpMini, rpStamped, rpBoomed; int rpN, rpHit;
        readonly Vector4[] rpPix = new Vector4[70];
        const float RpGap = 0.07f, RpFly = 0.42f;
        public void Repay()
        {
            double before = sim.S.debt;
            if (!sim.RepayDebt()) return;
            RepayFx(before, sim.S.debt, 0);
        }
        void RepayFx(double from, double to, float delay, bool mini = false)
        {
            rpFrom = from; rpTo = System.Math.Max(0, to); rpFull = to <= 0.5; rpMini = mini && !rpFull;
            rpAt = Time.unscaledTime + delay; rpHit = 0; rpStamped = rpBoomed = false;
            rpN = rpMini ? 6 : rpFull ? 22 : 14;
            rpOwed = 0; if (sim.S.loanLog != null) foreach (var l in sim.S.loanLog) if (l.kind == 0) rpOwed += l.amt * sim.LoanMultNow;
            rpOwed = System.Math.Max(rpOwed, rpFrom);
            for (int i = 0; i < rpPix.Length; i++) rpPix[i] = new Vector4(Random.value, Random.value, (Random.value - 0.5f) * 420, -Random.value * 320);
        }
        bool RpMiniOn => rpAt >= 0 && rpMini;
        string CutTxt(string s) => s.Replace("30%", Mathf.RoundToInt((float)sim.CutRate * 100) + "%");   // 번역 글의 30% 를 실제 몫으로 (칸 · 부품으로 줄어든다)
        void RepayOverlay()
        {
            if (rpAt < 0) return;
            if (rpMini && flow != 1) { rpAt = -1; return; }   // 결산의 자동 상환 표는 결산에서만 (다른 방에선 가게 머리를 덮는다 · 돈은 이미 빠졌다)
            float t = Time.unscaledTime - rpAt; if (t < 0) return;
            float tLast = 0.25f + (rpN - 1) * RpGap + RpFly, tStamp = tLast + 0.05f, tBoom = tStamp + 0.55f;
            float end = rpMini ? tLast + 1.3f : rpFull ? tBoom + 1.9f : tStamp + 1.3f;
            if (t > end) { rpAt = -1; return; }
            float alpha = Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((end - t) / 0.35f);
            var sh = rpMini ? (flow == 1 ? new Rect(12, 14, 260, 70) : new Rect(vw / 2 - 130, 64, 260, 70)) : new Rect(vw / 2 - 160, 170, 320, 170);   // 결산에선 왼쪽 위 빈자리 (가운데면 제목과 두 판 윗머리를 덮는다) · 그동안 앵커는 기다림
            Vector2 from = rpMini ? new Vector2(vw / 2, 330) : new Vector2(vw / 2, 16);
            Vector2 to = new Vector2(sh.center.x, sh.y + (rpMini ? 42 : 72));
            int arrived = 0; float lastHit = -9;
            for (int i = 0; i < rpN; i++) { float ta = 0.25f + i * RpGap + RpFly; if (t >= ta) { arrived++; lastHit = ta; } }
            while (rpHit < arrived) { rpHit++; OrbitSfx.PlayAt("pick", 0.45f, 0.9f + rpHit * 0.035f, 0.03f); }
            double cur = rpFrom - (rpFrom - rpTo) * arrived / rpN;
            bool gone = rpFull && t > tBoom;
            if (!rpMini) { GUI.color = new Color(0, 0, 0, 0.5f * alpha); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); }
            if (!gone)
            {
                float jolt = t - lastHit < 0.06f ? Random.Range(-3f, 3f) : 0;
                var s = new Rect(sh.x + jolt, sh.y + jolt * 0.5f, sh.width, sh.height);
                GUI.color = new Color(0.35f, 0.07f, 0.06f, 0.75f * alpha); GUI.DrawTexture(s, white);
                GUI.color = new Color(HoloRed.r, HoloRed.g, HoloRed.b, 0.07f * alpha);
                for (float y = s.y + 2; y < s.yMax; y += 4) GUI.DrawTexture(new Rect(s.x, y, s.width, 1), white);
                Frame(s, new Color(HoloRed.r, HoloRed.g, HoloRed.b, 0.9f * alpha), 1.5f);
                GUI.color = new Color(1, 1, 1, alpha);
                string rpAmt = "<size=11><color=#ffb3a8>−" + KNum.Fmt(rpFrom - rpTo) + "</color></size>"; float rpAmtW = cost.CalcSize(new GUIContent(rpAmt)).x;
                Lbl(new Rect(s.x + 11, s.y + 8, s.width - 22, 20), Fit("<b><color=#ffd0c8>" + (rpMini ? CutTxt(Loc.T("자동 상환 · 판 수입 30%")) : Loc.T("KESSLER // 빚 명세서")) + "</color></b>", 12, s.width - 36 - rpAmtW, label, 8), label);   // 제목은 금액 앞까지 (영어가 길어 금액과 겹친다)
                Lbl(new Rect(s.x + 14, s.y + 8, s.width - 28, 20), rpAmt, cost);
                if (rpMini) Lbl(new Rect(s.x + 14, s.y + 28, s.width - 28, 34), Loc.T("<size=24><b><color=#ffffff>빚 ") + KNum.Fmt(cur) + "</color></b></size>", label);
                else
                {
                    Lbl(new Rect(s.x + 14, s.y + 34, s.width - 28, 56), Fit("<b><color=#ffffff>" + KNum.Fmt(cur) + "</color></b>", 42, s.width - 28, label, 24), label);   // 큰 금액도 칸 안에 맞춤
                    float paid = Mathf.Clamp01((float)(1 - cur / rpOwed));
                    GUI.color = new Color(HoloRed.r, HoloRed.g, HoloRed.b, 0.2f * alpha); GUI.DrawTexture(new Rect(s.x + 14, s.y + 104, s.width - 28, 9), white);
                    GUI.color = new Color(0.62f, 0.94f, 0.75f, alpha); GUI.DrawTexture(new Rect(s.x + 14, s.y + 104, (s.width - 28) * paid, 9), white);
                    GUI.color = new Color(1, 1, 1, alpha);
                    Lbl(new Rect(s.x + 14, s.y + 118, s.width - 28, 20), Loc.T("<size=11><color=#ffd0c8>갚은 비율</color></size>") + "  <size=11><color=#9ff0bf>" + Mathf.RoundToInt(paid * 100) + "%</color></size>", label);   // % 는 글 바로 뒤 — 오른쪽 끝이면 도장 밑에 깔린다
                }
                // 도장
                if (!rpMini && t > tStamp)
                {
                    if (!rpStamped) { rpStamped = true; OrbitSfx.Play(rpFull ? "buy" : "grab", 0.9f); game.shake = Mathf.Max(game.shake, 0.08f); }
                    float k = Mathf.Clamp01((t - tStamp) / 0.3f); float e = 1 + 2.70158f * Mathf.Pow(k - 1, 3) + 1.70158f * Mathf.Pow(k - 1, 2);   // 튕기며 내려앉는다
                    float sc = Mathf.Lerp(3f, 1f, e);
                    string stw = rpFull ? Loc.T("완납") : Loc.T("상환"); float sw = Mathf.Max(100, center.CalcSize(new GUIContent("<size=26><b>" + stw + "</b></size>")).x + 24); var c = new Vector2(s.xMax - 14 - sw / 2, s.y + 146); var sr = new Rect(c.x - sw / 2 * sc, c.y - 20 * sc, sw * sc, 40 * sc);   // 명세서 아래 오른쪽 빈자리 — 가운데면 남은 빚 숫자 끝을 덮는다
                    var m = GUI.matrix; GUI.matrix = m * Matrix4x4.TRS(c, Quaternion.Euler(0, 0, -12), Vector3.one) * Matrix4x4.TRS(-c, Quaternion.identity, Vector3.one);   // 행렬로 돌린다 — RotateAroundPivot 은 화면 배율이 걸리면 도장이 비켜난다 (복권과 같은 꼴)
                    Frame(sr, new Color(1f, 0.29f, 0.23f, Mathf.Min(1, k * 2) * 0.95f * alpha), 4 * sc);
                    GUI.color = new Color(1, 1, 1, Mathf.Min(1, k * 2) * alpha);
                    Lbl(sr, "<size=" + Mathf.RoundToInt(26 * sc) + "><b><color=#ff4a3a>" + (rpFull ? Loc.T("완납") : Loc.T("상환")) + "</color></b></size>", center);
                    GUI.matrix = m;
                }
            }
            // 동전
            for (int i = 0; i < rpN; i++)
            {
                float tc = t - (0.25f + i * RpGap); if (tc < 0 || tc >= RpFly) continue;
                float k = tc / RpFly, u = 1 - k;
                float sx = from.x + ((i * 37) % 30 - 15), sy = from.y;
                float mx = (sx + to.x) / 2 + ((i * 53) % 120 - 60), my = Mathf.Min(sy, to.y) - 40;
                var p = new Vector2(u * u * sx + 2 * u * k * mx + k * k * to.x, u * u * sy + 2 * u * k * my + k * k * to.y);
                if (!reduceMotion)
                {   // 동전 뒤 둥근 번짐 대신 — 지나온 자리에 네모 픽셀 꼬리 두 점 (사장님 「원 번짐 밤티」 11-22)
                    for (int j = 1; j <= 2; j++)
                    {
                        float kb = Mathf.Max(0, k - j * 0.07f), ub = 1 - kb; var pb = new Vector2(ub * ub * sx + 2 * ub * kb * mx + kb * kb * to.x, ub * ub * sy + 2 * ub * kb * my + kb * kb * to.y); float s2 = j == 1 ? 4 : 3;
                        GUI.color = new Color(1f, 0.82f, 0.4f, j == 1 ? 0.55f : 0.3f); GUI.DrawTexture(new Rect(Mathf.Round(pb.x - s2 / 2), Mathf.Round(pb.y - s2 / 2), s2, s2), white);
                    }
                }
                GUI.color = new Color(1f, 0.85f, 0.45f); GUI.DrawTexture(new Rect(p.x - 7, p.y - 7, 14, 14), texDisc);
                GUI.color = new Color(1f, 0.95f, 0.75f); GUI.DrawTexture(new Rect(p.x - 4, p.y - 5, 5, 5), texDisc);
            }
            // 완납 — 번쩍 · 명세서가 빨간 픽셀로 흩어짐 · 큰 「완납!」
            if (gone)
            {
                float tt = t - tBoom;
                if (!rpBoomed) { rpBoomed = true; OrbitSfx.Play("launch", 0.7f); game.flash = Mathf.Max(game.flash, 0.6f); game.shake = Mathf.Max(game.shake, 0.15f); }
                for (int i = 0; i < rpPix.Length; i++)
                {
                    var q = rpPix[i]; float a = 1 - tt / 1.2f; if (a <= 0) break;
                    float x = sh.x + q.x * sh.width + q.z * tt, y = sh.y + q.y * sh.height + q.w * tt + 520 * tt * tt;
                    GUI.color = new Color(1f, 0.55f, 0.48f, a); GUI.DrawTexture(new Rect(x, y, 6, 6), white);
                }
                float k = Mathf.Clamp01(tt / 0.25f), sc = tt < 0.25f ? Mathf.Lerp(0.4f, 1.15f, k) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((tt - 0.25f) / 0.2f));
                {   // 큰 「완납!」 — 양옆 가로 빛줄 · 가로 섬광 · 꺾쇠 (원 번짐 없이 · 11-22)
                    float fa = Mathf.Clamp01((end - t) / 0.4f), ty = RefH * 0.42f; var gold = new Color(1f, 0.87f, 0.58f);
                    float hw = center.CalcSize(new GUIContent("<size=64" + Loc.T("><b><color=#ffdf95>완납!</color></b></size>"))).x / 2 + 18, rq = (tt - 0.1f) / 1.1f;
                    for (int j = -1; j <= 1; j++) { float L = j == 0 ? 320 : 200; GRay(new Vector2(vw / 2 - hw, ty + j * 18), Vector2.left, L, gold, rq - Mathf.Abs(j) * 0.05f, fa); GRay(new Vector2(vw / 2 + hw, ty + j * 18), Vector2.right, L, gold, rq - Mathf.Abs(j) * 0.05f, fa); }
                    GFlash(new Vector2(vw / 2, ty + 2), gold, (tt - 0.05f) / 0.8f, hw * 1.3f, fa);
                    float d = reduceMotion ? 0 : 24 * (1 - Mathf.Clamp01(tt / 0.3f));
                    Brackets(new Rect(vw / 2 - hw - 12 - d, ty - 46 - d, (hw + 12 + d) * 2, 120 + d * 2), new Color(gold.r, gold.g, gold.b, 0.85f * fa * Mathf.Clamp01(tt / 0.12f)), 16, 2);
                }
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01((end - t) / 0.4f));
                Lbl(new Rect(0, RefH * 0.42f - 50 * sc, vw, 100 * sc), "<size=" + Mathf.RoundToInt(64 * sc) + Loc.T("><b><color=#ffdf95>완납!</color></b></size>"), center);
                Lbl(new Rect(0, RefH * 0.42f + 48, vw, 24), Loc.T("<size=14><color=#ffe9b0>케슬러 금융에 진 빚 전액 상환</color></size>"), center);
            }
            GUI.color = Color.white;
        }


    }
}
