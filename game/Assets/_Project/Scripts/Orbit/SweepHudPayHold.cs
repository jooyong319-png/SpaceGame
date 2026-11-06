using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    /// <summary>⌨ 11-07 사장님 「Space 로 넘어가지 말고, 출동이 끝나면 Space 꾹 → 게이지가 차면서 청구서 납부 · 어디서든 (출동 중 제외)」</summary>
    public partial class SweepHud
    {
        float payHold, payDenyT = -9; bool payHoldLock;
        const float PayHoldLen = 0.9f;
        public void TestPayHold(float v, bool deny) { payHold = v; if (deny) payDenyT = Time.unscaledTime; }   // 에디터 캡처용
        bool PayHoldOk => sim.R.over && !lobby && !sim.M.careerOpen && !sim.M.won && !sim.M.cleanReady && !ModalUp && !certOpen && !OpeningOn && sim.S.bill < SweepSim.Bills.Length && paidT <= 0;

        void PayHoldTick(Keyboard kb)
        {
            float dt = Time.unscaledDeltaTime;
            bool held = kb != null && kb.spaceKey.isPressed;
            if (!held) payHoldLock = false;
            if (held && !payHoldLock && PayHoldOk)
            {
                if (sim.S.cash >= sim.BillAmount)
                {
                    if (payHold <= 0) OrbitSfx.Play("tick", 0.5f, 0.05f, 0.02f);
                    payHold += dt / PayHoldLen;
                    if (payHold >= 1) { payHold = 0; payHoldLock = true; sim.PayBill(); }   // 다음 청구서는 손을 뗐다 다시 눌러야
                }
                else if (kb.spaceKey.wasPressedThisFrame) { payDenyT = Time.unscaledTime; OrbitSfx.Play("clank", 0.35f, 0.05f, 0f); }
            }
            else payHold = Mathf.Max(0, payHold - dt * 4);
        }

        void PayHoldBar()
        {
            bool deny = Time.unscaledTime - payDenyT < 1.1f;
            if (payHold <= 0 && !deny) return;
            if (!PayHoldOk) { payHold = 0; return; }
            float w = 360, h = 40, x = vw / 2 - w / 2, y = RefH - 132;
            if (deny && !reduceMotion) x += Mathf.Sin((Time.unscaledTime - payDenyT) * 50) * 5 * Mathf.Clamp01(1 - (Time.unscaledTime - payDenyT) / 0.35f);
            var r = new Rect(x, y, w, h);
            GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.94f); GUI.DrawTexture(r, white);
            if (!deny) { GUI.color = new Color(SweepGame.Amber.r, SweepGame.Amber.g, SweepGame.Amber.b, 0.9f); GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(payHold), r.height), white); }
            Frame(r, deny ? new Color(1f, 0.55f, 0.5f) : SweepGame.Amber, 2);
            GUI.color = Color.white;
            string body = deny ? Loc.T("청구서 ") + KNum.Need(sim.BillAmount - sim.S.cash) + Loc.T(" 부족") : Loc.T("청구서 납부 · ") + KNum.Fmt(sim.BillAmount);
            Lbl(r, "<size=16><b><color=" + (deny ? "#ff9b8f" : "#ffdf95") + ">" + body + "</color></b></size>", center);
            if (!deny && payHold > 0)
            {   // 차오른 쪽은 어두운 글자 — 반쯤 찼을 때도 다 읽히게
                float fw = r.width * Mathf.Clamp01(payHold);
                GUI.BeginGroup(new Rect(r.x, r.y, fw, r.height));
                Lbl(new Rect(0, 0, r.width, r.height), "<size=16><b><color=#1c1405>" + body + "</color></b></size>", center);
                GUI.EndGroup();
            }
        }
    }
}
