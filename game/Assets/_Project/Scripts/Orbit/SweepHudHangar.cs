using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    /// <summary>
    /// 🛠 격납고 — 파산 뒤 화면 (09-26 사장님 「파산에 힘을 — 신용으로 배 기본 무기 + 뱀서처럼 패시브」 · 시안 https://claude.ai/artifact/QmnALcrcZVthDjXqeWCY21).
    /// 위 탭 [청소선 | 영구 강화] · 아래 [전부 되돌려 받기] [출발]. 경력 6칸 자리를 바꿨다.
    /// </summary>
    public partial class SweepHud
    {
        int hangarTab;
        int hangarPick = -1;
        static Texture2D[] upTex, shipHullTex;
        static readonly string[] HullName = { "ship/hull", "ship/hull_scatter", "ship/hull_harpoon", "ship/hull_tesla", "ship/hull_missile", "ship/hull_frost", "ship/hull_cluster", "ship/hull_laser" };
        static readonly Color[] ShipCol = { new Color(0.91f, 0.53f, 0.23f), new Color(1f, 0.77f, 0.23f), new Color(0.3f, 0.82f, 0.78f), new Color(0.35f, 0.78f, 1f), new Color(1f, 0.42f, 0.4f), new Color(0.56f, 0.85f, 1f), new Color(1f, 0.6f, 0.25f), new Color(1f, 0.36f, 0.56f) };
        static readonly int[][] ShipStat = { new[] { 3, 2, 2 }, new[] { 2, 4, 4 }, new[] { 3, 3, 2 }, new[] { 3, 4, 3 }, new[] { 2, 3, 2 }, new[] { 2, 4, 3 }, new[] { 3, 4, 4 }, new[] { 4, 2, 2 } };   // 한 방 · 넓이 · 연쇄 (5칸)

        Texture2D UpTex(int i) { if (upTex == null) upTex = new Texture2D[SweepSim.UpCount]; if (upTex[i] == null) upTex[i] = Resources.Load<Texture2D>("hangar/up_" + i); return upTex[i]; }
        Texture2D HullTex(int i) { if (shipHullTex == null) shipHullTex = new Texture2D[HullName.Length]; if (shipHullTex[i] == null) shipHullTex[i] = Resources.Load<Texture2D>(HullName[i]); return shipHullTex[i]; }

        string HangarHintWrap(string s, float w) => string.Join("\n", System.Array.ConvertAll(s.Split('\n'), ln => KWrapRich(ln, 10, w)));   // 10-10 낱말 단위 (「이 배 / 의」)
        public void TestHangar(int tab, int pick) { hangarTab = tab; hangarPick = pick; }   // 에디터 캡처용

        void Hangar()
        {
            var M = sim.M;
            if (hangarPick < 0 || SweepSim.ShipGone(hangarPick)) hangarPick = sim.Ship;
            GUI.color = new Color(0.035f, 0.045f, 0.065f); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white);
            GUI.color = new Color(1f, 0.76f, 0.35f, 0.035f); for (float yy = 0; yy < RefH; yy += 4) GUI.DrawTexture(new Rect(0, yy, vw, 1), white);
            GUI.color = Color.white;
            var w = new Rect(ox + 40, 16, 880, 568);
            var ac = ShipCol[hangarPick];
            string ah = ColorUtility.ToHtmlStringRGB(ac);

            // 머리 — 파산 · 신용
            Lbl(new Rect(w.x, w.y, 600, 34), "<size=26><b><color=#" + ah + Loc.T(">격납고</color></b></size>   <size=13>") + (M.company > 1 ? "<color=#ff9b8f>" + (M.company - 1) + Loc.T("대 파산</color> <color=#5f6878>→</color> ") : "") + "<color=#ffdf95>" + M.company + Loc.T("대 청소선</color></size>"), label);
            if (M.company <= 2) Lbl(new Rect(w.x, w.y + 34, 700, 20), Loc.T("<size=11><color=#8a93a3>잃은 것: 돈 · 트리 · 청구서 · 면허 · 열쇠     남은 것: 신용 · 영구 강화 · 배 · 기사 · 기록</color></size>"), label);
            var cr = new Rect(w.xMax - 170, w.y + 2, 170, 34);
            GUI.color = new Color(0.14f, 0.11f, 0.04f); GUI.DrawTexture(cr, white); Frame(cr, new Color(0.35f, 0.28f, 0.07f), 2); GUI.color = Color.white;
            Lbl(cr, Loc.T("<size=13><color=#8a93a3>신용</color>  <size=20><b><color=#ffdf95>") + M.credit.ToString("0") + "</color></b></size></size>", center);

            // 탭
            string[] tabs = { Loc.T("청소선"), Loc.T("영구 강화") };
            for (int t = 0; t < 2; t++)
            {
                var tr = new Rect(w.x + t * 128, w.y + 62, 120, 30); bool on = hangarTab == t;
                GUI.color = on ? new Color(0.1f, 0.13f, 0.2f) : new Color(0.05f, 0.065f, 0.1f); GUI.DrawTexture(tr, white);
                Frame(tr, on ? ac : new Color(0.17f, 0.22f, 0.34f), 2); GUI.color = Color.white;
                if (Bt(tr, "<size=14>" + (on ? "<color=#e7ecf8>" : "<color=#8a93a3>") + tabs[t] + "</color></size>", center)) { hangarTab = t; OrbitSfx.Play("tick", 0.5f); }
            }
            var body = new Rect(w.x, w.y + 102, w.width, 390);
            GUI.color = new Color(0.05f, 0.065f, 0.1f); GUI.DrawTexture(body, white); Frame(body, new Color(0.17f, 0.22f, 0.34f), 2); GUI.color = Color.white;
            if (hangarTab == 0) HangarShips(body, ac, ah); else HangarUps(body);

            // 아래 — 되돌려 받기 · 출발
            int spent = sim.UpSpent;
            var rb = new Rect(w.x, w.yMax - 60, 240, 44);
            if (spent > 0 && Bt(rb, Loc.T("<size=14>강화 전부 되돌려 받기 <color=#ffdf95>+") + spent + "</color></size>", btnC)) { sim.RefundUps(); OrbitSfx.Play("pick", 0.8f); }   // 10-20 뺄 것 18 — 받을 게 없으면 꺼진 단추도 안 보인다
            int goShip = sim.ShipOwned(hangarPick) ? hangarPick : sim.Ship;          // 안 산 배를 보고 있으면 지금 타는 배로 나간다
            var go = new Rect(w.xMax - 346, w.yMax - 64, 346, 52);   // 🌐 영어 「(2) Old Sweeper  Launch ▸」
            if (Bt(go, Fit("(" + M.company + Loc.T("대) ") + SweepSim.Ships[goShip].name + (Loc.En ? " · Launch ▸" : Ro(SweepSim.Ships[goShip].name) + Loc.T(" 출발 ▸")), 22, go.width - 24, bigBtn, 14), bigBtn))   // 10-22 영어는 조사(으로)가 빈칸이 돼 「Old Sweeper  Launch」 두 칸 띄어 어색했다
            {
                sim.SelectShip(goShip); sim.CloseCareer(); flow = 2; hangarPick = -1; hangarTab = 0; game.Save();   // 09-26 사장님 「조종실이 첫 화면으로」
            }
        }

        void HangarShips(Rect body, Color ac, string ah)
        {
            var M = sim.M;
            // 왼쪽 — 배 목록
            var L = new Rect(body.x + 12, body.y + 12, 230, body.height - 24);
            int shown = 0; for (int i = 0; i < SweepSim.Ships.Length; i++) if (!SweepSim.ShipGone(i)) shown++;
            for (int i = 0, row = 0; i < SweepSim.Ships.Length; i++)
            {
                if (SweepSim.ShipGone(i)) continue;                              // 🚫 지운 배 (산탄선)
                var d = SweepSim.Ships[i]; bool own = sim.ShipOwned(i), on = hangarPick == i;
                float pitch = Mathf.Min(76, (L.height - 4) / shown), rh = pitch - 6;   // 배가 늘면 칸을 줄인다 (다섯 척부터 넘쳤다)
                var r = new Rect(L.x, L.y + row++ * pitch, L.width, rh);
                GUI.color = on ? new Color(0.1f, 0.13f, 0.2f) : new Color(0.08f, 0.1f, 0.16f); GUI.DrawTexture(r, white);
                Frame(r, on ? ShipCol[i] : new Color(0.15f, 0.18f, 0.26f), on ? 2 : 1);
                var th = new Rect(r.x + 6, r.y + 4, 90 * (rh - 8) / 56, rh - 8);
                GUI.color = new Color(0.03f, 0.04f, 0.07f); GUI.DrawTexture(th, white);
                var ht = HullTex(i); if (ht != null) { GUI.color = own ? Color.white : new Color(0.35f, 0.35f, 0.38f); GUI.DrawTexture(th, ht, ScaleMode.ScaleToFit); }
                GUI.color = Color.white;
                Lbl(new Rect(r.x + 104, r.y + rh / 2 - 22, r.width - 108, 20), "<size=14><b>" + d.name + "</b></size>", label);
                Lbl(new Rect(r.x + 104, r.y + rh / 2, r.width - 108, 20), Fit((Loc.En && !own ? "" : "<color=#8a93a3>" + d.weapon + " · </color>") + (own ? (sim.Ship == i ? Loc.T("<color=#6fe3a0>타는 중</color>") : Loc.T("<color=#8a93a3>보유</color>")) : Loc.T("<color=#ffdf95>신용 ") + d.price + "</color>"), Loc.En ? 10 : 11, r.width - 110, label, 8), label);
                if (Bt(r, GUIContent.none, GUIStyle.none)) { hangarPick = i; OrbitSfx.Play("tick", 0.5f); }
            }
            if (SweepSim.Ships.Length < 5) Lbl(new Rect(L.x, L.y + SweepSim.Ships.Length * 76 + 6, L.width, 60), Loc.T("<size=11><color=#5f6878>새 배는 차례로 입고</color></size>"), label);

            // 오른쪽 — 고른 배
            var sd = SweepSim.Ships[hangarPick]; bool mine = sim.ShipOwned(hangarPick);
            var st = new Rect(L.xMax + 16, body.y + 12, 340, 240);
            GUI.color = new Color(0.03f, 0.04f, 0.07f); GUI.DrawTexture(st, white); Frame(st, new Color(0.17f, 0.22f, 0.34f), 2);
            GUI.color = new Color(ac.r, ac.g, ac.b, 0.16f); GUI.DrawTexture(new Rect(st.x + 30, st.yMax - 90, st.width - 60, 88), texDisc);
            var hb = HullTex(hangarPick); GUI.color = Color.white;
            if (hb != null) GUI.DrawTexture(new Rect(st.x + 10, st.y + 30, st.width - 20, st.height - 36), hb, ScaleMode.ScaleToFit);
            Lbl(new Rect(st.x + 8, st.y + 4, 200, 18), Loc.T("<size=10><color=#5f6878>조종실 미리보기</color></size>"), label);

            var I = new Rect(st.xMax + 18, body.y + 14, body.xMax - st.xMax - 30, body.height - 28);
            Lbl(new Rect(I.x, I.y, I.width, 30), Fit("<b><color=#" + ah + ">" + sd.name + "</color></b>", 22, SweepSim.ShipFam[hangarPick] >= 0 ? I.width - 118 : I.width, label, 14), label);   // 10-10 영어 「Missile Ship」이 계열 딱지와 겹침 — 딱지 앞까지
            if (SweepSim.ShipFam[hangarPick] >= 0) FamChip(new Rect(I.xMax - 110, I.y + 6, 110, 20), SweepSim.ShipFam[hangarPick], "+" + Pts(2));   // 🧬 배 = 계열 2점
            Lbl(new Rect(I.x, I.y + 34, I.width, 20), Fit(Loc.T("<size=12><color=#e7ecf8>기본 무기 · ").Replace("<size=12>", "") + sd.weapon + "</color>   <color=#8a93a3>" + sd.trait + "</color>", 12, I.width - 4, label), label);   // 🌐 영어는 길다 — 줄여서 한 줄에
            var dsty = Re(ref stHgD, label); dsty.wordWrap = true; dsty.fontSize = Loc.En ? 11 : 12;   // 10-11 줄 높이를 글자 크기로 (설명 줄 사이가 넓었다)
            int dfs = Loc.En ? 11 : 12;   // 🌐 영어 설명은 길다 — 한 치수 작게
            while (dfs > 9 && KWrap(sd.desc, dfs, I.width - 6).Split('\n').Length > 3) dfs--;   // 10-10 영어 미사일선 넉 줄이 「Damage」 막대에 닿음 — 석 줄에 들 때까지
            dsty.fontSize = dfs;
            Lbl(new Rect(I.x, I.y + 62, I.width, 70), "<size=" + dfs + "><color=#c8d0dc>" + KWrap(sd.desc, dfs, I.width - 6) + "</color></size>", dsty);
            // 📐 10-17 사장님 시안 K1 — 능력 막대 · 안내는 미리보기 아래로 (미리보기 밑이 비고 오른쪽 안내가 아래 구석에 떨어져 있었다)
            var U = new Rect(st.x + 10, st.yMax + 12, st.width - 20, body.yMax - st.yMax - 24);
            string[] lab = { Loc.T("피해"), Loc.T("넓이"), Loc.T("연쇄") };
            for (int k = 0; k < 3; k++)
            {
                float yy = U.y + 4 + k * 20;
                Lbl(new Rect(U.x, yy - 4, 60, 20), "<size=11><color=#8a93a3>" + lab[k] + "</color></size>", label);
                for (int p = 0; p < 5; p++) { GUI.color = p < ShipStat[hangarPick][k] ? ac : new Color(0.14f, 0.17f, 0.27f); GUI.DrawTexture(new Rect(U.x + 64 + p * 36, yy, 32, 10), white); }
                GUI.color = Color.white;
            }
            var bb = new Rect(I.x, I.y + 140, 220, 40);
            if (mine) { var mb = new Rect(bb.x, bb.y, I.width, bb.height); Lbl(mb, Fit("<color=#6fe3a0>" + (hangarPick == sim.Ship ? Loc.T("지금 타는 배") : Loc.T("보유 중 · 아래 [출발]로 이 배 탑승")) + "</color>", 13, mb.width - 4, label, 10), label); }
            else
            {
                bool can = M.credit >= sd.price;
                GUI.enabled = can;
                if (Bt(bb, can ? Fit(Loc.T("구매 · 신용 ") + sd.price, 15, bb.width - 12, btnC, 10) : Fit("<color=#5f6878>" + Loc.T("신용 ") + sd.price + Loc.T(" 필요 (지금 ") + M.credit.ToString("0") + ")</color>", 13, bb.width - 12, btnC, 9), btnC) && sim.BuyShip(hangarPick)) { OrbitSfx.Play("buy", 1f); OrbitSfx.Play("unit", 0.8f); }
                GUI.enabled = true;
            }
            dsty.fontSize = 10;
            Lbl(new Rect(U.x, U.y + 64, U.width, U.yMax - U.y - 64), HangarHintWrap(Loc.T("<size=10><color=#5f6878>트리의 빔 칸 셋은 배의 무기에 맞게 바뀜.\n무기고의 보조 무기는 어느 배든 그대로.") + "</color></size>", U.width - 4), dsty);
            string extra = hangarPick == 5 ? Loc.T("\n<color=#8fd8ff>무기고 냉동 빔 줄(강화 · 각성 · 특화 · 3단계)이 이 배의 서리 포까지 강화.</color>") : hangarPick == 6 ? Loc.T("\n<color=#ffa040>무기고 분열탄 줄(강화 · 각성 · 특화 · 3단계)이 이 배의 포탄도 강화.</color>") : null;
            if (extra != null) { dsty.fontSize = 11; Lbl(new Rect(I.x, I.y + 190, I.width, 80), "<size=11>" + KWrapRich(extra.TrimStart('\n'), 11, I.width - 6) + "</size>", dsty); }   // 배마다 붙는 안내는 오른쪽 (미리보기 아래엔 두 줄만 들어간다)
        }

        void HangarUps(Rect body)
        {
            var M = sim.M;
            Lbl(new Rect(body.x + 14, body.y + 8, body.width - 28, 20), Loc.T("<size=11><color=#8a93a3>회사가 바뀌어도 유지 · 단계마다 값 상승 · 언제든 전액 환불 후 다시 구성 가능</color></size>"), label);
            float cw = (body.width - 24 - 3 * 8) / 4, ch = 96;   // 82 → 96: 아래 「신용 N」 줄이 반쯤 잘렸다 (09-28)
            for (int i = 0; i < SweepSim.UpCount; i++)
            {
                var u = SweepSim.Ups[i]; int lv = sim.Up(i), c = sim.UpCost(i); bool max = c < 0, can = !max && M.credit >= c;
                var r = new Rect(body.x + 12 + (i % 4) * (cw + 8), body.y + 34 + (i / 4) * (ch + 8), cw, ch);
                GUI.color = new Color(0.08f, 0.1f, 0.16f); GUI.DrawTexture(r, white);
                Frame(r, max ? new Color(0.3f, 0.6f, 0.42f) : can ? new Color(0.45f, 0.37f, 0.12f) : new Color(0.15f, 0.18f, 0.26f), can ? 2 : 1);
                GUI.color = Color.white;
                var t = UpTex(i); if (t != null) GUI.DrawTexture(new Rect(r.x + 10, r.y + 10, 56, 56), t);   // 10-08 시안 3: 테두리 · 아이콘 · 글 사이 여백
                Lbl(new Rect(r.x + 76, r.y + 4, r.width - 80, 20), "<size=13><b>" + (Loc.En ? System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(u.name) : u.name) + "</b></size>", label);   // 10-18 루프 Q5 — 영어 카드 제목은 모두 Title Case (「Loan limit」만 달랐다 · 번역은 대출 창과 같이 써서 그대로)
                var ws = Re(ref stHgW, label); ws.wordWrap = true; ws.fontSize = 10;   // 10-11 줄 높이를 글자 크기로 (영어 둘째 줄이 단계 막대에 닿았다)
                Lbl(new Rect(r.x + 76, r.y + 22, r.width - 80, 36), "<color=#8a93a3>" + KWrap(u.desc, 10, r.width - 86) + "</color>", ws);
                float pw = Mathf.Min(10, (r.width - 84) / u.max - 2);
                for (int k = 0; k < u.max; k++) { GUI.color = k < lv ? new Color(1f, 0.81f, 0.29f) : new Color(0.14f, 0.17f, 0.27f); GUI.DrawTexture(new Rect(r.x + 76 + k * (pw + 2), r.y + 58, pw, 6), white); }
                GUI.color = Color.white;
                Lbl(new Rect(r.x + 76, r.y + 67, r.width - 80, 24), max ? Loc.T("<size=11><color=#6fe3a0>최대</color></size>") : "<size=11><color=" + (can ? "#ffdf95" : "#ff8a7a") + Loc.T(">신용 ") + c + "</color></size>", label);
                if (Bt(r, GUIContent.none, GUIStyle.none) && can && sim.BuyUp(i)) OrbitSfx.Play("buy", 0.8f);
            }
            Lbl(new Rect(body.x + 14, body.yMax - 24, body.width - 28, 20), Loc.T("<size=10><color=#8a93a3>신용은 파산 시 지급 · 갚은 청구서가 많을수록 많이 (쌓인 신용 × ") + SweepSim.CreditK + ")</color></size>", label);
        }
    }
}
