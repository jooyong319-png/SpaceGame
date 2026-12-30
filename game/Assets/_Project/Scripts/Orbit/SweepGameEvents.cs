using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 💥 사건 받기 · 효과 — 규칙이 낸 사건(SwEv)을 소리 · 빛 · 글자로 (09-28 SweepGame.cs 에서 나눔)
    public partial class SweepGame
    {
        // ───────────────────────────────── 사건 → 연출 · 소리

        SweepRun volleyFxRun;
        SweepRun acousticRun;
        double echoAt;
        void Consume()
        {
            if (acousticRun != sim.R) { acousticRun = sim.R; echoAt = .35; }
            if (acousticRun != null && !acousticRun.over && acousticRun.t >= echoAt)
            {
                if (sim.Boss.phase == 0) OrbitSfx.RegionEcho(sim.Rank,sim.M.endless);
                echoAt = acousticRun.t + 7.7;
            }
            if (sim.R != null && !sim.R.over && tallyRun != sim.R) { tallyRun = sim.R; runTally = 0; }
            LateBegin();                                                         // 🎯 11-10 탄이 닿을 때 터지게 (SweepGameLate.cs)
            while (sim.Events.Count > 0) { var e = sim.Events.Dequeue(); if (!LateHold(e)) PlayEv(e); }
            // UpdateWorldCamera resets the framing before Consume. Apply the first
            // impulse now, on the frame that the tier and its chime actually land.
            if (hud != null && cam != null)
                cam.transform.position += (Vector3)hud.ChainKickPixels * (2f * cam.orthographicSize / WorldPixelHeight);
        }
        float firstSaleAt=-10;
        public float FirstSaleGlow => sim.R==tallyRun ? Mathf.Clamp01((firstSaleAt+.75f-Time.unscaledTime)*2) : 0;
        void PlayEv(SwEvent e)
        {
            var at = PxToWorld(e.x, e.y);
            AttackEventLight(e,at);
            CueAwakening(e, at);
            switch (e.kind)
            {
                case SwEv.WeakHit: PopAt(e.x, e.y - 16, "×" + e.v.ToString("0.#"), Color.white, 13); OrbitSfx.Play("clank", 0.7f); break;   // 임시값
                case SwEv.WeakMove: break;
                case SwEv.P5Burst: for (int i = 0; i < 8; i++) { var piece = Add(square, at, 0.04f, Amber2, 120, 0.35f); piece.v = new Vector3(Random.Range(-2f, 2f), Random.Range(-2f, 2f), 0); } break;   // 임시값
                case SwEv.P53Donation: if (hud != null) hud.Donation(e.v); break;
                case SwEv.P53Sector: for (int i = 0; i < 4; i++) { var edge = Add(square, at, 0.02f, Amber, 7, 0.4f); edge.sr.sortingOrder = 120; float size = (float)e.v / PxPerUnit; edge.sr.transform.position = at + new Vector3(i < 2 ? 0 : (i == 2 ? -1 : 1) * size / 2, i < 2 ? (i == 0 ? -1 : 1) * size / 2 : 0); edge.sr.transform.localScale = i < 2 ? new Vector3(size, 0.02f, 1) : new Vector3(0.02f, size, 1); } break;   // 임시값
                case SwEv.P5Edge: { if (e.k == 53) { ReadableTrace(P53GatePoint(e.x,e.y),P53GatePoint(e.x2,e.y2),new Color(1f,.8f,.3f,1),.03f,true); break; } var end = e.k == 53 || e.k == 54 ? P53GatePoint(e.x2, e.y2) : PxToWorld(e.x2, e.y2); var direction = end - at; var edge = Add(square, (at + end) / 2, 0.04f, Amber, 7, 0.18f); edge.sr.sortingOrder = 120; edge.sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg); edge.sr.transform.localScale = new Vector3(direction.magnitude / square.bounds.size.x, (2f + (float)e.v) / PxPerUnit / square.bounds.size.y, 1); break; }   // 임시값
                case SwEv.P5Mark: if (e.k == 53) at = P53GatePoint(e.x, e.y); for (int i = 0; i < 4; i++) { var bit = Add(square, at + new Vector3((i % 2 == 0 ? -1 : 1) * 0.12f, (i < 2 ? -1 : 1) * 0.12f), 0.06f, Color.white, 7, 0.3f); bit.sr.sortingOrder = 120; bit.sr.transform.localScale = new Vector3(0.12f, 0.025f, 1); } break;   // 임시값
                case SwEv.P5Combo: PopAt(e.x + 18, e.y, e.v.ToString("0"), Amber2, 12); break;   // 임시값
                case SwEv.P5Highlight: PopAt(e.x, e.y - 26, Loc.T("시청자 +10%"), Amber, 13); for (int i = 0; i < 4; i++) { var edge = Add(square, PxToWorld(i < 2 ? 480 : i == 2 ? 100 : 860, i < 2 ? i == 0 ? 80 : 540 : 310), 0.04f, Amber, 120, 0.5f); edge.sr.transform.localScale = i < 2 ? new Vector3(7.6f, 0.02f, 1) : new Vector3(0.02f, 4.6f, 1); } break;   // 임시값
                case SwEv.P5Cash: for (int i = 0; i < 8; i++) { var from = at + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f)); var piece = Add(square, from, 0.06f, Amber, 120, 0.55f); piece.v = (PxToWorld(e.x2, e.y2) - from) * 2f; } break;   // 임시값
                case SwEv.Nova:
                    NovaEvent(e, at);
                    if (e.k == SweepSim.HyperImpact) hud?.CheerAwakening(true);
                    break;
                case SwEv.SkillReady: OrbitSfx.Play("tick", 0.5f, 1.4f, 0.05f); if (e.k == 1) VolleyReadyFx(); if (e.k == 1) Note(Loc.T("전탄 발사 준비 — Space"), Amber); break;
                case SwEv.HazardAlert:
                {
                    var kind=(HazardKind)e.k;

                    if(!sim.IsOuterSignature)OrbitSfx.Play("peril", .89f, .5f, 0);
                    OrbitSfx.PlayPitch(kind==HazardKind.Lightning?"zap":kind==HazardKind.Comet?"boss_shell_launch":
                        kind==HazardKind.Ice?"freeze_cast":kind==HazardKind.Rift?"breach":"flare_focus",.78f,1);
                    break;
                }
                case SwEv.HazardPulse:
                    if(e.k==(int)HazardKind.Ice && e.v==0)
                    {
                        OrbitSfx.PlayPitch("boss_charge_rush",.58f,.6f);
                        break;
                    }
                    if(e.k==(int)HazardKind.Lightning)
                    {
                        OrbitSfx.PlayPitch("boss_charge_rush",.52f,1.24f);
                        SurfaceFlash(at,EffectPixel*58,HazardBlue,.85f,.17f);
                        break;
                    }
                    if(e.k==(int)HazardKind.Rift)
                        OrbitSfx.PlayPitch(e.v>0?"boss_seal":"boss_teleport_fold",.69f,e.v>0?1.13f:.88f);
                    else if(e.k==(int)HazardKind.Ice){
                        bool split=!string.IsNullOrEmpty(e.text);
                        OrbitSfx.PlayPitch(split?"boss_ice_split":"ice_crack",split?.76f:.53f,split?1:.99f+(float)(2-e.v)*.16f);
                    }
                    SurfaceFlash(at,EffectPixel*42,HazardColor((HazardKind)e.k),.9f,.15f);
                    break;
                case SwEv.HazardBreak:
                {
                    var kind=(HazardKind)e.k;
                    string sound=kind==HazardKind.Lightning?"zap":kind==HazardKind.Comet?"boss_scrap_burst":
                        kind==HazardKind.Ice?"ice_crack":kind==HazardKind.Rift?"boss_seal":"boss_solar_cut";
                    OrbitSfx.PlayPitch(sound,.56f,kind==HazardKind.Solar?1+(float)e.v*.2f:1.18f);
                    SurfaceFlash(at,EffectPixel*58,HazardColor(kind),1.15f,.2f);
                    break;
                }
                case SwEv.HazardImpact:
                {
                    var kind=(HazardKind)e.k;
                    if(kind==HazardKind.Ice)
                    {
                        OrbitSfx.PlayPitch("boss_contact",.86f,1.05f);
                        OrbitSfx.PlayPitch("ice_crack",.82f,.95f);
                        if(!GentleHazards)hitStop=Mathf.Max(hitStop,.035f);
                        break;
                    }
                    string slam=kind==HazardKind.Lightning?"boss_arc":kind==HazardKind.Rift?"boss_tear":
                        kind==HazardKind.Solar?"boss_solar_hit":"boss_scrap_burst";
                    OrbitSfx.PlayPitch(slam,.83f,kind==HazardKind.Comet?.77f:1);
                    OrbitSfx.PlayPitch("boss_contact",kind==HazardKind.Comet?.75f:.45f,kind==HazardKind.Lightning?1.27f:.96f);
                    if(hud==null || !hud.reduceMotion)
                    {
                        shake=Mathf.Max(shake,kind==HazardKind.Comet?.21f:kind==HazardKind.Lightning?.16f:.11f);
                        if(kind==HazardKind.Comet)hitStop=Mathf.Max(hitStop,.045f);
                    }
                    break;
                }
                case SwEv.Supply:
                    PopAt(e.x, e.y - 10, e.text, e.k == 1 ? Violet : Green, 15);
                    OrbitSfx.Play("supply", 0.7f, 0.1f);
                    break;
                case SwEv.SupplyGet:
                    PopAt(e.x, e.y, e.text, e.k == 1 ? Violet : Green, 18);
                    Burst(at, e.k == 1 ? Violet : Green, 14, 3f);
                    OrbitSfx.Play("grab", 0.9f, 0.05f);
                    break;
                case SwEv.Strike:
                    if(sim.Boss.phase==2 && sim.Boss.kind==BossPatternKind.MoonVault && e.text!="aux")
                    {
                        if(e.text=="intercept" && sim.MoonExposed) OrbitSfx.Play("boss_chime",.59f,.14f,0);
                        else if(sim.GateJunk is Junk hull && (at-PxToWorld(hull.x,hull.y)).sqrMagnitude<=GateVisHalf*GateVisHalf)
                            OrbitSfx.PlayPitch("clank",.48f,.62f);
                    }
                    PlayPrimaryShotEvent(e, at); break;
                case SwEv.Broke: PlayDebrisBreakEvent(e, at); break;
                case SwEv.ChainPay: PlayChainPayoutEvent(e, at); break;
                case SwEv.Coin:
                {
                    int src = e.k % 10; bool cut = e.k >= 10;
                    Color c = src == 3 ? Green : cut ? new Color(0.9f, 0.65f, 0.6f) : Amber2;
                    if (sim.R != tallyRun) { tallyRun = sim.R; runTally = 0; firstSaleAt=-10; }
                    bool first=runTally==0 && e.v>0 && src!=3 && sim.S.runs==1 && sim.M.totalRuns==0;
                    if(first){ c=new Color(.35f,.98f,.78f); firstSaleAt=Time.unscaledTime; }
                    if (src != 3 && e.v > 0) runTally += e.v;                                   // 값은 계산대에 모은다 — 쓰레기 위 숫자는 아주 큰 것만
                    if (first || e.v >= 1 && (src == 3 || e.v > sim.ValMult * 400 || brokeWinN <= 2)) CoinPop(e.x, e.y - 8, src == 3 ? Loc.T("청구서 -") : "+", e.v, c);   // 🏷 딱지 = 청구서를 깎는다 (09-27 「빚 -」라 떠서 돈이 빠지는 줄 알았다)
                    if (Random.value < 0.25f) Add(disc, at, 0.11f, src == 3 ? Green : Amber, 2, 1.6f).v = (Vector3)(Random.insideUnitCircle * 3f);
                    break;
                }
                case SwEv.Pop: if (e.k >= 3) Note(e.text, e.k == 3 ? Orange : e.k == 4 ? new Color(1f, 0.5f, 0.85f) : Violet); else PopAt(e.x, e.y, e.text, e.k == 1 ? Green : Amber2, 15); if (e.k == 3) OrbitSfx.Play("unit", 0.8f); if (e.k >= 4) OrbitSfx.Play("buy", 0.6f); break;
                case SwEv.Meteor: PlayMeteorEvent(e, at); break;
                case SwEv.LaserContact: LaserContactFx(e); break;
                case SwEv.Laser: PlayLaserEvent(e); break;
                case SwEv.SideShot:
                    ReleaseSide(e, at);
                    break;
                case SwEv.Proc:
                    if (e.k == 1) VolleyHitFx(PxToWorld(e.x, e.y + 20));
                    break;
                case SwEv.Weather:
                    if(e.k==0) OrbitSfx.Play("boss_signal_warn",.45f);
                    else if(e.k==1)
                    {
                        OrbitSfx.Play("supply",.45f);
                        Burst(at,Green,7,2.4f);
                    }
                    else if(e.v<0)
                    {
                        OrbitSfx.Play("boss_contact",.82f);
                        if(!GentleHazards)shake=Mathf.Max(shake,.16f);
                    }
                    break;
                case SwEv.TraitFx:
                    PlanetTraitEvent(e);
                    if (e.k == 2) { Burst(at, new Color(1f, 0.85f, 0.35f), 22, 6f); RingFx(at, new Color(1f, 0.85f, 0.35f), 0.35f, (float)e.v * 2 / PxPerUnit); OrbitSfx.Play("coin", 0.8f); shake = Mathf.Max(shake, 0.12f); }   // 🌕 월면 금고 — 금화
                    else if (e.k == 6) { var ff = OrbitFxArt.Frost; var fr = Make(ff[0], at, (float)e.v * 2 / PxPerUnit, Color.white, 58); frameFx.Add(new FrameFx { sr = fr, f = ff, fps = 18 }); OrbitSfx.PlayPitch("tick", 0.4f, 2.6f); }   // 🧊 고리 얼음 — 둘레가 언다
                    else if (e.k == 8) OrbitSfx.PlayPitch("launch", 0.35f, 0.6f);        // 🌬 돌풍
                    break;
                case SwEv.Volley: PlayVolleyEvent(e); break;
                case SwEv.Vac: VacuumPixelFx(at,(float)e.v/PxPerUnit); break;
                case SwEv.Shell: PlayShellEvent(e); break;
                case SwEv.OrbAfter: OrbAfterFx(e,at); break;
                case SwEv.LinkedPulse:
                    ReadableTrace(at,PxToWorld(e.x2,e.y2),e.k==0?new Color(.4f,1f,.65f,1):new Color(1f,.6f,.25f,1),0,true);
                    break;
                case SwEv.ChainBloom:
                    PixelStroke(PxToWorld(e.x2,e.y2),at,new Color(1f,.55f,.2f,.85f),.18f,2);
                    PixelOutline(at,EffectPixel*6,new Color(1f,.7f,.2f,1),.16f,8);
                    break;
                case SwEv.VerticalSweep: VerticalSweepFx(e); break;
                case SwEv.PierceTrace: ReadableTrace(at,PxToWorld(e.x2,e.y2),new Color(.5f,.9f,1f,1)); break;
                case SwEv.ReflectedLaser: ReadableTrace(at,PxToWorld(e.x2,e.y2),new Color(1f,.6f,.3f,1),.05f,true); break;
                case SwEv.TargetMark:
                    at=P53GatePoint(e.x,e.y);
                    PixelOutline(at,EffectPixel*10,new Color(1f,.7f,.2f,1),.22f,8);
                    if(e.k==1)PopAt(e.x,e.y-18,"×2",Amber,18);
                    break;
                case SwEv.TrailHit: TrailHitFx(at); break;
                case SwEv.BeamEcho: EchoFx(e,at); break;
                case SwEv.BeamCurtain: PlayBeamCurtainEvent(e); break;
                case SwEv.HoleCore: PlayHoleCoreEvent(e, at); break;
                case SwEv.WeaponB: PlayAwakenedShotEvent(e, at); break;
                case SwEv.Eclipse: PlayEclipseEvent(e, at); break;
                case SwEv.Rail: PlayRailEvent(e); break;
                case SwEv.Bolt: PlayBoltEvent(e); break;
                case SwEv.Beam: { if(e.k==1) DroneCollectFx(e); else PixelStroke(at,PxToWorld(e.x2,e.y2),Cyan,.12f); break; }   // 🎆 11-27 V4 드론 집기 · 줄은 네모(둥근 끝 없이)
                case SwEv.Ring:
                    if (e.k == SweepSim.MinePlacementRing) OrbitSfx.Play("mine_set", .76f, .18f);
                    else PlayRingEvent(e, at);
                    break;
                case SwEv.Orb: OrbFx(e, at); break;
                case SwEv.Awake: AwakeFx(e, at); break;
                case SwEv.GateFx: GateFx(e, at); break;                          // 🛡 11-27 V3 방어막 · 관문 맞음 (SweepGameVfxC.cs)                          // ✨ 11-27 V2 각성 (SweepGameVfxB.cs)                              // ☄ 궤도 포격 — 과녁 · 철갑탄 (SweepGameOrb.cs)
                case SwEv.Blast: PlayBlastEvent(e, at); break;
                case SwEv.Tier:
                    if (e.k >= 5) hud?.BeginChainCue(e.k);
                    else if (hud == null || !hud.EncoreActive) { OnTier(e.k); ChainBig(at, e.k); }
                    break;
                case SwEv.Crit: if (e.v == 5) { PopAt(e.x, e.y, "×5", Amber, 28); OrbitSfx.Play("blast", 1f, 0.05f); shake = Mathf.Max(shake, 0.22f); flash = Mathf.Max(flash, 0.25f); break; } if (e.v == 6) { PopAt(e.x, e.y, Loc.T("처형"), Red, 15); OrbitSfx.Play("break", 0.6f, 0.1f); break; } PopAt(e.x, e.y, Loc.T("치명타!"), Orange, 16); OrbitSfx.Play("blast", 0.8f, 0.1f); shake = Mathf.Max(shake, 0.1f); break;   // 5 = ★ 일격 · 6 = 처형
                case SwEv.Collapse: Note(Loc.T("붕괴! ") + (int)e.v + Loc.T("개 흩어짐"), Red); Burst(at, Red, 40, 7f); shake = 0.25f; OrbitSfx.Play("collide", 1f); break;
                case SwEv.Release:
                    if (e.k == SweepSim.BinaryWell || e.k == SweepSim.WhiteWell)
                    {
                        bool binary = e.k == SweepSim.BinaryWell;
                        if (binary) hud?.CheerAwakening(false);
                        OrbitSfx.Play(binary ? "gravity_merge" : "gravity_jet", .83f, .1f, .025f);
                        if (!Calm) shake = Mathf.Max(shake,binary?.22f:.12f);
                        if(e.text!=null) Note(e.text,binary ? Violet : Cyan);
                        break;
                    }
                    BhCollapseFx(at, (int)e.v);                                       // 🎆 11-27 V3 블랙홀 붕괴 그림
                    Burst(at, Violet, 12 + (int)Mathf.Min(24, (float)e.v), 6f);
                    shake = Mathf.Max(shake, Mathf.Min(0.3f, 0.08f + (float)e.v * 0.01f));
                    if (e.text != null) Note(e.text, Violet);
                    OrbitSfx.Play("break", 1f, 0.05f);
                    break;
                case SwEv.Shatter: RingFx(at, Ice, .3f, .6f); OrbitSfx.Play("ice_crack", e.k==1 ? .52f : .78f,.16f); break;
                case SwEv.Warn: hud.Banner(e.text, e.k, 2.2f); OrbitSfx.Play("warn", 0.8f); break;
                case SwEv.EventGo: hud.Banner(e.text, -1, 1.6f); hud.ActGo((int)e.v); break;   // 🎬 10-10 사건 그림 (셔틀 · 화물선 · 예인선)
                case SwEv.RunEnd: Save(); hud.OnRunEnd(); PlayLog(); break;
                case SwEv.GameOver: Save(); hud.OnGameOverCast(); break;
                case SwEv.Record: hud.Banner(Loc.T("새 기록"), 1, 3f); hud.ChatEvent(SweepHud.ChatCue.NewRecord); Save(); break;
                case SwEv.ForkChosen: hud.OnForkChosen(e.k, (int)e.v); break;
                case SwEv.Act: hud.ShowAct((int)e.v, e.text); if ((int)e.v == 1) hud.ChatEvent(SweepHud.ChatCue.GateCleared); flash = Mathf.Max(flash, 0.8f); shake = Mathf.Max(shake, 0.25f); OrbitSfx.Play("ending", 1f); OrbitSfx.Play("launch", 0.8f); Save(); break;
                case SwEv.News: hud.OnNews(e.text, e.k == 1); break;
                case SwEv.Won: OrbitSfx.Play("ending", 1f); Save(); hud.OnWon(); break;
            }
        }

        public void CastBoomFx()
        {
            var at = PxToWorld(480, 175);
            PlayVfx(VBlast, at, 7f, 58, 0, 0);
            Burst(at, new Color(1f, .48f, .31f), 180, 16f); Burst(at, Color.white, 60, 10f);
            shake = Mathf.Max(shake, .35f);
            OrbitSfx.Play("blast", 1f);
        }

        // ⚡ 지그재그 번개 — a→b 를 여러 마디로 (빔 둘레를 감거나 튄다). 하얀 심지 + 색 테두리
        void Zap(Vector3 a, Vector3 b, Color c, float life, float jit, int seg = 7)
        {
            if (fx.Count > 820) return;
            var prev = a; var d = b - a; var nrm = new Vector3(-d.y, d.x).normalized;
            for (int i = 1; i <= seg; i++)
            {
                float u = (float)i / seg;
                var q = i == seg ? b : a + d * u + nrm * Random.Range(-jit, jit);
                PixelStroke(prev,q,new Color(c.r,c.g,c.b,c.a*.65f),life,2);
                PixelStroke(prev,q,new Color(.85f,.95f,1f,c.a),life*.8f);
                prev = q;
            }
        }
        // ✦ 별빛살 — 맞는 자리에서 사방으로 가는 선
        void Star(Vector3 at, Color c, float r, int n, float life = 0.18f)
        {
            if (fx.Count > 820) return;
            float a0 = Random.value * 6.283f;
            for (int i = 0; i < n; i++)
            {
                float a = a0 + i * 6.283f / n + Random.Range(-0.15f, 0.15f), L = r * Random.Range(0.55f, 1f);
                var e = at + new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * L;
                var ln = Add(pixel, at, 0.05f, new Color(c.r, c.g, c.b, 0.9f), 8, life); ln.a = at; ln.b = e; ln.size = 0.05f;
            }
            Add(glow, at, r * 0.9f, new Color(1f, 0.97f, 0.9f, 0.85f), 7, life * 0.8f);
        }
        // 💥 불덩이 — 한 프레임 3개까지 (연쇄 폭발이 쏟아져도 화면이 안 덮이게)
        int fireballsThisFrame;
        // ❄ 서리 원 눈꽃 — 범위가 커지면 하나를 키우지 않고 여러 개로 채운다 (09-27 사장님 「커질수록 1개로 커지지 말고 여러 개」)
        void FrostFlakes(Vector3 c, float R)
        {
            var ff = OrbitFxArt.Frost; const float Art = 96f / 36f;                    // 눈꽃 가지 끝 = 그림 폭의 37.5%
            float rb = Mathf.Min(R, 0.5f);                                            // 눈꽃 하나가 덮는 반지름 (월드)
            void Flake(Vector3 at, float r) { var fr = Make(ff[0], at, r * 2 * Art, Color.white, 58); fr.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 60f)); frameFx.Add(new FrameFx { sr = fr, f = ff, fps = 22 }); }
            Flake(c, rb);
            if (R <= rb * 1.3f) return;
            float ring = R - rb * 0.8f, sr = rb * 0.8f;
            int n = Mathf.Clamp(Mathf.RoundToInt(2 * Mathf.PI * ring / (sr * 1.8f)), 3, 8);
            float a0 = Random.Range(0f, Mathf.PI * 2);
            for (int k = 0; k < n; k++) { float an = a0 + k * Mathf.PI * 2 / n; Flake(c + new Vector3(Mathf.Cos(an) * ring, Mathf.Sin(an) * ring, 0), sr); }
        }
        // 💥 폭발 — 하나를 키우지 않고 범위를 여러 개로 채운다 (서리 눈꽃과 같은 방식 · 09-27 사장님 「커질수록 여러 개」)
        void FireFill(Vector3 at, float R)
        {
            const float Fill = 0.95f;                                                  // 폭발 그림이 가장 클 때 판 폭의 95%
            float rb = Mathf.Min(R, 0.45f);
            Fireball(at, rb * 2 / Fill / 1.2f, 99f);
            if (R <= rb * 1.3f) return;
            float ring = R - rb * 0.8f, sr = rb * 0.75f;
            int n = Mathf.Clamp(Mathf.RoundToInt(2 * Mathf.PI * ring / (sr * 1.8f)), 3, 7);
            float a0 = Random.Range(0f, Mathf.PI * 2);
            for (int k = 0; k < n && fireballsThisFrame < 3; k++) { float an = a0 + k * Mathf.PI * 2 / n; Fireball(at + new Vector3(Mathf.Cos(an) * ring, Mathf.Sin(an) * ring, 0), sr * 2 / Fill / 1.2f, 99f); }
        }
        void Fireball(Vector3 at, float R, float cap = 0.7f)
        {
            if (fireballsThisFrame >= 3 || fx.Count > 760) { if (VBlast == null) Add(glow, at, R * 1.0f, new Color(1f, 0.6f, 0.3f, 0.22f), 7, 0.2f); return; }   // 🎆 그림이 있으면 넘친 것은 그냥 둔다 (둥근 빛 금지)
            fireballsThisFrame++;
            LoadAnims();
            if (PlayVfx(VBlast, at, Mathf.Max(Mathf.Min(R * 1.2f, cap) * 1.8f, 1.4f * OrthoBase / 6f), 58, 0, 1, new Color(1, 1, 1, 0.95f), Random.value < 0.5f) >= 0)
            {   // 🎆 11-25 픽셀랩 중간 폭발 (그림이 칸의 90% · 11-25 사진 판독 「거의 안 보임」 → 1.4배 · 11-27 「아직 작다」 → 1.8배 · 바닥 1.1 → 1.4) — 둥근 빛 · 빛살 없이 불똥만
                for (int i = 0; i < 4; i++) Add(pixel, at, Random.Range(0.08f, 0.14f), new Color(1f, Random.Range(0.5f, 0.85f), 0.25f), 0, Random.Range(0.4f, 0.7f)).v = (Vector3)(Random.insideUnitCircle.normalized * Random.Range(2f, 5f) * R);
                return;
            }
            if (animExplode != null)
            {   // 💥 픽셀랩 폭발 9장 — 한 번 재생
                var sr = MakeAnim(animExplode[0], at, Mathf.Min(R * 1.2f, cap), new Color(1, 1, 1, 0.9f), 58);   // 판 전체 기준 · 폭발 반지름에 맞춤
                sr.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0, 4) * 90);
                frameFx.Add(new FrameFx { sr = sr, f = animExplode, fps = 20 });
            }
            else
            {
                Add(glow, at, R * 2.6f, new Color(1f, 0.42f, 0.12f, 0.55f), 7, 0.42f);
                Add(glow, at, R * 1.5f, new Color(1f, 0.78f, 0.35f, 0.85f), 7, 0.28f);
                Add(glow, at, R * 0.7f, new Color(1f, 1f, 0.95f, 1f), 7, 0.16f);
            }
            Star(at, new Color(1f, 0.8f, 0.4f), R * 1.4f, 9, 0.24f);
            for (int i = 0; i < 6; i++) Add(pixel, at, Random.Range(0.08f, 0.14f), new Color(1f, Random.Range(0.5f, 0.85f), 0.25f), 0, Random.Range(0.4f, 0.7f)).v = (Vector3)(Random.insideUnitCircle.normalized * Random.Range(2f, 5f) * R);
        }

        static readonly Dictionary<int, Sprite> gatePx = new Dictionary<int, Sprite>();
        static Sprite GatePx(int n)
        {   // 🛰 관문 잔해 — 픽셀랩 Resources/gate/gate_0~7 (항로 순위)
            if (gatePx.TryGetValue(n, out var s) && s != null) return s;
            s = Resources.Load<Sprite>("gate/gate_" + Mathf.Clamp(n, 0, 10)); gatePx[n] = s; return s;
        }
        void OnTier(int tier)
        {
            hud?.BeginChainCue(tier);
            // 🔴 도파민 사다리 — 연쇄 10 · 30 · 80 · 200
            bool calm = hud != null && hud.reduceMotion;
            switch (tier)
            {
                case 1: shake = Mathf.Max(shake, 0.06f); break;
                case 2: edgeGlow = Mathf.Max(edgeGlow, 0.7f); OrbitSfx.Play("collide", 0.8f); break;
                case 3: edgeGlow = 1f; bandLit = 1f; kessT = 1.4f; kessText = Loc.T("케슬러!"); OrbitSfx.Play("cine", 1f); break;
                case 4: if (!calm) flash = Mathf.Max(flash,.35f); bandLit = 1f; rimLit = 1f; kessT = 2.4f; kessText = Loc.T("케슬러 연쇄"); OrbitSfx.Play("ending", 0.65f); break;
            }
        }

        /// <summary>🔴 빔 — 화면 아래 선체(포구)에서 조준점까지 (사장님 09-23: "집게보단 우주선에서 빔 쏘는 느낌")</summary>
        void Beam(Vector3 at, bool hit)
        {
            var muzzle = sim.R != null && !sim.R.over ? ShotFrom() : new Vector3(0, camBase - OrthoBase - 0.4f, 0);   // 청소선에서 나간다 (09-24)
            int power = sim.Lv("c_pow");
            AddSurfaceLight(muzzle,at,EffectPixel*(30+power*2),new Color(.41f,.86f,1f),hit ? .95f+.08f*power : .4f,.2f);
            if (hit && power >= 2 && hud != null && !hud.reduceMotion && FlashMul >= 1)
            {
                // Thin flecks leave the actual hit point. No secondary damage or enlarged hit ring.
                float spin = (at.x + at.y) * .73f;
                int count = power == 3 ? 7 : 4;
                for (int i=0;i<count;i++)
                {
                    float a = spin + i*Mathf.PI*2/count;
                    Vector3 ray = new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * EffectPixel;
                    DelayedStroke(at+ray*5,at+ray*(9+i%3),Amber2,.095f,.02f,1);
                    DelayedStroke(at+ray*(11+i%3),at+ray*(14+2*(i%3)),i%2==0 ? Amber : Amber2,.11f,.065f,1);
                }
            }
            var core = Add(pixel, at, 0.05f, hit ? new Color(.91f,1f,1f) : new Color(.58f,.81f,.94f,.62f), 8, .21f+.025f*power);
            core.a = muzzle; core.b = at; core.size = hit ? .105f+.025f*power : .065f; core.sr.sortingOrder=169;
            var halo = Add(pixel, at, 0.05f, new Color(.22f,.78f,1f, hit ? .52f : .19f), 8, .19f+.024f*power);
            halo.a = muzzle; halo.b = at; halo.sr.sortingOrder=168; halo.size = hit ? .21f+.053f*power : .12f;   // 11-27 판독 「가장자리 번짐이 길고 흐림」 0.3 → 0.18초 · 진하기 0.55 → 0.38 · 굵기 0.3 → 0.18
            if (hit)
            {
                if(power>=2) Zap(muzzle, at, new Color(.36f,.84f,1f), .08f, .14f, 7);                                // ⚡ 빔 둘레 번개
                if (PlayVfx(VBeamHit, at, 0.95f * OrthoBase / 6f, 113, Random.Range(0, 4) * 90f) < 0 && PlayVfx(VLaserHit, at, 1.1f * OrthoBase / 6f, 113, Random.Range(0, 4) * 90f, 0, new Color(1f, 0.88f, 0.6f)) < 0) { Add(glow, at, 0.5f, new Color(1f, 0.87f, 0.58f, 0.6f), 7, 0.18f); Star(at, new Color(1f, 0.85f, 0.5f), 0.45f, 6, 0.14f); }   // 🎆 11-27 빔이 지지는 자리 그림 (없으면 레이저 불꽃 · 빛)   // 🎆 11-25 맞는 자리 불꽃 그림 (없으면 빛 · 빛살)
            }
        }

        // 🚀 작살선 — 10-18 사장님 「욘두 화살처럼」 (c64a2d03 · 11-27 gear-era-1124 에서 가져옴): 화살이 맞힌 자리들을 꺾여 이어 날고 붉은 꼬리를 남긴 뒤 크게 휘어 배로 돌아온다
        //    판정은 sim.Harpoon 이 쏘는 순간 끝냈다 — 여기선 그 길을 시간차로 그리기만 한다 (조각 수: 구간마다 6조각 × 꼬리 · 머리)
        //    🎆 11-27 V1a: 포구 = vfx_harpoon_fire(ShotFrom) · 날아가는 동안 vfx_harpoon_trail · 꺾이는 점마다 vfx_harpoon_hit (머리 빛 · 고리 같은 둥근 빛은 그림이 없을 때만)

        void TeslaRingFallbackFx(Vector3 at, float r)
        {
            if (r <= 0) return;
            float map = (float)sim.Bo / PxPerUnit;
            r = Mathf.Min(r, map * 0.85f);
            float fade = Mathf.Clamp01(1f - r / Mathf.Max(0.1f, map * 1.15f));
            var col = new Color(0.24f, 1f, 0.91f, 0.75f * fade + 0.17f);
            Vector3 point(float a, float radius)
            {
                var p = at + new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius * (float)SweepSim.Tilt, 0);
                float limit = map * 0.96f;
                float dist = Mathf.Sqrt(p.x * p.x + p.y * p.y / ((float)SweepSim.Tilt * (float)SweepSim.Tilt));
                return dist > limit ? p * (limit / dist) : p;
            }
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f, b = (i + 1) * Mathf.PI / 4f;
                var p0 = point(a, r); var p1 = point(b, r);
                var line = Add(pixel, p0, 0.04f, col, 8, 0.12f); line.a = p0; line.b = p1; line.size = 0.035f; line.sr.sortingOrder = 116;
                var inner = Add(pixel, p0, 0.04f, new Color(0.87f, 1f, 1f, 0.54f * fade), 8, 0.10f);
                inner.a = point(a, Mathf.Max(0, r - 0.07f)); inner.b = point(b, Mathf.Max(0, r - 0.07f)); inner.size = 0.015f; inner.sr.sortingOrder = 117;
            }
            if (r < 0.22f) for (int i = 0; i < 4; i++) { var flashBit = Add(square, at + new Vector3((i % 2 == 0 ? 1 : -1) * 0.09f, (i < 2 ? 1 : -1) * 0.07f, 0), 0.11f, Color.white, 7, 0.14f); flashBit.sr.sortingOrder = 119; }
            if (sim.R != null && Time.frameCount % 3 == 0)
            {
                int glints = 0;
                foreach (var d in sim.R.junk)
                {
                    if (d.dead || glints >= 3) continue;
                    var p = PxToWorld(d.x, d.y); var delta = p - at;
                    float distance = Mathf.Sqrt(delta.x * delta.x + delta.y * delta.y / ((float)SweepSim.Tilt * (float)SweepSim.Tilt));
                    if (Mathf.Abs(distance - r) > 0.18f) continue;
                    var bit = Add(square, p, 0.08f, new Color(0.8f, 1f, 0.95f), 7, 0.11f); bit.sr.sortingOrder = 118; glints++;
                }
            }
        }
        // 🚀 전격선 — 쏠 때 포구 번쩍 (구체는 DrawOrbs 가 매 판 그린다 · 09-27)
        void TeslaFx()
        {
            var muzzle = sim.R != null && !sim.R.over ? ShotFrom() : new Vector3(0, camBase - OrthoBase - 0.4f, 0);
            if (VMuzzle == null) { Add(glow, muzzle, 0.9f, new Color(0.6f, 0.9f, 1f, 0.9f), 7, 0.12f); Star(muzzle, new Color(0.75f, 0.95f, 1f), 0.5f, 6, 0.1f); }   // 🎆 그림이 있으면 ShotFrom 섬광
            OrbitSfx.PlayPitch("launch", 0.3f, 1.8f);
        }
        // 🚀 미사일선 — 발사 연기 · 날아가는 미사일(빨간 머리 + 꼬리 연기) · 닿으면 작은 폭발 (09-27)
        void MissileLaunchFx()
        {
            var muzzle = sim.R != null && !sim.R.over ? ShotFrom() : new Vector3(0, camBase - OrthoBase - 0.4f, 0);
            if (VMuzzle == null) Add(glow, muzzle, 0.55f, new Color(1f, 0.7f, 0.45f, 0.8f), 7, 0.08f);   // 🎆 그림이 있으면 ShotFrom 섬광
            if (VMissileFire == null) for (int i = 0; i < 3; i++) { var sm = Add(glow, muzzle, 0.3f, new Color(0.7f, 0.7f, 0.75f, 0.5f), 0, 0.5f); sm.v = new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(-0.6f, 0.2f), 0); }   // 🎆 11-27 V1b 발사 연기 그림이 있으면 둥근 연기 없이
            OrbitSfx.PlayPitch("launch", 0.18f, 2.2f);
        }
        void DrawMissiles()
        {
            bool art = MissileTrails();                                               // 🎆 11-27 V1b 미사일 꼬리 그림 (있으면 둥근 빛 머리 · 연기 없이)
            if (sim.R == null || art) return;
            foreach (var m in sim.R.missiles)
            {
                var p = PxToWorld(m.x, m.y);
                Add(glow, p, 0.2f, new Color(1f, 0.35f, 0.3f, 0.95f), 7, 0.03f);
                Add(glow, p, 0.42f, new Color(1f, 0.55f, 0.35f, 0.35f), 7, 0.03f);
                if (Random.value < 0.6f) Add(glow, p, 0.16f, new Color(0.85f, 0.85f, 0.9f, 0.45f), 0, 0.35f);   // 꼬리 연기
            }
        }
        void DrawOrbs()
        {
            DrawTeslaSalvos();
            int on = 0; bool art = VTeslaOrb != null;                                   // 🎆 11-27 구체 그림 (없으면 둥근 빛 둘)
            if (sim.R != null)
            {
                float t = Time.time;
                foreach (var o in sim.R.orbs)
                {
                    if (o.tesla != TeslaCast.None && teslaSurface != null) continue;
                    double ox = o.x - o.launchX, oy = o.y - o.launchY; if (!o.there && ox * ox + oy * oy < 16 * 16) continue;   // 11-27 판독: 막 떠난 구체가 포구에 둥근 파랑 구슬로 남았다 → 포구 근처는 tesla_fire 가 맡는다
                    var p = PxToWorld(o.x, o.y); float pul = 0.5f + 0.5f * Mathf.Sin(t * 30 + (float)o.x);
                    if (art && on < OrbViewCap) OrbViewAt(on++, p, (0.8f + 0.08f * pul) * OrthoBase / 6f, on * 2);
                    else
                    {
                        Add(glow, p, 0.62f + 0.12f * pul, new Color(0.45f, 0.8f, 1f, 0.55f), 7, 0.035f);
                        Add(glow, p, 0.26f, new Color(0.9f, 0.98f, 1f, 0.95f), 7, 0.035f);
                    }
                    if (Random.value < 0.35f) { var q = p + (Vector3)(Random.insideUnitCircle * 0.35f); Zap(p, q, new Color(0.7f, 0.9f, 1f), 0.05f, 0.08f, 3); }
                }
            }
            OrbViewEnd(on);
        }



        // 💰 값 숫자 — 가까이(45px) · 막(0.35초) 뜬 같은 색 숫자가 있으면 거기에 더한다 (09-24: +257 수십 개가 뭉쳐 글자 덩어리가 됐다)
        void CoinPop(double x, double y, string pre, double v, Color c)
        {
            var at = new Vector2((float)x, (float)y);
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var q = pops[i];
                if (q.val <= 0 || q.age > 0.45f || q.c != c || (q.px - at).sqrMagnitude > 80 * 80) continue;   // 45 → 80 · 0.35 → 0.45초 — 돈 숫자가 겹쳐 쌓였다 (09-26 밤)
                q.val += v; q.text = pre + KNum.Fmt(q.val); q.size = 14 + Mathf.Min(12, Mathf.Log10((float)q.val + 1) * 2); q.age = Mathf.Min(q.age, 0.2f);
                return;
            }
            PopAt(x, y, pre + KNum.Fmt(v), c, 14 + Mathf.Min(10, Mathf.Log10((float)v + 1) * 2));
            pops[pops.Count - 1].val = v;
        }

        public void PopAt(double x, double y, string text, Color c, float size)
        {
            var at = new Vector2((float)x + Random.Range(-6f, 6f), (float)y);
            for (int i = pops.Count - 1; i >= 0; i--)
            {   // 같은 말이 막 떠 있으면 합친다 — 「치명타! ×3」
                var q = pops[i]; if (q.val > 0 || q.baseText != text || q.age > 0.6f || (q.px - at).sqrMagnitude > 140 * 140) continue;
                q.n++; q.text = text + " ×" + q.n; q.age = Mathf.Min(q.age, 0.15f); return;
            }
            while (pops.Count >= 6) pops.RemoveAt(0);                          // 한 번에 여섯까지 (정돈 2)
            pops.Add(new Pop { px = at, text = text, baseText = text, c = c, size = size });
        }

        public static Color JunkColor(int k)
        {
            switch (k)
            {
                case SweepSim.Vault: return Amber;
                case SweepSim.Fuel: return Green;
                case SweepSim.Tank: return Red;
                case SweepSim.Sat: return new Color(0.69f, 0.73f, 0.78f);
                case SweepSim.Rocket: return new Color(0.65f, 0.64f, 0.6f);
                case SweepSim.Big: return new Color(0.79f, 0.82f, 0.85f);
                default: return new Color(0.56f, 0.59f, 0.65f);
            }
        }

        public static Color AttColor(Att a)
        {
            switch (a)
            {
                case Att.FuelPod: return Green;
                case Att.Pouch: return Amber;
                case Att.Beacon: case Att.Magnet: return Mag;
                case Att.Det: return Red;
                case Att.Ice: return Ice;
                case Att.Armor: return new Color(0.42f, 0.46f, 0.52f);
                case Att.BBox: return Orange;
                case Att.Gold: return new Color(1f, 0.84f, 0.2f);
                case Att.Rock: return new Color(0.8f, 0.55f, 1f);
                default: return new Color(0.56f, 0.63f, 0.72f);
            }
        }

    }
}
