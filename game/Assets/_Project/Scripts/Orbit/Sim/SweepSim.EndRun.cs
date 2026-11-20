using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        void OpenGateNext() { if (S.gateNext <= 0) return; int nx = S.gateNext; S.gateNext = 0; if (PlanetNode[nx] != null) { int pn = NodeIx[PlanetNode[nx]]; if (S.lv[pn] <= 0) S.lv[pn] = 1; } PlanetBought(nx); }
        public SweepRun LastRun;                                              // 🛰 10-17 막 끝난 판 — 관문을 깨면 EndRun 안에서 다음 행성 Preview() 가 R 을 새것으로 바꿔, 결산이 빈 판(벌이 0 · 공로주 없음)을 읽었다
        void EndRun()
        {
            var r = R; LastRun = r; S.inRun = false;
            if (Trial) { r.over = true; Emit(SwEv.RunEnd); return; }            // 🎯 시험 사격 — 결산 · 기한 · 추첨 없이 끝 (게임이 저장째 되돌린다)
            ChainPay();                                                        // 판이 끝나도 남은 연쇄 보너스는 준다
            r.over = true; M.totalRuns++;
            if (r.clean)
            {
                M.won = true; Audit("ending"); M.cleanReady = false; M.legend++;                   // ★ 전설 경력
                M.history.Add(new PastCompany { company = M.company, bill = S.bill, runs = S.runs, minutes = (M.playSeconds - S.startedAt) / 60, won = true });
                Mark("clean");                                                  // 📍 진행 기록
                AddNews("clean");
                Emit(SwEv.Won);
                return;
            }
            if (M.endless)
            {   // ∞ 무한 궤도 — 판이 끝날 때마다 한 층 아래로
                string fee = EndFeeName; M.depth++; if (M.depth > M.bestDepth) M.bestDepth = M.depth; EndSectorNews();   // 🌌 11-14 유지비 이름은 막 끝난 판의 구역 것
                if (S.endBill <= 0) EndBillStart();                               // ∞ 옛 저장 — 유지비 시작
                else if (--S.endDue <= 0)
                {   // ∞ 11-08 유지비 청구서 — 자동 납부 · 못 내면 무한 궤도 끝
                    double amt = EndBillAmount;
                    if (S.endWaive) { S.endWaive = false; S.endDue = EndEvery; Emit(SwEv.Pop, EX, EY - 140, 0, 4, fee + Loc.T(" 면제 · 심연 관문")); }   // 🕳 알림 하나만 (GPT)
                    else if (S.cash >= amt) { S.cash -= amt; Spend.bill += amt; S.endDue = EndEvery; Emit(SwEv.Pop, EX, EY - 140, 0, 4, fee + Loc.T(" 납부 −") + KFmt(amt)); }
                    else { S.endFail = true; Emit(SwEv.Pop, EX, EY - 140, 0, 6, fee + Loc.T(" 미납 · 무한 궤도 끝")); AddNews(null, Loc.T("무한 궤도 ") + M.depth + Loc.T("층에서 멈춤"), Loc.T("케슬러 유지비 청구서를 내지 못했다. 최고 기록 ") + M.bestDepth + Loc.T("층.")); }
                }
                if (M.depth % 5 == 0) { S.keys++; AddNews(null, Loc.T("무한 궤도 ") + M.depth + Loc.T("층 · 심연 보급"), Loc.T("깊은 궤도에서 낡은 코어 하나가 떠올랐다. (코어 +1)")); }
            }
            double ir = 0.02 * Lv("e_save") + (FamT(FamMoney) >= 2 ? 0.02 : 0); if (ir > 0) { r.interest = Math.Min(r.Earned, Math.Floor(S.cash * ir)); S.cash += r.interest; Audit("interest", r.interest); }   // 🧬 돈 2단계 +2%
            if (S.bill < Bills.Length)
            {
                if (BillAmount <= 0) FinishBill();              // 압류 딱지로 다 갚았다
                else if (!S.overdue && BillClockRunning)
                {
                    S.billDue--;
                    if (S.bill == 1 && S.billDue == Bills[1].due / 2) MerchantDue();   // 🧳 11-19 긴 2차 할부는 기한 가운데에도 상인
                    if (S.billDue <= 0) { S.overdue = true; S.overRuns = 0; Emit(SwEv.Overdue); }   // 납부일 — 갚거나 · 대출받아 갚거나 · 파산 (연체 이자 · 추심은 없앴다)
                }
                else if (S.overdue) S.overRuns++;
            }
            if (r.cut > 0) LogLoan(1, r.cut);
            S.lastClaw = r.earnClaw; S.lastDrone = r.earnDrone; S.lastBlast = r.earnBlast; S.runEarn.Add(r.earnClaw + r.earnDrone + r.earnBlast); if (S.runEarn.Count > 6) S.runEarn.RemoveAt(0); S.lastBroke = r.broke; S.lastChain = r.chainBest;
            S.lastContract = 0;   // 의뢰 없음 (11-09 의뢰 코드 삭제 · 저장 필드는 그대로)
            LottoDraw();                                                // 🎱 추첨 날이면
            if (!R.clean && R.Earned > 0) S.runAvg = S.runAvg <= 0 ? R.Earned : S.runAvg * 0.6 + R.Earned * 0.4;   // 💰 가게 값 기준
            if (!R.clean && R.dmgDone > 0) S.dmgAvg = S.dmgAvg <= 0 ? R.dmgDone : S.dmgAvg * 0.6 + R.dmgDone * 0.4;
            S.gateFrac = 1;                                                  // 🛰 한 판 안에 못 부수면 다음 판엔 다시 가득 (09-26 사장님)
            if (Rank == Frontier) foreach (var g in r.junk) if (g.sig == GateSig && !g.dead && GateReady) r.gateEndHp += g.hp;
            if (!AbyssRun && !M.endless && S.gateMax > 0 && ++S.gateFails > (Frontier == 1 ? 8 : GateCrackAfter) && (Frontier == 1 && S.bill >= 1 || Frontier >= PassedGateFrom)) { S.gateMax = Math.Max(1, S.gateMax * GateCrackK); S.gateLines = 0; }   // 11-20 달 관문 반복 실패는 8판 뒤 균열 · 다른 행성 규칙 유지
            PurchaseOptions(out r.affordableEnd, out r.cheapestEnd);
            AdvanceExpedition(r);
            Audit("run_end", r.Earned, "interest=" + r.interest.ToString(System.Globalization.CultureInfo.InvariantCulture) + ";towCount=" + r.towCollected + ";towValue=" + r.towValue.ToString(System.Globalization.CultureInfo.InvariantCulture));
            SalvageRunReward();
            GearSettleRunDrops();
            OpenGateNext();
            S.rolls = 0;
            ShopRunEnd(r);                                                   // 🧳 11-15 예약된 상인 도착 · 머무는 중이면 진열 새로 (SweepSim.Shop.cs)
            CheckClean();                                               // 판 수입에서 떼어 빚을 다 갚았을 수도
            RollContract();
            Emit(SwEv.RunEnd);
        }

    }
}
