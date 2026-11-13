using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🎟 복권 · 의뢰 · 대출 창 (09-28 나눔)
    public partial class SweepHud
    {
        // ───────────────────────────────── 대출 창구 (모달) — 내역 · 받기 · 갚기
        // 🎟 복권 창 — [즉석 복권] 은박을 마우스로 긁는다 · [궤도 로또] 번호 셋을 고른다 (사장님 09-23 「복권 두 가지 다」)
        public bool lottoOpen;
        int[] scGrid; int scWin = -1; bool[,] scCoat; bool scDone; float scDoneT; double scGot;
        readonly List<int> lottoPick = new List<int>();
        const int ScCols = 7, ScRows = 4, ScCells = SweepSim.ScratchCells;  // 🎟 10-06 창 9칸(3×3) · 칸마다 은박 조각 7×4
        static Texture2D[] scIcon; bool scUse;
        static float ScIconK(Texture2D t) => Mathf.Clamp(Mathf.Max(t.width, t.height) / 64f, 0.5f, 1f);   // 10-29 GPT 「고철만 픽셀이 굵다」 — 32px 그림(고철 · 연료통)을 64px 그림과 같은 크기로 늘려 픽셀이 두 배였다 → 픽셀 크기를 맞춘다
        static readonly string[] ScIconPath = { "junk/junk_vault_gold", "junk/junk_vault", "shop/part_0", "cockpit/orb", "junk/junk_rocket", "junk/junk_sat", "junk/junk_fuel", "junk/junk_chip_a" };   // 1등 → 8등
        // 10-11 당첨 문구의 「+1600」 같은 돈은 당첨표처럼 단위로 (영어 표 1.6K ↔ 문구 1600 · 끝판엔 「+1200000000000」)
        static string ScratchNum(string t) => KNum.MoneyIn(t);
        public void TestLotto(int step)   // 에디터 시험용
        {
            if (step == 0) { lottoOpen = true; scGrid = sim.ScratchBuy(out scWin); scCoat = new bool[ScCells, ScCols * ScRows]; scDone = false; }
            else if (step == 1) { for (int c = 0; c < ScCells; c++) for (int b = 0; b < ScCols * ScRows; b++) if (c < 5 || (b + c) % 3 != 0 && c == 5) scCoat[c, b] = true; }
            else if (step == 3) { lottoOpen = true; scGrid = null; scDone = false; }
            else if (step < 0) lottoOpen = false;   // 10-16 미리보기(안 산 다음 표)
            else if (step == 2) { lottoPick.Clear(); lottoPick.AddRange(new[] { 3, 7, 11 }); sim.LottoBuy(3, 7, 11); lottoPick.Clear(); lottoPick.AddRange(new[] { 2, 5 }); }
        }
        /// <summary>에디터 시험용 — rank 등 당첨 표를 펼친다 (reveal = 몇 칸까지 긁어 둘지 · 9 = 다)</summary>
        public void TestLottoWin(int rank, int reveal)
        {
            lottoOpen = true;
            var g = new int[ScCells]; var cnt = new int[SweepSim.ScratchSym.Length];
            for (int i = 0; i < ScCells; i++)
            {
                if (rank >= 0 && (i == 0 || i == 4 || i == 8)) { g[i] = rank; continue; }   // 대각선에 셋 — 긁는 순서 보기 좋게
                int c; do c = Random.Range(0, cnt.Length); while (c == rank || cnt[c] >= 2); cnt[c]++; g[i] = c;
            }
            scPeek = -1; scGrid = g; scWin = rank; sim.DebugScratchWin(rank); scCoat = new bool[ScCells, ScCols * ScRows]; scDone = false; scRank = -1; scBannerTxt = null;
            for (int c = 0; c < Mathf.Min(reveal, ScCells); c++) for (int b = 0; b < ScCols * ScRows; b++) scCoat[c, b] = true;
        }

        void LottoWin()
        {
            var S = sim.S; var ev = Event.current;
            GUI.DrawTexture(new Rect(0, 0, vw, RefH), texDim);
            var r = new Rect(vw / 2 - 450, 44, 900, 512);
            GUI.color = new Color(0.07f, 0.03f, 0.09f, 0.96f); GUI.DrawTexture(r, white);                    // 분홍 홀로그램 테 (09-24)
            GUI.color = new Color(1f, 0.66f, 0.94f, 0.05f); for (float yy = r.y + 2; yy < r.yMax; yy += 4) GUI.DrawTexture(new Rect(r.x, yy, r.width, 1), white);
            Frame(r, new Color(1f, 0.66f, 0.94f, 0.85f), 1.5f);
            GUI.color = Color.white;
            Lbl(new Rect(r.x + 20, r.y + 12, 200, 30), Loc.T("<size=18><b><color=#f3c8ff>즉석 복권</color></b></size>"), label);
            { string nv = "<size=13>" + KNum.Fmt(S.cash) + "</size>"; float nw = cost.CalcSize(new GUIContent(nv)).x; Lbl(new Rect(r.x, r.y + 16, r.width - 20, 24), nv, cost); OrbIco(r.xMax - 20 - nw - 20, r.y + 16); }
            Scratch(r, ev);
            if(Bt(new Rect(r.xMax-106,r.yMax-50,92,36),Loc.T("닫기"),btnOffC)) lottoOpen=false;
            ScratchFx();
        }

        // 🎟 10-06 개편 — 창 9칸 · 같은 그림 3개 · 1~8등 · 둘 보이면 「하나 더!」 · 등수별 연출 (시안 Kd11dtfKUykpWiS1P8TLdz)
        readonly List<(Vector2 p, Vector2 v, float l, Color c, float s, float g)> scParts = new List<(Vector2, Vector2, float, Color, float, float)>();
        float scShakeT = -9, scFlashT = -9, scBannerT = -9, scPow = 1; int scRank = -1;
        void ScBurst(Vector2 at, int n, float sp, float grav, params Color[] cols)
        {
            if (reduceMotion) n = Mathf.Min(n, 8);
            for (int i = 0; i < n; i++) { float a = Random.value * Mathf.PI * 2, v = sp * (0.4f + Random.value); scParts.Add((at, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * v - new Vector2(0, sp * 0.3f), 1f, cols[i % cols.Length], 2 + Random.value * 3, grav)); }
        }
        void ScratchFx()
        {   // 동전 · 은박 가루 · 번쩍 · 1등 배너 — 창 위에
            float dt = Time.unscaledDeltaTime;
            if (Event.current.type == EventType.Repaint)
                for (int i = scParts.Count - 1; i >= 0; i--) { var q = scParts[i]; q.v.y += q.g * dt; q.p += q.v * dt; q.l -= dt; if (q.l <= 0 || q.p.y > RefH + 20) scParts.RemoveAt(i); else scParts[i] = q; }
            foreach (var q in scParts) { GUI.color = new Color(q.c.r, q.c.g, q.c.b, Mathf.Clamp01(q.l * 2)); GUI.DrawTexture(new Rect(q.p.x, q.p.y, q.s, q.s), white); }
            float fe = Time.unscaledTime - scFlashT; if (fe < 0.5f && !reduceMotion) { GUI.color = new Color(1, 1, 1, 0.85f * scPow * (1 - fe / 0.5f)); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); }
            float be = Time.unscaledTime - scBannerT;
            float bLen = 1.4f + 1.6f * scPow;                                   // 🎟 11-08 등수 높을수록 오래 · 크게 · 빛줄기 많이
            if (be < bLen && scRank >= 0)
            {
                float a = Mathf.Clamp01(be / 0.2f) * Mathf.Clamp01((bLen - be) / 0.5f); var c = new Vector2(vw / 2, RefH / 2);
                int nRay = 6 + Mathf.RoundToInt(18 * scPow); float rayL = 220 + 320 * scPow;
                for (int i = 0; i < nRay; i++) { float ang = i * 360f / nRay + be * (30 + 60 * scPow); var d = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)); Line(c + d * 60, c + d * rayL, new Color(1f, 0.87f, 0.58f, (0.08f + 0.14f * scPow) * a), 14 + 18 * scPow); }
                float sc = (reduceMotion ? 1 : Mathf.Lerp(1.4f + 1.2f * scPow, 1f, Mathf.Clamp01(be / 0.35f))) * (0.6f + 0.4f * scPow) + (scRank == 0 && !reduceMotion ? 0.06f * Mathf.Sin(be * 14) : 0);
                string sub = sim.ScratchText != null || scBannerTxt != null ? Fit(scBannerTxt ?? "", 20, 672, center, 12) : null; float bw = sub != null ? Mathf.Max(520, center.CalcSize(new GUIContent(sub)).x + 40) : 520;   // 10-21 아래 줄(680)이 상자(520) 밖으로 나왔다 · 상자를 글만큼
                GUI.color = new Color(0.1f, 0.03f, 0.1f, 0.8f * a); GUI.DrawTexture(new Rect(c.x - bw / 2, c.y - 80, bw, 150), white); Frame(new Rect(c.x - bw / 2, c.y - 80, bw, 150), new Color(1f, 0.87f, 0.58f, a), 2);   // 글자가 빛줄기 · 표에 묻히지 않게
                GUI.color = new Color(1, 1, 1, a);
                Lbl(new Rect(c.x - 300 * sc, c.y - 20 - 55 * sc, 600 * sc, 110 * sc), "<size=" + Mathf.RoundToInt(88 * sc) + "><b><color=#" + (scRank == 0 && !reduceMotion ? ColorUtility.ToHtmlStringRGB(Color.HSVToRGB(Mathf.Repeat(be * 0.8f, 1), 0.45f, 1f)) : "ffdf95") + ">" + SweepSim.RankName(scRank + 1) + "!</color></b></size>", center);   // 🎟 11-08 1등은 무지개로 깜빡 ·   // 10-10 튀어나올 때 글자만 2.4배로 커지고 칸은 그대로라 넘쳤다
                if (sub != null) Lbl(new Rect(c.x - 340, c.y + 30, 680, 30), sub, center);   // 10-19 영어 1등 문구가 600 을 넘었다 → 넓히고 넘치면 줄임
            }
            GUI.color = Color.white;
        }
        string scBannerTxt, scBulkTxt; int scPeek = -1; float scBackT = -9;
        void ScratchAll()
        {   // 🎟 11-13 공짜 표 전부 — 한 장씩 사고 받고 · 결과는 한 줄로 · 당첨이 있으면 가장 높은 등수로 연출
            int n = 0, wins = 0, best = -1, back = 0, lastWin = -1; double got = 0; int[] last = null;
            while (sim.ScratchLeft > 0 && n < 99)
            {
                var g = sim.ScratchBuy(out int w); if (g == null) break; n++;
                got += sim.ScratchClaim();
                if (w >= 0) { wins++; if (best < 0 || w < best) { best = w; last = g; lastWin = w; } } else if (sim.ScratchText != null) back++;
                if (best < 0) { last = g; lastWin = w; }   // 카드에는 가장 높은 당첨 표 (없으면 마지막 표)
            }
            if (n == 0) return;
            scGrid = last; scWin = lastWin; scCoat = new bool[ScCells, ScCols * ScRows]; for (int c = 0; c < ScCells; c++) for (int b = 0; b < ScCols * ScRows; b++) scCoat[c, b] = true;
            scDone = true; scDoneT = Time.unscaledTime; scPeek = -1; scRank = best; scGot = got;
            scBulkTxt = n + Loc.T("장 · 당첨 ") + wins + Loc.T("장") + (got > 0 ? " · +" + KNum.Fmt(got) : "") + (back > 0 ? Loc.T(" · 다시 긁기 ") + back + Loc.T("장") : "");
            if (best >= 0)
            {
                float now = Time.unscaledTime; scPow = (8 - best) / 8f; scBannerTxt = scBulkTxt; scBannerT = now; if (best <= 3) scFlashT = now;
                OrbitSfx.Play(best <= 1 ? "jackpot" : best <= 4 ? "winmid" : "win", 1f); OrbitSfx.Play("coin", 0.7f); game.creditPulse = 1;
                ScBurst(new Vector2(vw / 2, RefH / 2), Mathf.RoundToInt(16 + 170 * scPow * scPow), 180 + 280 * scPow, 300, new Color(1f, 0.87f, 0.58f), SweepGame.Amber, new Color(1f, 0.96f, 0.78f));
            }
            else { scBannerTxt = null; OrbitSfx.PlayPitch("tick", 0.6f, 0.7f); }
        }
        void Scratch(Rect r, Event ev)
        {
            var S = sim.S;
            if (scIcon == null) { scIcon = new Texture2D[ScIconPath.Length]; for (int i = 0; i < ScIconPath.Length; i++) scIcon[i] = Resources.Load<Texture2D>(ScIconPath[i]); }
            // 표 — 분홍 바탕에 창 아홉 (흔들림은 2~5등)
            float se = Time.unscaledTime - scShakeT, sh = se < 0.45f && !reduceMotion ? Mathf.Sin(se * 60) * (2 + 10 * scPow) * (1 - se / 0.45f) : 0;
            var card = new Rect(r.x + 20 + sh, r.y + 52, 500, 372);
            bool gold = scDone && scRank >= 0 && scRank <= 1;
            GUI.color = gold ? new Color(1f, 0.87f, 0.58f, 0.5f + 0.3f * Mathf.Sin(Time.unscaledTime * 6)) : new Color(0.23f, 0.06f, 0.2f); GUI.DrawTexture(new Rect(card.x - 4, card.y - 4, card.width + 8, card.height + 8), white);
            GUI.color = new Color(1f, 0.7f, 0.86f); GUI.DrawTexture(card, white);
            GUI.color = new Color(1f, 0.83f, 0.45f, 0.55f); GUI.DrawTexture(new Rect(card.x, card.yMax - 34, card.width, 34), white); GUI.color = Color.white;
            Lbl(new Rect(card.x + 14, card.y + 6, 300, 26), Loc.T("<size=17><b><color=#3a0f33>궤도 즉석 복권</color></b></size>"), label);
            Lbl(new Rect(card.x, card.y + 9, card.width - 14, 20), Loc.T("<size=11><color=#6a2a5c>같은 그림 3개 = 당첨</color></size>"), cost);
            string band = scGrid == null ? Loc.T("미리보기 칸 확인 후 긁기") : scDone ? (scBannerTxt ?? Loc.T("꽝")) : Loc.T("누른 채 문질러 긁기");
            {   // 10-10 영어 당첨 문구는 가장 작게 줄여도 한 줄에 안 들어가 앞뒤가 잘렸다(「.st — Gold Vault…」) — 안 들어가면 두 줄로
                string bi = "<color=#5a2050>" + band + "</color>", bt = Fit(bi, 12, card.width - 16, center, 10);
                if (center.CalcSize(new GUIContent(bt)).x <= card.width - 16) Lbl(new Rect(card.x + 8, card.yMax - 30, card.width - 16, 26), bt, center);
                else { var bw = Re(ref stLtB, center); bw.wordWrap = true; bw.fontSize = 10; Lbl(new Rect(card.x + 8, card.yMax - 34, card.width - 16, 32), "<size=10>" + bi + "</size>", bw); }
            }
            float gap = 10, gx = card.x + 18, gy = card.y + 38, cw = (464 - gap * 2) / 3, ch = (290 - gap * 2) / 3;
            if (scGrid == null) LottoPreview(gx, gy, cw, ch, gap);   // 🎟 10-16 아직 안 산 다음 표 — 미리 보이는 칸만 열려 있다
            int nRev = 0, stars = 0; var revCnt = new int[SweepSim.ScratchSym.Length]; var rev = new bool[ScCells];
            for (int c = 0; c < ScCells && scGrid != null; c++)
            {
                int left = 0; for (int b = 0; b < ScCols * ScRows; b++) if (!scCoat[c, b]) left++;
                rev[c] = scDone || left <= ScCols * ScRows * 0.45f; if (rev[c]) { nRev++; if (scGrid[c] == SweepSim.ScratchStar) stars++; else revCnt[scGrid[c]]++; }   // ★ 와일드는 따로 센다
            }
            int reachSym = -1; if (!scDone && scGrid != null) for (int k = 0; k < revCnt.Length; k++) if (revCnt[k] > 0 && revCnt[k] + stars == 2) reachSym = k;
            for (int c = 0; c < ScCells && scGrid != null; c++)
            {
                var cr = new Rect(gx + (c % 3) * (cw + gap), gy + (c / 3) * (ch + gap), cw, ch);
                int sym = scGrid[c]; bool isStar = sym == SweepSim.ScratchStar;
                bool hit = scDone && scRank >= 0 && (sym == scRank || isStar), reach = rev[c] && reachSym >= 0 && (sym == reachSym || isStar);
                float pop = hit && !reduceMotion ? 1 + 0.12f * Mathf.Exp(-6 * (Time.unscaledTime - scDoneT)) * Mathf.Sin((Time.unscaledTime - scDoneT) * 18) : 1;
                if (pop != 1) cr = new Rect(cr.center.x - cr.width * pop / 2, cr.center.y - cr.height * pop / 2, cr.width * pop, cr.height * pop);
                GUI.color = new Color(0.23f, 0.06f, 0.2f); GUI.DrawTexture(new Rect(cr.x - 3, cr.y - 3, cr.width + 6, cr.height + 6), white);
                if (reach) { GUI.color = new Color(1f, 0.87f, 0.58f, 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 8)); GUI.DrawTexture(new Rect(cr.x - 6, cr.y - 6, cr.width + 12, cr.height + 12), white); }
                GUI.color = hit ? new Color(1f, 0.95f, 0.62f) : new Color(1f, 0.97f, 0.93f); GUI.DrawTexture(cr, white); GUI.color = Color.white;
                if (isStar)
                {   // ★ 와일드 — 아무 그림으로 쳐 준다
                    GUI.color = new Color(0.91f, 0.86f, 1f); GUI.DrawTexture(cr, white); GUI.color = Color.white;
                    Lbl(new Rect(cr.x, cr.y + 4, cr.width, cr.height - 24), "<size=36><color=#7a4ad8>★</color></size>", center);
                    Lbl(new Rect(cr.x, cr.yMax - 19, cr.width, 18), Loc.T("<size=10><color=#5a2050>와일드</color></size>"), center);
                }
                else
                {
                    var ic = scIcon[Mathf.Clamp(sym, 0, scIcon.Length - 1)];
                    if (ic != null) { float isz = Mathf.Min(cr.width, cr.height) * 0.62f * ScIconK(ic); GUI.DrawTexture(new Rect(cr.center.x - isz / 2, cr.center.y - isz / 2 - 7, isz, isz), ic, ScaleMode.ScaleToFit); }
                    Lbl(new Rect(cr.x, cr.yMax - 19, cr.width, 18), "<size=10><color=#5a2050>" + SweepSim.ScratchSym[sym] + "</color></size>", center);
                }
                if (reach) { var tg = new Rect(cr.xMax - 58, cr.y + 2, 56, 15); GUI.color = new Color(1f, 0.87f, 0.58f); GUI.DrawTexture(tg, white); GUI.color = Color.white; Lbl(new Rect(tg.x, tg.y - 2, tg.width, tg.height + 4), Loc.T("<size=10><color=#5a2050>하나 더!</color></size>"), center); }
                // 은박 — 누른 채 지나가면 벗겨진다 (칸 사이를 한 번에 문질러도 된다)
                int leftN = 0; float bw = cr.width / ScCols, bh = cr.height / ScRows;
                for (int b = 0; b < ScCols * ScRows; b++)
                {
                    if (scCoat[c, b]) continue; leftN++;
                    if (scDone || rev[c]) continue;
                    var br = new Rect(cr.x + (b % ScCols) * bw, cr.y + (b / ScCols) * bh, bw + 0.5f, bh + 0.5f);
                    float shade = ((b % ScCols) + (b / ScCols)) % 2 == 0 ? 0.74f : 0.8f;
                    GUI.color = new Color(shade, shade, shade + 0.04f, c == scPeek ? 0.22f : 1f); GUI.DrawTexture(br, white); GUI.color = Color.white;   // ◎ 투시경 — 이 칸만 비친다
                }
                if (leftN == ScCols * ScRows && !scDone && c != scPeek) Lbl(cr, Loc.T("<size=12><color=#7a5a86>긁기</color></size>"), center);
                if (c == scPeek && !scDone && !rev[c]) { var tg = new Rect(cr.x + 2, cr.y + 2, 34, 14); GUI.color = new Color(0.44f, 0.83f, 0.91f); GUI.DrawTexture(tg, white); GUI.color = Color.white; Lbl(new Rect(tg.x, tg.y - 2, tg.width, tg.height + 4), Loc.T("<size=9><color=#06202a>투시</color></size>"), center); }
                if (!scDone && !rev[c] && (ev.type == EventType.MouseDrag || ev.type == EventType.MouseDown) && ev.button == 0 && new Rect(cr.x - 10, cr.y - 10, cr.width + 20, cr.height + 20).Contains(ev.mousePosition))
                {
                    for (int b = 0; b < ScCols * ScRows; b++)
                    {
                        var bc = new Vector2(cr.x + (b % ScCols + 0.5f) * bw, cr.y + (b / ScCols + 0.5f) * bh);
                        if (!scCoat[c, b] && (bc - ev.mousePosition).sqrMagnitude < 22 * 22) { scCoat[c, b] = true; if (Random.value < 0.35f) ScBurst(bc, 2, 60, 500, new Color(0.85f, 0.85f, 0.88f), new Color(0.72f, 0.72f, 0.77f)); if (Random.value < 0.2f) OrbitSfx.PlayPitch("scratch", 0.5f, 0.85f + Random.value * 0.4f); }
                    }
                    scUse = true;
                }
            }
            if (scUse) { scUse = false; ev.Use(); }
            // 당첨표 — 1~8등 · 실제 금액
            var pt = new Rect(r.xMax - 360, r.y + 52, 340, 8 * 36);
            Lbl(new Rect(pt.x, pt.y - 2, pt.width, 18), Loc.T("<size=12><color=#f3c8ff>당첨표</color></size>"), label);
            for (int k = 0; k < 8; k++)
            {
                var row = new Rect(pt.x, pt.y + 20 + k * 36, pt.width, 34);
                if (scDone && scRank == k) { GUI.color = new Color(1f, 0.87f, 0.58f, 0.22f); GUI.DrawTexture(row, white); }
                GUI.color = new Color(1, 1, 1, 0.08f); GUI.DrawTexture(new Rect(row.x, row.yMax, row.width, 1), white); GUI.color = Color.white;
                string rc = k == 0 ? "#ffdf95" : "#c9b3d6";
                Lbl(new Rect(row.x + 4, row.y + 8, 36, 18), "<size=12><color=" + rc + ">" + SweepSim.RankName(k + 1) + "</color></size>", label);
                if (scIcon[k] != null) { float ik = 26 * ScIconK(scIcon[k]); GUI.DrawTexture(new Rect(row.x + 55 - ik / 2, row.y + 17 - ik / 2, ik, ik), scIcon[k], ScaleMode.ScaleToFit); }
                Lbl(new Rect(row.x + 74, row.y + 1, 200, 18), "<size=12><color=" + (k == 0 ? "#ffdf95" : "#efe6f3") + ">" + SweepSim.ScratchSym[k] + "</color></size>", label);
                Lbl(new Rect(row.x + 74, row.y + 15, row.width - 120, 22), Fit("<color=#c8bcd4>" + ScPrize(k) + "</color>", 10, row.width - 120, label, 8), label);   // 10-09 다듬기: 높이 16 이면 글자 아래가 잘렸다
                Lbl(new Rect(row.x, row.y + 8, row.width - 6, 18), "<size=10><color=#c8bcd4>" + (SweepSim.ScratchOdds[k] * 100 * (1 + 0.3f * sim.Lv("l_luck"))).ToString(SweepSim.ScratchOdds[k] < 0.01 ? "0.0" : "0") + "%</color></size>", cost);   // 10-10 실제는 단계마다 +30% (SweepSim.Money) — 표만 +50% 로 부풀려 보였다
            }
            Lbl(new Rect(pt.x, pt.y + 20 + 8 * 36 + 4, pt.width, 30), Loc.T("<size=10><color=#b0a4bc>판 벌이 = 지금 평균 판 수입 · 화력 · 연료는 다음 판 한 번 · 겹치지 않음</color></size>"), small);
            // 다 보이면 받는다 — 당첨 그림 셋이 보이면 바로
            if (scGrid != null && !scDone)
            {
                int won = -1; for (int k = 0; k < revCnt.Length; k++) if (revCnt[k] > 0 && revCnt[k] + stars >= 3) won = k;
                if (won >= 0 || nRev == ScCells)
                {
                    scDone = true; scDoneT = Time.unscaledTime; scRank = scWin; scGot = sim.ScratchClaim(); scBannerTxt = ScratchNum(sim.ScratchText);
                    var cc = new Vector2(card.center.x, card.center.y);
                    if (scRank >= 0)
                    {
                        // 🎟 11-08 사장님 「몇 등이든 당첨되면 도파민 연출 + 사운드 · 등수 높을수록 더」 — scPow 1등 1 → 8등 0.125
                        float now = Time.unscaledTime; scPow = (8 - scRank) / 8f;
                        if (scRank == 0) { OrbitSfx.Play("fanfare", 1f); OrbitSfx.Play("blast", 0.9f); }
                        else if (scRank == 1) { OrbitSfx.Play("jackpot", 1f); OrbitSfx.Play("blast", 0.6f); }
                        else if (scRank <= 4) OrbitSfx.Play("winmid", 1f);
                        else OrbitSfx.PlayPitch("win", 0.9f, 1f + (7 - scRank) * 0.06f);
                        OrbitSfx.Play("coin", 0.7f); game.creditPulse = 1;
                        ScBurst(cc, Mathf.RoundToInt(16 + 170 * scPow * scPow), 180 + 280 * scPow, 300, new Color(1f, 0.87f, 0.58f), SweepGame.Amber, new Color(1f, 0.96f, 0.78f));
                        scBannerT = now; if (scRank <= 5) scShakeT = now; if (scRank <= 3) scFlashT = now;
                        if (scRank <= 3)
                        {
                            for (int i = 0; i < (scRank == 0 ? 280 : scRank == 1 ? 150 : scRank == 2 ? 70 : 35); i++) scParts.Add((new Vector2(Random.value * vw, -10 - Random.value * 300), new Vector2((Random.value - 0.5f) * 40, 120 + Random.value * 120), 3.5f, i % 2 == 0 ? new Color(1f, 0.87f, 0.58f) : SweepGame.Amber, 4 + Random.value * 3, 120));
                        }
                    }
                    else { OrbitSfx.PlayPitch("tick", 0.6f, 0.7f); if (sim.ScratchText != null) { scBackT = Time.unscaledTime; OrbitSfx.Play("supply", 0.6f); } }   // 🎟 11-13 꽝 · 다시 긁기 — 표가 돌아오는 게 보이게 (todo-content ⑱)
                }
            }
            // 아래 — 사기 · 다 긁기 · 결과 · 표값
            bool can = sim.ScratchLeft > 0;                                    // 🎟 11-07 공짜 표만
                        string buyTxt = can ? "<size=15>" + Loc.T("이 표 긁기") + " · " + Loc.T("공짜") + "</size>" : "<size=15>" + Loc.T("공짜 표 없음") + "</size>";
            var bb = new Rect(r.center.x - 130, r.yMax - 50, 260, 36);          // 🎟 11-07 밤 사장님 「표 긁기 단추 가운데 · Space 로 넘어가게」
            bool space = ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Space; if (space) ev.Use();
            string spT = " <size=11><color=#8a7f9a>Space</color></size>";
            if (scGrid != null && !scDone)
            {
                if (Bt(bb, Loc.T("<size=14>한 번에 다 긁기</size>") + spT, btnC) || space) for (int c = 0; c < ScCells; c++) for (int b = 0; b < ScCols * ScRows; b++) scCoat[c, b] = true;
            }
            else if (scDone)
            {   // 다 긁은 뒤 — 다음 표(미리보기)로
                if (Bt(bb, Loc.T("<size=15>다음 표 보기</size>") + spT, btnC) || space) { scGrid = null; scDone = false; scRank = -1; scBannerTxt = null; scBulkTxt = null; OrbitSfx.Play("tick", 0.6f); }
                if (scBulkTxt != null && scRank < 0) Lbl(new Rect(r.x + 20, r.yMax - 50, 260, 36), "<size=12><color=#f3c8ff>" + scBulkTxt + "</color></size>", label);
            }
            else
            {   // 미리보기 — 사면 바로 이 표 (10-18 사장님 「다른 거 보기는 없애도 될 듯」 · 넘기기 단추 뺌)
                if (can && sim.ScratchLeft >= 2 && Bt(new Rect(r.x + 20, r.yMax - 50, 190, 36), "<size=13>" + Loc.T("공짜 표 전부") + " · " + sim.ScratchLeft + Loc.T("장") + "</size>", btnC)) ScratchAll();   // 🎟 11-13 사장님 「공짜 복권 한 번에 다 까는 것」 (todo-content ⑲)
                bool paidBuy = !can && Bt(new Rect(r.x + 20, r.yMax - 50, 190, 36), "<size=13>" + Loc.T("표 구매") + " · " + KNum.Fmt(sim.ScratchPrice) + "</size>", S.cash >= sim.ScratchPrice ? btnC : btnOffC) && S.cash >= sim.ScratchPrice;   // 💸 돈 내고 사기 — 왼쪽 아래 따로 (Space 로는 안 산다)
                if (Bt(bb, buyTxt + (can ? spT : ""), can ? btnC : btnOffC) && can || space && can || paidBuy)
                {
                    var pk = sim.NextPeek; scGrid = sim.ScratchBuy(out scWin, paidBuy); scCoat = new bool[ScCells, ScCols * ScRows]; scDone = false; scGot = 0; scRank = -1; scBannerTxt = null; scBulkTxt = null; scPeek = -1;
                    foreach (int c in pk) for (int b = 0; b < ScCols * ScRows; b++) scCoat[c, b] = true;   // 보고 산 칸은 열린 채로
                    OrbitSfx.Play("buy", 0.5f);
                }
            }
            // 10-26 사장님 결정 8A — 맨 아래 결과 줄 뺌 (가운데 번쩍 · 표 아래 띠와 같은 말을 세 번 했다) · 다시 긁기 문구도 표 아래 띠로
            string pr = sim.ScratchLeft > 0 ? Loc.T("공짜 표 ") + sim.ScratchLeft + Loc.T("장") : Loc.T("공짜 표는 황금 잔해 · 가게에서");   // 10-21 4:3 에서 「다음 장 / 5953억 3427만」으로 끊겼다 · 위 단위 하나만
            bool allBtn = can && sim.ScratchLeft >= 2;   // 「공짜 표 전부 · N장」 단추가 장수를 말한다
            if (!allBtn) Lbl(new Rect(r.center.x + 142, r.yMax - 60, 200, 52), "<size=11><color=#c8bcd4>" + pr + "</color></size>", small);   // 11-07 밤 단추가 가운데로 와 그 오른쪽에
            float bk = Time.unscaledTime - scBackT;   // 🎟 11-13 돌려받은 표 — 카드에서 「공짜 표 N장」 쪽으로 날아간다
            if (bk < 0.9f)
            {
                float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(bk / 0.6f)); var to = new Vector2(r.center.x + 170, r.yMax - 34);
                var p = Vector2.Lerp(card.center, to, t) + new Vector2(0, -80 * Mathf.Sin(t * Mathf.PI)); float sz = Mathf.Lerp(64, 18, t), al = bk < 0.6f ? 1 : 1 - (bk - 0.6f) / 0.3f;
                GUI.color = new Color(1f, 0.7f, 0.86f, al); GUI.DrawTexture(new Rect(p.x - sz / 2, p.y - sz * 0.35f, sz, sz * 0.7f), white); Frame(new Rect(p.x - sz / 2, p.y - sz * 0.35f, sz, sz * 0.7f), new Color(1f, 0.87f, 0.58f, al), 1.5f); GUI.color = Color.white;
                if (bk > 0.55f) Lbl(new Rect(to.x - 30, to.y - 44, 60, 24), "<size=16><b><color=#ffdf95>+1</color></b></size>", center);
            }
        }
        float lpFlip = -9;
        /// <summary>🎟 아직 안 산 다음 표 — 은박 아홉 칸 중 미리 보이는 칸(1 · 투시경이면 2)만 그림이 보인다</summary>
        void LottoPreview(float gx, float gy, float cw, float ch, float gap)
        {
            var cells = sim.NextCells; var pk = sim.NextPeek;
            float fl = Mathf.Clamp01((Time.unscaledTime - lpFlip) / 0.18f);   // 넘길 때 살짝 번쩍
            for (int c = 0; c < ScCells; c++)
            {
                var cr = new Rect(gx + (c % 3) * (cw + gap), gy + (c / 3) * (ch + gap), cw, ch);
                GUI.color = new Color(0.23f, 0.06f, 0.2f); GUI.DrawTexture(new Rect(cr.x - 3, cr.y - 3, cr.width + 6, cr.height + 6), white);
                bool open = System.Array.IndexOf(pk, c) >= 0;
                if (open)
                {
                    GUI.color = new Color(0.44f, 0.83f, 0.91f); GUI.DrawTexture(new Rect(cr.x - 5, cr.y - 5, cr.width + 10, cr.height + 10), white);
                    GUI.color = new Color(1f, 0.97f, 0.93f); GUI.DrawTexture(cr, white); GUI.color = Color.white;
                    int sym = cells[c];
                    if (sym == SweepSim.ScratchStar) Lbl(new Rect(cr.x, cr.y + 4, cr.width, cr.height - 24), "<size=36><color=#7a4ad8>★</color></size>", center);
                    else { var ic = scIcon[Mathf.Clamp(sym, 0, scIcon.Length - 1)]; if (ic != null) { float isz = Mathf.Min(cr.width, cr.height) * 0.62f * ScIconK(ic); GUI.DrawTexture(new Rect(cr.center.x - isz / 2, cr.center.y - isz / 2 - 7, isz, isz), ic, ScaleMode.ScaleToFit); } }
                    Lbl(new Rect(cr.x, cr.yMax - 19, cr.width, 18), "<size=10><color=#5a2050>" + (sym == SweepSim.ScratchStar ? Loc.T("와일드") : SweepSim.ScratchSym[sym]) + "</color></size>", center);
                    var tg = new Rect(cr.x + 2, cr.y + 2, 52, 15); GUI.color = new Color(0.44f, 0.83f, 0.91f); GUI.DrawTexture(tg, white); GUI.color = Color.white;
                    Lbl(new Rect(tg.x, tg.y - 2, tg.width, tg.height + 4), Loc.T("<size=10><color=#0d2a33>미리보기</color></size>"), center);
                }
                else
                {
                    GUI.color = new Color(0.77f, 0.77f, 0.81f); GUI.DrawTexture(cr, white);
                    GUI.color = new Color(1, 1, 1, 0.08f); for (float yy = cr.y + 3; yy < cr.yMax; yy += 6) GUI.DrawTexture(new Rect(cr.x, yy, cr.width, 2), white);
                    GUI.color = Color.white; Lbl(cr, "<size=22><color=#8d8d99>?</color></size>", center);
                }
                if (fl < 1) { GUI.color = new Color(1, 1, 1, 0.5f * (1 - fl)); GUI.DrawTexture(cr, white); GUI.color = Color.white; }
            }
        }
        string ScPrize(int k)
        {
            double m = sim.ScratchMoney(k);
            switch (k)
            {
                case 0: return Loc.T("판 벌이 × ") + SweepSim.ScratchK[k] * (sim.Lv("l_jack") > 0 ? 3 : 1) + " = " + KNum.Fmt(m) + Loc.T(" + 부품");
                case 2: return Loc.T("가게 부품 1 무료");
                case 5: return Loc.T("다음 판 화력 +30%");
                case 6: return Loc.T("다음 판 연료 +10초");
                default: return Loc.T("판 벌이 × ") + SweepSim.ScratchK[k] * (k <= 1 && sim.Lv("l_jack") > 0 ? 3 : 1) + " = " + KNum.Fmt(m);   // 10-31 잭팟은 1 · 2등만 (ScratchMoney)
            }
        }

        // ✍ 대출 계약서 — 누르면 바로가 아니라, 계약서를 펼치고 서명란에 직접 그어 서명 → 「승인」 도장 → 돈 (사장님 09-23)
        double pendLoan; bool pendPay; float signT = -1; readonly List<Vector2> signPts = new List<Vector2>(); float signLen; bool signing;
        public void TestSign() { signPts.Clear(); for (int i = 0; i < 30; i++) signPts.Add(new Vector2(vw / 2 - 150 + i * 9, 360 + Mathf.Sin(i * 0.9f) * 18)); signLen = 300; signT = Time.unscaledTime; }   // 에디터 시험용
        public void RequestLoan(double amt, bool payBill)
        {
            if (amt <= 0) return;
            pendLoan = System.Math.Ceiling(amt); pendPay = payBill; signT = -1; signPts.Clear(); signLen = 0; signing = false;
            loanOpen = true; OrbitSfx.Play("tick", 0.6f, 0.05f, 0.02f);
        }
        /// <summary>✍ 서명란 — 마우스로 그은 길이가 140 을 넘으면 쾅 (대출 서류 · 고용 계약이 같이 쓴다 · 11-09 같던 두 벌을 하나로)</summary>
        void SignInput(Rect sa, ref float signAt, bool centerHint)
        {
            var ev = Event.current;
            if (ev.type == EventType.MouseDown && ev.button == 0 && sa.Contains(ev.mousePosition)) { signing = true; signPts.Add(new Vector2(-1, -1)); signPts.Add(ev.mousePosition); ev.Use(); }
            else if (ev.type == EventType.MouseDrag && signing)
            {
                var q = new Vector2(Mathf.Clamp(ev.mousePosition.x, sa.x, sa.xMax), Mathf.Clamp(ev.mousePosition.y, sa.y, sa.yMax));
                var last = signPts[signPts.Count - 1];
                if ((q - last).sqrMagnitude > 4) { signLen += (q - last).magnitude; signPts.Add(q); if (signPts.Count % 6 == 0) OrbitSfx.Play("tick", 0.15f, 0.04f, 0.3f); }
                ev.Use();
            }
            else if (ev.type == EventType.MouseUp && signing)
            {
                signing = false; ev.Use();
                if (signLen > 140) { signAt = Time.unscaledTime; OrbitSfx.Play("clank", 0.9f); }   // 쾅 — 도장
            }
            if (signPts.Count == 0) Lbl(new Rect(sa.x, sa.y + 22, sa.width, 24), Loc.T("<color=#4a3f2a>마우스로 그어 서명</color>"), centerHint ? PaperBodyC() : paperBody);
        }
        void SignInk() { for (int i = 1; i < signPts.Count; i++) if (signPts[i - 1].x >= 0 && signPts[i].x >= 0) Line(signPts[i - 1], signPts[i], new Color(0.1f, 0.14f, 0.35f), 2.6f); }
        /// <summary>🔴 「승인」 도장 — 0.18초 동안 2.2배에서 쾅 내려앉는다 · 화면 배율(GUI.matrix) 위에서 돌린다 (RotateAroundPivot 은 배율이 걸리면 자리가 어긋났다 · 10-02)</summary>
        void ApprovalStamp(float t0, Vector2 c)
        {
            float k2 = Mathf.Clamp01((Time.unscaledTime - t0) / 0.18f), sc = Mathf.Lerp(2.2f, 1f, k2);
            var m = GUI.matrix;
            GUI.matrix = m * Matrix4x4.TRS(c, Quaternion.Euler(0, 0, -14), new Vector3(sc, sc, 1)) * Matrix4x4.TRS(-c, Quaternion.identity, Vector3.one);
            GUI.color = new Color(0.78f, 0.14f, 0.12f, 0.85f * k2);
            GUI.DrawTexture(new Rect(c.x - 52, c.y - 52, 104, 104), texRing);
            GUI.DrawTexture(new Rect(c.x - 44, c.y - 44, 88, 88), texRing);
            Lbl(new Rect(c.x - 60, c.y - 20, 120, 40), Loc.T("<size=26><b><color=#c42420>승인</color></b></size>"), center);
            Lbl(new Rect(c.x - 60, c.y + 14, 120, 20), Loc.T("<size=10><color=#c42420>케슬러 금융</color></size>"), center);
            GUI.matrix = m; GUI.color = Color.white;
        }
        void Contract()
        {
            var S = sim.S;
            GUI.DrawTexture(new Rect(0, 0, vw, RefH), texDim);
            var r = new Rect(vw / 2 - 220, 56, 440, 470);
            GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(new Rect(r.x + 6, r.y + 8, r.width, r.height), white); GUI.color = Color.white;
            GUI.DrawTexture(r, texPaper);
            GUI.DrawTexture(new Rect(r.x + 20, r.y + 58, r.width - 40, 2), texInk);
            paperHead.fontSize = 24; Lbl(new Rect(r.x, r.y + 16, r.width, 36), Loc.T("대출 계약서"), PaperHeadC());
            paperSmall.fontSize = 11; Lbl(new Rect(r.x + 20, r.y + 62, r.width - 40, 18), Loc.T("채권자 케슬러 금융 · 채무자 주식회사 궤도 청소부 (") + sim.M.company + Loc.T("대)"), paperSmall);
            string[] k = { Loc.T("빌리는 오르브"), Loc.T("갚을 오르브"), Loc.T("갚는 법"), Loc.T("쓰는 곳") };
            string[] v = { KNum.Fmt(pendLoan), KNum.Fmt(pendLoan * sim.LoanMultNow) + "  (" + sim.LoanMultNow + Loc.T("배)"), CutTxt(Loc.T("판 수입의 30%가 자동으로")), pendPay ? Loc.T("청구서 즉시 납부") : Loc.T("오르브로 입금") };
            for (int i = 0; i < 4; i++)
            {
                float y = r.y + 92 + i * 34;
                paperBody.fontSize = 14; Lbl(new Rect(r.x + 30, y, 120, 24), k[i], paperBody);
                paperBody.fontSize = i < 2 ? 18 : 14; Lbl(new Rect(r.x + 150, y - (i < 2 ? 3 : 0), r.width - 180, 28), i < 2 ? "<b>" + v[i] + "</b>" : v[i], paperBody);
                GUI.color = new Color(0, 0, 0, 0.12f); GUI.DrawTexture(new Rect(r.x + 30, y + 27, r.width - 60, 1), white); GUI.color = Color.white;
            }
            paperBody.fontSize = 14;
            // 서명란 — 마우스로 그어 서명
            var sa = new Rect(r.x + 40, r.y + 250, r.width - 80, 100);
            GUI.color = new Color(0, 0, 0, 0.04f); GUI.DrawTexture(sa, white); GUI.color = Color.white;
            GUI.DrawTexture(new Rect(sa.x, sa.yMax - 22, sa.width, 2), texInk);
            paperSmall.fontSize = 11; Lbl(new Rect(sa.x, sa.yMax - 18, 200, 16), Loc.T("서명"), paperSmall);
            bool done = signT >= 0;
            if (!done) SignInput(sa, ref signT, false);
            SignInk();
            // 도장 — 쾅 찍히고 조금 뒤 돈이 들어온다
            if (done)
            {
                ApprovalStamp(signT, new Vector2(r.xMax - 110, r.y + 300));
                if (Time.unscaledTime - signT > 0.9f)
                {
                    bool ok = pendPay ? sim.LoanAndPay() : sim.TakeLoan(pendLoan);
                    if (ok) { OrbitSfx.Play("buy", 0.9f); game.creditPulse = 1; }
                    pendLoan = 0; signT = -1;
                    if (pendPay) loanOpen = false;
                }
            }
            else if (Bt(new Rect(r.xMax - 120, r.yMax - 52, 100, 34), Loc.T("취소"), btnOff)) { pendLoan = 0; if (pendPay) loanOpen = false; }
            if (!done) Lbl(new Rect(r.x + 20, r.yMax - 50, 260, 30), Loc.T("<size=11><color=#8a7f6a>서명하면 도장과 함께 입금</color></size>"), paperBody);
        }

        void LoanWin()
        {
            var S = sim.S;
            if (pendLoan > 0) { Contract(); return; }
            GUI.DrawTexture(new Rect(0, 0, vw, RefH), texDim);
            int logRows = S.loanLog == null || S.loanLog.Count == 0 ? 1 : Mathf.Min(8, S.loanLog.Count);
            var r = new Rect(vw / 2 - 280, 70, 560, Mathf.Max(340, 296 + logRows * 20));   // 10-26 내역 두 줄에도 440 이라 아래가 텅 비었다 → 내역 줄 수만큼
            GUI.color = new Color(0.05f, 0.06f, 0.09f, 0.99f); GUI.DrawTexture(r, white); GUI.color = Color.white;
            Frame(r, new Color(0.62f, 0.5f, 0.3f), 2);
            title.fontSize = 22; Lbl(new Rect(r.x, r.y + 12, r.width, 30), Loc.T("<color=#ffdf95>케슬러 금융 · 대출 창구</color>"), title);
            {   // 10-10 다듬기: 영어 부제가 창 테두리에 닿았다 — 창 폭 안으로 맞춤
                string sub = Loc.T("<size=12>받은 돈의 ") + sim.LoanMultNow + Loc.T("배 상환 · 빚이 있으면 판 수입의 ") + Mathf.RoundToInt((float)sim.CutRate * 100) + Loc.T("% 자동 차감</size>");   // 💳 11-08 「전으로」
                sub = sub.Replace("<size=12>", "").Replace("</size>", "");
                Lbl(new Rect(r.x + 24, r.y + 44, r.width - 48, 18), Fit(sub, 12, r.width - 48, center, 9), center);
            }
            // 숫자 셋
            float cx = r.x + 24, cw = (r.width - 48) / 3;
            string[] k = { Loc.T("갚을 빚"), Loc.T("대출 한도"), Loc.T("가진 오르브") };
            string[] v = { KNum.Fmt(S.debt), KNum.Fmt(sim.LoanCap), KNum.Fmt(S.cash) };
            for (int i = 0; i < 3; i++)
            {
                var cr = new Rect(cx + i * cw + 4, r.y + 72, cw - 8, 60);
                GUI.DrawTexture(cr, texCard);
                Lbl(new Rect(cr.x, cr.y + 4, cr.width, 20), "<size=11>" + k[i] + "</size>", center);
                Lbl(new Rect(cr.x, cr.y + 24, cr.width, 30), "<size=20><color=" + (i == 0 && S.debt > 0 ? "#ffb3a8" : "#ffdf95") + ">" + v[i] + "</color></size>", center);
            }
            // 받기 · 갚기 — 💳 11-08 사장님 「대출 전으로」 (부족분 · 한도까지)
            double shortBy = System.Math.Ceiling(sim.BillAmount - S.cash - 1e-6); bool shortPay = S.bill < SweepSim.Bills.Length && !sim.M.cleanReady && shortBy > 0 && shortBy <= sim.LoanCap;
            double quarter = shortPay ? shortBy : System.Math.Min(sim.LoanCap, System.Math.Ceiling(sim.BillAmount * 0.25));
            float by = r.y + 146;
            GUI.enabled = quarter > 0;
            if (Bt(new Rect(cx + 4, by, 160, 36), (shortPay ? Fit(Loc.T("부족분 +") + KNum.Fmt(quarter), 12, 152, center, 9) : quarter > 0 ? Loc.T("<size=12>대출 +") + KNum.Fmt(quarter) + "</size>" : Loc.T("<size=12>대출</size>")), btnC)) RequestLoan(quarter, shortPay);
            GUI.enabled = sim.LoanCap > 0;
            if (Bt(new Rect(cx + 172, by, 160, 36), (sim.LoanCap > 0 ? Loc.T("<size=12>한도까지 +") + KNum.Fmt(sim.LoanCap) + "</size>" : Loc.T("<size=12>한도까지</size>")), btnC)) RequestLoan(sim.LoanCap, false);
            GUI.enabled = S.debt > 0 && S.cash > 0;
            if (Bt(new Rect(cx + 340, by, 168, 36), (S.debt > 0 ? Loc.T("<size=12>빚 갚기 −") + KNum.Fmt(System.Math.Min(S.cash, S.debt)) + "</size>" : Loc.T("<size=12>갚을 빚 없음</size>")), btnC)) Repay();
            GUI.enabled = true;
            if (S.bill >= SweepSim.Bills.Length - 1) Lbl(new Rect(cx + 4, by + 38, 500, 20), Loc.T("<size=11><color=#ff9b8f>마지막 할부(완납)엔 대출 불가 · 직접 갚거나, 못 갚으면 파산</color></size>"), small);
            else
            {   // 11-01 받으면 늘어나는 빚을 단추마다 바로 아래에
                if (quarter > 0) Lbl(new Rect(cx + 4, by + 37, 160, 20), Loc.T("<size=11><color=#ffb3a8>빚 +") + KNum.Fmt(quarter * sim.LoanMultNow) + "</color></size>", center);
                if (sim.LoanCap > 0) Lbl(new Rect(cx + 172, by + 37, 160, 20), Loc.T("<size=11><color=#ffb3a8>빚 +") + KNum.Fmt(sim.LoanCap * sim.LoanMultNow) + "</color></size>", center);
                Lbl(new Rect(cx + 340, by + 37, 168, 20), Fit(Loc.T("<color=#8a93a3>한도 = 청구서 − 남은 원금</color>"), 11, 164, center, 8), center);
            }
            // 내역
            float hy = by + 64;
            Lbl(new Rect(cx + 4, hy - 2, 300, 22), Loc.T("내역"), label);
            GUI.DrawTexture(new Rect(cx + 4, hy + 20, r.width - 56, 1), texBar);
            var log = S.loanLog;
            if (log == null || log.Count == 0) Lbl(new Rect(cx + 4, hy + 28, 400, 18), Loc.T("<size=12>아직 없음</size>"), small);
            else
                for (int i = 0; i < 8 && i < log.Count; i++)
                {
                    var e = log[log.Count - 1 - i];
                    string what = e.kind == 0 ? Loc.T("<color=#ffdf95>대출 +") + KNum.Fmt(e.amt) + Loc.T("</color>  → 빚 +") + KNum.Fmt(e.amt * sim.LoanMultNow)
                                : e.kind == 1 ? Loc.T("<color=#6fcf97>판 수입에서 상환 −") + KNum.Fmt(e.amt) + "</color>"
                                : Loc.T("<color=#6fcf97>직접 상환 −") + KNum.Fmt(e.amt) + "</color>";
                    Lbl(new Rect(cx + 4, hy + 26 + i * 20, 90, 18), Loc.T("<size=11>출동 ") + e.run + "</size>", small);
                    Lbl(new Rect(cx + 96, hy + 26 + i * 20, 420, 18), "<size=12>" + what + "</size>", label);
                }
            if (Bt(new Rect(r.xMax - 110, r.yMax - 44, 96, 32), Loc.T("닫기"), btnC)) loanOpen = false;
        }

        /// <summary>🔴 갚을 수 있으면 창 가운데에 크게 — 사장님이 돈 357 을 들고 30짜리 첫 청구서를 안 갚으셨다 (09-23 첫 플레이)</summary>

        /// <summary>귀환 직후 2.6초 — 창 가운데에 크게 (§9-1)</summary>







    
        // ✍ 청소선 할부 계약서 — 새 회사마다 (10-02 사장님 「사은품 주식」 · 시안 XbhugR76DmgJ5myAa7iz41)
        // 처음 회사: 윤 대리 첫 인사 끝 → 계약서 (마우스로 그어 서명) → pro2. 파산 뒤: re1 → 계약서 ([서명] 단추 한 번) → re2.
        // 종이 · 도장 = 대출 계약서와 같다. 서명하면 사은품 주식이 오른쪽 [증권] 탭으로 날아간다.
        bool hireOpen, hireStamp2; float hireSignT = -1; int hireCo = -1;
        /// <summary>🔴 11-10 우리 회사 도장 — 네모 인감 · 0.15초 동안 1.8배에서 쾅</summary>
        void CompanySeal(float t0, Vector2 c)
        {
            float k2 = Mathf.Clamp01((Time.unscaledTime - t0) / 0.15f), sc = Mathf.Lerp(1.8f, 1f, k2);
            var m = GUI.matrix;
            GUI.matrix = m * Matrix4x4.TRS(c, Quaternion.Euler(0, 0, 6), new Vector3(sc, sc, 1)) * Matrix4x4.TRS(-c, Quaternion.identity, Vector3.one);
            var col = new Color(0.78f, 0.14f, 0.12f, 0.9f * k2);
            Frame(new Rect(c.x - 34, c.y - 34, 68, 68), col, 3); Frame(new Rect(c.x - 28, c.y - 28, 56, 56), col, 1);
            GUI.color = new Color(1, 1, 1, k2); Lbl(new Rect(c.x - 34, c.y - 26, 68, 52), Loc.T("<size=15><b><color=#c42420>궤도\n청소부</color></b></size>"), center);
            GUI.matrix = m; GUI.color = Color.white;
        }
        public void TestHire(bool stamped = false) { sim.S.hired = false; hireOpen = true; hireSignT = -1; signPts.Clear(); signLen = 0; signing = false; if (stamped) { for (int i = 0; i < 30; i++) signPts.Add(new Vector2(vw / 2 - 150 + i * 9, 375 + Mathf.Sin(i * 0.9f) * 18)); hireSignT = Time.unscaledTime; } }   // 에디터 시험용
        public void TestHireClose() { hireOpen = false; hireSignT = -1; signPts.Clear(); sim.S.hired = true; }   // 에디터 시험용 — 잘림 검사가 계약서를 닫는다
        bool HireTrigger()
        {
            var S = sim.S;
            if (S.hired) return false;
            if (S.runs > 0 || S.bill > 0) { S.hired = true; return false; }   // 옛 저장 — 이미 일하던 회사는 건너뛴다
            if (flow != 2) return false;
            if (hireOpen) return true;
            if (!sim.M.flags.Contains("g:yoon0")) return false;                 // 첫 인사(pro)가 먼저 — RadioBox 가 띄운다
            if (sim.M.company > 1 && hireCo != sim.M.company) { hireCo = sim.M.company; DlgStart("re1", true); return true; }
            hireOpen = true; hireSignT = -1; signPts.Clear(); signLen = 0; signing = false; OrbitSfx.Play("tick", 0.6f, 0.05f, 0.02f);
            return true;
        }
        void HireWin()
        {
            bool quick = sim.M.company > 1;
            GUI.DrawTexture(new Rect(0, 0, vw, RefH), texDim);
            var r = new Rect(vw / 2 - 220, RefH / 2 - 236, 440, 472);   // 10-29 사은품 안내를 서명 칸 바로 아래로 옮기며 빈 아래쪽(48)을 줄이고 가운데로
            GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(new Rect(r.x + 6, r.y + 8, r.width, r.height), white); GUI.color = Color.white;
            GUI.DrawTexture(r, texPaper);
            GUI.DrawTexture(new Rect(r.x + 20, r.y + 58, r.width - 40, 2), texInk);
            paperHead.fontSize = 24; Lbl(new Rect(r.x, r.y + 16, r.width, 36), Loc.T("청소선 할부 계약서"), PaperHeadC());
            paperSmall.fontSize = 11; Lbl(new Rect(r.x + 20, r.y + 62, r.width - 40, 18), Loc.T("채권자 케슬러 금융 · 채무자 주식회사 궤도 청소부 (") + sim.M.company + Loc.T("대)"), paperSmall);
            string[] k = { Loc.T("물건"), Loc.T("청구서"), Loc.T("완납 시") };
            string[] v = { SweepSim.Ships[sim.Ship].name + Loc.T(" 1척"), SweepSim.Bills.Length + Loc.T("장 · 첫 장 ") + SweepSim.Bills[0].t + " " + KNum.Fmt(sim.BillAmount), Loc.T("청소선 소유권 이전") };
            for (int i = 0; i < 3; i++)
            {
                float y = r.y + 90 + i * 32;
                paperBody.fontSize = 14; Lbl(new Rect(r.x + 30, y, 110, 24), k[i], paperBody);
                Lbl(new Rect(r.x + 140, y, r.width - 170, 24), Fit(v[i], 15, r.width - 170, paperBody, 11), paperBody);
                GUI.color = new Color(0, 0, 0, 0.12f); GUI.DrawTexture(new Rect(r.x + 30, y + 26, r.width - 60, 1), white); GUI.color = Color.white;
            }
            // 사은품 — 빨간 테
            const int giftN = 1;                                                // 🎟 11-07 주식 끔 — 사은품은 공짜 복권 세 장 (한 줄)
            var gb = new Rect(r.x + 30, r.y + 196, r.width - 60, 30 + 22 * giftN);
            GUI.color = new Color(0.62f, 0.5f, 0.3f); Frame(gb, GUI.color, 1); GUI.color = Color.white;   // 11-01 빨간 굵은 테가 상환 조건보다 셌다
            paperSmall.fontSize = 12; Lbl(new Rect(gb.x + 10, gb.y + 6, gb.width - 20, 18), Loc.T("<color=#7a5f30>계약 사은품</color>"), paperSmall);
            paperBody.fontSize = 14; Lbl(new Rect(gb.x + 10, gb.y + 26, 200, 20), Loc.T("공짜 복권"), paperBody); Lbl(new Rect(gb.x + 10, gb.y + 26, gb.width - 20, 20), Loc.T("3장"), PaperBodyR());
            // 날인 — 11-10 사장님 「싸인 말고 도장으로」: 날인 자리를 한 번 누르면 회사 도장 쾅 → 0.3초 뒤 케슬러 금융 승인 도장 (처음 회사 · 파산 뒤 같게)
            var sa = new Rect(r.x + 40, r.y + 316, r.width - 80, 100);
            bool done = hireSignT >= 0;
            var seal = new Vector2(sa.x + 70, sa.y + 40);
            GUI.color = new Color(0, 0, 0, 0.04f); GUI.DrawTexture(sa, white); GUI.color = Color.white;
            GUI.DrawTexture(new Rect(sa.x, sa.yMax - 22, sa.width, 2), texInk);
            paperSmall.fontSize = 11; Lbl(new Rect(sa.x, sa.yMax - 18, 200, 16), Loc.T("채무자 날인"), paperSmall);
            if (!done)
            {
                bool hov = sa.Contains(Event.current.mousePosition); float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
                GUI.color = new Color(0.78f, 0.14f, 0.12f, hov ? 0.75f : 0.25f + 0.25f * pulse); GUI.DrawTexture(new Rect(seal.x - 36, seal.y - 36, 72, 72), texRing); GUI.color = Color.white;
                Lbl(new Rect(seal.x - 50, seal.y - 12, 100, 24), Loc.T("<size=13><color=#8a3a30>(인)</color></size>"), center);
                if (Bt(sa, GUIContent.none, GUIStyle.none)) { hireSignT = Time.unscaledTime; hireStamp2 = false; OrbitSfx.Play("clank", 0.9f); }
                Lbl(new Rect(sa.x, sa.yMax + 8, sa.width, 30), Loc.T("<size=11><color=#8a7f6a>도장 날인 시 공짜 복권 지급</color></size>"), PaperBodyC());
            }
            else CompanySeal(hireSignT, seal);
            if (done)
            {
                ApprovalStamp(hireSignT + 0.3f, new Vector2(r.xMax - 110, r.y + 360));
                if (!hireStamp2 && Time.unscaledTime - hireSignT > 0.3f) { hireStamp2 = true; OrbitSfx.Play("clank", 0.9f); }
                if (Time.unscaledTime - hireSignT > 1.3f)
                {
                    sim.SignHire();
                    hireOpen = false; hireSignT = -1; signPts.Clear(); game.Save();
                    OpeningStart(quick);   // 🌱 10-27 오프닝 — 끝나면 사은품 주식 · 윤 대리 대사 (OpeningEnd)
                }
            }
        }
}
}
