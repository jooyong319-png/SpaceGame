using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🧰 글자 · 틀 도우미 — 조사 · 줄바꿈 · 자르기 · 테두리 · 판
    public partial class SweepHud
    {
        // ───────────────────────────────── 조종실 — 첫 화면 (사장님 "첫 화면 자체를 우주선 화면 컨셉으로 · 유저 친화적으로" 09-23)
        // 가운데 창 = 지금 내 궤도 (사면 바로 창밖에 보인다) · 계기판마다 할 일 하나 · 강화는 정비고(네 칸 · 36칸)

        // 🧹 꼴(GUIStyle)은 한 번 만들고 쓸 때마다 원본 글자 크기만 다시 받아 온다 — 매 프레임 new 하면 GC 끊김
        GUIStyle stFamLw, stHgD, stHgW, stDlgLog, stOfH, stOfN, stLtB, stPhC, stPbR, stPbC;
        static GUIStyle Re(ref GUIStyle c, GUIStyle src) { if (c == null) c = new GUIStyle(src); else c.fontSize = src.fontSize; return c; }
        GUIStyle PaperHeadC() { var s = Re(ref stPhC, paperHead); s.alignment = TextAnchor.UpperCenter; return s; }
        GUIStyle PaperBodyR() { var s = Re(ref stPbR, paperBody); s.alignment = TextAnchor.UpperRight; return s; }
        GUIStyle PaperBodyC() { var s = Re(ref stPbC, paperBody); s.alignment = TextAnchor.UpperCenter; return s; }
        // 한글은 유니티가 글자 가운데서 줄을 끊는다 (「머물 / 다」) — 띄어쓰기 자리에서만 끊도록 줄바꿈을 미리 넣는다. 꾸밈 태그 없는 글만
        GUIStyle kwrapSt;
        string KWrap(string s, int size, float w, GUIStyle measure = null, bool bold = false)   // measure — 실제 그리는 꼴(신문 글꼴 · 굵게)로 재야 줄 끝에서 또 쪼개지지 않는다
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf('<') >= 0 || w < 20) return s;
            w = w * 0.97f - 2;   // 재는 폭과 그리는 폭이 몇 px 달라 꽉 찬 줄을 유니티가 또 접는다(「점점 / 빨라짐 ·」) — 조금 여유
            if (kwrapSt == null) kwrapSt = new GUIStyle(label) { wordWrap = false, richText = false };
            kwrapSt.font = (measure ?? label).font; kwrapSt.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            kwrapSt.fontSize = size;
            var sb = new System.Text.StringBuilder();
            foreach (var para in s.Split('\n'))
            {
                if (sb.Length > 0) sb.Append('\n');
                WrapPara(para, kwrapSt, w, sb);
            }
            return sb.ToString();
        }
        /// <summary>마지막 줄에 짧은 낱말 하나만 남으면(「셔틀 두 / 대」) 앞 줄 끝 낱말을 같이 내린다</summary>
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

        public bool CockpitView => (flow >= 2 && flow <= 6) && sim != null && sim.R.over && !sim.M.careerOpen && !sim.M.won;   // 조종실 — 카메라가 물러나 지구가 창 가운데
        public int flow;                         // 0 출동 중 · 1 결산 · 2 조종실 · 3 정비고(왼쪽 끝) · 5 부품 가게(정비고 오른쪽)
        public static readonly Rect Win = new Rect(200, 44, 560, 344);

        static string Clip(string s, int n) { if (Loc.En && !HasHangul(s)) n = n * 17 / 10; return s.Length <= n ? s : s.Substring(0, n - 1) + "…"; }   // 🌐 영어 글자는 한글보다 좁다


        static bool HasHangul(string s) { foreach (char ch in s) if (ch >= 0xAC00 && ch <= 0xD7A3) return true; return false; }   // 영어 화면에 번역 안 된 한글이 섞이면 줄이지 않는다

        /// <summary>🖼 그림 한 장 불러 두기 — 처음 한 번만 Resources 에서 · point 면 도트 그대로(점 필터)</summary>
        static Texture2D ResTex(ref Texture2D c, string path, bool point = false) { if (c == null) { c = Resources.Load<Texture2D>(path); if (c != null && point) c.filterMode = FilterMode.Point; } return c; }
        /// <summary>🖼 이름별 그림 캐시 — folder + key 를 한 번만 불러 사전에 (없는 그림도 null 로 기억)</summary>
        static Texture2D ResTex(Dictionary<string, Texture2D> d, string key, string folder, bool point = false) { if (!d.TryGetValue(key, out var t)) { t = Resources.Load<Texture2D>(folder + key); if (t != null && point) t.filterMode = FilterMode.Point; d[key] = t; } return t; }
        /// <summary>화면 전체를 한 색으로 덮는다 (창 뒤 어둡게 · 방 바탕) — 그리고 나면 색은 흰색으로</summary>
        void Shade(Color c) { GUI.color = c; GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); GUI.color = Color.white; }
        /// <summary>창 한 장 — 바탕 + 2px 테 (확인 창 · 설정 · 1면 고르기) · 끝나면 색은 흰색</summary>
        void WinBox(Rect w, Color bg, Color edge) { GUI.color = bg; GUI.DrawTexture(w, white); Frame(w, edge, 2); }
        /// <summary>카드 아래 그림자 (오른쪽 4 · 아래 6) — 뽑기 카드 뒷면 · 장비 카드</summary>
        void CardShadow(Rect r, float a) { GUI.color = new Color(0, 0, 0, 0.45f * a); GUI.DrawTexture(new Rect(r.x + 4, r.y + 6, r.width, r.height), white); }
        /// <summary>종이 그림자 + 종이 한 장 (계약서)</summary>
        void PaperSheet(Rect r) { GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(new Rect(r.x + 6, r.y + 8, r.width, r.height), white); GUI.color = Color.white; GUI.DrawTexture(r, texPaper); }

        /// <summary>단추 · 게이지 뒤 둥근 빛 대신 — 바깥 1px 사각 테 두 겹 + 모서리 꺾쇠 (a = 세기 0~1 · 깜빡임은 부르는 쪽 · 사장님 「원 번짐 밤티」 11-22)</summary>
        void EdgeGlow(Rect r, Color c, float a)
        {
            if (a <= 0) return;
            Frame(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(c.r, c.g, c.b, a), 1);
            Frame(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), new Color(c.r, c.g, c.b, a * 0.4f), 1);
            float len = Mathf.Min(10, Mathf.Min(r.width, r.height) * 0.45f + 4);
            Brackets(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), new Color(Mathf.Lerp(c.r, 1, 0.3f), Mathf.Lerp(c.g, 1, 0.3f), Mathf.Lerp(c.b, 1, 0.3f), Mathf.Min(1, a * 1.6f)), len, 2);
        }
        void Frame(Rect r, Color c, float w)
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, w), white); GUI.DrawTexture(new Rect(r.x, r.yMax - w, r.width, w), white);
            GUI.DrawTexture(new Rect(r.x, r.y, w, r.height), white); GUI.DrawTexture(new Rect(r.xMax - w, r.y, w, r.height), white);
            GUI.color = Color.white;
        }
        /// <summary>둥근 비네트 대신 — 가장자리를 사각 띠로 어둡게 · 물들임 (겹치지 않는 네모 테 n 겹 · 바깥일수록 진함 · 모서리가 둥글게 번지지 않음 · c.a = 맨 바깥 세기 · band = 띠 폭 px · 11-22)</summary>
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
        /// <summary>작은 네모 1px 테 (항로 점 · 표시등 · 카운트다운) · 끝나면 색은 흰색</summary>
        void PixBox(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1), white); GUI.DrawTexture(new Rect(r.x, r.yMax - 1, r.width, 1), white); GUI.DrawTexture(new Rect(r.x, r.y + 1, 1, r.height - 2), white); GUI.DrawTexture(new Rect(r.xMax - 1, r.y + 1, 1, r.height - 2), white); GUI.color = Color.white; }
        /// <summary>도트 마름모 (c 가운데 · rad = 반지름 px · 1px 줄로 쌓음)</summary>
        void PixDiamond(Vector2 c, int rad, Color col)
        {
            GUI.color = col; float cx = Mathf.Round(c.x), cy = Mathf.Round(c.y);
            for (int dy = -rad; dy <= rad; dy++) { int hw = rad - Mathf.Abs(dy); GUI.DrawTexture(new Rect(cx - hw, cy + dy, hw * 2 + 1, 1), white); }
            GUI.color = Color.white;
        }

        bool Panel(Rect r, string label, string right, Color edge, bool clickable = true)   // 안에 단추가 있는 칸은 clickable = false (칸 전체 단추가 안쪽 클릭을 가로챈다)
        {
            bool hover = clickable && r.Contains(Mp);
            GUI.DrawTexture(r, texCard2);
            Frame(r, hover ? edge : new Color(0.14f, 0.2f, 0.28f), hover ? 2 : 1.5f);
            Lbl(new Rect(r.x + 9, r.y + 6, r.width - 18, 16), label, head);
            if (right != null) Lbl(new Rect(r.x + 9, r.y + 5, r.width - 18, 16), right, cost);
            return clickable && Bt(r, GUIContent.none, GUIStyle.none);
        }

        // ───────────────────────── 🔍 글자 잘림 검사
        // 글자는 모두 Lbl · 단추는 Bt 로 그린다 — GUI.Label · GUI.Button 과 똑같이 그리고, Probe 를 켜면(시험 때만)
        // 글자가 칸보다 넓거나 높아 잘리는 곳을 ProbeHits 에 모은다 (파일:줄 · 글 · 칸 크기 → 필요한 크기).
        /// <summary>📜 한 줄 칸에 글이 넘칠 때만 천천히 흐른다 — 1초 멈춤 → 오른쪽에서 왼쪽으로 끝까지 → 1초 멈춤 → 처음으로.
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
        // 🔤 유니티 wordWrap 은 한국어 낱말 가운데서 자른다(「값이 가 / 장 큼」) — 줄바꿈 꼴이면 그리기 전에 낱말 단위로 미리 접는다 · 이미 맞는 줄은 그대로
        /// <summary>구분점 「·」은 앞 낱말에 붙여 줄 머리로 내려가지 않게 (「…않는 곳 / · 드문드문」)</summary>
        static List<string> DotGlue(string para)
        {
            var words = new List<string>();
            foreach (var wd in para.Split(' ')) { if (words.Count > 0 && (wd == "·" || System.Text.RegularExpressions.Regex.Replace(wd, "<[^>]+>", "") == "·")) words[words.Count - 1] += " " + wd; else words.Add(wd); }
            return words;
        }
        /// <summary>한 문단을 낱말(띄어쓰기) 자리에서만 접어 sb 에 붙인다 — KWrap · AutoWrapK 가 같이 쓴다</summary>
        static void WrapPara(string para, GUIStyle st, float lim, System.Text.StringBuilder sb)
        {
            var lines = new List<string>(); string line = "";
            foreach (var word in DotGlue(para))
            {
                string t = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && st.CalcSize(new GUIContent(t)).x > lim) { lines.Add(line); line = word; }
                else line = t;
            }
            lines.Add(line);
            Widow(lines, l => st.CalcSize(new GUIContent(l)).x <= lim);
            sb.Append(string.Join("\n", lines));
        }
        static readonly Dictionary<(string, int, int, int, int), string> autoWrapCache = new Dictionary<(string, int, int, int, int), string>();   // 글 · 크기 · 폭 · 글꼴 · 굵기 (튜플 키 — 찾을 때마다 새 문자열이 안 생긴다)
        static GUIStyle autoWrapSt;
        static string AutoWrapK(string s, GUIStyle st, float w)
        {
            if (string.IsNullOrEmpty(s) || w < 40) return s;
            bool kor = false; foreach (char ch in s) if (ch >= '가' && ch <= '힣') { kor = true; break; }
            if (!kor) return s;
            var key = (s, st.fontSize, (int)w, st.font != null ? st.font.GetInstanceID() : 0, (int)st.fontStyle);
            if (autoWrapCache.TryGetValue(key, out var hit)) return hit;
            if (autoWrapSt == null) autoWrapSt = new GUIStyle { wordWrap = false, richText = true };
            autoWrapSt.font = st.font != null ? st.font : GUI.skin.font; autoWrapSt.fontSize = st.fontSize; autoWrapSt.fontStyle = st.fontStyle;   // 꼴에 글꼴이 없으면 그릴 때는 스킨 글꼴 — 같은 꼴로 재야 접은 줄을 유니티가 또 접지 않는다
            float lim = w * 0.97f - 2;
            var sb = new System.Text.StringBuilder();
            foreach (var para in s.Split('\n'))
            {
                if (sb.Length > 0) sb.Append('\n');
                if (autoWrapSt.CalcSize(new GUIContent(para)).x <= lim) { sb.Append(para); continue; }
                WrapPara(para, autoWrapSt, lim, sb);
            }
            if (autoWrapCache.Count > 3000) autoWrapCache.Clear();
            return autoWrapCache[key] = sb.ToString();
        }
        /// <summary>🔤 글자 아래 잘림 막기 — 글 전체가 &lt;size=N&gt; 안에 있으면 그 N 을 꼴 기본 크기로 잠깐 바꿔 그린다.
        /// 꼴 기본 크기(예 14)로 줄 높이를 재면 작은 글도 14 높이 줄을 차지해 큰 화면에서 칸 아래로 잘린다. 글 안 가장 큰 크기를 쓴다 · 태그 밖 글자가 있으면 0(그대로)</summary>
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
        static bool Bt(Rect r, string s, GUIStyle st) { int n = OuterSize(s), f0 = st.fontSize; if (n > 0 && f0 > n && st != GUIStyle.none) st.fontSize = n; if (Probe && st != GUIStyle.none) ProbeFit(r, s, st); bool hit = QaTry(r) ?? GUI.Button(r, s, st); st.fontSize = f0; return hit; }
        static bool Bt(Rect r, GUIContent c, GUIStyle st)
        {
            return QaTry(r) ?? GUI.Button(r, c, st);
        }
#if UNITY_EDITOR
        public static Vector2? QaScreen;   // 🧪 GPT 시험 플레이(배치 모드) — 가짜 마우스 이벤트 중 화면 픽셀 위치 (QaInput.cs · 배치 모드 IMGUI 는 진짜 커서만 따라간다)
        public static EventType QaType;   // 넣은 가짜 이벤트 종류 — 틀(Group · ScrollView) 안에선 진짜 커서가 밖이라 유니티가 Ignore 로 읽는다
        public static bool QaUsed;   // 가짜 이벤트를 단추가 받았음 (틀 안 Ignore 이벤트엔 Use() 가 안 먹어 따로 셈)
        static EventType Et => QaScreen == null ? Event.current.type : QaUsed ? EventType.Used : Event.current.type == EventType.Ignore ? QaType : Event.current.type;   // 마우스 이벤트 종류 — 평소엔 Event.current.type 그대로
        static EventType EtRaw => QaScreen != null ? QaType : Event.current.rawType;
        public static Vector2 QaOff;   // 맨 위(행렬 · 틀 없음)에서 잰 GUIToScreenPoint(0) — 화면 픽셀을 지금 틀 · 배율 안 좌표로 바꿀 때 씀
        static Vector2 Mp => QaScreen == null ? Event.current.mousePosition : GUIUtility.ScreenToGUIPoint(QaScreen.Value + QaOff);   // 마우스 위치 — 평소엔 Event.current.mousePosition 그대로
        static bool? QaTry(Rect r)
        {
            if (QaScreen == null) return null;
            var e = Event.current; if (!GUI.enabled || !r.Contains(Mp)) return false;
            if (Et == EventType.MouseDown) { e.Use(); QaUsed = true; return false; }
            if (Et == EventType.MouseUp) { e.Use(); QaUsed = true; return true; }
            return false;
        }
#else
        static Vector2 Mp => Event.current.mousePosition;   // 마우스 위치
        static bool? QaTry(Rect r) => null;
        static EventType Et => Event.current.type;   // 마우스 이벤트 종류
        static EventType EtRaw => Event.current.rawType;
#endif
        /// <summary>🔍 글이 바깥 상자(이름표 · 띠)를 벗어나는지 — 칸은 넉넉해도 상자 밖으로 나가 잘려 보이는 것까지</summary>
        static void ProbeIn(Rect box, Rect r, string s, GUIStyle st)
        {
            if (!Probe || string.IsNullOrEmpty(s) || Event.current == null || Event.current.type != EventType.Repaint) return;
            var sz = st.CalcSize(new GUIContent(s)); string why = null;
            float x0 = st.alignment == TextAnchor.UpperCenter || st.alignment == TextAnchor.MiddleCenter || st.alignment == TextAnchor.LowerCenter ? r.center.x - sz.x / 2 : st.alignment == TextAnchor.UpperRight || st.alignment == TextAnchor.MiddleRight || st.alignment == TextAnchor.LowerRight ? r.xMax - sz.x : r.x;
            if (x0 < box.x - 2 || x0 + sz.x > box.xMax + 2) why = "box w " + box.width.ToString("0") + "→" + (sz.x + (x0 - box.x)).ToString("0");
            else if (r.y + Mathf.Min(sz.y, r.height) > box.yMax + 2) why = "box h " + box.height.ToString("0") + "→" + (r.y + Mathf.Min(sz.y, r.height) - box.y).ToString("0");
            if (why == null) return;
            ProbeAdd(new System.Diagnostics.StackTrace(true).GetFrame(1), s, why);
        }
        /// <summary>🔍 잘린 곳 한 줄 기록 (파일:줄 · 까닭 · 글 앞 50자) — 같은 곳 · 같은 글은 한 번만</summary>
        static void ProbeAdd(System.Diagnostics.StackFrame f, string s, string why)
        {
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
            if (why == null && Loc.En && !s.Contains("한국어") && !s.Contains("Language")) foreach (char ch in s) if (ch >= 0xAC00 && ch <= 0xD7A3) { why = "한글"; break; }   // 영어 화면에 섞인 한국어도 같이 (「Miner가 부서졌다」)
            if (why == null) return;
            ProbeAdd(new System.Diagnostics.StackTrace(true).GetFrame(2), s, why);
        }
    }
}
