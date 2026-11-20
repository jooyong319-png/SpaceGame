using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 🛰 행성 관문 · 행성 허가 (09-28 나눔)
    public sealed partial class SweepSim
    {
        // ───────────────────────── 🛰 행성 관문 (09-26 사장님 「엄청 안 부서지는 무언가를 두고 그걸 레벨 디자인으로」 · 시안 HTSncyfVCbLX9kZiSBaGwo)
        public static readonly string[] GateNames = { Loc.T("폐우주정거장"), Loc.T("달 착륙선 잔해"), Loc.T("궤도 엘리베이터"), Loc.T("소행성 채굴기"), Loc.T("케레스 채굴 거점"), Loc.T("두 동강 난 화물선"), Loc.T("얼음 시추선 잔해"), Loc.T("얼음 요새"), Loc.T("메탄 정제 플랫폼"), Loc.T("탐사 모선"), Loc.T("폭풍 관측소"), Loc.T("명왕성 탐사선"), Loc.T("혜성 채굴 기지"), Loc.T("보이저 탐사선") };   // 항로 순위 0~13 (성간은 끝) · 11-14 케레스 · 유로파 · 타이탄 관문 끼움
        public const int GateSig = 100;                                          // 관문 잔해 표시 (Junk.sig)
        public const double GateVis = 1.7;                                      // 🛰 관문 그림 배율 — 판정 반지름도 같이 (10-25 사장님 「보스 타격 범위가 안 맞네」 · 그림만 1.7배였다)
        public const double GateHitR = 2.1;                                      // 판정은 그림 몸통에 맞춰 — 1.7배로는 몸통 가장자리가 남았다 (관문 그림은 둘레 빈칸이 다른 잔해보다 적다)
        public static double SigVis(int sig) => sig == GenSig ? 1.5 : sig == 2 ? 1.9 : sig == 3 || sig == 6 ? 1.5 : sig == 9 ? 0.7 : 1;   // 🪐 월면 금고 · 탐사차 · 얼음 덩이는 크게, 혜성 머리는 작게 — 그림 · 판정 같이 (10-26 사장님 결정 4A · 전엔 그림만)
        public static double Rad(Junk d) => Types[d.k].r * JunkK * (d.sig == GateSig ? GateHitR * GateSz : SigVis(d.sig));   // 🗺 11-13 JunkK — 맵이 넓어지면 잔해도 (판정 · 그림 같이)
        public const double GateK = 25;                                          // 관문 체력 = 큰 잔해 × GateK 와 한 판 피해 × GateRuns 중 큰 쪽 (첫 관문은 GateK0 · GateRuns0) · 11-09 옛 주석 「× 60」을 고침
        public int Frontier => ZoneOpen;                                         // 가장 먼 열린 행성의 순위
        public bool AbyssRun => M.endless && R != null && R.abyss && !R.clean && !R.over;   // 🕳 11-10 무한 궤도 5층마다 심연 관문
        public bool HasGate => AbyssRun || Rank + 1 < OrbitOrder.Length && !M.endless;  // 카이퍼 · 무한 궤도는 관문 없음
        public int GateBill => 1;   /* 🧾 11-19 지구 관문을 여는 할부 차수 (전: 행성 순위 + 1 장) */                                     // 🛰 09-27 관문은 그 차례 청구서를 갚아야 나타난다 (행성 하나 ≈ 청구서 한 장 · 뒤쪽 관문이 줄줄이 깨지던 것)
        public static bool GateBillShield = true;                               // 🚀 11-13 사장님 「청구서로 막으면 재밌을지 고민」 — 끄면 청구서 방어막 없음 · 🧾 11-19 할부 6장 뒤로 방어막은 늘 없음 (이 값은 설정 화면 자리만)
        /// <summary>🧾 11-19 AUTO 조종 · 봇 힌트 — 최전선 관문을 지금 노릴 만한가 (방어막이 하던 「아직 때가 아님」 몫). 지난 판 주포 피해로 한 판에 깰 수 있거나 · 균열이 시작됐거나 · 지나온 관문</summary>
        public bool GateWorth => !HasGate || AbyssRun || Rank < Frontier || LastRun == null || LastRun.dmgBy == null || LastRun.dmgBy[0] * GateWorthK >= (GateMulti ? GateMax1 : GateMax) || S.gateFails >= GateCrackAfter;
        public static double GateWorthK = 0.9;
        public static Func<SweepSim, bool> GateHold;                           // 🧪 11-19 봇 관문 체력 맞춤 전용 (게임에선 늘 null)
        public bool GateReady => HasGate && (GateHold == null || AbyssRun || !GateHold(this)) && !EarthPermitLock && (AbyssRun || Rank <= Frontier);   // 최전선 너머 관문은 없음 (시험 저장처럼 열린 비트가 끊긴 경우 · 전엔 방어막이 막았다) · 🧾 11-19 할부 6장 — 관문은 길막 보스 · 청구서 방어막 없음 (전: S.bill >= GateBill) · 지구 관문만 할부 1차 뒤
        /// <summary>🧾 11-19 지구 관문은 할부 1차를 내야 열린다 (지구 단계 주포 피해가 판마다 거의 그대로라 체력으로는 시점을 못 맞춤 · 전 연료비 6.5분 → 1차 약 10분)</summary>
        public bool EarthPermitLock => !M.endless && !M.cleanReady && Rank == 0 && Frontier == 0 && S.bill < 1;
        public string GateName => AbyssRun ? Loc.T("심연 관문 ") + (M.abyssN + 1) : HasGate ? GateNames[Rank] : "";
        public string NextName => AbyssRun ? Loc.T("코어 +2 · 유지비 한 번 면제") : HasGate ? Orbits[OrbitOrder[Rank + 1]].name : "";
        // Calibrated against fixed per-region builds (tools/pacing progression-bench).
        // Campaign bosses do not grow because the player upgraded before seeing them.
        // 11-18 B 지구 · 달 · 화성 관문 150 · 250 · 9000 → 30 · 14 · 1500 — 형태 전 빔(한 방 1.3~1.5)으로 한 판에 깨는 체력 · 화성 관문은 형태 뒤 몇 판 (봇은 지난 판 주포 피해로 깰 수 있을 때만 노림)
        public static double PassedGateK = 0.2;   // 11-18 E 지나온 관문 체력 배수 (유로파 관문 순위 6부터)
        public const int PassedGateFrom = 6;
        // 11-18 D · E 소행성대 9만 → 6만 · 유로파~계면 27.4만 · 30만 · 200만 · 250만 · 1200만 · 2000만 · 2억 · 5억 → 500만 · 300만 · 700만 · 2000만 · 3000만 · 6000만 · 2.5억 · 4억 — 행성마다 체류 7~9분 (유로파 1.9 · 토성 2.5분처럼 스치던 것) · 지나온 관문 20% · 관문 균열과 짝 (봇 20씨앗 완납 120분)
        // 11-18 F 토성 300만 → 600만 · 타이탄 700만 → 600만 · 카이퍼 6000만 → 1억 · 오르트 2.5억 → 3억 (토성 3.3 · 카이퍼 5.9분 체류 · 긴 체류 뒤 다음 관문을 스치는 교대 현상이 있어 다음 관문도 같이)
        public static int GateCrackAfter = 4;   /* 🧾 11-19 2 → 4 (못 깬 판을 방어막이 풀린 뒤가 아니라 도착부터 셈) */ public static double GateCrackK = 0.75;   // 11-18 E 관문 균열 (SweepSim.Weapons.cs 판 끝) · 3판 뒤 15% 는 약한 형태(작살 · 전기 · 레이저)가 후반 관문에 오래 막혀 bal 10 끝 156~165분 → 2판 뒤 25% 로 116~146분
        // 🧾 11-19 할부 6장 — 방어막이 맞추던 시점을 체력으로: 달 14 → 70 · 화성 1500 → 14700 · 소행성대 6만 → 10만 · 케레스 20만 → 30만 · 목성 25만 → 40만 · 유로파부터는 그대로 · 균열 2 → 4판 (봇 bal 20 행성 도착이 11-18 과 1~7분 안)
        public static readonly double[] CampaignGateHp = { 30, 70, 14700, 100000, 300000, 400000, 5000000, 6000000, 6000000, 20000000, 30000000, 100000000, 300000000, 400000000 };   // 🛰 11-14 해왕성 600만 → 1200만 · 계면 2.5억 → 5억 (화력/관문 23 · 80 이라 그 판에 바로 깨짐 · 더 올리면 벽: 6000만 · 20억은 완납 못 하는 씨앗 생김)   // 🪐 11-14 행성 15 — 케레스 20만 · 유로파 27.4만 · 타이탄 200만 (앞뒤 관문 사이에서 · 케레스 · 타이탄은 봇 planet 8 에서 도착 판에 바로 깨져 올림)   // 🛰 11-13 (2) 스킬 세분화(95fcc03) 뒤 천왕성부터 다시 — 뒤 관문 35만~50만은 청구서만 갚으면 그 판에 바로 깨져(관문막힘 0~1판 · 화력/관문 12~147) 뒤 행성이 5판 미만 · 완납 108분. 천왕성 250만 · 해왕성 600만 · 카이퍼 2000만 · 오르트 2억 · 계면 2.5억으로 「그 행성 몫을 사야 간신히」(봇 planet 8: 관문막힘 3~5판 · 화력/관문 0.3~0.6). 계면은 더 올리면 12장을 계면에서 다 갚아 성간을 못 봄 · 지구~토성은 그대로(막힘 2~7판으로 이미 맞음) · 전 { 150, 250, 9000, 90000, 250000, 300000, 350000, 400000, 400000, 450000, 500000 }   // 🛰 11-13 칸 값 재조정 뒤 최소 조정 (pacing probe · planet): 화성~목성은 그 행성 다 산 화력 기준으로 올림 (전 1800 · 6500 · 28000 은 화력의 1/10~1/50 이라 한 판에 깸) · 지구 · 달은 낮춤 (판마다 다시 깨느라 달에 머물 시간이 없었음) · 토성부터는 완만하게 (뒤 행성은 화력이 행성당 ×1.3~2 만 커서 가파르면 지나온 관문만 깨다 판이 끝나는 벽) · 전 { 300, 400, 1800, 6500, 28000, 45000, 55000, 105000, 120000, 145000, 170000 }
        public int GateMax
        {
            get
            {
                if (!AbyssRun && Rank != Frontier) return (int)Math.Max(1, Math.Round(CampaignGateHp[Math.Min(Rank, CampaignGateHp.Length - 1)] * (Rank >= PassedGateFrom ? PassedGateK : 1)));   // 🚀 지나온 관문 — 저장 안 함 · 11-18 E 유로파 관문부터 체력 표의 20% (전: 그대로 · 소행성대~목성은 그대로 두어 B · C 흐름 유지 · 후반 관문을 올리면 매 출동이 지나온 관문에서 시간을 먹어 최전선에 못 닿음 · 설계 §6.4 「재방문 통과는 초반의 20% 이하」)
                double want = GateHpNow;
                if (S.gateBalanceVersion < 1)
                {
                    S.gateMax = S.gateMax > 0 ? Math.Min(S.gateMax, want) : want;
                    S.gateLines = 0; S.gateBalanceVersion = 1;
                }
                if (S.gateBalanceVersion < 3) { S.gateMax = want; S.gateLines = 0; S.gateBalanceVersion = 3; }   // 🛰 11-13 관문표 바뀜 — 최전선 관문을 새 표로 (버전 2 = 첫 재조정 · 3 = 천왕성부터 가파르게)
                if (S.gateMax <= 0) S.gateMax = want;
                return (int)Math.Min(2e9, Math.Round(S.gateMax));
            }
        }
        double GateHpNow => AbyssRun ? Math.Max(Types[Big].hp * HpMul * GateK, GateShotDmg * FuelMax / Gap * GateRuns) : CampaignGateHp[Math.Min(Rank, CampaignGateHp.Length - 1)];
        // 🛰 09-28 사장님 「초반 절대 못 깬다 — 위력 3만 찍어도 지구→달 관문을 부수게」: 지구 관문은 큰 잔해 × 7.5 (≈300) · 한 판 빔 피해의 120%.
        //    전엔 × 10 (≈405) 이라 한 방 4로 한 판(빔 60방 = 240) 안에 못 깼다 — 못 깨면 다음 판에 다시 가득 찬다.
        public const double GateK0 = 7.5, GateRuns0 = 1.2;   // 09-28 사장님 「아슬아슬하게 — 300까지」: ≈100 → ≈300 (위력 3 = 한 방 4, 자동 빔만으론 한 판 240 — 눌러 줘야 깬다)
        public double GateShotDmg => ShipGateK * Pow * (1 + Crit * (CritX - 1)) * (1 + 0.1 * Lv("c_double") + Part("dbl"));   // 🛰 처음 뜰 때 「지금 한 판 피해 × GateRuns」로 정한다 (11-09 옛 주석 × 6 을 고침)
        public const double GateRuns = 4;                                     // 👾 11-10 사장님 「관문 체력 대폭 늘리고」 — 1.6 → 4 (주포 한 판 피해 × 4 · HP 바 줄 수도 그만큼)
        /// <summary>👾 11-10 HP 바 줄 수 — 줄 하나 = 주포 세 방 · 관문이 뜰 때 정해 판을 넘어 그대로</summary>
        public int GateLines { get { if (!AbyssRun && Rank != Frontier) return (int)Math.Max(1, Math.Min(999, Math.Ceiling(GateMax / Math.Max(1e-9, GateShotDmg * 3)))); if (S.gateLines <= 0 || S.gateLinesV != 3) { S.gateLinesV = 3; S.gateLines = (int)Math.Max(1, Math.Min(999, Math.Ceiling(GateMax / Math.Max(1e-9, GateShotDmg * 3)))); } return S.gateLines; } }   // 11-10 사장님 「한 대에 한 줄씩 닳는다 · 던파처럼」 — 줄 하나 = 주포 세 방 (전: 0.5초치 = 거의 한 방)
        public Junk GateJunk { get { if (R == null) return null; foreach (var d in R.junk) if (d.sig == GateSig && !d.dead) return d; return null; } }
        public double GateLeft { get { if (GateMulti) return GateLeft3; var g = GateJunk; return g != null ? Math.Max(0, (double)g.hp / Math.Max(1, g.max)) : S.gateFrac; } }
        public int TileCap => 3 + ZoneOpen;                                      // 🛰 행성 한도 — 지구 한 줄 세 칸, 관문 하나마다 한 칸 더
        public bool CapLocked(int i)
        {
            var n = Nodes[i]; if (n.id.StartsWith("p_") || M.endless) return false;
            return ProgressionLocked(i);
        }
        void SpawnGate()
        {
            if (!HasGate || R.clean) return;                                     // 🚀 11-13 모든 행성에 관문 (전: 가장 먼 행성에서만)
            if (AbyssRun) { S.gateMax = 0; S.gateLines = 0; }                   // 🕳 체력은 이 출동 시점 화력으로 (GPT)
            var o = Orbits[S.orbit];
            if (GateMulti) { SpawnGates3(o); return; }                           // 👾 11-10 해왕성부터 관문 셋
            var g = Spawn(Big, Rnd(0, Math.PI * 2), (o.bi + Bo) / 2, Att.None, false, 0.35);
            g.sig = GateSig; g.fade = 1;
            if (!GateReady) { g.max = g.hp = 1; return; }                          // 🛡 09-27 사장님 「보스가 없는데?」 — 차례 청구서 전엔 방어막 (보이기만 · 안 깨진다 · 체력은 풀릴 때 정한다)
            g.max = Math.Max(1, GateMax); g.hp = Math.Max(1, (int)Math.Round(g.max * Math.Max(0.02, Rank<Frontier?1:S.gateFrac)));
            _ = GateLines;                                                      // 👾 줄 수를 관문이 뜰 때 정해 저장 (화면 없는 봇도 같게 · GPT)
        }
        public void DebugHit(Junk d, int dmg) => Hit(d, dmg, 0, true);             // 시험용
        public void DebugBlast(double x, double y) { for (int i = 0; i < 40; i++) DoBlast(x, y, 80); }   // 시험용
        public void DebugKill(Junk d) => Kill(d, 0, 1);                                   // 시험용
        /// <summary>📰 10-19 신문 조사 — 받침이 있으면 「이」 없으면 「가」 (「보이저 탐사선이(가)」가 그대로 나왔다)</summary>
        static string Ga(string w) { if (string.IsNullOrEmpty(w)) return "가"; char c = w[w.Length - 1]; return c < 0xAC00 || c > 0xD7A3 || (c - 0xAC00) % 28 == 0 ? "가" : "이"; }
        /// <summary>📰 영어 — 모음으로 시작하는 이름 앞이면 「issued a」 → 「issued an」</summary>
        static string AnFix(string lead, string name) => Loc.En && !string.IsNullOrEmpty(name) && "AEIOU".IndexOf(char.ToUpperInvariant(name[0])) >= 0 && lead.EndsWith(" a ") ? lead.Substring(0, lead.Length - 2) + "an " : lead;
        public void DebugHole(double x, double y) { R.ax = x; R.ay = y; OpenHole(); }   // 시험용 — 그 자리에 블랙홀 (11-09 스킬 미리보기 촬영)
        public void DebugEvent(int ev) => FireEvent(ev);                                   // 시험용 — 사건 바로 (호송대 · 연료선 캡처)
        public void DebugStrike(double ax, double ay) { R.ax = ax; R.ay = ay; Strike(); }   // 시험용 — 조준점에 주 무기 한 발 (작살선 캡처)
        public bool DebugBreakGate() { var g = GateJunk; if (g == null) return false; g.hp = 0; Kill(g, 0, 1); return true; }   // 시험용
        void GateHit(Junk d)
        {   // 칠 때마다 가끔 비싼 파편이 떨어진다 — 관문을 치는 판도 손해만은 아니게
            if (Rnd() < 0.25) SpawnFree(Rnd() < 0.75 ? Chip : Rnd() < 0.7 ? Sat : Vault, d.x, d.y, Rnd(-120, 120), Rnd(-90, 90), 2.4);
        }
        public bool SignHire() { if (S.hired) return false; S.hired = true; S.freeTix += 3; return true; }   // 🎟 계약 사은품 = 공짜 복권 세 장 (11-07 주식 끔 · 11-09 주식 코드 덜어냄)
        public const double LegTravel = 0.6;                                     // 🚀 다음 행성으로 가는 시간 (연료 · 전투 멈춤)
        public static int GateCores = 2;   // 🔧 11-15 관문 첫 돌파 코어 1 → 2 (도착 쪽 코어 +1 을 이리로 합침 · 부품은 하나)
        void GateBroken(Junk d)
        {
            if (AbyssRun) { AbyssCleared(d); return; }
            GearTryRunDrop(GearGateDrop);
            int next = OrbitOrder[Rank + 1];
            Emit(SwEv.GateDie, d.x, d.y, GateMulti ? d.grp : 0, 1, null, d.rot);           // 💥 11-10 관문 파괴 손맛 (마지막 관문 · k 1)
            if (Rank == Frontier)
            {   // 처음 깬 관문 — 보상 · 다음 행성 영구 개방 (다시 깬 관문은 통과만 · 반복 보상으로 경제가 깨지지 않게)
                Mark("first_gate");                                             // 📍 진행 기록
                S.gateFrac = 1; S.gateMax = 0; S.gateLines = 0; S.gateDown = 0; S.gateDownAt = -1; S.keys += GateCores; S.gateStage = true; S.gateFails = 0;
                QueueSalvage();
                if (S.gearV > 0) GearReward(1, -1, "gear_gate");
                if (PlanetNode[next] != null) { int pn = NodeIx[PlanetNode[next]]; if (S.lv[pn] <= 0) S.lv[pn] = 1; }
                PlanetOpen(next);
                GearLateMainSupply(next);
                if (S.gearV > 0) GearOpenChoice();
                Emit(SwEv.Pop, d.x, d.y - 30, 0, 6, Loc.T("🛰 관문 붕괴! ") + Orbits[next].name + Loc.T(" 개방 · 코어 +2 · 인양품 +1"));
                Emit(SwEv.Act, 0, 0, 1, 0, GateName + Loc.T(" 붕괴 · ") + Orbits[next].name + Loc.T(" 개방"));
            }
            else Emit(SwEv.Pop, d.x, d.y - 30, 0, 5, Loc.T("관문 돌파 · ") + Orbits[next].name);
            R.legNext = next; R.legT = LegTravel;                               // 🚀 판 안에서 다음 행성으로 (틱 경계에서 갈아탐)
        }
        /// <summary>🚀 11-13 다음 행성 도착 — 잔해 · 탄 · 폭발 정리 · 그 행성 잔해와 관문 (판 벌이 · 연료 · 성장은 그대로)</summary>
        void DoLeg()
        {
            var r = R; int next = r.legNext; r.legNext = -1; r.legT = 0;
            foreach (var d in r.junk) d.dead = true;
            r.junk.Clear(); r.packed.Clear(); r.pend.Clear(); r.orbs.Clear(); r.missiles.Clear(); r.mines.Clear(); r.holos.Clear();
            r.holding = false; r.passDown = 0;
            Array.Clear(r.chan,0,r.chan.Length);Array.Clear(r.chanNext,0,r.chanNext.Length);
            r.sigKills.Clear();r.comet=null;r.roverUp=false;r.gustLeft=0;r.knotLeft=r.revWarn=r.revLeft=r.calLeft=r.calHold=0;
            r.bountyJ=null;r.bountyDone=false;r.stormT=0;r.stormLeft=0;r.stormX=-1;
            r.lzBeam=r.lzLinger=r.lzLTick=0;
            S.orbit = next; r.reachRank = Math.Max(r.reachRank, Rank);
            VoyageArrival(Rank);Audit("voyage_leg",0,"rank="+Rank);
            TraitStart();
            while (Alive() < JunkTarget) Spawn(-1, -1, -1, null, false);
            foreach (var d in r.junk) d.fade = 1;
            SpawnGate();
            if (Rank == Frontier) { r.frontAt = r.t; foreach (var g in r.junk) if (g.sig == GateSig && !g.dead && GateReady) r.gateStartHp += g.hp; }   // 최전선 도착 시각 (봇 진단)
            Emit(SwEv.Leg, 0, 0, next);
            Emit(SwEv.Pop, EX, EY - 150, 0, 6, Orbits[next].name + Loc.T(" 도착"));
        }

        void PlanetBought(int i) { PlanetOpen(i); S.orbit = i; RollContract(); Preview(); }
        /// <summary>🚀 11-13 행성 영구 개방 (판 도중에도 부를 수 있게 Preview 를 뺐다)</summary>
        void PlanetOpen(int i)
        {
            Mark("planet_" + i);                                                // 📍 진행 기록
            S.planets |= 1 << i;
            // 🎬 막 전환 (09-24 레벨 설계) — 목성 = 2막 외행성 · 해왕성 = 3막 심우주
            if (i == OJupiter) { Emit(SwEv.Act, 0, 0, 2, 0, Loc.T("2막 · 외행성")); AddNews(null, Loc.T("외행성 면허 발급 — 청소선, 목성 너머로"), Loc.T("궤도청이 외행성 청소 면허를 내줬다. 정비고 바깥 고리가 열렸다는 소문이다.")); }
            if (i == ONeptune) { Emit(SwEv.Act, 0, 0, 3, 0, Loc.T("3막 · 심우주")); AddNews(null, Loc.T("심우주 진입 — 해왕성 궤도에 민간 청소선"), Loc.T("태양이 점처럼 보이는 곳까지 왔다. 마지막 청구서가 기다린다.")); }
            AddNews(null, Orbits[i].name + Loc.T(" 청소 허가 — 민간 청소선 첫 진입"), AnFix(Loc.T("케슬러 금융이 "), Orbits[i].name) + Orbits[i].name + Loc.T(" 궤도 청소 허가증을 내줬다. ") + Orbits[i].desc + Loc.T(". 값은 지구의 ") + PlanetMulOf(i).ToString("N0") + Loc.T("배라고 한다."));
        }
    }
}
