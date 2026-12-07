namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        static string ReviewedDescription(string id)
        {
            if (id.EndsWith("_market")) return ReadoutText("부순 잔해의 판매 금액을 늘립니다. 다른 시세 강화와 함께 적용됩니다.", "Increase the sale value of destroyed debris. Stacks with other salvage-value upgrades.");
            if (id.EndsWith("_output")) return ReadoutText("주포·보조 무기·드론 등 청소 무기의 피해를 함께 늘립니다.", "Increase damage from the primary weapon, support weapons and drones.");
            string proc = ReadoutText("주포를 쏠 때 확률적으로 발동합니다. ", "Can trigger when the primary weapon fires. ");
            switch (id)
            {
                case "w_rail_u": return ReadoutText("발동률과 관통 거리가 늘어납니다. 2단계부터 연속으로 관통할 때마다 피해가 15% 커집니다. 3단계는 되돌아오는 추가 사격도 만듭니다.", "Increase proc chance and piercing reach. From stage 2, each successive target takes 15% more damage. Stage 3 also adds a returning shot.");
                case "w_orb_u": return ReadoutText("발동률과 폭발 범위가 늘어납니다. 2단계는 70% 피해의 포격 한 발을 추가하고, 3단계는 주변에 40% 피해의 작은 포격 네 발도 떨어뜨립니다.", "Increase proc chance and blast radius. Stage 2 adds one shell at 70% damage; stage 3 also adds four small surrounding shells at 40% damage.");
                case "z11_clean": return ReadoutText("화면의 일반 잔해를 모두 치우면 한 번만 10초 보너스 시간이 열립니다. 그동안 잔해 값이 두 배가 됩니다.", "Clear all ordinary debris on screen to trigger a one-time 10-second bonus period with double salvage value.");
                case "z8_pincer": return ReadoutText("드론 합체를 협공 방식으로 바꿉니다. 관문 양편에 있는 드론이 매초 드론 피해의 50%를 추가로 줍니다.", "Replace drone merging with a pincer attack. Drones on opposite sides of the gate add 50% drone damage once per second.");
                case "z2_ice": return ReadoutText("얼음 부착물이 있는 잔해를 직접 공격으로 한 번에 부숩니다. 얼음이 없는 잔해에는 적용되지 않습니다.", "Direct attacks destroy debris with an ice attachment in one hit. Does not affect debris without ice.");
                case "z4_link": return ReadoutText("연결된 잔해에도 피해가 전달됩니다. 케이블 연결은 원래 피해만큼, 탱크 연결은 원래 피해의 50%를 추가로 줍니다.", "Spread hits to linked debris: full damage through cables, or 50% through tank links.");
                case "z10_weak": return ReadoutText("태양권 계면 관문의 금판이 열릴 때 빔 주포로 맞히면 피해 50%가 한 번 반사됩니다. 빔 청소선 전용 효과입니다.", "Hit the heliopause gate's open gold panel with the beam primary to reflect 50% damage once. Requires the beam ship.");
                case "w_laser": return proc + ReadoutText("조준점에 레이저를 쏘아 0.7초 동안 태웁니다.", "Burn the aim point with a laser for 0.7 seconds.");
                case "w_vac": return proc + ReadoutText("조준점에 소용돌이를 만들어 작은 잔해를 끌어당깁니다. 삼킨 잔해는 추가 수입을 줍니다.", "Pull small debris into a vortex at the aim point. Swallowed debris grants extra income.");
                case "w_mine": return proc + ReadoutText("조준점에 기뢰를 설치합니다. 잔해가 접근하면 폭발하며, 기본 3개까지 유지됩니다.", "Place a mine at the aim point. It explodes near debris. Holds up to 3 mines before upgrades.");
                case "w_rail": return proc + ReadoutText("한 줄로 강한 관통 공격을 합니다. 장갑도 관통합니다.", "Fire a powerful piercing line that penetrates armor.");
                case "w_orb": return proc + ReadoutText("조준점에 포격을 표시하고 잠시 뒤 넓게 폭발합니다.", "Mark the aim point for a delayed, wide-area bombardment.");
                case "w_chain_a": return ReadoutText("주포로 맞히고 부수며 각성 게이지를 채웁니다. 가득 차면 강화 전격 구체 3개가 자동 발사됩니다.", "Charge awakening by hitting and destroying debris with the primary weapon. A full gauge automatically launches 3 empowered lightning orbs.");
                case "w_frz_a": return ReadoutText("주포로 각성 게이지를 채우면 범위가 2.5배인 강화 냉동 공격이 자동 발동합니다.", "Charge awakening with primary attacks to automatically unleash an empowered frost attack with 2.5 times the radius.");
                case "w_clus_a": return ReadoutText("주포로 각성 게이지를 채우면 넓어진 강화 분열탄을 네 곳에 자동 발사합니다.", "Charge awakening with primary attacks to automatically fire empowered, wider cluster shells at four positions.");
                case "c_pow": return ReadoutText("주포와 주포 피해를 기준으로 하는 보조 무기의 피해가 증가합니다. 단단한 잔해와 관문을 더 빨리 부숩니다.", "Increase primary damage and support effects that scale with it. Break tough debris and gates faster.");
                case "c_fuel": return ReadoutText("최대 연료가 단계마다 5% 증가합니다. 같은 행성에서 조금 더 오래 청소할 수 있습니다.", "Increase fuel capacity by 5% per stage, giving you more time to salvage.");
                case "e_val": return ReadoutText("부순 잔해의 판매 금액이 증가합니다. 추가 수입을 모아 다음 강화를 준비합니다.", "Increase the sale value of destroyed debris. Save the extra income for your next upgrade.");
                case "c_find": return ReadoutText("출동 5초 뒤부터 5초 간격으로 연료 보급선이 옵니다. 조준점을 대면 연료를 최대 4 회복합니다. 모든 연료 회복은 한 판에 탱크의 25%까지입니다.", "Fuel pods arrive at 5-second intervals, starting at 5 seconds. Aim at a pod to recover up to 4 fuel. Total fuel recovery is capped at 25% of the tank per run.");
                case "c_crit": return ReadoutText("주포가 확률적으로 치명타를 냅니다. 기본 치명타는 피해 3배이며, 마지막 단계에서는 4배입니다.", "Primary shots can critically hit for triple damage. The final stage raises critical damage to quadruple.");
                case "c_double": return ReadoutText("주포를 쏠 때 확률적으로 한 발을 더 쏩니다. 추가 사격은 연료를 소모하지 않습니다.", "Primary attacks may fire one extra shot at no additional fuel cost.");
                case "d_n": return ReadoutText("조준점 주변의 잔해를 스스로 찾아 공격하는 드론을 배치합니다. 주포를 쏘는 동안에도 따로 청소합니다.", "Deploy drones that find and attack debris near your aim point. They salvage alongside your primary weapon.");
                case "d_spd": return ReadoutText("드론이 다음 잔해를 수집하기까지 기다리는 시간을 줄입니다.", "Shorten the delay between drone collections.");
                case "d_reach": return ReadoutText("드론이 조준점 주변에서 찾을 수 있는 잔해의 범위가 넓어집니다.", "Drones can find debris farther from your aim point.");
                case "d_mag": return ReadoutText("드론이 부순 잔해에서 받는 수입이 증가합니다. 주포로 부순 잔해에는 적용되지 않습니다.", "Increase income from debris destroyed by drones. Does not affect primary-weapon salvage.");
                case "d_grade": return ReadoutText("드론의 피해가 증가하고, 수집할 수 있는 잔해 종류가 늘어납니다.", "Increase drone damage and allow drones to collect larger types of debris.");
                case "d_fix": return ReadoutText("급유 장비를 달아 최대 연료를 단계마다 5% 늘립니다. 출동 중 별도 조작은 필요 없습니다.", "Fit refueling equipment for 5% more fuel capacity per stage. No extra input is needed.");
                case "b_n": return ReadoutText("공격이 적중하면 확률적으로 조준점에 블랙홀이 열립니다. 주변 잔해를 3초 동안 모은 뒤 자동으로 폭발합니다.", "Hits can open a black hole at your aim point. It gathers debris for 3 seconds, then explodes automatically.");
                case "b_pr": return ReadoutText("블랙홀이 더 먼 잔해까지 끌어당깁니다.", "Black holes pull debris from farther away.");
                case "b_cap": return ReadoutText("블랙홀 하나가 모아둘 수 있는 잔해 수가 증가합니다.", "Increase the number of debris pieces one black hole can hold.");
                case "b_pf": return ReadoutText("블랙홀이 잔해를 더 강하게 끌어당겨, 터지기 전에 더 많이 모읍니다.", "Pull debris into black holes faster, gathering more before the blast.");
                case "b_br": return ReadoutText("블랙홀과 연쇄 폭발이 더 넓은 범위를 타격합니다.", "Black-hole and chained blasts strike a wider area.");
                case "b_pack": return ReadoutText("블랙홀에 모은 잔해가 많을수록 압축 보너스로 받는 수입이 증가합니다.", "Increase the income bonus for packing more debris into a black hole.");
                case "e_vault": return ReadoutText("값비싼 금고 잔해가 더 자주 나타납니다. 출현 가중치가 증가하며, 모든 잔해가 금고가 되는 것은 아닙니다.", "Valuable vault debris appears more often. This increases spawn weight, not a guaranteed spawn percentage.");
                case "e_att": return ReadoutText("잔해에 특수 부착물이 붙어서 나타날 가능성을 높입니다.", "Increase the chance of debris spawning with a special attachment.");
                case "e_save": return ReadoutText("출동 종료 시 남겨 둔 돈에 이자가 붙습니다. 기본 이자 보상은 그 출동에서 번 돈을 넘지 않습니다.", "Earn interest on saved cash after each run. Base interest is capped at that run's earnings.");
                case "e_used": return ReadoutText("앞으로 구매하는 스킬의 가격이 내려갑니다. 이미 구매한 스킬의 차액은 돌려주지 않습니다.", "Reduce future skill purchase costs. Previous purchases are not refunded.");
                case "o_wide": return ReadoutText("청소할 궤도가 조금 넓어지고 잔해가 늘어납니다. 총 20단계이며, 다음 단계는 여러 행성에 나누어 열립니다.", "Expand the salvage orbit and add more debris. Its 20 stages unlock across multiple planets.");
                case "m_bh": return ReadoutText("블랙홀 발동 확률과 흡입 범위를 함께 강화합니다. 각 단계의 수치는 이 스킬만의 추가 효과입니다.", "Improve both black-hole proc chance and pull radius. Each stage adds this skill's bonus.");
                case "q_rock": return ReadoutText("출동마다 35% 확률로 떠돌이 소행성이 나타납니다. 부수면 최근 수입을 기준으로 한 추가 돈을 얻습니다.", "Each run has a 35% chance to spawn a wandering asteroid. Destroy it for extra cash based on recent income.");
                case "c_first": return ReadoutText("각 잔해에 처음 맞히는 주포 한 발의 피해가 30% 증가합니다. 여러 새 표적을 청소할 때 유리합니다.", "The first primary hit on each debris piece deals 30% more damage. Useful when clearing fresh targets.");
                case "c_spin": return ReadoutText("사격을 누르고 있으면 2초에 걸쳐 연사 속도가 올라갑니다. 단계마다 최대 +30%. Auto 사격에도 적용됩니다.", "Hold fire to build up fire rate over 2 seconds, up to +30% per stage. Also works during Auto fire.");
                case "z0_trail": return ReadoutText("조준점이 지나간 자리에 0.3초 동안 피해를 주는 잔광을 남깁니다. 잔해 무리를 훑을 때 유리합니다.", "Leave a damaging trail for 0.3 seconds where your aim passes. Useful for sweeping through debris clusters.");
                case "z0_end": return ReadoutText("주포로 잔해를 부수면 그 주변에 주포 피해의 20%를 추가로 줍니다.", "Destroying debris with the primary weapon deals 20% of primary damage around it.");
                case "z0_fuel": return ReadoutText("연료통 잔해를 터뜨렸을 때 폭발 범위가 두 배가 됩니다. 우주선의 연료를 늘리는 스킬은 아닙니다.", "Double the explosion radius of fuel-tank debris. This does not increase ship fuel.");
                case "z0_chain": return ReadoutText("연료통 폭발이 가까운 연료통도 터뜨립니다. 모여 있는 탱크로 연쇄 청소를 만듭니다.", "Exploding fuel-tank debris also detonates nearby tanks, creating chain reactions.");
                case "z0_price": return ReadoutText("시세 표시가 붙은 잔해의 판매 금액이 두 배가 됩니다. 행성에 따라 위성 또는 금고에 적용됩니다.", "Double the value of price-marked debris: satellites or vaults, depending on the planet.");
                case "z1_ruler": return ReadoutText("보조 레이저 끝에 직각 방향의 짧은 공격선을 추가해 옆의 잔해도 타격합니다.", "Add a short perpendicular attack at the end of the support laser to hit nearby debris.");
                case "z1_reflect": return ReadoutText("보조 레이저가 화면 끝에 닿으면 반사되는 광선을 추가합니다.", "Add a reflected beam when the support laser reaches the edge.");
                case "z1_vault": return ReadoutText("금고 잔해를 부술 때 받는 돈이 증가합니다. 다른 행성에서도 적용됩니다.", "Increase income from vault debris on every planet.");
                case "z1_slow": return ReadoutText("조준점을 1초 동안 유지하면 조준 범위 안 일반 잔해에 주는 주포 피해가 50% 증가합니다. 관문에는 적용되지 않습니다.", "Keep your aim steady for 1 second to deal 50% more primary damage to ordinary debris in range. Does not affect gates.");
                case "z1_lock": return ReadoutText("조준점을 1초 유지한 뒤 쏘는 다음 주포 한 발이 피해 3배가 됩니다.", "Keep your aim steady for 1 second to triple the next primary shot's damage.");
                case "z1_cross": return ReadoutText("조준점을 1초 유지한 뒤 주포를 쏘면 십자 모양으로 추가 타격합니다.", "Keep your aim steady for 1 second, then fire to add a cross-shaped attack.");
                case "z2_scout": return ReadoutText("드론이 금고와 블랙박스를 우선해서 찾도록 표시합니다. 값비싼 잔해 수거를 돕습니다.", "Mark vaults and black boxes as drone priorities to help collect valuable debris.");
                case "z3_aim": return ReadoutText("이미 열린 블랙홀이 조준점을 천천히 따라옵니다. 흡입 위치를 옮길 수 있습니다.", "An open black hole slowly follows your aim, letting you move its collection area.");
                case "h_gate1": return ReadoutText("관문에 주는 피해가 단계마다 8% 증가합니다. 일반 잔해에는 적용되지 않습니다.", "Deal 8% more gate damage per stage. Does not affect ordinary debris.");
                case "v_volley": return ReadoutText("보조 무기 2개 이상 보유 시, 게이지를 모아 Space로 모든 무기를 함께 발사합니다. Auto가 켜져 있으면 자동 발사합니다. 단계마다 더 오래·더 빠르게 발사합니다.", "With at least two support weapons, charge the gauge and press Space to fire them together. Auto fires it for you. Stages extend and accelerate the barrage.");
                case "w_chain": return proc + ReadoutText("전격 구체가 주변 잔해에 번개를 뻗습니다.", "Launch an orb that zaps nearby debris.");
                case "w_frz": return proc + ReadoutText("주변 잔해를 얼리고 부숩니다.", "Freeze and shatter nearby debris.");
                case "w_clus": return proc + ReadoutText("분열탄이 여러 파편으로 주변 잔해를 타격합니다.", "Fire a cluster shell that scatters fragments into nearby debris.");
            }
            return null;
        }
    }
}
