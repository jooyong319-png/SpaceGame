using System;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // Arrival order, not planet IDs (the asteroid belt is the fourth destination).
        public static readonly int[] ResearchZones = { 2, 3, 4, 1, 7, 8, 4, 5, 6, 3, 3, 5, 5 };
        string ResearchFlag(int route) => "research:" + M.clone + ":" + Ship + ":" + route;
        public bool ResearchSeen(int route) => M.flags.Contains(ResearchFlag(route));
        public bool ResearchVisible(int route) => route >= 0 && route < ResearchZones.Length &&
            (ZoneOpen >= ResearchZones[route] || RouteInvested(route) > 0 || ResearchSeen(route));
        public bool MarkResearchSeen(int route)
        {
            if (!ResearchVisible(route) || ResearchSeen(route)) return false;
            M.flags.Add(ResearchFlag(route)); return true;
        }
        void PreserveOwnedResearch()
        {
            // Old price-only purchases remain available, even after a full refund/reload.
            for (int route = 0; route < ResearchZones.Length; route++)
                if (RouteInvested(route) > 0) MarkResearchSeen(route);
        }
        public string ResearchRole(int route)
        {
            string[] ko = { "잔해를 자동 공격하고 수거", "잔해를 모아 한꺼번에 폭발", "잔해를 흡수해 커지는 폭발", "조준한 방향을 길게 관통", "일직선의 잔해를 강하게 관통", "지정한 위치에 포탄 투하", "접근한 잔해를 폭발로 공격", "잔해를 얼려 움직임을 멈춤", "탄이 갈라져 여러 곳을 공격", "계속 공격할수록 주포 강화", "현재 주포의 공격 방식 강화", "여러 탄을 연속으로 발사", "주변 잔해에 번개를 쏘고 폭발" };
            string[] en = { "Automatically attack and collect", "Gather debris, then detonate", "Feed debris into a growing blast", "Pierce debris along your aim", "A powerful straight-line shot", "Bombard a chosen location", "Explode near approaching debris", "Freeze debris in place", "Split shots across several targets", "Sustained fire powers up your gun", "Improve your main weapon", "Fire a rapid volley of shots", "Zap nearby debris, then explode" };
            return Loc.En ? en[route] : ko[route];
        }
    }
}
