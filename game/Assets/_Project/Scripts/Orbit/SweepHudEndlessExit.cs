using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        bool exitEndlessAsk;
        string ExitEndlessLabel => UiText("무한 궤도 종료","Leave Endless");

        void AskExitEndless()
        {
            if (!sim.CanExitEndless || lobby || CastOn) return;
            exitEndlessAsk = true;
            OrbitSfx.Play("tick",.64f);
        }

        void ConfirmExitEndless()
        {
            if (!exitEndlessAsk || !sim.ExitEndless()) return;
            exitEndlessAsk = settingsOpen = newsOpen = bayOpen = showDockReport = false;
            zoomInT = zoomOutT = launchT = 0;
            arrivalRun = null;
            flow = 2;
            ClearRadio();
            ClearConversation();
            ShowSeasonRecap();
            game.Save();
            OrbitSfx.Play("lock",.7f);
        }

        void ExitEndlessDialog()
        {
            // Keep the flight paused while the confirmation owns mouse and keyboard.
            if (Event.current.type==EventType.Repaint)
            {
                GUI.enabled = false;
                DrawHudLayers();
                GUI.enabled = true;
                CastFill(new Color(.003f,.013f,.032f,.78f));
            }
            float x = Mathf.Round(vw*.5f)-254;
            var w = new Rect(x,145,508,310);
            ReportCard(w,ReportMint);
            Brackets(w,ReportMint,12,2);
            ReportText(new Rect(x+26,164,456,36),UiText("무한 궤도를 종료할까요?", "Leave Endless mode?"),23,"e1f6ff",center);

            var strip = new Rect(x+24,215,460,54);
            CastBox(strip,DeckInk);
            ReportText(new Rect(x+39,226,177,32),UiText($"현재 {sim.M.depth}층",$"Floor {sim.M.depth}"),18,"8ff3da",center);
            CastBox(new Rect(x+240,228,1,28),MetalEdge);
            TapeIcon(x+264,228);
            ReportText(new Rect(x+315,226,158,32),UiText("테이프  +","Tapes  +")+sim.EndlessTapeReward,18,"ffd47c");
            bool stopped = !sim.R.over && sim.R.launchGate?.dead != true;
            string detail = stopped ? UiText("진행 중인 층은 미완료로 남습니다.","This floor won't count as cleared.") :
                UiText("최고 기록과 장식은 그대로 남습니다.","Your best floor and decor are saved.");
            ReportText(new Rect(x+20,283,468,27),detail,16,"d0e4f1",center);
            ReportText(new Rect(x+20,314,468,25),UiText("정산 후에는 이 도전을 이어갈 수 없습니다.",
                "You can't resume this run after settlement."),15,"ffb496",center);
            if (ReportButton(new Rect(x+24,364,215,49),UiText("취소  ·  Esc","Cancel  ·  Esc"),false))
            {
                exitEndlessAsk = false;
                OrbitSfx.Play("tick",.6f);
            }
            if (ReportButton(new Rect(x+251,364,233,49),UiText("종료하고 정산","End and collect"),true))
                ConfirmExitEndless();
        }

        void EndlessRecapCard(Rect panel)
        {
            ReportCard(panel,ReportMint);
            var planet = PlanetArt.Icon(SweepSim.Mobius);
            if (planet) GUI.DrawTextureWithTexCoords(new Rect(panel.x+12,panel.y+10,112,112),planet.texture,SprUV(planet));
            float left = panel.x+136;
            int cleared = Mathf.Max(0,sim.M.depth-1);
            ReportText(new Rect(left,panel.y+18,666,34),UiText($"뫼비우스  ·  {sim.M.depth}층 도달",
                $"Möbius  ·  Reached floor {sim.M.depth}"),22,"9af4e3");
            int bosses = cleared/SweepSim.EndlessBossInterval;
            ReportText(new Rect(left,panel.y+59,655,25),UiText($"돌파한 층  {cleared}    /    격파한 보스  {bosses}",
                $"Floors cleared  {cleared}    /    Bosses defeated  {bosses}"),16);
            ReportText(new Rect(left,panel.y+90,655,24),UiText("무한 궤도 기록을 저장했습니다.",
                "Endless run recorded."),14,"abc5d9");
        }
    }
}
