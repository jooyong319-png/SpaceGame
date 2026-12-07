using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 📺 12-04 회차 결산 — 방송 사고 컬러바 다음 · 복제 캡슐 앞 (시안 1amMThDfA5DUs3y7a2dU8e A안 · 사장님 「A로 가자」)
    public partial class SweepHud
    {
        public void TestRecapGo() { if (castPhase == 6) { castPhase = 4; castAt = Time.unscaledTime; castAdvanced = false; } }   // 촬영용 — 「복제 시작」 누르기
        float RecapIn(float t, float delay) => Mathf.Clamp01((t - delay) / 0.35f);

        void RecapBox(Rect r, float a)
        {
            CastBox(r, new Color(0.047f, 0.063f, 0.094f, a));
            Frame(r, new Color(0.165f, 0.19f, 0.26f, a), 1);
        }

        void RecapPanel(float t)
        {
            CastFill(new Color(0.02f, 0.027f, 0.047f));
            for (float y = 0; y < RefH; y += 3) CastBox(new Rect(0, y, vw, 1), new Color(1, 1, 1, 0.015f));   // 주사선
            var m0 = GUI.matrix; GUI.matrix = m0 * Matrix4x4.Translate(new Vector3(0, 46, 0));   // 화면 가운데로
            RecapBody(t);
            GUI.matrix = m0;
        }

        void RecapBody(float t)
        {
            var S = sim.S;
            float x = ox + 90, w = 780;
            // 제목 줄
            float a0 = RecapIn(t, 0);
            GUI.color = new Color(1, 1, 1, a0);
            var tag = new Rect(x, 52, 74, 24); Frame(tag, SweepGame.Red, 1);
            Lbl(tag, "<size=12><color=#ff5a4d>" + Loc.T("방송 종료") + "</color></size>", center);
            Lbl(new Rect(x + 86, 40, 420, 44), "<size=32><b>EP." + castClone + " " + Loc.T("결산") + "</b></size>", label);
            int min = Mathf.RoundToInt((float)((sim.M.playSeconds - S.startedAt) / 60));
            var rs = new GUIStyle(label) { alignment = TextAnchor.LowerRight };
            Lbl(new Rect(x + w - 300, 54, 300, 24), "<size=13><color=#8a90a0>" + Loc.T("청소부 #") + castClone + " · " + Loc.T("방송 ") + min + Loc.T("분") + "</color></size>", rs);
            CastBox(new Rect(x, 90, w, 1), new Color(0.165f, 0.19f, 0.26f, a0));
            GUI.color = Color.white;
            // 도장
            if (t > 0.25f)
            {
                float k = reduceMotion ? 1 : Mathf.Lerp(2.2f, 1, Mathf.Clamp01((t - 0.25f) / 0.25f));
                float sw = 120 * k, sh = 40 * k; var sr = new Rect(x + w - 150 - sw / 2, 120 - sh / 2, sw, sh);
                var old = GUI.matrix; Vector2 pv = old.MultiplyPoint3x4(sr.center); GUIUtility.RotateAroundPivot(-8, pv);
                Frame(sr, SweepGame.Red, Mathf.Max(2, Mathf.RoundToInt(2 * k)));
                var st = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(22 * k), fontStyle = FontStyle.Bold }; st.normal.textColor = SweepGame.Red;
                Lbl(sr, Loc.T("송출 중단"), st); GUI.matrix = old;
            }
            // 한 줄 사연
            int zone = Mathf.Clamp(castZone, 0, SweepSim.OrbitOrder.Length - 1);
            string planet = SweepSim.Orbits[SweepSim.OrbitOrder[zone]].name, gate = SweepSim.GateNames[Mathf.Clamp(castZone, 0, SweepSim.GateNames.Length - 1)];
            float a1 = RecapIn(t, 0.1f); var b1 = new Rect(x, 104 - 8 * (1 - a1), w - 240, 64); RecapBox(b1, a1);
            GUI.color = new Color(1, 1, 1, a1);
            int left = Mathf.RoundToInt((float)(sim.GateLeft * 100));
            Lbl(new Rect(b1.x + 18, b1.y + 10, b1.width - 30, 24), "<color=#f2c14e>" + planet + "</color> · " + gate + Loc.T(" 앞에서 송출이 끊겼다."), label);
            Lbl(new Rect(b1.x + 18, b1.y + 34, b1.width - 30, 22), "<size=13><color=#8a90a0>" + Loc.T("관문 체력 ") + left + Loc.T("% 남음") + "</color></size>", label);
            GUI.color = Color.white;
            // 숫자 (0 부터 차르르)
            float a2 = RecapIn(t, 0.2f); var b2 = new Rect(x, 184 - 8 * (1 - a2), w, 132); RecapBox(b2, a2);
            float c = Mathf.Clamp01((t - 0.35f) / 0.9f); c = c * (2 - c);
            string[] keys = { Loc.T("도달 행성"), Loc.T("부순 관문"), Loc.T("출동"), Loc.T("치운 잔해"), Loc.T("번 돈"), Loc.T("최고 연쇄") };
            string[] vals = { planet, Mathf.RoundToInt(castZone * c).ToString(), Mathf.RoundToInt(S.runs * c).ToString(), KNum.Fmt(System.Math.Round(S.brokeAll * c)), KNum.Fmt(System.Math.Round(S.earnedAll * c)), Mathf.RoundToInt(S.chainAll * c).ToString() };
            GUI.color = new Color(1, 1, 1, a2);
            var vs = new GUIStyle(big) { alignment = TextAnchor.MiddleRight, fontSize = 20 };
            for (int i = 0; i < 6; i++)
            {
                float cw = (w - 36) / 3f, cx = b2.x + 18 + (i % 3) * cw, cy = b2.y + 16 + (i / 3) * 56;
                Lbl(new Rect(cx, cy, cw - 24, 30), "<size=14><color=#8a90a0>" + keys[i] + "</color></size>", label);
                Lbl(new Rect(cx, cy, cw - 24, 30), vals[i], vs);
                for (float dx = 0; dx < cw - 24; dx += 6) CastBox(new Rect(cx + dx, cy + 36, 3, 1), new Color(0.12f, 0.15f, 0.2f, a2));   // 점선
            }
            GUI.color = Color.white;
            // 다음 번호에 남는 것
            float a3 = RecapIn(t, 0.3f); var b3 = new Rect(x, 330 - 8 * (1 - a3), w, 52); RecapBox(b3, a3);
            GUI.color = new Color(1, 1, 1, a3);
            Lbl(new Rect(b3.x + 18, b3.y + 14, 200, 24), Fit("<color=#f2c14e><b>" + Loc.T("다음 번호에 남는 것") + "</b></color>", label.fontSize, 198, label, 11), label);
            int best = Mathf.Max(sim.M.bestZone, castZone);
            string bp = SweepSim.Orbits[SweepSim.OrbitOrder[Mathf.Clamp(best, 0, SweepSim.OrbitOrder.Length - 1)]].name;
            float tx = b3.x + 218;
            if (best > 0)
            {
                string s1 = Loc.T("기록 이식 · 수익 +30%");
                float w1 = label.CalcSize(new GUIContent(s1)).x; Lbl(new Rect(tx, b3.y + 14, w1 + 4, 24), s1, label);
                float fx = tx + w1 + 6, fy = b3.y + 20; CastBox(new Rect(fx, fy, 1, 12), CastGold); CastBox(new Rect(fx + 1, fy, 7, 5), CastGold);   // 깃발
                Lbl(new Rect(fx + 11, b3.y + 14, 300, 24), bp + Loc.T("까지") + "  <color=#8a90a0>· " + Loc.T("원본 영상 +1") + "</color>", label);
            }
            else Lbl(new Rect(tx, b3.y + 14, 520, 24), Loc.T("기록 이식 · 지구") + "  <color=#8a90a0>· " + Loc.T("원본 영상 +1") + "</color>", label);
            GUI.color = Color.white;
            // 단추
            float a4 = RecapIn(t, 0.4f);
            var reset = new Rect(x, 392, w, 56); RecapBox(reset, a3);
            Lbl(new Rect(reset.x + 18, reset.y + 7, 190, 24), UiText("<color=#ffb39c>처음부터 다시</color>", "<color=#ffb39c>Starts over</color>"), label);
            Lbl(new Rect(reset.x + 218, reset.y + 6, w - 236, 44), UiText("보유 돈 · 스킬 · 부품 · 행성 진행 초기화\n지구에서 새 주포를 골라 다시 출동", "Cash, skills, parts and planet progress reset\nChoose a new weapon and restart from Earth"), new GUIStyle(label) { fontSize = 13, wordWrap = true });
            if (a4 < 1) return;
            var lobbyR = new Rect(x, 464, 300, 46); var goR = new Rect(x + 316, 464, w - 316, 46);
            if (Bt(lobbyR, Loc.T("로비로"), new GUIStyle(btnOff) { alignment = TextAnchor.MiddleCenter })) { game.Save(); castPhase = -1; lobby = true; lobbyT = 0; return; }
            Frame(goR, CastGold, 1);
            bool go = Bt(goR, "<color=#f2c14e>#" + (castClone + 1) + " " + Loc.T("복제 시작") + "</color>", bigBtn);
            var e = Event.current; if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Space || e.keyCode == KeyCode.Return)) { go = true; e.Use(); }
            if (go) { castPhase = 4; castAt = Time.unscaledTime; castAdvanced = false; OrbitSfx.Play("tick", 0.7f); }
        }
    }
}
