using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    /// <summary>
    /// 📈 증권 연출 (09-24 사장님 시안 확정) — 매수 체결 도장 · 수익 동전 · 대박/초대박 · 손절 도장 · 봉마다 줄 번쩍 ·
    /// 속보 종목 불/얼음 테두리 · 속보 앵커 (입 뻐끔). 연출만 — 규칙은 그대로.
    /// </summary>
    public partial class SweepHud
    {
        struct FxCoin { public Vector2 a, b; public float t0; }
        struct FxText { public string txt; public Vector2 p; public float t0; public Color c; public bool stamp, played; }
        readonly List<FxCoin> fxCoins = new List<FxCoin>();
        readonly List<FxText> fxTexts = new List<FxText>();
        readonly Vector2[] stockRowPos = new Vector2[Market.Defs.Length];
        readonly float[] rowFlash = new float[Market.Defs.Length]; readonly bool[] rowFlashUp = new bool[Market.Defs.Length]; readonly int[] rowHist = new int[Market.Defs.Length];
        Vector2 stockCashPos = new Vector2(480, 16);
        float bigAt = -9; bool bigPlayed; string bigTxt, bigSub; readonly Vector4[] rain = new Vector4[40];
        const float CoinFly = 0.45f;

        void Coins(int n, Vector2 a, Vector2 b, float gap = 0.05f)
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < n; i++) fxCoins.Add(new FxCoin { a = a + new Vector2(Random.Range(-18f, 18f), Random.Range(-6f, 6f)), b = b, t0 = now + i * gap });
        }
        void FxSay(string txt, Vector2 p, Color c, bool stamp, float delay = 0) => fxTexts.Add(new FxText { txt = txt, p = p, c = c, stamp = stamp, t0 = Time.unscaledTime + delay });

        public void TradeBuy(int i, float frac, Vector2 from)
        {
            if (sim.R != null && !sim.R.over) return;                     // 🔒 출동 중엔 못 산다
            double before = sim.S.cash;
            sim.StockBuy(i, frac);
            double spent = before - sim.S.cash; if (spent <= 0) return;
            OrbitSfx.Play("buy", 0.5f);
            Coins(8, from, stockRowPos[i]);
            FxSay(Loc.T("체결"), stockRowPos[i] + new Vector2(10, -4), UpCol, true, 8 * 0.05f + CoinFly);
            rowFlash[i] = 0.6f; rowFlashUp[i] = true;
        }
        public void TradeSell(int i, double frac, Vector2 from)
        {
            if (sim.R != null && !sim.R.over) return;                     // 🔒 출동 중엔 못 판다 (09-24)
            var st = sim.Mk.M.st[i];
            double c0 = st.cost, before = sim.S.cash;
            sim.StockSell(i, frac);
            double got = sim.S.cash - before; if (got <= 0) return;
            double sold = c0 - st.cost, pl = got - sold, ratio = sold > 0 ? got / sold - 1 : 0;
            if (pl >= 0)
            {
                OrbitSfx.Play("grab", 0.6f);
                int n = ratio >= 0.3 ? 26 : 12;
                Coins(n, stockRowPos[i], stockCashPos, 0.045f);
                FxSay("+" + KNum.Fmt(pl), stockCashPos + new Vector2(0, 26), UpCol, false, n * 0.045f + CoinFly * 0.6f);
                if (ratio >= 0.3)
                {
                    bigAt = Time.unscaledTime + 0.3f; bigPlayed = false; bigTxt = ratio >= 0.5 ? Loc.T("초대박!") : Loc.T("대박!");
                    bigSub = Market.Defs[i].name + " +" + P1(ratio).ToString("0.0") + "%";
                    for (int k = 0; k < rain.Length; k++) rain[k] = new Vector4(Random.value * vw, -Random.value * 200, 120 + Random.value * 160, Random.value);
                }
            }
            else
            {
                OrbitSfx.PlayPitch("tick", 0.7f, 0.55f);
                FxSay(Loc.T("손절"), stockRowPos[i] + new Vector2(10, -4), DnCol, true);
                FxSay("−" + KNum.Fmt(-pl), stockCashPos + new Vector2(0, 26), DnCol, false, 0.1f);
            }
        }

        /// <summary>봉이 닫힐 때마다 종목 줄이 한 번 번쩍 (오르면 빨강 · 내리면 파랑) — 줄을 그리기 전에 부른다</summary>
        void RowTick()
        {
            var ms = sim.Mk.M.st;
            for (int i = 0; i < ms.Count && i < rowHist.Length; i++)
            {
                int n = ms[i].hist.Count;
                if (rowHist[i] != n) { if (rowHist[i] != 0 && n > 0) { var c = ms[i].hist[n - 1]; rowFlash[i] = 0.45f; rowFlashUp[i] = c.c >= c.o; } rowHist[i] = n; }
                rowFlash[i] = Mathf.Max(0, rowFlash[i] - UiDt * 0.5f);
            }
        }
        /// <summary>종목 줄 바탕 — 봉 번쩍 + 속보 여파가 남아 있으면 불(급등) · 얼음(급락) 테두리</summary>
        void RowFx(int i, Rect row, bool pushFrame = true)   // pushFrame=false: 출동 중 S 창 — 10-26 사장님 결정 7A · 사건은 이름 옆 화살표만 (테두리 셋이 눈을 갈랐다)
        {
            if (i >= rowFlash.Length) return;
            if (rowFlash[i] > 0) { var c = rowFlashUp[i] ? UpCol : DnCol; GUI.color = new Color(c.r, c.g, c.b, rowFlash[i] * 0.5f); GUI.DrawTexture(row, white); GUI.color = Color.white; }
            var st = sim.Mk.M.st[i];
            if (st.pushLeft > 0 && pushFrame)
            {
                float w = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (st.push > 0 ? 14 : 5));
                var c = st.push > 0 ? Color.Lerp(UpCol, new Color(1f, 0.7f, 0.3f), w) : Color.Lerp(DnCol, new Color(0.75f, 0.9f, 1f), w * 0.6f);
                GUI.color = new Color(c.r, c.g, c.b, 0.18f); GUI.DrawTexture(new Rect(row.x - 3, row.y - 3, row.width + 6, row.height + 6), white);
                Frame(new Rect(row.x - 2, row.y - 2, row.width + 4, row.height + 4), c, 1.5f + w);   // 10-21 테가 줄 안쪽이면 아래 분류 글을 덮었다 (4:3 영어 Belt · Mining)
            }
        }

        void StockFxOverlay()
        {
            float now = Time.unscaledTime;
            for (int i = fxCoins.Count - 1; i >= 0; i--)
            {
                var c = fxCoins[i]; float k = (now - c.t0) / CoinFly;
                if (k < 0) continue;
                if (k >= 1) { fxCoins.RemoveAt(i); OrbitSfx.PlayAt("pick", 0.3f, 1f + Random.value * 0.3f, 0.03f); continue; }
                float u = 1 - k; var m = new Vector2((c.a.x + c.b.x) / 2 + (i * 53 % 140 - 70), Mathf.Min(c.a.y, c.b.y) - 50);
                var p = u * u * c.a + 2 * u * k * m + k * k * c.b;
                GUI.color = new Color(1f, 0.82f, 0.4f, 0.35f); GUI.DrawTexture(new Rect(p.x - 11, p.y - 11, 22, 22), texDisc);
                GUI.color = new Color(1f, 0.85f, 0.45f); GUI.DrawTexture(new Rect(p.x - 6, p.y - 6, 12, 12), texDisc);
                GUI.color = new Color(1f, 0.96f, 0.78f); GUI.DrawTexture(new Rect(p.x - 3, p.y - 4, 4, 4), texDisc);
            }
            for (int i = fxTexts.Count - 1; i >= 0; i--)
            {
                var f = fxTexts[i]; float t = now - f.t0;
                if (t < 0) continue;
                if (t > 1.5f) { fxTexts.RemoveAt(i); continue; }
                float a = Mathf.Clamp01((1.5f - t) / 0.4f);
                string hex = ColorUtility.ToHtmlStringRGB(f.c);
                if (f.stamp)
                {
                    if (!f.played) { f.played = true; fxTexts[i] = f; OrbitSfx.Play("grab", 0.7f); }
                    float k = Mathf.Clamp01(t / 0.25f); float e = 1 + 2.70158f * Mathf.Pow(k - 1, 3) + 1.70158f * Mathf.Pow(k - 1, 2);
                    float sc = Mathf.Lerp(2.6f, 1f, e);
                    var r = new Rect(f.p.x - 34 * sc, f.p.y - 14 * sc, 68 * sc, 28 * sc);
                    var m = GUI.matrix; GUI.matrix = m * Matrix4x4.TRS(f.p, Quaternion.Euler(0, 0, -10), Vector3.one) * Matrix4x4.TRS(-f.p, Quaternion.identity, Vector3.one);   // 10-12 화면 배율 위에서 돌린다
                    Frame(r, new Color(f.c.r, f.c.g, f.c.b, Mathf.Min(1, k * 2) * a), 3 * sc);
                    GUI.color = new Color(1, 1, 1, Mathf.Min(1, k * 2) * a);
                    Lbl(r, "<size=" + Mathf.RoundToInt(17 * sc) + "><b><color=#" + hex + ">" + f.txt + "</color></b></size>", center);
                    GUI.matrix = m;
                }
                else
                {
                    GUI.color = new Color(1, 1, 1, a);
                    Lbl(new Rect(f.p.x - 120, f.p.y - 40 * t, 240, 30), "<size=20><b><color=#" + hex + ">" + f.txt + "</color></b></size>", center);
                }
            }
            GUI.color = Color.white;
            // 대박 / 초대박 — 가운데 큰 금빛 글씨 + 동전 비
            float bt = now - bigAt;
            if (bt >= 0 && bt < 2f)
            {
                if (!bigPlayed) { bigPlayed = true; OrbitSfx.Play("launch", 0.6f); game.flash = Mathf.Max(game.flash, 0.35f); }
                for (int k = 0; k < rain.Length; k++)
                {
                    var q = rain[k]; float y = q.y + q.z * bt + 180 * bt * bt;
                    GUI.color = new Color(1f, 0.82f, 0.35f, Mathf.Clamp01((2f - bt) / 0.5f)); GUI.DrawTexture(new Rect(q.x, y, 9, 9), texDisc);
                }
                float sc = bt < 0.25f ? Mathf.Lerp(0.4f, 1.15f, bt / 0.25f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((bt - 0.25f) / 0.2f));
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01((2f - bt) / 0.4f));
                Lbl(new Rect(0, RefH * 0.4f - 46 * sc, vw, 92 * sc), "<size=" + Mathf.RoundToInt(60 * sc) + "><b><color=#ffdf95>" + bigTxt + "</color></b></size>", center);
                Lbl(new Rect(0, RefH * 0.4f + 44, vw, 28), "<size=20><b><color=" + UpHex + ">" + bigSub + "</color></b></size>", center);
                GUI.color = Color.white;
            }
        }

        // 🎙 속보 앵커 — 속보가 뜨면 왼쪽 아래에 작은 창, 입을 뻐끔거리며 제목을 읽는다
        float anchorAt = -9; string anchorHead; int anchorWho;
        static Texture2D[] anchorTex;                                   // 픽셀랩 앵커 둘 — a 남 · b 여, 0 입 닫음 · 1 입 벌림 (09-24 사장님 「기자도 도트로」)
        public void Anchor(string head) { anchorAt = Time.unscaledTime; anchorHead = head; anchorWho = 1 - anchorWho; }   // 속보마다 번갈아
        public bool AnchorOn => anchorHead != null && Time.unscaledTime - anchorAt >= 0 && Time.unscaledTime - anchorAt <= 3.4f;
        float anchorDim;
        void AnchorBox()
        {   // 🎙 위 왼쪽 의뢰 카드 아래 — 얇게 (09-26 정돈 7: 아래 왼쪽에서 포대 둘을 덮었다)
            float t = Time.unscaledTime - anchorAt;
            if (t < 0 || t > 3.4f || anchorHead == null) return;
            if (sim.Practice || WindowUp || flow == 2 && sim.R.over && radioT > 0) { anchorAt = Time.unscaledTime; return; }   // 🥞 11-04 창 · 무전과 겹치면 기다린다
            if (sim.R.over && flow >= 3) return;   // 🥞 11-04 정비고 · 증권 · 가게의 왼쪽 목록을 덮었다 (증권엔 속보 칸이 따로 있다)
            if (flow == 1 && RpMiniOn) { anchorAt = Time.unscaledTime; return; }   // 10-22 결산 자동 상환 명세서가 같은 왼쪽 위 자리 — 끝나면 읽는다   // 누르기 연습 중엔 미뤘다가 끝나면 — 연습 판 옆을 덮었다
            float a = Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((3.4f - t) / 0.4f);
            float slide = (1 - Mathf.Clamp01(t / 0.25f)) * -300;
            var r = flow == 1 ? new Rect(12 + slide, 14, 360, 58) : new Rect(12 + slide, 100, 380, 58);   // 결산은 아래 단추 줄 밑 · 빚 단추(~383) 앞까지 (10-12 「Upgrades」 단추 아래를 덮었다)   // 10-12 300 → 380 — 영어 긴 제목이 셋째 줄에서 잘렸다   // 결산 화면에선 왼쪽 아래 빈자리 — 위에선 결산 판을 가렸다   // 10-22 사건 예고 띠(46~110)가 떠 있으면 그 아래로 · 띠 아래 테를 덮었다   // 10-22 결산 아래에선 「업그레이드」 단추와 뉴스 줄 사이에 2px 로 끼었다 → 왼쪽 위 빈자리(오른쪽 위 돈 칸과 짝 · 판은 95 부터)
            bool anchorOver = false;
            if (!sim.R.over) foreach (var cd in sim.R.junk) { if (cd.dead || !cd.convoy) continue; var cg = SimGui(new Vector2((float)cd.x, (float)cd.y)); if (cg.x > r.x - 30 && cg.x < r.xMax + 30 && cg.y > r.y - 30 && cg.y < r.yMax + 30) { anchorOver = true; break; } }
            anchorDim = Mathf.MoveTowards(anchorDim, anchorOver ? 1 : 0, UiDt * 6);   // 🥞 11-04 호송 금고 · 연료통이 지나가는 동안 카드를 옅게 (놓치면 손해인 표적을 가렸다)
            a *= Mathf.Lerp(1f, 0.22f, anchorDim);
            GUI.color = new Color(0.05f, 0.07f, 0.1f, 0.98f * a); GUI.DrawTexture(r, white);
            Frame(r, new Color(0.7f, 0.09f, 0.06f, a), 1);
            var face = new Rect(r.x + 2, r.y + 2, 54, r.height - 4);
            GUI.color = new Color(0.1f, 0.16f, 0.26f, a); GUI.DrawTexture(face, white);
            bool open = t < 2.9f && Mathf.Repeat(t, 0.28f) < 0.14f;
            if (anchorTex == null) { anchorTex = new Texture2D[4]; for (int i = 0; i < 4; i++) anchorTex[i] = Resources.Load<Texture2D>("news/anchor_" + (i < 2 ? "a" : "b") + (i % 2)); }
            var atx = anchorTex[anchorWho * 2 + (open ? 1 : 0)] ?? anchorTex[anchorWho * 2];
            if (atx != null) { GUI.color = new Color(1, 1, 1, a); GUI.DrawTexture(new Rect(face.x + 1, face.yMax - 52, 52, 52), atx); }
            GUI.color = new Color(1, 1, 1, a);
            Lbl(new Rect(r.x + 62, r.y + 3, r.width - 68, 18), Loc.T("<size=11><b><color=#ff5c5c>● 속보</color></b></size>"), label);
            string ah = null; for (int fs = 12; fs >= 10 && ah == null; fs--) { string tt = "<size=" + fs + "><color=#e8edf3>" + KWrap(Loc.TC(anchorHead), fs, r.width - 68, small) + "</color></size>"; if (fs == 10 || small.CalcHeight(new GUIContent(tt), r.width - 68) <= 36) ah = tt; }   // 낱말 단위 · 두 줄이 넘으면 한 치수씩
            Lbl(new Rect(r.x + 62, r.y + 20, r.width - 68, 36), ah, small);
            GUI.color = Color.white;
        }

        // ───────────────────────────────── 📈 내 주식 미리보기 (09-24 사장님 시안 A · A — 수익률 높은 게 맨 위)
        readonly List<int> myIdx = new List<int>();
        double MyPct(int i) { var s = sim.Mk.M.st[i]; return s.shares > 0 && s.cost > 0 ? s.shares * s.price / s.cost - 1 : 0; }
        void MyStocks()
        {
            myIdx.Clear();
            var ms = sim.Mk.M.st;
            for (int i = 0; i < ms.Count; i++) if (ms[i].shares > 0) myIdx.Add(i);
            myIdx.Sort((a, b) => MyPct(b).CompareTo(MyPct(a)));
        }
        double MyTotal() { double v = 0, c = 0; foreach (var s in sim.Mk.M.st) if (s.shares > 0) { v += s.shares * s.price; c += s.cost; } return c > 0 ? v / c - 1 : 0; }
        /// <summary>비율 → 소수 한 자리 % (반올림 뒤 0 이면 0 — 10-26 「−0.0%」가 떴다)</summary>
        public static double P1(double ratio) { double p = System.Math.Round(ratio * 100, 1); return p == 0 ? 0 : p; }
        static string PctTxt(double v) { double p = P1(v); return p == 0 ? "<color=#9a8a70>0.0%</color>" : "<color=" + (p > 0 ? UpHex : DnHex) + ">" + (p > 0 ? "+" : "−") + System.Math.Abs(p).ToString("0.0") + "%</color>"; }
        bool Hot(int i) { var s = sim.Mk.M.st[i]; return s.pushLeft > 0 && s.push > 0; }

        /// <summary>조종실 — 창 오른쪽 위 주황 LED 시세판 (증권 탭 쪽). 누르면 증권 방으로</summary>
        void MyStockBoard()
        {
            if (!sim.StockOpen || sim.Mk == null) return;
            MyStocks();
            if (myIdx.Count == 0) return;                                   // 10-20 뺄 것 5 — 종목이 없으면 빈 모니터를 안 띄운다
            int n = Mathf.Min(1, myIdx.Count);   // 11-01 GPT 「조종실 정보가 많다」 — 합계 · 1위 한 종목만 · 나머지는 증권에서
            var r = new Rect(ox + 598, 50, 156, 30 + Mathf.Max(1, n) * 17 + 22);
            bool ov = r.Contains(Event.current.mousePosition);
            GUI.color = new Color(0, 0, 0, 0.45f); GUI.DrawTexture(new Rect(r.x + 3, r.y + 4, r.width, r.height), white);
            GUI.color = new Color(0.045f, 0.035f, 0.028f, 0.96f); GUI.DrawTexture(r, white);
            Frame(r, ov ? Amber3 : new Color(0.17f, 0.15f, 0.13f), 3);
            Lbl(new Rect(r.x + 9, r.y + 6, r.width - 18, 18), Loc.T("<size=10><color=#ffab3d>내 고철</color></size>"), label);   // ♻ 11-05 GPT 「MY STOCK 0.0%」 — 고철은 주워 오니 수익률이 늘 0% · 개수와 판매 값으로
            if (n > 0) Lbl(new Rect(r.x + 9, r.y + 5, r.width - 18, 18), "<size=12><b><color=#ffdf95>≈ " + KNum.Short(sim.Mk.TotalValue()) + "</color></b></size>", ledR ?? cost);
            for (int k = 0; k < n; k++)
            {
                int i = myIdx[k]; float y = r.y + 26 + k * 17;
                if (Hot(i)) { GUI.color = new Color(1f, 0.36f, 0.36f, 0.14f + 0.1f * Mathf.Sin(Time.unscaledTime * 10)); GUI.DrawTexture(new Rect(r.x + 4, y, r.width - 8, 16), white); GUI.color = Color.white; }
                Lbl(new Rect(r.x + 9, y - 1, r.width - 18, 18), "<size=11><b><color=#e8d8c0>" + StockShort(Market.Defs[i].name, 7) + "</color></b></size>", label);
                Lbl(new Rect(r.x + 9, y - 1, r.width - 18, 18), "<size=11><b><color=#e8d8c0>" + KNum.Short(sim.Mk.M.st[i].shares) + "</color></b></size>", ledR ?? cost);
            }
            if (n == 0) Lbl(new Rect(r.x + 9, r.y + 26, r.width - 18, 18), Loc.T("<size=11><color=#7a6a55>들고 있는 고철 없음</color></size>"), label);
            if (myIdx.Count > n) Lbl(new Rect(r.x + 9, r.yMax - 21, r.width - 18, 16), Loc.T("<size=9><color=#7a6a55>외 ") + (myIdx.Count - n) + "</color></size>", label);
            Lbl(new Rect(r.x + 9, r.yMax - 22, r.width - 18, 20), "<size=11><color=" + (ov ? "#ffdf95" : "#9a8a70") + Loc.T(">거래소 가기 ›</color></size>"), ledR ?? cost);
            if (Bt(r, GUIContent.none, GUIStyle.none)) GoFlow(4);
        }

        /// <summary>출동 중 — 오른쪽 위 작은 칩 (전체 + 종목 셋, 수익률 높은 순 · 급등 중이면 빨갛게 빛남)</summary>
        Rect chipArea;                                                          // 10-10 이번 프레임 칩들이 차지한 곳 — 관문 이름표가 피해 간다
        void MyStockChips()
        {
            if (sim.GiftStock >= 0 && Time.unscaledTime - giftT0 <= 4.5f) { chipArea = new Rect(vw - 14, 124, 0, 0); return; }   // 🥞 11-04 공로주 카드(92~188) 아래로 칩 끝이 삐져나왔다 · 카드가 있는 4초는 쉼
            float y = 124, right = vw - 14;                                   // 연쇄 계기 · 압축 막대 아래
            chipArea = new Rect(right, y, 0, 0);
            if (sim.Grit > 0.005) { var gr = new Rect(right - 130, y, 130, 22); GUI.color = new Color(0.2f, 0.05f, 0.05f, 0.85f); GUI.DrawTexture(gr, white); Frame(gr, new Color(1f, 0.4f, 0.3f), 1); GUI.color = Color.white; Lbl(new Rect(gr.x + 8, gr.y + 1, gr.width, 20), Loc.T("<size=12><color=#ffb3a8>근성 화력 <b>+") + Mathf.RoundToInt((float)sim.Grit * 100) + "%</b></color></size>", label); y += 25; }
            if (!sim.StockOpen || sim.Mk == null) return;
            if (stockOpen) return;                                              // 10-25 S 시세 창이 열려 있으면 같은 내용 · 창 안 가격 칸을 덮었다
            MyStocks();
            if (myIdx.Count == 0) return;
            void Chip(string txt, bool hot)
            {
                float w = label.CalcSize(new GUIContent(txt)).x + 14;   // 10-08 0.86배로 재서 영어 · 긴 종목명이 잘렸다
                var r = new Rect(right - w, y, w, 22);
                chipArea = Rect.MinMaxRect(Mathf.Min(chipArea.xMin, r.xMin), chipArea.yMin, right, r.yMax);
                GUI.color = new Color(0.04f, 0.055f, 0.08f, 0.96f); GUI.DrawTexture(r, white);
                if (hot) { float p = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10); GUI.color = new Color(1f, 0.36f, 0.36f, 0.12f + 0.12f * p); GUI.DrawTexture(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), white); Frame(r, UpCol, 1 + p); }
                else Frame(r, new Color(0.16f, 0.2f, 0.26f), 1);
                GUI.color = Color.white;
                Lbl(new Rect(r.x + 8, r.y + 1, r.width, 20), txt, label);
                y += 25;
            }
            Chip(Loc.T("<size=12><color=#9ff0bf>●</color> 장 열림 · <color=#8a93a3>매매는 조종실</color></size>"), false);   // 출동 중엔 시세만 — 사고팔기는 돌아가서 (09-25 사장님 「출발에선 못 산다는 걸 모르겠다」)
            Chip(Loc.T("<size=12>내 고철 <b>") + PctTxt(MyTotal()) + "</b></size>", false);
            if (sim.PlanetStockBonus > 1) Chip(Loc.T("<size=12><color=#9fe8ff>행성 투자 값 <b>+20%</b></color></size>"), false);
            if (sim.Rage > 0.005) Chip(Loc.T("<size=12><color=#ff8a7a>분노 화력 <b>+") + Mathf.RoundToInt((float)sim.Rage * 100) + "%</b></color></size>", true);
            for (int k = 0; k < Mathf.Min(3, myIdx.Count); k++) { int i = myIdx[k]; if (!Hot(i)) continue; Chip("<size=12>" + StockShort(Market.Defs[i].name, 7) + " <b>" + PctTxt(MyPct(i)) + (Hot(i) ? " ▲" : "") + "</b></size>", Hot(i)); }
        }
    
        // 📈 공로주 카드 — 관문이 부서지면 오른쪽 위에서 들어와 4초 (10-02 · 시안 FZdzHK3LpK8q7TgnsfpXt8)
        int giftSeen; float giftT0 = -99;
        void GiftCard()
        {
            if (sim == null) return;
            if (sim.GiftSeq != giftSeen) { if (giftSeen != 0 || sim.GiftSeq == 1) giftT0 = Time.unscaledTime; giftSeen = sim.GiftSeq; }
            float e = Time.unscaledTime - giftT0; if (e > 4.5f || sim.GiftStock < 0) return;
            float k = reduceMotion ? 1 : Mathf.Clamp01(e / 0.35f), a = Mathf.Clamp01((4.5f - e) / 0.5f);
            k = 1 - (1 - k) * (1 - k);
            var r = new Rect(vw - 12 - 280 + (1 - k) * 320, 92, 280, 96);
            GUI.color = new Color(0.05f, 0.07f, 0.11f, 0.96f * a); GUI.DrawTexture(r, white); Frame(r, new Color(1f, 0.87f, 0.58f, a), 1.5f);
            GUI.color = new Color(1, 1, 1, a);
            Lbl(new Rect(r.x + 14, r.y + 8, r.width - 28, 20), Loc.T("<size=14><color=#ffdf95>공로 고철 지급</color></size>"), label);
            Lbl(new Rect(r.x + 14, r.y + 30, r.width - 28, 24), "<size=15>" + Market.Defs[sim.GiftStock].name + "</size>", label);
            Lbl(new Rect(r.x + 14, r.y + 30, r.width - 28, 24), "<size=17><b><color=#e8d8c0>+" + KNum.Fmt(sim.GiftAmt) + "</color></b></size>", cost);
            Lbl(new Rect(r.x + 14, r.y + 58, r.width - 28, 32), Fit(Loc.T("<color=#ff5c5c>호재 · 항로 개통 · 다음 출동 동안 상승</color>\n<color=#8a93a3>거래소에서 판매 가능</color>"), 11, r.width - 28, small, 9), small);
            GUI.color = Color.white;
        }
}
}
