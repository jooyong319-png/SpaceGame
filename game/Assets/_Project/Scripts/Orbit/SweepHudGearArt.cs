using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🎒 장비 화면 — 아이콘 · 얇은 테두리 · 선 연출 (원형 빛 · 고리 없음 11-22)
    public partial class SweepHud
    {
        // ───────────────────────── 그림
        static readonly string[] GIcoMain = { "gun_harpoon", "gun_tesla", "gun_missile", "gun_frost", "gun_clus", "gun_laser" };
        static readonly string[] GIcoSub = { "sub_orb", "sub_whip", "sub_vac", "sub_mine", "sub_holo", "sub_mag", "sub_rail" };
        static readonly Dictionary<string, Texture2D> gTex = new Dictionary<string, Texture2D>();
        static readonly int[] gPartIco = { -2, -2, -2, -2, -2 };
        static Texture2D GTex(string n)
        {
            return ResTex(gTex, n, "gear/", true);
        }
        string GTileName(GearItem it, float width, string hex = "d2dbe8", bool bold = false)   // 11-22 칸 이름 대비 올림 (b5bfcc)
        {
            string name = GName(it);
            string Mark(string value) => bold ? "<b>" + Col(hex, value) + "</b>" : Col(hex, value);
            string shown = Fit(Mark(name), bold ? 14 : 11, width, skC, 8);
            if (skC.CalcSize(new GUIContent(shown)).x <= width) return shown;
            for (int n = name.Length - 1; n >= 0; n--)
            {
                shown = "<size=8>" + Mark(name.Substring(0, n).TrimEnd() + "…") + "</size>";
                if (skC.CalcSize(new GUIContent(shown)).x <= width) return shown;
            }
            return "<size=8>" + Mark("…") + "</size>";
        }
        string GFitPlain(string value, string hex, int size, float width, GUIStyle style, int min = 9, bool bold = false)
        {
            string Mark(string text) => bold ? "<b>" + Col(hex, text) + "</b>" : Col(hex, text);
            string shown = Fit(Mark(value), size, width, style, min);
            if (style.CalcSize(new GUIContent(shown)).x <= width) return shown;
            while (value.Length > 0)
            {
                value = value.Substring(0, value.Length - 1);
                shown = "<size=" + min + ">" + Mark(value + "…") + "</size>";
                if (style.CalcSize(new GUIContent(shown)).x <= width) return shown;
            }
            return "";
        }
        string GTileNameTwo(GearItem it, float width)
        {
            string name = GName(it);
            if (skC.CalcSize(new GUIContent("<size=11>" + name + "</size>")).x <= width) return GTileName(it, width);
            for (int cut = name.LastIndexOf(' '); cut > 0; cut = name.LastIndexOf(' ', cut - 1))
            {
                string first = name.Substring(0, cut).TrimEnd(), rest = name.Substring(cut + 1).TrimStart();
                if (skC.CalcSize(new GUIContent("<size=10>" + first + "</size>")).x <= width && skC.CalcSize(new GUIContent("<size=10>" + rest + "</size>")).x <= width)
                    return "<size=10>" + Col("d2dbe8", first + "\n" + rest) + "</size>";
            }
            return GTileName(it, width);
        }
        /// <summary>꺾쇠 길이 — 큰 카드 12px · 작은 카드는 비율로 줄여 최소 6</summary>
        static float GBracketLen(Rect r) => Mathf.Round(Mathf.Clamp(12f * Mathf.Min(r.width / 226f, r.height / 300f), 6, 12));
        /// <summary>카드 테두리 — 1px 등급색 선(35%) + 모서리 꺾쇠(85%) · 영웅 점 2 · 전설 점 3 · 전설 꺾쇠만 숨쉼 (11-22 사장님 「테마랑 안 맞음 · 더 얇게」 → 1안 확정)</summary>
        void GCardFrame(Rect r, int rr, float a, float k, float now)
        {
            if (r.width < 4 || r.height < 4) return;
            var rc = RarCol[rr]; var c0 = GUI.color;
            Frame(r, new Color(rc.r, rc.g, rc.b, (rr == 3 ? 0.8f : 0.62f) * a), 1);   // GPT 검수: 35% 는 어두운 화면에서 카드가 묻혔다 (11-22)
            float len = Mathf.Min(GBracketLen(r), r.width * 0.45f), th = r.width >= 180 || rr == 3 ? 2 : 1;
            float p = rr == 3 && !reduceMotion ? 0.82f + 0.18f * Mathf.Sin(now * 2.2f) : 1;
            Brackets(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), new Color(rc.r, rc.g, rc.b, p * a), len, th);
            GCornerDots(r, rr, len, new Color(rc.r, rc.g, rc.b, p * a));
            GUI.color = c0;
        }
        // ───────────────────────── 무지개 1px 선 (영웅 · 전설 기대감 · 둘이 똑같이 보임 11-22 사장님)
        const float GRainCyc = 2.6f;   // 색이 한 바퀴 도는 시간 (초)
        float GRainPhase => reduceMotion ? 0 : Time.unscaledTime / GRainCyc;   // 움직임 줄이기면 멈춘 그라데이션
        /// <summary>채도 낮춘 무지개 색 (남색 화면에 맞게 · h 0~1 반복)</summary>
        static Color GRainCol(float h, float a, float s = 0.58f) { var c = Color.HSVToRGB(((h % 1f) + 1f) % 1f, s, 1f); c.a = a; return c; }   // s 낮을수록 밝게 (흰빛 섞임)
        /// <summary>둘레를 따라 흐르는 밝은 무지개 띠 조각 (head 에서 뒤로 len · 가운데가 가장 밝고 양끝 흐림)</summary>
        void GRainBand(Rect r, float head, float len, float th, float a, float sat = 0.38f)
        {
            float per = 2 * (r.width + r.height); if (per <= 0 || len <= 0) return;
            const int seg = 16; float ph = GRainPhase;
            for (int i = 0; i < seg; i++)
            {
                float d0 = head - len * (i + 1) / seg, d1 = head - len * i / seg, fa = Mathf.Sin((i + 0.5f) / seg * Mathf.PI);
                float dd = ((d0 % per) + per) % per, ee = dd + (d1 - d0);
                GUI.color = GRainCol(dd / per - ph, a * (0.4f + 0.6f * fa), sat);
                if (ee <= per) GEdgeSeg(r, dd, ee, th); else { GEdgeSeg(r, dd, per, th); GEdgeSeg(r, 0, ee - per, th); }
            }
            GUI.color = Color.white;
        }
        /// <summary>무지개 뒷면 — 2~3초마다 테 위 네모 픽셀 2~3개가 차례로 반짝 (카드마다 박자 다름)</summary>
        void GRainSparks(Rect r, float a)
        {
            if (reduceMotion || r.width < 40) return;
            int seed = Mathf.RoundToInt(r.center.x);   // 뒤집히며 폭이 줄어도 가운데는 그대로
            float cyc = 2.2f + 0.8f * ((seed * 7 & 15) / 15f), now = Time.unscaledTime + (seed % 13) * 0.19f;
            int bi = Mathf.FloorToInt(now / cyc); float bt = now - bi * cyc; if (bt > 0.5f) return;
            float per = 2 * (r.width + r.height), s = r.width >= 180 ? 3 : 2; int cnt = 2 + ((bi + seed) & 1);
            for (int j = 0; j < cnt; j++)
            {
                float age = bt - j * 0.09f; if (age < 0 || age > 0.22f) continue;
                int h = ((bi * 131 + j * 977 + seed * 31) & 0x7fffffff) % 1000;
                float pos = per * h / 1000f; Vector2 p = GPerim(r, pos);
                GUI.color = GRainCol(pos / per - GRainPhase, a * (1 - age / 0.22f), 0.3f);
                GUI.DrawTexture(new Rect(Mathf.Round(p.x - s / 2), Mathf.Round(p.y - s / 2), s, s), white);
            }
            GUI.color = Color.white;
        }
        /// <summary>테 둘레에서 바깥으로 튀는 네모 픽셀 (age = 경과초 · n 개 · dist = 최대 거리 px)</summary>
        void GPixBurst(Rect r, Color c, float age, int n, float dist, float life, int seed)
        {
            if (reduceMotion || age < 0 || n <= 0) return;
            float per = 2 * (r.width + r.height);
            for (int i = 0; i < n; i++)
            {
                int h = ((i + 1) * 2654435 + seed * 977) & 1023;
                float ag = age - (h % 5) * 0.015f, lf = life * (0.75f + 0.25f * ((h % 7) / 6f)); if (ag < 0 || ag > lf) continue;
                float q = ag / lf, e = 1 - (1 - q) * (1 - q), d = per * (i + (h % 100) / 200f) / n;
                Vector2 p = GPerim(r, d), nv = GPerimN(r, d);
                float dd = dist * (0.55f + 0.45f * ((h % 11) / 10f)) * e, s = i % 3 == 0 ? 3 : 2;
                GUI.color = new Color(Mathf.Lerp(c.r, 1, 0.35f), Mathf.Lerp(c.g, 1, 0.35f), Mathf.Lerp(c.b, 1, 0.35f), 1 - q * q);
                GUI.DrawTexture(new Rect(Mathf.Round(p.x + nv.x * dd - s / 2), Mathf.Round(p.y + nv.y * dd - s / 2), s, s), white);
            }
            GUI.color = Color.white;
        }
        /// <summary>가는 직선 빛줄 — p 에서 dir(가로 · 세로 한쪽) 으로 뻗음 · 시작 쪽 2px · 끝으로 갈수록 1px 흐림 (q 0~1)</summary>
        void GRay(Vector2 p, Vector2 dir, float len, Color col, float q, float a = 1)
        {
            if (q < 0 || q > 1 || len < 2 || a <= 0) return;
            float g = Mathf.Clamp01(q / 0.3f), L = len * (reduceMotion ? 1 : 1 - (1 - g) * (1 - g)), fa = (1 - q) * a;
            float px = Mathf.Round(p.x), py = Mathf.Round(p.y);
            const int seg = 8;
            for (int i = 0; i < seg; i++)
            {
                float s0 = Mathf.Round(L * i / seg), s1 = Mathf.Round(L * (i + 1) / seg), k = 1 - i / (float)seg, th = i < 3 ? 2 : 1; if (s1 <= s0) continue;
                GUI.color = new Color(Mathf.Lerp(col.r, 1, 0.3f * k), Mathf.Lerp(col.g, 1, 0.3f * k), Mathf.Lerp(col.b, 1, 0.3f * k), fa * (0.2f + 0.8f * k));
                var rr = dir.x != 0 ? new Rect(dir.x > 0 ? px + s0 : px - s1, py - (th > 1 ? 1 : 0), s1 - s0, th) : new Rect(px - (th > 1 ? 1 : 0), dir.y > 0 ? py + s0 : py - s1, th, s1 - s0);
                GUI.DrawTexture(rr, white);
            }
            GUI.color = Color.white;
        }
        /// <summary>둘레 d0~d1 구간 (Frame 과 같은 안쪽 자리 · 왼쪽 위에서 시계 방향)</summary>
        void GEdgeSeg(Rect r, float d0, float d1, float th)
        {
            float w = r.width, h = r.height; float[] st = { 0, w, w + h, 2 * w + h, 2 * w + 2 * h };
            for (int e = 0; e < 4; e++)
            {
                float a0 = Mathf.Max(d0, st[e]), a1 = Mathf.Min(d1, st[e + 1]); if (a1 <= a0) continue;
                float u0 = a0 - st[e], u1 = a1 - st[e];
                if (e == 0) GUI.DrawTexture(new Rect(r.x + u0, r.y, u1 - u0, th), white);
                else if (e == 1) GUI.DrawTexture(new Rect(r.xMax - th, r.y + u0, th, u1 - u0), white);
                else if (e == 2) GUI.DrawTexture(new Rect(r.xMax - u1, r.yMax - th, u1 - u0, th), white);
                else GUI.DrawTexture(new Rect(r.x, r.yMax - u1, th, u1 - u0), white);
            }
        }
        /// <summary>둘레 d0~d1 을 무지개로 (d 는 음수 · 한 바퀴 넘어도 됨) · 색은 둘레 위치 + 시간으로 흐름</summary>
        void GRainLine(Rect r, float d0, float d1, float th, float a, float sat = 0.58f)
        {
            float per = 2 * (r.width + r.height); if (per <= 0 || d1 <= d0) return;
            float step = Mathf.Max(4, per / 96f), ph = GRainPhase;
            for (float d = d0; d < d1; d += step)
            {
                float e = Mathf.Min(d + step, d1), dd = ((d % per) + per) % per, ee = dd + (e - d);
                GUI.color = GRainCol(dd / per - ph, a, sat);
                if (ee <= per) GEdgeSeg(r, dd, ee, th); else { GEdgeSeg(r, dd, per, th); GEdgeSeg(r, 0, ee - per, th); }
            }
            GUI.color = Color.white;
        }
        /// <summary>모서리 꺾쇠 넷을 무지개로 (Brackets 와 같은 자리)</summary>
        void GRainBrackets(Rect r, float len, float th, float a, float sat = 0.58f)
        {
            float w = r.width, h = r.height; float[] cs = { 0, w, w + h, 2 * w + h };
            foreach (var c in cs) GRainLine(r, c - len, c + len, th, a, sat);
        }
        /// <summary>가로 1px 무지개 선 (상자 뚜껑 틈)</summary>
        void GRainH(float x, float y, float w, float th, float a)
        {
            float step = Mathf.Max(3, w / 48f), ph = GRainPhase;
            for (float u = 0; u < w; u += step) { GUI.color = GRainCol(u / w * 0.8f - ph, a); GUI.DrawTexture(new Rect(x + u, y, Mathf.Min(step, w - u), th), white); }
            GUI.color = Color.white;
        }
        /// <summary>등급 점 — 왼쪽 위 · 오른쪽 아래 꺾쇠 옆 (영웅 2 · 전설 3)</summary>
        void GCornerDots(Rect r, int rr, float len, Color c)
        {
            int n = rr == 3 ? 3 : rr == 2 ? 2 : 0; if (n == 0 || r.width < len * 2 + 20) return;
            float d = r.width >= 180 ? 2 : 1, step = d + 2;
            GUI.color = c;
            for (int i = 0; i < n; i++)
            {
                GUI.DrawTexture(new Rect(r.x - 1 + len + 3 + i * step, r.y - 1, d, d), white);
                GUI.DrawTexture(new Rect(r.xMax + 1 - len - 3 - i * step - d, r.yMax + 1 - d, d, d), white);
            }
            GUI.color = Color.white;
        }
        /// <summary>영웅 · 전설 카드 — 짧은 등급색 수평 스캔선이 위에서 아래로 · 테 위 픽셀이 드물게 깜빡 (글자 밑에 깔림 · 원형 빛 대신)</summary>
        void GRarScan(Rect r, int rr, float a, float now)
        {
            if (rr < 2 || reduceMotion || r.width < 40) return;
            var rc = RarCol[rr]; float cyc = rr == 3 ? 2.6f : 3.4f, q = (now % cyc) / cyc;
            if (q < 0.7f)
            {
                float y = r.y + 4 + (r.height - 8) * (q / 0.7f), sw = r.width * 0.34f;
                int lap = Mathf.FloorToInt(now / cyc); float sx = r.x + 4 + (r.width - 8 - sw) * (((lap * 37) % 10) / 9f);
                float fa = Mathf.Clamp01(q / 0.08f) * Mathf.Clamp01((0.7f - q) / 0.12f) * (rr == 3 ? 0.32f : 0.22f) * a;
                GUI.color = new Color(rc.r, rc.g, rc.b, fa * 0.45f); GUI.DrawTexture(new Rect(sx, y, sw, 1), white);
                GUI.color = new Color(rc.r, rc.g, rc.b, fa); GUI.DrawTexture(new Rect(sx + sw * 0.2f, y, sw * 0.6f, 1), white);
            }
            float bc = rr == 3 ? 0.9f : 1.5f; int bi = Mathf.FloorToInt(now / bc); float bq = (now % bc) / bc;
            if (bq < 0.14f)
            {   // 드문 픽셀 점멸 — 테 위 아무 자리
                int h = (bi * 73 + rr * 19) % 400; float per = (r.width + r.height) * 2, pos = per * h / 400f;
                Vector2 pt = GPerim(r, pos); float s = r.width >= 180 ? 2 : 1;
                GUI.color = new Color(Mathf.Lerp(rc.r, 1, 0.4f), Mathf.Lerp(rc.g, 1, 0.4f), Mathf.Lerp(rc.b, 1, 0.4f), (1 - bq / 0.14f) * a);
                GUI.DrawTexture(new Rect(pt.x - s / 2, pt.y - s / 2, s, s), white);
            }
            GUI.color = Color.white;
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
        /// <summary>테 둘레 위 한 점의 바깥 방향 (위 · 오른쪽 · 아래 · 왼쪽 변)</summary>
        static Vector2 GPerimN(Rect r, float d)
        {
            float w = r.width, h = r.height, per = 2 * (w + h); d = ((d % per) + per) % per;
            return d < w ? new Vector2(0, -1) : d < w + h ? new Vector2(1, 0) : d < 2 * w + h ? new Vector2(0, 1) : new Vector2(-1, 0);
        }
        /// <summary>테를 따라 빛이 한 바퀴 (t 0~1) · 지나간 모서리 픽셀이 순서대로 켜짐 · 끝나면 테 한 번 번쩍 (강화 · 돌파 · 합성 · 뒤집기 성공)</summary>
        void GTrace(Rect r, Color c, float t, float a = 1)
        {
            if (t < 0 || t > 1.5f || r.width < 8) return;
            float w = r.width, h = r.height, per = 2 * (w + h), head = Mathf.Clamp01(t) * per;
            float th = 2, cs = th + 2;   // 작은 카드도 2px (1px 은 공개 순간에 안 보였다)
            float fade = t <= 1 ? 1 : 1 - (t - 1) / 0.5f;
            if (t <= 1 && !reduceMotion)
            {   // 머리 + 꼬리 (점점 흐림)
                float tail = per * 0.22f; const int seg = 14;
                for (int i = 0; i < seg; i++)
                {
                    float d0 = head - tail * (i + 1) / seg, d1 = head - tail * i / seg; if (d1 < 0) break; d0 = Mathf.Max(0, d0);
                    GUI.color = new Color(Mathf.Lerp(c.r, 1, 0.35f), Mathf.Lerp(c.g, 1, 0.35f), Mathf.Lerp(c.b, 1, 0.35f), a * (1 - i / (float)seg));
                    GPerimSeg(r, d0, d1, th);
                }
            }
            float[] cornerAt = { 0, w, w + h, 2 * w + h };
            for (int i = 0; i < 4; i++)
            {   // 모서리 픽셀 — 지나가면 켜짐 (마지막 왼쪽 위는 한 바퀴 다 돌면)
                bool lit = i == 0 ? t >= 1 : head >= cornerAt[i]; if (!lit) continue;
                var pt = GPerim(r, cornerAt[i]);
                GUI.color = new Color(c.r, c.g, c.b, a * fade); GUI.DrawTexture(new Rect(pt.x - cs / 2, pt.y - cs / 2, cs, cs), white);
            }
            if (t > 1) Frame(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), new Color(c.r, c.g, c.b, 0.7f * a * fade), 1);
            GUI.color = Color.white;
        }
        void GPerimSeg(Rect r, float d0, float d1, float th)
        {   // 둘레 d0~d1 구간을 변마다 나눠 그림
            float w = r.width, h = r.height; float[] st = { 0, w, w + h, 2 * w + h, 2 * w + 2 * h };
            for (int e = 0; e < 4; e++)
            {
                float a0 = Mathf.Max(d0, st[e]), a1 = Mathf.Min(d1, st[e + 1]); if (a1 <= a0) continue;
                float u0 = a0 - st[e], u1 = a1 - st[e];
                if (e == 0) GUI.DrawTexture(new Rect(r.x + u0, r.y - th / 2, u1 - u0, th), white);
                else if (e == 1) GUI.DrawTexture(new Rect(r.xMax - th / 2, r.y + u0, th, u1 - u0), white);
                else if (e == 2) GUI.DrawTexture(new Rect(r.xMax - u1, r.yMax - th / 2, u1 - u0, th), white);
                else GUI.DrawTexture(new Rect(r.x - th / 2, r.yMax - u1, th, u1 - u0), white);
            }
        }
        /// <summary>가는 직선 섬광 — 한 점에서 좌우로 짧게 뻗음 (q 0~1 · 상자 뚜껑 틈 · 전설 뒤집기 · 돌파)</summary>
        void GFlash(Vector2 c, Color col, float q, float len, float a = 1)
        {
            if (q < 0 || q > 1 || a <= 0) return;
            float e = 1 - (1 - q) * (1 - q), L = len * (reduceMotion ? 1 : e), fa = (1 - q) * a;
            GUI.color = new Color(col.r, col.g, col.b, 0.45f * fa); GUI.DrawTexture(new Rect(c.x - L * 0.7f, c.y - 3, L * 1.4f, 1), white); GUI.DrawTexture(new Rect(c.x - L * 0.7f, c.y + 2, L * 1.4f, 1), white);
            GUI.color = new Color(col.r, col.g, col.b, 0.8f * fa); GUI.DrawTexture(new Rect(c.x - L, c.y - 1, L * 2, 2), white);
            GUI.color = new Color(1, 1, 1, 0.9f * fa); GUI.DrawTexture(new Rect(c.x - L * 0.45f, c.y - 1, L * 0.9f, 1), white);
            GUI.color = Color.white;
        }
        Texture2D GIcon(GearItem it)
        {
            if (it == null) return null;
            if (it.kind < SweepSim.GearSubFirst) return GTex(GIcoMain[Mathf.Clamp(it.kind, 0, 5)]);
            if (it.kind < SweepSim.GearPartFirst) return GTex(GIcoSub[Mathf.Clamp(it.kind - SweepSim.GearSubFirst, 0, 6)]);
            int slot = Mathf.Clamp(it.kind - SweepSim.GearPartFirst, 0, 4), t = it.template;
            if (t < 0 || t >= Parts.Defs.Length)
            {
                if (gPartIco[slot] == -2) { gPartIco[slot] = -1; for (int i = 0; i < Parts.Defs.Length; i++) if (Parts.Defs[i].slot == slot && !Parts.Retired(i)) { gPartIco[slot] = i; break; } }
                t = gPartIco[slot];
            }
            return t >= 0 ? ItemTex(t) : null;
        }
        void GIconAt(Rect r, GearItem it, float a = 1)
        {
            var t = GIcon(it); if (t == null) return;
            float s = Mathf.Min(r.width, r.height); var c = GUI.color; GUI.color = new Color(1, 1, 1, a * c.a);
            GUI.DrawTexture(new Rect(r.center.x - s / 2, r.center.y - s / 2, s, s), t, ScaleMode.ScaleToFit); GUI.color = c;
        }
    }
}
