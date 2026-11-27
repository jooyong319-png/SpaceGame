using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 💬 대화창 — 누르면 다음 대사 (09-26 사장님 「일반 게임 대화처럼 · 스토리 풀자 · 가게도 알려주고」)
    // 시안 https://claude.ai/artifact/2x4Megbd3ccyXoJjXrgzZ8 — 초상화 + 이름표 + 한 글자씩. 출동 중엔 안 뜬다 (출동 중 말은 무전 그대로)
    // 이야기: 케슬러 그룹이 싸구려 위성을 쏘아 쓰레기를 만들고, 치우는 청소선에 돈도 빌려준다 → 완납 때 내부 문서 → 엔딩 호외
    public partial class SweepHud
    {
        class DlgWho { public string name, sub, hex; public string[] path; public Texture2D[] tex; }
        static readonly Dictionary<string, DlgWho> Who = new Dictionary<string, DlgWho>
        {
            { "yoon", new DlgWho { name = Loc.T("윤 대리"), sub = Loc.T("케슬러 금융"), hex = "#ffdf95", path = new[] { "news/yoon" } } },
            { "go",   new DlgWho { name = Loc.T("고 영감"), sub = Loc.T("고물상 · 부품 가게"), hex = "#ffb36b", path = new[] { "news/go" } } },
            { "anc",  new DlgWho { name = Loc.T("서 기자"), sub = Loc.T("궤도일보"), hex = "#ff8a7a", path = new[] { "news/anchor_b0", "news/anchor_b1" } } },
        };

        // 「누구|대사」 — *별표 사이*는 말하는 사람 색으로
        static Dictionary<string, string[]> scenes; static bool scenesEn;   // 🌐 만든 때의 언어 — 바뀌면 다시 만든다 (09-28 사장님 「대사 안 바뀌는데?」)
        static Dictionary<string, string[]> Scenes
        {
            get
            {
                if (scenes != null && scenesEn == Loc.En) return scenes;
                scenesEn = Loc.En;
                string Y(int k) => "yoon|" + RadioLines[k];
                scenes = new Dictionary<string, string[]>
                {
                    { "pro", new[] {
                        Loc.T("yoon|케슬러 금융 윤 대리야. 이 청소선, 할부로 산 거 알지?"),
                        Loc.T("yoon|지구 궤도가 쓰레기로 꽉 찼어. 위성 하나가 부서지면 그 파편이 또 다른 걸 부수고… 업계에선 그걸 *케슬러 현상*이라고 불러."),
                        Loc.T("yoon|…이름이 우리 회사랑 같은 건 우연이야. 아마도."),
                        Loc.T("yoon|청구서는 *열두 장*. 다 갚으면 이 배는 네 거다."),
                        Loc.T("yoon|가운데 노란 단추가 *출동*. 쏘는 법은 나가면 무전으로 알려 줄게. 잔해를 부수면 돈이 되고."),
                        Loc.T("yoon|첫 청구서는 연료비. 다섯 판 안에. …기대는 안 할게.") } },
                    { "shop", new[] {
                        Loc.T("go|어서 와. 고물상 고 영감이다. 궤도에서 주운 것 중에 쓸 만한 건 다 여기 있지."),
                        Loc.T("go|네 배엔 칸이 다섯이야. *사출기 · 레이더 · 부적 · 선체 · 엔진*. 칸마다 하나씩만 끼운다."),
                        Loc.T("go|카드에 손 올려 봐. 어디에 끼우는지 왼쪽 배 그림에서 깜빡일 거다."),
                        Loc.T("go|진열은 *출동 한 번 다녀오면* 바뀐다. 빨간 띠 붙은 건 오늘만 반값이고."),
                        Loc.T("go|「다음 출동 한 번용」은 칸에 안 끼워. 사 두면 *다음 출동 때 저절로* 쓰이고 끝이야. 연료 캔 같은 것."),
                        Loc.T("go|…근데 요즘 주워 오는 것마다 *케슬러 발사* 딱지가 붙어 있어. 새것 같은데 벌써 고물이야. 이상하지?") } },
                    { "news", new[] {
                        Loc.T("anc|궤도일보 서 기자입니다. 아, 대표님이시죠? 저희 신문 늘 봐 주셔서 감사해요."),
                        Loc.T("anc|대표님이 한 일은 전부 기사가 돼요. 조종실 오른쪽 위 모니터를 누르면 지난 기사를 볼 수 있어요."),
                        Loc.T("anc|…사실 제보 하나를 받았는데요. 케슬러 발사 위성이 *수명보다 훨씬 일찍* 부서진대요. 확인되면 꼭 1면에 싣고 싶어요.") } },
                    { "fuel", new[] {
                        Loc.T("yoon|아, 하나 알려 줄게. 이제 청소선은 *쏠 때마다 연료*를 먹어."),
                        Loc.T("yoon|*수동 사격은* 손을 떼면 멈춰. 연료도 덜 닳지. 가만히 있어도 조금씩은 닳지만."),
                        Loc.T("yoon|그러니까 *맞힐 수 있는 잔해*를 골라서 쏴. 같은 연료로 더 많이 부수는 게 실력이야.") } },   // 누르고 있는 동안 쏜다는 줄은 첫 판 무전과 겹쳐 뺌
                    { "ev0", new[] { Loc.T("anc|방금 지나간 건 *연료 보급선*이에요."), Loc.T("anc|연료통을 부수면 연료가 차요. 판이 그만큼 길어지죠.") } },
                    { "ev1", new[] { Loc.T("anc|오른쪽 위 *충돌 사고* 보셨죠? 위성끼리 부딪쳐 파편 서른 개가 한꺼번에 쏟아져요."), Loc.T("anc|흩어지기 전에 뭉친 데를 치면 한 방에 여럿. *연쇄*가 붙어요.") } },
                    { "ev2", new[] { Loc.T("anc|*파편 폭풍*은 큰 화물선이 화면을 가로지르며 고철을 쏟아 내는 거예요."), Loc.T("anc|큰 무기로 *화물선이 지나가는 길을 겨눠 쏴 보세요*. 쏟아지는 잔해를 한꺼번에 맞힐 수 있어요.") } },
                    { "ev3", new[] { Loc.T("anc|*금고 호송대*가 지나갔어요. 금고 위성 여러 대가 줄지어 지나가요."), Loc.T("anc|놓치기 전에 부수면 큰돈이에요. 금고는 값이 여러 배거든요.") } },
                    { "ev4", new[] { Loc.T("anc|방금 건 *대충돌*이에요! 파편 예순 개에 폭탄 달린 위성까지."), Loc.T("anc|폭탄 위성이 터지면 주변이 한꺼번에 날아가요. 연쇄 대박 기회예요.") } },
                    { "gate", new[] {
                        Loc.T("yoon|궤도에 떠 있는 커다란 거 봤어? 저게 *관문*이야. 저게 버티고 있는 동안은 다음 행성 항로가 막혀 있어."),
                        Loc.T("yoon|처음엔 *방어막*이 씌워져 있어. 위에 적힌 청구서를 내면 풀려. 그 전엔 쳐도 안 깎여."),
                        Loc.T("yoon|*직접 겨눠서* 쳐야 깎여. 연쇄나 폭발, 드론으로는 조금밖에 안 들어가."),
                        Loc.T("yoon|대신 *한 판 안에* 부숴야 해. 못 부수면 다음 판엔 체력이 다시 가득 차. 치다 보면 비싼 파편도 떨어지고."),
                        Loc.T("yoon|부수면 다음 행성 항로가 열리고, 열쇠 하나랑 두둑한 보너스. 정비고도 *한 줄에 한 칸씩 더* 찍을 수 있게 돼.") } },
                    { "chain", new[] {
                        Loc.T("yoon|연쇄 봤어? 부서진 조각이 옆 잔해를 또 부수는 거야."),
                        Loc.T("yoon|연쇄가 길수록 값에 *배수*가 붙어. 30 · 80 · 200을 넘을 때 화면이 번쩍이는 게 그거야."),
                        Loc.T("yoon|*옆에 다른 잔해가 있는 걸* 노려. 연쇄가 붙으면 한 방이 수십 방 값을 한다.") } },
                    { "b1", new[] { Y(1),
                        Loc.T("yoon|첫 청구서를 제때 갚는 사람, 생각보다 적어."),
                        Loc.T("yoon|다음은 *할부 1회*. 이제부터가 진짜 빚이야.") } },
                    { "b2", new[] { Y(2),
                        Loc.T("yoon|…요즘 청소선이 부쩍 늘었어. 궤도가 그만큼 더러워졌다는 거지.") } },
                    { "b3", new[] { Y(3),
                        Loc.T("go|어이, 청소부. 오늘 주운 고물 좀 봐라."),
                        Loc.T("go|전부 *케슬러 발사* 딱지야. 만든 지 1년도 안 된 위성이 벌써 고철이라니."),
                        Loc.T("go|…튼튼하게 만들 생각이 없는 거지. 부서져야 또 쏘니까.") } },
                    { "b4", new[] { Y(4),
                        Loc.T("anc|궤도일보 서 기자예요. 대표님, 잠깐 통화 되세요?"),
                        Loc.T("anc|케슬러 발사 위성이 *설계 수명의 절반*도 못 버틴다는 제보가 또 들어왔어요."),
                        Loc.T("anc|증거가 없어서 아직 기사로는 못 써요. 궤도에서 이상한 걸 보시면 꼭 알려 주세요.") } },
                    { "b5", new[] { Y(5),
                        Loc.T("yoon|다섯 장째 갚는 분한테 반말하기가 좀 그러네요."),
                        Loc.T("yoon|앞으로는 *대표님*이라고 부를게요.") } },
                    { "b6", new[] { Y(6),
                        Loc.T("yoon|그리고 대표님. 이건 제 혼잣말인데요."),
                        Loc.T("yoon|이번 분기에 케슬러 발사가 위성을 *두 배로* 쏜대요. 싸구려 부품으로."),
                        Loc.T("yoon|쓰레기가 늘면 청소선이 더 필요하고, 청소선이 늘면 대출도 늘죠. …저희 그룹은 *양쪽에서* 다 벌어요."),
                        Loc.T("yoon|못 들은 걸로 해 주세요. 저는 창구 직원일 뿐이니까.") } },
                    { "b7", new[] { Y(7),
                        Loc.T("yoon|대표님, 케슬러 금융 소문 들으셨어요?"),
                        Loc.T("yoon|청소선 대출이 늘 때마다 돈을 번대요. *쓰레기가 많을수록 돈 버는 회사*라니, 웃기죠?"),
                        Loc.T("yoon|…웃으면 안 되나요.") } },
                    { "b8", new[] { Y(8),
                        Loc.T("anc|대표님, 서 기자예요. 케슬러 쪽에서 취재를 막고 있어요."),
                        Loc.T("anc|*발사 기록*만 있으면 되는데… 궤도에서 블랙박스 같은 걸 주우시면 꼭 연락 주세요.") } },
                    { "b9", new[] { Y(9),
                        Loc.T("yoon|그리고… 위에서 대표님을 *주시하고* 있어요. 조용히 갚기만 하시면 아무 일 없을 거예요."),
                        Loc.T("yoon|…라고 전하라더군요. 전 전했습니다.") } },
                    { "b10", new[] { Y(10),
                        Loc.T("go|청소부! 이거 봐라. 심우주에서 건진 *발사 기록 칩*이다."),
                        Loc.T("go|케슬러 발사가 일부러 약하게 만든 설계도가 통째로 들어 있어."),
                        Loc.T("go|이걸 누구한테 줄지는 네가 정해라. 난 고물상이지 기자가 아니거든.") } },
                    { "b11", new[] { Y(11),
                        Loc.T("yoon|대표님이 칩을 가지고 계신 거, 알고 있어요."),
                        Loc.T("yoon|…걱정 마세요. 저도 이제 *어느 편인지* 정했으니까.") } },
                    { "b12", new[] { Y(12),
                        Loc.T("yoon|이건 창구 직원 말고, 제 이름으로 드리는 거예요. *케슬러 발사 내부 문서*."),
                        Loc.T("yoon|고 영감님 칩이랑 같이 보면… 1면에 실을지는 대표님이 정하세요."),
                        Loc.T("anc|궤도일보 호외입니다! *케슬러 그룹, 궤도 사업 전면 철수!*"),
                        Loc.T("yoon|…저도 오늘부로 그만둬요. 다음엔 창구 말고, 궤도에서 봬요.") } },
                };
                return scenes;
            }
        }

        readonly List<string> dlgQueue = new List<string>();                   // 조종실로 돌아오면 차례로
        public void SawEvent(int k) { string id = "ev" + k; if (!sim.M.flags.Contains("dlg:" + id) && !dlgQueue.Contains(id)) dlgQueue.Add(id); }
        public void SawChain() { if (!sim.M.flags.Contains("dlg:chain") && !dlgQueue.Contains("chain")) dlgQueue.Add("chain"); }
        string dlgId, dlgPend; int dlgI; float dlgShown, dlgFullT, dlgAge, dlgPendT, dlgGap; bool dlgLog;
        Rect dlgSkipR, dlgLogR; GUIStyle dlgText, dlgLogSt; static Texture2D dlgShade;
        public bool DlgOn => dlgId != null;
        /// <summary>글자가 찍힐 때 짧은 소리 · 윤 대리 기준으로 고 영감은 낮게 · 서 기자는 높게 (사장님 「NPC 대사 나올 때 사운드」 11-04)</summary>
        static float TalkPitch(string who) => who == "go" ? 0.74f : who == "anc" ? 1.1f : 1f;
        static float talkLastT = -9;
        static void TalkBlip(string who, float gap = 0.085f)
        {   // 간격 제한 — 한 글자마다 다 내면 소음이다
            float now = Time.unscaledTime; if (now - talkLastT < gap) return;
            talkLastT = now; OrbitSfx.PlayPitch("talk", 0.32f, TalkPitch(who) * Random.Range(0.97f, 1.03f));
        }
        public void TestDlgClose() { dlgId = null; dlgQueue.Clear(); }   // 에디터 촬영용 — 대화 창을 닫고 쌓인 것도 비움
        public void TestDlg(string id) => DlgStart(id, true);          // 에디터 시험용
        public void TestDlgLine(int i) { if (dlgId != null) { dlgI = Mathf.Clamp(i, 0, Scenes[dlgId].Length - 1); dlgShown = 9999; } }   // 에디터 시험용 — 그 줄을 다 보인 채로
        public int TestDlgCount => dlgId != null ? Scenes[dlgId].Length : 0;

        void DlgStart(string id, bool force = false)
        {
            if (!Scenes.ContainsKey(id)) return;
            string f = "dlg:" + id;
            if (!force && sim.M.flags.Contains(f)) return;
            if (!sim.M.flags.Contains(f)) sim.M.flags.Add(f);
            dlgId = id; dlgI = 0; dlgShown = 0; dlgAge = 0; dlgLog = false; dlgFullT = 0;
            OrbitSfx.Play("tick", 0.6f, 0.02f, 0f);
        }
        void DlgEnd() { dlgId = null; dlgLog = false; dlgGap = 0.8f; game.Save(); }   // 다음 장면은 한숨 쉬고 (사장님 「대화가 한번에 몰아서 따따딱」 10-25)

        static string DlgWhoOf(string ln) { int p = ln.IndexOf('|'); return p < 0 ? "yoon" : ln.Substring(0, p); }
        static string DlgTextOf(string ln) { int p = ln.IndexOf('|'); return p < 0 ? ln : ln.Substring(p + 1); }
        static int DlgLen(string t) { int n = 0; foreach (char ch in t) if (ch != '*') n++; return n; }
        // 낱말 단위 줄바꿈 — 상자가 알아서 줄을 바꾸면 한국어가 낱말 가운데서 끊긴다(「새 / 로고침」). 다 보인 문장으로 미리 줄을 정하고(빈칸 → 줄바꿈, 글자 수 그대로) 한 글자씩 드러낸다
        GUIStyle dlgMeasure; string dlgWrapSrc; float dlgWrapW; string dlgWrapOut;
        string DlgWrap(string t, float w)
        {
            if (t == dlgWrapSrc && w == dlgWrapW) return dlgWrapOut;
            if (dlgMeasure == null) dlgMeasure = new GUIStyle(dlgText) { wordWrap = false, richText = false };
            var sb = new System.Text.StringBuilder(); string line = "";
            foreach (var word in t.Split(' '))
            {
                string wp = word.Replace("*", ""), tp = line.Length == 0 ? wp : line + " " + wp;
                if (line.Length > 0 && dlgMeasure.CalcSize(new GUIContent(tp)).x > w) { sb.Append('\n').Append(word); line = wp; }
                else { if (sb.Length > 0) sb.Append(' '); sb.Append(word); line = tp; }
            }
            dlgWrapSrc = t; dlgWrapW = w; dlgWrapOut = sb.ToString();
            return dlgWrapOut;
        }
        static string revT, revHex, revOut; static int revN = -1;           // 바로 전 결과 — 글자 수가 그대로면 GUI 이벤트마다 다시 만들지 않는다
        static string DlgReveal(string t, string hex, int n)
        {   // 한 글자씩 — *강조*는 색 태그로 바꾸고, 열린 채로 끊기면 닫아 준다
            if (n == revN && string.Equals(t, revT) && string.Equals(hex, revHex)) return revOut;
            revT = t; revHex = hex; revN = n; revOut = DlgRevealBuild(t, hex, n); return revOut;
        }
        static string DlgRevealBuild(string t, string hex, int n)
        {
            var sb = new System.Text.StringBuilder(); bool open = false; int k = 0;
            foreach (char ch in t)
            {
                if (ch == '*') { sb.Append(open ? "</color>" : "<color=" + hex + ">"); open = !open; continue; }
                if (k >= n) break;
                sb.Append(ch); k++;
            }
            if (open) sb.Append("</color>");
            return sb.ToString();
        }

        // 언제 뜨나 — 방에 처음 들어갈 때 한 번 · 청구서를 갚고 조종실로 돌아왔을 때 · 출동 뒤 대사는 그 판 결산 화면에서 (출동 중 · 로비엔 안 뜬다)
        // 🗨 밀린 대사는 출동에서 돌아와 조종실에 왔을 때만 (방을 오가는 길엔 안 나옴) — 사장님 「조종실을 지나갈 때마다 NPC 가 말한다」 10-10
        bool dlgWindow; int dlgLastFlow = -1; SweepSim dlgSim;
        // 💬 출동 뒤 대사(사건 · 연쇄 · 연료 · 관문)는 그 판 결산 화면에서 바로 — 조종실을 안 들르면 쌓였다가 한꺼번에 나온다 (사장님 10-25) · 결산 숫자를 기다리지 않고 (11-07) · 납부 도장 · 신문이 닫힌 뒤
        bool DlgNow => flow == 2 && dlgWindow || flow == 1 && !newsOpen && paidT <= 0;
        void DlgTriggers()
        {
            if (sim != dlgSim) { if (dlgSim != null) DlgReset(); dlgSim = sim; }   // 새 게임 · 다 지우기 — 지난 회사에서 밀린 대사 · 무전이 새 회사로 넘어오지 않게
            if (dlgLastFlow != flow) { if (flow == 2 && (dlgLastFlow <= 1)) dlgWindow = true; else if (flow != 2) dlgWindow = false; dlgLastFlow = flow; }
            if (dlgGap > 0) { dlgGap -= Time.unscaledDeltaTime; return; }
            if (dlgId != null || lobby || !sim.R.over || sim.M.careerOpen || settingsOpen || loanOpen) return;   // 설정 · 대출 창 위에 대사가 겹쳐 뜨지 않게
            if (dlgPend != null)
            {
                dlgPendT -= Time.unscaledDeltaTime;
                if (dlgPendT <= 0 && (sim.M.won || flow == 2) && paidT <= 0) { var p = dlgPend; dlgPend = null; DlgStart(p, true); }
                return;
            }
            if (sim.M.won) return;
            if (DlgNow && dlgQueue.Count > 0) { var q = dlgQueue[0]; dlgQueue.RemoveAt(0); DlgStart(q); return; }
            if (DlgNow && sim.S.runs > 0) DlgStart("fuel");
            if (dlgId == null && DlgNow && sim.S.runs >= 2 && sim.HasGate) DlgStart("gate");   // 🛰 관문 대사는 깰 수 있을 때(청구서 뒤)가 아니라 둘째 판 뒤에 · 방어막 줄 (사장님 「관문 말하는 게 너무 늦어」 11-08)
            if (dlgId != null) return;
            if (newsOpen && !sim.M.flags.Contains("dlg:news")) DlgStart("news");   // 신문이 먼저 — 가게 안에서 열면 가게 줄에 걸려 영영 안 나왔다
            else if (flow == 5 && sim.ShopOpen) DlgStart("shop");
        }
        /// <summary>새 게임 · 파산 — 지난 회사에서 밀린 대사 · 무전이 새 회사로 넘어오지 않게</summary>
        void DlgReset() { dlgQueue.Clear(); dlgPend = null; dlgId = null; dlgGap = 0; dlgLog = false; radioPending = false; radioT = 0; radioLine = null; }

        bool DlgUpdate(Keyboard kb)
        {
            if (dlgId == null) return false;
            float dt = Time.unscaledDeltaTime; dlgAge += dt;
            var lines = Scenes[dlgId];
            string t = DlgTextOf(lines[dlgI]);
            if (dlgShown < DlgLen(t)) { dlgShown += dt * 32; var vis = t.Replace("*", ""); int ci = Mathf.Clamp(Mathf.FloorToInt(dlgShown), 0, vis.Length - 1); if (vis.Length > 0 && !char.IsWhiteSpace(vis[ci])) TalkBlip(DlgWhoOf(lines[dlgI])); } else dlgFullT += dt;
            if (dlgAge < 0.6f) return true;                                    // 방에 들어온 그 클릭이 첫 줄을 넘기지 않게 (0.6초 — 쏘던 연타가 이어진다)
            bool adv = false;
            if (kb != null)
            {
                if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame && !kb.altKey.isPressed) adv = true;
                if (kb.escapeKey.wasPressedThisFrame && dlgLog) dlgLog = false;
            }
            var ms = Mouse.current;
            if (ms != null)
            {
                var mp = ms.position.ReadValue(); var gp = new Vector2(mp.x / scale, (Screen.height - mp.y) / scale - oy);
                if (ms.leftButton.wasPressedThisFrame)
                {   // 한 번 누를 때 한 줄 (누르고 있으면 빨리 없음 — 쏘던 손 그대로 대사가 몰아서 넘어간다 · 10-25)
                    if (dlgSkipR.Contains(gp)) { OrbitSfx.Play("tick", 0.5f); DlgEnd(); return true; }
                    if (dlgLogR.Contains(gp)) { dlgLog = !dlgLog; OrbitSfx.Play("tick", 0.4f); return true; }
                    adv = true;
                }
            }
            if (adv) DlgAdvance();
            return true;
        }

        void DlgAdvance()
        {
            if (dlgId == null) return;
            if (dlgLog) { dlgLog = false; return; }
            var lines = Scenes[dlgId];
            int total = DlgLen(DlgTextOf(lines[dlgI]));
            if (dlgShown < total) { dlgShown = total; dlgFullT = 0; return; }
            if (dlgFullT < 0.35f) return;                                      // 다 보인 줄은 잠깐은 머문다 — 두 번 빨리 눌러 한 줄을 못 읽고 지나가지 않게
            dlgI++; dlgShown = 0; dlgFullT = 0;
            if (dlgI >= lines.Length) DlgEnd();
            else OrbitSfx.Play("tick", 0.35f, 0.02f, 0f);
        }

        static Texture2D DlgFace(DlgWho w, int i)
        {
            if (w.tex == null) { w.tex = new Texture2D[w.path.Length]; for (int k = 0; k < w.path.Length; k++) w.tex[k] = Resources.Load<Texture2D>(w.path[k]); }
            return w.tex[Mathf.Clamp(i, 0, w.tex.Length - 1)] ?? w.tex[0];
        }

        void DlgDraw()
        {
            if (dlgId == null) return;
            var lines = Scenes[dlgId];
            string ln = lines[dlgI], t = DlgTextOf(ln); var w = Who[DlgWhoOf(ln)];
            ColorUtility.TryParseHtmlString(w.hex, out var c);
            int total = DlgLen(t); bool talking = dlgShown < total;
            if (dlgText == null) dlgText = new GUIStyle(label) { fontSize = 18, wordWrap = true, richText = true, alignment = TextAnchor.UpperLeft };
            dlgText.normal.textColor = new Color(0.91f, 0.93f, 0.95f);

            // 뒤를 조금 어둡게 — 아래로 갈수록 진하게
            if (dlgShade == null)   // 한 장 그러데이션 — 띠를 겹쳐 그리면 겹친 줄이 가로줄로 보인다 (10-26)
            {
                dlgShade = new Texture2D(1, 64, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < 64; y++) dlgShade.SetPixel(0, y, new Color(1, 1, 1, 0.22f + 0.55f * (1 - y / 63f)));
                dlgShade.Apply();
            }
            GUI.color = new Color(0.02f, 0.03f, 0.05f, 1); GUI.DrawTexture(new Rect(0, 0, vw, RefH), dlgShade);
            float bw = Mathf.Min(900, vw - 40), bh = 132, bx = vw / 2 - bw / 2, by = RefH - bh - 16;
            var box = new Rect(bx, by, bw, bh);

            // 초상화 — 상자 위 왼쪽에 걸쳐 선다 · 말하는 동안 살짝 들썩 (서 기자는 입도 움직인다)
            var face = DlgFace(w, talking ? Mathf.FloorToInt(Time.unscaledTime * 7) % 2 : 0);
            float bob = talking && !reduceMotion ? (Mathf.FloorToInt(Time.unscaledTime * 6) % 2) * 2 : 0;
            if (face != null) { GUI.color = Color.white; GUI.DrawTexture(new Rect(bx + 16, by - 124 - bob, 128, 128), face); }

            GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.96f); GUI.DrawTexture(box, white); Frame(box, c, 2); GUI.color = Color.white;

            // 이름표
            string nm = "<size=15><b><color=#11151d>" + w.name + "</color></b></size>  <size=11><color=#2a2f3a>" + w.sub + "</color></size>";
            float nw = label.CalcSize(new GUIContent(nm)).x + 26;
            var nr = new Rect(bx + 164, by - 26, nw, 26);
            GUI.color = c; GUI.DrawTexture(nr, white); GUI.color = Color.white;
            Lbl(new Rect(nr.x + 13, nr.y + 3, nw, 22), nm, label);

            // 대사
            Lbl(new Rect(bx + 24, by + 18, bw - 64, bh - 40), DlgReveal(DlgWrap(t, bw - 70), w.hex, Mathf.FloorToInt(dlgShown)), dlgText);
            Lbl(new Rect(bx + 24, by + bh - 24, 120, 18), "<size=11><color=#5f6878>" + (dlgI + 1) + " / " + lines.Length + "</color></size>", label);
            if (!talking && (reduceMotion || Mathf.FloorToInt(Time.unscaledTime * 2.2f) % 2 == 0))
                Lbl(new Rect(box.xMax - 40, by + bh - 30, 24, 24), "<size=16><color=" + w.hex + ">▼</color></size>", center);

            // 기록 · 건너뛰기
            dlgLogR = new Rect(box.xMax - 190, by + bh - 28, 60, 22); dlgSkipR = new Rect(box.xMax - 130, by + bh - 28, 90, 22);   // 창 안 아래 줄로 (창 위에 뜨면 뒤 판에 걸친다 · 11-01)
            Lbl(dlgLogR, "<size=11><color=#8a93a3>" + (dlgLog ? Loc.T("기록 닫기") : Loc.T("기록")) + "</color></size>", center);   // 두 줄을 바로 두 번 그린다 (배열 없이)
            Lbl(dlgSkipR, "<size=11><color=#8a93a3>" + Loc.T("건너뛰기 ▸▸") + "</color></size>", center);
            if (dlgLog)
            {
                var lr = new Rect(bx + 152, 60, Mathf.Min(720, bw - 152), by - 110);   // 초상화 오른쪽부터 (가운데면 왼쪽 아래 모서리가 초상화 얼굴을 덮는다 · 10-26)
                GUI.color = new Color(0.03f, 0.04f, 0.06f, 0.97f); GUI.DrawTexture(lr, white); Frame(lr, new Color(0.3f, 0.34f, 0.42f), 1); GUI.color = Color.white;
                Lbl(new Rect(lr.x + 18, lr.y + 10, 400, 20), Loc.T("<size=12><color=#8a93a3>기록 · 이 장면에서 지나간 대사 · 누르면 닫힘</color></size>"), label);
                var sb = new System.Text.StringBuilder();
                for (int i = Mathf.Max(0, dlgI - 7); i <= dlgI; i++) { var ww = Who[DlgWhoOf(lines[i])]; sb.Append("<color=" + ww.hex + ">" + ww.name + "</color>  " + DlgTextOf(lines[i]).Replace("*", "") + "\n\n"); }
                if (dlgLogSt == null) dlgLogSt = new GUIStyle(dlgText) { fontSize = 14 };   // 매 GUI 이벤트마다 새로 만들지 않게
                var ls = dlgLogSt;
                Lbl(new Rect(lr.x + 18, lr.y + 36, lr.width - 36, lr.height - 46), sb.ToString(), ls);
            }
        }
    }
}
