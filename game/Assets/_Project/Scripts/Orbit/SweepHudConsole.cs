using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🟦 조종대 위 — 청구서 · 항로 · 복권 홀로그램 · 출동 보고 · 궤도일보 전광판 · 명판 · 파산 덮개 · 막 전환 카드
    public partial class SweepHud
    {
        // ───────────────────────────────── 🟦 홀로그램 청구서 — 조종대 위 발사기에서 떠오른다 (C안)
        static readonly Color Holo = new Color(0.49f, 0.91f, 1f), HoloRed = new Color(1f, 0.55f, 0.48f);
        void HoloBill(bool due)
        {
            var S = sim.S; var M = sim.M;
            float ex = ox + 175, ey = 506;
            var p = new Rect(ox + 75, 184, 200, 258);
            float t = Time.unscaledTime;
            float fl = reduceMotion ? 1 : Mathf.PerlinNoise(t * 1.7f, 0.3f) > 0.78f ? 0.5f + 0.4f * Mathf.PerlinNoise(t * 40, 1.3f) : 1f;   // 가끔 지직
            // 빛기둥
            const int N = 40; float step = (ey - p.y) / N;
            for (int i = 0; i < N; i++)
            {
                float k = i / (float)(N - 1), y = ey - 2 - step * (i + 1), bwid = Mathf.Lerp(76, p.width + 20, k);
                GUI.color = new Color(Holo.r, Holo.g, Holo.b, (0.09f - 0.06f * k) * fl);
                GUI.DrawTexture(new Rect(ex - bwid / 2, y, bwid, step + 0.5f), white);
            }
            // 발사기 (조종대 위 원반)
            Emitter(ex, ey, 1f, Holo, fl);

            // 뒤에 한 장 더 — 빚 명세서 (누르면 대출 창구)
            if (S.debt > 0 && !M.cleanReady)
            {
                var g = new Rect(p.x + 14, p.y - 24, p.width, 30);
                bool gh = g.Contains(Mp);
                GUI.color = new Color(0.02f, 0.035f, 0.05f, 0.72f * fl); GUI.DrawTexture(g, white);   // 창 밖 잔해가 금액 뒤로 비치지 않게 (판 바탕과 같은 값)
                GUI.color = new Color(HoloRed.r, HoloRed.g, HoloRed.b, (gh ? 0.22f : 0.1f) * fl); GUI.DrawTexture(g, white);
                Frame(g, new Color(HoloRed.r, HoloRed.g, HoloRed.b, (gh ? 0.9f : 0.55f) * fl), 1);
                GUI.color = new Color(1, 1, 1, fl);
                Lbl(new Rect(g.x + 8, g.y + 3, g.width - 16, 22), Loc.T("<size=11><color=#ffb3a8>빚 명세서</color></size>"), label);
                Lbl(new Rect(g.x + 8, g.y + 3, g.width - 16, 22), "<size=12><color=#ffb3a8>" + KNum.Fmt(S.debt) + " ▸</color></size>", cost);
                GUI.color = Color.white;
                if (Bt(g, GUIContent.none, GUIStyle.none)) loanOpen = true;
            }

            // 판 — 반투명 · 주사선 · 위아래로 훑는 빛 띠
            GUI.color = new Color(0.02f, 0.035f, 0.05f, 0.72f * fl); GUI.DrawTexture(p, white);          // 어두운 바탕 0.72 — 글자가 뒤와 겹치지 않게
            GUI.color = new Color(0.1f, 0.45f, 0.58f, 0.2f * fl); GUI.DrawTexture(p, white);
            GUI.color = new Color(Holo.r, Holo.g, Holo.b, 0.025f * fl);   // 글 뒤 주사선은 옅게 (design-rules)
            for (float y = p.y + 2; y < p.yMax; y += 4) GUI.DrawTexture(new Rect(p.x, y, p.width, 1), white);
            if (!reduceMotion) { GUI.color = new Color(Holo.r, Holo.g, Holo.b, 0.08f * fl); GUI.DrawTexture(new Rect(p.x, p.y + Mathf.Repeat(t * 50, p.height - 8), p.width, 8), white); }
            Frame(p, new Color(Holo.r, Holo.g, Holo.b, 0.8f * fl), 1.5f);
            GUI.color = new Color(Holo.r, Holo.g, Holo.b, fl);                // 모서리 꺾쇠
            HoloCorners(p, fl);

            GUI.color = new Color(1, 1, 1, fl);
            float x = p.x + 12, w = p.width - 24, y0 = p.y + 8;
            Lbl(new Rect(x, y0, w, 20), paidT > 0 ? Loc.T("<size=12><b><color=#bff4ff>다음 할부</color></b></size>") : Loc.T("<size=12><b><color=#bff4ff>KESSLER // 할부</color></b></size>"), label);   // 납부 직후 부족 글자가 납부 실패처럼 읽히지 않게
            if (M.endless)
            {   // ∞ 무한 궤도 — 청구서 자리에 층
                Lbl(new Rect(x, y0 + 26, w, 20), Fit("<color=#d8ccff>" + sim.EndSectorLabel + "</color>", 12, w, label, 9), label);   // 🌌 무한 궤도 구역 (5층마다 · SweepEndSector.cs)
                Lbl(new Rect(x, y0 + 44, w, 44), "<size=34><b><color=#e6dcff>" + M.depth + Loc.T("층</color></b></size>"), label);
                Lbl(new Rect(x, y0 + 92, w, 20), Loc.T("<size=11><color=#bff4ff>최고 ") + M.bestDepth + Loc.T("층 · ★ ") + M.legend + "</color></size>", label);
                if (S.endFail) Lbl(new Rect(x, y0 + 116, w, 80), Loc.T("<size=12><color=#ffb3a8>유지비 미납 · 무한 궤도 끝\n파산하면 새 회사 (최고 층은 남음)</color></size>"), small);   // ∞ 유지비 미납 안내
                else Lbl(new Rect(x, y0 + 116, w, 80), "<size=11><color=#7fcfe0>" + sim.EndFeeName + " " + KNum.Fmt(sim.EndBillAmount) + " · " + S.endDue + Loc.T("판 뒤 자동 납부") + "\n" + Loc.T("못 내면 무한 궤도 끝") + "</color></size>", small);   // ∞ 영어는 다섯 줄 — 들어가는 높이 (무한 궤도엔 아래 납부 단추가 없다)
            }
            else if (M.cleanReady)
            {
                Lbl(new Rect(x, y0 + 50, w, 70), Loc.T("<size=22><color=#9ff0bf>빚 청산!</color></size>\n<size=12><color=#bff4ff>청산 출동만 남음</color></size>"), center);
            }
            else if (S.bill >= SweepSim.Bills.Length)
            {
                Lbl(new Rect(x, y0 + 30, w, 20), Loc.T("<size=12><color=#7fcfe0>할부 완납</color></size>"), label);
                Lbl(new Rect(x, y0 + 52, w, 20), Loc.T("<size=11><color=#7fcfe0>남은 빚</color></size>"), label);
                Lbl(new Rect(x, y0 + 68, w, 40), Fit("<b><color=#ffb3a8>" + KNum.Fmt(S.debt) + "</color></b>", 28, w, label, 14), label);
                Lbl(new Rect(x, y0 + 110, w, 40), "<size=11><color=#bff4ff>" + (sim.CampaignWorkComplete ? Loc.T("다 갚으면 청산 출동") : (Loc.En ? "Reach the last planet" : "마지막 행성 도착 필요")) + "</color></size>", label);
                GUI.color = Color.white;
                if (HoloBtn(new Rect(x, y0 + 196, w, 30), Loc.T("대출 창구 ▸"), Holo, true, fl)) loanOpen = true;
            }
            else
            {
                var b = SweepSim.Bills[S.bill];
                Lbl(new Rect(x, y0, w, 20), "<size=12><color=#7fcfe0>" + Loc.T("지분") + " " + S.bill + "/" + SweepSim.Bills.Length + "</color></size>", cost);
                Lbl(new Rect(x, y0 + 22, w, 22), "<size=13><color=#dff8ff>" + b.t + "</color></size>", label);
                Lbl(new Rect(x, y0 + 62, w, 38), Fit("<b><color=#e8fbff>" + KNum.Fmt(sim.BillAmount) + "</color></b>", 28, w - 4, label, 16), label);   // 큰 금액(13조 7700억)은 글자를 줄인다
                bool blink = Mathf.Repeat(t, 0.8f) < 0.55f;
                Lbl(new Rect(x, y0 + 98, w, 26), !sim.BillClockRunning ? "<size=11>" + (Loc.En ? "Due timer starts on arrival" : "해당 행성 도착 후 기한 시작") + "</size>" : due ? "<size=16><b><color=" + (blink ? "#ff9b8f" : "#b0564c") + Loc.T(">오늘 납부일</color></b></size>") : Loc.T("<size=12><color=#bff4ff>기한 ▸ ") + S.billDue + (Loc.En && S.billDue == 1 ? " run</color></size>" : Loc.T("판</color></size>")), label);
                float prog = Mathf.Clamp01((float)(S.cash / System.Math.Max(1, sim.BillAmount)));
                GUI.color = new Color(Holo.r, Holo.g, Holo.b, 0.15f * fl); GUI.DrawTexture(new Rect(x, y0 + 126, w, 5), white);
                GUI.color = prog >= 1 ? new Color(0.62f, 0.94f, 0.75f, fl) : new Color(Holo.r, Holo.g, Holo.b, 0.9f * fl); GUI.DrawTexture(new Rect(x, y0 + 126, w * prog, 5), white);
                GUI.color = new Color(1, 1, 1, fl);
                Lbl(new Rect(x, y0 + 132, w, 18), Fit("<color=#dff8ff>" + Loc.T("보유 ") + KNum.Fmt(S.cash) + (S.cash < sim.BillAmount ? "</color><color=#ffc9a0> · " + string.Format(Loc.T("모자람 {0}"), KNum.Fmt(sim.BillAmount - S.cash)) : "") + "</color>", 11, w, label, 8), label);   // 내 돈 · 모자란 돈 (남은 할부는 바로 위 큰 숫자) · 「/ 80억」 뜻을 몰라서 (검토 rv-00 11-22)
                Lbl(new Rect(x, y0 + 150, w, 36), "<size=11><color=#7fcfe0>" + KWrap(b.perk, 11, w) + "</color></size>", small);   // 두 줄까지 (「…」 대신)
                GUI.color = Color.white;
                bool can = S.cash >= sim.BillAmount; double need = sim.BillAmount - S.cash;
                bool loanOk = !can && sim.LoanCap > 0 && need <= sim.LoanCap && (due || S.billDue <= 1);   // 기한 전엔 꺼 둔다 (대출 창구는 위 게이지로 언제든)
                float bw = (w - 6) / 2;
                if (HoloBtn(new Rect(x, y0 + 190, bw, 32), (can ? "<size=14>" + Loc.T("납부") + "</size> <size=10>· Space</size>" : Loc.T("납부")), Holo, can || S.cash >= 1, fl)) { if (can) sim.PayBill(); else BillOpenWin(); }   // 🧾 모자라도 일부 납부 — 납부 창 · 조종실은 단추로 낸다 (사장님 「스페이스로 내는 걸 알 방법이 없음」 11-07)
                if (HoloBtn(new Rect(x + bw + 6, y0 + 190, bw, 32), Loc.T("대출로"), HoloRed, loanOk, fl)) RequestLoan(need, true);
                GUI.color = new Color(1, 1, 1, fl);
                bool loanOv = new Rect(x + bw + 6, y0 + 190, bw, 32).Contains(Mp);
                string foot = loanOk ? (loanOv ? "<color=#ffb3a8>" + KNum.Need(need) + Loc.T(" 빌려 납부 · 빚 +") + KNum.Need(need * sim.LoanMultNow) + "</color>" : "") : can ? "" : !(due || S.billDue <= 1) ? "" : (sim.LoansLeft <= 0 ? Loc.T("<color=#7fcfe0>대출 3회 소진</color>") : Loc.T("<color=#7fcfe0>마지막 할부는 대출 불가</color>"));   // 기한 전엔 한도 글을 안 띄운다 (단추가 꺼져 있다) · 빚 얼마는 [대출로]에 올렸을 때만
                if (paidT <= 0) Lbl(new Rect(x - 6, y0 + 224, w + 12, 18), "<size=11>" + foot + "</size>", center);
                GUI.color = Color.white;
            }
            GUI.color = Color.white;
            if (dueNag > 0) Lbl(new Rect(p.x - 40, p.y - 50, p.width + 80, 20), Loc.T("<color=#ff9b8f><size=12>납부일: 먼저 갚거나 · 대출받거나 · 파산</size></color>"), center);
        }

        bool HoloBtn(Rect r, string s, Color c, bool on, float fl)
        {
            bool ov = on && r.Contains(Mp);
            GUI.color = new Color(c.r, c.g, c.b, (on ? (ov ? 0.38f : 0.2f) : 0.04f) * fl); GUI.DrawTexture(r, white);
            Frame(r, new Color(c.r, c.g, c.b, (on ? 0.95f : 0.25f) * fl), ov ? 2 : 1);
            GUI.color = new Color(1, 1, 1, (on ? 1 : 0.35f) * fl);
            Lbl(r, "<size=14><b>" + s + "</b></size>", center);
            GUI.color = Color.white;
            return Bt(r, GUIContent.none, GUIStyle.none) && on;
        }

        // ───────────────────────────────── 조종실 물건들 (사장님 BBA + 홀로그램 셋 09-24)
        static readonly Color Amber3 = new Color(1f, 0.67f, 0.24f);
        float Flick(float seed) => reduceMotion ? 1 : Mathf.PerlinNoise(Time.unscaledTime * 1.7f, seed) > 0.8f ? 0.5f + 0.4f * Mathf.PerlinNoise(Time.unscaledTime * 40, seed + 1) : 1f;

        // 🔷 홀로 판 네 모서리 꺾쇠 — PixelLab UI 세트 2 (판은 반투명 빛 그대로) · 그림 없으면 막대
        static Texture2D holoCornerTex;
        void HoloCorners(Rect p, float fl)
        {
            ResTex(ref holoCornerTex, "cockpit/holo_corner");
            if (holoCornerTex == null)
            {
                foreach (var c in new[] { new Vector2(p.x, p.y), new Vector2(p.xMax - 10, p.y), new Vector2(p.x, p.yMax - 3), new Vector2(p.xMax - 10, p.yMax - 3) }) GUI.DrawTexture(new Rect(c.x, c.y, 10, 3), white);
                return;
            }
            const float s = 16, o = 3;
            GUI.color = new Color(1, 1, 1, fl);
            GUI.DrawTextureWithTexCoords(new Rect(p.x - o, p.y - o, s, s), holoCornerTex, new Rect(0, 0, 1, 1));
            GUI.DrawTextureWithTexCoords(new Rect(p.xMax + o - s, p.y - o, s, s), holoCornerTex, new Rect(1, 0, -1, 1));
            GUI.DrawTextureWithTexCoords(new Rect(p.x - o, p.yMax + o - s, s, s), holoCornerTex, new Rect(0, 1, 1, -1));
            GUI.DrawTextureWithTexCoords(new Rect(p.xMax + o - s, p.yMax + o - s, s, s), holoCornerTex, new Rect(1, 1, -1, -1));
        }

        static Texture2D bbAnim; float bbPressK;   // 🧯 파산 단추 애니
        // 🔷 발사기 — 원반 · 둥근 렌즈 빛 대신 도트 육각 받침판 + 네모 렌즈 + 세로 빛줄 + 주사선 (사장님 「원형 다 개선해」 11-22 · 옛 그림 cockpit/holo_base 는 둥근 원반이라 안 씀)
        /// <summary>도트 육각판 — 가운데 줄이 가장 넓고 위아래로 좁아짐 (2px 줄 계단 · 좌우 끝이 뾰족)</summary>
        void HexPlate(float cx, float y, float w, float h, Color c)
        {
            GUI.color = c; int n = Mathf.Max(2, Mathf.RoundToInt(h / 2)); float rh = h / n;
            for (int j = 0; j < n; j++)
            {
                float v = (j + 0.5f) / n, hw = Mathf.Round(w * 0.5f * (0.64f + 0.36f * (1 - Mathf.Abs(2 * v - 1))));
                GUI.DrawTexture(new Rect(Mathf.Round(cx) - hw, Mathf.Round(y + j * rh), hw * 2, Mathf.Round(y + (j + 1) * rh) - Mathf.Round(y + j * rh)), white);
            }
        }
        void Emitter(float ex, float ey, float e, Color hc, float fl)
        {
            float w = Mathf.Round(140 * e), th = Mathf.Max(10, Mathf.Round(28 * e)), fr = Mathf.Max(4, Mathf.Round(7 * e)), ty = Mathf.Round(ey - 8 * e);   // 폭 · 윗면 높이 · 옆면 두께 · 윗면 위
            HexPlate(ex, ty + fr + 4, w + 8, th, new Color(0, 0, 0, 0.45f));                                    // 그림자
            HexPlate(ex, ty + fr, w, th, new Color(0.08f, 0.11f, 0.16f));                                         // 옆면
            HexPlate(ex, ty, w, th, new Color(0.17f, 0.23f, 0.31f));                                              // 윗면
            HexPlate(ex, ty + Mathf.Round(th * 0.18f), Mathf.Round(w * 0.74f), Mathf.Round(th * 0.64f), new Color(hc.r * 0.22f, hc.g * 0.24f, hc.b * 0.3f));   // 안쪽 판
            float topW = Mathf.Round(w * 0.64f);
            GUI.color = new Color(0.36f, 0.46f, 0.6f, 0.9f); GUI.DrawTexture(new Rect(Mathf.Round(ex - topW / 2), ty, topW, 1), white);   // 윗변 1px 반사
            GUI.color = new Color(hc.r, hc.g, hc.b, 0.55f * fl);                                                  // 좌우 끝 네모 픽셀 (홀로 꺾쇠와 같은 청록)
            float tipY = Mathf.Round(ty + th / 2 - 1), tipX = Mathf.Round(w / 2);
            GUI.DrawTexture(new Rect(Mathf.Round(ex) - tipX - 1, tipY, 2, 2), white); GUI.DrawTexture(new Rect(Mathf.Round(ex) + tipX - 1, tipY, 2, 2), white);
            // 렌즈 — 가로 네모 틈 + 가운데 1px 밝은 줄 (홀로그램 따라 지직)
            float lw = Mathf.Round(64 * e), lh = Mathf.Max(3, Mathf.Round(6 * e)), ly = Mathf.Round(ey + 2 * e - lh / 2);
            GUI.color = new Color(hc.r, hc.g, hc.b, 0.75f * fl); GUI.DrawTexture(new Rect(Mathf.Round(ex - lw / 2), ly, lw, lh), white);
            GUI.color = new Color(Mathf.Lerp(hc.r, 1, 0.6f), Mathf.Lerp(hc.g, 1, 0.6f), Mathf.Lerp(hc.b, 1, 0.6f), 0.9f * fl); GUI.DrawTexture(new Rect(Mathf.Round(ex - lw * 0.35f), ly + Mathf.Floor(lh / 2), Mathf.Round(lw * 0.7f), 1), white);
            // 세로 빛줄 — 렌즈에서 위로 1px 선 일곱 줄 (가운데 길고 밝게 · 위로 갈수록 흐림)
            for (int i = -3; i <= 3; i++)
            {
                float x = Mathf.Round(ex + i * 9 * e), L = Mathf.Round((i == 0 ? 46 : 34 - Mathf.Abs(i) * 6) * e), ba = (i == 0 ? 0.42f : 0.3f - Mathf.Abs(i) * 0.06f) * fl;
                for (int s = 0; s < 4; s++) { GUI.color = new Color(hc.r, hc.g, hc.b, ba * (1 - s / 4f)); GUI.DrawTexture(new Rect(x, ly - Mathf.Round(L * (s + 1) / 4), 1, Mathf.Round(L * (s + 1) / 4) - Mathf.Round(L * s / 4)), white); }
                if (!reduceMotion && (i & 1) == 0) { float q = Mathf.Repeat(Time.unscaledTime * 0.9f + i * 0.31f, 1f); GUI.color = new Color(hc.r, hc.g, hc.b, 0.7f * (1 - q) * fl); GUI.DrawTexture(new Rect(x, Mathf.Round(ly - L * q) - 1, 2, 2), white); }   // 위로 올라가는 네모 픽셀
            }
            // 주사선 — 렌즈 바로 위 가로 1px 줄 넷 (위로 갈수록 짧고 흐림)
            for (int k = 1; k <= 4; k++) { float sw = Mathf.Round(w * (0.56f - k * 0.06f)); GUI.color = new Color(hc.r, hc.g, hc.b, (0.16f - k * 0.03f) * fl); GUI.DrawTexture(new Rect(Mathf.Round(ex - sw / 2), ly - k * 4, sw, 1), white); }
            GUI.color = Color.white;
        }

        /// <summary>홀로그램 바탕 — 원반 · 빛기둥 · 반투명 판 · 주사선 · 꺾쇠</summary>
        void HoloBase(Rect p, float ex, float ey, float emW, Color hc, float fl, bool hover)
        {
            const int N = 30; float step = (ey - p.y) / N;
            for (int i = 0; i < N; i++)
            {
                float k = i / (float)(N - 1), y = ey - 2 - step * (i + 1), bwid = Mathf.Lerp(emW * 0.55f, p.width + 16, k);
                GUI.color = new Color(hc.r, hc.g, hc.b, (0.09f - 0.06f * k) * fl);
                GUI.DrawTexture(new Rect(ex - bwid / 2, y, bwid, step + 0.5f), white);
            }
            Emitter(ex, ey, emW / 140f, hc, fl);
            GUI.color = new Color(0.02f, 0.035f, 0.05f, 0.72f * fl); GUI.DrawTexture(p, white);          // 어두운 바탕 — 뒤가 비쳐 글자와 겹치지 않게
            GUI.color = new Color(hc.r * 0.3f, hc.g * 0.4f, hc.b * 0.5f, (hover ? 0.34f : 0.22f) * fl); GUI.DrawTexture(p, white);
            GUI.color = new Color(hc.r, hc.g, hc.b, 0.025f * fl);
            for (float y = p.y + 2; y < p.yMax; y += 4) GUI.DrawTexture(new Rect(p.x, y, p.width, 1), white);
            if (!reduceMotion) { GUI.color = new Color(hc.r, hc.g, hc.b, 0.08f * fl); GUI.DrawTexture(new Rect(p.x, p.y + Mathf.Repeat(Time.unscaledTime * 50 + p.x, p.height - 8), p.width, 8), white); }
            Frame(p, new Color(hc.r, hc.g, hc.b, (hover ? 1f : 0.8f) * fl), hover ? 2f : 1.5f);
            GUI.color = new Color(hc.r, hc.g, hc.b, fl);
            HoloCorners(p, fl);
            GUI.color = Color.white;
        }

        // 🟦 항로 홀로그램 — 행성 다섯 빛 구슬 · 열린 곳은 누르면 간다 · 판매 중이면 허가증 (두 번)
        // 🧭 항로 — B 「한 장씩 넘기기」 (사장님 09-26 · 시안 https://claude.ai/artifact/WLid5UFWSgJxQ1LM9chNDH)
        //    행성 하나를 크게 · ◀ ▶ · 휠로 넘기면 그 궤도로 바로 정해진다. 아래 점 · 특성 칩(값 · 체력 · 폭풍 · 중력 · 고리 틈 · 부착물) · 의뢰
        GUIStyle descWrap;
        public void TestRoute(int k) => routeBrowse = k;                        // 에디터 시험용 — 다이얼을 k 번째 칸으로
        int routeBrowse = -1;                                                   // 보고 있는 칸 (열린 행성 + 다음 하나 안에서) · -1 = 지금 궤도
        readonly List<int> routeVis = new List<int>(); readonly List<(string, Color)> chipBuf = new List<(string, Color)>(); readonly List<float> chipW = new List<float>();   // OnGUI 마다 새 목록 대신 재사용
        void RouteHolo()
        {
            if(SweepSim.VoyageStart && !sim.M.endless)
            {
                var box=new Rect(ox+685,248,200,200);float flick=Flick(2.1f);HoloBase(box,ox+785,506,140,Holo,flick,false);
                Lbl(new Rect(box.x+8,box.y+8,184,24),Loc.En?"VOYAGE // Earth":"항해 // 지구 출발",center);
                int fo=SweepSim.OrbitOrder[sim.Frontier];   // 🧭 지구 ▸ 최고 도달 행성 · 몇 번째인지 (딱 보면 아는 항로)
                var icon=PlanetArt.Icon(SweepSim.OrbitOrder[0]);GUI.DrawTextureWithTexCoords(new Rect(box.x+22,box.y+44,52,52),icon.texture,SprUV(icon));
                Lbl(new Rect(box.x+74,box.y+56,52,28),"<size=18><color=#8fd3ff>▸</color></size>",center);
                var far=PlanetArt.Icon(fo);GUI.DrawTextureWithTexCoords(new Rect(box.x+126,box.y+44,52,52),far.texture,SprUV(far));
                Lbl(new Rect(box.x+8,box.y+110,184,24),Fit((Loc.En?"Farthest · ":"최고 도달 · ")+SweepSim.Orbits[fo].name,13,180,center,10),center);
                Lbl(new Rect(box.x+8,box.y+136,184,22),"<size=12><color=#8fa6c0>"+string.Format(Loc.T("도달 행성 {0} / {1}"),sim.Frontier+1,SweepSim.OrbitOrder.Length)+"</color></size>",center);   // 무엇의 15인지 (검토 gear-100 · gear-62 11-22)
                return;
            }

            var S = sim.S; var M = sim.M;
            var p = new Rect(ox + 685, 248, 200, 200);
            float fl = Flick(2.1f);
            HoloBase(p, ox + 785, 506, 140, Holo, fl, false);
            GUI.color = new Color(1, 1, 1, fl);
            var vis = routeVis; vis.Clear(); foreach (int oi2 in SweepSim.OrbitOrder) { vis.Add(oi2); if (!sim.Open(oi2)) break; }
            int cur = Mathf.Max(0, vis.IndexOf(S.orbit));
            if (routeBrowse < 0 || routeBrowse >= vis.Count) routeBrowse = cur;
            if (routeBrowse < vis.Count && sim.Open(vis[routeBrowse]) && vis[routeBrowse] != S.orbit) routeBrowse = cur;   // 다른 데서 궤도가 바뀌면 따라간다
            Lbl(new Rect(p.x + 10, p.y + 5, p.width - 20, 20), Loc.T("<size=12><b><color=#bff4ff>NAV // 위치</color></b></size>"), label);
            Lbl(new Rect(p.x + 10, p.y + 5, p.width - 20, 20), "<size=11><color=#7fcfe0>" + (routeBrowse + 1) + " / " + vis.Count + "</color></size>", cost);
            if (M.cleanReady)
            {
                Lbl(new Rect(p.x + 10, p.y + 60, p.width - 20, 40), Loc.T("<size=12><color=#bff4ff>청산 출동 · 끝까지</color></size>"), center);
                GUI.color = Color.white; return;
            }
            void Browse(int d)
            {
                routeBrowse = (routeBrowse + d + vis.Count) % vis.Count;
                int pi = vis[routeBrowse];
                if (sim.Open(pi) && pi != S.orbit) { sim.SetOrbit(pi); }
                OrbitSfx.Play("tick", 0.5f);
            }
            var ev = Event.current;
            if (Et == EventType.ScrollWheel && p.Contains(Mp)) { Browse(ev.delta.y > 0 ? 1 : -1); ev.Use(); }
            int show = vis[routeBrowse]; var so = SweepSim.Orbits[show]; bool open = sim.Open(show);
            // ◀ 큰 행성 ▶
            if (HoloBtn(new Rect(p.x + 8, p.y + 34, 24, 50), "<size=13>◀</size>", Holo, true, fl)) Browse(-1);
            if (HoloBtn(new Rect(p.xMax - 32, p.y + 34, 24, 50), "<size=13>▶</size>", Holo, true, fl)) Browse(1);
            GUI.color = new Color(1, 1, 1, fl);
            var big = new Rect(p.center.x - 30, p.y + 26, 60, 60);
            Brackets(new Rect(big.x - 6, big.y - 6, big.width + 12, big.height + 12), new Color(Holo.r, Holo.g, Holo.b, 0.6f * fl), 8, 1);   // 행성 뒤 둥근 후광 대신 홀로 꺾쇠 (11-22)
            GUI.color = open ? new Color(1, 1, 1, fl) : new Color(0.25f, 0.28f, 0.32f, 0.9f * fl); var bs = PlanetArt.Icon(show); GUI.DrawTextureWithTexCoords(big, bs.texture, SprUV(bs));   // 출동 화면과 같은 그림
            if (!open) { GUI.color = new Color(1, 1, 1, fl); Lbl(big, "<size=20><b>?</b></size>", center); }
            GUI.color = new Color(1, 1, 1, fl);
            Lbl(new Rect(p.x + 6, p.y + 84, p.width - 12, 22), "<size=13><b><color=#ffdf95>" + so.name + "</color></b>" + (open ? "" : Loc.T("  <color=#ffb3a8>다음</color>")) + "</size>", center);
            {   // 🪐 두 줄까지 접고, 그래도 넘치면 한 치수 작게 (사장님 「행성 설명 잘림」 09-30)
                if (descWrap == null) descWrap = new GUIStyle(center) { wordWrap = true };
                var dr = new Rect(p.x + 6, p.y + 102, p.width - 12, 27);
                descWrap.fontSize = 9;   // 꼴 크기로 재야 줄 바꿀 자리가 맞는다 (글 안 <size> 에만 두면 영어 첫 줄이 판 밖으로)
                string kw = KWrap(so.desc, 9, dr.width - 4, descWrap);   // 낱말 단위로 미리 접음 — 유니티 줄바꿈은 낱말 가운데서 자른다(「값이 가 / 장 큼」)
                if (kw.Split('\n').Length > 2) { descWrap.fontSize = 8; kw = KWrap(so.desc, 8, dr.width - 4, descWrap); }
                string dt = "<color=#7fcfe0>" + kw + "</color>";
                Lbl(dr, dt, descWrap);
            }
            // 점 — 어디쯤인지
            float dw = 9, dx0 = p.center.x - vis.Count * dw / 2;
            for (int k = 0; k < vis.Count; k++)
            {
                var dr = new Rect(dx0 + k * dw + 1, p.y + 131, 6, 6);   // 설명이 두 줄이라 아래로
                bool on = k == routeBrowse, lk = !sim.Open(vis[k]);
                if (lk) Frame(dr, new Color(Holo.r, Holo.g, Holo.b, 0.6f * fl), 1);
                else { GUI.color = on ? new Color(1f, 0.87f, 0.58f, fl) : new Color(Holo.r, Holo.g, Holo.b, 0.4f * fl); GUI.DrawTexture(dr, white); }
                GUI.color = Color.white;
                if (Bt(new Rect(dr.x - 1, dr.y - 3, 9, 12), GUIContent.none, GUIStyle.none)) Browse(k - routeBrowse);
            }
            // 특성 칩
            {
                var chips = chipBuf; chips.Clear();
                int trt = sim.M.endless && show == S.orbit ? SweepSim.EndTraitOf(sim.M.depth) : SweepSim.TraitOf(show); if (trt > 0) chips.Add(("★ " + SweepSim.TraitName[trt], new Color(1f, 0.87f, 0.58f)));   // 🪐 행성 특성
                chips.Add((Loc.T("값 ×") + KNum.Fmt(SweepSim.PlanetMulOf(show)), new Color(0.62f, 0.94f, 0.75f)));   // 📈 행성 한 칸 = ×3
                chips.Add((Loc.T("체력 ×") + so.hp, new Color(1f, 0.7f, 0.66f)));
                if (so.storm) chips.Add((Loc.T("폭풍"), new Color(0.62f, 0.94f, 0.75f)));
                if (so.pull > 0) chips.Add((Loc.T("중력"), new Color(0.75f, 0.96f, 1f)));
                if (so.shard) chips.Add((Loc.T("얼음 결정"), new Color(0.75f, 0.96f, 1f)));
                if (so.gap > 0) chips.Add((Loc.T("고리 틈"), new Color(0.75f, 0.96f, 1f)));
                chips.Add((Loc.T("부착물 ") + Mathf.RoundToInt((float)so.att * 100) + "%", new Color(0.75f, 0.96f, 1f)));
                // 🌐 칩이 두 줄에 들어갈 때까지 칩 글자를 줄인다 (영어 · 아래 의뢰 줄과 안 겹치게)
                int cfs = 9; float lineW = 0; var widths = chipW;
                for (; cfs >= 7; cfs--)
                {
                    widths.Clear(); lineW = 0; int rows = 1; float tx = p.x + 8;
                    foreach (var c in chips) { float cwd = label.CalcSize(new GUIContent("<size=" + cfs + ">" + c.Item1 + "</size>")).x + 8; widths.Add(cwd); lineW += cwd + 3; }
                    float sx = p.center.x - Mathf.Min(lineW, p.width - 12) / 2; tx = sx;
                    foreach (var wd in widths) { if (tx + wd > p.xMax - 6) { tx = p.x + 8; rows++; } tx += wd + 3; }
                    if (rows <= 2) break;
                }
                cfs = Mathf.Max(cfs, 7);
                float cx = p.center.x - Mathf.Min(lineW, p.width - 12) / 2, cy = p.y + 140, x0 = cx;
                for (int k = 0; k < chips.Count; k++)
                {
                    if (cx + widths[k] > p.xMax - 6) { cx = p.x + 8; cy += 14; }
                    var cr = new Rect(cx, cy, widths[k], 13); var c = chips[k].Item2;
                    Frame(cr, new Color(c.r, c.g, c.b, 0.6f * fl), 1);
                    GUI.color = new Color(1, 1, 1, fl); Lbl(new Rect(cr.x, cr.y - 2, cr.width, 16), "<size=" + cfs + "><color=#" + Hex(c) + ">" + chips[k].Item1 + "</color></size>", center);
                    cx += widths[k] + 3;
                }
            }
            GUI.color = new Color(Holo.r, Holo.g, Holo.b, 0.35f * fl);
            for (float xx = p.x + 10; xx < p.xMax - 10; xx += 6) GUI.DrawTexture(new Rect(xx, p.y + 169, 3, 1), white);
            GUI.color = new Color(1, 1, 1, fl);
            // 아래 — 열린 행성이면 의뢰 · 다음 행성이면 항로 사러
            if (!open)
            {
                bool nextUp = sim.HasGate && show == SweepSim.OrbitOrder[sim.Frontier + 1];
                GUI.color = new Color(1, 1, 1, fl);
                var gr = new Rect(p.x + 10, p.y + 171, p.width - 20, 18);
                if (nextUp) Marquee(gr, "<color=#ffb36b>🛰 " + (sim.GateReady ? sim.GateName + " " + Mathf.CeilToInt((float)sim.GateLeft * 100) + Loc.T("% · 부수면 해금") : sim.GateLockReason + Loc.T(" 시 관문 방어막 해제")) + "</color>", 11, center);   // 🛰 관문 · 📜 길면 흐른다
                else Lbl(gr, Loc.T("<size=11><color=#8a93a3>앞 행성 관문부터</color></size>"), center);
                Lbl(new Rect(p.x + 6, p.y + 186, p.width - 12, 14), Fit(Loc.T("<color=#bff4ff>출동하면 지금 궤도 · </color><color=#ffdf95>") + SweepSim.Orbits[S.orbit].name + "</color>", 9, p.width - 14, label, 8), center);   // 🧭 다음 행성을 보고 있어도 실제로 가는 곳
            }
            GUI.color = Color.white;
        }

        // 🩷 복권 홀로그램 (출동 버튼 오른쪽) — 누르면 복권 창
        void LottoHolo()
        {
            var p = new Rect(ox + 570, 404, 108, 92);                            // 항로 홀로그램 왼쪽 아래를 덮지 않는 자리
            bool ov = p.Contains(Mp);
            float fl = Flick(5.3f);
            HoloBase(p, ox + 624, 524, 100, Holo, fl, ov);                                  // 다른 홀로그램과 같은 청록
            GUI.color = new Color(1, 1, 1, fl);
            Lbl(new Rect(p.x, p.y + 6, p.width, 18), "<size=11><b><color=#bff4ff>SCRATCH</color></b></size>", center);
            Lbl(new Rect(p.x, p.y + 26, p.width, 32), Loc.T("<size=22><b><color=#e8fbff>복권</color></b></size>"), center);
            Lbl(new Rect(p.x, p.y + 62, p.width, 18), (sim.ScratchLeft > 0 ? Loc.T("<size=11><color=#7fcfe0>공짜 표 ") + sim.ScratchLeft + Loc.T("장</color></size>") : Loc.T("<size=11><color=#7fcfe0>공짜 표 없음</color></size>")), center);
            GUI.color = Color.white;
            if (Bt(p, GUIContent.none, GUIStyle.none)) { lottoOpen = true; OrbitSfx.Play("tick", 0.6f); }
        }

        // 📺 출동 보고 — 초록 브라운관 (B) · 최근 출동 여섯 번 벌이 막대
        void CrtReport(Rect r)
        {
            var S = sim.S;
            GUI.color = new Color(0, 0, 0, 0.45f); GUI.DrawTexture(new Rect(r.x + 3, r.y + 5, r.width, r.height), white);
            GUI.color = new Color(0.2f, 0.23f, 0.18f); GUI.DrawTexture(r, white);
            Frame(r, new Color(0.3f, 0.34f, 0.26f), 2);
            var sc = new Rect(r.x + 7, r.y + 7, r.width - 14, r.height - 14);
            GUI.color = new Color(0.045f, 0.07f, 0.045f); GUI.DrawTexture(sc, white);
            GUI.color = new Color(0.55f, 1f, 0.6f, 0.035f); GUI.DrawTexture(new Rect(sc.x + 6, sc.y + 6, sc.width - 12, sc.height - 12), white);   // 둥근 빛 대신 — 안쪽 네모만 살짝 밝게 · 가장자리는 사각 띠로 어둡게 (11-22)
            EdgeShade(sc, new Color(0, 0, 0, 0.45f), 12, 4);
            if (!reduceMotion) { GUI.color = new Color(0.55f, 1f, 0.6f, 0.06f); GUI.DrawTexture(new Rect(sc.x, sc.y + Mathf.Repeat(Time.unscaledTime * 18f, sc.height - 2), sc.width, 2), white); }   // 천천히 내려가는 밝은 주사선 한 줄
            GUI.color = Color.white;
            bool cur = Mathf.Repeat(Time.unscaledTime, 1f) < 0.55f;
            float x = sc.x + 6, w = sc.width - 12;
            Lbl(new Rect(x, sc.y + 2, w, 18), "<size=11><color=#8dff9a>> " + (Loc.En ? "Fleet " + sim.M.company + Loc.T("대 · 출동 #") : sim.M.company + Loc.T("대 · 출동 #")) + S.runs + "</color></size>", label);   // 몇 대째 (황동 명판 없음)
            if (S.lastBroke < 0) Lbl(new Rect(x, sc.y + 24, w, 40), Loc.T("<size=11><color=#8dff9a>기록 없음") + (cur ? "▮" : "") + "</color></size>", label);
            else
            {
                var h = S.runEarn; int n = h.Count; double mx = 1; foreach (var v in h) mx = System.Math.Max(mx, v);
                var bar = new Rect(x, sc.y + 22, w, 38); float bw = (w - 5 * 3) / 6f;
                for (int i = 0; i < 6; i++)
                {
                    int k = n - 6 + i; if (k < 0) continue;
                    float bh = Mathf.Max(2, bar.height * (float)(h[k] / mx));
                    GUI.color = new Color(0.55f, 1f, 0.6f, k == n - 1 ? 0.95f : 0.45f);
                    GUI.DrawTexture(new Rect(bar.x + i * (bw + 3), bar.yMax - bh, bw, bh), white);
                }
                GUI.color = Color.white;
                double lE = S.lastClaw + S.lastDrone + S.lastBlast;
                Lbl(new Rect(x, sc.y + 62, w, 18), Fit(Loc.T("<size=10><color=#6fd67a>부순 것").Replace("<size=10>", "") + " " + S.lastBroke + Loc.T(" · 연쇄 ") + S.lastChain + "</color>", 10, w, label, 8), label);   // 짧게 · 칸에 맞춤
                Lbl(new Rect(x, sc.y + 78, w, 22), "<size=14><b><color=#b8ffc0>+" + KNum.Fmt(lE) + "</color></b><color=#8dff9a>" + (cur ? " ▮" : "") + "</color></size>", label);
            }
            GUI.color = new Color(0, 0, 0, 0.28f);
            for (float y = sc.y; y < sc.yMax; y += 3) GUI.DrawTexture(new Rect(sc.x, y, sc.width, 1), white);
            GUI.color = Color.white;
        }

        // 🟧 궤도일보 — LED 전광판 (B) · 글자가 흘러간다 · 누르면 신문
        GUIStyle ledSt, ledR;
        Rect monRect;
        void LedNews(Rect r)
        {
            var S = sim.S; var M = sim.M;
            if (ledSt == null) { ledSt = new GUIStyle(label) { wordWrap = false, clipping = TextClipping.Overflow }; ledR = new GUIStyle(label) { alignment = TextAnchor.UpperRight }; }
            bool ov = r.Contains(Mp);
            GUI.color = new Color(0, 0, 0, 0.45f); GUI.DrawTexture(new Rect(r.x + 3, r.y + 5, r.width, r.height), white);
            GUI.color = new Color(0.045f, 0.035f, 0.028f); GUI.DrawTexture(r, white);
            Frame(r, ov ? Amber3 : new Color(0.17f, 0.15f, 0.13f), 3);
            int unread = sim.Unread;
            Lbl(new Rect(r.x + 10, r.y + 6, r.width - 20, 18), (Loc.En ? "<size=10><color=#ffab3d>NEWS · Day " + S.runs + "</color></size>" : "<size=10><color=#ffab3d>ORBIT NEWS · " + S.runs + "일째</color></size>"), label);
            if (unread > 0) Lbl(new Rect(r.x + 10, r.y + 6, r.width - 20, 18), Loc.T("<size=10><color=#ff5a3a>●</color> <color=#ffab3d>새 ") + unread + "</color></size>", ledR);
            string a = M.news.Count > 0 ? (unread > 0 ? Loc.T("속보 ▸ ") : "") + Loc.TC(M.news[M.news.Count - 1].head) : Loc.T("오늘은 조용함");
            LedStrip(new Rect(r.x + 8, r.y + 26, r.width - 16, 34), a, 15, 38f);
            if (S.front1 >= 0 && S.front2 >= 0 && !frontOpen)
            {   // ★ 내일 1면 — 창을 띄우지 않고 모니터 아랫줄 단추 하나 (창이면 조종실 창문 한가운데를 덮는다)
                var fb = new Rect(r.x + 6, r.yMax - 28, r.width - 12, 22); float pp = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5);
                bool fov = fb.Contains(Mp);
                GUI.color = new Color(0.35f, 0.08f, 0.26f, fov ? 1f : 0.7f + 0.3f * pp); GUI.DrawTexture(fb, white); Frame(fb, new Color(1f, 0.36f, 0.81f), 1); GUI.color = Color.white;
                Lbl(fb, Loc.T("<size=11><b><color=#ffd6f2>★ 내일 1면 고르기 ▸</color></b></size>"), center);
                if (Bt(fb, GUIContent.none, GUIStyle.none)) { frontOpen = true; OrbitSfx.Play("tick", 0.6f); }
            }
            else Lbl(new Rect(r.x + 10, r.yMax - 26, r.width - 20, 20), "<size=10><color=" + (ov ? "#ffdf95" : "#7a6a55") + Loc.T(">누르면 신문 ▸</color></size>"), label);
            monRect = r;
            if (Bt(r, GUIContent.none, GUIStyle.none)) { newsOpen = true; newsSel = -1; }
        }
        void LedStrip(Rect s, string text, int size, float speed)
        {
            GUI.color = new Color(0.085f, 0.04f, 0.015f); GUI.DrawTexture(s, white);
            GUI.color = new Color(1f, 0.67f, 0.24f, 0.05f);
            for (float xx = s.x + 1; xx < s.xMax; xx += 3) GUI.DrawTexture(new Rect(xx, s.y, 1, s.height), white);
            GUI.color = Color.white;
            string t = "<size=" + size + "><b><color=#ffab3d>" + text + "</color></b></size>";
            float tw = ledSt.CalcSize(new GUIContent(t)).x;
            float off = reduceMotion ? 4 : s.width - Mathf.Repeat(Time.unscaledTime * speed, s.width + tw + 20);
            GUI.BeginGroup(s);
            GUI.color = new Color(1f, 0.55f, 0.1f, 0.25f); Lbl(new Rect(off, (s.height - size - 8) / 2 + 1, tw + 10, size + 10), t, ledSt);
            GUI.color = Color.white; Lbl(new Rect(off, (s.height - size - 8) / 2, tw + 10, size + 10), t, ledSt);
            GUI.EndGroup();
        }

        // 🧯 유리 덮개 파산 단추 — 유리를 누르면 젖혀 열리고, 빨간 단추를 누르면 파산 (사장님 09-24). 5초 안 누르면 다시 닫힌다
        float glassK, glassT; bool glassOpen;
        void BankruptGlass(Rect r)
        {
            bool can = sim.CanBankrupt;
            bool stuck = can && sim.S.overdue && sim.S.cash + sim.LoanCap < sim.BillAmount;   // 🧯 대출로도 못 갚는다 — 파산할 때 (사장님 「파산해야 하는 경우엔 파산 쪽에 표시」 09-26)
            if (stuck && glassK < 0.05f)
            {
                float sp = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
                EdgeGlow(new Rect(r.center.x - 50, r.y + 2, 100, 64), new Color(1f, 0.25f, 0.18f), reduceMotion ? 0.6f : 0.35f + 0.45f * sp);   // 둥근 붉은 빛 대신 사각 테 · 꺾쇠 (사장님 「원 번짐 밤티」 11-22)
                GUI.color = Color.white;
                string tagTxt = Loc.T("<size=12><b><color=#ffd0c8>대출로도 납부 불가 ▼</color></b></size>");
                float tagW = Mathf.Max(140, label.CalcSize(new GUIContent(tagTxt)).x + 16);   // 🌐 영어가 길다
                var tag = new Rect(Mathf.Max(ox + 299, r.center.x - tagW / 2), r.y - 44 - 4 * sp, tagW, 22);   // 청구서 판을 덮지 않게
                GUI.color = new Color(0.45f, 0.05f, 0.04f, 0.95f); GUI.DrawTexture(tag, white); Frame(tag, new Color(1f, 0.35f, 0.25f), 2); GUI.color = Color.white;
                Lbl(tag, tagTxt, center);
            }
            float dt = UiDt;
            if (glassOpen) { glassT -= dt; if (glassT <= 0 || !can) glassOpen = false; }
            glassK = Mathf.MoveTowards(glassK, glassOpen ? 1 : 0, dt / 0.25f);
            // 🧯 누운 단추 — 출동 단추처럼 비스듬히 내려다본 모양
            float cx = r.center.x, by = r.y + 30;
            var box = new Rect(r.x, r.y, r.width, 70);
            ResTex(ref bbAnim, "cockpit/bb_anim");
            bool art = bbAnim != null;   // 🎬 픽셀랩 한 장 — 위 줄 덮개 열림 4장(닫힘 → 세워짐) · 아래 줄 눌림 4장 (홀로그램 받침과 같은 낮은 각도 · 위 6칸은 세운 덮개 자리)
            // 받침 — 노란 경고 테 · 검은 줄 · 어두운 속
            GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(new Rect(cx - 46, by + 6, 92, 38), texDisc);
            if (art)
            {
                bool ovA = glassK > 0.95f && new Rect(cx - 22, by + 2, 44, 26).Contains(Mp);
                bbPressK = Mathf.MoveTowards(bbPressK, ovA && can && Mouse.current != null && Mouse.current.leftButton.isPressed ? 1 : 0, UiDt / 0.1f);
                bool pr = glassK > 0.95f && bbPressK > 0.01f;
                int fi = Mathf.Clamp(Mathf.RoundToInt((pr ? bbPressK : glassK) * 3), 0, 3);
                float aw = 88, ah = aw * 52f / 72f, ap = aw / 72f;                         // 그림 1칸 = 1.22 (홀로그램 받침과 같은 알갱이) · 칸 72×52
                if (can && glassK > 0.95f) { float gp = reduceMotion ? 0.5f : 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8); Brackets(new Rect(cx - 50, by - 14, 100, 58), new Color(1f, 0.3f, 0.2f, 0.4f + 0.45f * gp), 10, 2); }   // 열리면 둘레 붉은 꺾쇠가 숨 쉼 (둥근 빛 대신 11-22)
                GUI.color = can ? Color.white : new Color(0.62f, 0.6f, 0.6f);
                GUI.DrawTextureWithTexCoords(new Rect(cx - aw / 2, r.y + 16 - 8 * ap, aw, ah), bbAnim, new Rect(fi / 4f, pr ? 0f : 0.5f, 1f / 4f, 0.5f));
            }
            else {
            GUI.color = new Color(0.95f, 0.75f, 0.1f); GUI.DrawTexture(new Rect(cx - 45, by, 90, 36), texDisc);
            GUI.color = new Color(0.08f, 0.08f, 0.08f);
            for (int k = 0; k < 12; k++) { float a = k * Mathf.PI / 6 + 0.2f; GUI.DrawTexture(new Rect(cx + Mathf.Cos(a) * 40 - 3, by + 18 + Mathf.Sin(a) * 15 - 2, 6, 4), white); }
            GUI.color = new Color(0.12f, 0.13f, 0.16f); GUI.DrawTexture(new Rect(cx - 36, by + 4, 72, 28), texDisc);
            }
            // 빨간 단추 — 옆면 + 윗면 (누르면 가라앉음)
            float fw = 44, fh = 18, side = 8;
            var btn = new Rect(cx - fw / 2, by + 2, fw, fh + side);
            bool ovBtn = glassK > 0.95f && btn.Contains(Mp);
            bool press = ovBtn && Mouse.current != null && Mouse.current.leftButton.isPressed;
            float dip = press ? 5 : 0, fy = by + 2 + dip, sh = side - dip;
            float pulse = glassK > 0.95f ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8) : 0;
            Color face = can ? Color.Lerp(new Color(0.85f, 0.1f, 0.08f), new Color(1f, 0.3f, 0.22f), ovBtn ? 1 : pulse * 0.5f) : new Color(0.4f, 0.18f, 0.16f);
            if (!art)
            {
            GUI.color = new Color(0.35f, 0.04f, 0.03f); GUI.DrawTexture(new Rect(cx - fw / 2, fy + sh, fw, fh), texDisc); GUI.DrawTexture(new Rect(cx - fw / 2, fy + fh / 2, fw, sh), white);
            GUI.color = face; GUI.DrawTexture(new Rect(cx - fw / 2, fy, fw, fh), texDisc);
            GUI.color = new Color(1, 1, 1, 0.3f); GUI.DrawTexture(new Rect(cx - fw * 0.3f, fy + 3, fw * 0.4f, 5), texDisc);
            }
            if (!art && can && glassK > 0.95f) Brackets(new Rect(cx - 50, by - 12, 100, 56), new Color(1f, 0.3f, 0.2f, 0.4f + 0.45f * (reduceMotion ? 0.5f : pulse)), 10, 2);   // 둥근 빛 대신 붉은 꺾쇠 (그림 단추는 위에서 그림 뒤에 · 11-22)
            GUI.color = Color.white;
            if (glassK > 0.95f && Bt(btn, GUIContent.none, GUIStyle.none) && can)
            { sim.Bankrupt(); scGrid = null; scDone = false; glassOpen = false; glassK = 0; bankruptArmed = false; flow = 2; OrbitSfx.Play("break", 1f); return; }   // 안 긁은 표는 새 회사로 안 넘어간다
            // 유리 돔 — 뒤 경첩으로 젖혀 선다 (열릴수록 위로 올라가며 납작한 테만 보임)
            float gy = by - 16 - glassK * 26, gh2 = Mathf.Lerp(40, 10, glassK);
            var glass = new Rect(cx - 33, gy, 66, gh2);
            bool ovGlass = glassK < 0.05f && new Rect(cx - 36, by - 18, 72, 50).Contains(Mp);
            if (!art)
            {
            GUI.color = new Color(0.6f, 0.85f, 1f, 0.2f + (ovGlass ? 0.1f : 0)); GUI.DrawTexture(glass, texDisc);
            GUI.color = new Color(0.8f, 0.92f, 1f, 0.55f); GUI.DrawTexture(glass, texRing);
            GUI.color = new Color(1, 1, 1, 0.55f); GUI.DrawTexture(new Rect(glass.x + 12, glass.y + gh2 * 0.18f, 16, Mathf.Max(2, gh2 * 0.14f)), texDisc);
            GUI.color = new Color(0.55f, 0.58f, 0.62f); GUI.DrawTexture(new Rect(cx - 8, by + 1 - glassK * 2, 16, 3), white);   // 경첩
            }
            GUI.color = Color.white;
            // 유리 위 글씨 없음 — 아래 이름표와 같은 말이고 유리 테와 엉킨다
            if (ovGlass && Bt(new Rect(cx - 36, by - 18, 72, 50), GUIContent.none, GUIStyle.none))
            {
                if (can) { glassOpen = true; glassT = 5f; OrbitSfx.Play("clank", 0.8f); } else OrbitSfx.Play("tick", 0.5f, 0.1f, 0.02f);
            }
            // 명판
            string pl = !can ? Loc.T("파산 · 3장부터") : glassK > 0.95f ? Loc.T("누르면 파산 · 신용 +") + sim.S.creditPending * SweepSim.CreditK : stuck ? Loc.T("지금 파산") : Loc.T("파산");
            bool two = pl.IndexOf(" · ") > 0;   // 유리를 열면 글이 길어진다 — 두 줄로 (출동 단추를 덮지 않게)
            string[] pls = two ? pl.Split(new[] { " · " }, System.StringSplitOptions.None) : new[] { pl };
            float lw = 0; foreach (var l in pls) lw = Mathf.Max(lw, center.CalcSize(new GUIContent("<size=10><b>" + l + "</b></size>")).x);
            float pw = Mathf.Clamp(lw + 12, r.width + 12, 150);   // 글만큼 넓히고(최대 150) 그래도 넘치면 작게
            var plate = new Rect(r.center.x - pw / 2, box.yMax + 3, pw, two ? 30 : 18);
            GUI.color = new Color(0.12f, 0.04f, 0.04f, 0.9f); GUI.DrawTexture(plate, white); Frame(plate, new Color(0.7f, 0.18f, 0.12f), 1); GUI.color = Color.white;
            for (int li = 0; li < pls.Length; li++) Lbl(new Rect(plate.x, plate.y + 1 + li * 13, plate.width, 16), Fit("<b><color=#ffb3a8>" + pls[li] + "</color></b>", 10, pw - 6, center, 7), center);
        }

        // 🎬 막 전환 카드 — 화면 가운데 3.5초 (목성 = 2막 · 해왕성 = 3막)
        int actN; float actT;
        string actSub;
        public void ShowAct(int n, string sub = null) { actN = n; actT = 3.5f; actSub = sub; }
        void ActCard()
        {
            if (actT <= 0) return;
            actT -= UiDt;
            float k = Mathf.Clamp01((3.5f - actT) / 0.35f) * Mathf.Clamp01(actT / 0.6f);      // 들어오고 · 사라지고
            float cy = RefH * 0.42f + 14, h = 150 * k;   // 위 카드 아랫줄을 자르지 않는 높이
            GUI.color = new Color(0, 0, 0, 0.72f * k); GUI.DrawTexture(new Rect(0, cy - h / 2, vw, h), white);
            Color ac = actN == 1 ? new Color(1f, 0.6f, 0.4f) : actN == 2 ? new Color(1f, 0.76f, 0.35f) : new Color(0.55f, 0.75f, 1f);
            GUI.color = new Color(ac.r, ac.g, ac.b, k); GUI.DrawTexture(new Rect(0, cy - h / 2, vw, 2), white); GUI.DrawTexture(new Rect(0, cy + h / 2 - 2, vw, 2), white);
            float sweep = (3.5f - actT) * 900 % (vw + 400) - 200;                                  // 지나가는 빛줄기
            for (int sw = 0; sw < 3; sw++) { float sw2 = 150 - sw * 50; GUI.color = new Color(ac.r, ac.g, ac.b, 0.09f * k); GUI.DrawTexture(new Rect(sweep + (150 - sw2) / 2, cy - h / 2, sw2, h), white); }   // 세 겹으로 가장자리를 푼다
            GUI.color = new Color(1, 1, 1, k);
            string hex = Hex(ac);
            string t1 = actN == 1 ? Loc.T("🛰 관문 붕괴") : actN == 2 ? Loc.T("2막 · 외행성") : Loc.T("3막 · 심우주");
            string t2 = actN == 2 ? Loc.T("외행성 면허: 정비고 바깥 고리 16칸 해금 · 곱하기 칸 · 무기 3단계") : Loc.T("심우주: 해왕성 너머 카이퍼 벨트까지 · 마지막 할부 대기 중");
            Lbl(new Rect(0, cy - 48, vw, 60), "<size=40><b><color=#" + hex + ">" + t1 + "</color></b></size>", center);
            if (actN == 1) t2 = (actSub ?? "") + Loc.T(" · 코어 +1 · 정비고 한 칸씩 더");
            Lbl(new Rect(0, cy + 16, vw, 26), "<size=15><color=#dfe6ef>" + t2 + "</color></size>", center);
            GUI.color = Color.white;
        }

    }
}
