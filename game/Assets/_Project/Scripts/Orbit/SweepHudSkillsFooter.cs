using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🃏 스킬 창 아래 — 궤도일보 · 부품 가게 · 전체 스킬 · 출동 단추 (11-21 SweepHudSkills.cs 에서 나눔)
    public partial class SweepHud
    {
        // ───────────────────────── 아래 — 궤도일보 · 부품 가게 · 전체 스킬 · 위치(청구서) · 출동
        Rect skGoR;
        void SkFooter(Rect r, bool modal)
        {
            var S = sim.S;
            SkFill(new Rect(r.x, r.y - 6, r.width, 1), SkLine);
            float x = r.x;
            bool Btn(string t, bool hot)
            {
                string s = "<size=14>" + t + "</size>"; float bw = skC.CalcSize(new GUIContent(s)).x + 24; var b = new Rect(x, r.y, bw, r.height); x += bw + 8;
                return !modal && BpBtn(b, s, hot);
            }
            int unreadN = sim.Unread;
            if (Btn(Loc.T("궤도일보") + (unreadN > 0 ? "  " + Col(HAmber, "● " + unreadN) : ""), false)) { newsOpen = true; newsSel = -1; }
            {   // 11-20 장비 — 늘 첫 단추 · 새것 수
                int nn = sim.GearNewCount;
                if (Btn(Col("ffdf95", Loc.T("장비") + " ▸") + (nn > 0 ? "  " + Col(HAmber, "● " + nn) : ""), true)) GearOpenWin();
                if (sim.ShopOpen && Btn(Col("ffdf95", Loc.T("떠돌이 상인") + " ▸"), false)) { GoFlow(5); OrbitSfx.Play("tick", 0.6f); }
            }
            if (Btn(Loc.T("전체 스킬"), false)) { skAllOpen = true; skAllScroll = 0; OrbitSfx.Play("tick", 0.5f); }
            bool due = S.overdue && !sim.M.cleanReady;
            skGoR = new Rect(r.xMax - 140, r.y, 140, r.height);
            var mid = Rect.MinMaxRect(x + 4, r.y, skGoR.x - 10, r.yMax);
            if (S.bill < SweepSim.Bills.Length && !sim.M.cleanReady && S.overdue)
            {   // 납부일 — 누르면 납부 창 (🧾 11-20 할부 6장)
                bool canPay = S.cash > 0 || BlLoanOk;
                string bl = string.Format(Loc.T("{0}차 할부"), S.bill + 1) + " " + Col("ffdf95", KNum.ShortDec(sim.BillLeft)) + Loc.T("  <color=#ff8a7a>오늘 납부일</color>").Replace("ff8a7a", HAmber) + (canPay ? "  " + Col("6fcf97", Loc.T("▶ 납부")) : "");
                if (BpBtn(mid, Fit(bl, 14, mid.width - 8, center, 12), canPay) && !modal && canPay) BillOpenWin();
            }
            else if (PayHoldOk && payHold <= 0 && S.cash >= sim.BillAmount && tutId == null && dlgId == null)
            {   // ⌨ Space 꾹 — 청구서 납부 안내
                var kc = new Rect(mid.x, r.y + 7, 58, 20); SkFill(kc, new Color(1f, 0.86f, 0.52f));
                Lbl(kc, "<b>" + Col("1c1405", "Space") + "</b>", skC);
                Lbl(new Rect(kc.xMax + 10, r.y + 8, mid.xMax - kc.xMax - 10, 20), Fit(Col("ffdf95", Loc.T("꾹 눌러 할부 납부") + " · <b>" + KNum.Fmt(sim.BillAmount) + "</b>"), 14, mid.xMax - kc.xMax - 10, skL, 13), skL);
            }
            else
            {
                string loc = Col(HDim, Loc.T("현재 위치")) + " " + Col(HInk, SweepSim.ZoneName[sim.ZoneOpen]);
                string progress = sim.HasGate ? sim.GateReady ? Col(HAmber, sim.GateName + " " + Mathf.CeilToInt((float)sim.GateLeft * 100) + "%") + "  " + Col(HDim, Loc.T("부수면") + " " + sim.NextName) : Col(HAmber, sim.GateLockReason) : "";
                if (mid.width > 40) { Marquee(new Rect(mid.x, r.y + (progress.Length > 0 ? 1 : 7), mid.width, 16), "<size=11>" + loc + "</size>", 11, label); if (progress.Length > 0) Marquee(new Rect(mid.x, r.y + 17, mid.width, 16), "<size=11>" + progress + "</size>", 11, label); }
            }
            string gw = due ? Loc.T("납부 먼저") : sim.M.cleanReady ? Loc.T("청산") : Loc.T("출동");
            bool gh = !modal && skGoR.Contains(Event.current.mousePosition);
            SkRect(skGoR, gh ? new Color(0.12f, 0.18f, 0.27f) : SkTabBg, gh || skFocus == 2 && skKeyMode ? new Color(1f, 0.87f, 0.58f) : new Color(0.5f, 0.56f, 0.64f), skFocus == 2 && skKeyMode ? 2 : 1);
            Lbl(skGoR, "<size=15><b>" + Col(HInk, gw + " ▸") + "</b></size>", skC);
            if (!modal && Bt(skGoR, GUIContent.none, GUIStyle.none)) SkLaunch(due);
        }
        void SkLaunch(bool due) { OrbitSfx.Play("tick", 0.6f); if (due && (sim.S.cash >= sim.BillLeft || BlLoanOk)) BillOpenWin(); else if (due) GoFlow(2); else Go(); }   // 🧾 11-20 납부일 — 낼 수 있으면 납부 창 · 못 내면 조종실(파산 덮개)
    }
}
