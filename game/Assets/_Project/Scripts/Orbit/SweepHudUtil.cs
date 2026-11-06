using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🧰 글자 · 틀 도우미 — 조사 · 줄바꿈 · 자르기 · 테두리 · 판 (09-28 나눔)
    public partial class SweepHud
    {
        // ───────────────────────────────── 조종실 — 첫 화면 (사장님 09-23: "첫 화면 자체를 우주선 화면 컨셉으로 · 유저 친화적으로")
        // 가운데 창 = 지금 내 궤도 (사면 바로 창밖에 보인다) · 계기판마다 할 일 하나 · 강화는 정비고(네 칸 · 36칸)

        public bool bayOpen; int bayTab;
        // 🧹 10-29 매 프레임 new GUIStyle 을 만들던 22곳 — 한 번 만들고 쓸 때마다 원본 글자 크기만 다시 받아 온다 (GC 끊김)
        GUIStyle stFamLw, stFamWs, stHgD, stHgW, stDlgLog, stOfH, stOfN, stOfD, stCeH, stCeS, stCeW, stCeS2, stCeT, stCeP, stLtB, stPhC, stPbR, stPbC;
        static GUIStyle Re(ref GUIStyle c, GUIStyle src) { if (c == null) c = new GUIStyle(src); else c.fontSize = src.fontSize; return c; }
        GUIStyle PaperHeadC() { var s = Re(ref stPhC, paperHead); s.alignment = TextAnchor.UpperCenter; return s; }
        GUIStyle PaperBodyR() { var s = Re(ref stPbR, paperBody); s.alignment = TextAnchor.UpperRight; return s; }
        GUIStyle stLbR; GUIStyle LabelR() { var s = Re(ref stLbR, label); s.alignment = TextAnchor.UpperRight; return s; }
        GUIStyle PaperBodyC() { var s = Re(ref stPbC, paperBody); s.alignment = TextAnchor.UpperCenter; return s; }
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
        string KWrap(string s, int size, float w, GUIStyle measure = null, bool bold = false)   // 10-10 measure — 실제 그리는 꼴(신문 글꼴 · 굵게)로 재야 줄 끝에서 또 쪼개지지 않는다
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf('<') >= 0 || w < 20) return s;
            w = w * 0.97f - 2;   // 10-20 재는 폭과 그리는 폭이 몇 px 달라 칸에 꽉 찬 줄을 유니티가 또 접었다(「점점 / 빨라짐 ·」) — 조금 여유
            if (kwrapSt == null) kwrapSt = new GUIStyle(label) { wordWrap = false, richText = false };
            kwrapSt.font = (measure ?? label).font; kwrapSt.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            kwrapSt.fontSize = size;
            var sb = new System.Text.StringBuilder();
            foreach (var para in s.Split('\n'))
            {
                if (sb.Length > 0) sb.Append('\n');
                var lines = new List<string>(); string line = "";
                foreach (var word in DotGlue(para))
                {
                    string t = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && kwrapSt.CalcSize(new GUIContent(t)).x > w) { lines.Add(line); line = word; }
                    else line = t;
                }
                lines.Add(line);
                Widow(lines, l => kwrapSt.CalcSize(new GUIContent(l)).x <= w);
                sb.Append(string.Join("\n", lines));
            }
            return sb.ToString();
        }
        /// <summary>10-18 마지막 줄에 짧은 낱말 하나만 남으면(「셔틀 두 / 대」) 앞 줄 끝 낱말을 같이 내린다</summary>
        static void Widow(List<string> lines, System.Func<string, bool> fits)
        {
            int n = lines.Count; if (n < 2) return;
            for (int guard = 0; guard < 3; guard++)
            {
                string last = lines[n - 1], prev = lines[n - 2];
                string lp = System.Text.RegularExpressions.Regex.Replace(last, "<[^>]+>", "").Trim();
                bool shortLast = lp.Replace(" ", "").Length <= 3 || (lp.IndexOf(' ') < 0 && lp.Length <= 5);   // 공백 빼고 세 글자 이하 · 또는 낱말 하나 다섯 글자 이하(「×1.3」)
                if (!shortLast) return;
                int sp = prev.LastIndexOf(' '); if (sp <= 0) return;
                string cand = prev.Substring(sp + 1) + " " + last;
                if (!fits(cand)) return;
                lines[n - 2] = prev.Substring(0, sp); lines[n - 1] = cand;
            }
        }

        public bool CockpitView => (flow >= 2 && flow <= 5) && sim != null && sim.R.over && !sim.M.careerOpen && !sim.M.won;   // 조종실 — 카메라가 물러나 지구가 창 가운데 (09-23 부활)
        public int flow;                         // 0 출동 중 · 1 결산 · 2 조종실 · 3 정비고(왼쪽 끝) · 5 부품 가게(정비고 오른쪽) · 4 증권(오른쪽 방)
        static readonly Color[] BranchCol = { SweepGame.Amber, SweepGame.Cyan, SweepGame.Violet, SweepGame.Green };
        static readonly string[] BayDesc = { Loc.T("조준점 하나 → 넓은 착탄 → 한 번에 여럿"), Loc.T("자동 수집 · 한 번에 부서지는 잔해만"), Loc.T("블랙홀 스킬 · 지구에서 연료 보급"), Loc.T("오르브 · 청구서 · 대출 · 기사") };
        public static readonly Rect Win = new Rect(200, 44, 560, 344);

        static string Clip(string s, int n) { if (Loc.En && !HasHangul(s)) n = n * 17 / 10; return s.Length <= n ? s : s.Substring(0, n - 1) + "…"; }   // 🌐 영어 글자는 한글보다 좁다

        static string StockShort(string s, int n) { if (!Loc.En) return Clip(s, n); int sp = s.IndexOf(' '); return sp > 0 ? s.Substring(0, sp) : s; }   // 10-31 영어 「Sweeper Sh…」가 등락률에 붙었다 — 첫 낱말이면 다 구분된다

        static bool HasHangul(string s) { foreach (char ch in s) if (ch >= 0xAC00 && ch <= 0xD7A3) return true; return false; }   // 영어 화면에 번역 안 된 한글이 섞이면 줄이지 않는다

        void Frame(Rect r, Color c, float w)
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, w), white); GUI.DrawTexture(new Rect(r.x, r.yMax - w, r.width, w), white);
            GUI.DrawTexture(new Rect(r.x, r.y, w, r.height), white); GUI.DrawTexture(new Rect(r.xMax - w, r.y, w, r.height), white);
            GUI.color = Color.white;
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
        static string Fit(string inner, int size, float w, GUIStyle st, int min = 9)
        {
            for (int s = size; s > min; s--) { string t = "<size=" + s + ">" + inner + "</size>"; if (st.CalcSize(new GUIContent(t)).x <= w) return t; }
            return "<size=" + min + ">" + inner + "</size>";
        }
        static readonly HashSet<string> probeSeen = new HashSet<string>();
        static void Lbl(Rect r, string s) => Lbl(r, s, GUI.skin.label);
        static void Lbl(Rect r, string s, GUIStyle st) { int n = OuterSize(s), f0 = st.fontSize; if (n > 0 && f0 > n) st.fontSize = n; if (st.wordWrap && !Loc.En) { string k = AutoWrapK(s, st, r.width); if (!ReferenceEquals(k, s) && k != s && st.CalcHeight(new GUIContent(k), r.width) <= Mathf.Max(r.height, st.CalcHeight(new GUIContent(s), r.width)) + 1) s = k; } GUI.Label(r, s, st); if (Probe) ProbeFit(r, s, st); st.fontSize = f0; }   // 낱말 단위로 접어 줄이 늘면 칸 높이 안일 때만 (정비고 칸 설명 판은 원래 줄 수로 높이를 잡았다)
        // 🔤 10-20 유니티 wordWrap 은 한국어 낱말 가운데서 자른다(「값이 가 / 장 큼」) — 줄바꿈 꼴이면 그리기 전에 낱말 단위로 미리 접는다 · 이미 맞는 줄은 그대로
        /// <summary>10-20 구분점 「·」은 앞 낱말에 붙여 줄 머리로 내려가지 않게 (「…않는 곳 / · 드문드문」)</summary>
        static List<string> DotGlue(string para)
        {
            var words = new List<string>();
            foreach (var wd in para.Split(' ')) { if (words.Count > 0 && (wd == "·" || System.Text.RegularExpressions.Regex.Replace(wd, "<[^>]+>", "") == "·")) words[words.Count - 1] += " " + wd; else words.Add(wd); }
            return words;
        }
        static readonly Dictionary<string, string> autoWrapCache = new Dictionary<string, string>();
        static GUIStyle autoWrapSt;
        static string AutoWrapK(string s, GUIStyle st, float w)
        {
            if (string.IsNullOrEmpty(s) || w < 40) return s;
            bool kor = false; foreach (char ch in s) if (ch >= '가' && ch <= '힣') { kor = true; break; }
            if (!kor) return s;
            string key = s + "|" + st.fontSize + "|" + (int)w + "|" + (st.font != null ? st.font.GetInstanceID() : 0) + "|" + (int)st.fontStyle;
            if (autoWrapCache.TryGetValue(key, out var hit)) return hit;
            if (autoWrapSt == null) autoWrapSt = new GUIStyle { wordWrap = false, richText = true };
            autoWrapSt.font = st.font != null ? st.font : GUI.skin.font; autoWrapSt.fontSize = st.fontSize; autoWrapSt.fontStyle = st.fontStyle;   // 꼴에 글꼴이 없으면 그릴 때는 스킨 글꼴 — 같은 꼴로 재야 접은 줄을 유니티가 또 접지 않는다
            float lim = w * 0.97f - 2;
            var sb = new System.Text.StringBuilder();
            foreach (var para in s.Split('\n'))
            {
                if (sb.Length > 0) sb.Append('\n');
                if (autoWrapSt.CalcSize(new GUIContent(para)).x <= lim) { sb.Append(para); continue; }
                var lines = new List<string>(); string line = "";
                foreach (var word in DotGlue(para))
                {
                    string t = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && autoWrapSt.CalcSize(new GUIContent(t)).x > lim) { lines.Add(line); line = word; }
                    else line = t;
                }
                lines.Add(line);
                Widow(lines, l => autoWrapSt.CalcSize(new GUIContent(l)).x <= lim);
                sb.Append(string.Join("\n", lines));
            }
            if (autoWrapCache.Count > 3000) autoWrapCache.Clear();
            return autoWrapCache[key] = sb.ToString();
        }
        /// <summary>🔤 10-16 사장님 빌드에서 글자 아래가 잘림 — 글 전체가 &lt;size=N&gt; 안에 있으면 그 N 을 꼴 기본 크기로 잠깐 바꿔 그린다.
        /// 꼴 기본 크기(예 14)로 줄 높이를 재서 작은 글(11)도 14 높이 줄을 차지했고, 큰 화면(1.8배)에서 칸 아래로 잘렸다. 글 안 가장 큰 크기를 쓴다 · 태그 밖 글자가 있으면 0(그대로)</summary>
        static int OuterSize(string s)
        {
            if (string.IsNullOrEmpty(s) || s[0] != '<' || s.IndexOf("<size=", System.StringComparison.Ordinal) < 0) return 0;
            int depth = 0, mx = 0;
            for (int i = 0; i < s.Length; )
            {
                if (s[i] == '<')
                {
                    int j = s.IndexOf('>', i); if (j < 0) return 0;
                    if (string.CompareOrdinal(s, i, "<size=", 0, 6) == 0) { depth++; if (int.TryParse(s.Substring(i + 6, j - i - 6), out int v) && v > mx) mx = v; }
                    else if (string.CompareOrdinal(s, i, "</size>", 0, 7) == 0) depth--;
                    i = j + 1; continue;
                }
                if (depth <= 0) return 0;
                i++;
            }
            return mx;
        }
        static void Lbl(Rect r, GUIContent c, GUIStyle st) => GUI.Label(r, c, st);
        static bool Bt(Rect r, string s) => Bt(r, s, GUI.skin.button);
        static bool Bt(Rect r, string s, GUIStyle st) { int n = OuterSize(s), f0 = st.fontSize; if (n > 0 && f0 > n && st != GUIStyle.none) st.fontSize = n; if (Probe && st != GUIStyle.none) ProbeFit(r, s, st); bool hit = GUI.Button(r, s, st); st.fontSize = f0; return hit; }
        static bool Bt(Rect r, GUIContent c, GUIStyle st) => GUI.Button(r, c, st);
        /// <summary>🔍 10-10 글이 바깥 상자(이름표 · 띠)를 벗어나는지 — 칸은 넉넉해도 상자 밖으로 나가 잘려 보이던 관문 이름표를 못 잡았다</summary>
        static void ProbeIn(Rect box, Rect r, string s, GUIStyle st)
        {
            if (!Probe || string.IsNullOrEmpty(s) || Event.current == null || Event.current.type != EventType.Repaint) return;
            var sz = st.CalcSize(new GUIContent(s)); string why = null;
            float x0 = st.alignment == TextAnchor.UpperCenter || st.alignment == TextAnchor.MiddleCenter || st.alignment == TextAnchor.LowerCenter ? r.center.x - sz.x / 2 : st.alignment == TextAnchor.UpperRight || st.alignment == TextAnchor.MiddleRight || st.alignment == TextAnchor.LowerRight ? r.xMax - sz.x : r.x;
            if (x0 < box.x - 2 || x0 + sz.x > box.xMax + 2) why = "box w " + box.width.ToString("0") + "→" + (sz.x + (x0 - box.x)).ToString("0");
            else if (r.y + Mathf.Min(sz.y, r.height) > box.yMax + 2) why = "box h " + box.height.ToString("0") + "→" + (r.y + Mathf.Min(sz.y, r.height) - box.y).ToString("0");
            if (why == null) return;
            var f = new System.Diagnostics.StackTrace(true).GetFrame(1);
            string at = f != null ? System.IO.Path.GetFileName(f.GetFileName() ?? "?") + ":" + f.GetFileLineNumber() : "?";
            string plain = System.Text.RegularExpressions.Regex.Replace(s, "<[^>]+>", "").Replace('\n', ' ');
            if (plain.Length > 50) plain = plain.Substring(0, 50);
            if (probeSeen.Add(at + "|" + plain)) ProbeHits.Add(at + "  [" + why + "]  " + plain);
        }
        static void ProbeFit(Rect r, string s, GUIStyle st)
        {
            if (string.IsNullOrEmpty(s) || Event.current == null || Event.current.type != EventType.Repaint) return;
            var c = new GUIContent(s); string why = null;
            if (st.wordWrap) { float h = st.CalcHeight(c, r.width); if (h > r.height + 3) why = "h " + r.height.ToString("0") + "→" + h.ToString("0"); }
            else
            {
                var sz = st.CalcSize(c);
                if (st.clipping == TextClipping.Clip && sz.x > r.width + 3) why = "w " + r.width.ToString("0") + "→" + sz.x.ToString("0");
                else if (sz.y > r.height + 3) why = "h " + r.height.ToString("0") + "→" + sz.y.ToString("0");
            }
            if (why == null && Loc.En && !s.Contains("한국어") && !s.Contains("Language")) foreach (char ch in s) if (ch >= 0xAC00 && ch <= 0xD7A3) { why = "한글"; break; }   // 10-26 영어 화면에 섞인 한국어도 같이 (「Miner가 부서졌다」)
            if (why == null) return;
            var f = new System.Diagnostics.StackTrace(true).GetFrame(2);
            string at = f != null ? System.IO.Path.GetFileName(f.GetFileName() ?? "?") + ":" + f.GetFileLineNumber() : "?";
            string plain = System.Text.RegularExpressions.Regex.Replace(s, "<[^>]+>", "").Replace('\n', ' ');
            if (plain.Length > 50) plain = plain.Substring(0, 50);
            if (probeSeen.Add(at + "|" + plain)) ProbeHits.Add(at + "  [" + why + "]  " + plain);
        }
    }
}
