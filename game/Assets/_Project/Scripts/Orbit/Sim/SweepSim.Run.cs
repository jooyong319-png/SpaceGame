using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 🚀 출동 — 판 시작 · 잔해 뿌리기 · 한 걸음 · 이벤트 · 움직임 (09-28 나눔)
    public sealed partial class SweepSim
    {
        // ───────────────────────── 출동
        // Unlocking an orbit replaces R with a cockpit preview before the HUD consumes RunEnd.
        public SweepRun CompletedRun { get; private set; }

        public void StartRun()
        {
            if (!R.over || RecapReady || S.main < 0) return;
            bool clean = M.cleanReady;
            S.orbit = LaunchOrbit;
            S.runs++; S.rerolled = false;
            CompletedRun = null;
            var r = new SweepRun { clean = clean, launchCash = S.cash, launchOrbit = S.orbit };
            r.max = r.fuel = FuelMax + (clean ? 0 : S.nFuel);
            r.consDmg = S.nDmg; r.consVal = S.nVal; S.nFuel = S.nDmg = S.nVal = 0;   // 🧃 가게 소모품 — 이번 판
            r.maxShots = clean ? 6 : Bombs; r.shots = 0;   // 블랙홀은 스킬 — 한 칸 들고 나가서 시간 따라 찬다
            int nfuel = clean ? 0 : Lv("c_find"); // 임시값
            for (int i = 0; i < nfuel; i++) r.pods.Add(new Pod { kind = 0, t = 5 + i * 5 });
            R = r; Boss = new BossPatternState(); bossHeld = false; SetBossCameraView(0,0,0); SetRackView(0,0,0); ResetBranchCombat(); TraitStart();
            r.novaCd=FirstNovaDelay;
            if(VolleyOn)r.volley=Lv("salvo_opening")>0?.5:.2;
            var o = Orbits[S.orbit];
            var forms = o.forms;
            int nf = Math.Min(forms.Length, 2 + (Rnd() < 0.5 ? 1 : 0));
            if (!clean && FormationsOn) for (int i = 0; i < nf; i++) Formation(forms[i], i * 2.1 + Rnd(0, 1.5));   // 11-07 사장님 B안 — 무리 없이 흩어지게 · 첫 판 커서 가까이 무리 둘도 뺐다
            if (clean)
            {
                for (int i=0;i<100;i++) HomeSpawn(true);
            }
            else
            {
                int target = JunkTarget;
                for (int i = Alive(); i < target; i++) Spawn(-1, -1, -1, null, false);
                PlanetMechanics();
            }
            foreach (var d in r.junk) d.fade = 1;
            for (int i = 0; i < DroneCount; i++) r.drones.Add(new Drone { a = i * Math.PI * 2 / Math.Max(1, DroneCount), cd = Rnd() });
            if (!clean) SpawnGate();
            if (Lv("q_rock") > 0 && !clean && Rnd() < 0.35) r.rockT = Rnd(5, 12);
            // 사건 — 10~14초, 22~26초 (연료 40 넘을 때만)
            var ev = o.events;
            if (!clean && S.runs >= 2)                                     // 판 중 사건 — 첫 청구서를 갚은 뒤부터 (09-26 조작부터 익히게)
            {
                r.ev1 = ev[rng.Next(ev.Length)]; r.ev1T = Rnd(6, 9);
                if (r.max >= 24) { r.ev2 = ev[rng.Next(ev.Length)]; r.ev2T = Rnd(13, 16); }
            }
            // 블랙박스 — 청구서 2 뒤 · 판마다 25%
            if ((S.runs >= 2 || clean) && M.scoops < 6 && (clean || Rnd() < 0.25 + 0.1 * Lv("e_tip")))
            {
                // Boss hulls share the Big debris type, but cannot carry attachments.
                var hosts = r.junk.FindAll(d => d.sig != GateSig && IsHost(d.k) && d.att == Att.None);
                if (hosts.Count > 0) hosts[rng.Next(hosts.Count)].att = Att.BBox;
            }
            if (S.runs == 6) AddNews("run6");
            P53Start();
        }

        /// <summary>조종석 창밖의 잔해와 드론을 미리 배치한다.</summary>
        public void Preview()
        {
            // Also normalizes old saves that were parked on an earlier orbit before a boss.
            S.orbit = LaunchOrbit;
            R = new SweepRun { over = true };
            int n = JunkTarget;
            for (int i = 0; i < n; i++) Spawn(-1, -1, -1, null, false).fade = 1;
            for (int i = 0; i < DroneCount; i++) R.drones.Add(new Drone { a = i * Math.PI * 2 / Math.Max(1, DroneCount) });
        }

        /// <summary>출동 사이에는 궤도와 드론만 움직인다.</summary>
        public void IdleTick(double dt)
        {
            var o = Orbits[S.orbit];
            foreach (var d in R.junk)
            {
                if (d.dead) continue;
                d.hit = 0; d.fade = 1; d.rot += d.vr * dt;
                if (d.free) Recapture(d, o.bi, Bo);
                d.a += 0.12 * d.ws * dt * o.spin; Place(d);                  // 행성마다 도는 빠르기 (창밖도)
            }
            double mid = (o.bi + Bo) / 2;
            foreach (var dr in R.drones) { dr.a += dt * 0.45; dr.x = EX + Math.Cos(dr.a) * mid; dr.y = EY + Math.Sin(dr.a) * mid * Tilt; }
        }

        int Alive() { int n = 0; foreach (var d in R.junk) if (!d.dead&&!d.BossConstruct) n++; return n; }

        // 🛰 쓰레기 종 — 행동은 종류(k)가 정하고, 모습 · 등급은 종이 정한다 (09-24 사장님 「쓰레기를 더 다양하게 · 하위는 없어지게」)
        // 등급 = 행성 순위(지구 0 … 카이퍼 8 · 오르트 9 · 태양권 계면 10 · 성간 11). 지금 순위 ±1 이 주로 나오고, 두 단계 아래는 드물게, 그보다 아래는 안 나온다
        public struct Species { public string name, art; public int kind, tier; }
        public static readonly Species[] Spc =
        {
            new Species { name = Loc.T("고철 조각"),       art = "junk_chip_a",     kind = Chip,   tier = 0 },
            new Species { name = Loc.T("휜 판"),           art = "junk_chip_b",     kind = Chip,   tier = 1 },
            new Species { name = Loc.T("태양판 조각"),     art = "junk_chip_c",     kind = Chip,   tier = 1 },
            new Species { name = Loc.T("광석 덩어리"),     art = "junk_ore",        kind = Chip,   tier = 3 },
            new Species { name = Loc.T("고리 얼음"),       art = "junk_ringice",    kind = Chip,   tier = 5 },
            new Species { name = Loc.T("결정체"),          art = "junk_crystal",    kind = Chip,   tier = 6 },
            new Species { name = Loc.T("혜성 조각"),       art = "junk_comet",      kind = Chip,   tier = 8 },
            new Species { name = Loc.T("죽은 위성"),       art = "junk_sat",        kind = Sat,    tier = 1 },
            new Species { name = Loc.T("채굴 드론 잔해"),  art = "junk_minedrone",  kind = Sat,    tier = 3 },
            new Species { name = Loc.T("관광선 잔해"),     art = "junk_tourwreck",  kind = Sat,    tier = 5 },
            new Species { name = Loc.T("폭풍 탐사선"),     art = "junk_stormprobe", kind = Sat,    tier = 7 },
            new Species { name = Loc.T("고대 탐사선"),     art = "junk_ancient",    kind = Sat,    tier = 8 },
            new Species { name = Loc.T("로켓 잔해"),       art = "junk_rocket",     kind = Rocket, tier = 2 },
            new Species { name = Loc.T("가스 채굴선 잔해"), art = "junk_gashulk",   kind = Rocket, tier = 4 },
            // 🛰 09-26 사장님 「쓰레기 추가 · 행성별로」 — 한 가지 그림뿐이던 금고 · 큰 잔해와, 비어 있던 로켓 · 위성 · 조각 칸 (픽셀랩)
            new Species { name = Loc.T("구형 발사체 1단"),  art = "junk_rocket_old",   kind = Rocket, tier = 0 },
            new Species { name = Loc.T("고리 수송선"),      art = "junk_rocket_ring",  kind = Rocket, tier = 5 },
            new Species { name = Loc.T("얼음 운반 로켓"),   art = "junk_rocket_ice",   kind = Rocket, tier = 7 },
            new Species { name = Loc.T("성간 탐사 로켓"),   art = "junk_rocket_probe", kind = Rocket, tier = 8 },
            new Species { name = Loc.T("통신 위성"),        art = "junk_sat_comm",     kind = Sat,    tier = 0 },
            new Species { name = Loc.T("달 착륙선 잔해"),   art = "junk_sat_lander",   kind = Sat,    tier = 1 },
            new Species { name = Loc.T("가스 결정"),        art = "junk_chip_gas",     kind = Chip,   tier = 4 },
            new Species { name = Loc.T("은행 위성"),        art = "junk_vault_bank",   kind = Vault,  tier = 0 },
            new Species { name = Loc.T("금고 위성"),        art = "junk_vault",        kind = Vault,  tier = 2 },
            new Species { name = Loc.T("금괴 캡슐"),        art = "junk_vault_gold",   kind = Vault,  tier = 4 },
            new Species { name = Loc.T("고대 금고"),        art = "junk_vault_ancient", kind = Vault, tier = 7 },
            new Species { name = Loc.T("정거장 모듈"),      art = "junk_big_station",  kind = Big,    tier = 0 },
            new Species { name = Loc.T("채굴 플랫폼"),      art = "junk_big_mine",     kind = Big,    tier = 2 },
            new Species { name = Loc.T("원반 정거장"),      art = "junk_big",          kind = Big,    tier = 3 },
            new Species { name = Loc.T("가스 수확기"),      art = "junk_big_gas",      kind = Big,    tier = 4 },
            new Species { name = Loc.T("고리 정거장"),      art = "junk_big_ring",     kind = Big,    tier = 5 },
            new Species { name = Loc.T("얼음 화물선"),      art = "junk_big_ice",      kind = Big,    tier = 7 },
            new Species { name = Loc.T("외계 유물"),        art = "junk_big_relic",    kind = Big,    tier = 8 },
            new Species { name = Loc.T("폭풍 속 탐사차"),   art = "junk_sig_rover",    kind = Sat,    tier = 99 },   // 🪐 행성 특성 전용 (99 = 무작위로 안 나옴)
            new Species { name = Loc.T("월면 금고"),        art = "junk_sig_moonvault", kind = Vault, tier = 99 },
            new Species { name = Loc.T("광맥 소행성"),      art = "junk_sig_ore",      kind = Big,    tier = 99 },
            new Species { name = Loc.T("고리 얼음 덩이"),   art = "junk_sig_ice",      kind = Rocket, tier = 99 },
            // 🪐 09-27 사장님 「어느 순간부터 쓰레기 종류가 고정」 — 등급이 카이퍼(8)까지뿐이라 새 행성 셋에선 카이퍼 잔해만 나왔다 (픽셀랩)
            new Species { name = Loc.T("혜성 얼음 조각"),   art = "junk_oort_chip",    kind = Chip,   tier = 9 },
            new Species { name = Loc.T("얼어붙은 관측 위성"), art = "junk_oort_sat",   kind = Sat,    tier = 9 },
            new Species { name = Loc.T("혜성 포획 로켓"),   art = "junk_oort_rocket",  kind = Rocket, tier = 9 },
            new Species { name = Loc.T("얼음 속 금고"),     art = "junk_oort_vault",   kind = Vault,  tier = 9 },
            new Species { name = Loc.T("혜성 채굴선"),      art = "junk_oort_big",     kind = Big,    tier = 9 },
            new Species { name = Loc.T("플라스마 결정"),    art = "junk_helio_chip",   kind = Chip,   tier = 10 },
            new Species { name = Loc.T("태양풍 측정기"),    art = "junk_helio_sat",    kind = Sat,    tier = 10 },
            new Species { name = Loc.T("빛돛 로켓"),        art = "junk_helio_rocket", kind = Rocket, tier = 10 },
            new Species { name = Loc.T("자기장 금고"),      art = "junk_helio_vault",  kind = Vault,  tier = 10 },
            new Species { name = Loc.T("태양 돛 잔해"),     art = "junk_helio_big",    kind = Big,    tier = 10 },
            new Species { name = Loc.T("암흑 물질 조각"),   art = "junk_inter_chip",   kind = Chip,   tier = 11 },
            new Species { name = Loc.T("성간 신호탑"),      art = "junk_inter_sat",    kind = Sat,    tier = 11 },
            new Species { name = Loc.T("세대선 엔진"),      art = "junk_inter_rocket", kind = Rocket, tier = 11 },
            new Species { name = Loc.T("외계 보물 상자"),   art = "junk_inter_vault",  kind = Vault,  tier = 11 },
            new Species { name = Loc.T("외계 모선 파편"),   art = "junk_inter_big",    kind = Big,    tier = 11 },
        };
        public int Rank => EconomyRank(S.orbit);      // 가까운 → 먼 순위
        readonly double[] speciesWeights = new double[Spc.Length];
        int PickSpecies(int k)
        {
            int rk = R != null && R.clean ? OrbitOrder.Length - 1 : Rank, best = -1; double sum = 0; var w = speciesWeights;
            for (int i = 0; i < Spc.Length; i++)
            {
                if (Spc[i].kind != k) { w[i] = 0; continue; }
                int dt = Spc[i].tier - rk;
                w[i] = dt == 0 ? 2 : Math.Abs(dt) == 1 ? 1 : dt == -2 ? 0.25 : 0; sum += w[i];
                if (Spc[i].tier <= rk + 1 && (best < 0 || Spc[i].tier > Spc[best].tier)) best = i;
            }
            if (sum <= 0) return best;                                             // 창 안에 없으면 가장 높은 것
            double v = Rnd() * sum;
            for (int i = 0; i < w.Length; i++) { v -= w[i]; if (w[i] > 0 && v <= 0) return i; }
            return best;
        }

        int PickType()
        {
            var o = Orbits[S.orbit];
            double[] w = (double[])o.mix.Clone();
            w[Vault] *= (1 + 0.5 * EffectLevel("e_vault")) * (1 + Part("vault"));
            w[Fuel] = 0;                                                  // 🔴 연료는 궤도에 안 떠 있다 — 지구에서 보급한다
            if (!R.clean && S.runs < 2) w[Vault] = 0;                     // 금고는 청구서 1 뒤
            if (!R.clean && S.runs < 3 && S.orbit == 0) w[Tank] = 0;      // 폭발 탱크는 폭탄이 온 뒤
            w[Tank] *= 0.5;                                               // 💥 09-27 밤 「너무 셈」 — 폭발 탱크 절반
            if (!BigsOn && !R.clean) w[Big] = 0;
            double sum = 0; foreach (var x in w) sum += x;
            double v = Rnd() * sum;
            for (int i = 0; i < w.Length; i++) { v -= w[i]; if (v <= 0) return i; }
            return Chip;
        }

        Att PickAtt()
        {
            var list = new List<Att> { Att.Pouch, Att.Pouch };
            if (DronesOn) list.Add(Att.Beacon);                                 // 자석 부착물은 없앴다 (09-26) · 신호기는 드론이 있을 때만 (09-27 — 없으면 아무 일도 없었다)
            if (S.orbit >= 2 || R.clean) { list.Add(Att.Det); list.Add(Att.Ice); }   // 기폭 장치 둘 → 하나 (09-27 밤)
            if (S.orbit == 2) { list.Add(Att.Ice); list.Add(Att.Ice); }             // 화성 — 얼음 껍질
            if (Rank >= 4 || R.clean) { list.Add(Att.Armor); list.Add(Att.Armor); }          // 목성부터 (순위)
            if (S.orbit == 3) list.Add(Att.Armor);                                   // 목성 — 장갑판
            return list[rng.Next(list.Count)];
        }

        // Tune regular hulls independently of drone damage, bosses and pickups.
        static readonly double[] HullScaleByRank = { 1, 1, 1, 1, 1, 0.96, 0.86, 0.94, 1, 1, 0.9, 0.62 };
        public int BaseJunkHealth(int k)
        {
            if (k == Fuel || k == Tank) return Types[k].hp;
            double scale = HpMul;
            if (!M.endless && (k == Chip || k == Sat || k == Rocket))
                scale *= HullScaleByRank[Rank];
            return (int)Math.Round(Types[k].hp * scale);
        }

        Junk Spawn(int k, double a, double rr, Att? att, bool edge, double ws = -1)
        {
            var o = Orbits[S.orbit];
            if (k < 0) k = PickType();
            if (a < 0) a = Rnd(0, Math.PI * 2);
            if (rr < 0) { double u = Rnd(); if (o.gap > 0) u = u < 0.5 ? u * (1 - o.gap) : 0.5 * (1 - o.gap) + o.gap + (u - 0.5) * (1 - o.gap); rr = o.bi + u * (Bo - o.bi); }   // 토성 — 가운데 틈을 비운다                  // 띠 안 아무 곳에서 서서히 나타난다 (가장자리에서만 들어오면 바깥에 쏠린다)
            Att at = att ?? Att.None;
            if (att == null && Lv("q_gold") > 0 && IsHost(k) && Rnd() < 0.012) at = Att.Gold;
            if (att == null && at == Att.None && IsHost(k) && Rnd() < (R.clean ? 0.35 : o.att * (1 + 0.4 * EffectLevel("e_att")) * (1 + Part("att")))) at = PickAtt();
            int hp = BaseJunkHealth(k) + (at == Att.Ice ? 2 : 0);   // 청구서를 갚을수록 단단해진다
            var d = new Junk { id = ++R.idc, k = k, sp = PickSpecies(k), hp = hp, max = hp, att = at, a = a, rr = rr, ws = ws > 0 ? ws : Rnd(0.92, 1.08), rot = Rnd(0, 6), vr = Rnd(-1, 1) };
            Place(d);
            R.junk.Add(d); P53Added(d);
            return d;
        }

        static void Place(Junk d) { if (!d.free) { d.x = EX + Math.Cos(d.a) * d.rr; d.y = EY + Math.Sin(d.a) * d.rr * Tilt; } }

        Junk SpawnFree(int k, double x, double y, double vx, double vy, double capT, Att att = Att.None)
        {
            var d = Spawn(k, 0, 200, att, false);
            d.free = true; d.x = x; d.y = y; d.vx = vx; d.vy = vy; d.capT = capT; d.fade = 1;
            return d;
        }

        public static bool FormationsOn = false;                               // 🧹 11-07 사장님 「쓰레기가 뭉쳐 있다」 → B안: 무리(덩어리) 없이 전부 흩어져 나온다 · 되살리려면 true
        void Formation(int kind, double a0)
        {
            var o = Orbits[S.orbit]; double mid = (o.bi + Bo) / 2;
            switch (kind)
            {
                case 0: Spawn(Sat, a0, mid, null, false, 1); for (int i = 0; i < 13; i++) Spawn(Chip, a0 + Rnd(-0.11, 0.11), mid + Rnd(-22, 22), Att.None, false, 1); break;
                case 1: for (int i = 0; i < 8; i++) Spawn(Tank, a0 + i * 0.1, mid + 12, Att.None, false, 1); break;
                case 2:
                {
                    var ring = new Junk[6];
                    int group = ++R.grpId; for (int i = 0; i < 6; i++) { double an = i / 6.0 * Math.PI * 2; ring[i] = Spawn(Sat, a0 + Math.Cos(an) * 0.15, mid + Math.Sin(an) * 38, Att.Cable, false, 1); ring[i].grp = group; }
                    for (int i = 0; i < 6; i++) { ring[i].link1 = ring[(i + 1) % 6]; ring[i].link2 = ring[(i + 5) % 6]; }
                    break;
                }
                case 3:
                    // A single, persistent cache. Player chooses when to open it.
                    var cache = Spawn(Vault, Math.PI * 1.77, mid, Att.None, false, .68);
                    cache.cargoCache = true;
                    cache.rot = cache.vr = 0;
                    cache.hp = cache.max = Math.Max(2, (int)Math.Ceiling(cache.hp * .6));
                    break;
                case 4:
                    Spawn(BigsOn || R.clean ? Big : Rocket, a0, mid, Att.Ice, false, 1);
                    Spawn(BigsOn || R.clean ? Big : Rocket, a0 + 0.2, mid + 18, Att.Det, false, 1);
                    for (int i = 0; i < 10; i++) Spawn(Rnd() < 0.5 ? Sat : Rocket, a0 + Rnd(-0.2, 0.4), mid + Rnd(-40, 40), Rnd() < 0.3 ? Att.Armor : Rnd() < 0.3 ? Att.Det : Att.None, false, 1);
                    break;
            }
        }

        // ───────────────────────── 한 걸음
        public void Tick(double dt, double ax, double ay, bool aim, bool hold)
        {
            var r = R; if (r.over) return;
            MapCalc();                                                            // 🗺 판정 반지름(JR) · 범위 배율을 지금 맵에 맞춘다
            M.playSeconds += dt; r.t += dt;
            if (HomeClock()) return;
            if (AutoControlling) r.autoSeconds += dt;
            BeamCurtainTick(dt);
            if (FireHeld) r.heldT += dt;                                        // 🖱 손 기록 (09-29)
            if (GateReady) { var gj = GateJunk; if (gj != null) { r.gateT += dt; double gx = gj.x - ax, gy = gj.y - ay; if (gx * gx + gy * gy < 90 * 90) r.gateAimT += dt; } }
            // 손 안 댄 시간 (idleT — 게임이 손을 대면 0으로 · 예전 게으름 보너스가 썼다)
            r.idleT += dt;
            if (r.tapCombo > 0 && r.t - r.lastPress > 1) r.tapCombo = 0;          // ★ 연타 장인 — 1초 손을 떼면 식는다 (예전 게으름 보너스 자리)
            // ★ 떠돌이 소행성
            if (r.rockT > 0 && r.t >= r.rockT) { r.rockT = -1; var o = Orbits[S.orbit]; var rk = Spawn(Big, Rnd(0, 6.28), (o.bi + Bo) / 2, Att.Rock, false, 0.7); rk.hp = rk.max = (int)Math.Round(rk.max * 2.5); Emit(SwEv.Warn, 0, 0, 0, 1, Loc.T("떠돌이 소행성이 궤도에 끼어들었다!")); }
            if (aim) { double dx = ax - r.ax, dy = ay - r.ay; r.aimStill = dx * dx + dy * dy < 16 ? r.aimStill + dt : 0; if (dx * dx + dy * dy >= 16) { double len = Math.Sqrt(dx * dx + dy * dy); r.aimDirX = dx / len; r.aimDirY = dy / len; } if (Lv("z6_vertical") > 0 && Math.Abs(dy) > Math.Abs(dx) && Math.Abs(dy) / Math.Max(0.0001, dt) > 80) r.verticalUntil = r.t + 0.15; r.oldAx = r.ax; r.oldAy = r.ay; r.ax = ax; r.ay = ay; }   // 임시값
            if (Lv("z0_trail") > 0 && aim) AimTrail(dt);
            if (r.fuel > 0) r.fuel -= dt * FuelIdle * BaseBurnFactor;                       // ⛽ 가만히 있어도 조금씩 — 쏠 때 더 닳는다 (09-26 사장님 「공격에 연료를 닳게」)
            bool spinHeld = Lv("c_spin") > 0 && ((ManualFire ? FireHeld : MouseHeld) || r.presses > 0 && r.t - r.lastPress <= .25) && r.fuel > 0;
            r.spin = spinHeld ? Math.Min(SpinT, r.spin + dt) : Math.Max(0, r.spin - dt * (Lv("heat_hold")>0?.5:2));

            // 🌀 블랙홀 스킬 — 누르면 그 자리에 열려 3초 빨아들이고 저절로 터진다. 칸은 시간 따라 찬다
            r.holeCd = 0;                                               // 시간으로는 안 찬다 — Strike 에서 확률로
            if (r.holding && (r.holdT >= HoleDur || r.fuel <= 0)) Release();

            OpenCrackedCaches();
            if (!r.clean) Schedule(dt);
            TraitTick(dt,aim);                                                   // 🪐 행성 특성
            if (!r.clean) Supply(dt);
            Motion(dt);
            BossPatternTick(dt,aim); if (r.over) return;
            AdvanceEjecta(dt);
            if (r.holding) { if (Lv("z3_aim") > 0) { double k = 1 - Math.Exp(-dt); r.hx += (r.ax - r.hx) * k; r.hy += (r.ay - r.hy) * k; } Pull(dt); }   // 임시값
            if (!r.clean && !p53LastUsed && Lv("z11_last") > 0 && r.fuel >= 1 && r.fuel <= 5 && !r.holding) P53BeforeEnd();   // 임시값: 종료 연료를 전탄에 사용
            if (p53LastUsed || (!aim && r.fuel>0 && r.volleyT>0)) VolleyTick(dt);
            else if (aim && r.fuel > 0) Claw(dt);                                   // 보조 무기 칸은 없앴다 (09-24 확률 효과로)
            P5Tick(dt);
            Mines(dt);
            Drones(dt);
            NovaTick(dt);
            if (r.frostLances.Count > 0) TickFrostLances();
            if (r.orbs.Count > 0) OrbTick(dt);
            if (r.missiles.Count > 0) MissileTick(dt);                          // 🚀 미사일선

            // 💥 연쇄
            for (int i = 0; i < r.pend.Count; i++) r.pend[i].t -= dt;
            for (int i = r.pend.Count - 1; i >= 0; i--)
            {
                var p = r.pend[i];
                if (p.t > 0) continue;
                r.pend.RemoveAt(i);
                if (p.laserSweep) { SweepLaserPulse(p); continue; }
                if (p.beamEcho) { BeamEchoStrike(p.x, p.y, p.R, p.dk); continue; }
                if (p.dk > 0) { r.p5BlastActive = true; r.blastKills = 0; dmgCat = p.wid; sideAwakeDamage = p.awake; ShellBurst(p.x, p.y, p.R, p.dk, p.p5Charge ? 2 : 0, p.orbAfter, p.cluster, p.tesla); P5BlastEnd(); dmgCat = -1; sideAwakeDamage = false; continue; }        // 보조 분열탄 포탄 · 파편
                r.p5BlastActive = true; r.blastKills = 0; blastW = p.w; redBlast = p.red; redGen = p.gen; dmgCat = p.after ? HoleCat : p.wid; afterBlast = p.after; sideAwakeDamage = p.awake; DoBlastScaled(p.x, p.y, p.R * BlastK, true, p.powerScale); P5BlastEnd(); dmgCat = -1; afterBlast = false; sideAwakeDamage = false; blastW = false; redBlast = false; redGen = 0;
            }
            r.chainT -= dt;
            // A spear already in flight can still score. Settle the chain and the sortie together.
            bool ImpactsSettled() => r.pend.Count == 0 && !r.holding && r.gravity.count == 0 && r.frostLances.Count == 0;
            if (r.chainT <= 0 && ImpactsSettled()) { ChainPay(); r.chain = 0; r.tier = 0; }

            // 치우기 · 다시 채우기 (띠 안 아무 곳에서 스며든다)
            UpdateDisturbance();
            r.RemoveSpentDebris();
            P53Tick();
            if (r.clean) { AdvanceHomeFlight(dt); return; }
            if (LastGateCleared)
            {
                r.endT += dt;
                if (r.endT >= 6)
                {
                    if (r.holding) Release(finishing:true);
                    EndRun();
                }
                return;
            }
            int target = JunkTarget, alive = Alive();
            r.refill = Math.Min(6, r.refill + dt * target * RefillRate);
            // Leave the cleared orbit visible until the shockwave has crossed it.
            bool aftershock = r.stellar.blasts > 0 && !r.stellar.pending && r.t < r.stellar.hyperAt + .9;
            while (!aftershock && alive < target && r.refill >= 1) { Spawn(-1, -1, -1, null, true); alive++; r.refill -= 1; }
            r.formT -= dt;
            if (!aftershock && FormationsOn && r.formT <= 0) { r.formT = 9; if (alive < target + 40) { var f = Orbits[S.orbit].forms; Formation(f[rng.Next(f.Length)], Rnd(0, Math.PI * 2)); } }

            if (!BonusOrbit && (r.fuel <= 0 || p53LastUsed && r.t >= p53EndUntil) && (!p53LastUsed || r.volleyT <= 0) && ImpactsSettled())
            {
                r.fuel = 0; r.endT += dt;
                if (r.endT > 1.3) EndRun();
            }
        }

        void Schedule(double dt)
        {
            var r = R;
            void Check(ref double t, ref bool warned, int ev)
            {
                if (t < 0 || ev < 0) return;
                if (!warned && r.t >= t - 2) { warned = true; Emit(SwEv.Warn, 0, 0, ev, ev == 2 ? 0 : 1, "⚠ " + EventNames[ev] + " — " + EventHint[ev]); }
                if (r.t >= t) { t = -1; FireEvent(ev); }
            }
            Check(ref r.ev1T, ref r.ev1Warn, r.ev1);
            Check(ref r.ev2T, ref r.ev2Warn, r.ev2);
            if (StormOn && r.stormLeft <= 0) { r.stormLeft = 1; r.stormT = 0.15; }       // 폭풍 동안 고철 줄기
            if (r.stormLeft > 0)
            {
                r.stormT -= dt;
                while (r.stormT <= 0 && r.stormLeft > 0)
                {
                    r.stormT += 0.12; r.stormLeft--;
                    var o = Orbits[S.orbit];
                    SpawnFree(Chip, -10, EY + Rnd(-Bo * Tilt, Bo * Tilt), Rnd(170, 240), Rnd(-20, 20), 2.6);
                }
            }
        }

        public double DeliveryUnit => MountViewHalf * 100 / 540;
        public double DeliveryX => EX - (Orbits[S.orbit].bi + Bo) * .47;
        public double DeliveryY => EY - 66 * DeliveryUnit;

        void OpenCrackedCaches()
        {
            // Kill can run inside a projectile/chain iteration. Release on the next tick.
            if (R.crackedCaches.Count == 0) return;
            foreach (var box in R.crackedCaches)
            {
                for (int i = 0; i < 3; i++)
                {
                    double a = i * Math.PI * 2 / 3 - Math.PI / 2;
                    var loot = SpawnFree(Vault, box.x, box.y, Math.Cos(a)*92*DeliveryUnit,
                        Math.Sin(a)*92*DeliveryUnit, 1.3);
                    loot.hp = loot.max = Math.Max(1, loot.hp / 3);
                }
                Emit(SwEv.Pop, box.x, box.y - 24*DeliveryUnit, 0, 0, Loc.En ? "Cache opened!" : "금고 개방!");
            }
            R.crackedCaches.Clear();
        }

        void FireEvent(int ev)
        {
            var r = R; var o = Orbits[S.orbit]; double mid = (o.bi + Bo) / 2;
            Emit(SwEv.EventGo, 0, 0, ev, 0, EventNames[ev]);
            switch (ev)
            {
                case 0:
                    double unit = DeliveryUnit;
                    var tank = SpawnFree(Fuel, DeliveryX, DeliveryY, 46 * unit, 76 * unit, 2.1);
                    tank.fuelDrop = true;
                    tank.rot = 0; tank.vr = .35;
                    break;            // ⛽ 09-27 사장님 「연료통이 한 번에 많이 날아오지 말고 하나만」 — 다섯이 와도 한 판 되찾는 한도(25%)에 막혀 한두 개만 찼다
                case 1:
                case 4:
                {
                    double a = -0.5, x = EX + Math.Cos(a) * mid, y = EY + Math.Sin(a) * mid * Tilt;
                    int n = ev == 1 ? 30 : 60;
                    Emit(SwEv.Ring, x, y, ev == 1 ? 70 : 120, 1);
                    for (int i = 0; i < n; i++)
                    {
                        int k = Rnd() < 0.7 ? Chip : Rnd() < 0.5 ? Sat : Tank;
                        SpawnFree(k, x, y, Rnd(-220, 220), Rnd(-160, 160), Rnd(1, 1.8), ev == 4 && k == Sat && Rnd() < 0.5 ? Att.Det : Att.None);
                    }
                    break;
                }
                case 2: r.stormLeft = 40; r.stormT = 0; break;
                case 3: Formation(3, Rnd(0, Math.PI * 2)); break;
            }
        }

        void Supply(double dt)
        {
            var r = R;
            foreach (var p in r.pods)
            {
                if (p.got) continue;
                if (!p.up)
                {
                    if (r.t < p.t) continue;
                    p.up = true;
                    p.a = Rnd(0, Math.PI * 2); p.rr = Orbits[S.orbit].bi * 0.8;
                    p.x = EX + Math.Cos(p.a) * p.rr; p.y = EY + Math.Sin(p.a) * p.rr * Tilt;
                    Emit(SwEv.Supply, p.x, p.y, 0, p.kind, p.kind == 1 ? Loc.T("지구 보급 — 폭탄") : Loc.T("지구 보급 — 연료"));
                    continue;
                }
                // ⛽ 09-26 사장님 「궤도 따라 쭉 움직이면서 밖으로 — 안 먹으면 없어진다 · 빠르게」 — 조준점을 대야 먹는다
                p.a += (.65 + .1 * Lv("s_speed")) * dt; p.rr += (Bo + 90 - Orbits[S.orbit].bi * 0.8) / 5.0 * dt;   // 09-27 사장님 「연료 보급 가시성이 안 좋다」 — 2.2 · 3.6초 → 1.4 · 5초
                p.x = EX + Math.Cos(p.a) * p.rr; p.y = EY + Math.Sin(p.a) * p.rr * Tilt;
                if (p.rr > Bo + 90) { p.got = true; Emit(SwEv.Pop, p.x, p.y, 0, 1, Loc.T("보급 놓침")); continue; }
                double dx = r.ax - p.x, dy = r.ay - p.y, d = Math.Sqrt(dx * dx + dy * dy);
                if (d <= 40)
                {
                    p.got = true;
                    if (p.kind == 1) { Emit(SwEv.SupplyGet, r.ax, r.ay - 18, 0, 1, Loc.T("블랙홀!")); OpenHole(); }
                    else { double added = AddFuel(4); Emit(SwEv.SupplyGet, r.ax, r.ay - 18, 0, 0, Loc.En ? "Fuel +" + added.ToString("0.#") : "연료 +" + added.ToString("0.#")); }
                    continue;
                }
            }
        }

        // Replica placement must predict the same orbit as live motion, including heavy debris.
        double RadiusAfterOrbitPull(double radius, int kind, double dt)
        {
            var orbit = Orbits[S.orbit];
            if (orbit.pull <= 0 || S.orbit == 3 || radius <= orbit.bi + 6) return radius;
            return Math.Max(orbit.bi + 6, radius - orbit.pull * dt * (Types[kind].heavy ? .5 : 1));
        }

        void Motion(double dt)
        {
            var o = Orbits[S.orbit]; R.spotCount = 0;
            foreach (var d in R.junk)
            {
                if (d.dead) continue;
                if (d.charged || BossOwnsMotion(d)) { d.hit = Math.Max(0,d.hit-dt); continue; }
                double oldX = d.x, oldY = d.y;
                if (d.sig == GateSig && d.free) { d.free = false; d.vx = d.vy = 0; d.capT = 0; }   // 🛰 관문은 늘 궤도에 — 자석 · 청소기 · 돌풍에 안 끌려 나온다
                d.fade = Math.Min(1, d.fade + dt * 1.4); d.hit = Math.Max(0, d.hit - dt); d.rot += d.vr * dt; if (d.sigCd > 0) d.sigCd -= dt;
                if (d.frz > 0) d.frz -= dt;
                if (SpotMove(d, dt)) { if(dt>0) { d.speed=Math.Sqrt((d.x-oldX)*(d.x-oldX)+(d.y-oldY)*(d.y-oldY))/dt; d.speedKnown=true; } continue; }
                if (d.free)
                {
                    d.x += d.vx * dt; d.y += d.vy * dt;
                    d.vx *= 1 - .9 * dt; d.vy *= 1 - .9 * dt;
                    if (d.capT > 0) { d.capT -= dt; if (d.capT <= 0) Recapture(d, o.bi, Bo); }
                }
                else if (R.clean) FlyHome(d, dt);
                else
                {
                    bool frozen = d.frz > 0 || d.sig == GateSig && Lv("z5_prison") > 0 && R.t < R.prisonUntil;
                    if (!frozen)
                    {
                        double speed = d.sig == GateSig || d.bossClone
                            ? (Boss.phase > 0 && Boss.kind == BossPatternKind.Replica ? ReplicaSpeed : .165)
                            : .12 * d.ws * o.spin;
                        if (d.sig == GateSig && StationPassActive) speed += StationBoost * .41;
                        d.a += speed * dt;
                    }           // 언 것은 궤도에 멈춰 선다
                    if (d.tr <= 0) d.rr = RadiusAfterOrbitPull(d.rr, d.k, dt);
                    if (d.tr > 0) { double step = (25 + 20 * (d.ws - 0.92) / 0.16) * dt; if (Math.Abs(d.tr - d.rr) <= step) { d.rr = d.tr; d.tr = 0; } else d.rr += Math.Sign(d.tr - d.rr) * step; }
                    if (d.sig == GateSig && BossCruising) FlyBossLane(d, dt, oldX, oldY, frozen);
                    else
                    {
                        Place(d);
                        if (d.sig == GateSig && StationPassActive) CurveStationOrbit(d);
                    }
                }
                if (dt > 0) { d.speed = Math.Sqrt((d.x - oldX) * (d.x - oldX) + (d.y - oldY) * (d.y - oldY)) / dt; d.speedKnown = true; }
            }
        }

        void Recapture(Junk d, double bi, double bo)
        {
            d.free = false; d.capT = 0; d.vx = d.vy = 0; d.tr = 0;
            d.a = Math.Atan2((d.y - EY) / Tilt, d.x - EX);
            double rad = Math.Sqrt((d.x - EX) * (d.x - EX) + (d.y - EY) / Tilt * (d.y - EY) / Tilt);
            // 띠 밖에서 붙잡히면 끝에 들러붙지 않고 띠 안 아무 자리로 천천히 내려간다 (바깥 테두리에만 쌓이던 것)
            if (rad > bo || rad < bi) { d.rr = Math.Max(bi * 0.8, Math.Min(bo + 60, rad)); d.tr = bi + Rnd() * (bo - bi); }
            else d.rr = rad;
        }

        void Pull(double dt)
        {
            var r = R; r.holdT += dt;
            var g = r.gravity;
            if (g.Binary) g.Orbit(r.hx,r.hy,r.holdT);
            int capacity=Cap;
            bool lens = Lv("z4_lens") > 0 && P5InnerHole(r.hx, r.hy);
            double pr = PullR * g.PullScale * (r.collapseRepeat ? 0.5 : 1), pf = PullF;   // 임시값
            foreach (var d in r.junk)
            {
                if (d.dead) continue;                                               // 큰 잔해 · 장갑판도 끌려 든다 (09-26 밤)
                double tx=r.hx,ty=r.hy;
                if(d.sig==GateSig || d.BossConstruct || d.charged || (g.mode!=0 && BossObjective(d)))continue;
                if (g.mode!=0 && r.packed.Count>=capacity)
                {
                    if (d.free && d.capT<=0) d.capT=.3;
                    continue;
                }
                if(g.Binary) g.Nearest(d.x,d.y,out tx,out ty);
                double dx = tx - d.x, dy = ty - d.y, dist = Math.Sqrt(dx * dx + dy * dy) + 1;
                if (dist > pr) continue;               // 🛰 관문은 안 끌려온다
                if (!d.free) { d.free = true; d.vx = d.vy = 0; }
                d.capT = 0;
                double f = (26000 * pf / (dist + 40) + PullBase * pf) * g.ForceScale / (Types[d.k].heavy || Types[d.k].big ? 2.5 : 1);
                if (Lv("z4_lens") > 0 && P5InnerHole(r.hx, r.hy) && r.t >= r.lensFxNext) { r.lensFxNext = r.t + 0.25; Emit(SwEv.Beam, d.x, d.y, 0, 0, null, r.hx, r.hy); Emit(SwEv.Beam, d.x + 3, d.y, 0, 0, null, r.hx + 3, r.hy); }   // 임시값
                d.vx += (dx / dist * f * (lens ? 2 : 1) - dy / dist * f * 0.35) * dt;
                d.vy += (dy / dist * f * (lens ? 2 : 1) + dx / dist * f * 0.35) * dt;
                d.vx *= 1 - 1.6 * dt; d.vy *= 1 - 1.6 * dt;              // 끌려 드는 동안 감겨 들어간다 (빙빙 돌기만 하지 않게)
                if (dx * (dx - d.vx * dt) + dy * (dy - d.vy * dt) < 0) r.pullCrossed++;
                // Near the end the rapidly orbiting innermost pieces cross the widening horizon.
                double capture = g.White ? 28 + 33 * Math.Max(0, Math.Min(1, r.holdT - .60)) : 22;
                if (dist < capture || (lens || g.Binary) && SegmentDistance2(tx, ty, d.x, d.y, d.x + d.vx * dt, d.y + d.vy * dt) < 22 * 22)
                {
                    P53Removed(d); d.dead = true; r.packed.Add(d); r.pullCaptured++;
                    foreach (var l in new[] { d.link1, d.link2 })
                        if (l != null && !l.dead && !l.free) { l.free = true; l.vx = (r.hx - l.x) * 1.5; l.vy = (r.hy - l.y) * 1.5; }
                }
            }
            if (r.packed.Count > capacity * (r.collapseRepeat ? 0.5 : 1))
            {
                // 붕괴 — 절반은 절반 값으로 흩어지고, 나머지는 그 자리에서 터진다
                r.pullOverflow++;
                if (lens) { Release(); return; }
                int lost = r.packed.Count / 2;
                for (int i = 0; i < lost; i++) { var d = r.packed[0]; r.packed.RemoveAt(0); Pay(d, 2, Types[d.k].val * ValMult * 0.5, r.hx, r.hy, false); }
                Emit(SwEv.Collapse, r.hx, r.hy, lost);
                Release();
            }
        }

        void AimTrail(double dt)
        {
            var r = R; double dx = r.ax - r.oldAx, dy = r.ay - r.oldAy, len2 = dx * dx + dy * dy;
            if (len2 > 9 && len2 < 10000) { r.trailX = r.oldAx; r.trailY = r.oldAy; r.trailT = 0.3; }   // 임시값
            if (r.trailT <= 0) return;
            r.trailT -= dt; dx = r.ax - r.trailX; dy = r.ay - r.trailY; len2 = Math.Max(1, dx * dx + dy * dy);
            for (int i = 0, count = r.junk.Count; i < count; i++) { var d = r.junk[i]; if (d.dead || d.sig == GateSig || r.t < d.trailNext) continue; double k = Math.Max(0, Math.Min(1, ((d.x - r.trailX) * dx + (d.y - r.trailY) * dy) / len2)), x = d.x - (r.trailX + k * dx), y = d.y - (r.trailY + k * dy); if (x * x + y * y < 36) { d.trailNext = r.t + 0.3; int before = d.hp; Hit(d, 1, 2, false); if (d.hp < before) Emit(SwEv.TrailHit, d.x, d.y); } }   // 임시값
        }
        void Release(bool finishing = false)
        {
            var r = R;
            r.holding = false; r.shots--;
            P53Release();
            int n = r.packed.Count;
            var g=r.gravity;
            if (g.mode!=0) g.released = r.t;
            if (g.White) EjectCaptured();
            r.packBest = Math.Max(r.packBest, n); M.bestPack = Math.Max(M.bestPack, n);
            if (n >= 50) Record("pack50", Loc.T("중력 폭탄 하나에 잔해 ") + n + Loc.T("개 — 제조사 「그렇게 쓰라고 만든 게 아닌데」"), Loc.T("민간 청소선이 중력 폭탄 하나로 잔해 ") + n + Loc.T("개를 한데 모아 터뜨렸다."));
            if (n >= 100) Record("pack100", Loc.T("잔해 ") + n + Loc.T("개를 한 점에 — 「작은 블랙홀을 봤다」"), Loc.T("지상 관측소에서도 한 점으로 빨려 드는 빛이 보였다고 한다."));
            // Limit the extra scrap multiplier, not the number captured or the burst radius.
            int bonusCount = g.mode == 0 ? n : Math.Min(n,32);
            double mult = 1 + bonusCount * PackK;
            dmgCat = HoleCat;
            foreach (var d in r.packed)
            {
                d.x = r.hx + Rnd(-8, 8); d.y = r.hy + Rnd(-8, 8); d.dead = false; P53Added(d);
                Kill(d, 2, mult);
            }
            dmgCat = -1;
            if (Lv("m_bh") > 0 && n > 0) { Junk target = GateJunk; if (target == null) foreach (var d in r.junk) if (!d.dead && (target == null || d.max > target.max)) target = d; if (target != null) { int damage = Math.Max(1, RoundP(Pow * n)); Emit(SwEv.HoleCore, r.hx, r.hy, damage, n, null, target.x, target.y); Hit(target, damage, 2, false); } }   // 임시값
            if (Lv("z3_shell") > 0 && n >= 20) { var gate = GateJunk; if (gate != null) for (int i = 0; i < n / 20; i++) { Emit(SwEv.HoleCore, r.hx, r.hy, Pow, i, null, gate.x, gate.y); Hit(gate, Math.Max(1, RoundP(Pow)), 2, false); } }   // 임시값
            if (Lv("q_sling") > 0 && n >= 3) Sling(r.hx, r.hy, Math.Min(12, 3 + n / 4));
            r.packed.Clear();
            Emit(SwEv.Release, r.hx, r.hy, n, g.mode, n >= 6 ? n + Loc.T("개 압축 · ×") + mult.ToString("0.00") : null);
            bool wasCollapse = r.collapseRepeat;
            dmgCat = HoleCat; bhBlast = true; blackHoleMass = n;
            g.radius=(60+n*2.5)*BlastK*(r.collapseRepeat?.5:1)*(g.Binary?1.25:1);
            DoBlastScaled(r.hx,r.hy,g.radius,false,g.Binary?1.45:1);
            blackHoleMass = 0; bhBlast = false; dmgCat = -1;
            if (Lv("b_after") > 0) r.pend.Add(new Blast { x = r.hx, y = r.hy, t = 0.5, R = (60 + n * 2.5) * 0.5, after = true });   // 임시값
            if (!finishing && Lv("x_collapse") > 0 && !r.collapseRepeat && r.fuel > 0) { r.collapseRepeat = true; r.holding = true; r.holdT = HoleDur - 1; if (!r.clean) { r.chain = 0; r.tier = 0; } r.shots++; Emit(SwEv.SkillReady, r.hx, r.hy, 3); }   // 임시값
            else if (r.collapseRepeat) r.collapseRepeat = false;
            if (!finishing && Lv("k_bh") > 0 && !wasCollapse && !r.bhRepeat && !r.holding && r.fuel > 0) { r.bhRepeat = true; r.holding = true; r.holdT = 0; if (!r.clean) { r.chain = 0; r.tier = 0; } r.shots++; Emit(SwEv.SkillReady, r.hx, r.hy, 2); }   // ◆ 쌍둥이 — 그 자리에 한 번 더
            else r.bhRepeat = false;
            // 모이다 만 것들은 궤도로 돌아간다
            foreach (var d in r.junk) if (d.free && !d.dead && d.capT <= 0) d.capT = 0.6;
        }

        // ★ 중력 새총 — 블랙홀이 모은 것을 사방으로 쏜다 (줄마다 맞은 것 피해)
        void Sling(double x, double y, int rays)
        {
            for (int k = 0; k < rays; k++)
            {
                double ang = k * Math.PI * 2 / rays + Rnd(-0.1, 0.1), ux = Math.Cos(ang), uy = Math.Sin(ang) * Tilt;
                double L = Bo * 0.9;
                for (int ji = 0, jn = R.junk.Count; ji < jn && ji < R.junk.Count; ji++) { var d = R.junk[ji]; if (d.dead) continue; double px = d.x - x, py = d.y - y, t = (px * ux + py * uy) / (ux * ux + uy * uy); if (t < 0 || t > L) continue; double qx = px - ux * t, qy = py - uy * t; if (qx * qx + qy * qy > 196) continue; Hit(d, Math.Max(1, RoundP(Pow * 2)), 2, false); }
                Emit(SwEv.Laser, x, y, 5, 4, null, x + ux * L, y + uy * L);
            }
        }
        // ★ 운석 호출 — 빽빽한 곳에 떨어져 크게 터진다
        void Meteor()
        {
            var r = R; Junk c = null; int bn = -1;
            for (int t = 0; t < 16 && r.junk.Count > 0; t++) { var q = r.junk[rng.Next(r.junk.Count)]; if (q.dead) continue; int n = 0; foreach (var d in r.junk) if (!d.dead && (d.x - q.x) * (d.x - q.x) + (d.y - q.y) * (d.y - q.y) < 6400) n++; if (n > bn) { bn = n; c = q; } }
            if (c == null) return;
            Emit(SwEv.Meteor, c.x, c.y);
            r.pend.Add(new Blast { x = c.x, y = c.y, t = 0.55, R = 80 });   // 한 방만 크게 (번지지 않는다 — 번지면 옛 연쇄처럼 판을 다 먹는다)
            if (M.flags == null || !M.flags.Contains("meteor1")) { M.flags.Add("meteor1"); AddNews(null, Loc.T("청소선이 부른 운석, 궤도를 쓸고 지나가"), Loc.T("궤도 청소부가 작은 운석을 끌어와 잔해 더미에 떨어뜨렸다. 지구 연료공사는 「보험 청구가 늘 것」이라며 울상.")); }
        }


    }
}
