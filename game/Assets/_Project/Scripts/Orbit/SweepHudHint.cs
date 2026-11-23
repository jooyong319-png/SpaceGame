using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // ✦ 할 것 하나만 빛나게 (11-23 단순화 F) — 조종실 · 정비고에서 지금 누르면 좋은 것 하나에만 호박색 꺾쇠가 천천히 깜빡인다
    //   우선순위: (a) 살 수 있는 스킬 + 정비고 밖 → 정비고 단추 · (b) 새 장비 · 보조 무기 고르기 → 장비 탭 (정비고 밖이면 정비고 단추) · (c) 낼 돈이 되는 할부 납부 · (d) 출동 단추
    public partial class SweepHud
    {
        public enum Hint { None, Hangar, GearTab, Pay, Launch }
        int hintFrame = -1, canFrame = -1, canVal; Hint hintVal;

        /// <summary>살 수 있는 스킬 칸 수 (무기 · 항로 · 연료 칸 포함) — 한 그림 틀에 한 번만 센다</summary>
        int CanBuyCount()
        {
            if (canFrame == Time.frameCount) return canVal;
            canFrame = Time.frameCount; canVal = 0;
            for (int i = 0; i < SweepSim.NodeCount; i++) if (sim.State(i) == NodeSt.Can) canVal++;
            return canVal;
        }
        bool GearHint => sim.GearNewCount > 0 || sim.S.gearChoices != null && sim.S.gearChoices.Count > 0;

        public Hint HintNow
        {
            get
            {
                if (hintFrame == Time.frameCount) return hintVal;
                hintFrame = Time.frameCount; hintVal = HintCompute(); return hintVal;
            }
        }
        Hint HintCompute()
        {
            if (sim.R == null || !sim.R.over || lobby || sim.M.careerOpen || sim.M.won || flow != 2 && flow != 3 || DlgOn || settingsOpen || hireOpen || billOpen) return Hint.None;
            bool hangar = flow == 3;
            if (!hangar && CanBuyCount() > 0) return Hint.Hangar;                                          // (a)
            if (GearHint && (!hangar || skTab != 0)) return hangar ? Hint.GearTab : Hint.Hangar;          // (b)
            if (BillChipShown && !sim.M.cleanReady && sim.S.bill < SweepSim.Bills.Length && sim.S.cash >= sim.BillAmount) return Hint.Pay;   // (c)
            return Hint.Launch;                                                                           // (d)
        }

        /// <summary>천천히 깜빡이는 세기 (움직임 줄이기면 고정)</summary>
        float HintA() => reduceMotion ? 0.8f : 0.3f + 0.7f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.6f));
        /// <summary>그 자리가 지금의 하나면 호박색 꺾쇠를 둘레에 그린다</summary>
        void HintMark(Rect r, Hint h)
        {
            if (Event.current.type != EventType.Repaint || HintNow != h) return;
            var a = SweepGame.Amber; float al = HintA();
            Brackets(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), new Color(a.r, a.g, a.b, al), 10, 2);
        }
    }
}
