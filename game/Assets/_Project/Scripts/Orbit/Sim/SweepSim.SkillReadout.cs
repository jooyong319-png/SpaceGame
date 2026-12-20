using System;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        public static int EffectLevelAt(string id, int level) => OldMax40.TryGetValue(id, out int oldMax)
            ? (int)Math.Ceiling(level * (double)oldMax / Nodes[NodeIx[id]].max) : level;
        static readonly double[] salvageValueSteps = { 1.0, 1.15, 1.3, 1.5 };
        public static double SalvageValueAt(int level) => salvageValueSteps[Math.Max(0, Math.Min(3, level))];
        static string ReadoutText(string ko, string en) => Loc.En ? en : ko;
        public string SkillReadout(string id, int level)
        {
            if (!NodeIx.TryGetValue(id, out int index)) return null;
            int l = Math.Max(0, Math.Min(Nodes[index].max, level)), e = EffectLevelAt(id, l);
            string Percent(double value) => value.ToString("0.#") + "%";
            string Times(double value) => "×" + value.ToString("0.##");
            string Seconds(double value) => value.ToString("0.##") + ReadoutText("초", " s");
            string Range(double value) => ReadoutText("범위 ", "Range ") + value.ToString("0.#");
            if(id=="auto_speed")return ReadoutText("조준 속도 ", "Aim speed ")+Times(l>0?1.31:1);
            if(id=="auto_scan")return ReadoutText("탐색 간격 ", "Scan interval ")+Seconds(l>0?.6:.9);
            if(AutoParent(index)>=0)return l>0?ReadoutText("Auto 켜면 적용","Active with Auto"):ReadoutText("미구매","Not purchased");
            if (id == "o_density")
                return ReadoutText("잔해 ", "Debris ") + JunkTargetAtDensity(l) + ReadoutText("개", "")
                    + (l > 0 ? " (+" + Percent(l * DensityPercent) + ")" : "");
            if(id=="prep_runs")return ReadoutText("준비 출동 ","Preparation runs: ")+(GateWaitN+l)+ReadoutText("회"," runs");
            if(id=="boss_runs")return ReadoutText("보스 도전 ","Boss attempts: ")+(GateRunsN+l)+ReadoutText("회"," attempts");
            if(id=="v_volley")return l==0?ReadoutText("전탄 없음 · 보조 무기 2개 필요","No salvo; needs 2 support weapons"):ReadoutText("지속 ","Duration ")+Seconds(VolleyDur[l])+ReadoutText(" · 기본 충전 20%"," · starts 20% charged");
            if (id == "laser_cycle" || id == "cluster_cycle" || id == "rail_cycle")
            {
                int gun = id == "laser_cycle" ? 1 : id == "cluster_cycle" ? 6 : 7;
                double chance = ProcK * ProcBase[gun] * UpgradeProcScale(Lv(ProcUp[gun])) * CycleMultiplier(l);
                return ReadoutText("발동 확률 ", "Proc chance ") + Percent(100 * chance);
            }
            if (id == "laser_pair") return l == 0 ? ReadoutText("레이저 1줄기", "One beam") :
                ReadoutText("두 번째 레이저 피해 55%", "Second beam at 55% power");
            if(ExpandedSkills.TryGetValue(id,out var expanded) && id!="c_crit")
                return l==0?ReadoutText("미구매", "Not purchased"):id=="salvo_charge"?ReadoutText("전탄 충전량 +", "Salvo gain +")+(25*l)+"%":ReadoutText("효과 적용", "Effect active");
            switch (id)
            {
                case "fm_a": return ReadoutText("추가 미사일 ", "Extra missiles ") + l;
                case "fm_b": return ReadoutText("미사일 피해 ", "Missile damage ") + Times(1 + .15*l) + "\n" + ReadoutText("관문 피해 ", "Gate damage ") + Times((1+.15*l)*(1+.3*l));
                case "fm_c": return l == 0 ? ReadoutText("추가 폭발 없음", "No extra blast") : ReadoutText("추가 폭발: 0.25초 후", "Extra blast after 0.25 s") + "\n" + Range(16+6*l);
                case "fh_a": return ReadoutText("피해 감소 없는 튕김 ", "Bounces without damage loss ") + l + ReadoutText("회", "");
                case "fh_b": return ReadoutText("튕길 때 피해 감소 ", "Damage lost per bounce ") + Percent((1-HarpoonDecay)*100*(1-.25*l));
                case "fh_c": return ReadoutText("남은 표적 추가 공격 ", "Extra hits on surviving targets ") + l + ReadoutText("회", "");
                case "w_rail_a": return l == 0 ? ReadoutText("관통 1회", "One piercing pass") : ReadoutText("관통 후 돌아오며 추가 타격", "Return along the shot for another hit");
                case "w_laser_a": return l == 0 ? ReadoutText("기본 레이저", "Normal laser") : ReadoutText("폭 ×1.5 · 장갑 관통", "Width ×1.5 · pierces armor");
                case "w_mine_a": return l == 0 ? ReadoutText("기뢰 폭발만", "Mine explosions only") : ReadoutText("기뢰 2개씩 설치 · 전선 공격", "Paired mines with damaging wires");
                case "w_orb_a": return l == 0 ? ReadoutText("추가 폭발 없음", "No extra blasts") : ReadoutText("0.5초마다 확장 폭발 3회", "3 expanding blasts, 0.5 s apart");
                case "w_chain_a": return l == 0 ? ReadoutText("전격 각성 없음", "No Tesla awakening") : ReadoutText("전격 구체 3개 · 재사용 ", "3 orbs · cooldown ") + Seconds(StormInterval);
                case "w_frz_a": return l == 0 ? ReadoutText("각성 없음", "No awakening") : ReadoutText("최대 6개 동결", "Freeze up to 6 targets") + "\n" + ReadoutText("대상마다 얼음창 1발", "1 spear per target");
                case "w_clus_a": return l == 0 ? ReadoutText("각성 없음", "No awakening") : ReadoutText("게이지 충전 시 분열탄 4발", "Charged gauge: 4 cluster shells");
                case "fm_x": return l == 0 ? ReadoutText("각성 없음", "No awakening") : ReadoutText("게이지 충전 시 강화 사격 3회", "Charged gauge: 3 empowered volleys");
                case "fh_x": return l == 0 ? ReadoutText("각성 없음", "No awakening") : ReadoutText("게이지 충전 시 6곳 공격", "Charged gauge: strike 6 targets");
                case "c_pow": return ReadoutText("피해 ", "Damage ") + Times(PowerUpgradeAt(l));
                case "c_rad":
                    if (Ship == MissileShip) return Range(140 + 10 * e);
                    if (Ship == HarpoonShip) return ReadoutText("튕김 +", "Bounces +") + (int)(HarpoonPerLv * e);
                    return l == 0 ? ReadoutText("한 대상", "Single target") : Range(20 + 5 * e);
                case "moon_laser_power": return ReadoutText("레이저 피해 ", "Laser damage ") + Times(1 + .5 * l);
                case "moon_laser_width": return ReadoutText("레이저 폭 ", "Laser width ") + Times(1 + .4 * l);
                case "c_fuel": return ReadoutText("출동 연료 +", "Sortie fuel +") + Seconds(2 * l);
                case "d_fix":
                    double capacity = Math.Max(10, (PlanetFuel[Math.Min(Frontier, PlanetFuel.Length - 1)] + 2 * Lv("c_fuel")) * (1 + .05 * l) + Part("fuel"));
                    return ReadoutText("연료 용량 ", "Fuel capacity ") + capacity.ToString("0.#") + " (+" + Percent(5 * l) + ")";
                case "b_binary": return l == 0 ? ReadoutText("각성 선택", "Choose one") : ReadoutText("폭발 피해 +45% · 반경 +25%", "+45% blast damage, +25% radius");
                case "b_white": return l == 0 ? ReadoutText("각성 선택", "Choose one") : ReadoutText("관통 파편 최대 24발", "Up to 24 piercing shots");
                case "n_hyper": return l == 0 ? ReadoutText("각성 선택", "Choose one") : ReadoutText("출동당 최대 2회", "Twice per flight");
                case "n_sun": return l == 0 ? ReadoutText("각성 선택", "Choose one") : ReadoutText("출동 종료까지 유지", "Lasts until return");
                case "n_twin": return l == 0 ? ReadoutText("별 1개", "One star") : ReadoutText("서로 다른 위치에 별 2개", "Two stars at separate locations");
                case "n_seed": return l == 0 ? ReadoutText("별 생성 없음", "No stars") : ReadoutText("첫 별 ", "First star in ") + Seconds(FirstNovaDelay) + ReadoutText(" 후 · 이후 "," · every ") + Seconds(NovaCd);
                case "c_crit": return ReadoutText("치명 확률 ", "Critical chance ") + Percent(new[] { 0, 12, 24, 40 }[l]);
                case "c_double": return ReadoutText("추가 발사 ", "Extra shot ") + Percent(10 * e);
                case "c_spin": return ReadoutText("최대 연사 +", "Max fire rate +") + Percent(30 * l);
                case "d_n": return droneCountSteps[l] + ReadoutText("대", " drones");
                case "d_spd": return Seconds(Math.Max(.4, 1 - .1 * e)) + ReadoutText("마다 수집", " per collection");
                case "d_reach": return Range(80 + 15 * e);
                case "d_mag": return ReadoutText("수거 값 ", "Drone salvage ") + Times(droneValueSteps[l]);
                case "d_sig": return l == 0 ? ReadoutText("집결 없음", "No rally") : Seconds(3 + 2 * l);
                case "d_grade": return ReadoutText("드론 피해 ", "Drone damage ") + Times(1 + l) + "\n" + (l == 0 ? ReadoutText("약한 작은 잔해", "Weak small debris") : l == 1 ? ReadoutText("장갑·단단한 작은 잔해", "Armored/tough small debris") : ReadoutText("대형 잔해도 공격", "Also attacks large wrecks"));
                case "b_n": return ReadoutText("적중 시 ", "On hit ") + Percent(2 * l) + (l > 0 ? "\n" + ReadoutText("첫 발동: 8초 후 유효 적중 시", "First proc: eligible hit after 8 s") : "");
                case "c_find": return ReadoutText("보급선 ", "Supply pods: ") + l;
                case "b_pr": return Range(260 + 30 * e);
                case "b_cap": return (40 + 15 * e) + ReadoutText("개", " debris");
                case "b_pf": return ReadoutText("흡입력 ", "Pull force ") + Times(1 + .25 * e);
                case "b_br": return ReadoutText("폭발 범위 ", "Blast radius ") + Times(blastRadiusSteps[l]);
                case "b_chain": return ReadoutText("번짐 확률 ", "Chain chance ") + Percent(100 * Math.Min(.85, .3 + .07 * e));
                case "b_pack": return ReadoutText("흡수당 +", "Per debris +") + Percent(2 + 1.2 * e);
                case "auto_pilot": return l > 0 ? ReadoutText("자동 조준·공격 사용 가능", "Automatic aim and fire available") : ReadoutText("구매 전 · 수동 조작", "Not purchased · manual control");
                case "e_val": return ReadoutText("잔해 값 ", "Salvage value ") + Times(SalvageValueAt(l));
                case "e_vault": return ReadoutText("금고 출현 가중치 ", "Vault spawn weight ") + Times(1 + .5 * e);
                case "e_att": return ReadoutText("부착물 출현 가중치 ", "Attachment weight ") + Times(1 + .4 * e);
                case "e_tip": return ReadoutText("특종 확률 ", "Scoop chance ") + Percent(25 + 10 * l);
                case "e_save": return ReadoutText("보유금 이자 ", "Cash interest ") + Percent(2 * e);
                case "e_used": return ReadoutText("강화 가격 −", "Upgrade cost −") + Percent(10 * l);
                case "n_rate": return Seconds(Math.Max(3, NovaBaseCd - 1.0 * e)) + ReadoutText("마다 별 생성", " per star");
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
                return ReadoutText("공격 시 발동 ", "Proc per attack ") + Percent(l == 0 ? 0 : 100 * ProcK * ProcBase[weapon] * UpgradeProcScale(Lv(ProcUp[weapon])) * ExpandedProc(weapon))
                    + (weapon == TeslaCat && l > 0 ? ReadoutText(" · 최소 간격 ", " · min gap ") + Seconds(TeslaInterval) : "");
            int upgrade = Array.IndexOf(ProcUp, id);
            if (upgrade > 0)
            {
                string chance = ReadoutText("발동 ", "Proc ") + Percent(100 * ProcK * ProcBase[upgrade] * UpgradeProcScale(l) * ExpandedProc(upgrade));
                string effect = id == "w_laser_u" ? ReadoutText("레이저 폭 ", "Laser width ") + Times((l >= 1 ? 1.4 : 1) * (1 + .2 * l))
                    : id == "w_vac_u" ? ReadoutText("흡수 값 ", "Salvage ") + Times((l >= 2 ? 1.6 : 1.3) + .2 * l)
                    : id == "w_mine_u" ? ReadoutText("설치 한도 ", "Mine limit ") + (3 + (l >= 1 ? 2 : 0) + l)
                    : id == "w_chain_u" ? ReadoutText("번개 대상 ", "Zap targets ") + TeslaTargets(l)
                    : id == "w_frz_u" ? ReadoutText("빙결 ", "Freeze ") + Seconds(FrostHold + (l >= 1 ? .5 : 0) + .5 * l)
                    : id == "w_clus_u" ? ReadoutText("파편 +", "Fragments +") + (3 * l)
                    : id == "w_rail_u" ? ReadoutText("관통 거리 +", "Pierce reach +") + (120 * l)
                    : ReadoutText("폭발 반경 ", "Blast radius ") + Times((l >= 1 ? 1.3 : 1) * (1 + .15 * l));
                return chance + "\n" + effect + (l>0?"\n"+ReadoutText("발동 피해 ","Proc damage ")+Times(UpgradeDamageScale(l)):"");
            }
            int output = Array.IndexOf(OutputIds, id), market = Array.IndexOf(MarketIds, id);
            if (output >= 0) return ReadoutText("모든 무기 피해 ", "All weapon damage ") + Times(OutputSteps[output][l]);
            if (market >= 0) return ReadoutText("잔해 값 ", "Salvage value ") + Times(MarketSteps[market][l]);
            return null;
        }
    }
}
