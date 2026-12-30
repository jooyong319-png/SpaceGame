using System;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        public const int IncomeHistoryLength = 6;
        const double EarthArmorValue = 160;
        const double MinimumGateFraction = .02;

        void FinishFlightStats(SweepRun run)
        {
            run.over = true;
            M.totalRuns++;
            S.brokeAll += run.broke;
            S.chainAll = Math.Max(S.chainAll, run.chainBest);
        }

        void EndRun()
        {
            if (!R.clean && !LastGateCleared && P53BeforeEnd()) return;

            var run = R;
            ClearSignature();
            ClearBossProjectiles();
            DroneHomeBlast();
            ChainPay();
            FinishFlightStats(run);
            if (Lv("x_cash") > 0)
                CreditBonus(run, Math.Floor(run.Earned * .2));

            if (run.clean)
            {
                FinishCleanup(run);
                return;
            }

            PayContract(run);
            PayInterest(run);
            P53EndRewards();

            // 지원금과 장갑 회수금은 다른 보상의 계산 기준에 넣지 않는다.
            var gate = GateJunk;
            PayEarthRewards(run, gate);

            // 행성을 열면 Preview()가 R을 교체한다. 그 전에 출동 기록과 실입금액을 확정한다.
            RecordRun(run);
            // PlanetBought replaces R and increments Frontier. Use the launch site, even for
            // the final gate, which sets cleanReady without opening another orbit.
            if (run.launchGate != null && run.launchGate.dead && !M.endless && (S.gateNext > 0 || M.cleanReady))
            {
                int rank = Array.IndexOf(OrbitOrder,run.launchOrbit);
                if (rank >= 0 && !M.flags.Contains("broadcast:gate:"+rank)) M.pendingEpisode = rank+1;
            }
            if (M.endless) SettleEndlessFloor(run);
            else AdvanceGate(gate);
            S.pendingRadio = M.pendingEpisode == 0 ? DockStory.AfterRun(S, M, Array.IndexOf(OrbitOrder,run.launchOrbit)) : null;
            S.rolls = 0;
            RollContract();
            CheckKeepsakes(run);
            Emit(SwEv.RunEnd);
        }

        void FinishCleanup(SweepRun run)
        {
            S.earnedAll += Math.Max(0, S.cash - run.launchCash);
            M.won = true;
            M.awaitingSignOff = true;
            M.cleanReady = false;
            M.pendingEpisode = 0;
            S.pendingRadio = null;
            M.legend++;
            M.history.Add(new PastCompany
            {
                company = M.clone,
                reached = Frontier,
                runs = S.runs,
                minutes = (M.playSeconds - S.startedAt) / 60,
                won = true
            });
            AddNews("clean");
            CheckKeepsakes(run);
            Emit(SwEv.Won);
        }

        void CreditBonus(SweepRun run, double amount)
        {
            S.cash += amount;
            run.bonus += amount;
        }

        void PayContract(SweepRun run)
        {
            var contract = CurContract;
            if (!contract.HasValue) return;

            var goal = contract.Value;
            int progress = ContractProgress(run);
            run.contractText = goal.text;
            run.contractTarget = goal.target;
            run.contractProg = Math.Min(progress, goal.target);
            if (progress < goal.target) return;

            // 기존 정산에서 의뢰 성공 시 bonus 표시값은 의뢰 금액으로 교체한다.
            run.contractOk = true;
            run.bonus = Math.Ceiling(run.Earned * (.25 + .1 * Lv("e_quest")));
            S.cash += run.bonus;
        }

        void PayInterest(SweepRun run)
        {
            int level = EffectLevel("e_save");
            if (level <= 0) return;
            double interest = Math.Min(run.Earned, Math.Floor(S.cash * .02 * level));
            run.interest = interest * (Lv("x_compound") > 0 ? 2 : 1);
            S.cash += run.interest;
        }

        void PayEarthRewards(SweepRun run, Junk gate)
        {
            if (Frontier != 0 || M.endless) return;
            if (S.runs == 1 && Lv("c_pow") == 0)
            {
                run.firstGrant = Math.Max(0, TileCost(NodeIx["c_pow"]) - S.cash);
                CreditBonus(run, run.firstGrant);
            }

            // One more funded choice on Earth, only after salvaging something.
            if (S.runs == 2 && run.launchGate == null && run.broke > 0 &&
                Lv("c_pow") > 0 && Lv("c_rad") == 0 && Lv("c_fuel") == 0)
            {
                double firstChoice = Math.Min(TileCost(NodeIx["c_rad"]), TileCost(NodeIx["c_fuel"]));
                run.refitGrant = Math.Max(0, firstChoice - S.cash);
                CreditBonus(run, run.refitGrant);
            }

            // 첫 도전에서 줄인 본체 체력만 보상한다. 격파 시에는 관문 보상만 지급한다.
            if (gate == null || !GateUp || S.gateRuns != BossAttemptRuns || S.gateNext != 0) return;
            double lost = Math.Max(0, S.gateFrac - HullFraction(gate));
            run.armorSalvage = Math.Floor(EarthArmorValue * lost);
            CreditBonus(run, run.armorSalvage);
        }

        void RecordRun(SweepRun run)
        {
            run.payout = Math.Max(0, S.cash - run.launchCash);
            S.earnedAll += run.payout;
            CompletedRun = run;
            S.lastClaw = run.earnClaw;
            S.lastDrone = run.earnDrone;
            S.lastBlast = run.earnBlast;
            S.runEarn.Add(run.payout);
            if (S.runEarn.Count > IncomeHistoryLength) S.runEarn.RemoveAt(0);
            S.lastBroke = run.broke;
            S.lastChain = run.chainBest;
            S.lastContract = run.contractText == null ? 0 : run.contractOk ? 1 : 2;

            // 관문 보상 산정에는 실입금액이 아닌 수거 수익의 이동평균을 사용한다.
            S.runAvg = UpdateRunAverage(S.runAvg, run.Earned);
            S.dmgAvg = UpdateRunAverage(S.dmgAvg, run.dmgDone);
        }

        static double UpdateRunAverage(double average, double value)
        {
            if (value <= 0) return average;
            return average <= 0 ? value : average * .6 + value * .4;
        }

        void AdvanceGate(Junk gate)
        {
            if (gate != null && S.gateNext <= 0)
                S.gateFrac = Math.Max(MinimumGateFraction, HullFraction(gate));

            if (S.gateNext > 0)
            {
                int next = S.gateNext;
                S.gateNext = 0;
                int planet = NodeIx[PlanetNode[next]];
                if (S.lv[planet] <= 0) S.lv[planet] = 1;
                PlanetBought(next);
                S.gateRuns = BossAttemptRuns;
                S.gateWait = PreparationRuns;
            }
            else if (HasGate)
            {
                if (S.gateWait > 0)
                {
                    S.gateWait--;
                    // RecordRun already captured the old orbit. Show the boss destination now.
                    if (S.orbit != LaunchOrbit) Preview();
                }
                else if (R.launchGate != null) SpendBossAttempt();
            }
            if (!HasGate) M.cleanReady = true;
        }

        void SpendBossAttempt()
        {
            if (--S.gateRuns > 0) return;
            S.dead = true;
            SettleTapes();
            Emit(SwEv.GameOver, 0, 0, M.clone, BossRank, "#" + M.clone);
        }
    }
}
