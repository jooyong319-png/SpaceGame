using System;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        SweepRun lastPerilRun;
        int lastBeat;
        double lastThreatTime;

        // Keep the two exposed lunar vents visible above the burning exhaust.
        void MoonVentGuides()
        {
            var b = sim.Boss;
            if (b.phase != 2 || settingsOpen || launchT > 0 || sim.R.over ||
                Event.current.type != EventType.Repaint) return;
            if (b.kind != BossPatternKind.MoonVault || !sim.MoonExposed) return;
            Color tint = new Color(1,.79f,.26f);
            Color dark = new Color(.015f,.045f,.07f,.98f);
            float pulse = reduceMotion ? 0 : Mathf.Round(2 * Mathf.Cos((float)b.t * 5));
            foreach (var q in b.targets)
            {
                if (q.done || q.absorbed) continue;
                Vector2 p = SimGui(new Vector2((float)q.x,(float)q.y));
                float radius = 24 + pulse;
                float cy = Mathf.Round(p.y);
                for (int side=-1;side<=1;side+=2)
                {
                    float x = Mathf.Round(p.x + side * radius);
                    for(int dy=-2;dy<=2;dy++)
                    {
                        float cx=x+side*(5+2*Mathf.Abs(dy));
                        CastBox(new Rect(cx-2,cy+2*dy-2,6,5),dark);
                        CastBox(new Rect(cx-1,cy+2*dy-1,4,3),Color.white);
                    }
                    CastBox(new Rect(x-2,cy-9,5,18),dark);
                    CastBox(new Rect(x-1,cy-8,3,16),tint);
                    for (int j=-1;j<=1;j+=2)
                    {
                        float y=cy+j*8, left=x-(side>0?6:1);
                        CastBox(new Rect(left-1,y-2,10,5),dark);
                        CastBox(new Rect(left,y-1,8,3),tint);
                    }
                }
                if (b.step == 0 && (reduceMotion || b.t < 2.2))
                {
                    var tag = new Rect(Mathf.Round(p.x)-27,cy+36,54,20);
                    CastBox(tag,dark);
                    ReportText(tag,UiText("사격","FIRE"),13,"ffdf85",center);
                }
            }
        }

        // The cockpit and live chat are IMGUI layers above the world camera.
        // Paint the final aiming marks here so a boss can never occlude them.
        void BossSight()
        {
            if (!game.aimOn || sim.GateJunk==null || settingsOpen || launchT>0 || sim.R.over
                || Event.current.type!=EventType.Repaint) return;
            var c = SimGui(game.aimPx);
            float unit = game.PixS / scale;
            float r = Mathf.Clamp(game.BossSightRadius * unit, 15, 60);
            Color light = new Color(1f,.94f,.63f);
            Color ink = new Color(.04f,.055f,.08f,.96f);
            bool onTarget = sim.CanCounterAt(game.aimPx.x,game.aimPx.y);
            bool confirmed = sim.SignatureActive && sim.Boss.signature.JustHit(sim.R,game.aimPx.x,game.aimPx.y);
            if(sim.SignatureActive && sim.Boss.phase==2)r=Mathf.Clamp(r,16,26);
            if(onTarget || confirmed) {
                light=confirmed ? new Color(.51f,1,.81f) : Color.Lerp(game.SignatureColor,Color.white,.46f);
            }
            float length = Mathf.Min(11, r*.54f);
            for (int dx=-1;dx<=1;dx+=2)
            for (int dy=-1;dy<=1;dy+=2)
            {
                float x=Mathf.Round(c.x+dx*r), y=Mathf.Round(c.y+dy*r);
                float left=dx<0?x:x-length+2, top=dy<0?y:y-length+2;
                CastBox(new Rect(left-1,y-1,length+2,4),ink);
                CastBox(new Rect(x-1,top-1,4,length+2),ink);
                CastBox(new Rect(left,y,length,2),light);
                CastBox(new Rect(x,top,2,length),light);
            }
            if(confirmed){
                // Keep the impact point clear, including after a fast flick to the next target.
                for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
                    CastBox(new Rect(c.x+i*7-2,c.y+j*7-2,5,5),ink);
                    CastBox(new Rect(c.x+i*7-1,c.y+j*7-1,3,3),light);
                }
            }
            CastBox(new Rect(c.x-2,c.y-2,5,5),ink);
            CastBox(new Rect(c.x-1,c.y-1,3,3),light);
        }

        float PressureWidth => Mathf.Min(420,vw-656);

        void PressureStrip(string action, Color tint, double time, double duration, float top, string penalty, bool entering=false)
        {
            float ratio = Mathf.Clamp01((float)(time / Math.Max(.01, duration)));
            if(entering)ratio=Mathf.Clamp01((float)(sim.Boss.t/SweepSim.BossEntrySeconds));
            bool urgent = !entering && time < 1.6;
            int beat = Mathf.CeilToInt((float)time*2);
            if (urgent && beat > 0 && (sim.R != lastPerilRun || beat != lastBeat || sim.R.t - lastThreatTime > .8))
                OrbitSfx.PlayPitch("peril_tick", .77f, 1.22f - beat*.11f);
            lastBeat = beat; lastPerilRun = sim.R; lastThreatTime = sim.R.t;

            float pulse = reduceMotion || flashLv > 0 ? .5f : .5f+.5f*Mathf.Sin((float)sim.R.t*(urgent?12:6));
            var fire = new Color(1,.32f,.17f);
            var ink = urgent ? Color.Lerp(fire,new Color(1,.68f,.25f),pulse*.47f) : tint;
            float w = PressureWidth;
            float x = (vw-w)/2;
            var bar = new Rect(x,top,w,26);
            // Only a single line below the health bar. Fade if the player aims through it.
            float opacity = game.aimOn && !sim.AutoControlling ? Mathf.Max(.52f,GateTagAlpha(bar)) : 1;
            CastBox(bar,new Color(.01f,.025f,.045f,.8f*opacity));
            CastBox(new Rect(x,top,3,26),new Color(ink.r,ink.g,ink.b,opacity));
            CastBox(new Rect(x,top+25,w*ratio,2),new Color(ink.r,ink.g,ink.b,.94f*opacity));
            GUI.color = new Color(1,1,1,opacity);
            var accent = Color.Lerp(ink, Color.white,.57f);
            string clock = entering ? UiText("준비","Ready") : (Math.Ceiling(Math.Max(0,time)*10)/10).ToString("0.0")+UiText("초","s");
            // Keep the penalty and the countdown visually distinct, even for the wider English "Ready".
            Lbl(new Rect(x+11,top+2,w-184,21), "<color=#"+ColorUtility.ToHtmlStringRGB(accent)+">"+Fit(action,15,w-184,label,11)+"</color>",label);
            Lbl(new Rect(x+w-166,top+2,92,21),"<color=#ffc3a3>"+Fit(penalty,12,91,cost,10)+"</color>",cost);
            CastBox(new Rect(x+w-66,top+6,1,14),new Color(.72f,.84f,.96f,.53f*opacity));
            GUI.color = new Color(1,1,1,opacity);
            Lbl(new Rect(x+w-59,top+2,52,21),"<size=14><color=#ffffff>"+clock+"</color></size>",cost);
            GUI.color = Color.white;
            // Peripheral cues accelerate only during the final second.
            float weight = urgent ? .48f+.4f*pulse : .19f+.12f*pulse;
            ink.a = weight;
            for (int s=0;s<2;s++)
            {
                float edge = s==0?0:vw-3;
                CastBox(new Rect(edge,RefH*.25f,3,RefH*.5f),ink);
                for(int k=-2;k<=2;k++)
                    CastBox(new Rect(s==0?4:vw-9,RefH*.5f+k*14,5,8),ink);
            }
        }

        string FuelPenalty(double portion = 1) =>
            UiText("연료 −","Fuel −") + (100 * sim.BossImpactFraction * portion).ToString("0.#") + "%";

        bool PatrolCallout => sim.PatrolVisible || sim.StationPassActive && sim.StationAge>=1;

        bool BossPressure()
        {
            var b = sim.Boss;
            if (b.phase==0)
            {
                if (PatrolCallout)
                {
                    var shot = b.patrolShot;
                    if (shot.absorbed) return true; // The fuel gauge already reports actual damage.
                    if (shot.done)
                    {
                        if (sim.R.t-shot.resolvedAt > .68) return true;
                        FlightLine(UiText("요격 성공","Intercepted"),new Color(.48f,1,.81f),60);
                    }
                    else
                    {
                        var attack=sim.Patrol;
                        string warning = shot.junk == null ? UiText(attack.ko+" 발사 준비",attack.en+" incoming")
                            : UiText(attack.ko+" 요격","Shoot the "+attack.en.ToLowerInvariant());
                        if(sim.StationPassActive && shot.junk!=null)warning=UiText("미사일을 쏴서 파괴","Shoot the missile");
                        FlightLine(warning+UiText("  ·  피격 시 ","  ·  On hit  ")+FuelPenalty(attack.cost),
                            new Color(1,.74f,.32f),60);
                    }
                    return true;
                }
                if (b.shield <= 0 || b.kind != BossPatternKind.MoonVault) return false;
                FlightLine(UiText("회색 보호막부터 파괴","Destroy the grey shield first"),GuardSilver,60);
                return true;
            }
            const float top = 60;
            if (b.phase==3)
            {
                if(sim.BossStunned)
                    FlightLine(UiText("저지 성공 · 보스 피해 ×","Exposed · damage ×")+sim.StaggerPower.ToString("0.##")+"   "+(Math.Ceiling((SweepSim.StunSeconds-b.t)*10)/10).ToString("0.0")+UiText("초","s"),new Color(.48f,1,.81f),top);
                else if(!b.success && b.kind==BossPatternKind.MoonVault && b.t<1.2)
                    FlightLine(UiText("저지 실패  ·  회색 보호막부터 파괴","Destroy the grey shield first"),new Color(.82f,.86f,.90f),top);
                else if (b.success && b.t<.75)
                    FlightLine(UiText("공격 차단","Attack stopped"),new Color(.48f,1,.81f),top);
                return true;
            }
            if(sim.SignatureActive){SignaturePressure(top);return true;}
            double span=b.duration, left=span-(b.phase==1?0:b.t);
            string penalty = FuelPenalty();
            string action;
            Color ink;
            switch (b.kind)
            {
                case BossPatternKind.Charge:
                    int percent=(int)(100*sim.ChargeProgress);
                    action=UiText("돌진 · 보스 직접 사격 ","Rush · aim manually ")+percent+"%";
                    ink=new Color(1,.26f,.22f);
                    break;
                case BossPatternKind.AbsorbAttack:
                    action=UiText("흡수 · 보라색 잔해 파괴","Absorption · shoot purple debris");
                    ink=new Color(.82f,.53f,1);
                    break;
                case BossPatternKind.Targets:
                    action=UiText("회복 · 중계기 파괴 ","Break relays ")+b.step+"/"+b.targets.Count;
                    penalty=UiText("보스 회복","Boss heals");
                    ink=new Color(.33f,.98f,.66f);
                    break;
                case BossPatternKind.Replica:
                case BossPatternKind.Teleport:
                case BossPatternKind.Projectiles:
                    bool clone=b.kind==BossPatternKind.Replica;
                    bool incoming=false;
                    double nearest=SweepSim.BossProjectileFlight;
                    foreach(var q in b.targets)
                    {
                        if(q.done || q.absorbed || q.junk==null)continue;
                        nearest=Math.Min(nearest,(1-q.flight)*SweepSim.BossProjectileFlight);
                        incoming=true;
                    }
                    if(incoming || !clone)
                    {
                        left=nearest;
                        span=SweepSim.BossProjectileFlight;
                    }
                    else if(b.replica!=null && (b.replica.destroyed || b.replica.expired))return true;
                    action=incoming?UiText("접근 중 · 미사일 요격","Intercept incoming missile"):
                        clone?UiText("복제 · 푸른 복제체 파괴","Break the blue copy"):UiText("공간 이동 · 요격 준비","Warp · prepare to intercept");
                    ink=incoming?new Color(1,.63f,.22f):new Color(.31f,.88f,1);
                    if(!incoming && !clone && b.phase==2) left+=Math.Max(0,SweepSim.BossTeleportAt-b.t);
                    break;
                default: return false;
            }
            if(b.phase==1)left+=Math.Max(0,SweepSim.BossEntrySeconds-b.t);
            PressureStrip(action,ink,left,span+SweepSim.BossEntrySeconds,top,penalty);
            return true;
        }

        // Share the existing warning strip. This must also work with viewer chat disabled.
        bool FirstCoreCall => sim.Boss.kind==BossPatternKind.StationCore && sim.Boss.serial==1 &&
            !sim.M.endless && sim.M.clone==1 && sim.BossRank==0 && sim.S.gateRuns==sim.BossAttemptRuns;

        string CoreCall(bool entering)
        {
            if (entering) return UiText("서 PD   동력로를 쏘면 멈춰요!", "Seo   Hit the core to stop it!");
            return UiText("서 PD   중앙 동력로에 세 발!", "Seo   Three hits on the core!")+
                "  "+sim.Boss.step+"/"+SweepSim.CoreHits;
        }

        void SignaturePressure(float top)
        {
            var b=sim.Boss;
            bool entering=b.phase==1;
            double span=b.duration, left=entering?span:span-b.t;
            string action=sim.SignatureHint, penalty=FuelPenalty();
            if(b.kind==BossPatternKind.MoonVault) {
                penalty=UiText("보스 보호막","Shield");
                if(!entering)action=sim.MoonLocking ? UiText("보호막 전개 중","Shield deploying") :
                    (sim.MoonExposed ? UiText("양쪽 분사구 사격  ","Shoot both vents  ") : UiText("개방 대기  ","Wait for vents  "))+b.step+"/2";
            }
            if(!entering) {
                switch(b.kind) {
                    case BossPatternKind.StationCore:
                        action=UiText("중앙 동력로 사격  ","Shoot the core  ")+b.step+"/"+SweepSim.CoreHits;break;
                    case BossPatternKind.EngineJump:
                        action=(sim.EngineVisible?UiText("추진기 사격  ","Shoot the engine  "):UiText("이동 중  ","Moving  "))+b.step+"/"+SweepSim.EngineStops;break;
                    case BossPatternKind.IceRing:
                        action=UiText("회전하는 얼음 파괴  ","Break orbiting ice  ")+b.step+"/2";break;
                    case BossPatternKind.Sandstorm:
                        action=UiText("붉은 드릴 사격  ","Shoot the drill  ")+b.step+"/2";break;
                    case BossPatternKind.GreatSpot:
                        action=UiText("소용돌이 중심에 집중 사격  ","Hold fire on the eye  ")+(int)(b.signature.progress*100)+"%";break;
                    case BossPatternKind.OreSeam:
                        if(b.step>0)action=UiText("광맥 따라 드래그  ","Trace the seam  ")+b.step+"/"+b.targets.Count;
                        break;
                }
            }
            if(b.kind==BossPatternKind.IceFall)penalty=UiText("파편 분열","Splits");
            if(sim.IsOuterSignature && !entering){
                int shards=0,vents=0;
                foreach(var h in sim.R.hazards)if(h.Active){
                    span=h.duration;
                    left=span-(sim.R.t-h.start);
                    if(h.kind==HazardKind.Ice) {
                        if(h.fragment) {
                            shards++;
                            // The final approach is not part of the intercept window.
                            if(h.IceIncoming(sim.R.t)){
                                left+=FlightHazard.IceTravel;
                                span=FlightHazard.IceTravel;
                            }
                        } else action=UiText("얼음 파괴까지  ","Ice  ")+h.hits+UiText("회 사격",h.hits==1?" hit left":" hits left");
                    }
                    if(h.kind==HazardKind.Comet)
                        action=UiText("혜성 머리 추적 사격  ","Track the head  ")+(int)(100*h.tracking/FlightHazard.TraceTime)+"%";
                    if(h.kind==HazardKind.Solar)vents++;
                    if(h.kind==HazardKind.Rift && h.sealedUntil>sim.R.t){
                        double window=Math.Min(left,h.sealedUntil-sim.R.t);
                        action=UiText("반대쪽 사격!  ","Other end!  ")+(Math.Ceiling(window*10)/10).ToString("0.0")+UiText("초","s");
                    }
                }
                if(b.kind==BossPatternKind.Thunder)
                {
                    action=UiText("번호 순서대로  ","Fire in order  ");
                    for(int step=1;step<=3;step++)
                    {
                        if(step>1)action+="  →  ";
                        action+=(step<=b.step?"<color=#74e5b8>✓</color>":step==b.step+1?"<color=#ffe28e>["+step+"]</color>":step.ToString());
                    }
                }
                if(vents>0)action=UiText("밝은 불꽃부터 사격  ","Shoot the bright flare  ")+(3-vents)+"/3";
                if(shards>0)penalty=FuelPenalty(shards/3.0);
            }
            if (FirstCoreCall) action = CoreCall(entering);
            PressureStrip(action,game.SignatureColor,left,span,top,penalty,entering);
        }

        void FlightLine(string line, Color tint, float y)
        {
            float w=Mathf.Min(480,vw-632);
            var text=Fit(line,14,w-14,center,11);
            var r=new Rect((vw-w)/2,y,w,25);
            CastBox(r,new Color(.015f,.032f,.05f,.7f));
            Lbl(r,"<color=#"+ColorUtility.ToHtmlStringRGB(tint)+">"+text+"</color>",center);
        }
    }
}
