using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        bool lockerOpen, showDockReport;
        int lockerPage, lockerId;
        float tapeFedAt=-10;
        float lockerSince, lockerActionAt=-5;
        string lockerMessage;
        static readonly Color LockerEdge = new Color(.21f,.33f,.44f);
        static readonly Color LockerBright = new Color(.54f,.86f,1);
        static readonly Color LockerFace = new Color(.095f,.16f,.24f);
        static readonly Color LockerWell = new Color(.063f,.104f,.16f);


        bool LockerButton(Rect r,string text,Color color,bool current=false,bool interact=true,int size=14)
        {
            if(r.height>=36)
            {
                bool amber=current&&color==TrinketGold&&interact&&r.height>38;
                bool hit=DeckKey(r,text,null,current||color==ReportMint,amber,interact);
                if(current&&r.height==38)CastBox(new Rect(r.x+10,r.yMax-6,r.width-20,2),color);
                return hit;
            }
            bool hot=interact&&GUI.enabled&&r.Contains(Event.current.mousePosition);
            var ink=interact?color:new Color(.53f,.61f,.67f);
            CastBox(r,Color.Lerp(LockerWell,ink,current?.19f:hot?.14f:.04f));
            Frame(r,current||hot?ink:LockerEdge,current?2:1);
            ReportText(r,text,size,ColorUtility.ToHtmlStringRGB(ink),center);
            return interact && Bt(r,GUIContent.none,GUIStyle.none);
        }
        bool AtTapeShop => sim.TapeShopOpen && (sim.RecapReady ? castPhase==6 :
            sim.M.won && !EndingFilm && endStage!=2);

        int prizeId=-1,prizeCount;
        float prizeAt;
        int ReadyAward()
        {
            if(!sim.R.over || !sim.HasNewKeepsakes || lockerOpen || settingsOpen || diaryOpen || newsOpen || wipeAsk ||
                (!AtTapeShop && (sim.S.dead || sim.M.won || lobby || flow!=2 || ModalUp || sim.S.main<0 ||
                CockpitBooting || zoomOutT>0 || zoomInT>0 || skillPanelClosing || radioT>0))) return -1;
            int first=-1;
            prizeCount=0;
            for(int i=0;i<SweepSim.Keepsakes.Length;i++)
                if(sim.NewKeepsake(i) && SweepSim.Keepsakes[i].Award)
                {
                    if(first<0)first=i;
                    prizeCount++;
                }
            return first;
        }

        void AwardCard(int id)
        {
            if(prizeId!=id)
            {
                prizeId=id;
                prizeAt=Time.unscaledTime;
                OrbitSfx.Play("supply",.78f);
            }
            float age=Time.unscaledTime-prizeAt;
            float enter=reduceMotion?1:Mathf.SmoothStep(0,1,age/.23f);
            var item=SweepSim.Keepsakes[id];
            var r=new Rect(Mathf.Round(vw/2-228),Mathf.Round(RefH/2-114+12*(1-enter)),456,228);
            CastBox(new Rect(0,0,vw,RefH),new Color(.003f,.01f,.026f,.48f));
            KeyPlate(r,TrinketGold);
            KeyPlate(InsetDeck(r,2),DeckInk);
            var slot=new Rect(r.x+19,r.y+54,104,96);
            KeyPlate(slot,LockerWell);
            MonitorLight(slot,TrinketGold,.45f);
            DrawTrinket(id,InsetDeck(slot,12-5*enter));
            ReportText(new Rect(r.x+20,r.y+12,300,25),UiText("업적 달성   /   새 장식","ACHIEVEMENT   /   NEW DECOR"),14,"ffd683");
            if(prizeCount>1)ReportText(new Rect(r.xMax-150,r.y+12,128,25),UiText("남은 보상 ","Remaining ")+prizeCount,12,"b3d1e3",cost);
            CastBox(new Rect(r.x+18,r.y+42,420,1),MetalEdge);
            Rect Row(float y,float h)=>new Rect(r.x+142,r.y+y,294,h);
            ReportText(Row(52,28),item.Name,20,"ffdf94");
            ReportText(Row(84,29),item.Bonus,15,"7af2ce");
            ReportText(Row(115,30),item.Goal,13,"c1d2e8");
            bool later=LockerButton(new Rect(r.x+20,r.y+168,152,42),UiText("나중에","Later"),Steel);
            bool equip=LockerButton(new Rect(r.x+182,r.y+168,254,42),UiText("바로 장착","Equip now"),TrinketGold,true);
            if(equip && !sim.EquipKeepsake(id,true) && !sim.Wearing(id))return;
            if(!later && !equip)return;
            sim.M.freshKeepsakes &= ~(1L<<id);
            game.Save();
            prizeId=-1;
            OrbitSfx.Play(equip?"buy":"tick",.8f);
        }

        void TapeIcon(float x,float y)
        {
            var tape=new Rect(x,y,42,28);
            KeyPlate(tape,TrinketGold);
            CastBox(new Rect(x+3,y+4,36,15),TrinketBack);
            for(int i=0;i<2;i++){
                var spool=new Rect(x+8+19*i,y+8,7,7);
                CastBox(spool,TrinketGold);
                CastBox(new Rect(spool.x+2,spool.y+2,3,3),TrinketBack);
            }
            CastBox(new Rect(x+10,y+23,22,5),TrinketBack);
        }

        void TapeSettlement(Rect r)
        {
            ReportCard(r,TrinketGold);
            string reason;
            if(sim.M.endless)reason=UiText($"무한 {sim.M.depth}층 도달  ·  5층마다 {SweepSim.TapesPerEndlessBossFloor}개",
                $"Floor {sim.M.depth} reached  ·  {SweepSim.TapesPerEndlessBossFloor} per 5 floors");
            else if(sim.M.won)reason=UiText("관문 12개 돌파  ·  시즌 완주","12 gates cleared  ·  Season complete");
            else if(sim.Frontier==0)reason=sim.S.tapeReward==SweepSim.FirstLossMinimum
                ?UiText("첫 게임 오버 보너스","First game over bonus"):UiText("지구에서 방송 종료","Broadcast ended at Earth");
            else reason=UiText($"이번 회차 관문 {sim.Frontier}개 돌파",$"Gates cleared this season   {sim.Frontier}");
            float mid=r.center.y;
            TapeIcon(r.x+18,mid-14);
            ReportText(new Rect(r.x+78,mid-25,305,26),UiText("원본 테이프  +","Tapes  +")+sim.S.tapeReward,18,"ffcf72");
            ReportText(new Rect(r.x+78,mid+4,305,22),reason,13,"b8cbdf");
            var shop=new Rect(r.xMax-214,mid-22,196,44);
            ReportText(new Rect(r.x+390,mid-17,r.width-630,34),UiText("보유  ","Balance  ")+sim.TapeBalance,16,"eaf4ff",cost);
            if(LockerButton(shop,UiText("장식 구매  ▸","Buy decor  ▸"),TrinketGold,true,AtTapeShop,16))
                OpenLocker();
        }

        void OpenLocker(int id=-1)
        {
            showDockReport=false;
            lockerOpen=true;lockerSince=Time.unscaledTime;
            bool showAward=id>=0?SweepSim.Keepsakes[id].Award:!AtTapeShop &&
                (sim.HasNewKeepsakes || sim.CollectionCount==0 || !HasRegularDecor());
            SelectLockerPage(showAward?1:0);
            if(id>=0)lockerId=id;
            OrbitSfx.Play("tick",.65f);
        }

        void InspectDeck()
        {
            if(flow!=2 || !GUI.enabled || !sim.R.over || sim.WornCount==0 || ModalUp ||
                CoreRequired || CockpitBooting || sim.M.cleanReady || RadioVisible && radioT>0)return;
            var ev=Event.current;
            if(ev.type!=EventType.Repaint && ev.type!=EventType.MouseDown)return;
            int id=DeckItemAt(ev.mousePosition);
            if(id<0)return;
            if(ev.type==EventType.MouseDown){
                if(ev.button==0 && GUIUtility.hotControl==0){ev.Use(); OpenLocker(id);}
                return;
            }
            var item=SweepSim.Keepsakes[id];
            var panel=new Rect(ox+346,179,268,66);
            CastBox(panel,TrinketBack);
            Frame(panel,LockerEdge,1);
            Brackets(panel,item.Award?TrinketGold:LockerBright,8,2);
            ReportText(new Rect(panel.x+12,panel.y+6,244,26),item.Name,16,item.Award?"ffda85":"b6e5ff",center);
            ReportText(new Rect(panel.x+12,panel.y+33,244,24),item.Bonus,14,"8affd0",center);
        }

        void LockerEntry()
        {
            if(sim.S.dead || sim.S.main<0)return;
            if(DeckKey(CollectionKey,UiText("장식함 ","Items ")+sim.WornCount+"/"+SweepSim.Keepsakes.Length,
                deckCrate,sim.HasNewKeepsakes,false,flow==2&&!CoreRequired,sim.HasNewKeepsakes?"NEW":null))
                OpenLocker();
            if(DeckKey(ReportKey,showDockReport?UiText("함선 보기","Ship"):UiText("출동 기록","Report"),deckBars,showDockReport,false,flow==2)){
                showDockReport=!showDockReport;
                OrbitSfx.Play("tick",.5f);
            }
            InspectDeck();
        }

        void CloseLocker()
        {
            lockerOpen=false;
            OrbitSfx.Play("tick",.48f);
        }
        void LockerInput()
        {
            if(!AtTapeShop && (!sim.R.over || sim.S.dead || sim.M.won || lobby || flow!=2 || CastOn))
            {lockerOpen=false;return;}
            var kb=Keyboard.current;
            if(kb==null)return;
            if(kb.escapeKey.wasPressedThisFrame){CloseLocker();return;}
            if(kb.leftArrowKey.wasPressedThisFrame)SelectLockerPage((lockerPage+2)%3);
            if(kb.rightArrowKey.wasPressedThisFrame)SelectLockerPage((lockerPage+1)%3);
        }
        bool HasRegularDecor()
        {
            for(int i=0;i<SweepSim.Keepsakes.Length;i++)
                if(!SweepSim.Keepsakes[i].Award && sim.OwnsKeepsake(i))return true;
            return false;
        }

        // Stable order during an open page. Equipping an item never moves it under the cursor.
        readonly int[] lockerOrder=new int[SweepSim.Keepsakes.Length];
        int lockerLength;
        void ArrangeLocker(int page)
        {
            lockerLength=0;
            for(int bucket=0;bucket<=3;bucket++)
                for(int id=0;id<SweepSim.Keepsakes.Length;id++)
                {
                    var item=SweepSim.Keepsakes[id];
                    if(item.Award!=(page==1))continue;
                    bool own=sim.OwnsKeepsake(id);
                    int rank=AtTapeShop && page==0 ? (own?2:item.price<=sim.TapeBalance?0:1)
                        : sim.NewKeepsake(id)?0:own&&!sim.Wearing(id)?1:own?2:3;
                    if(rank==bucket)lockerOrder[lockerLength++]=id;
                }
        }
        void SelectLockerPage(int page)
        {
            lockerPage=page;lockerActionAt=-5;
            if(page==2)return;
            ArrangeLocker(page);
            lockerId=lockerOrder[0];
            if(!AtTapeShop && page==1 && sim.CollectionCount==0)
                lockerId=16; // First sortie: Ko's plant.
        }
        void LockerChanged(bool ok,string notice,bool purchase=false)
        {
            if(!ok)return;
            lockerActionAt=Time.unscaledTime;lockerMessage=notice;
            game.Save();
            OrbitSfx.Play(purchase?"buy":"tick",.75f);
            if(purchase){tapeFedAt=Time.unscaledTime;OrbitSfx.Play("coin",.5f,.04f);}
        }
        void DrawLocker()
        {
            bool shopping=AtTapeShop;
            if(shopping)CastFill(TrinketBack);
            else if(Event.current.type==EventType.Repaint){
                bool was=GUI.enabled;
                GUI.enabled=false;Cockpit();GUI.enabled=was;
            }
            CastBox(new Rect(0,0,vw,RefH),new Color(0,.01f,.03f,.78f));
            float t=reduceMotion?1:Mathf.Clamp01((Time.unscaledTime-lockerSince)*7);
            float y=Mathf.Round(16+14*(1-t)*(1-t));
            Rect Box(float x,float top,float w,float h)=>new Rect(ox+x,y+top,w,h);
            var outer=Box(10,0,940,568);
            MonitorCase(outer);
            EnsureDeckGlyphs();
            DeckIcon(deckCrate,ox+52,y+34,2,DeckBlue);
            var slot=Box(457,17,193,35);
            Recess(slot,DeckDisplay);
            TapeReader(slot);
            ReportText(Box(71,16,192,36),shopping?UiText("정산  /  장식함","Decor collection"):UiText("조종석 장식함","Cockpit collection"),21,"edf7ff",center);
            ReportText(Box(270,16,180,36),UiText("장착 ","Worn ")+sim.WornCount+UiText("   /   보유 ","   /   Owned ")+sim.CollectionCount,14,"83e9c9",center);
            ReportText(Box(515,16,130,36),UiText("원본 테이프   ","Tapes   ")+sim.TapeBalance,16,"ffce71",center);
            if(LockerButton(Box(661,16,139,36),UiText("모두 장착","Equip all"),ReportMint,false,sim.WornCount<sim.CollectionCount))
                LockerChanged(sim.WearCollection(),UiText("보유 장식 전부 장착","All items equipped"));
            if(LockerButton(Box(812,16,113,36),UiText("닫기   ESC","Close   ESC"),LockerBright)) {CloseLocker();return;}
            string[] tabs={shopping?UiText("장식 구매","Buy decor"):UiText("일반 장식","Collection"),UiText("업적 보상","Achievements")+(sim.HasNewKeepsakes?"  NEW":""),UiText("적용 효과","Active bonuses")};
            for(int i=0;i<3;i++)
                if(LockerButton(Box(32+i*196,60,190,38),tabs[i],i==1?TrinketGold:LockerBright,lockerPage==i)){
                    SelectLockerPage(i);OrbitSfx.Play("tick",.55f);
                }
            if(lockerPage==2) EffectList(Box(32,111,582,405));
            else LockerGrid(Box(32,111,582,405));
            var info=Box(629,60,296,456);
            Recess(info,DeckDisplay);
            if(lockerPage==2)EquippedSummary(info);else LockerItem(info);
            var status=Box(32,522,893,31);
            string hint=lockerPage==0?(shopping
                ? UiText("구매한 장식은 바로 장착됩니다. 남은 테이프와 장식은 다음 회차에도 유지됩니다.","Purchases are equipped immediately. Unspent tapes and items carry over.")
                : UiText("게임 오버와 엔딩 정산에서만 장식을 살 수 있습니다. 보유한 장식은 여기서 장착하세요.","Buy items at game over or the ending. Equip your collection here.")):
                lockerPage==1?UiText("조건을 충족하면 보관함에 들어옵니다. 테이프를 쓰지 않고 장착할 수 있습니다.","Rewards go to storage automatically. Equip them for free."):
                UiText("같은 종류의 효과는 더해집니다. 보관한 장식의 효과는 제외됩니다.","Bonuses add together. Stored items do not contribute.");
            bool recent=Time.unscaledTime-lockerActionAt<1.7f;
            ReportText(status,recent?lockerMessage:hint,13,recent?"83f6c8":"a9c4da",center);
        }

        void TapeReader(Rect r)
        {
            if(Event.current.type!=EventType.Repaint)return;
            float age=Time.unscaledTime-tapeFedAt;
            float slide=reduceMotion||age>.85f?0:age<.44f?Ease(age/.44f):1-Ease((age-.56f)/.29f);
            var opening=new Rect(r.x+7,r.y+4,46,26);
            GUI.BeginGroup(opening);
            TapeIcon(2,1+Mathf.Round(28*slide));
            GUI.EndGroup();
            CastBox(new Rect(opening.x-1,opening.yMax-2,48,3),DeckInk);
            CastBox(new Rect(opening.x,opening.yMax+1,46,1),slide>.5f?ReportMint:MetalEdge);
        }

        // Render the actual fitting with the rest of the player's collection. Never mutate ownership.
        bool previewingMount;
        void PlacementPreview(Rect r,int id)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var target=AutoBadgeRect.center;
            if(id==28||id==29)target=PhotoRect(id).center;
            if(id==30)target=PinRect.center;
            if(id==31)target=new Vector2(ox+480,60);
            for(int i=0;i<DeskPositions.Length;i++)if(DeskPositions[i].id==id)target=DeskRect(i).center;
            for(int i=0;i<DecalPositions.Length;i++)if(DecalPositions[i].id==id)target=DecalRect(i).center;
            foreach(var p in PendantPositions)if(p.id==id)target=CharmRect(id,ox+p.x,p.y,p.h).center;
            float x=Mathf.Round(Mathf.Clamp(target.x-r.width*.5f,ox,ox+960-r.width));
            float y=Mathf.Round(Mathf.Clamp(target.y-r.height*.5f,0,RefH-r.height));
            GUI.BeginGroup(r);
            GUI.BeginGroup(new Rect(-x,-y,vw,RefH));
            CastBox(new Rect(x,y,r.width,r.height),new Color(.01f,.024f,.065f));
            for(int i=0;i<58;i++)
                CastBox(new Rect(x+(i*59)%263,y+(i*i*7+23)%133,2,2),i%4==0?MetalEdge:Steel);
            var planet=PlanetArt.Icon(sim.DisplayOrbit);
            GUI.color=new Color(.48f,.56f,.73f);
            if(planet!=null)GUI.DrawTextureWithTexCoords(new Rect(ox+380,126,200,200),planet.texture,SprUV(planet));
            GUI.color=Color.white;
            previewingMount=true;
            try { DrawDeckArt(id); }
            finally { previewingMount=false; GUI.EndGroup(); GUI.EndGroup(); }
            MonitorLight(r,LockerBright,0,.68f);
        }

        void LockerGrid(Rect area)
        {
            bool awards=lockerPage==1;
            bool shopping=AtTapeShop;
            if(lockerLength==0 || SweepSim.Keepsakes[lockerOrder[0]].Award!=awards)
                ArrangeLocker(lockerPage);
            int col=awards?5:4,rows=awards?4:3;
            // Three rows of standard trinkets plus a wide slot for the winged badge.
            const float badgeRow=72;
            float w=Mathf.Floor((area.width+6)/col),h=Mathf.Floor((area.height+6-(awards?0:badgeRow))/rows);
            int k=0;
            for(int slot=0;slot<lockerLength;slot++){
                int id=lockerOrder[slot];
                var item=SweepSim.Keepsakes[id];
                bool own=sim.OwnsKeepsake(id),on=sim.Wearing(id),selected=id==lockerId;
                bool badge=id==SweepSim.AutoBadgeId;
                var r=badge ? new Rect(area.x,area.yMax-badgeRow+6,area.width,badgeRow-6)
                            : new Rect(area.x+(k%col)*w,area.y+(k/col)*h,w-6,h-6);
                if(!badge)k++;
                bool hot=r.Contains(Event.current.mousePosition);
                bool hook=id>=4&&id<=7||id>=20&&id<=23;
                var bg=selected?new Color(.215f,.157f,.09f):hot?new Color(.088f,.19f,.255f):DeckDisplay;
                KeyPlate(r,selected?TrinketGold:hot?LockerBright:Steel);
                KeyPlate(InsetDeck(r,2),bg);
                if (selected || hot)
                    MonitorLight(InsetDeck(r,4),selected?TrinketGold:LockerBright,selected?.64f:.2f);
                if(on||sim.NewKeepsake(id))Lamp(r.x+12,r.y+12,on?ReportMint:TrinketGold);
                if(!badge)
                {
                    float shelf=r.yMax-25;
                    CastBox(new Rect(r.x+4,shelf,r.width-8,3),selected?TrinketGold:MetalEdge);
                    CastBox(new Rect(r.x+4,shelf+3,r.width-8,1),DeckInk);
                    if(hook)
                    {
                        CastBox(new Rect(r.center.x-6,r.y+4,12,3),MetalEdge);
                        CastBox(new Rect(r.center.x-1,r.y+7,2,17),new Color(.65f,.55f,.4f));
                    }
                    else if(id<4||id>=12&&id<20){
                        CastBox(new Rect(r.center.x-24,shelf-3,48,3),new Color(.01f,.02f,.03f));
                    }
                }
                string flag=on?UiText("장착 중","Worn"):sim.NewKeepsake(id)?"NEW":own?UiText("보유","Owned"):
                    awards?UiText("미달성","Locked"):!shopping?UiText("미보유","Not owned"):UiText("테이프 ","Tapes ")+item.price;
                bool affordable=shopping && !awards && !own && item.price<=sim.TapeBalance;
                string ink=on?"7eecca":sim.NewKeepsake(id)||affordable?"ffcc72":"abbfd3";
                if(badge){
                    DrawTrinket(id,new Rect(r.x+12,r.y+3,104,60));
                    ReportText(new Rect(r.x+128,r.y+8,275,25),item.Name,16,selected?"ffdd93":"d5e8f6");
                    ReportText(new Rect(r.x+128,r.y+34,275,22),item.Bonus,13,"93e3cf");
                    ReportText(new Rect(r.xMax-151,r.y+18,133,30),flag,14,ink,cost);
                }else{
                    ReportText(new Rect(r.x+9,r.y+5,r.width-18,17),flag,11,ink,cost);
                    var art=new Rect(r.x+9,r.y+22,r.width-18,r.height-49);
                    if(awards&&!own)GUI.color=new Color(.28f,.34f,.44f);
                    if(hook){
                        float offset=TrinketCrop[id].hook-TrinketCrop[id].x+.5f-TrinketCrop[id].w*.5f;
                        art.x-=Mathf.Round(offset*art.height/TrinketCrop[id].h);
                        MountedDecor(id,art,Swing(id,Time.unscaledTime));
                    }
                    else DrawTrinket(id,art);
                    GUI.color=Color.white;
                    if(awards&&!own&&id>=28)CastBox(art,new Color(.03f,.07f,.12f,.54f));
                    ReportText(new Rect(r.x+2,r.yMax-21,r.width-4,18),item.Name,Loc.En ? 12 : 13,selected?"ffdd93":"d5e8f6",center);
                }
                if(Bt(r,GUIContent.none,GUIStyle.none)){
                    lockerId=id;lockerActionAt=-5;OrbitSfx.Play("tick",.46f);
                    if(sim.NewKeepsake(id)){sim.M.freshKeepsakes&=~(1L<<id);game.Save();}
                }
            }
        }
        void LockerItem(Rect r)
        {
            int id=lockerId;
            var item=SweepSim.Keepsakes[id];
            bool own=sim.OwnsKeepsake(id),on=sim.Wearing(id);
            Rect B(float top,float h)=>new Rect(r.x+15,r.y+top,r.width-30,h);
            ReportText(B(12,25),item.Award?UiText("업적 전용","Achievement only"):UiText("테이프 전용","Tapes only"),14,item.Award?"ffcf7e":"8edbfc",center);
            var stage=B(47,134);
            if(item.Award&&!own)
            {
                KeyPlate(stage,LockerWell);
                GUI.color=new Color(.38f,.44f,.56f);
                DrawTrinket(id,InsetDeck(stage,17));
                GUI.color=Color.white;
            }
            else PlacementPreview(stage,id);
            Brackets(stage,LockerBright,11,2);
            ReportText(B(194,31),item.Name,20,"ffde97",center);
            ReportText(B(232,29),item.Bonus,16,"7ef4c5",center);
            CastBox(B(276,1),LockerEdge);
            ReportText(B(291,22),item.Award?UiText("획득 조건","Requirement"):UiText("가격","Price"),12,"92aec2",center);
            ReportText(B(315,28),item.Award?item.Goal:UiText("원본 테이프 ","Tapes  ")+item.price,14,"e0edf5",center);
            ReportText(B(351,24),on?UiText("효과 적용 중","Bonus active"):own?UiText("보관 중","In storage"):
                item.Award?UiText("미달성","Not earned"):AtTapeShop && sim.TapeBalance>=item.price
                    ?UiText($"구매 후 잔액   {sim.TapeBalance-item.price}개",$"Balance after purchase   {sim.TapeBalance-item.price}")
                    :AtTapeShop?UiText("테이프 부족","Not enough tapes"):UiText("게임 오버 · 엔딩 정산 전용","Game over or ending only"),12,"9fbed4",center);
            if(own){
                if(LockerButton(B(392,46),on?UiText("보관하기","Store"):UiText("장착하기","Equip"),on?LockerBright:ReportMint,!on,true,16))
                    LockerChanged(sim.EquipKeepsake(id,!on),item.Name+(on?UiText(" 보관 완료"," stored"):UiText(" 장착 완료"," equipped")));
            }else if(item.Award) LockerButton(B(392,46),UiText("업적 달성 시 자동 획득","Earned automatically"),LockerEdge,false,false);
            else if(!AtTapeShop) LockerButton(B(392,46),UiText("정산 때 구매 가능","Available at settlement"),LockerEdge,false,false);
            else{
                bool can=sim.TapeBalance>=item.price;
                if(LockerButton(B(392,46),can?UiText("구매 후 장착","Buy and equip"):UiText($"테이프 {item.price-sim.TapeBalance}개 부족",$"Need {item.price-sim.TapeBalance} more"),TrinketGold,can,can,16))
                    LockerChanged(sim.BuyKeepsake(id),item.Name+UiText(" 구매 · 장착 완료"," purchased and equipped"),true);
            }
        }
        void EffectList(Rect area)
        {
            int n=0;
            for(int i=0;i<(int)KeepsakeEffect.Count;i++){
                var e=(KeepsakeEffect)i;int value=sim.KeepsakeBonus(e);
                if(value==0)continue;
                var r=new Rect(area.x+n%2*294,area.y+n/2*50,286,43);
                CastBox(r,LockerFace);
                ReportText(new Rect(r.x+14,r.y,r.width-28,r.height),Keepsake.Stat(e,value),15,"83efcc",center);n++;
            }
            if(n==0)ReportText(area,UiText("장착한 장식이 없습니다.","Nothing equipped"),16,"9bb6cd",center);
        }
        void EquippedSummary(Rect r)
        {
            ReportText(new Rect(r.x+14,r.y+13,r.width-28,35),UiText("장착 중   ","Equipped   ")+sim.WornCount,18,"ffdd97",center);
            int count=0;
            for(int i=0;i<SweepSim.Keepsakes.Length;i++)if(sim.Wearing(i)){
                var cell=new Rect(r.x+14+count%5*54,r.y+61+count/5*54,50,50);
                CastBox(cell,TrinketBack);
                DrawTrinket(i,new Rect(cell.x+5,cell.y+5,40,40));count++;
            }
        }
    }
}
