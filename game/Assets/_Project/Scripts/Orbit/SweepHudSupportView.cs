using UnityEngine;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        // Pixel sprites are built once. The crown and the wings each arrive on a different beat.
        static Texture2D supportGem, supportWing, supportCrown;
        static readonly Color TipBlue = new Color(.27f,.91f,1);
        static readonly Color TipPurple = new Color(.79f,.60f,1);
        static readonly Color TipGold = new Color(1,.805f,.26f);
        static Color SupportInk(int level) => level switch
        {
            5 => new Color(1,.36f,.34f), 6 => new Color(.36f,1,.81f),
            7 => new Color(.79f,.94f,1), 8 => new Color(1,.88f,.41f),
            4 => TipGold, 3 => TipPurple, _ => TipBlue
        };

        void SupportBadge(Vector2 c, int tier, float beat)
        {
            if (!supportGem)
            {
                supportGem = HudGlyph("Heart medal", 11,
                    0b01110001110,0b11111011111,0b11111111111,0b11111111111,0b11111111111,
                    0b01111111110,0b00111111100,0b00011111000,0b00001110000,0b00000100000);
                supportWing = HudGlyph("Medal wing", 6,0b110000,0b111110,0b011111,
                    0b001111,0b011111,0b000111,0b001111,0b000011);
                supportCrown = HudGlyph("Kessler crown", 9,0b000010000,0b100111001,0b111111111,0b011111110,0b011111110);
            }
            Color ink = SupportInk(tier);
            float y = c.y - Mathf.Round(beat*4);
            if (tier >= 3)
            {
                for (int side = -1; side <= 1; side+=2)
                {
                    var wing = new Rect(c.x+side*31,y-10-Mathf.Round(beat*3),-side*12,16);
                    GUI.color = ink;
                    GUI.DrawTextureWithTexCoords(wing, supportWing, new Rect(0,0,1,1));
                }
            }
            if (tier >= 4)
            {
                GUI.color = ink;
                GUI.DrawTexture(new Rect(c.x-9,y-29,18,10),supportCrown);
            }
            GUI.color = new Color(.36f,.075f,.20f);
            GUI.DrawTexture(new Rect(c.x-16,y-11,33,30),supportGem);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(c.x-16,y-14,33,30),supportGem);
            GUI.color = tier == 4 ? new Color(1,.24f,.34f) : ink;
            GUI.DrawTexture(new Rect(c.x-14,y-12,29,26),supportGem);
            GUI.color = Color.white;
            CastBox(new Rect(c.x-10,y-9,6,3), Color.white);
            CastBox(new Rect(c.x-11,y-6,3,3), Color.white);
            CastBox(new Rect(c.x+3,y+2,4,3), new Color(1,.89f,.68f));
        }

        // Tiny coins follow two short parabolic arcs, then land back on the card.
        void SupportSpray(Rect r, float age, int count, Color ink)
        {
            for (int i=0;i<count;i++)
            {
                float progress=(age-(i%6)*.055f)/(.78f+.08f*(i%4));
                if (progress<=0 || progress>=1) continue;
                float start=i%2==0?35:r.width-34;
                float x=r.x+Mathf.Round(Mathf.Lerp(start,12+(i*73)%264,progress));
                float y=r.y-Mathf.Round(4*progress*(1-progress)*(24+i*41%68));
                if (i%3==0)
                {
                    float d=2+Mathf.Round(4*Mathf.Sin(Mathf.PI*progress));
                    CastBox(new Rect(x-d,y-1,2*d,2),ink);
                    CastBox(new Rect(x-1,y-d,2,2*d),Color.white);
                    continue;
                }
                float w=1+Mathf.Round(4*Mathf.Abs(Mathf.Cos((i+progress*5)*Mathf.PI)));
                CastBox(new Rect(x-w,y-4,w*2,10),new Color(.57f,.23f,.09f));
                CastBox(new Rect(x-w,y-5,w*2,9),ink);
                if(w>2)CastBox(new Rect(x-w+2,y-7,w*2-4,13),ink);
                CastBox(new Rect(x-1,y-4,2,6),Color.white);
            }
        }

        void DrawSupport(Rect box)
        {
            if (!SupportLive || Blocking || launchT>0) return;
            if (!victorySupport && (sim.R.launchGate!=null || supportAmount<1)) return;
            int level = supportTier;
            bool flood = level>=4;
            float age=(float)(sim.R.t-supportAt);
            float tail=supportFollowing ? (float)FloodLength : (float)(supportUntil-sim.R.t);
            float elapsed = supportBeat==0 ? age : age-(flood?(float)FloodBeats[supportBeat-1]:supportBeat==1?.76f:1.62f);
            float jump=reduceMotion ? 0 : Mathf.Sin(Mathf.PI*Mathf.Clamp01(elapsed/.24f));
            float enter=supportFrom>0 ? 1 : Mathf.SmoothStep(0,1,age/.18f);
            float intro=reduceMotion ? 1 : enter*Mathf.SmoothStep(0,1,tail/.27f);
            if(intro<=0) return;
            var r=new Rect(box.x,box.y-(flood?88:81),box.width,flood?82:75);
            var safe = new Rect(r.x-6,r.y-22,r.width+12,r.height+32);
            if (safe.Contains(Event.current.mousePosition) || game.aimOn && !sim.AutoControlling && safe.Contains(SimGui(game.aimPx))) return;
            r.x-=Mathf.Round((1-intro)*(box.x+box.width+16));
            var old=GUI.matrix;
            if (!reduceMotion)
            {
                float s = 1+jump*(flood?.028f:.016f);
                GUIUtility.ScaleAroundPivot(Vector2.one*s,r.center);
            }
            Color ink=SupportInk(level);
            Color bg=level switch {
                8 => new Color(.16f,.06f,.25f), 7 => new Color(.05f,.12f,.21f),
                6 => new Color(.09f,.05f,.18f), 5 => new Color(.20f,.03f,.07f),
                4 => new Color(.115f,.052f,.112f), 3 => new Color(.10f,.051f,.19f), _ => new Color(.02f,.091f,.15f)
            };
            Color edge=Color.Lerp(bg,ink,.49f);
            // Stepped card backs build up as more viewers join in.
            int stack = flood ? Mathf.Min(2,supportBeat) : level==3 ? 1 : 0;
            for(int j=stack;j>0;j--)
            {
                float rise=reduceMotion || !flood || j<supportBeat ? 1 : Mathf.SmoothStep(0,1,elapsed/.18f);
                var back=new Rect(r.x+10*j,r.y-7*(j-1)-Mathf.Round(7*rise),r.width-20*j,12);
                CastBox(back,bg);
                Frame(back,SupportInk(level-j),2);
            }
            if(!reduceMotion)
            {
                SupportSpray(r,age,flood?18:level==3?9:5,ink);
                if(flood)SupportSpray(r,age-1.41f,12,TipGold);
            }
            CastBox(new Rect(r.x+3,r.y+4,r.width,r.height),new Color(0,0,0,.6f));
            CastBox(r,bg);
            Frame(r,ink,2);
            float tx=r.x+73, w=r.width-82, bar=flood?30:26;
            var strip=new Rect(tx-6,r.y+2,r.width-69,bar);
            CastBox(strip,ink);
            if (level == 6)
                for (int i=0;i<24;i++)
                    CastBox(new Rect(strip.x+i*strip.width/24,strip.y,strip.width/24+1,bar),
                        Color.HSVToRGB(i/24f,.48f,1));
            CastBox(new Rect(strip.x,strip.y,strip.width,2),Color.Lerp(ink,Color.white,.68f));
            if(!reduceMotion && flashLv==0 && elapsed<.33f)
            {
                float l=strip.x+Mathf.Round((strip.width-14)*elapsed/.33f);
                CastBox(new Rect(l,strip.y,10,bar),new Color(1,1,1,.34f));
                CastBox(new Rect(l+12,strip.y,2,bar),Color.white);
            }
            CastBox(new Rect(strip.x,r.y+bar+2,strip.width,2),edge);
            for (int i=0;i<6;i++)
            {
                int dx=3*i;
                CastBox(new Rect(r.x+4+dx,r.y+4,2,2),edge);
                CastBox(new Rect(r.x+63-dx,r.yMax-6,2,2),edge);
            }
            SupportBadge(new Vector2(r.x+34,r.center.y+(flood?5:1)),level,jump);
            bool settled = supportFinalChain > 0;
            string heading = victorySupport ? UiText("격파 후원","BOSS TIPS") :
                settled ? UiText("후원 합계","TIP TOTAL") :
                level>=5 ? EncoreName(level) :
                flood ? UiText("후원 폭주","TIP RUSH") : UiText("연쇄 후원","CHAIN TIP");
            string who = supportLead.Name;
            if(supportBeat>0 && !victorySupport)
                who += UiText(" 외 "+supportBeat+"명"," + "+supportBeat);
            if (settled) who += UiText($" · 최고 {supportFinalChain}연쇄", $" · Best ×{supportFinalChain}");
            else if (supportFollowing && sim.R.tier == level)
                who += UiText($" · {sim.R.chain}연쇄", $" · ×{sim.R.chain}");
            double n = reduceMotion || settled ? supportAmount : supportFrom+(supportAmount-supportFrom)*Mathf.SmoothStep(0,1,age/.55f);
            string payout = victorySupport ? UiText($"{supportBeat+1}명 참여",supportBeat==0?"1 fan":$"{supportBeat+1} fans") :
                (settled ? "" : "+")+KNum.Fmt(System.Math.Max(1,n));
            ReportText(new Rect(tx+2,r.y+(flood?9:7),76,20),"<b>"+heading+"</b>",13,"1b1124");
            ReportText(new Rect(tx+79,r.y+(flood?6:5),w-81,bar-3),"<b>"+payout+"</b>",flood?19:17,"1b1124",cost);
            ReportText(new Rect(tx+1,r.y+bar+8,w-1,19),who,13,flood?"ffda75":level==3?"d8b5ff":"88f5ff");
            ReportText(new Rect(tx+1,r.y+bar+26,w-1,21),supportLead.text,14,"fff9f5");
            GUI.matrix=old;
            if (flood)
            {
                Frame(box,Color.Lerp(edge,ink,.58f+jump*.4f),1);
                CastBox(new Rect(box.x+2,box.yMax-2,Mathf.Floor((box.width-4)*Mathf.Clamp01(tail/(float)FloodLength)),2),ink);
            }
        }
    }
}
