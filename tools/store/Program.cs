using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// Run at the project root. The glyphs use grid units instead of installed fonts.
internal static class StoreArt
{
    const string Output = "Builds/OrbitSweeper-store";
    const string AppPath = "game/Assets/_Project/Art/OrbitAppIcon.png";
    static readonly Color Ink = Color.FromArgb(5, 11, 32);
    static readonly Color Blue = Color.FromArgb(31, 89, 151);
    static readonly Color Ice = Color.FromArgb(90, 238, 255);
    static readonly Color Amber = Color.FromArgb(255, 169, 28);
    static readonly Dictionary<char, string[]> Letters = new()
    {
        ['O'] = ["01111110","11111111","11000011","11000011","11000011","11000011","11000011","11111111","01111110"],
        ['R'] = ["11111110","11111111","11000011","11000011","11111110","11111100","11001110","11000111","11000011"],
        ['B'] = ["11111110","11111111","11000011","11000011","11111110","11000011","11000011","11111111","11111110"],
        ['I'] = ["111","111","111","111","111","111","111","111","111"],
        ['T'] = ["11111111","11111111","00111100","00111100","00111100","00111100","00111100","00111100","00111100"],
        ['S'] = ["01111111","11111111","11000000","11000000","01111110","00000011","00000011","11111111","11111110"],
        ['W'] = ["1100000011","1100000011","1100000011","1100110011","1100110011","1100110011","1111111111","1111111111","0111001110"],
        ['E'] = ["11111111","11111111","11000000","11000000","11111110","11000000","11000000","11111111","11111111"],
        ['P'] = ["11111110","11111111","11000011","11000011","11111111","11111110","11000000","11000000","11000000"],
        ['궤'] = ["11111111011011","11111111011011","00000111011011","00000111011011","00000111011011","00000000011011","11111111011011","11111111011011","00111000011011","00111011111011","00111011111011","00111000011011","00111000011011","00111000011011"],
        ['도'] = ["01111111111110","01111111111110","01110000000000","01110000000000","01110000000000","01110000000000","01111111111110","01111111111110","00000111100000","00000111100000","00000111100000","11111111111111","11111111111111","11111111111111"],
        ['청'] = ["00011100000111","11111111100111","11111111100111","00011100000111","00111110011111","01110111011111","11100011100111","11000001100111","00000000000000","00111111111100","01111111111110","01100000000110","01111111111110","00111111111100"],
        ['소'] = ["000011110000","000011110000","000011110000","000111111000","001110011100","011100001110","111000000111","110001100011","000011110000","000011110000","000011110000","111111111111","111111111111","111111111111"],
        ['부'] = ["011100001110","011111111110","011111111110","011100001110","011100001110","011111111110","011111111110","000000000000","111111111111","111111111111","000011110000","000011110000","000011110000","000011110000"],
    };

    static int Width(string text, int gap) => text.Sum(ch=>Letters[ch][0].Length+gap)-gap;
    static Color Hex(int rgb) => Color.FromArgb(255, Color.FromArgb(rgb));
    static void Box(Graphics g,Color c,int x,int y,int w,int h)
    {
        using var brush = new SolidBrush(c);
        g.FillRectangle(brush,x,y,w,h);
    }
    static void Star(Graphics g, int x,int y, int u)
    {
        Box(g,Ice,x-u,y-4*u,2*u,8*u);
        Box(g,Ice,x-4*u,y-u,8*u,2*u);
        Box(g,Ice,x-2*u,y-2*u,4*u,4*u);
        Box(g,Color.White,x-u,y-2*u,2*u,4*u);
        Box(g,Color.White,x-2*u,y-u,4*u,2*u);
    }

    static Bitmap Mark(bool korean)
    {
        string top=korean?"궤도":"ORBIT", bottom=korean?"청소부":"SWEEPER";
        int w=korean?176:208, h=korean?144:121;
        using var raw=new Bitmap(w,h);
        using var g=Graphics.FromImage(raw);
        void Line(string word, int width,int height,int y, bool gold)
        {
            int gap=korean?2:1, x=0, cols=Width(word,gap);
            int X(int col)=>(int)Math.Round((double)col*width/cols);
            int[] palette=gold ? [0xfff2a4,0xffdb54,0xffbd19,0xff9224,0xff6214] :
                [0xffffff,0xfffefa,0xe8f7ff,0xb2dbff,0x8bb8ea];
            foreach(char ch in word)
            {
                var grid=Letters[ch];
                for(int v=0;v<height;v++)
                {
                    int row=v*grid.Length/height;
                    int slant=(height/2-v)/5;
                    var tint=Hex(palette[v<height/12?0:v<height*4/9?1:v<height*2/3?2:v<height*9/10?3:4]);
                    for(int u=0; u<grid[row].Length;u++)
                    {
                        if(grid[row][u]=='0')continue;
                        int left=(w-width)/2+slant+X(x+u), len=X(x+u+1)-X(x+u);
                        if(row>0 && (v-1)*grid.Length/height!=row && grid[row-1][u]=='0')
                            Box(g, Hex(palette[0]),left,y+v,len,1);
                        else Box(g,tint,left,y+v,len,1);
                    }
                }
                x+=grid[0].Length+gap;
            }
        }
        Line(top,korean?136:175,korean?62:52,9,false);
        Line(bottom,korean?154:186,korean?54:39,korean?78:68,true);
        var result=new Bitmap(w,h);
        using var dst=Graphics.FromImage(result);
        // Draw the hard outer keyline, extrusion and top face, in that order.
        for(int y=0;y<h;y++)
        for(int x=0;x<w;x++)
        {
            if(raw.GetPixel(x,y).A==0)continue;
            Box(dst,Ink,x-4,y-3,8,12);
        }
        for(int y=0;y<h;y++)
        for(int x=0;x<w;x++)
        {
            if(raw.GetPixel(x,y).A==0)continue;
            Box(dst,y<(korean?76:66)?Blue:Hex(0xad380c),x-1,y+3,1,3);
        }
        dst.DrawImageUnscaled(raw,0,0);
        Star(dst,korean?158:194,9,2);
        Star(dst,korean?11:9,korean?62:53,1);
        return result;
    }

    static void Draw(Graphics g, Image src, Rectangle dst, bool pixel)
    {
        g.PixelOffsetMode=PixelOffsetMode.Half;
        g.InterpolationMode=pixel?InterpolationMode.NearestNeighbor:InterpolationMode.HighQualityBicubic;
        using var fmt=new ImageAttributes();
        fmt.SetWrapMode(WrapMode.TileFlipXY);
        g.DrawImage(src,dst,0,0,src.Width,src.Height,GraphicsUnit.Pixel,fmt);
    }
    static void Write(Bitmap image,string name)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(name)!);
        image.Save(name,name.EndsWith(".jpg") ? ImageFormat.Jpeg:ImageFormat.Png);
        using var check=Image.FromFile(name);
        if(check.Size!=image.Size)throw new InvalidDataException(name);
    }
    static Bitmap Icon()
    {
        using var hull=Image.FromFile("game/Assets/_Project/Resources/ship/hull.png");
        using var stamp=new Bitmap(80,80);
        using var g=Graphics.FromImage(stamp);
        g.Clear(Ink);
        for(int i=0; i<8; i++)
        {
            using var b=new SolidBrush(Hex(0x10305a+i*0x02090a));
            g.FillEllipse(b,1+3*i,1+3*i,78-6*i,78-6*i);
        }
        using var pen=new Pen(Ice,2);
        g.DrawArc(pen,3,3,73,73,156,227);
        Star(g,10,20,1); Star(g,69,19,1);
        foreach(int x in new[]{27,48})
        {
            Box(g,Hex(0xfb6626),x-4,55,13,15);
            Box(g,Amber,x-2,60,9,14);
            Box(g,Hex(0xfff9d6),x,62,5,15);
        }
        Draw(g,hull,new Rectangle(-4,8,88,57),true);
        var icon=new Bitmap(256,256);
        using var d=Graphics.FromImage(icon);
        Draw(d,stamp,new Rectangle(0,0,256,256),true);
        return icon;
    }

    static void Main(string[] args)
    {
        using var wide = Image.FromFile("art/store/orbit-wide.png");
        using var tall = Image.FromFile("art/store/orbit-portrait.png");
        using var app=Icon();
        Write(app,$"{Output}/steam/shortcut-256.png");
        if(args.Contains("--icon"))Write(app,AppPath);
        using var mini=new Bitmap(184,184);
        using(var g=Graphics.FromImage(mini))Draw(g,app,new Rectangle(0,0,184,184),true);
        Write(mini,$"{Output}/steam/community-184.jpg");
        foreach(var lang in new[]{"ko","en"})
        {
            using var logo=Mark(lang=="ko");
            // Title only, with transparent margins. Position by its optical centre.
            void Place(Graphics g, int w, int h, double cx, double cy, double width, double height)
            {
                double scale=Math.Min(width*w/logo.Width,height*h/logo.Height);
                int a=(int)Math.Round(scale*logo.Width),b=(int)Math.Round(scale*logo.Height);
                Draw(g,logo,new Rectangle((int)Math.Round(cx*w-a*.5),(int)Math.Round(cy*h-b*.5),a,b),true);
            }
            void Card(string path,int w,int h,double cx,double cy,double width,double height,double crop=.5)
            {
                bool portrait=w<=h;
                var bg=portrait?tall:wide;
                using var art=new Bitmap(w,h);
                using var g=Graphics.FromImage(art);
                int bh=Math.Max(h,(int)Math.Ceiling((double)w*bg.Height/bg.Width));
                Draw(g,bg,new Rectangle(0,-(int)Math.Round((bh-h)*crop),w,bh),false);
                if(width>0)Place(g,w,h,cx,cy,width,height);
                Write(art,$"{Output}/{path}.png");
            }
            string steam=$"steam/{lang}/",stove=$"stove/{lang}/";
            Card(steam+"header",920,430,.219,.39,.394,.74,.15);
            Card(steam+"library-header",920,430,.219,.39,.394,.74,.15);
            Card(steam+"small",462,174,.214,.405,.41,.765,.145);
            Card(steam+"main",1232,706,.219,.329,.381,.66);
            Card(steam+"vertical",748,896,.469,.201,.821,.356,.176);
            Card(steam+"library-cover",600,900,.482,.187,.863,.332);
            Card(stove+"landscape",1920,1080,.219,.329,.381,.66);
            Card(stove+"square",1080,1080,.375,.218,.695,.339,.443);
            if(lang=="ko")Card("steam/library-hero",3840,1240,0,0,0,0,.28);
            int lw=(int)Math.Round(720.0*logo.Width/logo.Height);
            using var mark=new Bitmap(lw,720);
            using(var g=Graphics.FromImage(mark))Draw(g,logo,new Rectangle(0,0,lw,720),true);
            Write(mark,$"{Output}/{steam}library-logo.png");
        }
        using var preview=new Bitmap(1392,924);
        using (var p=Graphics.FromImage(preview))
        {
            p.Clear(Hex(0x101724));
            void Sample(string path,int x,int y,int w)
            {
                using var src=Image.FromFile($"{Output}/{path}.png");
                int h=(int)Math.Round((double)w*src.Height/src.Width);
                Draw(p,src,new Rectangle(x,y,w,h),false);
            }
            Sample("steam/ko/main",20,20,760);
            Sample("steam/en/main",20,468,760);
            Sample("steam/ko/library-cover",794,20,285);
            Sample("steam/en/library-cover",1091,20,285);
            Sample("steam/ko/small",794,468,427);
            Sample("steam/en/small",794,642,427);
            Sample("stove/ko/square",1234,468,142);
            Sample("stove/en/square",1234,642,142);
            Sample("steam/ko/header",794,813,196);
            Sample("steam/en/header",1002,813,196);
            Sample("steam/shortcut-256",1234,813,92);
        }
        Write(preview,$"{Output}/preview.png");
        foreach(string lang in new[]{"ko","en"})
        {
            using var sheet=new Bitmap(1296,1870);
            using var context=Graphics.FromImage(sheet);
            context.Clear(Hex(0x101724));
            var frames=Directory.GetFiles($"art/store/screenshots/{lang}","*.png").Order().ToArray();
            if(frames.Length!=10)throw new InvalidDataException(lang);
            for(int i=0;i<frames.Length;i++)
            {
                using var shot=Image.FromFile(frames[i]);
                if(shot.Width!=1920||shot.Height!=1080)throw new InvalidDataException(frames[i]);
                var export=$"{Output}/screenshots/{lang}";
                Directory.CreateDirectory(export);
                File.Copy(frames[i],Path.Combine(export,Path.GetFileName(frames[i])),true);
                Draw(context,shot,new Rectangle(8+i%2*644,8+i/2*372,636,358),false);
            }
            Write(sheet,$"{Output}/screens-{lang}.jpg");
        }
    }
}
