using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 📻 케슬러 금융 「윤 대리」 무전 — 청구서를 갚거나 · 밀리거나 · 파산하면 조종실에서 한 줄 (09-24 사장님 13번 「이야기」)
    // 말투가 이야기다: 처음엔 반말로 떠보다가, 갚을수록 존댓말 — 완납하면 「그동안 고생하셨습니다」
    public partial class SweepHud
    {
        static readonly string[] RadioLines =
        {
            Loc.T("케슬러 금융 윤 대리야. 청소선 할부 시작이다. 첫 청구서는 연료비."),
            Loc.T("어, 갚았네? …다음 것도 부탁해."),
            Loc.T("첫 할부금 확인. 생각보다 성실하네."),
            Loc.T("궤도 사용료 들어왔고. 이름 외웠어, 궤도 청소부."),
            Loc.T("정비비까지. 솔직히 여기까지 올 줄은 몰랐어."),
            Loc.T("광구 임차료 들어왔어. 케레스 땅도 우리 그룹 거였거든."),   // 11-14 새 청구서 셋
            Loc.T("보험 처리했어요. …아, 존댓말이 나오네."),
            Loc.T("빙하 시추 환경부담금 확인했습니다. 얼음 깨는 데도 돈이 드네요."),
            Loc.T("두 번째 할부금 확인했습니다. 청소선이 조금씩 대표님 것이 되어 가네요."),
            Loc.T("운송 면허료 확인했습니다. 타이탄 메탄은 한 통도 공짜가 없어요."),
            Loc.T("법인세 납부 확인. 어엿한 회사시네요."),
            Loc.T("세 번째 할부금 확인입니다. 위에서 대표님 얘기가 자주 나와요."),
            Loc.T("외행성 면허세 확인했습니다. 목성 너머라니… 조심하세요."),
            Loc.T("네 번째 할부금 확인했습니다. 완납이 얼마 안 남았네요."),
            Loc.T("심우주 보험까지 처리했습니다. 마지막 한 장 남았어요."),
            Loc.T("…완납 확인했습니다. 그동안 고생하셨습니다, 대표님."),
        };
        static Texture2D radioTex;
        string radioLine; float radioT; bool radioPending;

        public void Radio(string line) { radioLine = line; radioPending = true; }
        public void RadioPaid(int paid)
        {   // 💬 청구서를 갚으면 한 줄 무전 대신 대화 장면 — 조종실로 돌아오면 뜬다 (SweepHudDialogue.cs)
            string sid = paid >= SweepSim.Bills.Length ? "b15" : "ship" + paid;   // 🧾 11-19 할부 6장 — n차 장면 ship1~5 · 완납은 옛 b15 그대로
            if (paid > 0 && Scenes.ContainsKey(sid)) { if (dlgPend != null && !dlgQueue.Contains(dlgPend)) dlgQueue.Add(dlgPend); dlgPend = sid; dlgPendT = 1.2f; if (flow == 2) dlgWindow = true; return; }   // 조종실에서 갚았으면 바로 · 10-31 앞 대사가 안 끝났으면 줄 세운다 (덮어써 사라졌다)
            Radio(RadioLines[Mathf.Clamp(paid, 0, RadioLines.Length - 1)]);
        }
        public void RadioOverdue(int bill) => Radio(bill < 2 ? Loc.T("기한 지났다? 할부부터 확인해. 더 출동하려면 납부해야 해.") : Loc.T("기한이 지났습니다. 창구는 열려 있어요, 대표님."));
        public void RadioBankrupt() { radioPending = false; radioT = 0; radioLine = null; }   // 10-21 새 회사 첫 대사(「또 왔네…」)와 같은 순간 · 같은 사람이라 두 번 말하고, 격납고 · 계약서를 덮었다 — 무전은 뺌 (미니멀) · 10-31 지난 회사의 연체 독촉이 다음 회사에서 나오던 것도 비운다
        /// <summary>에디터 시험용 — 무전 k 번째 줄을 다 찍힌 채로 (0~12 청구서 · 13 · 14 연체 · 15 파산)</summary>
        public void TestRadio(int k, float hold = 0.6f)
        {
            if (k < RadioLines.Length) Radio(RadioLines[k]); else if (k <= RadioLines.Length + 1) RadioOverdue(k == RadioLines.Length ? 1 : 9); else RadioBankrupt();
            radioPending = false; radioT = hold;
        }
        public int TestRadioCount => RadioLines.Length + 3;

        // 🎓 11-05 사장님 「출발에서 튜토리얼 빼자」 — 첫 출동 연습(쭉 누르기 · 연타 · 시간 멈춤 무전)은 11-09 사장님 「꺼 둔 기능 코드 덜어내기」로 코드째 뺐다 (되살리려면 git c9ca3eb SweepHudRadio.cs)
        void RadioBox()
        {
            if (!sim.M.flags.Contains("g:yoon0") && sim.S.bill == 0 && flow == 2 && sim.R.over && !lobby) { sim.M.flags.Add("g:yoon0"); DlgStart("pro", true); }   // 첫 인사 — 대화 장면으로
            if (radioPending && flow == 2 && sim.R.over && !lobby && !sim.M.careerOpen && radioT <= 0 && !WindowUp) { radioPending = false; radioT = 7f; OrbitSfx.Play("tick", 0.6f, 0.02f, 0f); }
            if (radioT <= 0 || radioLine == null) return;
            if (flow != 2) { radioT = 0; return; }
            if (sim.M.careerOpen || WindowUp) return;   // 10-21 파산 무전이 격납고 「영구 강화」 탭 · 배 이름을 덮었다 — 격납고를 닫고 새 조종실에서
            radioT -= UiDt;
            float age = 7f - radioT, a = Mathf.Clamp01(age / 0.25f) * Mathf.Clamp01(radioT / 0.5f);
            if (radioTex == null) radioTex = Resources.Load<Texture2D>("news/yoon");
            var r = new Rect(ox + 176, sim.S.front1 >= 0 && frontOpen ? 228 : 80, 416, 84);   // 10-12 왼쪽 기록 판(~ox+170)과 「MY STOCK」 판(ox+598~) 사이 — 460 폭이면 주식 판을 반쯤 덮었다            // 1면 고르기 창이 떠 있으면 그 아래                                   // 창 위쪽 가운데 — 홀로그램 · 파산 단추를 안 가린다
            GUI.color = new Color(0.04f, 0.06f, 0.08f, 0.94f * a); GUI.DrawTexture(r, white);
            Frame(r, new Color(0.95f, 0.76f, 0.31f, 0.7f * a), 1);
            var face = new Rect(r.x + 4, r.y + 4, 76, 76);
            GUI.color = new Color(0.1f, 0.14f, 0.2f, a); GUI.DrawTexture(face, white);
            if (radioTex != null) { GUI.color = new Color(1, 1, 1, a); GUI.DrawTexture(new Rect(face.x + 2, face.y + 2, 72, 72), radioTex); }
            // 무전 줄무늬
            GUI.color = new Color(0.44f, 0.81f, 0.59f, 0.06f * a); for (float yy = face.y; yy < face.yMax; yy += 3) GUI.DrawTexture(new Rect(face.x, yy, face.width, 1), white);
            GUI.color = new Color(1, 1, 1, a);
            Lbl(new Rect(r.x + 90, r.y + 6, r.width - 100, 18), Loc.T("<size=11><color=#ffdf95><b>케슬러 금융 · 윤 대리</b></color>  <color=#5fa37d>● 무전</color></size>"), label);
            string wl = KWrap(radioLine, 13, r.width - 100, small);                         // 10-12 폭을 줄이자 「대표/님」처럼 낱말 가운데서 끊겼다
            int n = Mathf.Clamp(Mathf.FloorToInt(age * 28), 0, wl.Length);                   // 타자 치듯
            if (Event.current.type == EventType.Repaint && n < wl.Length && !char.IsWhiteSpace(wl[n])) TalkBlip("yoon", 0.1f);
            Lbl(new Rect(r.x + 90, r.y + 26, r.width - 100, 54), "<size=13><color=#e8edf3>" + wl.Substring(0, n) + "</color></size>", small);
            GUI.color = Color.white;
        }
    }
}
