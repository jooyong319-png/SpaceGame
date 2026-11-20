using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // ───────────────────────── 경력 (§9-4) — 파산할 때만 산다
        public struct Career { public string id, name, desc; public int[] cost; }
        public static readonly Career[] Careers =
        {
            new Career { id = "pilot",  name = Loc.T("베테랑 조종사"), desc = Loc.T("연료 +20%"),            cost = new[] { 3, 6, 10 } },
            new Career { id = "seed",   name = Loc.T("단골 고객"),     desc = Loc.T("모든 값 ×1.3"),         cost = new[] { 2, 4, 7 } },
            new Career { id = "wrench", name = Loc.T("정비 요령"),     desc = Loc.T("트리 -15%"),            cost = new[] { 4, 7, 11 } },
            new Career { id = "dronef", name = Loc.T("드론 공장"),     desc = Loc.T("드론 +1 (해금 뒤)"),    cost = new[] { 4, 8 } },
            new Career { id = "bhole",  name = Loc.T("블랙홀 연구"),   desc = Loc.T("폭탄 +1 (해금 뒤)"),    cost = new[] { 5, 10 } },
            new Career { id = "friend", name = Loc.T("추심원과 친구"), desc = Loc.T("추심 20% · 연체료 절반"), cost = new[] { 6 } },
        };
        public const int CareerCount = 6;

    }
}
