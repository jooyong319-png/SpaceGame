using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🎯 11-10 사장님 「공격이 가고 있는데 이미 터져 있음 (작살선 · 그 외에도)」 — 판정은 쏘는 순간 끝난다(Sim 그대로 · 봇 숫자 그대로). 화면만 탄이 닿을 때 터지게
    //    탄이 날아가는 주포(펄스 0.09초 · 산탄 0.11초 · 작살 0.12초 + 튈 때마다 0.08초)가 쏘면 「닿을 자리 · 닿는 시각」을 적어 두고
    //    그 자리의 결과(부서짐 · 돈 · 글자 · 치명타 · 폭발 · 관문 파괴)를 그때까지 미룬다 · 그동안 부서진 잔해는 그림을 남겨 둔다 · 맞은 번쩍도 그때
    //    미뤄진 폭발은 제 범위를 다시 「닿을 자리」로 — 폭발에 휩쓸린 것도 폭발 그림과 같이 터진다 (작살이 폭발 탱크를 먼저 노려서 제일 눈에 띄던 자리)
    public partial class SweepGame
    {
        public const float PulseFly = 0.09f, ScatterFly = 0.11f, HarpFirst = 0.12f, HarpHop = 0.08f;   // 탄이 닿기까지 — 그림과 미루기가 같은 값
        public static bool LateOff;                                              // 에디터 전후 비교용
        struct LateZone { public double x, y, r; public float at; public bool boom; }
        struct LateEv { public SwEvent e; public float at; }
        struct LateGhost { public SpriteRenderer sr; public float at; }
        readonly List<LateZone> lateZones = new List<LateZone>();
        readonly List<LateEv> lateEvs = new List<LateEv>();
        readonly List<LateGhost> lateGhosts = new List<LateGhost>();
        readonly Stack<SpriteRenderer> ghostPool = new Stack<SpriteRenderer>();
        readonly Dictionary<int, int> viewOf = new Dictionary<int, int>();       // 지난 프레임 잔해 id → 그림 번호
        readonly Dictionary<int, float> lateHit = new Dictionary<int, float>();  // 맞은 번쩍을 미룬 잔해 id → 닿는 시각
        SweepRun lateRun; float gateDieAt = -1;                                   // 미룬 관문 파괴가 터지는 시각 — 「관문 붕괴」 띠도 그때
        readonly List<double[]> harpFrame = new List<double[]>(); int harpUse;   // 이번 프레임 작살 경로들 (쏜 차례)
        public bool LateShip => !LateOff && sim.R != null && !sim.R.over && (sim.Ship <= 2 || sim.S.spare == 2);

        /// <summary>이 자리로 탄이 아직 가는 중이면 닿는 시각 (가장 가까운 자리 · 같으면 이른 것) · 없으면 -1</summary>
        float ZoneAt(double x, double y)
        {
            float best = -1, boomAt = -1; double bd = double.MaxValue;
            for (int i = 0; i < lateZones.Count; i++)
            {
                var z = lateZones[i]; if (z.at <= t) continue;
                double dx = x - z.x, dy = y - z.y, dd = dx * dx + dy * dy; if (dd > z.r * z.r) continue;
                if (z.boom) { if (boomAt < 0 || z.at < boomAt) boomAt = z.at; continue; }   // 휩쓸린 것은 폭발 그림과 같이 (뒤 작살 자리가 더 가까워도 · GPT)
                if (dd < bd - 1e-6 || dd <= bd + 1e-6 && z.at < best) { bd = dd; best = z.at; }
            }
            return boomAt >= 0 ? boomAt : best;
        }

        void LateClear(bool play)
        {
            if (play) for (int i = 0; i < lateEvs.Count; i++) PlayEv(lateEvs[i].e);
            lateEvs.Clear(); lateZones.Clear(); lateHit.Clear(); gateDieAt = -1;
            for (int i = 0; i < lateGhosts.Count; i++) { lateGhosts[i].sr.enabled = false; ghostPool.Push(lateGhosts[i].sr); }
            lateGhosts.Clear();
        }

        /// <summary>사건을 받기 전에 — 닿은 것 풀기 · 이번 프레임에 쏜 주포의 닿을 자리 적기</summary>
        void LateBegin()
        {
            if (sim.R != lateRun) { lateRun = sim.R; LateClear(false); }
            else if ((sim.R == null || sim.R.over) && (lateEvs.Count > 0 || lateGhosts.Count > 0)) LateClear(true);   // 판이 끝나면 남은 것은 바로
            for (int i = lateGhosts.Count - 1; i >= 0; i--) if (lateGhosts[i].at <= t) { lateGhosts[i].sr.enabled = false; ghostPool.Push(lateGhosts[i].sr); lateGhosts.RemoveAt(i); }
            if (lateEvs.Count > 0)
            {   // 받은 차례대로
                int keep = 0;
                for (int i = 0; i < lateEvs.Count; i++) { var h = lateEvs[i]; if (h.at <= t) PlayEv(h.e); else lateEvs[keep++] = h; }
                lateEvs.RemoveRange(keep, lateEvs.Count - keep);
            }
            for (int i = lateZones.Count - 1; i >= 0; i--) if (lateZones[i].at <= t) lateZones.RemoveAt(i);
            harpFrame.Clear(); harpUse = 0; int hm = 0;
            foreach (var e in sim.Events) if (e.kind == SwEv.Strike && (e.ship > 0 ? e.ship : sim.Ship) == 2) hm++;
            for (int j = System.Math.Max(0, sim.HarpoonLog.Count - hm); j < sim.HarpoonLog.Count; j++) harpFrame.Add(sim.HarpoonLog[j]);   // 이번 프레임에 쏜 작살들 (로그 끝 hm 개)
            if (!LateShip) return;
            int hk = 0;
            float now = t - Time.deltaTime;                                      // 효과 조각은 만든 프레임에도 나이를 먹는다 — 한 프레임 당겨 맞춘다
            foreach (var e in sim.Events)
            {
                if (e.kind != SwEv.Strike || e.k != 1) continue;                  // 맞힌 발만
                int sh = e.ship > 0 ? e.ship : sim.Ship;
                if (sh == 0) lateZones.Add(new LateZone { x = e.x, y = e.y, r = e.v + 40, at = now + PulseFly });
                else if (sh == 1) lateZones.Add(new LateZone { x = e.x, y = e.y, r = e.v + 40, at = now + ScatterFly });
                else if (sh == 2)
                {
                    IList<double> path = hk < harpFrame.Count ? harpFrame[hk++] : (IList<double>)sim.HarpoonPath;
                    for (int i = 2; i + 1 < path.Count; i += 2) lateZones.Add(new LateZone { x = path[i], y = path[i + 1], r = 26, at = now + HarpFirst + HarpHop * (i / 2 - 1) });   // 글자는 잔해 위 14~24px 에 뜬다
                }
            }
        }

        /// <summary>탄이 닿기 전 자리의 결과 사건이면 맡아 둔다</summary>
        bool LateHold(SwEvent e)
        {
            if (e.kind == SwEv.Act && gateDieAt > t && lateEvs.Count < 600) { lateEvs.Add(new LateEv { e = e, at = gateDieAt }); return true; }   // 막 카드는 자리가 없다 — 관문 파괴와 같이
            if (lateZones.Count == 0) return false;
            if (e.kind != SwEv.Broke && e.kind != SwEv.Coin && e.kind != SwEv.Pop && e.kind != SwEv.Crit && e.kind != SwEv.Blast && e.kind != SwEv.GateDie) return false;
            if (lateEvs.Count >= 600) return false;
            float at = ZoneAt(e.x, e.y); if (at < 0) return false;
            lateEvs.Add(new LateEv { e = e, at = at });
            if (e.kind == SwEv.GateDie) gateDieAt = Mathf.Max(gateDieAt, at);
            if (e.kind == SwEv.Blast) lateZones.Add(new LateZone { x = e.x, y = e.y, r = e.v + 30, at = at, boom = true });   // 휩쓸린 것도 폭발 그림과 같이
            if (e.kind == SwEv.Broke && e.v >= 1) GhostOf((int)e.v - 1, at);
            return true;
        }

        /// <summary>부서진 잔해 그림을 닿을 때까지 남긴다 (지난 프레임 그림을 그대로 베낌)</summary>
        void GhostOf(int id, float at)
        {
            if (lateGhosts.Count >= 64 || !viewOf.TryGetValue(id, out int vi) || vi >= views.Count) return;
            var v = views[vi]; if (v == null || v.sprite == null) return;
            var g = ghostPool.Count > 0 ? ghostPool.Pop() : Make(v.sprite, Vector3.zero, 0.2f, Color.white, 10);
            g.sprite = v.sprite; g.transform.position = v.transform.position; g.transform.localScale = v.transform.localScale; g.transform.rotation = v.transform.rotation;
            g.color = v.color; g.sortingOrder = v.sortingOrder; g.enabled = true;
            lateGhosts.Add(new LateGhost { sr = g, at = at });
        }

        /// <summary>HUD 용 — 탄이 닿기까지 (관문 HP 바를 그만큼 늦게 줄인다 · 0 이면 즉시)</summary>
        public float LateDelay { get { if (!LateShip) return 0; int s = sim.Ship <= 2 ? sim.Ship : 2; return s == 0 ? PulseFly : s == 1 ? ScatterFly : HarpFirst; } }
        /// <summary>관문 파괴 연출이 아직 미뤄져 있나 (막타 때 바가 먼저 사라지지 않게)</summary>
        public bool LateGateDie { get { for (int i = 0; i < lateEvs.Count; i++) if (lateEvs[i].e.kind == SwEv.GateDie) return true; return false; } }

        /// <summary>맞은 번쩍 — 탄이 아직 가는 중이면 0, 닿으면 그때부터 0.12초</summary>
        double LateHit(Junk d)
        {
            if (lateHit.Count > 0 && lateHit.TryGetValue(d.id, out float ha))
            {
                float el = t - ha;
                if (el < 0) return 0;
                if (el < 0.12f) return 0.12 - el;
                lateHit.Remove(d.id);
                return d.hit;
            }
            if (d.hit <= 0 || lateZones.Count == 0) return d.hit;
            float at = ZoneAt(d.x, d.y); if (at < 0) return d.hit;
            lateHit[d.id] = at; return 0;
        }
    }
}
