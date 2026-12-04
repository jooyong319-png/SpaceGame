﻿using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// 🖱 사장님 손 (09-29 「내가 클릭하는 횟수 기반으로 시뮬」)
// 게임이 판마다 남기는 playlog.tsv 의 손 기록(초당누름 · 누른% · 관문노림%)을 행성 순위별로 평균 내서
// 봇이 그대로 따라 한다 — 수동 사격(누르고 있을 때만 빔) · 누를 때마다 한 방 · 관문을 노리는 비율.
// 기록이 모자라면(판 5개 미만) 끈다 → 예전처럼 늘 자동 사격. HAND=0 이면 기록이 있어도 끈다. test는 HAND=1 또는 HANDLOG로 명시할 때만 읽는다.
// HANDLOG는 지정 파일 하나만, 생략하면 에디터·배포 기록 중 최신 파일 하나만 읽는다. 미관측 단계는 가장 가까운 진행 단계로 추정한다.
static class Hand
{
    public static bool On;
    public static int Rows;
    public static string SourcePath;
    public static readonly double[] Rate = new double[13], Held = new double[13], GateAim = new double[13];
    public static readonly int[] N = new int[13];

    public static void Load()
    {
        On = false; Rows = 0; SourcePath = null;
        foreach (var a in new[] { Rate, Held, GateAim }) Array.Clear(a, 0, a.Length);
        Array.Clear(N, 0, N.Length);
        if (Environment.GetEnvironmentVariable("HAND") == "0") return;
        var paths = new List<string>
        {
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "playlog.tsv"),                                   // 에디터 기록 (SalvageRun/playlog.tsv)
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "LocalLow", "jooco", "Orbit Sweeper", "playlog.tsv"),   // 빌드 기록
        };
        var extra = Environment.GetEnvironmentVariable("HANDLOG");
        if (!string.IsNullOrEmpty(extra))
        {
            if (!File.Exists(extra)) throw new FileNotFoundException("지정한 플레이 기록이 없습니다.", extra);
            paths = new List<string> { extra };   // 지정한 기록만 비교 · 다른 버전의 PC 기록을 섞지 않는다
        }
        else paths = paths.Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc).Take(1).ToList();   // 기본은 가장 최근 기록 하나
        double[] sr = new double[13], sh = new double[13], sg = new double[13]; int[] ng = new int[13];
        foreach (var p in paths.Select(Path.GetFullPath).Distinct())
        {
            if (!File.Exists(p)) continue;
            var lines = File.ReadAllLines(p); if (lines.Length < 2) continue;
            var head = lines[0].Split('\t'); int cb = Array.IndexOf(head, "행성순위"); if (cb < 0) cb = Array.IndexOf(head, "Frontier"); if (cb < 0) cb = Array.IndexOf(head, "행성"); int cr = Array.IndexOf(head, "초당누름"), ch = Array.IndexOf(head, "누른%"), cg = Array.IndexOf(head, "관문노림%"), cgt = Array.IndexOf(head, "관문초"), ct = Array.IndexOf(head, "판초");
            if (cb < 0 || cr < 0 || ch < 0) continue;
            int required = new[] { cb, cr, ch, cg, cgt, ct }.Max();
            foreach (var ln in lines.Skip(1))
            {
                var c = ln.Split('\t'); if (c.Length <= required) continue;
                if (!int.TryParse(c[cb], out int b) || !D(c[cr], out double r) || !D(c[ch], out double h)) continue;
                if (b < 0 || b > 12 || r < 0 || h < 0 || h > 100) continue;
                if (ct >= 0 && (!D(c[ct], out double secs) || secs < 5)) continue;                   // 바로 끝낸 판은 빼고
                sr[b] += r; sh[b] += h / 100; N[b]++; Rows++; SourcePath = p;
                if (cg >= 0 && cgt >= 0 && D(c[cgt], out double gt) && gt > 3 && D(c[cg], out double ga) && ga >= 0 && ga <= 100) { sg[b] += ga / 100; ng[b]++; }
            }
        }
        if (Rows < 5)
        {
            Rows = 0; Array.Clear(N, 0, 13);
            if (!string.IsNullOrEmpty(extra)) throw new InvalidDataException("지정한 플레이 기록에는 유효한 판이 5개 미만입니다.");
            return;
        }
        int Nearest(int b, int[] count)
        {
            int best = -1;
            for (int k = 0; k < count.Length; k++)
                if (count[k] > 0 && (best < 0 || Math.Abs(k - b) < Math.Abs(best - b))) best = k;
            return best;
        }
        for (int b = 0; b < 13; b++)
        {   // 부족한 구간은 가까운 진행 단계로 보간 · 초반 시험 판 수가 후반 조작까지 덮지 않게 한다
            int near = Nearest(b, N);
            if (N[b] > 0 && N[b] < 3)
            {
                int other = -1;
                for (int k = 0; k < 13; k++) if (k != b && N[k] >= 3 && (other < 0 || Math.Abs(k - b) < Math.Abs(other - b))) other = k;
                if (other >= 0) near = other;
            }
            double ar = sr[near] / N[near], ah = sh[near] / N[near];
            double w = Math.Min(1, N[b] / 3.0);
            Rate[b] = w * (N[b] > 0 ? sr[b] / N[b] : ar) + (1 - w) * ar;
            Held[b] = w * (N[b] > 0 ? sh[b] / N[b] : ah) + (1 - w) * ah;
            int gateNear = Nearest(b, ng);
            GateAim[b] = gateNear >= 0 ? sg[gateNear] / ng[gateNear] : 0.35;
        }
        On = true;
    }
    static bool D(string s, out double v) => double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) && !double.IsNaN(v) && !double.IsInfinity(v);

    public static string Summary()
    {
        if (!On) return "🖱 손 기록 미사용 — 고정 자동 사격 봇";
        var parts = new List<string>();
        for (int b = 0; b < 13; b++) parts.Add($"{b}장:{Rate[b]:0.0}/초·{Held[b] * 100:0}%({(N[b] > 0 ? N[b] + "판" : "추정")})");
        return $"🖱 플레이 기록 {Rows}판 ({SourcePath}) — 행성 순위: 초당 누름 · 누르고 있는 % → " + string.Join("  ", parts);
    }
}
