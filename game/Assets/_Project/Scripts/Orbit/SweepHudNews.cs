using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 📰 크레딧 · 엔딩
    public partial class SweepHud
    {
        // ───────────────────────────────── 궤도일보 (§11)

        float creditT;
        public void TestEnd(int st) { endStage = st; creditT = st == 2 ? 3 : 0; sim.M.won = st >= 0; }   // 에디터 시험용 — won 도 켜야 엔딩이 뜬다
        void Credits()
        {
            var M = sim.M;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            bool fast = (kb != null && kb.spaceKey.isPressed) || (UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.isPressed);
            creditT += UiDt * (fast ? 6 : 1);
            Shade(new Color(0, 0, 0, 0.55f));
            double minutes = 0; foreach (var h in M.history) minutes += h.minutes;
            string[,] rows =
            {
                { "", Loc.T("<size=34><b><color=#ffdf95>궤도 청소부</color></b></size>") },
                { "", Loc.T("<color=#c8d0dc>오늘도 궤도는 깨끗합니다</color>") },
                { Loc.T("만든 사람"), Loc.T("사장님") },
                { Loc.T("함께 만든"), "Claude" },
                { Loc.T("도트"), "PixelLab" },
                { Loc.T("글꼴"), Loc.T("갈무리 (Galmuri)") },
                { Loc.T("엔진"), "Unity" },
                { Loc.T("먼저 해 본 친구들"), Loc.T("고마워") },
                { Loc.T("기록"), Mathf.RoundToInt((float)minutes) + Loc.T("분 · 회사 ") + M.company + Loc.T("대 · 최고 연쇄 ") + M.bestChain },
                { "", Loc.T("<color=#d8ccff>★ 전설 경력 ") + M.legend + "</color>" },
            };
            float y = RefH + 20 - creditT * 42;
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                if (rows[i, 0].Length > 0) { Lbl(new Rect(0, y, vw, 18), "<size=11><color=#8a93a3>" + rows[i, 0] + "</color></size>", center); y += 20; }
                Lbl(new Rect(0, y, vw, 48), "<size=20><b>" + rows[i, 1] + "</b></size>", center); y += 70;
            }
            Lbl(new Rect(vw - 320, RefH - 30, 222, 20), Loc.T("<size=11><color=#5f6878>누르고 있으면 빨리</color></size>"), cost);
            if (Bt(new Rect(vw - 90, RefH - 34, 80, 24), Loc.T("<size=11>넘기기</size>"), btnOffC) || y < -40) endStage = 1;
        }

        /// <summary>📍 엔딩 「걸린 시간」 줄 끝 — 첫 파산이 몇 분이었나 (진행 기록)</summary>
        string FirstBankruptTag() { if (sim.M.milestones != null) foreach (var m in sim.M.milestones) if (m.key == "first_bankrupt") return Loc.T(" · 첫 파산 ") + Mathf.RoundToInt((float)m.minutes) + Loc.T("분"); return ""; }
        bool endLobby;   // 🚪 엔딩에서 「로비로」를 눌렀을 때만 엔딩 위에 로비 (로비에서 이어 하기 → 다시 엔딩)
        void Ending()
        {
            var M = sim.M;
            GUI.DrawTexture(new Rect(0, 0, vw, RefH), texDim);
            var enM = endStage == 2 ? GUI.matrix : PushY(Cy0);               // 📐 호외 · 결과판은 600 판을 세로 가운데로 (크레딧은 화면 높이 그대로)
            if (endStage == 0)
            {
                var pr = new Rect(ox + 130, 40, 700, 500);
                GUI.DrawTexture(pr, texPaper);
                float x = pr.x + 30, w = pr.width - 60, y = pr.y + 20;
                paperHead.fontSize = 40; Lbl(new Rect(x, y, w, 54), Loc.T("궤도일보 · 호외"), paperHead);
                y += 56; GUI.DrawTexture(new Rect(x, y, w, 4), texInk); y += 20;
                paperHead.fontSize = 46; Lbl(new Rect(x, y, w, 62), Loc.T("궤도 청소율 100%"), paperHead); y += 70;
                Lbl(new Rect(x, y, w, 90), Loc.T("지구 둘레에 쓰레기가 하나도 없다. 주식회사 궤도 청소부 (") + M.company + Loc.T("대)가 청소선 할부를 끝까지 갚고, 마지막 출동에서 궤도를 전부 치웠다. 케슬러 발사는 이번 분기 발사 계획이 없다고 밝혔다."), paperBody); y += 100;
                if (M.scoops >= 6) { paperHead.fontSize = 24; string kx = Loc.T("케슬러 그룹, 궤도 사업 전면 철수"); float kh = paperHead.CalcHeight(new GUIContent(kx), w) + 6; Lbl(new Rect(x, y, w, kh), kx, paperHead); y += kh; }   // 영어는 두 줄 — y 꼬리가 안 잘리는 높이
                if (Bt(new Rect(pr.center.x - 100, pr.yMax - 70, 200, 44), Loc.T("다음"), bigBtn)) { endStage = 2; creditT = 0; }
                GUI.matrix = enM; return;
            }
            if (endStage == 2) { Credits(); return; }
            float cx = ox + 180, cw = 600;
            if (Bt(new Rect(ox + 20, 20, 110, 28), Loc.T("<size=12>로비로</size>"), btnOff)) { game.Save(); lobby = true; lobbyT = 0; endLobby = true; }   // 🚪 로비로 나가는 단추 (사장님 「게임 끝나고 로비로 나가는 단추가 없음」 11-13)
            title.fontSize = 44; Lbl(new Rect(cx, 40, cw, 60), Loc.T("빚 청산"), title);
            Lbl(new Rect(cx, 102, cw, 22), Loc.T("주식회사 궤도 청소부 (") + M.company + Loc.T("대) — 청소선은 이제 조종사의 것이다"), center);
            double minutes = 0; foreach (var h in M.history) minutes += h.minutes;
            string[] rows =
            {
                Loc.T("걸린 시간   ") + Mathf.RoundToInt((float)minutes) + Loc.T("분") + FirstBankruptTag(),
                Loc.T("출동 · 파산   ") + M.totalRuns + " · " + M.bankrupt,
                Loc.T("부순 잔해   ") + KNum.Fmt(M.broken),
                Loc.T("최대 연쇄 · 최대 압축   ") + M.bestChain + " · " + M.bestPack,
            };
            for (int i = 0; i < rows.Length; i++) Lbl(new Rect(cx, 140 + i * 24, cw, 22), rows[i], center);
            if (M.history.Count > 0) Lbl(new Rect(cx, 272, cw, 18), Loc.T("지난 회사들"), head);   // 한 번에 깨도 아래가 비지 않게
            for (int i = 0; i < M.history.Count && i < 8; i++)
            {
                var h = M.history[i];
                Lbl(new Rect(cx, 292 + i * 20, cw, 20), "(" + h.company + Loc.T("대)  ") + (h.won ? Loc.T("<color=#ffdf95>빚 청산</color>") : SweepSim.Bills[Mathf.Min(h.bill, SweepSim.Bills.Length - 1)].t + Loc.T("에서 파산")) + Loc.T(" · 출동 ") + h.runs + " · " + Mathf.RoundToInt((float)h.minutes) + Loc.T("분"), label);
            }
            Lbl(new Rect(cx, 470, cw, 20), Loc.T("<color=#f2c14e>오늘도 궤도는 깨끗합니다.</color>"), center);
            // ∞ 무한 궤도 · ★ 새 회사
            if (Bt(new Rect(cx - 10, 500, 220, 44), Fit(Loc.T("<color=#d8ccff>무한 궤도로 ▸</color>"), 22, 204, bigBtn, 12), bigBtn)) { sim.EnterEndless(); flow = 2; OrbitSfx.Play("launch", 0.8f); }   // 칸에 맞춤 (영어가 길다)
            if (Bt(new Rect(cx + 220, 500, 200, 44), Fit(Loc.T("새 회사로 · ★") + M.legend, 22, 184, bigBtn, 12), bigBtn)) { game.NewGame(true); }
            if (Bt(new Rect(cx + 430, 506, 180, 32), Fit(Loc.T("<size=12>기록까지 모두 지우기</size>").Replace("<size=12>", "").Replace("</size>", ""), 12, 168, btnC, 9), btnC)) { game.WipeAll(); }
            Lbl(new Rect(cx, 552, cw, 18), Loc.T("<size=11><color=#8a93a3>★ 전설 경력 ") + M.legend + Loc.T(" · 다음 회사부터 모든 값 +") + (M.legend * 10) + Loc.T("% · 처음 코어 +") + M.legend + "</color></size>", center);
            GUI.matrix = enM;
        }
    }
}
