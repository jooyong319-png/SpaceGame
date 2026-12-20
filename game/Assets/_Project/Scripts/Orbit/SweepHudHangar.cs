using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        // The dock shows the purchased loadout, including refunded branches and legacy saves.
        static readonly string[] DockHulls = { "hull", "hull_missile", "hull_harpoon" };
        static readonly string[] DockGuns = { "beam", "missile", "harpoon" };
        static readonly string[] DockSides = { null, "laser", "chain", null, "mine", "frz", "clus", "rail", "orb" };
        SweepState dockOwner;
        int dockSignature;
        float dockRefitAt;

        void DrawShipDock()
        {
            if (sim.S.main < 0) return;
            bool powered = !CoreRequired, auto = powered && sim.AutoUnlocked;
            bool active = auto && game.autoMode;
            Rect screen=ShipScreen;
            var control=new Rect(screen.x+4,screen.yMax-26,screen.width-8,23);
            bool hot = auto && flow == 2 && GUI.enabled && control.Contains(Event.current.mousePosition);
            if (auto && flow == 2 && Bt(control, GUIContent.none, GUIStyle.none)) game.ToggleAuto();
            if (Event.current.type != EventType.Repaint) return;

            int power = Mathf.Clamp(sim.Lv("c_pow"),0,3), drones = sim.DroneCount;
            int attachments = 0;
            for(int i=1;i<DockSides.Length;i++)
                if (DockSides[i] != null && sim.WeaponOwned(i)) attachments |= 1 << i;
            int signature = attachments | power << 10 | drones << 12 | sim.MainTier << 20 | (auto ? 1<<18 : 0) | (powered ? 1<<19 : 0);
            if (flow == 2 && (dockOwner != sim.S || signature != dockSignature))
            {
                dockRefitAt = dockOwner == sim.S ? Time.unscaledTime : -10f;
                dockOwner = sim.S; dockSignature = signature;
            }
            float age = reduceMotion || flashLv > 0 ? 2 : Time.unscaledTime-dockRefitAt;
            float time = reduceMotion ? 0 : Time.unscaledTime;
            Color accent = !powered ? new Color(.48f,.55f,.60f) : active ? ReportMint : SweepGame.Cyan;
            CastBox(screen,new Color(.018f,.054f,.078f));
            MonitorLight(screen,accent);
            ReportText(new Rect(screen.x+5,screen.y+4,screen.width-36,18),SweepSim.Ships[sim.Ship].name,11,"b8e6f5");
            for(int i=0;i<3;i++)
                CastBox(new Rect(screen.xMax-28+8*i,screen.y+10,5,5),i<power ? SweepGame.Amber : ReportEdge);
            CastBox(new Rect(screen.x+5,screen.y+21,screen.width-10,1),ReportEdge);
            float cx=screen.center.x,cy=screen.y+56;
            var matrix=GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(.69f,.69f),new Vector2(cx,cy));
            for(int y=-3;y<=3;y++)
                for(int x=-4;x<=4;x++)
                    CastBox(new Rect(cx+16*x,cy+16*y,1,1),ReportEdge);

            // Point-filtered equipment and paired engine trails, snapped to the cockpit grid.
            var hull = CastArt("ship/"+DockHulls[sim.Ship]);
            float floatY = powered ? Mathf.Round(1.6f*Mathf.Sin(time*2)) : 0;
            float baseY = cy+31+floatY;
            if (powered)
            {
                float spread = sim.Ship==0 ? 19 : sim.Ship==1 ? 23 : 14;
                for(int side=-1;side<=1;side+=2)
                {
                    float x = cx+side*spread;
                    int len = 6+2*power+Mathf.RoundToInt(2*Mathf.Sin(time*9+side));
                    CastBox(new Rect(x-3,baseY-1,6,len), new Color(.09f,.39f,.58f));
                    CastBox(new Rect(x-1,baseY,2,len+2),accent);
                    CastBox(new Rect(x-2,baseY,4,3),new Color(.79f,1,1));
                }
            }
            GUI.color = powered ? Color.white : new Color(.51f,.56f,.62f);
            if (hull != null) GUI.DrawTexture(new Rect(cx-58,baseY-72,116,72),hull,ScaleMode.ScaleToFit);
            GUI.color = Color.white;
            if (powered)
            {
                var beam = sim.Ship == 0 ? SweepGame.BeamHead(sim.MainTier) : null;
                var gun = beam != null ? beam.texture : CastArt("ship/tur2/"+DockGuns[sim.Ship]+"_0");
                if (gun != null) GUI.DrawTexture(new Rect(cx-22,baseY-62,44,54),gun,ScaleMode.ScaleToFit);
                for (int i=0;i<power;i++)
                    for(int side=-1;side<=1;side+=2)
                        CastBox(new Rect(cx+side*11-1,baseY-15-i*5,3,3), i==2 ? Color.white : SweepGame.Amber);
                int slot=0;
                for(int i=1;i<DockSides.Length;i++)
                {
                    if ((attachments & (1<<i))==0) continue;
                    var detail = CastArt("ship/tur2/"+DockSides[i]+"_0");
                    int sign = slot%2==0 ? -1 : 1;
                    int col = slot/2;
                    float x=cx + sign*(25+col*10);
                    if (detail!=null)
                        GUI.DrawTexture(new Rect(x-11,baseY-38+col*5,22,34),detail,ScaleMode.ScaleToFit);
                    slot++;
                }
                if (drones > 0)
                {
                    var drone = CastArt("ship/drone");
                    for(int i=0;drone!=null && i<drones;i++)
                    {
                        float a = time*.65f + Mathf.PI*2*i/drones;
                        float dx = Mathf.Round(cx+61*Mathf.Cos(a)), dy = Mathf.Round(cy+43*Mathf.Sin(a));
                        GUI.DrawTexture(new Rect(dx-8,dy-8,16,16),drone,ScaleMode.ScaleToFit);
                    }
                }
            }
            GUI.matrix=matrix;
            if (age >= 0 && age < .72f)
            {
                float y = screen.y+24+Mathf.Round(62*age/.72f);
                CastBox(new Rect(screen.x+3,y,screen.width-6,2),accent);
                CastBox(new Rect(screen.x+3,y-6,screen.width-6,6),new Color(.37f,.91f,1,.17f));
            }
            if (auto)
            {
                CastBox(control,active ? new Color(.025f,.20f,.16f) : new Color(.10f,.13f,.17f));
                Frame(control,hot ? Color.white : active ? ReportMint : ReportEdge,1);
                ReportText(new Rect(control.x+8,control.y+3,75,18),active?"AUTO  ON":"AUTO  OFF",11,active?"91ffdf":"c2d2df");
                var track=new Rect(control.xMax-32,control.center.y-5,24,10);
                CastBox(track,active?new Color(.085f,.39f,.31f):ReportEdge);
                CastBox(new Rect(track.x+(active?14:1),track.y+1,9,8),active?ReportMint:Color.gray);
            }
            else
            {
                string info = !powered ? UiText("코어 대기","OFFLINE") : drones>0 ?
                    UiText("드론  ×","Drones  ×")+drones : SweepSim.Ships[sim.Ship].weapon+UiText("  장착","  online");
                ReportText(control,info,12,powered ? "9fe4f4":"99a4b0",center);
            }
            if (!auto) return;
            // Moving indicators in the window sill distinguish active guidance from an installed module.
            for(int side=-1;side<=1;side+=2)
                for(int i=0;i<8;i++)
                {
                    float v = reduceMotion ? .65f : .23f + .67f*Mathf.Pow(.5f+.5f*Mathf.Cos(time*4-i*.59f),3);
                    var c = active ? Color.Lerp(ReportEdge, ReportMint, v) : ReportEdge;
                    CastBox(new Rect(ox+480+side*(100+i*12)-4,372,8,2),c);
                }
        }
    }
}
