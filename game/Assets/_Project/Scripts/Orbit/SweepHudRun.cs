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
                // 큰 글자는 100 · 250 · 500 · 1000 · 2500 … 고비를 넘을 때만 1.1초 — 그 사이엔 위쪽 작은 계수기 (09-24: 콤보가 판 내내 가운데를 덮었다)
                int ms = 0; for (long m = 100; m <= R.chain; m = m.ToString()[0] == '1' ? m * 5 / 2 : m * 2) ms++;   // 100 · 250 · 500 · 1000 · 2500 …
                if (ms > chainHund) { chainHund = ms; chainPopT = 1.1f; Big(Loc.T("연쇄 ") + R.chain + "!", 1.1f, 38, new Color(1f, 0.87f, 0.58f), true); }   // 가운데는 고비를 넘을 때만 — 평소엔 오른쪽 위 계기 (09-26 정돈 1)
                if (tier > chainTierSeen) { chainTierSeen = tier; chainPopT = Mathf.Max(chainPopT, 0.6f); if (tier == 2) Big(Loc.T("연쇄 ") + R.chain + "!", 1.0f, 40, new Color(1f, 0.87f, 0.58f), true); }   // 📍 10-10 30 연쇄도 가운데에
                chainPopT -= UiDt;
                var cg = new Rect(vw - 150, 38, 138, 50);
                if (evWarnT > 0 || cBigChain && cBigT > 0) goto chainDone;                                      // 10-10 사건 예고 띠 밑에서 숫자가 줄무늬 사이로 비쳤다 — 띠가 있는 2초는 쉼
                GUI.color = new Color(0.03f, 0.04f, 0.07f, 0.97f * Mathf.Min(1, (float)R.chainT * 3)); GUI.DrawTexture(cg, white);
                Frame(cg, new Color(1f, 0.76f, 0.35f, (0.5f + 0.4f * Mathf.Clamp01(chainPopT)) * Mathf.Min(1, (float)R.chainT * 3)), 1);
                GUI.color = new Color(1, 1, 1, Mathf.Min(1, (float)R.chainT * 3));
                Lbl(new Rect(cg.x + 8, cg.y + 4, 60, 18), Loc.T("<size=11><color=#c4cfdf>연쇄</color></size>"), label);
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
            int sk = sim.S.orbit == SweepSim.ONeptune ? 1 : sim.S.orbit == SweepSim.OHelio ? 2 : sim.S.orbit == SweepSim.OTitan ? 3 : 0;   // 11-14 타이탄 = 메탄 폭풍 (주황 · 효과 같음)   // 11-04 해왕성 · 태양권 계면에도 「모래」 · 붉은 먼지였다 — 이름과 색만 행성대로 (효과는 같다)
            Color sA = sk == 3 ? new Color(0.78f, 0.55f, 0.2f) : sk == 1 ? new Color(0.2f, 0.42f, 0.78f) : sk == 2 ? new Color(0.8f, 0.42f, 0.28f) : new Color(0.72f, 0.36f, 0.2f), sB = sk == 3 ? new Color(0.7f, 0.45f, 0.12f) : sk == 1 ? new Color(0.14f, 0.34f, 0.8f) : sk == 2 ? new Color(0.82f, 0.32f, 0.22f) : new Color(0.75f, 0.35f, 0.15f);
            GUI.color = new Color(sA.r, sA.g, sA.b, 0.14f * a); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white);
            GUI.color = new Color(sB.r, sB.g, sB.b, 0.55f * a); GUI.DrawTexture(new Rect(0, 0, vw, RefH), texVignette);
            for (int i = 0; i < 70; i++)
            {
                float sp = 500 + (i * 53 % 7) * 90, y = (i * 97 % 540) + 30, x = Mathf.Repeat(Time.time * sp + i * 211, vw + 300) - 150, len = 30 + (i * 31 % 5) * 22;
                GUI.color = sk == 1 ? new Color(0.62f, 0.86f - (i % 3) * 0.06f, 1f, (0.25f + (i % 4) * 0.1f) * a) : new Color(1f, 0.72f - (i % 3) * 0.08f, 0.45f, (0.25f + (i % 4) * 0.1f) * a); GUI.DrawTexture(new Rect(x, y, len, i % 5 == 0 ? 3 : 2), white);
            }
            GUI.color = Color.white;
            if (ph > 14 && ph < 19.5f && evWarnT <= 0) Lbl(new Rect(0, 40, vw, 26), sk == 3 ? Loc.T("<size=18><color=#ffc070><b>메탄 폭풍</b></color></size>  <size=13><color=#ffe0b0>값 ×1.5 · 잔해가 몰려옴</color></size>") : sk == 1 ? Loc.T("<size=18><color=#9fd4ff><b>초속 폭풍</b></color></size>  <size=13><color=#cfe8ff>값 ×1.5 · 잔해가 몰려옴</color></size>") : sk == 2 ? Loc.T("<size=18><color=#ffb080><b>태양풍</b></color></size>  <size=13><color=#ffd0b0>값 ×1.5 · 잔해가 몰려옴</color></size>") : Loc.T("<size=18><color=#ffb080><b>모래 폭풍</b></color></size>  <size=13><color=#ffd0b0>값 ×1.5 · 잔해가 몰려옴</color></size>"), center);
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
            if (ta > 0 && !(sim.M.endless && sim.EndSectorFirst && !sim.Trial))   // 🌌 11-14 무한 궤도 새 구역 첫 판은 구역 도착 띠가 대신한다 (SweepHudVoyage.cs)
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
                Lbl(new Rect(0, 150 + dy, vw, 50), "<color=#ffdf95>" + (sim.R.clean ? Loc.T("청산 출동") : (sim.M.endless ? sim.EndSectorNow.name : o.name) + Loc.T(" 궤도")) + "</color>", title);
                title.fontSize = 16;
                Lbl(new Rect(0, 200 + dy, vw, 26), Loc.T("출동 ") + sim.S.runs + Loc.T(" · 연료 ") + Mathf.RoundToInt((float)sim.R.max) + Loc.T("초"), title);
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
            float y = 102;                                                     // 11-09 주식 속보 앵커(그 아래로 내리던 자리)는 주식과 함께 뺐다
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
            if (flow == 1 || resultT > 0) return;   // 결산이 뜨면 판 끝 숫자는 숨긴다
            foreach (var p in game.pops)
            {
                Vector3 sp = game.WorldToScreen(game.PxToWorld(p.px.x, p.px.y));
                var c = p.c; c.a = 1 - p.age * p.age;
                float py = (Screen.height - sp.y) / scale - oy; if (evWarnT > 0 && py > 30 && py < 104) c.a *= 0.12f;   // 10-21 사건 띠보다 늦게 그려 띠 설명 글 위에 숫자가 얹혔다 (4:3 연료 보급선)
                pop.normal.textColor = c; pop.fontSize = Mathf.Max(11, Mathf.RoundToInt(p.size * game.PopK));   // 🗺 11-13 맵이 넓어지면 숫자도 작게 (최소 11 · 0.7배)
                float ph = Mathf.Max(28, p.size * 1.45f), pw = Mathf.Max(240, pop.CalcSize(new GUIContent(p.text)).x + 8); Lbl(new Rect(sp.x / scale - pw / 2, (Screen.height - sp.y) / scale - oy - ph / 2, pw, ph), p.text, pop);   // 큰 숫자는 칸을 글자만큼 · 10-21 긴 글(연쇄 보너스)은 폭도 글자만큼
            }
        }

        // ───────────────────────────────── 출동 중 위 띠

        /// <summary>🛡 관문 둘레 푸른 막 — 관문 그림의 일부라 배 · 띠 · 글자보다 아래</summary>
        void GateShieldFx()
        {
            var gj = sim.GateJunk;
            if (gj == null || sim.GateReady) return;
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
            if (sim.Trial || R.clean || sim.M.endless) { GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.55f); GUI.DrawTexture(new Rect(0, 0, vw, 40), white); GUI.color = Color.white; }   // 위 줄 뒤 옅은 띠 — 11-10 오르브 · 연료를 왼쪽 아래로 내린 뒤엔 시험 · 청산 · 무한 궤도 글이 있을 때만
            big.fontSize = 22;                                                         // 도트 글꼴은 11의 배수에서만 또렷하다 — 크기 대신 색으로 번쩍 (정돈 5)
            big.normal.textColor = Color.Lerp(Color.white, new Color(1f, 0.87f, 0.58f), Mathf.Clamp01(game.creditPulse * 2));
            float x0 = x;
            big.normal.textColor = Color.white; big.fontSize = 20;
            if (sim.Trial) Item(Loc.T("시험 사격"), "<color=#ffdf95>" + TrialName() + "</color>  <color=#8a93a3>" + Mathf.CeilToInt((float)R.fuel) + Loc.T("초") + "</color>", label);   // 🎯 11-09 시험 사격 중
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
                if (gj == null || sim.GateReady) BossBar();                       // 👾 11-10 풀린 관문은 위 가운데 큰 HP 바
                else if (gj != null)
                {
                    Vector3 gsp = game.WorldToScreen(game.PxToWorld(gj.x, gj.y));    // 🛰 관문 바로 위에 따라다닌다 (09-26 — 위 가운데 막대가 화면을 가렸다)
                    float gH = sim.GateReady ? 30 : 42, gY0 = (Screen.height - gsp.y) / scale - oy, gMinY = evWarnT > 0 ? 116 : 60, gTop = gY0 - 90 - gH;   // 10-25 잔해가 1.3배로 커져 이름표가 관문 그림(육각 막 반지름 84) 위쪽을 가렸다 — 그림 바깥 위로
                    if (gTop < gMinY) gTop = gY0 + 90;                                  // 관문이 화면 위쪽이면 그림 아래로
                    var gr = new Rect(Mathf.Clamp(gsp.x / scale - 110, 8, vw - 228), Mathf.Clamp(gTop, gMinY, RefH - 120), 220, gH);   // 10-10 방어막이면 두 줄 — 30 이면 아랫줄이 잘렸다 · 사건 예고 띠가 떠 있으면 띠 아래로 (띠 제목을 덮었다)
                    if (game.notices.Count > 0 && gr.x < noteBox.xMax + 6 && gr.yMax > noteBox.y && gr.y < noteBox.yMax)   // 🥞 11-04 알림 끝을 이름표가 덮었다 · 옆자리가 없으면 알림 아래로
                    {
                        float nRight = noteBox.xMax + 6 + gr.width;
                        if (nRight > vw - 8) gr.y = noteBox.yMax + 4;
                        else gr.x = noteBox.xMax + 6;
                    }
                    float ga = GateTagAlpha(gr);                                       // 11-10 사장님 「글 상자에 마우스가 가까이 가면 반투명하게」 — 조준점이 다가오면 밑의 잔해가 보이게
                    GUI.color = new Color(0.05f, 0.04f, 0.04f, 0.92f * ga); GUI.DrawTexture(gr, white); Frame(gr, new Color(1f, 0.6f, 0.4f, 0.8f * ga), 1);
                    if (!sim.GateReady)
                    {   // 🛡 방어막 — 관문 둘레에 푸른 막 · 막대 대신 자물쇠 (09-27)
                        GUI.color = new Color(1, 1, 1, ga);
                        string g1 = Fit("<color=#ffb36b>🛰 " + sim.GateName + Loc.T("</color> <color=#9fdcff>· 방어막</color>"), 11, gr.width - 16, label, 8), g2 = Fit(Loc.T("<size=10><color=#9fdcff>청구서 ").Replace("<size=10>", "") + sim.GateBill + Loc.T("장 납부 시 해제</color></size>").Replace("</size>", ""), 10, gr.width - 16, label, 8);
                        Lbl(new Rect(gr.x + 8, gr.y + 2, gr.width - 16, 20), g1, label); ProbeIn(gr, new Rect(gr.x + 8, gr.y + 2, gr.width - 16, 20), g1, label);
                        Lbl(new Rect(gr.x + 8, gr.y + 20, gr.width - 16, 20), g2, label); ProbeIn(gr, new Rect(gr.x + 8, gr.y + 20, gr.width - 16, 20), g2, label);
                        GUI.color = Color.white;
                        goto gateDone;
                    }
                    float gk = Mathf.Clamp01((float)gj.hp / Mathf.Max(1, gj.max));
                    GUI.color = new Color(0.2f, 0.12f, 0.1f, ga); GUI.DrawTexture(new Rect(gr.x + 6, gr.yMax - 9, gr.width - 12, 5), white);
                    GUI.color = new Color(1f, 0.55f, 0.35f, ga); GUI.DrawTexture(new Rect(gr.x + 6, gr.yMax - 9, (gr.width - 12) * gk, 5), white); GUI.color = new Color(1, 1, 1, ga);
                    string g3 = Fit("<color=#ffb36b>🛰 " + sim.GateName + "</color> <color=#8a93a3>→ " + sim.NextName + "</color>", 11, gr.width - 50, label, 8);   // 10-10 영어 관문 이름이 길어 「%」를 덮었다
                    Lbl(new Rect(gr.x + 8, gr.y + 1, gr.width - 16, 18), g3, label); ProbeIn(new Rect(gr.x, gr.y, gr.width - 34, gr.height), new Rect(gr.x + 8, gr.y + 1, gr.width - 16, 18), g3, label);   // 오른쪽 34 는 「100%」 자리
                    Lbl(new Rect(gr.x + 8, gr.y + 1, gr.width - 16, 18), "<size=11>" + Mathf.CeilToInt(gk * 100) + "%</size>", cost);
                    GUI.color = Color.white;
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
            OrbFuelLcd();                                                      // 🟩 11-10 사장님 「연료랑 오르브 왼쪽 아래로 · 연료 외형 조금」 (GPT: 「이번 판」 액정과 대칭 · 칸 10개 + 마지막 칸만 부드럽게)
            if (false && R.maxShots > 0 && sim.HoleChance > 0)                     // 위 줄 덜기 — 블랙홀 %는 칸 툴팁으로 (09-24 9번)
            {
                Lbl(new Rect(x, 14, 200, 20), Loc.T("블랙홀 <color=#b69cff>자동 ") + (sim.HoleChance * 100).ToString("0.#") + "%</color>" + (R.holding ? Loc.T("  <color=#b69cff>● 열림</color>") : ""), dim);
            }
            if (!RouteOn) { float pr = vw - 16 - SettingsW; string pn = sim.M.endless ? sim.EndSectorLabel : SweepSim.Orbits[S.orbit].name; Lbl(new Rect(pr - 196, 14, 196, 20), Fit("<color=#8a93a3>" + pn + "</color>", 14, 196, cost, 9), cost); ProbeIn(new Rect(pr - 196, 0, 196, 40), new Rect(pr - 196, 14, 196, 20), pn, cost); }   // 🚀 11-13 항로 띠가 있으면 행성 이름은 띠에 · 10-10 영어 「Settings」 단추가 넓어 「Earth」가 가려졌다   // 회사 이름은 조종실에만 — 행성 이름만 작게
            if (R.holding)
            {
                float k = Mathf.Clamp01((float)R.packed.Count / Mathf.Max(1, sim.Cap));
                GUI.DrawTexture(new Rect(vw - 200, 90, 186, 8), texBar);
                GUI.color = k > 0.8f ? SweepGame.Red : SweepGame.Violet; GUI.DrawTexture(new Rect(vw - 200, 90, 186 * k, 8), white); GUI.color = Color.white;
                Lbl(new Rect(vw - 330, 100, 316, 18), Loc.T("압축 ") + R.packed.Count + Loc.T(" / 붕괴 ") + sim.Cap, cost);
            }
            AutoSwitch();
            // 첫 5분 — 새 장난감마다 한 줄씩만 (§10)
            string hint = null;
            if (R.clean) hint = null; else
            if (!sim.M.flags.Contains("hint_claw") && R.t < 12) hint = manualFire ? (game.AutoOwned ? null : game.autoMode ? Loc.T("AUTO 켬 · V 로 끔") : Loc.T("AUTO 끔 · V 로 켬")) : Loc.T("궤도 위에 커서를 대면 청소선이 빔 발사 · 처음엔 한 점씩");
            else if (sim.BombsOn && !sim.M.flags.Contains("hint_bomb") && R.t < 14) hint = Loc.T("블랙홀 해금 · 공격 시 가끔 자동으로 열려 잔해 흡수");
            else if (sim.DronesOn && !sim.M.flags.Contains("hint_drone") && R.t < 8) hint = Loc.T("드론 자동 수집 · 한 번에 부서지는 잔해만");
            else if (sim.S.orbit > 0 && !sim.M.flags.Contains("hint_p" + sim.S.orbit) && R.t < 8) hint = PlanetHint[sim.S.orbit];   // 새 행성 첫 판
            if (hint != null)
            {   // 궤도 · 포대 위에서도 읽히게 — 글자 폭만큼 어두운 띠 (09-26 밤 둘러보기)
                float hw = center.CalcSize(new GUIContent(hint)).x + 28;
                bool hintLeft = hw <= vw / 2 - 70; float hx = hintLeft ? vw / 2 - 56 - hw : vw / 2 - hw / 2, hy = hintLeft ? RefH - 94 : RefH - 150;   // 11-10 왼쪽 아래 액정 · 효과 표 위로 쌓기   // 🥞 11-04 포탑을 덮었다 — 왼쪽으로 비키고 · 길면 포탑 위로
                GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.82f); GUI.DrawTexture(new Rect(hx, hy, hw, 24), white); GUI.color = Color.white;
                Lbl(new Rect(hx, hy + 2, hw, 20), hint, center);
            }
            if (game.timeScale > 1) Lbl(new Rect(vw - 120, RefH - 46, 106, 18), Loc.T("시험 속도 ×3"), cost);
            Voyage();                                                          // 🚀 11-13 항로 띠 · 도착 이름 띠 · 항해 가림 (SweepHudVoyage.cs)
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
        float fuelFlash, fuelLast = -1; SweepRun fuelRun;
        /// <summary>🟩 11-10 왼쪽 아래 액정 — 윗줄 오르브 · 아랫줄 연료 10칸(마지막 칸만 부드럽게) + 남은 초 · 6초 아래 빨강 · 게이지만 약하게 깜빡 · 연료를 얻으면 반짝 · 바로 위 한 줄 = 효과 표 (GPT 컨펌)</summary>
        void OrbFuelLcd()
        {
            var R = sim.R;
            var r = new Rect(12, RefH - 58, 206, 48);   // 11-10 사장님 「연료 부분 좀 더 부각」 — 높이 42 → 48
            Lcd(r, game.creditPulse);
            if (Event.current.type == EventType.Repaint) ScreenOverlay.CalmHere(r);   // 🖥 액정 안쪽은 CRT 줄을 약하게 (대사창처럼) — 모서리라 숫자 · 연료 칸이 눌려 보였다
            CreditScreen = new Vector2((r.x + 16) * scale, Screen.height - (r.y + 11 + oy) * scale);
            // 윗줄 — 오르브
            OrbIco(r.x + 7, r.y + 4, 14);
            big.fontSize = 18; big.normal.textColor = Color.Lerp(new Color(1f, 0.77f, 0.35f), Color.white, Mathf.Clamp01(game.creditPulse * 2));
            Lbl(new Rect(r.x + 26, r.y - 1, r.width - 30, 24), Fit(KNum.Fmt(shown), 18, r.width - 30, big, 11), big);
            big.normal.textColor = Color.white; big.fontSize = 20;
            // 아랫줄 — 연료
            float fs = (float)System.Math.Max(0, R.fuel), fk = Mathf.Clamp01((float)(R.fuel / System.Math.Max(1e-6, R.max)));
            bool low = R.fuel < 6, saving = sim.Part("fueleco") > 0 && R.t - R.lastShot > 0.5 && R.fuel > 0;   // 🌿 절약 엔진 — 쉬는 동안 초록
            if (fuelRun != R) { fuelRun = R; fuelLast = -1; fuelFlash = 0; }   // 새 판에 연료가 차는 걸 획득으로 보지 않게 (GPT)
            if (fuelLast >= 0 && fs > fuelLast + 0.05f) fuelFlash = 0.25f;
            fuelLast = fs; if (Event.current.type == EventType.Repaint) fuelFlash -= Time.unscaledDeltaTime;
            float y = r.y + 29;
            Lbl(new Rect(r.x + 7, y - 4, 30, 14), Loc.T("<size=10><color=#7fe0a0>연료</color></size>"), label);
            Color on = low ? new Color(1f, 0.36f, 0.29f) : saving ? new Color(0.45f, 0.9f, 1f) : new Color(0.42f, 0.95f, 0.5f);   // 11-10 사장님 「연료색으로 약간 초록스러운」 — 연료 = 초록 · 절약 중 = 청록 · 6초 아래 빨강   // 6초 아래면 절약 중이어도 빨강 (GPT)
            if (low && !reduceMotion) on *= 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 7.85f);   // 0.8초 주기 약하게 (게이지만)
            if (fuelFlash > 0) on = Color.Lerp(on, Color.white, fuelFlash / 0.25f * 0.7f);
            on.a = 1;
            float cx = r.x + 34, cw = 12, gap = 2;
            for (int i = 0; i < 10; i++)
            {
                var c = new Rect(cx + i * (cw + gap), y - 2, cw, 12);
                GUI.color = new Color(0.08f, 0.17f, 0.11f); GUI.DrawTexture(c, white);
                float part = Mathf.Clamp01(fk * 10 - i);                         // 마지막 채워진 칸만 부드럽게 줄어든다
                if (part > 0) { GUI.color = on; GUI.DrawTexture(new Rect(c.x, c.y, c.width * part, c.height), white); GUI.color = new Color(1, 1, 1, 0.3f); GUI.DrawTexture(new Rect(c.x, c.y, c.width * part, 2), white); }   // 윗면 빛
            }
            GUI.color = Color.white;
            Lbl(new Rect(cx + 10 * (cw + gap) + 1, y - 5, 40, 18), "<size=12><color=" + (low ? "#ff6a5a" : "#bff5cf") + ">" + Mathf.CeilToInt(fs) + Loc.T("초") + "</color></size>", label);
            // 바로 위 한 줄 — 폭주 · 주사위 · 절약
            var tags = fuelTags; tags.Clear();
            if (sim.Part("rampage") > 0) tags.Add("<color=" + (sim.RampK < 1 ? "#ff9b8f" : "#ffb36b") + ">" + Loc.T("폭주") + " ×" + sim.RampK.ToString("0.0") + "</color>");
            if (R.diceUp >= 0) { string[] nm = { Loc.T("화력"), Loc.T("값"), Loc.T("연료") }; tags.Add("<color=#ffdf95>" + Loc.T("주사위") + " " + nm[R.diceUp] + " ×2</color> <color=#ff9b8f>" + nm[R.diceDown] + " ×0.7</color>"); }
            if (saving) tags.Add("<color=#9ff0bf>" + Loc.T("연료 절약 중") + "</color>");
            if (tags.Count > 0) Lbl(new Rect(r.x, r.y - 20, 360, 16), "<size=10>" + string.Join("  ", tags) + "</size>", dim);
        }
        void Lcd(Rect r, float glow)                                            // 🟩 계기판 액정 — 어두운 초록 · 안쪽 그림자
        {
            GUI.color = new Color(0.02f, 0.03f, 0.03f, 0.95f); GUI.DrawTexture(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), white);
            GUI.color = new Color(0.035f, 0.09f, 0.06f, 0.97f); GUI.DrawTexture(r, white);
            GUI.color = new Color(0.44f, 0.81f, 0.59f, 0.06f); for (float yy = r.y + 2; yy < r.yMax; yy += 3) GUI.DrawTexture(new Rect(r.x, yy, r.width, 1), white);
            Frame(r, Color.Lerp(new Color(0.16f, 0.26f, 0.2f), new Color(1f, 0.76f, 0.35f), glow), 1); GUI.color = Color.white;
        }

        static string SecName(NewsDef nn)
        {
            var keys = nn.up ?? nn.down; var names = new List<string>();
            foreach (var k in keys) { bool found = false; foreach (var d in Market.Defs) if (d.id == k) { names.Add(d.name); found = true; break; } if (!found) names.Add(k); }
            return string.Join(", ", names);
        }

        // 🗞 속보 띠 — 새 증권 속보가 뜨면 화면 위 가운데에 5초 (창을 닫아 둬도)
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

        public static bool CastReq;
        public bool overSkill;

        // ───────────────────────────────── 🖱 11-13 손 조작 — 전탄 착탄 원 · 표식 꺾쇠 (규칙: SweepSim.Manual.cs)
        static readonly Color VolC = new Color(1f, 0.67f, 0.27f), MarkC = new Color(1f, 0.85f, 0.29f);
        /// <summary>시뮬 px → 화면 글자 좌표 · 반경도 같이</summary>
        Vector2 SimToGui(double x, double y, double r, out float gr)
        {
            Vector3 p = game.WorldToScreen(game.PxToWorld(x, y)), q = game.WorldToScreen(game.PxToWorld(x + r, y));
            gr = Mathf.Abs(q.x - p.x) / scale; return new Vector2(p.x / scale, (Screen.height - p.y) / scale - oy);
        }
        /// <summary>점선 원 — 도트 네모를 둘레에 (phase 로 돈다 · dash 0 이면 실선)</summary>
        void DotCircle(Vector2 c, float r, Color col, float phase, bool dash, float dot = 3)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt(r * 6.283f / 5f), 24, 240);
            var ink = new Color(0, 0, 0, col.a * 0.7f);
            for (int pass = 0; pass < 2; pass++)
            {
                GUI.color = pass == 0 ? ink : col;
                for (int i = 0; i < n; i++)
                {
                    if (dash && (i + Mathf.FloorToInt(phase)) % 4 >= 2) continue;
                    float a = i * 6.283f / n, x = c.x + Mathf.Cos(a) * r, y = c.y + Mathf.Sin(a) * r;
                    float d = pass == 0 ? dot + 2 : dot; GUI.DrawTexture(new Rect(Mathf.Round(x - d / 2), Mathf.Round(y - d / 2), d, d), white);
                }
            }
            GUI.color = Color.white;
        }
        /// <summary>네 모서리 꺾쇠 — 검은 외곽선 · 속 비움 (AimMark 와 같은 결)</summary>
        void Brackets(Vector2 c, float h, Color col)
        {
            float L = Mathf.Max(6, h * 0.55f), th = 3f; var ink = new Color(0, 0, 0, 0.9f * col.a);
            for (int k = 0; k < 4; k++)
            {
                float sx = (k & 1) == 0 ? -1 : 1, sy = (k & 2) == 0 ? -1 : 1, x0 = c.x + sx * h, y0 = c.y + sy * h;
                Rect hor = new Rect(sx < 0 ? x0 : x0 - L, sy < 0 ? y0 : y0 - th, L, th), ver = new Rect(sx < 0 ? x0 : x0 - th, sy < 0 ? y0 : y0 - L, th, L);
                GUI.color = ink; GUI.DrawTexture(new Rect(hor.x - 1, hor.y - 1, hor.width + 2, hor.height + 2), white); GUI.DrawTexture(new Rect(ver.x - 1, ver.y - 1, ver.width + 2, ver.height + 2), white);
                GUI.color = col; GUI.DrawTexture(hor, white); GUI.DrawTexture(ver, white);
            }
            GUI.color = Color.white;
        }
        public static bool ManualTestCursor; public static Vector2 ManualTestPx;   // 📷 촬영용 — 커서 자리를 시뮬 px 로 정한다 (Editor/ManualCapture.cs)
        void ManualMarks()
        {
            var R = sim.R; if (R == null || R.over || CockpitView || Event.current.type != EventType.Repaint) return;
            float t = Time.unscaledTime, p = 0.5f + 0.5f * Mathf.Sin(t * 8);
            var mk = sim.MarkJ;
            if (mk != null)
            {   // 표식 — 노란 꺾쇠가 잔해를 따라다닌다 · 살짝 숨 쉼
                var c = SimToGui(mk.x, mk.y, SweepSim.Rad(mk) * game.JunkVis / System.Math.Max(0.01, sim.RadK), out float gr);
                Brackets(c, Mathf.Max(9, gr + 6) + 1.5f * Mathf.Sin(t * 6), MarkC);
            }
            if (sim.VolleyAimed)
            {   // 퍼붓는 중 — 고른 자리에 실선 원이 줄어든다
                float k = Mathf.Clamp01((float)(R.volleyT / 1.1));
                var c = SimToGui(R.vx, R.vy, sim.VolleyR, out float gr);
                DotCircle(c, gr * (0.6f + 0.4f * k), new Color(VolC.r, VolC.g, VolC.b, 0.4f + 0.45f * k), 0, false, 2);
            }
            else if (sim.VolleyReady && !Blocking && !overSkill && !overAuto && !overVolley)
            {   // 준비 — 커서에 점선 원 (떨어질 자리)
                Vector2 c; float gr;
                if (ManualTestCursor) c = SimToGui(ManualTestPx.x, ManualTestPx.y, sim.VolleyR, out gr);
                else
                {
                    var m = Mouse.current; if (m == null) return; Vector2 sp = m.position.ReadValue();
                    if (sp.x < 0 || sp.y < 0 || sp.x > Screen.width || sp.y > Screen.height) return;
                    Vector3 w = game.ScreenToWorld(sp); c = SimToGui(480 + w.x * SweepGame.PxPerUnit, 310 - w.y * SweepGame.PxPerUnit, sim.VolleyR, out gr);
                }
                GUI.color = new Color(VolC.r, VolC.g, VolC.b, 0.06f); GUI.DrawTexture(new Rect(c.x - gr, c.y - gr, gr * 2, gr * 2), texDisc);
                DotCircle(c, gr, new Color(VolC.r, VolC.g, VolC.b, 0.6f + 0.3f * p), t * 6, true);
            }
        }

    }
}
