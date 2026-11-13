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
        var retired = new[] { "과급 엔진", "절약 엔진", "케슬러의 금니", "부착물 레이더", "전도 레이더", "약점 탐지기", "냉각 선체", "극저온 사출구", "증권사 배지" };
        var retiredIds = new HashSet<int>();
        foreach (var n in retired) { int id = Id(n); retiredIds.Add(id); Check(Parts.Retired(id), "retired " + n); }
        Check(Parts.Defs.Length == 56, "46 old + 10 new parts (ids kept)");
        int nRet = 0; for (int i = 0; i < Parts.Defs.Length; i++) if (Parts.Retired(i)) nRet++;
        Check(nRet == 9, "exactly 9 retired");

        // 진열 · 보상에 은퇴 부품이 안 나온다 — 드론 · 블랙홀 · 무기를 다 열어 둔 상태
        var s = new SweepSim(null, null, 11); s.S.cash = 1e15;
        foreach (var node in new[] { "d_n", "b_n" }) { int ix = SweepSim.NodeAt(node); if (ix >= 0) s.S.lv[ix] = 1; }
        int seen = 0, bad = 0;
        for (int t = 0; t < 800; t++)
        {
            s.S.bill = t % 12; s.DebugRollOffer(); s.MerchantArrive();
            var all = new List<int>(s.S.offer); all.AddRange(s.S.shop);
            foreach (var id in all) { if (id < 0 || id >= Parts.Defs.Length) continue; seen++; if (retiredIds.Contains(id)) bad++; }
        }
        Check(seen > 1000 && bad == 0, $"retired parts shown {bad}/{seen}");
        for (int i = 0; i < Parts.Defs.Length; i++) if (Parts.Retired(i)) Check(!s.PartUseful(i), "PartUseful false " + Parts.Defs[i].name);

        // 이미 낀 은퇴 부품은 그대로 작동 (저장 호환)
        Check(Math.Abs(V(Id("과급 엔진"), "dmg") - 0.15) < 1e-9, "retired part keeps effect");

        // 합치기 · 고치기
        int charm = Id("전기 부적");
        Check(Math.Abs(V(charm, "wproc") - 0.25) < 1e-9 && V(charm, "whip") == 0 && V(charm, "shockp") == 0, "Electric Charm = sub-weapon proc +25%");
        int frost = Id("서리 결정");
        Check(V(frost, "chill") > 0 && V(frost, "frz") > 0 && !Parts.Retired(frost), "Frost Crystal remains");
        foreach (var n in new[] { "도탄 사출구", "자석 선체", "사건 예보기", "방패 선체" })
        {
            var d = Parts.Defs[Id(n)];
            foreach (var v in d.v) Check(v >= 0, "no cost left on " + n);
        }
        Check(V(Id("방패 선체"), "fuel") >= V(Id("보강 선체"), "fuel") - 1e-9, "Shield Hull >= Reinforced Hull");
        Check(V(Id("금맥 탐지기"), "att") == 0 && V(Id("금맥 탐지기"), "vault") > 0, "Gold Vein: att → vault");

        // 계열 칩 — 실제 계열 키 기준
        Check(SweepSim.PartFam(Id("장거리 탱크")) == -1, "fuel part has no family");
        Check(SweepSim.PartFam(Id("쌍발 사출구")) == -1, "extra-shot part has no family");
        Check(SweepSim.PartFam(Id("대구경 사출구")) == -1, "range part has no family");
        Check(SweepSim.PartFam(frost) == SweepSim.FamFrost, "frost family");
        Check(SweepSim.PartFam(charm) == SweepSim.FamShock, "shock family");
        Check(SweepSim.PartFam(Id("블랙홀 코일")) == SweepSim.FamHole, "hole family");
        Check(SweepSim.PartFam(Id("고철 감정기")) == SweepSim.FamMoney, "money family");
        Check(SweepSim.PartFam(Id("공명 선체")) == SweepSim.FamDrone, "drone family first");

        // 새 부품 — 최종 값 그대로 (등급 배수 안 곱함)
        Check(Math.Abs(V(Id("예열 엔진"), "dmg") - 0.08) < 1e-9, "Warm-up Engine dmg 8%");
        Check(Math.Abs(V(Id("터보 엔진"), "dmg") - 0.12) < 1e-9 && Math.Abs(V(Id("터보 엔진"), "fuel") - 2) < 1e-9, "Turbo Drive final values");
        Check(Parts.Defs[Id("중력 선체")].rar == 3 && Parts.Defs[Id("중력 선체")].slot == 2, "hull legendary exists");
        Check(Math.Abs(V(Id("금고 추적기"), "vault") - 1.0) < 1e-9, "Vault Tracker final");

        // 칸 × 등급마다 은퇴 아닌 부품이 하나 이상
        for (int sl = 0; sl < 5; sl++) for (int r = 0; r < 4; r++)
        {
            bool any = false; for (int i = 0; i < Parts.Defs.Length; i++) if (Parts.Defs[i].slot == sl && Parts.Defs[i].rar == r && !Parts.Retired(i)) any = true;
            Check(any, $"slot {sl} rarity {r} has a live part");
        }

        // 설명 — 한 줄에 하나 · 지워진 시스템 · 긴 줄표 · 옛 말 없음
        var banned = new[] { "냉동선", "레이저선", "증권", "주식", "배당", "수수료", "—", "드론 몫", "모든 값", "크기 +", "한 발 더", "확률로", "공격 간격" };
        for (int i = 0; i < Parts.Defs.Length; i++)
        {
            var fx = Parts.Fx(i); Check(fx.Length > 0, "lines " + Parts.Defs[i].name);
            foreach (var ln in fx)
            {
                Check(!ln.text.Contains(" · ") || ln.text.Contains("레일건") || ln.text.Contains("보급선") || ln.text.Contains("화력 · 값"), "one effect per line: " + ln.text);
                foreach (var b in banned) Check(!ln.text.Contains(b), $"banned '{b}' in {Parts.Defs[i].name}: {ln.text}");
                Check(!ln.text.EndsWith("+0%") && !ln.text.Contains("{"), "formatted " + ln.text);
            }
        }
        Check(Parts.Fx(Id("저격 조준기"))[1].bad, "Sniper cost line is red");
        Check(Parts.Fx(Id("블랙홀 코일"))[0].text.Contains("→"), "hole shows before → after");
        Check(Parts.Fx(Id("이온 추진기"))[0].text == "화력 +63%", "62.5 rounds to 63");
        Console.WriteLine($"   부품 손질 검사 {count}개 통과 (진열 · 보상 {seen}장)");
    }
}
