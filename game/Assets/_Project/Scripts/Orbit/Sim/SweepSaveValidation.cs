using System;

namespace SalvageRun.Orbit.Sim
{
    public static class SweepSaveValidation
    {
        static bool Nonnegative(double value) => !double.IsNaN(value) && !double.IsInfinity(value) && value >= 0;

        public static void Validate(SweepState state, SweepMeta meta)
        {
            if (state == null || meta == null) throw new FormatException("Incomplete save pair");
            if (state.version <= 0 || state.version > new SweepState().version) throw new FormatException("Unsupported save version");
            if (state.lv == null || state.lv.Length == 0 || Array.Exists(state.lv, level => level < 0)) throw new FormatException("Invalid saved upgrades");
            if (state.version == 34 && state.lv.Length != SweepSim.NodeCount) throw new FormatException("Invalid current upgrade count");
            if (!Nonnegative(state.cash) || !Nonnegative(state.debt) || !Nonnegative(state.creditPending) || !Nonnegative(state.startedAt)) throw new FormatException("Invalid company balance");
            if (state.bill < 0 || state.bill > SweepSim.Bills.Length || state.orbit < 0 || state.orbit >= SweepSim.Orbits.Length) throw new FormatException("Invalid saved progress");
            if (meta.company < 1 || !Nonnegative(meta.credit) || !Nonnegative(meta.playSeconds) || meta.news == null || meta.flags == null || meta.history == null) throw new FormatException("Invalid company records");
        }
    }
}
