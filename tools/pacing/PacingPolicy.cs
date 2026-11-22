using System;
using SalvageRun.Orbit.Sim;

// Test purchase heuristics, not a model of human preferences. No cash/rarity cheats.
static class PacingPolicy
{
    public static string Mode => Environment.GetEnvironmentVariable("BOT_POLICY") ?? "core";
    public static double EnvD(string k, double d) => double.TryParse(Environment.GetEnvironmentVariable(k), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double v) ? v : d;
    /// <summary>환경 변수 k 가 숫자(소수점 . · 지수 표기)면 field 를 그 값으로 (없으면 그대로) — 봇 손잡이 읽기 공용</summary>
    public static void EnvSet(string k, ref double field) => field = EnvD(k, field);
    public static double PayShare = EnvD("PAYSHARE", .25);
    public static void PayPlan(SweepSim s)
    {
        if (s.S.bill >= SweepSim.Bills.Length || s.M.cleanReady || s.S.cash <= 0) return;
        double left = s.BillLeft;
        if (s.S.cash >= left) { s.PayPart(left); return; }
        double surplus = s.S.cash - s.RecentEarn * 3;
        if (surplus > 0) s.PayPart(Math.Min(left, Math.Floor(surplus * PayShare)));
    }
    public static double Reserve(SweepSim s)
    {
        if (s.S.bill >= SweepSim.Bills.Length || s.M.cleanReady) return 0;
        return 0;
    }
    static readonly string[] BotPri = Environment.GetEnvironmentVariable("BOTPRI") is string bp && bp != "" ? bp.Split(',') : null;
    // 봇은 전탄 게이지가 찬 뒤 0.6초에 조준 발사한다. VOLLEY=0이면 누르지 않는다.
    public static readonly bool PressVolleyOn = Environment.GetEnvironmentVariable("VOLLEY") != "0";
    static double volleyWait;
    static PacingPolicy()
    {   // 환경 변수로 무기 · 형태 · 전탄 연료 값을 시험한다.
        EnvSet("VACP", ref SweepSim.ProcBase[3]); EnvSet("MAGP", ref SweepSim.ProcBase[7]); EnvSet("RAILP", ref SweepSim.ProcBase[8]);
        EnvSet("MISSK", ref SweepSim.MissileK); EnvSet("VACK", ref SweepSim.VacPerK); EnvSet("MAGK", ref SweepSim.MagBlastK); EnvSet("VACG", ref SweepSim.VacGateK); EnvSet("MAGG", ref SweepSim.MagGateK);
        if (int.TryParse(Environment.GetEnvironmentVariable("CRACKN"), out int cn)) SweepSim.GateCrackAfter = cn;
        { var fd = Environment.GetEnvironmentVariable("FORMDK"); if (!string.IsNullOrEmpty(fd)) { var q = fd.Split(','); for (int k = 0; k < q.Length && k < SweepSim.FormDmgK.Length; k++) if (q[k] != "") SweepSim.FormDmgK[k] = double.Parse(q[k], System.Globalization.CultureInfo.InvariantCulture); } }
        EnvSet("CRACKK", ref SweepSim.GateCrackK); EnvSet("VFUEL", ref SweepSim.VolleyFuel);
    }
    public static void PressVolley(SweepSim s, double dt)
    {
        if (!PressVolleyOn || !s.VolleyReady) { volleyWait = 0; return; }
        volleyWait += dt; if (volleyWait < 0.6) return;
        volleyWait = 0; if (Environment.GetEnvironmentVariable("VAIM") == "0") s.FireVolley(); else s.FireVolley(s.R.ax, s.R.ay);   // 사람처럼 지금 조준점에 우클릭
    }
    /// <summary>🛠 격납고 — 신용으로 살 수 있는 가장 싼 영구 강화부터 더 못 살 때까지 (Program · Timeline 공용)</summary>
    public static void BuyHangar(SweepSim sim)
    {
        while (true)
        {
            int best = -1, cost = 999;
            for (int i = 0; i < SweepSim.UpCount; i++) { int c = sim.UpCost(i); if (c > 0 && c <= sim.M.credit && c < cost) { best = i; cost = c; } }
            if (best < 0) break;
            sim.BuyUp(best);
        }
    }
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
            if(s.S.lv[i]==0 && (id=="d_n" || id=="v_volley" || id=="e_convoy" || id=="s_tanker" || id=="b_n")) priority=Math.Max(priority,5); // 드론 · 전탄 · 호송 등 새 장치의 첫 단계를 봇이 일찍 산다.
            if(Mode=="bill" && (id=="e_val" || id=="e_talk" || id=="e_save")) priority=10;
            if(BotPri!=null && Array.Exists(BotPri,p=>id.StartsWith(p))) priority=Math.Max(priority,5); // 11-15 BOTPRI=b_,d_ — make the bot value these families like weapons (family comparison)
            double value=Mode=="cheap" ? -price : priority/(1+Math.Sqrt(price/Math.Max(1,s.S.runAvg)));
            if(value>score) { score=value;best=i; }
        }
        return best;
    }
    public static void Workshop(SweepSim s)
    {
        if(!s.R.over) return;
        while (s.S.offer.Count > 0)
        {   // 인양품 — 가장 높은 등급 (고르면 장비로 받는다)
            int best = 0; for (int i = 1; i < s.S.offer.Count; i++) if (Parts.Defs[s.S.offer[i]].rar > Parts.Defs[s.S.offer[best]].rar) best = i;
            if (!s.PickOffer(best)) break;
        }
        GearManage(s);
    }
    public static void GearManage(SweepSim s)
    {
        while (s.GearStoredCount < SweepSim.GearCapacity && s.S.gearInbox.Count > 0) s.GearClaimInbox(s.S.gearInbox[0].id);
        s.GearOpenChoice();
        if (s.S.gearChoices.Count > 0)
        {
            GearItem best = null; double score = double.NegativeInfinity;
            foreach (var item in s.S.gearChoices)
            {
                int w = SweepSim.GearSubWeapon[item.kind - SweepSim.GearSubFirst];
                if (Environment.GetEnvironmentVariable("FORCEW") is string fw && fw != "" && Array.IndexOf(fw.Split(','), SweepSim.WeaponNode[w]) < 0) continue;
                double v = s.GearScore(item) + (w == 1 ? .25 : w == 4 ? .20 : 0);
                if (v > score) { score = v; best = item; }
            }
            if (best == null) best = s.S.gearChoices[0];
            s.GearChoose(best.id);
        }
        for (int slot = 0; slot < 9; slot++)
        {
            if (SlotClosed(s, slot)) continue;
            GearItem current = s.GearAt(slot), best = slot == 0 && current?.kind != Program.BotForm - 2 ? null : current;
            foreach (var item in s.S.gear)
            {
                { int at = Array.IndexOf(s.S.gearEquipped, item.id); if (at >= 0 && at != slot) continue; }   // 11-21 다른 칸에 낀 장비는 후보 아님 (칸 옮기기가 되면서 빈 칸으로 끌어가던 것)
                if (!s.GearFits(item, slot) || item.kind < SweepSim.GearSubFirst && item.kind != Program.BotForm - 2) continue;   // 칸 규칙은 게임과 같다 (GearFits) · 주포는 봇이 고른 형태만
                if (slot == 0 && best != null && item.rarity != best.rarity && (item.rarity == 3 || best.rarity == 3))
                {
                    if (item.rarity == 3) best = item;
                    continue;
                }
                if (best == null || s.GearScore(item) > s.GearScore(best) * (slot == 0 ? 1.18 : 1.03)) best = item;
            }
            if (best != null && best != current) { if (DbgGear) Console.WriteLine($"EQUIP	{s.M.playSeconds / 60:0.0}	칸 {slot}	{SweepSim.GearNames[best.kind]}	등급 {best.rarity}	레벨 {best.level}	강화 {best.enhance}	전 {current?.rarity}+{current?.enhance}"); s.GearEquip(best.id, slot); }
        }
        if (!s.GearWorkshopOpen) return;
        var material = new System.Collections.Generic.List<int>();
        for (int rar = 0; rar <= GearFuseMax; rar++)   // 일반 · 희귀 · 영웅 장비를 각각 다섯 개씩 합성한다.
        {
            material.Clear();
            foreach (var item in s.S.gear) if (item.rarity == rar && !item.locked && Array.IndexOf(s.S.gearEquipped, item.id) < 0) material.Add(item.id);
            while (material.Count >= 5) { var fz = s.GearFuse(material.GetRange(0, 5).ToArray()); material.RemoveRange(0, 5); if (fz != null && DbgGear) Console.WriteLine($"FUSE	{s.M.playSeconds / 60:0.0}	재료 {rar}	결과 {fz.rarity} {SweepSim.GearNames[fz.kind]}"); }
        }
        if (s.S.gear.Count > 35)
        {
            var scrap = new System.Collections.Generic.List<int>();
            foreach (var item in s.S.gear) if (!item.locked && Array.IndexOf(s.S.gearEquipped, item.id) < 0 && item.rarity <= 1) scrap.Add(item.id);
            if (scrap.Count > 0) ScrapMoney += s.GearSalvage(scrap.ToArray());
        }
    }
    static readonly bool DbgGear = Environment.GetEnvironmentVariable("DBG") == "gear";   // 장비 줄 출력 (DBG=gear)
    static bool SlotClosed(SweepSim s, int slot) => slot >= 1 && slot <= 3 && slot > s.WeaponMax;   // 아직 안 열린 보조 무기 칸
    public static double ScrapMoney;   // 11-20 봇이 분해로 받은 돈 합 (측정용)
    public static double GearBudget = .30;   // 11-20 한 번 정비에 강화로 쓰는 돈 몫 (GEARK 넷째 값)
    public static void GearBuy(SweepSim s)
    {
        if (!s.GearWorkshopOpen || s.M.cleanReady) return;
        double box = s.GearBoxPrice(1), keep = Math.Max(0, s.BillLeft * .2);
        if (s.S.runs > 0 && s.S.runs % 2 == 0 && s.S.cash > keep + box * 2)
        {
            s.GearDraw(1); GearManage(s);
        }
        if (GearBox5 > 0 && s.S.cash - keep > s.GearBoxPrice(5) * GearBox5) { s.GearDraw(5); GearManage(s); }   // 11-20 남는 돈이 5회 상자 값의 GearBox5 배를 넘으면 5회 (사람은 넉넉하면 묶음을 뽑는다)
        double budget = Math.Min(s.S.cash * GearBudget, Math.Max(0, s.S.cash - keep));
        // 낮은 강화 단계부터 장비를 고르게 강화한다.
        for (int tries = 0; tries < GearTries; tries++)
        {
            GearItem pick = null; double pickKey = double.MaxValue;
            for (int slot = 0; slot < 9; slot++)
            {
                if (SlotClosed(s, slot)) continue;
                var item = s.GearAt(slot); if (item == null || item.enhance >= 10) continue;
                double price = s.GearEnhancePrice(item); if (price <= 0 || price > budget) continue;
                double k = item.enhance - (slot == 0 ? GearMainLead : slot >= 4 ? -GearPartLag : 0) + price / Math.Max(1, budget) * .01;
                if (k < pickKey) { pickKey = k; pick = item; }
            }
            if (pick == null) break;
            budget -= s.GearEnhancePrice(pick); s.GearEnhance(pick.id);
        }
        for (int slot = 0; slot < 9; slot++)
        {
            var item = s.GearAt(slot); if (item == null) continue;
            double breakthrough = s.GearBreakPrice(item);
            double spare = Math.Max(0, s.S.cash - keep);
            if (breakthrough > 0 && breakthrough <= spare && s.GearBreakthrough(item.id)) { if (DbgGear) Console.WriteLine($"BREAK	{s.M.playSeconds / 60:0.0}	칸 {slot}	등급 {item.rarity}"); }
            else if (breakthrough > 0 && DbgGear) Console.WriteLine($"NOBREAK	{s.M.playSeconds / 60:0.0}	칸 {slot}	값 {breakthrough:0.#e+0}	여유 {spare:0.#e+0}	돈 {s.S.cash:0.#e+0}");
        }
    }
    public static double GearBox5 = EnvD("GEARBOX5", 0);
    public static int GearFuseMax = (int)EnvD("GEARFUSE", 2);
    public static int GearTries = (int)EnvD("GEARTRIES", 8);   // 한 번 정비할 때 시도할 강화 횟수.
    public static double GearMainLead = EnvD("GEARLEAD", 8), GearPartLag = EnvD("GEARLAG", 1);
}
