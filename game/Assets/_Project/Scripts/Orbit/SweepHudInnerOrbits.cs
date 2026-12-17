using UnityEngine;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        void FirstRecording(float age)
        {
            if (age < EarthDesk)
            {
                float run = Shot(age,.44f,1.95f);
                FilmWorld(0,314,589+run*55,962);
                FilmWorld(1,658,62,105);
                Outbound(458+run*132,221-run*163,300-240*run,age);
                for(int side=0;side<2;side++)
                    for(int i=0;i<12;i++)
                    {
                        int x = (11-i)*12;
                        Tile(side==0 ? x : 904-x,314-i*10,12,128,0x101b2b);
                        Tile(side==0 ? x : 904-x,314-i*10,12,4,0x517489);
                        if (i%2==1) Tile(side==0 ? x : 904-x,329-i*10,8,4,0xd99b4e);
                    }
                BayShutters(Shot(age,.06f,.65f),0xfcac51);
                return;
            }
            ViewerDesk(age-EarthDesk,age>=RecordStart);
        }

        void ViewerDesk(float t,bool recording,bool feed=true)
        {
            float clock = reduceMotion ? 0 : t;
            Tile(0,0,916,322,0x17182a);
            // The far window and shelf are lit by a desk lamp.
            for(int j=0;j<7;j++)
            {
                Tile(702+30*j,0,24,180,0x212740);
                Tile(56*j-29,39-j%3*14,47,123,0x373044);
                Tile(56*j-28,52-j%3*14,41,6,0x715044);
            }
            Tile(0,154,343,14,0x674235);
            Tile(0,168,343,7,0x251c2c);
            Tile(0,242,916,80,0x704634);
            Tile(0,242,916,6,0xbf7850);
            Tile(0,302,916,20,0x3c2930);
            Tile(0,300,916,4,0xd18b53);
            for(int j=0;j<16;j++) Tile(51*j,255+(j*19)%42,24+j%4*12,2,0x563333);
            Tile(84,17,573,247,0x10111d);
            Tile(92,9,551,240,0x3e4253);
            FilmBezel(120,31,489,190);
            FilmWorld(0,238,139,158);
            FilmWorld(1,520,86,68);
            float u = Shot(t,0,4.1f);
            Outbound(329+140*u,143-55*u,99-55*u,clock);
            ScanFilm(120,31,489,190);
            for(int i=0;i<5;i++) Tile(137+17*i,239,11,4,0x96919b);
            if (recording) ShotLabel(132,43,86,"REC",true);
            // VCR latch and the mug sit in front of the monitor glass.
            Tile(465,191,268,100,0x191827);
            Tile(470,189,257,92,0x4b4e5a);
            Tile(470,189,257,4,0x857782);
            Tile(478,200,242,73,0x272939);
            Cassette(559,235,2,recording ? clock : 0);
            Tile(637,211,70,29,0x0a111e);
            ReportText(new Rect(640,212,64,26),recording ? "REC" : "STOP",15,recording?"ff7566":"7991a4",center);
            for(int i=0;i<3;i++) Tile(637+i*25,250,19,10,i==2 && recording ? 0xf75143u:0xb0a699u);
            Tile(43,230,56,43,0x9b5f42);
            Tile(52,238,41,26,0x392737);
            Tile(66,220,70,60,0x9b5f42);
            Tile(81,219,55,54,0xe5a461);
            Tile(69,219,67,7,0xffdea3);
            Tile(89,235,6,23,0xffdea3);
            for(int i=0;i<12;i++)
                Tile(96+5*Mathf.Sin(clock*4+i*.52f),209-3*i,7,3,0xa48373);
            if (feed) TransmissionChat(603,168,t-.16f,UiText("야간근무의 방   /   LIVE","Night Shift   /   LIVE"),
                Viewer.Orbit,UiText("첫 관문 깼다!","First gate down!"),
                Viewer.Night,UiText("이건 녹화해야지","Saving this one."),.83f,
                UiText("끝까지 같이 가자","Staying till the end."));
        }

        void LunarPlaque(float age)
        {
            if (age < DustLift)
            {
                float push = Shot(age,.15f,1.75f);
                FilmWorld(1,68,306,610);
                float x=535-68*push;
                Still("gate/gate_1",x,165,241+230*push);
                if (age >= .67f)
                    Brackets(new Rect(x-99,91,120,101),CastGold,18,3);
                Still("junk/junk_chip_c",827-97*push,73,103);
                return;
            }
            Tile(0,0,916,322,0x332e31);
            for(int i=0;i<5;i++)
            {
                Tile(130*i,0,125,322,i%2==1 ? 0xb16d31u:0xc3823du);
                Tile(130*i+6,0,4,322,0xe5a258);
                Rivet(130*i+42,16);
                Rivet(130*i+81,304);
            }
            Tile(28,45,544,252,0x53352a);
            Tile(32,42,536,242,0x8d7151);
            Tile(32,42,536,6,0xcda572);
            Tile(40,54,520,220,0x332e32);
            Tile(44,58,512,207,0x1e2027);
            for(int i=0;i<4;i++) Rivet(59+(i%2)*481,75+i/2*173);
            KesslerMark(91,211,7,0xf2b958);
            ReportText(new Rect(212,117,317,85),"KESSLER",56,"ffcd6c",center);
            Tile(213,210,305,5,0x966139);
            for(int i=0;i<64;i++) Tile(53+17*i%482,66+37*i%189,3+(i%4)*5,2,0x6f5944);
            float clear=Shot(age,DustLift+.12f,LogoFound-DustLift-.12f);
            for(int i=0;i<25;i++)
            {
                float y=67+i*8;
                float edge=79+clear*(495+((i*23)%73));
                Tile(edge-8,y,Mathf.Max(0,529-edge),8,(i%3==0)?0x918575u:0x837466u);
                if(clear<1) for(int j=0;j<3;j++) Tile(edge-12+(i*17+j*29)%42,y-3+j*5,6+i%6,4,j==1 ? 0xe7d6bfu:0xa89a86u);
            }
            Tile(597,0,319,322,0x101925);
            for(int i=0;i<6;i++) Tile(626,25+i*48,290,40,0x1a2d42);
            Tile(602,0,6,322,age<LogoFound ? 0x476077u:0xffc873u);
            float lean = Shot(age,LogoFound,.23f);
            Still("news/yoon",775-17*lean,192,268+50*lean);
            ShotLabel(643,21,232,UiText("관제실   /   윤 대리","Control   /   Yoon"));
            if (age>=LogoFound)
                for(int i=0;i<3;i++) Tile(639+i*9,155-5*i,5,8+6*i,0xf4c578);
        }

        void FirstLaunch(float age)
        {
            if(age < PlateFound)
            {
                float lift=Shot(age,.12f,1.6f);
                FilmWorld(2,782,248,555);
                Still("gate/gate_2",427-lift*70,178,372+lift*67);
                Still("junk/junk_ore",57,289+lift*23,206);
                Still("junk/junk_chip_b",203,291-lift*22,79);
                Still("junk/junk_chip_a",490,303+lift*35,117);
                Still("junk/junk_ore",691,328-lift*17,148);
                Still("junk/junk_chip_b",857,292+lift*40,211);
                return;
            }
            Tile(0,0,916,322,0x261e25);
            for (int i=0;i<12;i++) Tile(0,30*i,916,26,0x4a3130);
            FilmBezel(53,63,385,196,0xb0714d);
            Tile(60,70,371,182,0x975033);
            Tile(70,80,351,162,0x523732);
            for(int i=0;i<4;i++) Rivet(74+(i%2)*344,83+(i/2)*155);
            KesslerMark(99,140,3,0xe1b783);
            ReportText(new Rect(151,97,231,43),UiText("화성 시추기","MARS DRILL"),22,"e1b783");
            for(int i=0;i<61;i++) Tile(102+i*5,151,1+i*i%4,27,0xdda777);
            ReportText(new Rect(80,188,332,41),"KSL-0001",33,age>=SerialRead?"ffdd89":"cea175",center);
            RegionScan(new Rect(87,80,318,151),(age-PlateFound)/(SerialRead-PlateFound));
            Tile(480,0,436,322,0x111725);
            FilmBezel(507,37,381,225);
            Tile(533,62,331,20,0x010613);
            float feed=Shot(age,SerialRead-.20f,1.34f);
            if (feed>0)
            {
                GUI.BeginGroup(new Rect(548,72,300,210*feed));
                try
                {
                    float y=210*(feed-1);
                    Tile(0,y,300,205,0xe4d1a6);
                    for(int i=0;i<15;i++) Tile(i*20,y+205,13,4,0xdcc39d);
                    KesslerMark(22,y+58,2,0x80422c);
                    ReportText(new Rect(60,y+19,226,33),UiText("케슬러 발사 대장","KESSLER  /  LAUNCHES"),18,"513533");
                    Tile(17,y+65,266,2,0x946c50);
                    ReportText(new Rect(17,y+71,266,28),UiText("최초 발사   /   화성","First launch   /   Mars"),16,"55322a",center);
                    ReportText(new Rect(17,y+97,266,41),"KSL-0001",33,"35252c",center);
                    if(age>=LaunchMatch)
                    {
                        var stamp=new Rect(67,y+146,166,41);
                        Frame(stamp,SeoInk(0xa13021),3);
                        ReportText(stamp,UiText("일 치","MATCH"),21,"a13021",center);
                    }
                }
                finally { GUI.EndGroup(); }
            }
            Tile(538,69,317,5,0x5c6572);
            for(int i=0;i<3;i++) Tile(529+i*19,48,12,6,age>=SerialRead ? 0x83eddcu:0xb3624bu);
        }

        void BuriedTape(float age)
        {
            if(age < TapeSlot)
            {
                float lift = Shot(age,.82f,1.1f);
                Still("gate/gate_3",141,106,276);
                Still("junk/junk_big_mine",819,183+lift*37,314);
                Still("junk/junk_ore",623,304+lift*41,106);
                float y=214-135*lift;
                Tile(450,-1,16,y-39,0x405363);
                Tile(453,-1,4,y-44,0xa6c7ce);
                Cassette(458,y,2,0);
                Tile(393,y-54,130,14,0x7198ac);
                for(int side=-1;side<=1;side+=2)
                {
                    float x=451+side*(61+28*(1-Shot(age,.22f,.54f)));
                    Tile(x,y-51,14,57,0x394759);
                    Tile(x+2,y-49,6,43,0x819fb0);
                    Tile(x-1,y-16,17,19,0xe89d44);
                }
                Still("junk/junk_big_station",76,301+lift*39,183);
                Still("junk/junk_chip_a",163,263+lift*32,78);
                Still("junk/junk_ore",245,313+lift*54,184);
                Still("junk/junk_chip_b",368,289+lift*22,95);
                Still("junk/junk_sat",543,313+lift*54,149);
                Still("junk/junk_chip_c",684,253+lift*44,58);
                return;
            }
            if (age<TapePlays)
            {
                Tile(0,0,916,322,0x182233);
                FilmBezel(112,46,692,235);
                Tile(143,73,630,151,0x080c16);
                Tile(159,85,598,123,0x27293b);
                float seat=Shot(age,TapeSlot,.72f);
                Cassette(458,233-90*seat,4,0);
                float cover=Shot(age,TapeSlot+.66f,.32f);
                Tile(143,73,630,151*cover,0x354357);
                Tile(143,73+150*cover,630,3,0x71859e);
                for(int i=0;i<6;i++) Tile(151+51*i,240,43,24,i==3 && cover==1 ? 0x85e8d4u:0x46576bu);
                if(cover==1) ReportText(new Rect(287,120,342,47),UiText("재생","PLAY"),24,"a9e8da",center);
                return;
            }
            float settle=Shot(age,TapePlays,.7f);
            FilmWorld(0,314,589,962);
            FilmWorld(1,658,62,105);
            float fly=Shot(age,EarlierShip-.76f,3.96f);
            Outbound(458+54*fly,241-164*fly,292-187*fly,age);
            CastBox(new Rect(0,0,916,322),new Color(.17f,.11f,.035f,.36f));
            ScanFilm(0,0,916,322);
            ShotLabel(24,25,244,UiText("지구   /   첫 방송 이전","Earth   /   Before the premiere"),true);
            if(age>=EarlierShip)
                TransmissionChat(599,293,age-EarlierShip,UiText("복원된 영상","Recovered tape"),
                    Viewer.Night,UiText("내 녹화본보다 옛날임","Older than my copy."),
                    Viewer.Orbit,UiText("저 배 지금도 타잖아","That’s our ship."),1.18f);
            FilmNoise(age,1-settle*.83f);
        }
    }
}
