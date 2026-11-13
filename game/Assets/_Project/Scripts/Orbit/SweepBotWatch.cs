using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🤖 11-08 사장님 「봇 돌리는 거 나한테 직접 보여주진 못함? 플레이를?」 — 봇 관전 모드
    // Ctrl+Shift+B 로 켜고 끈다 (에디터에서만) · 켜면 새 회사부터 봇이 직접 플레이 (출동 중엔 게임의 자동 조준 · 판 사이엔 tools/pacing 봇과 같은 규칙)
    // 벌이 ×10 = 「사장님 봇」(빌드 기록 시간표에 맞춘 배율) · [ ] 로 1 · 2 · 4 · 8배속
    // 관전 중엔 저장 · 플레이 기록을 하지 않는다 · 끄면 장면을 다시 불러 원래 저장으로 돌아간다
    public partial class SweepGame
    {
        public bool botWatch; float botT; int botPaidRun = -1; const double BotEarnX = 3;   // 🖱 11-08 관문 판단을 넣고 사장님 기록과 맞는 배율 10 → 3
        double botLastMain; bool botGateRun;   // 🛰 11-08 지난 판 주포 피해 · 이번 판에 관문을 노리나 (한 판에 깰 수 있을 때만)
        static readonly string[] BotGateDmg = { "c_pow", "c_spd", "c_crit", "c_double", "m2_pow", "m_claw", "k_claw", "i_claw" };

        void BotWatchKeys(Keyboard kb)
        {
            if (!Application.isEditor) return;   // 🔒 11-08 사장님 「테스트 모드는 빼고 줘」 — 빌드에선 안 켜진다 (에디터 전용)
            bool combo = (kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed) && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);
            if (combo && kb.bKey.wasPressedThisFrame)
            {
                if (!botWatch) { botWatch = true; NewGame(false); sim.M.flags.Add("coach"); sim.M.flags.Add("g:yoon0"); botT = 1f; botPaidRun = -1; timeScale = 2f; OrbitSfx.Play("unit", 0.8f); }
                else { botWatch = false; timeScale = 1f; Time.timeScale = 1f; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }   // 저장을 안 했으니 다시 부르면 원래 회사
                return;
            }
            if (!botWatch) return;
            if (kb.rightBracketKey.wasPressedThisFrame) timeScale = Mathf.Min(8f, timeScale * 2f);
            if (kb.leftBracketKey.wasPressedThisFrame) timeScale = Mathf.Max(1f, timeScale / 2f);
        }

        /// <summary>판 사이 — 창을 닫고 · 청구서 · 대출 · 파산 · 칸 사기 · 다시 출동</summary>
        void BotWatchStep(float dt)
        {
            if (!botWatch || hud == null || sim == null) return;
            if (sim.M.won) return;
            if (!sim.R.over) { autoMode = true; return; }
            if (botPaidRun != sim.S.runs && sim.S.runs > 0) { botPaidRun = sim.S.runs; botLastMain = sim.R.dmgBy[0]; if (sim.R.Earned > 0) sim.S.cash += sim.R.Earned * (BotEarnX - 1); }   // 사장님 봇 — 벌이 ×10
            botT -= dt * Mathf.Max(1f, timeScale * 0.5f);
            if (botT > 0) return;
            botT = 0.8f;
            hud.BotWatchClear();
            if (!sim.S.hired) sim.SignHire();
            if (sim.M.careerOpen)
            {
                bool bought = true;
                while (bought) { bought = false; int best = -1, bc = 999; for (int i = 0; i < SweepSim.UpCount; i++) { int c = sim.UpCost(i); if (c > 0 && c <= sim.M.credit && c < bc) { bc = c; best = i; } } if (best >= 0) { sim.BuyUp(best); bought = true; } }
                sim.CloseCareer(); return;
            }
            if (!sim.M.cleanReady)
            {
                sim.PayBill(); BotOffer();
                if (sim.S.overdue && sim.S.cash < sim.BillAmount) { sim.LoanAndPay(); BotOffer(); }
                if (sim.CanBankrupt && sim.S.overdue) { sim.Bankrupt(); hud.GoFlow(2); return; }
                if (sim.S.bill >= SweepSim.Bills.Length) sim.RepayDebt();
                sim.SetOrbit(sim.MaxOrbit);
                double reserve = sim.S.overdue || sim.S.billDue <= 1 ? double.MaxValue : Math.Min(sim.BillAmount, sim.S.cash * 0.35);
                if (sim.GateReady && sim.HasGate && botLastMain * 0.9 < sim.GateMax)
                    for (int loop = 0; loop < 20; loop++)
                    {   // 🛰 관문이 풀렸는데 못 깨면 관문 피해 칸부터 (pacing 봇과 같다)
                        int gb = -1; double gc = double.MaxValue;
                        for (int i = 0; i < SweepSim.NodeCount; i++) if (Array.IndexOf(BotGateDmg, SweepSim.Nodes[i].id) >= 0 && sim.State(i) == NodeSt.Can && sim.TileCost(i) < gc) { gc = sim.TileCost(i); gb = i; }
                        if (gb < 0 || reserve == double.MaxValue || sim.S.cash - gc < reserve) break;
                        sim.Buy(gb);
                    }
                for (int loop = 0; loop < 30 && sim.ZoneLeft(sim.ZoneOpen) > 0; loop++)
                {
                    int zb = -1; double zc = double.MaxValue;
                    for (int i = 0; i < SweepSim.NodeCount; i++) if (SweepSim.Zone[i] == sim.ZoneOpen && SweepSim.ZoneNeed(i) && sim.S.lv[i] == 0 && sim.State(i) == NodeSt.Can && sim.TileCost(i) < zc) { zc = sim.TileCost(i); zb = i; }
                    if (zb < 0 || reserve == double.MaxValue || sim.S.cash - zc < reserve) break;
                    sim.Buy(zb);
                }
                for (int loop = 0; loop < 60; loop++)
                {
                    int best = -1; double bc = double.MaxValue;
                    for (int i = 0; i < SweepSim.NodeCount; i++) if (!SweepSim.Nodes[i].id.StartsWith("p_") && SweepSim.Nodes[i].id != "e_shop" && BotWeaponOk(i) && sim.State(i) == NodeSt.Can && sim.TileCost(i) < bc) { bc = sim.TileCost(i); best = i; }
                    if (best < 0 || reserve == double.MaxValue || sim.S.cash - bc < reserve) break;
                    sim.Buy(best);
                }
            }
            if (sim.S.overdue && !sim.M.cleanReady) return;
            botGateRun = sim.GateReady && sim.HasGate && !sim.S.overdue && sim.S.billDue >= 3 && botLastMain * 0.9 >= sim.GateMax;   // 🛰 한 판에 깰 수 있을 때만 관문
            hud.GoFlow(2); hud.Go();
        }

        bool BotWeaponOk(int i)
        {   // tools/pacing 와 같다 — 11-13 C안: 주포 형태 하나(서리 포) + 보조 무기 3개까지
            var id = SweepSim.Nodes[i].id;
            if (id == "t_main") return false;
            if (SweepSim.IsForm(id)) return id == SweepSim.FormNode[5];
            { var fo = SweepSim.FormOf(id); if (fo != null) return fo == SweepSim.FormNode[5]; }
            if (sim.S.lv[i] > 0 || Array.IndexOf(SweepSim.WeaponNode, id) <= 0) return true;
            int own = 0; foreach (var w in SweepSim.WeaponNode) if (w != null) { int wi = SweepSim.NodeAt(w); if (wi >= 0 && sim.S.lv[wi] > 0) own++; }
            return own < 3;
        }

        void BotOffer()
        {   // tools/pacing BotPickOffer 와 같다
            if (sim.S.offer == null || sim.S.offer.Count == 0) return;
            int best = -1; double bs = -1e9;
            for (int k = 0; k < sim.S.offer.Count; k++)
            {
                var d = Parts.Defs[sim.S.offer[k]]; int old = sim.S.parts[d.slot];
                double sc = d.rar * 10 + (old < 0 ? 25 : -10 * Parts.Defs[old].rar);
                for (int j = 0; j < d.k.Length; j++) if (d.k[j] == "fuel" && d.v[j] < 0) sc -= 30;
                if (sc > bs) { bs = sc; best = k; }
            }
            if (bs < 0) best = -1;
            sim.PickOffer(best);
        }
    }

    public partial class SweepHud
    {
        /// <summary>🤖 봇 관전 — 판 사이에 뜨는 창 · 대사 · 튜토리얼을 모두 닫는다</summary>
        public void BotWatchClear()
        {
            TestDlgEnd(); dlgQueue.Clear(); dlgPend = null;
            lottoOpen = false; loanOpen = false; newsOpen = false;
            if (hireOpen) { hireOpen = false; hireSignT = -1; }
            if (tutId != null) TutSkip();
            openT = -1;
            foreach (var f in new[] { "coach", "dlg:bay", "dlg:stock", "tour:done", "tour:bay", "tour:stock", "dlg:fuel", "dlg:gate", "dlg:shop", "g:go1" }) if (!sim.M.flags.Contains(f)) sim.M.flags.Add(f);
        }

        /// <summary>🤖 관전 중 왼쪽 위 이름표</summary>
        void BotWatchLabel()
        {
            if (game == null || !game.botWatch) return;
            var r = new Rect(vw / 2 - 260, 4, 520, 26);
            GUI.color = new Color(0.25f, 0.05f, 0.3f, 0.85f); GUI.DrawTexture(r, white); GUI.color = Color.white;
            Lbl(r, "<size=13><color=#ffd6ff>" + Loc.T("봇 관전 · 벌이 ×3 · ") + game.timeScale.ToString("0") + Loc.T("배속 · [ ] 빠르기 · Ctrl+Shift+B 끄기") + "</color></size>", center);
        }
    }
}
