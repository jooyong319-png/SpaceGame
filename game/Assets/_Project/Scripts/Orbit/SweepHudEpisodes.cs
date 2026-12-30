using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        const float EarthDesk=2.18f, RecordStart=3.18f, DustLift=1.88f, LogoFound=3.32f;
        const float PlateFound=1.62f, SerialRead=2.95f, LaunchMatch=4.38f;
        const float TapeSlot=1.97f, TapePlays=3.55f, EarlierShip=4.56f;
        const float CallIn=2.03f, FirstContact=3.88f, SignalCut=6.04f;
        const float CargoHold=2.06f, CargoOpens=3.22f, Consignee=4.8f;
        const float SecondDock=2.02f, ThirdDock=3.93f, DockHistory=5.28f;
        const float UndoEdit=1.9f, CrashContact=3.4f, NextPod=4.6f, CutProof=5.87f;
        const float GateApproved=2.21f, Dispatch=3.11f, DebrisRelease=3.94f, RatingSpike=5.42f;
        const float TapeErased=1.64f, BackupOne=2.83f, AllCopies=4.96f, SavedVoice=5.96f;
        const float VaultDoors=1.73f, LastSeat=3.68f, NextShift=5.68f;

        internal float BroadcastLevel => sim.HomeFlight ?
            1f-Mathf.SmoothStep(0,1,((float)sim.R.t-31.5f)/.58f) : FirstAccident && castPhase <= 3 ? .18f :
            sim.M.awaitingSignOff ? .35f : radioT > 0 && flow == 2 ? .78f : 1f;
    }
}
