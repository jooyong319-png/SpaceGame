using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🧾 결산 화면
    public partial class SweepHud
    {
        // ───────────────────────────────── ① 결산 · ② 청구서 · ③ 정비고 아래 줄


        // ── 결산 화면 — Bills Must Be Paid 결산 틀 (사장님이 보여 주신 화면): 제목 · 왼쪽 성적과 합계 · 오른쪽 피해 판 · 아래 단추
        float resultAt, flyT; double gained;   // 돈 칸은 지금 돈을 읽는다 (결산에서 청구서를 내면 바로 줄게)
        class Flyer { public Vector2 a, b; public float t; public string txt; }
        readonly List<Flyer> flyers = new List<Flyer>();

        GUIStyle moneyR;
        GUIStyle MoneyStyle() { if (moneyR == null) moneyR = new GUIStyle(big) { alignment = TextAnchor.MiddleCenter }; moneyR.fontSize = 22; return moneyR; }

        void Panel2(Rect r, string head2)
        {
            GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.92f); GUI.DrawTexture(r, white); GUI.color = Color.white;
            Frame(r, new Color(0.16f, 0.2f, 0.27f), 1.5f);
            if (head2 != null) Lbl(new Rect(r.x + 14, r.y + 8, r.width - 28, 20), Fit("<b><color=#d3dae6>" + head2 + "</color></b>", 13, r.width - 28, head, 10), head);   // 제목이 흐림 → 밝게 · 굵게 (검토 rv-03 · rv-04 11-22)
        }

        static Texture2D[] resJunk;
        /// <summary>결산 종류별 줄의 잔해 그림 — 출동 중 그림과 같은 파일 (SweepGameArt.JunkPx). 없으면 null → 예전 색 도형</summary>
        static Texture2D ResJunkTex(int k)
        {
            if (resJunk == null)
            {
                string[] n = { "chip_a", "sat", "rocket", "vault", "fuel", "tank", "big" };   // SweepSim.Chip=0 … Big=6
                resJunk = new Texture2D[n.Length];
                for (int i = 0; i < n.Length; i++) resJunk[i] = Resources.Load<Texture2D>("junk/junk_" + n[i]);
            }
            return k >= 0 && k < resJunk.Length ? resJunk[k] : null;
        }

        void FlowResult()
        {
            var S = sim.S; var R = last;
            Shade(new Color(0, 0, 0, 0.72f));
            var resM = PushY(Cy0);                                            // 📐 결산 전체를 세로 가운데로 (11-22)
            float t = Time.time - resultAt, tally = Mathf.Clamp01((t - 0.35f) / 1.3f);
            float cx = vw / 2;

            // 돈 칸 — 오른쪽 위. 합계가 여기로 날아와 더해진다
            var money = new Rect(Mathf.Min(vw - 300, vw / 2 + 504 - 210), 14, 210, 44);   // 오른쪽 끝은 소리 버튼 자리 · 넓은 화면은 아래 판 오른쪽 끝에 맞춤 (판에서 멀어지지 않게)
            GUI.color = new Color(0.14f, 0.12f, 0.08f, 0.95f); GUI.DrawTexture(money, white); GUI.color = Color.white;
            Frame(money, SweepGame.Amber * new Color(1, 1, 1, 0.6f), 1.5f);
            big.fontSize = 22;   // 도트 글꼴 11의 배수 (정돈 5)
            {   // 무엇의 숫자인지 · 길면 숫자만 칸에 맞춰 줄인다
                float mlw = 24;
                { string nt = Fit("<color=#ffdf95>" + KNum.Fmt(sim.S.cash) + "</color>", 22, money.width - 28 - mlw, MoneyStyle(), 12); float nw = MoneyStyle().CalcSize(new GUIContent(nt)).x, ox0 = money.center.x - (nw + mlw) / 2; OrbIco(ox0, money.y + 15); Lbl(new Rect(ox0 + mlw, money.y + 6, nw + 4, 34), nt, MoneyStyle()); }
            }
            big.fontSize = 20;

            // 제목은 조금 작게 위로, 아래 판 · 단추는 통째로 1.2배 (사장님 「크게」 10-09 · 시안 B https://claude.ai/artifact/YbzsgzcUyMKJeRJ4jQbgK3)
            title.fontSize = 34;
            Lbl(new Rect(cx - 300, 46, 600, 46), Loc.T("연료 바닥!"), title);
            float rk = Mathf.Min(1.2f, (vw - 24) / 840f);                  // 판 폭 840 이 화면을 넘지 않게 (4:3 창)
            var mBase = GUI.matrix;
            var mBig = mBase * Matrix4x4.TRS(new Vector3(cx, 104, 0), Quaternion.identity, new Vector3(rk, rk, 1)) * Matrix4x4.TRS(new Vector3(-cx, -140, 0), Quaternion.identity, Vector3.one);
            Vector2 ToBase(Vector2 q) => new Vector2(cx + (q.x - cx) * rk, 104 + (q.y - 140) * rk);
            GUI.matrix = mBig;

            // 왼쪽 — 이번 출동: 부순 것 종류별 · 합계
            var L = new Rect(cx - 420, 132, 410, 282);                          // 🛰 관문 보상 띠가 들어가면 조금 길게 (아래 단추는 420)
            Panel2(L, null);
            float y = L.y + 14;
            void Line2(string k, string v) { Lbl(new Rect(L.x + 18, y, L.width - 36, 26), "<size=18>" + k + "</size>", label); Lbl(new Rect(L.x + 18, y, L.width - 36, 26), "<size=18>" + v + "</size>", cost); y += 34; }
            Line2(Loc.T("부순 것"), Mathf.RoundToInt(R.broke * tally).ToString());
            // 종류별 아이콘 줄
            int[] counts = { R.cChip, R.cSat, R.cFuel, R.cVault, R.cTank, R.cBig };
            int[] kinds = { SweepSim.Chip, SweepSim.Sat, SweepSim.Rocket, SweepSim.Vault, SweepSim.Tank, SweepSim.Big };
            float ix = L.x + 22;
            // 칸 폭을 글자에 맞춘다 — 고정 칸이면 다섯 자리가 넘친다
            string CntTxt(int c, bool shortF) => shortF && c >= 10000 ? (Loc.En ? KNum.Short(c) : (c / 10000f).ToString("0.#") + "만") : c.ToString();
            float need = 0; for (int i = 0; i < counts.Length; i++) if (counts[i] > 0) need += 34 + label.CalcSize(new GUIContent(counts[i].ToString())).x;
            bool shortC = need > L.width - 40;
            // 넘치면 칸 사이를 좁힌다 (여섯 종을 다 부숴도 판 안에)
            float body = 0; int nShown = 0;
            for (int i = 0; i < counts.Length; i++) if (counts[i] > 0) { body += 26 + label.CalcSize(new GUIContent(CntTxt(counts[i], shortC))).x; nShown++; }
            float gapX = nShown > 1 ? Mathf.Clamp((L.width - 54 - body) / (nShown - 1), 2, 14) : 14;
            for (int i = 0; i < counts.Length && nShown > 1; i++)   // 한 종류뿐이면 「부순 것」 숫자와 같은 줄이라 안 그린다
            {
                if (counts[i] <= 0) continue;
                string ct = CntTxt(Mathf.RoundToInt(counts[i] * tally), shortC);
                float tw = label.CalcSize(new GUIContent(CntTxt(counts[i], shortC))).x;
                var jt = ResJunkTex(kinds[i]);
                if (jt != null) GUI.DrawTexture(new Rect(ix - 2, y - 1, 26, 26), jt, ScaleMode.ScaleToFit);   // 실제 잔해 그림 (64칸 그림 · 둘레 여백 포함)
                else { GUI.color = SweepGame.JunkColor(kinds[i]); GUI.DrawTexture(new Rect(ix, y + 4, 16, 16), kinds[i] == SweepSim.Chip || kinds[i] == SweepSim.Rocket ? white : texDisc); GUI.color = Color.white; }
                Lbl(new Rect(ix + 26, y + 2, tw + 4, 20), ct, label);
                ix += 26 + tw + gapX;
            }
            if (need > 0 && nShown > 1) y += 32;   // 부순 것이 없으면 빈 아이콘 줄 자리를 남기지 않는다
            Line2(Loc.T("최대 연쇄"), R.chainBest + (R.chainBest > prevBestChain && R.chainBest >= 10 ? Loc.T(" <color=#ff8a7a>새 기록!</color>") : ""));
            y += 6;
            GUI.color = new Color(0.16f, 0.2f, 0.27f); GUI.DrawTexture(new Rect(L.x + 18, y, L.width - 36, 1.5f), white); GUI.color = Color.white;
            y += 12;
            var totalPos = new Vector2(L.xMax - 60, y + 14);
            Lbl(new Rect(L.x + 18, y, L.width - 36, 32), Loc.T("<size=24>이번 판 벌이</size>"), label);   // 「이번 판 벌이」 — 합계가 무엇을 더한 값인지 헷갈리지 않게 (사장님 결정 6A 10-26)
            float gk = Mathf.Clamp01((t - 0.1f) / 0.6f); gk = 1 - (1 - gk) * (1 - gk);   // 벌이 숫자만 빨리 — 「+0」 이 결과처럼 남지 않게 · 돈 칸은 판 중에 이미 더해진 지금 돈 그대로 (거꾸로 줄지 않게 · 검토 a10 11-22)
            if (gk > 0) Lbl(new Rect(L.x + 18, y - 2, L.width - 36, 38), "<size=26><color=#6fcf97>+" + KNum.Fmt(gained * gk) + "</color></size>", cost);
            float ly2 = y + 42;   // 합계 아래 줄 — 빚 상환
            // 빚 상환 줄은 합계 아래 — 돈 이야기라 (오른쪽이면 아래 판에 가린다)
            if (R.cut >= 1) Lbl(new Rect(L.x + 18, ly2, L.width - 36, 22), Loc.T("<size=14>자동 상환</size>"), label);
            if (R.cut >= 1) Lbl(new Rect(L.x + 18, ly2, L.width - 36, 22), "<size=14><color=#ee7766>-" + KNum.Fmt(R.cut) + "</color></size>", cost);
            if (SweepSim.VoyageStart && !sim.M.endless)
            {   // 🧭 이번 항해 · 지구부터 도달 행성까지 아이콘 (딱 보면 어디까지 갔는지)
                float vy = L.yMax - 62; int reach = Mathf.Clamp(R.reachRank, 0, SweepSim.OrbitOrder.Length - 1);
                GUI.color = new Color(0.16f, 0.2f, 0.27f); GUI.DrawTexture(new Rect(L.x + 18, vy - 10, L.width - 36, 1.5f), white); GUI.color = Color.white;
                for (int k = 0; k <= reach; k++) { var ic = PlanetArt.Icon(SweepSim.OrbitOrder[k]); GUI.DrawTextureWithTexCoords(new Rect(L.x + 18 + k * 26, vy + 4, 22, 22), ic.texture, SprUV(ic)); }
                Lbl(new Rect(L.x + 18, vy + 2, L.width - 36, 26), "<size=15>" + (Loc.En ? "Reached · " : "도달 · ") + "<color=#8fd3ff>" + SweepSim.Orbits[SweepSim.OrbitOrder[reach]].name + "</color></size>", cost);
            }

            // 합계 → 돈 칸으로 날아가는 「+」
            if (tally < 1)
            {
                flyT -= UiDt;
                if (flyT <= 0 && gained > 0) { flyT = 0.1f; flyers.Add(new Flyer { a = ToBase(totalPos) + new Vector2(Random.Range(-20f, 20f), 0), b = new Vector2(money.x + 40, money.center.y), txt = "+" + KNum.Fmt(System.Math.Max(1, System.Math.Round(gained / 30))) }); OrbitSfx.Play("coin", 0.25f, 0.04f, 0.15f); }
            }
            GUI.matrix = mBase;
            for (int i = flyers.Count - 1; i >= 0; i--)
            {
                var f = flyers[i]; f.t += UiDt * 1.6f;
                if (f.t >= 1) { flyers.RemoveAt(i); game.creditPulse = 1; continue; }
                float e = f.t * f.t * (3 - 2 * f.t);
                var p = Vector2.Lerp(f.a, f.b, e) + new Vector2(0, -Mathf.Sin(e * Mathf.PI) * 60);
                pop.fontSize = 13; pop.normal.textColor = new Color(1f, 0.93f, 0.7f, 0.85f * (1 - f.t * 0.7f));
                Lbl(new Rect(p.x - 80, p.y - 10, 160, 20), f.txt, pop);   // 큰 금액도 들어가는 폭
            }
            GUI.matrix = mBig;

            // 오른쪽 — 🎁 얻은 것 (판 드롭 · 관문 보상 · 주포 보급 · 인양 부품 · 할부 완납 장비 · 카드 뒤집기 없이 칸으로 · 11-23) · 아래 한 줄 = 무기별 피해 (접힘 · 누르면 펼침)
            var RT = new Rect(cx + 10, 132, 410, 282);
            Panel2(RT, dmgOpen ? Loc.T("이번 판 피해 · 출처별") : Loc.T("얻은 것"));
            if (dmgOpen) DmgChart(new Rect(RT.x, RT.y, RT.width, RT.height - 46), R, tally);
            else GotRow(new Rect(RT.x + 14, RT.y + 40, RT.width - 28, RT.height - 94));
            DmgFold(new Rect(RT.x + 14, RT.yMax - 40, RT.width - 28, 28), R);
            // 아래 단추 둘 — [청구서] [다음]
            float w = 250, gap = 16, x0 = cx - (w * 3 + gap * 2) / 2, yb = 420;
            BillButton(new Rect(x0 + (w + gap) / 2, yb, w, 66));                // 가운데 청구서 단추
            var nextR = new Rect(x0 + (w + gap) * 1.5f, yb, w, 66);
            float np = reduceMotion ? 1 : 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3.2f); Frame(new Rect(nextR.x - 3, nextR.y - 3, nextR.width + 6, nextR.height + 6), new Color(1f, 0.85f, 0.45f, np), 2);
            if (Bt(nextR, Fit(Loc.En ? "Upgrade skills ▸" : "스킬 강화 ▸", 20, w - 20, bigBtn, 13), bigBtn)) ResultNext();   // 🧭 다음으로 (사장님 「정산에서 정비소 말고 다음으로」 11-08)
            GUI.matrix = resM;
        }

        // ── 🎁 얻은 것 칸 — 한 칸 크기 일정 · 등급색 1px 테 + 꺾쇠 · 이름은 마우스 오버 (SweepHudGearTile.GItemCell 그대로)
        const float GotCell = 72, GotGap = 12, GotName = 18;   // 칸 아래 이름 한 줄 (11-23 판독 「칸이 작고 무엇인지 아이콘만」)
        readonly Dictionary<int, float> gotSeenAt = new Dictionary<int, float>();   // 칸이 처음 보인 시각 (차례로 떠오르게)
        bool dmgOpen;                                                              // 피해 도넛 펼침 (결산을 새로 열면 접힘)
        void GotRow(Rect a)
        {
            var got = sim.RunGot;
            if (got.Count == 0) { Lbl(new Rect(a.x, a.center.y - 10, a.width, 20), "<size=13><color=#5f6878>" + Loc.T("없음") + "</color></size>", center); return; }
            SkStyles(); gTipIt = null;
            int per = Mathf.Max(1, Mathf.FloorToInt((a.width + GotGap) / (GotCell + GotGap))), rows = (got.Count + per - 1) / per;
            float top = a.y + 6;   // 위로 붙인다 (가운데면 판 안에 떠 보였다)
            for (int i = 0; i < got.Count; i++)
            {
                int n = Mathf.Min(per, got.Count - i / per * per);                  // 이 줄의 칸 수 (줄마다 가운데 맞춤)
                float rx = a.center.x - (n * GotCell + (n - 1) * GotGap) / 2 + (i % per) * (GotCell + GotGap);
                var r = new Rect(rx, top + i / per * (GotCell + GotName + GotGap), GotCell, GotCell);
                if (!gotSeenAt.TryGetValue(got[i].id, out float seen)) { seen = Mathf.Max(Time.time, resultAt + 0.5f + i * 0.1f); gotSeenAt[got[i].id] = seen; }
                float ak = reduceMotion ? 1 : Mathf.Clamp01((Time.time - seen) / 0.25f); if (ak <= 0) continue;
                GItemCell(r, got[i], false, false, false, true, ak);
                GUI.color = new Color(1, 1, 1, ak); Lbl(new Rect(r.x - GotGap / 2, r.yMax + 2, GotCell + GotGap, GotName), "<size=11><color=#9aa4b4>" + SkEllip(SweepSim.GearName(got[i].kind), 11, GotCell + GotGap - 2, false) + "</color></size>", center); GUI.color = Color.white;
                if (ak >= 1 && r.Contains(Mp)) { gTipIt = got[i]; gTipR = r; }
            }
            GTipDraw();
        }
        /// <summary>접힌 피해 줄 — 이름 · 총 피해 · ▼ · 누르면 도넛이 펼쳐진다 (다시 누르면 접힘)</summary>
        void DmgFold(Rect r, SweepRun R)
        {
            double tot = 0; for (int i = 0; i < SweepSim.DmgCatN; i++) tot += R.dmgBy[i];
            bool hov = r.Contains(Mp);
            GUI.color = new Color(0.07f, 0.09f, 0.13f, hov ? 1f : 0.7f); GUI.DrawTexture(r, white); GUI.color = Color.white;
            Frame(r, hov ? new Color(0.5f, 0.56f, 0.64f) : new Color(0.16f, 0.2f, 0.27f), 1);
            Lbl(new Rect(r.x + 10, r.y + 4, r.width - 20, 20), "<size=13><color=#8a93a3>" + Loc.T("이번 판 피해") + "</color></size>", label);
            Lbl(new Rect(r.x + 10, r.y + 4, r.width - 20, 20), "<size=13><color=#c8d0dc>" + (tot > 0 ? KNum.ShortDec(tot) + "  " : "") + (dmgOpen ? "▲" : "▼") + "</color></size>", cost);
            if (Bt(r, GUIContent.none, GUIStyle.none)) { dmgOpen = !dmgOpen; OrbitSfx.Play("tick", 0.5f); }
        }

        /// <summary>빨간 청구서 버튼 — 금액 · 기한. 돈이 되면 누르는 즉시 납부</summary>
        void BillButton(Rect r)
        {
            var S = sim.S;
            if (paidT > 0 && paidBill > 0)
            {
                GUI.color = new Color(0.1f, 0.3f, 0.18f); GUI.DrawTexture(r, white); GUI.color = Color.white; Frame(r, SweepGame.Green, 2);
                Lbl(new Rect(r.x, r.y + 8, r.width, 26), Loc.T("<size=20><color=#6fcf97>납부 완료!</color></size>"), center);
                Lbl(new Rect(r.x + 6, r.y + 36, r.width - 12, 22), "<size=11>" + SweepSim.Bills[paidBill - 1].perk + "</size>", center);
                return;
            }
            if (sim.M.endless)
            {   // 무한 궤도엔 빚도 청구서도 없다 — 층 표시만
                GUI.color = new Color(0.16f, 0.12f, 0.3f); GUI.DrawTexture(r, white); GUI.color = Color.white; Frame(r, new Color(0.62f, 0.5f, 1f), 2);
                Lbl(new Rect(r.x, r.y + 6, r.width, 30), Fit("<color=#d8ccff>" + Loc.T("무한 궤도") + " " + sim.M.depth + Loc.T("층") + "</color>", 22, r.width - 24, center, 14), center);   // 영어 「Endless Orbit 1235F」도 단추 테 안에
                Lbl(new Rect(r.x, r.y + 38, r.width, 22), "<size=13>" + (S.endFail ? "<color=#ffb3a8>" + Loc.T("유지비 미납 · 무한 궤도 끝") + "</color>" : Fit(sim.EndFeeName + " " + KNum.Fmt(sim.EndBillAmount) + " · " + S.endDue + Loc.T("판 뒤 자동 납부"), 13, r.width - 16, center, 9)) + "</size>", center);   // ∞ 판 뒤 자동 납부
                return;
            }
            if (sim.M.cleanReady || S.bill >= SweepSim.Bills.Length)
            {
                GUI.color = new Color(0.1f, 0.3f, 0.18f); GUI.DrawTexture(r, white); GUI.color = Color.white;
                if (sim.M.cleanReady) { Lbl(r, Loc.T("<size=20><color=#6fcf97>빚 청산</color></size>"), center); return; }
                // 청구서는 끝 — 남은 빚을 갚아야 청산 출동
                Lbl(new Rect(r.x, r.y + 6, r.width, 30), Loc.T("<size=22><color=#ffdf95>빚 ") + KNum.Fmt(S.debt) + "</color></size>", center);
                Lbl(new Rect(r.x, r.y + 38, r.width, 22), "<size=13>" + (S.cash > 0 ? Loc.T("눌러서 갚기 · 다 갚으면 청산 출동") : Loc.T("다 갚으면 청산 출동")) + "</size>", center);
                if (Bt(r, GUIContent.none, GUIStyle.none)) Repay();
                return;
            }
            bool can = S.cash >= sim.BillAmount;
            float pulse = can ? 0.5f + 0.5f * Mathf.Sin(Time.time * 5) : 0;
            GUI.color = can ? Color.Lerp(new Color(0.36f, 0.26f, 0.07f), new Color(0.5f, 0.37f, 0.11f), pulse) : new Color(0.15f, 0.11f, 0.04f);
            GUI.DrawTexture(r, white);
            float fill = Mathf.Clamp01((float)(S.cash / System.Math.Max(1, sim.BillAmount)));   // 모은 돈만큼 단추가 차오른다
            if (!can && fill > 0) { GUI.color = new Color(0.4f, 0.3f, 0.1f); GUI.DrawTexture(new Rect(r.x, r.y, r.width * fill, r.height), white); }
            if (!can) { GUI.color = new Color(0.38f, 0.29f, 0.12f); for (float tx = r.x + r.width / 10; tx < r.xMax - 1; tx += r.width / 10) GUI.DrawTexture(new Rect(tx, r.yMax - 4, 1, 4), white); }
            GUI.color = Color.white;
            Frame(r, can ? Color.Lerp(SweepGame.Amber, Color.white, pulse * 0.5f) : new Color(0.45f, 0.36f, 0.18f), 2);
            Lbl(new Rect(r.x, r.y + 4, r.width, 34), "<size=24><color=#ffdf95><size=15>" + Loc.T("할부 ") + "</size>" + KNum.Fmt(sim.BillAmount) + "</color></size>", center);   // 금액이 무엇인지 앞에 붙인다
            string sub = can ? Loc.T("눌러서 갚기") : string.Format(Loc.T("할부의 {0}% 보유"), Mathf.FloorToInt(fill * 100));
            Lbl(new Rect(r.x, r.y + 38, r.width, 22), Fit(sub, 13, r.width - 12, center, 9), center);   // 대출 금액이 길어도 홀로그램 안에
            if (Bt(r, GUIContent.none, GUIStyle.none)) { if (can) sim.PayBill(); else BillOpenWin(); }
        }

        /// <summary>결산 다음 — 바로 스킬 강화 화면으로</summary>
        void ResultNext() { GoFlow(3); }



    }
}
