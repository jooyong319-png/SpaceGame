using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🃏 스킬 창 왼쪽 — 현재 빌드
    public partial class SweepHud
    {
        // ───────────────────────── 왼쪽 — 현재 빌드
        float SkSlot(float x, float y, float w, string txt, string hex, bool solid, bool locked = false)
        {   // 이름이 길면 칸을 두 줄 높이로 (줄이지 않음) · 잠긴 칸 = 어두운 바탕 + 자물쇠 + 열리는 행성 (테 없음 · 빈 칸 점선과 구분)
            float lk = locked ? 14 : 0, tw = w - 14 - lk; bool two = SkW(txt) > tw - 2;
            string t = two ? SkWrapN(txt, 14, tw, 2) : txt; float h = two ? 42 : 26;
            var sr = new Rect(x, y, w, h);
            if (locked) { SkFill(sr, new Color(0.035f, 0.045f, 0.075f)); Padlock(new Vector2(sr.x + 7, sr.y + 9), 1.2f, new Color(0.36f, 0.41f, 0.5f)); }
            else if (solid) SkRect(sr, SkBox, SkLine, 1); else SkDash(sr, new Color(0.3f, 0.38f, 0.5f));
            Lbl(new Rect(sr.x + 7 + lk, sr.y + 4, tw + 6, h - 4), Col(locked ? "5f6b7d" : hex, t), skL);
            return y + h + 3;
        }
        void SkBuild(Rect r)
        {
            var S = sim.S;
            bool hov = r.Contains(Mp) && !ModalUp;
            SkRect(r, hov ? new Color(0.08f, 0.11f, 0.18f) : SkPanel, hov ? SkGold : SkLine, 1);
            float x = r.x + 10, w = r.width - 20, y = r.y + 10;
            {   // 장비 — 판 전체가 「장비」로 들어가는 단추 (새것 수 · 낀 것 등급 색)
                int nn = sim.GearNewCount;
                Lbl(new Rect(x, y, w, 22), "<size=15><b>" + Col(hov ? HGold : HInk, Loc.T("장비") + " ▸") + "</b></size>", skL);
                if (nn > 0) { string bt = nn.ToString(); float bw = Mathf.Max(20, SkW(bt, 12, true) + 10); var br = new Rect(x + w - bw, y + 1, bw, 18); SkFill(br, SkGold); Lbl(br, "<size=12><b>" + Col(HDark, bt) + "</b></size>", skC); }
                y += 28;
            }
            Lbl(new Rect(x, y, w, 23), Col(HDim, Loc.T("주포")), skL); y += 24;
            {
                var gm = sim.GearMain;
                y = SkSlot(x, y, w, gm != null ? GName(gm) + (gm.enhance > 0 ? " +" + gm.enhance : "") : Loc.T("기본 빔"), gm != null ? RarHex(gm.rarity) : "ffdf95", true) + 5;
                Lbl(new Rect(x, y, w, 23), Col(HDim, Loc.T("보조 무기") + " " + sim.OwnedWeapons + "/" + sim.WeaponMax), skL); y += 24;
                for (int q = 1; q <= 3; q++)
                {
                    var gi = sim.GearAt(q);
                    y = gi != null ? SkSlot(x, y, w, GName(gi) + (gi.enhance > 0 ? " +" + gi.enhance : ""), RarHex(gi.rarity), true) : SkSlot(x, y, w, q <= sim.WeaponMax ? Loc.T("비어 있음") : SweepSim.ZoneName[GSlotZone(q)], "8d9bb0", false, q > sim.WeaponMax);
                }
            }
            y += 5;
            if (sim.StrangeMax > 0)
            {   // 🌌 특수 칸 3 — 한 줄에 하나 (이름이 잘리지 않게)
                int sOpen = 0; for (int q = 0; q < 3; q++) if (sim.StrangeOwned(q) || q < sim.StrangeMax) sOpen++;   // 11-22 「3/1」 안 나오게 — 이미 낀 칸도 열린 칸으로 센다
                Lbl(new Rect(x, y, w, 23), Col(HDim, Loc.T("특수 칸") + " " + sim.OwnedStrange + "/" + sOpen), skL); y += 24;
                for (int q = 0; q < 3; q++)
                {
                    bool has = sim.StrangeOwned(q), open = q < sim.StrangeMax;
                    string nm = has ? SkNodeName(SweepSim.NodeAt(SweepSim.StrangeNode[q])) : open ? Loc.T("비어 있음") : SweepSim.ZoneName[SweepSim.RankOf(SweepSim.StrangeOrbit[q])];
                    y = SkSlot(x, y, w, nm, has ? "c8d3e0" : "8d9bb0", has, !has && !open);
                }
                y += 5;
            }
            int pn = 0; for (int q = 0; q < 5; q++) if (sim.GearAt(4 + q) != null) pn++;
            Lbl(new Rect(x, y, w, 23), Col(HDim, Loc.T("부품") + " " + pn + "/5"), skL); y += 25;
            float pw = (w - 4 * 4) / 5;
            for (int q = 0; q < 5; q++)
            {
                var pr = new Rect(x + q * (pw + 4), y, pw, 20);
                var gi = sim.GearAt(4 + q);
                if (gi != null) { var rc = RarCol[gi.rarity]; SkRect(pr, new Color(rc.r * 0.22f, rc.g * 0.22f, rc.b * 0.22f), rc, 1); SkFill(new Rect(pr.center.x - 3, pr.center.y - 3, 6, 6), rc); }
                else SkRect(pr, SkBox, new Color(0.25f, 0.3f, 0.38f), 1);
                if (!ModalUp && pr.Contains(Mp)) { skPartTip = gi != null ? "<color=#" + RarHex(gi.rarity) + ">" + GName(gi) + (gi.enhance > 0 ? " +" + gi.enhance : "") + "</color>" : Col(HDim, Loc.T("비어 있음")); skPartTipR = pr; }   // 11-22 색 칸이 무엇인지 — 마우스 올리면 부품 이름 (그림은 창 맨 끝에)
            }
            float partsEnd = y + 20;
            if (!ModalUp && Bt(new Rect(r.x, r.y, r.width, y + 24 - r.y), GUIContent.none, GUIStyle.none)) { GearOpenWin(); return; }
            // 영수증 꼴 — 오르브 · 할부 예약액(빼기) · 줄 · 투자 가능액 · 코어 (11-22 「오르브 − 예약 = 투자 가능」으로 읽히게)
            double reserve = 0;
            if (S.bill < SweepSim.Bills.Length && !sim.M.cleanReady) reserve = System.Math.Max(0, System.Math.Min(sim.BillAmount, sim.BillAmount - S.runAvg * System.Math.Max(0, S.billDue - 1)));   // 청구 예약액 — 남은 판 벌이(평균)로 못 메우는 몫 · 안내값
            double inv = System.Math.Max(0, S.cash - reserve);
            const float rh = 20;
            float my = Mathf.Max(r.yMax - (rh * 4 + 16), partsEnd + 6);
            SkFill(new Rect(x, my, w, 1), SkLine); my += 6;
            skInvestR = new Rect(r.x + 2, my - 4, r.width - 4, rh * 4 + 10);
            void Row(string k, string v, string hex) { string kk = Col(HDim, k); float kw = skL.CalcSize(new GUIContent(kk)).x; float vw = Mathf.Max(30, w - kw - 6); string vv = v; while (vv.Length > 1 && skR.CalcSize(new GUIContent("<size=10>" + vv + "…</size>")).x > vw) vv = vv.Substring(0, vv.Length - 1); if (vv != v) vv += "…"; Lbl(new Rect(x, my, kw + 2, rh), kk, skL); Lbl(new Rect(x + kw + 4, my, vw, rh), Fit(Col(hex, vv), 14, vw, skR, 10), skR); my += rh; }
            Row(Loc.T("오르브"), KNum.ShortDec(S.cash), HGold);
            Row(Loc.T("할부 예약액"), KNum.ShortDec(reserve), "d0a580");   // 11-22 값은 양수 (「-2.1억」이 음수 금액으로 읽혔다) · 빼는 관계는 아래 빼기 줄로 · 가진 오르브보다 커도 그대로 (빼고 남는 게 0)
            SkFill(new Rect(x + w * 0.45f, my + 1, w * 0.55f, 1), new Color(0.3f, 0.36f, 0.47f)); my += 3;   // 빼기 줄
            Row(Loc.T("투자 가능액"), KNum.ShortDec(inv), reserve > S.cash ? HAmber : HInk);
            Row(Loc.T("코어"), S.keys.ToString(), "d8ccff");
        }
    }
}
