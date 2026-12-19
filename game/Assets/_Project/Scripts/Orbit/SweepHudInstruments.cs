using UnityEngine;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        static readonly Color Steel = new Color(.14f,.215f,.30f);
        static readonly Color MetalEdge = new Color(.30f,.412f,.525f);
        static readonly Color DeckDisplay = new Color(.021f,.052f,.085f);
        static Rect InsetDeck(Rect r,float n) => new Rect(r.x+n,r.y+n,r.width-2*n,r.height-2*n);

        void DeckRivet(float x,float y)
        {
            CastBox(new Rect(x-3,y-3,6,7),DeckInk);
            CastBox(new Rect(x-2,y-2,4,4),MetalEdge);
            CastBox(new Rect(x-2,y,4,1),Steel);
        }

        void Vent(float x,float y,int count)
        {
            for(int i=0;i<count;i++,x+=5)
            {
                CastBox(new Rect(x,y,3,9),DeckInk);
                CastBox(new Rect(x,y+9,3,1),MetalEdge);
            }
        }

        void Lamp(float x,float y,Color c,float level=1)
        {
            CastBox(new Rect(x-4,y-4,9,9),DeckInk);
            CastBox(new Rect(x-2,y-2,5,5),Color.Lerp(Steel,c,level));
            if(level>.65f)CastBox(new Rect(x-2,y-2,4,1),Color.Lerp(c,Color.white,.48f));
        }

        // A steel frame around one large monitor. Keep depth outside the text area.
        void MonitorCase(Rect r)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var shadow=r;shadow.y+=5;
            KeyPlate(shadow,new Color(.006f,.012f,.025f,.88f));
            KeyPlate(r,DeckInk);
            KeyPlate(InsetDeck(r,2),MetalEdge);
            KeyPlate(InsetDeck(r,4),Steel);
            KeyPlate(InsetDeck(r,10),DeckInk);
            KeyPlate(InsetDeck(r,13),new Color(.056f,.098f,.154f));
            for(int i=0;i<2;i++)
            {
                float y=i==0?r.y+6:r.yMax-7;
                DeckRivet(r.x+7,y);DeckRivet(r.xMax-7,y);
                CastBox(new Rect(r.center.x-30,y-2,60,4),DeckInk);
                for(int j=0;j<3;j++)CastBox(new Rect(r.center.x-25+j*18,y-1,14,2),i==0?DeckBlue:MetalEdge);
            }
        }

        void Recess(Rect r,Color bg)
        {
            if(Event.current.type!=EventType.Repaint)return;
            KeyPlate(r,MetalEdge);
            var lip=r;lip.height-=2;
            KeyPlate(lip,DeckInk);
            KeyPlate(InsetDeck(r,3),bg);
        }

        void Instrument(Rect r,Color tint)
        {
            KeyPlate(r,DeckInk);
            KeyPlate(InsetDeck(r,1),Steel);
            KeyPlate(InsetDeck(r,3),DeckDisplay);
            MonitorLight(InsetDeck(r,4),tint);
            CastBox(new Rect(r.x+5,r.y+1,r.width-10,1),MetalEdge);
            CastBox(new Rect(r.x+1,r.y+9,2,r.height-18),tint);
            CastBox(new Rect(r.xMax-3,r.y+9,2,r.height-18),tint);
        }

        void IgnitionRail(float x,float y,int count,Color color,float fill)
        {
            for(int i=0;i<count;i++)
            {
                var c=i<fill*count?color:Steel;
                for(int j=0;j<3;j++)CastBox(new Rect(x+i*9-j*2,y+j*3,5,3),c);
            }
        }
    }
}
