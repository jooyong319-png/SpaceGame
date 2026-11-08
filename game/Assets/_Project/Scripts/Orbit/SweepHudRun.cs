using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🚀 출동 화면 — 효과 · 폭풍 · 출발 · 알림 · 위 줄 · 자동 조준 · 주식 창 · 속보 띠 · 스킬 (09-28 나눔)
    public partial class SweepHud
    {
        // ───────────────────────────────── 연출 (도파민 사다리 §5)

        int chainHund, chainTierSeen; float chainPopT;
        string cBigTxt; float cBigT; int cBigSize; Color cBigC; bool cBigChain;
        /// <summary>가운데 큰 글자 한 줄 — 떠 있는 게 더 크거나 같으면 새 것은 버린다 (막 사라지는 중이면 바꾼다)</summary>
        public void Big(string t, float dur, int size, Color c, bool chain = false) { if (cBigT > 0.35f && size < cBigSize) return; cBigTxt = t; cBigT = dur; cBigSize = size; cBigC = c; cBigChain = chain; }
        /// <summary>🧲 10-17 사장님 「견인빔 너무 별로」 — 전엔 조각이 슬며시 움직이기만 해 켜진 줄도 몰랐다. 조준점 둘레 범위 고리 + 끌려오는 조각마다 빛줄기</summary>
        void TowBeam()
        {
            var R = sim.R; double tr = sim.TowR; if (tr <= 0 || R.over || R.fuel <= 0 || Event.current.type != EventType.Repaint) return;
            var aim = SimGui(new Vector2((float)R.ax, (float)R.ay)); float rr = Mathf.Abs(SimGui(new Vector2((float)(R.ax + tr), (float)R.ay)).x - aim.x);
            float pl = 0.5f + 0.5f * Mathf.Sin(Time.time * 5);
            GUI.color = new Color(0.55f, 0.9f, 1f, 0.10f + 0.06f * pl); GUI.DrawTexture(new Rect(aim.x - rr, aim.y - rr * 0.6f, rr * 2, rr * 1.2f), texRing);
            int n = 0;
            foreach (var d in R.junk)
            {
                if (d.dead || d.k != SweepSim.Chip || !d.free || d.capT < 0.3) continue;
                double dx = R.ax - d.x, dy = R.ay - d.y; if (dx * dx + dy * dy > tr * tr) continue;
                var p = SimGui(new Vector2((float)d.x, (float)d.y));
                Line(aim, p, new Color(0.6f, 0.92f, 1f, 0.35f), 1.5f);
                GUI.color = new Color(0.75f, 0.97f, 1f, 0.7f); GUI.DrawTexture(new Rect(p.x - 3, p.y - 3, 6, 6), texDisc);
                if (++n >= 40) break;
            }
            GUI.color = Color.white;
        }
        void Effects()
        {
            if (game.edgeGlow > 0.01f && !reduceMotion) { GUI.color = new Color(1f, 0.76f, 0.3f, game.edgeGlow * 0.22f); GUI.DrawTexture(new Rect(0, 0, vw, RefH), texVignette); }
            if (!sim.R.over && sim.Lv("e_brink") > 0 && sim.R.fuel > 0 && sim.R.fuel <= 2 + sim.Lv("e_brink") && !reduceMotion)
            {   // 🔥 벼랑 끝 — 값 ×2 인 동안 가장자리 금빛 깜빡
                GUI.color = new Color(1f, 0.8f, 0.25f, 0.07f + 0.05f * Mathf.Sin(Time.unscaledTime * 6f)); GUI.DrawTexture(new Rect(0, 0, vw, RefH), texVignette); GUI.color = Color.white;   // 미니멀 — 화면을 덮지 않게 옅게 · 10-31 그리기가 주석 뒤로 밀려 안 보였다 (10-20 ~)
            }
            if (!sim.R.over && sim.Lv("b_ignite") > 0)
            {   // 🔥 연쇄 점화 — 조준점 아래 점 셋 (같은 종류 몇 개째) · 점화되면 셋 다 주황
                var a = SimGui(new Vector2((float)sim.R.ax, (float)sim.R.ay + 30));
                for (int i = 0; i < 3; i++)
                {
                    bool on = sim.R.ignite || i < sim.R.igniteN;
                    GUI.color = on ? (sim.R.ignite ? new Color(1f, 0.55f, 0.2f, 0.95f) : new Color(1f, 0.85f, 0.4f, 0.9f)) : new Color(1f, 1f, 1f, 0.25f);
                    GUI.DrawTexture(new Rect(a.x - 14 + i * 10, a.y, 7, 7), texDisc);
                }
                GUI.color = Color.white;
            }
            if (game.flash > 0.01f) { GUI.color = new Color(1f, 0.97f, 0.9f, game.flash * 0.3f * SweepGame.FlashMul); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); }   // 흰 번쩍임 0.7 → 0.3 (블룸이 있어 화면이 하얗게 날아갔다)
            GUI.color = Color.white;
            var R = sim.R;
            if (!R.over) { EnsureEvTex(); EventActors(); }   // 🥞 11-04 사장님 「레이어 문제」 — 방어막 → 지나가는 배 → 연쇄 글자 → 경고 띠 순서 (전엔 방어막이 맨 위 · 배가 연쇄 글자를 덮었다)
            if (!R.over && R.chain >= 10 && R.chainT > 0)
            {
                int tier = R.chain >= 200 ? 4 : R.chain >= 80 ? 3 : R.chain >= 30 ? 2 : 1;
                // 200 넘으면 큰 글자는 200 · 500 · 1000 · 2000 · 5000 … 넘을 때만 1.5초 — 그 사이엔 위쪽 작은 계수기 (09-24: 콤보가 판 내내 가운데를 덮었다)
                int ms = 0; for (long m = 100; m <= R.chain; m = m.ToString()[0] == '1' ? m * 5 / 2 : m * 2) ms++;   // 100 · 250 · 500 · 1000 · 2500 …
                if (ms > chainHund) { chainHund = ms; chainPopT = 1.1f; Big(Loc.T("연쇄 ") + R.chain + "!", 1.1f, 38, new Color(1f, 0.87f, 0.58f), true); }   // 가운데는 고비를 넘을 때만 — 평소엔 오른쪽 위 계기 (09-26 정돈 1)
                if (tier > chainTierSeen) { chainTierSeen = tier; chainPopT = Mathf.Max(chainPopT, 0.6f); if (tier == 2) Big(Loc.T("연쇄 ") + R.chain + "!", 1.0f, 40, new Color(1f, 0.87f, 0.58f), true); }   // 📍 10-10 30 연쇄도 가운데에
                chainPopT -= UiDt;
                var cg = new Rect(vw - 150, 38, 138, 50);
                if (stockOpen) cg.x = StockRect.x - cg.width - 8;                    // 10-26 S 시세 창이 연쇄 상자 아래쪽을 덮어 윗머리만 삐져나왔다 — 창 왼쪽으로
                if (evWarnT > 0 || cBigChain && cBigT > 0) goto chainDone;                                      // 10-10 사건 예고 띠 밑에서 숫자가 줄무늬 사이로 비쳤다 — 띠가 있는 2초는 쉼
                GUI.color = new Color(0.05f, 0.06f, 0.09f, 0.85f * Mathf.Min(1, (float)R.chainT * 3)); GUI.DrawTexture(cg, white);
                Frame(cg, new Color(1f, 0.76f, 0.35f, (0.25f + 0.5f * Mathf.Clamp01(chainPopT)) * Mathf.Min(1, (float)R.chainT * 3)), 1);
                GUI.color = new Color(1, 1, 1, Mathf.Min(1, (float)R.chainT * 3));
                Lbl(new Rect(cg.x + 8, cg.y + 4, 60, 18), Loc.T("<size=11><color=#8a93a3>연쇄</color></size>"), label);
                int popSz = Mathf.RoundToInt(6 * Mathf.Clamp01(chainPopT / 0.6f));   // 11-01 시안 2 — 숫자는 고비를 넘을 때만 튄다 (매번 튀면 눈이 피곤)
                Lbl(new Rect(cg.x + 8, cg.y - 3 - popSz / 2, cg.width - 16, 32 + popSz), "<size=" + (17 + tier + popSz) + "><b><color=#ffdf95>" + R.chain + "</color></b></size>", cost);
                {   // 다음 고비까지 남은 양
                    int cLo = R.chain >= 200 ? 200 : R.chain >= 80 ? 80 : R.chain >= 30 ? 30 : 10, cHi = R.chain >= 80 ? 200 : R.chain >= 30 ? 80 : 30;
                    float cK = cHi > cLo ? Mathf.Clamp01((R.chain - cLo) / (float)(cHi - cLo)) : 1, ca = Mathf.Min(1, (float)R.chainT * 3);
                    GUI.color = new Color(0.14f, 0.19f, 0.24f, ca); GUI.DrawTexture(new Rect(cg.x + 8, cg.y + 28, cg.width - 16, 3), white);
                    GUI.color = new Color(1f, tier >= 2 ? 0.7f : 0.87f, tier >= 2 ? 0.42f : 0.58f, ca); GUI.DrawTexture(new Rect(cg.x + 8, cg.y + 28, (cg.width - 16) * cK, 3), white);
                    GUI.color = new Color(1, 1, 1, ca);
                    if (cHi > cLo) Lbl(new Rect(cg.x + 8, cg.y + 31, 70, 18), "<size=10><color=#8a93a3>" + Loc.T("다음 ") + cHi + "</color></size>", label);
                }
                Lbl(new Rect(cg.x + 8, cg.y + 31, cg.width - 16, 18), Loc.T("<size=10><color=#8a93a3>최고 ") + Mathf.Max(R.chainBest, sim.M.bestChain) + "</color></size>", cost);
                GUI.color = Color.white;
                chainDone:;
            }
            else { chainHund = 0; chainTierSeen = 0; }
            if (game.kessText != null) { Big(game.kessText + " ×" + R.chain, game.kessT, game.kessText == Loc.T("케슬러!") ? 48 : 56, new Color(1f, 0.6f, 0.3f), true); game.kessText = null; }   // 케슬러 단계도 같은 통로 (정돈 6)
            if (cBigT > 0 && !R.over)
            {   // 🔠 가운데 큰 글자 — 한 번에 하나 (09-26 정돈 규칙 ①)
                cBigT -= UiDt;
                float bigY = evWarnT > 0 ? 92 : 66; chainSt.fontSize = cBigSize; chainSt.normal.textColor = new Color(0.05f, 0.03f, 0.02f, 0.85f * Mathf.Min(1, cBigT * 2.5f)); Lbl(new Rect(vw / 2 - 359, bigY + 1, 720, 72), cBigTxt, chainSt);   // 11-01 번쩍일 때 밝은 배경에 묻혔다 — 어두운 그림자 한 겹
                chainSt.normal.textColor = new Color(cBigC.r, cBigC.g, cBigC.b, Mathf.Min(1, cBigT * 2.5f));
                Lbl(new Rect(vw / 2 - 360, bigY, 720, 72), cBigTxt, chainSt);   // 11-01 사건 띠가 뜨면 띠 아래로 — 띠 밑에 깔려 안 읽혔다 ·   // 10-19 잘림 검사: 「케슬러 연쇄 ×200」이 600×56 을 넘었다
            }
            EventFx();   // 📍 10-10 사건 띠 · 표적
            TowBeam();   // 🧲 10-17 견인 빔이 보이게
            if (bannerT > 0 && banner != null && !sim.R.over)
            {
                var c = bannerKind == -1 ? SweepGame.Amber2 : new Color(1f, 0.55f, 0.48f, Mathf.Sin(Time.time * 12) > -0.3f ? 1 : 0.55f);
                pop.fontSize = 17; pop.normal.textColor = c;
                float bw = pop.CalcSize(new GUIContent(banner)).x;              // 🌐 영어 안내는 길다 — 넘치면 글자를 줄여 한 줄에
                if (bw > 760) pop.fontSize = Mathf.Max(12, (int)(17 * 760 / bw));
                Lbl(new Rect(vw / 2 - 390, 196, 780, 26), banner, pop);
                pop.fontSize = 17;
                if (bannerKind == 0) Lbl(new Rect(8, RefH / 2 - 14, 30, 28), "◀", pop);
                if (bannerKind == 1) Lbl(new Rect(vw - 36, 110, 30, 28), "▶", pop);
            }
        }

        /// <summary>출동 중에도 「창으로 내다본다」 — 가장자리에 옅은 선체와 창틀 모서리 (사장님 09-23)</summary>
        // 🔴 화성 모래 폭풍 — 22초마다 5초쯤 붉은 먼지가 화면을 덮는다 (화면만, 규칙은 그대로)
        void Storm()
        {
            var o = SweepSim.Orbits[sim.S.orbit];
            if (!o.storm || sim.R.clean) return;
            float ph = (float)(sim.R.t % 22.0);
            float a = ph < 14 ? 0 : ph < 15.5f ? (ph - 14) / 1.5f : ph < 19.5f ? 1 : ph < 21 ? 1 - (ph - 19.5f) / 1.5f : 0;
            if (a <= 0) return;
            // 옅은 붉은 먼지 + 가장자리 짙게 + 빠르게 스치는 모래 줄기 (도트 줄) — 전체 덮기(0.42)는 너무 탁했다
            int sk = sim.S.orbit == 7 ? 1 : sim.S.orbit == 10 ? 2 : 0;   // 11-04 해왕성 · 태양권 계면에도 「모래」 · 붉은 먼지였다 — 이름과 색만 행성대로 (효과는 같다)
            Color sA = sk == 1 ? new Color(0.2f, 0.42f, 0.78f) : sk == 2 ? new Color(0.8f, 0.42f, 0.28f) : new Color(0.72f, 0.36f, 0.2f), sB = sk == 1 ? new Color(0.14f, 0.34f, 0.8f) : sk == 2 ? new Color(0.82f, 0.32f, 0.22f) : new Color(0.75f, 0.35f, 0.15f);
            GUI.color = new Color(sA.r, sA.g, sA.b, 0.14f * a); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white);
            GUI.color = new Color(sB.r, sB.g, sB.b, 0.55f * a); GUI.DrawTexture(new Rect(0, 0, vw, RefH), texVignette);
            for (int i = 0; i < 70; i++)
            {
                float sp = 500 + (i * 53 % 7) * 90, y = (i * 97 % 540) + 30, x = Mathf.Repeat(Time.time * sp + i * 211, vw + 300) - 150, len = 30 + (i * 31 % 5) * 22;
                GUI.color = sk == 1 ? new Color(0.62f, 0.86f - (i % 3) * 0.06f, 1f, (0.25f + (i % 4) * 0.1f) * a) : new Color(1f, 0.72f - (i % 3) * 0.08f, 0.45f, (0.25f + (i % 4) * 0.1f) * a); GUI.DrawTexture(new Rect(x, y, len, i % 5 == 0 ? 3 : 2), white);
            }
            GUI.color = Color.white;
            if (ph > 14 && ph < 19.5f && evWarnT <= 0) Lbl(new Rect(0, 40, vw, 26), sk == 1 ? Loc.T("<size=18><color=#9fd4ff><b>초속 폭풍</b></color></size>  <size=13><color=#cfe8ff>값 ×1.5 · 잔해가 몰려옴</color></size>") : sk == 2 ? Loc.T("<size=18><color=#ffb080><b>태양풍</b></color></size>  <size=13><color=#ffd0b0>값 ×1.5 · 잔해가 몰려옴</color></size>") : Loc.T("<size=18><color=#ffb080><b>모래 폭풍</b></color></size>  <size=13><color=#ffd0b0>값 ×1.5 · 잔해가 몰려옴</color></size>"), center);
        }

        // 🚀 출발 1.3초 — 조종실 선체가 커지며 밖으로 날아가고, 별 줄기가 쏟아지고, 행성 이름이 뜬다 (사장님 「출발 후가 2% 빠진 느낌」)
        void Launch()
        {
            float k = 1 - Mathf.Clamp01(launchT / LaunchLen);                 // 0 → 1
            var ctr = new Vector2(vw / 2, 300);
            // 별 줄기 — 가운데서 바깥으로
            for (int i = 0; i < 56; i++)
            {
                float ang = i * 2.39996f, spd = 0.55f + (i * 37 % 11) * 0.06f;
                var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float r0 = 30 + k * spd * 760, r1 = r0 + 20 + k * 220 * spd;
                Line(ctr + dir * r0, ctr + dir * r1, new Color(0.85f, 0.9f, 1f, 0.75f * (1 - k)), 1.6f + (i % 3) * 0.6f);
            }
            // 조종실 선체가 커지며 날아간다 (처음 0.55초)
            if (hullTex != null && k < 0.55f)
            {
                float a = 1 - k / 0.55f, sc = 1 + k * 3.2f;
                var m = GUI.matrix;
                { var pv = new Vector3(ox + 480, 190, 0); GUI.matrix = m * Matrix4x4.TRS(pv, Quaternion.identity, new Vector3(sc, sc, 1)) * Matrix4x4.TRS(-pv, Quaternion.identity, Vector3.one); }   // 10-12 ScaleAroundPivot 은 화면 배율이 걸리면 중심이 어긋난다
                GUI.color = new Color(1, 1, 1, a); GUI.DrawTexture(new Rect(ox, 0, 960, 600), hullTex); GUI.color = Color.white;
                GUI.matrix = m;
            }
            // 도착 제목
            float ta = Mathf.Clamp01((k - 0.25f) / 0.2f) * Mathf.Clamp01((1 - k) / 0.2f + 0.35f);
            if (ta > 0)
            {
                var o = SweepSim.Orbits[sim.S.orbit];
                float dy = (1 - Mathf.Clamp01((k - 0.25f) / 0.25f)) * 14;
                title.fontSize = 38;
                for (int i = 0; i < 16; i++)
                {   // 제목 뒤 옅은 띠 — 가운데 진하고 양끝 옅게 (궤도 잔해 위에서 글자가 묻혔다)
                    float kk = Mathf.Abs(i - 7.5f) / 7.5f;
                    GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.55f * ta * (1 - kk * kk));
                    GUI.DrawTexture(new Rect(vw / 2 - 360 + i * 45, 146 + dy, 46, 86), white);
                }
                GUI.color = new Color(1, 1, 1, ta);
                Lbl(new Rect(0, 150 + dy, vw, 50), "<color=#ffdf95>" + (sim.R.clean ? Loc.T("청산 출동") : o.name + Loc.T(" 궤도")) + "</color>", title);
                var c = sim.CurContract;
                title.fontSize = 16;
                Lbl(new Rect(0, 200 + dy, vw, 26), Loc.T("출동 ") + sim.S.runs + Loc.T(" · 연료 ") + Mathf.RoundToInt((float)sim.R.max) + Loc.T("초") + (c != null && !sim.R.clean ? Loc.T(" · 의뢰: ") + c.Value.text : ""), title);
                GUI.color = Color.white; title.fontSize = 18;
            }
        }

        void WindowEdge()
        {
            GUI.color = new Color(0.03f, 0.05f, 0.08f, 0.32f);
            GUI.DrawTexture(new Rect(0, 0, vw, RefH), texVignette);
            GUI.color = new Color(0.16f, 0.23f, 0.32f, 0.5f);
            float t2 = 3, L = 44;
            GUI.DrawTexture(new Rect(0, 0, vw, t2), white); GUI.DrawTexture(new Rect(0, RefH - t2, vw, t2), white);
            GUI.DrawTexture(new Rect(0, 0, t2, RefH), white); GUI.DrawTexture(new Rect(vw - t2, 0, t2, RefH), white);
            GUI.color = new Color(0.25f, 0.34f, 0.46f, 0.8f);
            foreach (var c in new[] { new Vector2(0, 0), new Vector2(vw - L, 0), new Vector2(0, RefH - 6), new Vector2(vw - L, RefH - 6) })
            { GUI.DrawTexture(new Rect(c.x, c.y, L, 6), white); }
            foreach (var c in new[] { new Vector2(0, 0), new Vector2(vw - 6, 0), new Vector2(0, RefH - L), new Vector2(vw - 6, RefH - L) })
            { GUI.DrawTexture(new Rect(c.x, c.y, 6, L), white); }
            GUI.color = Color.white;
        }

        // 📣 알림줄 — 왼쪽 위 의뢰 카드 아래, 한 줄씩 (정돈 2)
        Rect noteBox;
        void Notices()
        {
            float y = AnchorOn ? (evWarnT > 0 ? 182 : 164) : 102;              // 속보 앵커가 떠 있으면 그 아래 · 10-22 예고 띠로 앵커가 118 로 내려가면 첫 알림이 앵커 밑에 깔렸다
            if (evWarnT > 0) y = Mathf.Max(y, 118);                            // 10-20 뺄 것 2 — 예고 띠 밑에 깔려 흐리게 비쳤다
            noteBox = new Rect(12, y, 0, game.notices.Count * 25);
            foreach (var q in game.notices)
            {
                noteBox.width = Mathf.Max(noteBox.width, label.CalcSize(new GUIContent("<size=13><b>" + q.text + (q.n > 1 ? "  ×" + q.n : "") + "</b></size>")).x + 22);
                float a = Mathf.Clamp01(q.t / 0.12f) * Mathf.Clamp01((2.8f - q.t) / 0.5f), sx = (1 - Mathf.Clamp01(q.t / 0.15f)) * -30;
                string t = q.text + (q.n > 1 ? "  ×" + q.n : "");
                float w = label.CalcSize(new GUIContent("<size=13><b>" + t + "</b></size>")).x + 22;
                var r = new Rect(12 + sx, y, w, 22);
                GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.95f * a); GUI.DrawTexture(r, white);
                GUI.color = new Color(q.c.r, q.c.g, q.c.b, a); GUI.DrawTexture(new Rect(r.x, r.y, 3, r.height), white);
                GUI.color = new Color(1, 1, 1, a); Lbl(new Rect(r.x + 10, r.y + 1, w, 20), "<size=13><b><color=#" + ColorUtility.ToHtmlStringRGB(q.c) + ">" + t + "</color></b></size>", label);
                y += 25;
            }
            GUI.color = Color.white;
        }

        void Pops()
        {
            foreach (var p in game.pops)
            {
                Vector3 sp = game.WorldToScreen(game.PxToWorld(p.px.x, p.px.y));
                var c = p.c; c.a = 1 - p.age * p.age;
                float py = (Screen.height - sp.y) / scale - oy; if (evWarnT > 0 && py > 30 && py < 104) c.a *= 0.12f;   // 10-21 사건 띠보다 늦게 그려 띠 설명 글 위에 숫자가 얹혔다 (4:3 연료 보급선)
                pop.normal.textColor = c; pop.fontSize = Mathf.RoundToInt(p.size);
                float ph = Mathf.Max(28, p.size * 1.45f), pw = Mathf.Max(240, pop.CalcSize(new GUIContent(p.text)).x + 8); Lbl(new Rect(sp.x / scale - pw / 2, (Screen.height - sp.y) / scale - oy - ph / 2, pw, ph), p.text, pop);   // 큰 숫자는 칸을 글자만큼 · 10-21 긴 글(연쇄 보너스)은 폭도 글자만큼
            }
        }

        // ───────────────────────────────── 출동 중 위 띠

        /// <summary>🛡 관문 둘레 푸른 막 — 관문 그림의 일부라 배 · 띠 · 글자보다 아래</summary>
        void GateShieldFx()
        {
            var gj = sim.GateJunk;
            if (gj == null || sim.Practice || sim.GateReady) return;
            float sp = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f);
            if (texHex == null) texHex = MakeHex(128);   // 🛡 10-17 시안 A — 동그라미 대신 육각 막 · 벌집 무늬가 맥박
            var gp = new Vector2((float)gj.x, (float)gj.y); float pk = Mathf.Abs(SimGui(gp + new Vector2(100, 0)).x - SimGui(gp).x) / 100; if (!(pk > 0.01f)) return;
            actTint = new Color(0.45f, 0.82f, 1f, 0.55f + 0.3f * sp); actOrder = 10 + Mathf.Clamp((int)(gj.y / 6), 0, 99) + 1;
            ActSprite(texHex, gp, 194 / pk, false, 1);
            actTint = Color.white; actOrder = 9;
        }
        readonly List<string> fuelTags = new List<string>();   // 11-09 연료 막대 아래 표 · 재사용
        void RunHud()
        {
            var S = sim.S; var R = sim.R;
            float x = 14;
            void Item(string k, string v, GUIStyle st = null)
            {
                float kw = k == null ? 18 : dim.CalcSize(new GUIContent(k)).x; if (k == null) OrbIco(x, 12); else Lbl(new Rect(x, 14, Mathf.Max(80, kw + 4), 20), k, dim);   // k == null → 🪙 오르브 아이콘
                var s = st ?? big; float w = s.CalcSize(new GUIContent(v)).x;
                Lbl(new Rect(x + kw + 6, s == big ? 7 : 14, w + 4, 32), v, s); x += kw + w + 24;   // 10-21 작은 글자 값(무한 궤도 60층)은 이름표 높이에 · 위로 떠 보였다
            }
            GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.55f); GUI.DrawTexture(new Rect(0, 0, vw, 40), white); GUI.color = Color.white;   // 위 줄 뒤 옅은 띠 (09-26 정돈 5)
            big.fontSize = 22;                                                         // 도트 글꼴은 11의 배수에서만 또렷하다 — 크기 대신 색으로 번쩍 (정돈 5)
            big.normal.textColor = Color.Lerp(Color.white, new Color(1f, 0.87f, 0.58f), Mathf.Clamp01(game.creditPulse * 2));
            float x0 = x;
            Item(null, KNum.Fmt(shown));
            big.normal.textColor = Color.white; big.fontSize = 20;
            CreditScreen = new Vector2((x0 + 50) * scale, Screen.height - (22 + oy) * scale);
            if (R.clean)
            {
                Item(Loc.T("궤도 청소율"), Mathf.Min(100, Mathf.FloorToInt(100f * Mathf.Max((float)R.cleanKills / R.cleanGoal, 1f - (float)(R.fuel / System.Math.Max(1e-6, R.max))))) + "%", big);   // 10-20 8000개 기준이라 판 내내 0% → 끝에 100% (연료가 다하면 늘 성공) — 쓴 연료만큼도 차오르게
            }
            else if (sim.M.endless)
                Item(Loc.T("무한 궤도"), "<color=#d8ccff>" + sim.M.depth + Loc.T("층</color>  <color=#8a93a3>최고 ") + sim.M.bestDepth + Loc.T("층</color>"), label);   // 빚은 끝났다 — 청구서 대신 층
            // 10-20 사장님 「추천안대로」 뺄 것 1 — 출동 중엔 청구서를 안 보인다 (조종실 · 정비고에 있음)
            // 🛰 관문 체력 — 위 가운데 (09-26)
            {
                var gj = sim.GateJunk;
                if (gj != null && !sim.Practice)
                {
                    Vector3 gsp = game.WorldToScreen(game.PxToWorld(gj.x, gj.y));    // 🛰 관문 바로 위에 따라다닌다 (09-26 — 위 가운데 막대가 화면을 가렸다)
                    float gH = sim.GateReady ? 30 : 42, gY0 = (Screen.height - gsp.y) / scale - oy, gMinY = evWarnT > 0 ? 116 : 60, gTop = gY0 - 90 - gH;   // 10-25 잔해가 1.3배로 커져 이름표가 관문 그림(육각 막 반지름 84) 위쪽을 가렸다 — 그림 바깥 위로
                    if (gTop < gMinY) gTop = gY0 + 90;                                  // 관문이 화면 위쪽이면 그림 아래로
                    var gr = new Rect(Mathf.Clamp(gsp.x / scale - 110, 8, vw - 228), Mathf.Clamp(gTop, gMinY, RefH - 120), 220, gH);   // 10-10 방어막이면 두 줄 — 30 이면 아랫줄이 잘렸다 · 사건 예고 띠가 떠 있으면 띠 아래로 (띠 제목을 덮었다)
                    if (chipArea.width > 0 && gr.yMax > chipArea.yMin - 4 && gr.y < chipArea.yMax + 4 && gr.xMax > chipArea.xMin - 6) gr.x = Mathf.Max(8, chipArea.xMin - 6 - gr.width);   // 10-10 오른쪽 위 관문 이름표가 주식 칩을 덮었다 — 칩 왼쪽으로
                    if (stockOpen && gr.xMax > StockRect.x - 6 && gr.y < StockRect.yMax) gr.x = Mathf.Max(8, StockRect.x - 6 - gr.width);   // 10-26 4:3 에서 S 시세 창 밑에 반쯤 깔렸다 — 창 왼쪽으로
                    if (AnchorOn && gr.x < 398 && gr.yMax > 94 && gr.y < 164) gr.x = 398;   // 🥞 11-04 속보 앵커(왼쪽 위 12~392)가 이름표를 덮었다 — 오른쪽으로 피한다
                    if (game.notices.Count > 0 && gr.x < noteBox.xMax + 6 && gr.yMax > noteBox.y && gr.y < noteBox.yMax)   // 🥞 11-04 알림 끝을 이름표가 덮었다 · 옆자리가 없으면 알림 아래로
                    {
                        float nRight = noteBox.xMax + 6 + gr.width;
                        if (nRight > vw - 8 || stockOpen && nRight > StockRect.x - 6 || chipArea.width > 0 && nRight > chipArea.xMin - 6 && gr.y < chipArea.yMax + 4) gr.y = noteBox.yMax + 4;
                        else gr.x = noteBox.xMax + 6;
                    }
                    GUI.color = new Color(0.05f, 0.04f, 0.04f, 0.92f); GUI.DrawTexture(gr, white); Frame(gr, new Color(1f, 0.6f, 0.4f, 0.8f), 1);
                    if (!sim.GateReady)
                    {   // 🛡 방어막 — 관문 둘레에 푸른 막 · 막대 대신 자물쇠 (09-27)
                        GUI.color = Color.white;
                        string g1 = Fit("<color=#ffb36b>🛰 " + sim.GateName + Loc.T("</color> <color=#9fdcff>· 방어막</color>"), 11, gr.width - 16, label, 8), g2 = Fit(Loc.T("<size=10><color=#9fdcff>청구서 ").Replace("<size=10>", "") + sim.GateBill + Loc.T("장 납부 시 해제</color></size>").Replace("</size>", ""), 10, gr.width - 16, label, 8);
                        Lbl(new Rect(gr.x + 8, gr.y + 2, gr.width - 16, 20), g1, label); ProbeIn(gr, new Rect(gr.x + 8, gr.y + 2, gr.width - 16, 20), g1, label);
                        Lbl(new Rect(gr.x + 8, gr.y + 20, gr.width - 16, 20), g2, label); ProbeIn(gr, new Rect(gr.x + 8, gr.y + 20, gr.width - 16, 20), g2, label);
                        goto gateDone;
                    }
                    float gk = Mathf.Clamp01((float)gj.hp / Mathf.Max(1, gj.max));
                    GUI.color = new Color(0.2f, 0.12f, 0.1f); GUI.DrawTexture(new Rect(gr.x + 6, gr.yMax - 9, gr.width - 12, 5), white);
                    GUI.color = new Color(1f, 0.55f, 0.35f); GUI.DrawTexture(new Rect(gr.x + 6, gr.yMax - 9, (gr.width - 12) * gk, 5), white); GUI.color = Color.white;
                    string g3 = Fit("<color=#ffb36b>🛰 " + sim.GateName + "</color> <color=#8a93a3>→ " + sim.NextName + "</color>", 11, gr.width - 50, label, 8);   // 10-10 영어 관문 이름이 길어 「%」를 덮었다
                    Lbl(new Rect(gr.x + 8, gr.y + 1, gr.width - 16, 18), g3, label); ProbeIn(new Rect(gr.x, gr.y, gr.width - 34, gr.height), new Rect(gr.x + 8, gr.y + 1, gr.width - 16, 18), g3, label);   // 오른쪽 34 는 「100%」 자리
                    Lbl(new Rect(gr.x + 8, gr.y + 1, gr.width - 16, 18), "<size=11>" + Mathf.CeilToInt(gk * 100) + "%</size>", cost);
                    gateDone:;
                }
            }
            // 💰 이번 판 계산대 — 계기판 위, 포구 오른쪽. 금화가 여기로 날아와 한 숫자로 (시안 DbsvFEEy1K5ddbZsM61B2y)
            {
                var tr = new Rect(vw - 182, RefH - 50, 170, 38);   // 11-07 사장님 「이번 판 얼마 번지는 오른쪽 끝으로」 (전: vw - 312)                      // 🟩 계기판 속 액정 (09-24 10 · 28번)
                TallyScreen = new Vector2(tr.center.x * scale, Screen.height - (tr.center.y + oy) * scale);
                float pu = game.tallyPulse;
                Lcd(tr, pu);
                Lbl(new Rect(tr.x + 8, tr.y, tr.width, 18), Loc.T("<size=10><color=#5fa37d>이번 판</color></size>"), label);
                Lbl(new Rect(tr.x, tr.y + 12, tr.width - 8, 28), "<size=" + (15 + Mathf.RoundToInt(pu * 3)) + "><b><color=#ffc35a>" + (game.RunTallyNow > 0 ? "+" + KNum.Fmt(game.RunTallyNow) : "—") + "</color></b></size>", cost);
            }
            Lbl(new Rect(x, 14, 40, 20), Loc.T("연료"), dim);
            GUI.DrawTexture(new Rect(x + 34, 19, 160, 9), texBar);
            float fk = Mathf.Clamp01((float)(R.fuel / R.max));
            bool saving = sim.Part("fueleco") > 0 && R.t - R.lastShot > 0.5 && R.fuel > 0;   // 🌿 절약 엔진 — 쉬는 동안 초록
            if (saving) { GUI.color = new Color(0.45f, 0.95f, 0.55f); GUI.DrawTexture(new Rect(x + 34, 19, 160 * fk, 9), white); GUI.color = Color.white; }
            else GUI.DrawTexture(new Rect(x + 34, 19, 160 * fk, 9), R.fuel < 6 ? texRed : texAmber);
            {   // 🆕 10-20 연료 막대 아래 — 폭주 엔진 단계 · 이번 판 주사위
                var tags = fuelTags; tags.Clear();
                if (sim.Part("rampage") > 0) tags.Add("<color=" + (sim.RampK < 1 ? "#ff9b8f" : "#ffb36b") + ">" + Loc.T("폭주") + " ×" + sim.RampK.ToString("0.0") + "</color>");
                if (R.diceUp >= 0) { string[] nm = { Loc.T("화력"), Loc.T("값"), Loc.T("연료") }; tags.Add("<color=#ffdf95>" + Loc.T("주사위") + " " + nm[R.diceUp] + " ×2</color> <color=#ff9b8f>" + nm[R.diceDown] + " ×0.7</color>"); }
                if (saving) tags.Add("<color=#9ff0bf>" + Loc.T("연료 절약 중") + "</color>");
                if (tags.Count > 0) Lbl(new Rect(x + 34, 28, 360, 16), "<size=10>" + string.Join("  ", tags) + "</size>", dim);
            }
            x += 210;
            if (false && R.maxShots > 0 && sim.HoleChance > 0)                     // 위 줄 덜기 — 블랙홀 %는 칸 툴팁으로 (09-24 9번)
            {
                Lbl(new Rect(x, 14, 200, 20), Loc.T("블랙홀 <color=#b69cff>자동 ") + (sim.HoleChance * 100).ToString("0.#") + "%</color>" + (R.holding ? Loc.T("  <color=#b69cff>● 열림</color>") : ""), dim);
            }
            { float pr = vw - 16 - SettingsW; Lbl(new Rect(pr - 196, 14, 196, 20), "<color=#8a93a3>" + SweepSim.Orbits[S.orbit].name + "</color>", cost); ProbeIn(new Rect(pr - 196, 0, 196, 40), new Rect(pr - 196, 14, 196, 20), SweepSim.Orbits[S.orbit].name, cost); }   // 10-10 영어 「Settings」 단추가 넓어 「Earth」가 가려졌다   // 회사 이름은 조종실에만 — 행성 이름만 작게
            if (R.holding)
            {
                float k = Mathf.Clamp01((float)R.packed.Count / Mathf.Max(1, sim.Cap));
                GUI.DrawTexture(new Rect(vw - 200, 90, 186, 8), texBar);
                GUI.color = k > 0.8f ? SweepGame.Red : SweepGame.Violet; GUI.DrawTexture(new Rect(vw - 200, 90, 186 * k, 8), white); GUI.color = Color.white;
                Lbl(new Rect(vw - 330, 100, 316, 18), Loc.T("압축 ") + R.packed.Count + Loc.T(" / 붕괴 ") + sim.Cap, cost);
            }
            AutoSwitch();
            stockOpen = false; overStock = false;                              // 📈 11-07 사장님 「출발에서는 증권을 볼 수 없게」 — 주식 단추 · 창 뺌
            var c = sim.CurContract;
            if (c != null && !R.clean)
            {   // 📋 의뢰 카드 — 왼쪽 위 돈 아래, 막대 · 성공하면 초록 번쩍 (09-24 사장님 8번 「있는 줄도 몰랐다」)
                int pr = sim.ContractProgress(R); bool ok = pr >= c.Value.target;
                if (R != cardRun) { cardRun = R; cardOk = false; }
                if (ok && !cardOk) { cardOk = true; cardFlash = 1.6f; OrbitSfx.Play("buy", 0.9f); OrbitSfx.Play("coin", 0.6f); }
                cardFlash = Mathf.Max(0, cardFlash - UiDt);
                float big2 = Mathf.Clamp01(1 - ((float)R.t - 3f) / 0.6f);                     // 출발 3초는 크게
                var cr = new Rect(12, 44, 262 + 60 * big2, 44 + 6 * big2);
                GUI.color = ok ? new Color(0.06f, 0.16f, 0.1f, 0.92f) : new Color(0.05f, 0.06f, 0.09f, 0.88f); GUI.DrawTexture(cr, white);
                Frame(cr, ok ? new Color(0.44f, 0.81f, 0.59f, 0.6f + 0.4f * cardFlash) : new Color(0.95f, 0.76f, 0.31f, 0.35f + 0.5f * big2), 1 + cardFlash * 2);
                GUI.color = Color.white;
                int pct = 25 + 10 * sim.Lv("e_quest");
                Lbl(new Rect(cr.x + 8, cr.y + 3, cr.width - 16, 18), "<size=" + (12 + Mathf.RoundToInt(3 * big2)) + Loc.T("><color=#ffdf95><b>의뢰</b></color>  ") + c.Value.text + "</size>", label);
                Lbl(new Rect(cr.x + 8, cr.y + 3, cr.width - 16, 18), "<size=11>" + (ok ? Loc.T("<color=#6fcf97><b>성공! 판 수입 +") + pct + "%</b></color>" : Loc.T("<color=#8a93a3>성공하면 +") + pct + "%</color>") + "</size>", cost);
                var pb = new Rect(cr.x + 62, cr.yMax - 14, cr.width - 70, 6);
                GUI.DrawTexture(pb, texBar); GUI.color = ok ? new Color(0.44f, 0.81f, 0.59f) : SweepGame.Amber;
                GUI.DrawTexture(new Rect(pb.x, pb.y, pb.width * Mathf.Clamp01((float)pr / Mathf.Max(1, c.Value.target)), pb.height), white); GUI.color = Color.white;
                Lbl(new Rect(cr.x + 8, pb.y - 11, 52, 20), "<size=10><color=#c8d0dc>" + Mathf.Min(pr, c.Value.target) + " / " + c.Value.target + "</color></size>", label);
            }
            // 첫 5분 — 새 장난감마다 한 줄씩만 (§10)
            string hint = null;
            if (R.clean) hint = null; else
            if (CoachBox()) hint = null; else
            if (!sim.M.flags.Contains("hint_claw") && R.t < 12) hint = manualFire ? Loc.T("마우스 왼쪽 단추를 누르고 있으면 청소선이 발사 · 잔해 위를 조준") : Loc.T("궤도 위에 커서를 대면 청소선이 빔 발사 · 처음엔 한 점씩");
            else if (sim.BombsOn && !sim.M.flags.Contains("hint_bomb") && R.t < 14) hint = Loc.T("블랙홀 해금 · 공격 시 가끔 자동으로 열려 잔해 흡수");
            else if (sim.DronesOn && !sim.M.flags.Contains("hint_drone") && R.t < 8) hint = Loc.T("드론 자동 수집 · 한 번에 부서지는 잔해만");
            else if (sim.S.orbit > 0 && !sim.M.flags.Contains("hint_p" + sim.S.orbit) && R.t < 8) hint = PlanetHint[sim.S.orbit];   // 새 행성 첫 판
            if (hint != null)
            {   // 궤도 · 포대 위에서도 읽히게 — 글자 폭만큼 어두운 띠 (09-26 밤 둘러보기)
                float hw = center.CalcSize(new GUIContent(hint)).x + 28;
                bool hintLeft = hw <= vw / 2 - 70; float hx = hintLeft ? vw / 2 - 56 - hw : vw / 2 - hw / 2, hy = hintLeft ? RefH - 72 : RefH - 150;   // 🥞 11-04 포탑을 덮었다 — 왼쪽으로 비키고 · 길면 포탑 위로
                GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.82f); GUI.DrawTexture(new Rect(hx, hy, hw, 24), white); GUI.color = Color.white;
                Lbl(new Rect(hx, hy + 2, hw, 20), hint, center);
            }
            if (game.timeScale > 1) Lbl(new Rect(vw - 120, RefH - 46, 106, 18), Loc.T("시험 속도 ×3"), cost);
        }

        // 🎯 AUTO — 판 화면 오른쪽 아래 단추 · 키보드 A. 켜지면 화면 가운데에 「AUTO...」 (사장님 09-23)
        public bool overAuto; float autoPopT = -1;
        public void AutoPop() { autoPopT = Time.unscaledTime; OrbitSfx.Play(game.autoMode ? "supply" : "tick", 0.7f); }
        void AutoSwitch()
        {
            bool on = game.autoMode;
            // 가운데 — 은은하게, 점이 늘었다 줄었다
            if (false && on && !sim.R.over)                                  // 가운데 「AUTO...」 뺌 — 시험 단추만 (09-24 17번)
            {
                int dots = (int)(Time.unscaledTime * 2.2f) % 4;
                float a = 0.22f + 0.1f * Mathf.Sin(Time.unscaledTime * 3f);
                GUI.color = new Color(1f, 0.87f, 0.58f, a);
                Lbl(new Rect(vw / 2 - 150, 250, 300, 60), "<size=44><b>AUTO" + new string('.', dots) + "</b></size>", center);
                GUI.color = Color.white;
            }
            // 🤖 11-07 사장님 「Auto 모드 스킬 · V 키」 — 칸이 있으면 오른쪽 아래에 AUTO 칩 (누르거나 V) · 켜고 끌 때 가운데 큰 글자
            if (!game.AutoOwned || sim.R == null || sim.R.over) { overAuto = false; return; }
            var r = new Rect(vw - 120, RefH - 80, 108, 24);   // 11-07 이번 판 액정이 오른쪽 끝으로 와 그 위에 붙임
            overAuto = r.Contains(Event.current.mousePosition);
            float bl = reduceMotion ? 1 : 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 5f);
            GUI.color = on ? new Color(0.36f, 0.26f, 0.06f, 0.92f) : new Color(0.06f, 0.07f, 0.1f, 0.8f); GUI.DrawTexture(r, white);
            Frame(r, on ? new Color(1f, 0.81f, 0.43f, 0.5f + 0.5f * bl) : new Color(0.3f, 0.34f, 0.42f, 0.8f), on ? 2 : 1); GUI.color = Color.white;
            Lbl(r, "<size=13><b>" + (on ? "<color=#ffdf95>AUTO " + Loc.T("켬") : "<color=#8a93a3>AUTO " + Loc.T("끔")) + "</color></b></size>  <size=10><color=#6f7887>V</color></size>", center);
            if (Bt(r, GUIContent.none, GUIStyle.none)) { game.ToggleAuto(); AutoPop(); }
            if (autoPopT >= 0)
            {   // 켜고 끈 순간 — 가운데 큰 글자 0.9초
                float t = Time.unscaledTime - autoPopT;
                if (t > 0.9f) autoPopT = -1;
                else
                {
                    float k = Mathf.Clamp01(t / 0.15f), a = Mathf.Clamp01((0.9f - t) / 0.3f);
                    float sc = reduceMotion ? 1 : Mathf.Lerp(1.5f, 1f, k);
                    GUI.color = new Color(1, 1, 1, a);
                    Lbl(new Rect(vw / 2 - 200, 200 - 30 * sc, 400, 60 * sc), "<size=" + Mathf.RoundToInt(40 * sc) + "><b>" + (on ? "<color=#ffdf95>AUTO " + Loc.T("켬") : "<color=#8a93a3>AUTO " + Loc.T("끔")) + "</color></b></size>", center);
                    GUI.color = Color.white;
                }
            }
        }

        // 📈 주식 — 판 화면 오른쪽 아래 [주식] (키보드 S), 조종실 [증권]. 켜면 오른쪽에 주식 창 (사장님 「오토 도는 동안 주식창 On/Off」)
        public bool stockOpen, overStock;
        public Rect StockRect => new Rect(vw - 478, 54, 466, 470);
        void Lcd(Rect r, float glow)                                            // 🟩 계기판 액정 — 어두운 초록 · 안쪽 그림자
        {
            GUI.color = new Color(0.02f, 0.03f, 0.03f, 0.95f); GUI.DrawTexture(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), white);
            GUI.color = new Color(0.035f, 0.09f, 0.06f, 0.97f); GUI.DrawTexture(r, white);
            GUI.color = new Color(0.44f, 0.81f, 0.59f, 0.06f); for (float yy = r.y + 2; yy < r.yMax; yy += 3) GUI.DrawTexture(new Rect(r.x, yy, r.width, 1), white);
            Frame(r, Color.Lerp(new Color(0.16f, 0.26f, 0.2f), new Color(1f, 0.76f, 0.35f), glow), 1); GUI.color = Color.white;
        }
        void StockSwitch()
        {
            var r = new Rect(vw - 134, RefH - 50, 92, 38);
            bool on = stockOpen, ov = r.Contains(Event.current.mousePosition);
            Lcd(r, ov ? 0.6f : on ? 0.35f : 0);
            Lbl(new Rect(r.x, r.y, r.width, 24), on ? Loc.T("<size=16><b><color=#9ff0bf>주식</color></b></size>") : Loc.T("<size=16><b><color=#5fa37d>주식</color></b></size>"), center);
            double pl = 0; for (int i = 0; i < sim.Mk.M.st.Count; i++) { var st = sim.Mk.M.st[i]; pl += st.shares * st.price - st.cost; }
            Lbl(new Rect(r.x, r.y + 20, r.width, 18), "<size=10>" + (sim.Mk.TotalValue() > 0 ? (pl >= 0 ? "<color=#ff5c5c>+" : "<color=#5494ff>") + KNum.Fmt(pl) + "</color>" : "<color=#5f6878>S</color>") + "</size>", center);
            if (Bt(r, GUIContent.none, GUIStyle.none)) { stockOpen = !stockOpen; OrbitSfx.Play("tick", 0.6f); }
            overStock = ov || (stockOpen && StockRect.Contains(Event.current.mousePosition));
            if (stockOpen) StockWin(StockRect);
        }

        void StockWin(Rect r)
        {
            var mk = sim.Mk; var MS = mk.M; var S = sim.S;
            GUI.color = new Color(0.03f, 0.04f, 0.06f, 0.94f); GUI.DrawTexture(r, white); GUI.color = Color.white;
            Frame(r, new Color(0.3f, 0.55f, 0.4f), 2);
            double tv = mk.TotalValue(), tc = 0; foreach (var st in MS.st) tc += st.cost;
            RowTick(); stockCashPos = new Vector2(r.xMax - 60, r.y + 18);
            Lbl(new Rect(r.x + 12, r.y + 6, 200, 24), Loc.T("<size=16><b><color=#9ff0bf>궤도 증권</color></b></size>"), label);
            Lbl(new Rect(r.x + 12, r.y + 6, r.width - 24, 24), Loc.T("<size=12><color=#a9b6c9>평가</color> ") + KNum.Fmt(tv) + (tc > 0 ? "  " + (P1(tv / tc - 1) >= 0 ? "<color=#ff5c5c>+" : "<color=#5494ff>") + P1(tv / tc - 1).ToString("0.0") + "%</color>" : "") + "</size>", cost);
            // 종목 여덟 — 이름 · 가격 · 최근 20봉 등락 · 보유 표시
            var vis = new List<int>(); for (int i = 0; i < MS.st.Count; i++) if (sim.StockListed(i)) vis.Add(i);   // 상장된 종목만 (10-02)
            if (!sim.StockListed(MS.sel)) MS.sel = 0;
            float rowH = Mathf.Min(23, 184f / Mathf.Max(1, vis.Count));
            for (int vi = 0; vi < vis.Count; vi++)
            {
                int i = vis[vi]; var st = MS.st[i]; var d = Market.Defs[i];
                var row = new Rect(r.x + 8, r.y + 34 + vi * rowH, r.width - 16, rowH - 1);
                bool sel = MS.sel == i;
                if (sel) { GUI.color = new Color(0.2f, 0.35f, 0.26f, 0.6f); GUI.DrawTexture(row, white); GUI.color = Color.white; }
                RowFx(i, row, false); if (i < stockRowPos.Length) stockRowPos[i] = new Vector2(row.xMax - 50, row.center.y);
                double ch = mk.Change(i, 20);
                string arrow = st.pushLeft > 0 ? (st.push > 0 ? " <color=#ff5c5c>▲</color>" : " <color=#5494ff>▼</color>") : "";
                Lbl(new Rect(row.x + 6, row.y + 1, 170, 20), Fit((st.shares > 0 ? "<color=#ffdf95>● </color>" : "") + d.name + arrow, 13, 160, label, 10), label);   // 10-25 영어 「Sweeper Shipyard ▲」 화살표가 업종 글자에 붙었다
                Lbl(new Rect(row.x + 170, row.y + 1, 80, 20), "<size=10><color=#8a93a3>" + d.sector + "</color></size>", label);
                Lbl(new Rect(row.x, row.y + 1, row.width - 80, 20), "<size=13>" + st.price.ToString("0.0") + "</size>", cost);
                Lbl(new Rect(row.x, row.y + 1, row.width - 6, 20), "<size=13>" + (P1(ch) >= 0 ? "<color=#ff5c5c>+" : "<color=#5494ff>") + P1(ch).ToString("0.0") + "%</color></size>", cost);
                if (Bt(row, GUIContent.none, GUIStyle.none)) { MS.sel = i; OrbitSfx.Play("tick", 0.4f); }
            }
            // 고른 종목 차트
            int si = Mathf.Clamp(MS.sel, 0, MS.st.Count - 1); var ss = MS.st[si];
            var g = new Rect(r.x + 10, r.y + 222, r.width - 70, 120);
            GUI.color = new Color(0.015f, 0.02f, 0.035f); GUI.DrawTexture(g, white); GUI.color = Color.white; Frame(g, new Color(0.15f, 0.2f, 0.27f), 1);
            int n = Mathf.Min(ss.hist.Count, 34); float lo = ss.cl, hi = ss.ch;
            for (int k = ss.hist.Count - n; k < ss.hist.Count; k++) { lo = Mathf.Min(lo, ss.hist[k].l); hi = Mathf.Max(hi, ss.hist[k].h); }
            lo *= 0.98f; hi *= 1.02f; if (hi - lo < 0.01f) hi = lo + 0.01f;
            float Yp(float v) => g.yMax - 6 - (g.height - 12) * (v - lo) / (hi - lo);
            float cw = (g.width - 8) / 35f;
            void Cd(int slot, float o, float h, float l, float c)
            {
                float cx = g.x + 4 + slot * cw + cw / 2;
                GUI.color = c >= o ? UpCol : DnCol;
                GUI.DrawTexture(new Rect(cx - 0.75f, Yp(h), 1.5f, Mathf.Max(1, Yp(l) - Yp(h))), white);
                float yt = Yp(Mathf.Max(o, c)), yb = Yp(Mathf.Min(o, c));
                GUI.DrawTexture(new Rect(cx - cw * 0.35f, yt, cw * 0.7f, Mathf.Max(1.5f, yb - yt)), white);
                GUI.color = Color.white;
            }
            for (int k = 0; k < n; k++) { var c = ss.hist[ss.hist.Count - n + k]; Cd(k, c.o, c.h, c.l, c.c); }
            Cd(n, ss.co, ss.ch, ss.cl, (float)ss.price);
            if (ss.shares > 0 && Yp((float)(ss.cost / ss.shares)) > g.y && Yp((float)(ss.cost / ss.shares)) < g.yMax) { float ay = Yp((float)(ss.cost / ss.shares)); GUI.color = new Color(1f, 0.87f, 0.58f, 0.6f); for (float x = g.x; x < g.xMax; x += 8) GUI.DrawTexture(new Rect(x, ay, 4, 1), white); GUI.color = Color.white; }
            float py = Mathf.Clamp(Yp((float)ss.price), g.y + 2, g.yMax - 2);
            GUI.color = new Color(1f, 0.87f, 0.58f, 0.95f); GUI.DrawTexture(new Rect(g.xMax + 2, py - 8, 50, 16), white); GUI.color = Color.white;
            Lbl(new Rect(g.xMax + 2, py - 8, 50, 16), "<size=10><b><color=#2a1a05>" + ss.price.ToString("0.0") + "</color></b></size>", center);
            Lbl(new Rect(g.x + 4, g.y + 2, g.width - 8, 16), "<size=11><color=#a9b6c9>" + Market.Defs[si].name + " · " + Market.Defs[si].desc + "</color></size>", small);
            // 보유 · 사고팔기
            float y = g.yMax + 6;
            string hold = ss.shares > 0 ? Loc.T("보유 ") + KNum.Fmt(ss.shares * ss.price) + "  " + (P1(ss.shares * ss.price / ss.cost - 1) >= 0 ? "<color=#ff5c5c>+" : "<color=#5494ff>") + P1(ss.shares * ss.price / ss.cost - 1).ToString("0.0") + "%</color>" : Loc.T("<color=#5f6878>보유 없음</color>");
            Lbl(new Rect(r.x + 12, y, r.width - 24, 20), "<size=12>" + hold + "</size>", label);
            { string ct = "<size=11><color=#a9b6c9>" + KNum.Fmt(S.cash) + Loc.T(" · 수수료 ") + (sim.StockFee * 100).ToString("0.#") + "%</color></size>"; float ocw = cost.CalcSize(new GUIContent(ct)).x; Lbl(new Rect(r.x + 12, y, r.width - 24, 20), ct, cost); OrbIco(r.xMax - 12 - ocw - 16, y + 2, 14); }   // 🪙 오른쪽 정렬 — 글자 왼쪽에 아이콘
            y += 22;
            float bw = (r.width - 24 - 12) / 6f;
            string[] bl = { "10%", "25%", "50%", Loc.T("전부") }; float[] bf = { 0.1f, 0.25f, 0.5f, 1f }; bool enW = GUI.enabled;
            if (!sim.R.over) Lbl(new Rect(r.x + 12, y, r.width - 24, 28), Fit(Loc.T("<size=12><color=#a9b6c9>출동 중엔 시세 확인만 · 거래는 조종실 증권에서</color></size>").Replace("<size=12>", "").Replace("</size>", ""), 12, r.width - 24, center, 9), center);   // 10-25 영어가 창 양끝에서 잘렸다   // 🔒 출동 중 사고팔기 금지 (09-24 사장님 「팔기도 막아」)
            else
            {
                bool en0 = GUI.enabled; GUI.enabled = en0 && sim.StockBuyOpen;          // 10-19 매수는 처음부터 (StockBuyOpen 늘 참)
                for (int k = 0; k < 4; k++) if (Bt(new Rect(r.x + 12 + k * (bw + 2), y, bw, 28), Loc.T("<size=12><color=#9ff0bf>매수 ") + bl[k] + "</color></size>", btn)) TradeBuy(si, bf[k], new Vector2(r.x + 12 + k * (bw + 2) + bw / 2, y + 14));
                GUI.enabled = ss.shares > 0 && en0;
                if (Bt(new Rect(r.x + 12 + 4 * (bw + 2) + 6, y, bw, 28), Loc.T("<size=12><color=#ffb3a8>절반 매도</color></size>"), btn)) TradeSell(si, 0.5, new Vector2(r.x + 12 + 4 * (bw + 2) + 6 + bw / 2, y + 14));
                if (Bt(new Rect(r.x + 12 + 5 * (bw + 2) + 6, y, bw, 28), Loc.T("<size=12><color=#ffb3a8>전부 매도</color></size>"), btn)) TradeSell(si, 1, new Vector2(r.x + 12 + 5 * (bw + 2) + 6 + bw / 2, y + 14));
            }
            GUI.enabled = enW && !loanOpen;                                     // 10-31 그대로 true 로 풀어 모달 뒤 단추가 살아났다
            y += 32;
            // 🙏 개미의 기도 · 🍀 행운의 부적 (칸을 사야)
            if (sim.Lv("a_auto") > 0 || sim.Lv("a_ins") > 0) { Lbl(new Rect(r.x + 12, y, r.width - 24, 20), "<size=11>" + LuckLine() + "</size>", label); y += 22; }   // 10-26 GPT 의견 · 미니멀: 출동 중엔 살 수 없는 「잠김」 두 칸은 빼고, 가진 것만 (증권 방엔 그대로)
            // 내부자 정보
            int il = sim.Lv("a_read");
            if (il > 0)
            {
                string tip = InsiderTip();
                Marquee(new Rect(r.x + 12, y, r.width - 24, 20), Loc.T("<color=#e8c77e>내부자</color> ") + tip, 11, label);
                y += 20;
            }
            // 최근 속보
            GUI.color = new Color(1, 1, 1, 0.08f); GUI.DrawTexture(new Rect(r.x + 10, y + 2, r.width - 20, 1), white); GUI.color = Color.white;
            for (int k = 0; k < 3 && k < MS.news.Count; k++)
            {
                if (y + 5 + k * 18 + 16 > r.yMax - 2) break;                       // 10-25 내부자 줄이 있으면 셋째 줄이 창 밖으로 넘쳤다
                var nw = MS.news[MS.news.Count - 1 - k];
                if (k == 0) Marquee(new Rect(r.x + 12, y + 5, r.width - 24, 18), "<color=#ffdf95>" + Loc.TC(nw.head) + "</color>", 11, label);   // 맨 윗줄만 흐른다 — 셋이 다 흐르면 어지럽다
                else Lbl(new Rect(r.x + 12, y + 5 + k * 18, r.width - 24, 18), "<size=11><color=#a9b6c9>" + Clip(Loc.TC(nw.head), 30) + "</color></size>", label);
            }
        }
        static string SecName(NewsDef nn)
        {
            var keys = nn.up ?? nn.down; var names = new List<string>();
            foreach (var k in keys) { bool found = false; foreach (var d in Market.Defs) if (d.id == k) { names.Add(d.name); found = true; break; } if (!found) names.Add(k); }
            return string.Join(", ", names);
        }

        // 🗞 속보 띠 — 새 증권 속보가 뜨면 화면 위 가운데에 5초 (창을 닫아 둬도)
        float lastNewsSeen = -1, newsBanner;
        MarketNews bannerNews;
        /// <summary>📰 내부자 정보 한 줄 — 출동 중 시세 창 · 조종실 궤도일보 모니터가 같이 쓴다 (10-17)</summary>
        string InsiderTip()
        {
            int il = sim.Lv("a_read"); var mk = sim.Mk; if (il <= 0 || mk == null) return null;
            var nn = mk.NextNews;
            return Loc.T("다음 출동 중 속보") + (il >= 2 ? " · " + (nn.up != null ? Loc.T("<color=#ff5c5c>오를</color>") : Loc.T("<color=#5494ff>내릴</color>")) + Loc.T(" 쪽: ") + SecName(nn) : "") + (il >= 3 ? (Loc.En ? " · \"" + nn.head + "\"" : " · 「" + nn.head + "」") : "");
        }
        /// <summary>🛡 11-01 시안 A — 방어막 관문을 겨누면 조준점에 자물쇠 · 「피해 없음」 (푸른 조준점은 SweepGame.DrawTools)</summary>
        void ShieldAimTag()
        {
            if (!game.AimOnShield) return;
            var a = SimGui(game.aimPx);
            Brackets(new Rect(a.x - 22, a.y - 22, 44, 44), new Color(0.62f, 0.86f, 1f), 12, 3);
            const float u = 2; Padlock(new Vector2(a.x - 3.5f * u, a.y - 3.5f * u), u, new Color(0.62f, 0.86f, 1f));
            string t = Loc.T("<size=12><color=#bff4ff>피해 없음</color></size>"); float w = center.CalcSize(new GUIContent(t)).x + 14;
            var r = new Rect(Mathf.Min(a.x + 28, vw - w - 8), a.y - 11, w, 22);
            GUI.color = new Color(0.03f, 0.06f, 0.09f, 0.92f); GUI.DrawTexture(r, white); Frame(r, new Color(0.62f, 0.86f, 1f, 0.9f), 1); GUI.color = Color.white;
            Lbl(r, t, center);
        }
        void NewsBanner()
        {
            if (!sim.StockOpen || sim.Mk == null) return;
            var ns = sim.Mk.M.news;
            if (lastNewsSeen < 0) lastNewsSeen = ns.Count > 0 ? ns[ns.Count - 1].t : sim.Mk.M.clock - 0.01f;   // 켜자마자 옛 속보는 건너뛴다
            if (ns.Count > 0 && ns[ns.Count - 1].t > lastNewsSeen)
            {
                bannerNews = ns[ns.Count - 1]; newsBanner = 5.5f; OrbitSfx.Play("supply", 0.5f); Anchor(Loc.TC(bannerNews.head));
                lastNewsSeen = ns[ns.Count - 1].t;
            }
            if (newsBanner <= 0 || bannerNews == null) return;
            if (sim.R.over && WindowUp) return;   // 11-04 창 뒤에서 시간만 흘러 닫으면 이미 사라져 있었다
            newsBanner -= UiDt;
            if (!sim.R.over || flow == 1 || WindowUp) return;                         // 결산 화면도 앵커가 읽는다 — 띠가 「연료 바닥!」 제목을 덮었다 · 출동 중엔 앵커가 읽는다 — 위 띠가 의뢰 카드를 가렸다 (09-25 점검)
            float a = Mathf.Clamp01(newsBanner / 0.5f) * Mathf.Clamp01((5.5f - newsBanner) / 0.25f);
            var b = new Rect(vw / 2 - 300, 50, 600, 46);
            GUI.color = new Color(0.55f, 0.08f, 0.06f, 0.92f * a); GUI.DrawTexture(new Rect(b.x, b.y, 74, b.height), white);
            GUI.color = new Color(0.04f, 0.04f, 0.06f, 0.92f * a); GUI.DrawTexture(new Rect(b.x + 74, b.y, b.width - 74, b.height), white);
            GUI.color = new Color(1, 1, 1, a);
            Lbl(new Rect(b.x, b.y, 74, b.height), Loc.T("<size=15><b>속보</b></size>"), center);
            Marquee(new Rect(b.x + 84, b.y + 3, b.width - 94, 22), "<b>" + Loc.TC(bannerNews.head) + "</b>", 14, label);
            string moves = "";
            for (int i = 0; i < sim.Mk.M.st.Count; i++) { var st = sim.Mk.M.st[i]; if (st.pushLeft <= 0) continue; moves += Market.Defs[i].name + (st.push > 0 ? " <color=#ff5c5c>▲</color>  " : " <color=#5494ff>▼</color>  "); }
            Lbl(new Rect(b.x + 84, b.y + 23, b.width - 94, 20), "<size=11>" + moves + "</size>", label);
            GUI.color = Color.white;
        }

        public static bool CastReq;
        public bool overSkill;
        void SkillSlot(SweepRun R)
        {
            var r = new Rect(vw / 2 - 34, RefH - 92, 68, 68);
            overSkill = r.Contains(Event.current.mousePosition);
            bool ready = R.shots > 0 && !R.holding;
            GUI.color = new Color(0.05f, 0.05f, 0.08f, 0.9f); GUI.DrawTexture(r, white);
            if (R.shots < R.maxShots && !R.clean) Lbl(new Rect(r.x - 20, r.yMax + 1, r.width + 40, 16), Loc.T("<size=9><color=#8a7fb0>공격 ") + (sim.HoleChance * 100).ToString("0.#") + "%</color></size>", center);   // 확률로 찬다
            if (R.holding)
            {
                float k = 1 - Mathf.Clamp01((float)(R.holdT / SweepSim.HoleDur));
                GUI.color = SweepGame.Violet; GUI.DrawTexture(new Rect(r.x, r.yMax - 4, r.width * k, 4), white);
            }
            GUI.color = ready ? new Color(0.85f, 0.78f, 1f) : new Color(0.35f, 0.33f, 0.42f);
            DrawIcon(new Rect(r.x + 12, r.y + 10, 44, 44), "b_n");
            GUI.color = Color.white;
            Frame(r, ready ? SweepGame.Violet : new Color(0.22f, 0.21f, 0.26f), ready && overSkill ? 3 : 2);
            Lbl(new Rect(r.x + 4, r.y + 2, 30, 18), "<size=11>Q</size>", dim);
            Lbl(new Rect(r.xMax - 34, r.yMax - 20, 30, 18), "<size=12>" + R.shots + "</size>", cost);
            if (Bt(r, GUIContent.none, GUIStyle.none) && ready) CastReq = true;
        }

    }
}
