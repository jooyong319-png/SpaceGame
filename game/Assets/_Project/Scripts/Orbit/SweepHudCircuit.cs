using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        RadialCircuit circuit;
        Dictionary<int,Vector2> circuitPoints => circuit.Points;
        Dictionary<int,Vector2[]> circuitWires => circuit.Wires;
        Dictionary<int,int> circuitParents => circuit.Parents;
        readonly HashSet<int> circuitVisible=new HashSet<int>();
        readonly Dictionary<int,float> circuitAppeared=new Dictionary<int,float>();
        SweepState circuitState;int circuitShip=-1,circuitSelected=-1,circuitFocusNext=-1;
        bool circuitReady,circuitDragging,circuitDragArmed;
        Vector2 circuitPan,circuitPanGoal,circuitOrigin,circuitMouse;
        const float CircuitStartZoom=1.5f;
        float circuitZoom=CircuitStartZoom,circuitZoomGoal=CircuitStartZoom,circuitPanAt,circuitFocusAfter;
        readonly Dictionary<int,Rect> circuitPriceRects=new Dictionary<int,Rect>();
        Rect circuitTopClip,circuitBottomClip,circuitBoardBounds;
        bool circuitBoardInitialized;float circuitBoardAt;
        static Rect CircuitSquare(Vector2 p,float size=24)=>new Rect(p.x-size/2,p.y-size/2,size,size);
        Vector2 CircuitScreen(Vector2 p)=>circuitOrigin+circuitPan+p*circuitZoom;
        Rect CircuitScreen(Rect r)=>new Rect(CircuitScreen(r.position),r.size*circuitZoom);
        bool CircuitOnCanvas(Rect r)=>planetArea.Contains(r.min)&&planetArea.Contains(r.max)&&!BehindChat(r);
        Rect circuitChatGuard;
        bool circuitChatVisible;
        bool BehindChat(Rect r) => circuitChatVisible && r.Overlaps(circuitChatGuard);
        Rect CircuitPriceBox(Rect node) => new Rect(node.center.x-18*circuitZoom,node.yMax+circuitZoom,36*circuitZoom,10*circuitZoom);
        int CoveredUpgrade(out int affordable,out Rect area)
        {
            affordable=0; area=default;
            int choice=-1,best=-1;
            if(!circuitChatVisible)return -1;
            foreach(int key in circuitVisible)
            {
                var node=CircuitSquare(CircuitScreen(circuitPoints[key]),24*circuitZoom);
                if(!node.Overlaps(planetArea))continue;
                var price=CircuitPriceBox(node);
                bool covered=BehindChat(node);
                if(!covered&&(circuitZoom<.65f||!BehindChat(price)))continue;
                var n=planetLayout.byStage[key];
                bool next=CircuitStepState(n)==2;
                if(!covered&&!next)continue;
                bool can=next && sim.State(n.stat)==NodeSt.Can;
                if(can)affordable++;
                int rank=can?2:next?1:0;
                if(rank<best || rank==best && key>=choice)continue;
                best=rank; choice=key;
                // Keep the cost and the bracket around the node clear of the panel as well.
                area=CircuitSquare(node.center,36*circuitZoom);
                if(next)area.yMax=price.yMax+3*circuitZoom;
            }
            return choice;
        }
        void RevealCoveredUpgrade(int key,Rect area)
        {
            circuitFocusNext=-1;
            CircuitExpose(area);
            chatFocusKey=key;
            chatFocusUntil=Time.unscaledTime+2.5f;
        }
        void CircuitExpose(Rect rect)
        {
            // A shallow vertical nudge keeps the chain in view without panning across the whole chat.
            if (BehindChat(rect) && rect.xMin >= planetArea.x && rect.xMax <= planetArea.xMax)
            {
                float up = rect.yMax - circuitChatGuard.yMin + 8;
                if (up < circuitChatGuard.xMax - rect.xMin + 8 && rect.yMin - up > planetArea.yMin)
                {
                    circuitPanGoal = circuitPan - Vector2.up * up;
                    planetTipPlaced = false;
                    return;
                }
            }
            var safe=new Rect(circuitBottomClip.x+8,planetArea.y+12,circuitBottomClip.width-16,planetArea.height-24);
            var target=new Vector2(Mathf.Clamp(rect.center.x,safe.x+rect.width/2,safe.xMax-rect.width/2),Mathf.Clamp(rect.center.y,safe.y+rect.height/2,safe.yMax-rect.height/2));
            circuitPanGoal=circuitPan+target-rect.center;planetTipPlaced=false;
        }

        // The November tree shows the next stage plus one dim silhouette beyond it.
        bool CircuitStepReady(PlanetSkillLayout.Node n)
        {
            int route=SweepSim.SkillRoute(n.stat);
            if(route>=0&&!sim.ResearchVisible(route))return false;
            if(sim.SkillLevel(n.stat)>=n.level)return true;
            if(sim.S.lv[n.stat]<n.from)return false;
            if(route<0)return n.zone<=sim.ZoneOpen&&sim.AutoReady(n.stat);
            var previous=sim.PreviousRouteStep(n.stat,n.level);
            return previous==null||sim.S.lv[previous.stat]>=previous.level;
        }
        int CircuitStepState(PlanetSkillLayout.Node n)
        {
            if(sim.SkillLevel(n.stat)>=n.level)return 3;
            int route=SweepSim.SkillRoute(n.stat);
            if(route>=0&&!sim.ResearchVisible(route))return 0;
            if(route<0&&n.zone>sim.ZoneOpen)return 0;
            if(CircuitStepReady(n))return 2;
            if(circuitParents.TryGetValue(n.key,out int parent)&&parent>=0)
            {
                var previous=planetLayout.byStage[parent];
                if(sim.S.lv[previous.stat]<previous.level&&CircuitStepReady(previous))return 1;
            }
            return 0;
        }
        bool CircuitStepVisible(PlanetSkillLayout.Node n)=>CircuitStepState(n)>0;
        void CircuitDashes(Vector2 a,Vector2 b,Color ink,float width,float dash)
        {
            float distance=Vector2.Distance(a,b);var direction=(b-a).normalized;
            for(float d=0;d<distance;d+=dash*2)PlanetWire(a+direction*d,a+direction*Mathf.Min(distance,d+dash),ink,false,width);
        }
        void CircuitSilhouetteFrame(Rect r,Color ink)
        {
            float dash=Mathf.Max(3,3*circuitZoom),width=Mathf.Max(1,.7f*circuitZoom);
            CircuitDashes(r.min,new Vector2(r.xMax,r.y),ink,width,dash);
            CircuitDashes(new Vector2(r.xMax,r.y),r.max,ink,width,dash);
            CircuitDashes(r.max,new Vector2(r.x,r.yMax),ink,width,dash);
            CircuitDashes(new Vector2(r.x,r.yMax),r.min,ink,width,dash);
        }
        readonly Dictionary<int,float> circuitPurchases=new Dictionary<int,float>();
        readonly Dictionary<int,double> circuitSpent=new Dictionary<int,double>();
        readonly Dictionary<int,float> circuitDenied=new Dictionary<int,float>();
        void CircuitPurchaseFx(int key,double spent){circuitPurchases[key]=Time.unscaledTime;circuitSpent[key]=spent;circuitFocusAfter=Time.unscaledTime+(reduceMotion?0:.65f);}
        float CircuitBuyScale(int key)
        {
            if(reduceMotion||!circuitPurchases.TryGetValue(key,out float at))return 1;
            float u=(Time.unscaledTime-at)/.42f;
            if(u<0||u>=1)return 1;
            return u<.3f?Mathf.Lerp(1,.84f,u/.3f):u<.65f?Mathf.Lerp(.84f,1.12f,Mathf.SmoothStep(0,1,(u-.3f)/.35f)):Mathf.Lerp(1.12f,1,(u-.65f)/.35f);
        }
        void CircuitIncomingPulse(Rect clip)
        {
            foreach(var purchase in circuitPurchases)
            {
                float age=Time.unscaledTime-purchase.Value-.72f;
                if(age<0||age>1.35f||!circuitVisible.Contains(purchase.Key)||!circuitWires.TryGetValue(purchase.Key,out var path))continue;
                var ink=CircuitInk(planetLayout.byStage[purchase.Key].stat);
                float total=0;for(int i=1;i<path.Length;i++)total+=Vector2.Distance(path[i-1],path[i]);
                float startDistance=Mathf.Min(12,total*.25f),endDistance=Mathf.Max(startDistance,total-12);
                float head=Mathf.Lerp(startDistance,endDistance,Mathf.Clamp01(age/1f)),tail=Mathf.Max(startDistance,head-12),travel=0,alpha=1-Mathf.Clamp01((age-1f)/.35f);
                for(int i=1;i<path.Length;i++)
                {
                    float length=Vector2.Distance(path[i-1],path[i]);if(length<.01f)continue;
                    float start=Mathf.Max(tail,travel),end=Mathf.Min(head,travel+length);
                    if(end>start)
                    {
                        var a=CircuitScreen(Vector2.Lerp(path[i-1],path[i],(start-travel)/length))-clip.position;
                        var b=CircuitScreen(Vector2.Lerp(path[i-1],path[i],(end-travel)/length))-clip.position;
                        PlanetWire(a,b,new Color(ink.r,ink.g,ink.b,alpha),false,Mathf.Max(2,2.5f*circuitZoom));
                        if(end>=head-.01f)CastBox(CircuitSquare(b,Mathf.Max(3,3*circuitZoom)),new Color(1,1,1,alpha));
                    }
                    travel+=length;
                }
            }
        }
        void CircuitPurchaseFlows(Rect clip)
        {
            if(reduceMotion)return;
            CircuitIncomingPulse(clip);
            foreach(int key in circuitVisible)
            {
                Color flowInk=CircuitInk(planetLayout.byStage[key].stat);
                int parent=circuitParents[key];
                if(parent<0||!circuitPurchases.TryGetValue(parent,out float at)||CircuitStepState(planetLayout.byStage[key])!=2)continue;
                int sibling=0;foreach(int other in circuitVisible)if(other<key&&circuitParents[other]==parent&&CircuitStepState(planetLayout.byStage[other])==2)sibling++;
                float age=Time.unscaledTime-at-.72f-.10f*sibling;if(age<0||age>1.35f)continue;
                var path=circuitWires[key];float total=0;
                for(int i=1;i<path.Length;i++)total+=Vector2.Distance(path[i-1],path[i]);
                float u=Mathf.Clamp01(age/1f);
                float startDistance=Mathf.Min(12,total*.25f),endDistance=Mathf.Max(startDistance,total-12);
                float head=Mathf.Lerp(startDistance,endDistance,u),tail=Mathf.Max(startDistance,head-12),travel=0,alpha=age>1f?1-(age-1f)/.35f:1;
                for(int i=1;i<path.Length;i++)
                {
                    float length=Vector2.Distance(path[i-1],path[i]);if(length<.01f)continue;
                    float start=Mathf.Max(tail,travel),end=Mathf.Min(head,travel+length);
                    if(end>start)
                    {
                        var a=Vector2.Lerp(path[i-1],path[i],(start-travel)/length);var b=Vector2.Lerp(path[i-1],path[i],(end-travel)/length);
                        PlanetWire(CircuitScreen(a)-clip.position,CircuitScreen(b)-clip.position,new Color(flowInk.r,flowInk.g,flowInk.b,alpha),false,Mathf.Max(2,2.5f*circuitZoom));
                        if(end>=head-.01f)CastBox(CircuitSquare(CircuitScreen(b)-clip.position,Mathf.Max(3,3*circuitZoom)),new Color(1,1,1,alpha));
                    }
                    travel+=length;
                }
                if(age>=1f)
                {
                    float t=(age-1f)/.35f;var p=CircuitScreen(circuitPoints[key])-clip.position;
                    Frame(CircuitSquare(p,24*(1.1f+t)*circuitZoom),new Color(flowInk.r,flowInk.g,flowInk.b,.8f*(1-t)),1.5f);
                }
            }
        }
        void BuildCircuit()
        {
            if (circuitState == sim.S && circuitShip == sim.Ship && circuit != null) return;
            if (circuit == null || circuitShip != sim.Ship) circuit = new RadialCircuit(sim);
            circuitState = sim.S;
            circuitShip = sim.Ship;
            circuitPan = circuitPanGoal = Vector2.zero;
            circuitZoom = circuitZoomGoal = CircuitStartZoom;
            circuitVisible.Clear();
            circuitAppeared.Clear();
            guideKey=-1;
            circuitPurchases.Clear();
            circuitSpent.Clear();
            circuitDenied.Clear();
            circuitBoardInitialized = circuitReady = false;
            circuitSelected = circuitFocusNext = -1;
        }

        void RefreshCircuitVisibility()
        {
            var next=new HashSet<int>();
            foreach(int key in circuitPoints.Keys)
            {
                var n=planetLayout.byStage[key];if(!CircuitStepVisible(n))continue;
                int route=SweepSim.SkillRoute(n.stat);
                if(route>=0&&researchTour&&!sim.ResearchSeen(route)&&!researchReveal.Contains(route))continue;
                if(route>=0&&!ResearchNodeShown(route,0,1))continue;
                next.Add(key);
                if(!circuitVisible.Contains(key))circuitAppeared[key]=circuitReady?Time.unscaledTime:-10;
            }
            circuitVisible.Clear();foreach(int key in next)circuitVisible.Add(key);circuitReady=true;
            if(circuitFocusNext>=0&&Time.unscaledTime>=circuitFocusAfter)
            {
                foreach(int key in next)if(circuitParents[key]==circuitFocusNext)
                {
                    var rect=CircuitSquare(CircuitScreen(circuitPoints[key]),36*circuitZoom);
                    rect.yMax+=6*circuitZoom; // include the price below the node
                    if(!CircuitOnCanvas(rect))CircuitExpose(rect);
                }
                circuitFocusNext=-1;
            }
        }
        void CircuitFit(bool reset)
        {
            if(reset){circuitZoomGoal=CircuitStartZoom;circuitPanGoal=Vector2.zero;planetTipPlaced=false;return;}
            var bounds=new Rect(-48,-42,96,84);
            foreach(int key in circuitVisible)
            {
                var r=CircuitSquare(circuitPoints[key],40);bounds=Rect.MinMaxRect(Mathf.Min(bounds.x,r.x),Mathf.Min(bounds.y,r.y),Mathf.Max(bounds.xMax,r.xMax),Mathf.Max(bounds.yMax,r.yMax));
            }
            var safe=new Rect(circuitBottomClip.x,planetArea.y+12,circuitBottomClip.width,planetArea.height-24);
            circuitZoomGoal=Mathf.Clamp(Mathf.Min((safe.width-24)/bounds.width,(safe.height-24)/bounds.height),.4f,1);
            circuitPanGoal=new Vector2(planetArea.center.x,safe.center.y)-circuitOrigin-bounds.center*circuitZoomGoal;planetTipPlaced=false;
        }
        void CircuitInput()
        {
            var e=Event.current;bool inside=planetArea.Contains(circuitMouse)&&(!circuitChatVisible||!paintedSkillChat.Contains(circuitMouse));
            ChatCircuitInput(e);
            if(GUI.enabled&&inside&&e.type==EventType.ScrollWheel)
            {
                float old=circuitZoomGoal;circuitZoomGoal=Mathf.Clamp(old*Mathf.Pow(1.1f,-e.delta.y),.4f,2.8f);
                circuitPanGoal=circuitMouse-circuitOrigin-(circuitMouse-circuitOrigin-circuitPanGoal)*(circuitZoomGoal/old);planetTipPlaced=false;e.Use();
            }
            bool onItem=false;foreach(int key in circuitVisible)
            {
                if(CircuitOnCanvas(CircuitSquare(CircuitScreen(circuitPoints[key]),24*circuitZoom))&&CircuitSquare(CircuitScreen(circuitPoints[key]),28*circuitZoom).Contains(circuitMouse)){onItem=true;break;}
            }
            if(GUI.enabled&&inside&&e.type==EventType.MouseDown&&(e.button==1||e.button==2||e.button==0&&!onItem)){circuitDragArmed=true;e.Use();}
            if(circuitDragArmed&&e.type==EventType.MouseDrag){chatFocusUntil=0;circuitDragging=true;circuitZoomGoal=circuitZoom;circuitPan+=e.delta;circuitPanGoal=circuitPan;planetTipPlaced=false;e.Use();}
            if(circuitDragArmed&&e.type==EventType.MouseUp){circuitDragArmed=circuitDragging=false;e.Use();}
        }
        void DrawCircuitBoard(float left,float right,ref int hover)
        {
            planetArea=new Rect(left+8,90,right-left-16,440);circuitOrigin=new Vector2(planetArea.center.x,285);circuitMouse=Event.current.mousePosition;
            circuitTopClip=new Rect(planetArea.x,planetArea.y,planetArea.width,DockChatRect.y-8-planetArea.y);
            circuitBottomClip=new Rect(DockChatRect.xMax+10,circuitTopClip.yMax,planetArea.xMax-DockChatRect.xMax-10,planetArea.yMax-circuitTopClip.yMax);
            // Reserve only the panel the player saw, including when Key only has no active hint.
            var dock = paintedSkillChat;
            circuitChatVisible = PlanetChatReserved && dock.height > 0 && Time.frameCount-lastChatFrame <= 1;
            circuitChatGuard = new Rect(dock.x-6,dock.y-6,dock.width+12,dock.height+12);
            if (!circuitChatVisible) circuitBottomClip=planetArea;
            BuildCircuit();
            if (CoreRequired) { DrawCorePurchase(); return; }
            RefreshCircuitVisibility();
            if (CoreRevealing)
            {
                DrawCoreReveal();
                // Render the live circuit in the very frame the preview finishes.
                if (CoreRevealing || Event.current.type != EventType.Repaint) return;
            }
            CircuitInput();
            if(Event.current.type==EventType.Repaint)
            {
                float dt=Mathf.Min(.05f,Time.unscaledTime-circuitPanAt);circuitPanAt=Time.unscaledTime;
                float blend=1-Mathf.Exp(-dt*8);
                circuitZoom=reduceMotion?circuitZoomGoal:Mathf.Lerp(circuitZoom,circuitZoomGoal,blend);
                circuitPan=reduceMotion?circuitPanGoal:Vector2.Lerp(circuitPan,circuitPanGoal,blend);
            }
            // Draw continuously under the chat overlay; only interaction excludes the chat rectangle.
            DrawCircuitClip(planetArea,ref hover);
            UpgradeHeading(left,right,hover);
            DrawCircuitPrices();
            DrawCircuitPurchaseOverlays();
            int obscured=CoveredUpgrade(out int affordable,out Rect area);
            if(obscured>=0)
            {
                string message=affordable>0 ? UiText($"가려진 강화 보기 · 구매 가능 {affordable}", $"Show hidden upgrades · {affordable} ready")
                    : UiText("가려진 칸 보기","Show covered node");
                var button=new Rect(left+400,58,affordable>0?263:154,25);
                if(BpBtn(button,Fit(message,14,button.width-12,center),affordable>0))
                    RevealCoveredUpgrade(obscured,area);
            }
            float footerX=left+302;var footer=new Rect(footerX,539,right-footerX-126,24);
            if(researchReveal.Count>0)
            {
                ResearchHeading(footer);if(BpBtn(new Rect(right-118,537,112,28),UiText("바로 보기","Skip reveal"),false))FinishResearchReveal();
            }
            else if(Time.unscaledTime<routeNoticeUntil)Lbl(new Rect(footerX,539,right-footerX-8,24),Fit(routeNotice,11,right-footerX-8,routeTiny,10),routeTiny);
            else if(circuitSelected>=0&&sim.ResearchVisible(circuitSelected))
            {
                Lbl(footer,Fit(sim.RouteName(circuitSelected)+" · "+sim.ResearchRole(circuitSelected),11,footer.width,routeTiny,10),routeTiny);
                var r=new Rect(right-118,537,112,28);routeResetRects[circuitSelected]=r;bool enabled=GUI.enabled;GUI.enabled=enabled&&sim.RouteInvested(circuitSelected)>0;
                if(BpBtn(r,UiText("무료 초기화","Free reset"),false)&&sim.ResetSkillRoute(circuitSelected))
                {game.Save();planetTipPlaced=false;routeNotice=UiText("초기화 · 전액 반환","Reset · Full refund");routeNoticeUntil=Time.unscaledTime+2.5f;}
                GUI.enabled=enabled;
            }
            else Lbl(new Rect(footerX,539,right-footerX-8,24),UiText("클릭: 구매 · 올려두기: 설명 · 휠: 확대 · 빈 곳 드래그: 이동","Click: buy · Hover: details · Wheel: zoom · Drag blank space: pan"),routeTiny);
        }
        Color CircuitInk(int stat)
        {
            int route=SweepSim.SkillRoute(stat);
            if(SweepSim.Nodes[stat].id.StartsWith("auto_",System.StringComparison.Ordinal))return new Color(.36f,.87f,.98f);
            return route>=0&&route<routeColors.Length?routeColors[route]:SweepGame.Amber;
        }
        // Keep the hit target and price clearance identical to regular nodes.
        void DrawCircuitAccent(Rect tile, Color ink)
        {
            float inset = tile.width * .10f;
            Brackets(new Rect(tile.x + inset, tile.y + inset, tile.width - 2*inset, tile.height - 2*inset),
                ink, tile.width * .19f, Mathf.Max(1, tile.width * .052f));
        }

        void DrawCircuitClip(Rect clip,ref int hover)
        {
            GUI.BeginGroup(clip);
            DrawCircuitBlueprint(clip);
            foreach(int key in circuitVisible)
            {
                var n=planetLayout.byStage[key];int route=SweepSim.SkillRoute(n.stat);var ink=sim.SkillLevel(n.stat)>=n.level?CircuitInk(n.stat):Color.Lerp(BpWire,CircuitInk(n.stat),.25f);
                if(CircuitStepState(n)==1)ink.a=.4f;
                float progress=reduceMotion?1:Mathf.Clamp01((Time.unscaledTime-circuitAppeared[key])/.22f);
                var path=circuitWires[key];float length=0;for(int i=1;i<path.Length;i++)length+=Vector2.Distance(path[i-1],path[i]);
                float remaining=length*progress;
                for(int i=1;i<path.Length&&remaining>0;i++)
                {
                    float len=Vector2.Distance(path[i-1],path[i]);if(len<.01f)continue;
                    var end=Vector2.Lerp(path[i-1],path[i],Mathf.Min(1,remaining/len));
                    var a=CircuitScreen(path[i-1])-clip.position;var b=CircuitScreen(end)-clip.position;
                    if(sim.SkillLevel(n.stat)>=n.level)PlanetWire(a,b,ink,false,Mathf.Max(1,1.35f*circuitZoom));
                    else
                    {
                        float distance=Vector2.Distance(a,b),dash=Mathf.Max(2,2.2f*circuitZoom);var direction=(b-a).normalized;
                        for(float d=0;d<distance;d+=dash*2)PlanetWire(a+direction*d,a+direction*Mathf.Min(distance,d+dash),ink,false,Mathf.Max(1,.8f*circuitZoom));
                    }
                    remaining-=len;
                }
            }
            CircuitPurchaseFlows(clip);
            DrawCircuitCpu(clip);
            foreach(int key in circuitVisible)
            {
                var n=planetLayout.byStage[key];int route=SweepSim.SkillRoute(n.stat);var ink=CircuitInk(n.stat);
                var target=CircuitSquare(CircuitScreen(circuitPoints[key]),24*circuitZoom);float buyScale=CircuitBuyScale(key);
                float grow=0;if(!reduceMotion&&circuitPurchases.TryGetValue(key,out float growAt))grow=Mathf.Max(0,1-(Time.unscaledTime-growAt)*3)*3.2727f*circuitZoom;
                var local=CircuitSquare(target.center-clip.position,(target.width+grow)*buyScale);
                if(!reduceMotion&&circuitDenied.TryGetValue(key,out float deniedAt)){float e=Time.unscaledTime-deniedAt;if(e>=0&&e<.32f)local.x+=Mathf.Sin(e*60)*4*(1-e/.32f);}
                int state=CircuitStepState(n);
                bool silhouette=state==1,eligible=CircuitOnCanvas(target),owned=state==3,can=state==2&&sim.State(n.stat)==NodeSt.Can;
                float progress=reduceMotion?1:Mathf.Clamp01((Time.unscaledTime-circuitAppeared[key])/.22f);
                bool hot=GUI.enabled&&!circuitDragging&&eligible&&target.Contains(circuitMouse)&&progress>=1;
                if(target.Overlaps(clip))
                {
                    CastBox(local,owned?Color.Lerp(BpBox,ink,.3f):silhouette?BpBg:BpBox);
                    if(silhouette)CircuitSilhouetteFrame(local,hot?new Color(.42f,.53f,.65f):new Color(.14f,.28f,.44f));
                    else Frame(local,hot?Color.white:owned||can?ink:BpTile,can?2:1);
                    if (!silhouette && circuit.Accents.Contains(key))
                        DrawCircuitAccent(local, owned || can ? Color.Lerp(ink,Color.white,.42f) : Color.Lerp(BpTile,ink,.55f));
                    if(can)
                    {
                        float pulse=reduceMotion?0:.5f+.5f*Mathf.Sin(Time.unscaledTime*4.5f+key*.3f);
                        float gap=(2.7f+1.6f*pulse)*circuitZoom;
                        Brackets(new Rect(local.x-gap,local.y-gap,local.width+gap*2,local.height+gap*2),ink,4.9f*circuitZoom,Mathf.Max(1,1.05f*circuitZoom));
                    }
                    if(circuitPurchases.TryGetValue(key,out float boughtAt))
                    {
                        float age=Time.unscaledTime-boughtAt;
                        float reveal=age-.72f;
                        float afterStamp=reveal>=0&&reveal<.5f?Mathf.Min(reveal/.06f,1)*Mathf.Clamp01((.5f-reveal)/.35f):0;
                        float flash=reduceMotion?0:Mathf.Max(Mathf.Clamp01(1-age/.24f),afterStamp);
                        if(flash>0)
                        {
                            var light=Color.Lerp(ink,Color.white,.85f);
                            CastBox(local,new Color(light.r,light.g,light.b,.8f*flash));
                            Frame(local,new Color(1,1,1,flash),Mathf.Max(2,1.5f*circuitZoom));
                            var halo=new Rect(local.x-2,local.y-2,local.width+4,local.height+4);
                            Frame(halo,new Color(ink.r,ink.g,ink.b,.7f*flash),1);
                        }

                    }
                    GUI.color=owned?Color.Lerp(ink,Color.white,.8f):can?Color.Lerp(ink,Color.white,.65f):silhouette?new Color(.16f,.22f,.30f):new Color(.50f,.57f,.66f);
                    PlanetNodeIcon(local.center,SweepSim.Nodes[n.stat].id,.8f*circuitZoom,local.width*.36f);
                    GUI.color=Color.white;
                    if(planetBought==n.stat&&n.from>=planetBoughtFrom&&owned&&Time.unscaledTime-planetBoughtAt<.5f)Frame(local,new Color(ink.r,ink.g,ink.b,1-(Time.unscaledTime-planetBoughtAt)/.5f),2);
                    if(can && ((chatHover && key==chatSuggestedKey) || (key==chatFocusKey && Time.unscaledTime<chatFocusUntil)))
                    {
                        var mark = new Rect(local.x-4,local.y-4,local.width+8,local.height+8);
                        Frame(mark,new Color(1,.84f,.39f),2);
                    }
                    if(eligible){planetStageRects[key]=target;planetNodeRects[n.stat]=target;if(hot)hover=key;}
                    if(hot&&Bt(new Rect(target.position-clip.position,target.size),GUIContent.none,GUIStyle.none))
                    {
                        circuitSelected=route;if(SweepSim.Nodes[n.stat].id=="auto_pilot"&&sim.AutoUnlocked)game.ToggleAuto();
                        else if(can){int before=sim.S.lv[n.stat];RouteBuy(n);if(sim.S.lv[n.stat]>before)circuitFocusNext=key;}
                        else if(!owned){OrbitSfx.Play("clank",.35f,.05f,0);circuitDenied[key]=Time.unscaledTime;routeNotice=sim.RouteBranchBlocked(n.stat)?UiText("다른 갈래 선택 중 · 무료 초기화로 변경","Other path chosen · reset for free"):silhouette?UiText("앞 칸을 먼저 구매하세요","Buy the previous node first"):sim.State(n.stat)==NodeSt.Poor?UiText("구매 자금이 부족합니다","Not enough credits"):UiText("아직 구매 조건을 충족하지 못했습니다","Requirements not met yet");routeNoticeUntil=Time.unscaledTime+2;}
                    }
                }

            }
            GUI.EndGroup();
        }
        void DrawCircuitPrices()
        {
            circuitPriceRects.Clear();if(circuitZoom<.65f)return;
            foreach(int key in circuitVisible)
            {
                var n=planetLayout.byStage[key];if(CircuitStepState(n)!=2)continue;
                var node=CircuitSquare(CircuitScreen(circuitPoints[key]),24*circuitZoom);
                var r=CircuitPriceBox(node);
                if(!CircuitOnCanvas(r)||!CircuitOnCanvas(node))continue;
                bool overlap=false;
                foreach(int other in circuitVisible)if(other!=key&&r.Overlaps(CircuitSquare(CircuitScreen(circuitPoints[other]),24*circuitZoom))){overlap=true;break;}
                if(overlap)continue;
                bool can=sim.State(n.stat)==NodeSt.Can;
                bool blocked=sim.RouteBranchBlocked(n.stat);
                // Keep the price legible at the opening scale while leaving space for the next tile.
                var style=new GUIStyle(routeCenter){fontSize=Mathf.Max(r.height>=14?11:r.height>=9?9:8,Mathf.RoundToInt(10*circuitZoom*.54545f)),normal={textColor=can?new Color(1,.87f,.58f):new Color(.72f,.79f,.86f)}};
                double amount=sim.StageCost(n.stat,n.from,n.level);
                string price=blocked ? UiText("잠김","Locked") : KNum.Fmt(amount);
                if(!blocked && style.CalcSize(new GUIContent(price)).x>r.width-6)price=RoutePrice(amount);
                float width=Mathf.Min(r.width,Mathf.Ceil(style.CalcSize(new GUIContent(price)).x)+7);
                CastBox(new Rect(Mathf.Round(r.center.x-width*.5f),r.y+1,width,r.height-2),new Color(.019f,.038f,.062f,.94f));
                Lbl(r,Fit(price,style.fontSize,r.width-5,style,8),style);circuitPriceRects[key]=r;
            }
        }
        void DrawCircuitPurchaseOverlays()
        {
            foreach(var pair in circuitPurchases)
            {
                float e=Time.unscaledTime-pair.Value;
                if(e<0||e>.9f||!circuitVisible.Contains(pair.Key)||!circuitPoints.TryGetValue(pair.Key,out var point))continue;
                Color buyInk=CircuitInk(planetLayout.byStage[pair.Key].stat);
                var p=CircuitScreen(point);float z=circuitZoom*.54545f,tile=24*circuitZoom;
                if(e<.55f&&!reduceMotion)
                {
                    var ring=CircuitSquare(p,tile*(1+1.4f*e/.55f));
                    if(CircuitOnCanvas(ring))Frame(ring,new Color(buyInk.r,buyInk.g,buyInk.b,1-e/.55f),1);
                }
                if(e<.7f)
                {
                    float k=Mathf.Clamp01(e/.154f),sc=reduceMotion?1:Mathf.Lerp(1.7f,1,k*k),alpha=e<.154f?k:e>.49f?1-(e-.49f)/.21f:1;
                    float half=40*z*sc;var stamp=CircuitSquare(p,half*2);
                    if(CircuitOnCanvas(CircuitSquare(p,half*2.3f)))
                    {
                        var matrix=GUI.matrix;
                        GUI.matrix=matrix*Matrix4x4.TRS(new Vector3(p.x,p.y,0),Quaternion.Euler(0,0,-9),Vector3.one)*Matrix4x4.TRS(new Vector3(-p.x,-p.y,0),Quaternion.identity,Vector3.one);
                        CastBox(stamp,new Color(.04f,.09f,.15f,.55f*alpha));Frame(stamp,new Color(buyInk.r,buyInk.g,buyInk.b,alpha),Mathf.Max(1.5f,2*z));
                        Lbl(stamp,UiText("승인","APPROVED"),new GUIStyle(routeCenter){fontSize=Mathf.Clamp(Mathf.RoundToInt(12*z*sc),9,26),normal={textColor=new Color(buyInk.r,buyInk.g,buyInk.b,alpha)}});
                        GUI.matrix=matrix;GUI.color=Color.white;
                    }
                }
                if(circuitSpent.TryGetValue(pair.Key,out double spent)&&spent>=1)
                {
                    var amount=new Rect(p.x-60,p.y-tile*.9f-(reduceMotion?0:26*e),120,20);
                    if(CircuitOnCanvas(amount))Lbl(amount,"−"+KNum.Short(spent),new GUIStyle(routeCenter){fontSize=13,normal={textColor=new Color(1,.87f,.58f,Mathf.Clamp01((.9f-e)/.3f))}});
                }
            }
        }
        void DrawCircuitBlueprint(Rect clip)
        {
            CastBox(new Rect(Vector2.zero,clip.size),BpBg);
            var origin=CircuitScreen(Vector2.zero)-clip.position;
            float major=RadialCircuit.Pitch*circuitZoom,minor=major/5;
            if(Event.current.type==EventType.Repaint)
            {
                if(minor>=7)
                {
                    for(float x=origin.x%minor;x<clip.width;x+=minor)CastBox(new Rect(x,0,1,clip.height),new Color(BpMinor.r,BpMinor.g,BpMinor.b,.6f));
                    for(float y=origin.y%minor;y<clip.height;y+=minor)CastBox(new Rect(0,y,clip.width,1),new Color(BpMinor.r,BpMinor.g,BpMinor.b,.6f));
                }
                for(float x=origin.x%major;x<clip.width;x+=major)CastBox(new Rect(x,0,1,clip.height),new Color(BpMajor.r,BpMajor.g,BpMajor.b,.55f));
                for(float y=origin.y%major;y<clip.height;y+=major)CastBox(new Rect(0,y,clip.width,1),new Color(BpMajor.r,BpMajor.g,BpMajor.b,.55f));
            }
            Rect bounds=new Rect(-58,-58,116,116);
            foreach(int key in circuitVisible)
            {
                var r=CircuitSquare(circuitPoints[key],64);
                bounds=Rect.MinMaxRect(Mathf.Min(bounds.x,r.x),Mathf.Min(bounds.y,r.y),Mathf.Max(bounds.xMax,r.xMax),Mathf.Max(bounds.yMax,r.yMax));
            }
            if(CoreRevealing)
            {
                float spread=reduceMotion?1:Ease(coreAge/.85f)*(1-Ease((coreAge-2.38f)/.78f));
                bounds=new Rect(Vector2.Lerp(bounds.position,coreExtent.position,spread),Vector2.Lerp(bounds.size,coreExtent.size,spread));
            }
            if(!circuitBoardInitialized||reduceMotion||CoreRevealing){circuitBoardBounds=bounds;circuitBoardInitialized=true;circuitBoardAt=Time.unscaledTime;}
            else if(Event.current.type==EventType.Repaint)
            {
                float dt=Mathf.Min(.05f,Time.unscaledTime-circuitBoardAt);circuitBoardAt=Time.unscaledTime;
                float amount=1-Mathf.Exp(-dt*2.5f);
                circuitBoardBounds=Rect.MinMaxRect(Mathf.Lerp(circuitBoardBounds.x,bounds.x,amount),Mathf.Lerp(circuitBoardBounds.y,bounds.y,amount),Mathf.Lerp(circuitBoardBounds.xMax,bounds.xMax,amount),Mathf.Lerp(circuitBoardBounds.yMax,bounds.yMax,amount));
            }
            var board=CircuitScreen(circuitBoardBounds);board.position-=clip.position;
            var dark=new Color(.008f,.016f,.03f,.82f);
            float x0=Mathf.Clamp(board.x,0,clip.width),x1=Mathf.Clamp(board.xMax,0,clip.width);
            float y0=Mathf.Clamp(board.y,0,clip.height),y1=Mathf.Clamp(board.yMax,0,clip.height);
            CastBox(new Rect(0,0,clip.width,y0),dark);CastBox(new Rect(0,y1,clip.width,clip.height-y1),dark);
            CastBox(new Rect(0,y0,x0,y1-y0),dark);CastBox(new Rect(x1,y0,clip.width-x1,y1-y0),dark);
            Frame(board,BpEdge*1.5f,1);
        }
        Texture2D circuitCpuOriginal;
        void DrawCircuitCpu(Rect clip, float power = 1f)
        {
            var p = CircuitScreen(Vector2.zero) - clip.position;
            float z = circuitZoom, size = 80 * z;
            var r = CircuitSquare(p, size);
            // The pulse reaches the frame and pins just before the outgoing wires light up.
            var off = new Color(.50f,.54f,.59f);
            float edge = Ease((power - .74f) / .26f);
            var ink = Color.Lerp(off, SweepGame.Amber, edge);
            var pins = Color.Lerp(new Color(.39f,.42f,.46f), new Color(.78f,.62f,.3f), edge);
            float pw=2.72f*z,pl=4.9f*z;
            for(int i=0;i<7;i++)
            {
                float x=r.x+size*(i+1)/8-pw/2,y=r.y+size*(i+1)/8-pw/2;
                CastBox(new Rect(x,r.y-pl,pw,pl),pins);CastBox(new Rect(x,r.yMax,pw,pl),pins);
                CastBox(new Rect(r.x-pl,y,pl,pw),pins);CastBox(new Rect(r.xMax,y,pl,pw),pins);
            }
            var active = Color.Lerp(BpBox, SweepGame.Amber, .3f);
            CastBox(r, power >= 1 ? active : new Color(.16f,.18f,.21f));
            if (power > 0 && power < 1)
            {
                var front = CircuitSquare(p, size * power);
                CastBox(front, active);
                if (flashLv == 0 && front.width > 4 * z) Frame(front, SweepGame.Amber2, 2 * z);
            }
            Frame(r, ink, 1.5f);
            Illuminate(Lens.Die,r,SweepGame.Amber,1,new Vector4(power,0,0,0),clip:new Rect(0,0,clip.width,clip.height));
            var inner = Color.Lerp(off, SweepGame.Amber, Ease((power - .42f) / .22f));
            inner.a = .45f;
            Frame(CircuitSquare(p, size * .56f), inner, 1);
            CastBox(new Rect(r.x+3.3f*z,r.y+3.3f*z,3.3f*z,3.3f*z),ink);
            if(circuitCpuOriginal==null){circuitCpuOriginal=Resources.Load<Texture2D>("circuit_cpu_original");if(circuitCpuOriginal!=null)circuitCpuOriginal.filterMode=FilterMode.Point;}
            GUI.color = Color.Lerp(new Color(.73f,.76f,.80f), new Color(1,.96f,.86f), Ease(power * 3));
            if (circuitCpuOriginal != null) GUI.DrawTexture(CircuitSquare(p, size * .4f), circuitCpuOriginal);
            GUI.color = Color.white;
        }
    }
}
