using System;
using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        int skillRouteTab;
        int routeBoardShip = -1;
        SweepState routeBoardState;
        GUIStyle routeText, routeTiny, routeCenter, routeTitle;
        // Stable equipment identity, independent of tab or column position.
        readonly Color[] routeColors = {
            new Color(.38f,.86f,.71f), new Color(.71f,.55f,.95f), new Color(1,.78f,.35f),
            new Color(.27f,.86f,.88f), new Color(.47f,.65f,1), new Color(1,.54f,.36f),
            new Color(.94f,.65f,.30f), new Color(.62f,.86f,1), new Color(.85f,.59f,.81f),
            new Color(1,.44f,.32f), new Color(.68f,.77f,.91f), new Color(1,.78f,.59f),
            new Color(.28f,.78f,1f)
        };
        float routeTransitionAt=-10;
        readonly Dictionary<int, Rect> routeResetRects = new Dictionary<int, Rect>();
        readonly Dictionary<int, Rect> routeTabRects = new Dictionary<int, Rect>();
        string routeNotice;
        float routeNoticeUntil;

        static string RoutePrice(double value)
        {
            if (Loc.En) return KNum.Fmt(value);
            if (value >= 1e12) return (value / 1e12).ToString("0.##") + "조";
            if (value >= 1e8) return (value / 1e8).ToString("0.##") + "억";
            if (value >= 1e4) return (value / 1e4).ToString("0.##") + "만";
            return value.ToString("0");
        }

        void EnsureRouteBoard()
        {
            if (routeBoardState != sim.S || routeBoardShip != sim.Ship)
            {
                planetLayout = new PlanetSkillLayout(sim, metadataOnly: true);
                planetView = new PlanetMapView { zoom = 1 };
                routeBoardState = sim.S; routeBoardShip = sim.Ship; researchEntry=true;
                planetHover = planetHoverStage = -1; planetTipPlaced = false;
            }
            if (routeText != null) return;
            routeText = new GUIStyle(label) { fontSize = 13, wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset(), alignment = TextAnchor.MiddleLeft };
            routeTiny = new GUIStyle(label) { fontSize = 11, wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset(), alignment = TextAnchor.MiddleLeft };
            routeCenter = new GUIStyle(routeTiny) { alignment = TextAnchor.MiddleCenter };
            routeTitle = new GUIStyle(label) { fontSize = 17, fontStyle = FontStyle.Bold, padding = new RectOffset(), clipping = TextClipping.Overflow };
        }
        void RouteBay()
        {
            if (sim.S.main < 0) { MainChoice(); return; }
            if (OpeningOn) return;
            EnsureRouteBoard();
            if (!CoreRequired && !CoreRevealing) PrepareResearch();
            sim.S.treeIntro = false;
            float left = ox + 12, right = MonRight - 8;
            var all = new Rect(left, 12, right - left, 558);
            EnsureDeckGlyphs();
            MonitorCase(InsetDeck(all,-10));
            KeyPlate(all,BpBg);
            var bar=new Rect(left+5,17,right-left-10,39);
            Recess(bar,DeckDisplay);
            DeckIcon(deckChip,left+27,36,2,ReportMint);
            ReportText(new Rect(left+49,25,236,26),UiText("함선 강화","SHIP UPGRADES"),19,"defff6");
            var gear=SettingsButtonRect();
            var funds=new Rect(gear.x-198,21,189,31);
            KeyPlate(funds,Steel);
            DeckIcon(deckMoney,funds.x+15,36,1,TrinketGold);
            ReportText(new Rect(funds.x+29,26,151,23),UiText("보유 자금  ","CREDITS  ")+KNum.Fmt(sim.S.cash),15,"ffcf76",cost);
            if (DeckKey(new Rect(right-82,21,72,31),UiText("닫기","Close"),null)) GoFlow(2);
            Recess(new Rect(left+5,87,right-left-10,446),DeckDisplay);
            Lamp(left+19,72,ReportMint);
            planetStageRects.Clear(); planetNodeRects.Clear(); routeResetRects.Clear(); routeTabRects.Clear();
            int hover = -1;
            DrawCircuitBoard(left,right,ref hover);
            if(hover!=planetHoverStage){planetHoverStage=hover;planetHover=hover<0?-1:planetLayout.byStage[hover].stat;planetHoverAt=Time.unscaledTime;planetTipPlaced=false;}
            if(planetHover>=0&&GUI.enabled&&!ModalUp&&Time.unscaledTime-planetHoverAt>=.08f&&Event.current.type==EventType.Repaint)
                QueueSkillPreview(planetHover);
            if (planetHover>=0 && GUI.enabled && !ModalUp && Time.unscaledTime-planetHoverAt>=.2f && planetStageRects.TryGetValue(planetHoverStage,out var target))
                DrawRouteTooltip(planetLayout.byStage[planetHoverStage],target);
        }
        string RouteStepTitle(int stat,int stage)
        {
            string name=sim.NodeName(stat);
            return PlanetSkillLayout.StageCount(stat)>1 ? name+" "+stage : name;
        }
        // PixelLab sprites are cached once; tab switches never regenerate artwork.
        static readonly string[] routeArtNames = {
            "drone","blackhole","supernova","laser","railgun","orbital",
            "mine","frost","cluster","heat","harpoon","salvo","missile"
        };
        Texture2D[] routeArt;
        void EnsureRouteArt()
        {
            if(routeArt!=null)return;
            routeArt=new Texture2D[routeArtNames.Length];
            for(int i=0;i<routeArt.Length;i++)
            {
                routeArt[i]=Resources.Load<Texture2D>("route_art/"+routeArtNames[i]);
                if(routeArt[i]!=null)routeArt[i].filterMode=FilterMode.Point;
            }
        }
        void DrawRouteArt(Vector2 center,int index,float size,bool dim=false)
        {
            EnsureRouteArt();
            if(routeArt[index]==null)return;
            var previous=GUI.color;
            GUI.color=dim?new Color(.65f,.65f,.65f,1):Color.white;
            // Snap position and use a whole number of screen pixels per source pixel.
            float screenScale=Mathf.Max(.01f,GUI.matrix.m00);
            float pixelScale=Mathf.Max(1,Mathf.Round(size*screenScale/32));
            float drawSize=32*pixelScale/screenScale;
            float x=Mathf.Round((center.x-drawSize/2)*screenScale)/screenScale;
            float y=Mathf.Round((center.y-drawSize/2)*screenScale)/screenScale;
            GUI.DrawTexture(new Rect(x,y,drawSize,drawSize),routeArt[index],ScaleMode.StretchToFill,true);
            GUI.color=previous;
        }
        void RouteEquipment(Vector2 p,int route,Color color,float size=40)
        {
            int index=route==10?(sim.Ship==0?3:sim.Ship==SweepSim.MissileShip?12:10):route;
            DrawRouteArt(p,index,size);
        }
        void RouteBuy(PlanetSkillLayout.Node node)
        {
            if(sim.S.lv[node.stat]<node.from||sim.S.lv[node.stat]>=node.level||(SweepSim.SkillRoute(node.stat)<0&&node.zone>sim.ZoneOpen))return;
            int before=sim.S.lv[node.stat];double cash=sim.S.cash;
            PlanetPurchase(node.stat);
            if(sim.S.lv[node.stat]>before)
            {
                circuitFocusNext=node.key;CircuitPurchaseFx(node.key,cash-sim.S.cash);
                routeNotice="✓ "+RouteStepTitle(node.stat,node.stage)+UiText(" 구매 완료 · −"," purchased · −")+RoutePrice(cash-sim.S.cash);
                routeNoticeUntil=Time.unscaledTime+2.5f;
            }
            game.Save();
        }
        void DrawRouteTooltip(PlanetSkillLayout.Node node,Rect target)
        {
            float sideSpace=Mathf.Max(target.xMin-planetArea.xMin-12,planetArea.xMax-target.xMax-12);
            float w=Mathf.Clamp(Mathf.Min(300,sideSpace),210,planetArea.width-12), inner=w-32;
            var body=new GUIStyle(routeText){wordWrap=true};
            string desc=sim.SkillStageDescription(node.stat,node.level);
            string before=Val(SweepSim.Nodes[node.stat].id,node.from),after=Val(SweepSim.Nodes[node.stat].id,node.level);
            if(SweepSim.Nodes[node.stat].id=="auto_pilot" && sim.AutoFromBadge)
                before=UiText("자동 조종 배지 장착 중","Autopilot badge equipped");
            string reason;
            var previous=sim.PreviousRouteStep(node.stat,node.level);
            if(SweepSim.Nodes[node.stat].id=="auto_pilot"&&sim.AutoUnlocked)reason="AUTO "+(game.autoMode?"ON":"OFF")+UiText(" · 클릭하여 전환"," · Click to toggle");
            else if(sim.S.lv[node.stat]>=node.level)reason=UiText("습득 완료", "Acquired");
            else if(sim.RouteBranchBlocked(node.stat))reason=UiText("다른 갈래 선택 중 · 무료 초기화로 변경", "Other branch selected · reset for free");
            else if(SweepSim.SkillRoute(node.stat)<0&&node.zone>sim.ZoneOpen)reason=SweepSim.ZoneName[node.zone]+UiText(" 도착 후 구매", " required");
            else if(!sim.AutoReady(node.stat))reason=sim.NodeName(SweepSim.AutoParent(node.stat))+UiText(" 먼저 구매"," required");
            else if(sim.S.lv[node.stat]<node.from)reason=UiText("앞 단계 구매 필요", "Previous stage required");
            else if(previous!=null&&sim.S.lv[previous.stat]<previous.level)reason=RouteStepTitle(previous.stat,previous.stage)+UiText(" 먼저 구매", " required");
            else reason=UiText("구매 ","Buy ")+KNum.Fmt(sim.StageCost(node.stat,node.from,node.level))+(sim.State(node.stat)==NodeSt.Poor?UiText(" · "," · ")+RoutePrice(System.Math.Max(0,sim.StageCost(node.stat,node.from,node.level)-sim.S.cash))+UiText(" 부족"," short"):"");
            if (SweepSim.AwakeningFork(node.stat) &&
                !sim.RouteBranchBlocked(node.stat) && sim.S.lv[node.stat]==0)
                reason=UiText("둘 중 하나 선택 · ","Choose one · ")+reason;
            var statusStyle=new GUIStyle(routeTiny){wordWrap=true};
            float statusHeight=Mathf.Max(23,statusStyle.CalcHeight(new GUIContent(reason),inner));
            float dh=body.CalcHeight(new GUIContent(desc),inner),vh=body.CalcHeight(new GUIContent(before+"\n→ "+after),inner);
            float preview=PreviewKey(node.stat)==null?0:112;
            // Reserve line boxes and padding separately so wrapped copy never touches a divider.
            float textHeight=54+dh+13+vh+16+statusHeight+15;
            preview=Mathf.Min(preview,planetArea.height-8-textHeight-10);
            if(preview<64)preview=0;
            float h=textHeight+(preview>0?preview+10:0);
            float x=target.xMax+10;
            if(x+w>planetArea.xMax)x=target.xMin-w-10;
            x=Mathf.Clamp(x,planetArea.x+4,planetArea.xMax-w-4);
            float y=Mathf.Clamp(target.y,planetArea.y+4,planetArea.yMax-h-4);
            // Keep the originating button exposed even when the tooltip must switch sides.
            if(planetTipPlaced&&Mathf.Abs(planetTipRect.width-w)<1)
            {
                x=Mathf.Clamp(planetTipRect.x,planetArea.x+4,planetArea.xMax-w-4);
                y=Mathf.Clamp(planetTipRect.y,planetArea.y+4,planetArea.yMax-h-4);
            }
            var tip=new Rect(x,y,w,h);
            if(tip.Overlaps(target)){y=target.yMin-h-6;if(y<planetArea.y)y=target.yMax+6;tip.y=Mathf.Clamp(y,planetArea.y,planetArea.yMax-h);}
            if(PlanetChatReserved&&tip.Overlaps(DockChatRect)||tip.Overlaps(target))
            {
                tip.x=planetArea.xMax-w-4;
                if(tip.Overlaps(target))tip.x=PlanetChatReserved?DockChatRect.xMax+10:planetArea.x+4;
            }
            planetTipRect=tip;planetTipPlaced=true;
            Color ink=CircuitInk(node.stat);
            KeyPlate(tip,DeckInk);
            KeyPlate(InsetDeck(tip,1),Color.Lerp(MetalEdge,ink,.58f));
            KeyPlate(InsetDeck(tip,3),DeckDisplay);
            var headBox=new Rect(tip.x+5,tip.y+5,tip.width-10,36);
            KeyPlate(headBox,Color.Lerp(DeckDisplay,ink,.12f));
            MonitorLight(InsetDeck(headBox,3),ink);
            Lamp(headBox.x+12,headBox.center.y,ink);
            float tx=tip.x+16,ty=tip.y+54;
            ReportText(new Rect(tx+14,headBox.y,inner-14,36),RouteStepTitle(node.stat,node.stage),15,"edf9ff",routeText);
            Lbl(new Rect(tx,ty,inner,dh),desc,body);ty+=dh+13;
            if(preview>30){planetSmall=routeTiny;DrawSkillPreview(node.stat,new Rect(tx,ty,inner,preview));ty+=preview+10;}
            Lbl(new Rect(tx,ty,inner,vh),before+"\n→ "+after,body);ty+=vh+16;
            CastBox(new Rect(tx,ty-9,inner,1),MetalEdge);
            Lbl(new Rect(tx,ty,inner,statusHeight),reason,statusStyle);
        }
    }
}
