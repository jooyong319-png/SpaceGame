using System;
using System.Collections.Generic;
using SalvageRun.Orbit.Sim;

// 🔩 11-13 부품 손질 — 은퇴 · 합치기 · 대가 떼기 · 계열 칩 · 새 부품 10 · 설명 문구
static class PartsChecks
{
    static int count;
    static void Check(bool ok, string name) { count++; if (!ok) throw new Exception(name); }
    static int Id(string ko) { for (int i = 0; i < Parts.Defs.Length; i++) if (Parts.Defs[i].name == ko) return i; throw new Exception("no part " + ko); }
    static double V(int id, string k) => Parts.Sum(new[] { id }, k);
    public static void Run()
    {
        count = 0;
        var retired = new[] { "과급 엔진", "절약 엔진", "케슬러의 금니", "부착물 레이더", "전도 레이더", "약점 탐지기", "냉각 선체", "극저온 사출구", "증권사 배지",
            "고폭 연소실", "폭주 엔진", "고속 사출구", "정밀 사출구", "테슬라 코일", "저격 조준기", "집속탄 사출구", "도탄 사출구", "흡착 선체", "예비 탱크 선체", "연쇄 목걸이", "빚쟁이 부적", "황금 나사" };   // 뒤 13 = 2단계 (칸마다 8개)
        var retiredIds = new HashSet<int>();
        foreach (var n in retired) { int id = Id(n); retiredIds.Add(id); Check(Parts.Retired(id), "retired " + n); }
        Check(Parts.Defs.Length == 62, "46 old + 10 new + 6 new-key parts (ids kept)");
        int nRet = 0; for (int i = 0; i < Parts.Defs.Length; i++) if (Parts.Retired(i)) nRet++;
        Check(nRet == 22, "exactly 22 retired (9 + 13)");

        // 진열 · 보상에 은퇴 부품이 안 나온다 — 드론 · 블랙홀 · 무기를 다 열어 둔 상태
        var s = new SweepSim(null, null, 11); s.S.cash = 1e15;
        foreach (var node in new[] { "d_n", "b_n" }) { int ix = SweepSim.NodeAt(node); if (ix >= 0) s.S.lv[ix] = 1; }
        int seen = 0, bad = 0;
        for (int t = 0; t < 800; t++)
        {
            s.S.bill = t % SweepSim.PlanetCount; s.DebugRollOffer();
            var all = new List<int>(s.S.offer);   // 11-21 옛 가게 진열은 없어짐 — 인양품만
            foreach (var id in all) { if (id < 0 || id >= Parts.Defs.Length) continue; seen++; if (retiredIds.Contains(id)) bad++; }
        }
        Check(seen > 1000 && bad == 0, $"retired parts shown {bad}/{seen}");
        for (int i = 0; i < Parts.Defs.Length; i++) if (Parts.Retired(i)) Check(!s.PartUseful(i), "PartUseful false " + Parts.Defs[i].name);

        // 이미 낀 은퇴 부품은 그대로 작동 (저장 호환)
        Check(Math.Abs(V(Id("과급 엔진"), "dmg") - 0.15) < 1e-9, "retired part keeps effect");
        // 2단계 등급 배수 삭제 — 은퇴 부품은 옛 실제 값(원값 × 1 · 1.5 · 2.5 · 4.5) 그대로
        Check(Math.Abs(V(Id("황금 나사"), "val") - 0.15 * 4.5) < 1e-9 && Math.Abs(V(Id("황금 나사"), "dmg") - 0.10 * 4.5) < 1e-9, "Golden Screw old value");
        Check(Math.Abs(V(Id("흡착 선체"), "drone") - 0.25 * 1.5) < 1e-9, "Suction Hull old value");
        Check(Math.Abs(V(Id("극저온 사출구"), "frz") - 0.15 * 1.5) < 1e-9, "Cryo Muzzle old value");
        Check(Math.Abs(V(Id("연쇄 목걸이"), "combo") - 150 * 2.5) < 1e-9 && Math.Abs(V(Id("연쇄 목걸이"), "crit") - 0.06 * 2.5) < 1e-9, "Chain Necklace old value");
        Check(Math.Abs(V(Id("테슬라 코일"), "whip") - 0.3 * 1.5) < 1e-9 && Math.Abs(V(Id("집속탄 사출구"), "blast") - 0.10 * 2.5) < 1e-9, "Tesla · Cluster old value");
        Check(Math.Abs(V(Id("저격 조준기"), "rad") + 0.30) < 1e-9 && V(Id("저격 조준기"), "snipe") > 0 && V(Id("폭주 엔진"), "rampage") > 0 && V(Id("도탄 사출구"), "ricochet") > 0, "rule parts still on");
        // 진열 부품 — 옛 실제 값에서 크게 안 벗어남 (반올림만) · % 값은 5 단위
        Check(Math.Abs(V(Id("고출력 엔진"), "dmg") - 0.60) < 1e-9 && Math.Abs(V(Id("쌍발 사출구"), "dbl") - 0.50) < 1e-9 && Math.Abs(V(Id("쌍열 포탑"), "dbl") - 1.0) < 1e-9, "rounded finals");
        Check(Math.Abs(V(Id("핵융합 엔진"), "dmg") - 0.90) < 1e-9 && Math.Abs(V(Id("핵융합 엔진"), "fuel") - 18) < 1e-9, "Fusion Engine unchanged");
        var pctKeys = new HashSet<string> { "dmg", "spd", "rad", "crit", "dbl", "drone", "val", "vault", "wproc", "chill", "frz", "vgain", "vfocus", "gate" };
        for (int i = 0; i < Parts.Defs.Length; i++)
        {
            if (Parts.Retired(i)) continue; var d = Parts.Defs[i];
            for (int j = 0; j < d.k.Length; j++) if (pctKeys.Contains(d.k[j])) { double pc = d.v[j] * 100; Check(Math.Abs(pc - Math.Round(pc / 5) * 5) < 1e-6, $"clean % on {d.name}: {d.k[j]} {pc}"); }
        }

        // 합치기 · 고치기
        int charm = Id("무기 부적");
        Check(Math.Abs(V(charm, "wproc") - 0.25) < 1e-9 && V(charm, "whip") == 0 && V(charm, "shockp") == 0, "Electric Charm = sub-weapon proc +25%");
        int frost = Id("서리 결정");
        Check(V(frost, "chill") > 0 && V(frost, "frz") > 0 && !Parts.Retired(frost), "Frost Crystal remains");
        foreach (var n in new[] { "도탄 사출구", "자석 선체", "사건 예보기", "방패 선체" })
        {
            var d = Parts.Defs[Id(n)];
            foreach (var v in d.v) Check(v >= 0, "no cost left on " + n);
        }
        Check(V(Id("방패 선체"), "fuel") >= V(Id("연료 선체"), "fuel") - 1e-9, "Shield Hull >= Reinforced Hull");
        Check(V(Id("금맥 탐지기"), "att") == 0 && V(Id("금맥 탐지기"), "vault") > 0, "Gold Vein: att → vault");

        // 계열 칩 — 실제 계열 키 기준
        Check(SweepSim.PartFam(Id("장거리 탱크")) == -1, "fuel part has no family");
        Check(SweepSim.PartFam(Id("쌍발 사출구")) == -1, "extra-shot part has no family");
        Check(SweepSim.PartFam(Id("대구경 사출구")) == -1, "range part has no family");
        Check(SweepSim.PartFam(frost) == SweepSim.FamFrost, "frost family");
        Check(SweepSim.PartFam(charm) == SweepSim.FamShock, "shock family");
        Check(SweepSim.PartFam(Id("블랙홀 코일")) == SweepSim.FamHole, "hole family");
        Check(SweepSim.PartFam(Id("고철 감정기")) == SweepSim.FamMoney, "money family");
        Check(SweepSim.PartFam(Id("드론 선체")) == SweepSim.FamDrone, "drone family first");

        // 새 부품 — 최종 값 그대로 (등급 배수 안 곱함)
        Check(Math.Abs(V(Id("개량 엔진"), "dmg") - 0.10) < 1e-9, "Warm-up Engine dmg 10%");
        Check(Math.Abs(V(Id("터보 엔진"), "dmg") - 0.15) < 1e-9 && Math.Abs(V(Id("터보 엔진"), "fuel") - 2) < 1e-9, "Turbo Drive final values");
        Check(Parts.Defs[Id("중력 선체")].rar == 3 && Parts.Defs[Id("중력 선체")].slot == 2, "hull legendary exists");
        Check(Math.Abs(V(Id("금고 탐지기"), "vault") - 1.5) < 1e-9, "Vault Tracker final");

        // 2단계 — 칸마다 8개 = 일반 2 · 희귀 3 · 영웅 2 · 전설 1
        var want = new[] { 2, 3, 2, 1 };
        for (int sl = 0; sl < 5; sl++) for (int r = 0; r < 4; r++)
        {
            int n = 0; for (int i = 0; i < Parts.Defs.Length; i++) if (Parts.Defs[i].slot == sl && Parts.Defs[i].rar == r && !Parts.Retired(i)) n++;
            Check(n == want[r], $"slot {sl} rarity {r} has {n} live parts (want {want[r]})");
        }

        // 2단계 새 키 여섯 — 칸 · 등급 · 그림 번호(맨 뒤) · 효과
        var six = new (string n, int slot, int rar, string k)[] { ("전탄 축전기", 0, 1, "vgain"), ("관문 엔진", 0, 2, "gate"), ("장갑 관통탄", 1, 1, "pierce"), ("집중 조준기", 1, 2, "vfocus"), ("표식 레이더", 3, 1, "mkdmg"), ("현상금 수첩", 4, 1, "mkval") };
        for (int i = 0; i < six.Length; i++)
        {
            int id = Id(six[i].n); var d = Parts.Defs[id];
            Check(id == 56 + i && d.slot == six[i].slot && d.rar == six[i].rar && V(id, six[i].k) > 0 && !Parts.Retired(id), "new key part " + six[i].n);
        }
        // 여섯 계열 모두 진열 부품이 하나 이상 (계열 점수 3 · 6 · 9)
        for (int f = 0; f < SweepSim.FamCount; f++)
        {
            int n = 0; for (int i = 0; i < Parts.Defs.Length; i++) if (!Parts.Retired(i) && SweepSim.PartFam(i) == f) n++;
            Check(n >= 1, $"family {f} has {n} live parts");
        }
        Check(!Parts.Retired(Id("장약 선체")) && SweepSim.PartFam(Id("장약 선체")) == SweepSim.FamBlast, "blast family part is live");
        {   // 전탄 부품은 전탄을 열어야 진열 · 전탄 축전기 = 충전 +30%
            var v = new SweepSim(null, null, 5); v.S.planets = SweepSim.AllPlanets;
            Check(!v.PartUseful(Id("전탄 축전기")) && !v.PartUseful(Id("집중 조준기")), "volley parts hidden before volley");
            v.S.lv[SweepSim.NodeAt("v_volley")] = 1; GearKit.Weapon(v, "w_orb"); GearKit.Weapon(v, "w_whip");   // 11-21 보조 무기 · 부품은 장비로
            Check(v.VolleyOn && v.PartUseful(Id("전탄 축전기")) && v.PartUseful(Id("집중 조준기")), "volley parts shown with volley");
            double g0v = v.VolleyGain; GearKit.Part(v, Id("전탄 축전기"));
            Check(Math.Abs(v.VolleyGain - g0v * 1.3) < 1e-9, "Salvo Capacitor: charge +30%");
        }
        Check(Math.Abs(Parts.MarkBase - SweepSim.MarkK) < 1e-9, "card 'before' = MarkK");
        {   // 표식 레이더 · 집중 조준기 · 공성 엔진 — 같은 한 방(1000)이 얼마나 들어가나
            var m = new SweepSim(null, null, 31); m.S.planets = SweepSim.AllPlanets; m.S.bill = Math.Max(m.S.bill, m.GateBill); m.StartRun();
            for (int t = 0; t < 40; t++) m.Tick(0.05, 480, 300, false, false);
            Junk j = null; foreach (var q in m.R.junk) if (!q.dead && q.sig == 0 && q.fade >= 0.5 && q.att == Att.None && !SweepSim.Types[q.k].big) { j = q; break; }
            Check(j != null, "a plain junk to hit");
            int Dealt(Junk d) { d.frz = 0; d.hp = d.max = 100000000; m.DebugHit(d, 1000); return d.max - d.hp; }
            int plain = Dealt(j);
            double r0 = m.VolleyR; GearKit.Part(m, Id("집중 조준기"));
            Check(Math.Abs(m.VolleyR - r0 * Parts.VolleyFocusR) < 1e-6, "Focus Sight: volley circle −30%");
            Check(Dealt(j) == plain, "Focus Sight: no bonus outside volley");
            m.R.volleyT = 1; int vol = Dealt(j); m.R.volleyT = 0; GearKit.Part(m, 1, -1);
            Check(Math.Abs(vol - plain * 1.5) <= 2, $"Focus Sight: volley damage +50% ({plain} → {vol})");
            Check(m.MarkAt(j.x, j.y) == j, "mark the junk");
            int mk0 = Dealt(j); GearKit.Part(m, Id("표식 레이더")); int mk1 = Dealt(j); GearKit.Part(m, 3, -1);
            Check(Math.Abs(mk0 - plain * 1.25) <= 2 && Math.Abs(mk1 - plain * 1.65) <= 2, $"Mark Radar: ×1.25 → ×1.65 ({plain} · {mk0} · {mk1})");
            m.R.markJ = null;
            var g = m.GateJunk; Check(g != null && m.GateReady, "gate up");
            int g0 = Dealt(g); GearKit.Part(m, Id("관문 엔진")); int g1 = Dealt(g); int pj = Dealt(j); GearKit.Part(m, 0, -1);
            Check(g0 > 0 && Math.Abs(g1 - g0 * 1.3) <= 2, $"Siege Engine: gate damage +30% ({g0} → {g1})");
            Check(pj == plain, "Siege Engine: debris unchanged");
            j.att = Att.Armor; int ar0 = Dealt(j); GearKit.Part(m, Id("장갑 관통탄")); int ar1 = Dealt(j); GearKit.Part(m, 1, -1); j.att = Att.None;
            Check(ar0 <= 2 && ar1 == plain,   // 11-21 장비 규칙 — 주포는 늘 형태(작살 피해 ×1.45)라 장갑 1 위에 곱해져 1~2
                 $"AP Rounds: main gun ignores armor ({ar0} → {ar1})");
        }
        {   // 현상금 수첩 — 표식 잔해 값 ×2 (같은 씨앗 · 같은 잔해를 표식 있고 없고로 부숨)
            double Earn(bool ledger)
            {
                var m = new SweepSim(null, null, 31); m.S.planets = SweepSim.AllPlanets; m.StartRun();
                for (int t = 0; t < 40; t++) m.Tick(0.05, 480, 300, false, false);
                Junk j = null; foreach (var q in m.R.junk) if (!q.dead && q.sig == 0 && q.fade >= 0.5 && q.att == Att.None && !SweepSim.Types[q.k].big) { j = q; break; }
                if (ledger) GearKit.Part(m, Id("현상금 수첩"));
                m.MarkAt(j.x, j.y); double e0 = m.R.earnClaw; j.hp = 1; m.DebugHit(j, 1000);
                return m.R.earnClaw - e0;
            }
            double e1 = Earn(false), e2 = Earn(true);
            Check(e1 > 0 && Math.Abs(e2 - e1 * 2) <= Math.Max(1, e1 * 0.02), $"Bounty Ledger: marked value ×2 ({e1} → {e2})");
        }

        // 설명 — 한 줄에 하나 · 지워진 시스템 · 긴 줄표 · 옛 말 없음
        var banned = new[] { "냉동선", "레이저선", "증권", "주식", "배당", "수수료", "—", "드론 몫", "모든 값", "크기 +", "추가 발사", "화력", "확률로", "공격 간격" };
        for (int i = 0; i < Parts.Defs.Length; i++)
        {
            var fx = Parts.Fx(i); Check(fx.Length > 0, "lines " + Parts.Defs[i].name);
            foreach (var ln in fx)
            {
                Check(!ln.text.Contains(" · ") || ln.text.Contains("레일건") || ln.text.Contains("보급선") || ln.text.Contains("피해 · 잔해 값"), "one effect per line: " + ln.text);
                foreach (var b in banned) Check(!ln.text.Contains(b), $"banned '{b}' in {Parts.Defs[i].name}: {ln.text}");
                Check(!ln.text.EndsWith("+0%") && !ln.text.Contains("{"), "formatted " + ln.text);
            }
        }
        Check(Parts.Fx(Id("저격 조준기"))[1].bad, "Sniper cost line is red");
        Check(Parts.Fx(Id("블랙홀 코일"))[0].text.Contains("→"), "hole shows before → after");
        Check(Parts.Fx(Id("고출력 엔진"))[0].text == "피해 +60%", "Ion Thruster shows the written value");
        Check(Parts.Fx(Id("집중 조준기")).Length == 2 && Parts.Fx(Id("집중 조준기"))[1].bad, "Focus Sight cost line is red");
        Check(Parts.Fx(Id("표식 레이더"))[0].text == "표식 피해 ×1.25 → ×1.65", "Mark Radar before → after");
        Console.WriteLine($"   부품 손질 검사 {count}개 통과 (진열 · 보상 {seen}장)");
    }
}
