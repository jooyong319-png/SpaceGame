using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🎒 장비 화면 — 이름 · 등급 · 위력 숫자 · 비교 · 끼는 칸 · 알림 · 저장
    public partial class SweepHud
    {
        // ───────────────────────── 이름 · 숫자
        static string RarHex(int r) => Hex(RarCol[Mathf.Clamp(r, 0, 3)]);
        static string GRar(int r) => Parts.RarName[Mathf.Clamp(r, 0, 3)];
        static string GName(GearItem it)
        {
            if (it == null) return "";
            if (it.kind >= SweepSim.GearPartFirst) return it.template >= 0 && it.template < Parts.Defs.Length ? Parts.Defs[it.template].name : Parts.SlotName[Mathf.Clamp(it.kind - SweepSim.GearPartFirst, 0, 4)];
            return SweepSim.GearName(it.kind);
        }
        static string GType(int kind) => kind < SweepSim.GearSubFirst ? Loc.T("주포") : kind < SweepSim.GearPartFirst ? Loc.T("보조 무기") : Parts.SlotName[Mathf.Clamp(kind - SweepSim.GearPartFirst, 0, 4)];
        static string GTabName(int t) => t == 0 ? Loc.T("주포") : t == 1 ? Loc.T("보조 무기") : Parts.SlotName[t - 2];
        static string GPlanet(GearItem it) => SweepSim.ZoneName[Mathf.Clamp(it.level - 1, 0, SweepSim.ZoneName.Length - 1)];
        static bool GIsWeapon(GearItem it) => it.kind < SweepSim.GearPartFirst;
        static bool GInTab(GearItem it, int t) => t == 0 ? it.kind < SweepSim.GearSubFirst : t == 1 ? it.kind >= SweepSim.GearSubFirst && it.kind < SweepSim.GearPartFirst : it.kind == SweepSim.GearPartFirst + t - 2;
        static readonly string[] GPartKey = { "dmg", "rad", "fuel", "val", "wproc" };
        static readonly double[] GPartK = { 0.06, 0.05, 1.5, 0.06, 0.04 };
        double GPowV(GearItem it) => it == null ? 0 : GIsWeapon(it) ? System.Math.Round(sim.GearBase(it) * 100) : GPartK[it.kind - SweepSim.GearPartFirst] * sim.GearBase(it);
        string GPowLabel(GearItem it) => GIsWeapon(it) ? Loc.T("위력") : SweepSim.GearLineName(it.kind, GPartKey[it.kind - SweepSim.GearPartFirst]);
        string GPowNum(GearItem it) => GIsWeapon(it) ? GPowV(it).ToString("0") : GValText(it.kind, GPartKey[it.kind - SweepSim.GearPartFirst], GPowV(it));
        static string GValText(int kind, string key, double v)   // 「+12%」 「+1」 「+3초」 (이름 뺀 값)
        {
            string full = SweepSim.GearLineText(kind, new GearLine { key = key, value = v }), nm = SweepSim.GearLineName(kind, key);
            return full.StartsWith(nm) ? full.Substring(nm.Length).Trim() : full;
        }
        /// <summary>차이 글 「▲ +3%」 「▼ 2」 — 반올림해 0 이면 null</summary>
        static string GDelta(int kind, string key, double dv)
        {
            string t = GValText(kind, key, System.Math.Abs(dv)); string z = GValText(kind, key, 0);
            if (t == z || System.Math.Abs(dv) < 1e-9) return null;
            return dv > 0 ? Col(UpHex.TrimStart('#'), "▲ " + t) : Col(DownHex.TrimStart('#'), "▼ " + t.TrimStart('+'));
        }
        /// <summary>보이는 두 값의 차 · 「16% → 14%」 를 「▼ 2%」 로 (반올림 전 값 차는 2.1% 로 보였다 11-22) · 퍼센트 줄만 · 나머지는 GDelta</summary>
        static string GDeltaShown(int kind, string key, double nv, double ov)
        {
            bool pct = !(key == "shots" || key == "chain" || key == "turret" || key == "pierce" && kind < SweepSim.GearPartFirst || key == "fuel" || key == "duration");
            if (!pct) return GDelta(kind, key, nv - ov);
            double a = System.Math.Round(nv * 100, nv < 0.1 ? 1 : 0), b = System.Math.Round(ov * 100, ov < 0.1 ? 1 : 0), d = System.Math.Round(a - b, 1);
            if (System.Math.Abs(d) < 1e-9) return null;
            string t = System.Math.Abs(d).ToString("0.#") + "%";
            return d > 0 ? Col(UpHex.TrimStart('#'), "▲ +" + t) : Col(DownHex.TrimStart('#'), "▼ " + t);
        }
        string GPowDelta(GearItem it, GearItem cmp)
        {
            if (cmp == null) return null;
            if (GIsWeapon(it))
            {
                if (it.kind >= SweepSim.GearSubFirst && it.kind != cmp.kind) return null;
                double d = GPowV(it) - GPowV(cmp);   // 주포도 화면에 보이는 두 위력 숫자의 차 · 실제 위력 % 는 「190 → 259 ▲ +77%」 처럼 숫자와 안 맞았다 (검수 2차 11-22)
                if (System.Math.Abs(d) < 0.5) return Col(GDim, Loc.T("같음"));
                return d > 0 ? Col(UpHex.TrimStart('#'), "▲ +" + d.ToString("0")) : Col(DownHex.TrimStart('#'), "▼ " + (-d).ToString("0"));
            }
            return GDelta(it.kind, GPartKey[it.kind - SweepSim.GearPartFirst], GPowV(it) - GPowV(cmp)) ?? Col(GDim, Loc.T("같음"));
        }
        static readonly string[] GPartUq = { "엔진 폭주", "반사탄", "비상 연료", "금고 값 +50%", "전탄 충전 +30%" };
        /// <summary>전설 고유 효과 — 주포는 형태 각성 · 보조는 각성(배수는 ×1.5) · 부품은 칸마다 하나</summary>
        (string t, string d) GUnique(GearItem it)
        {
            if (it.kind >= SweepSim.GearPartFirst) return (Loc.T(GPartUq[it.kind - SweepSim.GearPartFirst]), "");
            string node = it.kind < SweepSim.GearSubFirst ? SweepSim.FormKey[it.kind + 2] + "_x" : SweepSim.WeaponNode[SweepSim.GearSubWeapon[it.kind - SweepSim.GearSubFirst]] + "_x";
            int n = SweepSim.NodeAt(node); if (n < 0) return (Loc.T("각성"), "");
            string d = sim.NodeDesc(n).Split('\n')[0]; int p = d.IndexOf(" ("); if (p > 0) d = d.Substring(0, p);
            if (it.kind < SweepSim.GearSubFirst) { string nm = SkPlain(sim.NodeName(n)); int q = nm.LastIndexOf("· "); if (q >= 0) nm = nm.Substring(q + 2); return (nm.Trim(), d); }
            return (SweepSim.GearName(it.kind) + " " + Loc.T("각성"), d.Replace("×2", "×1.5"));
        }
        bool GEquipped(GearItem it) => it != null && System.Array.IndexOf(sim.S.gearEquipped, it.id) >= 0;
        bool GSlotOpen(int slot) => slot == 0 || slot >= 4 || slot <= sim.WeaponMax;
        static int GSlotZone(int slot) => slot == 1 ? 1 : slot == 2 ? 2 : 5;   // 보조 칸이 열리는 행성 (Sim WeaponMax 와 같이)
        /// <summary>비교 상대 — 같은 자리에 낀 것 · 보조는 같은 종류 → 빈 칸이면 없음 → 가장 약한 것</summary>
        GearItem GCounter(GearItem it)
        {
            if (it == null || GEquipped(it)) return null;
            int s = GTargetSlot(it); return s >= 0 ? sim.GearAt(s) : null;
        }
        int GTargetSlot(GearItem it)
        {
            if (it == null) return -1;
            if (it.kind < SweepSim.GearSubFirst) return 0;
            if (it.kind >= SweepSim.GearPartFirst) return it.kind - 9;
            for (int s = 1; s <= 3; s++) if (sim.GearAt(s)?.kind == it.kind) return s;
            for (int s = 1; s <= sim.WeaponMax; s++) if (sim.GearAt(s) == null) return s;
            int best = -1; double low = double.MaxValue;
            for (int s = 1; s <= sim.WeaponMax; s++) { double sc = sim.GearScore(sim.GearAt(s)); if (sc < low) { low = sc; best = s; } }
            return best;
        }
        int GearNewIn(int t) { int n = 0; foreach (var it in sim.S.gear) if (it.isNew && GInTab(it, t)) n++; return n; }
        void GToast(string s) { gToast = s; gToastT = Time.unscaledTime; OrbitSfx.Play("clank", 0.35f, 0.05f, 0f); }
        void GFlyMoney(double v, Vector2 from) { if (v >= 1) gFly.Add(("+" + KNum.ShortDec(v), from, Time.unscaledTime)); }
        void GSave() { try { game.Save(); } catch (System.Exception ex) { Debug.LogWarning("Gear save failed: " + ex); GToast(Loc.T("저장 실패")); } }
        void GSaveWarning()
        {
            if (gToast != Loc.T("저장 실패") || Time.unscaledTime - gToastT >= 2f) return;
            var r = new Rect(ox + 370, 74, 220, 36);
            SkRect(r, SkPanel, BlRed, 2);
            Lbl(r, "<size=18><b>" + Col(HRed, gToast) + "</b></size>", skC);
        }
    }
}
