using System;
using System.Collections.Generic;
namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        sealed class ExpandedSkill
        {
            public string name, description, icon;
            public int zone, stages;
            public ExpandedSkill(string n,string d,int z,int s,string i)
            { name=n; description=d; zone=z; stages=s; icon=i; }
        }
        static readonly Dictionary<string,ExpandedSkill> ExpandedSkills = new Dictionary<string,ExpandedSkill>
        {
            { "prep_runs",new ExpandedSkill("준비 출동 추가","행성마다 준비 출동 +1회. 준비 중에 구매하면 이번 행성부터, 보스가 나온 뒤에는 다음 행성부터 적용됩니다.",4,2,"c_fuel") },
            { "boss_runs",new ExpandedSkill("보스 재도전 추가","행성마다 보스 도전 +1회. 구매 즉시 현재 행성의 남은 도전도 1회 늘어납니다.",4,1,"e_quest") },
            { "path_drone_focus", new ExpandedSkill("집중 편대","조준점 근처의 큰 잔해에 드론이 모여 공격합니다. 분산 편대와 하나만 선택합니다.",2,1,"d_n") },
            { "path_drone_focus_up", new ExpandedSkill("중장비 편대","집중 편대의 드론 한 발당 피해가 1 증가합니다.",2,1,"d_king") },
            { "path_drone_spread", new ExpandedSkill("분산 편대","드론들이 각자 다른 잔해를 맡습니다. 집중 편대와 하나만 선택합니다.",2,1,"d_n") },
            { "path_drone_spread_up", new ExpandedSkill("빠른 분산 수거","분산 편대의 공격 대기 시간이 25% 줄어듭니다.",2,1,"d_spd") },
            { "path_laser_focus", new ExpandedSkill("집중 조사","같은 잔해에 2초 안에 레이저를 다시 쏘면 피해가 20%씩, 최대 100% 증가합니다. 표적을 바꾸면 초기화됩니다. 회전 조사와 하나만 선택합니다.",1,1,"w_laser") },
            { "path_laser_focus_up", new ExpandedSkill("고출력 집중","집중 조사 레이저의 피해가 첫 타격부터 30% 증가합니다. 연속 명중 보너스에도 적용됩니다.",1,1,"w_laser") },
            { "path_laser_sweep", new ExpandedSkill("회전 조사","레이저가 좌우로 움직이며 세 번 훑습니다. 각 빔은 원래 위력의 45%입니다. 집중 조사와 하나만 선택합니다.",1,1,"w_laser") },
            { "path_laser_sweep_up", new ExpandedSkill("강한 회전 빔","회전 조사 빔 한 줄의 위력이 45%에서 60%로 증가합니다.",1,1,"w_laser") },
            { "path_mine_stick", new ExpandedSkill("붙는 기뢰","잔해에 닿은 기뢰가 달라붙어 따라가다가 1초 뒤 폭발합니다. 연쇄 기뢰와 함께 사용할 수 있습니다.",5,1,"w_mine") },
            { "path_mine_stick_up", new ExpandedSkill("강한 부착 폭발","붙는 기뢰의 폭발 피해가 50% 증가합니다.",5,1,"w_mine") },
            { "path_mine_chain", new ExpandedSkill("연쇄 기뢰","기뢰가 터지면 가까운 기뢰가 0.14초 간격으로 이어서 터집니다. 붙는 기뢰와 함께 사용할 수 있습니다.",5,1,"w_mine") },
            { "path_mine_chain_up", new ExpandedSkill("넓은 연쇄","다음 기뢰를 터뜨리는 연결 거리가 80에서 130으로 늘어납니다.",5,1,"w_mine") },
            { "path_frost_hold", new ExpandedSkill("집중 냉각","얼어 있는 잔해를 냉동 무기로 다시 맞히면 남은 동결 시간이 0.6초 늘어납니다. 최대 4초까지 유지합니다.",6,1,"w_frz") },
            { "path_frost_hold_up", new ExpandedSkill("깊은 냉각","반복 명중 시 동결 시간이 1초 늘어나고, 상한이 6초가 됩니다.",6,1,"w_frz") },
            { "path_frost_spread", new ExpandedSkill("퍼지는 냉기","얼어 있는 잔해를 부수면 바로 주변 잔해도 0.6초 동안 얼어붙습니다.",6,1,"w_frz") },
            { "path_frost_spread_up", new ExpandedSkill("넓은 냉기","퍼지는 냉기의 반경이 55에서 80으로, 동결 시간이 0.6초에서 1초로 늘어납니다.",6,1,"w_frz") },
            { "path_salvo_focus", new ExpandedSkill("집중 포화","전탄 발사를 조준점 주변 잔해에 집중합니다. 분산 포화와 하나만 선택합니다.",5,1,"v_volley") },
            { "path_salvo_focus_up", new ExpandedSkill("집중 탄막","집중 포화 중 발사하는 공격의 피해가 30% 증가합니다.",5,1,"v_volley") },
            { "path_salvo_spread", new ExpandedSkill("분산 포화","전탄 발사가 서로 다른 잔해를 먼저 조준합니다. 집중 포화와 하나만 선택합니다.",5,1,"v_volley") },
            { "path_salvo_spread_up", new ExpandedSkill("빠른 분산 발사","분산 포화의 연속 발사 간격이 20% 줄어듭니다.",5,1,"v_volley") },
            { "bh_pull", new ExpandedSkill("강한 흡입", "블랙홀이 잔해를 끌어당기는 힘이 40% 증가합니다.", 3, 1, "b_pr") },
            { "bh_ready", new ExpandedSkill("빠른 블랙홀", "출동 후 첫 블랙홀을 보장하는 명중 시점이 8초에서 5초로 빨라집니다.", 3, 1, "b_n") },
            { "nova_early", new ExpandedSkill("준비된 씨앗", "출동 3초 후 첫 초신성 씨앗이 나타납니다.", 4, 1, "n_seed") },
            { "laser_cycle", new ExpandedSkill("레이저 충전", "주포를 쏠 때 레이저가 발동할 확률이 35% 증가합니다.", 1, 1, "w_laser") },
            { "laser_pair", new ExpandedSkill("쌍발 레이저", "레이저 발사 시 근처 다른 잔해에도 위력 55%의 레이저를 쏩니다.", 3, 1, "w_laser") },
            { "rail_cycle", new ExpandedSkill("레일건 충전", "주포를 쏠 때 레일건이 발동할 확률이 35% 증가합니다.", 7, 1, "w_rail") },
            { "rail_width", new ExpandedSkill("넓은 관통", "레일건의 타격 폭이 40% 넓어집니다.", 7, 1, "w_rail") },
            { "rail_finish", new ExpandedSkill("관통 끝 폭발", "레일건이 마지막으로 관통한 잔해 위치가 짧게 뒤이어 폭발합니다.", 7, 1, "w_rail") },
            { "orb_fast", new ExpandedSkill("빠른 착탄", "포격이 떨어지기까지 기다리는 시간이 30% 줄어듭니다.", 8, 1, "w_orb") },
            { "orb_radius", new ExpandedSkill("넓은 포격", "포격 폭발의 반경이 25% 증가합니다.", 8, 1, "w_orb") },
            { "mine_fuse", new ExpandedSkill("빠른 기뢰", "설치한 기뢰가 작동하기까지 걸리는 시간이 0.4초에서 0.2초로 줄어듭니다.", 5, 1, "w_mine") },
            { "mine_stock", new ExpandedSkill("기뢰 추가 배치", "동시에 남겨 둘 수 있는 기뢰가 2개 늘어납니다.", 5, 1, "w_mine") },
            { "frost_hold", new ExpandedSkill("오래 얼리기", "잔해가 얼어 있는 시간이 0.8초 늘어납니다.", 6, 1, "w_frz") },
            { "frost_brittle", new ExpandedSkill("얼음 깨기", "얼어 있는 잔해에 주는 피해가 2배에서 2.7배로 증가합니다. 보스 추가 피해는 +25%에서 +40%로 증가합니다.", 6, 1, "w_frz") },
            { "cluster_cycle", new ExpandedSkill("분열탄 장전", "주포를 쏠 때 분열탄이 발동할 확률이 35% 증가합니다.", 9, 1, "w_clus") },
            { "cluster_radius", new ExpandedSkill("넓은 파편 폭발", "갈라진 파편의 폭발 반경이 25% 증가합니다.", 9, 1, "w_clus") },
            { "cluster_target", new ExpandedSkill("나눠 조준하기", "주변에 잔해가 여럿이면 파편이 서로 다른 잔해를 먼저 조준합니다.", 9, 1, "w_clus") },
            { "heat_hold", new ExpandedSkill("예열 유지", "사격을 잠깐 멈춰도 예열이 천천히 식습니다. 냉각 속도가 4분의 1로 줄어듭니다.", 3, 1, "c_spin") },
            { "fm_speed", new ExpandedSkill("빠른 미사일", "미사일이 표적을 향해 날아가는 속도가 40% 증가합니다.", 3, 1, "fm_c") },
            { "fm_lock", new ExpandedSkill("넓은 표적 탐색", "미사일이 조준점 주변에서 표적을 찾는 반경이 30% 넓어집니다.", 3, 1, "fm_c") },
            { "salvo_charge", new ExpandedSkill("전탄 충전", "공격으로 얻는 전탄 게이지가 단계마다 25% 증가합니다.", 5, 2, "v_volley") },
            { "salvo_opening", new ExpandedSkill("전탄 사전 충전", "보조 무기를 둘 이상 장착하면 전탄 게이지가 기본 20% 대신 50% 찬 상태로 출동합니다.", 5, 1, "v_volley") },
            { "salvo_duration", new ExpandedSkill("길게 퍼붓기", "전탄 발사 시간이 0.4초 늘어납니다.", 5, 1, "v_volley") },
            { "d_king", new ExpandedSkill("중장비 드론", "첫 번째 드론을 대형 드론으로 바꿉니다. 이 드론의 공격 피해가 3배가 됩니다.", 2, 1, "d_n") },
            { "b_after", new ExpandedSkill("재폭발", "블랙홀이 터진 자리가 0.5초 뒤 작은 범위로 한 번 더 폭발합니다.", 3, 1, "b_n") },
            { "c_first", new ExpandedSkill("첫 타격 강화", "아직 주포로 맞히지 않은 일반 잔해에 첫 주포 피해가 30% 증가합니다.", 3, 1, "c_pow") },
            { "c_crit", new ExpandedSkill("치명타", "공격이 더 강하게 적중할 확률을 높입니다. 단계별 치명타 확률: 12% / 24% / 40%.", 3, 3, "c_pow") },
            { "f_chainload", new ExpandedSkill("파괴 후 재장전", "잔해를 부수면 다음 주포 공격을 앞당깁니다. 연속 공격 간격은 최소 0.15초입니다.", 3, 1, "c_spin") },
            { "g_echo", new ExpandedSkill("후속 빔", "주포가 공격한 자리를 0.2초 뒤 위력 30%로 다시 공격합니다.", 2, 1, "w_laser") },
            { "g_pierce", new ExpandedSkill("옆 잔해 관통", "주포에 맞은 잔해와 가장 가까운 다른 잔해 하나에도 위력 30%로 빔을 쏩니다.", 2, 1, "w_rail") },
            { "g_curtain", new ExpandedSkill("가로 일제사격", "10초마다 조준점을 가로지르는 빔을 발사해 같은 줄의 잔해를 공격합니다.", 3, 1, "w_laser") },
            { "w_mine_b", new ExpandedSkill("추적 기뢰", "기뢰가 주변의 큰 잔해를 향해 천천히 이동합니다.", 5, 1, "w_mine") },
            { "w_orb_b", new ExpandedSkill("큰 잔해 조준", "포격을 발사할 때 조준점 근처의 큰 잔해 위치로 착탄점을 옮깁니다.", 8, 1, "w_orb") },
        };
        static readonly string[] RestoredRouteSkills = { "d_king","b_after","c_first","c_crit","f_chainload","g_echo","g_pierce","g_curtain","w_mine_b","w_orb_b" };
        public static bool IsExpandedSkill(string id) => ExpandedSkills.ContainsKey(id);
        static void ConfigureExpandedSkills()
        {
            foreach(var pair in ExpandedSkills)
            {
                string id=pair.Key;var info=pair.Value;
                RetiredIds.Remove(id); ZonePlan[id]=info.zone;
                Layout[id]=new TreeSpot { par="R",tile=1 }; IconAlias[id]=info.icon;
                int i=NodeIx[id];var n=Nodes[i];n.max=info.stages;n.seg=1;n.name=info.name;n.desc=info.description;Nodes[i]=n;
            }
        }
        void MigrateExpandedSkills(int version)
        {
            if(version>=48)return;
            // These slots were retired in v47. Refund their recorded payment once,
            // without altering any active purchased skill or its refund ledger.
            foreach(string id in RestoredRouteSkills)
            { int i=NodeIx[id]; S.cash+=S.skillPaid[i]; S.skillPaid[i]=0;S.lv[i]=0; }
        }
        static double CycleMultiplier(int level) => 1 + .35 * level;
        double ExpandedProc(int w) => w!=1 && w!=6 && w!=7 ? 1 :
            CycleMultiplier(Lv(w==1 ? "laser_cycle" : w==6 ? "cluster_cycle" : "rail_cycle"));
        (double x, double y) pairedLaserTip;
        void FirePairedLaser()
        {
            if(Lv("laser_pair")==0)return;
            double x=R.ax,y=R.ay; Junk target=null;double nearest=130*130;
            foreach(var d in R.junk)
            {
                double dx=d.x-x,dy=d.y-y,dd=dx*dx+dy*dy;
                if(d.dead || dd<Math.Pow(LaserR+JR(d),2) || dd>=nearest)continue;
                target=d;nearest=dd;
            }
            if(target==null)return;
            double power=wMul;
            pairedLaserTip = Lv("path_laser_sweep") > 0 ? LaunchSide(1, x, y) : SideOrigin(1, x, y);
            try { R.ax=target.x;R.ay=target.y;wMul*=.55;secondaryLaser=true;Laser(); }
            finally { R.ax=x;R.ay=y;wMul=power;secondaryLaser=false; }
        }
    }
}
