using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        bool blastW, redBlast; int shatterDepth, redGen;                                // redBlast = 폭발 탱크 · 기폭 장치 (휩쓸린 것 값 ×2)
        public static long[] DbgKillK = new long[16]; public static double[] DbgPayK = new double[16];
        void Kill(Junk d, int src, double mult)
        {
            DbgKillK[d.k]++;
            if (d.sig == GateSig) { if (!GateReady) { d.hp = d.max; return; } if (d.hp > 0) return; if (GateMulti && GateOthers(d) > 0) GatePartBroken(d); else GateBroken(d); }   // 👾 셋 중 하나면 그것만
            if (!d.dead && d.hp > 0) Tally(d.hp, src);                          // 블랙홀 · 행성 특성처럼 체력을 안 깎고 없애는 것   // 🛡 방어막 — 폭발 · 얼음 파편은 Hit 를 안 거쳐서 여기서 막는다   // 🛰 관문은 빨려 들거나 휩쓸려 사라지지 않는다
            DbgKills++;
            if (d.dead) return;
            d.dead = true;
            NovaEat(d);                                                         // ✷ 11-18 초신성 씨앗 — 둘레에서 부서지면 먹고 커짐
            if (Orbits[S.orbit].shard && d.k != Chip && Rnd() < 0.35) shardQ.Add((d.x, d.y));   // ❄ 천왕성 얼음 결정 — 파편은 판 틱에서 뿌린다 (목록을 도는 중일 수 있다)
            if (d.frz > 0 && (Ship == 5 || boltNow) && shatterDepth < 40) { shatterDepth++; Shatter(d); shatterDepth--; }   // 🔗 11-09 맞물림 — 전기 구체 번개로 깨도 산산조각 (GPT 규칙 1)
            if (d.frz > 0 && Lv("f_perma") > 0 && shatterDepth < 40)
            {   // 🧊 영구 동토 — 붙어 있던 언 잔해까지 같이 깨짐 (한 번에 6개까지)
                int n = 0; shatterDepth++;
                for (int i = 0; i < R.junk.Count && n < 6; i++) { var o = R.junk[i]; if (o.dead || o == d || o.frz <= 0 || o.sig == GateSig) continue; double dx = o.x - d.x, dy = o.y - d.y; if (dx * dx + dy * dy > 46 * 46) continue; n++; Kill(o, src, 1); }
                shatterDepth--;
            }
            var r = R;
            r.broke++; M.broken++;
            { int lg = Rank; r.lgBroke[lg]++; r.lgWork[lg] += 1 + (lg % 3 == 0 && d.k == Vault ? 12 : lg % 3 == 1 && d.k == Sat ? 3 : 0); }   // 🚀 행성별 인양 작업 (전: 판 전체를 출발 행성에)
            if (r.clean) r.cleanKills++;
            switch (d.k) { case Vault: r.cVault++; GearTryRunDrop(GearVaultDrop); break; case Rocket: r.cFuel++; break; case Chip: r.cChip++; break; case Sat: r.cSat++; break; case Tank: r.cTank++; break; case Big: r.cBig++; break; }
            if (d.k == Big) Record("big1", Loc.T("30년 떠다닌 우주선 잔해, 드디어 사라져"), Loc.T("큰 잔해 하나가 궤도에서 사라졌다. 청소업계는 「보험료가 아깝지 않다」고 했다."));
            // 연쇄 = 잇달아 부순 수 (어떤 무기든 · 1.6초 안에 다음 것을 부수면 이어진다)
            {
                r.chain++; r.chainT = 1.6;
                if (Lv("s_recycle") > 0 && r.chain % 10 == 0 && r.recycleGot < 15) { double got = AddFuel(Math.Min(15 - r.recycleGot, 1 + 0.5 * (Lv("s_recycle") - 1))); r.recycleGot += got; if (got > 0) Emit(SwEv.Pop, d.x, d.y - 12, 0, 1, Loc.T("연료 +") + got.ToString("0.#") + Loc.T("초")); }   // ♻ 연료 재활용
                if (src == 0 && Lv("b_ignite") > 0) { if (d.k == r.igniteK) r.igniteN++; else { r.igniteK = d.k; r.igniteN = 1; } if (r.igniteN >= 3 && !r.ignite) { r.ignite = true; r.igniteN = 0; Emit(SwEv.Pop, d.x, d.y - 14, 0, 4, Loc.T("점화!")); } }   // 🔥 연쇄 점화
                r.chainBest = Math.Max(r.chainBest, r.chain); M.bestChain = Math.Max(M.bestChain, r.chain); r.lgChain[Rank] = Math.Max(r.lgChain[Rank], r.chain);
                int tier = r.chain >= 200 ? 4 : r.chain >= 80 ? 3 : r.chain >= 30 ? 2 : r.chain >= 10 ? 1 : 0;
                if (tier > r.tier) { r.tier = tier; Emit(SwEv.Tier, d.x, d.y, r.chain, tier); }
                if (r.chain == 30 || r.chain == 80 || r.chain == 200) Record("chain" + r.chain, Loc.T("민간 청소선, 잔해 ") + r.chain + Loc.T("개 연쇄 파괴") + (r.chain >= 200 ? Loc.T(" — 지상에서도 보였다") : ""), Loc.T("폭발이 폭발을 불렀다. 궤도일보 관측팀은 「케슬러 연쇄를 일부러 일으킨 첫 사례」라고 적었다."));
                if (src == 2 && blastW && r.chain < ChainMax && Rnd() < ChainP) r.pend.Add(new Blast { x = d.x, y = d.y, t = Rnd(0.06, 0.14), R = 40, w = true });   // 무기 폭발만 번진다
            }
            // ★ 운석 호출 — 80개마다
            if (src == 0) r.weaponKills++;
            if (Lv("q_meteor") > 0 && r.meteors < 3 && r.weaponKills >= r.meteorAt) { r.meteorAt += 80; r.meteors++; Meteor(); }   // 무기로 부순 것만 센다 · 한 판 4번 (운석이 운석을 부르지 않게)
            // ★ 관광 명소 — 한 판에 연쇄 100
            if (Lv("q_tour") > 0 && !r.tourDone && r.chain >= 100) { r.tourDone = true; Emit(SwEv.Pop, EX, EY - 120, 0, 4, Loc.T("관광객이 몰려든다!")); Emit(SwEv.Tourist, 0, 0); }
            if (d.sig == GenSig) mult *= 0.2;                                   // 👾 보호막 생성기 — 다시 생겨도 파밍이 안 되게 (GPT)
            mult *= TraitMult(d);                                               // 🪐 월면 금고 ×3 · 탐사차 ×5 · 혜성 ×4 · 대적점 안 ×2
            double v = Types[d.k].val * ValMult * mult * vacMul;
            if (d.att == Att.Gold) { v *= 3; if (r.goldN < 3) { r.goldN++; S.freeTix++; Emit(SwEv.Pop, d.x, d.y - 14, 0, 4, Loc.T("황금! 공짜 복권 +1")); } }   // 🎟 09-27 사장님 「공짜 복권을 주는 게 낫다」 — 전엔 살 수 있는 장수만 늘었다
            if (d.att == Att.Rock)
            {
                if (Rnd() < 0.4) { S.keys++; Emit(SwEv.Pop, d.x, d.y - 14, 0, 5, Loc.T("코어 +1!")); AddNews(null, Loc.T("떠돌이 소행성 속에서 이상한 코어가 나왔다"), Loc.T("청소선이 부순 소행성 속에서 반짝이는 금속 조각이 발견됐다. 케슬러 금융은 「우리 것이 아니다」라고 했다.")); }
                else { double cash = ShopBase * 0.4; S.cash += cash; Audit("direct_drop", cash); Emit(SwEv.Pop, d.x, d.y - 14, 0, 4, Loc.T("오르브 뭉치 +") + Math.Round(cash).ToString("N0")); }
            }
            if (d.att == Att.Pouch) v *= PouchK;                                // 💰 09-27 「다른 것도 의미 있게」 — 돈 주머니 ×2 → ×2.5 · 늘 숫자가 뜬다
            if (src == 1) v *= DroneMag * DroneValK;
            if (src == 2 && redBlast) v *= RedBlastVal;                        // 💥 09-27 사장님 「폭발 잔해가 의미가 없다」 — 빨간 폭발에 휩쓸린 것은 값 ×1.5
            { double cm = Math.Min(r.chain, 200 + Part("combo")) / 200.0;          // 잇달아 부수면 값이 더 붙는다 (최대 ×2 · 어떤 무기든)
              if (!r.clean && cm > 0) { r.chainBank += v * cm * BotEarn; r.chainX = d.x; r.chainY = d.y; }   // 💰 09-27 사장님 「연쇄 끝나면 돈을 파파팍」 — 보너스 합계만 세어 두었다가 연쇄가 끝날 때 보여 준다 (돈은 바로 들어간다 · 경제 그대로)
              v *= 1 + cm; }
            if (d.convoy && d.k == Vault) v *= ConvoyVaultK;
            v *= VaultK(d);                                                     // 🪙 10-26 2배 넘는 금고 몫은 값으로 (PickType)
            if (d.convoy && Part("foresee") > 0) v *= 1.3;                      // 📡 사건 예보기
            if (Lv("e_brink") > 0 && r.fuel > 0 && r.fuel <= 2 + Lv("e_brink") && d.sig != GateSig) { v *= 2; if (!r.brinkSaid) { r.brinkSaid = true; Emit(SwEv.Pop, EX, EY - 140, 0, 4, Loc.T("벼랑 끝! 값 ×2")); } }   // 🔥 벼랑 끝
            if (d.bounty) { d.bounty = false; r.bountyDone = true; double pay = Math.Max(v * 20, (r.earnClaw + r.earnDrone + r.earnBlast) * (0.15 + 0.1 * (Lv("e_bounty") - 1))); v += pay; Emit(SwEv.Pop, d.x, d.y - 20, 0, 4, Loc.T("현상금 +") + KFmt(pay)); }   // 🎯 현상금
            if (d.gm > 0 && src == 0 && Lv("mg_gold") > 0) { v *= 1 + Lv("mg_gold"); Emit(SwEv.Pop, d.x, d.y - 24, 0, 4, Loc.T("회수 ×") + (1 + Lv("mg_gold"))); }   // 🔫 회수 표식
            v = MarkVal(d, v);                                                  // 🔩 현상금 수첩 · 표식 잔해 값
            Pay(d, src, v, d.x, d.y, true);
            if (d.convoy && d.k == Vault && v * BotEarn >= 1) Emit(SwEv.Pop, d.x, d.y - 14, 0, 4, Loc.T("호송 금고 +") + KFmt(v));
            if (d.att == Att.Pouch && v * BotEarn >= 1) Emit(SwEv.Pop, d.x, d.y - 14, 0, 0, Loc.T("금고 상자 +") + KFmt(v));
            Emit(SwEv.Broke, d.x, d.y, d.id + 1, d.k * 100 + (int)d.att);   // v = 잔해 번호 + 1 (화면이 탄 닿을 때까지 그림을 남기는 데 씀 · 11-10)
            if (d.k == Fuel && AddFuel(3) > 0) Emit(SwEv.Pop, d.x, d.y, 0, 1, Loc.T("연료 +3초"));
            if (d.k == Tank && r.pend.Count < PendCap && (!redBlast || redGen < RedGenMax)) r.pend.Add(new Blast { x = d.x, y = d.y, t = 0.05, R = d.sig == 15 ? TankR * CloudTankK : TankR, red = true, gen = redBlast ? redGen + 1 : 1 });   // 💥 09-27 사장님 「빨간 폭탄 안 터지는 것도 있나?」 — 연쇄 한도(지구 40)를 넘으면 조용히 안 터졌다. 이제 늘 (렉 막는 건 대기 폭발 수로)
            switch (d.att)
            {
                case Att.FuelPod: if (AddFuel(2) > 0) Emit(SwEv.Pop, d.x, d.y - 10, 0, 1, Loc.T("연료 +2초")); break;
                case Att.Det: if (r.pend.Count < PendCap && (!redBlast || redGen < RedGenMax)) r.pend.Add(new Blast { x = d.x, y = d.y, t = 0.07, R = DetR, red = true, gen = redBlast ? redGen + 1 : 1 }); break;
                case Att.Ice: for (int i = 0; i < 4; i++) SpawnFree(Chip, d.x, d.y, Rnd(-90, 90), Rnd(-90, 90), 1.2); break;
                case Att.Magnet:
                    Emit(SwEv.Ring, d.x, d.y, 90 * RadK, 2);
                    foreach (var q in r.junk) if (!q.dead && q.k == Chip) { double dx = d.x - q.x, dy = d.y - q.y; if (dx * dx + dy * dy < 8100 * MapK) { q.free = true; q.vx = dx * 2.2; q.vy = dy * 2.2; q.capT = 1; } }
                    break;
                case Att.Beacon: r.rushT = 3 + 2 * Lv("d_sig"); r.rushX = d.x; r.rushY = d.y; Emit(SwEv.Ring, d.x, d.y, 40, 2); break;
            }
            TraitOnKill(d);                                                     // 🪐 위성 줄 · 결정 공명 · 금고 · 얼음 · 혜성
        }

        // 연료는 탱크를 넘지 않고, 드롭 · 보급 · 잔열을 합쳐 한 판에 탱크의 35%까지 — 판이 끝없이 길어지지 않게
    }
}
