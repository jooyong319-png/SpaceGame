using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        const int StandbyPods = 6; // The same row appears beyond the final gate and after the credits.

        // All shots use the ship, gates, pods and planet sprites already seen in flight.
        void EpisodeStars(float t)
        {
            for (int i=0;i<92;i++)
            {
                int k = (i*43+67)%97;
                float x = Mathf.Floor(Mathf.Repeat(i*171+k*37-t*(1+k%5),916));
                float y = (i*83+k*k*7)%317;
                int size = i%11==0 ? 3 : i%3==0 ? 2 : 1;
                CastBox(new Rect(x,y,size,size),new Color(.55f,.8f,.94f,.22f+.005f*k));
            }
        }

        void FilmShip(float x,float y,float size,Color tint)
        {
            var art = CastArt("ship/"+DockHulls[Mathf.Clamp(sim.S.main,0,DockHulls.Length-1)]);
            if (art == null) return;
            GUI.color = tint;
            GUI.DrawTexture(new Rect(Mathf.Round(x-size/2),Mathf.Round(y-size*.45f),size,size*.9f),art,ScaleMode.ScaleToFit);
            GUI.color = Color.white;
        }

        void Still(string path,float x,float y,float size)
        {
            var art = CastArt(path);
            if (art != null)
                GUI.DrawTexture(new Rect(Mathf.Round(x-size/2),Mathf.Round(y-size/2),size,size),art,ScaleMode.ScaleToFit);
        }

        void FilmWorld(int rank,float x,float y,float size)
        {
            var planet = PlanetArt.Icon(SweepSim.OrbitOrder[rank]);
            GUI.DrawTextureWithTexCoords(new Rect(x-size*.5f,y-size*.5f,size,size),planet.texture,SprUV(planet));
        }

        void RegionScan(Rect r,float t)
        {
            if (t < 0 || t > 1 || reduceMotion) return;
            float y = r.y+Mathf.Round(r.height*t);
            CastBox(new Rect(r.x,y-7,r.width,7),new Color(.2f,.9f,.8f,.14f));
            CastBox(new Rect(r.x,y,r.width,2),CloneTeal);
        }

        void FilmCapsule(float x,float y,float width,float active,int seed)
        {
            var pod = new Rect(x-width/2,y-width,width,width*2);
            var glass = ClonePod(pod);
            CloneBodyArt(BodyIn(glass),1,new Color(.7f,.85f,.96f),false);
            PodFront(glass,.87f,false,seed);
            CastBox(pod,new Color(.015f,.03f,.046f,(1-active)*.75f));
            CastBox(new Rect(x-9,y+width+5,18,3),Color.Lerp(new Color(.14f,.23f,.3f),CloneTeal,active));
        }

        void EpisodeScene(int rank,float age)
        {
            switch (rank)
            {
                case 0: FirstRecording(age); break;
                case 1: LunarPlaque(age); break;
                case 2: FirstLaunch(age); break;
                case 3: BuriedTape(age); break;
                case 4: LostCaller(age); break;
                case 5: IceFreight(age); break;
                case 6: DockRepeat(age); break;
                case 7: SeoTransmission(age); break;
                case 8: DeletedFrames(age); break;
                case 9: RatingsRoom(age); break;
                case 10: MirrorTapes(age); break;
                case 11: WaitingRoom(age); break;
            }
        }
    }
}
