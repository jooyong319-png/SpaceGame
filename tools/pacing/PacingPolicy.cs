using System;
using SalvageRun.Orbit.Sim;

// Test purchase heuristics, not a model of human preferences. No cash/rarity cheats.
static class PacingPolicy
{
    public static string Mode => Environment.GetEnvironmentVariable("BOT_POLICY") ?? "core";
    // 🧾 11-19 할부 6장 — 언제든 일부 납부 (wiki/plan-bills-1119.md). 봇 규칙 (스킬로 키울까 · 모아 둘까):
    //   ① 기한 PayLead 판 앞부터(또는 납부일) 가진 돈을 다 낸다 — 다 차면 그때 납부 완료 (남긴 판 ≤ PayLead)
    //   ② 그 전엔 남은 판에 벌 돈을 어림한다 (최근 판 벌이 × 판마다 늘어나는 비율 · PayK 만큼만 믿음). 그걸로 남은 금액을 못 채우면 모자란 몫을 지금 낸다
    //      단 지난 판 벌이의 PayShare 까지만 — 나머지 벌이 · 모아 둔 돈은 스킬 (다 내면 형태 같은 큰 칸을 영영 못 사 성장이 멈췄다)
    //   ②′ 남은 판을 다 모아도 못 채울 판이면(대출이 남았을 때) 미리 내지 않는다 — 키워서 다음 할부를 준비
    //   ③ 납부일에 남은 금액이 있으면 대출(회사마다 3번) · 안 되면 파산 (Program · Timeline 루프)
    static double EnvD(string k, double d) => double.TryParse(Environment.GetEnvironmentVariable(k), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double v) ? v : d;
    public static double PayK = EnvD("PAYK", .8), PayShare = EnvD("PAYSHARE", .5), GrowMax = EnvD("PAYGROW", 1.12); public static int PayLead = (int)EnvD("PAYLEAD", 2), PayKeepLoans = (int)EnvD("PAYKEEP", 2);   // PayKeepLoans — 대출이 이만큼 남아 있을 때만 「못 채울 할부는 미리 안 냄」 (마지막 한 번은 아껴 둔다)
    public static double PayRich = EnvD("PAYRICH", 8);   // 11-20 PAYRICH=0 이면 옛 규칙 (기한까지 모음)
    public static bool PayWindow(SweepSim s) => s.S.overdue || s.BillRunsLeft <= PayLead;
    /// <summary>최근 판 벌이가 판마다 몇 배씩 느는지 (최근 6판 앞 · 뒤 절반 비교 · 1 ~ GrowMax)</summary>
    public static double Growth(SweepSim s)
    {
        var e = s.S.runEarn; if (e == null || e.Count < 4) return GrowMax;
        int h = e.Count / 2; double a = 0, b = 0; for (int i = 0; i < h; i++) { a += e[i]; b += e[e.Count - h + i]; }
        if (a <= 0) return GrowMax;
        return Math.Max(1, Math.Min(GrowMax, Math.Pow(b / a, 1.0 / (e.Count - h))));
    }
    /// <summary>남은 판에 벌 돈 어림 (봇 전용 · 화면의 「모자람 예상」은 늘어나는 비율 없이 BillForecast)</summary>
    public static double Expect(SweepSim s)
    {
        double g = Growth(s), e = s.RecentEarn, t = 0, m = 1; int n = s.BillRunsLeft;
        for (int k = 0; k < n; k++) { m *= g; t += e * m; }
        return t;
    }
    public static void PayPlan(SweepSim s)
    {
        if (s.S.bill >= SweepSim.Bills.Length || s.M.cleanReady || s.S.cash <= 0) return;
        double left = s.BillLeft;
        if (Environment.GetEnvironmentVariable("DBG") == "pay") Console.WriteLine($"PAY	{s.M.playSeconds / 60:0.0}	{s.M.company}	{s.S.bill}	{s.S.runs}	{s.BillRunsLeft}	{left:0.##e+0}	{s.S.cash:0.##e+0}	{s.RecentEarn:0.##e+0}	{Growth(s):0.00}	F{s.Frontier}");
        if (PayWindow(s)) { s.PayPart(s.S.cash); return; }
        if (PayRich > 0 && s.S.cash >= left * PayRich) { s.PayPart(left); return; }   // 11-20 장비로 돈이 넘치면(남은 할부의 PayRich 배) 기한을 기다리지 않고 바로 완납
        double exp = Expect(s), gap = left - exp * PayK;
        if (s.S.cash + exp < left && s.LoansLeft >= PayKeepLoans && s.S.bill < SweepSim.Bills.Length - 1) return;   // 다 모아도 못 채울 판이면 미리 내지 않고 키운다 — 납부일에 대출 (사람도 그렇게 한다 · 다 내던 봇은 성장이 멈춰 대출 · 파산이 이어졌다)
        double last = s.S.runEarn != null && s.S.runEarn.Count > 0 ? s.S.runEarn[s.S.runEarn.Count - 1] : 0;
        if (gap > 0) s.PayPart(Math.Min(Math.Min(s.S.cash, gap), last * PayShare));
    }
    public static double Reserve(SweepSim s)
    {
        if (s.S.bill >= SweepSim.Bills.Length || s.M.cleanReady) return 0;
        return PayWindow(s) ? double.MaxValue : 0;   // 11-19 모아 둘 몫은 PayPlan 이 이미 냈다
    }
    static readonly string[] BotPri = Environment.GetEnvironmentVariable("BOTPRI") is string bp && bp != "" ? bp.Split(',') : null;
    // 11-18 C 전탄 발사 — 게임은 AUTO 여도 사람이 우클릭으로 쏜다(사장님 11-07). 봇은 사람 대신 게이지가 차고 0.6초 뒤 조준점에 쏜다 (전: 한 번도 안 눌러 전탄 0/10). VOLLEY=0 이면 안 누름
    public static readonly bool PressVolleyOn = Environment.GetEnvironmentVariable("VOLLEY") != "0";
    static double volleyWait;
    static PacingPolicy() { { var ci = System.Globalization.CultureInfo.InvariantCulture; var fs = System.Globalization.NumberStyles.Float; if (double.TryParse(Environment.GetEnvironmentVariable("VACP"), fs, ci, out double vp)) SweepSim.ProcBase[3] = vp; if (double.TryParse(Environment.GetEnvironmentVariable("MAGP"), fs, ci, out double mp)) SweepSim.ProcBase[7] = mp; if (double.TryParse(Environment.GetEnvironmentVariable("RAILP"), fs, ci, out double rp)) SweepSim.ProcBase[8] = rp; if (double.TryParse(Environment.GetEnvironmentVariable("MISSK"), fs, ci, out double mk)) SweepSim.MissileK = mk; if (double.TryParse(Environment.GetEnvironmentVariable("VACK"), fs, ci, out double vk)) SweepSim.VacPerK = vk; if (double.TryParse(Environment.GetEnvironmentVariable("MAGK"), fs, ci, out double gk)) SweepSim.MagBlastK = gk; if (double.TryParse(Environment.GetEnvironmentVariable("VACG"), fs, ci, out double vg)) SweepSim.VacGateK = vg; if (double.TryParse(Environment.GetEnvironmentVariable("MAGG"), fs, ci, out double mgg)) SweepSim.MagGateK = mgg; if (int.TryParse(Environment.GetEnvironmentVariable("CRACKN"), out int cn)) SweepSim.GateCrackAfter = cn; { var fd = Environment.GetEnvironmentVariable("FORMDK"); if (!string.IsNullOrEmpty(fd)) { var q = fd.Split(','); for (int k = 0; k < q.Length && k < SweepSim.FormDmgK.Length; k++) if (q[k] != "") SweepSim.FormDmgK[k] = double.Parse(q[k], ci); } } if (double.TryParse(Environment.GetEnvironmentVariable("CRACKK"), fs, ci, out double ck)) SweepSim.GateCrackK = ck; } if (double.TryParse(Environment.GetEnvironmentVariable("VFUEL"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double vf)) SweepSim.VolleyFuel = vf; }   // 시험용 전탄 연료   // 11-18 F 무기 · 형태 맞춤용 VACP · MAGP · RAILP · MISSK
    public static void PressVolley(SweepSim s, double dt)
    {
        if (!PressVolleyOn || !s.VolleyReady) { volleyWait = 0; return; }
        volleyWait += dt; if (volleyWait < 0.6) return;
        volleyWait = 0; if (Environment.GetEnvironmentVariable("VAIM") == "0") s.FireVolley(); else s.FireVolley(s.R.ax, s.R.ay);   // 사람처럼 지금 조준점에 우클릭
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
            if(s.S.lv[i]==0 && (id=="d_n" || id=="v_volley" || id=="e_convoy" || id=="s_tanker" || id=="b_n")) priority=Math.Max(priority,5); // 11-18 C 새 장치 첫 단계는 무기만큼 원한다 (전 1 이라 드론 33 · 전탄 · 호송 34 · 연료선 45분에야 삼)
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
        if (s.S.gearV > 0)
        {
            while (s.S.offer.Count > 0)
            {
                int best = 0; for (int i = 1; i < s.S.offer.Count; i++) if (Parts.Defs[s.S.offer[i]].rar > Parts.Defs[s.S.offer[best]].rar) best = i;
                if (!s.PickOffer(best)) break;
            }
            GearManage(s);
            return;
        }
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
            if (slot >= 1 && slot <= 3 && slot > s.WeaponMax) continue;
            GearItem current = s.GearAt(slot), best = slot == 0 && current?.kind != Program.BotForm - 2 ? null : current;
            foreach (var item in s.S.gear)
            {
                if (item.kind < 6 && (slot != 0 || item.kind != Program.BotForm - 2) || item.kind >= 6 && item.kind < 13 && (slot < 1 || slot > 3) || item.kind >= 13 && slot != item.kind - 9) continue;
                if (slot >= 1 && slot <= 3)
                {
                    bool duplicate = false; for (int q = 1; q <= 3; q++) if (q != slot && s.GearAt(q)?.kind == item.kind) duplicate = true;
                    if (duplicate) continue;
                }
                if (slot == 0 && best != null && item.rarity != best.rarity && (item.rarity == 3 || best.rarity == 3))
                {
                    if (item.rarity == 3) best = item;
                    continue;
                }
                if (best == null || s.GearScore(item) > s.GearScore(best) * (slot == 0 ? 1.18 : 1.03)) best = item;
            }
            if (best != null && best != current) { if (Environment.GetEnvironmentVariable("DBG") == "gear") Console.WriteLine($"EQUIP	{s.M.playSeconds / 60:0.0}	칸 {slot}	{SweepSim.GearNames[best.kind]}	등급 {best.rarity}	레벨 {best.level}	강화 {best.enhance}	전 {current?.rarity}+{current?.enhance}"); s.GearEquip(best.id, slot); }
        }
        if (!s.GearWorkshopOpen) return;
        var material = new System.Collections.Generic.List<int>();
        for (int rar = 0; rar <= GearFuseMax; rar++)   // 11-20 일반 · 희귀 · 영웅 다섯씩 합성 (전: 일반만)
        {
            material.Clear();
            foreach (var item in s.S.gear) if (item.rarity == rar && !item.locked && Array.IndexOf(s.S.gearEquipped, item.id) < 0) material.Add(item.id);
            while (material.Count >= 5) { var fz = s.GearFuse(material.GetRange(0, 5).ToArray()); material.RemoveRange(0, 5); if (fz != null && Environment.GetEnvironmentVariable("DBG") == "gear") Console.WriteLine($"FUSE	{s.M.playSeconds / 60:0.0}	재료 {rar}	결과 {fz.rarity} {SweepSim.GearNames[fz.kind]}"); }
        }
        if (s.S.gear.Count > 35)
        {
            var scrap = new System.Collections.Generic.List<int>();
            foreach (var item in s.S.gear) if (!item.locked && Array.IndexOf(s.S.gearEquipped, item.id) < 0 && item.rarity <= 1) scrap.Add(item.id);
            if (scrap.Count > 0) ScrapMoney += s.GearSalvage(scrap.ToArray());
        }
    }
    public static double ScrapMoney;   // 11-20 봇이 분해로 받은 돈 합 (측정용)
    public static double GearBudget = .30;   // 11-20 한 번 정비에 강화로 쓰는 돈 몫 (GEARK 넷째 값)
    public static void GearBuy(SweepSim s)
    {
        if (!s.GearWorkshopOpen || s.S.gearV <= 0 || s.S.overdue || s.BillRunsLeft <= 2 || s.M.cleanReady) return;
        double box = s.GearBoxPrice(1), keep = Math.Max(0, s.BillLeft - (GearKeepFlat ? s.RecentEarn * s.BillRunsLeft * GearKeepK : Expect(s) * .85));   // 11-20 화면의 「모자람 예상」처럼 성장 가정 없이 (전 Expect: 마지막 할부 10판을 ×1.12^n 으로 믿고 강화에 써서 6차 파산 12/40)
        if (s.ShopOpen && !s.S.gearMerchantUsed && s.S.cash > keep + s.GearBoxPrice(1, true) * 2) { s.GearDraw(1, true); GearManage(s); }
        if (s.S.runs > 0 && s.S.runs % 2 == 0 && s.S.cash > keep + box * 2)
        {
            s.GearDraw(1); GearManage(s);
        }
        if (GearBox5 > 0 && s.S.cash - keep > s.GearBoxPrice(5) * GearBox5) { s.GearDraw(5); GearManage(s); }   // 11-20 남는 돈이 5회 상자 값의 GearBox5 배를 넘으면 5회 (사람은 넉넉하면 묶음을 뽑는다)
        double budget = Math.Min(s.S.cash * GearBudget, Math.Max(0, s.S.cash - keep));
        // 11-20 사람처럼 낀 장비를 고루 강화 (전: 주포만 · 보조 무기 · 부품 강화 0) — 강화 단계가 낮은 것부터 · 주포는 GearMainLead 단계 앞서 · 부품은 GearPartLag 단계 뒤
        for (int tries = 0; tries < GearTries; tries++)
        {
            GearItem pick = null; double pickKey = double.MaxValue;
            for (int slot = 0; slot < 9; slot++)
            {
                if (slot >= 1 && slot <= 3 && slot > s.WeaponMax) continue;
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
            if (breakthrough > 0 && breakthrough <= spare && s.GearBreakthrough(item.id)) { if (Environment.GetEnvironmentVariable("DBG") == "gear") Console.WriteLine($"BREAK	{s.M.playSeconds / 60:0.0}	칸 {slot}	등급 {item.rarity}"); }
            else if (breakthrough > 0 && Environment.GetEnvironmentVariable("DBG") == "gear") Console.WriteLine($"NOBREAK	{s.M.playSeconds / 60:0.0}	칸 {slot}	값 {breakthrough:0.#e+0}	여유 {spare:0.#e+0}	돈 {s.S.cash:0.#e+0}");
        }
    }
    public static double GearBox5 = EnvD("GEARBOX5", 0);
    public static int GearFuseMax = (int)EnvD("GEARFUSE", 2);
    public static bool GearKeepFlat = EnvD("GEARKEEP", 1) > 0; public static double GearKeepK = EnvD("GEARKEEPK", .9);
    public static int GearTries = (int)EnvD("GEARTRIES", 8);   // 11-20 한 번 정비에 강화 시도 수 (전 주포 4)
    public static double GearMainLead = EnvD("GEARLEAD", 8), GearPartLag = EnvD("GEARLAG", 1);
    // 🧳 11-15 떠돌이 상인 — 스킬을 다 산 뒤 남는 돈(청구서 몫 빼고)으로: 관문에 막혔으면 관문 폭약 · 판 벌이 ShopPartRuns 판 이하의 맞춤 부품. NOSHOP=1 이면 안 삼
    public static readonly bool NoShop = Environment.GetEnvironmentVariable("NOSHOP") == "1", ShopAll = Environment.GetEnvironmentVariable("SHOPALL") == "1";   // SHOPALL=1 — 연료 · 전탄 · 과부하도 남는 돈이면 늘 산다 (11-15 첫 재기: 청구서 모으던 돈을 먹어 완납 129 → 148분)
    public static double ShopPartRuns = double.TryParse(Environment.GetEnvironmentVariable("SHOPRUNS"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var spr) ? spr : 1.5;
    public static long ShopVisits, ShopVisitsBuy, ShopVisitsCan; public static double ShopSpent; public static readonly System.Collections.Generic.Dictionary<string, int> ShopGot = new System.Collections.Generic.Dictionary<string, int>();
    static int lastVisitRun = -1;
    public static readonly double[] ShopByBill = new double[4], SkillByBill = new double[4]; static SweepSim lastSim; static double lastSkill;   // 청구서 0~3 · 4~7 · 8~11 · 12~ 구간별 가게 지출
    public static void Shop(SweepSim s)
    {
        if (s.R == null || !s.R.over || !s.ShopOpen || s.S.shop == null) return;
        { double sk = s.Spend.skill; if (!ReferenceEquals(s, lastSim)) { lastSim = s; lastSkill = sk; } if (sk > lastSkill) SkillByBill[Math.Min(3, s.RouteBill / 4)] += sk - lastSkill; lastSkill = sk; }   // 구간별 스킬 지출 (가게 들를 때마다 차이)
        bool first = lastVisitRun != s.S.runs + s.M.company * 100000; lastVisitRun = s.S.runs + s.M.company * 100000;
        double spare = s.S.cash - Reserve(s), cheap = double.MaxValue;
        for (int k = 0; k < s.S.shop.Count; k++) if (!s.ShopSold(k)) cheap = Math.Min(cheap, s.ShelfPrice(k));
        if (first) { ShopVisits++; if (spare >= cheap) ShopVisitsCan++; }
        if (NoShop) return;
        bool any = false;
        for (int pass = 0; pass < 3; pass++)
            for (int k = 0; k < s.S.shop.Count; k++)
            {
                if (s.ShopSold(k)) continue;
                int id = s.S.shop[k]; double p = s.ShelfPrice(k); if (p > s.S.cash - Reserve(s)) continue;
                bool want;
                if (SweepSim.IsCons(id))
                {
                    if (s.ConsLoaded(id)) continue;
                    want = pass == 0 ? id == SweepSim.ConsGate && s.ShopGateOn && s.S.shopGateLeft >= 0 : pass == 1 && ShopAll && (id == SweepSim.ConsFuel || id == SweepSim.ConsVolley || id == SweepSim.ConsDmg);   // 관문 폭약 = 지난 판 최전선 관문에 닿고도 못 깼을 때만
                }
                else
                {
                    int old = s.S.parts[Parts.Defs[id].slot];
                    want = pass == 2 && PartScore(s, id) > PartScore(s, old) && p <= s.S.runAvg * ShopPartRuns;
                }
                if (!want) continue;
                if (s.BuyPart(k))
                {
                    any = true; ShopSpent += p; ShopByBill[Math.Min(3, s.RouteBill / 4)] += p;
                    string nm = SweepSim.IsCons(id) ? SweepSim.ConsName[id - SweepSim.Cons0] : "부품 " + Parts.RarName[Parts.Defs[id].rar];
                    ShopGot[nm] = (ShopGot.TryGetValue(nm, out int c) ? c : 0) + 1;
                }
            }
        if (any && first) ShopVisitsBuy++;
    }
    public static string ShopLine(double skillSum)
    {
        var parts = new System.Collections.Generic.List<string>(); foreach (var kv in ShopGot) parts.Add(kv.Key + " " + kv.Value);
        string seg = " · 구간별 가게/스킬 (청구서 0~3 · 4~7 · 8~11 · 12~) "; for (int b = 0; b < 4; b++) seg += (b > 0 ? " · " : "") + (ShopByBill[b] / Math.Max(1, SkillByBill[b]) * 100).ToString("0.0") + "%";
        return $"🧳 가게 — 방문 {ShopVisits} · 살 돈 있던 방문 {ShopVisitsCan * 100 / Math.Max(1, ShopVisits)}% · 산 방문 {ShopVisitsBuy * 100 / Math.Max(1, ShopVisits)}% · 지출 {ShopSpent:0.##e+0} (스킬의 {ShopSpent / Math.Max(1, skillSum) * 100:0.0}%) · 산 것: {(parts.Count > 0 ? string.Join(" · ", parts) : "없음")}{(NoShop ? " [NOSHOP]" : "")}" + seg;
    }
}
