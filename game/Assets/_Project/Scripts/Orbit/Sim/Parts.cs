namespace SalvageRun.Orbit.Sim
{
    /// <summary>
    /// 🔩 청소선 부품 (09-24 설계서 3단계) — 칸 다섯(엔진 · 사출기 · 선체 · 레이더 · 부적)에 하나씩 끼운다.
    /// 트리가 "영구 성장"이라면 부품은 "지금 이 청소선의 조합". 부품 가게 진열은 출동마다 바뀐다. 가끔 열쇠(핵심 칸을 여는 것)도 올라온다.
    /// 효과 키: dmg 화력% · spd 연사% · rad 크기% · fuel 연료초 · crit 치명 · dbl 한 발 더 · drone 드론 몫% · val 값% · vault 금고% · att 부착물% · cut 상환 몫 − · fee0 수수료 0 · div 배당 · combo 연쇄 보너스 상한 · hole 블랙홀 확률
    /// </summary>
    public struct PartDef { public string name, desc; public int slot, rar; public string[] k; public double[] v; }

    public static class Parts
    {
        public const int Key = 100;                                          // 가게에 올라오는 열쇠
        public static readonly string[] SlotName = { Loc.T("엔진"), Loc.T("사출기"), Loc.T("선체"), Loc.T("레이더"), Loc.T("부적") };
        public static readonly string[] RarName = { Loc.T("일반"), Loc.T("희귀"), Loc.T("영웅"), Loc.T("전설") };   // 09-26 사장님 「영웅 등급은 없나?」 — 희귀와 전설 사이
        public static readonly double[] RarPrice = { 0.3, 0.8, 1, 2 };   // 판 벌이 배수 — 09-27 사장님 「일반은 가게 열 때 살 수 있게 · 전설은 마지막 전~전전 행성쯤」: 등급 차이는 바닥값(열리는 행성)이 맡고, 열린 뒤엔 몇 판치 (예전 0.4 · 2 · 6 · 18 이라 전설이 끝까지 18판치)
        public static readonly double[] RarFloor = { 0, 1e7, 3e9, 8e10 };   // 등급 바닥 = 처음 살 만해지는 행성 (사장님 기록 기준) — 희귀 1천만 천왕성 · 영웅 30억 카이퍼 · 전설 800억 오르트
        public static readonly double[] RarBoost = { 1, 1.5, 2.5, 4.5 };      // 등급 성능 배수 — 양수 효과에 곱한다 (음수 · fee0 은 그대로 · dbl 은 최대 1) · 켜짐 키(dice · rampage …)도 곱해지지만 > 0 으로만 보니 같다 (11-09)

        static Parts()
        {
            for (int i = 0; i < Defs.Length; i++)
            {
                var d = Defs[i]; var parts = new System.Collections.Generic.List<string>();
                for (int j = 0; j < d.k.Length; j++)
                {
                    if (d.v[j] > 0 && d.k[j] != "fee0") d.v[j] *= RarBoost[d.rar];
                    if (d.k[j] == "dbl") d.v[j] = System.Math.Min(1, d.v[j]);
                }
            }
            SayAll();
            Loc.Changed += SayAll;                                              // 🌐 도중에 언어를 바꾸면 설명도 다시 짓는다 (09-28)
        }
        static void SayAll()
        {
            for (int i = 0; i < Defs.Length; i++)
            {
                var d = Defs[i]; var parts = new System.Collections.Generic.List<string>();
                for (int j = 0; j < d.k.Length; j++) parts.Add(Say(d.k[j], d.v[j]));
                Defs[i].desc = string.Join(" · ", parts);                             // 설명은 실제 값으로 (등급 배수를 곱한 뒤)
            }
        }
        static string Pc(double v) => System.Math.Round(v * 100, v * 100 < 10 ? 1 : 0).ToString();
        static string Say(string k, double v)
        {
            switch (k)
            {
                case "dmg": case "spd": return v < 0 ? Loc.T("화력") + " −" + Pc(-v) + "%" : Loc.T("화력 +") + Pc(v) + "%";
                case "rad": return v < 0 ? Loc.T("크기") + " −" + Pc(-v) + "%" : Loc.T("크기 +") + Pc(v) + "%";
                case "fuel": return Loc.T("연료 ") + (v >= 0 ? "+" : "−") + System.Math.Round(System.Math.Abs(v), 1) + Loc.T("초");
                case "crit": return Loc.T("치명 +") + Pc(v) + "%";
                case "dbl": return Pc(v) + Loc.T("% 확률로 한 발 더");
                case "drone": return v < 0 ? Loc.T("드론 몫") + " −" + Pc(-v) + "%" : Loc.T("드론 몫 +") + Pc(v) + "%";
                case "val": return v < 0 ? Loc.T("모든 값") + " −" + Pc(-v) + "%" : Loc.T("모든 값 +") + Pc(v) + "%";
                case "vault": return Loc.T("금고 위성 +") + Pc(v) + "%";
                case "att": return Loc.T("부착물 +") + Pc(v) + "%";
                case "hole": return Loc.T("블랙홀 확률 +") + Pc(v) + "%";
                case "combo": return Loc.T("연쇄 보너스 상한 +") + System.Math.Round(v);
                case "cut": return Loc.T("빚 갚는 몫 −") + Pc(v) + "%";
                case "fee0": return Loc.T("주식 수수료 0");
                case "div": return Loc.T("배당 +") + System.Math.Round(v * 100, 3) + "%";
                case "frost": return Loc.T("서리 원 +") + Pc(v) + "%";
                case "frz": return Loc.T("언 잔해 피해 +") + Pc(v) + "%";
                case "frzp": return Loc.T("냉동 빔 발동 +") + Pc(v) + "%";
                case "shockp": return Loc.T("전기 무기 발동 +") + Pc(v) + "%";
                case "zap": return Loc.T("번개 튀는 수 +") + System.Math.Round(v);
                case "whip": return Loc.T("채찍 길이 +") + Pc(v) + "%";
                case "chill": return Loc.T("맞힌 잔해 ") + Pc(v) + Loc.T("% 확률로 빙결");
                case "charge": return Loc.T("레이저 충전 +") + Pc(v) + Loc.T("% 빠르게");
                case "holo": return Loc.T("홀로 포대 +") + System.Math.Round(v, 1) + Loc.T("초");
                case "blast": return Loc.T("폭발 범위 +") + Pc(v) + "%";
                case "spread": return Loc.T("폭발 번짐 +") + Pc(v) + "%";
                case "ricochet": return Loc.T("맞힌 잔해에서 옆 잔해로 한 번 튐 (피해 50%)");
                case "rate": return Loc.T("공격 간격 +") + Pc(-v) + "%";
                case "snipe": return Loc.T("조준점 한가운데 잔해 피해 ×2");
                case "weak": return Loc.T("단단한 잔해의 약점을 맞히면 한 번에 파괴 · 약점은 3초마다 이동");
                case "foresee": return Loc.T("사건 예고 2초 → 5초 · 호송 잔해 값 +30%");
                case "dice": return Loc.T("판마다 화력/값/연료 중 하나 ×2 · 하나 ×0.7");
                case "debtor": return Loc.T("빚이 있으면 모든 값 +40% · 없으면 −10%");
                case "magnet": return Loc.T("빠져나가던 호송대 · 보급선이 한 번 끌려 돌아옴");
                case "revive": return Loc.T("연료가 바닥나면 한 번 3초 되살아남");
                case "rampage": return Loc.T("10초마다 화력 +10% (최대 ×2) · 처음 10초 화력 −30%");
                case "fueleco": return Loc.T("쏘지 않는 동안 연료가 안 닳음");
            }
            return k + " +" + v;
        }
        static PartDef P(int slot, int rar, string name, string desc, params object[] kv)
        {
            var k = new string[kv.Length / 2]; var v = new double[kv.Length / 2];
            for (int i = 0; i < k.Length; i++) { k[i] = (string)kv[i * 2]; v[i] = System.Convert.ToDouble(kv[i * 2 + 1]); }
            return new PartDef { slot = slot, rar = rar, name = name, desc = desc, k = k, v = v };
        }
        public static readonly PartDef[] Defs =
        {
            P(0, 1, Loc.T("과급 엔진"), Loc.T("화력 +10% · 연료 −3초"), "dmg", 0.10, "fuel", -3),
            P(0, 0, Loc.T("장거리 탱크"), Loc.T("연료 +5초"), "fuel", 5),
            P(0, 1, Loc.T("플라즈마 점화기"), Loc.T("화력 +12%"), "spd", 0.12),
            P(0, 3, Loc.T("핵융합 엔진"), Loc.T("화력 +20% · 연료 +4초"), "dmg", 0.20, "fuel", 4),
            P(1, 1, Loc.T("쌍발 사출구"), Loc.T("35% 확률로 한 발 더"), "dbl", 0.35),
            P(1, 0, Loc.T("대구경 사출구"), Loc.T("크기 +20% (집게 원 · 빔 굵기 · 채찍 길이)"), "rad", 0.20),
            P(1, 0, Loc.T("고속 사출구"), Loc.T("레이저 충전 +30% 빠르게 · 화력 +4%"), "charge", 0.30, "spd", 0.04),   // 11-05 화력만 있던 것 — 레이저선용
            P(1, 3, Loc.T("삼연발 포탑"), Loc.T("60% 확률로 한 발 더 · 화력 +10%"), "dbl", 0.60, "dmg", 0.10),
            P(1, 1, Loc.T("치명 조준경"), Loc.T("치명 +8%"), "crit", 0.08),
            P(2, 0, Loc.T("보강 선체"), Loc.T("연료 +3초"), "fuel", 3),
            P(2, 1, Loc.T("흡착 선체"), Loc.T("드론 몫 +25%"), "drone", 0.25),
            P(2, 0, Loc.T("경량 선체"), Loc.T("홀로 포대 +1초 · 화력 +4%"), "holo", 1.0, "spd", 0.04),   // 11-05 화력만 있던 것 — 홀로 포대용
            P(2, 1, Loc.T("블랙홀 코일"), Loc.T("블랙홀 확률 +0.6%"), "hole", 0.006),
            P(3, 0, Loc.T("금고 레이더"), Loc.T("금고 위성 +50%"), "vault", 0.5),
            P(3, 0, Loc.T("부착물 레이더"), Loc.T("부착물 +40%"), "att", 0.4),
            P(3, 1, Loc.T("고철 감정기"), Loc.T("모든 값 +12%"), "val", 0.12),
            P(3, 3, Loc.T("심우주 레이더"), Loc.T("모든 값 +20% · 금고 위성 +50%"), "val", 0.20, "vault", 0.5),
            P(4, 1, Loc.T("케슬러의 금니"), Loc.T("판 벌이에서 빚 갚는 데 떼 가는 몫 −10%"), "cut", 0.10),
            P(4, 0, Loc.T("행운 동전"), Loc.T("치명 +4% · 연쇄 보너스 상한 +30"), "crit", 0.04, "combo", 30),
            P(4, 1, Loc.T("증권사 배지"), Loc.T("주식 수수료 0 · 배당 +0.05%"), "fee0", 1, "div", 0.0005),
            P(4, 1, Loc.T("연쇄 부적"), Loc.T("연쇄 보너스 상한 +100 (최대 ×2.5)"), "combo", 100),
            P(4, 3, Loc.T("황금 나사"), Loc.T("모든 값 +15% · 화력 +10%"), "val", 0.15, "dmg", 0.10),
            // 👑 영웅 (09-26) — 효과 둘, 전설 바로 아래. 새 번호는 맨 뒤에만
            P(0, 2, Loc.T("이온 추진기"), Loc.T("화력 +25%"), "dmg", 0.25),
            P(1, 2, Loc.T("산탄 사출구"), Loc.T("45% 확률로 한 발 더 · 크기 +15%"), "dbl", 0.30, "rad", 0.15),
            P(2, 2, Loc.T("공명 선체"), Loc.T("드론 몫 +40% · 블랙홀 확률 +0.8%"), "drone", 0.40, "hole", 0.008),
            P(3, 2, Loc.T("금맥 탐지기"), Loc.T("모든 값 +15% · 부착물 +50%"), "val", 0.15, "att", 0.5),
            P(4, 2, Loc.T("연쇄 목걸이"), Loc.T("연쇄 보너스 상한 +150 · 치명 +6%"), "combo", 150, "crit", 0.06),
            // 🧬 10-10 계열 부품 — 얼음 · 전기 · 폭발을 부품으로도 파게 (첫 효과 키가 계열을 정한다 — PartFam)
            P(2, 0, Loc.T("냉각 선체"), "", "chill", 0.06, "frost", 0.10),   // 11-05 냉동 빔이 빠져 — 어느 배든 맞힌 잔해를 얼린다
            P(1, 1, Loc.T("극저온 사출구"), "", "frz", 0.15, "chill", 0.05),
            P(4, 2, Loc.T("서리 결정"), "", "chill", 0.08, "frz", 0.12),
            P(3, 0, Loc.T("전도 레이더"), "", "shockp", 0.12),
            P(1, 1, Loc.T("테슬라 코일"), "", "whip", 0.3),   // 11-05 번개 뺌 — 전자 채찍 길이
            P(4, 2, Loc.T("전기 부적"), "", "shockp", 0.10, "whip", 0.12),
            P(0, 0, Loc.T("고폭 연소실"), "", "blast", 0.12),
            P(2, 1, Loc.T("연쇄 장약 선체"), "", "spread", 0.08),
            P(1, 2, Loc.T("집속탄 사출구"), "", "blast", 0.10, "spread", 0.06),
            // 🆕 10-20 규칙을 바꾸는 장비 (사장님 「장비도 다양하게」 · 시안 RspS62HifCtjcZygv3k1Fe) — 켜짐 키는 1 · 대가는 음수(등급 배수 안 곱함)
            P(1, 2, Loc.T("도탄 사출구"), "", "ricochet", 1, "rate", -0.20),
            P(1, 1, Loc.T("저격 조준기"), "", "snipe", 1, "rad", -0.30),
            P(3, 2, Loc.T("약점 탐지기"), "", "weak", 1),
            P(3, 1, Loc.T("사건 예보기"), "", "foresee", 1, "val", -0.05),
            P(4, 3, Loc.T("도박사의 주사위"), "", "dice", 1),
            P(4, 2, Loc.T("빚쟁이 부적"), "", "debtor", 1),
            P(2, 2, Loc.T("자석 선체"), "", "magnet", 1, "fuel", -2),
            P(2, 1, Loc.T("방패 선체"), "", "revive", 1, "drone", -0.20),
            P(0, 3, Loc.T("폭주 엔진"), "", "rampage", 1),
            P(0, 1, Loc.T("절약 엔진"), "", "fueleco", 1, "dmg", -0.10),
        };
        // 📖 효과마다 판에서 무슨 뜻인지 (09-26 사장님 「가게 아이템 설명이 더 자세했으면」) — 카드에 올리면 옆 창에
        public static readonly System.Collections.Generic.Dictionary<string, string> Help = new System.Collections.Generic.Dictionary<string, string>
        {
            { "dmg",   Loc.T("화력 · 1회 공격 피해. 큰 잔해 · 장갑판을 더 적은 타격으로 파괴") },
            { "spd",   Loc.T("화력 · 1회 공격 피해 (연사 삭제 · 이 부품도 화력으로 계산)") },
            { "rad",   Loc.T("크기 · 1회 공격 범위 (집게 원 · 빔 굵기 · 채찍 길이). 뭉친 잔해를 한 번에") },
            { "fuel",  Loc.T("연료 · 한 판에 쓸 수 있는 연료. 많을수록 판이 길어짐") },
            { "crit",  Loc.T("치명 · 이 확률로 피해 몇 배") },
            { "dbl",   Loc.T("한 발 더 · 쏠 때마다 이 확률로 같은 자리에 한 번 더") },
            { "drone", Loc.T("드론 몫 · 드론이 부순 잔해 값 추가") },
            { "val",   Loc.T("모든 값 · 무엇을 부수든 받는 오르브가 이만큼 더") },
            { "vault", Loc.T("금고 위성 · 노란 금고 위성을 부술 때 받는 오르브가 더") },
            { "att",   Loc.T("부착물 · 잔해에 붙은 금 · 연료통 같은 부착물이 더 자주 · 더 비싸게") },
            { "cut",   Loc.T("빚 상환 몫 · 빚이 있을 때 판 수입에서 떼 가는 비율 감소 (빚이 없으면 효과 없음)") },
            { "fee0",  Loc.T("수수료 0 · 증권 거래 수수료 없음") },
            { "div",   Loc.T("배당 · 출동 중 6초마다 보유 주식 값의 이 비율만큼 오르브 지급") },
            { "combo", Loc.T("연쇄 보너스 상한 · 긴 연쇄의 값 배수 상한 증가") },
            { "hole",  Loc.T("블랙홀 · 공격마다 이 확률로 블랙홀이 자동으로 열려 주변을 흡수") },
            { "frost", Loc.T("서리 원 · 냉동선 서리가 얼리는 범위") },
            { "frz",   Loc.T("언 잔해 피해 · 얼어 있는 잔해에 주는 피해 배수가 더") },
            { "frzp",  Loc.T("냉동 빔 발동 · 공격할 때 냉동 빔이 함께 나갈 확률") },
            { "shockp", Loc.T("전기 무기 발동 · 전자 채찍 · 레일건이 함께 나갈 확률") },
            { "zap",   Loc.T("번개 튀는 수 · 번개가 옆 잔해로 튀는 횟수") },
            { "whip",  Loc.T("채찍 길이 · 전자 채찍이 닿는 거리") },
            { "chill", Loc.T("빙결 · 배의 기본 공격이 맞힌 잔해를 잠깐 얼림 (언 잔해는 피해 2배 · 최대 30%)") },
            { "charge", Loc.T("레이저 충전 · 레이저선 빔이 차는 빠르기") },
            { "holo",  Loc.T("홀로 포대 · 떠 있는 시간") },
            { "blast", Loc.T("폭발 범위 · 기뢰 · 궤도 포격 · 미사일 같은 모든 폭발의 크기") },
            { "spread", Loc.T("폭발 번짐 · 무기 폭발이 부순 잔해에서 또 터질 확률") },
        };
        public static double Sum(int[] equipped, string key)
        {
            if (equipped == null) return 0;
            double s = 0;
            foreach (var id in equipped)
            {
                if (id < 0 || id >= Defs.Length) continue;
                var d = Defs[id];
                for (int i = 0; i < d.k.Length; i++) if (d.k[i] == key) s += d.v[i];
            }
            return s;
        }
    }
}
