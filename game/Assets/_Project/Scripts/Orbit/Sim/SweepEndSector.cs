using System;

namespace SalvageRun.Orbit.Sim
{
    /// <summary>
    /// 🌌 11-14 무한 궤도 구역 (planets-plan (c) 최소형) — 5층마다 「새 구역」.
    /// 구역 번호는 저장하지 않고 <c>M.depth</c> 에서 계산한다 (1 ~ 5층 = 구역 1 · 6 ~ 10층 = 구역 2 …). 5의 배수 층(심연 관문 판)이 구역의 마지막 판.
    /// 바뀌는 것은 그림(있는 행성 그림 + 색) · 행성 특성 셋 · 유지비 이름뿐. S.orbit 은 계속 성간 공간 — 15칸 배열 · 청구서 · 순위는 안 건드린다.
    /// </summary>
    public sealed partial class SweepSim
    {
        /// <summary>art = 빌려 쓰는 행성 그림 id · r g b = 그림에 곱하는 색 · traits = 층마다 돌아가는 특성 셋 (SweepTraits 번호)</summary>
        public struct EndSectorDef { public string name, fee; public int art; public double r, g, b; public int[] traits; }
        public const int EndSectorLen = 5;
        public static readonly EndSectorDef[] EndSectors =
        {
            new EndSectorDef { name = Loc.T("성간 공간"),     fee = Loc.T("심우주 정박료"), art = 11, r = 1,    g = 1,    b = 1,    traits = new[] { 10, 11, 12 } },   // 구역 1 은 전과 똑같다 (10 + 층 % 3)
            new EndSectorDef { name = Loc.T("얼어붙은 고리"), fee = Loc.T("성간 통행세"),   art = 4,  r = 0.5,  g = 0.8,  b = 1,    traits = new[] { 6, 7, 9 } },      // 고리 얼음 덩이 · 결정 공명 · 혜성 통과
            new EndSectorDef { name = Loc.T("붉은 폭풍권"),   fee = Loc.T("폭풍 관측료"),   art = 3,  r = 1,    g = 0.55, b = 0.5,  traits = new[] { 5, 8, 11 } },     // 대적점 · 돌풍 · 압력 반전
            new EndSectorDef { name = Loc.T("폐광 지대"),     fee = Loc.T("광구 사용료"),   art = 12, r = 1,    g = 0.8,  b = 0.55, traits = new[] { 4, 13, 10 } },    // 광맥 소행성 · 보급 기지 · 중력 매듭
            new EndSectorDef { name = Loc.T("금고 무덤"),     fee = Loc.T("금고 보관료"),   art = 1,  r = 1,    g = 0.86, b = 0.5,  traits = new[] { 2, 14, 1 } },     // 월면 금고 · 균열 얼음 금고 · 위성 줄
            new EndSectorDef { name = Loc.T("메탄 안개"),     fee = Loc.T("안개 항행료"),   art = 14, r = 0.6,  g = 1,    b = 0.7,  traits = new[] { 15, 12, 8 } },    // 점화 구름 · 심우주 교정 · 돌풍
        };
        public static int EndSectorOf(int depth) => Math.Max(0, (depth - 1) / EndSectorLen);
        public static EndSectorDef EndSectorDefOf(int depth) => EndSectors[EndSectorOf(depth) % EndSectors.Length];
        public static int EndTraitOf(int depth) { var t = EndSectorDefOf(depth).traits; return t[Math.Max(0, depth) % t.Length]; }
        /// <summary>지금 구역 번호 (0부터 · 화면엔 +1)</summary>
        public int EndSector => EndSectorOf(M.depth);
        public EndSectorDef EndSectorNow => EndSectorDefOf(M.depth);
        /// <summary>구역의 첫 층인가 — 도착 띠 · 소식</summary>
        public bool EndSectorFirst => M.endless && M.depth >= 1 && (M.depth - 1) % EndSectorLen == 0;
        public static string EndSectorLabelOf(int depth) => Loc.T("구역 ") + (EndSectorOf(depth) + 1) + " · " + EndSectorDefOf(depth).name;
        public string EndSectorLabel => EndSectorLabelOf(M.depth);
        /// <summary>유지비 이름 — 구역마다 케슬러가 다른 명목으로 받는다</summary>
        public string EndFeeName => M.endless ? EndSectorNow.fee : Loc.T("유지비");
        /// <summary>화면이 그릴 행성 그림 id — 무한 궤도는 구역 그림 · 그 밖엔 지금 행성</summary>
        public int ViewPlanet => M.endless ? EndSectorNow.art : S.orbit;
        public bool ViewTinted => M.endless && EndSector % EndSectors.Length != 0;
        /// <summary>층이 내려간 직후 (판 끝) — 새 구역 첫 층이면 소식 한 줄</summary>
        void EndSectorNews()
        {
            if (!EndSectorFirst || M.depth <= 1) return;
            AddNews(null, EndSectorLabel + Loc.T(" 진입"), Loc.T("케슬러 금융 고지. 이 구역의 유지비 명목은 ") + EndFeeName + ".");
        }
    }
}
