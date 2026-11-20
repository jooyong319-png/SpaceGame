using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // ───────────────────────── 궤도 셋 (§4-1)
        // 🪐 행성 다섯 — 궤도 자리 (09-23 사장님 「여러 행성을 청소해 주는 느낌」). 청구서를 갚으면 허가증이 팔리고, 돈 내고 연다
        // spin 궤도 도는 빠르기 · hp 잔해 체력 배율 · pull 안쪽으로 끌리는 힘(목성) · gap 띠 가운데 빈 틈(토성 두 겹 고리) · storm 모래 폭풍(화성, 화면만)
        public struct OrbitDef { public string name, desc; public double bi, bo, mult, att, spin, hp, pull, gap; public int sell; public bool storm, shard; public double[] mix; public int nMin, nMax; public int[] events; }
        public static readonly OrbitDef[] Orbits =
        {
            new OrbitDef { name = Loc.T("지구"), desc = Loc.T("기본 궤도"),                         bi = 150, bo = 296, mult = 1, att = 0.10, spin = 1,    hp = 1,   sell = 0,       mix = new double[] { 60, 22, 4, 2, 5, 4, 1.2 },  nMin = 127, nMax = 212,       events = new[] { 0, 1 } },
            new OrbitDef { name = Loc.T("달"),   desc = Loc.T("느린 궤도 · 금고 위성 많음"),       bi = 118, bo = 277, mult = 1.5, att = 0.15, spin = 0.6,  hp = 1.1, sell = 2,     mix = new double[] { 48, 22, 6, 9, 5, 4, 1.2 },  nMin = 144, nMax = 244,       events = new[] { 0, 3 } },
            new OrbitDef { name = Loc.T("화성"), desc = Loc.T("모래 폭풍 · 얼음 껍질"),             bi = 132, bo = 314, mult = 2.2, att = 0.25, spin = 1.1,  hp = 1.3, sell = 3,    storm = true, mix = new double[] { 48, 22, 12, 3, 5, 7, 1.5 }, nMin = 172, nMax = 316, events = new[] { 2, 1 } },
            new OrbitDef { name = Loc.T("목성"), desc = Loc.T("잔해를 안쪽으로 모으는 중력 · 장갑판"), bi = 188, bo = 357, mult = 4.5, att = 0.30, spin = 1.3,  hp = 1.6, sell = 5,  pull = 9, mix = new double[] { 40, 18, 10, 6, 5, 8, 2.5 }, nMin = 238, nMax = 392, events = new[] { 3, 4 } },
            new OrbitDef { name = Loc.T("토성"), desc = Loc.T("두 겹 고리 · 케이블 망"),            bi = 150, bo = 345, mult = 6.5, att = 0.30, spin = 0.9,  hp = 2.0, sell = 6, gap = 0.28, mix = new double[] { 38, 18, 8, 8, 5, 6, 3 }, nMin = 257, nMax = 415, events = new[] { 3, 4 } },
            new OrbitDef { name = Loc.T("소행성대"), desc = Loc.T("암석 무리 · 단단한 잔해 · 광석"),     bi = 140, bo = 330, mult = 3.2, att = 0.28, spin = 1.2,  hp = 1.45, sell = 4,   mix = new double[] { 44, 20, 12, 4, 5, 7, 2 },   nMin = 205, nMax = 350, events = new[] { 2, 3 } },
            new OrbitDef { name = Loc.T("천왕성"), desc = Loc.T("얼음 결정 · 부서지면 파편이 흩어짐"),   bi = 180, bo = 380, mult = 10, att = 0.35, spin = 0.8,  hp = 2.8, sell = 8, shard = true,   /* 10-17 사장님 「천왕성부터 쓰레기 쭉 모이는 것 빼고 다른 효과」 — 당김(pull 6) 대신 얼음 결정 */ mix = new double[] { 34, 18, 10, 9, 5, 8, 4 }, nMin = 280, nMax = 440, events = new[] { 3, 4 } },
            new OrbitDef { name = Loc.T("해왕성"), desc = Loc.T("초속 폭풍 · 무거운 잔해"),           bi = 175, bo = 390, mult = 15, att = 0.38, spin = 1.4,  hp = 3.8, sell = 10, storm = true, mix = new double[] { 32, 16, 10, 10, 5, 9, 5 }, nMin = 300, nMax = 460, events = new[] { 4, 3 } },
            new OrbitDef { name = Loc.T("카이퍼 벨트"), desc = Loc.T("태양계 끝 · 고대 탐사선 · 혜성"),   bi = 150, bo = 400, mult = 24, att = 0.40, spin = 0.6,  hp = 5.2, sell = 14, gap = 0.2, mix = new double[] { 30, 16, 10, 12, 5, 9, 6 }, nMin = 320, nMax = 480, events = new[] { 3, 4 } },
            new OrbitDef { name = Loc.T("오르트 구름"), desc = Loc.T("얼음 혜성 떼 · 단단하고 느림"),   bi = 155, bo = 410, mult = 24, att = 0.42, spin = 0.5,  hp = 7.2, sell = 18, mix = new double[] { 30, 16, 10, 12, 5, 9, 6 }, nMin = 320, nMax = 480, events = new[] { 3, 4 } },
            new OrbitDef { name = Loc.T("태양권 계면"), desc = Loc.T("태양풍이 부딪히는 경계 · 출렁이는 잔해"),   bi = 160, bo = 420, mult = 24, att = 0.44, spin = 1.6,  hp = 9.6, sell = 22, storm = true, mix = new double[] { 30, 16, 10, 12, 5, 9, 6 }, nMin = 320, nMax = 480, events = new[] { 3, 4 } },
            new OrbitDef { name = Loc.T("성간 공간"), desc = Loc.T("태양 빛이 닿지 않는 곳 · 드문드문하지만 값이 가장 큼"),   bi = 165, bo = 430, mult = 24, att = 0.46, spin = 0.4,  hp = 13, sell = 28, mix = new double[] { 30, 16, 10, 12, 5, 9, 6 }, nMin = 320, nMax = 480, events = new[] { 3, 4 } },
            // 🪐 11-14 행성 늘리기 2단계 — 새 행성 셋은 id 맨 뒤(12 · 13 · 14 · 저장 S.orbit · S.planets 비트 그대로) · 순위는 OrbitOrder 에서 중간에 끼움. 값은 앞뒤 행성 사이
            new OrbitDef { name = Loc.T("케레스"), desc = Loc.T("소행성대의 왜행성 · 보급 기지 · 얼음 연료 탱크"),   bi = 138, bo = 335, mult = 3.8, att = 0.29, spin = 1.0,  hp = 1.5, sell = 4,   mix = new double[] { 42, 20, 12, 5, 7, 7, 2 }, nMin = 220, nMax = 370, events = new[] { 0, 3 } },
            new OrbitDef { name = Loc.T("유로파"), desc = Loc.T("목성의 얼음 위성 · 균열 속 얼어붙은 금고"),   bi = 160, bo = 350, mult = 5.4, att = 0.30, spin = 0.8,  hp = 1.8, sell = 5,   mix = new double[] { 38, 18, 9, 8, 5, 6, 2.8 }, nMin = 248, nMax = 404, events = new[] { 3, 4 } },
            new OrbitDef { name = Loc.T("타이탄"), desc = Loc.T("토성의 짙은 대기 위성 · 메탄 폭풍 · 점화 구름"),   bi = 165, bo = 365, mult = 8, att = 0.33, spin = 0.7,  hp = 2.4, sell = 7, storm = true, mix = new double[] { 36, 18, 9, 8, 5, 10, 3.5 }, nMin = 268, nMax = 428, events = new[] { 4, 3 } },
        };
        public static readonly string[] EventNames = { Loc.T("연료 보급선"), Loc.T("충돌 사고"), Loc.T("파편 폭풍"), Loc.T("금고 호송대"), Loc.T("대충돌") };
        public static readonly string[] EventHint = { Loc.T("보급 셔틀이 위쪽을 지나감 · 연료통을 부수면 연료 충전"), Loc.T("오른쪽 위에 파편 30개 · 뭉쳤을 때 쓸면 연쇄"), Loc.T("큰 화물선이 고철 · 위성 · 금고를 뿌리며 지나감 · 길목 차단"), Loc.T("금고 위성 행렬 통과 · 놓치기 전에 격파"), Loc.T("오른쪽 위에 파편 60개 · 폭탄 위성 섞임") };   // 09-26 사장님 「뭐가 되는 건데?」
        public const double FuelIdle = 0.5, ShotFuel = 0.5, ClickFuel = 0.4; public static double VolleyFuel = 0;   // 11-18 C 전탄 연료 2초 → 0 (한 판 20초에 2초씩 빠져 쏘면 손해 · 봇 40씨앗: 쏘면 완납 +80분 · 공짜면 안 쏠 때와 비슷 · 사람도 안 쓰던 함정)   // ⛽ 연료 — 가만히 · 쏠 때(간격 비례) · 클릭 한 방 · 전탄
        bool TargetNear(double x, double y)
        {   // 조준점 근처에 부술 잔해가 있나 — 없으면 주 무기가 쉰다
            double lim = Ship == 2 ? HarpoonHop : Math.Max(Math.Max(ClawR, PickR), 30) + 24;   // 🏹 작살(욘두 화살)은 튀는 반경 안에 하나라도 있으면 찾아간다
            foreach (var d in R.junk) { if (d.dead || d.fade < 0.3) continue; double dx = d.x - x, dy = d.y - y; if (dx * dx + dy * dy < lim * lim) return true; }
            return false;
        }

        public static readonly int[] OrbitOrder = { 0, 1, 2, 5, 12, 3, 13, 4, 14, 6, 7, 8, 9, 10, 11 };   // 가까운 → 먼 (소행성대는 번호 5지만 화성과 목성 사이) · 11-14 케레스(12) 소행성대 뒤 · 유로파(13) 목성 뒤 · 타이탄(14) 토성 뒤
        // 🪐 11-13 행성 늘리기 1단계 — 행성 수 · 순위는 여기 상수로만. 행성을 끼울 땐 PlanetCount · OrbitOrder · 순위 표(BillK · RankHp · JunkDens · RegionIncome 등)만 바꾼다
        public const int PlanetCount = 15;                                        // 항로 행성 수 (= OrbitOrder 길이 = 청구서 수) · 11-14 12 → 15
        public const int OldPlanetCount = 12;                                     // 11-14 전 저장(행성 12 · 청구서 12)의 수 — 저장 이관(PlanetsMigrate)용
        /// <summary>🪐 11-14 옛 순위(행성 12) → 새 순위(행성 15). 끼운 자리: 4 케레스 · 6 유로파 · 8 타이탄</summary>
        public static int NewRankOf(int oldRank) => oldRank <= 3 ? oldRank : oldRank == 4 ? 5 : oldRank == 5 ? 7 : oldRank + 3;
        public static bool InsertedRank(int rank) => rank == 4 || rank == 6 || rank == 8;
        /// <summary>🪐 11-14 순위가 옛 줄의 어디쯤인지 (새 행성은 반 칸) — 값 배수 3^이 값 · 옛 행성 값 그대로</summary>
        public static readonly double[] RankPos = { 0, 1, 2, 3, 3.5, 4, 4.5, 5, 5.5, 6, 7, 8, 9, 10, 11 };
        /// <summary>🪐 11-14 낸 청구서 수 → 옛 12장 기준 수 (잔해 수 · 부품 등급처럼 「몇 장째」로 정하던 것을 옛 곡선 그대로)</summary>
        public static int LegacyBill(int bill) => bill - (bill >= 5 ? 1 : 0) - (bill >= 7 ? 1 : 0) - (bill >= 9 ? 1 : 0);
        public const int LastRank = PlanetCount - 1;                              // 마지막 행성(성간) 순위 — 관문 없음 · 도착하면 항해 끝
        public const int EndlessZone = PlanetCount;                               // 칸 해금 순위 표식 — 무한 궤도에서 해금
        public const int AllPlanets = (1 << PlanetCount) - 1;                    // 행성 비트 전부 (S.planets · 순위 마스크 · 시험용)
        // 행성 id (Orbits 번호 · 저장 S.orbit · S.planets 비트) — 순위가 아니라 「그 행성」. 순위 비교는 RankOf(OBelt) 처럼
        public const int OEarth = 0, OMoon = 1, OMars = 2, OJupiter = 3, OSaturn = 4, OBelt = 5, OUranus = 6, ONeptune = 7, OKuiper = 8, OOort = 9, OHelio = 10, OInter = 11, OCeres = 12, OEuropa = 13, OTitan = 14;
        /// <summary>행성 id → 항로 순위 (없으면 0 · Rank 와 같은 규칙)</summary>
        public static int RankOf(int orbit) => Math.Max(0, Array.IndexOf(OrbitOrder, orbit));
    }
}
