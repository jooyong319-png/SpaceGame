using System.Collections.Generic;
using UnityEngine;
using static SalvageRun.Orbit.SkillGlyph.Symbol;
using static SalvageRun.Orbit.SkillGlyph.Badge;

namespace SalvageRun.Orbit
{
    // Skill IDs survive atlas reordering. The family silhouette stays the same on every branch.
    internal static class SkillGlyph
    {
        internal enum Symbol
        {
            Legacy, LaserRay, TwinRay, Drone, Pierce, Crit, Hole, Blast, Reload, Curtain, Heat, Star,
            TwinStar, Ship, Skull, Debris, Salvo, Mine, Snow, Icefall, Rail, Bombard, Split, Missile, Harpoon,
            Aim, Fuel, Coin
        }
        internal enum Badge
        {
            Plain, Plus, Awake, Speed, Clock, Wide, Boost, Focus, Spread, Turn, Chain, Pin, Burst,
            StrongFocus, StrongSpread, StrongTurn, StrongPin, StrongChain, Auto, Back, Extra, In
        }

        static (Symbol, Badge) Resolve(string id) => id switch
        {
            "w_laser" => (LaserRay,Plain),
            "moon_laser_power" => (LaserRay,Boost),
            "moon_laser_width" => (LaserRay,Wide),
            "laser_cycle" => (LaserRay,Speed),
            "path_laser_focus" => (LaserRay,Focus),
            "path_laser_focus_up" => (LaserRay,StrongFocus),
            "path_laser_sweep" => (LaserRay,Turn),
            "path_laser_sweep_up" => (LaserRay,StrongTurn),
            "laser_pair" => (TwinRay,Plain),
            "w_laser_u" => (LaserRay,Plus),
            "w_laser_a" => (LaserRay,Awake),

            "d_n" => (Drone,Plain),
            "d_spd" => (Drone,Speed),
            "d_reach" => (Drone,Wide),
            "d_king" => (Drone,Awake),
            "d_grade" => (Drone,Boost),
            "path_drone_focus" => (Drone,Focus),
            "path_drone_focus_up" => (Drone,StrongFocus),
            "path_drone_spread" => (Drone,Spread),
            "path_drone_spread_up" => (Drone,StrongSpread),

            "g_echo" => (TwinRay,Back),
            "g_pierce" => (Pierce,Plain),
            "g_curtain" => (Curtain,Plain),
            "c_crit" => (Crit,Plain),
            "f_chainload" => (Reload,Plain),
            "heat_hold" => (Heat,Clock),
            "b_after" => (Blast,Extra),
            "bh_pull" => (Hole,In),
            "bh_ready" => (Hole,Speed),
            "n_rate" => (Star,Speed),
            "n_seed" => (Star,Plain),
            "n_feed" => (Star,Wide),
            "nova_early" => (Star,Clock),
            "n_blast" => (Star,Burst),
            "n_twin" => (TwinStar,Plain),
            "prep_runs" => (Ship,Plus),
            "boss_runs" => (Skull,Plus),
            "o_density" => (Debris,Plain),

            "v_volley" => (Salvo,Plain),
            "salvo_charge" => (Salvo,Speed),
            "salvo_opening" => (Salvo,Boost),
            "salvo_duration" => (Salvo,Clock),
            "path_salvo_focus" => (Salvo,Focus),
            "path_salvo_focus_up" => (Salvo,StrongFocus),
            "path_salvo_spread" => (Salvo,Spread),
            "path_salvo_spread_up" => (Salvo,StrongSpread),
            "w_mine" => (Mine,Plain),
            "w_mine_u" => (Mine,Plus),
            "w_mine_a" => (Mine,Awake),
            "w_mine_b" => (Mine,Focus),
            "mine_fuse" => (Mine,Speed),
            "mine_stock" => (Mine,Extra),
            "path_mine_stick" => (Mine,Pin),
            "path_mine_stick_up" => (Mine,StrongPin),
            "path_mine_chain" => (Mine,Chain),
            "path_mine_chain_up" => (Mine,StrongChain),

            "auto_speed" => (Aim,Speed),
            "auto_scan" => (Aim,Auto),
            "auto_value" => (Coin,Auto),
            "auto_fuel" => (Fuel,Auto),
            "w_frz" => (Snow,Plain),
            "w_frz_u" => (Snow,Plus),
            "w_frz_a" => (Icefall,Plain),
            "frost_hold" => (Snow,Clock),
            "frost_brittle" => (Snow,Burst),
            "path_frost_hold" => (Snow,Focus),
            "path_frost_hold_up" => (Snow,StrongFocus),
            "path_frost_spread" => (Snow,Spread),
            "path_frost_spread_up" => (Snow,StrongSpread),
            "w_rail" => (Rail,Plain),
            "w_rail_u" => (Rail,Plus),
            "w_rail_a" => (Rail,Awake),
            "rail_cycle" => (Rail,Speed),
            "rail_width" => (Rail,Wide),
            "rail_finish" => (Rail,Burst),
            "w_orb" => (Bombard,Plain),
            "w_orb_u" => (Bombard,Plus),
            "w_orb_a" => (Bombard,Awake),
            "w_orb_b" => (Bombard,Focus),
            "orb_fast" => (Bombard,Speed),
            "orb_radius" => (Bombard,Wide),
            "w_clus" => (Split,Plain),
            "w_clus_u" => (Split,Plus),
            "w_clus_a" => (Split,Awake),
            "cluster_cycle" => (Split,Speed),
            "cluster_radius" => (Split,Wide),
            "cluster_target" => (Split,Focus),

            "fm_a" => (Missile,Extra),
            "fm_c" => (Missile,Chain),
            "fm_speed" => (Missile,Speed),
            "fm_lock" => (Missile,Focus),
            "fm_x" => (Missile,Awake),
            "fh_a" => (Harpoon,Boost),
            "fh_b" => (Harpoon,Back),
            "fh_c" => (Harpoon,Turn),
            "fh_x" => (Harpoon,Awake),
            _ => (Legacy,Plain)
        };

        const int Side=22;
        internal static Texture2D Create(string id)
        {
            var (symbol,badge)=Resolve(id);
            if(symbol==Legacy)return null;
            // Work in a top-left pixel grid. Reserve the top right for a discrete modifier.
            var pixels=new Color32[Side*Side];
            int ox=badge==Plain?1:0,oy=badge==Plain?1:2;
            void Block(int x,int y,int w=2,int h=2,bool clear=false)
            {
                for(int j=y+oy;j<y+oy+h;j++)
                    for(int i=x+ox;i<x+ox+w;i++)
                        if((uint)i<Side && (uint)j<Side)
                            pixels[(Side-1-j)*Side+i]=clear?default:new Color32(255,255,255,255);
            }
            void Line(int x,int y,int u,int v)
            {
                int steps=Mathf.Max(1,Mathf.Max(Mathf.Abs(u-x),Mathf.Abs(v-y)));
                for(int i=0;i<=steps;i++)
                    Block(x+Mathf.RoundToInt((u-x)*i/(float)steps),y+Mathf.RoundToInt((v-y)*i/(float)steps));
            }
            void Ring(int x,int y,int r)
            {
                for(int j=-r;j<=r;j++)
                    for(int i=-r;i<=r;i++)
                    {
                        int d=i*i+j*j;
                        if(d<=r*r+r && d>(r-2)*(r-1))Block(x+i,y+j,1,1);
                    }
            }
            void Spark(int x,int y,int r)
            {
                Line(x-r,y,x+r,y);Line(x,y-r,x,y+r);
                for(int d=1;d*2<r;d++)Block(x-d,y-d,2+d*2,2+d*2);
            }
            void Shot(int x,int y)
            {
                Line(x,y,x,y+10); Line(x-2,y+3,x,y); Line(x+2,y+3,x,y);
            }
            switch(symbol)
            {
                case LaserRay:
                    Block(1,6,3,10);Block(5,8,2,6);Line(7,10,15,10);
                    Block(15,7,2,8);Block(18,8,2,2);Block(18,12,2,2);
                    Block(12,6);Block(12,14);break;
                case TwinRay:
                    Block(1,5,4,4); Block(1,12,4,4);Line(5,6,16,6);Line(5,13,16,13);
                    Block(17,5,2,4);Block(17,12,2,4);break;
                case Drone:
                    Block(5,6,10,8);Block(7,8,6,3,true);Line(9,3,9,5);
                    Block(1,5,2,9); Block(17,5,2,9);Line(3,9,4,9);Line(14,9,16,9);
                    Block(6,15,2,2);Block(12,15,2,2);break;
                case Pierce:
                    Line(1,9,17,9);Line(13,5,17,9);Line(13,13,17,9);
                    Block(5,3,2,5);Block(5,12,2,5);Block(9,3,2,5);Block(9,12,2,5);break;
                case Crit:
                    Line(10,1,9,10);Block(8,13,3,3);
                    Line(5,5,1,2);Line(14,6,18,3);Line(4,10,0,11);Line(14,10,18,12);
                    Line(5,14,3,17);Line(13,14,15,17);break;
                case Hole:
                    Ring(9,10,6);Line(1,13,7,11);Line(11,8,17,6);break;
                case Blast:
                    Spark(9,10,8);Line(4,5,14,15);Line(4,15,14,5);break;
                case Reload:
                    Ring(9,10,7);Block(9,1,11,8,true);Line(9,3,11,5);Line(11,5,8,7);
                    Block(8,10,3,4);break;
                case Curtain:
                    Block(1,8,18,4); Line(1,4,7,4); Line(11,4,17,4);Line(1,14,7,14);Line(11,14,17,14);break;
                case Heat:
                    for(int i=0;i<3;i++){int x=2+5*i;Line(x,15,x+2,11);Line(x+2,11,x,8);Line(x,8,x+2,4);}break;
                case Star:
                    Spark(9,9,8);Block(3,3);Block(15,3);Block(15,15);Block(3,15);Block(9,9,2,2,true);break;
                case TwinStar: Spark(5,12,5);Spark(14,5,4);break;
                case Ship:
                    Line(8,1,1,14);Line(8,1,15,14);Line(1,14,8,11);Line(8,11,15,14);Block(6,15,2,4);Block(10,15,2,4);break;
                case Skull:
                    Ring(9,9,7);Block(3,6,13,7);Block(5,8,3,3,true);Block(11,8,3,3,true);
                    Block(5,14,2,4);Block(8,14,2,4);Block(11,14,2,4);break;
                case Debris:
                    Ring(6,6,4);Ring(14,12,3);Block(12,2,4,4);Block(4,13,4,4);Block(9,16);break;
                case Salvo: Shot(2,7);Shot(9,1);Shot(16,7);break;
                case Mine:
                    Ring(9,10,6);Block(8,9,3,3);
                    for(int d=-1;d<=1;d++)for(int f=-1;f<=1;f++)
                    {
                        if(d==0&&f==0)continue;
                        int r=d*f==0?8:6;
                        Line(9+d*(r-2),10+f*(r-2),9+d*r,10+f*r);
                    }
                    break;
                case Icefall:
                    Line(5,1,14,1); Line(5,1,9,16); Line(14,1,9,16);
                    Line(9,3,9,11); Line(1,4,3,11); Line(18,4,16,11);
                    Line(2,14,5,17); Line(16,14,13,17); break;
                case Snow:
                    // Six distinct tips and open gaps stay legible even in a 16px cell.
                    Line(9,0,9,18);Line(1,4,17,14);Line(1,14,17,4);
                    for(int d=-1;d<=1;d+=2)
                    {
                        Line(6,9+d*7,9,9+d*5);Line(9,9+d*5,12,9+d*7);
                        for(int f=-1;f<=1;f+=2)
                        {
                            Block(9+d*6,9+f*6,2,2);
                            Block(9+d*8,9+f*2,2,2);
                        }
                    }
                    break;
                case Rail:
                    Line(1,5,11,5);Line(1,13,11,13);Line(3,9,18,9);
                    Line(14,5,18,9);Line(14,13,18,9);break;
                case Bombard:
                    Line(8,1,8,11);Line(4,7,8,11);Line(8,11,12,7);
                    Line(1,12,4,15);Line(15,12,12,15);Line(5,16,11,16);break;
                case Split:
                    Line(9,17,9,4);Line(9,11,3,8);Line(9,11,15,8);
                    Block(8,1,4,4);Block(1,5,4,4);Block(15,5,4,4);break;
                case Missile:
                    Line(8,1,5,6);Line(8,1,11,6);Block(5,6,8,8);Block(7,7,4,3,true);
                    Line(5,11,2,14);Line(11,11,14,14);Block(7,15,4,3);break;
                case Harpoon:
                    Line(8,1,8,18);Line(8,1,2,10);Line(8,1,14,10);Line(2,10,5,9);Line(14,10,11,9);Line(5,15,11,15);break;
                case Aim:
                    Ring(9,10,6);Block(8,9,3,3);Line(9,1,9,4);Line(9,15,9,18);Line(1,10,4,10);Line(14,10,17,10);break;
                case Fuel:
                    Block(4,4,10,14);Block(6,6,6,9,true);Block(7,1,4,3);Block(7,10,4,4);break;
                case Coin:
                    Ring(8,11,6);Block(7,8,3,7);Line(5,10,7,8);break;
            }
            if(badge!=Plain)
            {
                ox=13;oy=0;
                Block(-1,0,10,10,true);
                switch(badge)
                {
                    case Plus: Line(0,3,7,3);Line(3,0,3,7);break;
                    case Awake: case Boost:
                        Line(0,3,3,0);Line(3,0,6,3);
                        if(badge==Awake){Line(0,7,3,4);Line(3,4,6,7);}
                        else Line(3,1,3,7);
                        break;
                    case Speed: Line(0,1,2,3);Line(0,6,2,3);Line(4,1,6,3);Line(4,6,6,3);break;
                    case Clock: Ring(4,4,4);Block(4,2,1,3);Block(4,4,3,1);break;
                    case Wide: Line(0,7,7,0);Line(3,0,7,0);Line(7,0,7,4);Block(0,4,2,5);Block(0,7,5,2);break;
                    case Focus: case StrongFocus: Ring(4,4,4);Block(3,3,3,3);break;
                    case Spread: case StrongSpread: Line(3,7,0,2);Line(3,7,7,2);Line(3,7,3,0);break;
                    case Turn: case StrongTurn: Ring(4,4,4);Block(4,0,5,5,true);Line(3,0,5,2);Line(5,2,3,4);break;
                    case Pin: case StrongPin: Line(0,0,6,0);Block(2,2,4,3);Line(0,4,6,4);Line(3,4,3,7);break;
                    case Chain: case StrongChain: Ring(2,6,2);Ring(6,2,2);Line(2,5,5,2);break;
                    case Burst: Line(0,0,7,7);Line(0,7,7,0);Line(3,0,3,7);break;
                    case Auto: Line(0,7,3,0);Line(3,0,6,7);Line(1,5,5,5);break;
                    case Back: Line(0,3,6,3);Line(0,3,3,0);Line(0,3,3,6);Line(6,3,6,7);break;
                    case Extra: Block(0,2,7,2);Block(0,6,7,2);break;
                    case In: Line(0,3,3,6);Line(3,6,6,3);Line(3,0,3,6);break;
                }
                if(badge is StrongFocus or StrongSpread or StrongTurn or StrongPin or StrongChain)
                {
                    Block(-1,9,10,4,true);
                    Block(0,10,9,2);
                }
            }
            var icon=new Texture2D(Side,Side,TextureFormat.RGBA32,false)
                { name="Circuit "+id, wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Point };
            icon.SetPixels32(pixels);
            icon.Apply(false,true);
            return icon;
        }
    }

    public partial class SweepHud
    {
        readonly Dictionary<string,Texture2D> skillGlyphs=new Dictionary<string,Texture2D>();
        Texture2D GlyphForSkill(string id)
        {
            if(!skillGlyphs.TryGetValue(id,out var icon))
                skillGlyphs[id]=icon=SkillGlyph.Create(id);
            return icon;
        }
    }
}
