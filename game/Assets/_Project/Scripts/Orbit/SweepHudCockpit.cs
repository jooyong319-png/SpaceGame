using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🕹 조종실 — 선체 그림 · 명판 · 조종대
    public partial class SweepHud
    {
        // ───────────────────────────────── 조종실 — 판과 판 사이의 집. 출동은 여기서만
        // 시안(cockpit.html 1600×1000)을 960×600 으로 — 사다리꼴 창 · 양옆 선체 판 · 아래 조종대
        static readonly Vector2[] WinPoly = { new Vector2(198, 42), new Vector2(762, 42), new Vector2(834, 336), new Vector2(126, 336) };
        static Texture2D hullTex, launchTex; GUIStyle bigC;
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
            Color32 bg = t.bg, plate = t.plate, rim = t.rim, edge = t.edge;   // 🎨 배 테마
            Vector2[] outer = Grow(WinPoly, t.rimW), inner = Grow(WinPoly, 1.4f);
            var leftPlate = new[] { new Vector2(0, 0), new Vector2(198, 42), new Vector2(126, 336), new Vector2(0, 384) };
            var rightPlate = new[] { new Vector2(W, 0), new Vector2(762, 42), new Vector2(834, 336), new Vector2(W, 384) };
            // 🖼 도트 실내(픽셀랩) — 벽 · 배관 · 램프 · 조종대. 창 · 창틀은 위 코드 그대로(배 테마 유지)
            var art = Resources.Load<Texture2D>("cockpit/hull_bg");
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

        void Cockpit()
        {
            var S = sim.S; var M = sim.M;
            if (hullTex == null || hullShip != sim.Ship) { hullShip = sim.Ship; BuildHull(Th); }
            // 선체 — 가운데 960 밖(넓은 화면)은 바탕색
            GUI.color = (Color)Th.bg; GUI.DrawTexture(new Rect(0, 0, ox + 1, RefH), white); GUI.DrawTexture(new Rect(ox + 959, 0, vw - ox - 959, RefH), white); GUI.color = Color.white;
            if (Cy0 > 0.5f) { GUI.DrawTextureWithTexCoords(new Rect(ox, 0, 960, Cy0 + 1), hullTex, new Rect(0, 599f / 600, 1, 1f / 600)); GUI.DrawTextureWithTexCoords(new Rect(ox, Cy0 + 599, 960, RefH - Cy0 - 599), hullTex, new Rect(0, 0, 1, 1f / 600)); }   // 📐 600 그림 위아래 빈 띠 = 그림 맨 윗줄 · 맨 아랫줄을 늘여 잇는다
            var ckM = PushY(Cy0);                                             // 📐 조종실 전체를 세로 가운데로 (11-22)
            GUI.DrawTexture(new Rect(ox, 0, 960, 600), hullTex);
            GUI.color = Th.rivet;                                             // 리벳
            for (int i = 0; i <= 12; i++) GUI.DrawTexture(new Rect(Mathf.Round(ox + 198 + 564 * i / 12f - 1.5f), 30, 3, 3), white);   // 리벳 = 3px 네모 도트 (번진 원 대신 11-22)
            for (int i = 0; i <= 18; i++) { float x = 36 + i * 49; GUI.DrawTexture(new Rect(Mathf.Round(ox + x - 1.5f), 365 + (x < 126 || x > 834 ? 12 : 0), 3, 3), white); }
            GUI.color = Color.white;
            CockDeco();                                                       // 🎨 배 테마는 창으로만 — 창틀 무늬(BuildHull) · 창 위 장식

            // 위 — 돈 (창 위 가운데)
            big.fontSize = 22;   // 도트 글꼴 11의 배수 (정돈 5)
            { var cs = bigC ?? (bigC = new GUIStyle(big) { alignment = TextAnchor.MiddleCenter }); string nv = KNum.Fmt(shown); float nw = cs.CalcSize(new GUIContent(nv)).x, x0 = ox + 480 - (nw + 24) / 2; OrbIco(x0, 8); Lbl(new Rect(x0 + 24, 0, nw + 4, 34), nv, cs); }   // 꼴은 한 번만 만든다
            big.fontSize = 20;
            CreditScreen = new Vector2((ox + 480) * scale, Screen.height - (16 + Cy0 + oy) * scale);   // 화면 좌표(아래가 0) — 위쪽 돈 자리
            // 창 안 — 납부 완료 알림
            if (paidT > 0 && paidBill > 0)
            {
                var pb = SweepSim.Bills[paidBill - 1];
                // 청구서 판(~ox+295)과 항로 판(ox+665~) 사이 받침 위로 (위 가운데는 잔해 위라 안 읽힌다)
                title.fontSize = 24; string pt1 = Fit(Loc.T("<color=#ffdf95>납부 완료</color> · ") + pb.t, 24, 340, title, 14);
                title.fontSize = 16; string pt2 = Fit(pb.perk, 16, 340, title, 10);
                float pw = Mathf.Min(360, Mathf.Max(title.CalcSize(new GUIContent(pt1)).x, title.CalcSize(new GUIContent(pt2)).x) + 32);
                var pr = new Rect(ox + 480 - pw / 2, 170, pw, 62);
                float pa = Mathf.Clamp01(paidT / 0.4f); bool paEn = GUI.enabled; GUI.enabled = true;   // 보상 창이 뜨기 전 입력 잠금 중에도 글자는 밝게 · 사라질 땐 바탕과 글자가 같이 빠진다
                GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.86f * pa); GUI.DrawTexture(pr, white); Frame(pr, new Color(1f, 0.87f, 0.58f, 0.6f * pa), 1); GUI.color = new Color(1, 1, 1, pa);
                title.fontSize = 24; Lbl(new Rect(pr.x, pr.y + 4, pr.width, 32), pt1, title);
                title.fontSize = 16; Lbl(new Rect(pr.x, pr.y + 36, pr.width, 22), pt2, title);
                GUI.color = Color.white; GUI.enabled = paEn;
            }

            bool due = S.overdue && !M.cleanReady;
            // ① 청구서 — 조종대 위 홀로그램
            HoloBill(due);

            // ② 출동 보고 — 초록 브라운관 · ③ 궤도일보 — LED 전광판 · ④ 회사 명판 — 황동판 (사장님 BBA 09-24)
            CrtReport(new Rect(ox + 12, 34, 158, 120));
            LoanSlips();                                                       // 💳 받은 대출만큼 창 왼쪽 위에 대출증
            bool ledTall = (sim.S.front1 >= 0 && sim.S.front2 >= 0 && !frontOpen); LedNews(new Rect(ox + 769, 36, 176, ledTall ? 150 : 94));
            FrontPick();                                                // ★ 1면 조작

            // ⑤ ‹ 정비고 · 떠돌이 상인 › — 화면 양옆 탭 (누르면 옆 방으로 슥)
            int canN = 0; for (int i = 0; i < SweepSim.NodeCount; i++) if (sim.State(i) == NodeSt.Can) canN++;   // 살 수 있는 칸을 전부 센다 (무기 · 항로 · 연료 칸 포함)
            if (NavTab(false, Loc.T("정비고"), canN > 0 ? Loc.T("<color=#f2c14e>구매 가능 ") + canN + "</color>" : "", SweepGame.Amber)) GoFlow(3);
            if(sim.ShopOpen && NavTab(true,Loc.T("떠돌이 상인"),"",SweepGame.Amber))GoFlow(5);
            if (TourStage > 0 && dlgId == null) TourTab();   // 🧭 첫 출동 안내 — 갈 탭이 깜빡인다
            // 🧭 오른쪽 탭은 상인이 온 날만

            // ⑥ 항로 — 조종대 오른쪽 홀로그램 (행성 다섯 · 의뢰)
            RouteHolo();


            // ⑦ 출동 버튼 (가운데 아래) — 받침 위에 둥근 누름 버튼, 윗면에 「출동」
            {
                float cxm = ox + 480, fy0 = 458, fw = 150, fh = 62, side = 16;
                var hit = new Rect(cxm - fw / 2, fy0, fw, fh + side);
                bool hover = !due && paidT < 2.4f && hit.Contains(Mp);   // 납부 직후 0.6초는 안 눌리니 눌리는 그림도 없다
                bool press = hover && Mouse.current != null && Mouse.current.leftButton.isPressed;
                float dip = press ? 10 : 0;                                   // 누르면 몸통이 받침 속으로
                float glow = due ? 0 : 0.5f + 0.5f * Mathf.Sin(Time.time * 2.4f);
                Color face = due ? new Color(0.32f, 0.3f, 0.28f) : hover ? Th.btnHover : Th.btnFace;
                Color wall = due ? new Color(0.18f, 0.17f, 0.16f) : Th.btnWall;
                // 빛 번짐 — 둥근 빛 대신 단추 둘레 사각 테 · 꺾쇠가 숨 쉼 (사장님 「원 번짐 밤티」 11-22)
                float glowA = due ? 0 : (reduceMotion ? 0.45f : 0.3f + 0.35f * glow) + (hover ? 0.25f : 0);   // 꺾쇠는 글자 다음에 그림 (아래)
                // 받침 (어두운 테 + 그림자)
                ResTex(ref launchTex, "cockpit/launch_base");
                if (launchTex != null)
                {   // 🖼 픽셀랩 도트 받침 — 리벳 · 붉은 등 · 경고 줄 (홀로그램 투사기와 같은 화풍)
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
                if (glowA > 0)
                {   // 단추 둘레 꺾쇠 두 겹이 숨 쉼 (받침 그림을 테로 가로지르지 않게 꺾쇠만)
                    var gr = new Rect(cxm - fw / 2 - 12, fy0 - 8, fw + 24, fh + side + 12);
                    Brackets(gr, new Color(Th.btnGlow.r, Th.btnGlow.g, Th.btnGlow.b, Mathf.Min(1, glowA)), 12, 2);
                    Brackets(new Rect(gr.x - 5, gr.y - 5, gr.width + 10, gr.height + 10), new Color(Th.btnGlow.r, Th.btnGlow.g, Th.btnGlow.b, glowA * 0.45f), 8, 1);
                }
                if (sim.S.bill == SweepSim.Bills.Length - 1 && !sim.M.cleanReady && BillLevel(out double shortage) > 0 && shortage > 0)
                {   var wr = new Rect(cxm - 88, fy0 - 38, 176, 28); GUI.color = new Color(0.05f, 0.03f, 0.04f, 0.88f); GUI.DrawTexture(wr, Texture2D.whiteTexture); GUI.color = Color.white;   // 출동 단추 바로 위 · 파산 유리(ox+379까지)와 복권(ox+570부터) 사이에만 · 짧은 한 줄 (검토 gear-100 11-22)
                    Lbl(wr, Fit("<b>" + Col(HRed, string.Format(Loc.T("이대로면 {0} 모자람"), BlNum(shortage))) + "</b>", 18, wr.width - 10, center, 11), center); }   // 할부 정보 「모자람 N」(지금 보유 기준)과 다른 숫자라 납부 창과 같은 이름 · 벌이까지 셈한 예상 (검토 gear-100 3차)
                if (Bt(hit, GUIContent.none, GUIStyle.none) && paidT < 2.4f) Go();
                if (!due && sim.S.runs == 0 && sim.M.company <= 1 && sim.M.flags.Contains("dlg:bay") && tutId == null && !DlgOn)
                {   // 🚀 첫 출동 전까지 단추 위에 통통 튀는 화살표 · 처음 뜰 때 소리 한 번 (사장님 「정비소 튜토 끝나면 출발 눌러서 출발하게 유도」 11-08)
                    if (!sim.M.flags.Contains("g:go1")) { sim.M.flags.Add("g:go1"); OrbitSfx.Play("unit", 0.8f); }
                    float bob = reduceMotion ? 0 : Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * 12f, ay = fy - 46 - bob;
                    GUI.color = SweepGame.Amber; for (int q = 0; q < 6; q++) GUI.DrawTexture(new Rect(cxm - 14 + q * 2.5f, ay + q * 3, 28 - q * 5, 3), white);   // ▼ 도트 화살표
                    GUI.color = Color.white;
                    Lbl(new Rect(cxm - 140, ay - 30, 280, 28), "<size=16><b><color=#ffdf95>" + Loc.T("눌러서 첫 출동!") + "</color></b></size>", center);
                }
            }

            // 🧯 파산 단추 — 출동 단추 왼쪽 위, 유리 덮개 속
            if (!sim.M.cleanReady && sim.S.bill < SweepSim.Bills.Length) BankruptGlass(new Rect(ox + 480 - 75 - 96, 404, 70, 78));   // 청구서를 다 갚으면 파산은 없다
            // 🎟 복권 — 분홍 홀로그램 (출동 버튼 오른쪽)
            LottoHolo();
            // 아래 한 줄
            if (due || sim.S.runs < 3 && sim.M.company <= 1)   // 안내 줄은 처음 세 판 · 납부일만 · 안 보일 땐 글을 만들지도 않는다
            {
                string tip = due ? "<color=" + (dueNag > 0 ? "#ff9b8f" : "#b8a89a") + Loc.T(">납부일: 왼쪽 홀로그램 할부 판에서 납부 · 대출 · 또는 파산</color>") : Loc.T("Space 길게 · 할부 납부 · 창밖 · 지금 내 궤도 · 궤도 확장 ") + Mathf.RoundToInt((float)(sim.Widen - 1) * 100) + Loc.T("% · 한 판 ") + Mathf.RoundToInt((float)sim.FuelMax) + Loc.T("초");
                Lbl(new Rect(ox + 170, 567, 620, 29), Fit(tip, 12, 616, center, 10), center);
            }
            GUI.matrix = ckM;
        }

    
        // 💳 대출증 — 회사마다 쌓인다 (사장님 「대출 받으면 조종석 창문 왼쪽 위에 대출증이 하나씩 붙게」 11-07)
        static Texture2D orbTex;
        /// <summary>🪙 오르브 아이콘 — 금액 앞 「오르브」 글자 대신 (PixelLab)</summary>
        void OrbIco(float x, float y, float s = 16) { ResTex(ref orbTex, "cockpit/orb", true); if (orbTex != null) { float d = s * 0.4f, b = s + d; var c = GUI.color; GUI.color = new Color(1, 1, 1, c.a); GUI.DrawTexture(new Rect(x - d, y - d / 2, b, b), orbTex); GUI.color = c; } }   // 오른쪽 끝을 맞춘 채 1.4배 (사장님 「더 크게」 11-07)
        static Texture2D coreTex;
        /// <summary>🔮 코어 아이콘 (가게 「양자 코어」 그림) — 「코어 N」 글자 대신</summary>
        void CoreIco(float x, float y, float s = 18) { ResTex(ref coreTex, "shop/key", true); if (coreTex != null) { var c = GUI.color; GUI.color = new Color(1, 1, 1, c.a); GUI.DrawTexture(new Rect(x, y, s, s), coreTex); GUI.color = c; } }
        static Texture2D loanSlipTex; int slipSeen = -1; float slipAt = -9;
        void LoanSlips()
        {
            int n = Mathf.Min(sim.S.loanN, 10);   // 💳 창문엔 10장까지만 붙인다
            if (slipSeen < 0 || n < slipSeen) slipSeen = n;
            if (n > slipSeen) { slipSeen = n; slipAt = Time.unscaledTime; OrbitSfx.Play("clank", 0.5f, 0.05f, 0f); }
            if (n <= 0) return;
            ResTex(ref loanSlipTex, "cockpit/loan_slip", true);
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
            if (all.Contains(Mp))
            {   // 마우스를 올리면 몇 번 썼는지 · 남은 빚
                string tip = Loc.T("대출 ") + sim.S.loanN + Loc.T("번") + (sim.S.debt > 0 ? Loc.T(" · 갚을 빚 ") + KNum.Fmt(sim.S.debt) : Loc.T(" · 빚 없음"));
                float tw = label.CalcSize(new GUIContent("<size=12>" + tip + "</size>")).x + 16; var tr = new Rect(all.x, all.yMax + 4, tw, 22);
                GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.95f); GUI.DrawTexture(tr, white); Frame(tr, new Color(1f, 0.7f, 0.66f, 0.8f), 1); GUI.color = Color.white;
                Lbl(tr, "<size=12><color=#ffd0c8>" + tip + "</color></size>", center);
            }
        }
}
}
