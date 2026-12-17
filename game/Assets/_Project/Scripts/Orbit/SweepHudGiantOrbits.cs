using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        void VoiceTrace(float x,float y,float w,float height,float age,bool silent)
        {
            for(int i=0;i<64;i++)
            {
                float t=reduceMotion ? 0 : age;
                float wave = Mathf.Sin(i*.72f+t*13)*Mathf.Cos(i*.11f-t*4);
                float h = silent ? 1 : 2+height*Mathf.Abs(wave)*(.75f+.2f*Mathf.Cos(t*6));
                Tile(x+i*w/64,y-h,w/90,2*h,silent ? 0x4d5a6du:0xcf5859u);
            }
        }

        void LostCaller(float age)
        {
            if (age<CallIn)
            {
                FilmWorld(4,730,228,677);
                float u=Shot(age,.08f,1.8f);
                for (int i=-1;i<=1;i++)
                {
                    for(int j=0;j<27;j++)
                    {
                        float k=j/26f;
                        Tile(250+k*163-(1-k)*(1-k)*i*215,322-k*223,6,4,i==0?0x75d9dbu:0xffbd75u);
                    }
                    FilmShip(413-(1-u)*i*210,191-u*92,167,i==0?Color.white:new Color(1,.7f,.5f,.55f));
                }
                return;
            }
            float t = age-CallIn;
            bool cut=age>=SignalCut;
            Tile(0,0,916,322,0x080f1a);
            FilmWorld(4,720,223,641);
            CastBox(new Rect(0,0,916,322),new Color(.02f,.024f,.053f,cut?.95f:.77f));
            for(int side=0;side<2;side++)
            {
                for(int i=0;i<30;i++)
                {
                    int x=side==0 ? 128-5*i : 726+5*i;
                    Tile(x,i*11,62,11,0x253347);
                    Tile(x+4,i*11,46,11,0x101722);
                    Tile(x+16,i*11,4,11,cut ? 0x465874u:0xac473fu);
                }
                Tile(side*752,268,164,54,0x131a27);
                for (int i=0;i<9;i++) Tile(17+side*752+15*i,284,9,5,i==1 && !cut ? 0xe5734fu:0x476281u);
            }
            bool chat=ChatMode==ChatFull;
            VoiceTrace(86,chat ? 161 : 186,744,chat ? 94 : 76,t,cut);
            if(chat)
            {
                float open=Shot(age,CallIn,.36f)*(1-Shot(age,SignalCut+1.11f,.43f));
                var area=new Rect(Mathf.Round(35+233*open),Mathf.Round(235-142*open),
                    Mathf.Round(260+120*open),Mathf.Round(62+74*open));
                FeedFrame(area,1,false);
                ReportText(new Rect(area.x+24,area.y+4,210,20),!cut ? UiText("LIVE    시청자 1","LIVE    1 viewer") : UiText("LIVE    시청자 0","LIVE    0 viewers"),12,"ff967f");
                if (cut)
                    ReportText(new Rect(area.x+15,area.y+32+33*open,area.width-30,25),Loc.T("#0 님이 강퇴되었습니다."),17,"ffb6ab",center);
                else if (t>=.43f)
                {
                    ReportText(new Rect(area.x+20,area.y+42,area.width-40,31),UiText("<color=#ff8679>#0</color>   보고 있지?", "<color=#ff8679>#0</color>   Still watching?"),20,"d1e1eb");
                    if(age>=FirstContact)
                        ReportText(new Rect(area.x+20,area.y+83,area.width-40,31),UiText("<color=#ff8679>#0</color>   나도 청소부였어", "<color=#ff8679>#0</color>   I was a sweeper too."),20,"fff0c7");
                }
            }
            if (!chat || cut)
                ReportText(new Rect(334,36,248,56),cut ? "NO SIGNAL":"#0",28,cut?"cb7a6b":"ff9873",center);
            FilmNoise(age,1-Shot(t,0,.36f)+ (cut ? 1-Shot(age,SignalCut,.42f) : .07f));
        }

        void IceFreight(float age)
        {
            if (age<CargoHold)
            {
                float u=Shot(age,-.4f,3.12f);
                FilmWorld(5,737,186,596);
                for (int i=0;i<55;i++)
                {
                    float x=Mathf.Repeat(189*i-u*282,1032)-60;
                    Tile(x,240-x*.21f+i*71%67,24+3*(i%9),2,i%3==0 ? 0x584f4eu:0xb59572u);
                }
                float shipX=200+506*u;
                Still("event/ev_tug",shipX,169-u*55,296);
                for (int i=0;i<9;i++)
                    Still("junk/junk_ringice",Mathf.Repeat(i*263-u*941,1213)-144,223+i*39%106,95+i*61%135);
                return;
            }
            Tile(0,0,916,322,0x091626);
            for(int i=0;i<8;i++)
            {
                float x=70+i*111;
                Tile(x-51,0,103,322,0x17273a);
                Tile(x-48,0,97,322,0x0c1826);
                FilmCapsule(x,138,107,1,i);
                Tile(x-13,17,26,3,0x76cccf);
            }
            Tile(0,265,916,57,0x111e30);
            Tile(0,267,916,4,0x3a5468);
            for (int i=0;i<12;i++) Rivet(39+77*i,294);
            BayShutters(Shot(age,CargoOpens,1.05f),0x65cbcc);
            if(age<CargoOpens)
            {
                FilmBezel(316,110,284,100);
                VoiceTrace(329,161,256,32,age,false);
            }
            if (age>=Consignee)
            {
                float y=257+76*(1-Shot(age,Consignee,.31f));
                Tile(251,y,414,64,0x47372c);
                Tile(256,y+5,404,54,0xf2ca83);
                KesslerMark(281,y+17+30,2,0x733c2e);
                ReportText(new Rect(333,y+13,300,37),UiText("수취인    케슬러 방송부","TO     KESSLER BROADCASTING"),21,"492929",center);
            }
        }

        // Lock the camera and the repair plate in place across each change of pilot.
        void DockRepeat(float age)
        {
            int turn=age<SecondDock ? 0:age<ThirdDock ? 1:2;
            float t=age-(turn==0 ? 0:turn==1 ? SecondDock:ThirdDock);
            uint lamp=turn==0 ? 0xffb866u:turn==1 ? 0x8be3ffu:0xeb8c94u;
            Tile(0,0,916,322,0x0e1525);
            FilmWorld(6,133+turn*161,213-turn*82,290);
            CastBox(new Rect(0,0,545,322),new Color(.02f,.04f,.1f,.42f));
            for(int i=0;i<2;i++)
            {
                int x=37+i*429;
                Tile(x,0,42,322,0x24374b);
                Tile(x+5,0,30,322,0x0e1421);
                for(int j=0;j<8;j++) Tile(x+17,12+41*j,8,23,lamp);
            }
            float dock=Shot(t,turn==0 ? .06f : -.31f,turn==0 ? .55f:.42f);
            float y=161+78*(1-dock);
            FilmShip(274,y,355,Color.white);
            float patch=sim.S.main==0 ? 176 : 205;
            Tile(patch,y+58,42,29,0x512e21);
            Tile(patch+3,y+60,36,23,0xe09137);
            for(int i=0;i<3;i++) Tile(patch+8+11*i,y+64,5,14,0x774133);
            if (t>.55f && age<DockHistory) Brackets(new Rect(patch-14,y+43,69,58),CastGold,12,2);
            ShotLabel(95,17,152,"DOCK    03");
            Tile(539,0,377,322,0x263243);
            Tile(539,0,4,322,0x58637a);
            FilmBezel(572,25,314,273);
            KesslerMark(592,72,2,lamp);
            ReportText(new Rect(635,41,216,35),UiText("탑승자 기록","CREW RECORD"),19,"bfd0d7");
            Tile(593,89,271,2,0x436078);
            GUI.BeginGroup(new Rect(595,107,106,100));
            try
            {
                Tile(0,0,106,100,0x314b61);
                Still("cast/clone_body",53,183,374);
                ScanFilm(0,0,106,100);
            }
            finally { GUI.EndGroup(); }
            RegionScan(new Rect(595,107,106,100),t/.62f);
            string Number(int i) => "#"+(17+i).ToString("000");
            ReportText(new Rect(706,112,163,86),Number(turn),41,turn==2?"ff978e":"ffdb95",center);
            for(int i=0;i<3;i++)
            {
                bool active=age>=DockHistory || i==turn;
                Tile(594+91*i,229,86,46,active ? 0x4c3238u:0x1a3044u);
                if (i<=turn)
                    ReportText(new Rect(594+91*i,230,86,42),Number(i),19,active?"ffbd93":"90adbe",center);
            }
            if(age>=DockHistory)
                Brackets(new Rect(586,219,300,65),CastGold,12,2);
            FilmNoise(t,.5f-Shot(t,.04f,.23f));
        }
    }
}
