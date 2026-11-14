using System;
using SalvageRun.Orbit.Sim;

// Test purchase heuristics, not a model of human preferences. No cash/rarity cheats.
static class PacingPolicy
{
    public static string Mode => Environment.GetEnvironmentVariable("BOT_POLICY") ?? "core";
    public static double Reserve(SweepSim s)
    {
        if (s.S.bill >= SweepSim.Bills.Length) return 0;
        if (s.S.bill > s.ZoneOpen && s.HasGate && !s.S.overdue && s.S.billDue > 1) return 0; // Current route is paid; invest in clearing it.
        if (s.S.overdue || s.S.billDue <= 1) return double.MaxValue;
        if (s.S.bill == 0) return 0; // Buy the starter equipment needed to earn anything.
        double forecast = s.S.runAvg * Math.Max(0, s.S.billDue - 1) * (Mode == "bill" ? .5 : .8);
        return Math.Max(s.S.cash * (Mode == "bill" ? .5 : .15), Math.Min(s.S.cash, s.BillAmount - forecast));
    }
    static readonly string[] BotPri = Environment.GetEnvironmentVariable("BOTPRI") is string bp && bp != "" ? bp.Split(',') : null;
    public static bool Manual(string id) => id.StartsWith("h_"); // 11-14 Hand-control skills: the bot never aims volleys or marks, so it never buys them.
    public static int NextSkill(SweepSim s, double reserve, Func<int,bool> allowed)
    {
        int best=-1; double score=double.NegativeInfinity;
        for(int i=0;i<SweepSim.NodeCount;i++)
        {
            string id=SweepSim.Nodes[i].id;
            if(id.StartsWith("p_") || Manual(id) || !allowed(i) || s.State(i)!=NodeSt.Can) continue;
            double price=s.TileCost(i); if(s.S.cash-price<reserve) continue;
            double priority=1;
            if(id=="t_main" || SweepSim.IsForm(id)) priority=12;
            else if(id=="q_auto") priority=10;
            else if(id=="c_pow" || id=="c_rad" || id=="c_spd" || id=="e_val" || id=="c_fuel") priority=7;
            else if(id.StartsWith("m2_") || id.StartsWith("m3_") || SweepSim.FormOf(id)!=null) priority=6;
            else if(id.StartsWith("w_") || id=="c_crit" || id=="c_double" || id=="k_claw") priority=5;
            else if(id.StartsWith("l_") || id=="x_bh_eco") priority=.25; // This benchmark does not scratch tickets.
            else if(id.StartsWith("z_") || id=="c_final") priority=7; // 11-13 planet care multiplies all damage.
            else if(id=="c_first"||id=="c_big"||id=="c_frzx"||id=="c_pierce"||id=="b_rock"||id=="g_tri"||id=="y_blastgate"||id=="y_holegate"||id=="d_gate"||id=="v_chase"||id=="t_gust"||id=="v_launch"||id=="v_sweep"||id=="v_arrive"||id=="y_dronecrit") priority=5; // 11-13 new damage skills.
            else if(id.StartsWith("t_")||id=="e_final"||id=="e_chip"||id=="e_moonv"||id=="e_storm"||id=="e_relic"||id=="e_wave"||id=="v_front"||id=="v_reclaim"||id.StartsWith("y_")) priority=4; // 11-13 new value skills.
            if(Mode=="bill" && (id=="e_val" || id=="e_talk" || id=="e_save")) priority=10;
            if(BotPri!=null && Array.Exists(BotPri,p=>id.StartsWith(p))) priority=Math.Max(priority,5); // 11-15 BOTPRI=b_,d_ — make the bot value these families like weapons (family comparison)
            double value=Mode=="cheap" ? -price : priority/(1+Math.Sqrt(price/Math.Max(1,s.S.runAvg)));
            if(value>score) { score=value;best=i; }
        }
        return best;
    }
    public static double PartScore(SweepSim s,int id)
    {
        if(id<0) return -10;
        var d=Parts.Defs[id]; double result=d.rar*.2;
        for(int k=0;k<d.k.Length;k++)
        {
            string key=d.k[k]; double weight=0;
            switch(key)
            {
                case "dmg": case "spd": case "rad": weight=5;break;
                case "val": case "vault": weight=Mode=="bill"?8:4;break;
                case "fuel": weight=.15;break;
                case "crit": case "dbl": weight=5;break;
                case "drone": weight=s.Lv("d_n")>0?3:0;break;
                case "blast": case "spread": case "hole": weight=2;break;
                case "ricochet": case "weak": case "revive": weight=1;break;
                case "wproc": weight=0;for(int w=1;w<16;w++)if(s.WeaponOwned(w))weight+=1.5;break; // 11-13 Electric Charm now boosts every sub-weapon proc.
                case "chill": case "frz": weight=1;break; // 11-13 Frost Crystal is the single frost part left.
                case "gate": weight=s.HasGate?2:0;break; // 11-13 Siege Engine: gate damage only.
                case "vgain": case "vfocus": weight=s.VolleyOn?.5:0;break; // 11-13 The bot fires volleys on auto and never aims them.
                case "pierce": weight=.3;break; // 11-13 Armor only shows up from Jupiter on.
                case "mkdmg": case "mkval": weight=0;break; // 11-13 The bot never places a mark.
                case "fee0": return -10; // 11-13 Retired marker: never prefer a retired part.
            }
            result+=d.v[k]*weight;
        }
        return result;
    }
    public static void Workshop(SweepSim s)
    {
        if(!s.R.over) return;
        while(s.S.offer.Count>0)
        {
            int best=-1;double score=0;
            for(int k=0;k<s.S.offer.Count;k++)
            {
                int id=s.S.offer[k];int old=s.S.parts[Parts.Defs[id].slot];
                double value=PartScore(s,id)-PartScore(s,old);
                if(value>score){score=value;best=k;}
            }
            if(!s.PickOffer(Environment.GetEnvironmentVariable("NOOFFER")=="1"?-1:best)) break;
        }
    }
}
