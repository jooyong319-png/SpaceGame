using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SalvageRun.Orbit.Sim;

static partial class Timeline
{
    static void Header(int n)
    {
        Console.WriteLine("# Timeline A — 1118 관측 전용");
        Console.WriteLine($"seed={string.Join(",", Enumerable.Range(1,n).Select(i=>i*7+1))}; FORM={Program.BotForm}; BOTW={Environment.GetEnvironmentVariable("BOTW") ?? "3"}; BOT_POLICY={PacingPolicy.Mode}");
        Console.WriteLine("경제/실험 옵션 (미설정은 코드 기본값):");
        // Explicit allowlist: never dump unrelated environment variables or secrets.
        string keys = "HIRE NOPAY EARN EARNX INFL INFLATE BILLV BILLAMT DUEV INC SHARE GATEHP RANKHP CARE FORMPOW FORMGAP FORMVAL LOANMULT NOOFFER NOSHOP SHOPALL SHOPRUNS BOTPRI FORCEW SHIP VOYAGE RELAYOUT DVAL DRONEC BHC POUCH REDV OLDREWARD GATETIER GATEFROM GATEODDS HARP FROSTK FHOLD BPOW TANKR DETR LZP LZG MINER MINEP HOLOK FRAGR FRAGK FRAGN ORBK MINEPROC ORBPROC ORBRK FRAGBIG LZK";
        Console.WriteLine(string.Join("; ", keys.Split(' ').Select(k=>k+"="+(Environment.GetEnvironmentVariable(k) ?? "기본"))));
        Console.WriteLine($"유효값: BotEarn={SweepSim.BotEarn}; InflateK={SweepSim.InflateK}; LoanMult={SweepSim.LoanMult}; BillK=[{string.Join(",",SweepSim.BillK)}]; 정비={Constant("ShopSec")}초\n");
    }
    sealed class Observation
    {
        public string id, phase, evidence;
        public double time;
        public int rank, run;
    }
    sealed class Bin
    {
        public double gross, kept, cash, seconds, d;
        public int form;
        public bool complete;
    }
    sealed class Observer
    {
        readonly SweepSim s;
        readonly Func<double> now;
        public readonly int seed;
        public readonly Dictionary<string,Observation> events = new Dictionary<string,Observation>();
        public readonly Bin[] bins = Enumerable.Range(0,24).Select(_=>new Bin()).ToArray();
        public readonly double initialD;
        public double firstRunE = double.NaN;
        public readonly Dictionary<string,double> economy = new Dictionary<string,double>();
        int auditSeq, dropRun;
        double runDrops;
        double t0, gross0, kept0, cash0, boundaryD, lastCash; int spot=SweepSim.DbgSpot, gust=SweepSim.DbgGust;
        int lastOrbit = -1;
        int boundaryForm, knot, rev, cal, awk;
        readonly double[] damage = new double[SweepSim.DmgCatN];
        readonly Dictionary<int,Junk> before = new Dictionary<int,Junk>();
        readonly Dictionary<int,int> signatures = new Dictionary<int,int>();
        readonly HashSet<string> successes = new HashSet<string>();
        public Observer(SweepSim sim, int seed, Func<double> now)
        { s=sim; this.seed=seed; this.now=now; initialD=Damage(sim); lastCash=s.S.cash; knot=SweepSim.DbgKnot; rev=SweepSim.DbgRevVolley; cal=SweepSim.DbgCal; }
        public void Mark(string id,string phase,string evidence)
        {
            string key=phase+":"+id;
            if (!events.ContainsKey(key)) events.Add(key,new Observation { id=id,phase=phase,evidence=evidence,time=now(),rank=s.Rank,run=s.S.runs });
        }
        void Success(string id,string evidence)
        {
            if(successes.Add(id)) Mark(id,"first_success",evidence);
            else Mark(id,"repeat_success",evidence);
        }
        public void Unlocks()
        {
            for(int i=0;i<SweepSim.NodeCount;i++)
            {
                string id=SweepSim.Nodes[i].id;
                if(events.ContainsKey("unlock:"+id)) continue;
                var state=s.State(i);
                if(state==NodeSt.Can || state==NodeSt.Poor) Mark(id,"unlock","State=Can/Poor (재화·열쇠 부족 허용)");
            }
        }
        public void Event(SwEvent e)
        {
            if(e.kind==SwEv.NodeBought)
            {
                string id=SweepSim.Nodes[(int)e.v].id;
                Mark(id,"buy","NodeBought");
                Mark(id,"unlock","구매 성공으로 접근 가능 확인 (이전 관측 없을 때 상한 시각)");
                Unlocks();
                if(SweepSim.IsForm(id)) Mark("form","buy","NodeBought:"+id);
                if(s.AwkOwned) Mark("awaken","buy","AwkOwned");
                if(id=="e_convoy" && s.Lv(id)>=3) Mark("convoy2","buy","e_convoy>=3");
            }
            if(e.kind==SwEv.GateDie && e.k==1) { Success("gate:"+s.S.orbit,"GateDie k=1"); Mark("gate","first_success","GateDie k=1"); }
            if(e.kind==SwEv.Volley) Mark("volley","trigger","Volley: 발사 시작, 피해 확정 아님");
            if(e.kind==SwEv.Release && e.v>0)
            {
                Mark("blackhole","first_proc","Release: 흡수 잔해 "+e.v+"개");
                Success("blackhole","Release: 흡수 잔해 "+e.v+"개 회수");
            }
            if(e.kind==SwEv.Broke && e.v>0 && before.TryGetValue((int)e.v-1,out var j))
            {
                int sig=signatures[j.id];
                if(sig>0 && sig<100 && sig!=10) Success("trait:"+sig,"Broke: 특성 잔해 처치 (연계 전체 성공 아님)");
                if(j.convoy) Success("convoy","Broke: 호송 잔해 회수");
            }
        }
        public double lastSkillT=-1; double lastSkill;   // 11-18 H 완납 전 마지막 스킬 지출 시각 (단계 구매 포함 · buy 사건은 칸의 첫 구매만)
        public void Observe()
        {
            if((s.S.bill<SweepSim.Bills.Length || s.S.debt>0) && s.Spend.skill>lastSkill+1e-9) { lastSkill=s.Spend.skill; lastSkillT=now(); }
            int bin=(int)(now()/5);
            double drops=AuditDelta();
            if(bin>=0 && bin<24) { bins[bin].gross+=drops; bins[bin].kept+=drops; }
            if(bin>=0 && bin<24) bins[bin].cash+=s.S.cash-lastCash;
            lastCash=s.S.cash;
            if(s.R==null) return;
            if(s.R.packed.Count>0) Mark("blackhole","first_proc","packed.Count>0: 실제 흡수");
            if(s.S.orbit!=lastOrbit) { Unlocks();lastOrbit=s.S.orbit; }
            if(!s.R.over && !s.R.clean)
            {
                Mark("planet:"+s.S.orbit,"arrival","실제 궤도 진입");
                if(s.SpotOn||s.GustOn||s.KnotOn||s.RevOn||s.CalOn||s.R.junk.Any(j=>!j.dead&&j.sig==s.Trait))
                    Mark("trait:"+s.Trait,"appearance","공개 활성/잔해: 성공 아님");
            }
            if(s.R.awakenCount>awk) Mark("awaken","trigger","awakenCount 증가: 피해 귀속은 미측정");
            awk=s.R.awakenCount;
            if(SweepSim.DbgKnot>knot) Success("trait:10","DbgKnot 증가");
            if(SweepSim.DbgSpot>spot) Success("trait:5","DbgSpot: 대적점 안 한 판 5처치"); if(SweepSim.DbgGust>gust) Success("trait:8","DbgGust: 돌풍 중 한 판 5처치"); spot=SweepSim.DbgSpot; gust=SweepSim.DbgGust;   // 11-18 E
            if(SweepSim.DbgRevVolley>rev) Success("trait:11","DbgRevVolley 증가");
            if(SweepSim.DbgCal>cal) Success("trait:12","DbgCal 증가");
            knot=SweepSim.DbgKnot; rev=SweepSim.DbgRevVolley; cal=SweepSim.DbgCal;
        }
        public void BeforeTick()
        {
            t0=now()*60; gross0=Gross(); kept0=s.R.Earned; cash0=s.S.cash;
            before.Clear(); signatures.Clear();
            foreach(var j in s.R.junk) if(!j.dead) { before[j.id]=j; signatures[j.id]=j.sig; }
            Array.Copy(s.R.dmgBy,damage,damage.Length);
            if((int)(t0/300)!=(int)((t0+Constant("Dt")+1e-7)/300)) { boundaryD=Damage(s); boundaryForm=s.Ship; }
        }
        double Gross()=>s.R.Earned+s.R.cut; // debt withholding is income; bill-tag credits stay separate
        double AuditDelta()
        {
            if(dropRun!=s.S.runs) { dropRun=s.S.runs;runDrops=0; }
            double drops=0;
            // Read only; logs may survive bankruptcy, use their monotonic sequence.
            if(s.S.economy!=null) for(int i=s.S.economy.Count-1;i>=0;i--)
            {
                var e=s.S.economy[i]; if(e.seq<=auditSeq) break;
                if(!economy.ContainsKey(e.kind)) economy[e.kind]=0;
                economy[e.kind]+=e.amount;
                if(e.kind=="direct_drop" || e.kind=="trait_drop") drops+=e.amount;
            }
            auditSeq=s.S.economySeq;runDrops+=drops;return drops;
        }
        public void AfterTick()
        {
            double end=now()*60;
            double drops=AuditDelta();
            AddInterval(t0,end,Gross()-gross0+drops,s.R.Earned-kept0+drops,s.S.cash-cash0,boundaryD,boundaryForm);
            lastCash=s.S.cash;
            for(int c=0;c<damage.Length;c++) if(s.R.dmgBy[c]>damage[c])
            {
                string id=c==0 ? "form:"+s.Ship : "damage:"+c;
                Mark(id,"first_proc","dmgBy["+c+"] 증가");
                if(c==11) Mark("blackhole","first_proc","dmgBy[11] 증가: 실제 피해");
                if(c==0 && s.Ship>=2) Mark("form","first_proc","주포 피해 증가 (각성·연계 포함)");
                if(c==9 && s.R.earnDrone>0) Mark("drone","first_success","드론 회수 수입>0 (처치 귀속은 미측정)");
            }
            if(s.R.over && double.IsNaN(firstRunE)) firstRunE=(Gross()+runDrops)/(s.R.t+Constant("ShopSec"));
        }
        public void Advance(double seconds,bool combat)
        {
            double start=now()*60;
            AddInterval(start,start+seconds,0,0,0,Damage(s),s.Ship);
        }
        void AddInterval(double start,double end,double gross,double kept,double cash,double d,int form)
        {
            if(end<=start) return;
            for(int i=Math.Max(0,(int)(start/300));i<24 && i*300<end;i++)
            {
                var b=bins[i]; double overlap=Math.Max(0,Math.Min(end,(i+1)*300)-Math.Max(start,i*300));
                double f=overlap/(end-start); b.seconds+=overlap; b.gross+=gross*f; b.kept+=kept*f; b.cash+=cash*f;
                if(end+1e-7>=(i+1)*300) { b.complete=true; b.d=d; b.form=form; }
            }
        }
    }
    // Deterministic neutral-target expectation, no RoundP/Hit/Fire calls. Persistent
    // multipliers mirror Skills2 and RawDmgMul; temporary buffs are excluded.
    static double Damage(SweepSim s)
    {
        string[] care={"z_belt","z_jup","z_sat","z_ura","z_nep","z_kui","z_oort","z_helio","z_inter"};
        double k=Math.Pow(1.08,s.Deep("c_pow"))*Math.Pow(1.06,s.Deep("c_spd"))*Math.Pow(1.05,s.Deep("m2_pow"))*Math.Pow(1.1,s.Lv("c_final"));
        for(int i=0;i<care.Length;i++) k*=Math.Pow(SweepSim.PlanetCareK[i],s.Lv(care[i]));
        double raw=1+0.08*s.Up(0)+0.10*s.Lv("c_spd")+s.Part("dmg")+s.Part("spd")+(s.Lv("k_claw")>0?0.4:0)+0.15*s.Lv("m2_pow")+0.10*s.Lv("i_claw");
        double p=s.ClawDmg*Math.Pow(1.5,s.Lv("m_claw"))*k*raw;
        double f=s.Ship switch { 1=>0.7,2=>SweepSim.HarpoonFirst,3=>SweepSim.ZapK*(1+0.4*s.Lv("ft_b")),4=>SweepSim.MissileK,5=>SweepSim.FrostK*(1+0.1*s.Lv("ff_a")),6=>SweepSim.ClusK,7=>SweepSim.LzK*3,_=>1 };
        // Expected stochastic rounding with a minimum-one clamp, then FormOnHit.
        double v=p*f, lo=Math.Floor(v), fraction=v-lo;
        double Rounded(double x)=>Math.Max(1,Math.Min(SweepSim.DmgCap,x))*s.FormPowK;
        return (1-fraction)*Math.Max(1,Rounded(lo))+fraction*Math.Max(1,Rounded(lo+1));
    }
    sealed class Target
    {
        public string name,key,nominal; public double lo,hi;
        public Target(string name,string key,string nominal,double lo,double hi) { this.name=name;this.key=key;this.nominal=nominal;this.lo=lo;this.hi=hi; }
    }
    // Literal transcription of plan-level-1118 §6.3. No targets inferred from observations.
    static readonly Target[] Targets={
        new Target("지구 도착","arrival:planet:0",".37",.30,.50),
        new Target("청구1","청구서 1장 납부","6",5,7),new Target("달","arrival:planet:1","7",6,8),
        new Target("청구2","청구서 2장 납부","14",12,15),new Target("화성","arrival:planet:2","15",14,17),
        new Target("첫 형태 구매","buy:form","20",18,23),new Target("드론 구매","buy:d_n","22",21,25),
        new Target("청구3","청구서 3장 납부","23",21,25),new Target("소행성대","arrival:planet:5","24",23,27),
        new Target("채찍 구매","buy:w_whip","26",24,29),new Target("전탄 발사","trigger:volley","28",26,31),new Target("호송 구매","buy:e_convoy","29",27,32),
        new Target("청구4","청구서 4장 납부","31",29,33),new Target("케레스","arrival:planet:12","32",30,35),
        new Target("블랙홀 실제 효과","first_proc:blackhole","35",33,38),
        new Target("청구5","청구서 5장 납부","38",36,40),new Target("목성","arrival:planet:3","39",37,42),
        new Target("각성 구매","buy:awaken","42",40,45),new Target("각성 실제 효과","first_proc:awaken","43",41,46),
        new Target("청구6","청구서 6장 납부","46",44,48),new Target("유로파","arrival:planet:13","47",45,50),
        new Target("청구7","청구서 7장 납부","53",51,55),new Target("토성","arrival:planet:4","54",52,57),
        new Target("청구8","청구서 8장 납부","60",58,62),new Target("타이탄","arrival:planet:14","61",59,64),
        new Target("청구9","청구서 9장 납부","67",65,69),new Target("천왕성","arrival:planet:6","68",66,71),
        new Target("청구10","청구서 10장 납부","75",73,77),new Target("해왕성","arrival:planet:7","76",74,79),
        new Target("청구11","청구서 11장 납부","83",81,85),new Target("카이퍼","arrival:planet:8","84",82,87),
        new Target("청구12","청구서 12장 납부","91",89,93),new Target("오르트","arrival:planet:9","92",90,95),
        new Target("노심 구매","buy:m3_core","92",90,96),new Target("두줄호송 구매","buy:convoy2","98",95,101),
        new Target("청구13","청구서 13장 납부","99",97,101),new Target("계면","arrival:planet:10","100",98,103),
        new Target("청구14","청구서 14장 납부","108",105,110),new Target("성간","arrival:planet:11","109",107,112),
        new Target("청구15","청구서 15장 납부","118",110,125),new Target("완납","완납","118",110,125),new Target("청산 출동 끝","청산 출동 끝","120~123",112,128),
        new Target("첫 관문 성공","first_success:gate","7",6,8),new Target("첫 포격 구매","buy:w_orb","24",22,26),new Target("기뢰 구매","buy:w_mine","32",29,35),
        new Target("블랙홀 구매","buy:b_n","34",32,36),new Target("진공 구매","buy:w_vac","39",36,42),new Target("홀로 구매","buy:w_holo","54",51,57),new Target("레일 구매","buy:w_rail","76",73,79)
    };
    static double Median(IEnumerable<double> values) { var a=values.Where(x=>!double.IsNaN(x)).OrderBy(x=>x).ToArray();return a.Length==0?double.NaN:a[a.Length/2]; }
    static string Num(double x)=>double.IsNaN(x)||double.IsInfinity(x)?"—":F(x);
    static double Ratio(double x,double y)=>y>0?x/y:double.NaN;
    static void Report(List<Sample> samples)
    {
        Console.WriteLine("\n## 씨앗별 완료\n| seed | 완납 분 | 종료 분 | 청산 완료 |\n|---:|---:|---:|---|");
        foreach(var s in samples) Console.WriteLine($"| {s.seed} | {(s.first.TryGetValue("완납",out double paid)?F(paid):"미도달")} | {F(s.end)} | {s.won} |");
        { var g=samples.Where(s=>s.first.ContainsKey("완납") && s.observer.lastSkillT>=0).Select(s=>s.first["완납"]-s.observer.lastSkillT).OrderBy(x=>x).ToArray(); if(g.Length>0) Console.WriteLine($"\n마지막 스킬 지출 → 완납 (단계 구매 포함): P50 {F(g[g.Length/2])} · P90 {F(g[(int)(g.Length*.9)])} · 3분 넘는 씨앗 {g.Count(x=>x>3)}/{g.Length} · 5분 넘는 씨앗 {g.Count(x=>x>5)}/{g.Length}"); }   // 11-18 H
        Console.WriteLine("\n경제 감사 로그 합계 (각 seed 전 관측기간, E의 회수 수입과 구분):\n| seed | 항목 | 금액 |\n|---:|---|---:|");
        foreach(var s in samples) foreach(var e in s.observer.economy.OrderBy(e=>e.Key)) Console.WriteLine($"| {s.seed} | {e.Key} | {F(e.Value)} |");
        Console.WriteLine("\n## §6.3 P50 판정\n구매와 효과를 구분한다. 각성 전용 피해 귀속은 공개 상태로 확인 불가하여 미측정. P50은 도달 표본만, 도달 수를 반드시 병기한다.");
        Console.WriteLine("| 사건 | 목표 | 허용 분 | P50 | 도달 | 판정 |\n|---|---:|---|---:|---:|---|");
        foreach(var t in Targets)
        {
            var a=samples.Select(s=>s.observer.events.TryGetValue(t.key,out var e)?e.time:s.first.TryGetValue(t.key,out var v)?v:double.NaN).Where(x=>!double.IsNaN(x)).ToArray();
            double p=Median(a); string verdict=a.Length==0?(t.key=="first_proc:awaken"?"미측정":"미도달"):(p>=t.lo&&p<=t.hi?"안":"밖");
            Console.WriteLine($"| {t.name} | {t.nominal} | {F(t.lo)}~{F(t.hi)} | {Num(p)} | {a.Length}/{samples.Count} | {verdict} |");
        }
        Console.WriteLine("\n## 5분 D/E (24칸)\nD: 구간 종료 직전 장비, 비치명·비각성·무상태 일반 표적 대표 타격의 기대값. 주포 형태별 분리, 다른 형태 표본은 섞지 않는다. 전격=단독 표적 첫 방전, 레이저=일반 충전 일격, 분열=중심 폭발, 서리=첫 타. 다타격 총피해는 표적 수·체류에 의존하여 미측정. 치명·각성·관문·일시 상태 보너스 제외.\nE=(Earned+cut+direct_drop+trait_drop)/300: 대출 원천공제 전 회수총수입. 청구서 태그(toBill)는 현금이 아니므로 제외. 대출·도착 지급·복권 제외. 회수잔액=(Earned+direct_drop+trait_drop)/300, 순현금=구간말 cash−구간초 cash/300(정비 구매·납부 포함). 경계 틱 수입은 경과초 비례 분할. 종료된 표본의 불완전 칸은 제외하고 수를 표시한다.\n첫 칸 D 배율은 초기 장비, E 배율은 첫 출동 총수입/(전투+22초) 기준이다. 초기 장비 고정 5분 E는 공개 상태만으로 식별할 수 없으므로 첫 출동을 대용 기준으로 명시한다.");
        Console.WriteLine("| 분 | 형태 | n | D P50 | D 직전비 | E P50 | E 직전비 | 회수잔액/초 | 순현금/초 |\n|---|---:|---:|---:|---:|---:|---:|---:|---:|");
        for(int i=0;i<24;i++)
        {
            var valid=samples.Where(s=>s.observer.bins[i].complete).ToArray();
            var forms=valid.Select(s=>s.observer.bins[i].form).Distinct().OrderBy(x=>x).ToArray();
            if(forms.Length==0) { Console.WriteLine($"| {i*5}~{i*5+5} | — | 0/{samples.Count} | — | — | — | — | — | — |");continue; }
            foreach(int form in forms)
            {
                var group=valid.Where(s=>s.observer.bins[i].form==form).ToArray();
                double d=Median(group.Select(s=>s.observer.bins[i].d)),e=Median(group.Select(s=>s.observer.bins[i].gross/300));
                double pd=Median(group.Select(s=>i==0?s.observer.initialD:s.observer.bins[i-1].d));
                double pe=Median(group.Select(s=>i==0?s.observer.firstRunE:s.observer.bins[i-1].gross/300));
                Console.WriteLine($"| {i*5}~{i*5+5} | {form} | {group.Length}/{samples.Count} | {Num(d)} | {Num(Ratio(d,pd))} | {Num(e)} | {Num(Ratio(e,pe))} | {Num(Median(group.Select(s=>s.observer.bins[i].kept/300)))} | {Num(Median(group.Select(s=>s.observer.bins[i].cash/300)))} |");
            }
        }
        Console.WriteLine($"\n0~20분 누적 (같은 표본의 비율 P50): D={Num(Median(samples.Where(s=>s.observer.bins[3].complete).Select(s=>Ratio(s.observer.bins[3].d,s.observer.initialD))))}배; E={Num(Median(samples.Where(s=>s.observer.bins[3].complete).Select(s=>Ratio(s.observer.bins[3].gross/300,s.observer.firstRunE))))}배 (첫 출동 기준); E 15~20/0~5={Num(Median(samples.Where(s=>s.observer.bins[3].complete).Select(s=>Ratio(s.observer.bins[3].gross,s.observer.bins[0].gross))))}배.");
        Console.WriteLine("\n## 원시 사건\nunlock=재화 제외 접근 가능(정비 시작·구매 후 관측), buy=첫 구매, first_proc=실제 피해, first_success=명시 성공, repeat_success=두 번째 성공. trigger/appearance는 실제 효과·성공과 별도다. 전탄/각성 전용 피해와 드론 처치 귀속은 공개 카운터 부족으로 미측정. 블랙홀은 packed와 Release.v로 흡수/회수를 확인한다. 관문 rank는 이벤트 배출 후 현재 rank이므로 id도 함께 사용한다.\n| seed | id | 단계 | rank | run | 분 | 근거 |\n|---:|---|---|---:|---:|---:|---|");
        foreach(var s in samples) foreach(var e in s.observer.events.Values.OrderBy(e=>e.time).ThenBy(e=>e.id))
            Console.WriteLine($"| {s.seed} | {e.id} | {e.phase} | {e.rank} | {e.run} | {F(e.time)} | {e.evidence} |");
    }
}
