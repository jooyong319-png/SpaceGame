using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        static readonly string[] RadioLines = { Loc.T("출동 준비 완료"), Loc.T("관문까지 출동"), Loc.T("새 기록") };
        static Texture2D radioTex;
        string radioLine, radioWrapSrc, radioWrap; float radioT; bool radioPending;

        public void Radio(string line) { radioLine = line; radioPending = true; }
        /// <summary>에디터 시험용 — 무전 k 번째 줄을 다 찍힌 채로 (0~12 청구서 · 13 · 14 연체 · 15 파산)</summary>
        public void TestRadio(int k, float hold = 0.6f)
        {
            Radio(RadioLines[Mathf.Clamp(k, 0, RadioLines.Length - 1)]);
            radioPending = false; radioT = hold;
        }
        public int TestRadioCount => RadioLines.Length;

        SweepSim radioSession;
        void SyncRadioSession()
        {
            if (radioSession == sim) return;
            if (radioSession != null)
            {
                radioPending = false;
                radioT = 0;
                radioLine = null;
            }
            radioSession = sim;
        }

        static float lastRadioBlip = -9;
        static void RadioBlip()
        {
            float now = Time.unscaledTime;
            if (now - lastRadioBlip < .1f) return;
            lastRadioBlip = now;
            OrbitSfx.PlayPitch("talk", .32f, Random.Range(.97f, 1.03f));
        }

        void RadioBox()
        {
            if (radioPending && flow == 2 && sim.R.over && !lobby && radioT <= 0) { radioPending = false; radioT = 7f; OrbitSfx.Play("tick", 0.6f, 0.02f, 0f); }
            if (radioT <= 0 || radioLine == null) return;
            if (flow != 2) { radioT = 0; return; }
            radioT -= UiDt;
            float age = 7f - radioT, a = Mathf.Clamp01(age / 0.25f) * Mathf.Clamp01(radioT / 0.5f);
            if (radioTex == null) radioTex = Resources.Load<Texture2D>("news/yoon");
            var r = new Rect(ox + 250, 80, 460, 84);   // 창 위쪽 가운데 — 홀로그램 · 파산 단추를 안 가린다
            GUI.color = new Color(0.04f, 0.06f, 0.08f, 0.94f * a); GUI.DrawTexture(r, white);
            Frame(r, new Color(0.95f, 0.76f, 0.31f, 0.7f * a), 1);
            var face = new Rect(r.x + 4, r.y + 4, 76, 76);
            GUI.color = new Color(0.1f, 0.14f, 0.2f, a); GUI.DrawTexture(face, white);
            if (radioTex != null) { GUI.color = new Color(1, 1, 1, a); GUI.DrawTexture(new Rect(face.x + 2, face.y + 2, 72, 72), radioTex); }
            // 무전 줄무늬
            GUI.color = new Color(0.44f, 0.81f, 0.59f, 0.06f * a); for (float yy = face.y; yy < face.yMax; yy += 3) GUI.DrawTexture(new Rect(face.x, yy, face.width, 1), white);
            GUI.color = new Color(1, 1, 1, a);
            Lbl(new Rect(r.x + 90, r.y + 6, 360, 18), Loc.T("<size=11><color=#ffdf95><b>인사팀 · 윤 대리</b></color>  <color=#5fa37d>● 무전</color></size>"), label);
            if (radioWrapSrc != radioLine) { radioWrapSrc = radioLine; radioWrap = KWrap(radioLine, 13, 360); }   // 낱말 단위 줄바꿈 — 「대표/님」처럼 낱말 가운데서 끊기지 않게 (줄이 바뀔 때만 다시 잰다)
            string wl = radioWrap;
            int n = Mathf.Clamp(Mathf.FloorToInt(age * 28), 0, wl.Length);                   // 타자 치듯
            if (Event.current.type == EventType.Repaint && n < wl.Length && !char.IsWhiteSpace(wl[n])) RadioBlip();   // 💬 글자 찍히는 소리
            Lbl(new Rect(r.x + 90, r.y + 26, 360, 54), "<size=13><color=#e8edf3>" + wl.Substring(0, n) + "</color></size>", small);
            GUI.color = Color.white;
        }
    }
}
