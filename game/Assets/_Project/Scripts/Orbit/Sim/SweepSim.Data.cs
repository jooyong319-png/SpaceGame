using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 📋 정해진 표 — 잔해 종류 · 행성 · 트리 칸 · 트리 자리 · 청구서 · 경력 · 영구 강화 · 배 · 의뢰 (09-28 나눔)
    public sealed partial class SweepSim
    {
        // ───────────────────────── 잔해 일곱 (§3-1)
        public struct DType { public string name; public int hp; public double val, r; public bool heavy, big; }
        public const double JunkSize = 1.3;                                  // 🧹 10-25 사장님 「잔해물들 크기를 좀 키우자」 — 판정 반지름 · 그림 같이 (그림은 r 을 따라간다)
        public static readonly DType[] Types =
        {
            new DType { name = Loc.T("조각"),      hp = 2,  val = 1,   r = 4 * JunkSize },
            new DType { name = Loc.T("죽은 위성"), hp = 4,  val = 6,   r = 7 * JunkSize },
            new DType { name = Loc.T("로켓 동체"), hp = 7,  val = 14,  r = 9 * JunkSize,  heavy = true },
            new DType { name = Loc.T("금고 위성"), hp = 6,  val = 40,  r = 8 * JunkSize },
            new DType { name = Loc.T("연료통"),    hp = 1,  val = 0,   r = 6 * JunkSize },
            new DType { name = Loc.T("폭발 탱크"), hp = 1,  val = 2,   r = 6 * JunkSize },
            new DType { name = Loc.T("큰 잔해"),   hp = 30, val = 180, r = 17 * JunkSize, big = true },
        };
        public const int Chip = 0, Sat = 1, Rocket = 2, Vault = 3, Fuel = 4, Tank = 5, Big = 6;
        static bool IsHost(int k) => k == Sat || k == Rocket || k == Vault || k == Big;

        // ───────────────────────── 궤도 셋 (§4-1)
        // 🪐 행성 다섯 — 궤도 자리 (09-23 사장님 「여러 행성을 청소해 주는 느낌」). 청구서를 갚으면 허가증이 팔리고, 돈 내고 연다
        // spin 궤도 도는 빠르기 · hp 잔해 체력 배율 · pull 안쪽으로 끌리는 힘(목성) · gap 띠 가운데 빈 틈(토성 두 겹 고리) · storm 모래 폭풍(화성, 화면만)
        public struct OrbitDef { public string name, desc; public double bi, bo, mult, att, spin, hp, pull, gap, permit; public int sell; public bool storm; public double[] mix; public int nMin, nMax; public int[] forms, events; }
        public static readonly OrbitDef[] Orbits =
        {
            new OrbitDef { name = Loc.T("지구"), desc = Loc.T("기본 궤도"),                         bi = 150, bo = 296, mult = 1, att = 0.10, spin = 1,    hp = 1,   sell = 0, permit = 0,       mix = new double[] { 60, 22, 4, 2, 5, 4, 1.2 },  nMin = 127, nMax = 212, forms = new[] { 0, 0 },       events = new[] { 0, 1 } },
            new OrbitDef { name = Loc.T("달"),   desc = Loc.T("느린 궤도 · 금고 위성 많음"),       bi = 118, bo = 277, mult = 1.5, att = 0.15, spin = 0.6,  hp = 1.1, sell = 2, permit = 800,     mix = new double[] { 48, 22, 6, 9, 5, 4, 1.2 },  nMin = 144, nMax = 244, forms = new[] { 0, 1 },       events = new[] { 0, 3 } },
            new OrbitDef { name = Loc.T("화성"), desc = Loc.T("모래 폭풍 · 얼음 껍질"),             bi = 132, bo = 314, mult = 2.2, att = 0.25, spin = 1.1,  hp = 1.3, sell = 3, permit = 15000,    storm = true, mix = new double[] { 48, 22, 12, 3, 5, 7, 1.5 }, nMin = 172, nMax = 316, forms = new[] { 1, 2, 0 }, events = new[] { 2, 1 } },
            new OrbitDef { name = Loc.T("목성"), desc = Loc.T("잔해를 안쪽으로 모으는 중력 · 장갑판"), bi = 188, bo = 357, mult = 4.5, att = 0.30, spin = 1.3,  hp = 1.6, sell = 5, permit = 2000000,  pull = 9, mix = new double[] { 40, 18, 10, 6, 5, 8, 2.5 }, nMin = 238, nMax = 392, forms = new[] { 3, 4, 1 }, events = new[] { 3, 4 } },
            new OrbitDef { name = Loc.T("토성"), desc = Loc.T("두 겹 고리 · 케이블 망"),            bi = 150, bo = 345, mult = 6.5, att = 0.30, spin = 0.9,  hp = 2.0, sell = 6, permit = 6000000, gap = 0.28, mix = new double[] { 38, 18, 8, 8, 5, 6, 3 }, nMin = 257, nMax = 415, forms = new[] { 2, 2, 3, 4 }, events = new[] { 3, 4 } },
            new OrbitDef { name = Loc.T("소행성대"), desc = Loc.T("암석 무리 · 단단한 잔해 · 광석"),     bi = 140, bo = 330, mult = 3.2, att = 0.28, spin = 1.2,  hp = 1.45, sell = 4, permit = 200000,   mix = new double[] { 44, 20, 12, 4, 5, 7, 2 },   nMin = 205, nMax = 350, forms = new[] { 1, 3, 0 }, events = new[] { 2, 3 } },
            new OrbitDef { name = Loc.T("천왕성"), desc = Loc.T("옆으로 누운 궤도 · 얼음 결정"),       bi = 180, bo = 380, mult = 10, att = 0.35, spin = 0.8,  hp = 2.8, sell = 8, permit = 15000000, pull = 6, mix = new double[] { 34, 18, 10, 9, 5, 8, 4 }, nMin = 280, nMax = 440, forms = new[] { 2, 3, 4 }, events = new[] { 3, 4 } },
            new OrbitDef { name = Loc.T("해왕성"), desc = Loc.T("초속 폭풍 · 무거운 잔해"),           bi = 175, bo = 390, mult = 15, att = 0.38, spin = 1.4,  hp = 3.8, sell = 10, permit = 30000000, storm = true, mix = new double[] { 32, 16, 10, 10, 5, 9, 5 }, nMin = 300, nMax = 460, forms = new[] { 3, 4, 2 }, events = new[] { 4, 3 } },
            new OrbitDef { name = Loc.T("카이퍼 벨트"), desc = Loc.T("태양계 끝 · 고대 탐사선 · 혜성"),   bi = 150, bo = 400, mult = 24, att = 0.40, spin = 0.6,  hp = 5.2, sell = 14, permit = 60000000, gap = 0.2, mix = new double[] { 30, 16, 10, 12, 5, 9, 6 }, nMin = 320, nMax = 480, forms = new[] { 4, 3, 2, 1 }, events = new[] { 3, 4 } },
            new OrbitDef { name = Loc.T("오르트 구름"), desc = Loc.T("얼음 혜성 떼 · 단단하고 느림"),   bi = 155, bo = 410, mult = 24, att = 0.42, spin = 0.5,  hp = 7.2, sell = 18, permit = 60000000, mix = new double[] { 30, 16, 10, 12, 5, 9, 6 }, nMin = 320, nMax = 480, forms = new[] { 4, 3, 2, 1 }, events = new[] { 3, 4 } },
            new OrbitDef { name = Loc.T("태양권 계면"), desc = Loc.T("태양풍이 부딪히는 경계 · 출렁이는 잔해"),   bi = 160, bo = 420, mult = 24, att = 0.44, spin = 1.6,  hp = 9.6, sell = 22, permit = 60000000, storm = true, mix = new double[] { 30, 16, 10, 12, 5, 9, 6 }, nMin = 320, nMax = 480, forms = new[] { 4, 3, 2, 1 }, events = new[] { 3, 4 } },
            new OrbitDef { name = Loc.T("성간 공간"), desc = Loc.T("태양 빛이 닿지 않는 곳 · 드문드문하지만 값이 가장 큼"),   bi = 165, bo = 430, mult = 24, att = 0.46, spin = 0.4,  hp = 13, sell = 28, permit = 60000000, mix = new double[] { 30, 16, 10, 12, 5, 9, 6 }, nMin = 320, nMax = 480, forms = new[] { 4, 3, 2, 1 }, events = new[] { 3, 4 } },
        };
        public static readonly string[] FormNames = { Loc.T("무리"), Loc.T("탱크 사슬"), Loc.T("케이블 망"), Loc.T("호송대"), Loc.T("난파 구역") };
        public static readonly string[] EventNames = { Loc.T("연료 보급선"), Loc.T("충돌 사고"), Loc.T("파편 폭풍"), Loc.T("금고 호송대"), Loc.T("대충돌") };
        public static readonly string[] EventHint = { Loc.T("왼쪽에서 연료통 하나 · 부수면 연료 충전"), Loc.T("오른쪽 위에 파편 서른 · 뭉쳤을 때 쓸면 연쇄"), Loc.T("큰 화물선이 고철을 뿌리며 지나감 · 길목 차단"), Loc.T("금고 위성 행렬 통과 · 놓치기 전에"), Loc.T("오른쪽 위에 파편 60개 · 폭탄 위성 섞임") };   // 09-26 사장님 「뭐가 되는 건데?」
        public const double FuelIdle = 0.5, ShotFuel = 0.5, ClickFuel = 0.4, VolleyFuel = 2;   // ⛽ 연료 — 가만히 · 쏠 때(간격 비례) · 클릭 한 방 · 전탄
        bool TargetNear(double x, double y)
        {   // 조준점 근처에 부술 잔해가 있나 — 없으면 주 무기가 쉰다
            double lim = Ship == HarpoonShip ? HarpoonHop : Math.Max(Math.Max(ClawR, PickR), 30) + 24;   // 🏹 작살(욘두 화살)은 튀는 반경 안에 하나라도 있으면 찾아간다 (c64a2d03)
            foreach (var d in R.junk) { if (d.dead || d.fade < 0.3) continue; double dx = d.x - x, dy = d.y - y; if (dx * dx + dy * dy < lim * lim) return true; }
            return false;
        }

        // ───────────────────────── 트리 스물네 칸 (§8-2)
        public struct Node { public string id, branch, name, desc; public string[] par; public int seg, max; public double first, mult; public int depth, lane; }
        // 🔴 정비고 네 칸 × 아홉 = 36칸 (사장님 09-23: "강화하는 것도 더 넓히고 더 많게"). depth = 행(0~4) · lane = 열(0~4)
        public static readonly Node[] Nodes =
        {
            N("c_pow", "claw", Loc.T("빔 위력"), Loc.T("피해 ×1.5 · ×2 · ×3"), new string[0], 1, 3, 3, 3, 0, 2), // 임시값
            N("c_rad", "claw", Loc.T("빔 범위"), Loc.T("빔 반지름 35 · 50 · 60"), new string[0], 1, 9, 1.7, 8, 1, 3), // 임시값
            N("c_spd", "claw", Loc.T("빔 증폭"), Loc.T("빔 화력 +8% (단계마다)"), new[] { "c_pow" }, 2, 40, 1.6, 7, 1, 1),
            N("c_fuel", "claw", Loc.T("연료 탱크"), Loc.T("연료 단계마다 +5% · 산 뒤 행성마다 +5%"), new string[0], 1, 20, 3, 3, 2, 4), // 임시값
            N("c_crit", "claw", Loc.T("치명타"), Loc.T("치명 확률 +12% · +24% · +40%"), new[] { "c_first" }, 3, 600, 3, 3, 3, 0), // 임시값
            N("c_double", "claw", Loc.T("한 발 더"), Loc.T("추가 사격 확률 20% · 40% · 50%"), new[] { "c_first" }, 3, 900, 1.7, 5, 3, 2), // 임시값
            N("c_magnet", "claw", Loc.T("견인 빔"), Loc.T("조준점 둘레(단계마다 +20)의 작은 조각을 끌어당김"), new[] { "c_twin", "c_fuel" }, 3, 1200, 1.8, 3, 3, 4),
            N("c_over", "claw", Loc.T("과부하"), Loc.T("연료가 5초 남으면 공격 속도 2배"), new[] { "c_spin" }, 4, 3000, 1, 1, 4, 1),
            N("d_n", "drone", Loc.T("드론 격납고"), Loc.T("드론 3대 · 6대 · 10대"), new string[0], 1, 60, 4, 3, 0, 2), // 임시값
            N("d_spd", "drone", Loc.T("드론 속도"), Loc.T("수집 간격 −20% · −40% · −60%"), new[] { "d_n" }, 2, 300, 1.6, 6, 1, 1), // 임시값
            N("d_reach", "drone", Loc.T("드론 거리"), Loc.T("탐색 거리 110 · 140 · 155"), new[] { "d_n" }, 3, 660, 1.6, 5, 1, 3), // 임시값
            N("d_mag", "drone", Loc.T("드론 수거"), Loc.T("드론 회수 값 ×1.5 · ×2 · ×3"), new[] { "d_spd" }, 3, 900, 3, 3, 2, 0), // 임시값
            N("d_sig", "drone", Loc.T("신호 증폭"), Loc.T("깜빡이는 신호기 잔해를 부수면 드론이 그쪽으로 집결 — 3초, 단계마다 +2초"), new[] { "d_spd", "d_reach" }, 3, 700, 1.7, 3, 2, 2),
            N("d_grade", "drone", Loc.T("드론 등급"), Loc.T("드론이 더 큰 잔해도 한 번에 수집 — 조각 → 죽은 위성 → 금고 위성 → 로켓 동체"), new[] { "d_king" }, 5, 4500, 2.0, 3, 2, 4),
            N("d_fix", "drone", Loc.T("급유 드론"), Loc.T("드론이 연료 보충 — 연료 +55% (단계마다)"), new[] { "d_mag" }, 4, 2000, 1.8, 3, 3, 1), // 임시값
            N("d_pair", "drone", Loc.T("편대"), Loc.T("드론이 한 번에 2개씩 공격"), new[] { "d_mag" }, 6, 18000, 1, 1, 3, 3),
            N("d_fact", "drone", Loc.T("드론 공장"), Loc.T("드론 +1대 (단계마다)"), new[] { "d_pair" }, 6, 30000, 2.5, 2, 4, 2),
            N("b_n", "bh", Loc.T("블랙홀"), Loc.T("발동 확률 2% · 4% · 6%"), new string[0], 1, 400, 3, 3, 0, 1), // 임시값
            N("c_find", "bh", Loc.T("연료 보급"), Loc.T("판마다 보급선 1 · 2 · 3대"), new string[0], 3, 240, 1.8, 5, 0, 3), // 임시값
            N("s_speed", "bh", Loc.T("블랙홀 빈도"), Loc.T("블랙홀이 열리는 확률 +0.25% (단계마다)"), new[] { "b_n" }, 3, 500, 1.6, 4, 1, 2),
            N("b_pr", "bh", Loc.T("흡입 반경"), Loc.T("흡수 반경 320 · 380 · 440"), new[] { "b_n" }, 3, 600, 1.6, 6, 1, 0), // 임시값
            N("b_cap", "bh", Loc.T("블랙홀 용량"), Loc.T("흡수 용량 70 · 100 · 130개"), new[] { "b_n" }, 3, 660, 1.6, 6, 2, 1), // 임시값
            N("b_pf", "bh", Loc.T("흡입 세기"), Loc.T("흡수력 +50% · +100% · +125%"), new[] { "b_pr" }, 4, 1800, 1.6, 5, 2, 0), // 임시값
            N("b_br", "bh", Loc.T("폭발 반경"), Loc.T("폭발 범위 +25% · +50% · +85%"), new[] { "b_n" }, 4, 1800, 3, 3, 3, 1), // 임시값
            N("b_chain", "bh", Loc.T("폭발 번짐"), Loc.T("번짐 확률 +21% · +42% · +56%"), new[] { "b_after" }, 4, 2700, 1.6, 8, 3, 3), // 임시값
            N("b_pack", "bh", Loc.T("압축 보너스"), Loc.T("흡수 하나당 값 +4.4% · +6.8% · +8%"), new[] { "b_pf" }, 5, 7500, 1.7, 5, 4, 2), // 임시값
            N("o_wide", "eco", Loc.T("궤도 확장"), Loc.T("맵이 한 단계씩 넓어짐 · 넓어진 만큼 잔해 증가"), new string[0], 1, 20, 1.35, WideMax, 0, 4),   // 🗺 11-13 사장님 「정말 작은 맵에서 시작」 — 6단계(+10%) → 20단계 (폭 0.5 → 4.0 · SweepSim.Money.cs WidenAt) · 값 배수 1.35 는 원본 그대로 · 지금 경제 미검증 임시값
            N("e_val", "eco", Loc.T("고철 시세"), Loc.T("고철 값 ×1.5 · ×2.5 · ×4"), new string[0], 1, 120, 4, 3, 0, 2), // 임시값
            N("e_vault", "eco", Loc.T("금고 감별"), Loc.T("금고 등장 확률 +100% · +200% · +300%"), new[] { "e_val" }, 2, 360, 1.6, 6, 1, 0), // 임시값
            N("e_att", "eco", Loc.T("부착물 감별"), Loc.T("부착물 확률 +80% · +160% · +200%"), new[] { "e_val" }, 3, 1200, 1.7, 5, 1, 2), // 임시값
            N("e_quest", "eco", Loc.T("의뢰 게시판"), Loc.T("출동마다 의뢰 카드 — 성공 시 판 수입 증가 · 단계마다 보상 +10%"), new[] { "e_val" }, 1, 250, 2.4, 4, 1, 4),
            N("e_tip", "eco", Loc.T("제보망"), Loc.T("블랙박스(특종) 나올 확률 +10% (단계마다)"), new[] { "e_att" }, 3, 1500, 1.8, 3, 2, 2),
            N("e_save", "eco", Loc.T("적금"), Loc.T("판 끝 이자 4% · 8% · 10%"), new[] { "e_val" }, 4, 2500, 1.9, 5, 2, 4), // 임시값
            N("e_used", "eco", Loc.T("중고 거래"), Loc.T("정비고 · 부품 값 −10% · −20% · −30%"), new[] { "e_save" }, 4, 6000, 3.0, 3, 3, 3), // 임시값
            // 🪐 항로 (09-24 사장님 「청구서로 늘리는 방식 말고 정비고에서 통일」) — 옛 허가증. 값은 허가증 값 그대로
            N("p_moon", "route", Loc.T("달 항로"), Loc.T("달 궤도 해금 — 값 ×3 · 느린 궤도 · 금고 위성 많음"), new string[0], 1, 800, 1, 1, 0, 0),
            N("p_mars", "route", Loc.T("화성 항로"), Loc.T("화성 궤도 — 값 ×9 · 모래 폭풍 · 얼음 껍질 · 큰 잔해"), new[] { "p_moon" }, 1, 15000, 1, 1, 0, 0),
            N("p_jup", "route", Loc.T("목성 항로"), Loc.T("목성 궤도 — 값 ×81 · 안쪽으로 모으는 중력 · 장갑판"), new[] { "p_belt" }, 1, 2000000, 1, 1, 0, 0),
            N("p_sat", "route", Loc.T("토성 항로"), Loc.T("토성 궤도 — 값 ×243 · 두 겹 고리 · 케이블 망"), new[] { "p_jup" }, 1, 6000000, 1, 1, 0, 0),
            N("p_belt", "route", Loc.T("소행성대 항로"), Loc.T("화성과 목성 사이 소행성대 — 값 ×27 · 단단한 암석 · 광석"), new[] { "p_mars" }, 1, 200000, 1, 1, 0, 0),
            N("p_ura", "route", Loc.T("천왕성 항로"), Loc.T("천왕성 궤도 — 값 ×729 · 옆으로 누운 궤도 · 얼음 결정"), new[] { "p_sat" }, 1, 15000000, 1, 1, 0, 0),
            N("p_nep", "route", Loc.T("해왕성 항로"), Loc.T("해왕성 궤도 — 값 ×2187 · 초속 폭풍 · 무거운 잔해"), new[] { "p_ura" }, 1, 30000000, 1, 1, 0, 0),
            N("p_kui", "route", Loc.T("카이퍼 벨트 항로"), Loc.T("태양계 끝 카이퍼 벨트 — 값 ×6561 · 고대 탐사선 · 혜성"), new[] { "p_nep" }, 1, 60000000, 1, 1, 0, 0),
            // ✦ 네 번째 고리 — 곱하기 · 무기 3단계. 목성 항로를 사야 열린다 (09-24 레벨 설계 2막 「외행성 면허」)
            N("m_claw", "claw", Loc.T("★ 과충전 포신"), Loc.T("화력 ×1.5 (단계마다 곱한다) (목성 항로 뒤)"), new[] { "k_claw" }, 1, 10000000, 6, 3, 0, 0),
            N("m_crit", "claw", Loc.T("★ 정밀 조준"), Loc.T("치명타 피해 ×3 → ×4 (목성 항로 뒤)"), new[] { "c_double" }, 1, 16000000, 6, 2, 0, 0),
            N("m_fuel", "claw", Loc.T("★ 연료 탱크 증설"), Loc.T("연료 +25% (목성 항로 뒤)"), new[] { "k_claw" }, 1, 8000000, 5, 2, 0, 0),
            N("m_drone", "drone", Loc.T("★ 드론 공장 확장"), Loc.T("드론이 부순 잔해 값 ×1.5 (목성 항로 뒤)"), new[] { "k_drone" }, 1, 10000000, 6, 3, 0, 0),
            N("m_dcount", "drone", Loc.T("★ 드론 증원"), Loc.T("드론 +2대 (목성 항로 뒤)"), new[] { "k_drone" }, 1, 12000000, 6, 2, 0, 0),
            N("m_bh", "bh", Loc.T("★ 사건의 지평선"), Loc.T("블랙홀 발동 +30% · 범위 +15% (목성 항로 뒤)"), new[] { "k_bh" }, 1, 10000000, 6, 3, 0, 0),
            N("m_val", "eco", Loc.T("★ 시세 조작"), Loc.T("모든 값 ×1.5 (곱한다) (목성 항로 뒤)"), new[] { "k_eco" }, 1, 12000000, 6, 3, 0, 0),
            N("m_route", "route", Loc.T("★ 심우주 항법"), Loc.T("행성마다 붙는 값 배수(×3 · ×9 …)가 ×1.25 (목성 항로 뒤)"), new[] { "k_route" }, 1, 16000000, 6, 3, 0, 0),
            N("w_laser_x", "arm", Loc.T("★ 레이저 3단계"), Loc.T("발동 확률 ×2 · 위력 ×2 (목성 항로 뒤)"), new[] { "w_laser_e" }, 1, 8000000, 1, 1, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_vac_x", "arm", Loc.T("★ 진공 청소기 3단계"), Loc.T("발동 확률 ×2 · 위력 ×2 (목성 항로 뒤)"), new[] { "w_vac_e" }, 1, 8000000, 1, 1, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_mine_x", "arm", Loc.T("★ 기뢰 3단계"), Loc.T("발동 확률 ×2 · 위력 ×2 (목성 항로 뒤)"), new[] { "w_mine_e" }, 1, 8000000, 1, 1, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_rail_x", "arm", Loc.T("★ 레일건 3단계"), Loc.T("발동 확률 ×2 · 위력 ×2 (목성 항로 뒤)"), new[] { "w_rail_e" }, 1, 8000000, 1, 1, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            // ⚔ 보조 무기 (09-24 설계서 2단계) — 지금 빔 칸(화력 · 크기 · 연사 · 치명 · 두 번)은 모든 무기 공통
            N("w_laser", "arm", Loc.T("레이저"), Loc.T("공격 시 12% — 조준점을 0.7초 동안 태움"), new string[0], 1, 5000, 1, 1, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_laser_u", "arm", Loc.T("레이저 강화"), Loc.T("발동 ×1.5 · 화상 강화 · 발동과 피해 ×2"), new[] { "w_laser" }, 1, 24000, 4, 3, 0, 0), // 임시값
            N("w_laser_a", "arm", Loc.T("레이저 각성"), Loc.T("태우는 원 +50% · 장갑판도 녹임"), new[] { "w_laser_u" }, 1, 300000, 1, 1, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_chain", "arm", Loc.T("전격 구체"), Loc.T("공격 때 발동 — 구체 번개 수 · 피해 · 머무는 시간이 증가"), new string[0], 1, 5000, 1, 1, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_chain_u", "arm", Loc.T("전격 구체 강화"), Loc.T("구체 번개 수 · 피해 · 머무는 시간이 증가"), new[] { "w_chain" }, 1, 24000, 4, 3, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_chain_a", "arm", Loc.T("✨ 각성 · 뇌운 핵"), Loc.T("장착 중 게이지가 차면 강화 발동"), new[] { "w_chain_u" }, 1, 300000, 1, 1, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            // 🔩 부품 거래 · ◆ 핵심 칸 (09-24 설계서 3단계)
            N("e_shop", "eco", Loc.T("부품 거래"), Loc.T("부품 가게 해금 — 청소선 부품 칸 5개에 구매해서 장착 · 진열은 출동마다 교체"), new[] { "e_save" }, 1, 1500, 1, 1, 0, 0),
            N("k_claw", "claw", Loc.T("◆ 과열 사격"), Loc.T("모든 무기 화력 +40% — 대신 연료 −15%"), new[] { "c_over" }, 1, 30000, 1, 1, 0, 0),
            N("k_drone", "drone", Loc.T("◆ 벌떼"), Loc.T("드론 +4대 — 대신 드론이 부순 값 −25%"), new[] { "d_fact" }, 1, 60000, 1, 1, 0, 0),
            N("k_bh", "bh", Loc.T("◆ 쌍둥이 블랙홀"), Loc.T("블랙홀이 터지면 그 자리에 한 번 더 열림 — 대신 열리는 확률 −30%"), new[] { "s_speed" }, 1, 40000, 1, 1, 0, 0),
            N("k_eco", "eco", Loc.T("◆ 큰손"), Loc.T("모든 값 +25%"), new[] { "e_used" }, 1, 80000, 1, 1, 0, 0),
            N("k_route", "route", Loc.T("◆ 궤도 공명"), Loc.T("행성 값 배수 +15% — 대신 잔해 체력 +20%"), new[] { "p_sat" }, 1, 150000, 1, 1, 0, 0),
            N("w_slot2", "arm", Loc.T("◆ 무기 공명"), Loc.T("모든 무기의 발동 확률 ×1.5"), new[] { "w_laser" }, 1, 50000, 1, 1, 0, 0),
            // ★ 신기한 칸 (09-24 설계서 4단계) — 판 밖(뉴스 · 행성)과 판을 잇는다
            N("q_meteor", "bh", Loc.T("★ 운석 호출"), Loc.T("잔해 80개 파괴마다 운석 낙하 · 대폭발 — 궤도일보 1면"), new[] { "b_chain" }, 1, 150000, 1, 1, 0, 0),
            N("q_sling", "bh", Loc.T("★ 중력 새총"), Loc.T("블랙홀 폭발 시 흡수한 잔해를 사방으로 발사"), new[] { "b_pack" }, 1, 250000, 1, 1, 0, 0),
            N("q_rock", "route", Loc.T("★ 떠돌이 소행성"), Loc.T("가끔 소행성 출현 — 부수면 열쇠(40%) 또는 돈 뭉치"), new[] { "p_jup" }, 1, 500000, 1, 1, 0, 0),
            N("q_gold", "hull", Loc.T("★ 황금 잔해"), Loc.T("가끔 금빛 잔해 출현 — 값 ×3"), new[] { "o_wide" }, 1, 40000, 1, 1, 0, 0),
            N("q_lazy", "drone", Loc.T("★ 연타 장인"), Loc.T("0.3초 안에 다시 누를 때마다 화력 +3% (최대 +30%) · 1초 손을 떼면 초기화"), new[] { "d_fix" }, 1, 80000, 1, 1, 0, 0),
            // ⚔ 무기 여섯 더 (09-24 설계서 4단계)
            N("w_vac", "arm", Loc.T("진공 청소기"), Loc.T("공격 시 8% — 조준점에 소용돌이, 0.7초 동안 흡수 · 삼킨 잔해 값 +30%"), new string[0], 1, 5000, 1, 1, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_vac_u", "arm", Loc.T("진공 청소기 강화"), Loc.T("발동 ×1.5 · 흡수 값 증가 · 발동과 피해 ×2"), new[] { "w_vac" }, 1, 24000, 4, 3, 0, 0), // 임시값
            N("w_vac_a", "arm", Loc.T("진공 청소기 각성"), Loc.T("가득 차면(25개) 압축 고철탄을 조준점에 발사"), new[] { "w_vac_u" }, 1, 300000, 1, 1, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_mine", "arm", Loc.T("기뢰"), Loc.T("공격 시 8% — 조준점에 기뢰 설치 · 잔해가 지나가면 폭발 (3개까지)"), new string[0], 1, 5000, 1, 1, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_mine_u", "arm", Loc.T("기뢰 강화"), Loc.T("발동 ×1.5 · 폭발 확장 · 발동과 피해 ×2"), new[] { "w_mine" }, 1, 24000, 4, 3, 0, 0), // 임시값
            N("w_mine_a", "arm", Loc.T("기뢰 각성"), Loc.T("기뢰끼리 레이저 울타리로 연결"), new[] { "w_mine_u" }, 1, 300000, 1, 1, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_frz", "arm", Loc.T("냉동"), Loc.T("공격 때 발동 — 서리 범위 · 어는 시간 · 빙쇄 전파가 증가"), new string[0], 1, 5000, 1, 1, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_frz_u", "arm", Loc.T("냉동 강화"), Loc.T("서리 범위 · 어는 시간 · 빙쇄 전파가 증가"), new[] { "w_frz" }, 1, 24000, 4, 3, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_frz_a", "arm", Loc.T("✨ 각성 · 절대영도"), Loc.T("장착 중 게이지가 차면 강화 발동"), new[] { "w_frz_u" }, 1, 300000, 1, 1, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_clus", "arm", Loc.T("분열"), Loc.T("공격 때 발동 — 포탄 파편 수 · 범위 · 관문 피해가 증가"), new string[0], 1, 5000, 1, 1, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_clus_u", "arm", Loc.T("분열 강화"), Loc.T("포탄 파편 수 · 범위 · 관문 피해가 증가"), new[] { "w_clus" }, 1, 24000, 4, 3, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_clus_a", "arm", Loc.T("✨ 각성 · 파쇄 성운"), Loc.T("장착 중 게이지가 차면 강화 발동"), new[] { "w_clus_u" }, 1, 300000, 1, 1, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_rail", "arm", Loc.T("레일건"), Loc.T("공격 시 4% — 한 줄 관통, 매우 강하고 장갑도 관통"), new string[0], 1, 5000, 1, 1, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_rail_u", "arm", Loc.T("레일건 강화"), Loc.T("발동 ×1.5 · 관통 강화 · 발동과 피해 ×2"), new[] { "w_rail" }, 1, 24000, 4, 3, 0, 0), // 임시값
            N("w_rail_a", "arm", Loc.T("레일건 각성"), Loc.T("띠 끝에서 튕겨 한 번 더 발사"), new[] { "w_rail_u" }, 1, 300000, 1, 1, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            // ◆ 교차 핵심 (두 방향을 다 키워야 닿는다 · 열쇠) · ∞ 무한 칸 (3막의 돈이 계속 쓸 곳)
            N("x_claw_arm", "claw", Loc.T("◆ 교차: 사격 통제"), Loc.T("모든 무기 치명 +10% · 치명타는 ×4 (청소선 × 보조 무기)"), new[] { "c_magnet", "w_laser" }, 1, 400000, 1, 1, 0, 0),
            N("x_arm_drone", "drone", Loc.T("◆ 교차: 드론 사수"), Loc.T("드론 공격으로도 블랙홀 발동 · 드론 피해 ×2 (보조 무기 × 드론)"), new[] { "d_grade", "w_laser" }, 1, 600000, 1, 1, 0, 0),
            N("x_drone_bh", "drone", Loc.T("◆ 교차: 블랙홀 견인"), Loc.T("블랙홀이 열려 있는 동안 드론 속도 2배 (드론 × 블랙홀)"), new[] { "d_fix", "b_n" }, 1, 500000, 1, 1, 0, 0),
            N("x_route_claw", "claw", Loc.T("◆ 교차: 궤도 폭격"), Loc.T("행성이 멀수록 화력 증가 (달 +5% · 화성 +10% · 목성 +20% · 토성부터 +35%) (항로 × 청소선)"), new[] { "c_double", "p_moon" }, 1, 900000, 1, 1, 0, 0),
            N("i_claw", "claw", Loc.T("★ 화력 증폭"), Loc.T("모든 무기 화력 +10% (단계마다 · 5단계)"), new[] { "k_claw" }, 1, 2000000, 2.0, 5, 0, 0),
            N("i_drone", "drone", Loc.T("★ 드론 증폭"), Loc.T("드론이 부순 잔해 값 +10% (단계마다 · 5단계)"), new[] { "d_grade" }, 1, 2000000, 2.0, 5, 0, 0),
            N("i_bh", "bh", Loc.T("★ 블랙홀 증폭"), Loc.T("블랙홀 확률 +0.2% (단계마다 · 5단계)"), new[] { "k_bh" }, 1, 2000000, 2.0, 5, 0, 0),
            N("i_eco", "eco", Loc.T("★ 시세 증폭"), Loc.T("모든 값 +8% (단계마다 · 5단계)"), new[] { "k_eco" }, 1, 2000000, 2.0, 5, 0, 0),
            N("i_route", "route", Loc.T("★ 궤도 증폭"), Loc.T("행성 값 배수 +5% (단계마다 · 5단계)"), new[] { "k_route" }, 1, 2000000, 2.0, 5, 0, 0),
            // ⚠️ 새 칸은 늘 맨 뒤에 — 저장은 칸 번호로 레벨을 들고 있다 (09-25 중간에 끼웠다가 옛 저장이 밀린 일)
            // ◇ 무기 특화 — 단계마다 효과가 커진다 (09-24 사장님 38번 「강화가 너무 적다 · 효과가 추가」)
            N("w_laser_e", "arm", Loc.T("레이저 특화"), Loc.T("태우는 점 +20% · 위력 +15% — 3단계: 태운 자리가 가끔 폭발"), new[] { "w_laser_a" }, 1, 180000, 4, 3, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_vac_e", "arm", Loc.T("진공 청소기 특화"), Loc.T("흡입 원 +20% · 삼킨 것 값 +20%"), new[] { "w_vac_a" }, 1, 180000, 4, 3, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_mine_e", "arm", Loc.T("기뢰 특화"), Loc.T("기뢰 +1개 · 폭발 +15%"), new[] { "w_mine_a" }, 1, 180000, 4, 3, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_rail_e", "arm", Loc.T("레일건 특화"), Loc.T("사거리 +120 — 3단계: 한 줄 더"), new[] { "w_rail_a" }, 1, 180000, 4, 3, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("v_volley", "arm", Loc.T("🚀 전탄 발사"), Loc.T("출동 중 게이지가 차면 Space · 계기판 단추 — 보유한 무기 전부 동시 발사. 단계마다 더 오래 · 더 촘촘히 · 게이지 충전 빨라짐 (무기 2개부터)"), new[] { "w_laser" }, 1, 4000, 4, 3, 0, 0),   // 09-26 사장님 「전탄 발사도 트리에 · 기본은 안 좋게 · 지금이 최종」
            // 🪐 09-27 행성 셋 더 — 맨 뒤에만 (저장 규칙)
            N("p_oort", "route", Loc.T("오르트 구름 항로"), Loc.T("태양계 바깥 얼음 혜성 떼 — 값 ×19683 · 단단하고 느림"), new[] { "p_kui" }, 1, 120000000, 1, 1, 0, 0),
            N("p_helio", "route", Loc.T("태양권 계면 항로"), Loc.T("태양풍이 부딪히는 경계 — 값 ×59049 · 출렁이는 잔해"), new[] { "p_oort" }, 1, 240000000, 1, 1, 0, 0),
            N("p_inter", "route", Loc.T("성간 공간 항로"), Loc.T("태양 빛이 닿지 않는 곳 — 값 ×177147 · 드문드문 · 가장 비쌈"), new[] { "p_helio" }, 1, 480000000, 1, 1, 0, 0),
            N("o_mega", "eco", Loc.T("◆ 광역 궤도"), Loc.T("맵이 크게 넓어짐 · 넓어진 만큼 잔해 증가"), new[] { "o_wide" }, 1, 15000, 1, 1, 0, 0),   // ◆ 11-09 사장님 「우주 맵이 대폭 넓어집니다」 — 폭 +0.5 · 잔해 상한 +100 · 맨 뒤에만 (저장 규칙) · 값 15000 은 원본 그대로 임시값
            // 🔫 11-25 배 전용 칸 (원본 11-08 a4a9fe48 형태 전용 24칸) — 고른 배의 칸만 보이고 효과가 켜진다 · 값은 원본 그대로 임시값 · 맨 뒤에만 (저장 규칙)
            N("fh_a", "claw", Loc.T("강철 관통"), Loc.T("첫 대상부터 단계만큼은 튀어도 안 약해짐 (1 · 2 · 3번째까지)"), new[] { "c_pow" }, 1, 800, 1.8, 3, 0, 0),   // 작살선 · 임시값
            N("fh_b", "claw", Loc.T("반동 회수"), Loc.T("튈 때마다 약해지는 정도 −25% (단계마다)"), new[] { "fh_a" }, 1, 6000, 1.8, 3, 0, 0),   // 작살선 · 임시값
            N("fh_c", "claw", Loc.T("귀환 작살"), Loc.T("다 튀고 나면 첫 대상으로 돌아와 한 번 더 (단계마다 +1)"), new[] { "fh_b" }, 1, 40000, 1.8, 2, 0, 0),   // 작살선 · 임시값
            N("fh_x", "claw", Loc.T("✨ 각성 · 작살 폭우"), Loc.T("각성 게이지가 차면 둘레 잔해 여섯에 강화 작살 (주포로 맞히고 부수면 참)"), new[] { "fh_c" }, 1, 300000, 1.8, 1, 0, 0),   // 작살선 · 임시값
            N("fm_a", "claw", Loc.T("분산 유도"), Loc.T("한 번에 미사일 +1발 (단계마다) · 깨진 표적의 미사일은 다시 찾음"), new[] { "c_pow" }, 1, 800, 1.8, 3, 0, 0),   // 미사일선 · 임시값
            N("fm_b", "claw", Loc.T("관통 탄두"), Loc.T("미사일 피해 +15% (단계마다) · 관문엔 +30% 더"), new[] { "fm_a" }, 1, 6000, 1.8, 3, 0, 0),   // 미사일선 · 임시값
            N("fm_c", "claw", Loc.T("후속 탄두"), Loc.T("맞은 자리에 작은 늦은 폭발 (단계마다 크고 세게)"), new[] { "fm_b" }, 1, 40000, 1.8, 2, 0, 0),   // 미사일선 · 임시값
            N("fm_x", "claw", Loc.T("✨ 각성 · 포화 발사"), Loc.T("각성 게이지가 차면 강화 미사일 일제 사격 세 번"), new[] { "fm_c" }, 1, 300000, 1.8, 1, 0, 0),   // 미사일선 · 임시값
            // ☄ 11-27 궤도 포격 — 9번째 보조 무기 (원본 gear-era-1124 · d6d33334/abd073b4 · 사장님 「궤도 포격만 살릴래」) · 레일건 뒤에 같은 꼴 · 값은 레일건 줄 규칙(강화 ×2 · 각성 ×10 · 특화 ×6) 임시값 · 맨 뒤에만 (저장 규칙)
            N("w_orb", "arm", Loc.T("궤도 포격"), Loc.T("공격 시 5% — 조준점에 궤도 포격 · 잠시 뒤 큰 폭발"), new string[0], 1, 5000, 1, 1, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_orb_u", "arm", Loc.T("궤도 포격 강화"), Loc.T("발동 ×1.5 · 포격 강화 · 발동과 피해 ×2"), new[] { "w_orb" }, 1, 24000, 4, 3, 0, 0), // 임시값
            N("w_orb_a", "arm", Loc.T("궤도 포격 각성"), Loc.T("떨어진 자리가 1.5초 동안 세 번 더 터짐"), new[] { "w_orb_u" }, 1, 300000, 1, 1, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_orb_e", "arm", Loc.T("궤도 포격 특화"), Loc.T("범위 +15% · 위력 +15% · 3단계: 둘레에 작은 포격 넷"), new[] { "w_orb_a" }, 1, 180000, 4, 3, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("w_orb_x", "arm", Loc.T("★ 궤도 포격 3단계"), Loc.T("발동 확률 ×2 · 위력 ×2 · 범위 ×1.3 (목성 항로 뒤)"), new[] { "w_orb_e" }, 1, 8000000, 1, 1, 0, 0), // 임시값 (11-30 같은 단계 같은 값)
            N("c_spin", "claw", Loc.T("예열 포신"), Loc.T("누르고 있으면 점점 빨라짐 · 최대 공격 속도 +30% (2초에 최대) · 떼면 식음"), new[] { "c_spd" }, 2, 400, 1.8, 3, 1, 0),
            N("e_brink", "eco", Loc.T("벼랑 끝"), Loc.T("연료 3초 남으면 잔해 값 ×2 · 단계마다 +1초"), new[] { "e_tip" }, 2, 900, 2.0, 3, 1, 0),
            N("n_seed", "nova", Loc.T("초신성 씨앗"), Loc.T("12초마다 작은 별 · 둘레에서 부서진 잔해를 먹고 커짐 · 6초 뒤 고리 폭발"), new string[0], 1, 400, 2.6, 1, 0, 0),   // 임시값
            N("n_rate", "nova", Loc.T("별 주기"), Loc.T("별 등장 간격 −3초 · −4.5초 · −6초"), new[] { "n_seed" }, 3, 500, 1.6, 4, 1, 0),   // 임시값
            N("n_feed", "nova", Loc.T("먹는 범위"), Loc.T("잔해 흡수 범위 +40% · +60% · +80%"), new[] { "n_seed" }, 3, 600, 1.6, 4, 1, 1),   // 임시값
            N("n_blast", "nova", Loc.T("고리 폭발"), Loc.T("폭발 반경과 피해 +30% · +45% · +60%"), new[] { "n_feed" }, 4, 1800, 1.6, 4, 2, 0),   // 임시값
            N("n_twin", "nova", Loc.T("◆ 쌍둥이 별"), Loc.T("별이 두 개씩 뜸"), new[] { "n_seed" }, 1, 40000, 1, 1, 3, 0),   // 임시값
            N("c_first", "claw", Loc.T("첫 발 강타"), Loc.T("잔해마다 처음 맞는 한 발 피해 ×2"), new[] { "c_spd" }, 3, 500, 1, 1, 2, 0),   // 임시값
            N("c_twin", "claw", Loc.T("쌍열 포신"), Loc.T("공격이 2번 나감 (같은 공격) · 연료는 한 발 값만"), new[] { "c_rad" }, 1, 500, 1, 1, 2, 3),   // 임시값
            N("d_home", "drone", Loc.T("귀환 폭발"), Loc.T("판이 끝날 때 드론이 제자리에서 터져 주변 잔해를 부수고 값 회수"), new[] { "d_n" }, 2, 600, 1, 1, 1, 2),   // 임시값
            N("b_after", "bh", Loc.T("여진"), Loc.T("블랙홀 폭발 0.5초 뒤 절반 크기로 한 번 더"), new[] { "b_br" }, 4, 2000, 1, 1, 3, 2),   // 임시값
            N("d_king", "drone", Loc.T("대왕 드론"), Loc.T("드론 하나가 대왕 드론 · 크고 피해 ×3"), new[] { "d_reach" }, 3, 660, 1, 1, 1, 3),   // 임시값
            N("f_chainload", "claw", Loc.T("연쇄 장전"), Loc.T("잔해를 깨면 다음 발 대기 0"), new[] { "k_claw" }, 1, 4000000, 1, 1, 0, 0),   // 임시값
            N("x_barrage", "claw", Loc.T("★ 탄막"), Loc.T("공격 속도 +40%"), new[] { "f_chainload" }, 1, 400000000, 1, 1, 0, 0),   // 임시값
            N("f_execute", "claw", Loc.T("처형"), Loc.T("체력 20% 아래 잔해 즉시 파괴 (관문 제외)"), new[] { "m_crit" }, 1, 4000000, 1, 1, 0, 0),   // 임시값
            N("x_smite", "claw", Loc.T("★ 일격"), Loc.T("10번째 공격마다 피해 ×5"), new[] { "f_execute" }, 1, 400000000, 1, 1, 0, 0),   // 임시값
            N("f_swarm", "drone", Loc.T("벌떼 돌격"), Loc.T("드론 여럿이 같은 큰 잔해로 몰려감"), new[] { "m_dcount" }, 1, 10000000, 1, 1, 0, 0),   // 임시값
            N("x_horde", "drone", Loc.T("★ 대군"), Loc.T("드론 수 ×1.5"), new[] { "f_swarm" }, 1, 100000000, 1, 1, 0, 0),   // 임시값
            N("f_spot", "drone", Loc.T("조준 공유"), Loc.T("주포가 맞힌 잔해로 드론 집중 · 관문 피해 감소 없음"), new[] { "i_drone" }, 1, 10000000, 1, 1, 0, 0),   // 임시값
            N("x_elite", "drone", Loc.T("★ 정예"), Loc.T("모든 드론 피해 ×2"), new[] { "f_spot" }, 1, 100000000, 1, 1, 0, 0),   // 임시값
            N("x_collapse", "bh", Loc.T("★ 연쇄 붕괴"), Loc.T("블랙홀 폭발 자리에 작은 블랙홀 한 번 더"), new[] { "q_meteor" }, 1, 200000000, 1, 1, 0, 0),   // 임시값
            N("f_heavy", "nova", Loc.T("무거운 별"), Loc.T("별이 느리게 크지만 폭발 피해 ×2"), new[] { "n_blast" }, 1, 2000000, 1, 1, 0, 0),   // 임시값
            N("x_hyper", "nova", Loc.T("★ 극초신성"), Loc.T("초신성 폭발 반경 ×2 · 피해 ×2"), new[] { "f_heavy" }, 1, 200000000, 1, 1, 0, 0),   // 임시값
            N("f_comet", "nova", Loc.T("별똥 꼬리"), Loc.T("별이 천천히 움직이며 잔해를 먹음"), new[] { "n_twin" }, 1, 10000000, 1, 1, 0, 0),   // 임시값
            N("x_cluster", "nova", Loc.T("★ 성단"), Loc.T("작은 별 +3"), new[] { "f_comet" }, 1, 200000000, 1, 1, 0, 0),   // 임시값
            N("x_cash", "eco", Loc.T("★ 현찰"), Loc.T("판 끝 번 돈 +20%"), new[] { "e_brink" }, 1, 100000000, 1, 1, 0, 0),   // 임시값
            N("x_compound", "eco", Loc.T("★ 복리"), Loc.T("이자 ×2"), new[] { "k_eco" }, 1, 100000000, 1, 1, 0, 0),   // 임시값
            N("g_echo", "claw", Loc.T("잔상 포"), Loc.T("빔: 0.2초 뒤 같은 자리에 한 번 더 (피해 30%)"), new[] { "c_pow" }, 4, 600, 1.6, 1, 0, 0),   // 임시값
            N("g_pierce", "claw", Loc.T("관통 빔"), Loc.T("빔: 맞힌 잔해 뒤 가장 가까운 잔해 하나까지 같은 피해"), new[] { "g_echo" }, 6, 8000, 1.6, 1, 0, 0),   // 임시값
            N("g_curtain", "claw", Loc.T("★ 레이저 커튼"), Loc.T("빔: 10초마다 가로줄의 잔해 전부 피해"), new[] { "g_pierce" }, 9, 120000, 1.6, 1, 0, 0),   // 임시값
            N("g_beam_r", "claw", Loc.T("빔 굵기"), Loc.T("빔 원 반지름 +5 (단계마다)"), new[] { "c_pow" }, 2, 180, 1.6, 3, 0, 0),   // 임시값
            N("g_mis_n", "claw", Loc.T("탄수"), Loc.T("미사일 +1발 (단계마다)"), new[] { "fm_a" }, 2, 180, 1.6, 2, 0, 0),   // 임시값
            N("g_mis_r", "claw", Loc.T("탄두 폭발"), Loc.T("미사일 폭발 반경 +15% (단계마다)"), new[] { "g_mis_n" }, 3, 350, 1.6, 2, 0, 0),   // 임시값
            N("g_har_b", "claw", Loc.T("튕김"), Loc.T("작살 튕김 +1 (단계마다)"), new[] { "fh_a" }, 2, 180, 1.6, 2, 0, 0),   // 임시값
            N("g_har_p", "claw", Loc.T("작살 위력"), Loc.T("작살 피해 +20% (단계마다)"), new[] { "g_har_b" }, 3, 350, 1.6, 2, 0, 0),   // 임시값
            N("h_pow1", "claw", Loc.T("화력"), Loc.T("모든 무기 피해 +5%"), new[] { "c_pow" }, 1, 70, 1.6, 1, 0, 0),   // 임시값
            N("h_pow2", "claw", Loc.T("화력"), Loc.T("모든 무기 피해 +8%"), new[] { "c_first" }, 4, 1500, 1.6, 1, 0, 0),   // 임시값
            N("h_pow3", "claw", Loc.T("화력"), Loc.T("모든 무기 피해 +10%"), new[] { "f_execute" }, 8, 30000, 1.6, 1, 0, 0),   // 임시값
            N("h_luck", "claw", Loc.T("행운"), Loc.T("치명 +5% · 확률 효과 +5%"), new[] { "c_crit" }, 5, 5000, 1.6, 1, 0, 0),   // 임시값
            N("h_dr", "drone", Loc.T("드론 +1"), Loc.T("드론 +1대"), new[] { "d_fact" }, 4, 1800, 1.6, 1, 0, 0),   // 임시값
            N("h_chain", "bh", Loc.T("연쇄 반경"), Loc.T("연쇄 · 폭발 번짐 반경 +10%"), new[] { "b_chain" }, 5, 5000, 1.6, 1, 0, 0),   // 임시값
            N("h_val", "eco", Loc.T("고철 시세"), Loc.T("값 +6%"), new[] { "e_val" }, 2, 180, 1.6, 1, 0, 0),   // 임시값
            N("h_shop", "eco", Loc.T("부품 거래"), Loc.T("부품 가게 값 −10%"), new[] { "e_used" }, 6, 9000, 1.6, 1, 0, 0),   // 임시값
            N("h_fuel", "hull", Loc.T("연료 탱크"), Loc.T("연료 +10%"), new[] { "c_fuel" }, 1, 70, 1.6, 1, 0, 0),   // 임시값
            N("h_gate1", "hull", Loc.T("관문 파쇄"), Loc.T("관문 피해 +13% · +27% · +40%"), new[] { "h_fuel" }, 2, 180, 4, 3, 0, 0),   // 임시값
            N("h_gate2", "hull", Loc.T("관문 파쇄"), Loc.T("관문에 주는 피해 +10%"), new[] { "h_gate1" }, 5, 3000, 1.6, 1, 0, 0),   // 임시값
            N("h_gate3", "hull", Loc.T("관문 파쇄"), Loc.T("관문에 주는 피해 +10%"), new[] { "h_gate2" }, 8, 50000, 1.6, 1, 0, 0),   // 임시값
            N("h_gate4", "hull", Loc.T("관문 파쇄"), Loc.T("관문에 주는 피해 +10%"), new[] { "h_gate3" }, 11, 800000, 1.6, 1, 0, 0),   // 임시값
            N("w_laser_b", "arm", Loc.T("굴절 거울"), Loc.T("맞은 곳에서 짧은 빔이 가장 가까운 잔해로 한 번 꺾임"), new[] { "w_laser_u" }, 1, 300000, 1, 1, 0, 0), // 임시값
            N("w_laser_be", "arm", Loc.T("굴절 거울 특화"), Loc.T("B 효과 +20% (단계마다)"), new[] { "w_laser_b" }, 1, 180000, 1, 3, 0, 0), // 임시값
            N("w_laser_bx", "arm", Loc.T("★ 굴절 거울 3단계"), Loc.T("발동 확률 ×2 · 위력 ×2"), new[] { "w_laser_be" }, 1, 8000000, 1, 1, 0, 0), // 임시값
            N("w_chain_b", "arm", Loc.T("번개 사슬"), Loc.T("구체가 사라질 때 남은 잔해로 번개가 연속 도약 (최대 5)"), new[] { "w_chain_u" }, 1, 300000, 1, 1, 0, 0), // 임시값
            N("w_chain_be", "arm", Loc.T("번개 사슬 특화"), Loc.T("B 효과 +20% (단계마다)"), new[] { "w_chain_b" }, 1, 180000, 1, 3, 0, 0), // 임시값
            N("w_chain_bx", "arm", Loc.T("★ 번개 사슬 3단계"), Loc.T("발동 확률 ×2 · 위력 ×2"), new[] { "w_chain_be" }, 1, 8000000, 1, 1, 0, 0), // 임시값
            N("w_vac_b", "arm", Loc.T("압축 발사"), Loc.T("삼킨 잔해를 관문 쪽으로 탄환처럼 발사 (관문 없으면 가장 큰 잔해)"), new[] { "w_vac_u" }, 1, 300000, 1, 1, 0, 0), // 임시값
            N("w_vac_be", "arm", Loc.T("압축 발사 특화"), Loc.T("B 효과 +20% (단계마다)"), new[] { "w_vac_b" }, 1, 180000, 1, 3, 0, 0), // 임시값
            N("w_vac_bx", "arm", Loc.T("★ 압축 발사 3단계"), Loc.T("발동 확률 ×2 · 위력 ×2"), new[] { "w_vac_be" }, 1, 8000000, 1, 1, 0, 0), // 임시값
            N("w_mine_b", "arm", Loc.T("추적 기뢰"), Loc.T("기뢰가 가까운 큰 잔해로 천천히 다가감"), new[] { "w_mine_u" }, 1, 300000, 1, 1, 0, 0), // 임시값
            N("w_mine_be", "arm", Loc.T("추적 기뢰 특화"), Loc.T("B 효과 +20% (단계마다)"), new[] { "w_mine_b" }, 1, 180000, 1, 3, 0, 0), // 임시값
            N("w_mine_bx", "arm", Loc.T("★ 추적 기뢰 3단계"), Loc.T("발동 확률 ×2 · 위력 ×2"), new[] { "w_mine_be" }, 1, 8000000, 1, 1, 0, 0), // 임시값
            N("w_frz_b", "arm", Loc.T("빙하 창"), Loc.T("언 잔해를 깨면 일직선 파편이 뒤로 관통"), new[] { "w_frz_u" }, 1, 300000, 1, 1, 0, 0), // 임시값
            N("w_frz_be", "arm", Loc.T("빙하 창 특화"), Loc.T("B 효과 +20% (단계마다)"), new[] { "w_frz_b" }, 1, 180000, 1, 3, 0, 0), // 임시값
            N("w_frz_bx", "arm", Loc.T("★ 빙하 창 3단계"), Loc.T("발동 확률 ×2 · 위력 ×2"), new[] { "w_frz_be" }, 1, 8000000, 1, 1, 0, 0), // 임시값
            N("w_clus_b", "arm", Loc.T("역집중탄"), Loc.T("퍼진 파편이 잠시 뒤 한 점으로 모여 한 번 더 때림"), new[] { "w_clus_u" }, 1, 300000, 1, 1, 0, 0), // 임시값
            N("w_clus_be", "arm", Loc.T("역집중탄 특화"), Loc.T("B 효과 +20% (단계마다)"), new[] { "w_clus_b" }, 1, 180000, 1, 3, 0, 0), // 임시값
            N("w_clus_bx", "arm", Loc.T("★ 역집중탄 3단계"), Loc.T("발동 확률 ×2 · 위력 ×2"), new[] { "w_clus_be" }, 1, 8000000, 1, 1, 0, 0), // 임시값
            N("w_rail_b", "arm", Loc.T("반사 궤도"), Loc.T("화면 끝에서 꺾여 같은 곳을 다시 관통"), new[] { "w_rail_u" }, 1, 300000, 1, 1, 0, 0), // 임시값
            N("w_rail_be", "arm", Loc.T("반사 궤도 특화"), Loc.T("B 효과 +20% (단계마다)"), new[] { "w_rail_b" }, 1, 180000, 1, 3, 0, 0), // 임시값
            N("w_rail_bx", "arm", Loc.T("★ 반사 궤도 3단계"), Loc.T("발동 확률 ×2 · 위력 ×2"), new[] { "w_rail_be" }, 1, 8000000, 1, 1, 0, 0), // 임시값
            N("w_orb_b", "arm", Loc.T("유도 포격"), Loc.T("떨어지기 전 큰 잔해를 한 번 따라감"), new[] { "w_orb_u" }, 1, 300000, 1, 1, 0, 0), // 임시값
            N("w_orb_be", "arm", Loc.T("유도 포격 특화"), Loc.T("B 효과 +20% (단계마다)"), new[] { "w_orb_b" }, 1, 180000, 1, 3, 0, 0), // 임시값
            N("w_orb_bx", "arm", Loc.T("★ 유도 포격 3단계"), Loc.T("발동 확률 ×2 · 위력 ×2"), new[] { "w_orb_be" }, 1, 8000000, 1, 1, 0, 0), // 임시값
            N("x_mis_load", "claw", Loc.T("교차: 미사일 장전"), Loc.T("미사일 한 발 더"), new[] { "c_spin" }, 1, 4000000, 1, 1, 0, 0),   // 임시값
            N("x_har_crit", "claw", Loc.T("교차: 작살 치명"), Loc.T("작살 치명타는 한 번 더 튐"), new[] { "c_crit" }, 1, 4000000, 1, 1, 0, 0),   // 임시값
            N("x_eclipse", "nova", Loc.T("교차: 일식"), Loc.T("별이 블랙홀 안에 들어가면 그 자리에서 충돌파"), new[] { "n_twin" }, 1, 400000000, 1, 1, 0, 0),   // 임시값
            N("x_resonance", "claw", Loc.T("교차: 광선 공명"), Loc.T("빔과 보조 레이저가 1초 안에 같은 잔해를 맞히면 그 잔해 피해 ×1.5"), new[] { "w_laser" }, 1, 400000000, 1, 1, 0, 0),   // 임시값
            N("z0_trail", "claw", Loc.T("조준 잔광"), Loc.T("조준 궤적 0.3초 피해"), new[] { "c_rad" }, 1, 120, 2, 1, 0, 0),   // 임시값
            N("z0_end", "claw", Loc.T("끝점 폭발"), Loc.T("마지막 타격 둘레 피해 20%"), new[] { "c_pow" }, 1, 120, 2, 1, 0, 0),   // 임시값
            N("z0_fuel", "claw", Loc.T("연료통 점화"), Loc.T("연료통 폭발 반경 ×2"), new string[0], 1, 120, 2, 1, 0, 0),   // 임시값
            N("z0_price", "eco", Loc.T("고철 시세표"), Loc.T("표시 잔해 값 ×2"), new[] { "e_val" }, 1, 120, 2, 1, 0, 0),   // 임시값
            N("z0_chain", "hull", Loc.T("탱크 연쇄"), Loc.T("인접 탱크 연쇄 폭발"), new string[0], 1, 120, 2, 1, 0, 0),   // 임시값
            N("z0_weak", "hull", Loc.T("정거장 약점"), Loc.T("3초마다 이동하는 약점 · 주포 피해 ×2 · ×2.5 · ×3"), new string[0], 1, 120, 2, 3, 0, 0),   // 임시값
            N("z1_lock", "claw", Loc.T("정조준"), Loc.T("1초 고정 조준 · 다음 한 발 피해 ×3"), new string[0], 1, 360, 2, 1, 0, 0),   // 임시값
            N("z1_cross", "claw", Loc.T("십자 조준"), Loc.T("1초 고정 조준 · 십자 타격"), new[] { "c_first" }, 1, 360, 2, 1, 0, 0),   // 임시값
            N("z1_ruler", "arm", Loc.T("레이저 자"), Loc.T("레이저 끝 직각 보조선"), new[] { "w_laser" }, 1, 360, 2, 1, 0, 0),   // 임시값
            N("z1_reflect", "arm", Loc.T("반사 레이저"), Loc.T("화면 끝 반사 광선"), new[] { "w_laser" }, 1, 360, 2, 1, 0, 0),   // 임시값
            N("z1_vault", "eco", Loc.T("금고 털이"), Loc.T("금고 값 ×1.5 · ×2 · ×3"), new string[0], 1, 360, 2, 3, 0, 0),   // 임시값
            N("z1_slow", "hull", Loc.T("느린 궤도 조준"), Loc.T("1초 조준 잔해 피해 +50%"), new string[0], 1, 360, 2, 1, 0, 0),   // 임시값
            N("z1_weak", "hull", Loc.T("착륙선 약점"), Loc.T("다리 네 곳 순환 약점 · 주포 피해 ×2 · ×2.5 · ×3"), new string[0], 1, 360, 2, 3, 0, 0),   // 임시값
            N("z2_ice", "claw", Loc.T("얼음 깨기"), Loc.T("얼음 껍질 한 방 파괴"), new[] { "c_pow" }, 1, 1080, 2, 1, 0, 0),   // 임시값
            N("z2_net", "drone", Loc.T("드론 수거망"), Loc.T("드론 경로 조각 수거"), new[] { "d_spd" }, 1, 1080, 2, 1, 0, 0),   // 임시값
            N("z2_patrol", "drone", Loc.T("원형 순찰"), Loc.T("4초마다 조준점 둘레 한 바퀴 · 접촉 8개 · 드론 1회 피해"), new[] { "d_n" }, 1, 1080, 2, 1, 0, 0),   // 임시값
            N("z2_scout", "drone", Loc.T("드론 정찰"), Loc.T("금고 · 블랙박스 우선 표시"), new[] { "d_n" }, 1, 1080, 2, 1, 0, 0),   // 임시값
            N("z2_cash", "eco", Loc.T("현찰 다발"), Loc.T("돈 주머니 지폐 조각 수집"), new string[0], 1, 1080, 2, 1, 0, 0),   // 임시값
            N("z2_storm", "hull", Loc.T("모래 폭풍 돌파"), Loc.T("폭풍 중 조준 반경 +30%"), new string[0], 1, 1080, 2, 1, 0, 0),   // 임시값
            N("z2_weak", "hull", Loc.T("엘리베이터 약점"), Loc.T("위 · 가운데 · 아래 순환 약점 · 주포 피해 ×2 · ×2.5 · ×3"), new string[0], 1, 1080, 2, 3, 0, 0),   // 임시값
            N("z3_split", "claw", Loc.T("쪼개기"), Loc.T("큰 잔해 파편 셋 · 파편 값 +50%"), new[] { "c_first" }, 1, 3240, 2, 1, 0, 0),   // 임시값
            N("z3_aim", "bh", Loc.T("블랙홀 조준"), Loc.T("열린 블랙홀의 느린 조준점 추적"), new[] { "b_n" }, 1, 3240, 2, 1, 0, 0),   // 임시값
            N("z3_fan", "bh", Loc.T("흡입 부채"), Loc.T("조준 방향 부채꼴 선흡입"), new[] { "b_n" }, 1, 3240, 2, 1, 0, 0),   // 임시값
            N("z3_shell", "bh", Loc.T("압축 탄두"), Loc.T("압축 잔해 20개마다 보스 탄두"), new[] { "b_cap" }, 1, 3240, 2, 1, 0, 0),   // 임시값
            N("z3_ore", "eco", Loc.T("광석 감별"), Loc.T("광석 잔해 값 ×2"), new string[0], 1, 3240, 2, 1, 0, 0),   // 임시값
            N("z3_crack", "hull", Loc.T("암석 균열"), Loc.T("광석 파괴 시 인접 광석 균열"), new string[0], 1, 3240, 2, 1, 0, 0),   // 임시값
            N("z3_weak", "hull", Loc.T("채굴기 드릴"), Loc.T("6초마다 2초 약점 개방 · 주포 피해 ×2 · ×2.5 · ×3"), new string[0], 1, 3240, 2, 3, 0, 0),   // 임시값
        };
        public const int NodeCount = 221;   // 임시값
        /// <summary>◆ 핵심 칸 — 돈 + 열쇠 하나 (부품 가게에서 산다). 각성도 여기</summary>
        static readonly HashSet<string> FormerKeyNodes = new HashSet<string> { "o_mega", "w_laser_a", "w_chain_a", "k_claw", "k_drone", "k_bh", "k_eco", "k_route", "w_slot2", "w_vac_a", "w_mine_a", "w_frz_a", "w_clus_a", "w_rail_a", "w_orb_a", "w_laser_b", "w_chain_b", "w_vac_b", "w_mine_b", "w_frz_b", "w_clus_b", "w_rail_b", "w_orb_b", "x_claw_arm", "x_arm_drone", "x_drone_bh", "x_route_claw", "n_twin" };
        public static readonly string[] WeaponName = { Loc.T("집게 빔"), Loc.T("레이저"), Loc.T("전격 구체"), Loc.T("청소기"), Loc.T("기뢰"), Loc.T("냉동"), Loc.T("분열탄"), Loc.T("레일건"), Loc.T("궤도 포격") };
        public static readonly string[] WeaponNode = { null, "w_laser", "w_chain", "w_vac", "w_mine", "w_frz", "w_clus", "w_rail", "w_orb" };
        public static readonly string[] PlanetNode = { null, "p_moon", "p_mars", "p_jup", "p_sat", "p_belt", "p_ura", "p_nep", "p_kui", "p_oort", "p_helio", "p_inter" };   // 09-27 행성 셋 더 (사장님 「끝까지 가려면 행성이 더 있어야」)
        public static readonly Dictionary<string, string> IconAlias = new Dictionary<string, string> { { "z0_trail", "c_rad" }, { "z0_end", "b_br" }, { "z0_fuel", "b_tank" }, { "z0_price", "e_val" }, { "z0_chain", "b_tank" }, { "z0_weak", "h_gate1" }, { "z1_lock", "c_crit" }, { "z1_cross", "c_first" }, { "z1_ruler", "w_laser" }, { "z1_reflect", "w_laser" }, { "z1_vault", "e_vault" }, { "z1_slow", "c_crit" }, { "z1_weak", "h_gate1" }, { "z2_ice", "w_frz" }, { "z2_net", "d_mag" }, { "z2_patrol", "d_pair" }, { "z2_scout", "d_sig" }, { "z2_cash", "e_att" }, { "z2_storm", "c_rad" }, { "z2_weak", "h_gate1" }, { "z3_split", "c_first" }, { "z3_aim", "b_n" }, { "z3_fan", "b_pr" }, { "z3_shell", "b_cap" }, { "z3_ore", "q_rock" }, { "z3_crack", "q_rock" }, { "z3_weak", "h_gate1" }, { "x_mis_load", "c_spin" }, { "x_har_crit", "c_crit" }, { "x_eclipse", "k_bh" }, { "x_resonance", "c_rad" }, { "w_laser", "w_laser_e" }, { "w_laser_u", "c_rad" }, { "w_laser_a", "w_laser_x" }, { "w_chain_u", "w_chain" }, { "w_vac_e", "w_vac_u" }, { "w_mine_e", "w_mine" }, { "w_frz_u", "w_frz" }, { "o_mega", "o_wide" }, { "fh_a", "c_double" }, { "fh_b", "c_spd" }, { "fh_c", "b_chain" }, { "fh_x", "k_claw" }, { "fm_a", "c_double" }, { "fm_b", "c_spd" }, { "fm_c", "b_chain" }, { "fm_x", "k_claw" }, { "w_orb", "q_meteor" }, { "w_orb_u", "b_br" }, { "w_orb_a", "x_route_claw" }, { "w_orb_e", "b_chain" }, { "w_orb_x", "k_claw" }, { "n_seed", "b_n" }, { "n_rate", "s_speed" }, { "n_feed", "b_pr" }, { "n_blast", "b_br" }, { "n_twin", "k_bh" }, { "f_chainload", "c_spin" }, { "x_barrage", "c_over" }, { "f_execute", "c_first" }, { "x_smite", "c_crit" }, { "f_swarm", "d_pair" }, { "x_horde", "k_drone" }, { "f_spot", "d_sig" }, { "x_elite", "d_king" }, { "x_collapse", "b_chain" }, { "f_heavy", "n_blast" }, { "x_hyper", "n_blast" }, { "f_comet", "n_twin" }, { "x_cluster", "n_twin" }, { "x_cash", "e_vault" }, { "x_compound", "e_save" }, { "g_echo", "c_double" }, { "g_pierce", "c_first" }, { "g_curtain", "o_wide" }, { "g_beam_r", "c_rad" }, { "g_mis_n", "fm_a" }, { "g_mis_r", "fm_c" }, { "g_har_b", "fh_a" }, { "g_har_p", "fh_b" }, { "h_pow1", "c_pow" }, { "h_pow2", "c_pow" }, { "h_pow3", "c_pow" }, { "h_luck", "c_crit" }, { "h_dr", "d_n" }, { "h_chain", "b_chain" }, { "h_val", "e_val" }, { "h_shop", "e_shop" }, { "h_fuel", "c_fuel" }, { "h_gate1", "c_pow" }, { "h_gate2", "c_pow" }, { "h_gate3", "c_pow" }, { "h_gate4", "c_pow" }, { "w_laser_b", "w_laser" }, { "w_laser_be", "w_laser" }, { "w_laser_bx", "w_laser" }, { "w_chain_b", "w_chain" }, { "w_chain_be", "w_chain" }, { "w_chain_bx", "w_chain" }, { "w_vac_b", "w_vac" }, { "w_vac_be", "w_vac" }, { "w_vac_bx", "w_vac" }, { "w_mine_b", "w_mine" }, { "w_mine_be", "w_mine" }, { "w_mine_bx", "w_mine" }, { "w_frz_b", "w_frz" }, { "w_frz_be", "w_frz" }, { "w_frz_bx", "w_frz" }, { "w_clus_b", "w_clus" }, { "w_clus_be", "w_clus" }, { "w_clus_bx", "w_clus" }, { "w_rail_b", "w_rail" }, { "w_rail_be", "w_rail" }, { "w_rail_bx", "w_rail" }, { "w_orb_b", "w_orb" }, { "w_orb_be", "w_orb" }, { "w_orb_bx", "w_orb" } };   // 새 초신성 칸은 기존 아이콘을 빌린다
        public static bool Ring4(string id) => id.StartsWith("m_") || (id.StartsWith("w_") && id.EndsWith("_x"));
        public static readonly int[] OrbitOrder = { 0, 1, 2, 5, 3, 4, 6, 7, 8, 9, 10, 11 };          // 가까운 → 먼 (소행성대는 번호 5지만 화성과 목성 사이)
        // ───────────────────────── 정비소 트리 자리 (손으로 격자에 놓았다 · 시안 https://claude.ai/artifact/NLZseBQWXKMGfuAmFDFJcR)
        //    par = 이어지는 앞 칸의 능력 (R = 가운데 청소선) · tile = 그 능력의 몇 번째 칸 뒤 · (x, y) 첫 칸 자리 · (dx, dy) 뻗는 방향
        //    🔴 여는 조건도 이것 — 앞 칸을 사야 이 능력의 첫 칸이 열린다 (게임 · 봇 같은 규칙)
        public struct TreeSpot { public string par; public int tile, x, y, dx, dy; }
        public static readonly Dictionary<string, TreeSpot> Layout = new Dictionary<string, TreeSpot>
        {
            { "c_pow", new TreeSpot { par = "R", tile = 0, x = 0, y = -1, dx = 0, dy = 0 } },
            { "c_rad", new TreeSpot { par = "R", tile = 0, x = -1, y = -1, dx = 0, dy = 0 } },
            { "c_spd", new TreeSpot { par = "c_pow", tile = 3, x = 0, y = -4, dx = 0, dy = 0 } },
            { "c_fuel", new TreeSpot { par = "R", tile = 0, x = -1, y = 0, dx = 0, dy = 0 } },
            { "c_crit", new TreeSpot { par = "c_first", tile = 3, x = 0, y = -5, dx = 0, dy = 0 } },
            { "c_double", new TreeSpot { par = "c_first", tile = 3, x = 1, y = -5, dx = 0, dy = 0 } },
            { "c_magnet", new TreeSpot { par = "c_twin", tile = 4, x = -2, y = -1, dx = 0, dy = 0 } },
            { "c_over", new TreeSpot { par = "c_spin", tile = 3, x = 0, y = -6, dx = 0, dy = 0 } },
            { "d_n", new TreeSpot { par = "R", tile = 0, x = 1, y = 0, dx = 0, dy = 0 } },
            { "d_spd", new TreeSpot { par = "d_n", tile = 3, x = 1, y = 1, dx = 0, dy = 0 } },
            { "d_reach", new TreeSpot { par = "d_n", tile = 5, x = 1, y = -1, dx = 0, dy = 0 } },
            { "d_mag", new TreeSpot { par = "d_spd", tile = 5, x = 1, y = 2, dx = 0, dy = 0 } },
            { "d_sig", new TreeSpot { par = "d_spd", tile = 5, x = 0, y = 1, dx = 0, dy = 0 } },
            { "d_grade", new TreeSpot { par = "d_king", tile = 5, x = 1, y = -2, dx = 0, dy = 0 } },
            { "d_fix", new TreeSpot { par = "d_mag", tile = 2, x = 2, y = 2, dx = 0, dy = 0 } },
            { "d_pair", new TreeSpot { par = "d_mag", tile = 3, x = 0, y = 2, dx = 0, dy = 0 } },
            { "d_fact", new TreeSpot { par = "d_pair", tile = 1, x = 0, y = 3, dx = 0, dy = 0 } },
            { "b_n", new TreeSpot { par = "R", tile = 0, x = -3, y = 1, dx = 0, dy = 0 } },
            { "c_find", new TreeSpot { par = "c_fuel", tile = 5, x = -1, y = 1, dx = 0, dy = 0 } },
            { "s_speed", new TreeSpot { par = "b_n", tile = 4, x = -3, y = 2, dx = 0, dy = 0 } },
            { "b_pr", new TreeSpot { par = "b_n", tile = 4, x = -4, y = 1, dx = 0, dy = 0 } },
            { "b_cap", new TreeSpot { par = "b_n", tile = 1, x = -4, y = 2, dx = 0, dy = 0 } },
            { "b_pf", new TreeSpot { par = "b_pr", tile = 5, x = -5, y = 1, dx = 0, dy = 0 } },
            { "b_br", new TreeSpot { par = "b_cap", tile = 3, x = -5, y = 2, dx = 0, dy = 0 } },
            { "b_chain", new TreeSpot { par = "b_after", tile = 2, x = -5, y = 3, dx = 0, dy = 0 } },
            { "b_pack", new TreeSpot { par = "b_pf", tile = 5, x = -5, y = 4, dx = 0, dy = 0 } },
            { "o_wide", new TreeSpot { par = "c_fuel", tile = 2, x = -2, y = 0, dx = 0, dy = 0 } },
            { "e_val", new TreeSpot { par = "R", tile = 0, x = -4, y = -1, dx = 0, dy = 0 } },
            { "e_vault", new TreeSpot { par = "e_val", tile = 4, x = -4, y = 0, dx = 0, dy = 0 } },
            { "e_att", new TreeSpot { par = "e_val", tile = 5, x = -5, y = -1, dx = 0, dy = 0 } },
            { "e_quest", new TreeSpot { par = "e_val", tile = 2, x = -3, y = -1, dx = 0, dy = 0 } },
            { "e_tip", new TreeSpot { par = "e_att", tile = 5, x = -6, y = -1, dx = 0, dy = 0 } },
            { "e_save", new TreeSpot { par = "e_val", tile = 5, x = -4, y = -2, dx = 0, dy = 0 } },
            { "e_used", new TreeSpot { par = "e_save", tile = 3, x = -5, y = -2, dx = 0, dy = 0 } },
            { "p_moon", new TreeSpot { par = "c_fuel", tile = 1, x = -1, y = -4, dx = 0, dy = 0 } },
            { "p_mars", new TreeSpot { par = "p_moon", tile = 1, x = -2, y = -4, dx = 0, dy = 0 } },
            { "p_jup", new TreeSpot { par = "p_mars", tile = 1, x = -3, y = -4, dx = 0, dy = 0 } },
            { "p_sat", new TreeSpot { par = "p_jup", tile = 1, x = -3, y = -5, dx = 0, dy = 0 } },
            { "p_belt", new TreeSpot { par = "p_mars", tile = 1, x = -2, y = -5, dx = 0, dy = 0 } },
            { "p_ura", new TreeSpot { par = "p_sat", tile = 1, x = -4, y = -5, dx = 0, dy = 0 } },
            { "p_nep", new TreeSpot { par = "p_ura", tile = 1, x = -4, y = -4, dx = 0, dy = 0 } },
            { "p_kui", new TreeSpot { par = "p_nep", tile = 1, x = -5, y = -4, dx = 0, dy = 0 } },
            { "p_oort", new TreeSpot { par = "p_kui", tile = 1, x = -5, y = -5, dx = 0, dy = 0 } },
            { "p_helio", new TreeSpot { par = "p_oort", tile = 1, x = -5, y = -6, dx = 0, dy = 0 } },
            { "p_inter", new TreeSpot { par = "p_helio", tile = 1, x = -4, y = -6, dx = 0, dy = 0 } },
            { "m_claw", new TreeSpot { par = "k_claw", tile = 1, x = 1, y = -7, dx = 0, dy = 0 } },
            { "m_crit", new TreeSpot { par = "c_double", tile = 1, x = 0, y = -8, dx = 0, dy = 0 } },
            { "m_fuel", new TreeSpot { par = "k_claw", tile = 1, x = -1, y = -8, dx = 0, dy = 0 } },
            { "m_drone", new TreeSpot { par = "k_drone", tile = 1, x = -1, y = 4, dx = 0, dy = 0 } },
            { "m_dcount", new TreeSpot { par = "k_drone", tile = 1, x = 0, y = 5, dx = 0, dy = 0 } },
            { "m_bh", new TreeSpot { par = "k_bh", tile = 1, x = -2, y = 3, dx = 0, dy = 0 } },
            { "m_val", new TreeSpot { par = "k_eco", tile = 1, x = -7, y = -2, dx = 0, dy = 0 } },
            { "m_route", new TreeSpot { par = "k_route", tile = 1, x = -2, y = -6, dx = 0, dy = 0 } },
            { "w_laser_x", new TreeSpot { par = "w_laser_e", tile = 3, x = 3, y = -4, dx = 0, dy = 0 } },
            { "w_vac_x", new TreeSpot { par = "w_vac_e", tile = 3, x = 5, y = -4, dx = 0, dy = 0 } },
            { "w_mine_x", new TreeSpot { par = "w_mine_e", tile = 3, x = 6, y = -4, dx = 0, dy = 0 } },
            { "w_rail_x", new TreeSpot { par = "w_rail_e", tile = 3, x = 9, y = -4, dx = 0, dy = 0 } },
            { "v_volley", new TreeSpot { par = "w_laser", tile = 1, x = 2, y = 1, dx = 0, dy = 0 } },
            { "w_laser", new TreeSpot { par = "d_n", tile = 2, x = 2, y = 0, dx = 0, dy = 0 } },
            { "w_laser_u", new TreeSpot { par = "w_laser", tile = 1, x = 3, y = -1, dx = 0, dy = 0 } },
            { "w_laser_a", new TreeSpot { par = "w_laser_u", tile = 2, x = 3, y = -2, dx = 0, dy = 0 } },
            { "w_chain", new TreeSpot { par = "w_laser", tile = 1, x = 4, y = 0, dx = 0, dy = 0 } },
            { "w_chain_u", new TreeSpot { par = "w_chain", tile = 1, x = 4, y = -1, dx = 0, dy = 0 } },
            { "w_chain_a", new TreeSpot { par = "w_chain_u", tile = 1, x = 4, y = -2, dx = 0, dy = 0 } },
            { "e_shop", new TreeSpot { par = "e_save", tile = 2, x = -4, y = -3, dx = 0, dy = 0 } },
            { "k_claw", new TreeSpot { par = "c_over", tile = 1, x = 0, y = -7, dx = 0, dy = 0 } },
            { "k_drone", new TreeSpot { par = "d_fact", tile = 2, x = 0, y = 4, dx = 0, dy = 0 } },
            { "k_bh", new TreeSpot { par = "s_speed", tile = 4, x = -2, y = 2, dx = 0, dy = 0 } },
            { "k_eco", new TreeSpot { par = "e_used", tile = 3, x = -6, y = -2, dx = 0, dy = 0 } },
            { "k_route", new TreeSpot { par = "p_sat", tile = 1, x = -3, y = -6, dx = 0, dy = 0 } },
            { "w_slot2", new TreeSpot { par = "w_laser", tile = 1, x = 2, y = -1, dx = 0, dy = 0 } },
            { "q_meteor", new TreeSpot { par = "b_chain", tile = 5, x = -4, y = 3, dx = 0, dy = 0 } },
            { "q_sling", new TreeSpot { par = "b_pack", tile = 5, x = -4, y = 4, dx = 0, dy = 0 } },
            { "q_rock", new TreeSpot { par = "p_jup", tile = 1, x = -3, y = -3, dx = 0, dy = 0 } },
            { "q_gold", new TreeSpot { par = "o_wide", tile = 5, x = -3, y = 0, dx = 0, dy = 0 } },
            { "o_mega", new TreeSpot { par = "o_wide", tile = 5, x = -2, y = 1, dx = 0, dy = 0 } },   // ◆ 궤도 확장 줄 끝 위
            { "q_lazy", new TreeSpot { par = "d_fix", tile = 3, x = 3, y = 2, dx = 0, dy = 0 } },
            { "w_vac", new TreeSpot { par = "w_chain", tile = 1, x = 5, y = 0, dx = 0, dy = 0 } },
            { "w_vac_u", new TreeSpot { par = "w_vac", tile = 1, x = 5, y = -1, dx = 0, dy = 0 } },
            { "w_vac_a", new TreeSpot { par = "w_vac_u", tile = 2, x = 5, y = -2, dx = 0, dy = 0 } },
            { "w_mine", new TreeSpot { par = "w_vac", tile = 1, x = 6, y = 0, dx = 0, dy = 0 } },
            { "w_mine_u", new TreeSpot { par = "w_mine", tile = 1, x = 6, y = -1, dx = 0, dy = 0 } },
            { "w_mine_a", new TreeSpot { par = "w_mine_u", tile = 2, x = 6, y = -2, dx = 0, dy = 0 } },
            { "w_frz", new TreeSpot { par = "w_mine", tile = 1, x = 7, y = 0, dx = 0, dy = 0 } },
            { "w_frz_u", new TreeSpot { par = "w_frz", tile = 1, x = 7, y = -1, dx = 0, dy = 0 } },
            { "w_frz_a", new TreeSpot { par = "w_frz_u", tile = 1, x = 7, y = -2, dx = 0, dy = 0 } },
            { "w_clus", new TreeSpot { par = "w_frz", tile = 1, x = 8, y = 0, dx = 0, dy = 0 } },
            { "w_clus_u", new TreeSpot { par = "w_clus", tile = 1, x = 8, y = -1, dx = 0, dy = 0 } },
            { "w_clus_a", new TreeSpot { par = "w_clus_u", tile = 1, x = 8, y = -2, dx = 0, dy = 0 } },
            { "w_rail", new TreeSpot { par = "w_clus", tile = 1, x = 9, y = 0, dx = 0, dy = 0 } },
            { "w_rail_u", new TreeSpot { par = "w_rail", tile = 1, x = 9, y = -1, dx = 0, dy = 0 } },
            { "w_laser_e", new TreeSpot { par = "w_laser_a", tile = 1, x = 3, y = -3, dx = 0, dy = 0 } },
            { "w_vac_e", new TreeSpot { par = "w_vac_a", tile = 1, x = 5, y = -3, dx = 0, dy = 0 } },
            { "w_mine_e", new TreeSpot { par = "w_mine_a", tile = 1, x = 6, y = -3, dx = 0, dy = 0 } },
            { "w_rail_e", new TreeSpot { par = "w_rail_a", tile = 1, x = 9, y = -3, dx = 0, dy = 0 } },
            { "w_rail_a", new TreeSpot { par = "w_rail_u", tile = 2, x = 9, y = -2, dx = 0, dy = 0 } },
            { "w_orb", new TreeSpot { par = "w_rail", tile = 1, x = 10, y = 0, dx = 0, dy = 0 } },   // ☄ 11-27 궤도 포격 — 레일건 줄 바로 위 같은 꼴
            { "w_orb_u", new TreeSpot { par = "w_orb", tile = 1, x = 10, y = -1, dx = 0, dy = 0 } },
            { "w_orb_a", new TreeSpot { par = "w_orb_u", tile = 2, x = 10, y = -2, dx = 0, dy = 0 } },
            { "w_orb_e", new TreeSpot { par = "w_orb_a", tile = 1, x = 10, y = -3, dx = 0, dy = 0 } },
            { "w_orb_x", new TreeSpot { par = "w_orb_e", tile = 3, x = 10, y = -4, dx = 0, dy = 0 } },
            { "w_laser_b", new TreeSpot { par = "w_laser_u", tile = 2, x = 3, y = -2, dx = 0, dy = 0 } },
            { "w_laser_be", new TreeSpot { par = "w_laser_b", tile = 1, x = 3, y = -3, dx = 0, dy = 0 } },
            { "w_laser_bx", new TreeSpot { par = "w_laser_be", tile = 3, x = 3, y = -4, dx = 0, dy = 0 } },
            { "w_chain_b", new TreeSpot { par = "w_chain_u", tile = 2, x = 4, y = -2, dx = 0, dy = 0 } },
            { "w_chain_be", new TreeSpot { par = "w_chain_b", tile = 1, x = 4, y = -3, dx = 0, dy = 0 } },
            { "w_chain_bx", new TreeSpot { par = "w_chain_be", tile = 3, x = 4, y = -4, dx = 0, dy = 0 } },
            { "w_vac_b", new TreeSpot { par = "w_vac_u", tile = 2, x = 5, y = -2, dx = 0, dy = 0 } },
            { "w_vac_be", new TreeSpot { par = "w_vac_b", tile = 1, x = 5, y = -3, dx = 0, dy = 0 } },
            { "w_vac_bx", new TreeSpot { par = "w_vac_be", tile = 3, x = 5, y = -4, dx = 0, dy = 0 } },
            { "w_mine_b", new TreeSpot { par = "w_mine_u", tile = 2, x = 6, y = -2, dx = 0, dy = 0 } },
            { "w_mine_be", new TreeSpot { par = "w_mine_b", tile = 1, x = 6, y = -3, dx = 0, dy = 0 } },
            { "w_mine_bx", new TreeSpot { par = "w_mine_be", tile = 3, x = 6, y = -4, dx = 0, dy = 0 } },
            { "w_frz_b", new TreeSpot { par = "w_frz_u", tile = 2, x = 7, y = -2, dx = 0, dy = 0 } },
            { "w_frz_be", new TreeSpot { par = "w_frz_b", tile = 1, x = 7, y = -3, dx = 0, dy = 0 } },
            { "w_frz_bx", new TreeSpot { par = "w_frz_be", tile = 3, x = 7, y = -4, dx = 0, dy = 0 } },
            { "w_clus_b", new TreeSpot { par = "w_clus_u", tile = 2, x = 8, y = -2, dx = 0, dy = 0 } },
            { "w_clus_be", new TreeSpot { par = "w_clus_b", tile = 1, x = 8, y = -3, dx = 0, dy = 0 } },
            { "w_clus_bx", new TreeSpot { par = "w_clus_be", tile = 3, x = 8, y = -4, dx = 0, dy = 0 } },
            { "w_rail_b", new TreeSpot { par = "w_rail_u", tile = 2, x = 9, y = -2, dx = 0, dy = 0 } },
            { "w_rail_be", new TreeSpot { par = "w_rail_b", tile = 1, x = 9, y = -3, dx = 0, dy = 0 } },
            { "w_rail_bx", new TreeSpot { par = "w_rail_be", tile = 3, x = 9, y = -4, dx = 0, dy = 0 } },
            { "w_orb_b", new TreeSpot { par = "w_orb_u", tile = 2, x = 10, y = -2, dx = 0, dy = 0 } },
            { "w_orb_be", new TreeSpot { par = "w_orb_b", tile = 1, x = 10, y = -3, dx = 0, dy = 0 } },
            { "w_orb_bx", new TreeSpot { par = "w_orb_be", tile = 3, x = 10, y = -4, dx = 0, dy = 0 } },
            { "x_claw_arm", new TreeSpot { par = "c_magnet", tile = 3, x = -2, y = -2, dx = 0, dy = 0 } },
            { "x_arm_drone", new TreeSpot { par = "d_grade", tile = 3, x = 2, y = -2, dx = 0, dy = 0 } },
            { "x_drone_bh", new TreeSpot { par = "d_fix", tile = 3, x = 2, y = 3, dx = 0, dy = 0 } },
            { "x_route_claw", new TreeSpot { par = "c_double", tile = 5, x = 1, y = -6, dx = 0, dy = 0 } },
            { "i_claw", new TreeSpot { par = "k_claw", tile = 1, x = -1, y = -7, dx = 0, dy = 0 } },
            { "i_drone", new TreeSpot { par = "d_grade", tile = 1, x = 1, y = 4, dx = 0, dy = 0 } },
            { "i_bh", new TreeSpot { par = "k_bh", tile = 1, x = -1, y = 2, dx = 0, dy = 0 } },
            { "i_eco", new TreeSpot { par = "k_eco", tile = 1, x = -6, y = -3, dx = 0, dy = 0 } },
            { "i_route", new TreeSpot { par = "k_route", tile = 1, x = -3, y = -7, dx = 0, dy = 0 } },
            // 🔫 11-25 배 전용 칸 — 빔 위력 줄 위 빈 자리(가운데 위 3×3)에 감아 올림 · 배마다 같은 자리 (한 번에 한 배 것만 보임 · 원본은 주포 특화 칩 아래)
            { "fh_a", new TreeSpot { par = "c_pow", tile = 5, x = 2, y = -3, dx = 0, dy = 0 } },
            { "fh_b", new TreeSpot { par = "fh_a", tile = 3, x = 2, y = -4, dx = 0, dy = 0 } },
            { "fh_c", new TreeSpot { par = "fh_b", tile = 3, x = 2, y = -5, dx = 0, dy = 0 } },
            { "fh_x", new TreeSpot { par = "fh_c", tile = 2, x = 2, y = -6, dx = 0, dy = 0 } },
            { "fm_a", new TreeSpot { par = "c_pow", tile = 5, x = 0, y = -2, dx = 0, dy = 0 } },
            { "fm_b", new TreeSpot { par = "fm_a", tile = 3, x = -1, y = -2, dx = 0, dy = 0 } },
            { "fm_c", new TreeSpot { par = "fm_b", tile = 3, x = -1, y = -3, dx = 0, dy = 0 } },
            { "fm_x", new TreeSpot { par = "fm_c", tile = 2, x = 0, y = -3, dx = 0, dy = 0 } },
            { "c_spin", new TreeSpot { par = "c_spd", tile = 2, x = 1, y = -4, dx = 0, dy = 0 } },
            { "e_brink", new TreeSpot { par = "e_tip", tile = 3, x = -7, y = -1, dx = 0, dy = 0 } },
            { "n_seed", new TreeSpot { par = "R", tile = 0, x = 3, y = 1, dx = 0, dy = 0 } },
            { "n_rate", new TreeSpot { par = "n_seed", tile = 1, x = 4, y = 1, dx = 0, dy = 0 } },
            { "n_feed", new TreeSpot { par = "n_rate", tile = 1, x = 4, y = 2, dx = 0, dy = 0 } },
            { "n_blast", new TreeSpot { par = "n_rate", tile = 4, x = 5, y = 1, dx = 0, dy = 0 } },
            { "n_twin", new TreeSpot { par = "n_seed", tile = 1, x = 5, y = 2, dx = 0, dy = 0 } },
            { "c_first", new TreeSpot { par = "c_spd", tile = 3, x = -1, y = -5, dx = 0, dy = 0 } },
            { "c_twin", new TreeSpot { par = "c_rad", tile = 3, x = -2, y = 0, dx = 0, dy = 0 } },
            { "d_home", new TreeSpot { par = "d_n", tile = 3, x = 2, y = 1, dx = 0, dy = 0 } },
            { "b_after", new TreeSpot { par = "b_br", tile = 3, x = -6, y = 3, dx = 0, dy = 0 } },
            { "d_king", new TreeSpot { par = "d_reach", tile = 5, x = 2, y = -1, dx = 0, dy = 0 } },
            { "f_chainload", new TreeSpot { par = "k_claw", tile = 1, x = 0, y = -9 } },
            { "x_barrage", new TreeSpot { par = "f_chainload", tile = 1, x = 0, y = -10 } },
            { "f_execute", new TreeSpot { par = "m_crit", tile = 1, x = 1, y = -9 } },
            { "x_smite", new TreeSpot { par = "f_execute", tile = 1, x = 1, y = -10 } },
            { "f_swarm", new TreeSpot { par = "m_dcount", tile = 1, x = 0, y = 6 } },
            { "x_horde", new TreeSpot { par = "f_swarm", tile = 1, x = 0, y = 7 } },
            { "f_spot", new TreeSpot { par = "i_drone", tile = 1, x = 1, y = 5 } },
            { "x_elite", new TreeSpot { par = "f_spot", tile = 1, x = 1, y = 6 } },
            { "x_collapse", new TreeSpot { par = "q_meteor", tile = 1, x = -6, y = 5 } },
            { "f_heavy", new TreeSpot { par = "n_blast", tile = 1, x = 6, y = 1 } },
            { "x_hyper", new TreeSpot { par = "f_heavy", tile = 1, x = 7, y = 1 } },
            { "f_comet", new TreeSpot { par = "n_twin", tile = 1, x = 6, y = 2 } },
            { "x_cluster", new TreeSpot { par = "f_comet", tile = 1, x = 7, y = 2 } },
            { "x_cash", new TreeSpot { par = "e_brink", tile = 1, x = -8, y = -1 } },
            { "x_compound", new TreeSpot { par = "k_eco", tile = 1, x = -8, y = -2 } },
            { "g_echo", new TreeSpot { par = "c_pow", tile = 1, x = -2, y = -9 } },   // 임시값
            { "g_pierce", new TreeSpot { par = "g_echo", tile = 1, x = -2, y = -10 } },   // 임시값
            { "g_curtain", new TreeSpot { par = "g_pierce", tile = 1, x = -2, y = -11 } },   // 임시값
            { "g_beam_r", new TreeSpot { par = "c_pow", tile = 1, x = -3, y = -9 } },   // 임시값
            { "g_mis_n", new TreeSpot { par = "fm_a", tile = 1, x = -1, y = -9 } },   // 임시값
            { "g_mis_r", new TreeSpot { par = "g_mis_n", tile = 1, x = -1, y = -10 } },   // 임시값
            { "g_har_b", new TreeSpot { par = "fh_a", tile = 1, x = 2, y = -7 } },   // 임시값
            { "g_har_p", new TreeSpot { par = "g_har_b", tile = 1, x = 2, y = -8 } },   // 임시값
            { "h_pow1", new TreeSpot { par = "c_pow", tile = 1, x = 3, y = -9 } },   // 임시값
            { "h_pow2", new TreeSpot { par = "c_first", tile = 1, x = 3, y = -10 } },   // 임시값
            { "h_pow3", new TreeSpot { par = "f_execute", tile = 1, x = 3, y = -11 } },   // 임시값
            { "h_luck", new TreeSpot { par = "c_crit", tile = 1, x = 4, y = -9 } },   // 임시값
            { "h_dr", new TreeSpot { par = "d_fact", tile = 1, x = 0, y = 8 } },   // 임시값
            { "h_chain", new TreeSpot { par = "b_chain", tile = 1, x = -6, y = 6 } },   // 임시값
            { "h_val", new TreeSpot { par = "e_val", tile = 1, x = -7, y = 0 } },   // 임시값
            { "h_shop", new TreeSpot { par = "e_used", tile = 1, x = -9, y = -2 } },   // 임시값
            { "h_fuel", new TreeSpot { par = "c_fuel", tile = 1, x = -8, y = 2 } },   // 임시값
            { "h_gate1", new TreeSpot { par = "h_fuel", tile = 1, x = -9, y = 2 } },   // 임시값
            { "h_gate2", new TreeSpot { par = "h_gate1", tile = 1, x = -10, y = 2 } },   // 임시값
            { "h_gate3", new TreeSpot { par = "h_gate2", tile = 1, x = -9, y = 3 } },   // 임시값
            { "h_gate4", new TreeSpot { par = "h_gate3", tile = 1, x = -10, y = 3 } },   // 임시값
            { "x_mis_load", new TreeSpot { par = "c_spin", tile = 1, x = -2, y = -11 } },   // 임시값
            { "x_har_crit", new TreeSpot { par = "c_crit", tile = 1, x = 2, y = -11 } },   // 임시값
            { "x_eclipse", new TreeSpot { par = "n_twin", tile = 1, x = 7, y = -11 } },   // 임시값
            { "x_resonance", new TreeSpot { par = "w_laser", tile = 1, x = -5, y = -11 } },   // 임시값
            { "z0_trail", new TreeSpot { par = "c_rad", tile = 1, x = 15, y = -12 } },   // 임시값
            { "z0_end", new TreeSpot { par = "c_pow", tile = 1, x = 16, y = -12 } },   // 임시값
            { "z0_fuel", new TreeSpot { par = "R", tile = 1, x = 17, y = -12 } },   // 임시값
            { "z0_price", new TreeSpot { par = "e_val", tile = 1, x = 18, y = -12 } },   // 임시값
            { "z0_chain", new TreeSpot { par = "R", tile = 1, x = 19, y = -12 } },   // 임시값
            { "z0_weak", new TreeSpot { par = "R", tile = 1, x = 20, y = -12 } },   // 임시값
            { "z1_lock", new TreeSpot { par = "R", tile = 1, x = 29, y = -12 } },   // 임시값
            { "z1_cross", new TreeSpot { par = "c_first", tile = 1, x = 23, y = -13 } },   // 임시값
            { "z1_ruler", new TreeSpot { par = "w_laser", tile = 1, x = 24, y = -13 } },   // 임시값
            { "z1_reflect", new TreeSpot { par = "w_laser", tile = 1, x = 25, y = -13 } },   // 임시값
            { "z1_vault", new TreeSpot { par = "R", tile = 1, x = 26, y = -13 } },   // 임시값
            { "z1_slow", new TreeSpot { par = "R", tile = 1, x = 27, y = -13 } },   // 임시값
            { "z1_weak", new TreeSpot { par = "R", tile = 1, x = 28, y = -13 } },   // 임시값
            { "z2_ice", new TreeSpot { par = "c_pow", tile = 1, x = 37, y = -13 } },   // 임시값
            { "z2_net", new TreeSpot { par = "d_spd", tile = 1, x = 31, y = -14 } },   // 임시값
            { "z2_patrol", new TreeSpot { par = "d_n", tile = 1, x = 32, y = -14 } },   // 임시값
            { "z2_scout", new TreeSpot { par = "d_n", tile = 1, x = 33, y = -14 } },   // 임시값
            { "z2_cash", new TreeSpot { par = "R", tile = 1, x = 34, y = -14 } },   // 임시값
            { "z2_storm", new TreeSpot { par = "R", tile = 1, x = 35, y = -14 } },   // 임시값
            { "z2_weak", new TreeSpot { par = "R", tile = 1, x = 36, y = -14 } },   // 임시값
            { "z3_split", new TreeSpot { par = "c_first", tile = 1, x = 45, y = -14 } },   // 임시값
            { "z3_aim", new TreeSpot { par = "b_n", tile = 1, x = 39, y = -15 } },   // 임시값
            { "z3_fan", new TreeSpot { par = "b_n", tile = 1, x = 40, y = -15 } },   // 임시값
            { "z3_shell", new TreeSpot { par = "b_cap", tile = 1, x = 41, y = -15 } },   // 임시값
            { "z3_ore", new TreeSpot { par = "R", tile = 1, x = 42, y = -15 } },   // 임시값
            { "z3_crack", new TreeSpot { par = "R", tile = 1, x = 43, y = -15 } },   // 임시값
            { "z3_weak", new TreeSpot { par = "R", tile = 1, x = 44, y = -15 } },   // 임시값
        };
        public static readonly string[] IconOrder = { "c_pow", "c_rad", "c_spd", "c_fuel", "c_crit", "c_double", "c_magnet", "c_over", "o_wide", "c_find", "d_n", "d_spd", "d_reach", "d_mag", "d_sig", "d_grade", "d_fix", "d_pair", "d_fact", "b_n", "s_speed", "b_pr", "b_cap", "b_pf", "b_br", "b_chain", "b_pack", "e_val", "e_vault", "e_att", "e_quest", "e_tip", "e_save", "e_used", "R", "a_open", "a_auto", "a_read", "a_ins", "a_big", "p_moon", "p_mars", "p_jup", "p_sat", "w_laser", "w_laser_u", "w_laser_a", "w_chain", "w_chain_u", "w_chain_a", "e_shop", "k_claw", "k_drone", "k_bh", "k_eco", "k_route", "w_slot2", "q_insider", "q_rage", "q_front", "q_meteor", "q_sling", "q_tour", "q_rock", "q_gold", "q_lazy", "w_vac", "w_vac_u", "w_vac_a", "w_mine", "w_mine_u", "w_mine_a", "w_frz", "w_frz_u", "w_frz_a", "w_clus", "w_clus_u", "w_clus_a", "unused_form_a0", "unused_form_a", "unused_form_b", "w_rail", "w_rail_u", "w_rail_a", "x_claw_arm", "x_arm_drone", "x_drone_bh", "x_eco_route", "x_route_claw", "i_claw", "i_drone", "i_bh", "i_eco", "i_route", "p_belt", "p_ura", "p_nep", "p_kui", "w_laser_e", "w_chain_u", "w_vac_e", "w_mine_e", "w_frz_u", "w_clus_u", "unused_form_c", "w_rail_e", "l_more", "l_luck", "l_free", "l_jack", "m_claw", "m_crit", "m_fuel", "m_drone", "m_dcount", "m_bh", "m_val", "m_route", "w_laser_x", "w_chain_a", "w_vac_x", "w_mine_x", "w_frz_a", "w_clus_a", "unused_form_x", "w_rail_x", "v_volley", "l_wild", "l_again", "b_tank", "b_det", "e_convoy", "s_tanker", "c_spin", "c_breath", "s_recycle", "e_brink", "e_bounty", "b_manual", "b_ignite", "f_perma", "d_escort", "c_first", "c_twin", "d_home", "b_after", "d_king", "f_chainload", "x_barrage", "f_execute", "x_smite", "f_swarm", "x_horde", "f_spot", "x_elite", "x_collapse", "f_heavy", "x_hyper", "f_comet", "x_cluster", "x_cash", "x_compound", "g_echo", "g_pierce", "g_curtain", "g_beam_r", "g_mis_n", "g_mis_r", "g_har_b", "g_har_p", "h_pow1", "h_pow2", "h_pow3", "h_luck", "h_dr", "h_chain", "h_val", "h_shop", "h_fuel", "h_gate1", "h_gate2", "h_gate3", "h_gate4", "w_laser_b", "w_laser_be", "w_laser_bx", "w_chain_b", "w_chain_be", "w_chain_bx", "w_vac_b", "w_vac_be", "w_vac_bx", "w_mine_b", "w_mine_be", "w_mine_bx", "w_frz_b", "w_frz_be", "w_frz_bx", "w_clus_b", "w_clus_be", "w_clus_bx", "w_rail_b", "w_rail_be", "w_rail_bx", "w_orb_b", "w_orb_be", "w_orb_bx", "x_mis_load", "x_har_crit", "x_eclipse", "x_resonance", "z0_trail", "z0_end", "z0_fuel", "z0_price", "z0_chain", "z0_weak", "z1_lock", "z1_cross", "z1_ruler", "z1_reflect", "z1_vault", "z1_slow", "z1_weak", "z2_ice", "z2_net", "z2_patrol", "z2_scout", "z2_cash", "z2_storm", "z2_weak", "z3_split", "z3_aim", "z3_fan", "z3_shell", "z3_ore", "z3_crack", "z3_weak" };   // 11-25 tree_icons 칸 순서 그대로 (10-20 시트 f50789e7) · 없어진 칸 이름도 자리로 남김 (빼면 뒤 아이콘이 밀린다)
        public static string VisBranch(string id) => FinishIds.Contains(id) ? Nodes[NodeIx[id]].branch : id.StartsWith("w_") ? "arm" : id.StartsWith("x_") ? "cross" : id == "c_fuel" || id == "o_wide" || id == "o_mega" || id == "c_find" ? "hull" : id == "s_speed" ? "bh" : Nodes[NodeIx[id]].branch;

        static Node N(string id, string br, string name, string desc, string[] par, int seg, double first, double mult, int max, int depth, int lane)
            => new Node { id = id, branch = br, name = name, desc = desc, par = par, seg = seg, first = first, mult = mult, max = id == "o_wide" ? max : Math.Min(max, 3), depth = depth, lane = lane };   // 임시값
        static readonly Dictionary<string, int> NodeIx = new Dictionary<string, int>();
        public static readonly string[] BranchIds = { "claw", "drone", "bh", "eco", "nova" };
        public static readonly string[] BranchNames = { Loc.T("빔 · 선체"), Loc.T("드론 격납고"), Loc.T("블랙홀 · 보급"), Loc.T("사무실"), Loc.T("초신성 씨앗") };
        public static readonly int[] BranchNeed = { 0, 1, 2, 0, 1 };

        // 💳 배 값 (09-30 사장님 「배 사기가 쉽다 — 파산을 많이 한 사람이 모으게」): 파산 신용은 청구서 3장 ≈ 20 · 5장 ≈ 50 · 11장 ≈ 270
        //    → 처음 60~200 으로 올렸다가 사장님 「딱 반으로」 → 30~100. 분열탄선은 청구서 5~6장 파산 두어 번. 11-28 산탄선 · 레이저선 뺌 · 값 오르는 순으로 늘어놓고 작살선은 맨 뒤 120(임시) — 합 435 (격납고 강화와 나눠 쓴다)
        public struct ShipDef { public string id, name, weapon, trait, desc; public int price; }
        public static readonly ShipDef[] Ships =
        {
            new ShipDef { id = "old",     name = Loc.T("낡은 청소선"), weapon = Loc.T("빔"),   trait = Loc.T("무난"), price = 0, desc = Loc.T("처음부터 있는 배. 한 점을 겨누는 빔 — 특출난 건 없지만 모자란 것도 없음") },
            new ShipDef { id = "missile", name = Loc.T("미사일선"), weapon = Loc.T("유도 미사일"), trait = Loc.T("쫓기"), price = 60, desc = Loc.T("조준점 둘레 잔해를 추적하는 유도 미사일") },   // 임시값
            new ShipDef { id = "harpoon", name = Loc.T("작살선"), weapon = Loc.T("작살"), trait = Loc.T("이어 튀기"), price = 120, desc = Loc.T("조준점 가까운 잔해부터 꺾여 날아 다음 잔해로 이어 튀는 작살") },   // 임시값
        };
        public const int MissileShip = 1, HarpoonShip = 2;   // 판 32 배 번호 = Ships 차례 (값 오르는 순 · 작살선이 마지막) — 번호에 기대는 곳은 이 이름만 쓴다
        public int Ship => S.main >= 0 && S.main < Ships.Length ? S.main : 0;
        // 🎨 트리 칸 이름 · 설명 — 배마다 (작살선이면 빔 칸이 작살 칸으로 읽힌다 · 09-26)
        static readonly System.Collections.Generic.Dictionary<string, string[]> HarpoonNode = new System.Collections.Generic.Dictionary<string, string[]>
        {
            { "c_pow", new[] { Loc.T("작살 위력"), Loc.T("작살 피해 +1 (단계마다) — 첫 방 ×1.6 · 튈 때마다 14%씩 약해짐") } },
            { "c_rad", new[] { Loc.T("작살 튀기"), Loc.T("튀는 수 +1 · 튀는 반경 +15 (단계마다) — 처음 3개, 먼 행성일수록 +1") } },
            { "c_spd", new[] { Loc.T("작살 증폭"), Loc.T("작살 화력 +8% (단계마다)") } },
        };
        static readonly System.Collections.Generic.Dictionary<string, string[]> MissileNode = new System.Collections.Generic.Dictionary<string, string[]>
        {
            { "c_pow", new[] { Loc.T("미사일 위력"), Loc.T("미사일 한 발 피해 +1 (단계마다)") } },
            { "c_rad", new[] { Loc.T("탐지 범위"), Loc.T("조준점 둘레 고르는 범위 +10 (단계마다) — 세 단계마다 한 번에 한 발 더") } },
            { "c_spd", new[] { Loc.T("미사일 증폭"), Loc.T("미사일 화력 +8% (단계마다)") } },
        };
        System.Collections.Generic.Dictionary<string, string[]> ShipNode => Ship == HarpoonShip ? HarpoonNode : Ship == MissileShip ? MissileNode : null;
        public string NodeName(int i) => ShipNode != null && ShipNode.TryGetValue(Nodes[i].id, out var a) ? a[0] : Nodes[i].name;
        public string NodeDesc(int i) => ShipNode != null && ShipNode.TryGetValue(Nodes[i].id, out var a) ? a[1] : Nodes[i].desc;
        public double ShipGateK => Ship == HarpoonShip ? 2.2 : Ship == MissileShip ? 0.4 : 1;   // 임시값   // 미사일은 날아가는 사이 흩어져 관문엔 덜 박힌다 · 전격 한 발 ≈ 빔 × 2 (번개 여럿 + 펑) · 미사일 한 발 = 빔 × MissileK         // 🛰 관문 체력은 배 무기가 한 방에 주는 만큼으로

        // ───────────────────────── 의뢰 (§4-4) — kind: 0 금고 1 연료통 2 조각 3 위성 4 연쇄 5 탱크 6 압축 7 큰 잔해 8 압류
        public struct Contract { public int orbit, kind, target; public string text; }
        public static readonly Contract[] Contracts =
        {
            new Contract { orbit = 0, kind = 0, target = 2,   text = Loc.T("금고 위성 2개") },
            new Contract { orbit = 0, kind = 1, target = 6,   text = Loc.T("로켓 동체 6개") },
            new Contract { orbit = 0, kind = 2, target = 150, text = Loc.T("조각 150개") },
            new Contract { orbit = 0, kind = 3, target = 20,  text = Loc.T("죽은 위성 20개") },
            new Contract { orbit = 1, kind = 0, target = 5,   text = Loc.T("금고 위성 5개") },
            new Contract { orbit = 1, kind = 2, target = 250, text = Loc.T("조각 250개") },
            new Contract { orbit = 1, kind = 3, target = 30,  text = Loc.T("죽은 위성 30개") },
            new Contract { orbit = 2, kind = 4, target = 40,  text = Loc.T("연쇄 40") },
            new Contract { orbit = 2, kind = 5, target = 15,  text = Loc.T("폭발 탱크 15개") },
            new Contract { orbit = 2, kind = 6, target = 25,  text = Loc.T("한 번에 25개 압축") },
            new Contract { orbit = 3, kind = 7, target = 3,   text = Loc.T("큰 잔해 3개") },
            new Contract { orbit = 3, kind = 4, target = 150, text = Loc.T("연쇄 150") },
            new Contract { orbit = 3, kind = 6, target = 60,  text = Loc.T("한 번에 60개 압축") },
            new Contract { orbit = 4, kind = 0, target = 12,  text = Loc.T("금고 위성 12개") },
            new Contract { orbit = 4, kind = 4, target = 200, text = Loc.T("연쇄 200") },
            new Contract { orbit = 4, kind = 7, target = 4,   text = Loc.T("큰 잔해 4개") },
            new Contract { orbit = 5, kind = 2, target = 400, text = Loc.T("조각 400개") },
            new Contract { orbit = 5, kind = 5, target = 20,  text = Loc.T("폭발 탱크 20개") },
            new Contract { orbit = 5, kind = 4, target = 100, text = Loc.T("연쇄 100") },
            new Contract { orbit = 6, kind = 0, target = 14,  text = Loc.T("금고 위성 14개") },
            new Contract { orbit = 6, kind = 4, target = 250, text = Loc.T("연쇄 250") },
            new Contract { orbit = 7, kind = 3, target = 60,  text = Loc.T("죽은 위성 60개") },
            new Contract { orbit = 7, kind = 7, target = 5,   text = Loc.T("큰 잔해 5개") },
            new Contract { orbit = 8, kind = 0, target = 18,  text = Loc.T("금고 위성 18개") },
            new Contract { orbit = 8, kind = 4, target = 300, text = Loc.T("연쇄 300") },
            new Contract { orbit = -1, kind = 8, target = 5,  text = Loc.T("압류 딱지 5개") },
        };

    }
}
