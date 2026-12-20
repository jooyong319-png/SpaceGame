namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        public string SkillStageDescription(int index, int level)
        {
            string id = Nodes[index].id;
            if (id == "c_rad" && Ship == 0) return level == 1
                ? ReadoutText("조준점 주위의 점선 안에 있는 잔해를 한 번에 맞힙니다.", "Hit debris inside the dotted circle around the reticle.")
                : ReadoutText("빔의 범위가 넓어져 더 멀리 떨어진 잔해도 함께 맞힙니다.", "The wider beam also hits debris farther from your aim.");
            if (id == "laser_cycle") return ReadoutText("주포를 쏠 때 레이저가 더 자주 발동합니다.", "Primary shots trigger the laser more often.");
            if (id == "laser_pair") return ReadoutText("근처에 다른 표적이 있으면 두 번째 레이저를 쏩니다.", "Fire a second laser when another target is nearby.");
            if (id == "d_grade") return level == 1
                ? ReadoutText("드론이 장갑 잔해도 공격합니다. 한 번에 못 부수는 작은 잔해는 여러 번 공격하며, 드론 위력도 두 배가 됩니다.", "Drones attack armored debris and repeatedly hit tough small debris. Drone power doubles.")
                : ReadoutText("드론이 대형 잔해도 공격합니다. 드론 위력이 기본의 세 배가 됩니다. 관문은 공격하지 않습니다.", "Drones can also attack large wrecks. Drone power reaches three times the base value. Gates remain excluded.");
            if (id == "w_laser_u") return level == 1
                ? ReadoutText("레이저가 더 자주 발동하고 폭이 넓어집니다.", "Lasers trigger more often and become wider.")
                : level == 2 ? ReadoutText("레이저로 계속 맞히면 피해가 점점 커집니다. 레이저 폭과 기본 피해도 늘어납니다.", "Consecutive laser hits build damage. Width and base damage also increase.")
                : ReadoutText("레이저 발동률과 피해가 한 단계 더 강화됩니다. 맞힌 자리에 확률적으로 추가 폭발도 일어납니다.", "Further increase laser proc chance and damage. Hits can also cause an extra explosion.");
            if (id == "w_rail_u") return level == 1
                ? ReadoutText("레일건이 더 자주 발동하고 더 멀리 관통합니다.", "Railguns trigger more often and pierce farther.")
                : level == 2 ? ReadoutText("한 발로 여러 잔해를 관통하면 다음 표적에 주는 피해가 매번 15% 늘어납니다. 사거리도 늘어납니다.", "Each target pierced increases damage to the next by 15%. Reach also increases.")
                : ReadoutText("레일건 발동률과 피해가 한 단계 더 강화되고 사거리가 늘어납니다.", "Further increase railgun proc chance and damage, and increase reach.");
            if (id == "w_mine_u") return level == 1
                ? ReadoutText("기뢰가 더 자주 설치됩니다. 동시에 놓을 수 있는 기뢰가 3개에서 6개로 늘어납니다.", "Place mines more often. Increase the mine limit from 3 to 6.")
                : level == 2 ? ReadoutText("기뢰 폭발 범위가 커지고, 동시에 7개까지 설치할 수 있습니다.", "Enlarge mine explosions and hold up to 7 mines.")
                : ReadoutText("기뢰 발동률과 피해가 한 단계 더 강화됩니다. 동시에 8개까지 설치할 수 있습니다.", "Further increase mine proc chance and damage. Hold up to 8 mines.");
            if (id == "w_chain_u") return level == 1
                ? ReadoutText("구체가 더 자주 나갑니다. 한 번에 잔해 하나를 더 맞히고, 0.15초 더 머뭅니다.", "Launch orbs more often. Each zap hits one more target. Orbs linger 0.15 seconds longer.")
                : level == 2 ? ReadoutText("번개가 더 세집니다. 잔해 하나를 더 맞히고, 도착한 곳에서 0.8초 동안 공격합니다.", "Stronger zaps hit one more target. Orbs attack for 0.8 seconds on arrival.")
                : ReadoutText("잔해 하나를 더 맞힙니다. 첫 폭발 0.35초 뒤에 같은 곳에서 또 터집니다.", "Hit one more target. A second blast follows in the same spot after 0.35 seconds.");
            if (id == "w_frz_u") return level == 1
                ? ReadoutText("냉동이 더 자주 발동하고 넓게 퍼집니다. 잔해가 1초 더 오래 얼어 있습니다.", "Frost triggers more often over a wider area. Freeze debris for one extra second.")
                : level == 2 ? ReadoutText("냉동 범위가 넓어지고 빙결 시간이 0.5초 늘어납니다. 언 잔해가 깨질 때 주변에 주는 피해도 강해집니다.", "Increase frost radius and freeze duration by 0.5 seconds. Shattering frozen debris also deals more nearby damage.")
                : ReadoutText("냉동 발동률과 피해가 한 단계 더 강화됩니다. 범위가 넓어지고 빙결 시간이 0.5초 늘어납니다.", "Further increase frost proc chance and damage. Increase radius and freeze duration by 0.5 seconds.");
            if (id == "w_clus_u") return level == 1
                ? ReadoutText("분열탄이 더 자주 발동하고 파편이 3개 늘어납니다.", "Clusters trigger more often and fire three extra fragments.")
                : level == 2 ? ReadoutText("파편이 주변 잔해를 향해 떨어지며, 파편 수도 3개 늘어납니다. 가까운 관문에는 추가 파편을 집중시킵니다.", "Fragments target nearby debris instead of scattering blindly. Add three fragments and concentrate extra hits on a nearby gate.")
                : ReadoutText("분열탄 발동률과 피해가 한 단계 더 강화되고 파편이 3개 더 늘어납니다.", "Further increase cluster proc chance and damage, and add three more fragments.");
            if (id == "w_orb_u") return level == 1
                ? ReadoutText("궤도 포격이 더 자주 발동하고 폭발 범위와 피해가 늘어납니다.", "Bombardment triggers more often with larger, stronger explosions.")
                : level == 2 ? ReadoutText("첫 포격 뒤 70% 피해의 포격이 한 발 더 떨어집니다. 폭발 범위와 피해도 늘어납니다.", "Add a second strike dealing 70% damage. Increase blast radius and damage.")
                : ReadoutText("발동률과 피해가 한 단계 더 강화됩니다. 주변 네 곳에도 40% 피해의 작은 포격이 떨어집니다.", "Further increase proc chance and damage. Add four smaller surrounding strikes at 40% damage.");
            return NodeDesc(index);
        }
    }
}
