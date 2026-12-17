using UnityEngine;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        // Match the cut in the tape to the crash and the next employee on either side.
        void DeletedFrames(float age)
        {
            bool proof=age>=CutProof;
            if (age<UndoEdit || proof)
            {
                Tile(0,0,916,322,0x111623);
                for (int i=0;i<6;i++) Tile(0,i*66,916,3,0x202f41);
                ShotLabel(56,17,226,proof?UiText("복원된 원본","RESTORED"):UiText("방송 다시보기","ON AIR   /   REPLAY"),!proof);
                float x=proof ? 458 : 166+274*Shot(age,.24f,1.46f);
                Tile(0,71,916,194,0x080c16);
                for(int i=0;i<37;i++)
                {
                    Tile(i*25,81,14,7,0x797367);
                    Tile(i*25,248,14,7,0x797367);
                }
                for(int i=0;i<3;i++)
                {
                    float left=33+i*288;
                    GUI.BeginGroup(new Rect(left,96,274,144));
                    try
                    {
                        if (i==0)
                        {
                            FilmWorld(0,33,130,203);
                            Still("gate/gate_0",160,68,119);
                        }
                        if (i==1)
                        {
                            if (proof) Still("gate/gate_0",55,76,302);
                            CastBox(new Rect(0,0,274,144),new Color(.44f,.09f,.08f,proof?.36f:.27f));
                            if (!proof) ReportText(new Rect(0,45,274,56),UiText("삭제됨","CUT"),25,"ff8467",center);
                            Brackets(new Rect(0,0,274,144),SeoInk(0xf58568),20,3);
                        }
                        if(i==2)
                        {
                            Tile(0,0,274,144,0x162d3b);
                            FilmCapsule(137,98,97,1,3);
                        }
                        ScanFilm(0,0,274,144);
                    }
                    finally { GUI.EndGroup(); }
                }
                Tile(x-2,61,4,211,0xff9564);
                Tile(x-7,60,14,8,0xff9564);
                Tile(33,284,850,4,0x3f4b5e);
                Tile(321,284,274,4,0xfa8d6f);
                return;
            }
            if(age<CrashContact)
            {
                float rush=Shot(age,UndoEdit,CrashContact-UndoEdit);
                FilmWorld(0,98,305,414);
                // The right rim hits the centre of the cockpit.
                Still("gate/gate_0",458-227*rush*rush,155,87+765*rush*rush);
                for(int i=0;i<24;i++)
                {
                    Tile(128-8*i,13*i,42,13,0x18273a);
                    Tile(746+8*i,13*i,42,13,0x18273a);
                }
                Tile(0,284,916,38,0x162131);
                for(int i=0;i<11;i++) Tile(254+i*38,299,24,6,rush>.64f?0xff7e5eu:0x85c6cdu);
                ShotLabel(77,23,208,UiText("원본   /   #018","ORIGINAL   /   #018"),true);
                FilmNoise(age,.16f);
                return;
            }
            if(age<NextPod)
            {
                float fade=Shot(age,CrashContact,.46f);
                Tile(0,0,916,322,0x080a10);
                if (fade<1)
                {
                    Still("gate/gate_0",231,155,852);
                    CastBox(new Rect(0,0,916,322),new Color(.08f,.01f,.04f,fade));
                    // The glass fractures before the signal rolls off.
                    if (!reduceMotion)
                    {
                        for(int ray=0;ray<11;ray++)
                        {
                            float a=ray*2.4f;
                            for(int j=0;j<13;j++)
                            {
                                float d=(j+1)*12*(.7f+fade);
                                Tile(466+d*Mathf.Cos(a)+3*Mathf.Sin(j*4),159+d*Mathf.Sin(a),
                                    9-j*.43f,6-j*.24f,j%3==0 ? 0xffb371u:0xd38873u);
                            }
                        }
                    }
                    FilmNoise(age,1-fade);
                }
                else
                    Tile(292,160,332,2,0x9e483f);
                return;
            }
            StandbyClose(age-NextPod,"#019",true);
        }

        void RatingsRoom(float age)
        {
            bool approved=age>=GateApproved;
            if (age<Dispatch)
            {
                Tile(0,0,916,322,0x211b2b);
                for(int i=0;i<10;i++) Tile(97*i,0,87,322,0x382536);
                FilmBezel(56,43,305,194);
                KesslerMark(83,126,4,0xea9455);
                ReportText(new Rect(158,70,179,58),"KESSLER",26,"f4af62",center);
                Tile(78,165,262,38,approved ? 0xb83f33u:0x4d2b34u);
                ReportText(new Rect(78,164,262,39),approved ? UiText("추가 배치 승인","ORDER APPROVED"):UiText("관문 배치 대기","AWAITING ORDER"),19,"ffe3b0",center);
                bool talking=age>GateApproved && !reduceMotion && (int)(age*9)%2==0;
                Still(talking?"news/anchor_a1":"news/anchor_a0",467,178,361);
                Tile(0,273,916,49,0x151726);
                Tile(0,272,916,5,0x674451);
                Tile(377,263,164,46,0x384153);
                Tile(386,266,146,37,0x222037);
                int offset=approved?16:0;
                Tile(415,247+offset,88,38-offset,0x882e35);
                Tile(415,247+offset,88,11,approved ? 0xff9b65u:0xd95945u);
                Tile(425,247+offset,61,3,0xffcb8e);
                // The executive reaches across the console as the order goes out.
                float press=Shot(age,GateApproved-.36f,.36f)*(1-Shot(age,GateApproved+.28f,.34f));
                if (press>0)
                {
                    float dx=61*(1-press), dy=6*(1-press);
                    Tile(474+dx,203-dy,62,32,0x0a0e1a);
                    Tile(484+dx,208-dy,48,22,0x25345a);
                    Tile(478+dx,207-dy,12,25,0xe8e0df);
                    Tile(434+dx,210-dy,44,24,0x26182a);
                    Tile(430+dx,220-dy,33,27+18*press,0x26182a);
                    Tile(438+dx,215-dy,39,15,0xffd1ac);
                    Tile(435+dx,222-dy,23,20+18*press,0xc77e63);
                    Tile(435+dx,222-dy,16,18+16*press,0xffd1ac);
                    Tile(447+dx,221-dy,30,8,0xffd1ac);
                }
            }
            else
            {
                float deploy=Shot(age,DebrisRelease,1.57f);
                FilmWorld(0,748,478,609);
                Still("event/ev_tug",174-deploy*125,161,316);
                for(int i=0;i<26 && deploy>0;i++)
                {
                    float x=309+deploy*(i*183%358-54);
                    float y=161+deploy*((i*37)%321-161);
                    string chip = (i%6) switch
                    {
                        1 => "junk/junk_rocket", 2 => "junk/junk_sat", 3 => "junk/junk_chip_c",
                        5 => "junk/junk_chip_a", _ => "junk/junk_chip_b"
                    };
                    Still(chip,x,y,16+deploy*(i%7)*11);
                }
                Still("gate/gate_0",323+deploy*145,167,126+deploy*92);
                ShotLabel(31,28,221,UiText("케슬러   /   배치선","KESSLER   /   DEPLOY"),true);
            }
            FilmBezel(632,43,237,194);
            ReportText(new Rect(646,58,208,29),UiText("실시간 시청률","LIVE RATINGS"),16,"e1d7bf",center);
            for(int i=0;i<4;i++) Tile(650,101+i*33,201,2,0x253748);
            float fall=Shot(age,.25f,1.84f),rise=Shot(age,RatingSpike-.34f,1.29f);
            for(int j=0;j<22;j++)
            {
                bool up=j>12;
                if((up && j-12>rise*9) || (!up && j>fall*12)) continue;
                float h=up ? 11+(j-12)*11 : 94-7*j;
                Tile(653+j*9,211-h-j*13%9,6,h+j*13%9,up?0x76d6b4u:0xdc684eu);
            }
        }

        void MirrorTapes(float age)
        {
            if(age<BackupOne)
            {
                Tile(0,0,916,322,0x110e19);
                float erase=Shot(age,.22f,TapeErased-.22f);
                if(age<TapeErased)
                {
                    for(int i=0;i<3;i++)
                    {
                        float x=166+i*292;
                        Cassette(x,142,4,0);
                        float eaten=Mathf.Clamp(erase*876-292*i,0,292);
                        Tile(x-146,45,eaten,192,0x110e19);
                    }
                    Tile(20+876*erase,42,5,190,0xff6959);
                    Tile(20,253,876*erase,4,0xe44f47);
                    FilmNoise(age,.27f);
                }
                else
                {
                    ReportText(new Rect(200,121,516,75),UiText("원본  0건","0 ORIGINALS"),28,"ef7c67",center);
                    FilmNoise(age,1-Shot(age,TapeErased,.24f));
                }
                return;
            }
            if(age<BackupOne+1.25f)
            {
                ViewerDesk(age-BackupOne,true,false);
                return;
            }
            Tile(0,0,916,322,0x151729);
            for(int i=0;i<3;i++)
            {
                int x=33+i*293;
                float on=age-(i==0 ? BackupOne:i==1 ? BackupOne+1.25f:AllCopies);
                bool live=on>=0;
                FilmBezel(x,43,263,186);
                if(live)
                {
                    GUI.BeginGroup(new Rect(x,43,263,186));
                    try
                    {
                        if(i==0)
                        {
                            FilmWorld(0,51,164,210);
                            FilmWorld(1,206,32,53);
                            Outbound(132,91-29*Shot(on,0,4),117,age);
                        }
                        if(i==1)
                        {
                            FilmWorld(7,215,92,142);
                            Tile(56,0,3,186,0x254461);
                            Tile(201,0,3,186,0x254461);
                            DrawSeo(true,1,false,131,3,3);
                        }
                        if(i==2)
                        {
                            VoiceTrace(10,101,243,37,age,age<SavedVoice);
                            ReportText(new Rect(71,19,121,45),"#0",27,"ffc0a6",center);
                            if(age>=SavedVoice)
                                ReportText(new Rect(7,140,249,34),UiText("나도 청소부였어","I was a sweeper too."),17,"ffab91",center);
                        }
                        ScanFilm(0,0,263,186);
                        if(age<AllCopies) RegionScan(new Rect(0,0,263,186),on/.32f);
                    }
                    finally { GUI.EndGroup(); }
                }
                Tile(x,246,263,48,0x0d1422);
                if(!live) continue;
                var sender=new Remark(i==0 ? Viewer.Night:i==1 ? Viewer.Satellite:Viewer.Orbit,"");
                Tile(x+19,266,8,8,0x78ddba);
                string source=ChatMode==ChatFull ? sender.Name : UiText("사본 ","Copy ")+(i+1);
                ReportText(new Rect(x+37,251,210,35),source+"   /   "+(age>=AllCopies?"OK":"REC"),16,"a9e5d8");
            }
        }

        void WaitingRoom(float age)
        {
            if(age<NextShift)
            {
                bool voice=age>=LastSeat;
                Tile(0,0,916,322,0x101c2e);
                for(int i=0;i<=StandbyPods;i++)
                {
                    bool empty=i==StandbyPods;
                    float x=458+(i-StandbyPods*.5f)*126;
                    float active=Shot(age,empty ? LastSeat-.24f : VaultDoors+.45f+.22f*i,.20f);
                    Tile(x-59,0,118,322,0x0a101d);
                    Tile(x-54,0,108,322,0x1c3040);
                    Tile(x-52,0,104,322,0x0b1925);
                    Tile(x-15,0,30,39,0x415569);
                    if (!empty)
                    {
                        FilmCapsule(x,143,116,active,i);
                        if(active<1) CastBox(new Rect(x-58,27,116,238),new Color(.01f,.03f,.055f,.8f*(1-active)));
                    }
                    else
                    {
                        var glass=ClonePod(new Rect(x-58,27,116,232));
                        if(voice) CastBox(glass,new Color(1,.68f,.23f,.17f));
                    }
                    if(voice && !empty) CastBox(new Rect(x-58,0,116,322),new Color(.01f,.03f,.055f,.61f));
                    if (active>.2f)
                    {
                        Tile(x-23,14,46,6,empty?0xf3b260u:0x8cd0deu);
                        ReportText(new Rect(x-57,272,114,33),empty ? "#0" : "#"+(sim.M.clone+i+1),empty?23:17,empty?"ffcb84":"96becb",center);
                    }
                }
                BayShutters(Shot(age,VaultDoors,1.13f),0xcb5946);
                if(age<VaultDoors)
                {
                    FilmBezel(301,105,314,113);
                    KesslerMark(341,183,3,0xde9954);
                    ReportText(new Rect(396,136,189,52),"KESSLER",27,"ebaf69",center);
                }
                return;
            }
            StandbyClose(age-NextShift,"#"+(sim.M.clone+1),false);
        }

        // Repeat the shot from the uncut tape, but stop before the eyes open.
        void StandbyClose(float t,string id,bool awake)
        {
            float approach=Shot(t,0,awake?1:3.25f);
            Tile(0,0,916,322,0x0b1322);
            for (int i=0;i<2;i++)
            {
                int x=i*717;
                Tile(x,0,199,322,0x172738);
                for(int j=0;j<9;j++)
                {
                    Tile(x+12,j*38,176,28,0x0c1624);
                    Tile(x+27,j*38+5,146,5,0x314956);
                }
            }
            float w=608+82*approach;
            var glass=ClonePod(new Rect(458-w*.5f,40-w*.38f,w,w*2));
            bool open=awake && t>.52f;
            CloneBodyArt(BodyIn(glass),1,open ? Color.white : new Color(.66f,.84f,.95f),open);
            PodFront(glass,.94f,false,1);
            FilmBezel(62,90,209,141);
            ReportText(new Rect(74,106,185,33),UiText("다음 청소부","NEXT SWEEPER"),16,"86c3c9",center);
            ReportText(new Rect(74,143,185,68),id,40,"ffda88",center);
            FilmBezel(645,90,209,141);
            ReportText(new Rect(658,107,183,36),awake?UiText("송출 재개","BACK ON AIR"):UiText("대기 중","STANDBY"),19,awake?"ff9686":"a0e1d3",center);
            for(int i=0;i<36;i++)
            {
                float k=Mathf.Repeat(i-(reduceMotion ? 0 : t*19),36);
                float dy=k<2 ? 8:k<4 ? -22:k<6 ? 13:0;
                Tile(663+4.8f*i,181+dy,5,3,0x73d5c4);
            }
        }
    }
}
