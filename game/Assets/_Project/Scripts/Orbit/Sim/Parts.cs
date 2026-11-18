namespace SalvageRun.Orbit.Sim
{
    /// <summary>
    /// 🔩 청소선 부품 (09-24 설계서 3단계) — 칸 다섯(엔진 · 사출기 · 선체 · 레이더 · 부적)에 하나씩 끼운다.
    /// 트리가 "영구 성장"이라면 부품은 "지금 이 청소선의 조합". 진열 · 보상은 출동마다 바뀐다.
    /// 효과 키: dmg · spd 화력% · rad 공격 범위% · fuel 연료초 · crit 치명타 · dbl 추가 발사 · drone 드론 수입% · val 잔해 값% · vault 금고 위성 출현% · hole 블랙홀 확률(더함) · combo 연쇄 값 최대 · wproc 보조 무기 발동% …
    /// 🧹 11-13 손질 (설계안 parts-plan.md): 무쓸모 9개 은퇴 · 얼음 셋 → 서리 결정 · 전기 둘 → 전기 부적(보조 무기 발동) · 대가 떼기 · 설명 한 줄에 하나 · 새 부품 10
    /// 🧹 11-13 2단계: 칸마다 8개(일반 2 · 희귀 3 · 영웅 2 · 전설 1) · 넘치는 13개 은퇴 · 등급 배수 삭제(값은 부품마다 최종 값) · 새 키 6 (vgain · vfocus · mkdmg · mkval · gate · pierce)
    /// </summary>
    public struct PartDef { public string name, desc; public int slot, rar; public string[] k; public double[] v; }   // v = 최종 값 (등급 배수 없음 · 11-13)

    /// <summary>카드 효과 한 줄 — 키 · 글 · 대가인가(빨강 ▼)</summary>
    public struct FxLine { public string k, text; public bool bad; }

    public static class Parts
    {
        public const int Key = 100;                                          // 가게에 올라오는 열쇠
        public static readonly string[] SlotName = { Loc.T("엔진"), Loc.T("사출기"), Loc.T("선체"), Loc.T("레이더"), Loc.T("부적") };
        public static readonly string[] RarName = { Loc.T("일반"), Loc.T("희귀"), Loc.T("영웅"), Loc.T("전설") };   // 09-26 사장님 「영웅 등급은 없나?」 — 희귀와 전설 사이
        public static readonly double[] RarPrice = { 0.3, 0.8, 1, 2 };   // 판 벌이 배수 — 09-27 사장님 「일반은 가게 열 때 살 수 있게 · 전설은 마지막 전~전전 행성쯤」: 등급 차이는 바닥값(열리는 행성)이 맡고, 열린 뒤엔 몇 판치 (예전 0.4 · 2 · 6 · 18 이라 전설이 끝까지 18판치)
        public static readonly double[] RarFloor = { 0, 1e7, 3e9, 8e10 };   // 등급 바닥 = 처음 살 만해지는 행성 (사장님 기록 기준) — 희귀 1천만 천왕성 · 영웅 30억 카이퍼 · 전설 800억 오르트

        /// <summary>🧹 11-13 은퇴 표시 — 이 키가 있으면 PartUseful(Money.cs)이 진열 · 보상 · 공짜에서 뺀다. 값 0 이라 효과 · 화면 글엔 안 나옴. 이미 낀 저장은 그대로 작동</summary>
        public const string RetireKey = "fee0";
        public static bool Retired(int id) => id >= 0 && id < Defs.Length && System.Array.IndexOf(Defs[id].k, RetireKey) >= 0;

        public const double VolleyFocusR = 0.7;                              // 집중 조준기 · 전탄 착탄 원 배수 (SweepSim.VolleyR)
        public const double MarkBase = 1.25;                                 // 화면 「전 → 후」의 전 · 표식 피해 배수 기본 (SweepSim.MarkK 와 같은 값)
        public const double HoleBase = 0.030, ChainBase = 0.30;              // 🌀 11-15 2차 0.014 → 0.030 (HoleChance 기본 0.028 + 1단계 0.002 · 1차 때 안 맞춰 둠)   // 화면 「전 → 후」의 전 — 블랙홀 칸 1단계 확률 · 연쇄 폭발 기본 확률 (SweepSim.HoleChance · ChainP)

        static Parts()
        {
            SayAll();                                                           // 🧹 11-13 등급 배수 삭제 · Defs 의 값이 그대로 최종 값
            Loc.Changed += SayAll;                                              // 🌐 도중에 언어를 바꾸면 설명도 다시 짓는다 (09-28)
        }

        static FxLine[][] lines;                                                // readonly 아님 — Loc.Track 이 건드리지 않게 (언어가 바뀌면 SayAll 이 다시 짓는다)
        /// <summary>카드에 쓰는 효과 줄 — 한 줄에 하나 · 대가 줄은 bad</summary>
        public static FxLine[] Fx(int id) => lines != null && id >= 0 && id < lines.Length ? lines[id] : new FxLine[0];
        static void SayAll()
        {
            var all = new FxLine[Defs.Length][];
            for (int i = 0; i < Defs.Length; i++)
            {
                var d = Defs[i]; var o = new System.Collections.Generic.List<FxLine>();
                for (int j = 0; j < d.k.Length; j++) Say(d.k[j], d.v[j], o);
                if (o.Count == 0) o.Add(new FxLine { k = "", text = Loc.T("효과 없음") });   // 증권사 배지 (주식 삭제)
                all[i] = o.ToArray();
                var t = new string[o.Count]; for (int j = 0; j < o.Count; j++) t[j] = (o[j].bad ? "▼ " : "") + o[j].text;
                Defs[i].desc = string.Join(" · ", t);                               // 한 줄 꼴 (내 칸 목록) — 카드는 Fx() 로 한 줄씩
            }
            lines = all;
        }
        public static string Pc(double v)
        {
            double p = System.Math.Abs(v) * 100;
            return System.Math.Round(p, p < 10 ? 1 : 0, System.MidpointRounding.AwayFromZero).ToString();   // 62.5 → 63 (전엔 은행 반올림으로 62)
        }
        static string Sec(double v) => System.Math.Round(System.Math.Abs(v), 1, System.MidpointRounding.AwayFromZero).ToString();
        static string F(string ko, params object[] a) => string.Format(Loc.T(ko), a);
        static void Add(System.Collections.Generic.List<FxLine> o, string k, string text, bool bad = false) => o.Add(new FxLine { k = k, text = text, bad = bad });
        static void PM(System.Collections.Generic.List<FxLine> o, string k, double v, string up, string down) => Add(o, k, v < 0 ? F(down, Pc(v)) : F(up, Pc(v)), v < 0);
        static void Say(string k, double v, System.Collections.Generic.List<FxLine> o)
        {
            switch (k)
            {
                case "dmg": case "spd": PM(o, k, v, "피해 +{0}%", "피해 −{0}%"); return;
                case "rad": PM(o, k, v, "공격 범위 +{0}%", "공격 범위 −{0}%"); return;
                case "fuel": Add(o, k, F(v < 0 ? "연료 −{0}초" : "연료 +{0}초", Sec(v)), v < 0); return;
                case "crit": Add(o, k, F("치명타 확률 +{0}%", Pc(v))); return;
                case "dbl": Add(o, k, F("한 발 더 {0}%", Pc(v))); return;
                case "drone": PM(o, k, v, "드론이 부순 잔해 값 +{0}%", "드론이 부순 잔해 값 −{0}%"); return;
                case "val": PM(o, k, v, "잔해 값 +{0}%", "잔해 값 −{0}%"); return;
                case "vault": Add(o, k, F("금고 위성 출현 +{0}%", Pc(v))); return;
                case "att": Add(o, k, F("부착물 출현 +{0}%", Pc(v))); return;
                case "hole": Add(o, k, F("블랙홀 확률 {0}% → {1}%", Pc(HoleBase), Pc(HoleBase + v))); return;   // 확률을 더하는 키 — 블랙홀 칸 1단계 기준 (11-13 「+0.9%」가 쓰레기로 보였다)
                case "combo": Add(o, k, F("연쇄 보상 최대 ×2 → ×{0}", System.Math.Round(2 + v / 200, 2))); return;   // SweepSim.Weapons 연쇄 = min(연쇄, 200 + combo) / 200
                case "cut": Add(o, k, F("빚 자동 상환 −{0}%", Pc(v))); return;
                case "fee0": case "div": return;                                     // 은퇴 표시 · 지워진 주식 — 글 없음
                case "frost": Add(o, k, F("서리 원 +{0}%", Pc(v))); return;
                case "frz": Add(o, k, F("언 잔해 피해 +{0}%", Pc(v))); return;
                case "shockp": Add(o, k, F("전자 채찍 · 레일건 발동 +{0}%", Pc(v))); return;
                case "wproc": Add(o, k, F("보조 무기 발동 +{0}%", Pc(v))); return;
                case "whip": Add(o, k, F("전자 채찍 길이 +{0}%", Pc(v))); return;
                case "chill": Add(o, k, F("빙결 {0}% (관문 제외)", Pc(System.Math.Min(0.3, v)))); return;   // 빙결 합 한도 30%
                case "charge": Add(o, k, F("레이저 출력 +{0}%", Pc(v))); return;
                case "holo": Add(o, k, F("홀로 포대 지속 +{0}초", Sec(v))); return;
                case "blast": Add(o, k, F("폭발 범위 +{0}%", Pc(v))); return;
                case "spread": Add(o, k, F("폭발 번짐 {0}% → {1}%", Pc(ChainBase), Pc(ChainBase + v))); return;
                case "ricochet": Add(o, k, Loc.T("옆 잔해로 1회 튐 (피해 50%)")); return;
                case "rate": Add(o, k, F(v < 0 ? "연사 −{0}%" : "연사 +{0}%", Pc(v < 0 ? 1 - 1 / (1 - v) : v)), v < 0); return;   // 간격 ×(1 − v) — 연사로 읽히게
                case "snipe": Add(o, k, Loc.T("조준한 잔해 피해 ×2 (관문 제외)")); return;
                case "weak": Add(o, k, Loc.T("약점 명중 시 즉시 파괴 (관문 제외)")); return;
                case "foresee": Add(o, k, Loc.T("호송대 잔해 값 +30%")); Add(o, k, Loc.T("사건 예고 2초 → 5초")); return;
                case "dice": Add(o, k, Loc.T("판마다 피해 · 잔해 값 · 연료 중 하나 ×2")); Add(o, k, Loc.T("판마다 다른 하나 ×0.7"), true); return;
                case "debtor": Add(o, k, Loc.T("잔해 값 +40% (빚 있을 때)")); Add(o, k, Loc.T("잔해 값 −10% (빚 없을 때)"), true); return;
                case "magnet": Add(o, k, Loc.T("달아나는 호송대 · 보급선 1회 되돌림")); return;
                case "revive": Add(o, k, Loc.T("연료 바닥 시 +3초 (판마다 1회)")); return;
                case "rampage": Add(o, k, Loc.T("10초마다 피해 +10% (최대 ×2)")); return;   // SweepSim.RampK — 대가 떼기는 SweepSim.cs 담당
                case "fueleco": Add(o, k, Loc.T("쏘지 않을 때 연료 소모 없음")); return;
                case "vgain": Add(o, k, F("전탄 충전 +{0}%", Pc(v))); return;                       // 🆕 11-13 2단계 새 키 여섯
                case "vfocus": Add(o, k, F("전탄 피해 +{0}%", Pc(v))); Add(o, k, F("전탄 원 −{0}%", Pc(1 - VolleyFocusR)), true); return;
                case "mkdmg": Add(o, k, F("표식 피해 ×{0} → ×{1}", MarkBase, System.Math.Round(MarkBase + v, 2))); return;
                case "mkval": Add(o, k, F("표식 잔해 값 ×{0}", System.Math.Round(1 + v, 2))); return;
                case "gate": Add(o, k, F("관문 피해 +{0}%", Pc(v))); return;
                case "pierce": Add(o, k, Loc.T("주포 장갑판 무시")); return;
            }
            Add(o, k, k + " +" + v);
        }
        /// <summary>비교 줄에서 사라지는 효과 이름 (지금 부품에만 있던 것)</summary>
        public static string KeyName(string k)
        {
            switch (k)
            {
                case "dmg": case "spd": return Loc.T("피해");
                case "rad": return Loc.T("공격 범위");
                case "fuel": return Loc.T("연료");
                case "crit": return Loc.T("치명타 확률");
                case "dbl": return Loc.T("한 발 더");
                case "drone": return Loc.T("드론이 부순 잔해 값");
                case "val": return Loc.T("잔해 값");
                case "vault": return Loc.T("금고 위성 출현");
                case "att": return Loc.T("부착물 출현");
                case "hole": return Loc.T("블랙홀 확률");
                case "combo": return Loc.T("연쇄 보상 최대");
                case "frost": return Loc.T("서리 원");
                case "frz": return Loc.T("언 잔해 피해");
                case "shockp": return Loc.T("전자 채찍 · 레일건 발동");
                case "wproc": return Loc.T("보조 무기 발동");
                case "whip": return Loc.T("전자 채찍 길이");
                case "chill": return Loc.T("빙결");
                case "charge": return Loc.T("레이저 출력");
                case "holo": return Loc.T("홀로 포대 지속");
                case "blast": return Loc.T("폭발 범위");
                case "spread": return Loc.T("폭발 번짐");
                case "rate": return Loc.T("연사");
                case "ricochet": return Loc.T("도탄");
                case "snipe": return Loc.T("저격");
                case "weak": return Loc.T("약점 파괴");
                case "foresee": return Loc.T("호송대 잔해 값");
                case "dice": return Loc.T("주사위");
                case "debtor": return Loc.T("빚쟁이");
                case "magnet": return Loc.T("자석");
                case "revive": return Loc.T("비상 연료");
                case "rampage": return Loc.T("폭주");
                case "fueleco": return Loc.T("연료 절약");
                case "vgain": return Loc.T("전탄 충전");
                case "vfocus": return Loc.T("전탄 피해");
                case "mkdmg": return Loc.T("표식 피해");
                case "mkval": return Loc.T("표식 잔해 값");
                case "gate": return Loc.T("관문 피해");
                case "pierce": return Loc.T("장갑판 무시");
            }
            return k;
        }
        /// <summary>비교 숫자 꼴 — 차이 d 를 화면 단위로 (초 · % · 배)</summary>
        public static string DeltaText(string k, double d)
        {
            switch (k)
            {
                case "fuel": case "holo": return Sec(d);
                case "combo": return "×" + System.Math.Round(System.Math.Abs(d) / 200, 2);
                case "mkdmg": case "mkval": return "×" + System.Math.Round(System.Math.Abs(d), 2);
                case "fee0": case "div": case "ricochet": case "snipe": case "weak": case "foresee": case "dice": case "debtor": case "magnet": case "revive": case "rampage": case "fueleco": case "pierce": return "";   // 켜짐 키 — 화살표만
            }
            return Pc(d);
        }
        static PartDef P(int slot, int rar, string name, params object[] kv)
        {
            var k = new string[kv.Length / 2]; var v = new double[kv.Length / 2];
            for (int i = 0; i < k.Length; i++) { k[i] = (string)kv[i * 2]; v[i] = System.Convert.ToDouble(kv[i * 2 + 1]); }
            return new PartDef { slot = slot, rar = rar, name = name, desc = "", k = k, v = v };
        }
        static PartDef Old(PartDef d)                                           // 🧹 11-13 은퇴 — 번호는 저장 호환으로 남김
        {
            var k = new string[d.k.Length + 1]; var v = new double[d.v.Length + 1];
            d.k.CopyTo(k, 0); d.v.CopyTo(v, 0); k[d.k.Length] = RetireKey; v[d.v.Length] = 0;
            d.k = k; d.v = v; return d;
        }
        // 번호 = 저장 파일의 부품 번호 — 지우거나 순서를 바꾸지 말고 새 것은 맨 뒤에만
        // 값 = 최종 값 (11-13 등급 배수 삭제 · 은퇴 부품은 옛 실제 값 그대로 = 원값 × 1 · 1.5 · 2.5 · 4.5 → 옛 저장이 같은 세기)
        // 진열 40 = 칸 다섯 × (일반 2 · 희귀 3 · 영웅 2 · 전설 1) · Old(…) = 은퇴 (진열 · 보상 · 공짜에 안 나옴)
        public static readonly PartDef[] Defs =
        {
            Old(P(0, 1, Loc.T("과급 엔진"), "dmg", 0.15, "fuel", -3)),                       // 0 🧹 플라즈마 점화기의 하위 호환
            P(0, 0, Loc.T("장거리 탱크"), "fuel", 5),                                         // 1
            P(0, 1, Loc.T("플라즈마 점화기"), "spd", 0.20),                                   // 2 (전 18%)
            P(0, 3, Loc.T("핵융합 엔진"), "dmg", 0.90, "fuel", 18),                           // 3
            P(1, 1, Loc.T("쌍발 사출구"), "dbl", 0.50),                                       // 4 (전 52.5%)
            P(1, 0, Loc.T("대구경 사출구"), "rad", 0.20),                                     // 5
            Old(P(1, 0, Loc.T("고속 사출구"), "charge", 0.30, "spd", 0.04)),                  // 6 🧹 2단계 · 레이저 형태 전용
            P(1, 3, Loc.T("쌍열 포탑"), "dbl", 1.0, "dmg", 0.45),                           // 7
            P(1, 1, Loc.T("치명 조준경"), "crit", 0.15),                                      // 8 (전 12%)
            P(2, 0, Loc.T("연료 선체"), "fuel", 3),                                           // 9
            Old(P(2, 1, Loc.T("흡착 선체"), "drone", 0.375)),                                 // 10 🧹 2단계 · 예비 탱크 선체와 겹침
            P(2, 0, Loc.T("포대 선체"), "holo", 1.0, "spd", 0.05),                            // 11 홀로 포대 (화력 전 4%)
            P(2, 1, Loc.T("블랙홀 코일"), "hole", 0.011),                                     // 12 1.4% → 2.5% (전 2.3%)
            P(3, 0, Loc.T("금고 레이더"), "vault", 0.5),                                      // 13
            Old(P(3, 0, Loc.T("부착물 레이더"), "att", 0.4)),                                 // 14 🧹 장갑판도 늘림
            P(3, 1, Loc.T("고철 감정기"), "val", 0.20),                                       // 15 (전 18%)
            P(3, 3, Loc.T("심우주 레이더"), "val", 0.90, "vault", 2.0),                       // 16 (금고 전 225%)
            Old(P(4, 1, Loc.T("케슬러의 금니"), "cut", 0.15)),                                // 17 🧹 돈이 안 늚 (갚는 속도만 느려짐)
            P(4, 0, Loc.T("행운 동전"), "crit", 0.05, "val", 0.05),                           // 18
            Old(P(4, 1, Loc.T("증권사 배지"))),                                               // 19 🧹 주식 삭제 · 효과 없음
            P(4, 1, Loc.T("연쇄 부적"), "combo", 200),                                        // 20 연쇄 값 최대 ×2 → ×3 (전 ×2.75)
            Old(P(4, 3, Loc.T("황금 나사"), "val", 0.675, "dmg", 0.45)),                      // 21 🧹 2단계 · 부적 전설은 주사위 하나
            // 👑 영웅 (09-26)
            P(0, 2, Loc.T("고출력 엔진"), "dmg", 0.60),                                       // 22 (전 62.5%)
            P(1, 2, Loc.T("산탄 사출구"), "dbl", 0.75, "rad", 0.40),                          // 23 (범위 전 37.5%)
            P(2, 2, Loc.T("드론 선체"), "drone", 1.0, "hole", 0.021),                         // 24 블랙홀 1.4% → 3.5% (전 3.4%)
            P(3, 2, Loc.T("금맥 탐지기"), "val", 0.40, "vault", 1.0),                         // 25 (값 전 37.5%)
            Old(P(4, 2, Loc.T("연쇄 목걸이"), "combo", 375, "crit", 0.15)),                   // 26 🧹 2단계 · 연쇄는 연쇄 부적 하나
            // 🧬 10-10 계열 부품 — 계열은 SweepSim.PartFam 이 효과 키로 정한다
            Old(P(2, 0, Loc.T("냉각 선체"), "chill", 0.06, "frost", 0.10)),                   // 27 🧹 서리 결정으로 합침
            Old(P(1, 1, Loc.T("극저온 사출구"), "frz", 0.225, "chill", 0.075)),               // 28 🧹 서리 결정으로 합침
            P(4, 2, Loc.T("서리 결정"), "chill", 0.20, "frz", 0.30),                          // 29 얼음 셋 → 하나
            Old(P(3, 0, Loc.T("전도 레이더"), "shockp", 0.12)),                               // 30 🧹 전기 부적으로 합침
            Old(P(1, 1, Loc.T("테슬라 코일"), "whip", 0.45)),                                 // 31 🧹 2단계 · 전자 채찍 전용
            P(4, 2, Loc.T("무기 부적"), "wproc", 0.25),                                       // 32 모든 보조 무기 발동 (SweepSim.PartProc)
            Old(P(0, 0, Loc.T("고폭 연소실"), "blast", 0.20)),                                // 33 🧹 2단계 · 폭발 무기 전용
            P(2, 1, Loc.T("장약 선체"), "spread", 0.10),                                 // 34 폭발 계열의 진열 부품 (연쇄 폭발 30% → 40% · 전 42%)
            Old(P(1, 2, Loc.T("집속탄 사출구"), "blast", 0.25, "spread", 0.15)),              // 35 🧹 2단계 · 폭발 무기 전용
            // 🆕 10-20 규칙을 바꾸는 장비 — 켜짐 키는 1
            Old(P(1, 2, Loc.T("도탄 사출구"), "ricochet", 1)),                                // 36 🧹 2단계 · 관문엔 안 튐
            Old(P(1, 1, Loc.T("저격 조준기"), "snipe", 1, "rad", -0.30)),                     // 37 🧹 2단계 · 관문 제외 + 대가
            Old(P(3, 2, Loc.T("약점 탐지기"), "weak", 1)),                                    // 38 🧹 AUTO 조준이 약점을 안 노림
            P(3, 1, Loc.T("사건 예보기"), "foresee", 1),                                      // 39
            P(4, 3, Loc.T("도박사의 주사위"), "dice", 1),                                     // 40
            Old(P(4, 2, Loc.T("빚쟁이 부적"), "debtor", 1)),                                  // 41 🧹 2단계 · 빚 없으면 손해
            P(2, 2, Loc.T("자석 선체"), "magnet", 1),                                         // 42
            P(2, 1, Loc.T("방패 선체"), "revive", 1, "fuel", 3),                              // 43
            Old(P(0, 3, Loc.T("폭주 엔진"), "rampage", 1)),                                   // 44 🧹 2단계 · 판이 짧아 전설 값을 못 함
            Old(P(0, 1, Loc.T("절약 엔진"), "fueleco", 1, "dmg", -0.10)),                     // 45 🧹 자동 사격이라 쉴 틈이 없음
            // 🆕 11-13 새 부품 — 기존 효과 키 (설계안 3-5)
            P(0, 0, Loc.T("개량 엔진"), "dmg", 0.10),                                         // 46 (전 8%)
            P(0, 1, Loc.T("터보 엔진"), "dmg", 0.15, "fuel", 2),                              // 47 (화력 전 12%)
            P(1, 0, Loc.T("연발 사출구"), "dbl", 0.15),                                       // 48
            Old(P(1, 0, Loc.T("정밀 사출구"), "crit", 0.05)),                                 // 49 🧹 2단계 · 치명 조준경과 겹침
            Old(P(2, 1, Loc.T("예비 탱크 선체"), "fuel", 4, "drone", 0.20)),                  // 50 🧹 2단계 · 폭발 계열 자리 (드론은 공명 · 경량 선체)
            P(2, 3, Loc.T("중력 선체"), "hole", 0.026, "rad", 0.30),                          // 51 선체 전설 · 블랙홀 1.4% → 4% (전 3.5%)
            P(3, 0, Loc.T("탐사 레이더"), "val", 0.10),                                       // 52 (전 8%)
            P(3, 2, Loc.T("금고 탐지기"), "vault", 1.5, "val", 0.20),                         // 53 (금고 전 100% · 금맥 탐지기와 갈리게)
            P(4, 1, Loc.T("명사수의 탄피"), "crit", 0.10, "dbl", 0.15),                       // 54 (치명타 전 9%)
            P(4, 0, Loc.T("행운의 볼트"), "val", 0.10),                                       // 55 (전 값 6% + 치명타 3% · 행운 동전과 갈리게)
            // 🆕 11-13 2단계 새 키 여섯 — 전탄 · 표식 · 관문 · 장갑판 (효과 훅: SweepSim.Manual.cs PartHitMod · VolleyR · MarkVal · SweepSim.cs VolleyGain · Weapons.cs Hit 장갑판)
            P(0, 1, Loc.T("전탄 축전기"), "vgain", 0.30),                                     // 56
            P(0, 2, Loc.T("관문 엔진"), "gate", 0.30),                                        // 57
            P(1, 1, Loc.T("장갑 관통탄"), "pierce", 1),                                       // 58 (미사일 형태 스킬 「관통 탄두」와 이름이 겹쳐 바꿈)
            P(1, 2, Loc.T("집중 조준기"), "vfocus", 0.50),                                    // 59
            P(3, 1, Loc.T("표식 레이더"), "mkdmg", 0.40),                                     // 60
            P(4, 1, Loc.T("현상금 수첩"), "mkval", 1),                                        // 61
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
