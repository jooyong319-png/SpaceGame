using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        const string TrinketFolder = "cockpit/keepsakes/";
        static readonly string[] TrinketFiles = { "shelf","ring","decal","veteran-relics","veteran-goods","veteran-extra","veteran-patches" };
        static readonly Texture2D[] trinketSheets = new Texture2D[TrinketFiles.Length];
        static Texture2D consolePlate,portPins,photoEarth,autoBadge;
        // Art bounds in each 48px cell, top-left origin. The last value is the hanging point.
        static readonly (int x,int y,int w,int h,int hook)[] TrinketCrop =
        {
            (7,5,31,40,0),(4,8,32,37,0),(5,4,35,37,0),(5,4,30,40,0),
            (12,3,25,42,23),(5,3,25,42,15),(9,2,30,40,22),(8,2,20,42,16),
            (5,4,36,40,0),(3,5,41,38,0),(3,2,41,40,0),(2,7,42,35,0),
            (7,4,34,41,0),(2,10,43,37,0),(4,5,37,38,0),(6,6,32,36,0),
            (5,4,40,44,0),(8,4,31,42,0),(6,8,35,33,0),(0,9,45,32,0),
            (9,2,31,46,27),(9,2,23,45,20),(14,0,21,47,24),(8,2,27,45,20),
            (3,4,41,41,0),(1,4,44,40,0),(3,2,41,41,0),(2,2,42,41,0)
        };
        static readonly (int id,int x,int y,int h)[] PendantPositions =
        {
            (4,222,86,52),(21,271,66,66),(6,318,103,55),(22,367,59,56),
            (23,596,60,56),(20,641,92,65),(7,696,58,54),(5,741,104,54)
        };
        static readonly (int id,int x,int bottom,int height)[] DeskPositions =
        {
            (16,49,335,72),(18,127,335,45),(2,204,335,67),(1,274,335,70),(0,343,335,71),
            (3,611,335,65),(19,683,335,50),(17,754,335,77),
            (12,834,277,79),(13,907,277,57),(14,334,500,47),(15,626,500,44)
        };
        static readonly (int id,int x,int y,int height,int tilt)[] DecalPositions =
        {
            (24,62,441,72,-8),(11,142,433,54,7),(25,223,437,68,10),(8,111,503,64,-10),
            (27,204,501,65,-12),(9,47,508,46,7),(26,907,430,59,10),(10,907,510,52,-11)
        };
        static readonly Color[] BulbColors = { new Color(1,.65f,.24f),new Color(1,.36f,.26f),new Color(.48f,.86f,1),new Color(1,.82f,.38f),new Color(1,.85f,.47f),new Color(.37f,.96f,.76f) };
        static readonly Color TrinketGold = new Color(1,.77f,.36f), TrinketBack = new Color(.04f,.075f,.125f);
        static readonly int[] BulbMount = {188,385,574,771};

        void DeckPicture(int id,Rect r)
        {
            CastBox(r,new Color(.87f,.82f,.69f));
            var inside=new Rect(r.x+r.width*.07f,r.y+r.height*.06f,r.width*.86f,r.height*.74f);
            CastBox(inside,TrinketBack);
            if(!photoEarth) photoEarth=Resources.Load<Texture2D>("planet_anim/p0_0");
            var photo=id==28 ? CastArt("ship/"+DockHulls[0]) : photoEarth;
            if(photo) GUI.DrawTexture(inside,photo,ScaleMode.ScaleToFit);
            var tape=new Rect(r.center.x-r.width*.21f,r.y-r.height*.07f,r.width*.42f,r.height*.16f);
            CastBox(tape,new Color(.98f,.83f,.54f,.87f));
            if(r.height>=70)ReportText(new Rect(r.x,r.yMax-16,r.width,16),id==28?"#001":"HOME",10,"544339",center);
        }

        void DrawTrinket(int id,Rect area)
        {
            if(Event.current.type!=EventType.Repaint)return;
            Color saved=GUI.color;
            if(id<TrinketCrop.Length){
                int s=id/4;
                if(!trinketSheets[s])trinketSheets[s]=Resources.Load<Texture2D>(TrinketFolder+TrinketFiles[s]);
                if(!trinketSheets[s])return;
                var crop=TrinketCrop[id];
                float size=Mathf.Min(area.width/crop.w,area.height/crop.h);
                float w=Mathf.Round(size*crop.w),h=Mathf.Round(size*crop.h);
                var r=new Rect(Mathf.Round(area.center.x-w*.5f),Mathf.Round(area.center.y-h*.5f),w,h);
                var uv=new Rect((crop.x+id%2*48)/96f,1-(crop.y+crop.h+(id/2%2)*48)/96f,crop.w/96f,crop.h/96f);
                GUI.DrawTextureWithTexCoords(r,trinketSheets[s],uv);
                if (lockerOpen && lockerId == id && GUI.color.r > .8f && !previewingMount)
                    Illuminate(Lens.Enamel,r,TrinketGold,1,new Vector4(uv.x,uv.y,uv.width,uv.height),trinketSheets[s]);
            }
            else if(id==28 || id==29){
                float h=Mathf.Min(area.height,area.width*1.2f);
                DeckPicture(id,new Rect(area.center.x-.42f*h,area.center.y-h/2,.84f*h,h));
            }
            else if(id==SweepSim.AutoBadgeId){
                if(!autoBadge)autoBadge=Resources.Load<Texture2D>(TrinketFolder+"auto-badge");
                if(autoBadge)GUI.DrawTexture(area,autoBadge,ScaleMode.ScaleToFit);
            }
            else if(id==30){
                if(!portPins)portPins=Resources.Load<Texture2D>(TrinketFolder+"pins");
                if(portPins)GUI.DrawTexture(area,portPins,ScaleMode.ScaleToFit);
            }
            else{
                float w=area.width;
                for(int i=0;i<5;i++){
                    float x=area.x+w*(.1f+.2f*i),y=area.center.y+Mathf.Min(w/6,14)*(.9f-.45f*(i-2)*(i-2));
                    CastBox(new Rect(x-2,y-6,5,10),BulbColors[i]);
                    CastBox(new Rect(x-1,y-3,2,5),Color.white);
                }
            }
            GUI.color=saved;
        }
        void StringLights(float time)
        {
            for(int part=0;part<3;part++){
                int start=BulbMount[part],width=BulbMount[part+1]-start;
                for(int x=0;x<width;x+=3)
                    CastBox(new Rect(ox+start+x,Wire(part,(float)x/width),3,3),new Color(.32f,.28f,.26f));
                for(int j=0;j<6;j++){
                    float u=(j+.48f)/6;
                    if(part==2&&j==3||part==0&&j==5)u-=.04f;
                    float x=ox+start+Mathf.Round(width*u),y=Wire(part,u)+10;
                    Color ink=BulbColors[(part*2+j)%6];
                    CastBox(new Rect(x-3,y-9,6,6),TrinketBack);
                    float a=.1f+.035f*Mathf.Sin(time*2.2f+j);
                    if (previewingMount || !Illuminate(Lens.Bulb,new Rect(x-22,y-22,44,44),ink,.48f+4*a))
                    {
                        GUI.color=new Color(ink.r,ink.g,ink.b,a);
                        GUI.DrawTexture(new Rect(x-12,y-12,24,24),texDisc);
                        GUI.color=Color.white;
                    }
                    CastBox(new Rect(x-3,y-4,7,9),ink);
                    CastBox(new Rect(x-1,y-3,3,6),new Color(1,.97f,.8f));
                }
            }
        }
        void Pendant(int id,float x,float y,float h,float t,bool still)
        {
            var m=GUI.matrix;
            if(!still)RotateKeepsake(Swing(id,t),new Vector2(x,16));
            CastBox(new Rect(x-1,16,3,y-13),new Color(.22f,.20f,.18f));
            for(int j=17;j<y;j+=5)CastBox(new Rect(x-1,j,3,2),id==20?TrinketGold:new Color(.82f,.79f,.69f));
            DrawTrinket(id,CharmRect(id,x,y,h));
            if(!still)GUI.matrix=m;
        }
        static void RotateKeepsake(float angle, Vector2 pivot)
        {
            Vector3 point=pivot;
            GUI.matrix=GUI.matrix*Matrix4x4.TRS(point,Quaternion.Euler(0,0,angle),Vector3.one)*Matrix4x4.Translate(-point);
        }
        void MountedDecor(int id,Rect r,float tilt)
        {
            if(Event.current.type!=EventType.Repaint)return;
            if(tilt==0){DrawTrinket(id,r);return;}
            var m=GUI.matrix;
            RotateKeepsake(tilt,r.center);
            DrawTrinket(id,r);
            GUI.matrix=m;
        }
        Rect DeskRect(int index)
        {
            var p=DeskPositions[index];
            var b=TrinketCrop[p.id];
            float w=p.height*b.w/(float)b.h;
            return new Rect(ox+p.x-w/2,p.bottom-p.height,w,p.height);
        }
        Rect DecalRect(int index)
        {
            var d=DecalPositions[index];
            bool small=PlanetChatReserved&&index<6;
            float h=small?33:d.height,x=small?43+55*index:d.x,y=small?355:d.y;
            return new Rect(ox+x-h*.58f,y-h/2,h*1.16f,h);
        }
        Rect PhotoRect(int id)=>new Rect(ox+(id==28?27:89),181,65,79);
        Rect AutoBadgeRect=>new Rect(ox+432,64,96,54);
        Rect PinRect=>new Rect(ox+374,300,211,35);
        static Rect CharmRect(int id,float x,float y,float h)
        {
            var b=TrinketCrop[id];
            return new Rect(x-(b.hook-b.x+.5f)*h/b.h,y,h*b.w/b.h,h);
        }
        float Swing(int id,float time)=>reduceMotion?0:
            Mathf.Lerp(3,1.5f,Cruise.Motion)*Mathf.Sin(time*(1.42f+id%6*.12f)+id*1.38f)+Cruise.Pendulum(id);
        // Use the same coordinates as the art, including chat-safe positions and swinging charms.
        int DeckItemAt(Vector2 mouse)
        {
            for(int i=0;i<DeskPositions.Length;i++)
                if(sim.Wearing(DeskPositions[i].id)&&DeskRect(i).Contains(mouse))return DeskPositions[i].id;
            for(int i=0;i<DecalPositions.Length;i++)
                if(sim.Wearing(DecalPositions[i].id)&&DecalRect(i).Contains(mouse))return DecalPositions[i].id;
            for(int id=28;id<=29;id++)if(sim.Wearing(id)&&PhotoRect(id).Contains(mouse))return id;
            if(sim.Wearing(30)&&PinRect.Contains(mouse))return 30;
            if(sim.Wearing(SweepSim.AutoBadgeId)&&AutoBadgeRect.Contains(mouse))return SweepSim.AutoBadgeId;
            foreach(var p in PendantPositions){
                if(!sim.Wearing(p.id))continue;
                var pivot=new Vector2(ox+p.x,16);
                Vector2 delta=Quaternion.Euler(0,0,-Swing(p.id,Time.unscaledTime))*(mouse-pivot);
                if(CharmRect(p.id,pivot.x,p.y,p.h).Contains(pivot+delta))return p.id;
            }
            if(sim.Wearing(31)&&mouse.y<88){
                for(int part=0;part<3;part++){
                    float u=(mouse.x-ox-BulbMount[part])/(BulbMount[part+1]-BulbMount[part]);
                    if(u<0||u>1)continue;
                    float y=Wire(part,u);
                    if(mouse.y>=y-3&&mouse.y<=y+18)return 31;
                }
            }
            return -1;
        }
        static float Wire(int part,float u)=>Mathf.Round(16+4*(part==1?30:45)*u*(1-u));
        void DrawDeckArt(int previewId=-1)
        {
            if(Event.current.type!=EventType.Repaint)return;
            // Keep fittings at rest inside the clipped inspection window. Rotating the GUI
            // matrix around a deck-space point would rotate the scissor rect as well.
            bool inspecting=previewId>=0;
            bool Visible(int id)=>id==previewId||sim.Wearing(id);
            if(!consolePlate)consolePlate=Resources.Load<Texture2D>(TrinketFolder+"console");
            if(!consolePlate&&(hullTex==null||hullShip!=sim.Ship)){
                hullShip=sim.Ship;
                BuildHull(Th);
            }
            GUI.DrawTexture(new Rect(ox,0,960,600),consolePlate?consolePlate:hullTex);
            if (!inspecting && consolePlate) BridgeLight();
            // Printed targets and record labels stay on the console when the prizes are stored.
            foreach(var point in DeskPositions){
                if(point.id<12 || point.id>15)continue;
                int floor=point.id==12?100:point.id==13?200:point.id==14?10:25;
                bool top=point.id<=13;
                if(!top) CastBox(new Rect(ox+point.x-28,492,56,31),TrinketBack);
                ReportText(new Rect(ox+point.x-26,top?288:501,52,21),floor+" F",11,Visible(point.id)?"ffda89":"948876",center);
            }
            float t=reduceMotion?0:Time.unscaledTime;
            if(Visible(31))StringLights(t);
            if(Visible(SweepSim.AutoBadgeId))DrawTrinket(SweepSim.AutoBadgeId,AutoBadgeRect);
            foreach(var p in PendantPositions)if(Visible(p.id))Pendant(p.id,ox+p.x,p.y,p.h,t,inspecting);
            if(Visible(28))MountedDecor(28,PhotoRect(28),inspecting?0:-8);
            if(Visible(29))MountedDecor(29,PhotoRect(29),inspecting?0:8);
            for(int i=0;i<DeskPositions.Length;i++){
                int id=DeskPositions[i].id;
                if(Visible(id))DrawTrinket(id,DeskRect(i));
            }
            if(Visible(30))DrawTrinket(30,PinRect);
            for(int i=0;i<DecalPositions.Length;i++){
                var d=DecalPositions[i];if(!Visible(d.id))continue;
                MountedDecor(d.id,DecalRect(i),inspecting?0:d.tilt);
            }
            if(Visible(18)&&!reduceMotion)
                for(int i=0;i<3;i++){
                    float u=Mathf.Repeat(t*.47f+i/3f,1);
                    CastBox(new Rect(ox+119+i*3+Mathf.Round(2*Mathf.Sin(u*6)),289-23*u,2,4),new Color(.88f,.97f,1,.32f*(1-u)));
                }
        }
    }
}
