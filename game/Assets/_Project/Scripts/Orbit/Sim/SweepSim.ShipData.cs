using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // 💳 배 값 (09-30 사장님 「배 사기가 쉽다 — 파산을 많이 한 사람이 모으게」): 파산 신용은 청구서 3장 ≈ 20 · 5장 ≈ 50 · 11장 ≈ 270
        //    → 처음 60~200 으로 올렸다가 사장님 「딱 반으로」 → 30~100. 산탄선은 초반 파산 한두 번, 분열탄선은 청구서 5~6장 파산 두어 번. 합 395 (격납고 강화와 나눠 쓴다)
        public struct ShipDef { public string id, name, weapon, trait, desc; public int price; }
        public static readonly ShipDef[] Ships =
        {
            new ShipDef { id = "old",     name = Loc.T("낡은 청소선"), weapon = Loc.T("빔"),   trait = Loc.T("무난"), price = 0, desc = Loc.T("처음부터 있는 배. 한 점을 겨누는 빔 · 특출난 건 없지만 모자란 것도 없음") },
            new ShipDef { id = "scatter", name = Loc.T("산탄선"),      weapon = Loc.T("산탄"), trait = Loc.T("연쇄"), price = 30, desc = Loc.T("넓게 퍼지는 산탄. 가까울수록 강하고 멀수록 약함 · 몰린 잔해를 한 번에 터뜨려 연쇄 시작") },
            new ShipDef { id = "harpoon", name = Loc.T("작살선"),      weapon = Loc.T("작살"), trait = Loc.T("이어 튀기"), price = 50, desc = Loc.T("잔해를 맞히고 다음 잔해로 튀는 작살 · 튈수록 약해짐 · 모인 잔해에 강함") },
            new ShipDef { id = "tesla",   name = Loc.T("전격선"),      weapon = Loc.T("전기 구체"), trait = Loc.T("지지기"), price = 85, desc = Loc.T("전기 구체를 던짐 · 날며 둘레에 번개 · 도착하면 잠시 뒤 폭발") },   // 09-27 사장님 「레일건 말고 전기로 무언가 — 전기 구체를 범위로 던진다든가」
            new ShipDef { id = "missile", name = Loc.T("미사일선"),    weapon = Loc.T("유도 미사일"), trait = Loc.T("일제 사격"), price = 60, desc = Loc.T("미사일 4발이 조준점 둘레 잔해를 하나씩 추적 · 흩어진 무리에 강함") },   // 09-27 사장님 「유도 미사일이 그나마 낫네」 (시안 X4byMmYEwkfh7u9rat8pML)
            new ShipDef { id = "frost",   name = Loc.T("냉동선"),      weapon = Loc.T("서리 포"), trait = Loc.T("얼려 깨기"), price = 70, desc = Loc.T("조준점에 서리 폭발 · 언 잔해는 피해 ×2 · 언 채 부서지면 주변 타격") },   // 09-27 사장님 「냉동이랑 분열탄선은 할만할듯」 (시안 MTRmPv5Fe9bgvb1Xcq4Tii)
            new ShipDef { id = "cluster", name = Loc.T("분열탄선"),    weapon = Loc.T("분열 포탄"), trait = Loc.T("흩뿌리기"), price = 100, desc = Loc.T("포탄이 터지며 파편 4개로 분열 · 몰린 곳에 강함 · 떨어지는 동안 잔해가 움직임") },
            new ShipDef { id = "laser",   name = Loc.T("레이저선"),    weapon = Loc.T("집속 광선"), trait = Loc.T("열 계승 절단"), price = 80, desc = Loc.T("자동 고정 · 열 ×1~5 · 부수면 열 이어받음 · 녹은 방울") },   // 🔴 11-05 사장님 「꾹 누르면 레이저처럼 쭉」 (배 번호 7)
        };
        public static bool ShipGone(int i) => Ships[i].id == "scatter";       // 🚫 10-17 사장님 「산탄선 진짜 별로 · 지워도 될 듯」 — 번호가 밀리지 않게 목록에서만 뺀다
        // 🔫 11-08 배 가게를 없애고 주포 특화의 「주포 형태」 칸으로 — 배 번호는 그대로 (탄 · 그림 · 소리 코드는 Ship 을 본다)
        public static readonly string[] FormNode = { null, null, "f_harpoon", "f_tesla", "f_missile", "f_frost", "f_clus", "f_laser" };
        public int FormShip => Converting ? LegacyFormShip() : GearMain != null ? GearMain.kind + 2 : 0;   // 주포 장비 종류 + 2 · 변환 중에만 옛 형태 칸 (SweepSim.Legacy.cs)
        public bool FormChosen => FormShip > 0;
        public static bool IsForm(string id) => Array.IndexOf(FormNode, id) > 1;
        public int Ship => spareNow ? S.spare : ZoneOpen < 2 ? 0 : FormShip;
        public bool ShipOwned(int i) => i == 0 || (M.shipsOwned & (1 << i)) != 0;
        public bool BuyShip(int i) { if (i <= 0 || i >= Ships.Length || ShipGone(i) || ShipOwned(i) || M.credit < Ships[i].price) return false; M.credit -= Ships[i].price; M.shipsOwned |= 1 << i; M.ship = i; return true; }
        public void SelectShip(int i) { if (i >= 0 && i < Ships.Length && ShipOwned(i)) M.ship = i; }
        // 🎨 트리 칸 이름 · 설명 — 배마다 (산탄선이면 빔 칸이 산탄 칸으로 읽힌다 · 09-26)
        static readonly System.Collections.Generic.Dictionary<string, string[]> ScatterNode = new System.Collections.Generic.Dictionary<string, string[]>
        {
            { "c_pow", new[] { Loc.T("산탄 위력"), Loc.T("알 하나 피해 +1 (단계마다) · 가까이 쏠수록 강함") } },
            { "c_rad", new[] { Loc.T("산탄 퍼짐"), Loc.T("퍼지는 원 반지름 +6 (단계마다) · 처음부터 38") } },
            { "c_spd", new[] { Loc.T("산탄 증폭"), Loc.T("산탄 화력 +10% (단계마다)") } },
        };
        static readonly System.Collections.Generic.Dictionary<string, string[]> HarpoonNode = new System.Collections.Generic.Dictionary<string, string[]>
        {
            { "c_pow", new[] { Loc.T("작살 위력"), Loc.T("작살 피해 +1 · 첫 타 ×2.5 · 튈 때마다 10%씩 약해짐") } },
            { "c_rad", new[] { Loc.T("작살 튀기"), Loc.T("튀는 수 +2 · 튀는 반경 +15 (처음 3번 · 먼 행성일수록 +1)") } },
            { "c_spd", new[] { Loc.T("작살 증폭"), Loc.T("모든 피해 +10% (보조 무기 포함)") } },
        };
        static readonly System.Collections.Generic.Dictionary<string, string[]> MissileNode = new System.Collections.Generic.Dictionary<string, string[]>
        {
            { "c_pow", new[] { Loc.T("미사일 위력"), Loc.T("미사일 한 발 피해 +1") } },
            { "c_rad", new[] { Loc.T("탐지 범위 · 발 수"), Loc.T("미사일 +1발 · 탐지 범위 +10 (처음 4발)") } },   // 10-10 사장님 「발 수는 범위 쪽에」
            { "c_spd", new[] { Loc.T("미사일 증폭"), Loc.T("모든 피해 +10% (보조 무기 포함)") } },
        };
        static readonly System.Collections.Generic.Dictionary<string, string[]> FrostNode = new System.Collections.Generic.Dictionary<string, string[]>
        {
            { "c_pow", new[] { Loc.T("서리 위력"), Loc.T("서리 피해 +1 · 언 잔해는 피해 ×2") } },
            { "c_rad", new[] { Loc.T("서리 원"), Loc.T("서리 원 반지름 +6 (처음 44)") } },
            { "c_spd", new[] { Loc.T("냉기 증폭"), Loc.T("모든 피해 +10% (보조 무기 포함)") } },
        };
        static readonly System.Collections.Generic.Dictionary<string, string[]> ClusNode = new System.Collections.Generic.Dictionary<string, string[]>
        {
            { "c_pow", new[] { Loc.T("포탄 위력"), Loc.T("포탄 · 파편 피해 +1") } },
            { "c_rad", new[] { Loc.T("파편 수"), Loc.T("포탄 폭발 범위 +5 · 3단계마다 파편 +1 (처음 4개)") } },
            { "c_spd", new[] { Loc.T("분열 증폭"), Loc.T("모든 피해 +10% (보조 무기 포함)") } },
        };
        static readonly System.Collections.Generic.Dictionary<string, string[]> TeslaNode = new System.Collections.Generic.Dictionary<string, string[]>
        {
            { "c_pow", new[] { Loc.T("전기 위력"), Loc.T("번개 · 폭발 피해 +1") } },
            { "c_rad", new[] { Loc.T("구체 크기"), Loc.T("번개 범위 +10 · 폭발 범위 +8 · 3단계마다 번개 +1줄") } },
            { "c_spd", new[] { Loc.T("전기 증폭"), Loc.T("모든 피해 +10% (보조 무기 포함)") } },
        };
        static readonly System.Collections.Generic.Dictionary<string, string[]> LaserNode = new System.Collections.Generic.Dictionary<string, string[]>
        {
            { "c_pow", new[] { Loc.T("레이저 위력"), Loc.T("빔 피해 +1") } },
            { "c_rad", new[] { Loc.T("빔 굵기"), Loc.T("빔이 굵어짐") } },
            { "c_spd", new[] { Loc.T("레이저 증폭"), Loc.T("모든 피해 +10% (보조 무기 포함)") } },
        };
        System.Collections.Generic.Dictionary<string, string[]> ShipNode => Ship == LaserShip ? LaserNode : Ship == 1 ? ScatterNode : Ship == 2 ? HarpoonNode : Ship == 3 ? TeslaNode : Ship == 4 ? MissileNode : Ship == 5 ? FrostNode : Ship == 6 ? ClusNode : null;
        public string NodeName(int i) => Nodes[i].id == "r_spare" && S.spare >= 2 && S.spare <= 6 ? Nodes[i].name + " · " + SpareName(S.spare) : ShipNode != null && ShipNode.TryGetValue(Nodes[i].id, out var a) ? a[0] : Nodes[i].name;
        public static string SpareName(int k) => Nodes[NodeIx[FormNode[k]]].name.Replace(Loc.T("◇ 주포 형태 · "), "");   // ◇ 예비 포신 형태 이름
        public string NodeDesc(int i)
        {
            string text = BaseNodeDesc(i), id = Nodes[i].id;
            { var dl = DeepLine(id); if (dl != null && Nodes[i].max > BaseMax(i)) text += "\n" + dl; }   // 🌳 11-13 세분화 뒤 단계
            if (id == "c_find" || id == "d_fix" || id == "m3_heat" || id == "s_recycle" || id == "k_supply" || id == "v_legfuel" || id == "s_cell")
                text += "\n" + Loc.T("연료 회복은 판마다 탱크의 35%까지");
            if (IsForm(id)) { int fk = Array.IndexOf(FormNode, id); if (fk >= 2 && (FormPow0[fk] < 1 || fk == LaserShip && LzPierce0 < LzPierceFull)) text += "\n" + Loc.T("처음엔 손에 덜 익음 · 전용 칸을 살수록 · 먼 행성일수록 강해짐"); }   // 🔫 11-15 손에 익히기
            else if (FormOf(id) != null && (id.EndsWith("_a") || id.EndsWith("_b"))) text += "\n" + Loc.T("형태가 손에 익음 (주포 세기 회복)");
            if (IsStrangeNode(id)) text += "\n" + Loc.T("성간 공간 도착 시 자동 각성");   // 🌌 11-18 특수 무기
            return text;
        }
        string BaseNodeDesc(int i) => Nodes[i].id == "w_hub" ? Loc.T("주포 형태 · 보조 무기의 시작 · 보조 무기는 행성마다 1종 · 3개까지 · 특수 칸 3은 천왕성부터 따로") : ShipNode != null && ShipNode.TryGetValue(Nodes[i].id, out var a) ? a[1] : Nodes[i].desc;
        public double ShipGateK => Ship == 1 ? 0.6 : Ship == 2 ? 1.0 : Ship == 3 ? 2.0 : Ship == 4 ? 0.4 : Ship == 5 ? FrostGateK : Ship == 6 ? ClusGateK : 1;   // 미사일은 날아가는 사이 흩어져 관문엔 덜 박힌다 · 전격 한 발 ≈ 빔 × 2 (번개 여럿 + 펑) · 미사일 한 발 = 빔 × MissileK         // 🛰 관문 체력은 배 무기가 한 방에 주는 만큼으로 (산탄 한 알은 약하다)
        public double ScatterR => (38 + 6 * Lv("c_rad")) * (1 + Part("rad")) * (1 + 0.04 * Up(2)) * RadK;   // 🗺 11-13 맵 √배   // 산탄 — 처음부터 넓다

        // ───────────────────────── 의뢰 (§4-4) — kind: 0 금고 1 연료통 2 조각 3 위성 4 연쇄 5 탱크 6 압축 7 큰 잔해 8 압류

    }
}
