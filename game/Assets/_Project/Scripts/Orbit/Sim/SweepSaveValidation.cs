using System;

namespace SalvageRun.Orbit.Sim
{
    public static class SweepSaveValidation
    {
        static bool Nonnegative(double value) => !double.IsNaN(value) && !double.IsInfinity(value) && value >= 0;

        public static void Validate(SweepState state, SweepMeta meta)
        {
            if (state == null || meta == null) throw new FormatException("Incomplete save pair");
            if (state.version <= 0 || state.version > SweepState.CurrentVersion) throw new FormatException("Unsupported save version");
            if (state.version < 35) return;
            if (state.lv == null || state.lv.Length == 0 || Array.Exists(state.lv, level => level < 0)) throw new FormatException("Invalid saved upgrades");
            if (state.version == 35 && state.lv.Length != 130) throw new FormatException("Invalid version 35 upgrade count");
            if (state.version == 36 && state.lv.Length != 145) throw new FormatException("Invalid version 36 upgrade count");
            if (state.version == 37 && state.lv.Length != 166) throw new FormatException("Invalid version 37 upgrade count");
            if (state.version == 38 && state.lv.Length != 190) throw new FormatException("Invalid version 38 upgrade count");
            if ((state.version == 39 || state.version == 40) && state.lv.Length != 194) throw new FormatException("Invalid old upgrade count");
            if (state.version == 41 && state.lv.Length != 221) throw new FormatException("Invalid version 41 upgrade count");   // 임시값
            if (state.version == 42 && state.lv.Length != 247) throw new FormatException("Invalid version 42 upgrade count");   // 임시값
            if (state.version == 43 && state.lv.Length != 272) throw new FormatException("Invalid version 43 upgrade count");   // 임시값
            if (state.version == 44 && state.lv.Length != 273) throw new FormatException("Invalid version 44 upgrade count");   // 임시값
            // Version 45 shipped both before and just after the two Moon stats were appended.
            if (state.version == 45 && state.lv.Length != 283 && state.lv.Length != 285) throw new FormatException("Invalid version 45 upgrade count");
            if (state.version == 46 && state.lv.Length != 285) throw new FormatException("Invalid version 46 upgrade count");
            if (state.skillLedgerVersion > 0 && (state.skillPaid == null || state.skillPaid.Length != state.lv.Length || Array.Exists(state.skillPaid, value => !Nonnegative(value)))) throw new FormatException("Invalid skill purchase ledger");
            if (state.version == 47 && state.lv.Length != 286) throw new FormatException("Invalid version 47 upgrade count");
            if (state.version == 48 && state.lv.Length != 309) throw new FormatException("Invalid version 48 upgrade count");
            if (state.version == 49 && state.lv.Length != 329) throw new FormatException("Invalid version 49 upgrade count");
            if (state.version == 50 && state.lv.Length != 331) throw new FormatException("Invalid version 50 upgrade count");
            if (state.version == 51 && state.lv.Length != 339) throw new FormatException("Invalid version 51 upgrade count");
            if ((state.version == 52 || state.version == 53) && state.lv.Length != 340) throw new FormatException("Invalid pre-awakening upgrade count");
            if (state.version == 54 && state.lv.Length != 342) throw new FormatException("Invalid nova upgrade count");
            if (state.version >= 55 && state.lv.Length != SweepSim.NodeCount) throw new FormatException("Invalid current upgrade count");
            if (!Nonnegative(state.gateShellUsed) || !Nonnegative(state.gateCutUsed)) throw new FormatException("Invalid gate extra damage");
            if (!Nonnegative(state.savedShellBudget)) throw new FormatException("Invalid saved shell budget");
            if (state.gateNailHits < 0 || state.gateNailHits > 9 || state.gateNailUses < 0 || state.gateNailUses > 3) throw new FormatException("Invalid gate nail progress");   // 임시값
            if (!Nonnegative(state.cash) || !Nonnegative(state.startedAt)) throw new FormatException("Invalid company balance");
            if (!Nonnegative(state.gateMax) || state.gateRuns < 0) throw new FormatException("Invalid gate progress");
            if (state.orbit < 0 || state.orbit >= SweepSim.Orbits.Length || (state.orbit == SweepSim.Mobius && !meta.endless)) throw new FormatException("Invalid saved progress");
            if (state.tapeReward < 0 || meta.earnedTapes < 0 || (state.version >= 53 && meta.spentTapes > meta.earnedTapes))
                throw new FormatException("Invalid tape balance");
            if (meta.spentTapes < 0 || meta.keepsakes < 0 || meta.keepsakes >> SweepSim.Keepsakes.Length != 0) throw new FormatException("Invalid keepsake ledger");
            if (meta.clone < 1 || meta.bestZone < 0 || !Nonnegative(meta.playSeconds) || meta.news == null || meta.flags == null || meta.history == null) throw new FormatException("Invalid company records");
        }
    }
}
