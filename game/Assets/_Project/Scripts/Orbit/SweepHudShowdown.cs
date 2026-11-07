using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    /// <summary>🎰 11-07 숏다운 — 증권 주문 칸 세 번째 탭. 걸면 지금 보는 종목의 진짜 차트가 그대로 흐르고(빨리 감기),
    /// 차트 위 선(익절) · 아래 선(청산)에 닿을 때까지 다른 조작은 막힌다. 결판은 SweepSim.SdTick.</summary>
    public partial class SweepHud
    {
        public float mkCatch, mkCatchTotal, mkHold;                            // ⏩ 출동 동안 밀린 시장 시간 (증권에 오면 빠르게 돌림)
        int sdLevI = 0, sdSideSel = 1; float sdFrac = 0.25f; float sdResT = -1; int sdRes; double sdResPay, sdResStake; int sdResLev, sdResSide = 1;
        static readonly float[] SdFracs = { 0.1f, 0.25f, 0.5f, 1f };
        /// <summary>걸려 있거나 결과 판이 떠 있는 동안 — 입력 잠금</summary>
        public bool SdOn => sim != null && (sim.S.sdOn || sdResT >= 0);
        public void TestSdTab() => ordSide = 2;
        public void TestSd(int li, float frac, int stock, int side = 1) { sdLevI = li; sdFrac = frac; sdSideSel = side; ordSide = 2; sim.Mk.M.sel = stock; sim.SdStart(stock, System.Math.Floor(sim.S.cash * frac), SweepSim.SdLev[li], side); }   // 에디터 시험용

        /// <summary>OnGUI 맨 앞 — 걸려 있는 동안 마우스 · 키 입력을 삼킨다 (결과 판에서 누르면 닫힘)</summary>
        void SdSwallow()
        {
            if (sim == null) return;
            if (sim.S.sdLast != 0 && sdResT < 0)
            {   // 결판 — 결과 판을 띄운다
                sdRes = sim.S.sdLast; if (ctBet >= 0) ctBetRes = sdRes; sdResPay = sim.S.sdLastPay; sdResStake = sim.S.sdStake; sdResLev = sim.S.sdLev; sdResSide = sim.S.sdSide; sim.S.sdLast = 0; sdResT = Time.unscaledTime;
                bool won = sdRes == 1 || sdRes == 2 && sdResPay >= sdResStake; OrbitSfx.Play(won ? "buy" : "blast", 0.9f); if (won) game.creditPulse = 1; game.Save();
            }
            if (!SdOn) return;
            if (sim.StockOpen && sim.S.sdOn && flow != 4 && !lobby) GoFlow(4);                   // 껐다 켜도 걸려 있으면 증권으로
            var ev = Event.current;
            if (ev.isMouse || ev.isKey || ev.type == EventType.ScrollWheel)
            {
                if (sdResT >= 0 && Time.unscaledTime - sdResT > 0.8f && (ev.type == EventType.MouseDown || ev.type == EventType.KeyDown)) sdResT = -1;
                ev.Use();
            }
        }

        /// <summary>주문 칸 안 — 건 금액 · 배율 · 두 선 · [숏다운 시작] (걸려 있으면 진행 상황)</summary>
        void SdOrder(Rect ob, float oy, int si, double price)
        {
            var S = sim.S; float x = ob.x + 8, w = ob.width - 16;
            if (S.sdOn)
            {   // 진행 중 — 지금 손익 · 두 선
                double pnl = sim.SdPnl;
                Lbl(new Rect(x, oy + 4, w, 24), "<size=15><b><color=#ffdf95>" + Loc.T("레버리지 진행 중") + " ×" + S.sdLev + " · " + SdSideName(S.sdSide) + "</color></b></size>", center);
                Lbl(new Rect(x, oy + 34, w, 34), "<size=24><b>" + (pnl >= 0 ? "<color=#ff8a8a>+" : "<color=#8ab4ff>") + KNum.Fmt(pnl) + "</color></b></size>", center);
                Lbl(new Rect(x + 2, oy + 76, w, 18), "<size=12><color=#9ff0bf>" + Loc.T("목표선 ") + Px((float)sim.SdTgt) + " · +" + KNum.Fmt(S.sdStake * (S.sdLev - 1)) + "</color></size>", label);
                Lbl(new Rect(x + 2, oy + 96, w, 18), "<size=12><color=#ff8a7a>" + Loc.T("청산선 ") + Px((float)sim.SdLiq) + " · -" + KNum.Fmt(S.sdStake) + "</color></size>", label);
                Lbl(new Rect(x, oy + 126, w, 18), Loc.T("<size=10><color=#c8b88a>목표선 · 청산선까지 조작 불가</color></size>"), center);
                return;
            }
            double stake = System.Math.Floor(S.cash * sdFrac); int lev = SweepSim.SdLev[sdLevI];
            Lbl(new Rect(x + 2, oy, 120, 20), Loc.T("<size=11><color=#8a93a3>건 금액</color></size>"), label);
            Lbl(new Rect(x, oy, w - 2, 20), "<size=13><b><color=#ffdf95>" + KNum.Fmt(stake) + "</color></b></size>", rR ?? label);
            oy += 22;
            float fw = (w - 9) / 4f; string[] fl = { "10%", "25%", "50%", Loc.T("전부") };
            for (int k = 0; k < 4; k++)
            {
                var fb = new Rect(x + k * (fw + 3), oy, fw, 24); bool on = Mathf.Approximately(sdFrac, SdFracs[k]);
                GUI.color = on ? new Color(0.16f, 0.21f, 0.29f) : new Color(0.09f, 0.11f, 0.15f); GUI.DrawTexture(fb, white); GUI.color = Color.white;
                Lbl(fb, "<size=11>" + (on ? "<color=#dde3ea>" : "<color=#8a93a3>") + fl[k] + "</color></size>", center);
                if (Bt(fb, GUIContent.none, GUIStyle.none)) { sdFrac = SdFracs[k]; OrbitSfx.Play("tick", 0.3f); }
            }
            oy += 30;
            {   // 11-07 사장님 「롱 숏 포지션」 — 롱(오르면 이김 · 빨강) · 숏(내리면 이김 · 파랑)
                float hw = (w - 3) / 2f;
                for (int k = 0; k < 2; k++)
                {
                    int sd = k == 0 ? 1 : -1; var fb = new Rect(x + k * (hw + 3), oy, hw, 30); bool on = sdSideSel == sd;
                    Color c = sd > 0 ? new Color(0.55f, 0.13f, 0.13f) : new Color(0.12f, 0.25f, 0.55f);
                    GUI.color = on ? c : new Color(0.09f, 0.11f, 0.15f); GUI.DrawTexture(fb, white); if (on) Frame(fb, sd > 0 ? new Color(1f, 0.45f, 0.45f) : new Color(0.5f, 0.7f, 1f), 1); GUI.color = Color.white;
                    Lbl(fb, "<size=14><b>" + (on ? "<color=#ffffff>" : sd > 0 ? "<color=#a85a5a>" : "<color=#5a76a8>") + (sd > 0 ? Loc.T("롱 ▲ 오르면") : Loc.T("숏 ▼ 내리면")) + "</color></b></size>", center);
                    if (Bt(fb, GUIContent.none, GUIStyle.none)) { sdSideSel = sd; OrbitSfx.Play("tick", 0.3f); }
                }
                oy += 36;
            }
            Lbl(new Rect(x + 2, oy, 120, 20), Loc.T("<size=11><color=#8a93a3>배율</color></size>"), label);
            oy += 20;
            for (int k = 0; k < SweepSim.SdLev.Length; k++)
            {
                var fb = new Rect(x + k * (fw + 3), oy, fw, 28); bool on = sdLevI == k;
                GUI.color = on ? new Color(0.36f, 0.26f, 0.06f) : new Color(0.09f, 0.11f, 0.15f); GUI.DrawTexture(fb, white); if (on) Frame(fb, SweepGame.Amber, 1); GUI.color = Color.white;
                Lbl(fb, "<size=14><b>" + (on ? "<color=#ffdf95>" : "<color=#8a93a3>") + "×" + SweepSim.SdLev[k] + "</color></b></size>", center);
                if (Bt(fb, GUIContent.none, GUIStyle.none)) { sdLevI = k; OrbitSfx.Play("tick", 0.3f); }
            }
            oy += 36;
            Lbl(new Rect(x + 2, oy, w, 18), "<size=12><color=#9ff0bf>" + Loc.T("목표선 ") + Px((float)SweepSim.SdTgtOf(price, si, lev, sdSideSel)) + " · +" + KNum.Fmt(stake * (lev - 1)) + "</color></size>", label);
            Lbl(new Rect(x + 2, oy + 18, w, 18), "<size=12><color=#ff8a7a>" + Loc.T("청산선 ") + Px((float)SweepSim.SdLiqOf(price, si, sdSideSel)) + " · -" + KNum.Fmt(stake) + "</color></size>", label);
            Lbl(new Rect(x + 2, oy + 36, w - 2, 18), "<size=11><color=#8a93a3>" + Loc.T("성공 확률 약 ") + Mathf.RoundToInt(100f / lev) + "%</color></size>", label);   // 11-07 청산선 줄과 겹쳐 아래 줄로
            oy += 60;
            var go = new Rect(x, oy, w, 38);
            bool held = sim.SdHeld(si), can = sim.SdCan(stake) && !held;
            bool ov = can && go.Contains(Event.current.mousePosition);
            GUI.color = can ? (ov ? new Color(1f, 0.82f, 0.4f) : SweepGame.Amber) : new Color(0.12f, 0.13f, 0.16f); GUI.DrawTexture(go, white); GUI.color = Color.white;
            Lbl(go, "<size=16><b>" + (can ? "<color=#1c1405>" : "<color=#5f6878>") + (sdSideSel > 0 ? Loc.T("롱 시작") : Loc.T("숏 시작")) + "</color></b></size>", center);
            if (can && Bt(go, GUIContent.none, GUIStyle.none) && sim.SdStart(si, stake, lev, sdSideSel)) OrbitSfx.Play("launch", 0.6f);
            Lbl(new Rect(x, go.yMax + 3, w, 18), held ? Loc.T("<size=10><color=#ff9b8f>보유 종목 레버리지 불가</color></size>") : Loc.T("<size=10><color=#c8b88a>시작 후 목표선 · 청산선까지 조작 불가</color></size>"), center);
        }

        static string SdSideName(int sd) => sd >= 0 ? Loc.T("롱") : Loc.T("숏");

        /// <summary>차트 위 — 위 선 · 시작가 · 청산선 (걸려 있는 종목일 때)</summary>
        void SdChartLines(Rect g, System.Func<float, float> Yp, int si, float x0)
        {
            var S = sim.S; if (!S.sdOn || S.sdStock != si) return;
            void HLine(float v, Color c, string tag, bool dash)
            {
                float y = Mathf.Clamp(Yp(v), g.y, g.yMax);
                GUI.color = c;
                x0 = Mathf.Clamp(x0, g.x, g.xMax - 40);
                if (dash) for (float xx = x0; xx < g.xMax; xx += 10) GUI.DrawTexture(new Rect(xx, y, 5, 1), white);
                else GUI.DrawTexture(new Rect(x0, y - 1, g.xMax - x0, 2), white);
                GUI.DrawTexture(new Rect(x0 - 1, y - 5, 2, 10), white);              // 건 자리 표시
                GUI.color = Color.white;
                if (tag.Length > 0) Lbl(new Rect(Mathf.Min(x0 + 4, g.xMax - 160), y - 18, 220, 18), tag, label);
            }
            HLine((float)sim.SdTgt, new Color(0.62f, 0.94f, 0.75f, 0.95f), "<size=11><color=#9ff0bf>" + Loc.T("목표선 · +") + KNum.Fmt(S.sdStake * (S.sdLev - 1)) + "</color></size>", false);
            HLine((float)S.sdP0, new Color(0.8f, 0.85f, 0.95f, 0.6f), "", true);
            HLine((float)sim.SdLiq, new Color(1f, 0.45f, 0.4f, 0.95f), "<size=11><color=#ff8a7a>" + Loc.T("청산선 · -") + KNum.Fmt(S.sdStake) + "</color></size>", false);
        }

        /// <summary>결판 판 — 화면 가운데 · 누르면 닫힘</summary>
        void SdResult()
        {
            if (sdResT < 0) return;
            float t = Time.unscaledTime - sdResT;
            if (t > 4f) { sdResT = -1; return; }                               // 4초 뒤 저절로 닫힘
            string big2 = sdRes == 2 ? (sdResPay >= sdResStake ? "<color=#ffdf95>" + Loc.T("정산") + "  +" + KNum.Fmt(sdResPay - sdResStake) + "</color>" : "<color=#8ab4ff>" + Loc.T("정산") + "  -" + KNum.Fmt(sdResStake - sdResPay) + "</color>") : sdRes > 0 ? "<color=#ffdf95>" + Loc.T("익절!") + "  +" + KNum.Fmt(sdResPay - sdResStake) + "</color>" : "<color=#ff8a7a>" + Loc.T("청산") + "  -" + KNum.Fmt(sdResStake) + "</color>";   // 11-07 다듬기 3 — 목표선 · 카드는 이익(+건 금액×(배율−1))인데 결과는 원금 포함이라 숫자가 달라 보였다 → 이익으로
            title.fontSize = 34; float bw2 = title.CalcSize(new GUIContent(big2)).x + 80;
            float sc = reduceMotion ? 1 : Mathf.Lerp(1.4f, 1f, Mathf.Clamp01(t / 0.2f));
            var br = new Rect(vw / 2 - bw2 * sc / 2, 230 - 40 * sc, bw2 * sc, 90 * sc);
            GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.95f); GUI.DrawTexture(br, white); Frame(br, sdRes == 1 || sdRes == 2 && sdResPay >= sdResStake ? SweepGame.Amber : new Color(1f, 0.4f, 0.35f), 3); GUI.color = Color.white;
            Lbl(new Rect(br.x, br.y + 8 * sc, br.width, 50 * sc), big2, title);
            Lbl(new Rect(br.x, br.yMax - 26 * sc, br.width, 20), "<size=11><color=#8a93a3>" + Loc.T("레버리지") + " ×" + sdResLev + " · " + SdSideName(sdResSide) + (t > 0.8f ? " · " + Loc.T("누르면 닫기") : "") + "</color></size>", center);
        }
    }
}
