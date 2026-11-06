using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🧾 결산 화면 (09-28 나눔)
    public partial class SweepHud
    {
        // ───────────────────────────────── ① 결산 · ② 청구서 · ③ 정비소 아래 줄


        // ── 결산 화면 — Bills Must Be Paid 결산 틀 (사장님이 보여 주신 화면): 제목 · 왼쪽 성적과 합계 · 오른쪽 부순 것 · 다음 해금 · 아래 버튼 셋
        float resultTally = 1f;
        float resultAt, flyT; double gained;   // 10-31 돈 칸이 판 끝 값을 들고 있어 결산에서 청구서를 내도 안 줄었다 → 지금 돈을 읽는다
        class Flyer { public Vector2 a, b; public float t; public string txt; }
        readonly List<Flyer> flyers = new List<Flyer>();

        GUIStyle moneyR;
        GUIStyle MoneyStyle() { if (moneyR == null) moneyR = new GUIStyle(big) { alignment = TextAnchor.MiddleCenter }; moneyR.fontSize = 22; return moneyR; }

        void Panel2(Rect r, string head2)
        {
            GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.92f); GUI.DrawTexture(r, white); GUI.color = Color.white;
            Frame(r, new Color(0.16f, 0.2f, 0.27f), 1.5f);
            if (head2 != null) Lbl(new Rect(r.x + 14, r.y + 10, r.width - 28, 18), head2, head);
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

        /// <summary>📈 10-17 사장님 「결산 빈 곳에 주식을 좀 더 자세히」 — 가장 많이 움직인 종목 줄 + 이번 판 속보 (칸이 남는 만큼)</summary>
        void StockDetail(Rect L, ref float ly, int maxRows, float keep)
        {
            var st = sim.Mk.M.st; float bottom = L.yMax - 8 - keep;   // keep = 아래 「빚 상환으로 떼인 것」 줄 자리
            var mv = new List<int>(); for (int i = 0; i < runStockSh.Length; i++) if (runStockSh[i] > 0 && runStockPx[i] > 0) mv.Add(i);
            mv.Sort((a, b) => System.Math.Abs(runStockSh[b] * (st[b].price - runStockPx[b])).CompareTo(System.Math.Abs(runStockSh[a] * (st[a].price - runStockPx[a]))));
            MarketNews nw = null; foreach (var n in sim.Mk.M.news) if (n.t >= runMkClock) nw = n;
            int rows = Mathf.Min(maxRows, mv.Count, Mathf.FloorToInt((bottom - ly) / 18));   // 종목 줄이 먼저 · 속보는 남으면
            for (int r = 0; r < rows; r++)
            {
                int i = mv[r]; double p = runStockPx[i], d = runStockSh[i] * (st[i].price - p), pc = (st[i].price / p - 1) * 100;
                string hx = d >= 0 ? "#ff5c5c" : "#5494ff", ar = d >= 0 ? "▲" : "▼";
                string right = "<size=13><color=" + hx + ">" + (pc >= 0 ? "+" : "") + pc.ToString("0.0") + "%</color>  <color=#8a93a3>" + (d >= 0 ? "+" : "") + KNum.Fmt(d) + "</color></size>";
                float rw = cost.CalcSize(new GUIContent(right)).x;
                Lbl(new Rect(L.x + 26, ly - 2, L.width - 52 - rw, 21), Fit("<color=" + hx + ">" + ar + "</color> <color=#c8d0dc>" + Market.Defs[i].name + "</color>", 13, L.width - 56 - rw, label, 9), label);
                Lbl(new Rect(L.x + 26, ly - 2, L.width - 44, 21), right, cost);   // 줄 간격 18 · 글자 칸 21 (13 크기 줄 높이)
                ly += 18;
            }
            if (nw != null && ly + 18 <= bottom)
            {
                Lbl(new Rect(L.x + 26, ly - 1, L.width - 44, 21), Fit(Loc.T("<color=#ffc65a>속보</color>") + " <color=#8a93a3>" + Loc.TC(nw.head) + "</color>", 12, L.width - 44, label, 8), label);
                ly += 20;
            }
        }

        void FlowResult()
        {
            var S = sim.S; var R = last;
            GUI.color = new Color(0, 0, 0, 0.72f); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); GUI.color = Color.white;
            if (certOpen) resultAt = Time.time;   // 🛰 증서를 받는 동안엔 결산 숫자가 기다린다
            float t = Time.time - resultAt, tally = Mathf.Clamp01((t - 0.35f) / 1.3f); resultTally = tally;
            float cx = vw / 2;

            // 돈 칸 — 오른쪽 위. 합계가 여기로 날아와 더해진다
            var money = new Rect(vw - 300, 14, 210, 44);                        // 오른쪽 끝은 소리 버튼 자리
            if (sim.Mk == null) { GUI.color = new Color(0.14f, 0.12f, 0.08f, 0.95f); GUI.DrawTexture(money, white); GUI.color = Color.white; Frame(money, SweepGame.Amber * new Color(1, 1, 1, 0.6f), 1.5f); }   // ♻ 11-05 고철은 이 자리의 고철 판으로
            big.fontSize = 22;   // 도트 글꼴 11의 배수 (정돈 5)
            {   // 10-08 시안 1: 무엇의 숫자인지 · 10-09 다듬기: 「-5113억 4567만」처럼 길면 칸을 넘었다 — 숫자만 칸에 맞춰 줄인다
                // ♻ 11-05 사장님 「출동 끝나면 돈이 -로」 — gained 는 이제 고철 개수인데 돈에서 빼며 올라가 「돈 0 − 고철 259」가 보였다 → 이번 행성 고철 보유가 올라간다
                int sro = sim.Mk != null ? sim.S.orbit : -1;
                string ml = sro >= 0 ? "<size=13><color=#8a93a3>" + Market.Defs[sro].name + "</color></size>  " : Loc.T("<size=13><color=#8a93a3>돈</color></size>  ");
                double mv = sro >= 0 ? sim.Mk.M.st[sro].shares - RunGain(sro) * (1 - tally) : sim.S.cash - gained * (1 - tally);   // 11-05 이전 행성 고철이 섞여 떨어져 — 이 행성 몫만
                float mlw = MoneyStyle().CalcSize(new GUIContent(ml)).x;
                if (sim.Mk == null) Lbl(new Rect(money.x + 12, money.y + 6, money.width - 24, 34), ml + Fit("<color=#ffdf95>" + KNum.Fmt(System.Math.Max(0, mv)) + "</color>", 22, money.width - 28 - mlw, MoneyStyle(), 12), MoneyStyle());
            }
            big.fontSize = 20;

            // 제목 — 10-09 사장님 「크게」 (시안 B https://claude.ai/artifact/YbzsgzcUyMKJeRJ4jQbgK3): 제목은 조금 작게 위로, 아래 판 · 단추는 통째로 1.2배
            title.fontSize = 34;
            Lbl(new Rect(cx - 300, 46, 600, 46), Loc.T("연료 바닥!"), title);
            float rk = Mathf.Min(1.2f, (vw - 24) / 840f);                  // 판 폭 840 이 화면을 넘지 않게 (4:3 창)
            var mBase = GUI.matrix;
            var mBig = mBase * Matrix4x4.TRS(new Vector3(cx, 104, 0), Quaternion.identity, new Vector3(rk, rk, 1)) * Matrix4x4.TRS(new Vector3(-cx, -140, 0), Quaternion.identity, Vector3.one);
            Vector2 ToBase(Vector2 q) => new Vector2(cx + (q.x - cx) * rk, 104 + (q.y - 140) * rk);
            GUI.matrix = mBig;

            // 왼쪽 — 이번 출동: 부순 것 종류별 · 합계
            var L = new Rect(cx - 420, 132, 410, 282);                          // 🛰 관문 보상 띠 · 📈 종목별 줄 (아래 단추는 420)   // 🛰 관문 보상 띠가 들어가면 조금 길게 (아래 단추는 420)
            Panel2(L, null);
            float y = L.y + 14;
            void Line2(string k, string v) { Lbl(new Rect(L.x + 18, y, L.width - 36, 26), "<size=18>" + k + "</size>", label); Lbl(new Rect(L.x + 18, y, L.width - 36, 26), "<size=18>" + v + "</size>", cost); y += 34; }
            Line2(Loc.T("부순 것"), Mathf.RoundToInt(R.broke * tally).ToString());
            // 종류별 아이콘 줄
            int[] counts = { R.cChip, R.cSat, R.cFuel, R.cVault, R.cTank, R.cBig };
            int[] kinds = { SweepSim.Chip, SweepSim.Sat, SweepSim.Rocket, SweepSim.Vault, SweepSim.Tank, SweepSim.Big };
            float ix = L.x + 22;
            // 칸 폭을 글자에 맞춘다 — 다섯 자리면 70px 고정 칸을 넘었다 (09-24 사장님 사진 2)
            string CntTxt(int c, bool shortF) => shortF && c >= 10000 ? (Loc.En ? KNum.Short(c) : (c / 10000f).ToString("0.#") + "만") : c.ToString();
            float need = 0; for (int i = 0; i < counts.Length; i++) if (counts[i] > 0) need += 34 + label.CalcSize(new GUIContent(counts[i].ToString())).x;
            bool shortC = need > L.width - 40;
            // 10-09 다듬기: 여섯 종을 다 부수면 줄여 써도 마지막 숫자가 판 밖으로 나갔다 — 넘치면 칸 사이를 좁힌다
            float body = 0; int nShown = 0;
            for (int i = 0; i < counts.Length; i++) if (counts[i] > 0) { body += 26 + label.CalcSize(new GUIContent(CntTxt(counts[i], shortC))).x; nShown++; }
            float gapX = nShown > 1 ? Mathf.Clamp((L.width - 54 - body) / (nShown - 1), 2, 14) : 14;
            for (int i = 0; i < counts.Length && nShown > 1; i++)   // 10-20 한 종류뿐이면 「부순 것」 숫자와 같은 줄이라 안 그린다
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
            if (need > 0 && nShown > 1) y += 32;   // 10-09 다듬기 P2: 부순 것이 없으면 빈 아이콘 줄 자리를 남기지 않는다
            Line2(Loc.T("최대 연쇄"), R.chainBest + (R.chainBest > prevBestChain && R.chainBest >= 10 ? Loc.T(" <color=#ff8a7a>새 기록!</color>") : ""));
            y += 6;
            GUI.color = new Color(0.16f, 0.2f, 0.27f); GUI.DrawTexture(new Rect(L.x + 18, y, L.width - 36, 1.5f), white); GUI.color = Color.white;
            y += 12;
            var totalPos = new Vector2(L.xMax - 60, y + 14);
            Lbl(new Rect(L.x + 18, y, L.width - 36, 32), Loc.T("<size=24>모은 고철</size>"), label);   // 10-26 사장님 결정 6A — 「합계」가 아래 주식까지 더한 값인지 헷갈렸다
            string gtx = "<size=26><color=#ffc9a8>+" + KNum.Fmt(gained * tally) + "</color></size>";
            Lbl(new Rect(L.x + 18, y - 2, L.width - 36, 38), gtx, cost);
            if (sim.Mk != null)
            {   // ♻ 11-05 사장님 「지금 팔면 얼마인지 노출할 필요가 있나?」 — 줄을 빼고 어느 행성 고철인지만 숫자 앞 아이콘으로
                var ic = ScrapIcon(Mathf.Clamp(sim.S.orbit, 0, sim.Mk.M.st.Count - 1));
                int gainKinds = 0; for (int gi = 0; gi < sim.Mk.M.st.Count; gi++) if (RunGain(gi) >= 1) gainKinds++;   // 여러 고철이면 아이콘 하나로 말하지 않는다 (오른쪽 판에 나뉘어 나온다)
                if (ic != null && gainKinds <= 1) { float gw = cost.CalcSize(new GUIContent(gtx)).x; GUI.DrawTexture(new Rect(L.xMax - 18 - gw - 34, y + 2, 28, 28), ic); }
            }
            float ly2 = y + 42;   // 합계 아래 줄 — 빚 상환
            if (sim.Mk != null)
            {   // ♻ 11-05 이전 행성 고철이 섞여 떨어진다 — 종류별로 얼마나 벌었나
                int gainN = 0; foreach (int gi in SweepSim.OrbitOrder) if (RunGain(gi) >= 1) gainN++;
                if (gainN >= 2)
                {
                    float gx = L.xMax - 18;
                    for (int oi = SweepSim.OrbitOrder.Length - 1; oi >= 0; oi--)
                    {
                        int gi = SweepSim.OrbitOrder[oi]; if (RunGain(gi) < 1) continue;
                        string gs0 = "<size=14><color=#" + ColorUtility.ToHtmlStringRGB(ScrapCol[gi]) + ">+" + KNum.Short(RunGain(gi) * tally) + "</color></size>";
                        float gw0 = label.CalcSize(new GUIContent(gs0)).x + 2; if (gx - gw0 - 22 < L.x + 18) break; gx -= gw0;   // 판 밖으로 넘치면 멈춘다 (오른쪽 위 판에 다 있다)
                        Lbl(new Rect(gx, ly2, gw0 + 2, 22), gs0, label);
                        var gic = ScrapIcon(gi); gx -= 22; if (gic != null) GUI.DrawTexture(new Rect(gx, ly2 + 1, 20, 20), gic);
                        gx -= 10;
                    }
                    ly2 += 26;
                }
            }
            if (false)
            {   // 📈 내 주식 이번 판 — 출발 때 들고 있던 주식이 얼마나 움직였나 (09-24 사장님 4번)
                double v0 = 0, v1 = 0; for (int i = 0; i < runStockSh.Length; i++) { v0 += runStockSh[i] * runStockPx[i]; v1 += runStockSh[i] * sim.Mk.M.st[i].price; }
                if (v0 > 0)
                {
                    double d = v1 - v0; string hx = d >= 0 ? "#ff5c5c" : "#5494ff";
                    Lbl(new Rect(L.x + 18, y + 42, L.width - 36, 24), Loc.T("<size=16>내 고철 이번 판</size>"), label);
                    Lbl(new Rect(L.x + 18, y + 42, L.width - 36, 24), "<size=16><color=" + hx + ">" + (d >= 0 ? "+" : "") + KNum.Fmt(d) + "  (" + (P1(d / v0) >= 0 ? "+" : "") + P1(d / v0).ToString("0.0") + "%)</color></size>", cost);
                    ly2 += 28;
                    StockDetail(L, ref ly2, 3, (R.cut >= 1 ? 24 : 0) + (R.gateStock >= 0 && R.gateStock < Market.Defs.Length ? 46 : 0));   // 10-18 루프 Q2 — 관문 띠 · 빚 상환 줄 자리를 먼저 남기고 남는 칸에만
                }
                else if (sim.StockOpen) { Lbl(new Rect(L.x + 18, ly2, L.width - 36, 20), Loc.T("<size=13><color=#5f6878>고철 없음 · 조종실에서 구매</color></size>"), label); ly2 += 24; }
            }
            // 10-09 다듬기: 빚 상환 줄은 오른쪽 피해 판 밑에 걸려 아래 판에 가려졌다 — 돈 이야기라 합계 아래로
            if (R.gateStock >= 0 && R.gateStock < Market.Defs.Length)
            {   // 🛰 10-10 관문 보상 — 열쇠 · 공로주 (사장님 「받은 줄도 모르겠다」) · 금색 띠로 눈에 띄게
                var gb = new Rect(L.x + 12, ly2 - 2, L.width - 24, 42);
                float gp = 0.5f + 0.5f * Mathf.Sin(Time.time * 4);
                GUI.color = new Color(0.32f, 0.24f, 0.06f, 0.9f); GUI.DrawTexture(gb, white); GUI.color = Color.white;
                Frame(gb, Color.Lerp(SweepGame.Amber, Color.white, gp * 0.3f), 2);
                Lbl(new Rect(gb.x + 10, gb.y + 1, gb.width - 20, 20), Loc.T("<size=14><b><color=#ffdf95>🛰 관문 보상</color></b></size>"), label);
                Lbl(new Rect(gb.x + 10, gb.y + 1, gb.width - 20, 20), Loc.T("<size=13><color=#d8ccff>코어 +1</color></size>"), cost);
                string gs = "<color=#ffffff>" + Market.Defs[R.gateStock].name + " " + KNum.Short(R.gateShares) + Loc.T("개").Trim() + "</color> " + Loc.T("<color=#ffdf95>지급</color>") + "  <color=#9ff0bf>" + Loc.T("평가 ") + KNum.Fmt(R.gateAmt) + "</color>";   // 11-04 「지구 고철 고철 지급」 겹침   // 10-18 사장님 「~주라고 하니 이해 안 됨」 — 주 수 대신 「○○ 주식 지급!」 · 값
                Lbl(new Rect(gb.x + 10, gb.y + 20, gb.width - 20, 20), Fit(gs, 13, gb.width - 20, label, 9), label);
                ly2 += 46;
            }
            if (R.cut >= 1) Lbl(new Rect(L.x + 18, ly2, L.width - 36, 22), Loc.T("<size=14>자동 상환</size>"), label);
            if (R.cut >= 1) Lbl(new Rect(L.x + 18, ly2, L.width - 36, 22), "<size=14><color=#ee7766>-" + KNum.Fmt(R.cut) + "</color></size>", cost);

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
                Lbl(new Rect(p.x - 80, p.y - 10, 160, 20), f.txt, pop);   // 10-09: 큰 금액 「+499억 6666만」이 80 칸을 넘었다
            }
            GUI.matrix = mBig;

            // 오른쪽 위 — 📊 무기별 피해 원그래프 (09-27 사장님 「출동 결과에서 어떤 무기들이 데미지 넣었는지 원그래프 · 블랙홀 기타 다 포함 · 잔잔바리는 기타로」)
            // 연체가 이어져 사실상 못 갚는 벽 — 아래에 파산 안내 (설계상 첫 파산 자리. 구석 단추만으로는 모른다)
            bool stuck = sim.CanBankrupt && S.overdue && S.cash + sim.LoanCap < sim.BillAmount;   // 대출 한도로도 모자라다
            var RT = new Rect(cx + 10, 132, 410, stuck ? 120 : 282);           // 10-17 사장님 「다음 청구서 판 필요?」 → 빼고 피해 판을 아래까지
            double dmgTot = 0; for (int di = 0; di < SweepSim.DmgCatN; di++) dmgTot += R.dmgBy[di];
            if (!stuck && ShowdownPanel(RT, R)) { }   // 🎰 11-06 결산 쇼다운 — 걸 수 있으면 피해 그래프 자리에
            else if (dmgTot > 0 || stuck) { Panel2(RT, Loc.T("이번 판 피해 · 출처별")); DmgChart(RT, R, tally); }   // 🧭 11-05 GPT 3차 — 피해가 없으면 빈 판을 안 그린다
            var RB = new Rect(cx + 10, 270, 410, 120);
            if (stuck)
            {
                Panel2(RB, Loc.T("<color=#ff9b8f>대출 한도로도 납부 불가</color>"));
                Lbl(new Rect(RB.x + 16, RB.y + 30, RB.width - 32, 20), Loc.T("<size=13>파산하면 빚이 사라지고 <color=#ffdf95>신용 +") + S.creditPending * SweepSim.CreditK + "</color></size>", label);
                Lbl(new Rect(RB.x + 16, RB.y + 50, RB.width - 32, 20), Fit(Loc.T("격납고에서 신용으로 새 배 · 영구 강화 구매"), 13, RB.width - 32, label, 9), label);   // 10-10 영어가 길었다
                var bb = new Rect(RB.x + 16, RB.y + 76, RB.width - 32, 34);
                if (Bt(bb, bankruptArmed ? Loc.T("<color=#ffb3a8>정말? 한 번 더 누르면 파산</color>") : Loc.T("<color=#ffb3a8>파산하고 새 회사로 ▸</color>"), btn))
                {
                    if (bankruptArmed) { sim.Bankrupt(); scGrid = null; scDone = false; bankruptArmed = false; flow = 2; } else bankruptArmed = true;
                }
            }

            // 아래 버튼 셋 — [정비소로] [청구서] [계속]
            float w = 250, gap = 16, x0 = cx - (w * 3 + gap * 2) / 2, yb = 420;
            if (Bt(new Rect(x0, yb, w, 66), Loc.T("정비소로"), bigBtn)) GoFlow(3);   // 11-05 사장님 「왜 비활성 같은 색이야」 — 흐리게 한 것 되돌림 (조종실로 쪽 호박색 테만 강조)   // 🧭 11-05 GPT 2차 「아래 셋이 다 같은 단추」 — 정비소는 한 단계 더 흐리게   // 11-01 다음 행동(조종실 · Space)을 가장 세게
            BillButton(new Rect(x0 + w + gap, yb, w, 66));
            { var nr = new Rect(x0 + (w + gap) * 2, yb, w, 66); float np = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f); Frame(new Rect(nr.x - 3, nr.y - 3, nr.width + 6, nr.height + 6), new Color(SweepGame.Amber.r, SweepGame.Amber.g, SweepGame.Amber.b, 0.55f + 0.35f * np), 2); }   // 다음 행동 — 호박색 테가 숨 쉰다
            if (Bt(new Rect(x0 + (w + gap) * 2, yb, w, 66), Loc.T("조종실로 ▸"), bigBtn)) flow = 2;
            Lbl(new Rect(x0 + (w + gap) * 2, yb + 68, w, 16), "<size=10>Space</size>", center);
            GUI.matrix = mBase;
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
            {   // 10-20 무한 궤도엔 빚도 청구서도 없다 — 「빚 0 · 눌러서 갚기 · 다 갚으면 청산 출동」이 떴다
                GUI.color = new Color(0.16f, 0.12f, 0.3f); GUI.DrawTexture(r, white); GUI.color = Color.white; Frame(r, new Color(0.62f, 0.5f, 1f), 2);
                Lbl(new Rect(r.x, r.y + 6, r.width, 30), Fit("<color=#d8ccff>" + Loc.T("무한 궤도") + " " + sim.M.depth + Loc.T("층") + "</color>", 22, r.width - 24, center, 14), center);   // 10-23 영어 「Endless Orbit 1235F」가 단추 양끝 테에 닿았다
                Lbl(new Rect(r.x, r.y + 38, r.width, 22), "<size=13>" + Loc.T("판이 끝나면 한 층 아래로") + "</size>", center);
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
            double need = sim.BillAmount - S.cash;
            bool loanPay = !can && S.overdue && need <= sim.LoanCap;
            float pulse = can ? 0.5f + 0.5f * Mathf.Sin(Time.time * 5) : 0;
            bool hot = S.overdue;   // 10-29 GPT 「빨강이 늘 위험처럼 읽힌다」 — 납부일만 빨강, 평소엔 호박색
            GUI.color = hot ? (can ? Color.Lerp(new Color(0.42f, 0.1f, 0.1f), new Color(0.6f, 0.16f, 0.14f), pulse) : new Color(0.18f, 0.055f, 0.06f))
                            : (can ? Color.Lerp(new Color(0.36f, 0.26f, 0.07f), new Color(0.5f, 0.37f, 0.11f), pulse) : new Color(0.15f, 0.11f, 0.04f));
            GUI.DrawTexture(r, white);
            float fill = Mathf.Clamp01((float)(S.cash / System.Math.Max(1, sim.BillAmount)));   // 10-08 시안 1-2 B: 모은 돈만큼 단추가 차오른다
            if (!can && fill > 0) { GUI.color = hot ? new Color(0.47f, 0.14f, 0.13f) : new Color(0.4f, 0.3f, 0.1f); GUI.DrawTexture(new Rect(r.x, r.y, r.width * fill, r.height), white); }
            if (!can) { GUI.color = hot ? new Color(0.43f, 0.16f, 0.16f) : new Color(0.38f, 0.29f, 0.12f); for (float tx = r.x + r.width / 10; tx < r.xMax - 1; tx += r.width / 10) GUI.DrawTexture(new Rect(tx, r.yMax - 4, 1, 4), white); }
            GUI.color = Color.white;
            Frame(r, can ? Color.Lerp(hot ? SweepGame.Red : SweepGame.Amber, Color.white, pulse * 0.5f) : hot ? new Color(0.5f, 0.2f, 0.18f) : new Color(0.45f, 0.36f, 0.18f), 2);
            Lbl(new Rect(r.x, r.y + 4, r.width, 34), "<size=24><color=#ffdf95><size=15>" + Loc.T("청구 ") + "</size>" + KNum.Fmt(sim.BillAmount) + "</color></size>", center);   // 11-01 GPT 「184 가 뭔지 모르겠다」
            string sub = S.overdue ? Loc.T("<color=#ffb3a8>오늘 납부일</color>") : Loc.RunsLeft(S.billDue);
            if (!can && !loanPay) sub = "<color=#ffcf6e>" + KNum.Short(need) + Loc.T(" 부족") + "</color> · " + sub;   // 🧭 11-05 GPT 「49% 확보」 — 고철 합계 아래라 고철로 내는 줄 안다 · 돈이 얼마 모자란지
            if (can) sub += Loc.T(" · <color=#ffffff>눌러서 갚기</color>");
            else if (loanPay) sub += Loc.T(" · <color=#ffffff>대출 ") + KNum.Fmt(need) + Loc.T(" 받아 갚기</color>");
            Lbl(new Rect(r.x, r.y + 38, r.width, 22), Fit(sub, 13, r.width - 12, center, 9), center);   // 10-18 대출 금액이 길면 홀로그램 왼쪽 밖으로 넘쳤다
            if (loanPay) Lbl(new Rect(r.x, r.yMax + 1, r.width, 20), Fit(Loc.T("빚 +") + KNum.Fmt(need * SweepSim.LoanMult), 11, r.width - 12, center, 8), center);
            if (dueNag > 0) Lbl(new Rect(r.x - 40, r.y - 22, r.width + 80, 18), Loc.T("<color=#ff9b8f><size=12>납부일: 먼저 갚거나 · 대출받거나 · 파산</size></color>"), center);
            if (Bt(r, GUIContent.none, GUIStyle.none)) { if (can) sim.PayBill(); else if (loanPay) RequestLoan(sim.BillAmount - S.cash, true); }
        }

        void FlowBottom()
        {
            float y = 512;
            if (Bt(new Rect(ox + 700, y, 246, 62), Loc.T("조종실로 ▸"), bigBtn)) GoFlow(2);
            Lbl(new Rect(ox + 700, y + 64, 246, 14), "<size=10>Space</size>", center);
        }

    }
}
