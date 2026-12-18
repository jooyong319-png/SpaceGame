using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🟦 조종대 위 — 청구서 · 항로 · 출동 보고 · 궤도일보 전광판 · 명판 · 파산 덮개 · 막 전환 카드 (09-28 SweepHudRooms.cs 에서 나눔)
    public partial class SweepHud
    {
        // ───────────────────────────────── 🟦 홀로그램 청구서 — 조종대 위 발사기에서 떠오른다 (C안)
        static readonly Color Holo = new Color(0.49f, 0.91f, 1f), HoloRed = new Color(1f, 0.55f, 0.48f);


        bool HoloBtn(Rect r, string s, Color c, bool on, float fl)
        {
            bool ov = on && r.Contains(Event.current.mousePosition);
            GUI.color = new Color(c.r, c.g, c.b, (on ? (ov ? 0.38f : 0.2f) : 0.04f) * fl); GUI.DrawTexture(r, white);
            Frame(r, new Color(c.r, c.g, c.b, (on ? 0.95f : 0.25f) * fl), ov ? 2 : 1);
            GUI.color = new Color(1, 1, 1, (on ? 1 : 0.35f) * fl);
            Lbl(r, "<size=14><b>" + s + "</b></size>", center);
            GUI.color = Color.white;
            return Bt(r, GUIContent.none, GUIStyle.none) && on;
        }

        // ───────────────────────────────── 09-24 조종실 물건들 (사장님 BBA + 홀로그램 셋)
        static readonly Color HoloPink = new Color(1f, 0.66f, 0.94f), Amber3 = new Color(1f, 0.67f, 0.24f);
        float Flick(float seed) => reduceMotion ? 1 : Mathf.PerlinNoise(Time.unscaledTime * 1.7f, seed) > 0.8f ? 0.5f + 0.4f * Mathf.PerlinNoise(Time.unscaledTime * 40, seed + 1) : 1f;

        // 🔷 홀로 판 네 모서리 꺾쇠 — 10-07 PixelLab UI 세트 2에서 따 옴 (판은 반투명 빛 그대로) · 그림 없으면 예전 막대
        static Texture2D holoCornerTex;
        void HoloCorners(Rect p, float fl)
        {
            if (holoCornerTex == null) holoCornerTex = Resources.Load<Texture2D>("cockpit/holo_corner");
            if (holoCornerTex == null)
            {
                foreach (var c in new[] { new Vector2(p.x, p.y), new Vector2(p.xMax - 10, p.y), new Vector2(p.x, p.yMax - 3), new Vector2(p.xMax - 10, p.yMax - 3) }) GUI.DrawTexture(new Rect(c.x, c.y, 10, 3), white);
                return;
            }
            const float s = 16, o = 3;
            GUI.color = new Color(1, 1, 1, fl);
            GUI.DrawTextureWithTexCoords(new Rect(p.x - o, p.y - o, s, s), holoCornerTex, new Rect(0, 0, 1, 1));
            GUI.DrawTextureWithTexCoords(new Rect(p.xMax + o - s, p.y - o, s, s), holoCornerTex, new Rect(1, 0, -1, 1));
            GUI.DrawTextureWithTexCoords(new Rect(p.x - o, p.yMax + o - s, s, s), holoCornerTex, new Rect(0, 1, 1, -1));
            GUI.DrawTextureWithTexCoords(new Rect(p.xMax + o - s, p.yMax + o - s, s, s), holoCornerTex, new Rect(1, 1, -1, -1));
        }

        // 🔷 발사기 — 원반 · 둥근 렌즈 빛 대신 도트 육각 받침판 + 네모 렌즈 + 세로 빛줄 + 주사선 (사장님 「원형 다 개선해」 11-22 5bc3dd69 · 옛 그림 cockpit/holo_base 는 둥근 원반이라 원본 최종처럼 안 씀)
        /// <summary>도트 육각판 — 가운데 줄이 가장 넓고 위아래로 좁아짐 (2px 줄 계단 · 좌우 끝이 뾰족)</summary>
        void HexPlate(float cx, float y, float w, float h, Color c)
        {
            GUI.color = c; int n = Mathf.Max(2, Mathf.RoundToInt(h / 2)); float rh = h / n;
            for (int j = 0; j < n; j++)
            {
                float v = (j + 0.5f) / n, hw = Mathf.Round(w * 0.5f * (0.64f + 0.36f * (1 - Mathf.Abs(2 * v - 1))));
                GUI.DrawTexture(new Rect(Mathf.Round(cx) - hw, Mathf.Round(y + j * rh), hw * 2, Mathf.Round(y + (j + 1) * rh) - Mathf.Round(y + j * rh)), white);
            }
        }
        void Emitter(float ex, float ey, float e, Color hc, float fl)
        {
            float w = Mathf.Round(140 * e), th = Mathf.Max(10, Mathf.Round(28 * e)), fr = Mathf.Max(4, Mathf.Round(7 * e)), ty = Mathf.Round(ey - 8 * e);   // 폭 · 윗면 높이 · 옆면 두께 · 윗면 위
            HexPlate(ex, ty + fr + 4, w + 8, th, new Color(0, 0, 0, 0.45f));                                    // 그림자
            HexPlate(ex, ty + fr, w, th, new Color(0.08f, 0.11f, 0.16f));                                         // 옆면
            HexPlate(ex, ty, w, th, new Color(0.17f, 0.23f, 0.31f));                                              // 윗면
            HexPlate(ex, ty + Mathf.Round(th * 0.18f), Mathf.Round(w * 0.74f), Mathf.Round(th * 0.64f), new Color(hc.r * 0.22f, hc.g * 0.24f, hc.b * 0.3f));   // 안쪽 판
            float topW = Mathf.Round(w * 0.64f);
            GUI.color = new Color(0.36f, 0.46f, 0.6f, 0.9f); GUI.DrawTexture(new Rect(Mathf.Round(ex - topW / 2), ty, topW, 1), white);   // 윗변 1px 반사
            GUI.color = new Color(hc.r, hc.g, hc.b, 0.55f * fl);                                                  // 좌우 끝 네모 픽셀 (홀로 꺾쇠와 같은 청록)
            float tipY = Mathf.Round(ty + th / 2 - 1), tipX = Mathf.Round(w / 2);
            GUI.DrawTexture(new Rect(Mathf.Round(ex) - tipX - 1, tipY, 2, 2), white); GUI.DrawTexture(new Rect(Mathf.Round(ex) + tipX - 1, tipY, 2, 2), white);
            // 렌즈 — 가로 네모 틈 + 가운데 1px 밝은 줄 (홀로그램 따라 지직)
            float lw = Mathf.Round(64 * e), lh = Mathf.Max(3, Mathf.Round(6 * e)), ly = Mathf.Round(ey + 2 * e - lh / 2);
            GUI.color = new Color(hc.r, hc.g, hc.b, 0.75f * fl); GUI.DrawTexture(new Rect(Mathf.Round(ex - lw / 2), ly, lw, lh), white);
            GUI.color = new Color(Mathf.Lerp(hc.r, 1, 0.6f), Mathf.Lerp(hc.g, 1, 0.6f), Mathf.Lerp(hc.b, 1, 0.6f), 0.9f * fl); GUI.DrawTexture(new Rect(Mathf.Round(ex - lw * 0.35f), ly + Mathf.Floor(lh / 2), Mathf.Round(lw * 0.7f), 1), white);
            // 세로 빛줄 — 렌즈에서 위로 1px 선 일곱 줄 (가운데 길고 밝게 · 위로 갈수록 흐림)
            for (int i = -3; i <= 3; i++)
            {
                float x = Mathf.Round(ex + i * 9 * e), L = Mathf.Round((i == 0 ? 46 : 34 - Mathf.Abs(i) * 6) * e), ba = (i == 0 ? 0.42f : 0.3f - Mathf.Abs(i) * 0.06f) * fl;
                for (int s = 0; s < 4; s++) { GUI.color = new Color(hc.r, hc.g, hc.b, ba * (1 - s / 4f)); GUI.DrawTexture(new Rect(x, ly - Mathf.Round(L * (s + 1) / 4), 1, Mathf.Round(L * (s + 1) / 4) - Mathf.Round(L * s / 4)), white); }
                if (!reduceMotion && (i & 1) == 0) { float q = Mathf.Repeat(Time.unscaledTime * 0.9f + i * 0.31f, 1f); GUI.color = new Color(hc.r, hc.g, hc.b, 0.7f * (1 - q) * fl); GUI.DrawTexture(new Rect(x, Mathf.Round(ly - L * q) - 1, 2, 2), white); }   // 위로 올라가는 네모 픽셀
            }
            // 주사선 — 렌즈 바로 위 가로 1px 줄 넷 (위로 갈수록 짧고 흐림)
            for (int k = 1; k <= 4; k++) { float sw = Mathf.Round(w * (0.56f - k * 0.06f)); GUI.color = new Color(hc.r, hc.g, hc.b, (0.16f - k * 0.03f) * fl); GUI.DrawTexture(new Rect(Mathf.Round(ex - sw / 2), ly - k * 4, sw, 1), white); }
            GUI.color = Color.white;
        }

        /// <summary>홀로그램 바탕 — 원반 · 빛기둥 · 반투명 판 · 주사선 · 꺾쇠</summary>
        void HoloBase(Rect p, float ex, float ey, float emW, Color hc, float fl, bool hover)
        {
            const int N = 30; float step = (ey - p.y) / N;
            for (int i = 0; i < N; i++)
            {
                float k = i / (float)(N - 1), y = ey - 2 - step * (i + 1), bwid = Mathf.Lerp(emW * 0.55f, p.width + 16, k);
                GUI.color = new Color(hc.r, hc.g, hc.b, (0.09f - 0.06f * k) * fl);
                GUI.DrawTexture(new Rect(ex - bwid / 2, y, bwid, step + 0.5f), white);
            }
            Emitter(ex, ey, emW / 140f, hc, fl);
            GUI.color = new Color(0.02f, 0.035f, 0.05f, 0.6f * fl); GUI.DrawTexture(p, white);          // 어두운 바탕 — 뒤가 비쳐 글자와 겹치지 않게 (09-24 글자 점검)
            GUI.color = new Color(hc.r * 0.3f, hc.g * 0.4f, hc.b * 0.5f, (hover ? 0.34f : 0.22f) * fl); GUI.DrawTexture(p, white);
            GUI.color = new Color(hc.r, hc.g, hc.b, 0.06f * fl);
            for (float y = p.y + 2; y < p.yMax; y += 4) GUI.DrawTexture(new Rect(p.x, y, p.width, 1), white);
            if (!reduceMotion) { GUI.color = new Color(hc.r, hc.g, hc.b, 0.08f * fl); GUI.DrawTexture(new Rect(p.x, p.y + Mathf.Repeat(Time.unscaledTime * 50 + p.x, p.height - 8), p.width, 8), white); }
            Frame(p, new Color(hc.r, hc.g, hc.b, (hover ? 1f : 0.8f) * fl), hover ? 2f : 1.5f);
            GUI.color = new Color(hc.r, hc.g, hc.b, fl);
            HoloCorners(p, fl);
            GUI.color = Color.white;
        }

        // 🟦 항로 홀로그램 — 행성 다섯 빛 구슬 · 열린 곳은 누르면 간다 · 판매 중이면 허가증 (두 번)
        // 🧭 항로 — B 「한 장씩 넘기기」 (09-26 사장님 · 시안 https://claude.ai/artifact/WLid5UFWSgJxQ1LM9chNDH)
        //    행성 하나를 크게 · ◀ ▶ · 휠로 넘기면 그 궤도로 바로 정해진다. 아래 점 · 특성 칩(값 · 체력 · 폭풍 · 중력 · 고리 틈 · 부착물) · 의뢰
        GUIStyle descWrap;
        public void TestRoute(int k) => routeBrowse = k;                        // 에디터 시험용 — 다이얼을 k 번째 칸으로
        int routeBrowse = -1;                                                   // 보고 있는 칸 (열린 행성 + 다음 하나 안에서) · -1 = 지금 궤도
        void RouteHolo()
        {
            var S = sim.S; var M = sim.M;
            var p = new Rect(ox + 685, 248, 200, 200);
            float fl = Flick(2.1f);
            HoloBase(p, ox + 785, 506, 140, Holo, fl, false);
            GUI.color = new Color(1, 1, 1, fl);
            var vis = new List<int>(); foreach (int oi2 in SweepSim.OrbitOrder) { vis.Add(oi2); if (!sim.Open(oi2)) break; }
            bool bossLocked = sim.GateUp;
            int cur = Mathf.Max(0, vis.IndexOf(sim.LaunchOrbit));
            if (bossLocked || routeBrowse < 0 || routeBrowse >= vis.Count) routeBrowse = cur;
            if (routeBrowse < vis.Count && sim.Open(vis[routeBrowse]) && vis[routeBrowse] != S.orbit) routeBrowse = cur;   // 다른 데서 궤도가 바뀌면 따라간다
            Lbl(new Rect(p.x + 10, p.y + 5, p.width - 20, 20), Loc.T("<size=12><b><color=#bff4ff>NAV // 항로</color></b></size>"), label);
            Lbl(new Rect(p.x + 10, p.y + 5, p.width - 20, 20), "<size=11><color=#7fcfe0>" + (routeBrowse + 1) + " / " + vis.Count + "</color></size>", cost);
            if (M.cleanReady)
            {
                Lbl(new Rect(p.x + 10, p.y + 60, p.width - 20, 40), "<size=12><color=#bff4ff>"+UiText("마지막 청소 · 항로 고정","Cleanup · Route locked")+"</color></size>", center);
                GUI.color = Color.white; return;
            }
            void Browse(int d)
            {
                routeBrowse = (routeBrowse + d + vis.Count) % vis.Count;
                int pi = vis[routeBrowse];
                if (sim.Open(pi) && pi != S.orbit) { sim.SetOrbit(pi); }
                OrbitSfx.Play("tick", 0.5f);
            }
            var ev = Event.current;
            if (!bossLocked && ev.type == EventType.ScrollWheel && p.Contains(ev.mousePosition)) { Browse(ev.delta.y > 0 ? 1 : -1); ev.Use(); }
            int show = vis[routeBrowse]; var so = SweepSim.Orbits[show]; bool open = sim.Open(show);
            // ◀ 큰 행성 ▶
            if (!bossLocked && HoloBtn(new Rect(p.x + 8, p.y + 34, 24, 50), "<size=13>◀</size>", Holo, true, fl)) Browse(-1);
            if (!bossLocked && HoloBtn(new Rect(p.xMax - 32, p.y + 34, 24, 50), "<size=13>▶</size>", Holo, true, fl)) Browse(1);
            GUI.color = new Color(1, 1, 1, fl);
            var big = new Rect(p.center.x - 30, p.y + 26, 60, 60);
            Brackets(new Rect(big.x - 6, big.y - 6, big.width + 12, big.height + 12), new Color(Holo.r, Holo.g, Holo.b, 0.6f * fl), 8, 1);   // 행성 뒤 둥근 후광 대신 홀로 꺾쇠 (11-22)
            GUI.color = open ? new Color(1, 1, 1, fl) : new Color(0.25f, 0.28f, 0.32f, 0.9f * fl); var bs = PlanetArt.Icon(show); GUI.DrawTextureWithTexCoords(big, bs.texture, SprUV(bs));   // 출동 화면과 같은 그림
            if (!open) { GUI.color = new Color(1, 1, 1, fl); Lbl(big, "<size=20><b>?</b></size>", center); }
            GUI.color = new Color(1, 1, 1, fl);
            Lbl(new Rect(p.x + 6, p.y + 86, p.width - 12, 18), "<size=13><b><color=#ffdf95>" + so.name + "</color></b>" + (open ? "" : Loc.T("  <color=#ffb3a8>다음</color>")) + "</size>", center);
            {   // 🪐 09-30 사장님 「행성 설명 잘림」 — 20글자에서 「…」로 잘랐다. 두 줄까지 접고, 그래도 넘치면 한 치수 작게
                if (descWrap == null) descWrap = new GUIStyle(center) { wordWrap = true };
                var dr = new Rect(p.x + 6, p.y + 102, p.width - 12, 27);
                string dt = "<size=9><color=#7fcfe0>" + so.desc + "</color></size>";
                if (descWrap.CalcHeight(new GUIContent(dt), dr.width) > dr.height + 1) dt = "<size=8><color=#7fcfe0>" + so.desc + "</color></size>";
                Lbl(dr, dt, descWrap);
            }
            // 점 — 어디쯤인지
            float dw = 9, dx0 = p.center.x - vis.Count * dw / 2;
            for (int k = 0; k < vis.Count; k++)
            {
                var dr = new Rect(dx0 + k * dw + 1, p.y + 131, 6, 6);   // 설명이 두 줄이 되어 아래로 (09-30)
                bool on = k == routeBrowse, lk = !sim.Open(vis[k]);
                if (lk) Frame(dr, new Color(Holo.r, Holo.g, Holo.b, 0.6f * fl), 1);
                else { GUI.color = on ? new Color(1f, 0.87f, 0.58f, fl) : new Color(Holo.r, Holo.g, Holo.b, 0.4f * fl); GUI.DrawTexture(dr, white); }
                GUI.color = Color.white;
                if (!bossLocked && Bt(new Rect(dr.x - 1, dr.y - 3, 9, 12), GUIContent.none, GUIStyle.none)) Browse(k - routeBrowse);
            }
            // 특성 칩
            {
                var chips = new List<(string, Color)>();
                int trt = SweepSim.TraitOf(show); if (trt > 0) chips.Add(((trt>=(int)HazardKind.Lightning?UiText("보스 · ","Boss · "):"★ ") + SweepSim.TraitLabel(trt), new Color(1f, 0.87f, 0.58f)));   // 🪐 행성 특성
                chips.Add((Loc.T("값 ×") + KNum.Fmt(SweepSim.PlanetMulOf(show)), new Color(0.62f, 0.94f, 0.75f)));   // 📈 행성 한 칸 = ×3
                chips.Add((Loc.T("체력 ×") + so.hp, new Color(1f, 0.7f, 0.66f)));
                if (so.storm) chips.Add((Loc.T("폭풍"), new Color(0.62f, 0.94f, 0.75f)));
                if (so.pull > 0) chips.Add((Loc.T("중력"), new Color(0.75f, 0.96f, 1f)));
                if (so.gap > 0) chips.Add((Loc.T("고리 틈"), new Color(0.75f, 0.96f, 1f)));
                chips.Add((Loc.T("부착물 ") + Mathf.RoundToInt((float)so.att * 100) + "%", new Color(0.75f, 0.96f, 1f)));
                // 🌐 09-30 영어는 칩이 세 줄로 넘쳐 아래 의뢰 줄과 겹쳤다 — 두 줄에 들어갈 때까지 칩 글자를 줄인다
                int cfs = 9; float lineW = 0; var widths = new List<float>();
                for (; cfs >= 7; cfs--)
                {
                    widths.Clear(); lineW = 0; int rows = 1; float tx = p.x + 8;
                    foreach (var c in chips) { float cwd = label.CalcSize(new GUIContent("<size=" + cfs + ">" + c.Item1 + "</size>")).x + 8; widths.Add(cwd); lineW += cwd + 3; }
                    float sx = p.center.x - Mathf.Min(lineW, p.width - 12) / 2; tx = sx;
                    foreach (var wd in widths) { if (tx + wd > p.xMax - 6) { tx = p.x + 8; rows++; } tx += wd + 3; }
                    if (rows <= 2) break;
                }
                cfs = Mathf.Max(cfs, 7);
                float cx = p.center.x - Mathf.Min(lineW, p.width - 12) / 2, cy = p.y + 140, x0 = cx;
                for (int k = 0; k < chips.Count; k++)
                {
                    if (cx + widths[k] > p.xMax - 6) { cx = p.x + 8; cy += 14; }
                    var cr = new Rect(cx, cy, widths[k], 13); var c = chips[k].Item2;
                    Frame(cr, new Color(c.r, c.g, c.b, 0.6f * fl), 1);
                    GUI.color = new Color(1, 1, 1, fl); Lbl(new Rect(cr.x, cr.y - 2, cr.width, 16), "<size=" + cfs + "><color=#" + ColorUtility.ToHtmlStringRGB(c) + ">" + chips[k].Item1 + "</color></size>", center);
                    cx += widths[k] + 3;
                }
            }
            GUI.color = new Color(Holo.r, Holo.g, Holo.b, 0.35f * fl);
            for (float xx = p.x + 10; xx < p.xMax - 10; xx += 6) GUI.DrawTexture(new Rect(xx, p.y + 169, 3, 1), white);
            GUI.color = new Color(1, 1, 1, fl);
            if (bossLocked)
            {
                string status = UiText("보스 도전 · 항로 고정", "Boss fight · Route locked");
                Lbl(new Rect(p.x + 10, p.y + 172, p.width - 20, 24),
                    Fit("<color=#ffcf7a>" + status + "</color>", 12, p.width - 20, center, 9), center);
            }
            else if (!open)
            {
                GUI.color = new Color(1, 1, 1, fl);
                var gr = new Rect(p.x + 10, p.y + 171, p.width - 20, 18);
                Lbl(gr, Loc.T("<size=11><color=#8a93a3>앞 행성 관문부터</color></size>"), center);
                Lbl(new Rect(p.x + 6, p.y + 186, p.width - 12, 14), Fit(Loc.T("<color=#bff4ff>출동하면 지금 궤도 · </color><color=#ffdf95>") + SweepSim.Orbits[S.orbit].name + "</color>", 9, p.width - 14, label, 8), center);   // 🧭 다음 행성을 보고 있어도 실제로 가는 곳 (09-29)
            }
            else
            {
                var ct = sim.CurContract;
                if (ct != null)
                {
                    Lbl(new Rect(p.x + 10, p.y + 171, p.width - 64, 28), Loc.T("<size=10><color=#7fcfe0>의뢰</color> <color=#dff8ff>") + ct.Value.text + "</color>  <color=#9ff0bf>+" + (25 + 10 * sim.Lv("e_quest")) + "%</color></size>", small);
                    GUI.color = Color.white;
                    if (!S.rerolled && HoloBtn(new Rect(p.xMax - 52, p.y + 174, 44, 20), Loc.T("<size=10>바꾸기</size>"), Holo, true, fl)) sim.Reroll();
                }
                else Lbl(new Rect(p.x + 10, p.y + 172, p.width - 20, 24), Loc.T("<size=10><color=#7fcfe0>의뢰 없음</color></size>"), small);
            }
            GUI.color = Color.white;
        }

        // 📺 출동 보고 — 초록 브라운관 (B) · 최근 출동 여섯 번 벌이 막대
        void CrtReport(Rect r)
        {
            var S = sim.S;
            GUI.color = new Color(0, 0, 0, 0.45f); GUI.DrawTexture(new Rect(r.x + 3, r.y + 5, r.width, r.height), white);
            GUI.color = new Color(0.2f, 0.23f, 0.18f); GUI.DrawTexture(r, white);
            Frame(r, new Color(0.3f, 0.34f, 0.26f), 2);
            var sc = new Rect(r.x + 7, r.y + 7, r.width - 14, r.height - 14);
            GUI.color = new Color(0.045f, 0.07f, 0.045f); GUI.DrawTexture(sc, white);
            GUI.color = new Color(0.55f, 1f, 0.6f, 0.035f); GUI.DrawTexture(new Rect(sc.x + 6, sc.y + 6, sc.width - 12, sc.height - 12), white);   // 둥근 빛 대신 — 안쪽 네모만 살짝 밝게 · 가장자리는 사각 띠로 어둡게 (11-22)
            EdgeShade(sc, new Color(0, 0, 0, 0.45f), 12, 4);
            if (!reduceMotion) { GUI.color = new Color(0.55f, 1f, 0.6f, 0.06f); GUI.DrawTexture(new Rect(sc.x, sc.y + Mathf.Repeat(Time.unscaledTime * 18f, sc.height - 2), sc.width, 2), white); }   // 천천히 내려가는 밝은 주사선 한 줄
            GUI.color = Color.white;
            bool cur = Mathf.Repeat(Time.unscaledTime, 1f) < 0.55f;
            float x = sc.x + 6, w = sc.width - 12;
            Lbl(new Rect(x, sc.y + 2, w, 18), Loc.T("<size=11><color=#8dff9a>> 출동 #") + S.runs + Loc.T(" 기록</color></size>"), label);
            if (S.lastBroke < 0) Lbl(new Rect(x, sc.y + 24, w, 40), Loc.T("<size=11><color=#8dff9a>기록 없음") + (cur ? "▮" : "") + "</color></size>", label);
            else
            {
                var h = S.runEarn;
                int n = h.Count;
                double mx = PeakIncome(S);
                var bar = new Rect(x, sc.y + 22, w, 38);
                const float gap = 3;
                float bw = (w - (IncomeBars - 1) * gap) / IncomeBars;
                for (int i = 0; i < IncomeBars; i++)
                {
                    int k = n - IncomeBars + i;
                    if (k < 0) continue;
                    float bh = Mathf.Max(2, bar.height * (float)(h[k] / mx));
                    GUI.color = new Color(0.55f, 1f, 0.6f, k == n - 1 ? 0.95f : 0.45f);
                    GUI.DrawTexture(new Rect(bar.x + i * (bw + gap), bar.yMax - bh, bw, bh), white);
                }
                GUI.color = Color.white;
                double deposit = n > 0 ? h[n-1] : S.lastClaw + S.lastDrone + S.lastBlast;
                string stats = UiText("파괴 ", "Hits ") + KNum.Short(S.lastBroke) + UiText(" · 연쇄 "," · Chain ") + KNum.Short(S.lastChain);
                if (S.lastContract > 0) stats += S.lastContract == 1 ? "  +" : "  -";
                Lbl(new Rect(x, sc.y + 62, w, 18), Fit("<color=#86ed91>"+stats+"</color>",11,w-1,label,9),label);
                string payout = "<b><color=#b8ffc0>+" + KNum.Fmt(deposit) + "</color></b><color=#8dff9a>" + (cur ? " ▮" : "") + "</color>";
                Lbl(new Rect(x, sc.y + 79, w, 22), Fit(payout,14,w-1,label,10), label);
            }
            GUI.color = new Color(0, 0, 0, 0.28f);
            for (float y = sc.y; y < sc.yMax; y += 3) GUI.DrawTexture(new Rect(sc.x, y, sc.width, 1), white);
            GUI.color = Color.white;
        }

        // 🟧 궤도일보 — LED 전광판 (B) · 글자가 흘러간다 · 누르면 신문
        GUIStyle ledSt, ledR;
        void LedNews(Rect r)
        {
            var S = sim.S; var M = sim.M;
            if (ledSt == null) { ledSt = new GUIStyle(label) { wordWrap = false, clipping = TextClipping.Overflow }; ledR = new GUIStyle(label) { alignment = TextAnchor.UpperRight }; }
            bool ov = r.Contains(Event.current.mousePosition);
            GUI.color = new Color(0, 0, 0, 0.45f); GUI.DrawTexture(new Rect(r.x + 3, r.y + 5, r.width, r.height), white);
            GUI.color = new Color(0.045f, 0.035f, 0.028f); GUI.DrawTexture(r, white);
            Frame(r, ov ? Amber3 : new Color(0.17f, 0.15f, 0.13f), 3);
            int unread = sim.Unread;
            Lbl(new Rect(r.x + 10, r.y + 6, r.width - 20, 18), (Loc.En ? "<size=10><color=#ffab3d>NEWS · Day " + S.runs + "</color></size>" : "<size=10><color=#ffab3d>ORBIT NEWS · " + S.runs + "일째</color></size>"), label);
            if (unread > 0) Lbl(new Rect(r.x + 10, r.y + 6, r.width - 20, 18), Loc.T("<size=10><color=#ff5a3a>●</color> <color=#ffab3d>새 ") + unread + "</color></size>", ledR);
            string a = M.news.Count > 0 ? (unread > 0 ? Loc.T("속보 ▸ ") : "") + Loc.T(M.news[M.news.Count - 1].head) : Loc.T("오늘은 조용함");
            string b = M.news.Count > 1 ? Loc.T(M.news[M.news.Count - 2].head) + (M.news.Count > 2 ? "  ▸  " + Loc.T(M.news[M.news.Count - 3].head) : "") : Loc.T("궤도 청소부 영업 중");
            LedStrip(new Rect(r.x + 8, r.y + 26, r.width - 16, 34), a, 15, 38f);
            LedStrip(new Rect(r.x + 8, r.y + 66, r.width - 16, 26), b, 12, 26f);
            Lbl(new Rect(r.x + 10, r.yMax - 26, r.width - 20, 20), "<size=10><color=" + (ov ? "#ffdf95" : "#7a6a55") + Loc.T(">누르면 신문 ▸</color></size>"), label);
            if (Bt(r, GUIContent.none, GUIStyle.none)) { newsOpen = true; newsSel = -1; }
        }
        void LedStrip(Rect s, string text, int size, float speed)
        {
            GUI.color = new Color(0.085f, 0.04f, 0.015f); GUI.DrawTexture(s, white);
            GUI.color = new Color(1f, 0.67f, 0.24f, 0.05f);
            for (float xx = s.x + 1; xx < s.xMax; xx += 3) GUI.DrawTexture(new Rect(xx, s.y, 1, s.height), white);
            GUI.color = Color.white;
            string t = "<size=" + size + "><b><color=#ffab3d>" + text + "</color></b></size>";
            float tw = ledSt.CalcSize(new GUIContent(t)).x;
            float off = reduceMotion ? 4 : s.width - Mathf.Repeat(Time.unscaledTime * speed, s.width + tw + 20);
            GUI.BeginGroup(s);
            GUI.color = new Color(1f, 0.55f, 0.1f, 0.25f); Lbl(new Rect(off, (s.height - size - 8) / 2 + 1, tw + 10, size + 10), t, ledSt);
            GUI.color = Color.white; Lbl(new Rect(off, (s.height - size - 8) / 2, tw + 10, size + 10), t, ledSt);
            GUI.EndGroup();
        }

        // 🟨 회사 명판 — 황동판 · 파산은 빨간 안전덮개 (A)
        void BrassPlate(Rect r)
        {
            GUI.color = new Color(0.56f, 0.41f, 0.16f); GUI.DrawTexture(r, white); GUI.color = Color.white;
            Lbl(new Rect(r.x + 12, r.y + 8, r.width - 24, 30), UiText("궤도 청소반", "Orbit crew"), label);
        }

        // 🧯 유리 덮개 파산 단추 — 유리를 누르면 젖혀 열리고, 빨간 단추를 누르면 파산 (09-24 사장님). 5초 안 누르면 다시 닫힌다


        // 🎬 막 전환 카드 — 화면 가운데 3.5초 (09-24 레벨 설계: 목성 = 2막 · 해왕성 = 3막)
        int actN; float actT;
        string actSub;
        public void ShowAct(int n, string sub = null) { actN = n; actT = 3.5f; actSub = sub; }   // 🎆 11-27 V6 관문 붕괴 → 행성 열림
        void ActCard()
        {
            if (actT <= 0) return;
            actT -= UiDt;
            if (actN == 1)
            {
                if (sim.R.over) { actT=0; return; }
                float age = 3.5f - actT;
                if (age<.46f) return;
                float k1 = Mathf.Clamp01((age-.46f)/.2f)*Mathf.Clamp01(actT/.4f);
                float y = 63 - (reduceMotion ? 0 : (1-k1)*8);
                var r = new Rect(vw*.5f-162, y, 324, 54);
                CastBox(r, new Color(.018f,.053f,.07f,.85f*k1));
                CastBox(new Rect(r.x, y, r.width*k1, 2), new Color(.37f,.95f,.82f,k1));
                GUI.color = new Color(1,1,1,k1);
                Lbl(new Rect(r.x,y+5,r.width,24),"<size=18><color=#88ffe2>"+UiText("항로 확보","ROUTE CLEAR")+"</color></size>",center);
                Lbl(new Rect(r.x+10,y+29,r.width-20,21),Fit(actSub??"",13,r.width-20,center,10),center);
                GUI.color = Color.white;
                return;
            }
            float k = Mathf.Clamp01((3.5f - actT) / 0.35f) * Mathf.Clamp01(actT / 0.6f);      // 들어오고 · 사라지고
            float cy = RefH * 0.42f, h = 150 * k;
            GUI.color = new Color(0, 0, 0, 0.72f * k); GUI.DrawTexture(new Rect(0, cy - h / 2, vw, h), white);
            Color ac = actN == 2 ? new Color(1f, 0.76f, 0.35f) : new Color(0.55f, 0.75f, 1f);
            GUI.color = new Color(ac.r, ac.g, ac.b, k); GUI.DrawTexture(new Rect(0, cy - h / 2, vw, 2), white); GUI.DrawTexture(new Rect(0, cy + h / 2 - 2, vw, 2), white);
            float sweep = (3.5f - actT) * 900 % (vw + 400) - 200;                                  // 지나가는 빛줄기
            GUI.color = new Color(ac.r, ac.g, ac.b, 0.25f * k); GUI.DrawTexture(new Rect(sweep, cy - h / 2, 120, h), white);
            GUI.color = new Color(1, 1, 1, k);
            string hex = ColorUtility.ToHtmlStringRGB(ac);
            string t1 = actN == 2 ? Loc.T("2막 · 외행성") : Loc.T("3막 · 심우주");
            string t2 = actN == 2 ? Loc.T("외행성 면허 — 정비고 바깥 고리 16칸 해금 · 곱하기 칸 · 무기 3단계") : Loc.T("심우주 · 카이퍼 벨트까지");
            Lbl(new Rect(0, cy - 48, vw, 60), "<size=40><b><color=#" + hex + ">" + t1 + "</color></b></size>", center);
   // 12-04 열쇠 삭제
            Lbl(new Rect(0, cy + 16, vw, 26), "<size=15><color=#dfe6ef>" + t2 + "</color></size>", center);
            GUI.color = Color.white;
        }

    }
}
