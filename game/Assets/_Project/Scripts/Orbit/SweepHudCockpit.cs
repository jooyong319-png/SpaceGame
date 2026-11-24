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
                    else if (InQuad(outer, fx, fy)) c = t.deco == 1 ? (((int)(fx + fy) / 8) % 2 == 0 ? new Color32(255, 204, 31, 255) : rim) : t.deco == 2 ? Rope(fx, fy, rim) : t.deco == 3 ? Mil(fx, fy, rim, outer) : t.deco == 4 ? Chevron(fx, fy, rim) : t.deco == 5 ? Frost(fx, fy, rim) : t.deco == 6 ? Stripe(fx, fy, rim) : rim;   // 창틀 무늬 — 산탄선 경고 줄무늬 · 작살선 밧줄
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
            CockDeco();                                                       // 🎨 배 테마는 창으로만 — 창틀 무늬(BuildHull) · 창 위 장식 (09-26)

            // 위 — 돈 (창 위 가운데)
            big.fontSize = 22;   // 도트 글꼴 11의 배수 (정돈 5)
            Lbl(new Rect(ox + 330, 2, 300, 28), Loc.T("<size=13><color=#8a9bb3>돈</color></size>  ") + KNum.Fmt(shown), new GUIStyle(big) { alignment = TextAnchor.MiddleCenter });
            big.fontSize = 20;
            CreditScreen = new Vector2((ox + 480) * scale, Screen.height - (16 + oy) * scale);   // 화면 좌표(아래가 0) — 위쪽 돈 자리 (예전엔 위아래가 뒤집혀 아래로 갔다)
            // 창 안 — 납부 완료 알림
            if (paidT > 0 && paidBill > 0)
            {
                var pb = SweepSim.Bills[paidBill - 1];
                title.fontSize = 24; Lbl(new Rect(ox + 200, 60, 560, 32), Loc.T("<color=#ffdf95>납부 완료</color> · ") + pb.t, title);
                title.fontSize = 16; Lbl(new Rect(ox + 200, 92, 560, 24), pb.perk, title);
            }

            bool due = S.overdue && !M.cleanReady;
            // ① 청구서 — 조종대 위 홀로그램 (09-24 C안)
            HoloBill(due);

            // ② 출동 보고 — 초록 브라운관 · ③ 궤도일보 — LED 전광판 · ④ 회사 명판 — 황동판 (09-24 사장님 BBA)
            CrtReport(new Rect(ox + 12, 34, 158, 120));
            LoanSlips();                                                       // 💳 11-07 받은 대출만큼 창 왼쪽 위에 대출증
            LedNews(new Rect(ox + 769, 36, 176, 150));
            BrassPlate(new Rect(ox + 769, 192, 176, 52));

            // ⑤ ‹ 정비고로 — 화면 왼쪽 탭 (누르면 옆 방으로 슥)
            int canN = 0; for (int b = 0; b < 4; b++) canN += CanCount(b);
            if (sim.ShopOpen) { if (NavTab(false, Loc.T("부품 가게"), canN > 0 ? Loc.T("<color=#f2c14e>정비 ") + canN + Loc.T("칸</color>") : "", SweepGame.Amber)) GoFlow(5); }   // 한 칸씩 — 정비고 ‹ 가게 ‹ 조종실 (09-25 사장님: 곧장 정비고로 가니 이상하다)
            else if (NavTab(false, Loc.T("정비고로"), canN > 0 ? Loc.T("<color=#f2c14e>구매 가능 ") + canN + "</color>" : "", SweepGame.Amber)) GoFlow(3);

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
                // 빛 번짐 — 둥근 빛 대신 단추 둘레 사각 테 · 꺾쇠가 숨 쉼 (사장님 「원 번짐 밤티」 11-22)
                float glowA = due ? 0 : (reduceMotion ? 0.45f : 0.3f + 0.35f * glow) + (hover ? 0.25f : 0);   // 꺾쇠는 글자 다음에 그림 (아래)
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
                string word = due ? Loc.T("납부일") : M.cleanReady ? Loc.T("청산") : Loc.T("출동");
                Lbl(new Rect(cxm - fw / 2, fy + 2, fw, fh - 4), "<size=" + (due ? 20 : 28) + "><b><color=" + (due ? "#6a655e" : Th.btnInk) + ">" + word + "</color></b></size>", center);
                if (glowA > 0)
                {   // 단추 둘레 꺾쇠 두 겹이 숨 쉼 (받침 그림을 테로 가로지르지 않게 꺾쇠만)
                    var gr = new Rect(cxm - fw / 2 - 12, fy0 - 8, fw + 24, fh + side + 12);
                    Brackets(gr, new Color(Th.btnGlow.r, Th.btnGlow.g, Th.btnGlow.b, Mathf.Min(1, glowA)), 12, 2);
                    Brackets(new Rect(gr.x - 5, gr.y - 5, gr.width + 10, gr.height + 10), new Color(Th.btnGlow.r, Th.btnGlow.g, Th.btnGlow.b, glowA * 0.45f), 8, 1);
                }
                if (Bt(hit, GUIContent.none, GUIStyle.none) && paidT < 2.4f) Go();
            }

            // 🧯 파산 단추 — 출동 단추 왼쪽 위, 유리 덮개 속 (09-24 사장님)
            BankruptGlass(new Rect(ox + 480 - 75 - 96, 404, 70, 78));
            // 아래 한 줄
            string tip = due ? "<color=" + (dueNag > 0 ? "#ff9b8f" : "#b8a89a") + Loc.T(">납부일 — 왼쪽 홀로그램 청구서: 납부 · 대출 · 또는 파산</color>") : Loc.T("Space = 출동 · 창밖 = 지금 내 궤도 · 맵 크기 ") + Mathf.RoundToInt((float)(sim.Bo / sim.BoAt(SweepSim.WideStart)) * 100) + Loc.T("% · 한 판 ") + Mathf.RoundToInt((float)sim.FuelMax) + Loc.T("초");
            if (due || sim.S.runs < 3 && sim.M.company <= 1) Lbl(new Rect(ox + 200, 570 - 3, 560, 26), "<size=12>" + tip + "</size>", center);   // 안내 줄은 처음 세 판 · 납부일만 (정돈 13)
        }

        // 💳 11-07 사장님 「대출 받으면 조종석 창문 왼쪽 위에 대출증이 하나씩 붙게」 (PixelLab · 8c84e001) — 이 회사 대출 기록(loanLog) 장수 · 횟수 상한은 없어 그림은 SlipShow 장까지
        static Texture2D loanSlipTex; int slipSeen = -1; float slipAt = -9;
        const int SlipShow = 8;                                               // 그릴 최대 장수 (임시값 · 창 왼쪽 위 폭)
        void LoanSlips()
        {
            int loans = 0; if (sim.S.loanLog != null) foreach (var l in sim.S.loanLog) if (l.kind == 0) loans++;
            int n = Mathf.Min(loans, SlipShow);
            if (slipSeen < 0 || loans < slipSeen) slipSeen = loans;
            if (loans > slipSeen) { slipSeen = loans; slipAt = Time.unscaledTime; OrbitSfx.Play("clank", 0.5f, 0.05f, 0f); }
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
                string tip = Loc.T("대출 ") + loans + (sim.S.debt > 0 ? Loc.T(" · 갚을 빚 ") + KNum.Fmt(sim.S.debt) : Loc.T(" · 빚 없음"));
                float tw = label.CalcSize(new GUIContent("<size=12>" + tip + "</size>")).x + 16; var tr = new Rect(all.x, all.yMax + 4, tw, 22);
                GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.95f); GUI.DrawTexture(tr, white); Frame(tr, new Color(1f, 0.7f, 0.66f, 0.8f), 1); GUI.color = Color.white;
                Lbl(tr, "<size=12><color=#ffd0c8>" + tip + "</color></size>", center);
            }
        }

    }
}
