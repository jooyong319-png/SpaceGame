using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    /// <summary>
    /// 🪐 행성마다 한 가지 (09-26 사장님 「전부 해봐」 · 시안 https://claude.ai/artifact/C3vxMVRQugPERTdYJdriBe)
    /// 그 행성에서만 나오는 것 하나 + 작은 규칙 하나. 쓰레기의 <c>sig</c> 가 특성 번호, <c>grp</c> 가 무리 번호.
    /// 1 지구 위성 줄 · 2 달 월면 금고 · 3 화성 폭풍 속 탐사차 · 4 소행성대 광맥 소행성 · 5 목성 대적점
    /// 6 토성 고리 얼음 덩이 · 7 천왕성 결정 공명 · 8 해왕성 돌풍 · 9 카이퍼 혜성 통과
    /// </summary>
    public sealed partial class SweepSim
    {
        public static readonly string[] TraitName = { "", Loc.T("위성 줄"), Loc.T("월면 금고"), Loc.T("폭풍 속 탐사차"), Loc.T("광맥 소행성"), Loc.T("대적점"), Loc.T("고리 얼음 덩이"), Loc.T("결정 공명"), Loc.T("돌풍"), Loc.T("혜성 통과"), Loc.T("중력 매듭"), Loc.T("압력 반전"), Loc.T("심우주 교정"), Loc.T("보급 기지"), Loc.T("균열 얼음 금고"), Loc.T("점화 구름") };   // 🪐 11-14 13 케레스 · 14 유로파 · 15 타이탄
        public static int TraitOf(int orbit) { switch (orbit) { case 0: return 1; case 1: return 2; case 2: return 3; case 5: return 4; case 3: return 5; case 4: return 6; case 6: return 7; case 7: return 8; case 9: return 10; case 10: return 11; case 11: return 12; case 8: return 9; case 12: return 13; case 13: return 14; case 14: return 15; default: return 0; } }
        public int Trait => R == null || R.clean ? 0 : M.endless ? EndTraitOf(M.depth) : TraitOf(S.orbit);   // 🕳 무한 궤도는 구역의 특성 셋이 층마다 돌아감 (구역 1 = 후반 셋 · SweepEndSector.cs)

        public const int EuropaVaults = 6, CeresTanks = 3;                       // 🪐 11-14 유로파 얼음 금고에서 나오는 언 금고 수 · 케레스 연료 탱크 수   // 🪐 11-15 2차 4 → 6 · 2 → 3 (끼운 행성은 정비 칸 · 체력 계단 대신 특성으로 도착 체감)
        /// <summary>🪐 11-15 2차 사장님 「새 행성에서도 잘 부서진다」 · GPT 「케레스 · 유로파 · 타이탄은 완충 구간 · 고유 기믹으로 도착 체감」 — 끼운 행성 특성(13 케레스 · 14 유로파 · 15 타이탄)은 도착 0.8초 만에 · 간격 ×0.65</summary>
        static bool BufferTrait(int tr) => tr == 13 || tr == 14 || tr == 15;
        public const double BufferTraitGapK = 0.65;
        public const double CloudTankK = 1.8;                                    // 🪐 11-14 타이탄 점화 구름 탱크 폭발 반경 배율
        // 🔴 목성 대적점 — 화면이 읽는다
        public const double SpotR = 70;
        double SpotRr => (Orbits[S.orbit].bi + Bo) / 2;
        public bool SpotOn => R != null && !R.over && Trait == 5;
        public double SpotX => EX + Math.Cos(R.spotA) * SpotRr;
        public double SpotY => EY + Math.Sin(R.spotA) * SpotRr * Tilt;
        bool InSpot(Junk d) { if (!SpotOn) return false; double dx = d.x - SpotX, dy = (d.y - SpotY) / Tilt; return dx * dx + dy * dy < SpotR * SpotR; }
        // 🌬 해왕성 돌풍
        public bool GustOn => R != null && !R.over && Trait == 8 && R.gustLeft > 0;
        public double GustA => R.gustA;
        // ☄ 카이퍼 혜성
        public Junk Comet => R != null && R.comet != null && !R.comet.dead ? R.comet : null;

        static int SpcIx(string art) { for (int i = 0; i < Spc.Length; i++) if (Spc[i].art == art) return i; return -1; }

        void TraitStart()
        {
            if (R.t > 0.05) SkillArrive();   // 🌳 11-13 판 도중 = 새 행성 도착 (도착 포격)
            var r = R; r.sigT = BufferTrait(Trait) ? 0.8 : 5; r.spotA = Rnd(0, Math.PI * 2); r.gustT = 8; r.knotT = 4; r.revT = 5; r.calT = 4;   // 09-26 판이 짧아져 앞당김   // 🪐 11-15 2차 끼운 행성은 도착하자마자 특성
        }

        void TraitTick(double dt)
        {
            var r = R; int tr = Trait; if (tr == 0) return;
            // 차례로 터지기 (위성 줄 · 결정 공명)
            for (int i = r.sigKills.Count - 1; i >= 0; i--)
            {
                var sk = r.sigKills[i]; sk.t -= dt; if (sk.t > 0) continue;
                r.sigKills.RemoveAt(i);
                if (sk.j.dead) continue;
                if (sk.from != null) Emit(SwEv.Bolt, sk.from.x, sk.from.y, 1, 1, null, sk.j.x, sk.j.y);   // v 1 — 포구로 옮기지 않는다
                { int sv = dmgCat; dmgCat = 12; Kill(sk.j, 2, 1); dmgCat = sv; }
            }
            // 나타나기
            r.sigT -= dt;
            if (tr >= 10 && tr <= 12) { LateTraitTick(tr, dt); return; }   // 🪐 11-10 후반 셋 (SweepTraitsLate.cs)
            if (r.sigT <= 0 && tr != 3 && tr != 5 && tr != 8) { r.sigT = Rnd(9, 12) * (BufferTrait(tr) ? BufferTraitGapK : 1); SpawnTrait(tr); }   // 🪐 11-15 2차 끼운 행성은 더 자주
            switch (tr)
            {
                case 3:   // 화성 — 폭풍 동안만
                    if (StormOn && !r.roverUp) { r.roverUp = true; SpawnTrait(3); }
                    if (!StormOn && r.roverUp)
                    {
                        r.roverUp = false;
                        foreach (var d in r.junk) if (!d.dead && d.sig == 3) { d.dead = true; Emit(SwEv.Pop, d.x, d.y, 0, 3, Loc.T("탐사차가 모래에 묻힘")); }
                    }
                    break;
                case 5:   // 목성 — 대적점이 궤도를 따라 돌고, 안의 잔해를 끌어들인다
                {
                    r.spotA += 0.12 * 0.9 * Orbits[S.orbit].spin * dt;
                    double sx = SpotX, sy = SpotY, srr = SpotRr;
                    foreach (var d in r.junk)
                    {
                        if (d.dead || d.free || Types[d.k].big) continue;
                        double dx = d.x - sx, dy = (d.y - sy) / Tilt, dd = dx * dx + dy * dy;
                        if (dd > SpotR * SpotR) continue;
                        double da = Math.Atan2(Math.Sin(r.spotA - d.a), Math.Cos(r.spotA - d.a));
                        d.a += Math.Sign(da) * Math.Min(Math.Abs(da), 0.22 * dt);
                        d.rr += (srr - d.rr) * Math.Min(1, 0.9 * dt);
                        if (dd < 11 * 11 && d.sig != GateSig) { d.dead = true; r.spotEaten++; }                     // 빨려 들어가 사라진다 (돈 없음)
                    }
                    break;
                }
                case 8:   // 해왕성 — 돌풍
                    if (r.gustLeft > 0)
                    {
                        r.gustLeft -= dt;
                        foreach (var d in r.junk)
                        {
                            if (d.dead || d.free || d.frz > 0) continue;
                            double da = Math.Atan2(Math.Sin(r.gustA - d.a), Math.Cos(r.gustA - d.a));
                            d.a += Math.Sign(da) * Math.Min(Math.Abs(da), 0.55 * dt * (Types[d.k].heavy ? 0.5 : 1));
                        }
                    }
                    else if ((r.gustT -= dt) <= 0)
                    {
                        r.gustT = Rnd(9, 12); r.gustLeft = 3.5; r.gustA = Rnd(0, Math.PI * 2);
                        Emit(SwEv.Pop, EX, EY, 0, 3, Loc.T("★ 돌풍 · 잔해가 한쪽으로 쏠림"));
                        Emit(SwEv.TraitFx, EX + Math.Cos(r.gustA) * SpotRr, EY + Math.Sin(r.gustA) * SpotRr * Tilt, r.gustA, 8);
                    }
                    break;
                case 9:   // 카이퍼 — 혜성이 지나가며 꼬리에 닿은 것을 부순다
                {
                    var c = Comet;
                    if (c != null)
                    {
                        if (c.x < -80 || c.x > 1040 || c.y < -80 || c.y > 700) { c.dead = true; r.comet = null; break; }
                        var hit = new List<Junk>();                                      // 모은 뒤 부순다 — Kill 이 파편을 만들면 목록이 바뀐다
                        foreach (var d in r.junk)
                        {
                            if (d.dead || d == c) continue;
                            double dx = d.x - c.x, dy = d.y - c.y;
                            if (dx * dx + dy * dy < 30 * 30) hit.Add(d);
                        }
                        { int sv = dmgCat; dmgCat = 12; foreach (var d in hit) Kill(d, 2, 1); dmgCat = sv; }
                    }
                    break;
                }
            }
        }

        void SpawnTrait(int tr)
        {
            var r = R; var o = Orbits[S.orbit]; double mid = (o.bi + Bo) / 2, a0 = Rnd(0, Math.PI * 2);
            switch (tr)
            {
                case 1: { int g = ++r.grpId; int sp = SpcIx("junk_sat_comm"); for (int i = 0; i < 6; i++) { var d = Spawn(Sat, a0 + i * 0.07, mid, Att.None, false, 1); d.sig = 1; d.grp = g; if (sp >= 0) d.sp = sp; } break; }
                case 2: { var d = Spawn(Vault, a0, mid, Att.None, false, 0.5); d.sig = 2; d.hp = d.max = d.max * 3; d.sp = SpcIx("junk_sig_moonvault"); break; }
                case 3: { var d = Spawn(Sat, a0, mid, Att.None, false, 1.5); d.sig = 3; d.sp = SpcIx("junk_sig_rover"); break; }
                case 4: { var d = Spawn(Big, a0, mid, Att.None, false, 0.6); d.sig = 4; d.hp = d.max = d.max * 3; d.sp = SpcIx("junk_sig_ore"); break; }
                case 6: { int sp = SpcIx("junk_sig_ice"); for (int i = 0; i < 2; i++) { var d = Spawn(Rocket, a0 + i * Math.PI, mid, Att.None, false, 1); d.sig = 6; d.sp = sp; } break; }
                case 7: { int g = ++r.grpId, sp = SpcIx("junk_crystal"); for (int i = 0; i < 6; i++) { var d = Spawn(Chip, Rnd(0, Math.PI * 2), -1, Att.None, false); d.sig = 7; d.grp = g; d.hp = d.max = Math.Max(2, d.max * 2); if (sp >= 0) d.sp = sp; } break; }
                case 13: { int g = ++r.grpId; for (int i = 0; i < CeresTanks; i++) { var d = Spawn(Fuel, a0 + i * 0.12, mid, Att.None, false, 1); d.sig = 13; d.grp = g; } break; }   // 🪐 11-14 케레스 보급 기지 — 얼음 연료 탱크 둘 (부수면 연료 +3초 · 연료통 규칙)
                case 14: { var d = Spawn(Big, a0, mid, Att.None, false, 0.6); d.sig = 14; d.hp = d.max = d.max * 3; d.sp = SpcIx("junk_europa_big"); break; }   // 🪐 11-14 유로파 균열 얼음 금고 — 단단한 얼음 껍질 (×3) · 깨면 언 금고가 쏟아짐
                case 15: { int g = ++r.grpId; for (int i = 0; i < 5; i++) { var d = Spawn(Tank, a0 + Rnd(-0.12, 0.12), mid + Rnd(-25, 25), Att.None, false, 1); d.sig = 15; d.grp = g; } break; }   // 🪐 11-14 타이탄 점화 구름 — 폭발 탱크 다섯이 한데 · 하나를 쏘면 큰 폭발
                case 9:
                {
                    bool left = Rnd() < 0.5; double y0 = EY + Rnd(-110, 110);
                    var d = SpawnFree(Big, left ? -40 : 1000, y0, (left ? 1 : -1) * Rnd(300, 360), Rnd(-35, 35), 999);
                    d.sig = 9; d.sp = SpcIx("junk_comet"); d.hp = d.max = Math.Max(3, d.max / 2); r.comet = d;
                    break;
                }
            }
            Emit(SwEv.Pop, EX, EY, 0, 3, "★ " + TraitName[tr]);                        // 알림줄
        }

        /// <summary>11-18 E 봇 측정 — 대적점 안 · 돌풍 중 처치가 한 판에 TraitUseN 개면 그 기믹을 한 번 써먹은 것 (판마다 한 번)</summary>
        public static int DbgSpot, DbgGust; public const int TraitUseN = 5;
        int spotKills, gustKills; SweepRun traitRun;
        void TraitUse(ref int n, ref int dbg) { if (traitRun != R) { traitRun = R; spotKills = gustKills = 0; } if (++n == TraitUseN) dbg++; }
        // 값 배율 — 부술 때 (Kill 이 부른다)
        double TraitMult(Junk d)
        {
            double m = d.sig == 2 ? 3 : d.sig == 3 ? 5 : d.sig == 9 ? 4 : 1;
            if (InSpot(d)) { m *= SpotValK; TraitUse(ref spotKills, ref DbgSpot); }   // 🌳 11-13 대적점 증폭 (기본 ×2)
            else if (GustOn) TraitUse(ref gustKills, ref DbgGust);   // 11-18 E 돌풍 중 처치
            m *= SkTraitMult(d);   // 🌳 11-13 행성 테마 값 칸
            return m;
        }

        // 부순 뒤 (Kill 이 부른다)
        /// <summary>🪐 11-09 특성 ↔ 관문 (GPT 제안 · 컨펌) — 목성: 관문이 대적점 안 · 해왕성: 돌풍 동안 관문 피해 ×1.5 (화면이 관문에 표시)</summary>
        public bool GateBoost { get { var g = GateJunk; return g != null && GateReady && (Trait == 5 && InSpot(g) || Trait == 8 && GustOn); } }
        /// <summary>🪐 11-09 특성 잔해(무리는 첫 하나만)를 부수면 관문 최대 체력 5% 를 번개로 (GPT 8% → 봇 20씨앗으로 5%)</summary>
        void TraitGateChip(Junk d)
        {
            var g = GateJunk; if (g == null || g.dead || !GateReady) return;
            Emit(SwEv.Bolt, d.x, d.y, 1, 1, null, g.x, g.y);
            int dmg = Math.Max(1, (int)Math.Ceiling(g.max * (d.sig == 3 ? RoverChipK : 0.05))), sv = dmgCat; dmgCat = 12;   // 고정 5% — Hit 의 전탄 · 빙결 · 강화 배수를 안 거친다 (GPT)
            Tally(Math.Min(dmg, Math.Max(0, g.hp)), 2); g.hp -= dmg; g.hit = 0.15; GateHit(g); if (g.hp <= 0) Kill(g, 2, 1);
            dmgCat = sv;
        }
        void TraitOnKill(Junk d)
        {
            var r = R;
            SkillKill(d);   // 🌳 11-13 구간 연료 · 추격 사격 · 연쇄 메아리
            if (d.sig >= 1 && d.sig <= 9 && d.sig != 5 && d.sig != 8 || d.sig == 14) TraitGateChip(d);   // 위성 줄 · 결정은 뒤따라 터지는 것(sig 10)이 안 센다 — 무리당 한 번
            switch (d.sig)
            {
                case 1:   // 위성 줄 — 가까운 순서로 차례로
                {
                    var list = new List<Junk>(); foreach (var q in r.junk) if (!q.dead && q.sig == 1 && q.grp == d.grp) list.Add(q);
                    list.Sort((p, q) => Math.Abs(p.a - d.a).CompareTo(Math.Abs(q.a - d.a)));
                    var prev = d; for (int i = 0; i < list.Count; i++) { list[i].sig = 10; r.sigKills.Add(new SigKill { j = list[i], from = prev, t = 0.08 * (i + 1) * LineGapK }); prev = list[i]; }
                    break;
                }
                case 7:   // 결정 공명 — 같은 무리 결정이 모두
                {
                    int i = 0; foreach (var q in r.junk) if (!q.dead && q.sig == 7 && q.grp == d.grp) { q.sig = 10; r.sigKills.Add(new SigKill { j = q, from = d, t = 0.05 * (++i) }); }
                    if (i > 0) Emit(SwEv.Pop, d.x, d.y - 14, 0, 5, Loc.T("결정 공명 ×") + (i + 1));
                    break;
                }
                case 2:   // 월면 금고 — 금화가 튀며 둘레 조각까지
                    r.pend.Add(new Blast { wid = 12, x = d.x, y = d.y, t = 0.05, R = MoonVaultR, w = true });
                    Emit(SwEv.TraitFx, d.x, d.y, MoonVaultR, 2);
                    break;
                case 6:   // 고리 얼음 덩이 — 둘레를 얼린다 · 언 것은 한 방에
                    foreach (var q in r.junk)
                    {
                        if (q.dead || q == d) continue;
                        double dx = q.x - d.x, dy = q.y - d.y; if (dx * dx + dy * dy > IceR * IceR) continue;
                        q.frz = Math.Max(q.frz, IceT); if (!Types[q.k].big) q.hp = Math.Min(q.hp, 1);
                    }
                    Emit(SwEv.TraitFx, d.x, d.y, IceR, 6);
                    break;
                case 14:   // 🪐 11-14 유로파 — 언 금고 넷이 쏟아짐 (언 것은 한 방에 · 토성 얼음 규칙)
                    for (int i = 0; i < EuropaVaults; i++) { var q = SpawnFree(Vault, d.x, d.y, Rnd(-110, 110), Rnd(-80, 80), 6); q.frz = IceT; q.hp = 1; int sp = SpcIx("junk_europa_vault"); if (sp >= 0) q.sp = sp; }
                    Emit(SwEv.TraitFx, d.x, d.y, IceR, 6);
                    break;
                case 9:   // 혜성 머리 — 열쇠 (가끔 돈 뭉치)
                    r.comet = null;
                    if (Rnd() < CometCoreP) { S.keys++; Emit(SwEv.Pop, d.x, d.y - 14, 0, 5, Loc.T("혜성에서 코어 +1!")); }
                    else { double cash = ShopBase * 0.3; S.cash += cash; Audit("trait_drop", cash); Emit(SwEv.Pop, d.x, d.y - 14, 0, 4, Loc.T("혜성 조각 +") + Math.Round(cash).ToString("N0")); }
                    break;
            }
        }

        // 맞을 때 (Hit 이 부른다) — 광맥 소행성은 맞을 때마다 광석을 흘린다
        void TraitOnHit(Junk d)
        {
            SkillHit(d);   // 🌳 11-13 새 스킬 덤 피해 (첫 타 · 큰 잔해 · 빙결 · 관문 · 보조 무기 전용 …)
            if (d.sig != 4 || d.dead || d.sigCd > 0) return;
            d.sigCd = VeinCd;
            int sp = SpcIx("junk_ore");
            var q = SpawnFree(Chip, d.x, d.y, Rnd(-90, 90), Rnd(-90, 90), 1.6); if (sp >= 0) q.sp = sp;
        }
    }

    public class SigKill { public Junk j, from; public double t; }
}
