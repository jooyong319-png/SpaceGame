using UnityEngine;
using SalvageRun.Orbit.Sim;
using Card = SalvageRun.Orbit.Sim.SweepSim.SkillCard;
using CSt = SalvageRun.Orbit.Sim.SweepSim.CardSt;

namespace SalvageRun.Orbit
{
    // 🃏 스킬 창 — 카드 상태 · 이름 · 잠긴 이유 · 글 접기 · 한 줄 줄임 · 효과 한 줄 · 그리기 도구
    public partial class SweepHud
    {
        // ───────────────────────── 상태 · 글
        (CSt st, int n) SkState(Card c)
        {
            if (skStFrame != Time.frameCount) { skSt.Clear(); skStFrame = Time.frameCount; }
            if (!skSt.TryGetValue(c, out var v)) { var st = sim.CardStatus(c, out int n); skSt[c] = v = (st, n); }
            return v;
        }
        /// <summary>카드가 지금 보이는 상태 — 묶음에서 고른 줄이 있으면 그 줄</summary>
        CSt SkCardSt(Card c, int n) => n >= 0 ? sim.NodeCardSt(n) : SkState(c).st;
        static string SkPlain(string s) { if (string.IsNullOrEmpty(s)) return s; int i = 0; while (i < s.Length && !char.IsLetterOrDigit(s[i])) i++; return s.Substring(i).Trim(); }   // ◆ ★ ✦ 머리 표시 빼기
        string SkNodeName(int n) { var s = SkPlain(sim.NodeName(n)); var f = Loc.T("주포 형태 · "); if (s.StartsWith(f)) return s.Substring(f.Length); const string fk = "주포 형태 · "; if (s.StartsWith(fk)) return Loc.T(s.Substring(fk.Length)); return s; }   // 형태 이름은 두 조각을 이어 만들어 영어에서도 한국어로 남는다 — 뒤 조각만 번역
        string SkTitle(Card c)
        {
            if (c.title == "응용" && c.nodes.Count > 0) { var b = SkNodeName(SweepSim.NodeAt(SweepSim.Nodes[c.nodes[0]].id.Substring(0, SweepSim.Nodes[c.nodes[0]].id.Length - 2))); return b + " " + Loc.T("응용"); }   // 「궤도 포격 응용」
            if (c.title != null) return Loc.T(c.title);
            return SkNodeName(c.nodes[0]);
        }
        string SkDesc(Card c, int n)
        {
            int d = n >= 0 ? n : c.nodes.Count > 0 ? c.nodes[0] : -1;
            return d < 0 ? "" : sim.NodeDesc(d).Split('\n')[0];
        }
        /// <summary>상태 한 줄의 값 — 가격 · 부족액 · 코어 · 도착할 행성 · 먼저 살 카드</summary>
        string SkStVal(Card c, CSt st, int n, out string lab)
        {
            lab = Loc.T(SkStKo[(int)st]);
            switch (st)
            {
                case CSt.Buy: return KNum.ShortDec(sim.TileCost(n)) + " " + Loc.T("오르브");
                case CSt.Cash: return KNum.ShortDec(System.Math.Ceiling(sim.TileCost(n) - sim.S.cash)) + " " + Loc.T("오르브");
                case CSt.Core: return Loc.T("코어") + " " + sim.S.keys + "/1";
                case CSt.Done: return n >= 0 ? "Lv " + sim.S.lv[n] + "/" + SweepSim.Nodes[n].max : "Lv " + sim.CardLv(c) + "/" + sim.CardMax(c);
                case CSt.Planet:   // 11-22 잠긴 이유는 「행성 이름에서 열림」 하나로 (묶음 제목 「다른 행성에서 열림」과 같은 꼴 · 관문을 부수면 그 행성으로 간다)
                    if (n < 0) return Loc.T("잠김");
                    if (SweepSim.EndlessNode(n)) return Loc.T("무한 궤도");
                    if (SweepSim.Ring4(SweepSim.Nodes[n].id) && sim.Lv("p_jup") <= 0) return SweepSim.ZoneName[SweepSim.RankOf(SweepSim.OJupiter)];
                    if (sim.NextZone(n) <= sim.ZoneOpen && sim.FormBillLocked(n)) { lab = Loc.T("할부 잠금"); return SweepSim.Bills[SweepSim.FormBill - 1].t; }   // 행성은 왔는데 할부가 막음
                    if (sim.NextZone(n) <= sim.ZoneOpen && sim.CapLocked(n)) return Loc.T("관문 파괴");
                    return SweepSim.ZoneName[Mathf.Min(SweepSim.LastRank, sim.NextZone(n))];
            }
            if (n < 0) return Loc.T("주포 형태");                                    // 형태 전용 카드 — 아직 형태를 안 골랐다
            var id = SweepSim.Nodes[n].id;
            if (sim.State(n) == NodeSt.Locked)
            {
                if (SweepSim.IsWeaponNode(id) && sim.WeaponFull) { lab = Loc.T("보유 한도"); return Loc.T("보조 무기") + " " + sim.OwnedWeapons + "/" + sim.WeaponMax; }
                if (sim.FormBillLocked(n)) { lab = Loc.T("할부 잠금"); return SweepSim.Bills[SweepSim.FormBill - 1].t; }
                if (sim.TreeLocked(n)) return id == "m3_awk" || id == "m3_core" || id == "mg_omen" || id == "mg_echo" ? Loc.T("형태 각성") : SweepSim.IsForm(id) ? Loc.T("다른 형태 선택") : Loc.T("주포 형태");
                if (id == "r_spare") return Loc.T("둘째 회사");
                return Loc.T("잠김");
            }
            if (id == "w_slot2" && !sim.AnyWeapon) return Loc.T("보조 무기 1개");
            int b = SkBlocker(n, out int need);
            return b < 0 ? Loc.T("앞 칸") : SkNodeName(b) + " Lv " + need;   // 11-22 「연료 탱크 필요」 → 「연료 탱크 Lv 1 필요」 (몇 단계인지 늘 적는다)
        }
        /// <summary>잠긴 이유 한 줄 — 「유로파에서 열림」 「충전 레이저 3 필요」 「코어 1개 필요」 (코어 · 부모 · 행성 잠금 모두 이 꼴)</summary>
        string SkWhy(Card c, CSt st, int n)
        {
            string v = SkStVal(c, st, n, out string lab);
            switch (st)
            {
                case CSt.Core: return string.Format(Loc.T("{0} 필요"), Loc.T("코어 1개"));
                case CSt.Planet: return lab == Loc.T("할부 잠금") ? string.Format(Loc.T("{0} 납부 필요"), v) : v == Loc.T("관문 파괴") ? Loc.T("관문 파괴 후 열림") : v == Loc.T("잠김") ? v : string.Format(Loc.T("{0}에서 열림"), v);
            }
            if (lab == Loc.T("보유 한도")) return Loc.T("보조 무기 칸 가득");
            if (lab == Loc.T("할부 잠금")) return string.Format(Loc.T("{0} 납부 필요"), v);
            if (v == Loc.T("잠김") || v == Loc.T("다른 형태 선택")) return v;
            return string.Format(Loc.T("{0} 필요"), v);
        }
        /// <summary>노드를 막는 앞 노드 (State 의 Hidden 조건 그대로) · need = 필요한 단계</summary>
        int SkBlocker(int n, out int need)
        {
            need = 1; var nd = SweepSim.Nodes[n];
            foreach (var p in nd.par) { int q = SweepSim.NodeAt(p); if (q >= 0 && sim.S.lv[q] <= 0) return q; }
            if (SweepSim.Layout.TryGetValue(nd.id, out var pl) && pl.par != "R") { int q = SweepSim.NodeAt(pl.par); if (q >= 0) { int t = SweepSim.TileLv(q, pl.tile); if (sim.S.lv[q] < t) { need = t; return q; } } }
            return -1;
        }
        /// <summary>size 글자로 폭 w 에 접기 · lines 줄 넘으면 끝을 … (마지막 수단 — 효과 글은 SkShortOf 로 먼저 줄인다)</summary>
        string SkWrapN(string s, int size, float w, int lines, bool bold = false)
        {
            if (string.IsNullOrEmpty(s)) return s;
            string key = s + "|" + size + "|" + (int)w + "|" + lines + (bold ? "b" : "") + (Loc.En ? "e" : "k");
            if (skWrapCache.TryGetValue(key, out var r)) return r;
            if (skWrapCache.Count > 800) skWrapCache.Clear();
            var all = SkWrapAll(s, size, w, bold);
            var ls = all.Split('\n');
            if (ls.Length > lines) { ls[lines - 1] = ls[lines - 1].TrimEnd() + "…"; all = string.Join("\n", ls, 0, lines); }
            return skWrapCache[key] = all;
        }
        /// <summary>띄어쓰기 자리에서 접기 — 그리는 꼴(skL · 같은 크기 · 굵기)로 재서 그릴 때 줄이 넘치지 않는다</summary>
        string SkWrapAll(string s, int size, float w, bool bold = false)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var para in s.Split('\n'))
            {
                if (sb.Length > 0) sb.Append('\n');
                string line = "";
                foreach (var word in para.Split(' '))
                {
                    if (word.Length == 0) continue;
                    string t = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && SkW(t, size, bold) > w - 2) { sb.Append(line).Append('\n'); line = word; } else line = t;
                }
                sb.Append(line);
            }
            return sb.ToString();
        }
        int SkLines(string s, int size, float w, bool bold = false) => string.IsNullOrEmpty(s) ? 0 : SkWrapAll(s, size, w, bold).Split('\n').Length;
        float SkW(string s, int size = 14, bool bold = false) => skL.CalcSize(new GUIContent("<size=" + size + ">" + (bold ? "<b>" + s + "</b>" : s) + "</size>")).x;
        static string Col(string hex, string s) => "<color=#" + hex + ">" + s + "</color>";
        void SkStyles()
        {
            if (skL != null) return;
            skL = new GUIStyle(label) { fontSize = 14, wordWrap = false, clipping = TextClipping.Clip, alignment = TextAnchor.UpperLeft };
            skC = new GUIStyle(skL) { alignment = TextAnchor.MiddleCenter }; skR = new GUIStyle(skL) { alignment = TextAnchor.UpperRight }; skLM = new GUIStyle(skL) { alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Overflow };
        }
        void SkFill(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, white); GUI.color = Color.white; }
        void SkRect(Rect r, Color bg, Color edge, float w = 1) { SkFill(r, bg); if (w > 0) Frame(r, edge, w); }
        void SkDash(Rect r, Color c)
        {
            GUI.color = c; float d = 5, g = 4;
            for (float x = r.x; x < r.xMax; x += d + g) { float l = Mathf.Min(d, r.xMax - x); GUI.DrawTexture(new Rect(x, r.y, l, 1), white); GUI.DrawTexture(new Rect(x, r.yMax - 1, l, 1), white); }
            for (float y = r.y; y < r.yMax; y += d + g) { float l = Mathf.Min(d, r.yMax - y); GUI.DrawTexture(new Rect(r.x, y, 1, l), white); GUI.DrawTexture(new Rect(r.xMax - 1, y, 1, l), white); }
            GUI.color = Color.white;
        }
        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

        // ───────────────────────── 효과 한 줄 「피해 12 → 15」
        /// <summary>단계 l 의 효과 글 (Val) — 따로 없는 칸(단계 숫자 · 켜짐 · 잠김)은 null</summary>
        string SkEff(string id, int l)
        {
            if (l <= 0) return null;
            var v = Val(id, l);
            if (string.IsNullOrEmpty(v) || v == l.ToString() || v == Loc.T("켜짐") || v == Loc.T("꺼짐") || v == Loc.T("잠김") || v == Loc.T("없음") || v == Loc.T("각성!") || v == Loc.T("무기 효과 열림")) return null;
            return v.Trim();
        }
        /// <summary>설명 첫 줄을 lines 줄 안으로 — 「 · 」 「(」 「.」 「,」 앞에서 끊어 짧게 (말줄임 없이)</summary>
        string SkShortOf(string d, float w, int lines)
        {
            if (string.IsNullOrEmpty(d)) return d;
            d = d.Trim();
            if (SkLines(d, 14, w) <= lines) return d;
            string best = null;
            foreach (var sep in new[] { " · ", " (", "(", ". ", ", ", ": ", "; ", " — " })
            {
                int i = d.IndexOf(sep); if (i < 3) continue;
                var s = d.Substring(0, i).TrimEnd('.', ' ', ',', ':', ';');
                int op = s.LastIndexOf('('); if (op >= 0 && s.IndexOf(')', op) < 0) s = s.Substring(0, op).TrimEnd(' ', '·');   // 괄호를 열어 둔 채 끊지 않게
                if (sep == ": " && i + 2 < d.Length && SkLines(d.Substring(i + 2), 14, w) <= lines && (best == null || d.Length - i - 2 > best.Length)) best = d.Substring(i + 2);   // 「조건: 효과」 — 효과 쪽
                if (s.Length < 3) continue; if (SkLines(s, 14, w) <= lines && (best == null || s.Length > best.Length)) best = s;
            }
            return best ?? d;
        }
        /// <summary>「머리 a → b」 — 같은 머리(「피해 」)는 한 번만 · 한 줄에 안 들면 두 줄 · 그래도 안 들면 null</summary>
        string SkArrow(string a, string b, float w, int lines)
        {
            int sp = 0; for (int k = 0; k < a.Length && k < b.Length && a[k] == b[k]; k++) if (a[k] == ' ') sp = k + 1;
            string head = a.Substring(0, sp), ta = a.Substring(sp), tb = b.Substring(sp);
            string one = head + ta + " " + Col(HDim, "→") + " " + tb;
            if (SkW(one) <= w - 2) return one;
            if (lines < 2) return null;
            string l1 = head + ta, l2 = Col(HDim, "→") + " " + tb;
            if (SkW(l1) <= w - 2 && SkW(l2) <= w - 2) return l1 + "\n" + l2;
            return null;
        }
        string SkFxBody(Card c, int n, float w, int lines)
        {
            string Desc(string d) { int l2 = Mathf.Min(2, lines); var s = SkShortOf(d, w, l2); if (SkLines(s, 14, w) > l2) s = SkShortOf(d, w, lines); return SkWrapN(s, 14, w, lines); }   // 두 줄 안으로 줄여 보고 · 안 되면 세 줄까지
            if (n < 0) return Desc(SkDesc(c, n));
            var id = SweepSim.Nodes[n].id; int lv = sim.S.lv[n], mx = SweepSim.Nodes[n].max;
            string a = SkEff(id, lv), b = null;
            if (id == "c_fuel") { if (a != null) a = Loc.T("연료") + " " + a; }   // 「+3% → +6%」만으론 무엇이 느는지 안 보였다
            if (lv < mx)
            {
                b = SkEff(id, SweepSim.PurchaseLevelAt(n, lv));
                if (b != null && id == "c_fuel") b = Loc.T("연료") + " " + b;
                if (b != null && id == "w_slot2") { var bb = Loc.T("보조 무기") + " " + b; if (SkLines(bb, 14, w) <= lines) b = bb; }   // 11-22 「발동률 ×1.5」만으론 무엇의 발동인지 안 보였다
                if (a != null && b != null && a != b) { var t = SkArrow(a, b, w, lines); if (t != null) return t; }
            }
            else if (a != null && SkLines(a, 14, w) <= lines) return SkWrapN(a, 14, w, lines);
            var ds = Desc(sim.NodeDesc(n).Split('\n')[0]);
            if (ds != null && ds.EndsWith("…") && b != null && SkLines(b, 14, w) <= lines) return SkWrapN(b, 14, w, lines);   // 11-22 설명이 잘리면 다음 단계 값이라도 (「무기 공명」 → 「발동률 ×1.5」)
            return ds;
        }
        /// <summary>size 글자 한 줄로 폭 w 안에 — 넘치면 끝을 … (칸 이름 · 설명 띠)</summary>
        string SkEllip(string s, int size, float w, bool bold)
        {
            if (string.IsNullOrEmpty(s) || SkW(s, size, bold) <= w) return s;
            string key = "E|" + s + "|" + size + "|" + (int)w + (bold ? "b" : "") + (Loc.En ? "e" : "k");
            if (skWrapCache.TryGetValue(key, out var r)) return r;
            if (skWrapCache.Count > 800) skWrapCache.Clear();
            int lo = 0, hi = s.Length;
            while (lo < hi) { int m = (lo + hi + 1) / 2; if (SkW(s.Substring(0, m).TrimEnd() + "…", size, bold) <= w) lo = m; else hi = m - 1; }
            return skWrapCache[key] = s.Substring(0, lo).TrimEnd(' ', '·', ',') + "…";
        }
        /// <summary>색 꼬리표가 든 글 — 들면 그대로 · 넘치면 꼬리표를 빼고 줄인다</summary>
        string SkEllipRich(string s, int size, float w)
        {
            if (string.IsNullOrEmpty(s) || SkW(s, size) <= w) return s;
            return SkEllip(System.Text.RegularExpressions.Regex.Replace(s, "<[^>]+>", ""), size, w, false);
        }
    }
}
