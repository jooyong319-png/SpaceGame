using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        int guideKey=-1;

        bool NextUpgrade(PlanetSkillLayout.Node n) =>
            sim.SkillLevel(n.stat)<n.level && CircuitStepReady(n) && !sim.RouteBranchBlocked(n.stat);

        bool BuyableOnBoard(int key) =>
            circuitVisible.Contains(key) && planetLayout.byStage.TryGetValue(key,out var n)
            && NextUpgrade(n) && sim.State(n.stat)==NodeSt.Can;

        // The header searches without buying a node.
        void GuideToUpgrade(int key)
        {
            if (!BuyableOnBoard(key)) return;
            circuitFocusNext=-1;
            circuitDragArmed=circuitDragging=planetTipPlaced=false;
            circuitZoomGoal=Mathf.Max(1.25f,circuitZoomGoal);
            circuitPanGoal=planetArea.center-circuitOrigin-circuitPoints[key]*circuitZoomGoal;
            chatFocusKey=guideKey=key;
            chatFocusUntil=Time.unscaledTime+3;
            OrbitSfx.Play("tick",.44f);
        }

        int NextBoardChoice(out int count)
        {
            int start=-1,next=-1;
            count=0;
            foreach(var n in planetLayout.stages)
            {
                if (!BuyableOnBoard(n.key)) continue;
                count++;
                if(start<0)start=n.key;
                if(n.key>guideKey && (next<0 || n.key<next))next=n.key;
                if(n.key<start)start=n.key;
            }
            return next<0?start:next;
        }

        void UpgradeHeading(float left,float right,int hover)
        {
            int next=NextBoardChoice(out int count);
            const float textWidth=351;
            string hint=UiText("칸을 구매하면 다음 회로가 열립니다","Buy a node to reveal the next circuit");
            int key=hover>=0 ? hover : Time.unscaledTime<chatFocusUntil ? chatFocusKey : -1;
            if(key>=0 && circuitVisible.Contains(key))
            {
                var n=planetLayout.byStage[key];
                string id=SweepSim.Nodes[n.stat].id;
                string title=RouteStepTitle(n.stat,n.level);
                hint=sim.SkillLevel(n.stat)>=n.level ? title+UiText("  ·  장착됨","  ·  Installed") :
                    sim.RouteBranchBlocked(n.stat) ? title+UiText("  ·  다른 갈래 선택 중","  ·  Other branch selected") :
                    title+"  ·  "+Val(id,n.from)+"  →  "+Val(id,n.level);
                if(routeText.CalcSize(new GUIContent("<size=10>"+hint+"</size>")).x>textWidth-4)
                    hint=title+"  ·  "+Val(id,n.level);
                if(routeText.CalcSize(new GUIContent("<size=10>"+hint+"</size>")).x>textWidth-4)
                    hint=title;
            }
            Lbl(new Rect(left+30,60,textWidth,23),Fit(hint,13,textWidth-4,routeText,10),routeText);
            if (next<0) return;
            string find=UiText($"구매 가능 {count}개  ·  다음 칸 ›",$"{count} ready  ·  Find next ›");
            if(BpBtn(new Rect(right-207,58,199,25),Fit(find,14,184,center),true))GuideToUpgrade(next);
        }
    }
}
