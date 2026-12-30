using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        int castPick = -1;
        float castPickAt;
        int trialShip=-1;
        float trialStart;

        void PreviewShot(Rect card,int ship)
        {
            if(trialShip!=ship){ trialShip=ship; trialStart=Time.unscaledTime; }
            var rail=new Rect(card.x+227,card.y+64,158,22);
            CastBox(rail,DeckDisplay);
            Color ink=ship==0?DeckBlue:ship==1?TrinketGold:ReportMint;
            float clock=Time.unscaledTime-trialStart;
            // Two short examples, then leave the trajectory in place.
            float head=reduceMotion||clock>1.56f?1:Mathf.Clamp01((clock%.78f)/.58f);
            for(int j=0;j<=36;j++)
            {
                float u=j/36f;
                float y=ship==0?0:ship==1? -6*Mathf.Sin(u*Mathf.PI): 7*(1-Mathf.Abs(2*u-1));
                bool passed=u<=head;
                float px=rail.x+7+4*j, py=rail.y+11+Mathf.Round(y);
                if(passed || j%3==0)CastBox(new Rect(px,py,ship==0?4:3,2),passed?ink:ReportEdge);
                if(j==18&&ship==2||j==36)
                {
                    CastBox(new Rect(px-4,py-3,9,8),passed?ink:LockerBright);
                    CastBox(new Rect(px-2,py-5,5,12),passed?ink:LockerBright);
                    CastBox(new Rect(px-2,py-1,4,3),DeckInk);
                }
                if(j==Mathf.FloorToInt(36*head))CastBox(new Rect(px-2,py-1,6,4),Color.white);
            }
        }

        void MainChoice()
        {
            CastFill(new Color(.006f, .012f, .025f, .86f));
            if (Screen.width >= 1.6f*Screen.height) AirBadge(1);
            var previous = GUI.matrix;
            GUI.matrix = ReadableModalMatrix(936);
            try { MainChoiceContents(); }
            finally { GUI.matrix = previous; }
            if (castPhase == 12 && !reduceMotion)
                FadeBroadcast(.8f * (1-Mathf.SmoothStep(0,1,(Time.unscaledTime-castAt)/.24f)));
        }

        void MainChoiceContents()
        {
            float x = Mathf.Round(vw / 2) - 448;
            float right = x + 468;
            var edge = new Color(.21f, .32f, .40f);
            var paper = new Color(.028f, .052f, .084f, .986f);
            var teal = new Color(.38f, .86f, .83f);
            var panel = new Rect(x, 52, 896, 496);
            CastBox(panel, paper);
            Frame(panel, edge, 1);
            CastBox(new Rect(x + 445, 72, 1, 456), edge);
            CastBox(new Rect(x, 52, 446, 3), teal);
            CastBox(new Rect(x + 446, 52, 450, 3), CastGold);

            void Line(float left, int top, float width, int size, string text, string color = "dae6ed")
            {
                Lbl(new Rect(left, top, width, size + 10), Fit("<color=#" + color + ">" + text + "</color>", size, width - 2, label, 11), label);
            }
            float l = x + 26;
            Line(l, 76, 380, 23, UiText("궤도 청소 생방송", "Orbital Cleanup Live"), "f3f9ff");
            Line(l, 119, 395, 14, UiText("인사팀   /   윤 대리", "Personnel   /   Yoon"), "91dfdc");
            Line(l, 146, 395, 16, DockLines.Text("P01"));
            Line(l, 173, 395, 15, UiText("생방송이라 손 한 번만 흔들어 주세요.", "We’re live. Give the camera a wave."), "aebfd1");
            CastBox(new Rect(l, 211, 393, 1), edge);

            void Rule(int n, int y, string heading, string first, string second)
            {
                Line(l, y + 1, 28, 16, "0" + n, "6eddd5");
                Line(l + 38, y, 354, 18, heading, "f2f7fa");
                Line(l + 38, y + 31, 354, 15, first);
                Line(l + 38, y + 55, 354, 15, second);
            }
            Rule(1, 231, UiText("잔해 파괴", "Break debris"),
                UiText("마우스로 잔해를 조준하세요.", "Aim at debris with the mouse."),
                UiText("왼쪽 버튼을 누르고 있으면 계속 발사합니다.", "Hold the left mouse button to keep firing."));
            Rule(2, 323, UiText($"준비 출동 {sim.PreparationRuns}회", $"{sim.PreparationRuns} preparation runs"),
                UiText("연료가 떨어지면 조종실로 돌아옵니다.", "When fuel runs out, you return to the cockpit."),
                UiText("잔해를 부숴 번 돈으로 함선을 강화하세요.", "Spend your earnings on ship upgrades."));
            Rule(3, 415, UiText($"보스 도전 {sim.BossAttemptRuns}회", $"{sim.BossAttemptRuns} boss attempts"),
                UiText("보스를 쓰러뜨리면 다음 행성으로 갑니다.", "Beat the boss to reach the next planet."),
                UiText("보스에게 준 피해는 다음 도전에도 남습니다.", "Boss damage carries over between attempts."));
            string limit = sim.BossAttemptRuns == 2 ? "두 번" : sim.BossAttemptRuns + "회";
            Line(l + 38, 499, 355, 15, UiText(limit + " 모두 실패하면 GAME OVER", "Fail every attempt and it's GAME OVER."), "ff997f");

            Line(right, 76, 402, 23, UiText("함선 선택", "Choose a ship"), "f3f9ff");
            Line(right, 111, 402, 15, UiText("방송을 시작하면 도중에 함선을 바꿀 수 없습니다.", "You can't switch ships during this broadcast."), "c7d5e2");
            if (castPick < 0 && !sim.MainOpen(1) && !sim.MainOpen(2)) castPick = 0;
            for (int i = 0; i < SweepSim.Ships.Length; i++)
            {
                var r = new Rect(right, 149 + i * 103, 406, 94);
                bool open = sim.MainOpen(i), chosen = castPick == i;
                bool hover = open && GUI.enabled && r.Contains(Event.current.mousePosition);
                CastBox(r, chosen ? new Color(.127f, .110f, .077f) : hover ? new Color(.09f,.16f,.21f) : new Color(.053f, .085f, .126f));
                Frame(r, chosen ? CastGold : hover ? teal : edge, chosen ? 2 : 1);
                if (chosen)
                {
                    float k = reduceMotion ? 1 : Mathf.Clamp01((Time.unscaledTime - castPickAt) * 5);
                    CastBox(new Rect(r.x + 2, r.y + 2, 4, Mathf.Round(90 * k)), CastGold);
                }
                var hull = CastArt(i == 1 ? "ship/hull_missile" : i == 2 ? "ship/hull_harpoon" : "ship/hull");
                GUI.color = open ? Color.white : new Color(.67f, .75f, .83f);
                if (hull != null) GUI.DrawTexture(new Rect(r.x + 12, r.y + 8, 100, 78), hull, ScaleMode.ScaleToFit);
                GUI.color = Color.white;
                var ship = SweepSim.Ships[i];
                Line(r.x + 127, (int)r.y + 12, 266, 18, ship.name + " · " + ship.weapon, open ? "fff1ce" : "c6d3dc");
                string desc = i == 0 ? UiText("조준한 한 지점에 빔을 쏩니다.", "Fire a beam directly at your target.")
                    : i == 1 ? UiText("미사일이 움직이는 잔해를 추적합니다.", "Missiles track moving targets.")
                    : UiText("작살이 주변 잔해로 튕겨 나갑니다.", "Harpoons bounce to nearby debris.");
                Line(r.x + 127, (int)r.y + 41, 264, 14, desc, open ? "e5e8ed" : "b7c9d9");
                string state = chosen ? UiText("선택 중", "Selected") : UiText("선택 가능", "Available");
                if (!open)
                {
                    string planet = SweepSim.Orbits[SweepSim.OrbitOrder[SweepSim.MainUnlockZone[i]]].name;
                    state = UiText(planet + " 도달 시 해금", "Reach " + planet + " to unlock");
                }
                Line(r.x + 127, (int)r.y + 65, 264, 14, state, chosen ? "ffdc82" : open ? "89ecda" : "bdd8ed");
                if(hover)PreviewShot(r,i); else if(trialShip==i)trialShip=-1;
                if (hover && Event.current.type == EventType.MouseDown && Event.current.button == 0)
                {
                    castPick = i; castPickAt = Time.unscaledTime;
                    OrbitSfx.Play("buy", .8f); Event.current.Use();
                }
            }
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && sim.MainOpen(castPick);
            var submit = new Rect(right, 476, 406, 50);
            bool confirm = Bt(submit, castPick < 0 ? UiText("함선을 선택하세요", "Choose a ship") : UiText("함선 확정", "Confirm ship"), bigBtn);
            Frame(submit, GUI.enabled ? CastGold : edge, 1);
            GUI.enabled = enabled;
            if (confirm) ConfirmMainChoice();
        }

        void ConfirmMainChoice()
        {
            if (!sim.PickMain(castPick)) return;
            // Only a new pilot opts into commissioning. Existing ships and clones stay ready.
            if (sim.M.clone == 1 && sim.M.totalRuns == 0 && sim.S.runs == 0 && !CoreRequired)
                sim.M.flags.Add(CorePending);
            game.Save();
            OrbitSfx.PlayPitch("buy",.46f,1.05f);
            castPhase = 13; castAt = Time.unscaledTime;
        }

        float bootAt = -10;
        bool CockpitBooting => !lobby && !reduceMotion && flow == 2 && sim.R.over && !sim.M.won
            && Time.unscaledTime - bootAt < 1.5f;
        /// <summary>조종실이 블록 단위로 파파박 켜진다 (사장님 12-04 「스킬 파파박 대신 조종실을」 · 1.4초 임시값)</summary>
        void CockpitBoot()
        {
            float t = Time.unscaledTime - bootAt;
            if (!CockpitBooting || Event.current.type != EventType.Repaint) return;
            // Open from the central console outwards in pairs of pixel strips.
            for (int i=0;i<20;i++)
            {
                float x0 = Mathf.Round(i*vw/20), x1 = Mathf.Round((i+1)*vw/20);
                float delay = Mathf.Abs(i-9.5f)*.061f;
                float opening = Mathf.SmoothStep(0,1,(t-delay)/.56f);
                if (opening >= 1) continue;
                CastBox(new Rect(x0,0,x1-x0,RefH),new Color(.012f,.021f,.038f,1-opening));
            }
            if (t > 0.6f) { float a = Mathf.Clamp01((t - 0.6f) / 0.3f) * Mathf.Clamp01((1.5f - t) / 0.3f); Lbl(new Rect(0, RefH * 0.08f, vw, 48), "<size=30><b><color=#ffdf95" + Mathf.RoundToInt(a * 255).ToString("X2") + ">" + UiText("지구 궤도  ·  생방송", "Earth orbit  ·  LIVE") + "</color></b></size>", center); }
        }

        void PickConfirmed()
        {
            float t = Time.unscaledTime - castAt;
            CastFill(new Color(0.01f, 0.015f, 0.025f, 0.72f));
            AirBadge(1);
            float ready = reduceMotion ? 1 : Mathf.SmoothStep(0,1,t/.32f);
            float y = Mathf.Round(RefH*.5f-32+30*(1-ready));
            var pad = new Rect(Mathf.Round(vw/2)-83,y-70,166,140);
            HoloCorners(pad,.75f*ready);
            var hull = CastArt("ship/"+DockHulls[sim.S.main]);
            if (hull != null)
            {
                GUI.color = new Color(1,1,1,ready);
                GUI.DrawTexture(new Rect(pad.x+14,pad.y+16,138,108),hull,ScaleMode.ScaleToFit);
                GUI.color = Color.white;
            }
            if (sim.RecordBonus <= 0 || t <= 1.3f)
                LowerThird(UiText("함선 확정", "Ship confirmed"), SweepSim.Ships[sim.S.main].name, true, t);
            if (sim.RecordBonus > 0 && t > 1.3f)
            {
                string planet = SweepSim.Orbits[SweepSim.OrbitOrder[Mathf.Clamp(sim.M.bestZone, 0, SweepSim.OrbitOrder.Length - 1)]].name;
                LowerThird(Loc.T("지난 방송 기록"), planet + Loc.T("까지 수익 +") + Mathf.RoundToInt((float)(sim.RecordBonus * 100)) + "%", true, t - 1.3f);
            }
            float duration = sim.RecordBonus > 0 ? 2.8f : 1.0f;
            if (!reduceMotion) FadeBroadcast(Mathf.SmoothStep(0,1,(t-duration+.26f)/.26f));
            if (t < duration) return;
            EnterCockpit(true);
        }

        void EnterCockpit(bool playBoot)
        {
            castPhase = -2; castPick = -1; flow = 2; bayOpen = false;
            bootAt = playBoot ? Time.unscaledTime : -10;
        }
    }
}
