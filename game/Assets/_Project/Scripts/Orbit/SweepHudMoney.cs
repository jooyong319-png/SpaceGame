using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 할부 계약서
    public partial class SweepHud
    {
        // ───────────────────────────────── 할부 계약서
        // 
        void ApprovalStamp(float t0, Vector2 c)
        {
            float k2 = Mathf.Clamp01((Time.unscaledTime - t0) / 0.18f), sc = Mathf.Lerp(2.2f, 1f, k2);
            var m = GUI.matrix;
            GUI.matrix = m * Matrix4x4.TRS(c, Quaternion.Euler(0, 0, -14), new Vector3(sc, sc, 1)) * Matrix4x4.TRS(-c, Quaternion.identity, Vector3.one);
            GUI.color = new Color(0.78f, 0.14f, 0.12f, 0.85f * k2);
            GUI.DrawTexture(new Rect(c.x - 52, c.y - 52, 104, 104), texRing);
            GUI.DrawTexture(new Rect(c.x - 44, c.y - 44, 88, 88), texRing);
            Lbl(new Rect(c.x - 60, c.y - 20, 120, 40), Loc.T("<size=26><b><color=#c42420>승인</color></b></size>"), center);
            Lbl(new Rect(c.x - 60, c.y + 14, 120, 20), Loc.T("<size=10><color=#c42420>케슬러 금융</color></size>"), center);
            GUI.matrix = m; GUI.color = Color.white;
        }
        /// <summary>계약서 머리 — 종이 · 밑줄 · 제목 · 채권자 줄 (대출 · 할부 계약서 같이)</summary>
        void ContractHead(Rect r, string head)
        {
            PaperSheet(r);
            GUI.DrawTexture(new Rect(r.x + 20, r.y + 58, r.width - 40, 2), texInk);
            paperHead.fontSize = 24; Lbl(new Rect(r.x, r.y + 16, r.width, 36), head, PaperHeadC());
            paperSmall.fontSize = 11; Lbl(new Rect(r.x + 20, r.y + 62, r.width - 40, 18), Loc.T("채권자 케슬러 금융 · 채무자 주식회사 궤도 청소부 (") + sim.M.company + Loc.T("대)"), paperSmall);
        }
        /// <summary>서명 · 날인 칸 — 옅은 바탕 · 밑줄 · 왼쪽 아래 이름</summary>
        void SignBox(Rect sa, string cap)
        {
            GUI.color = new Color(0, 0, 0, 0.04f); GUI.DrawTexture(sa, white); GUI.color = Color.white;
            GUI.DrawTexture(new Rect(sa.x, sa.yMax - 22, sa.width, 2), texInk);
            paperSmall.fontSize = 11; Lbl(new Rect(sa.x, sa.yMax - 18, 200, 16), cap, paperSmall);
        }
        // ✍ 청소선 할부 계약서 — 새 회사마다 (시안 XbhugR76DmgJ5myAa7iz41)
        // 처음 회사: 윤 대리 첫 인사 끝 → 계약서 (날인) → pro2. 파산 뒤: re1 → 계약서 → re2.
        // 종이 · 도장
        bool hireOpen, hireStamp2; float hireSignT = -1; int hireCo = -1;
        /// <summary>🔴 우리 회사 도장 — 네모 인감 · 0.15초 동안 1.8배에서 쾅</summary>
        void CompanySeal(float t0, Vector2 c)
        {
            float k2 = Mathf.Clamp01((Time.unscaledTime - t0) / 0.15f), sc = Mathf.Lerp(1.8f, 1f, k2);
            var m = GUI.matrix;
            GUI.matrix = m * Matrix4x4.TRS(c, Quaternion.Euler(0, 0, 6), new Vector3(sc, sc, 1)) * Matrix4x4.TRS(-c, Quaternion.identity, Vector3.one);
            var col = new Color(0.78f, 0.14f, 0.12f, 0.9f * k2);
            Frame(new Rect(c.x - 34, c.y - 34, 68, 68), col, 3); Frame(new Rect(c.x - 28, c.y - 28, 56, 56), col, 1);
            GUI.color = new Color(1, 1, 1, k2); Lbl(new Rect(c.x - 34, c.y - 26, 68, 52), Loc.T("<size=15><b><color=#c42420>궤도\n청소부</color></b></size>"), center);
            GUI.matrix = m; GUI.color = Color.white;
        }
        public void TestHire(bool stamped = false) { sim.S.hired = false; hireOpen = true; hireSignT = -1; if (stamped) hireSignT = Time.unscaledTime; }   // 에디터 시험용
        public void TestHireClose() { hireOpen = false; hireSignT = -1; sim.S.hired = true; }   // 에디터 시험용 — 잘림 검사가 계약서를 닫는다
        bool HireTrigger()
        {
            var S = sim.S;
            if (S.hired) return false;
            if (S.runs > 0 || S.bill > 0) { S.hired = true; return false; }   // 옛 저장 — 이미 일하던 회사는 건너뛴다
            if (flow != 2) return false;
            if (hireOpen) return true;
            if (!sim.M.flags.Contains("g:yoon0")) return false;                 // 첫 인사(pro)가 먼저 — RadioBox 가 띄운다
            if (sim.M.company > 1 && hireCo != sim.M.company) { hireCo = sim.M.company; DlgStart("re1", true); return true; }
            hireOpen = true; hireSignT = -1; OrbitSfx.Play("tick", 0.6f, 0.05f, 0.02f);
            return true;
        }
        void HireWin()
        {
            bool quick = sim.M.company > 1;
            GUI.DrawTexture(new Rect(0, 0, vw, RefH), texDim);
            var r = new Rect(vw / 2 - 220, RefH / 2 - 236, 440, 472);   // 사은품 안내는 서명 칸 바로 아래 · 창은 가운데
            ContractHead(r, Loc.T("청소선 할부 계약서"));
            string[] k = { Loc.T("물건"), Loc.T("할부"), Loc.T("완납 시") };
            string[] v = { SweepSim.Ships[sim.Ship].name + Loc.T(" 1척"), string.Format(Loc.T("{0}차 · 1차 {1}"), SweepSim.Bills.Length, KNum.Fmt(sim.BillAmount)), Loc.T("청소선 소유권 이전") };
            for (int i = 0; i < 3; i++)
            {
                float y = r.y + 90 + i * 32;
                paperBody.fontSize = 14; Lbl(new Rect(r.x + 30, y, 110, 24), k[i], paperBody);
                Lbl(new Rect(r.x + 140, y, r.width - 170, 24), Fit(v[i], 15, r.width - 170, paperBody, 11), paperBody);
                GUI.color = new Color(0, 0, 0, 0.12f); GUI.DrawTexture(new Rect(r.x + 30, y + 26, r.width - 60, 1), white); GUI.color = Color.white;
            }
            // 날인 — 날인 자리를 한 번 누르면 회사 도장 쾅 → 0.3초 뒤 케슬러 금융 승인 도장 (처음 회사 · 파산 뒤 같게 · 사장님 「싸인 말고 도장으로」 11-10)
            var sa = new Rect(r.x + 40, r.y + 316, r.width - 80, 100);
            bool done = hireSignT >= 0;
            var seal = new Vector2(sa.x + 70, sa.y + 40);
            SignBox(sa, Loc.T("채무자 날인"));
            if (!done)
            {
                bool hov = sa.Contains(Mp); float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
                GUI.color = new Color(0.78f, 0.14f, 0.12f, hov ? 0.75f : 0.25f + 0.25f * pulse); GUI.DrawTexture(new Rect(seal.x - 36, seal.y - 36, 72, 72), texRing); GUI.color = Color.white;
                Lbl(new Rect(seal.x - 50, seal.y - 20, 100, 24), Loc.T("<size=13><color=#8a3a30>(인)</color></size>"), center);
                Lbl(new Rect(seal.x - 50, seal.y + 2, 100, 20), Fit("<b><color=#" + (hov ? "b0201a" : "8a3a30") + ">" + Loc.T("눌러 날인") + "</color></b>", 11, 64, center, 8), center);   // 누르는 자리 (검토 a03 11-22)
                if (Bt(sa, GUIContent.none, GUIStyle.none)) { hireSignT = Time.unscaledTime; hireStamp2 = false; OrbitSfx.Play("clank", 0.9f); }

            }
            else CompanySeal(hireSignT, seal);
            if (done)
            {
                ApprovalStamp(hireSignT + 0.3f, new Vector2(r.xMax - 110, r.y + 360));
                if (!hireStamp2 && Time.unscaledTime - hireSignT > 0.3f) { hireStamp2 = true; OrbitSfx.Play("clank", 0.9f); }
                if (Time.unscaledTime - hireSignT > 1.3f)
                {
                    sim.SignHire();
                    hireOpen = false; hireSignT = -1; game.Save();
                    DlgStart(quick ? "re2" : "pro2", quick);   // 11-22 트리 켜짐 연출 없앰 → 도장 뒤 바로 윤 대리 대사
                }
            }
        }
}
}
