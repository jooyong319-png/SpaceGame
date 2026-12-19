namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        static string ReviewedName(string id)
        {
            if(ExpandedSkills.TryGetValue(id,out var expanded))return expanded.name;
            switch(id)
            {
                case "b_binary": return ReadoutText("블랙홀 각성 · 쌍성 붕괴", "Black hole · Binary collapse");
                case "b_white": return ReadoutText("블랙홀 각성 · 화이트홀", "Black hole · White hole");
                case "n_hyper": return ReadoutText("초신성 각성 · 극초신성", "Nova · Hypernova");
                case "n_sun": return ReadoutText("초신성 각성 · 태양화", "Nova · Solar ignition");
                case "o_density": return ReadoutText("잔해 밀집", "Debris density");
                case "w_chain": return ReadoutText("전격 구체", "Tesla orb");
                case "w_chain_u": return ReadoutText("전격 구체 강화", "Tesla orb upgrade");
                case "w_chain_a": return ReadoutText("전격 각성 · 뇌운 핵", "Tesla awakening · Storm core");
                case "d_spd": return ReadoutText("드론 수거 속도", "Drone collection speed");
                case "d_reach": return ReadoutText("드론 수거 범위", "Drone collection range");
                case "e_val": return ReadoutText("고철 가치", "Scrap value");
                case "auto_speed": return "[Auto] " + ReadoutText("추적 가속", "Faster aim");
                case "auto_scan": return "[Auto] " + ReadoutText("고속 탐색", "Quick scan");
                case "auto_cluster": return "[Auto] " + ReadoutText("밀집 분석", "Cluster scan");
                case "auto_value": return "[Auto] " + ReadoutText("가치 분석", "Value scan");
                case "auto_boss": return "[Auto] " + ReadoutText("보스 추적", "Boss tracking");
                case "auto_volley": return "[Auto] " + ReadoutText("자동 전탄", "Auto salvo");
                case "auto_fuel": return "[Auto] " + ReadoutText("연료 관리", "Fuel priority");
                case "auto_hazard": return "[Auto] " + ReadoutText("위험 탐색", "Threat scan");
                case "auto_pilot": return ReadoutText("[Auto] 자동 조준", "[Auto] Autopilot");
                case "fm_a": return ReadoutText("미사일 탄수", "Missile count");
                case "v_volley": return ReadoutText("전탄 발사", "Full salvo");
                case "d_grade": return ReadoutText("드론 해체 장비", "Drone dismantling gear");
                case "n_rate": return ReadoutText("초신성 생성 주기", "Star spawn interval");
                case "n_feed": return ReadoutText("초신성 흡수 범위", "Star feeding radius");
                case "n_blast": return ReadoutText("초신성 폭발 강화", "Star explosion upgrade");
                default: return null;
            }
        }
        static string ReviewedDescription(string id)
        {
            if(ExpandedSkills.TryGetValue(id,out var expanded))return expanded.description;
            if (id.EndsWith("_market")) return ReadoutText("부순 잔해의 판매 금액을 늘립니다. 다른 시세 강화와 함께 적용됩니다.", "Increase the sale value of destroyed debris. Stacks with other salvage-value upgrades.");
            if (id.EndsWith("_output")) return ReadoutText("주포·보조 무기·드론 등 청소 무기의 피해를 함께 늘립니다.", "Increase damage from the primary weapon, support weapons and drones.");
            string proc = ReadoutText("주포를 쏠 때 확률적으로 발동합니다. ", "Can trigger when the primary weapon fires. ");
            switch (id)
            {
                case "fh_a": return ReadoutText("작살이 다른 잔해로 튕겨도 초반에는 피해가 줄지 않습니다. 강화할수록 피해를 유지하는 횟수가 늘어납니다.", "Early harpoon bounces keep their damage. Each stage adds one bounce without damage loss.");
                case "fh_b": return ReadoutText("작살이 튕길 때 줄어드는 피해를 줄입니다. 뒤쪽 잔해까지 더 강하게 공격합니다.", "Reduce damage lost on each harpoon bounce, hitting later targets harder.");
                case "fh_c": return ReadoutText("작살이 튕긴 뒤, 맞혔던 잔해 중 아직 남아 있는 표적을 추가 공격합니다. 단계마다 추가 공격이 한 번 늘어납니다.", "After bouncing, the harpoon strikes a surviving target from its path again. Each stage adds one follow-up hit.");
                case "fh_x": return ReadoutText("주포로 각성 게이지를 채우면 주변 잔해 여섯 곳에 강화 작살을 자동 발사합니다.", "Fill the awakening gauge with primary attacks to automatically fire empowered harpoons at six nearby targets.");
                case "fm_a": return ReadoutText("한 번에 발사하는 미사일이 단계마다 한 발 늘어납니다. 표적이 먼저 부서지면 다른 잔해를 찾아갑니다.", "Add one missile per volley each stage. Missiles find another target if theirs is destroyed.");
                case "fm_b": return ReadoutText("미사일 피해가 단계마다 15% 증가합니다. 관문에는 단계마다 30%의 추가 피해 보너스도 적용됩니다.", "Each stage adds 15% missile damage and a separate 30% gate-damage bonus.");
                case "fm_c": return ReadoutText("미사일이 맞은 자리가 0.25초 뒤 한 번 더 폭발합니다. 강화하면 추가 폭발의 범위와 피해가 늘어납니다.", "Missile impacts explode again after 0.25 seconds. Upgrades increase the extra blast's radius and damage.");
                case "fm_x": return ReadoutText("주포로 각성 게이지를 채우면 강화 미사일을 세 차례 자동 발사합니다.", "Fill the awakening gauge with primary attacks to automatically fire three empowered missile volleys.");
                case "b_binary": return ReadoutText("두 블랙홀이 잔해를 끌어당기며 서로를 돕니다. 3초 뒤 처음 조준한 곳에서 합쳐져 더 넓고 강하게 폭발합니다.", "Two black holes orbit each other and draw in debris. After 3s, they merge at your original aim point in a larger, stronger blast.");
                case "b_white": return ReadoutText("폭발할 때 삼킨 잔해를 사방으로 쏩니다. 날아가는 잔해는 다른 잔해와 보스를 관통합니다.", "The blast fires captured debris in all directions. The fragments pierce other debris and bosses.");
                case "n_hyper": return ReadoutText($"잔해 {HyperFirst}개를 흡수하면 다음 폭발로 일반 잔해를 전부 파괴합니다. {HyperSecond}개를 더 모으면 첫 폭발 {HyperCooldown}초 뒤부터 한 번 더 터집니다. 보스 피해는 최대 체력의 5%까지입니다.", $"After your stars absorb {HyperFirst} pieces, the next explosion clears all ordinary debris. Absorb {HyperSecond} more for a second blast at least {HyperCooldown}s later. Boss damage is capped at 5% of max HP.");
                case "n_sun": return ReadoutText($"첫 별이 태양으로 자라며 홍염을 뿜습니다. 태양에 맞은 일반 잔해는 고철 가치가 {SolarScrap}배가 됩니다. 다른 별은 계속 폭발합니다.", $"The first star grows into a sun and shoots flares. Ordinary debris hit by its heat or flares is worth {SolarScrap}× scrap. The other star still explodes.");
                case "n_seed": return ReadoutText("조준점 근처에 별이 나타납니다. 주변에서 부서진 잔해를 먹으며 커지고, 6초 뒤 폭발합니다.", "A star appears near the reticle. It grows by absorbing nearby destroyed debris, then explodes after 6 seconds.");
                case "n_rate": return ReadoutText("첫 별이 나온 뒤, 다음 별이 나타날 때까지의 시간을 줄입니다.", "After the first star, shorten the wait for each following star.");
                case "n_feed": return ReadoutText("별이 더 먼 곳에서 부서진 잔해도 흡수합니다. 많이 흡수할수록 폭발이 커지고 강해집니다.", "Stars absorb destroyed debris from farther away. More absorbed debris makes the blast larger and stronger.");
                case "n_blast": return ReadoutText("별이 터질 때의 폭발 범위와 피해가 함께 늘어납니다.", "Increase the radius and damage of star explosions.");
                case "n_twin": return ReadoutText("서로 다른 잔해 무리에 별이 하나씩 생깁니다. 두 별이 각각 자라서 폭발해 더 넓은 곳을 청소합니다.", "Spawn one star at each of two separate debris clusters. Each grows and explodes independently.");
                case "w_laser_u": return ReadoutText("1단계는 레이저가 더 자주, 더 넓게 나갑니다. 2단계는 연속으로 맞힐수록 피해가 커지고, 3단계는 발동률과 피해를 추가로 높입니다.", "Stage 1 fires wider lasers more often. Stage 2 builds damage on consecutive hits. Stage 3 further increases proc chance and damage.");
                case "w_mine_u": return ReadoutText("기뢰가 더 자주 설치되고, 동시에 놓을 수 있는 수가 늘어납니다. 2단계는 폭발 범위를, 3단계는 발동률과 피해를 강화합니다.", "Place mines more often and hold more at once. Stage 2 enlarges explosions; stage 3 increases proc chance and damage.");
                case "w_chain_u": return ReadoutText("구체가 더 자주 나가고 오래 머뭅니다. 단계마다 번개가 닿는 잔해가 하나씩 늘고, 3단계부터 두 번 폭발합니다.", "Orbs launch more often and linger longer. Each stage adds one zap target. At stage 3, orbs explode twice.");
                case "w_frz_u": return ReadoutText("냉동이 더 자주 발동하고 잔해가 더 오래 얼어 있습니다. 단계가 오르면 범위와 얼음 파편의 공격도 강해집니다.", "Frost triggers more often and freezes debris longer. Later stages improve its range and shattering attack.");
                case "w_clus_u": return ReadoutText("분열탄이 더 자주 발사되고, 단계마다 파편이 2개 늘어납니다. 마지막 단계는 발동 피해도 두 배가 됩니다.", "Fire cluster shells more often and add two fragments per stage. The final stage also doubles proc damage.");
                case "w_laser_a": return ReadoutText("레이저 폭이 50% 넓어지고 장갑을 관통합니다. 기존 레이저에 항상 적용됩니다.", "Widen lasers by 50% and pierce armor. Always applies to the existing laser.");
                case "w_rail_a": return ReadoutText("레일건이 끝에서 되돌아와 한 번 더 관통합니다.", "Railgun shots return from their endpoint for another piercing pass.");
                case "w_mine_a": return ReadoutText("기뢰를 두 개씩 설치하고 사이를 전선으로 연결합니다. 전선에 닿는 잔해도 피해를 받습니다.", "Place mines in pairs joined by wires that damage debris touching them.");
                case "w_orb_a": return ReadoutText("첫 포격 뒤 0.5초 간격으로 세 번 더 폭발합니다. 폭발 범위가 점점 넓어져 바깥 잔해도 공격합니다. 추가 피해는 각각 첫 포격의 35%입니다.", "After the first strike, three expanding blasts hit at half-second intervals. Each deals 35% of the initial damage.");
                case "moon_laser_power": return ReadoutText("레이저가 주는 피해가 50% 늘어납니다. 폭은 그대로입니다.", "Increase laser damage by 50%. Width stays the same.");
                case "moon_laser_width": return ReadoutText("레이저 폭이 40% 넓어져, 선 옆의 잔해까지 공격합니다.", "Widen the laser by 40% to hit debris farther from its center line.");
                case "c_rad": return ReadoutText("주포가 공격할 수 있는 범위를 넓힙니다. 빔은 한 번에 더 많은 잔해를 맞히고, 미사일은 더 먼 표적을 찾으며, 작살은 더 많이 튕깁니다.", "Expand the primary weapon's reach: beams hit more debris, missiles find farther targets, and harpoons gain bounces.");
                case "w_rail_u": return ReadoutText("발동률과 관통 거리가 늘어납니다. 2단계부터 연속으로 관통할 때마다 피해가 15% 커집니다. 3단계는 발동률과 피해를 추가로 높입니다.", "Increase proc chance and piercing reach. From stage 2, each successive target takes 15% more damage. Stage 3 further increases proc chance and damage.");
                case "w_orb_u": return ReadoutText("발동률과 폭발 범위가 늘어납니다. 2단계는 70% 피해의 포격 한 발을 추가하고, 3단계는 주변에 40% 피해의 작은 포격 네 발도 떨어뜨립니다.", "Increase proc chance and blast radius. Stage 2 adds one shell at 70% damage; stage 3 also adds four small surrounding shells at 40% damage.");
                case "z11_clean": return ReadoutText("화면의 일반 잔해를 모두 치우면 한 번만 10초 보너스 시간이 열립니다. 그동안 잔해 값이 두 배가 됩니다.", "Clear all ordinary debris on screen to trigger a one-time 10-second bonus period with double salvage value.");
                case "z8_pincer": return ReadoutText("드론 합체를 협공 방식으로 바꿉니다. 관문 양편에 있는 드론이 매초 드론 피해의 50%를 추가로 줍니다.", "Replace drone merging with a pincer attack. Drones on opposite sides of the gate add 50% drone damage once per second.");
                case "z2_ice": return ReadoutText("얼음 부착물이 있는 잔해를 직접 공격으로 한 번에 부숩니다. 얼음이 없는 잔해에는 적용되지 않습니다.", "Direct attacks destroy debris with an ice attachment in one hit. Does not affect debris without ice.");
                case "z10_weak": return ReadoutText("태양권 계면 관문의 금판이 열릴 때 빔 주포로 맞히면 피해 50%가 한 번 반사됩니다. 빔 청소선 전용 효과입니다.", "Hit the heliopause gate's open gold panel with the beam primary to reflect 50% damage once. Requires the beam ship.");
                case "w_laser": return proc + ReadoutText("우주선에서 조준점까지 레이저를 쏩니다. 선에 닿은 잔해를 0.7초 동안 공격합니다.", "Fire a laser from the ship to the aim point, damaging debris along the line for 0.7 seconds.");
                case "w_vac": return proc + ReadoutText("조준점에 소용돌이를 만들어 작은 잔해를 끌어당깁니다. 삼킨 잔해는 추가 수입을 줍니다.", "Pull small debris into a vortex at the aim point. Swallowed debris grants extra income.");
                case "w_mine": return proc + ReadoutText("조준점에 기뢰를 설치합니다. 잔해가 접근하면 폭발하며, 기본 3개까지 유지됩니다.", "Place a mine at the aim point. It explodes near debris. Holds up to 3 mines before upgrades.");
                case "w_rail": return proc + ReadoutText("한 줄로 강한 관통 공격을 합니다. 장갑도 관통합니다.", "Fire a powerful piercing line that penetrates armor.");
                case "w_orb": return proc + ReadoutText("조준점에 포격을 표시하고 잠시 뒤 넓게 폭발합니다.", "Mark the aim point for a delayed, wide-area bombardment.");
                case "w_chain_a": return ReadoutText("게이지가 차면 조준점과 양옆에 구체를 하나씩 쏩니다. 각각 두 번 폭발합니다.", "When charged, fire a powerful orb at the aim point and one on either side. Each explodes twice.");
                case "w_frz_a": return ReadoutText("주포로 각성 게이지를 채우면 범위가 2.5배인 강화 냉동 공격이 자동 발동합니다.", "Charge awakening with primary attacks to automatically unleash an empowered frost attack with 2.5 times the radius.");
                case "w_clus_a": return ReadoutText("주포로 각성 게이지를 채우면 넓어진 강화 분열탄을 네 곳에 자동 발사합니다.", "Charge awakening with primary attacks to automatically fire empowered, wider cluster shells at four positions.");
                case "z6_vertical": return ReadoutText("조준점을 위아래로 움직이며 주포를 쏘면, 공격 범위가 세로로 40% 길어집니다.", "Move your aim vertically while firing to stretch primary targeting vertically by 40%.");
                case "z7_mark": return ReadoutText("관문을 주포로 맞힌 자리에 3초 동안 과녁이 남습니다. 그 자리를 다시 맞히면 피해가 2배입니다.", "Primary gate hits leave a target for 3 seconds. Hit it again for double damage.");
                case "g_pierce": return ReadoutText("빔 주포로 잔해를 맞히면, 가장 가까운 다른 잔해 하나에도 피해의 30%를 줍니다.", "Beam primary hits deal 30% damage to the nearest other debris.");
                case "w_laser_b": return ReadoutText("보조 레이저가 맞힌 잔해에서, 가까운 다른 잔해로 빔이 한 번 꺾여 추가 피해를 줍니다.", "The support laser branches once from each hit to nearby debris.");
                case "w_rail_b": return ReadoutText("레일건이 화면 끝에서 되돌아와, 지나온 길을 한 번 더 공격합니다.", "The railgun returns from the screen edge and hits its path again.");
                case "b_chain": return ReadoutText("번질 수 있는 폭발로 잔해를 부수면, 그 자리에서 새 폭발이 일어날 확률을 높입니다.", "Increase the chance of another explosion at debris destroyed by a chain-capable blast.");
                case "z4_link": return ReadoutText("케이블 잔해나 연결된 연료통을 때리면 직접 연결된 잔해에도 피해를 줍니다. 케이블은 같은 피해, 연료통은 절반의 피해를 전달합니다.", "Hitting linked cable debris or a fuel tank passes damage to its direct links: full damage for cable, half for tanks.");
                case "z5_cable": return ReadoutText("케이블 잔해를 부수면 같은 케이블 묶음의 다른 잔해에도 주포 기본 피해의 50%를 줍니다. 최대 12개까지 적용됩니다.", "Destroy cable debris to deal 50% base primary damage to up to 12 other pieces in its cable group.");
                case "q_sling": return ReadoutText("블랙홀이 잔해를 3개 이상 모은 뒤 터지면, 중심에서 여러 방향으로 파편을 쏩니다. 모은 잔해가 많을수록 발사 방향이 늘어납니다.", "A black hole holding at least 3 pieces fires fragments outward when it bursts. More collected debris adds firing directions.");
                case "z3_shell": return ReadoutText("블랙홀이 한 번에 모은 잔해 20개마다 관문에 압축 탄두를 한 발 쏩니다. 관문이 있어야 발동합니다.", "Fire one compressed shell at the gate for every 20 pieces collected by a single black hole.");
                case "z7_fall": return ReadoutText("무거운 잔해를 부수면 파편이 행성 쪽으로 떨어집니다. 다른 잔해에 부딪히면 주포 기본 피해의 70%를 줍니다.", "Heavy debris releases an inward-falling fragment. Collision deals 70% base primary damage.");
                case "z7_eye": return ReadoutText("돌풍이 불 때 조준점 주변 잔해는 바람에 밀리지 않습니다. 원래 궤도 이동은 계속합니다.", "Debris near your aim resists gusts, while normal orbital motion continues.");
                case "z4_guide": return ReadoutText("초신성 씨앗이 조준점을 천천히 따라옵니다. 잔해가 많은 곳으로 유도할 수 있습니다.", "Nova seeds slowly follow your aim so you can guide them into debris.");
                case "z11_shower": return ReadoutText("초신성이 폭발할 때 다섯 방향으로 추가 공격을 내보냅니다. 각 방향은 초신성 피해의 20%를 줍니다.", "A nova explosion fires five additional rays, each dealing 20% of nova damage.");
                case "c_pow": return ReadoutText("주포와 주포 피해를 기준으로 하는 보조 무기의 피해가 증가합니다. 단단한 잔해와 관문을 더 빨리 부숩니다.", "Increase primary damage and support effects that scale with it. Break tough debris and gates faster.");
                case "c_fuel": return ReadoutText("단계마다 출동 연료가 2초 늘어납니다. 세 번째 강화는 달에서 열립니다.", "Add 2 seconds of sortie fuel per stage. The third upgrade unlocks at the Moon.");
                case "e_val": return ReadoutText("부순 잔해의 판매 금액이 증가합니다. 추가 수입을 모아 다음 강화를 준비합니다.", "Increase the sale value of destroyed debris. Save the extra income for your next upgrade.");
                case "c_find": return ReadoutText("출동 5초 뒤부터 5초 간격으로 연료 보급선이 옵니다. 조준점을 대면 연료를 최대 4 회복합니다. 모든 연료 회복은 한 판에 탱크의 25%까지입니다.", "Fuel pods arrive at 5-second intervals, starting at 5 seconds. Aim at a pod to recover up to 4 fuel. Total fuel recovery is capped at 25% of the tank per run.");
                case "c_crit": return ReadoutText("주포가 확률적으로 치명타를 냅니다. 기본 치명타는 피해 3배이며, 마지막 단계에서는 4배입니다.", "Primary shots can critically hit for triple damage. The final stage raises critical damage to quadruple.");
                case "c_double": return ReadoutText("주포를 쏠 때 확률적으로 한 발을 더 쏩니다. 추가 사격은 연료를 소모하지 않습니다.", "Primary attacks may fire one extra shot at no additional fuel cost.");
                case "d_n": return ReadoutText("행성 둘레를 돌며 가까운 작은 잔해를 수거하는 드론을 배치합니다. 주포와 별개로 움직입니다.", "Deploy drones that orbit the planet and collect nearby small debris independently of the primary weapon.");
                case "d_spd": return ReadoutText("드론이 다음 잔해를 수집하기까지 기다리는 시간을 줄입니다.", "Shorten the delay between drone collections.");
                case "d_reach": return ReadoutText("드론이 자기 주변의 더 먼 잔해까지 수거합니다.", "Drones collect debris farther from their own position.");
                case "d_mag": return ReadoutText("드론이 부순 잔해에서 받는 수입이 증가합니다. 주포로 부순 잔해에는 적용되지 않습니다.", "Increase income from debris destroyed by drones. Does not affect primary-weapon salvage.");

                case "auto_speed": return ReadoutText("조준점이 더 빠르게 움직여 멀리 있는 잔해에도 빨리 닿습니다.", "Move the Auto reticle 31% faster.");
                case "auto_scan": return ReadoutText("더 자주 주변을 살펴 가까운 표적으로 빠르게 바꿉니다.", "Check for a better target every 0.6 s instead of 0.9 s.");
                case "auto_cluster": return ReadoutText("여러 잔해를 한 번에 맞힐 수 있는 곳을 먼저 노립니다.", "Prefer groups of debris within reach of a single shot.");
                case "auto_value": return ReadoutText("비슷한 거리라면 고철을 많이 주는 잔해를 먼저 노립니다.", "Favor more valuable debris at similar distances.");
                case "auto_boss": return ReadoutText("보스 본체를 먼저 노립니다. 보스가 쏜 미사일과 복제체는 직접 조준하세요.", "Aim at the boss itself. Aim at missiles and clones manually.");
                case "auto_volley": return ReadoutText("전탄 발사가 충전되면 바로 씁니다. 전탄 발사와 보조 무기 2개가 필요합니다.", "Fire a full salvo as soon as it charges. Requires Full Salvo and two support weapons.");
                case "auto_fuel": return ReadoutText("연료가 30% 이하면 연료통을 먼저 노립니다.", "Prioritize fuel tanks at 30% fuel or less.");
                case "auto_hazard": return ReadoutText("일반 출동에서 위험 잔해와 금고를 먼저 쏩니다. 연료가 부족하면 연료가 최우선입니다.", "Prioritizes unstable debris and vaults outside boss fights. Low fuel comes first.");
                case "auto_pilot": return ReadoutText("가까운 잔해를 자동으로 조준하고 공격합니다. 마우스를 누르면 직접 조작합니다. A 키로 켜고 끕니다.", "Target nearby debris automatically. Hold the mouse to take control. Press A to toggle.");
                case "d_grade": return ReadoutText("1단계는 장갑 잔해도 공격하고, 2단계는 대형 잔해까지 해체합니다. 한 번에 못 부수면 여러 번 공격합니다. 관문은 공격하지 않습니다.", "Stage 1 attacks armored and tough small debris. Stage 2 also attacks large wrecks. Drones hit repeatedly when needed, but never attack gates.");
                case "d_fix": return ReadoutText("급유 장비를 달아 최대 연료를 단계마다 5% 늘립니다. 출동 중 별도 조작은 필요 없습니다.", "Fit refueling equipment for 5% more fuel capacity per stage. No extra input is needed.");
                case "b_n": return ReadoutText("공격이 적중하면 확률적으로 조준점에 블랙홀이 열립니다. 3초 동안 잔해를 모은 뒤 폭발합니다. 모은 잔해가 많을수록 폭발 피해가 커지며, 범위 안의 보스도 공격합니다.", "Hits can open a black hole at your aim point. It gathers debris for 3 seconds, then explodes. More captured debris increases blast damage, including against a boss within range.");
                case "b_pr": return ReadoutText("블랙홀이 더 먼 잔해까지 끌어당깁니다.", "Black holes pull debris from farther away.");
                case "b_cap": return ReadoutText("블랙홀 하나가 모아둘 수 있는 잔해 수가 증가합니다.", "Increase the number of debris pieces one black hole can hold.");
                case "b_pf": return ReadoutText("블랙홀이 잔해를 더 강하게 끌어당겨, 터지기 전에 더 많이 모읍니다.", "Pull debris into black holes faster, gathering more before the blast.");
                case "b_br": return ReadoutText("블랙홀의 폭발 피해와 범위를 늘립니다. 기뢰·궤도 포격 등 다른 폭발 무기의 범위도 넓어집니다.", "Increase black-hole blast damage and radius. Also widen explosions from mines, orbital bombardment and other explosive weapons.");
                case "b_pack": return ReadoutText("블랙홀에 모은 잔해가 많을수록 압축 보너스로 받는 수입이 증가합니다.", "Increase the income bonus for packing more debris into a black hole.");
                case "e_vault": return ReadoutText("값비싼 금고 잔해가 더 자주 나타납니다. 출현 가중치가 증가하며, 모든 잔해가 금고가 되는 것은 아닙니다.", "Valuable vault debris appears more often. This increases spawn weight, not a guaranteed spawn percentage.");
                case "e_att": return ReadoutText("잔해에 특수 부착물이 붙어서 나타날 가능성을 높입니다.", "Increase the chance of debris spawning with a special attachment.");
                case "e_save": return ReadoutText("출동 종료 시 남겨 둔 돈에 이자가 붙습니다. 기본 이자 보상은 그 출동에서 번 돈을 넘지 않습니다.", "Earn interest on saved cash after each run. Base interest is capped at that run's earnings.");
                case "e_used": return ReadoutText("앞으로 구매하는 스킬의 가격이 내려갑니다. 이미 구매한 스킬의 차액은 돌려주지 않습니다.", "Reduce future skill purchase costs. Previous purchases are not refunded.");
                case "o_density": return ReadoutText("같은 궤도에 잔해가 단계마다 20%씩 더 나타납니다. 부순 자리도 더 빨리 채워집니다.", "Each level adds 20% more debris to the same orbit. Destroyed debris is replaced faster.");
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
                case "v_volley": return ReadoutText("보조 무기 2개 이상 보유 시, 게이지를 모아 Space로 모든 무기를 함께 발사합니다. 자동 전탄을 사면 Auto가 대신 발사합니다. 단계마다 더 오래·더 빠르게 발사합니다.", "With at least two support weapons, charge the gauge and press Space to fire them together. Buy Auto salvo to let Auto fire it. Stages extend and accelerate the barrage.");
                case "w_chain": return proc + ReadoutText("날아가며 주변 잔해에 번개를 쏘고, 도착한 곳에서 잠시 머물다 폭발합니다.", "The orb zaps nearby debris in flight, then hovers briefly and explodes.");
                case "w_frz": return proc + ReadoutText("주변 잔해를 얼리고 부숩니다. 얼어 있는 잔해는 피해 2배, 보스는 피해 +25%를 받습니다.", "Freeze and shatter nearby debris. Frozen debris takes double damage; frozen bosses take 25% more damage.");
                case "w_clus": return proc + ReadoutText("분열탄이 여러 파편으로 주변 잔해를 타격합니다.", "Fire a cluster shell that scatters fragments into nearby debris.");
            }
            return null;
        }
    }
}
