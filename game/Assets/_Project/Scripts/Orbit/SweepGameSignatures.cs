using System;
using UnityEngine;
using SalvageRun.Orbit.Sim;
namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        static readonly Color32[] SignatureInk={
            new Color32(255,115,47,255), new Color32(255,207,75,255), new Color32(255,149,78,255),
            new Color32(255,198,61,255), new Color32(255,89,47,255), new Color32(97,221,255,255),
            new Color32(190,151,255,255),new Color32(87,187,255,255),new Color32(255,159,72,255),
            new Color32(113,241,255,255),new Color32(255,222,85,255),new Color32(208,133,255,255)
        };
        public Color32 SignatureColor => SignatureInk[Mathf.Clamp((int)sim.Boss.kind-(int)BossPatternKind.StationCore,0,11)];
        int sigSerial=-1, sigPhase, sigStep;
        bool vaultCue,finalCue;
        int drillBeat,cinchStep,engineStop;
        BossPatternState sigSounds;
        void SignatureAudio(BossPatternState b)
        {
            if(sigSounds!=b || sigSerial!=b.serial){
                sigSounds=b;sigSerial=b.serial;sigPhase=sigStep=drillBeat=cinchStep=engineStop=0;vaultCue=finalCue=false;
                OrbitSfx.Play("peril",.72f,.1f,0);
                OrbitSfx.PlayPitch("boss_gather",.74f,.85f+.06f*sim.BossRank);
            }
            if(b.phase!=sigPhase) {
                sigPhase=b.phase;
                if(b.phase==2 && !sim.IsOuterSignature) {
                    string id=b.kind==BossPatternKind.StationCore?"station_turbine":
                        b.kind==BossPatternKind.Sandstorm?"boss_sand":
                        b.kind==BossPatternKind.GreatSpot?"boss_vortex":
                        b.kind==BossPatternKind.IceRing?"freeze_cast":
                        b.kind==BossPatternKind.EngineJump?"engine_skip":"boss_lock";
                    OrbitSfx.PlayPitch(id,.78f,1);
                }
                if(b.phase==3) {
                    string id=b.kind==BossPatternKind.StationCore?(b.success?"station_break":"station_windup"):
                        b.success?"boss_signal_clear":b.kind==BossPatternKind.MoonVault?"boss_shield_clamp":
                        b.kind==BossPatternKind.GreatSpot?"boss_scrap_pack":
                        b.kind==BossPatternKind.OreSeam?"boss_rush":
                        b.kind==BossPatternKind.EngineJump?"flare_focus":
                        b.kind==BossPatternKind.IceRing?"freeze_cast":"boss_charge_rush";
                    if(b.success || !sim.IsOuterSignature)OrbitSfx.PlayPitch(id,.84f,b.kind==BossPatternKind.MoonVault?.74f:1);
                }
            }
            if(b.phase==2 && b.kind==BossPatternKind.Sandstorm && b.t>=drillBeat*.85) {
                drillBeat++;
                OrbitSfx.PlayPitch("drill_spin",.45f+.04f*drillBeat,.69f+.085f*drillBeat);
            }
            if(b.phase==2 && b.kind==BossPatternKind.GreatSpot) {
                // One rising note per milestone, not every frame or every muzzle hit.
                int step=(int)(b.signature.progress*4);
                if(step>cinchStep){
                    cinchStep=step;
                    OrbitSfx.PlayPitch("boss_cinch",.65f,.73f+.16f*step);
                }
            }
            if(b.kind==BossPatternKind.EngineJump && sim.EngineVisible && b.step>engineStop) {
                engineStop=b.step;
                OrbitSfx.PlayPitch("boss_nozzle",.66f,.91f+.11f*b.step);
            }
            if(b.phase==2 && !finalCue && b.duration-b.t<=.74) {
                finalCue=true;
                string cue=b.kind==BossPatternKind.SolarBurst?"flare_focus":
                    b.kind==BossPatternKind.RiftTear?"breach":
                    b.kind==BossPatternKind.CometFall?"boss_rush":
                    b.kind==BossPatternKind.IceRing?"ice_crack":null;
                if(cue!=null)OrbitSfx.PlayPitch(cue,.72f,.9f);
            }
            if(b.kind==BossPatternKind.MoonVault) {
                if(sim.MoonExposed&&!vaultCue){
                    OrbitSfx.PlayPitch("vent_ignite",.67f,1);
                    OrbitSfx.PlayPitch("boss_chime",.63f,1.22f);
                }
                vaultCue=sim.MoonExposed;
            }
            if(b.step>sigStep) {
                sigStep=b.step;
                string id=b.kind==BossPatternKind.EngineJump&&!b.success?"engine_skip":b.kind==BossPatternKind.IceRing?"ice_crack":
                    b.kind==BossPatternKind.StationCore?"station_strike":b.kind==BossPatternKind.OreSeam?"boss_ore":"boss_signal_break";
                OrbitSfx.PlayPitch(id,.72f,.85f+.08f*b.step);
            }
            if(b.hitsTaken>bpHits && !sim.IsOuterSignature) {
                OrbitSfx.Play("boss_contact",1,0,0);
                if(b.kind==BossPatternKind.IceRing)OrbitSfx.PlayPitch("ice_crack",.81f,.89f);
                if(b.kind==BossPatternKind.GreatSpot)OrbitSfx.PlayPitch("boss_scrap_burst",.73f,.81f);
                if(!GentleHazards){shake=Mathf.Max(shake,.24f);hitStop=Mathf.Max(hitStop,.065f);}
            }
            bpHits=b.hitsTaken;
        }
        void DrawSignature(Junk g,BossPatternState b)
        {
            SignatureAudio(b);
            DrawSignatureBackdrop();
            if(SectorRigActive)PoseSectorHull(g,b);
            var c=BPos(g.x,g.y);
            if(sim.IsOuterSignature&&sim.R.hazards.Count!=0) {
                DrawFlightHazards(sim.R);
            }
            else {
                if(StationRigActive)DrawStation(g,b,c);
                else if(sim.IsOuterSignature)DrawSectorEmitter(b,c);
            }
            if (SectorRigActive && !sim.IsOuterSignature) {
                switch(b.kind) {
                    case BossPatternKind.MoonVault: DrawMoonVault(b,c);break;
                    case BossPatternKind.Sandstorm: DrawDrill(b,c);break;
                    case BossPatternKind.OreSeam: DrawOreSeam(b,c);break;
                    case BossPatternKind.GreatSpot: DrawGreatSpot(b,c);break;
                    case BossPatternKind.IceRing: DrawFrostOrbit(b,c);break;
                    case BossPatternKind.EngineJump: DrawEngineJump(b,c);break;
                }
            }
            if(b.phase==2 && (b.kind==BossPatternKind.MoonVault && sim.MoonExposed || b.kind==BossPatternKind.Sandstorm))
            {
                foreach(var part in b.targets)
                    if(!part.done)TargetFlares(BPos(part.x,part.y),b.kind==BossPatternKind.Sandstorm?24:21,BPGold);
            }
            if(sim.BossStunned)DrawStagger(c,b);
            if(b.impactFlash>0 && !sim.IsOuterSignature)
                DrawSectorContact(b,ImpactLength-b.impactFlash,(float)(b.impactFlash/ImpactLength));
            UploadPatternOverlay();
        }

        // A fixed pixel-space contact plane. The clock is shared with BossDamagePlayer.
        double Incoming(BossPatternState b) => b.phase==3&&!b.success?Math.Min(1,Math.Pow(b.t/sim.BossImpactAt,2.6)):0;
        void Shards(int x,int y,double age,Color32 color,int size)
        {
            if(age<0||age>.62)return;
            for(int i=0;i<20;i++){
                double a=i*2.39996;
                double d=size*(.4+age*(1+i%4)*1.4);
                int dx=RoundPx(Math.Cos(a)*d),dy=RoundPx(Math.Sin(a)*d-62*age*age);
                var ink=SignalFade(i%4==0?BPWhite:color,Math.Min(1,(.62-age)*3));
                BLine(x+dx,y+dy,x+dx+RoundPx(Math.Cos(a)*6),y+dy+RoundPx(Math.Sin(a)*6),ink,1+i%3);
            }
        }
    }
}
