using System;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        public static int EffectLevelAt(string id, int level) => OldMax40.TryGetValue(id, out int oldMax)
            ? (int)Math.Ceiling(level * (double)oldMax / Nodes[NodeIx[id]].max) : level;
        public static double SalvageValueAt(int level) => new[] { 1.0, 1.15, 1.3, 1.5 }[Math.Max(0, Math.Min(3, level))];
        static string ReadoutText(string ko, string en) => Loc.En ? en : ko;
        public string SkillReadout(string id, int level)
        {
            if (!NodeIx.TryGetValue(id, out int index)) return null;
            int l = Math.Max(0, Math.Min(Nodes[index].max, level)), e = EffectLevelAt(id, l);
            string Percent(double value) => value.ToString("0.#") + "%";
            string Times(double value) => "×" + value.ToString("0.##");
            string Seconds(double value) => value.ToString("0.##") + ReadoutText("초", " s");
            string Range(double value) => ReadoutText("범위 ", "Range ") + value.ToString("0.#");
            switch (id)
            {
                case "c_pow": return ReadoutText("피해 ", "Damage ") + Times(PowerUpgradeAt(l));
                case "c_rad":
                    if (Ship == MissileShip) return Range(140 + 10 * e);
                    if (Ship == HarpoonShip) return ReadoutText("튕김 +", "Bounces +") + (int)(HarpoonPerLv * e);
                    return l == 0 ? ReadoutText("한 대상", "Single target") : Range(20 + 5 * e);
                case "c_fuel": case "d_fix":
                    double capacity = Math.Max(10, PlanetFuel[Math.Min(Frontier, PlanetFuel.Length - 1)] * (1 + .05 * l) * (1 + .05 * Lv(id == "c_fuel" ? "d_fix" : "c_fuel")) + Part("fuel"));
                    return ReadoutText("연료 용량 ", "Fuel capacity ") + capacity.ToString("0.#") + " (+" + Percent(5 * l) + ")";
                case "n_seed": return l == 0 ? ReadoutText("별 생성 없음", "No stars") : ReadoutText("첫 별 12초 후 · 이후 ", "First star after 12 s; then every ") + Seconds(NovaCd);
                case "c_crit": return ReadoutText("치명 확률 ", "Critical chance ") + Percent(new[] { 0, 12, 24, 40 }[l]);
                case "c_double": return ReadoutText("추가 발사 ", "Extra shot ") + Percent(10 * e);
                case "c_spin": return ReadoutText("최대 연사 +", "Max fire rate +") + Percent(30 * l);
                case "d_n": return new[] { 0, 3, 6, 10 }[l] + ReadoutText("대", " drones");
                case "d_spd": return Seconds(Math.Max(.4, 1 - .1 * e)) + ReadoutText("마다 수집", " per collection");
                case "d_reach": return Range(80 + 15 * e);
                case "d_mag": return ReadoutText("수거 값 ", "Drone salvage ") + Times(new[] { 1.0, 1.5, 2, 3 }[l]);
                case "d_sig": return l == 0 ? ReadoutText("집결 없음", "No rally") : Seconds(3 + 2 * l);
                case "d_grade": return ReadoutText("드론 피해 ", "Drone damage ") + Times(1 + l);
                case "b_n": return ReadoutText("적중 시 ", "On hit ") + Percent(2 * l) + (l > 0 ? "\n" + ReadoutText("첫 발동: 8초 후 유효 적중 시", "First proc: eligible hit after 8 s") : "");
                case "c_find": return ReadoutText("보급선 ", "Supply pods: ") + l;
                case "b_pr": return Range(260 + 30 * e);
                case "b_cap": return (40 + 15 * e) + ReadoutText("개", " debris");
                case "b_pf": return ReadoutText("흡입력 ", "Pull force ") + Times(1 + .25 * e);
                case "b_br": return ReadoutText("폭발 범위 ", "Blast radius ") + Times(new[] { 1.0, 1.25, 1.5, 1.85 }[l]);
                case "b_chain": return ReadoutText("번짐 확률 ", "Chain chance ") + Percent(100 * Math.Min(.85, .3 + .07 * e));
                case "b_pack": return ReadoutText("흡수당 +", "Per debris +") + Percent(2 + 1.2 * e);
                case "e_val": return ReadoutText("잔해 값 ", "Salvage value ") + Times(SalvageValueAt(l));
                case "e_vault": return ReadoutText("금고 출현 가중치 ", "Vault spawn weight ") + Times(1 + .5 * e);
                case "e_att": return ReadoutText("부착물 출현 가중치 ", "Attachment weight ") + Times(1 + .4 * e);
                case "e_tip": return ReadoutText("특종 확률 ", "Scoop chance ") + Percent(25 + 10 * l);
                case "e_save": return ReadoutText("보유금 이자 ", "Cash interest ") + Percent(2 * e);
                case "e_used": return ReadoutText("강화 가격 −", "Upgrade cost −") + Percent(10 * l);
                case "n_rate": return Seconds(Math.Max(3, NovaBaseCd - 1.5 * e)) + ReadoutText("마다 별 생성", " per star");
                case "n_feed": return ReadoutText("흡수 범위 ", "Feeding radius ") + Times(1 + .2 * e);
                case "n_blast": return ReadoutText("폭발 범위·피해 ", "Blast radius/damage ") + Times(1 + .15 * e);
                case "h_gate1": return ReadoutText("관문 피해 +", "Gate damage +") + Percent(8 * l);
                case "m_bh": return ReadoutText("발동 +", "Proc +") + Percent(30 * l) + " · " + ReadoutText("범위 +", "radius +") + Percent(15 * l);
                case "z0_weak": case "z2_weak": return ReadoutText("약점 피해 ", "Weak-point damage ") + Times(EarthWeakK[l]);
                case "z1_weak": return ReadoutText("약점 피해 ", "Weak-point damage ") + Times(MoonWeakK[l]);
                case "z3_weak": case "z6_weak": case "z9_weak": case "z11_weak": return ReadoutText("약점 피해 ", "Weak-point damage ") + Times(LaterWeakK[l]);
                case "z1_vault": return ReadoutText("금고 값 ", "Vault value ") + Times(new[] { 1.0, 1.5, 2, 3 }[l]);
            }
            int weapon = Array.IndexOf(WeaponNode, id);
            if (weapon > 0)
                return ReadoutText("공격 시 발동 ", "Proc per attack ") + Percent(l == 0 ? 0 : 100 * ProcK * ProcBase[weapon] * (Lv(ProcUp[weapon]) >= 1 ? 1.5 : 1) * (Lv(ProcUp[weapon]) >= 3 ? 2 : 1));
            int upgrade = Array.IndexOf(ProcUp, id);
            if (upgrade > 0)
            {
                string chance = ReadoutText("발동 ", "Proc ") + Percent(100 * ProcK * ProcBase[upgrade] * (l >= 1 ? 1.5 : 1) * (l >= 3 ? 2 : 1));
                string effect = id == "w_laser_u" ? ReadoutText("반경 ", "Radius ") + Times((l >= 1 ? 1.4 : 1) * (1 + .2 * l))
                    : id == "w_vac_u" ? ReadoutText("흡수 값 ", "Salvage ") + Times((l >= 2 ? 1.6 : 1.3) + .2 * l)
                    : id == "w_mine_u" ? ReadoutText("설치 한도 ", "Mine limit ") + (3 + (l >= 1 ? 2 : 0) + l)
                    : id == "w_chain_u" ? ReadoutText("번개 대상 +", "Zap targets +") + l
                    : id == "w_frz_u" ? ReadoutText("빙결 ", "Freeze ") + Seconds(FrostHold + (l >= 1 ? .5 : 0) + .5 * l)
                    : id == "w_clus_u" ? ReadoutText("파편 +", "Fragments +") + (3 * l)
                    : id == "w_rail_u" ? ReadoutText("관통 거리 +", "Pierce reach +") + (120 * l)
                    : ReadoutText("폭발 반경 ", "Blast radius ") + Times((l >= 1 ? 1.3 : 1) * (1 + .15 * l));
                return chance + "\n" + effect + (l >= 3 ? "\n" + ReadoutText("발동 피해 ×2", "Proc damage ×2") : "");
            }
            int output = Array.IndexOf(OutputIds, id), market = Array.IndexOf(MarketIds, id);
            if (output >= 0) return ReadoutText("모든 무기 피해 ", "All weapon damage ") + Times(OutputSteps[output][l]);
            if (market >= 0) return ReadoutText("잔해 값 ", "Salvage value ") + Times(MarketSteps[market][l]);
            return null;
        }
    }
}
