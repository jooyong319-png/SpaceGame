using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        public void TestRecapGo() => BeginRetry(false);

        // Confirming a new clone is the only action that retires this pilot.
        void BeginRetry(bool keepShip)
        {
            if (castPhase != 6 || !sim.RecapReady) return;
            int ship = sim.S.main;
            castPhase = 4;
            castAt = Time.unscaledTime;
            castAdvanced = false;
            OrbitSfx.Play("tick", .7f);
            // Even the quick retry shows the first handoff. The chosen ship is still retained.
            returningShip = keepShip && sim.MainOpen(ship) ? ship : -1;
            castPick = -1;
        }

        string RetryTip(float hp)
        {
            if (hp > .7f)
                return UiText("보스가 나타나면 잔해보다 보스를 먼저 조준해 봐.", "Aim straight at the boss when it appears.");
            if (sim.Lv("c_pow") < 1)
                return UiText("첫 출동 수익으로 주포 위력을 먼저 높여 봐.", "Try boosting your main weapon after the first flight.");
            if (hp <= .2f && sim.Lv("c_fuel") < 3)
                return UiText("거의 다 왔어. 연료 탱크를 키우면 2초 더 쏠 수 있어.", "So close! A fuel upgrade gives you two more seconds.");
            if (castZone == 0 && sim.Lv("c_pow") < 2)
                return UiText("보스 장갑을 회수한 돈으로 주포 위력을 한 번 더 높여 봐.", "Save the armor payout for another main weapon upgrade.");
            return UiText("첫 패턴  ·  ", "First move  ·  ") + SweepSim.SignatureInstruction(SweepSim.SignatureFor(castZone));
        }

        bool FirstTapeHandoff => AtTapeShop && sim.S.dead && !sim.M.endless && sim.M.lastFail < 0;

        void TapeHandoff(float x)
        {
            var panel = new Rect(x,27,518,87);
            ReportCard(panel,TrinketGold);
            var go = CastArt("news/go");
            if(go!=null) GUI.DrawTexture(new Rect(x+13,38,64,64),go,ScaleMode.ScaleToFit);
            ReportText(new Rect(x+89,34,410,19),Loc.T("고 영감"),13,"ffcf72");
            ReportText(new Rect(x+89,56,420,21),
                UiText("테이프로 장식을 사면 다음 배에도 달아 줄게.",
                    "Buy decor with tapes. I’ll fit it on your next ship."),15,"ffedcc");
            ReportText(new Rect(x+89,80,420,21),
                UiText("맘에 드는 게 없으면 아껴 둬. 테이프도 남거든.",
                    "Nothing you like? Keep the tapes for next time."),15,"ffedcc");
        }

        void RecapPanel(float t)
        {
            var s = sim.S;
            float x = vw / 2 - 420;
            if (reduceMotion) t = 2;
            float k = Ease((t-.12f)/.78f);
            int zone = Mathf.Clamp(castZone, 0, SweepSim.GateNames.Length-1);
            float hp = Mathf.Clamp01((float)s.gateFrac);
            int left = Mathf.Max(1, Mathf.RoundToInt(hp*100));
            string planet = sim.M.endless ? UiText("무한 궤도 ", "Endless · ") + FloorLabel(sim.M.depth) : SweepSim.ZoneName[zone];
            CastFill(new Color(.013f,.024f,.043f));
            for (float y = 0; y < RefH; y += 4)
                CastBox(new Rect(0,y,vw,1),new Color(.22f,.47f,.62f,.04f));

            float flick = flashLv > 0 || reduceMotion ? 0 : Mathf.Max(0,1-t/.36f);
            bool handoff = FirstTapeHandoff;
            float headerY = handoff ? 16 : 40;
            if (sim.EndlessRetired)
            {
                CastBox(new Rect(x,headerY+2,8,17), ReportMint);
                ReportText(new Rect(x+17,headerY,345,24),UiText("도전 종료","RUN COMPLETE")+"    /    EP."+castClone.ToString("00"),15,"88e6d5");
                ReportText(new Rect(x,headerY+28,459,48),UiText("무한 궤도 정산","ENDLESS RESULTS"),32,"e4f9ff");
            }
            else
            {
                CastBox(new Rect(x,headerY+2,8,17), ReportAlert);
                ReportText(new Rect(x+17,headerY,280,24),UiText("송출 중단","OFF AIR")+"    /    EP."+castClone.ToString("00"),15,"ff9788");
                ReportText(new Rect(x+Mathf.Round(4*flick*Mathf.Sin(t*68)),headerY+28,308,48),"GAME OVER",36,"ff887c");
            }
            int seconds = Mathf.Max(0, Mathf.FloorToInt((float)(sim.M.playSeconds-s.startedAt)));
            string duration = (seconds/60).ToString("00")+":"+(seconds%60).ToString("00");
            if (handoff)
            {
                ReportText(new Rect(x+2,94,308,24),planet+"  /  "+UiText("방송 시간  ","On air  ")+duration,14,"bdccda");
                TapeHandoff(x+322);
            }
            else ReportText(new Rect(x+480,74,360,36),planet+"  /  "+UiText("방송 시간  ","On air  ")+duration,18,"bdccda",cost);

            var panel = new Rect(x,128,840,132);
            if (sim.EndlessRetired)
                EndlessRecapCard(panel);
            else
            {
                ReportCard(panel, ReportAlert);
                var art = CastArt("gate/gate_" + Mathf.Min(zone,10));
                if (art != null) GUI.DrawTexture(new Rect(x+15,144,100,100),art,ScaleMode.ScaleToFit);
                ReportText(new Rect(x+134,145,465,32),SweepSim.GateNames[zone],21);
                ReportText(new Rect(x+595,146,225,30),UiText($"체력 {left}% 남음",$"{left}% HP left"),18,"ffa299",cost);
                CastBox(new Rect(x+135,185,685,10),ReportEdge);
                CastBox(new Rect(x+135,185,Mathf.Max(2,685*Mathf.Lerp(1,hp,k)),10),ReportAlert);
                CastBox(new Rect(x+134,204,685,39),new Color(.09f,.135f,.175f));
                CastBox(new Rect(x+134,204,3,39),CastGold);
                ReportText(new Rect(x+148,207,666,33),"<b>"+RetryTip(hp)+"</b>",17,"ffdfa2");

            }
            string[] keys = {UiText("출동","Runs"),UiText("관문 격파","Gates"),UiText("파괴한 잔해","Debris"),UiText("최대 연쇄","Best chain"),UiText("총 수익","Total earned")};
            if (sim.M.endless) keys[1] = UiText("최고 도달 층", "Best floor");
            double[] values = {s.runs,sim.M.endless ? sim.M.bestDepth : zone,s.brokeAll,s.chainAll,s.earnedAll};
            if(castClone!=1 || t>=.48f)
            for(int i=0;i<keys.Length;i++)
            {
                float xx = x + i*170;
                ReportText(new Rect(xx,280,159,26),keys[i],14,"9bb7ce",center);
                ReportText(new Rect(xx,306,159,39),KNum.Fmt(values[i]*k),21,i==4 ? "79eecf":"e5f1f9",center);
                if(i>0) CastBox(new Rect(xx-6,286,1,48),ReportEdge);
            }

            TapeSettlement(new Rect(x,352,840,74));
            string keep = UiText("장식 · 테이프 · 해금한 함선 유지","Keep decorations, tapes and unlocked ships");
            if (sim.M.bestZone > 0) keep += UiText(" · 지구 수익 +30%"," · +30% income on Earth");
            CastBox(new Rect(x,438,3,30),ReportMint);
            CastBox(new Rect(x,470,3,30),ReportAlert);
            ReportText(new Rect(x+18,440,141,28),UiText("유지","Carried over"),15,"80e5cf");
            ReportText(new Rect(x+165,440,655,28),keep,15);
            ReportText(new Rect(x+18,472,141,28),UiText("초기화","Resets"),15,"ffac9b");
            ReportText(new Rect(x+165,472,655,28),UiText("보유 자금 · 스킬 · 부품 · 행성 진행  /  지구에서 다시 시작","Cash, skills, parts and planets · Restart on Earth"),15);
            if (t < .35f) return;
            var evt = Event.current;
            bool key = evt.type == EventType.KeyDown && !evt.alt && (evt.keyCode==KeyCode.Space || evt.keyCode==KeyCode.Return);
            if (key) evt.Use();
            if (ReportButton(new Rect(x,514,148,52),UiText("로비로","Lobby"),false))
            { game.Save(); castPhase = -1; lobby = true; lobbyT = 0; return; }
            bool canRepeat = sim.MainOpen(s.main);
            if (ReportButton(new Rect(x+160,514,canRepeat ? 246 : 680,52),UiText("함선 다시 선택","Choose ship"),!canRepeat))
            { BeginRetry(false); return; }
            if ((canRepeat && ReportButton(new Rect(x+418,514,422,52),
                sim.M.endless ? UiText("같은 함선으로 다음 시즌","Next season · same ship") : UiText("같은 함선으로 재도전","Retry with this ship"),true)) || key)
                BeginRetry(canRepeat);
        }
    }
}
