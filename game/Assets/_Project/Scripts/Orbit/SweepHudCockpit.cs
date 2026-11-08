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
        static Texture2D hullTex, launchTex; GUIStyle bigC;
        static Texture2D hullArt;
        public static void TestHullArt(Texture2D t) { hullArt = t; hullTex = null; }   // 캡처용 — 배경 그림 바꿔 보기 (null = 원래 그림)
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
            // 🖼 10-07 도트 실내(픽셀랩) — 벽 · 배관 · 램프 · 조종대. 창 · 창틀은 위 코드 그대로(배 테마 유지)
            var art = hullArt != null ? hullArt : Resources.Load<Texture2D>("cockpit/hull_bg");
            Color32[] ap = art != null && art.isReadable && art.width == W && art.height == H ? art.GetPixels32() : null;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    Color32 c;
                    if (InQuad(WinPoly, fx, fy)) c = new Color32(0, 0, 0, 0);
                    else if (InQuad(inner, fx, fy)) c = edge;
                    else if (InQuad(outer, fx, fy)) c = t.deco == 1 ? (((int)(fx + fy) / 8) % 2 == 0 ? new Color32(255, 204, 31, 255) : rim) : t.deco == 2 ? Rope(fx, fy, rim) : t.deco == 3 ? Mil(fx, fy, rim, outer) : t.deco == 4 ? Chevron(fx, fy, rim) : t.deco == 5 ? Frost(fx, fy, rim) : t.deco == 6 ? Stripe(fx, fy, rim) : rim;   // 창틀 무늬 — 산탄선 경고 줄무늬 · 작살선 밧줄
                    else if (ap != null && ap[(H - 1 - y) * W + x].a > 0) c = ap[(H - 1 - y) * W + x];   // 투명한 곳(조종대)은 아래 코드 그림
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
            Lbl(new Rect(r.x + 10, r.y + 6 - 3, r.width - 20, 22), "<size=11><color=#8a93a3>" + cap + "</color></size>", label);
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
            for (int i = 0; i <= 12; i++) GUI.DrawTexture(new Rect(ox + 198 + 564 * i / 12f - 2, 30, 4, 4), texDisc);
            for (int i = 0; i <= 18; i++) { float x = 36 + i * 49; GUI.DrawTexture(new Rect(ox + x - 2, 365 + (x < 126 || x > 834 ? 12 : 0), 4, 4), texDisc); }
            GUI.color = Color.white;
            CockDeco();                                                       // 🎨 배 테마는 창으로만 — 창틀 무늬(BuildHull) · 창 위 장식 (09-26)

            // 위 — 돈 (창 위 가운데)
            big.fontSize = 22;   // 도트 글꼴 11의 배수 (정돈 5)
            { var cs = bigC ?? (bigC = new GUIStyle(big) { alignment = TextAnchor.MiddleCenter }); string nv = KNum.Fmt(shown); float nw = cs.CalcSize(new GUIContent(nv)).x, x0 = ox + 480 - (nw + 24) / 2; OrbIco(x0, 8); Lbl(new Rect(x0 + 24, 2, nw + 4, 28), nv, cs); }   // 10-08 프레임마다 새로 만들던 것
            big.fontSize = 20;
            CreditScreen = new Vector2((ox + 480) * scale, Screen.height - (16 + oy) * scale);   // 화면 좌표(아래가 0) — 위쪽 돈 자리 (예전엔 위아래가 뒤집혀 아래로 갔다)
            // 창 안 — 납부 완료 알림
            if (paidT > 0 && paidBill > 0)
            {
                var pb = SweepSim.Bills[paidBill - 1];
                // 10-12 위 가운데(y 60)는 「MY STOCK」 판에 머리가 가려지고 아래 줄은 잔해 위라 안 읽혔다 → 주식 판 아래 · 청구서 판(~ox+295)과 항로 판(ox+665~) 사이 받침 위로
                title.fontSize = 24; string pt1 = Fit(Loc.T("<color=#ffdf95>납부 완료</color> · ") + pb.t, 24, 340, title, 14);
                title.fontSize = 16; string pt2 = Fit(pb.perk, 16, 340, title, 10);
                float pw = Mathf.Min(360, Mathf.Max(title.CalcSize(new GUIContent(pt1)).x, title.CalcSize(new GUIContent(pt2)).x) + 32);
                var pr = new Rect(ox + 480 - pw / 2, 170, pw, 62);
                float pa = Mathf.Clamp01(paidT / 0.4f); bool paEn = GUI.enabled; GUI.enabled = true;   // 11-04 보상 창이 뜨기 전 0.6초 동안 입력 잠금 때문에 글자가 회색이었고, 사라질 때 바탕만 먼저 빠져 글자가 지구와 엉켰다
                GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.86f * pa); GUI.DrawTexture(pr, white); Frame(pr, new Color(1f, 0.87f, 0.58f, 0.6f * pa), 1); GUI.color = new Color(1, 1, 1, pa);
                title.fontSize = 24; Lbl(new Rect(pr.x, pr.y + 4, pr.width, 32), pt1, title);
                title.fontSize = 16; Lbl(new Rect(pr.x, pr.y + 36, pr.width, 22), pt2, title);
                GUI.color = Color.white; GUI.enabled = paEn;
            }

            bool due = S.overdue && !M.cleanReady;
            // ① 청구서 — 조종대 위 홀로그램 (09-24 C안)
            HoloBill(due);

            // ② 출동 보고 — 초록 브라운관 · ③ 궤도일보 — LED 전광판 · ④ 회사 명판 — 황동판 (09-24 사장님 BBA)
            CrtReport(new Rect(ox + 12, 34, 158, 120));
            LoanSlips();                                                       // 💳 11-07 받은 대출만큼 창 왼쪽 위에 대출증
            bool ledTall = InsiderTip() != null || (sim.S.front1 >= 0 && sim.S.front2 >= 0 && sim.Mk != null && !frontOpen); LedNews(new Rect(ox + 769, 36, 176, ledTall ? 150 : 94));
            MyStockBoard();                                             // 📈 내 주식 시세판
            FrontPick();                                                // ★ 1면 조작

            // ⑤ ‹ 정비고로 · 증권 하러 가기 › — 화면 양옆 탭 (누르면 옆 방으로 슥)
            int canN = 0; for (int i = 0; i < SweepSim.NodeCount; i++) if (sim.State(i) == NodeSt.Can) canN++;   // 10-31 가지 넷만 세어 무기 · 항로 · 연료 칸이 빠졌다
            if (NavTab(false, Loc.T("정비고로"), canN > 0 ? Loc.T("<color=#f2c14e>구매 가능 ") + canN + "</color>" : "", SweepGame.Amber)) GoFlow(3);
            if (sim.ShopOpen && NavTab(true, sim.S.merchant ? Loc.T("떠돌이 상인") : Loc.T("부품 가게"), "", SweepGame.Amber)) GoFlow(5);   // 🧭 11-07 가게는 조종실 오른쪽
            if (TourStage > 0 && dlgId == null) TourTab(false);   // 11-07 증권도 왼쪽         // 🧭 10-19 첫 출동 안내 — 갈 탭이 깜빡인다
            // 🧭 11-07 증권은 정비고 왼쪽으로 옮김 — 조종실 오른쪽 탭 없음

            // ⑥ 항로 — 조종대 오른쪽 홀로그램 (행성 다섯 · 의뢰)
            RouteHolo();

            // ⑦ 출동 버튼 (가운데 아래) — 받침 위에 둥근 누름 버튼, 윗면에 「출동」
            {
                float cxm = ox + 480, fy0 = 458, fw = 150, fh = 62, side = 16;
                var hit = new Rect(cxm - fw / 2, fy0, fw, fh + side);
                bool hover = !due && paidT < 2.4f && hit.Contains(Event.current.mousePosition);   // 10-31 납부 직후 0.6초는 눌리지 않는데 눌리는 그림이 나왔다
                bool press = hover && Mouse.current != null && Mouse.current.leftButton.isPressed;
                float dip = press ? 10 : 0;                                   // 누르면 몸통이 받침 속으로
                float glow = due ? 0 : 0.5f + 0.5f * Mathf.Sin(Time.time * 2.4f);
                Color face = due ? new Color(0.32f, 0.3f, 0.28f) : hover ? Th.btnHover : Th.btnFace;
                Color wall = due ? new Color(0.18f, 0.17f, 0.16f) : Th.btnWall;
                // 빛 번짐
                GUI.color = new Color(Th.btnGlow.r, Th.btnGlow.g, Th.btnGlow.b, due ? 0 : 0.10f + 0.10f * glow + (hover ? 0.08f : 0)); GUI.DrawTexture(new Rect(cxm - 120, fy0 - 26, 240, 150), texDisc);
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
                GUI.color = new Color(1, 1, 1, due ? 0.05f : 0.22f); GUI.DrawTexture(new Rect(cxm - fw * 0.32f, fy + 6, fw * 0.5f, fh * 0.32f), texDisc);
                GUI.color = Color.white;
                // 윗면 글자
                string word = due ? Loc.T("납부 먼저") : M.cleanReady ? Loc.T("청산") : Loc.T("출동");
                Lbl(new Rect(cxm - fw / 2, fy + 2, fw, fh - 4), "<size=" + (due ? 20 : 28) + "><b><color=" + (due ? "#6a655e" : Th.btnInk) + ">" + word + "</color></b></size>", center);
                if (Bt(hit, GUIContent.none, GUIStyle.none) && paidT < 2.4f) Go();
                if (!due && sim.S.runs == 0 && sim.M.company <= 1 && sim.M.flags.Contains("dlg:bay") && tutId == null && !DlgOn)
                {   // 🚀 11-08 사장님 「정비소 튜토 끝나면 출발 눌러서 출발하게 유도」 — 첫 출동 전까지 단추 위에 통통 튀는 화살표 · 처음 뜰 때 소리 한 번
                    if (!sim.M.flags.Contains("g:go1")) { sim.M.flags.Add("g:go1"); OrbitSfx.Play("unit", 0.8f); }
                    float bob = reduceMotion ? 0 : Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * 12f, ay = fy - 46 - bob;
                    GUI.color = SweepGame.Amber; for (int q = 0; q < 6; q++) GUI.DrawTexture(new Rect(cxm - 14 + q * 2.5f, ay + q * 3, 28 - q * 5, 3), white);   // ▼ 도트 화살표
                    GUI.color = Color.white;
                    Lbl(new Rect(cxm - 120, ay - 30, 240, 26), "<size=16><b><color=#ffdf95>" + Loc.T("눌러서 첫 출동!") + "</color></b></size>", center);
                }
            }

            // 🧯 파산 단추 — 출동 단추 왼쪽 위, 유리 덮개 속 (09-24 사장님)
            if (!sim.M.cleanReady && sim.S.bill < SweepSim.Bills.Length) BankruptGlass(new Rect(ox + 480 - 75 - 96, 404, 70, 78));   // 10-21 청구서를 다 갚으면 파산은 없다 · 「3장부터」 이름표가 남아 헷갈렸다
            // 🎟 복권 — 분홍 홀로그램 (출동 버튼 오른쪽)
            LottoHolo();
            // 아래 한 줄
            string tip = due ? "<color=" + (dueNag > 0 ? "#ff9b8f" : "#b8a89a") + Loc.T(">납부일: 왼쪽 홀로그램 청구서에서 납부 · 대출 · 또는 파산</color>") : Loc.T("Space 길게 · 청구서 납부 · 창밖 · 지금 내 궤도 · 궤도 확장 ") + Mathf.RoundToInt((float)(sim.Widen - 1) * 100) + Loc.T("% · 한 판 ") + Mathf.RoundToInt((float)sim.FuelMax) + Loc.T("초");
            if (due || sim.S.runs < 3 && sim.M.company <= 1) Lbl(new Rect(ox + 200, 570 - 3, 560, 26), "<size=12>" + tip + "</size>", center);   // 안내 줄은 처음 세 판 · 납부일만 (정돈 13)
        }

    
        // 💳 11-07 사장님 「대출 받으면 조종석 창문 왼쪽 위에 대출증이 하나씩 붙게」 — 회사마다 최대 3장 (PixelLab)
        static Texture2D orbTex;
        /// <summary>🪙 11-07 오르브 아이콘 — 금액 앞 「오르브」 글자 대신 (PixelLab)</summary>
        void OrbIco(float x, float y, float s = 16) { if (orbTex == null) { orbTex = Resources.Load<Texture2D>("cockpit/orb"); if (orbTex != null) orbTex.filterMode = FilterMode.Point; } if (orbTex != null) { float d = s * 0.4f, b = s + d; var c = GUI.color; GUI.color = new Color(1, 1, 1, c.a); GUI.DrawTexture(new Rect(x - d, y - d / 2, b, b), orbTex); GUI.color = c; } }   // 11-07 사장님 「더 크게」 — 자리는 그대로 · 오른쪽 끝을 맞춘 채 1.4배
        static Texture2D coreTex;
        /// <summary>🔮 11-07 코어 아이콘 (가게 「양자 코어」 그림) — 「코어 N」 글자 대신</summary>
        void CoreIco(float x, float y, float s = 18) { if (coreTex == null) { coreTex = Resources.Load<Texture2D>("shop/key"); if (coreTex != null) coreTex.filterMode = FilterMode.Point; } if (coreTex != null) { var c = GUI.color; GUI.color = new Color(1, 1, 1, c.a); GUI.DrawTexture(new Rect(x, y, s, s), coreTex); GUI.color = c; } }
        void CoreBox(Rect kr, int n) { string t = "<size=13><b><color=#d8ccff>" + n + "</color></b></size>"; float tw = center.CalcSize(new GUIContent(t)).x, x0 = kr.center.x - (tw + 22) / 2; CoreIco(x0, kr.center.y - 10, 20); Lbl(new Rect(x0 + 22, kr.y, tw + 4, kr.height), t, center); }
        static Texture2D loanSlipTex; int slipSeen = -1; float slipAt = -9;
        void LoanSlips()
        {
            int n = Mathf.Min(sim.S.loanN, 10);   // 💳 11-07 밤 한도 없앰 — 창문엔 10장까지만 붙인다
            if (slipSeen < 0 || n < slipSeen) slipSeen = n;
            if (n > slipSeen) { slipSeen = n; slipAt = Time.unscaledTime; OrbitSfx.Play("clank", 0.5f, 0.05f, 0f); }
            if (n <= 0) return;
            if (loanSlipTex == null) { loanSlipTex = Resources.Load<Texture2D>("cockpit/loan_slip"); if (loanSlipTex != null) loanSlipTex.filterMode = FilterMode.Point; }
            if (loanSlipTex == null) return;
            for (int i = 0; i < n; i++)
            {
                float w = 24, h = 36, x = ox + 214 + i * 30, y = 42 + (i % 2) * 4;   // 그림 1칸 = 화면 2픽셀 (1080p) · 살짝 들쭉날쭉
                float e = Time.unscaledTime - slipAt, sc = i == n - 1 && e < 0.3f && !reduceMotion ? Mathf.Lerp(1.8f, 1f, e / 0.3f) : 1;
                var r = new Rect(x + w / 2 - w * sc / 2, y - (sc - 1) * 10, w * sc, h * sc);
                GUI.color = new Color(0, 0, 0, 0.35f); GUI.DrawTexture(new Rect(r.x + 2, r.y + 2, r.width, r.height), loanSlipTex);
                GUI.color = Color.white; GUI.DrawTexture(r, loanSlipTex);
            }
            var all = new Rect(ox + 210, 38, 30 * n + 4, 48);
            if (all.Contains(Event.current.mousePosition))
            {   // 마우스를 올리면 몇 번 썼는지 · 남은 빚 (GPT 검토)
                string tip = Loc.T("대출 ") + sim.S.loanN + Loc.T("번") + (sim.S.debt > 0 ? Loc.T(" · 갚을 빚 ") + KNum.Fmt(sim.S.debt) : Loc.T(" · 빚 없음"));
                float tw = label.CalcSize(new GUIContent("<size=12>" + tip + "</size>")).x + 16; var tr = new Rect(all.x, all.yMax + 4, tw, 22);
                GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.95f); GUI.DrawTexture(tr, white); Frame(tr, new Color(1f, 0.7f, 0.66f, 0.8f), 1); GUI.color = Color.white;
                Lbl(tr, "<size=12><color=#ffd0c8>" + tip + "</color></size>", center);
            }
        }
}
}
