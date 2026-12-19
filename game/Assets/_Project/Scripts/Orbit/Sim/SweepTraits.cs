using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    /// <summary>
    /// 🪐 행성마다 한 가지 (09-26 사장님 「전부 해봐」 · 시안 https://claude.ai/artifact/C3vxMVRQugPERTdYJdriBe)
    /// 그 행성에서만 나오는 것 하나 + 작은 규칙 하나. 쓰레기의 <c>sig</c> 가 특성 번호, <c>grp</c> 가 무리 번호.
    /// 1 지구 위성 줄 · 2 달 월면 금고 · 3 화성 폭풍 속 탐사차 · 4 소행성대 광맥 소행성 · 5 목성 대적점
    /// 6 토성 고리 얼음 덩이 · 7 천왕성 결정 공명 · 8~12 해왕성부터 보스가 사용하는 고유 공격
    /// </summary>
    public sealed partial class SweepSim
    {
        public static readonly string[] TraitName = { "", Loc.T("위성 줄"), Loc.T("월면 금고"), Loc.T("폭풍 속 탐사차"), Loc.T("광맥 소행성"), Loc.T("대적점"), Loc.T("고리 얼음 덩이"), Loc.T("연쇄 결정"), Loc.T("낙뢰"), Loc.T("충돌 혜성"), Loc.T("얼음 운석"), Loc.T("태양 폭발"), Loc.T("공간 균열") };
        public static readonly string[] TraitDesc =
        {
            "",
            Loc.T("줄지어 도는 위성 — 하나를 부수면 줄 전체가 차례로 폭발"),
            Loc.T("느린 큰 금고 — 값 ×3, 부서지면 둘레 조각까지 파괴"),
            Loc.T("폭풍 동안만 나타나는 탐사차 — 값 ×5, 폭풍이 끝나면 묻힘"),
            Loc.T("광맥을 때리면 광석을 자동 수거. 부수면 남은 광석도 모두 획득"),
            Loc.T("소용돌이에 모인 잔해를 부수면 고철 값 ×2"),
            Loc.T("고리 얼음 덩이 — 부수면 둘레 빙결 (한 번에 깨짐)"),
            Loc.T("연결된 결정 하나를 부수면 가까운 결정부터 차례로 파괴"),
            Loc.En?"Shoot all three conductors in order to stop the lightning.":"빛나는 잔해 세 개를 번호 순서대로 쏘면 낙뢰를 막습니다.",
            Loc.T("혜성 머리를 따라가며 계속 쏘면 혜성이 부서집니다."),
            Loc.T("운석을 세 번 쏘면 깨집니다. 미리 맞힌 만큼 파편이 줄어듭니다."),
            Loc.T("밝아진 불꽃을 차례로 쏘면 태양 폭발을 막습니다."),
            Loc.T("한쪽이 다시 열리기 전에 반대쪽 결정을 쏘세요."),
        };
        public static int TraitOf(int orbit) { switch (orbit) { case 0: return 0; case 1: return 2; case 2: return 3; case 5: return 4; case 3: return 5; case 4: return 6; case 6: return 7; case 7: case 8: case 9: case 10: case 11: return orbit + 1; default: return 0; } }
        public static string TraitLabel(int trait)
        {
            if (Loc.En)
            {
                switch ((HazardKind)trait)
                {
                    case HazardKind.Lightning: return "Lightning";
                    case HazardKind.Comet: return "Incoming comet";
                    case HazardKind.Ice: return "Ice meteor";
                    case HazardKind.Solar: return "Solar flare";
                    case HazardKind.Rift: return "Space rift";
                }
            }
            return TraitName[trait];
        }
        // Salvage events belong to the approach. A gate flight has its own attack clock.
        public int Trait => R == null || R.clean || R.launchGate!=null ? 0 : TraitOf(S.orbit);

        // 🔴 목성 대적점 — 화면이 읽는다
        public const double SpotR = 100;
        public double SpotRadius => SpotR * RadK;
        double SpotRr => (Orbits[S.orbit].bi + Bo) / 2;
        public bool SpotOn => R != null && !R.over && Trait == 5;
        public double SpotX => EX + Math.Cos(R.spotA) * SpotRr;
        public double SpotY => EY + Math.Sin(R.spotA) * SpotRr * Tilt;
        public bool InSpot(Junk d)
        {
            if (!SpotOn || d.sig == GateSig || d.BossConstruct || BossOwnsMotion(d)) return false;
            double dx = d.x - SpotX, dy = (d.y - SpotY) / Tilt;
            return dx * dx + dy * dy < SpotRadius * SpotRadius;
        }
        // Keep collected debris in a loose pocket. Nothing vanishes without being harvested.
        bool SpotMove(Junk d, double dt)
        {
            bool wasHeld = d.spotHeld;
            d.spotHeld = false;
            if (!SpotOn || d.free || d.frz > 0 || Types[d.k].big || d.sig != 0 || d.att != Att.None || BossOwnsMotion(d) || d.BossConstruct || R.spotCount >= 14 || !InSpot(d)) return false;
            d.spotHeld = true; R.spotCount++;
            if (wasHeld)
            {
                double previous = R.spotA - .12*.9*Orbits[S.orbit].spin*dt;
                d.x += SpotX - (EX+Math.Cos(previous)*SpotRr);
                d.y += SpotY - (EY+Math.Sin(previous)*SpotRr*Tilt);
            }
            double angle = d.id * 2.399963 + R.t * .65;
            double radius = (10 + d.id % 4 * 6) * RadK;
            double tx = SpotX + Math.Cos(angle) * radius, ty = SpotY + Math.Sin(angle) * radius * Tilt;
            double ease = 1 - Math.Exp(-1.8 * dt);
            d.x += (tx - d.x) * ease; d.y += (ty - d.y) * ease;
            double x = d.x - EX, y = (d.y - EY) / Tilt;
            d.a = Math.Atan2(y, x); d.rr = Math.Sqrt(x*x + y*y);
            return true;
        }
        static int SpcIx(string art) { for (int i = 0; i < Spc.Length; i++) if (Spc[i].art == art) return i; return -1; }

        // Approach-only hazards point at actual debris. Selection must not advance the combat RNG.
        public int WeatherZone => EconomyRank(R.launchOrbit);
        static readonly string[] WeatherKo = { "위성 과열", "월면 방전", "모래 돌풍", "광맥 균열", "소용돌이", "고리 공명",
            "냉각 누출", "번개 전도", "유성 접근", "빙핵 균열", "태양풍", "공간 균열" };
        static readonly string[] WeatherEn = { "Hot satellite", "Arc discharge", "Dust gust", "Ore fracture", "Vortex", "Ring resonance",
            "Coolant leak", "Arc link", "Meteor", "Ice fracture", "Solar wind", "Rift" };
        public string WeatherName => (Loc.En ? WeatherEn : WeatherKo)[WeatherZone];

        Junk SelectUnstable(Junk first,int zone)
        {
            Junk best=null;
            double high=double.MinValue;
            foreach(var d in R.junk)
            {
                if(d==first || d.dead || d.free || d.charged || d.fade<.65 || d.k>Sat || d.att!=Att.None || d.sig!=0 || d.BossConstruct)continue;
                double dx=d.x-(first?.x ?? EX),dy=d.y-(first?.y ?? EY),dist=dx*dx+dy*dy;
                if(first!=null && dist<90*90)continue;
                double score=first==null ? (d.id*31+R.weatherCount*43+S.runs*11)%97 : -Math.Abs(dist-200*200)*.01;
                if(d.k==Chip)score+=115;
                if(d.y<EY)score+=40;
                if(zone==4 && InSpot(d))score+=60;
                if(score>high){high=score;best=d;}
            }
            return best;
        }

        void UpdateDisturbance()
        {
            var r=R;
            if(r.clean || r.launchGate!=null || r.over || r.fuel<=0 || BonusOrbit)return;
            if(!r.WarningActive && (r.t<r.disturbanceAt || r.weatherCount>=2 || r.fuel<5))return;
            int z=WeatherZone;
            if(!r.WarningActive)
            {
                r.disturbanceAt=r.t+2;
                r.unstable=SelectUnstable(null,z);
                if(r.unstable==null)return;
                r.eitherTarget=z==1 || z==3 || z==7 || z==11;
                bool pair=r.eitherTarget || z==5 || z==9;
                r.linkedThreat=pair?SelectUnstable(r.unstable,z):null;
                r.weatherCount++;
                r.warningLength=z<2?6:z==8?3.8:pair && !r.eitherTarget?6.5:5;
                r.deadline=r.t+r.warningLength;
                Emit(SwEv.Weather,r.unstable.x,r.unstable.y,0,0);
                return;
            }
            bool a=r.unstable.dead,b=r.linkedThreat==null || r.linkedThreat.dead;
            bool stopped=r.eitherTarget && r.linkedThreat!=null ? a || b : a && b;
            if(!stopped && r.t<r.deadline)return;
            var contact=r.ThreatTarget??r.unstable;
            r.weatherStopped=stopped;
            r.weatherEnd=r.t;
            // No fatal chip damage at the end of a sortie, no boss-hit achievements.
            r.weatherFuel=stopped?Math.Min(.5,Math.Max(0,r.max-r.fuel)):
                -Math.Min(Math.Max(0,r.fuel-1),(.42+.055*z)*Factor(KeepsakeEffect.Impact));
            r.fuel+=r.weatherFuel;
            if(!stopped)r.lostToHazards-=r.weatherFuel;
            Emit(SwEv.Weather,contact.x,contact.y,r.weatherFuel,stopped?1:2);
            r.unstable=r.linkedThreat=null;
            r.disturbanceAt=r.t+20;
        }

        void TraitStart()
        {
            var r = R; r.sigT = 5; r.spotA = Rnd(0, Math.PI * 2);   // 09-26 판이 짧아져 앞당김
        }

        void TraitTick(double dt,bool aiming)
        {
            var r = R; int tr = Trait; if (tr == 0) return;
            if (tr >= (int)HazardKind.Lightning) return;
            // 차례로 터지기 (위성 줄 · 결정 공명)
            for (int i = r.sigKills.Count - 1; i >= 0; i--)
            {
                var sk = r.sigKills[i]; sk.t -= dt; if (sk.t > 0) continue;
                r.sigKills.RemoveAt(i);
                if (sk.j.dead) continue;
                Emit(SwEv.TraitFx, sk.j.x, sk.j.y, sk.step, 72);   // v 1 — 포구로 옮기지 않는다
                { int sv = dmgCat; dmgCat = TraitCat; Kill(sk.j, 2, 1); dmgCat = sv; }
            }
            // 나타나기
            r.sigT -= dt;
            if (r.sigT <= 0 && tr != 3 && tr != 5) { r.sigT = Rnd(9, 12); SpawnTrait(tr); }
            switch (tr)
            {
                case 3:   // 화성 — 폭풍 동안만
                    if (StormOn && !r.roverUp) { r.roverUp = true; SpawnTrait(3); }
                    if (!StormOn && r.roverUp)
                    {
                        r.roverUp = false;
                        foreach (var d in r.junk) if (!d.dead && d.sig == 3) { P53Removed(d); d.dead = true; Emit(SwEv.Pop, d.x, d.y, 0, 3, Loc.T("탐사차가 모래에 묻힘")); }
                    }
                    break;
                case 5:   // 목성 — 대적점이 궤도를 따라 돌고, 안의 잔해를 끌어들인다
                {
                    r.spotA += 0.12 * 0.9 * Orbits[S.orbit].spin * dt;
                    break;
                }
            }
        }

        void SpawnTrait(int tr)
        {
            var r = R;
            if ((tr == 4 || tr == 7) && r.junk.Exists(d => !d.dead && d.sig == tr)) return;
            var o = Orbits[S.orbit]; double mid = (o.bi + Bo) / 2, a0 = Rnd(0, Math.PI * 2);
            switch (tr)
            {
                case 1: { int g = ++r.grpId; int sp = SpcIx("junk_sat_comm"); for (int i = 0; i < 6; i++) { var d = Spawn(Sat, a0 + i * 0.07, mid, Att.None, false, 1); d.sig = 1; d.grp = g; if (sp >= 0) d.sp = sp; } break; }
                case 2: { var d = Spawn(Vault, a0, mid, Att.None, false, 0.5); d.sig = 2; d.hp = d.max = d.max * 3; d.sp = SpcIx("junk_sig_moonvault"); break; }
                case 3: { var d = Spawn(Sat, a0, mid, Att.None, false, 1.5); d.sig = 3; d.sp = SpcIx("junk_sig_rover"); break; }
                case 4: { var d = Spawn(Big, a0, mid, Att.None, false, 0.6); d.sig = 4; d.hp = d.max = 12; d.rot = 0; d.vr = .08; d.sp = SpcIx("junk_sig_ore"); break; }
                case 6: { int sp = SpcIx("junk_sig_ice"); for (int i = 0; i < 2; i++) { var d = Spawn(Rocket, a0 + i * Math.PI, mid, Att.None, false, 1); d.sig = 6; d.sp = sp; } break; }
                case 7:
                {
                    int group = ++r.grpId, sp = SpcIx("junk_crystal"); Junk previous = null;
                    double gap = 30 * RadK / Math.Max(1, mid);
                    for (int i = 0; i < 6; i++)
                    {
                        double angle = (a0 + (i-2.5)*gap + Math.PI*2) % (Math.PI*2);
                        var d = Spawn(Chip, angle, mid, Att.None, false, .7);
                        d.sig = 7; d.grp = group; d.hp = d.max = 2; d.ws = .7; d.vr = .12;
                        if (sp >= 0) d.sp = sp;
                        d.link1 = previous; if (previous != null) previous.link2 = d; previous = d;
                    }
                    break;
                }
            }
            Emit(SwEv.Pop, EX, EY, 0, 3, "★ " + TraitName[tr]);                        // 알림줄
        }

        // 값 배율 — 부술 때 (Kill 이 부른다)
        double TraitMult(Junk d)
        {
            double m = d.sig == 2 ? 3 : d.sig == 3 ? 5 : 1;
            if (InSpot(d)) m *= 2;
            return m;
        }

        // 부순 뒤 (Kill 이 부른다)
        void TraitOnKill(Junk d, int source)
        {
            var r = R;
            if (InSpot(d) && r.t >= r.spotRewardAt) { r.spotRewardAt = r.t + .4; Emit(SwEv.TraitFx, d.x, d.y, 0, 5); }
            switch (d.sig)
            {
                case 1:
                case 7:
                    QueueTraitChain(d);
                    break;
                case 4:
                    ExtractOre(d, source, true);
                    break;
                case 2:   // 월면 금고 — 금화가 튀며 둘레 조각까지
                    r.pend.Add(new Blast { wid = 11, x = d.x, y = d.y, t = 0.05, R = 80, w = true });
                    Emit(SwEv.TraitFx, d.x, d.y, 80, 2);
                    break;
                case 6:   // 고리 얼음 덩이 — 둘레를 얼린다 · 언 것은 한 방에
                    foreach (var q in r.junk)
                    {
                        if (q.dead || q == d) continue;
                        double dx = q.x - d.x, dy = q.y - d.y; if (dx * dx + dy * dy > 95 * 95) continue;
                        q.frz = Math.Max(q.frz, 3); if (!Types[q.k].big) q.hp = Math.Min(q.hp, 1);
                    }
                    Emit(SwEv.TraitFx, d.x, d.y, 95, 6);
                    break;
            }
        }

        void QueueTraitChain(Junk first)
        {
            if (first.sigQueued) return;
            first.sigQueued = true;
            var left = new List<Junk>();
            foreach (var q in R.junk) if (!q.dead && !q.sigQueued && q.sig == first.sig && q.grp == first.grp) left.Add(q);
            var from = first; int hop = 0;
            Emit(SwEv.TraitFx, first.x, first.y, 0, 72);
            while (left.Count > 0)
            {
                left.Sort((a,b) => ((a.x-from.x)*(a.x-from.x)+(a.y-from.y)*(a.y-from.y)).CompareTo((b.x-from.x)*(b.x-from.x)+(b.y-from.y)*(b.y-from.y)));
                var next = left[0]; left.RemoveAt(0); next.sigQueued = true; hop++;
                R.sigKills.Add(new SigKill { j=next, from=from, t=.14*hop, step=hop });
                from = next;
            }
        }

        // Six finite deposits: powerful shots and instant collection never lose the remaining ore.
        void ExtractOre(Junk d, int source, bool finish)
        {
            int earned = finish ? 6 : Math.Min(6, (int)Math.Ceiling(6.0 * (d.max-Math.Max(0,d.hp)) / Math.Max(1,d.max)));
            int count = earned-d.orePaid; if (count <= 0) return;
            d.orePaid = earned;
            double before = S.cash;
            Pay(d, source, Types[Big].val * ValMult * .12 * count, d.x, d.y, false);
            Emit(SwEv.TraitFx, d.x, d.y, S.cash-before, 4, count.ToString());
        }

        void TraitOnHit(Junk d, int source)
        {
            if (d.sig == 4 && !d.dead) ExtractOre(d, source, false);
        }
    }

    public class SigKill { public Junk j, from; public double t; public int step; }
}
