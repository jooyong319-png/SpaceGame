using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // ───────────────────────── 🗺 11-13 공간 격자 — 잔해 1000개에서 폭발 · 드론 · 작살 · 기뢰가 둘레 칸만 본다
        //    틱마다 처음 물을 때 한 번 만든다(64px 칸 · 목록 번호를 칸마다 엮음). 만든 뒤 목록 뒤에 붙은 것(파편 · 스며든 것)은 꼬리로 같이 돈다.
        //    목록에서 지운 게 생기면(틱 끝 RemoveAll) 다시 만든다. 그 틱 안에서 조금 움직인 것은 여유(40px)로 덮는다 · 아주 큰 것(관문 · 큰 특성 잔해)은 늘 후보
        const double GCell = 64;
        double gT = -1, gX0, gY0; SweepRun gR; int gN, gW, gH; Junk gLast;
        int[] gHead = new int[0], gNext = new int[0];
        readonly List<Junk> gBig = new List<Junk>();
        sealed class NearQ
        {
            public readonly List<Junk> buf = new List<Junk>(64); public List<Junk> list; public int i, tail;
            public Junk Next() { if (i < buf.Count) return buf[i++]; int k = tail + (i++ - buf.Count); return k < list.Count ? list[k] : null; }
            public Junk NextUpTo(int end) { if (i < buf.Count) return buf[i++]; int k = tail + (i++ - buf.Count); return k < list.Count && k < end ? list[k] : null; }   // 물은 순간까지 붙은 것만 (전: jn = 처음 수)
        }
        readonly Stack<NearQ> nearPool = new Stack<NearQ>();
        public static long DbgGridBuild, DbgGridQ, DbgGridCand;                 // 📊 봇 진단 — 격자 만든 수 · 물은 수 · 후보 수
        public static bool GridOff = Environment.GetEnvironmentVariable("SWEEP_GRID_OFF") == "1";   // 🔧 시험용 — 켜면 격자 없이 전부 (봇 비교)
        void GridEnsure()
        {
            var r = R; var list = r.junk;
            if (gR == r && gT == r.t && list.Count >= gN && (gN == 0 || list[gN - 1] == gLast)) return;
            DbgGridBuild++;
            gR = r; gT = r.t; gN = list.Count; gLast = gN > 0 ? list[gN - 1] : null;
            double ext = Bo + 260; gX0 = EX - ext; gY0 = EY - ext; gW = Math.Max(1, (int)(2 * ext / GCell) + 1); gH = gW;
            int cells = gW * gH; if (gHead.Length < cells) gHead = new int[cells];
            for (int c = 0; c < cells; c++) gHead[c] = -1;
            if (gNext.Length < gN) gNext = new int[gN * 2];
            gBig.Clear(); double bigR = 40 * JunkK;
            for (int i = 0; i < gN; i++)
            {
                var d = list[i]; if (d.dead) continue;
                if (Rad(d) > bigR) { gBig.Add(d); continue; }
                int c = GCy(d.y) * gW + GCx(d.x); gNext[i] = gHead[c]; gHead[c] = i;
            }
        }
        int GCx(double x) => Math.Max(0, Math.Min(gW - 1, (int)((x - gX0) / GCell)));
        int GCy(double y) => Math.Max(0, Math.Min(gH - 1, (int)((y - gY0) / GCell)));
        /// <summary>(x, y) 둘레 rad (+ 잔해 크기 · 움직인 여유) 안에 있을 수 있는 잔해 — 거리는 부르는 쪽이 다시 잰다. 다 쓰면 Done</summary>
        NearQ Near(double x, double y, double rad)
        {
            var q = nearPool.Count > 0 ? nearPool.Pop() : new NearQ();
            var list = R.junk; q.list = list; q.i = 0; DbgGridQ++;
            if (GridOff) { q.tail = 0; return q; }
            GridEnsure(); q.tail = gN;
            double rr = rad + 40 * JunkK + 40;
            int x0 = GCx(x - rr), x1 = GCx(x + rr), y0 = GCy(y - rr), y1 = GCy(y + rr);
            for (int cy = y0; cy <= y1; cy++) for (int cx = x0; cx <= x1; cx++) for (int i = gHead[cy * gW + cx]; i >= 0; i = gNext[i]) q.buf.Add(list[i]);
            q.buf.AddRange(gBig); DbgGridCand += q.buf.Count;
            return q;
        }
        void Done(NearQ q) { q.buf.Clear(); q.list = null; nearPool.Push(q); }

    }
}
