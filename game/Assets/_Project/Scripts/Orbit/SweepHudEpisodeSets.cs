using UnityEngine;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        // Film coordinates are logical pixels inside the 916 x 322 aperture.
        // Keep hard cuts on the same clock as the dialogue even with reduced motion.
        float Shot(float t,float start,float duration) => reduceMotion
            ? (t >= start ? 1 : 0) : Mathf.SmoothStep(0,1,(t-start)/duration);

        void Tile(float x,float y,float w,float h,uint ink)
        {
            if (w < .5f || h < .5f) return;
            CastBox(new Rect(Mathf.Round(x),Mathf.Round(y),Mathf.Round(w),Mathf.Round(h)),SeoInk(ink));
        }

        void Rivet(float x,float y)
        {
            Tile(x-6,y-5,12,12,0x101722);
            Tile(x-5,y-5,10,9,0x536378);
            Tile(x-4,y-5,7,2,0x9caabb);
            Tile(x-3,y-1,6,2,0x1f2c3d);
        }

        void FilmBezel(float x,float y,float width,float height,uint rim=0x4c6277)
        {
            Tile(x-12,y-8,width+24,height+20,0x050b15);
            Tile(x-8,y-12,width+16,height+22,0x050b15);
            Tile(x-8,y-8,width+16,height+14,rim);
            Tile(x-6,y-6,width+12,height+14,0x253346);
            Tile(x-4,y-3,width+8,height+10,0x070e1b);
            Tile(x,y,width,height,0x0e1c2b);
            Tile(x,y+height+3,width,2,rim);
        }

        void KesslerMark(float x,float bottom,int scale,uint color)
        {
            for (int i=0;i<3;i++)
                for(int j=0;j<=i*2;j++)
                    Tile(x+scale*i*5,bottom-scale*(j+1)*3,4*scale,scale*2,color);
        }

        void ShotLabel(float x,float y,float w,string text,bool red=false)
        {
            Tile(x,y,w,34,0x06111e);
            Tile(x+10,y+13,8,8,red ? 0xff725du : 0x80e6d6u);
            ReportText(new Rect(x+28,y+4,w-33,25),text,14,red ? "ff9b81":"98ebdd");
        }

        void ScanFilm(float x,float y,float w,float h)
        {
            for (int i=3;i<h;i+=5)
                CastBox(new Rect(x,y+i,w,1),new Color(.016f,.027f,.055f,.24f));
        }

        void FilmNoise(float t,float strength)
        {
            if (reduceMotion || flashLv!=0 || strength<=0) return;
            int step = (int)(t*18);
            for (int i=0;i<38;i++)
            {
                float y = (i*109+step*(i+9)*29)%322;
                CastBox(new Rect((i*491+step*71)%1129-193,y,35+i%6*72,1+i%4),
                    new Color(.63f,.82f,.94f,(i%3+1)*.14f*strength));
            }
        }

        void BayShutters(float open,uint lamp)
        {
            if(open>=1) return;
            for (int side=0;side<2;side++)
            {
                float x = side==0 ? -458*open : 458+458*open;
                float end = x+(side==0 ? 400 : 0);
                Tile(x,0,458,322,0x0b1422);
                Tile(x+8,0,442,322,0x29384b);
                for(int i=0;i<3;i++)
                {
                    float a = x+(side==0 ? 9 : 71)+128*i;
                    Tile(a,0,120,322,0x192336);
                    Tile(a,0,6,322,0x3d5067);
                    Tile(a+16,0,89,322,0x111c2d);
                    for(int j=0;j<3;j++)
                    {
                        Tile(a+12,28+113*j,97,30,0x2a384a);
                        Tile(a+12,28+113*j,97,3,0x44556a);
                        Rivet(a+33,42+113*j);
                        Rivet(a+87,42+113*j);
                    }
                }
                Tile(end,0,58,322,0x08111f);
                Tile(end+8,0,42,322,0x445463);
                Tile(end+12,0,34,322,0x1b2634);
                for(int j=0;j<12;j++)
                    for(int k=0;k<4;k++)
                        Tile(end+13+8*k,29*j-12+(side==0?k:3-k)*5,8,13,0xbb8544);
                Tile(end+5,115,48,92,0x0c1625);
                Tile(end+22,132,14,57,lamp);
                Tile(end+25,138,4,44,0xffedb6);
            }
        }

        // The recorder and the damaged cassette share a distinctive gold shell.
        void Cassette(float x,float y,int p,float t)
        {
            void Block(int dx,int dy,int w,int h,uint color) => Tile(x+p*dx,y+p*dy,p*w,p*h,color);
            Block(-32,-17,64,36,0x0c1320);
            Block(-30,-19,60,40,0x0c1320);
            Block(-30,-17,60,35,0x9a522d);
            Block(-30,-17,60,30,0xe19f4f);
            Block(-28,-17,56,2,0xffd98a);
            Block(-27,-12,54,21,0x693e30);
            Block(-25,-11,50,18,0x161922);
            Block(-7,-6,14,9,0x56372e);
            Block(-6,-5,12,3,0xb9763d);
            Block(-21,12,42,5,0xffdd92);
            for(int s=-1;s<=1;s+=2)
            {
                Block(16*s-7,-7,14,10,0xb4a78a);
                Block(16*s-5,-9,10,14,0xffe7b0);
                Block(16*s-3,-5,6,6,0x292437);
                for(int k=0;k<4;k++)
                {
                    float a = k*Mathf.PI/2 + t*3;
                    Block(s*16+Mathf.RoundToInt(4*Mathf.Cos(a))-1,-3+Mathf.RoundToInt(4*Mathf.Sin(a)),2,2,0x745341);
                }
            }
            Block(-16,13,17,2,0xa6452d);
            Block(11,13,5,2,0xa6452d);
        }

        void Outbound(float x,float y,float size,float t)
        {
            float p = size/70;
            for (int i=-3;i<=3;i++)
            {
                float h = 47-8*Mathf.Abs(i)+(reduceMotion?0:Mathf.Sin(t*39+i*7)*6);
                Tile(x+(i-0.5f)*p*2,y+12*p,2*p,h*p,0x207ba2);
                Tile(x+(i-0.5f)*p*2,y+12*p,2*p,h*.75f*p,0x67f0fc);
                Tile(x+(i-0.5f)*p*2,y+12*p,2*p,h*.45f*p,0xf1ffff);
            }
            FilmShip(x,y,size,Color.white);
        }
    }
}
