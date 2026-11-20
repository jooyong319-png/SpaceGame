using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        readonly List<(double x, double y)> shardQ = new List<(double x, double y)>();
        public static double VolleyGateK = 0.35;                                // 전탄 발사 중 관문이 받는 피해 배수
        public static long DbgHits, DbgOneShot, DbgKills;                      // 📊 봇 진단 (tools/pacing econ) — 맞은 수 · 한 방 · 부서진 수
        bool boltNow;                                                          // 🔗 지금 맞히는 것이 전기 구체 번개
        void Hit(Junk d, int dmg, int src, bool spread)
        {
            if (d.dead) return;
            if (d.att == Att.Armor && src == 0 && !pierce && Part("pierce") <= 0) dmg = Math.Min(dmg, 1);   // 🔩 장갑 관통탄
            if (d.frz > 0) dmg = (int)Math.Min(DmgCap, Math.Round(dmg * FrzMul));      // 언 것은 두 배 · 뒤의 정조준 ×2 까지 int 안
            if (src == 0 && R != null && d.sig != GateSig)
            {
                double ax = d.x - R.ax, ay = d.y - R.ay, dd = ax * ax + ay * ay, rr = Rad(d) + 6;
                if (Part("snipe") > 0 && dd <= rr * rr) { dmg *= 2; if (R.t - snipeSaid > 0.6) { snipeSaid = R.t; Emit(SwEv.Pop, d.x, d.y - 16, 0, 4, Loc.T("정조준!")); } }                                 // 🔭 저격 조준기 — 한가운데
                if (dmgCat <= 0 && d.frz <= 0 && d.hp > dmg)   // ❄ 11-05 빙결 부품 (이번 방에 안 부서질 것만) — 배의 기본 공격만 · 이미 언 건 다시 안 얼림 · 최대 30% · 레이저선은 0.1초마다 맞혀 ¼
                { double ch = Math.Min(0.3, Part("chill")) * (Ship == LaserShip ? 0.25 : 1); if (ch > 0 && Rnd() < ch) { d.frz = 1.2; Emit(SwEv.Shatter, d.x, d.y, 0, 1); } }
                if (HasWeak(d)) { WeakPt(d, out double wx, out double wy); double ex = wx - R.ax, ey = wy - R.ay; if (ex * ex + ey * ey <= 10 * 10) { dmg = Math.Max(dmg, d.hp); Emit(SwEv.Pop, d.x, d.y - 18, 0, 4, Loc.T("약점!")); } }   // 🎯 약점 탐지기
            }
            if (src == 0 && R != null && MainChosen && !(d.sig == GateSig && !GateReady)) dmg = MainHitMod(d, dmg);
            dmg = MarkDmg(d, dmg);                                              // 🖱 11-13 표식 대상 ×MarkK
            if (R != null && (src == 0 && R.mainBoostT > 0 || R.volleyT > 0 && R.volleyBoost)) dmg = Math.Max(1, (int)Math.Round(dmg * (src == 0 && R.mainBoostT > 0 ? CalBoost : 1) * (R.volleyT > 0 && R.volleyBoost ? RevBoost : 1)));   // 🪐 성간 교정 · 태양권 반전 전탄   // 🔫 관문 공략 · 각성 충전 (주포 특화 형태)
            if (d.sig == GateSig && !GateReady) { if (Rnd() < 0.08) Emit(SwEv.Pop, d.x, d.y - 30, 0, 4, Loc.T("방어막 · 할부 1차 납부 뒤")); return; }   // 🛡 방어막
            if (d.sig == GateSig) { dmg = Math.Max(1, (int)Math.Round(dmg * SkCareGateK)); /* 🪨 11-15 정비 칸 늘어난 몫은 관문엔 빼기 */ if (src != 0) dmg = Math.Max(1, dmg / 6); if (GateBoost) dmg = Math.Max(1, (int)Math.Round(dmg * 1.5)); if (GatePatK != 1) dmg = Math.Max(1, (int)Math.Round(dmg * GatePatK));   /* 11-07 사장님 「보조 무기로 관문 깨기가 너무 쉬움」 — 1/3 → 1/6 (임시) */ if (R.volleyT > 0) dmg = Math.Max(1, (int)Math.Round(dmg * VolleyGateK));   /* 10-17 사장님 「전탄 발사 생기는 순간 보스 깨기가 정말 쉬워져」 */ if (Up(9) > 0) dmg = Math.Max(1, (int)Math.Round(dmg * (1 + 0.10 * Up(9)))); GateHit(d); }   // 🛰 연쇄 · 드론 · 폭발은 조금만
            if (d.sig != GateSig) R.dmgDone += Math.Min(dmg, Math.Max(0, d.hp));
            tallyGate = d.sig == GateSig; Tally(Math.Min(dmg, Math.Max(0, d.hp)), src);
            StopAdd(d, dmg);                                                    // ⏸ 11-18 시간 정지장 — 거품 안 피해 일부를 모음
            bool fresh = d.hp >= d.max; d.hp -= dmg; d.hit = 0.12; DbgHits++; if (fresh && d.hp <= 0) DbgOneShot++;   // 📊 봇 진단 — 단단함
            TraitOnHit(d);                                                      // 🪐 광맥 소행성
            if (d.att == Att.Ice && d.hp <= d.max - 2)
            {
                d.att = Att.None;
                for (int i = 0; i < 4; i++) SpawnFree(Chip, d.x, d.y, Rnd(-90, 90), Rnd(-90, 90), 1.2);
                Emit(SwEv.Shatter, d.x, d.y);
            }
            if (spread && d.att == Att.Cable)
                foreach (var l in new[] { d.link1, d.link2 }) if (l != null && !l.dead) Hit(l, Math.Max(1, dmg / 2), src, false);
            if (d.hp <= 0) { Kill(d, src, 1); if (src == 0 && MainChosen) { MainKill(); MgKill(d); } }   // 🔫 잔열 회수 · 각성 충전
        }

    }
}
