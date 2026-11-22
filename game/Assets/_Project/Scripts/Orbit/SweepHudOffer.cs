using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    /// <summary>
    /// 🎁 스테이지 보상 · 🧳 떠돌이 상인 (사장님 「스테이지 클리어 보상 · 가게는 가끔 오는 느낌」 10-10 · 시안 6JmkYLEm5bQUdzWostYE4N)
    /// 청구서 한 장을 갚으면 부품 셋(서로 다른 칸 · 등급은 카드마다 따로) 중 하나를 고른다. 관문을 깬 스테이지는 금빛 · 한 구간 위 확률.
    /// 가게는 떠돌이 상인이 온 날만 열림 — 청구서 두 장마다 · 납부 다음 판이 끝나면 도착해 정비 화면 두 번 머문다 (SweepSim.Shop.cs).
    /// </summary>
    public partial class SweepHud
    {
        float offerSeen = -1; int offerHover = -1;
        bool OfferUp => sim.S.offer != null && sim.S.offer.Count > 0 && sim.R.over && flow >= 2 && !sim.M.careerOpen && !sim.M.won && !hireOpen && !loanOpen && !lottoOpen && !newsOpen && !settingsOpen;
        public void TestOffer(bool gold) { sim.S.gateStage = gold; sim.DebugRollOffer(); offerSeen = Time.unscaledTime - 1; }   // 에디터 시험용

        void OfferWin()
        {
            if (!OfferUp) { offerSeen = -1; return; }
            if (offerSeen < 0) offerSeen = Time.unscaledTime;
            float e = Time.unscaledTime - offerSeen; if (e < 0.6f) return;           // 납부 도장이 먼저 보이게
            float k = reduceMotion ? 1 : Mathf.Clamp01((e - 0.6f) / 0.3f); k = 1 - (1 - k) * (1 - k);
            bool gold = sim.OfferGold;
            GUI.color = new Color(0.016f, 0.024f, 0.04f, 0.86f * k); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white);
            var ofM = PushY(Cy0);                                             // 📐 600 판을 세로 가운데로 (11-22)
            if (gold && !reduceMotion)
            {   // 관문 스테이지 — 은은한 금빛 · 방사 빛줄 대신 가운데에서 좌우 가로 빛줄 셋 · 위아래 세로 빛줄 둘이 2.4초마다 뻗음 (11-22)
                var c = new Vector2(vw / 2, 270); var gc = new Color(1f, 0.84f, 0.47f);
                float rq = Mathf.Repeat(Time.unscaledTime / 2.4f, 1f), ra = 0.35f * k;
                for (int j = -1; j <= 1; j++)
                {
                    float yy = c.y + j * 60, qq = rq - Mathf.Abs(j) * 0.06f, L = j == 0 ? 440 : 300;
                    GRay(new Vector2(c.x - 40, yy), Vector2.left, L, gc, qq, ra); GRay(new Vector2(c.x + 40, yy), Vector2.right, L, gc, qq, ra);
                }
                GRay(new Vector2(c.x, c.y - 40), Vector2.up, 200, gc, rq - 0.1f, ra); GRay(new Vector2(c.x, c.y + 40), Vector2.down, 200, gc, rq - 0.1f, ra);
            }
            GUI.color = new Color(1, 1, 1, k);
            var tc = gold ? "#ffdf95" : "#bff4ff";
            string head = (Loc.En?"Recovered parts · choose one":"회수 부품 · 하나 골라 장착");
            var hs = Re(ref stOfH, center); hs.fontSize = 26;
            Lbl(new Rect(vw / 2 - 400, 26, 800, 40), Fit("<color=" + tc + ">" + head + "</color>", 26, 790, hs, 16), hs);
            // 확률 괄호 줄 · 카드 아래 안내문 없음 (관문 스테이지는 금빛 연출이 대신)
            int n = sim.S.offer.Count; float cw = 212, ch = 320, gap = 22, x0 = vw / 2 - (cw * n + gap * (n - 1)) / 2, y0 = 84 + (1 - k) * 30;
            offerHover = -1;
            for (int i = 0; i < n; i++)
            {
                int id = sim.S.offer[i]; var d = Parts.Defs[id]; var rc = RarCol[d.rar];
                var r = new Rect(x0 + i * (cw + gap), y0, cw, ch);
                bool ov = r.Contains(Mp); if (ov) offerHover = i;
                GUI.color = new Color(0, 0, 0, 0.5f * k); GUI.DrawTexture(new Rect(r.x + 4, r.y + 5, r.width, r.height), white);
                GUI.color = new Color(0.047f, 0.063f, 0.094f, k); GUI.DrawTexture(r, white);
                Frame(r, new Color(rc.r, rc.g, rc.b, k), (d.rar == 3 ? 3 : 2) + (ov ? 1 : 0));   // 🎨 색은 등급에만 — 테두리 + 이름 · 전설 3px
                GUI.color = new Color(1, 1, 1, k);
                Lbl(new Rect(r.x, r.y + 6, r.width - 10, 20), "<size=12><color=" + InkHex + ">" + SlotTxt(d.slot) + "</color></size>", cost);   // 칸 = 모양 + 회색 글자
                var ic = ItemTex(id);
                GUI.color = new Color(rc.r, rc.g, rc.b, 0.06f * k); GUI.DrawTexture(new Rect(r.center.x - 44, r.y + 40, 88, 86), white);   // 아이콘 뒤 아주 옅은 사각 바탕 (원형 빛 대신)
                GUI.color = new Color(1, 1, 1, k);
                if (ic != null) GUI.DrawTexture(new Rect(r.center.x - 37, r.y + 46 - (ov && !reduceMotion ? 3 : 0), 74, 74), ic, ScaleMode.ScaleToFit);
                { int pf = SweepSim.PartFam(id); if (pf >= 0) FamChip(new Rect(r.x + 10, r.y + 28, 90, 18), pf); }   // 🧬 계열 (실제 계열 키가 있는 부품만)
                var ns = Re(ref stOfN, center); ns.fontSize = 17;
                Lbl(new Rect(r.x + 6, r.y + 140, r.width - 12, 24), Fit("<b><color=#" + Hex(rc) + ">" + d.name + "</color></b>", 17, r.width - 14, ns, 11), ns);   // 이름 = 등급 색
                PartFxRows(id, new Rect(r.x + 14, r.y + 172, r.width - 28, r.yMax - 64 - (r.y + 172)), 13);   // 효과 한 줄에 하나 · 오른쪽 ▲▼
                {   // 지금 끼운 것 — 회색 한 줄 (빈 칸이면 없음)
                    int old = sim.S.parts != null && sim.S.parts.Length == 5 ? sim.S.parts[d.slot] : -1;
                    if (old >= 0 && old < Parts.Defs.Length) Lbl(new Rect(r.x + 8, r.yMax - 58, r.width - 16, 18), Fit("<color=" + InkHex + ">" + string.Format(Loc.T("지금 {0}"), Parts.Defs[old].name) + "</color>", 12, r.width - 18, center, 8), center);
                }
                var b = new Rect(r.x + 14, r.yMax - 33, r.width - 28, 24);
                GUI.color = ov ? new Color(0.24f, 0.47f, 0.31f, k) : new Color(0.13f, 0.25f, 0.18f, k); GUI.DrawTexture(b, white);   // 고를 수 있는 단추 · 늘 초록 · 꺼진 단추처럼 보였다 (rv-08 11-22)
                Frame(b, ov ? new Color(0.63f, 0.94f, 0.75f, k) : new Color(0.4f, 0.72f, 0.5f, k), ov ? 2 : 1); GUI.color = new Color(1, 1, 1, k);
                bool rep = sim.S.parts != null && sim.S.parts.Length == 5 && sim.S.parts[d.slot] >= 0;   // 어느 칸을 바꾸는지 단추에 (rv-08 검수 2차 11-22)
                string bl = string.Format(rep ? Loc.T("{0} 교체") : Loc.T("{0} 칸에 장착"), Parts.SlotName[d.slot]);
                Lbl(b, Fit("<b><color=#" + (ov ? "ffffff" : "d8f5e2") + ">" + (ov ? "▸ " : "") + bl + "</color></b>", 13, b.width - 8, center, 9), center);
                if (k >= 1 && Bt(r, GUIContent.none, GUIStyle.none)) { sim.PickOffer(i); game.Save(); OrbitSfx.Play("buy", 0.9f); game.shake = Mathf.Max(game.shake, 0.06f); offerSeen = -1; GUI.matrix = ofM; return; }
            }
            {   // 🔩 내 다섯 칸 — 카드에 올린 칸만 밝게 (칸은 모양 + 회색 · 이름은 등급 색)
                float bw = 150, bg = 8, bx = vw / 2 - (bw * 5 + bg * 4) / 2, by = y0 + ch + 12;
                int hs2 = offerHover >= 0 && offerHover < n ? Parts.Defs[sim.S.offer[offerHover]].slot : -1;
                for (int sl = 0; sl < 5; sl++)
                {
                    var br = new Rect(bx + sl * (bw + bg), by, bw, 34); bool on = sl == hs2; var sc = on ? SweepGame.Amber : SlotInk;
                    int cur = sim.S.parts != null && sim.S.parts.Length == 5 ? sim.S.parts[sl] : -1;
                    GUI.color = on ? new Color(0.16f, 0.13f, 0.07f, k) : new Color(0.06f, 0.08f, 0.12f, k); GUI.DrawTexture(br, white);
                    Frame(br, new Color(sc.r, sc.g, sc.b, (on ? 1f : 0.35f) * k), on ? 2 : 1); GUI.color = new Color(1, 1, 1, k);
                    Lbl(new Rect(br.x + 8, br.y + (cur < 0 ? 9 : 1), br.width - 12, 16), "<size=10><color=#" + Hex(sc) + ">" + SlotTxt(sl) + "</color></size>", label);
                    string cn = cur < 0 || cur >= Parts.Defs.Length ? "" : "<color=#" + Hex(on ? RarCol[Parts.Defs[cur].rar] : Color.Lerp(RarCol[Parts.Defs[cur].rar], new Color(0.4f, 0.43f, 0.48f), 0.45f)) + ">" + Parts.Defs[cur].name + "</color>";
                    Lbl(new Rect(br.x + 8, br.y + 15, br.width - 12, 18), Fit(cn, 11, br.width - 14, label, 8), label);
                }
            }
            double skip = double.MaxValue; foreach (var id in sim.S.offer) skip = System.Math.Min(skip, sim.ScrapValue(id));
            var sb = new Rect(vw / 2 - 120, y0 + ch + 60, 240, 30);
            GUI.color = new Color(0.086f, 0.11f, 0.157f, k); GUI.DrawTexture(sb, white); Frame(sb, new Color(0.55f, 0.62f, 0.72f, k), 1); GUI.color = new Color(1, 1, 1, k);   // 꺼진 단추처럼 안 보이게 밝은 테
            if (k > 0 && Bt(sb, Fit("<color=#dde3ea>" + Loc.T("건너뛰기") + " · " + Loc.T("고철") + " +" + KNum.Short(skip) + "</color>", 13, sb.width - 10, center, 9), center) && k >= 1) { sim.PickOffer(-1); game.Save(); OrbitSfx.Play("tick", 0.7f); offerSeen = -1; }
            GUI.color = Color.white; GUI.matrix = ofM;
        }

        // 🧳 떠돌이 상인 — 조종실 위 띠 · 창에 붙은 상인 배 · 상인에게 가기
        static Texture2D tugTex;
        void MerchantCockpit()
        {
            if (!sim.ShopOpen || !sim.S.merchant || flow != 2 || OfferUp) return;   // 상인 오는 날만
            ResTex(ref tugTex, "event/ev_tug");
            float t = Time.unscaledTime, bob = reduceMotion ? 0 : Mathf.Sin(t * 1.6f) * 3;
            if (tugTex != null) GUI.DrawTexture(new Rect(ox + 560, 178 + bob, 112, 112 * tugTex.height / (float)tugTex.width), tugTex, ScaleMode.ScaleToFit);
            var band = new Rect(ox + 190, 50, 270, 40);   // 출동 기록 화면 · 키링(ox+490) 사이
            GUI.color = new Color(0.16f, 0.09f, 0.04f, 0.94f); GUI.DrawTexture(band, white); Frame(band, new Color(1f, 0.75f, 0.35f), 2); GUI.color = Color.white;
            Lbl(new Rect(band.x, band.y, band.width, 24), Fit("<color=#ffdf95>" + Loc.T("떠돌이 상인 도착") + "</color>", 15, band.width - 10, center, 10), center);
            Lbl(new Rect(band.x, band.y + 20, band.width, 18), Fit("<color=#e8c9a0>" + (sim.S.merchantStay >= 2 ? string.Format(Loc.T("{0}판 뒤 출항"), sim.S.merchantStay) : Loc.T("다음 출동 때 출항")) + "</color>", 11, band.width - 10, center, 8), center);
            var b = new Rect(ox + 360, 292, 170, 34); float p = 0.5f + 0.5f * Mathf.Sin(t * 4);
            GUI.color = new Color(0.27f, 0.16f, 0.05f, 0.95f); GUI.DrawTexture(b, white); Frame(b, new Color(1f, 0.78f, 0.4f, 0.6f + 0.4f * p), 2); GUI.color = Color.white;
            if (Bt(b, Fit("<color=#ffdf95>" + Loc.T("상인에게 가기 ▸") + "</color>", 14, b.width - 10, center, 9), center)) { GoFlow(5); OrbitSfx.Play("tick", 0.6f); }
        }
    }
}
