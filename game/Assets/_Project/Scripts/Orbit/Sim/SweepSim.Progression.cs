namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // First arrival at Jupiter starts the observation-focused phase. Kept across clones.
        public const int AutoUnlockZone = 4;
        public bool AutoUnlocked => M.bestZone >= AutoUnlockZone || ZoneOpen >= AutoUnlockZone;
    }
}
