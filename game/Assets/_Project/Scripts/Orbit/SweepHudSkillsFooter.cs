using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🃏 스킬 창 아래 — 전체 스킬 · 출동 단추
    public partial class SweepHud
    {
        // ───────────────────────── 아래 — 전체 스킬 · 출동
        Rect skGoR;
        void SkFooter(Rect r, bool modal)
        {
            var S = sim.S;
            SkFill(new Rect(r.x, r.y - 6, r.width, 1), SkLine);
            float x = r.x;
            Rect lastBtn = default;
            bool Btn(string t, bool hot)
            {
                string s = "<size=14>" + t + "</size>"; float bw = skC.CalcSize(new GUIContent(s)).x + 24; var b = new Rect(x, r.y, bw, r.height); x += bw + 8; lastBtn = b;
                return !modal && BpBtn(b, s, hot);
            }
            {   // 장비 — 늘 첫 단추 · 새것 수
                int nn = sim.GearNewCount;
                bool hitGear = Btn(Col("ffdf95", Loc.T("장비") + " ▸") + (nn > 0 ? "  " + Col(HAmber, "● " + nn) : ""), true);
                if (S.gearChoices != null && S.gearChoices.Count > 0) SkFill(new Rect(lastBtn.xMax - 8, lastBtn.y + 4, 4, 4), SkAmber);   // 보조 무기 고를 것이 있음 — 작은 호박색 사각 점 하나 (11-23 · 고르기는 장비 화면에서)
                if (hitGear) GearOpenWin();

            }
            if (Btn(Loc.T("전체 스킬"), false)) { skAllOpen = true; skAllScroll = 0; OrbitSfx.Play("tick", 0.5f); }

            skGoR = new Rect(r.xMax - 140, r.y, 140, r.height);
            var mid = Rect.MinMaxRect(x + 4, r.y, skGoR.x - 10, r.yMax);
            if (PayHoldOk && payHold <= 0 && S.cash >= sim.BillAmount && tutId == null && dlgId == null)
            {   // ⌨ Space 꾹 — 청구서 납부 안내
                var kc = new Rect(mid.x, r.y + 7, 58, 20); SkFill(kc, new Color(1f, 0.86f, 0.52f));
                Lbl(kc, "<b>" + Col("1c1405", "Space") + "</b>", skC);
                Lbl(new Rect(kc.xMax + 10, r.y + 8, mid.xMax - kc.xMax - 10, 20), Fit(Col("ffdf95", Loc.T("꾹 눌러 할부 납부") + " · <b>" + KNum.Fmt(sim.BillAmount) + "</b>"), 14, mid.xMax - kc.xMax - 10, skL, 13), skL);
            }
            else
            {
                string loc = Col(HDim, Loc.T("현재 위치")) + " " + Col(HInk, SweepSim.ZoneName[sim.ZoneOpen]);
                string progress = sim.HasGate ? sim.GateReady ? Col(HAmber, sim.GateName + " " + Mathf.CeilToInt((float)sim.GateLeft * 100) + "%") + "  " + Col(HDim, string.Format(Loc.T("부수면 {0}"), sim.NextName)) : Col(HAmber, sim.GateLockReason) : "";
                if (mid.width > 40) { Marquee(new Rect(mid.x, r.y + (progress.Length > 0 ? 1 : 7), mid.width, 16), "<size=11>" + loc + "</size>", 11, label); if (progress.Length > 0) Marquee(new Rect(mid.x, r.y + 17, mid.width, 16), "<size=11>" + progress + "</size>", 11, label); }
            }
            string gw = sim.M.cleanReady ? Loc.T("청산") : Loc.T("출동");
            bool gh = !modal && skGoR.Contains(Mp);
            SkRect(skGoR, gh ? new Color(0.12f, 0.18f, 0.27f) : SkTabBg, gh || skFocus == 2 && skKeyMode ? new Color(1f, 0.87f, 0.58f) : new Color(0.5f, 0.56f, 0.64f), skFocus == 2 && skKeyMode ? 2 : 1);
            Lbl(skGoR, "<size=15><b>" + Col(HInk, gw + " ▸") + "</b></size>", skC);
            if (!modal && Bt(skGoR, GUIContent.none, GUIStyle.none)) Go();
        }

    }
}
