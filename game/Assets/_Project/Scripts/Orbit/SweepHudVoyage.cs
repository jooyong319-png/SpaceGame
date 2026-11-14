using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🚀 11-13 항해 HUD — 위 왼쪽 항로 띠 (지구 → 최전선 점) · 도착 이름 띠 · 항해 중 가장자리 어둠 (움직임 줄이기면 짧은 가림막)
    //    세계 쪽 연출은 SweepGameVoyage.cs · 관문 HP 바(위 가운데) · 이번 판(오른쪽 아래)과 안 겹치게 왼쪽 위 끝에만
    public partial class SweepHud
    {
        bool RouteOn => sim.R != null && !sim.R.over && !sim.Trial && !sim.M.endless;

        void Voyage()
        {
            if (sim.M.endless && sim.R != null && !sim.R.over && !sim.Trial) { EndSectorArrive(); ArriveDraw(); return; }   // 🌌 11-14 무한 궤도 — 구역 도착 띠만
            if (!RouteOn) return;
            LegVeil();
            RouteStrip();
            ArriveDraw();
        }

        /// <summary>항해 중 — 가장자리가 점점 어두워진다 · 움직임 줄이기면 화면 전체를 짧게 덮었다 걷는다</summary>
        void LegVeil()
        {
            if (!game.LegOn) return;
            float k = game.LegK;
            if (reduceMotion) { GUI.color = new Color(0.01f, 0.02f, 0.04f, 0.6f * Mathf.Sin(Mathf.PI * k)); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); }
            else { GUI.color = new Color(0.02f, 0.04f, 0.09f, 0.55f * k); GUI.DrawTexture(new Rect(0, 0, vw, RefH), texVignette); }
            GUI.color = Color.white;
        }

        /// <summary>🧭 항로 띠 — 지구부터 최전선까지 점 (지나온 곳 금빛 · 아직 = 빈 고리 · 그 너머 하나는 아주 옅게) · 지금 행성은 큰 금점 + 이름 · 항해 중엔 빛점이 다음 점으로 건너간다</summary>
        void RouteStrip()
        {
            var R = sim.R; int total = SweepSim.OrbitOrder.Length, cur = sim.Rank;
            int last = Mathf.Min(total - 1, Mathf.Max(sim.Frontier, Mathf.Max(R.reachRank, cur)));
            bool leg = R.legNext >= 0, ghost = last + 1 < total; if (leg) last = Mathf.Max(last, Mathf.Min(total - 1, cur + 1));
            int nDots = last + 1 + (ghost ? 1 : 0);
            const float Gap = 14; float x0 = 22, cy = R.clean ? 56 : 22;   // 청산 출동은 위 줄에 청소율이 있다 — 한 줄 아래
            int shownRank = leg ? cur + 1 : cur;
            string nm = SweepSim.Orbits[leg ? R.legNext : sim.S.orbit].name;
            string lab = Fit("<color=#" + (leg ? "9fdcff" : "ffdf95") + ">" + "<b>" + nm + "</b></color>  <size=11><color=#aab4c4>" + (shownRank + 1) + "/" + total + "</color></size>", 14, 150, label, 9);   // 11-14 모서리 어둠에 묻혀 안 읽혔다 — 굵게 · 밝게
            float dotsW = (nDots - 1) * Gap, lw = label.CalcSize(new GUIContent(lab)).x;
            GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.8f); GUI.DrawTexture(new Rect(10, cy - 12, dotsW + 26 + lw + 8, 24), white);
            for (int i = 0; i + 1 < nDots; i++)
            {   // 잇는 선
                bool done = i < cur, toGhost = ghost && i + 1 == nDots - 1;
                GUI.color = done ? new Color(1f, 0.82f, 0.45f, 0.55f) : new Color(0.55f, 0.6f, 0.7f, toGhost ? 0.12f : 0.3f);
                GUI.DrawTexture(new Rect(x0 + i * Gap + 4, cy - 0.5f, Gap - 8, 1), white);
            }
            for (int i = 0; i < nDots; i++)
            {
                if (i == cur) continue;
                float x = x0 + i * Gap; bool isGhost = ghost && i == nDots - 1;
                if (i < cur) { GUI.color = new Color(1f, 0.82f, 0.45f, 0.85f); GUI.DrawTexture(new Rect(x - 2.5f, cy - 2.5f, 5, 5), texDisc); }
                else { float s = isGhost ? 6 : 7; GUI.color = isGhost ? new Color(0.55f, 0.6f, 0.7f, 0.25f) : new Color(0.62f, 0.68f, 0.78f, 0.75f); GUI.DrawTexture(new Rect(x - s / 2, cy - s / 2, s, s), texRing); }
            }
            float cx = x0 + cur * Gap, pul = reduceMotion ? 0.5f : 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
            GUI.color = new Color(1f, 0.82f, 0.45f, 0.16f + 0.12f * pul); GUI.DrawTexture(new Rect(cx - 7.5f, cy - 7.5f, 15, 15), texDisc);
            GUI.color = new Color(1f, 0.87f, 0.58f, leg ? 0.6f : 1f); GUI.DrawTexture(new Rect(cx - 4, cy - 4, 8, 8), texDisc);
            if (leg)
            {   // 항해 — 빛점이 다음 점으로
                float k = game.LegK, e = k * k * (3 - 2 * k), tx = cx + Gap * e;
                GUI.color = new Color(0.62f, 0.86f, 1f, 0.7f); GUI.DrawTexture(new Rect(cx + 4, cy - 1, Mathf.Max(0, tx - cx - 4), 2), white);
                GUI.color = new Color(0.62f, 0.86f, 1f, 0.3f); GUI.DrawTexture(new Rect(tx - 6, cy - 6, 12, 12), texDisc);
                GUI.color = new Color(0.85f, 0.95f, 1f, 1f); GUI.DrawTexture(new Rect(tx - 3, cy - 3, 6, 6), texDisc);
            }
            GUI.color = Color.white;
            var lr = new Rect(x0 + dotsW + 12, cy - 10, lw + 6, 20);
            Lbl(lr, lab, label); ProbeIn(new Rect(10, cy - 12, dotsW + 26 + lw + 8, 24), lr, lab, label);
        }

        // 🚀 도착 이름 띠 — 행성 이름 크게 · 아래 「도착 · n/12」 작게 · 위에서 살짝 내려앉고 1.7초 뒤 사라짐 (막 카드 위쪽 · 관문 HP 바 아래)
        string arrName, arrSub; float arrT; int arrRank; SweepRun arrRun, endArrRun;
        /// <summary>🌌 11-14 무한 궤도 — 구역 첫 층의 판이 시작되면 「구역 N · 이름」 띠 (아래 줄은 그 구역 유지비 이름 · 층)</summary>
        void EndSectorArrive()
        {
            if (endArrRun == sim.R) return;
            endArrRun = sim.R; if (!sim.EndSectorFirst || sim.R.t > 1.5) return;
            arrName = sim.EndSectorLabel; arrSub = sim.EndFeeName + " · " + Loc.T("무한 궤도") + " " + sim.M.depth + Loc.T("층"); arrT = ArrLen + 0.8f; arrRun = sim.R;
        }
        const float ArrLen = 1.7f;
        public void ArriveBanner(int orbit) { arrSub = null; arrName = SweepSim.Orbits[orbit].name; arrRank = System.Array.IndexOf(SweepSim.OrbitOrder, orbit); arrT = ArrLen; arrRun = sim.R; }
        void ArriveDraw()
        {
            if (arrT <= 0 || arrName == null) return;
            if (arrRun != sim.R) { arrT = 0; return; }   // 판이 바뀌면 남은 띠는 버린다
            if (Event.current.type == EventType.Repaint) arrT -= Time.unscaledDeltaTime;
            float age = ArrLen - arrT, a = Mathf.Clamp01(age / 0.18f) * Mathf.Clamp01(arrT / 0.45f);
            if (a <= 0) return;
            float cy = 150 - (reduceMotion ? 0 : (1 - Mathf.Clamp01(age / 0.25f)) * 10);
            for (int i = 0; i < 16; i++)
            {   // 뒤 옅은 띠 — 가운데 진하고 양끝 옅게 (출발 제목과 같은 꼴)
                float kk = Mathf.Abs(i - 7.5f) / 7.5f;
                GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.5f * a * (1 - kk * kk));
                GUI.DrawTexture(new Rect(vw / 2 - 300 + i * 37.5f, cy - 32, 38, 64), white);
            }
            string nm = Fit("<color=#ffdf95>" + arrName + "</color>", 30, 480, title, 18);
            float nw = title.CalcSize(new GUIContent(nm)).x;
            for (int s = 0; s < 3; s++)
            {   // 이름 양옆 가는 선 — 바깥으로 갈수록 옅게
                GUI.color = new Color(1f, 0.82f, 0.45f, (0.55f - s * 0.17f) * a);
                GUI.DrawTexture(new Rect(vw / 2 - nw / 2 - 16 - (s + 1) * 30, cy - 9, 30, 1), white);
                GUI.DrawTexture(new Rect(vw / 2 + nw / 2 + 16 + s * 30, cy - 9, 30, 1), white);
            }
            GUI.color = new Color(1, 1, 1, a);
            Lbl(new Rect(0, cy - 30, vw, 42), nm, title);
            string sub = "<size=13><color=#c8d2e0>" + (arrSub ?? Loc.T("도착") + " · " + (arrRank + 1) + "/" + SweepSim.OrbitOrder.Length) + "</color></size>";   // 🌌 11-14 잔해 위에서 흐렸다 → 밝게 · 뒤에 옅은 바탕
            float sw = center.CalcSize(new GUIContent(sub)).x + 28; GUI.color = new Color(0.02f, 0.03f, 0.06f, 0.55f * a); GUI.DrawTexture(new Rect(vw / 2 - sw / 2, cy + 10, sw, 20), white); GUI.color = new Color(1, 1, 1, a);
            Lbl(new Rect(0, cy + 10, vw, 20), sub, center);
            GUI.color = Color.white;
        }
    }
}
