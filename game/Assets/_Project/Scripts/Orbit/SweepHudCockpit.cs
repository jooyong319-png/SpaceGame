using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🕹 조종실 — 선체 그림 · 명판 · 조종대 (09-28 나눔)
    public partial class SweepHud
    {
        // ───────────────────────────────── 조종실 — 판과 판 사이의 집. 출동은 여기서만
        // 시안(cockpit.html 1600×1000)을 960×600 으로 — 사다리꼴 창 · 양옆 선체 판 · 아래 조종대
        static readonly Vector2[] WinPoly = { new Vector2(198, 42), new Vector2(762, 42), new Vector2(834, 336), new Vector2(126, 336) };
        static Texture2D hullTex, launchTex;
        static bool InQuad(Vector2[] q, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = q.Length - 1; i < q.Length; j = i++)
                if ((q[i].y > y) != (q[j].y > y) && x < (q[j].x - q[i].x) * (y - q[i].y) / (q[j].y - q[i].y) + q[i].x) inside = !inside;
            return inside;
        }
        static Vector2[] Grow(Vector2[] q, float d) => new[] { q[0] + new Vector2(-d * 1.1f, -d), q[1] + new Vector2(d * 1.1f, -d), q[2] + new Vector2(d * 1.1f, d), q[3] + new Vector2(-d * 1.1f, d) };
        // 🪢 밧줄 — 비스듬한 꼬임이 번갈아 밝고 어둡다
        static Color32 Rope(float fx, float fy, Color32 rim)
        {
            int k = ((int)(fx * 0.7f + fy) / 5) % 3;
            return k == 0 ? new Color32(214, 176, 112, 255) : k == 1 ? new Color32(168, 128, 74, 255) : rim;
        }
        // 🎖 군용 — 남색 틀 가운데 하늘색 선 한 줄 · 일정한 간격의 볼트
        static Color32 Mil(float fx, float fy, Color32 rim, Vector2[] outer)
        {
            float d = Mathf.Min(Mathf.Abs(fy - (outer[0].y + 6)), Mathf.Abs(fy - (outer[2].y - 6)));
            if (d < 1.2f) return new Color32(110, 210, 255, 255);
            return ((int)fx % 40 < 3 && ((int)fy % 40 < 3)) ? new Color32(80, 110, 160, 255) : rim;
        }
        // 🔺 붉은 화살 — 회색 틀에 일정한 간격으로 붉은 꺾쇠
        static Color32 Chevron(float fx, float fy, Color32 rim)
        {
            int m = ((int)(fx + Mathf.Abs(fy % 24 - 12)) % 28);
            return m < 5 ? new Color32(210, 60, 52, 255) : rim;
        }
        // ❄ 성에 — 하늘빛 틀에 흰 서리 알갱이가 드문드문 (냉동선)
        static Color32 Frost(float fx, float fy, Color32 rim)
        {
            int h = ((int)fx * 73856093) ^ ((int)fy * 19349663);
            int m = (h >> 3) & 63;
            return m < 3 ? new Color32(235, 248, 255, 255) : m < 9 ? new Color32(150, 200, 230, 255) : rim;
        }
        // 🎆 주황 띠 — 올리브 틀에 굵은 주황 사선 띠가 드문드문 (분열탄선)
        static Color32 Stripe(float fx, float fy, Color32 rim)
        {
            int m = ((int)(fx - fy)) % 44; if (m < 0) m += 44;
            return m < 6 ? new Color32(240, 120, 40, 255) : rim;
        }
        static void BuildHull(ShipTheme t)
        {
            const int W = 960, H = 600;
            hullTex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[W * H];
            Color32 bg = t.bg, plate = t.plate, rim = t.rim, edge = t.edge;   // 🎨 배 테마 (09-26)
            Vector2[] outer = Grow(WinPoly, t.rimW), inner = Grow(WinPoly, 1.4f);
            var leftPlate = new[] { new Vector2(0, 0), new Vector2(198, 42), new Vector2(126, 336), new Vector2(0, 384) };
            var rightPlate = new[] { new Vector2(W, 0), new Vector2(762, 42), new Vector2(834, 336), new Vector2(W, 384) };
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    Color32 c;
                    if (InQuad(WinPoly, fx, fy)) c = new Color32(0, 0, 0, 0);
                    else if (InQuad(inner, fx, fy)) c = edge;
                    else if (InQuad(outer, fx, fy)) c = t.deco == 2 ? Rope(fx, fy, rim) : t.deco == 3 ? Mil(fx, fy, rim, outer) : t.deco == 4 ? Chevron(fx, fy, rim) : t.deco == 5 ? Frost(fx, fy, rim) : t.deco == 6 ? Stripe(fx, fy, rim) : rim;   // 창틀 무늬 — 작살선 밧줄
                    else if (fy > 336 && (fy > 384 || InQuad(new[] { new Vector2(0, 384), new Vector2(126, 336), new Vector2(834, 336), new Vector2(W, 384) }, fx, fy) || fy >= 384))
                    {
                        float k = Mathf.InverseLerp(336, H, fy);   // 조종대 — 위가 밝고 아래로 어두워진다
                        c = Color32.Lerp(t.deskTop, t.deskBot, k);
                    }
                    else if (InQuad(leftPlate, fx, fy) || InQuad(rightPlate, fx, fy)) c = plate;
                    else c = bg;
                    px[(H - 1 - y) * W + x] = c;
                }
            hullTex.SetPixels32(px); hullTex.Apply();
        }

        // 계기판 — 테두리(베젤) · 제목줄 · 안쪽 어두운 화면
        Color PlateCol => Th.plateCol; Color Bezel => Th.bezel; Color ScreenCol => Th.screen;   // 🎨 배 테마
        bool Plate(Rect r, string cap, string right, Color hot, bool clickable)
        {
            bool hover = clickable && r.Contains(Event.current.mousePosition);
            GUI.color = new Color(0, 0, 0, 0.45f); GUI.DrawTexture(new Rect(r.x + 3, r.y + 5, r.width, r.height), white);
            GUI.color = PlateCol; GUI.DrawTexture(r, white); GUI.color = Color.white;
            Frame(r, hover ? hot : Bezel, hover ? 2.5f : 2f);
            Lbl(new Rect(r.x + 10, r.y + 6 - 3, r.width - 20, 22), "<size=11><color=#8a9bb3>" + cap + "</color></size>", label);
            if (!string.IsNullOrEmpty(right)) Lbl(new Rect(r.x + 10, r.y + 6 - 3, r.width - 20, 22), "<size=11>" + right + "</size>", cost);
            return clickable && Bt(r, GUIContent.none, GUIStyle.none);
        }
        Rect Scr(Rect r, float top, float h) { var sr = new Rect(r.x + 8, r.y + top, r.width - 16, h); GUI.color = ScreenCol; GUI.DrawTexture(sr, white); GUI.color = Color.white; return sr; }
        string Led(Color c) => "<color=#" + ColorUtility.ToHtmlStringRGB(c) + ">●</color> ";

        void Cockpit()
        {
            var S = sim.S; var M = sim.M;
            if (hullTex == null || hullShip != sim.Ship) { hullShip = sim.Ship; BuildHull(Th); }
            // 선체 — 가운데 960 밖(넓은 화면)은 바탕색
            GUI.color = (Color)Th.bg; GUI.DrawTexture(new Rect(0, 0, ox + 1, RefH), white); GUI.DrawTexture(new Rect(ox + 959, 0, vw - ox - 959, RefH), white); GUI.color = Color.white;
            GUI.DrawTexture(new Rect(ox, 0, 960, 600), hullTex);
            GUI.color = Th.rivet;                                             // 리벳
            for (int i = 0; i <= 12; i++) GUI.DrawTexture(new Rect(Mathf.Round(ox + 198 + 564 * i / 12f - 1.5f), 30, 3, 3), white);   // 리벳 = 3px 네모 도트 (번진 원 대신 11-22)
            for (int i = 0; i <= 18; i++) { float x = 36 + i * 49; GUI.DrawTexture(new Rect(Mathf.Round(ox + x - 1.5f), 365 + (x < 126 || x > 834 ? 12 : 0), 3, 3), white); }
            GUI.color = Color.white;
            // The sticker is on the glass long before anyone mentions it.
            DiaryStar(Mathf.Round(ox+202),46,2);
            CockDeco();                                                       // 🎨 배 테마는 창으로만 — 창틀 무늬(BuildHull) · 창 위 장식 (09-26)

            // 위 — 돈 (창 위 가운데)
            big.fontSize = 22;   // 도트 글꼴 11의 배수 (정돈 5)
            Lbl(new Rect(ox + 330, 2, 300, 28), Loc.T("<size=13><color=#8a9bb3>돈</color></size>  ") + KNum.Fmt(shown), new GUIStyle(big) { alignment = TextAnchor.MiddleCenter });
            RecordBonusLabel(new Rect(ox + 330, 33, 300, 20));
            big.fontSize = 20;
            CreditScreen = new Vector2((ox + 480) * scale, Screen.height - (16 + oy) * scale);   // 화면 좌표(아래가 0) — 위쪽 돈 자리 (예전엔 위아래가 뒤집혀 아래로 갔다)
            // ② 출동 보고 — 초록 브라운관 · ③ 궤도일보 — LED 전광판 · ④ 회사 명판 — 황동판 (09-24 사장님 BBA)
            CrtReport(new Rect(ox + 12, 34, 158, 120));
            DrawShipDock();
            LedNews(new Rect(ox + 769, 36, 176, 150));
            BrassPlate(new Rect(ox + 769, 192, 176, 52));

            // ⑤ ‹ 정비고로 — 화면 왼쪽 탭 (누르면 옆 방으로 슥)
            bool needsCore = CoreRequired;
            int canN = 0; if (!needsCore) CountUpgrades(out _, out _, out canN);
            if (NavTab(false, UiText("함선 강화", "Upgrades"), canN > 0 ? Loc.T("<color=#f2c14e>구매 가능 ") + canN + "</color>" : "", SweepGame.Amber)) GoFlow(3);
            if (needsCore && flow == 2 && !CastOn) CoreNavPrompt();

            // ⑥ 항로 — 조종대 오른쪽 홀로그램 (행성 다섯 · 의뢰)
            RouteHolo();
            if (M.cleanReady && flow==2 && !CastOn)
            {
                var feed = new Rect(ox+219,61,520,158);
                CastBox(feed,new Color(.015f,.042f,.066f,.92f));
                Brackets(feed,CloneTeal,12,2);
                ReportText(new Rect(feed.x+12,feed.y+6,475,22),UiText("관문 너머   /   실시간 영상","Beyond the gate   /   LIVE"),13,"9ddacb");
                StandbyRow(feed.center.x,feed.y+32,47,-1);
            }

            // ⑦ 출동 버튼 (가운데 아래) — 받침 위에 둥근 누름 버튼, 윗면에 「출동」
            string word = S.dead ? Loc.T("방송 사고") : S.main < 0 ? Loc.T("주포 선택") : needsCore ? UiText("출동 잠김", "Locked") : Loc.T("출동");
            if (ConsoleButton(word,!S.dead && S.main >= 0 && !needsCore)) Go();

            if (needsCore)
            {
                Lbl(new Rect(ox + 310, 393, 340, 26), "<size=16><color=#ffdf95>" + UiText("첫 출동 준비", "Prepare for launch") + "</color></size>", center);
                Lbl(new Rect(ox + 305, 421, 350, 26), UiText("함선 강화에서 무료 코어를 구매하세요.", "Get the free ship core in Upgrades."), center);
                if (flow == 2) Lbl(new Rect(ox + 310, 566, 340, 26), UiText("Space · 함선 강화 열기", "Space · Open upgrades"), center);
                return;
            }
            Lbl(new Rect(ox + 310, 394, 340, 24), "<color=#ffdf95>" + GateCount() + "</color>", center);
            Lbl(new Rect(ox + 310, 421, 340, 26), Fit(RunGoal(), 12, 336, center, 10), center);
            // 🧯 파산 단추 — 출동 단추 왼쪽 위, 유리 덮개 속 (09-24 사장님)
            if (flow == 2 && S.runs < 3 && M.clone == 1) Lbl(new Rect(ox + 200, 567, 560, 26), Loc.T("Space = 출동 · 창밖 = 현재 궤도"), center);
        }




        bool ConsoleButton(string word,bool ready)
        {
            float cxm = ox + 480, fy0 = 458, fw = 150, fh = 62, side = 16;
            var hit = new Rect(cxm - fw / 2, fy0, fw, fh + side);
            bool hover = ready && hit.Contains(Event.current.mousePosition);
            bool press = hover && (GUIUtility.hotControl != 0 || Mouse.current != null && Mouse.current.leftButton.isPressed);
            float dip = press ? 10 : 0;                                   // 누르면 몸통이 받침 속으로
            float glow = !ready ? 0 : 0.5f + 0.5f * Mathf.Sin(Time.time * 2.4f);
            Color face = !ready ? new Color(0.24f, 0.28f, 0.32f) : hover ? Th.btnHover : Th.btnFace;
            Color wall = !ready ? new Color(0.13f, 0.16f, 0.20f) : Th.btnWall;
            // 빛 번짐 — 둥근 빛 대신 단추 둘레 사각 테 · 꺾쇠가 숨 쉼 (사장님 「원 번짐 밤티」 11-22)
            float glowA = !ready ? 0 : (reduceMotion ? 0.45f : 0.3f + 0.35f * glow) + (hover ? 0.25f : 0);
            // 받침 (어두운 테 + 그림자)
            if (launchTex == null) launchTex = Resources.Load<Texture2D>("cockpit/launch_base");
            if (launchTex != null)
            {   // 🖼 10-07 픽셀랩 도트 받침 — 리벳 · 붉은 등 · 경고 줄 (홀로그램 투사기와 같은 화풍)
                float bw = 192, bh = bw * launchTex.height / launchTex.width;
                GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(new Rect(cxm - bw * 0.52f, fy0 + side + fh / 2 - bh * 0.4f, bw * 1.04f, bh * 0.95f), texDisc);
                GUI.color = Color.white; GUI.DrawTexture(new Rect(cxm - bw / 2, fy0 + side + fh / 2 - bh * 0.49f, bw, bh), launchTex);
            }
            else
            {
                GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(new Rect(cxm - 92, fy0 + 24, 184, 76), texDisc);
                GUI.color = new Color(0.1f, 0.13f, 0.18f); GUI.DrawTexture(new Rect(cxm - 88, fy0 + 16, 176, 76), texDisc);
                GUI.color = new Color(0.17f, 0.22f, 0.3f); GUI.DrawTexture(new Rect(cxm - 84, fy0 + 14, 168, 72), texDisc);
            }
            GUI.color = new Color(0.05f, 0.07f, 0.1f); GUI.DrawTexture(new Rect(cxm - fw / 2 - 4, fy0 + side + 2, fw + 8, fh + 4), texDisc);
            // 몸통 옆면
            float fy = fy0 + dip, sh = side - dip * 0.8f;
            GUI.color = wall; GUI.DrawTexture(new Rect(cxm - fw / 2, fy + sh, fw, fh), texDisc);
            GUI.DrawTexture(new Rect(cxm - fw / 2, fy + fh / 2, fw, sh), white);
            // 윗면 + 반사
            GUI.color = face; GUI.DrawTexture(new Rect(cxm - fw / 2, fy, fw, fh), texDisc);
            GUI.color = new Color(1, 1, 1, !ready ? 0.05f : 0.22f); GUI.DrawTexture(new Rect(cxm - fw * 0.32f, fy + 6, fw * 0.5f, fh * 0.32f), texDisc);
            GUI.color = Color.white;
            // 윗면 글자
            Lbl(new Rect(cxm - fw / 2, fy + 2, fw, fh - 4), Fit("<b><color=" + (!ready ? "#afbfcc" : Th.btnInk) + ">" + word + "</color></b>", ready ? 28 : 20, fw-12, center, 11), center);
            if (glowA > 0)
            {   // 단추 둘레 꺾쇠 두 겹이 숨 쉼 (받침 그림을 테로 가로지르지 않게 꺾쇠만)
                var gr = new Rect(cxm - fw / 2 - 12, fy0 - 8, fw + 24, fh + side + 12);
                Brackets(gr, new Color(Th.btnGlow.r, Th.btnGlow.g, Th.btnGlow.b, Mathf.Min(1, glowA)), 12, 2);
                Brackets(new Rect(gr.x - 5, gr.y - 5, gr.width + 10, gr.height + 10), new Color(Th.btnGlow.r, Th.btnGlow.g, Th.btnGlow.b, glowA * 0.45f), 8, 1);
            }
            return ready && Bt(hit, GUIContent.none, GUIStyle.none);
        }
    }
}
