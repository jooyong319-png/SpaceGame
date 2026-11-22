using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 🔁 변환 전용 — 장비 개편(11-20) 전 규칙에서 남은 것은 이 파일뿐이다.
    //    게임은 늘 장비 규칙으로 돈다. S.gearV 0 인 순간은 생성자 · 파산 안에서 GearMigrate 가 끝나기 전뿐 (옛 저장 · 새 회사 모두 여기서 장비로 바뀐다).
    //    그 순간에만 옛 형태 · 무기 칸 레벨(S.lv)을 그대로 읽어 장비로 옮긴다. 다른 곳에서 옛 규칙 분기를 새로 만들지 말 것.
    public sealed partial class SweepSim
    {
        /// <summary>변환 전용 — GearMigrate 전 (S.gearV 0). Lv · FormShip 이 옛 칸 레벨을 읽는다</summary>
        bool Converting => S.gearV <= 0;

        static int[] formIx;
        /// <summary>변환 전용 — 옛 주포 형태 칸(f_harpoon …)에서 고른 형태 번호 (없으면 0)</summary>
        int LegacyFormShip()
        {
            if (formIx == null) { formIx = new int[FormNode.Length]; for (int k = 2; k < FormNode.Length; k++) formIx[k] = NodeAt(FormNode[k]); }
            for (int k = 2; k < formIx.Length; k++) if (formIx[k] >= 0 && S.lv[formIx[k]] > 0) return k;
            return 0;
        }

        /// <summary>변환 전용 — t_main 을 늘 보유로 (ApplyPerm · 새 회사 · 옛 저장). 옛 배를 산 회사는 그 형태 칸을 찍어 두어 GearMigrate 가 그 주포 장비로 옮긴다 (11-08 규칙)</summary>
        void GrantMainGun()
        {
            if (!NodeIx.TryGetValue("t_main", out int tm)) return;
            if (S.lv[tm] >= 1) return;
            S.lv[tm] = 1;
            if (!FormChosen && OldShip >= 2 && OldShip < FormNode.Length && FormNode[OldShip] != null) S.lv[NodeIx[FormNode[OldShip]]] = 1;
        }
        int OldShip => M.ship >= 0 && M.ship < Ships.Length && ShipOwned(M.ship) && !ShipGone(M.ship) ? M.ship : 0;   // 옛 배 가게에서 고른 배

        /// <summary>변환 전용 — 장비 목록 정리 · 아직 안 바뀐 저장(새 회사 포함)은 옛 형태 · 무기 · 부품 칸을 장비로 옮기고 옮긴 칸 값 절반 환급</summary>
        void GearMigrate()
        {
            if (S.gear == null) S.gear = new List<GearItem>(); if (S.gearInbox == null) S.gearInbox = new List<GearItem>(); if (S.gearChoices == null) S.gearChoices = new List<GearItem>(); if (S.gearDrops == null) S.gearDrops = new List<GearItem>();
            if (S.gearEquipped == null || S.gearEquipped.Length != 9) S.gearEquipped = new int[9]; if (S.gearFusionFails == null || S.gearFusionFails.Length != 3) S.gearFusionFails = new int[3];
            if (S.gearV > 0)
            {
                foreach (var item in S.gear) if (item.id >= S.gearNextId) S.gearNextId = item.id + 1;
                foreach (var item in S.gearInbox) if (item.id >= S.gearNextId) S.gearNextId = item.id + 1;
                foreach (var item in S.gearChoices) if (item.id >= S.gearNextId) S.gearNextId = item.id + 1;
                foreach (var item in S.gearDrops) if (item.id >= S.gearNextId) S.gearNextId = item.id + 1;
                GearFlushLegacy();   // 11-23 대기함 · 끝내지 못한 재련 정리
                if (GearMain == null) { GearItem fallback = null; foreach (var item in S.gear) if (item.kind < 6) { fallback = item; break; } if (fallback == null) { fallback = GearCreate(0, 0); GearReceive(fallback); } GearEquip(fallback.id, 0); }
                return;
            }
            S.gearSeed = unchecked(gearStartSeed + M.company * 7919);
            int oldShip = FormShip, oldRank = Math.Max(1, Frontier + 1);
            var main = GearCreate(Math.Max(0, oldShip - 2), oldShip >= 2 ? S.lv[NodeAt(FormKey[oldShip] + "_x")] > 0 ? 3 : S.lv[NodeAt(FormKey[oldShip] + "_b")] > 0 ? 2 : 1 : 0, oldRank);
            if (oldShip >= 2) main.enhance = Math.Min(10, S.lv[NodeAt(FormKey[oldShip] + "_a")] * 2 + S.lv[NodeAt(FormKey[oldShip] + "_c")] * 2);
            S.gear.Add(main); GearEquip(main.id, 0);
            int slot = 1;
            foreach (int w in GearSubWeapon)
            {
                string p = WeaponNode[w]; if (S.lv[NodeAt(p)] <= 0) continue;
                int kind = GearSubFirst + Array.IndexOf(GearSubWeapon, w), rarity = S.lv[NodeAt(p + "_x")] > 0 ? 3 : S.lv[NodeAt(p + "_a")] > 0 ? 2 : 1;
                var item = GearCreate(kind, rarity, oldRank); item.enhance = Math.Min(10, 2 * S.lv[NodeAt(p + "_u")] + 2 * S.lv[NodeAt(p + "_e")]);
                if (slot <= WeaponMax) { S.gear.Add(item); GearEquip(item.id, slot++); } else GearReceive(item);
            }
            for (int part = 0; part < 5; part++)
            {
                int id = S.parts[part]; if (id < 0 || id >= Parts.Defs.Length) continue;
                var item = GearCreate(GearPartFirst + part, Parts.Defs[id].rar, oldRank); item.template = id; item.lines.Clear();
                for (int j = 0; j < Parts.Defs[id].k.Length; j++) if (Parts.Defs[id].k[j] != Parts.RetireKey) item.lines.Add(new GearLine { key = Parts.Defs[id].k[j], value = Parts.Defs[id].v[j] });
                S.gear.Add(item); GearEquip(item.id, part + 4);
            }
            for (int i = 0; i < NodeCount; i++) if (GearMovedNode(Nodes[i].id) && S.lv[i] > 0)
            {
                int old = S.lv[i]; int keep = IsForm(Nodes[i].id) || IsWeaponNode(Nodes[i].id) ? 1 : 0;
                for (int level = keep; level < old; level++) S.cash += CostOf(i, level) * 0.5;
                S.lv[i] = 0;
            }
            S.gearV = 1;
            if (S.shop != null) S.shop.Clear();
            GearOpenChoice();
        }
    }
}
