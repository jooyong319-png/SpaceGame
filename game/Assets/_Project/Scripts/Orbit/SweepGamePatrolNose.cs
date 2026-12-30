using UnityEngine;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        // The trajectory is a screen projection. Tilt its axis into the glass and
        // project a ring around it, keeping the original combat pixel grid.
        readonly struct ShotAxis
        {
            readonly Vector2Int centre;
            readonly Vector2 heading;
            readonly float r, lateral, forward;
            public float FaceWidth => forward;

            public ShotAxis(Vector2Int centre,int radius,float angle,float flight,float initialTilt=.23f)
            {
                this.centre=centre;
                r=radius;
                heading=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                float tilt=Mathf.SmoothStep(initialTilt,1.50f,Mathf.InverseLerp(.18f,.99f,flight));
                lateral=Mathf.Cos(tilt);
                forward=Mathf.Sin(tilt);
            }

            public Vector2Int Point(float length,float side=0,float height=0)
            {
                float x=length*lateral-height*forward;
                float pixel=r/(1-.12f*(length*forward+height*lateral));
                return centre+new Vector2Int(Mathf.RoundToInt(pixel*(x*heading.x-side*heading.y)),
                    Mathf.RoundToInt(pixel*(x*heading.y+side*heading.x)));
            }

            public Vector2Int Rim(float length,float radius,float angle,float offset=0) =>
                Point(length,offset+radius*Mathf.Sin(angle),radius*Mathf.Cos(angle));
        }

        // One tapered band. Skip rear faces as the nose turns towards the viewer.
        void NoseBand(ShotAxis axis,float back,float outer,float front,float inner,int sides,
            float roll,Color32 shadow,Color32 lit,float offset=0)
        {
            var a=axis.Rim(back,outer,roll,offset);
            var b=axis.Rim(front,inner,roll,offset);
            for(int i=1;i<=sides;i++){
                float theta=roll+i*(2*Mathf.PI/sides);
                var c=axis.Rim(back,outer,theta,offset);
                var d=axis.Rim(front,inner,theta,offset);
                var edge=c-a;
                var slope=b-a;
                if(edge.x*slope.y<=edge.y*slope.x){
                    // Fixed upper-left key light, quantized to metal bands.
                    float facing=(edge.y*.54f+edge.x*.84f)/Mathf.Max(1,edge.magnitude);
                    float light=facing>.92f?1:facing>.5f?.73f:facing>.07f?.52f:facing>-.55f?.29f:.09f;
                    var panel=Color32.Lerp(shadow,lit,light);
                    Facet(a,c,b,panel);Facet(b,c,d,panel);
                    StrokeShot(a,c,Color32.Lerp(shadow,panel,.40f));
                    if(facing>.9f)StrokeShot(b,d,BPWhite);
                }
                a=c;b=d;
            }
        }

        void DrawAxialRound(int zone,Vector2Int p,int r,float angle,float spin,float flight,Color32 ink)
        {
            var axis=new ShotAxis(p,r,angle,flight);
            var baseInk=new Color32(23,19,36,255);
            var iron=new Color32(92,104,132,255);
            var shadow=Color32.Lerp(baseInk,ink,.30f);
            var shine=Color32.Lerp(ink,BPWhite,.65f);
            int line=1+r/40;

            void Lens(Vector2Int at,float scale,Color32 glow){
                int size=Mathf.Max(2,Mathf.RoundToInt(scale*r));
                BDisc(at.x,at.y,size+line,baseInk);
                BDisc(at.x,at.y,size,glow);
                BDisc(at.x,at.y,size*2/3,shine);
                BDisc(at.x-1,at.y+1,Mathf.Max(1,size/3),BPWhite);
            }

            void Rivets(float length,float radius,int count,float roll){
                if(r<32)return;
                for(int i=0;i<count;i++){
                    float a=roll+i*6.283185f/count;
                    var at=axis.Rim(length,radius,a);
                    BDisc(at.x,at.y,line+1,baseInk);
                    BDisc(at.x,at.y,line-1,shine);
                }
            }

            switch(zone){
                case 0: // A single armoured casing from the exhaust to the glowing fuse.
                    var graphite=new Color32(45,42,63,255);
                    var nickel=new Color32(151,155,176,255);
                    var amber=new Color32(255,191,62,255);
                    float bank=Mathf.SmoothStep(.54f,.84f,flight);
                    NoseBand(axis,-.97f,.35f,-.82f,.43f,12,bank,baseInk,iron);
                    NoseBand(axis,-.82f,.43f,-.71f,.44f,12,bank,shadow,amber);
                    NoseBand(axis,-.71f,.44f,-.34f,.67f,12,bank,baseInk,nickel);
                    NoseBand(axis,-.34f,.67f,-.09f,.82f,16,bank,baseInk,iron);
                    NoseBand(axis,-.09f,.82f,.05f,.85f,16,bank,baseInk,nickel);
                    NoseBand(axis,.05f,.85f,.23f,.78f,16,bank,baseInk,graphite);
                    NoseBand(axis,.23f,.78f,.42f,.65f,16,bank,graphite,iron);
                    NoseBand(axis,.42f,.65f,.61f,.42f,16,bank,baseInk,nickel);
                    Rivets(.32f,.73f,8,bank+.39f);
                    // Raised longitudinal armour ribs narrow towards the tip.
                    for(int i=0;i<4;i++){
                        float a=bank+i*Mathf.PI*.5f;
                        float sight=Mathf.Cos(a)+axis.FaceWidth;
                        if(sight<=0)continue;
                        float width=.17f*Mathf.SmoothStep(0,1,sight*5);
                        var lipL=axis.Rim(.18f,.91f,a-width);
                        var lipR=axis.Rim(.18f,.91f,a+width);
                        var leadL=axis.Rim(.67f,.40f,a-width*1.75f);
                        var leadR=axis.Rim(.67f,.40f,a+width*1.75f);
                        var plate=lipL.y>p.y?iron:graphite;
                        // Hide the rear skirt behind the forward edge as we turn.
                        float reveal=Mathf.Clamp01((.94f-axis.FaceWidth)*2)*Mathf.Clamp01(Mathf.Cos(a)*4);
                        if(reveal>0){
                            var rearL=axis.Rim(.18f-.72f*reveal,.91f,a-width);
                            var rearR=axis.Rim(.18f-.72f*reveal,.91f,a+width);
                            Facet(rearL,rearR,lipR,graphite);Facet(rearL,lipL,lipR,plate);
                            StrokeShot(rearL,lipL,baseInk,line);
                        }
                        Facet(lipL,lipR,leadR,plate);Facet(lipL,leadR,leadL,plate);
                        StrokeShot(lipL,leadL,baseInk,line);
                        StrokeShot(lipR,leadR,lipR.y>p.y?nickel:iron);
                        StrokeShot(lipL,lipR,nickel);
                        StrokeShot(axis.Rim(.32f,.78f,a-.09f),axis.Rim(.32f,.78f,a+.09f),amber,line);
                    }
                    NoseBand(axis,.60f,.44f,.71f,.38f,8,bank,iron,nickel);
                    NoseBand(axis,.71f,.38f,.83f,.26f,8,bank,baseInk,graphite);
                    NoseBand(axis,.83f,.26f,.88f,.20f,12,bank,shadow,amber);
                    Lens(axis.Point(.91f),.185f+.028f*flight,ink);
                    break;
                case 1: // Four landing clamps fold out behind a pulsing amber fuse.
                    float turn=spin*.41f;
                    float open=Mathf.SmoothStep(.59f,.94f,Mathf.InverseLerp(.24f,.76f,flight));
                    for(int i=0;i<4;i++){
                        float a=turn+i*1.5708f;
                        var hinge=axis.Rim(-.26f,.43f,a);
                        var arm=axis.Rim(-.42f,open,a);
                        var l=axis.Rim(-.42f,open,a-.21f);
                        var h=axis.Rim(-.42f,open,a+.21f);
                        StrokeShot(hinge,arm,baseInk,4+2*line);
                        StrokeShot(hinge,arm,iron,2*line);
                        StrokeShot(l,h,baseInk,5+3*line);
                        StrokeShot(l,h,ink,2+3*line);
                        StrokeShot(l,h,shine,line);
                    }
                    NoseBand(axis,-.69f,.43f,-.23f,.72f,16,turn,baseInk,iron);
                    NoseBand(axis,-.23f,.72f,.06f,.79f,16,turn,shadow,ink);
                    NoseBand(axis,.06f,.79f,.23f,.66f,16,turn,iron,shine);
                    NoseBand(axis,.23f,.66f,.44f,.52f,16,turn,baseInk,iron);
                    NoseBand(axis,.44f,.52f,.63f,.29f,16,turn,baseInk,BPLight);
                    Rivets(.29f,.61f,8,turn+.39f);
                    for(int i=0;i<4;i++){
                        float a=turn+i*1.5708f;
                        var ankle=axis.Rim(-.42f,open,a);
                        var socket=axis.Rim(.38f,.57f,a);
                        if(flight>.62f || Mathf.Cos(a)>0){
                            StrokeShot(ankle,socket,baseInk,2+line*3);
                            StrokeShot(ankle,socket,iron,line*3);
                            StrokeShot(ankle,socket,shine,line);
                        }
                        StrokeShot(socket,axis.Rim(.62f,.31f,a),baseInk,2+line);
                        StrokeShot(axis.Rim(.40f,.53f,a),axis.Rim(.55f,.38f,a),ink,line);
                    }
                    Lens(axis.Point(.65f),.235f+.025f*Mathf.Sin(spin*3),ink);
                    break;
                case 2: // Three hooked blades folded around a steel harpoon.
                    NoseBand(axis,-.94f,.24f,-.10f,.26f,10,0,baseInk,BPLight);
                    NoseBand(axis,-.47f,.73f,-.16f,.57f,12,spin*.22f,baseInk,iron);
                    NoseBand(axis,-.16f,.57f,.27f,.22f,12,spin*.22f,shadow,ink);
                    Rivets(-.28f,.64f,12,spin*.22f+.2f);
                    for(int i=0;i<3;i++){
                        float a=spin*.22f+i*2.0944f;
                        var hook=axis.Rim(-.41f,.99f,a-.16f);
                        var spine=axis.Rim(.14f,.62f,a);
                        var tip=axis.Point(.86f);
                        var left=axis.Rim(-.06f,.55f,a+.55f);
                        var right=axis.Rim(-.06f,.55f,a-.47f);
                        Facet(left,hook,tip,shadow);Facet(right,hook,tip,ink);
                        Facet(left,hook,spine,baseInk);Facet(right,hook,spine,shadow);
                        StrokeShot(hook,spine,ink,line);StrokeShot(spine,tip,shine,line);
                        StrokeShot(right,tip,BPWhite);
                        StrokeShot(left,spine,ink);
                    }
                    NoseBand(axis,.26f,.29f,1,0,6,spin*.22f,baseInk,shine);
                    Lens(axis.Point(.97f),.068f,ink);
                    break;
                case 3: // A turning drill. Three helical flutes wrap a tapered bit.
                    NoseBand(axis,-.69f,.86f,-.37f,.97f,12,spin,baseInk,iron);
                    NoseBand(axis,-.37f,.97f,-.21f,.82f,12,spin,baseInk,ink);
                    NoseBand(axis,-.21f,.82f,.22f,.55f,18,spin,baseInk,ink);
                    NoseBand(axis,.22f,.55f,.62f,.29f,18,spin,shadow,shine);
                    NoseBand(axis,.62f,.29f,.99f,0,12,spin,iron,shine);
                    Rivets(-.30f,.89f,12,spin);
                    for(int k=0;k<3;k++){
                        float start=spin+k*2.0944f;
                        var last=axis.Rim(-.22f,.87f,start);
                        for(int j=1;j<=23;j++){
                            float t=j/24f, theta=start+4.8f*t;
                            var edge=axis.Rim(-.22f+t*1.21f,.87f*(1-t),theta);
                            var lip=axis.Rim(-.22f+t*1.21f,.87f*(1-t),theta+.44f);
                            if(Mathf.Cos(theta)>-Mathf.SmoothStep(.12f,1.01f,flight*1.6f)){
                                int width=1+Mathf.RoundToInt(r*.12f*(1-t));
                                StrokeShot(last,edge,baseInk,width);
                                Facet(last,edge,lip,ink);
                                StrokeShot(edge,lip,ink,Mathf.Max(1,width/2));
                                StrokeShot(last,edge,shine);
                            }
                            last=edge;
                        }
                    }
                    Lens(axis.Point(.99f),.075f,ink);
                    break;
                case 6: // The two engine housings pass behind the blue nose cone.
                    for(int s=-1;s<=1;s+=2){
                        float side=.68f*s;
                        NoseBand(axis,-.87f,.28f,.08f,.27f,8,0,baseInk,BPLight,side);
                        NoseBand(axis,.08f,.27f,.27f,.17f,8,0,baseInk,ink,side);
                        Lens(axis.Point(.27f,side),.126f,ink);
                    }
                    NoseBand(axis,-.69f,.52f,-.24f,.72f,10,0,baseInk,iron);
                    NoseBand(axis,-.24f,.72f,.23f,.55f,10,0,baseInk,BPLight);
                    NoseBand(axis,.23f,.55f,.35f,.48f,10,0,shadow,ink);
                    NoseBand(axis,.35f,.48f,.74f,.26f,10,0,baseInk,ink);
                    NoseBand(axis,.74f,.26f,.92f,.12f,10,0,iron,shine);
                    Rivets(-.02f,.62f,10,.3f);
                    for(int i=0;i<10;i++){
                        float a=i*.628319f;
                        StrokeShot(axis.Rim(.35f,.47f,a),axis.Rim(.74f,.26f,a),baseInk);
                    }
                    for(int i=0;i<4;i++){
                        float a=i*1.5708f+.7854f;
                        StrokeShot(axis.Rim(-.14f,.65f,a),axis.Rim(.28f,.49f,a),baseInk,line+2);
                        StrokeShot(axis.Rim(-.14f,.65f,a),axis.Rim(.28f,.49f,a),shine,line);
                    }
                    Lens(axis.Point(.92f),.134f,ink);
                    break;
                case 9: // A fractured crystal with a sharp central point.
                    var iceBlue=new Color32(40,118,207,255);
                    float drift=spin*.27f;
                    for(int i=0;i<7;i++){
                        float a=drift+i*.8976f;
                        var chip=axis.Rim(-.35f,i%2==0?.99f:.84f,a);
                        var edge=axis.Rim(.02f,.76f,a+.45f);
                        var ridge=axis.Rim(.39f,.63f,a-.17f);
                        var root=axis.Point(.16f);
                        Facet(root,edge,chip,shadow);
                        Facet(chip,edge,ridge,i%2==0?ink:iron);
                        Facet(chip,ridge,root,iceBlue);
                        StrokeShot(ridge,edge,shine,line);
                    }
                    NoseBand(axis,-.28f,.73f,.24f,.66f,7,drift,baseInk,ink);
                    NoseBand(axis,.24f,.66f,.97f,0,7,drift,iceBlue,BPWhite);
                    for(int i=0;i<3;i++){
                        float a=drift+i*1.7952f;
                        StrokeShot(axis.Rim(.24f,.66f,a),axis.Point(.97f),shine,line);
                        var edge=axis.Rim(.24f,.66f,a+.40f);
                        var joint=axis.Rim(.66f,.31f,a+.30f);
                        var split=axis.Rim(.85f,.13f,a+.54f);
                        Facet(edge,joint,axis.Rim(.35f,.57f,a+.58f),iceBlue);
                        StrokeShot(edge,joint,ink,line);StrokeShot(joint,split,shine);
                    }
                    break;
            }
        }
    }
}
