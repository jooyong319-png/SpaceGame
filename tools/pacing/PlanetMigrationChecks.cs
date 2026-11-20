using System;
using SalvageRun.Orbit.Sim;

// 🪐 11-14 행성 12 → 15 저장 이관 — 옛 저장 모양(planetV 0 · 청구서 12장 기준 · 순위 비트 12)을 만들어 불러 본다
static class PlanetMigrationChecks
{
    static int OldBits(params int[] orbits) { int p = 0; foreach (int o in orbits) p |= 1 << o; return p; }
    static int OldRankMask(int upTo) => (1 << (upTo + 1)) - 1;   // 옛 순위 0..upTo
    static SweepState Old(int bill, int planets, int frontOld)
    {
        var s = new SweepState { planetV = 0, billV = 0, bill = bill, planets = planets, orbit = SweepSim.OEarth, cash = 1000, billDue = 3, runs = 40 };
        s.voyageVersion = 1; s.voyageArrivalMask = OldRankMask(frontOld);
        s.regionalRecoveryVersion = 1; s.regionalRecoveryMask = OldRankMask(frontOld);
        s.expeditionVersion = 2; s.expeditionWork = new double[SweepSim.OldPlanetCount];
        s.gateDownAt = frontOld;
        return s;
    }

    static int Nb(int old15) => SweepSim.NewBillOf(old15, out _);   // 🧾 11-19 옛 15장 번호 → 할부 차수 (BillsMigrate)
    public static void Run(Action<string> fail)
    {
        int E = SweepSim.OEarth, Mo = SweepSim.OMoon, Ma = SweepSim.OMars, B = SweepSim.OBelt, J = SweepSim.OJupiter, Sa = SweepSim.OSaturn, U = SweepSim.OUranus, N = SweepSim.ONeptune;
        // ① 소행성대가 최전선 · 정비비(옛 4장째)까지 냄 → 다음은 새 청구서 「광구 임차료」 · 관문은 케레스로
        {
            var sim = new SweepSim(Old(4, OldBits(E, Mo, Ma, B), 3), null, 1);
            if (sim.Frontier != 3) fail($"① 최전선 {sim.Frontier} (기대 3 소행성대)");
            if (sim.S.bill != Nb(4)) fail($"① 할부 {sim.S.bill} (기대 {Nb(4)} · 옛 4장)");
            if ((sim.S.planets & (1 << SweepSim.OCeres)) != 0) fail("① 케레스가 미리 열림");
            sim.S.orbit = B; if (!sim.GateReady) fail("① 소행성대 관문 준비 안 됨");
            if (SweepSim.OrbitOrder[sim.Rank + 1] != SweepSim.OCeres) fail("① 소행성대 다음이 케레스가 아님");
            if (sim.S.planetV != SweepSim.PlanetsV) fail("① 판 표시 안 바뀜");
        }
        // ② 목성이 최전선 · 옛 4장 (목성 청구서 미납) → 케레스는 지나온 것: 비트 · 청구서 5(보험료) · 도착 비트
        {
            var sim = new SweepSim(Old(4, OldBits(E, Mo, Ma, B, J), 4), null, 2);
            if ((sim.S.planets & (1 << SweepSim.OCeres)) == 0) fail("② 케레스 비트 안 켜짐");
            if (sim.Frontier != SweepSim.RankOf(J)) fail($"② 최전선 {sim.Frontier} (기대 목성 {SweepSim.RankOf(J)})");
            if (sim.S.bill != Nb(4)) fail($"② 할부 {sim.S.bill} (기대 {Nb(4)} · 실제 납부 4장)");
            if (sim.S.voyageArrivalMask != (1 << 6) - 1) fail($"② 도착 비트 {sim.S.voyageArrivalMask} (기대 0..5)");
            if (sim.S.gateDownAt != SweepSim.RankOf(J)) fail($"② 관문 기록 순위 {sim.S.gateDownAt}");
            if (!sim.BillClockRunning) fail("② 청구서 시계가 멈춤");
        }
        // ③ 목성 청구서까지 냄(옛 5장) · 목성 최전선 → 다음은 「빙하 시추 환경부담금」 · 목성 관문 → 유로파 · 기한 새로
        {
            var sim = new SweepSim(Old(5, OldBits(E, Mo, Ma, B, J), 4), null, 3);
            if (sim.S.bill != Nb(5)) fail($"③ 할부 {sim.S.bill} (기대 {Nb(5)} · 실제 납부 5장)");
            if (sim.S.billDue != SweepSim.Bills[sim.S.bill].due + sim.Lv("e_talk")) fail($"③ 기한 {sim.S.billDue} (새 할부 기한이어야)");
            if (sim.BillLeft <= 0 || sim.BillLeft > sim.BillFull) fail($"③ 남은 금액 {sim.BillLeft} / {sim.BillFull}");
            sim.S.orbit = J; if (!sim.GateReady || SweepSim.OrbitOrder[sim.Rank + 1] != SweepSim.OEuropa) fail("③ 목성 관문 → 유로파 아님");
        }
        // ④ 해왕성 최전선 · 옛 7장(할부 3차 미납) → 끼운 셋 모두 지나옴 · 청구서 10 (할부 3차)
        {
            var sim = new SweepSim(Old(7, OldBits(E, Mo, Ma, B, J, Sa, U, N), 7), null, 4);
            int all3 = (1 << SweepSim.OCeres) | (1 << SweepSim.OEuropa) | (1 << SweepSim.OTitan);
            if ((sim.S.planets & all3) != all3) fail("④ 끼운 행성 비트 빠짐");
            if (sim.Frontier != SweepSim.RankOf(N) || sim.Frontier != 10) fail($"④ 최전선 {sim.Frontier} (기대 10 해왕성)");
            if (sim.S.bill != Nb(7)) fail($"④ 할부 {sim.S.bill} (기대 {Nb(7)} · 실제 납부 7장)");
            if (sim.S.voyageArrivalMask != (1 << 11) - 1 || sim.S.regionalRecoveryMask != (1 << 11) - 1) fail($"④ 순위 비트 {sim.S.voyageArrivalMask} · {sim.S.regionalRecoveryMask}");
            if (sim.S.expeditionWork.Length != SweepSim.PlanetCount) fail("④ 인양 작업 배열 길이");
        }
        // ⑤ 다 갚음(12장) · 성간 도착 → 15장 · 항해 끝
        {
            var s = Old(12, SweepSim.AllPlanets & ((1 << SweepSim.OldPlanetCount) - 1), 11); s.voyageComplete = true;
            var sim = new SweepSim(s, null, 5);
            if (sim.S.bill != SweepSim.Bills.Length) fail($"⑤ 청구서 {sim.S.bill} (기대 {SweepSim.Bills.Length})");
            if (sim.Frontier != SweepSim.LastRank) fail($"⑤ 최전선 {sim.Frontier}");
            if (!sim.S.voyageComplete) fail("⑤ 항해 끝 표시 사라짐");
        }
        // ⑥ 두 번 불러도 그대로 · 새 저장은 이관 안 함 · 지난 회사 기록(파산한 청구서 번호)
        {
            var m = new SweepMeta(); m.history.Add(new PastCompany { company = 1, bill = 4, runs = 30 }); m.history.Add(new PastCompany { company = 2, bill = 6, runs = 50 });
            var sim = new SweepSim(Old(5, OldBits(E, Mo, Ma, B, J), 4), m, 6);
            int b1 = sim.S.bill; var again = new SweepSim(sim.S, sim.M, 7);
            if (again.S.bill != b1) fail($"⑥ 두 번째 불러오기에서 청구서 {b1} → {again.S.bill}");
            if (m.history[0].bill != Nb(4) || m.history[1].bill != Nb(6)) fail($"⑥ 지난 회사 기록 {m.history[0].bill} · {m.history[1].bill} (기대 {Nb(4)} · {Nb(6)})");
            var fresh = new SweepSim(new SweepState { bill = 4, planets = OldBits(E, Mo, Ma, B) }, null, 8);
            if (fresh.S.bill != 4) fail("⑥ 새 저장(planetV 1)이 이관됨");
        }
        Console.WriteLine("   옛 저장 다섯 모양 (소행성대 · 목성 미납 · 목성 납부 · 해왕성 · 완납) · 두 번 불러오기 · 지난 회사 기록");
    }
}
