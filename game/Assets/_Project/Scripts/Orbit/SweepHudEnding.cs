using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🎬 12-04 엔딩 — 「퇴사」 대신 시안 TVPSFJcBefNEwc4pcPWoEs 추천안(A 출연진 크레딧 + C 마지막 캡슐) · 시간 임시값
    //    10 최종화 (LIVE → OFF) · 11 출연진 크레딧 (번호별 기록 · 제작 삭제 · #0 고마워) · 12 마지막 캡슐 (불이 꺼지고 #0 만) → 3 결과
    public partial class SweepHud
    {
        float endAt;
        void EndGo(int st) { endStage = st; endAt = Time.unscaledTime; }
        bool EndSkip() { var e = Event.current; if (e.type == EventType.MouseDown || e.type == EventType.KeyDown && (e.keyCode == KeyCode.Space || e.keyCode == KeyCode.Return || e.keyCode == KeyCode.Escape)) { e.Use(); return true; } return false; }

        void EndFinale(float t)
        {
            var M = sim.M;
            CastFill(new Color(0.02f, 0.027f, 0.047f, 0.94f));
            bool off = t > 3.2f;
            var tag = new Rect(24, 20, 74, 22);
            CastBox(new Rect(tag.x + 8, tag.y + 8, 6, 6), off ? new Color(0.4f, 0.42f, 0.48f) : SweepGame.Red);
            Lbl(new Rect(tag.x + 18, tag.y, 80, 22), off ? "<size=12><color=#6b7385><b>OFF</b></color></size>" : "<size=12><color=#ff5a4d><b>LIVE</b></color></size>", label);
            float a = Mathf.Clamp01(t / 0.6f) * (off ? Mathf.Clamp01((4.4f - t) / 0.6f) : 1);
            GUI.color = new Color(1, 1, 1, a);
            Lbl(new Rect(0, 210, vw, 24), "<size=16><color=#8a90a0>EP." + M.clone + "</color></size>", center);
            Lbl(new Rect(0, 236, vw, 70), "<size=54><b><color=#f2c14e>" + Loc.T("최종화") + "</color></b></size>", center);
            Lbl(new Rect(0, 310, vw, 24), "<size=14><color=#8a90a0>" + Loc.T("마지막 관문 붕괴") + "</color></size>", center);
            GUI.color = Color.white;
            if (t > 1.6f && t < 4.4f) Subtitle(Loc.T("윤 대리"), Loc.T("첫 방송부터 함께해 주신 여러분, 여기서 방송을 마칩니다."));
            if (t > 4.6f || t > 0.8f && EndSkip()) EndGo(11);
        }

        void EndCredits(float t)
        {
            var M = sim.M;
            CastFill(new Color(0.01f, 0.012f, 0.02f));
            int n = M.history.Count;
            float lh = 34, top = RefH * .62f - Mathf.Max(0, t - .8f) * 30, cx = vw / 2;
            float y = top;
            var c = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontSize = 16 };
            void Row(string s, float h = 34) { if (y > -40 && y < RefH + 40) Lbl(new Rect(24, y, vw - 48, h), Fit(s, 16, vw - 60, c, 11), c); y += h; }
            Row("<size=22><color=#f2c14e>" + Loc.T("출연") + "</color></size>", 48);
            for (int i = 0; i < n; i++)
            {
                var h = M.history[i]; if (h.won) continue;
                string pl = SweepSim.Orbits[SweepSim.OrbitOrder[Mathf.Clamp(h.reached, 0, SweepSim.OrbitOrder.Length - 1)]].name;
                Row(Loc.T("청소부 #") + h.company + "  <color=#8a90a0>· " + pl + Loc.T("에서 송출 중단") + "</color>", lh);
            }
            Row("<color=#f2c14e>" + Loc.T("청소부 #") + M.clone + "  · " + Loc.T("완주") + "</color>", lh);
            y += 24;
            Row(Loc.T("함께 본 시청자들"), 40);
            Row(Loc.T("궤도덕후 · 토성까지 · 야간근무"), 34);
            y += 36;
            Row("<size=22><color=#f2c14e>" + Loc.T("제작") + "</color></size>", 48);
            float prodY = y;
            bool cut = prodY < RefH * 0.55f;   // 화면 가운데쯤 오면 지워진다
            Row(cut ? "<color=#4e5566>" + Loc.T("관리자에 의해 삭제된 메시지입니다") + "</color>" : Loc.T("케슬러 방송"), lh);
            y += 40;
            if (cut) Row("<color=#ff5a4d>#0</color>  <color=#d9d2c4>" + Loc.T("고마워") + "</color>", lh);
            Lbl(new Rect(vw - 160, RefH - 34, 140, 20), "<size=11><color=#4e5566>" + Loc.T("누르면 넘기기") + "</color></size>", label);
            if (y < RefH * 0.35f || t > 1 && EndSkip()) EndGo(12);
        }

        void EndPods(float t)
        {
            var M = sim.M;
            CloneLab();
            int pods = 5; float pw = 110, ph = 220, gap = 160, y0 = 150;
            for (int i = 0; i < pods; i++)
            {
                float x = vw / 2 - (pods - 1) * gap / 2 + i * gap - pw / 2;
                bool last = i == pods - 1, off = !last && t > 1.0f + i * 0.55f;
                var gl = ClonePod(new Rect(x, y0, pw, ph));
                if (last) CastBox(gl, new Color(0.95f, 0.76f, 0.31f, 0.18f));
                else if (!off) { var bq = BodyIn(gl); CloneBodyArt(bq, 1, new Color(0.3f, 0.38f, 0.42f), false); PodFront(gl, 0.85f, false, i); }
                Lbl(new Rect(x - 40, y0 + ph + 8, pw + 80, 22), last ? "<color=#f2c14e>#0</color>" : off ? "<color=#3a4458>—</color>" : "<color=#4a5468>#" + (M.clone + 1 + i) + "</color>", center);
            }
            if (t > 4.2f)
            {
                float a = Mathf.Clamp01((t - 4.2f) / 0.8f);
                GUI.color = new Color(1, 1, 1, a);
                Lbl(new Rect(0, 470, vw, 40), "<size=24>" + Loc.T("이제 멈춰도 돼") + "</size>", center);
                Lbl(new Rect(0, 506, vw, 22), "<size=13><color=#8a90a0>#0 · #" + M.clone + "</color></size>", center);
                GUI.color = Color.white;
            }
            if (t > 8f || t > 1 && EndSkip()) EndGo(3);
        }

        /// <summary>엔딩 새 장면 — 처리했으면 true</summary>
        bool EndingNew()
        {
            if (endStage == 0) { EndGo(10); }
            float t = Time.unscaledTime - endAt;
            if (endStage == 10) { EndFinale(t); return true; }
            if (endStage == 11) { EndCredits(t); return true; }
            if (endStage == 12) { EndPods(t); return true; }
            return false;
        }
    }
}
