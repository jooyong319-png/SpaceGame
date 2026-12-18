using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        bool researchEntry = true;
        bool researchTour;
        float researchAt = -10;
        readonly HashSet<int> researchReveal = new HashSet<int>();
        readonly HashSet<int> researchSessionNew = new HashSet<int>();
        readonly List<int> researchTabs = new List<int>();
        const float ResearchDuration = 1.6f;

        void PrepareResearch()
        {
            researchTabs.Clear();
            for(int tab=0;tab*3<SweepSim.SkillRoutes.Length;tab++)
                for(int route=tab*3;route<Mathf.Min(tab*3+3,SweepSim.SkillRoutes.Length);route++)
                    if(sim.ResearchVisible(route)){researchTabs.Add(tab);break;}
            if(researchEntry)
            {
                researchEntry=false;researchReveal.Clear();researchSessionNew.Clear();
                for(int r=0;r<SweepSim.SkillRoutes.Length;r++)if(sim.ResearchVisible(r)&&!sim.ResearchSeen(r))researchSessionNew.Add(r);
                researchTour=true;
                NextResearchReveal();
            }
            if(researchTabs.Count>0&&!researchTabs.Contains(skillRouteTab))skillRouteTab=researchTabs[0];
            if(researchTour&&researchReveal.Count>0&&Time.unscaledTime-researchAt>=ResearchDuration)
            {
                bool changed=false;
                foreach(int route in researchReveal)changed|=sim.MarkResearchSeen(route);
                if(changed)game.Save();
                if(Time.unscaledTime-researchAt>=ResearchDuration+.65f)NextResearchReveal();
            }
        }
        void NextResearchReveal()
        {
            researchReveal.Clear();int first=-1;
            for(int r=0;r<SweepSim.SkillRoutes.Length;r++)if(sim.ResearchVisible(r)&&!sim.ResearchSeen(r)&&
                (first<0||SweepSim.ResearchZones[r]<SweepSim.ResearchZones[first]))first=r;
            if(first<0){researchTour=false;return;}
            skillRouteTab=first/3;
            for(int r=skillRouteTab*3;r<Mathf.Min(skillRouteTab*3+3,SweepSim.SkillRoutes.Length);r++)
                if(sim.ResearchVisible(r)&&!sim.ResearchSeen(r))researchReveal.Add(r);
            researchAt=Time.unscaledTime;routeTransitionAt=researchAt;
            planetHover=planetHoverStage=-1;planetTipPlaced=false;
            if(reduceMotion)FinishResearchReveal();else OrbitSfx.Play("tick",.4f);
        }
        void FinishResearchReveal()
        {
            bool changed=false;
            for(int r=0;r<SweepSim.SkillRoutes.Length;r++)if(sim.ResearchVisible(r))changed|=sim.MarkResearchSeen(r);
            researchReveal.Clear();researchTour=false;
            if(changed)game.Save();
        }
        bool ResearchNodeShown(int route,int row,int count)
        {
            if(!researchReveal.Contains(route)||reduceMotion)return true;
            return Time.unscaledTime-researchAt>=.28f+row*(1.05f/Mathf.Max(1,count-1));
        }
        float ResearchNodeProgress(int route,int row,int count)
        {
            if(!researchReveal.Contains(route)||reduceMotion)return 1;
            float start=.28f+row*(1.05f/Mathf.Max(1,count-1));
            return Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.unscaledTime-researchAt-start)/.18f));
        }
        void ResearchHeading(Rect rect)
        {
            string message;
            if(researchReveal.Count>0)
            {
                var names=new List<string>();foreach(int route in researchReveal)names.Add(sim.RouteName(route));
                message=UiText("새 연구 · ","New research · ")+string.Join(" / ",names);
            }
            else message=researchTabs.Count==0?UiText("지구 · 기본 정비","Earth · Basic upgrades"):UiText("발견한 장비","Discovered equipment");
            Lbl(rect,Fit(message,12,rect.width,routeText,10),routeText);
        }
        void DrawFirstResearch(Rect area)
        {
            CastBox(area,new Color(.035f,.055f,.079f));
            Frame(area,new Color(.29f,.40f,.47f),1);
            Vector2 p=new Vector2(area.center.x,area.center.y-40);
            RouteEquipment(p,10,routeColors[10]);
            Lbl(new Rect(area.x+12,p.y+38,area.width-24,30),UiText("현재 장비 · ","Equipped · ")+(sim.Ship==0?UiText("기본 빔","Basic beam"):sim.Ship==1?UiText("미사일","Missile"):UiText("작살","Harpoon")),new GUIStyle(routeText){alignment=TextAnchor.MiddleCenter});
            Lbl(new Rect(area.x+12,p.y+76,area.width-24,45),UiText("새 장비는 탐사하며 발견합니다.","Discover new equipment as you explore."),new GUIStyle(routeTiny){alignment=TextAnchor.MiddleCenter,wordWrap=true});
        }
    }
}
