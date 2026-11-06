namespace SalvageRun.Orbit
{
    /// <summary>
    /// 숫자를 한국어 단위(만·억·조·경)로 읽는다. 🔴 지수 표기(1.2e9)와 소수점은 안 쓴다.
    /// 막이 끝날 때마다 단위 이름이 바뀌는 게 이 게임의 보상이다 (wiki/rev15-design.md 「경제 곡선」).
    ///
    ///   12400        → 1만 2400
    ///   380000000    → 3억 8000만
    ///   1200000000000 → 1조 2000억
    ///
    /// 🌐 영어면 세 자리 단위 (09-27): 12.4K · 380M · 1.2T · 3.4Qa · 5.6Qi
    /// </summary>
    public static class KNum
    {
        static readonly string[] Units = { "", "만", "억", "조", "경", "해", "자", "양", "구", "간", "정", "재", "극" };   // 10-10 무한 궤도 깊은 층 — 경에서 값을 멈춰 900경으로만 보였다

        /// <summary>위 단위 하나만 — 34억 · 1200만 (좁은 칸용)</summary>
        public static string Short(double v)
        {
            if (v < 0) return "-" + Short(-v);   // 10-09: 한국어일 때 음수가 0 으로 나왔다 (증권 잔고 손익)
            if (Sim.Loc.En) return En(v);
            if (v < 10000) return ((long)System.Math.Max(0, v)).ToString();
            string f = Fmt(v); int sp = f.IndexOf(' '); return sp > 0 ? f.Substring(0, sp) : f;
        }
        /// <summary>10-21 위 단위 하나 · 한 자리 수면 소수 한 자리 (1.9조) — Short 는 1.9조 · 1.1조가 둘 다 「1조」였다 (결산 원그래프)</summary>
        public static string ShortDec(double v)
        {
            if (v < 0) return "-" + ShortDec(-v);
            if (Sim.Loc.En) return En(v);
            if (v < 10000) return ((long)System.Math.Max(0, v)).ToString();
            int t = System.Math.Min((int)System.Math.Floor(System.Math.Log10(v) / 4), Units.Length - 1);
            double hi = v / System.Math.Pow(10, 4 * t);
            return (hi < 10 ? (System.Math.Floor(hi * 10) / 10).ToString("0.#") : System.Math.Floor(hi).ToString("0")) + Units[t];
        }
        /// <summary>10-11 Sim 이 글에 붙인 돈(「+1600」 「+1,234,567」)을 단위로 — Sim 은 봇도 같이 써서 KNum 을 못 부른다</summary>
        public static string MoneyIn(string t) => t == null ? null : System.Text.RegularExpressions.Regex.Replace(t, @"\+(\d[\d,]{3,})", m => "+" + Fmt(double.Parse(m.Groups[1].Value.Replace(",", ""))));
        /// <summary>11-07 모자란 돈 · 갚을 돈 — 올림 (46198.86 이 「4만 6198 부족」으로 보이면 그만큼 마련해도 모자랐다)</summary>
        public static string Need(double v) => Fmt(System.Math.Ceiling(v - 1e-6));
        public static string Fmt(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "∞";
            if (v < 0) return "-" + Fmt(-v);
            if (Sim.Loc.En) return En(v);
            if (v >= 9e18)
            {   // long 을 넘는 값 — 네 자리 덩어리를 double 로 읽는다 (극 위는 극에 붙인다)
                int t = System.Math.Min((int)System.Math.Floor(System.Math.Log10(v) / 4), Units.Length - 1);
                double hi = System.Math.Floor(v / System.Math.Pow(10, 4 * t)), lo = System.Math.Floor(v / System.Math.Pow(10, 4 * (t - 1)) % 10000);
                if (hi >= 10000) return Short(hi) + Units[t];                   // 극 위 — 「5조극」 · 「8130양극」
                return hi.ToString("0") + Units[t] + (lo > 0 ? " " + lo.ToString("0") + Units[t - 1] : "");
            }
            long n = (long)System.Math.Floor(v);
            if (n < 10000) return n.ToString();

            // 네 자리씩 끊어 위에서 두 덩어리만 읽는다 — 더 읽으면 한눈에 안 들어온다
            var parts = new System.Collections.Generic.List<long>();
            while (n > 0) { parts.Add(n % 10000); n /= 10000; }
            int top = System.Math.Min(parts.Count, Units.Length) - 1;

            string s = parts[top] + Units[top];
            if (top > 0 && parts[top - 1] > 0) s += " " + parts[top - 1] + Units[top - 1];
            return s;
        }
        static string En(double v) => Sim.Loc.Num(v);                  // 🌐 영어 숫자는 Loc.Num (봇 · 시뮬도 같이 쓴다)
    }
}
