using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🧾 우주선 할부 6장 — 스킬 창 윗줄 덩어리 · 납부 창 · 납부 연출 (사장님 승인 시안 bills-ux.html v2 「최소 덩어리판」 11-20)
    //    사장님 「청구서 다 내면 완납하고 우주선이 내 것」 · 「횟수 확 줄이고 확실하게 위협적」 · 「언제든 조금씩 낼 수 있게」 · 「스킬창 쪽이 너무 뭐가 많다 느껴지면 안 됨」 (11-20)
    //    덩어리 = 「N차 할부 · 남은 금액 · 남은 판」 + 납부 단추 + 색 경고 하나뿐 · 자세한 건 납부 창 · 다 내면 도장 · 지분 칸 · 6차는 우주선 그림
    public partial class SweepHud
    {
        public bool billOpen;                                                  // 납부 창
        double billAmt; bool billDrag; int billFor = -1;                        // 고른 금액 · 막대 끄는 중 · 어느 차수에서 고른 값인가
        float billFxT0 = -99, billPartT0 = -99; int billFxN, billFxSfx, billLoanSeen = -1; bool billFxLoan; double billFxNext, billFxDebt; int billFxDue;
        static readonly Color BlRed = new Color(1f, 0.42f, 0.37f), BlLoanEdge = new Color(0.73f, 0.47f, 0.16f);
        const string HRed = "ff6b5e";
        bool BillFxOn => Time.unscaledTime - billFxT0 < BillFxLen;
        float BillFxLen => billFxN >= SweepSim.Bills.Length ? 7f : 4f;
        bool BillUp => billOpen || BillFxOn;

        // ───────────────────────── 상태
        /// <summary>0 여유 · 1 모자람 예상(주황) · 2 기한 가까움(진한 주황) · 3 위험(빨강) — 시안 fcInfo 그대로 (모자람 = 가진 돈 + 최근 벌이 × 남은 판 − 남은 금액)</summary>
        int BillLevel(out double shortBy)
        {
            shortBy = 0; var S = sim.S;
            if (S.bill >= SweepSim.Bills.Length || sim.M.cleanReady || sim.M.endless) return 0;
            if (S.overdue) { shortBy = System.Math.Max(0, sim.BillLeft - S.cash); return shortBy > 0 ? 3 : 2; }
            double fc = sim.BillForecastCash; if (fc >= 0) return 0;
            shortBy = -fc; int left = sim.BillRunsLeft;
            return left <= 1 && shortBy > 0.2 * sim.BillLeft ? 3 : left <= 2 ? 2 : 1;
        }
        static string BlRuns(int n) => Loc.En && n == 1 ? "1 run left" : n + Loc.T("판 남음");   // 「4판」 → 「4판 남음」 (검토 a11 11-22)
        static string BlNum(double v) => KNum.ShortDec(System.Math.Max(0, v));
        double BlMax => System.Math.Floor(System.Math.Min(sim.S.cash, System.Math.Ceiling(sim.BillLeft)));
        double BlSnap(double a) { double m = BlMax; if (a >= m) return m; double u = sim.BillLeft >= 1e6 ? 1e4 : 1; return System.Math.Max(0, System.Math.Floor(a / u) * u); }
        bool BlLoanOk => sim.S.overdue && sim.S.cash < sim.BillLeft && sim.LoanCap > 0 && sim.BillLeft - sim.S.cash <= sim.LoanCap;

        public void TestBillPick(double k) { billFor = sim.S.bill; billAmt = BlSnap(sim.BillLeft * k); }   // 에디터 캡처용
        public void TestBillPay(double amt) => BillPayNow(amt);                    // 에디터 캡처용
        void BillOpenWin()
        {
            if (sim.S.bill >= SweepSim.Bills.Length || sim.M.cleanReady || sim.M.endless) return;
            billOpen = true; billDrag = false; OrbitSfx.Play("tick", 0.6f);
            if (billFor != sim.S.bill || billAmt <= 0) { billFor = sim.S.bill; billAmt = BlSnap(sim.BillLeft * (sim.S.overdue ? 1 : 0.25)); }
        }
        void BillPayNow(double amt)
        {
            var S = sim.S; int b0 = S.bill; double c0 = S.cash;
            if (amt <= 0 || !sim.PayPart(amt)) { OrbitSfx.Play("clank", 0.35f, 0.05f, 0f); return; }
            double paid = c0 - S.cash;
            skSpentTxt = "-" + KNum.ShortDec(paid); skSpentT = Time.unscaledTime;
            billOpen = false; billDrag = false; billFor = -1; billAmt = 0;
            if (S.bill == b0) { billPartT0 = Time.unscaledTime; OrbitSfx.Play("buy", 0.8f, 0.01f, 0.1f); }   // 다 냈으면 BillPaid 이벤트가 완납 연출을 연다 (OnBillPaid)
        }
        /// <summary>완납 — OnBillPaid 에서 (정비고 · 조종실 · Space 꾹 · 대출 어디서 냈든)</summary>
        void BillFxStart(int n)
        {
            var S = sim.S;
            billFxLoan = billLoanSeen >= 0 && S.loanN > billLoanSeen; billLoanSeen = S.loanN;
            billFxN = n; billFxT0 = Time.unscaledTime; billFxSfx = 0; billOpen = false;
            billFxNext = sim.BillFull; billFxDue = S.billDue; billFxDebt = sim.DebtLeft;
        }
        /// <summary>⌨ 납부 창 Esc · Enter / 연출 넘기기 — 썼으면 true</summary>
        bool BillKeys(UnityEngine.InputSystem.Keyboard kb)
        {
            if (kb == null) return BillUp;
            if (BillFxOn)
            {
                if (Time.unscaledTime - billFxT0 > 0.8f && (kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) billFxT0 = -99;
                return true;
            }
            if (!billOpen) return false;
            if (kb.escapeKey.wasPressedThisFrame) billOpen = false;
            else if (kb.enterKey.wasPressedThisFrame && !kb.altKey.isPressed && billAmt > 0) BillPayNow(billAmt);
            return true;
        }

        /// <summary>할부 덩어리 첫 줄 — 「N차 할부 [오르브]금액 · 남은 판」 · 금액 앞 빈칸에 오르브 아이콘 · 영어 「Inst. 4 8B」 붙어 보임도 이 빈칸으로 (검토 skills-s05 11-22) · post 가 null 이면 글자만</summary>
        void BlChipLine(Rect a, string pre, string post, int size, float w, GUIStyle st, int min, Rect box, bool mid)
        {
            const string gap = "    ";   // 아이콘 들어갈 빈칸 (작은 아이콘 · 7칸은 글자가 상자를 넘었다)
            string body = post == null ? pre : pre + gap + post;
            int s = size; for (; s > min; s--) if (st.CalcSize(new GUIContent("<size=" + s + ">" + body + "</size>")).x <= w) break;   // Fit 과 같은 줄이기 · 고른 크기로 아이콘 자리를 잰다
            string t = "<size=" + s + ">" + body + "</size>";
            Lbl(a, t, st); ProbeIn(box, a, t, st);
            if (post == null) return;
            float wx = st.CalcSize(new GUIContent("<size=" + s + ">x</size>")).x;
            float wa = st.CalcSize(new GUIContent("<size=" + s + ">" + pre + "x</size>")).x;
            float wb = st.CalcSize(new GUIContent("<size=" + s + ">" + pre + gap + "x</size>")).x;
            float si = s * 0.8f, ico = si * 1.4f, gx = a.x + st.padding.left + (wa - wx), gw = wb - wa;
            float cy = mid ? a.center.y : a.y + st.CalcSize(new GUIContent(t)).y / 2;
            OrbIco(gx + (gw - ico) / 2 + si * 0.4f, cy - si * 0.5f, si);   // OrbIco 그림 = x-0.4s ~ x+s · 빈칸 가운데에
        }

        // ───────────────────────── 스킬 창 윗줄 — 작은 덩어리 하나
        bool BillChipShown => !sim.M.endless;
        const float BillChipW = 212;
        void BillChip(Rect r, bool modal)
        {
            var S = sim.S; bool done = S.bill >= SweepSim.Bills.Length || sim.M.cleanReady;
            if (!S.overdue) billLoanSeen = S.loanN;
            double sh = 0; int lv = done ? 0 : BillLevel(out sh);
            bool hov = !modal && r.Contains(Mp);
            Color bg = lv == 3 ? new Color(0.165f, 0.086f, 0.094f) : lv == 2 ? new Color(0.227f, 0.165f, 0.063f) : lv == 1 ? new Color(0.165f, 0.13f, 0.07f) : SkPanel;
            Color edge = lv == 3 ? BlRed : lv >= 1 ? SkAmber : done || hov ? SkGold : SkLine;
            float pe = Time.unscaledTime - billPartT0;
            SkRect(r, bg, edge, 1);
            if (pe < 0.9f) { float a = 1 - pe / 0.9f; Frame(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(SkGold.r, SkGold.g, SkGold.b, a), 2); }   // 일부 납부 — 금테 한 번
            string hx = lv == 3 ? HRed : lv >= 1 ? HAmber : done ? HGold : HInk;
            string l1hx = lv == 3 ? "ffd6d0" : lv >= 1 ? "ffe2b0" : HInk;   // 첫 줄(차수 · 금액 · 기한)은 바탕색과 같은 계열이면 묻혀 밝게 · 둘째 줄 모자람만 경고색 (검토 bills-01 · 02 · 02b 3차 11-22)
            var pb = new Rect(r.xMax - 50, r.y + 7, 44, r.height - 14);
            float tx = r.x + 10, tw = (done ? r.xMax - 10 : pb.x - 6) - tx;
            string l1pre = done ? Col(HGold, Loc.T("할부 완납") + " · " + Loc.T("우주선 지분") + " 6/6") : Col(lv >= 1 ? l1hx : HInk, string.Format(Loc.T("{0}차 할부"), S.bill + 1));
            string l1post = done ? null : Col(lv >= 1 ? l1hx : HInk, "<b>" + BlNum(sim.BillLeft) + "</b>") + Col(lv >= 1 ? l1hx : HInk, " · " + (S.overdue ? "<b>" + Loc.T("납부일") + "</b>" : BlRuns(sim.BillRunsLeft)));   // 금액 앞엔 오르브 아이콘 (BlChipLine · 검토 skills-s05 11-22)
            string l2 = !done && lv >= 1 && sh > 0 ? "<b>" + Col(hx, S.overdue ? string.Format(Loc.T("모자람 {0}"), BlNum(sh)) + " · " + (BlLoanOk ? Loc.T("대출로 충당") : Loc.T("파산 위기")) : string.Format(Loc.T("모자람 예상 {0}"), BlNum(sh))) + "</b>" : "";   // 납부일 = 지금 모자란 돈(남은 금액 - 보유) · 눌렀을 때 결과 · 평소 = 벌이까지 셈한 예상 (검토 bills-02 · 02b 11-22)
            var textBox = new Rect(tx, r.y, tw, r.height);
            if (l2.Length > 0) { var a = new Rect(tx, r.y, tw + 4, 23); var b = new Rect(tx, r.y + 20, tw + 4, 23); BlChipLine(a, l1pre, l1post, 14, tw, skL, 9, textBox, false); string t2 = Fit(l2, 12, tw, skL, 10); Lbl(b, t2, skL); ProbeIn(textBox, b, t2, skL); }
            else { var a = new Rect(tx, r.y, tw + 4, r.height); BlChipLine(a, l1pre, l1post, 14, tw, skLM, 9, textBox, true); }
            if (!done)
            {
                bool fill = lv >= 1;
                SkRect(pb, fill ? (lv == 3 ? BlRed : SkAmber) : new Color(0, 0, 0, 0), fill ? (lv == 3 ? BlRed : SkAmber) : hov ? SkGold : SkLine, 1);
                Lbl(pb, "<size=13><b>" + Col(fill ? HDark : HInk, Loc.T("납부")) + "</b></size>", skC);
                if (pe < 0.9f && !reduceMotion) BlStamp(new Vector2(r.center.x - 20, r.yMax + 15), Loc.T("일부 납부"), 12, SkGold, pe, -4, 0.4f, 1.25f);   // 작은 도장 · 칩 바로 아래 · 커지며 찍히면 칩 글자를 가려 처음 크기도 작게 (검토 bills-03b 3차 11-22)
            }
            if (!modal && !done && Bt(r, GUIContent.none, GUIStyle.none)) BillOpenWin();
        }

        // ───────────────────────── 납부 창
        void BillWin()
        {
            SkStyles();
            var S = sim.S;
            if (S.bill >= SweepSim.Bills.Length || sim.M.cleanReady) { billOpen = false; return; }
            if (billFor != S.bill) { billFor = S.bill; billAmt = BlSnap(sim.BillLeft * 0.25); }
            var ev = Event.current; var mp = Mp;
            Shade(new Color(0.02f, 0.03f, 0.06f, 0.72f));
            double full = System.Math.Max(1, sim.BillFull), left = sim.BillLeft, max = BlMax;
            if (billAmt > max) billAmt = max;
            int lv = BillLevel(out double sh); bool lastBill = S.bill >= SweepSim.Bills.Length - 1, loanOk = BlLoanOk;
            bool stuck = S.overdue && S.cash < left && !loanOk;
            float W = 440, H = 528 + (loanOk || stuck ? 36 : 0);   // 맨 아래 두 줄이 테에 걸리지 않게 여백 (검토 bills-03 11-22)
            var w = new Rect(ox + 480 - W / 2, Mathf.Max(8, (RefH - H) / 2), W, H);
            GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(new Rect(w.x + 6, w.y + 8, w.width, w.height), white); GUI.color = Color.white;
            SkRect(w, SkPanel, SkLine, 2);
            float x = w.x + 22, cw = w.width - 44, y = w.y + 14;
            // 머리
            Lbl(new Rect(x, y, cw, 26), "<size=18><b>" + Col(HInk, string.Format(Loc.T("{0}차 할부 납부"), S.bill + 1)) + "</b></size>", skL);
            Lbl(new Rect(x, y + 5, cw, 20), "<size=12>" + Col(HDim, Loc.T("언제든 조금씩")) + "</size>", skR);
            y += 34;
            // 지분 6칸 · 대출 n/3
            Lbl(new Rect(x, y, 220, 23), "<size=13>" + Col(HInk, Loc.T("우주선 지분") + " " + S.bill + "/6") + "</size>", skL);
            BlSlots(new Rect(x, y + 21, 0, 15), 30, 15, 5, S.bill, (float)((full - left) / full), -1, 0, false);
            {
                float dx = x + cw;
                for (int k = 2; k >= 0; k--) { var d = new Rect(dx - 12, y + 3, 12, 12); bool f = k < sim.LoansUsed; GUI.color = f ? SkAmber : SkDim; GUI.DrawTexture(d, f ? texDisc : texRing); dx -= 17; }
                GUI.color = Color.white;
                Lbl(new Rect(x, y, dx - x - 2, 18), "<size=12>" + Col(HDim, Loc.T("대출")) + "</size>", skR);
                if (sim.DebtLeft > 0) Lbl(new Rect(x + 214, y + 21, cw - 214, 16), Fit(Col(HAmber, string.Format(Loc.T("대출금 {0} · 벌이의 {1}% 상환"), BlNum(sim.DebtLeft), Mathf.RoundToInt((float)sim.CutRate * 100))), 11, cw - 214, skR, 8), skR);   // 지분 칸(205) 오른쪽에만
            }
            y += 46;
            // 남은 금액 · 막대
            Lbl(new Rect(x, y + 8, cw, 20), "<size=14>" + Col(HDim, Loc.T("남은 금액")) + "</size>", skL);
            Lbl(new Rect(x, y, cw, 40), Fit("<b>" + Col(HInk, BlNum(left)) + "</b>", 28, cw - 120, skR, 16), skR);
            y += 38;
            var bar = new Rect(x, y, cw, 10); SkRect(bar, SkBox, SkLine, 1);
            float pPaid = (float)((full - left) / full), pNew = (float)(billAmt / full);
            SkFill(new Rect(bar.x + 1, bar.y + 1, (bar.width - 2) * pPaid, bar.height - 2), SkGold);
            SkFill(new Rect(bar.x + 1 + (bar.width - 2) * pPaid, bar.y + 1, (bar.width - 2) * Mathf.Min(pNew, 1 - pPaid), bar.height - 2), new Color(0.61f, 0.49f, 0.17f, 0.9f));
            y += 14;
            Lbl(new Rect(x, y, cw, 18), "<size=12>" + Col(HDim, string.Format(Loc.T("이미 낸 비율 {0}%"), Mathf.FloorToInt(pPaid * 100))) + "</size>", skL);
            Lbl(new Rect(x, y, cw, 18), "<size=12>" + (S.overdue ? "<b>" + Col(HRed, Loc.T("오늘 납부일")) + "</b>" : Col(HDim, string.Format(Loc.T("남은 출동 {0}판"), sim.BillRunsLeft))) + "</size>", skR);
            y += 22;
            // 예상
            string fc = lv == 0 ? Col(HDim, string.Format(Loc.T("여유 {0} · 이대로 완납"), BlNum(sim.BillForecastCash))) : (lv >= 2 ? "<b>" : "") + Col(lv == 3 ? HRed : HAmber, string.Format(Loc.T("이대로면 {0} 모자람"), BlNum(sh))) + (lv >= 2 ? "</b>" : "");
            if (S.overdue && sh <= 0) fc = Col(HAmber, Loc.T("오늘 납부일"));
            Lbl(new Rect(x, y, cw, 22), Fit(fc, 15, cw, skL, 11), skL);
            y += 30;
            SkFill(new Rect(x, y, cw, 1), SkLine); y += 8;
            Lbl(new Rect(x, y, cw, 18), "<size=12>" + Col(HDim, Loc.T("이번 납부 · 남은 금액 기준")) + "</size>", skL); y += 20;   // 아래 % 는 이번에 낼 몫 · 위 「이미 낸 비율」과 다른 말 (검토 bills-03 11-22)
            // 10% · 25% · 50% · 전부
            {
                double[] ps = { 0.1, 0.25, 0.5, 1 }; string[] pt = { "10%", "25%", "50%", Loc.T("전부") };
                float g = 8, bw = (cw - g * 3) / 4;
                for (int i = 0; i < 4; i++)
                {
                    var b = new Rect(x + i * (bw + g), y, bw, 34); double a = BlSnap(left * ps[i]);
                    bool on = billAmt > 0 && a == billAmt, hv = b.Contains(mp);
                    SkRect(b, on ? new Color(0.137f, 0.122f, 0.07f) : SkTile, on || hv ? SkGold : SkLine, 1);
                    Lbl(b, "<size=15><b>" + Col(on ? HGold : HInk, pt[i]) + "</b></size>", skC);
                    if (Bt(b, GUIContent.none, GUIStyle.none)) { billAmt = a; OrbitSfx.Play("tick", 0.45f); }
                }
                y += 44;
            }
            // 막대 — 끌어서 정함
            {
                var tr = new Rect(x + 6, y + 8, cw - 12, 8); var hit = new Rect(x - 4, y, cw + 8, 24);
                float k = max > 0 ? Mathf.Clamp01((float)(billAmt / max)) : 0;
                SkRect(tr, SkBox, SkLine, 1); SkFill(new Rect(tr.x + 1, tr.y + 1, (tr.width - 2) * k, tr.height - 2), SkGold);
                var kn = new Rect(tr.x + tr.width * k - 6, y + 3, 12, 18); SkRect(kn, new Color(1f, 0.9f, 0.62f), SkGold, 1);
                void SetK(float v) { v = Mathf.Clamp01((v - tr.x) / tr.width); billAmt = v >= 0.995f ? max : BlSnap(max * v); }
                if (Et == EventType.MouseDown && ev.button == 0 && hit.Contains(mp) && max > 0) { billDrag = true; SetK(mp.x); ev.Use(); }
                else if (Et == EventType.MouseDrag && billDrag) { SetK(mp.x); ev.Use(); }
                else if (EtRaw == EventType.MouseUp) billDrag = false;
                y += 30;
            }
            // 납부 금액 · 미리 보기
            Lbl(new Rect(x, y + 6, cw, 20), "<size=14>" + Col(HDim, Loc.T("납부 금액")) + "</size>", skL);
            Lbl(new Rect(x, y, cw, 36), Fit("<b>" + Col(HGold, BlNum(billAmt)) + "</b>", 24, cw - 120, skR, 14), skR);
            y += 34;
            void Row(string k, double v, string hex) { Lbl(new Rect(x, y, cw, 23), "<size=13>" + Col(HDim, k) + "</size>", skL); Lbl(new Rect(x, y, cw, 23), "<size=13>" + Col(hex, BlNum(v)) + "</size>", skR); y += 23; }
            Row(Loc.T("보유 돈"), S.cash, HInk);
            Row(Loc.T("내고 남는 돈"), S.cash - billAmt, HInk);
            Row(Loc.T("남는 할부 금액"), left - billAmt, left - billAmt <= 0.5 ? HGold : HInk);
            // 힌트 — 돈이 모자라면 낼 수 있는 만큼
            if (S.cash < left && billAmt >= max - 0.5) Lbl(new Rect(x, y + 2, cw, 18), Fit(Col(HAmber, string.Format(Loc.T("돈 부족 · 낼 수 있는 만큼 {0}까지"), BlNum(max))), 12, cw, skL, 9), skL);
            y += 24;
            // 취소 · 확인
            {
                float g = 10, b1 = (cw - g) / 3; var cr = new Rect(x, y, b1, 38); var okr = new Rect(x + b1 + g, y, cw - b1 - g, 38);
                bool hc = cr.Contains(mp), ok = billAmt > 0, ho = ok && okr.Contains(mp);
                SkRect(cr, hc ? SkTile : new Color(0, 0, 0, 0), hc ? SkCanEdge : SkLine, 1);
                Lbl(cr, "<size=15><b>" + Col(HDim, Loc.T("취소")) + "</b></size>", skC);
                if (Bt(cr, GUIContent.none, GUIStyle.none)) { billOpen = false; OrbitSfx.Play("tick", 0.45f); }
                SkRect(okr, ok ? (ho ? new Color(1f, 0.87f, 0.5f) : SkGold) : SkLowBtn, ok ? SkGold : SkLine, 1);
                string ot = ok ? (billAmt >= left - 0.5 ? string.Format(Loc.T("{0} 완납"), BlNum(billAmt)) : string.Format(Loc.T("{0} 납부 확인"), BlNum(billAmt))) : Loc.T("금액 선택");
                Lbl(okr, Fit("<b>" + Col(ok ? HDark : HDim, ot) + "</b>", 16, okr.width - 12, skC, 11), skC);
                if (ok && Bt(okr, GUIContent.none, GUIStyle.none)) BillPayNow(billAmt);
                y += 46;
            }
            // 납부일 — 대출로 완납 · 또는 파산만
            if (loanOk)
            {
                var lr = new Rect(x, y, cw, 30); bool hl = lr.Contains(mp);
                SkRect(lr, hl ? new Color(0.2f, 0.1f, 0.1f) : new Color(0, 0, 0, 0), BlRed, 1);
                Lbl(lr, Fit(Col(HRed, "<b>" + string.Format(Loc.T("대출로 완납 · 대출 {0}/3"), sim.LoansUsed + 1) + "</b>"), 14, cw - 12, skC, 10), skC);
                if (Bt(lr, GUIContent.none, GUIStyle.none)) { billOpen = false; RequestLoan(left - S.cash, true); }
                y += 36;
            }
            else if (stuck)
            {
                Lbl(new Rect(x, y + 4, cw, 22), Fit("<b>" + Col(HRed, lastBill ? Loc.T("6차는 대출 불가 · 못 내면 파산") : Loc.T("대출 3/3 소진 · 파산만 남음")) + "</b>", 14, cw, skC, 10), skC);
                y += 36;
            }
            // 다음 · 규칙 한 줄
            string nx = lastBill ? Loc.T("완납하면 우주선은 내 것") : string.Format(Loc.T("완납하면 다음 {0}차 할부 {1} · {2}판 안에 납부"), S.bill + 2, BlNum(System.Math.Round(SweepSim.Bills[S.bill + 1].m * sim.BillFull / System.Math.Max(1, SweepSim.Bills[S.bill].m))), SweepSim.Bills[S.bill + 1].due + sim.Lv("e_talk"));
            Lbl(new Rect(x, y, cw, 18), Fit(Col(HDim, nx), 12, cw, skL, 9), skL); y += 20;
            Lbl(new Rect(x, y, cw, 18), Fit(Col(HDim, lastBill ? Loc.T("6차는 대출 불가 · 못 내면 파산") : Loc.T("기한에 남으면 대출로 완납 · 대출 3번 소진 시 파산")), 12, cw, skL, 9), skL);
            if (Et == EventType.MouseDown && !w.Contains(mp)) { billOpen = false; ev.Use(); }   // 창 밖을 누르면 닫힘
            else if (ev.isMouse && w.Contains(mp)) ev.Use();
        }

        // ───────────────────────── 그림 조각
        /// <summary>지분 칸 n개 — paid 칸까지 금색 · 다음 칸은 낸 비율만큼 · newIdx 칸은 하얗게 번쩍인 뒤 금색으로 (tNew = 연출 시각)</summary>
        void BlSlots(Rect at, float sw, float sh, float gap, int paid, float curPct, int newIdx, float tNew, bool newLoan)
        {
            for (int i = 0; i < SweepSim.Bills.Length; i++)
            {
                var r = new Rect(at.x + i * (sw + gap), at.y, sw, sh);
                if (i == newIdx)
                {
                    float p = Mathf.Clamp01((tNew - 0.9f) / 0.8f);
                    Color c = p <= 0 ? SkBox : p < 0.4f ? Color.Lerp(SkBox, Color.white, p / 0.4f) : Color.Lerp(Color.white, SkGold, (p - 0.4f) / 0.6f);
                    if (p > 0 && p < 1) { GUI.color = new Color(SkGold.r, SkGold.g, SkGold.b, 0.6f * Mathf.Sin(p * Mathf.PI)); float gw = sw * 1.9f, gh = sh * 2.6f; GUI.DrawTexture(new Rect(r.center.x - gw / 2, r.center.y - gh / 2, gw, gh), texDisc); GUI.color = Color.white; }
                    SkRect(r, c, p > 0 && p < 0.6f ? Color.white : newLoan && p >= 1 ? BlLoanEdge : p > 0 ? SkGold : SkLine, 2);
                    if (newLoan && p >= 1) SkFill(new Rect(r.x + 2, r.yMax - 2 - sh * 0.18f, sw - 4, sh * 0.18f), BlLoanEdge);
                    if (tNew > 1.1f && tNew < 2.1f && !reduceMotion)
                    {   // 불꽃 열 개
                        float q = (tNew - 1.1f) / 0.9f;
                        GUI.color = new Color(SkGold.r, SkGold.g, SkGold.b, 1 - q);
                        for (int s = 0; s < 10; s++) { float an = s * 36 * Mathf.Deg2Rad, d = q * 70; GUI.DrawTexture(new Rect(r.center.x + Mathf.Cos(an) * d - 3, r.center.y + Mathf.Sin(an) * d - 3, 6, 6), white); }
                        GUI.color = Color.white;
                    }
                }
                else if (i < paid) SkRect(r, SkGold, SkGold, 1);
                else if (i == paid)
                {
                    SkRect(r, SkBox, SkGold, 1);
                    if (curPct > 0) SkFill(new Rect(r.x + 1, r.y + 1, (r.width - 2) * Mathf.Clamp01(curPct), r.height - 2), new Color(SkGold.r, SkGold.g, SkGold.b, 0.55f));
                }
                else SkRect(r, SkBox, SkLine, 1);
            }
        }
        /// <summary>도장 — 이중 테 · 기울기 · 쾅 (t = 찍은 뒤 초 · k = 크기 배수)</summary>
        void BlStamp(Vector2 c, string txt, int size, Color col, float t, float rot, float k = 1, float s0 = 2.6f)
        {
            if (t < 0) return;
            float s = 1, a = 1;
            if (!reduceMotion)
            {
                if (t < 0.33f) { float u = t / 0.33f; s = Mathf.Lerp(s0, 0.93f, u * u); a = u; }
                else if (t < 0.45f) s = Mathf.Lerp(0.93f, 1.04f, (t - 0.33f) / 0.12f);
                else if (t < 0.6f) s = Mathf.Lerp(1.04f, 1f, (t - 0.45f) / 0.15f);
            }
            string st = "<size=" + size + "><b>" + txt + "</b></size>";
            var sz = skC.CalcSize(new GUIContent(st)); float pw = sz.x + size * 1.1f * k + 8, ph = sz.y + size * 0.35f * k + 4;
            var r = new Rect(c.x - pw / 2, c.y - ph / 2, pw, ph);
            var m0 = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(s, s), c); GUIUtility.RotateAroundPivot(rot, c);
            Color cc = new Color(col.r, col.g, col.b, a);
            float bw = Mathf.Max(2, Mathf.Round(size / 12f));
            Frame(r, cc, bw); Frame(new Rect(r.x + bw * 2, r.y + bw * 2, r.width - bw * 4, r.height - bw * 4), cc, bw);
            GUI.color = new Color(1, 1, 1, a); Lbl(r, "<color=#" + Hex(col) + ">" + st + "</color>", skC); GUI.color = Color.white;
            if (!reduceMotion && t > 0.3f && t < 0.85f)
            {   // 찍힌 자리에서 퍼지는 테
                float q = (t - 0.3f) / 0.55f, e = 1 + 0.5f * q;
                var rr = new Rect(c.x - pw * e / 2, c.y - ph * e / 2, pw * e, ph * e); Frame(rr, new Color(col.r, col.g, col.b, 0.9f * (1 - q)), bw);
            }
            GUI.matrix = m0;
        }

        // ───────────────────────── 완납 연출 — 도장 · 지분 칸 · 6차는 우주선 그림
        void BillFxDraw()
        {
            if (!BillFxOn) return;
            SkStyles();
            float t = Time.unscaledTime - billFxT0, a = Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((BillFxLen - t) / 0.4f);
            int n = billFxN; bool fin = n >= SweepSim.Bills.Length; float cx = ox + 480;
            GUI.color = new Color(0.02f, 0.03f, 0.06f, 0.94f * a); GUI.DrawTexture(new Rect(-4, -oy - 4, vw + 8, RefH + oy * 2 + 8), white); GUI.color = Color.white;
            if ((billFxSfx & 1) == 0 && t > 0.3f) { billFxSfx |= 1; OrbitSfx.Play("clank", 0.8f, 0.02f, 0f); game.shake = Mathf.Max(game.shake, 0.08f); }
            var old = GUI.color; GUI.color = new Color(1, 1, 1, a);
            float Rv(float d) => Mathf.Clamp01((t - d) / 0.55f);                       // 아래에서 떠오르며 나타남
            void RvLbl(float d, Rect r, string s, GUIStyle st) { float p = Rv(d); if (p <= 0) return; GUI.color = new Color(1, 1, 1, a * p); Lbl(new Rect(r.x, r.y + 14 * (1 - p), r.width, r.height), s, st); GUI.color = new Color(1, 1, 1, a); }
            string stampTx = string.Format(Loc.T("{0}차 완납"), n);
            if (!fin)
            {
                BlStamp(new Vector2(cx, 190), stampTx, 46, billFxLoan ? SkAmber : SkGold, t, -6);
                float sw = 84, sg = 10, tot = sw * 6 + sg * 5; float p0 = Rv(0.5f);
                if (p0 > 0) { GUI.color = new Color(1, 1, 1, a * p0); BlSlots(new Rect(cx - tot / 2, 282 + 14 * (1 - p0), 0, 38), sw, 38, sg, n - 1, 0, n - 1, t, billFxLoan); GUI.color = new Color(1, 1, 1, a); }
                RvLbl(1.5f, new Rect(cx - 300, 336, 600, 36), "<size=20>" + Col(HInk, Loc.T("우주선 지분")) + "</size>  <size=30><b>" + Col(HGold, n.ToString()) + "</b></size><size=20>" + Col(HInk, "/6") + "</size>", skC);
                float ny = 386;
                if (billFxLoan) { RvLbl(1.7f, new Rect(cx - 320, ny, 640, 22), "<size=14>" + Col(HAmber, string.Format(Loc.T("대출 {0}/3 · 대출금 {1}은 벌이에서 조금씩 상환"), sim.LoansUsed, BlNum(billFxDebt))) + "</size>", skC); ny += 30; }
                if (Rv(2f) > 0) { GUI.color = new Color(1, 1, 1, a * Rv(2f)); SkFill(new Rect(cx - 200, ny + 4, 400, 1), SkLine); GUI.color = new Color(1, 1, 1, a); }
                RvLbl(2f, new Rect(cx - 320, ny + 14, 640, 30), "<size=15>" + Col(HDim, string.Format(Loc.T("다음 {0}차 할부"), n + 1)) + "</size>  <size=22><b>" + Col(HInk, BlNum(billFxNext)) + "</b></size>  <size=15>" + Col(HDim, "· " + string.Format(Loc.T("기한 {0}판"), billFxDue)) + "</size>", skC);
            }
            else
            {
                BlStamp(new Vector2(cx, 92), stampTx, 30, SkGold, t, -6);
                var tex = HullTex(Mathf.Clamp(sim.Ship, 0, HullName.Length - 1));
                var sr = new Rect(cx - 168, 116, 336, 210);
                if (tex != null)
                {
                    float rp = Mathf.Clamp01((t - 1.2f) / 1.6f), gp = Mathf.Clamp01((t - 2.8f) / 1f);
                    if (gp > 0) { float ga = gp < 0.4f ? gp / 0.4f * 0.9f : Mathf.Lerp(0.9f, 0.35f, (gp - 0.4f) / 0.6f); GUI.color = new Color(SkGold.r, SkGold.g, SkGold.b, ga * a); GUI.DrawTexture(new Rect(sr.x - 70, sr.y - 50, sr.width + 140, sr.height + 100), texDisc); }
                    GUI.color = new Color(0.17f, 0.23f, 0.35f, a); GUI.DrawTexture(sr, tex, ScaleMode.ScaleToFit);                   // 아직 남의 것 — 그림자
                    if (rp > 0)
                    {   // 아래에서부터 내 것으로 차오른다
                        GUI.color = new Color(1, 1, 1, a); GUI.DrawTextureWithTexCoords(new Rect(sr.x, sr.y + sr.height * (1 - rp), sr.width, sr.height * rp), tex, new Rect(0, 0, 1, rp));
                        if (rp < 1) { GUI.color = new Color(SkGold.r, SkGold.g, SkGold.b, a); GUI.DrawTexture(new Rect(sr.x + 20, sr.y + sr.height * (1 - rp) - 1, sr.width - 40, 2), white); }
                    }
                    GUI.color = new Color(1, 1, 1, a);
                    if ((billFxSfx & 2) == 0 && t > 2.8f) { billFxSfx |= 2; OrbitSfx.Play("supply", 0.9f); }
                }
                float sw = 60, sg = 8, tot = sw * 6 + sg * 5; float p0 = Rv(0.5f);
                if (p0 > 0) { GUI.color = new Color(1, 1, 1, a * p0); BlSlots(new Rect(cx - tot / 2, 362 + 14 * (1 - p0), 0, 26), sw, 26, sg, n - 1, 0, n - 1, t, billFxLoan); GUI.color = new Color(1, 1, 1, a); }
                RvLbl(0.9f, new Rect(cx - 300, 398, 600, 32), "<size=18>" + Col(HInk, Loc.T("우주선 지분")) + "</size>  <size=26><b>" + Col(HGold, "6") + "</b></size><size=18>" + Col(HInk, "/6") + "</size>", skC);
                RvLbl(3f, new Rect(cx - 320, 440, 640, 36), "<size=26><b>" + Col(HGold, Loc.T("이제 우주선은 내 것")) + "</b></size>", skC);
            }
            GUI.color = old;
            var all = new Rect(-4, -oy - 4, vw + 8, RefH + oy * 2 + 8);
            if (Bt(all, GUIContent.none, GUIStyle.none) && t > 0.8f) billFxT0 = -99;   // 누르면 넘김
        }
    }
}
