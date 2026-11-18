using System;
using System.Collections.Generic;
using System.Linq;

static class LaserBalance
{
    public static void Run(int count)
    {
        var results = new List<Program.Result>();
        Console.WriteLine("레이저 비교 · FORM=" + Program.BotForm + " · 씨앗 8부터 7 간격");
        for (int i = 0; i < count; i++)
        {
            int seed = 8 + i * 7;
            var r = Program.RunQuiet(seed); results.Add(r);
            Console.WriteLine($"seed={seed} complete={r.won} end={r.minutes:F2} bankrupt={r.bankrupt}");
        }
        double Q(Func<Program.Result, double> get, double p) { var a = results.Where(r => r.won).Select(get).OrderBy(x => x).ToArray(); return a.Length == 0 ? -1 : a[(int)(a.Length * p)]; }
        Console.WriteLine($"완료 {results.Count(r => r.won)}/{count} · 첫 회사 파산 {results.Count(r => r.bankrupt > 0)}/{count}");
        Console.WriteLine($"청산 종료 P50={Q(r => r.minutes, .5):F2} P10={Q(r => r.minutes, .1):F2} P90={Q(r => r.minutes, .9):F2}");
    }
}
