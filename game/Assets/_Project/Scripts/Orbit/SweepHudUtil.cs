using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🧰 글자 · 틀 도우미 — 조사 · 줄바꿈 · 자르기 · 테두리 · 판 (09-28 나눔)
    public partial class SweepHud
    {
        float UiDt => Event.current.type == EventType.Repaint ? Time.unscaledDeltaTime : 0f;   // OnGUI의 Layout·입력 호출은 연출 시계를 움직이지 않는다
        // ───────────────────────────────── 조종실 — 첫 화면 (사장님 09-23: "첫 화면 자체를 우주선 화면 컨셉으로 · 유저 친화적으로")
        // 가운데 창 = 지금 내 궤도 (사면 바로 창밖에 보인다) · 계기판마다 할 일 하나 · 강화는 정비고(네 칸 · 36칸)

        public bool bayOpen; int bayTab;
        // 한글은 유니티가 글자 가운데서 줄을 끊는다 (09-27 「머물 / 다」) — 띄어쓰기 자리에서만 끊도록 줄바꿈을 미리 넣는다. 꾸밈 태그 없는 글만
        static string Ro(string w)   // 받침이 있으면 「으로」 (ㄹ 받침은 「로」)
        {
            if (string.IsNullOrEmpty(w)) return Loc.T("로");
            char c = w[w.Length - 1]; if (c < 0xAC00 || c > 0xD7A3) return Loc.T("로");
            int jong = (c - 0xAC00) % 28; return jong == 0 || jong == 8 ? Loc.T("로") : Loc.T("으로");
        }
        static string Eul(string w)  // 받침이 있으면 「을」
        {
            if (string.IsNullOrEmpty(w)) return Loc.T("를");
            char c = w[w.Length - 1]; if (c < 0xAC00 || c > 0xD7A3) return Loc.T("를");
            return (c - 0xAC00) % 28 == 0 ? Loc.T("를") : Loc.T("을");
        }
        GUIStyle kwrapSt;
        string KWrap(string s, int size, float w)
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf('<') >= 0 || w < 20) return s;
            if (kwrapSt == null) kwrapSt = new GUIStyle(label) { wordWrap = false, richText = false };
            kwrapSt.fontSize = size;
            var sb = new System.Text.StringBuilder();
            foreach (var para in s.Split('\n'))
            {
                if (sb.Length > 0) sb.Append('\n');
                string line = "";
                foreach (var word in para.Split(' '))
                {
                    string t = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && kwrapSt.CalcSize(new GUIContent(t)).x > w) { sb.Append(line).Append('\n'); line = word; }
                    else line = t;
                }
                sb.Append(line);
            }
            return sb.ToString();
        }

        public bool CockpitView => (flow >= 2 && flow <= 5) && sim != null && sim.R.over && !sim.M.won;   // 조종실 — 카메라가 물러나 지구가 창 가운데 (09-23 부활)
        public int flow;                         // 0 출동 중 · 1 결산 · 2 조종실 · 3 정비고(왼쪽 끝) · 5 부품 가게(정비고 오른쪽)
        static readonly Color[] BranchCol = { SweepGame.Amber, SweepGame.Cyan, SweepGame.Violet, SweepGame.Green, new Color(1f, 0.78f, 0.42f) };
        static readonly string[] BayDesc = { Loc.T("조준점 하나 → 넓은 착탄 → 한 번에 여럿"), Loc.T("자동 수집 — 한 번에 부서지는 잔해만"), Loc.T("블랙홀 스킬 · 지구에서 연료 보급"), Loc.T("돈 · 청구서 · 대출 · 기사"), Loc.T("잔해를 먹고 커지는 자동 별 · 고리 폭발") };
        public static readonly Rect Win = new Rect(200, 44, 560, 344);

        static string Clip(string s, int n) { if (Loc.En) n = n * 17 / 10; return s.Length <= n ? s : s.Substring(0, n - 1) + "…"; }   // 🌐 영어 글자는 한글보다 좁다

        void Frame(Rect r, Color c, float w)
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, w), white); GUI.DrawTexture(new Rect(r.x, r.yMax - w, r.width, w), white);
            GUI.DrawTexture(new Rect(r.x, r.y, w, r.height), white); GUI.DrawTexture(new Rect(r.xMax - w, r.y, w, r.height), white);
            GUI.color = Color.white;
        }
        /// <summary>둥근 비네트 대신 — 가장자리를 사각 띠로 어둡게 · 물들임 (겹치지 않는 네모 테 n 겹 · 바깥일수록 진함 · c.a = 맨 바깥 세기 · band = 띠 폭 px · 11-22 5bc3dd69)</summary>
        void EdgeShade(Rect r, Color c, float band, int n = 8)
        {
            if (c.a <= 0.003f || band <= 0 || n <= 0) return;
            float s = Mathf.Max(1, Mathf.Round(band / n));
            for (int i = 0; i < n; i++)
            {
                float k = 1 - i / (float)n, x0 = r.x + i * s, y0 = r.y + i * s, w = r.width - 2 * i * s, h = r.height - 2 * i * s; if (w <= 2 * s || h <= 2 * s) break;
                GUI.color = new Color(c.r, c.g, c.b, c.a * k);
                GUI.DrawTexture(new Rect(x0, y0, w, s), white); GUI.DrawTexture(new Rect(x0, y0 + h - s, w, s), white);
                GUI.DrawTexture(new Rect(x0, y0 + s, s, h - 2 * s), white); GUI.DrawTexture(new Rect(x0 + w - s, y0 + s, s, h - 2 * s), white);
            }
            GUI.color = Color.white;
        }
        /// <summary>단추 · 게이지 뒤 둥근 빛 대신 — 바깥 1px 사각 테 두 겹 + 모서리 꺾쇠 (a = 세기 0~1 · 깜빡임은 부르는 쪽 · 사장님 「원 번짐 밤티」 11-22 644c8f8c)</summary>
        void EdgeGlow(Rect r, Color c, float a)
        {
            if (a <= 0) return;
            Frame(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(c.r, c.g, c.b, a), 1);
            Frame(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), new Color(c.r, c.g, c.b, a * 0.4f), 1);
            float len = Mathf.Min(10, Mathf.Min(r.width, r.height) * 0.45f + 4);
            Brackets(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), new Color(Mathf.Lerp(c.r, 1, 0.3f), Mathf.Lerp(c.g, 1, 0.3f), Mathf.Lerp(c.b, 1, 0.3f), Mathf.Min(1, a * 1.6f)), len, 2);
        }
        /// <summary>테 둘레 위 한 점 (왼쪽 위에서 시계 방향)</summary>
        static Vector2 GPerim(Rect r, float d)
        {
            float w = r.width, h = r.height, per = 2 * (w + h); d = ((d % per) + per) % per;
            if (d < w) return new Vector2(r.x + d, r.y);
            d -= w; if (d < h) return new Vector2(r.xMax, r.y + d);
            d -= h; if (d < w) return new Vector2(r.xMax - d, r.yMax);
            d -= w; return new Vector2(r.x, r.yMax - d);
        }

        bool Panel(Rect r, string label, string right, Color edge, bool clickable = true)   // 안에 단추가 있는 칸은 clickable = false (칸 전체 단추가 안쪽 클릭을 가로챈다)
        {
            bool hover = clickable && r.Contains(Event.current.mousePosition);
            GUI.DrawTexture(r, texCard2);
            Frame(r, hover ? edge : new Color(0.14f, 0.2f, 0.28f), hover ? 2 : 1.5f);
            Lbl(new Rect(r.x + 9, r.y + 6, r.width - 18, 16), label, head);
            if (right != null) Lbl(new Rect(r.x + 9, r.y + 5, r.width - 18, 16), right, cost);
            return clickable && Bt(r, GUIContent.none, GUIStyle.none);
        }

        // ───────────────────────── 🔍 글자 잘림 검사 (09-28 리팩토링)
        // 글자는 모두 Lbl · 단추는 Bt 로 그린다 — GUI.Label · GUI.Button 과 똑같이 그리고, Probe 를 켜면(시험 때만)
        // 글자가 칸보다 넓거나 높아 잘리는 곳을 ProbeHits 에 모은다 (파일:줄 · 글 · 칸 크기 → 필요한 크기).
        /// <summary>📜 한 줄 칸에 글이 넘칠 때만 천천히 흐른다 — 1초 멈춤 → 오른쪽에서 왼쪽으로 끝까지 → 1초 멈춤 → 처음으로 (09-30 사장님).
        /// 들어가면 가만히 · 「움직임 줄이기」면 흐르지 않고 줄여서. inner 는 &lt;size&gt; 없이, size 로 크기</summary>
        void Marquee(Rect r, string inner, int size, GUIStyle st)
        {
            string t = "<size=" + size + ">" + inner + "</size>";
            float tw = st.CalcSize(new GUIContent(t)).x;
            if (tw <= r.width) { Lbl(r, t, st); return; }
            if (reduceMotion) { Lbl(r, Fit(inner, size, r.width, st, 7), st); return; }
            if (marqueeSt == null) marqueeSt = new GUIStyle(label) { alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Overflow, wordWrap = false };
            marqueeSt.font = st.font;
            float over = tw - r.width + 8, speed = 32f, hold = 1f, cycle = hold + over / speed + hold;
            float k = Time.unscaledTime % cycle, off = k < hold ? 0 : k < hold + over / speed ? (k - hold) * speed : over;
            GUI.BeginGroup(r);
            GUI.Label(new Rect(4 - off, 0, tw + 8, r.height), t, marqueeSt);
            GUI.EndGroup();
        }
        GUIStyle marqueeSt;
        /// <summary>스프라이트가 그림 파일의 어디를 쓰는지 (0~1) — GUI.DrawTextureWithTexCoords 로 그 부분만 그린다</summary>
        static Rect SprUV(Sprite s) { var t = s.texture; var r = s.textureRect; return new Rect(r.x / t.width, r.y / t.height, r.width / t.width, r.height / t.height); }
        public static bool Probe;
        public static readonly List<string> ProbeHits = new List<string>();
        /// <summary>폭 w 에 들어가는 가장 큰 글자 크기(size → min)로 「&lt;size=N&gt;inner&lt;/size&gt;」 를 만든다 (영어가 길 때)</summary>
        static string UiText(string ko, string en) => Loc.En ? en : ko;
        // Modal content can use the letterbox space without changing world/input coordinates.
        Matrix4x4 ReadableModalMatrix(float contentWidth)
        {
            float s = Mathf.Min(Screen.height / RefH, Screen.width / contentWidth);
            return Matrix4x4.TRS(new Vector3(Screen.width * .5f, Screen.height * .5f, 0), Quaternion.identity, new Vector3(s, s, 1))
                * Matrix4x4.Translate(new Vector3(-vw * .5f, -RefH * .5f, 0));
        }
        string FloorLabel(int floor) => UiText($"{floor}층", $"Floor {floor}");
        string BossTitle => sim.M.endless ? FloorLabel(sim.M.depth) + " · " + sim.GateName : sim.GateName;
        string GateCount()
        {
            if (sim.M.cleanReady || sim.R?.clean == true) return UiText("마지막 궤도 청소", "Final cleanup");
            if (sim.M.endless)
            {
                string floor = FloorLabel(sim.M.depth);
                return sim.GateUp
                    ? floor + UiText(" · 보스 도전 ", " · Boss attempt ") + (sim.BossAttemptRuns - sim.S.gateRuns + 1) + "/" + sim.BossAttemptRuns
                    : UiText("무한 궤도 ", "Endless · ") + floor;
            }
            return !sim.GateUp
                ? UiText("준비 출동 ", "Preparation ") + Mathf.Clamp(sim.PreparationRuns - sim.S.gateWait + 1, 1, sim.PreparationRuns) + "/" + sim.PreparationRuns
                : UiText("보스 도전 ", "Boss attempt ") + Mathf.Clamp(sim.BossAttemptRuns - sim.S.gateRuns + 1, 1, sim.BossAttemptRuns) + "/" + sim.BossAttemptRuns;
        }
        string RunGoal()
        {
            if (sim.M.cleanReady || sim.R?.clean == true) return UiText("마지막 청소 · 연료가 다할 때까지 수거하세요", "Final cleanup · Collect until fuel runs out");
            if (sim.M.endless && !sim.GateUp)
            {
                int next = sim.M.depth + sim.FloorsToBoss;
                return UiText($"{next}층에 무작위 보스 등장 · 남은 준비 {sim.FloorsToBoss}회",
                    $"Random boss on floor {next} · {sim.FloorsToBoss} prep runs left");
            }
            if (sim.M.endless && sim.S.gateRuns > 1)
                return sim.GateName + UiText(" · 남은 도전 ", " · Attempts left ") + sim.S.gateRuns;
            if (!sim.GateUp) return UiText($"잔해를 모아 강화 · 준비 {sim.PreparationRuns}회 뒤 보스 도전 {sim.BossAttemptRuns}회", $"Earn upgrades · {sim.PreparationRuns} preparation runs, then {sim.BossAttemptRuns} boss attempts");
            return sim.S.gateRuns <= 1 ? UiText("마지막 도전 · 실패하면 GAME OVER", "Last attempt · failure means GAME OVER")
                : UiText("보스를 직접 조준 · 입힌 피해는 다음 도전에도 유지", "Aim at the boss · damage carries over");
        }
        static string Fit(string inner, int size, float w, GUIStyle st, int min = 9)
        {
            for (int s = size; s > min; s--) { string t = "<size=" + s + ">" + inner + "</size>"; if (st.CalcSize(new GUIContent(t)).x <= w) return t; }
            return "<size=" + min + ">" + inner + "</size>";
        }
        static readonly HashSet<string> probeSeen = new HashSet<string>();
        static void Lbl(Rect r, string s) => Lbl(r, s, GUI.skin.label);
        static void Lbl(Rect r, string s, GUIStyle st) { GUI.Label(r, s, st); if (Probe) ProbeFit(r, s, st); }
        static void Lbl(Rect r, GUIContent c, GUIStyle st) => GUI.Label(r, c, st);
        static bool Bt(Rect r, string s) => Bt(r, s, GUI.skin.button);
        static bool Bt(Rect r, string s, GUIStyle st) { if (Probe && st != GUIStyle.none) ProbeFit(r, s, st); return GUI.Button(r, s, st); }
        static bool Bt(Rect r, GUIContent c, GUIStyle st) => GUI.Button(r, c, st);
        static void ProbeFit(Rect r, string s, GUIStyle st)
        {
            if (string.IsNullOrEmpty(s) || Event.current == null || Event.current.type != EventType.Repaint) return;
            var c = new GUIContent(s); string why = null;
            if (st.wordWrap) { float h = st.CalcHeight(c, r.width); if (h > r.height + 1) why = "h " + r.height.ToString("0") + "→" + h.ToString("0"); }
            else
            {
                var sz = st.CalcSize(c);
                if (sz.x > r.width + 1) why = "w " + r.width.ToString("0") + "→" + sz.x.ToString("0");
                else if (sz.y > r.height + 1) why = "h " + r.height.ToString("0") + "→" + sz.y.ToString("0");
            }
            if (why == null) return;
            var f = new System.Diagnostics.StackTrace(true).GetFrame(2);
            string at = f != null ? System.IO.Path.GetFileName(f.GetFileName() ?? "?") + ":" + f.GetFileLineNumber() : "?";
            string plain = System.Text.RegularExpressions.Regex.Replace(s, "<[^>]+>", "").Replace('\n', ' ');
            if (plain.Length > 50) plain = plain.Substring(0, 50);
            if (probeSeen.Add(at + "|" + plain)) ProbeHits.Add(at + "  [" + why + "]  " + plain);
        }
    }
}
