using UnityEngine;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        // All times are relative to the gate cut. The reveal doesn't depend on chat or sound.
        const float SeoFirstLine = .42f, SeoCut = 1.86f, SeoTape = 2.12f;
        const float SeoPilotLine = 2.96f, SeoLive = 5.48f, SeoReply = 6.02f;
        const float SeoQuestion = 7.52f, SeoLastLine = 8.56f, SeoDuration = 11.18f;
        const int SeoX = 458, SeoTop = -2, SeoPixel = 6;

        static float SeoMusic(float t)
        {
            if (t < SeoCut) return .38f;
            if (t < SeoLive-.3f) return .14f;
            return t < SeoReply+.24f ? 0 : .22f;
        }

        static void SeoDialogue(float t,out string name,out string line,out float at)
        {
            name = UiText("방송 담당  ·  서 PD","Producer Seo");
            if (t < SeoCut)
            {
                at = SeoFirstLine;
                line = UiText("잠깐만요. 그 영상은…","Wait. That recording…");
            }
            else if (t < SeoLive)
            {
                at = SeoPilotLine;
                name = t < SeoTape ? "" : UiText("조종석 녹화본","Cockpit recording");
                line = UiText("번호 말고… 이름으로 불러 주시면 안 돼요?","Could you call me by my name… instead of my number?");
            }
            else if (t < SeoLastLine)
            {
                at = SeoReply;
                line = UiText("…네. 저 조종석에 앉아 있던 청소부, 저예요.","…Yes. That sweeper in the pilot's seat was me.");
            }
            else
            {
                at = SeoLastLine;
                line = UiText("몇 번이었는지는… 묻지 말아 줘요.","Please… don't ask what my number was.");
            }
        }

        static Color32 SeoInk(uint rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        void SeoBlock(int x,int y,int w,int h,uint ink) => CastBox(new Rect(x,y,w,h),SeoInk(ink));

        void SeoTransmission(float t)
        {
            if (t >= SeoCut && t < SeoTape)
            {
                SeoBlock(0,0,916,322,0x050b15);
                if (reduceMotion || flashLv != 0) return;
                float p = (t-SeoCut)/(SeoTape-SeoCut);
                int half = Mathf.RoundToInt(442*(1-p));
                SeoBlock(SeoX-half,159,half*2,3,0x88c2c8);
                for (int i=0;i<11;i++)
                {
                    int x = (i*213+Mathf.FloorToInt(p*34)*47)%916;
                    SeoBlock(x,104+i*11,14+i*7,2,0x376075);
                }
                return;
            }
            bool tape = t >= SeoTape && t < SeoLive;
            float seconds = tape ? t-SeoTape : t;
            float motion = reduceMotion ? 0 : seconds;
            bool speaking = !reduceMotion && SeoSpeaking(t);
            if (tape) FlightDeck(motion);
            else StudioWall(t,motion,speaking);

            // A hard cut with matching eyes. Never pan or resize the face between the two feeds.
            DrawSeo(tape,seconds,speaking);
            if (tape)
            {
                for (int y=3;y<322;y+=6) CastBox(new Rect(0,y,916,1),new Color(.05f,.15f,.24f,.22f));
                if (!reduceMotion && flashLv==0 && seconds < .85f)
                    RegionScan(new Rect(0,7,916,312),seconds/.85f);
                FilmLabel(true,seconds);
            }
            else FilmLabel(false,seconds);
        }

        static bool SeoSpeaking(float t)
        {
            bool Voice(float start,float length)
            {
                float s = t-start;
                return s >= 0 && s < length && Mathf.FloorToInt(s*13)%5<2;
            }
            return Voice(SeoFirstLine,.61f) || Voice(1.27f,.31f) ||
                Voice(SeoPilotLine,.5f) || Voice(3.82f,1.13f) ||
                Voice(SeoReply,.18f) || Voice(6.44f,1.17f) ||
                Voice(SeoLastLine,.74f) || Voice(SeoLastLine+1.15f,.78f);
        }

        void FilmLabel(bool tape,float seconds)
        {
            // The viewer never sees her old serial number, even on a paused frame.
            SeoBlock(25,23,205,34,0x081224);
            SeoBlock(35,35,9,9,tape ? 0x80dccfu : 0xff695bu);
            ReportText(new Rect(54,28,166,24),tape ? UiText("과거   /   조종석","ARCHIVE   /   Ship") :
                UiText("현재   /   방송실","LIVE   /   Studio"),15,tape ? "99eedf" : "ffb497");
            if (!tape) return;
            SeoBlock(25,242,252,51,0x07131f);
            SeoBlock(25,242,4,51,0x80dccf);
            ReportText(new Rect(45,251,117,32),UiText("청소부   #","Sweeper   #"),19,"e0efed");
            SeoBlock(162,255,94,25,0x33485b);
            for (int i=0;i<5;i++)
                SeoBlock(159+(i*5)%9,256+i*5,89+(i*7)%11,4,0x0b1522);
            float p = Mathf.Clamp01(seconds/(SeoLive-SeoTape));
            SeoBlock(0,318,Mathf.RoundToInt(916*p),4,0x6fb5ab);
        }

        void StudioWall(float age,float t,bool speaking)
        {
            SeoBlock(0,0,916,322,0x100f1e);
            // A switcher's two preview monitors, with a tally lamp and a live level meter.
            for (int side=0;side<2;side++)
            {
                int x = side==0 ? 36 : 622;
                SeoBlock(x-8,66,274,158,0x050b15);
                SeoBlock(x-4,66,266,152,0x453947);
                SeoBlock(x,70,258,144,0x0d192d);
                SeoBlock(x,70,258,3,0x855054);
                GUI.BeginGroup(new Rect(x+6,78,246,129));
                try
                {
                    bool viewer = side == 1 && age >= SeoQuestion && ChatMode == ChatFull;
                    if (side == 0 && age >= SeoLive)
                    {
                        // Leave the evidence on the preview monitor as she goes back on air.
                        FilmWorld(7,244,91,172);
                        DrawSeo(true,1,false,123,-4,3);
                        SeoBlock(12,11,4,15,0xcce3ee);
                        SeoBlock(20,11,4,15,0xcce3ee);
                    }
                    else if (side == 0)
                    {
                        FilmWorld(0,30,116,172);
                        FilmShip(160+Mathf.Round(5*Mathf.Sin(t*1.1f)),60,78,Color.white);
                        CastBox(new Rect(0,0,246,129),new Color(.04f,.09f,.19f,.49f));
                    }
                    else if (viewer)
                    {
                        var asker = new Remark(Viewer.Orbit,UiText("그럼 몇 번이셨어요?","What was your number?"));
                        SeoBlock(0,0,246,129,0x071725);
                        SeoBlock(14,13,6,6,0xff7354);
                        ReportText(new Rect(29,6,191,20),UiText("시청자 채팅","Live chat"),12,"a9ced9");
                        SeoBlock(14,31,218,1,0x385066);
                        ReportText(new Rect(15,41,216,26),asker.Name,16,asker.Color);
                        ReportText(new Rect(15,72,216,34),asker.text,19,"eef7ff");
                    }
                    else
                    {
                        SeoBlock(0,0,246,129,0x301c2b);
                        for (int i=0;i<3;i++) SeoBlock(30+i*11,69-13*i,8,14+13*i,0xe8945c);
                        ReportText(new Rect(77,39,157,53),"<b>KESSLER</b>",26,"ffc489");
                    }
                    if (!viewer) for(int y=2;y<130;y+=5) CastBox(new Rect(0,y,246,1),new Color(0,.04f,.08f,.45f));
                }
                finally { GUI.EndGroup(); }
                SeoBlock(x,227,258,5,0x39273a);
                for(int i=0;i<9;i++)
                    SeoBlock(x+10+i*27,246,19,7,(i+side*4)%5==0 ? 0xb57456u : 0x353245u);
                for(int i=0;i<12;i++)
                {
                    int h = 4+Mathf.RoundToInt((speaking ? 12 : 4)*(1+Mathf.Sin(i*1.46f+t*14)));
                    SeoBlock(x+12+i*20,300-h,13,h,i<10 ? 0x4f938fu : 0xd99563u);
                }
                int post = side==0 ? 310 : 581;
                SeoBlock(post,0,25,322,0x2e2433);
                SeoBlock(post+4,0,3,322,0x63404a);
                SeoBlock(post+8,14,10,138,0xa84b45);
                SeoBlock(post+10,14,5,138,0xff9160);
                SeoBlock(post+8,163,10,30,0x804041);
            }
            SeoBlock(349,0,218,322,0x241c2c);
            for(int i=0;i<10;i++) SeoBlock(352,i*34,212,3,0x392739);
            SeoBlock(689,24,164,32,0x772631);
            SeoBlock(695,28,152,24,0xac363c);
            ReportText(new Rect(695,28,152,24),"<b>ON AIR</b>",16,"ffe1c3",center);
            SeoBlock(0,308,916,14,0x101324);
        }

        void FlightDeck(float t)
        {
            FilmWorld(7,805-Mathf.Round(t*5),211,394);
            CastBox(new Rect(0,0,916,322),new Color(.04f,.17f,.26f,.19f));
            // Stepped cockpit spars and a high seat frame the pilot in the archive.
            for (int side=0;side<2;side++)
            {
                int Mirror(int x,int width) => side==0 ? x : 916-x-width;
                for (int i=0;i<14;i++)
                {
                    int x = 246-i*9;
                    SeoBlock(Mirror(x,64),i*20,64,22,0x0b1526);
                    SeoBlock(Mirror(x+4,6),i*20,6,20,0x345574);
                    SeoBlock(Mirror(x+13,28),i*20,28,20,0x162b42);
                }
                SeoBlock(Mirror(0,267),225,267,97,0x091221);
                SeoBlock(Mirror(0,267),225,267,5,0x466884);
                for(int i=0;i<10;i++)
                    SeoBlock(Mirror(25+i*22,14),251,14,7,i%3==0 ? 0x5ab1b7u : 0x233a53u);
                SeoBlock(Mirror(297,56),54,56,268,0x10192a);
                SeoBlock(Mirror(300,11),62,11,260,0x496582);
                SeoBlock(Mirror(314,8),72,8,250,0x233f55);
                SeoBlock(Mirror(303,7),82,7,54,0x75c1ce);
            }
            SeoBlock(325,29,266,293,0x0c1825);
            SeoBlock(337,35,242,287,0x253849);
            SeoBlock(349,42,218,280,0x152338);
            for(int i=0;i<6;i++) SeoBlock(342,58+43*i,232,4,0x0c1825);
        }

        void DrawSeo(bool tape,float seconds,bool speaking,int cx=SeoX,int top=SeoTop,int pixel=SeoPixel)
        {
            var portrait = CastArt(speaking ? "news/anchor_b1" : "news/anchor_b0");
            if (portrait == null) return;
            // The original 64x64 sprite holds a reporter's microphone below row 35.
            // Use its head above the harness in the old shot. All costume pixels align to that grid.
            int rows = tape ? 35 : 64;
            float exposure = reduceMotion ? 1 : Mathf.SmoothStep(0,1,(seconds-.24f)/.54f);
            if (tape) GUI.color = Color.Lerp(new Color(.08f,.2f,.32f),new Color(.84f,.98f,1),exposure);
            GUI.DrawTextureWithTexCoords(new Rect(cx-32*pixel,top,64*pixel,rows*pixel),
                portrait,new Rect(0,1-rows/64f,1,rows/64f));
            GUI.color = Color.white;
            void Dot(int x,int y,int w,int h,uint ink) =>
                SeoBlock(cx+(x-32)*pixel,top+y*pixel,w*pixel,h*pixel,ink);

            if (!tape)
            {
                // Blinks only in the studio, with a longer pause following the cut back.
                if (!reduceMotion && (seconds > 1.45f && seconds < 1.57f || seconds > 7.87f && seconds < 8.06f))
                {
                    for (int x=22; x<=34; x+=12)
                    {
                        Dot(x,23,7,6,0xffc0a0);
                        Dot(x,25,1,1,0x7e4736);
                        Dot(x+1,26,5,1,0x441f22);
                        Dot(x+6,25,1,1,0x7e4736);
                    }
                }
                return;
            }
            Dot(28,35,8,4,0xc38e81);
            Dot(22,37,20,4,0x141e32);
            Dot(24,39,16,16,0x304f67);
            Dot(26,40,12,2,0x7699a6);
            Dot(28,45,8,6,0x152b41);
            Dot(29,46,6,2,0x6ad8cd);
            for(int side=0;side<2;side++)
            {
                void Suit(int x,int y,int w,int h,uint ink) => Dot(side==0 ? x : 64-x-w,y,w,h,ink);
                // Ceramic shoulder guard over a ribbed pressure suit and safety webbing.
                Suit(15,39,11,16,0x17263c);
                Suit(11,42,6,13,0x182c42);
                Suit(9,46,6,9,0x2c5069);
                Suit(17,37,8,3,0x74909e);
                Suit(13,40,7,4,0x87a7b8);
                Suit(11,43,8,3,0x557992);
                Suit(10,46,6,2,0x8bc0ca);
                Suit(10,48,6,6,0x213d55);
                Suit(10,49,2,5,0x1b2e47);
                Suit(12,49,3,1,0x587e99);
                Suit(12,51,3,1,0x587e99);
                Suit(18,41,6,14,0x734530);
                Suit(19,41,4,14,0xd9833c);
                Suit(19,41,1,14,0xffba66);
                Suit(17,46,8,5,0x0d2031);
                Suit(18,47,6,3,0x8fa7b0);
                Suit(19,48,4,1,0x294357);
                Suit(18,38,4,3,0x1e3241);
                Suit(19,38,2,2,0xb8cacb);
                Suit(24,42,2,2,0x739eb0);
                Suit(23,35,3,5,0x3e6073);
                Suit(24,36,3,4,0x7cabb8);
                Suit(26,39,2,2,0x30485b);

                // Ear cups and intercom.
                Suit(13,15,3,7,0x101b29);
                Suit(13,15,1,5,0x568197);
                Suit(11,21,8,9,0x0b1522);
                Suit(12,20,6,11,0x152536);
                Suit(12,21,5,8,0x365972);
                Suit(12,21,1,6,0x7dabb7);
                Suit(14,23,2,4,0x86dbd4);
            }
            Dot(16,29,2,4,0x132235);
            Dot(18,32,7,1,0x142638);
            Dot(23,31,4,3,0x0c1726);
            Dot(25,32,1,1,speaking ? 0xf6af52u : 0x608897u);
        }
    }
}
