using UnityEngine;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        bool SupportFireworksOn => supportTier >= 4 && SupportIntro && !reduceMotion && flashLv == 0
            && (sim.R.launchGate == null || victorySupport && sim.R.launchGate.dead)
            && launchT <= 0 && !Blocking;

        SupportFireworks fireworks;

        // Render before the HUD, under the chain title, warnings and scrolling chat.
        void DrawSupportFireworks()
        {
            if (Event.current.type != EventType.Repaint || !SupportFireworksOn) return;
            var viewport = game.ViewRect;
            var bounds = new Rect(viewport.x / scale, viewport.y / scale - oy, viewport.width / scale, viewport.height / scale);
            var sight = game.aimOn ? SimGui(game.aimPx) : new Vector2(-100,-100);
            var cursor = (sight - bounds.position) * (SweepGame.WorldPixelWidth / bounds.width);
            fireworks ??= new SupportFireworks();
            fireworks.Draw(bounds, (float)(sim.R.t - supportAt), cursor, victorySupport, supportTier);
        }

        // One point-sampled layer at the flight grid resolution. Only rasterize while
        // a celebration is on air. No particle GameObjects and no game RNG usage.
        sealed class SupportFireworks
        {
            const int Width = SweepGame.WorldPixelWidth, Top = 52, Height = 410;
            readonly Color32[] pixels = new Color32[Width * Height];
            readonly Texture2D layer = new Texture2D(Width,Height,TextureFormat.RGBA32,false) {
                name="Kessler festival", hideFlags=HideFlags.HideAndDontSave, filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp
            };
            static readonly Color32 Gold = new Color32(255,191,51,255);
            static readonly Color32 Rose = new Color32(255,79,145,255);
            static readonly Color32 Aqua = new Color32(69,226,255,255);
            static readonly Color32 Lilac = new Color32(195,124,255,255);
            static readonly Color32 Hot = new Color32(255,252,205,255);
            static readonly Color32 Red = new Color32(255,44,68,255);
            static readonly Color32 Flame = new Color32(255,119,41,255);
            static readonly Color32 Ice = new Color32(136,203,255,255);
            static readonly Color32 Platinum = new Color32(234,252,255,255);
            static readonly Color32[] Spectrum = {
                Red, Flame, Gold, new Color32(127,255,113,255), Aqua, new Color32(104,144,255,255), Lilac, Rose
            };
            static readonly Vector2[] Crown = {
                new Vector2(-1,-.52f),new Vector2(-.44f,-.07f),new Vector2(0,-.86f),
                new Vector2(.44f,-.07f),new Vector2(1,-.52f),new Vector2(.73f,.52f),
                new Vector2(-.73f,.52f),new Vector2(-1,-.52f)
            };
            enum Pattern { Burst, Rainbow, Diamond, Crown }
            Vector2 sight;
            int lastFrame = -1, lastTier;

            public void Release() => Object.Destroy(layer);

            public void Draw(Rect bounds,float time,Vector2 cursor,bool victory,int tier)
            {
                int frame = Mathf.RoundToInt(time*30);
                if (frame!=lastFrame || tier!=lastTier)
                {
                    lastFrame=frame;
                    lastTier=tier;
                    sight=cursor;
                    System.Array.Clear(pixels,0,pixels.Length);
                    float t=frame/30f;
                    if (victory)
                    {
                        Shell(t,0, 148,175,106,Gold,starRing:true);
                        Shell(t,0, 812,175,106,Gold,starRing:true);
                        Shell(t,1, 292,151,76,Aqua);
                        Shell(t,1, 668,151,76,Aqua);
                        Shell(t,2, 837,312,110,Rose);
                        Shell(t,2, 111,185,85,Rose,heart:true);
                        Shell(t,3, 767,194,142,Lilac);
                        Shell(t,4, 228,167,113,Aqua);
                        Shell(t,5, 156,169,165,Gold,finale:true);
                        Shell(t,5, 788,185,176,Gold,finale:true);
                        Shell(t-.22f,5, 300,147,71,Gold,starRing:true);
                        Shell(t-.22f,5, 660,147,71,Gold,starRing:true);
                    }
                    else if (tier>=5) Encore(t,tier);
                    else
                    {
                        Shell(t,0, 185,164,151,Gold);
                        Shell(t,1, 801,202,161,Aqua);
                        Shell(t,2, 115,191,88,Rose,heart:true);
                        Shell(t,3, 709,136,117,Lilac);
                        Shell(t,4, 837,312,112,Rose);
                        Shell(t,4, 272,144,91,Aqua);
                        Shell(t,5, 149,166,173,Gold,finale:true);
                        Shell(t,5, 776,191,188,Gold,finale:true);
                        Shell(t-.22f,5, 316,145,76,Rose);
                        Shell(t-.22f,5, 648,146,82,Gold);
                    }
                    layer.SetPixelData(pixels,0);
                    layer.Apply(false,false);
                }
                float unit=bounds.width/Width;
                GUI.DrawTexture(new Rect(bounds.x,bounds.y+Top*unit,bounds.width,Height*unit),layer);
            }

            void Encore(float t,int tier)
            {
                switch (tier)
                {
                    case 5:
                        Shell(t,0,165,167,110,Red,heart:true);
                        Shell(t,1,788,207,133,Red,heart:true);
                        Shell(t,2,288,139,85,Flame);
                        Shell(t,3,847,306,115,Red);
                        Shell(t,4,117,164,108,Red);
                        Shell(t,4,690,141,81,Flame);
                        Shell(t,5,218,170,120,Red,heart:true);
                        Shell(t,5,764,203,157,Red,heart:true);
                        break;
                    case 6:
                        Shell(t,0,813,210,143,Aqua,pattern:Pattern.Rainbow);
                        Shell(t,1,164,176,131,Rose,pattern:Pattern.Rainbow);
                        Shell(t,2,672,120,73,Lilac,starRing:true);
                        Shell(t,3,291,146,83,Gold,starRing:true);
                        Shell(t,4,819,312,120,Gold,pattern:Pattern.Rainbow);
                        Shell(t,5,163,164,161,Lilac,finale:true,pattern:Pattern.Rainbow);
                        Shell(t,5,770,170,168,Aqua,finale:true,pattern:Pattern.Rainbow);
                        break;
                    case 7:
                        Shell(t,0,240,148,92,Ice,starRing:true);
                        Shell(t,0,720,148,92,Ice,starRing:true);
                        Shell(t,1,130,181,117,Platinum,pattern:Pattern.Diamond);
                        Shell(t,1,831,207,145,Platinum,pattern:Pattern.Diamond);
                        Shell(t,2,766,307,93,Ice);
                        Shell(t,3,226,187,126,Platinum,pattern:Pattern.Diamond);
                        Shell(t,4,732,169,110,Ice,starRing:true);
                        Shell(t,5,146,174,153,Platinum,finale:true);
                        Shell(t,5,816,208,171,Platinum,finale:true);
                        Shell(t-.18f,5,272,141,80,Platinum,pattern:Pattern.Diamond);
                        Shell(t-.18f,5,675,141,80,Platinum,pattern:Pattern.Diamond);
                        break;
                    case 8:
                        Shell(t,0,146,172,118,Lilac);
                        Shell(t,1,822,200,145,Lilac);
                        Shell(t,2,216,169,137,Gold,pattern:Pattern.Crown);
                        Shell(t,2,744,169,137,Gold,pattern:Pattern.Crown);
                        Shell(t,3,803,302,92,Gold,starRing:true);
                        Shell(t,4,116,145,93,Lilac,starRing:true);
                        Shell(t,5,153,188,172,Gold,finale:true);
                        Shell(t,5,801,209,182,Gold,finale:true);
                        Shell(t-.22f,5,242,140,102,Hot,pattern:Pattern.Crown);
                        Shell(t-.22f,5,718,140,102,Hot,pattern:Pattern.Crown);
                        break;
                }
            }

            // Distinct fireworks alternate with each arriving tip. After the initial
            // impulse, drag slows the outward motion while gravity pulls the tips down.
            void Shell(float time,int beat,int x,int y,int radius,Color32 tint,bool heart=false,bool finale=false,
                bool starRing=false,Pattern pattern=Pattern.Burst)
            {
                float age=time-(float)FloodBeats[beat];
                float life=finale?1.54f:1.28f;
                float rise=beat==0?.31f:.46f;
                if (age < -rise || age >= life) return;
                if (age<.16f)
                {
                    for(int i=36;i>=0;i--)
                    {
                        float p=1+(age-i*.0045f)/rise;
                        if(p<0 || p>1) continue;
                        float a=1-i/37f, side=x<Width/2?-1:1;
                        float px=x+side*(1-p)*(x<110 || x>850?28:93);
                        float py=y+(440-y)*(1-p)*(.6f+.4f*(1-p));
                        if(i>5 && i%3==0) px+=(i%7-3)*2;
                        Spark(px,py,tint,a,i==0?6:0);
                    }
                }
                if (age<0) return;

                float u=age/life;
                float pop=Mathf.Clamp01(1-age/.23f);
                float distanceToAim=(sight-new Vector2(x,y)).magnitude;
                if(pop>0 && distanceToAim>45)
                {
                    // Warm light around the initial detonation fades before the streamers fall.
                    for(int dy=-46;dy<=46;dy++)
                    for(int dx=-46;dx<=46;dx++)
                    {
                        float light=1-(dx*dx+dy*dy)/(46f*46f);
                        if(light>0)Dot(x+dx,y+dy,tint,.46f*pop*light*light*light);
                    }
                    Spark(x,y,tint,pop,Mathf.CeilToInt(pop*21));
                }
                bool shaped=heart || starRing || pattern==Pattern.Crown || pattern==Pattern.Diamond;
                int rays=pattern==Pattern.Crown?112:starRing?90:shaped?72:finale?64:38;
                // All rays share the same drag and vertical acceleration. Sample
                // the path once, then rotate it to each star's launch direction.
                int tail=finale?33:23;
                float span=shaped && !heart?.15f:finale?.32f:.25f;
                int samples=Mathf.Min(tail,Mathf.FloorToInt(u*tail/span));
                for(int j=0;j<=samples;j++)
                {
                    float at=u-span*j/tail;
                    reach[j]=radius*(1-Mathf.Exp(-4.9f*at));
                    fall[j]=at*at*(finale?136:shaped?47:76);
                }
                float phase=x*.027f;
                for(int i=0;i<rays;i++)
                {
                    float theta=i*2*Mathf.PI/rays+(heart?0:phase);
                    float sx=Mathf.Sin(theta), sy=Mathf.Cos(theta);
                    float seed=(i*37+x)%97/97f;
                    float speed=.73f+.27f*seed;
                    if(pattern==Pattern.Crown)
                    {
                        int k=i/16;
                        var p=Vector2.Lerp(Crown[k],Crown[k+1],(i%16)/16f);
                        sx=p.x; sy=p.y; speed=1;
                    }
                    else if(pattern==Pattern.Diamond)
                    {
                        float angle=i*2*Mathf.PI/rays;
                        sx=Mathf.Sin(angle); sy=Mathf.Cos(angle);
                        sx=sx*sx*sx*.82f; sy=sy*sy*sy; speed=1;
                    }
                    else if(starRing)
                    {
                        float side=i*10f/rays;
                        int k=(int)side;
                        var p=Vector2.Lerp(StarPoint(k),StarPoint(k+1),side-k);
                        sx=p.x; sy=p.y; speed=1;
                    }
                    else if(heart)
                    {
                        sx=sx*sx*sx;
                        sy=-(13*sy-5*Mathf.Cos(2*theta)-2*Mathf.Cos(3*theta)-Mathf.Cos(4*theta))/16;
                        speed=1f;
                    }
                    else if(i%3==0) speed*=.65f;
                    Color32 color=tint;
                    if (pattern==Pattern.Rainbow) color=Spectrum[(int)(8*Mathf.Repeat(theta/(2*Mathf.PI),1))%8];
                    else if (i%3==0 && !shaped)
                        color=lastTier switch { 7 => Ice, 8 => finale?Lilac:Gold, _ => finale?Rose:Gold };
                    float fade=Mathf.Clamp01((1-u-(shaped?0:seed*.19f))*3);
                    if(fade<=0)continue;
                    for(int j=samples;j>=0;j--)
                    {
                        if(j>3 && (j+i)%4==0)continue;
                        float f=j/(float)tail;
                        float distance=reach[j]*speed;
                        float px=x+sx*distance;
                        float py=y+sy*distance+fall[j];
                        int star=j==0 && i%4==0 ? 5+Mathf.RoundToInt(2*Mathf.Sin(23*age+i)) : 0;
                        if (pattern==Pattern.Crown && j==0 && i%32==0 && i<=64) star=11;
                        float brightness=j==0?1f:(shaped && !heart?.7f:.89f)*(1-f*f);
                        if(j==0 && !shaped && u>.47f)brightness*=.88f+.12f*Mathf.Cos(42*u+i);
                        Spark(px,py,color,fade*brightness,star);
                    }
                }
            }

            static Vector2 StarPoint(int n)
            {
                float a=Mathf.PI*.2f*n;
                return new Vector2(Mathf.Sin(a),-Mathf.Cos(a))*((n&1)==0?1f:.49f);
            }

            readonly float[] reach = new float[34], fall = new float[34];

            void Spark(float x,float y,Color32 tint,float alpha,int star)
            {
                // Fade at the flight instruments, inside the firing lane and at the crosshair.
                alpha*=Mathf.Clamp01((Mathf.Abs(x-Width/2)-92)/55);
                alpha*=Mathf.Clamp01(Mathf.Min(y-Top,Top+Height-y)/22);
                if(x<330)alpha*=Mathf.Clamp01((310-y)/35);
                float aimDx=x-sight.x,aimDy=y-sight.y;
                alpha*=Mathf.Clamp01((aimDx*aimDx+aimDy*aimDy-900)/1900);
                if(alpha<.04f)return;
                int ix=Mathf.RoundToInt(x),iy=Mathf.RoundToInt(y);
                if(alpha>.27f)
                {
                    float rim=alpha*.89f;
                    Dot(ix+1,iy,tint,rim); Dot(ix-1,iy,tint,rim);
                    Dot(ix,iy+1,tint,rim); Dot(ix,iy-1,tint,rim);
                    if(alpha>.86f || star>0)
                    {
                        for(int dy=-3;dy<=3;dy++)
                        for(int dx=-3;dx<=3;dx++)
                        {
                            int rr=dx*dx+dy*dy;
                            if(rr>1 && rr<13)Dot(ix+dx,iy+dy,tint,rim*1.5f/rr);
                        }
                    }
                }
                for(int i=1;i<=star;i++)
                {
                    float a=alpha*(1.1f-i*.85f/star);
                    Dot(ix+i,iy,tint,a); Dot(ix-i,iy,tint,a);
                    Dot(ix,iy+i,tint,a); Dot(ix,iy-i,tint,a);
                }
                Dot(ix,iy,alpha>.895f?Hot:tint,alpha);
            }

            void Dot(int x,int y,Color32 c,float alpha)
            {
                if((uint)x>=Width || (uint)(y-Top)>=Height)return;
                int n=(Top+Height-1-y)*Width+x;
                int a=Mathf.Min(255,Mathf.RoundToInt(255*alpha));
                if(a<=pixels[n].a)return;
                c.a=(byte)a;
                pixels[n]=c;
            }
        }
    }
}
