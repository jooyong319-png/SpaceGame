using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        void PlayPrimaryShotEvent(SwEvent e, Vector3 at)
        {
            if (e.text == "aux") return;
            if (e.k == 1) retKick = 1f;
            if (sim.Ship == SweepSim.HarpoonShip) { HarpoonFx((int)e.v); return; }   // 🚀 작살선 — 욘두 화살 (경로는 sim.HarpoonLog · 11-27)
            if (sim.Ship == SweepSim.MissileShip)
            {
                if (e.k == 1) MissileLaunchFx();
                if (e.text == "intercept") Shot(PxToWorld(sim.ShipX,sim.ShipY), at, Amber2, .08f, 0, .085f);
                return;
            }             // 🚀 미사일선
            bool spot = e.v <= SweepSim.PickR + 0.1;      // 아직 좁은 빔 — 한 점
            if(e.shot>0){ExtraPrimaryFx(at,e.shot==2,e.k==1);return;}
            Beam(at, e.k == 1);
            if (e.k == 1 && VBeamHit == null) RingFx(at, Amber2, spot ? 0.26f : 0.22f, (float)e.v * 2 / PxPerUnit);   // 🎆 11-27 맞는 자리 그림이 있으면 둥근 고리 없이
            if (e.k == 1)
            {
                OrbitSfx.Play(spot ? "clank" : "tick", spot ? 0.5f : 0.45f, 0.05f);
                shake = Mathf.Max(shake, spot ? 0.045f : 0.035f);
                Burst(at, Amber2, spot ? 3 : 5, 2.2f);
            }
        }

        void PlayDebrisBreakEvent(SwEvent e, Vector3 at)
        {
            int k = e.k / 100; var att = (Att)(e.k % 100);
            bool large = k == SweepSim.Big, tiny = k == SweepSim.Chip;
            bool calm = hud != null && hud.reduceMotion;
            if (Time.time - brokeWinT > 0.25f) { brokeWinT = Time.time; brokeWinN = 0; }
            if (!tiny && !calm && brokeWinN < 5) SplitScrap((int)e.v-1,at);
            // 💥 드물게 부서질 때(초반)만 굵게 — 번쩍 · 파편 · 경직 · 흔들림 (09-24 사장님 15번 「극 초반 타격감」). 후반 수백 개/초엔 가벼운 그대로
            int vb = VfxBroke(at, (int)e.v - 1, k, att); bool vOn = vb >= 0;      // 🎆 11-25 픽셀랩 부서짐 그림 (금속 · 얼음 · 금 · 관문) — 있으면 둥근 번쩍은 빼고 파편은 줄인다
            if (++brokeWinN <= 4)
            {
                if (!vOn) Add(glow, at, 0.6f * OrthoBase / 6f, new Color(1f, 0.93f, 0.75f, 0.9f), 7, 0.09f).sr.sortingOrder = 120;
                Burst(at, Color.Lerp(JunkColor(k), Color.white, 0.3f), calm ? 2 : tiny ? 3 : large ? 8 : 5, tiny ? 2.6f : 4f);
                if (large)
                {
                    // The white fracture is a fixed contact cue, even with motion disabled.
                    Add(glow,at,1.12f*OrthoBase/6f,new Color(1,.63f,.24f,.63f),7,.16f).sr.sortingOrder=118;
                    Burst(at,new Color(1,.80f,.49f),calm ? 3 : 9,calm ? 1.5f : 6f);
                }

                else if (tiny)
                {
                    Add(glow,at,.49f*OrthoBase/6f,new Color(.39f,.9f,1,.78f),7,.12f).sr.sortingOrder=118;
                    Burst(at,new Color(.58f,.94f,1),calm ? 2 : 4,2.9f);
                }
                if (!calm && !tiny) shake = Mathf.Max(shake, .055f);
                if (!tiny) OrbitSfx.Play("clank", large ? .59f : .39f, .08f, .02f);
            }
            if (brokeWinN <= 12)
                Burst(at, JunkColor(k), calm ? 1 : large ? 14 : k == SweepSim.Vault ? 5 : tiny ? 1 : vOn ? 2 : 3, large ? 6f : 3f);
            if (att != Att.None && att != Att.Cable) Burst(at, AttColor(att), vOn ? 2 : 3, 3.5f);
            OrbitSfx.Play(k == SweepSim.Big ? "break" : k == SweepSim.Vault ? "unit" : k == SweepSim.Chip ? "pick" : "clank", k == SweepSim.Chip ? 0.3f : 0.7f, 0.03f);
            if (large && !calm && brokeWinN <= 4) shake = Mathf.Max(shake, .18f);
        }

        SweepRun payoutRun;
        double payoutTime;
        internal int PaidChain {get;private set;}
        internal string ChainPayment {get;private set;}
        internal float ChainPaymentAlpha => payoutRun!=null && payoutRun==sim.R && sim.R.t>=payoutTime
            ? Mathf.Clamp01((float)(1.6-(sim.R.t-payoutTime))*4) : 0;

        void PlayChainPayoutEvent(SwEvent e, Vector3 at)
        {
            if (e.v < 1) return;                                                  // 돈은 부술 때 이미 들어갔다 — 여기선 보여 주기만
            if (e.k >= 5)
            {
                // Leave the firing lane free, especially with a long localised amount.
                if(sim.GateJunk!=null) {
                    payoutRun=sim.R;
                    payoutTime=sim.R.t;
                    PaidChain=e.k;
                    ChainPayment="+"+KNum.Fmt(e.v);
                } else {
                    PopAt(e.x, e.y - 34, Loc.T("연쇄 ") + e.k + Loc.T(" 보너스 +") + KNum.Fmt(e.v), new Color(1f, 0.87f, 0.4f), 18 + Mathf.Min(10, e.k / 20f));
                }
                int coins = Mathf.Clamp(6 + e.k / 6, 6, 36);
                for (int i = 0; i < coins && fx.Count < 880; i++) Add(disc, at + (Vector3)(Random.insideUnitCircle * 0.4f), 0.13f, Amber, 2, 1.4f + i * 0.02f).v = (Vector3)(Random.insideUnitCircle.normalized * Random.Range(2f, 5f));
                OrbitSfx.Play("buy", 0.9f); OrbitSfx.Play("coin", 0.8f, 0.05f);
                creditPulse = 1; shake = Mathf.Max(shake, 0.05f + Mathf.Min(0.1f, e.k / 1000f));
            }
        }

        void PlayMeteorEvent(SwEvent e, Vector3 at)
        {
            var to = at; var from = new Vector3(to.x-EffectPixel*70,cam.transform.position.y+cam.orthographicSize-EffectPixel*55,to.z);
            if (Prop(ref meteorSpr, "meteor") != null) meteors.Add(new Meteor { sr = MakeAnim(meteorSpr, from, 0.9f, Color.white, 122), a = from, b = to, started = sim.R.t });
            else { var tail = Add(pixel, from, 0.05f, new Color(1f, 0.6f, 0.2f, 0.9f), 8, 0.4f); tail.a = from; tail.b = to; tail.size = 0.25f; }
            OrbitSfx.Play("launch", 0.7f);                                              // ☄ 빛 · 흔들림은 떨어질 때 (UpdateMissiles)
            PixelOutline(to,EffectPixel*10,new Color(1f,.65f,.25f,1),.55f,8);
            Note(Loc.T("운석!"), Orange);
        }

        void PlayLaserEvent(SwEvent e)
        {
            if ((e.k & (4 | 16 | 32 | 64)) == 0) { SupportLaserFx(e); return; }
            var s0 = PxToWorld(e.x, e.y); var s1 = PxToWorld(e.x2, e.y2); bool awk = (e.k & 2) != 0, cr = (e.k & 1) != 0;
            float w = (float)e.v * 2 / PxPerUnit;
            bool ice = (e.k & 32) != 0, sling = (e.k & 4) != 0;
            if ((e.k & 16) != 0) return; // Persistent fence follows the live mine endpoints.
            if(sling) { SlingFragmentFx(s0,s1); return; }
            Color hc = ice ? new Color(0.55f, 0.85f, 1f, 0.4f) : awk ? new Color(1f, 0.45f, 0.9f, 0.35f) : new Color(1f, 0.3f, 0.25f, 0.35f);
            Color cc = ice ? new Color(0.9f, 0.98f, 1f, 1f) : cr ? new Color(1f, 1f, 0.8f, 1f) : new Color(1f, 0.85f, 0.8f, 0.95f);
            bool spot = (e.k & 64) != 0; float spotR = spot ? (float)e.v / PxPerUnit : 0;       // 64 = 조준점 원 (레이저 · 냉동)
            if (spot) { w = ice ? 0.08f : 0.07f; hc.a *= 0.6f; }                                      // 굵으면 도트 격자에서 계단 띠가 됐다 (09-25 점검)
            if (!(spot && ice))
            {
                var halo = Add(pixel, s0, 0.05f, hc, 8, 0.13f); halo.a = s0; halo.b = s1; halo.size = w;
                var core = Add(pixel, s0, 0.05f, cc, 8, 0.1f); core.a = s0; core.b = s1; core.size = Mathf.Max(0.04f, w * 0.22f);
            }
            if (!ice && Time.time - lastLaserCharge > 0.3f)
            {   // 🔴 레이저 — 포구에 충전 빛이 모였다가 · 끝에서 불똥 (0.3초에 한 번 — 쬐는 동안 매번이면 시끄럽다)
                lastLaserCharge = Time.time;
                for (int q = 0; q < 6; q++) { var cp = s0 + (Vector3)(Random.insideUnitCircle.normalized * 0.35f); Add(pixel, cp, 0.06f, new Color(1f, 0.7f, 0.45f), 0, 0.08f).v = (s0 - cp) / 0.08f; }
                var wide = Add(pixel, s0, 0.05f, new Color(hc.r, hc.g, hc.b, hc.a * 0.6f), 8, 0.22f); wide.a = s0; wide.b = s1; wide.size = w * 1.8f;   // 굵어졌다가 가늘어진다
                for (int q = 0; q < 3; q++) Add(pixel, s1, 0.06f, new Color(1f, 0.82f, 0.55f), 0, 0.25f).v = (Vector3)(Random.insideUnitCircle.normalized * Random.Range(1.5f, 3f));
            }
            if (spot && ice)
            {   // ❄ 냉동 — 얼음 탄 세 발이 0.03초 간격으로 꽂힌다 (0.08초 안에 닿음 · 규칙은 즉시)
                OrbitSfx.Play("freeze_cast",.86f,.2f);
                if (!FlyVfx(VFrostShell, s0, Vector3.Lerp(s0, s1, .12f), s1, 40f * TK * 1.2f, 0.1f))   // 🎆 11-27 V1b 서리 포탄 그림 (없으면 얼음 탄 셋)
                    for (int q = 0; q < 3; q++) Shot(s0, s1 + new Vector3((q - 1) * spotR * 0.35f, (q - 1) * spotR * 0.2f), new Color(0.9f, 0.97f, 1f), 0.09f, q * 0.03f, 0.08f);
            }
            if (spot && !ice)
            {
                bool lh = LoopFx("lz", VWLaserHit, s1, Mathf.Max(spotR * 2.6f, 0.55f * OrthoBase / 6f), 0.2f, 59);   // 🎆 11-27 V5 레이저 닿는 자리 반복 그림 (있으면 불똥 고리 · 둥근 끓는 점 · 둥근 빛 없이)
                if (!lh) {
                if (Random.value < 0.5f) for (int q = 0; q < 6; q++) Add(pixel, s1 + (Vector3)(Random.insideUnitCircle.normalized * spotR), 0.06f, new Color(1f, 0.6f, 0.35f, 0.75f), 0, 0.2f);   // 🔴 09-27 태우는 원 경계 — 불똥 알갱이   // 🔴 태우는 점 — 픽셀랩 끓는 점이 조준점에서 반복 (없으면 빛 번짐)
                LoadAnims();
                if (animBurn != null)
                {
                    if (burnView == null) burnView = Make(animBurn[0], s1, 1f, Color.white, 59);
                    burnView.transform.position = s1; burnView.transform.localScale = Vector3.one * spotR * 1.1f / FullW(animBurn[0]); burnView.color = new Color(1, 1, 1, 0.8f); burnT = 0.18f;   // 🔴 태우는 점이 레이저 범위의 2배로 커서 조준점에 큰 주황 공 — 절반 · 조금 투명 (09-26 「너무 큰 게」) · 11-25 주석에 삼켜졌던 burnT 를 꺼냄
                }
                else { Add(glow, s1, spotR * 2.6f, new Color(1f, 0.35f, 0.25f, 0.55f), 7, 0.12f); Add(glow, s1, spotR * 1.1f, new Color(1f, 0.95f, 0.85f, 0.9f), 7, 0.09f); }
                }
                if (Random.value < 0.5f) Add(pixel, s1, 0.07f, new Color(1f, 0.7f, 0.4f), 0, 0.3f).v = (Vector3)(Random.insideUnitCircle.normalized * Random.Range(1.5f, 3.5f));
            }
            if (spot && ice)
            {   // ❄ 서리 원 — 픽셀랩 얼음 폭발 (0.25초마다 한 번 · 없으면 원 + 서리)
                if (awk) return; // Icefall shows one spear per locked target, not a circular hit.
                LoadAnims();
                bool wfz = sim.Lv("w_frz_u") > 0 || FrostAreaSuppressed(s1) ? FrostUpgradeFx(s1, spotR) : LoopFx("frz", VWFrzHit, s1, Mathf.Max(spotR * 2.2f, 0.6f * OrthoBase / 6f), 0.3f, 114);   // 🎆 11-27 V5 보조 냉동 빔 닿는 자리 (냉동선은 V1b 결정)
                bool fh = wfz || VFrostHit != null;
                if (!wfz && Time.time - lastFrost > 0.25f) { lastFrost = Time.time; if (!fh || PlayVfx(VFrostHit, s1, Mathf.Max(spotR * 2f / 0.8f * 0.75f, 0.7f * OrthoBase / 6f), 114, Random.Range(0, 4) * 90f, 1, null, false, 0.1f) < 0) FrostFlakes(s1, spotR); }   // 🎆 11-27 V1b 얼음 결정 그림 (포탄이 닿는 0.1초 뒤 · 없으면 눈꽃)
                if (!fh) {   // ❄ 코드로 그린 얼음 — 고리 + 조각 넷 (09-26 · 픽셀랩 눈꽃은 과했다)
                for (int q = 0; q < 3; q++) { var fp = s1 + (Vector3)(Random.insideUnitCircle * spotR); Add(pixel, fp, 0.08f, new Color(0.9f, 0.98f, 1f), 0, 0.5f).v = (Vector3)(Random.insideUnitCircle * 0.6f); }
                for (int q = 0; q < 10; q++) { var ep = s1 + (Vector3)(Random.insideUnitCircle.normalized * spotR); Add(pixel, ep, 0.06f, new Color(0.8f, 0.93f, 1f, 0.8f), 0, 0.3f); }
                }                                                                            // 그림이 있으면 둥근 점 고리 · 서리 알갱이 없이   // ❄ 09-27 사장님 「범위가 표시에 비해 너무 크다」 — 눈꽃 가지 끝(그림 폭의 37.5%)이 실제 범위에 닿게 키우고, 경계에 서리 알갱이
            }
            if (cr) Star(s1, hc, 0.5f, 7, 0.16f);                             // 치명타 — 끝점에서 빛살
            if (Random.value < 0.25f) OrbitSfx.PlayPitch("tick", 0.12f, ice ? 2.8f : 2.2f + Random.value * 0.3f);
        }

        void PlayVolleyEvent(SwEvent e)
        {
            bool first = volleyFxRun != sim.R;
            volleyFxRun = sim.R;
            if (first) {
                if (!sim.VolleyManual) VolleyReadyFx();
                hitStop = Mathf.Max(hitStop, 0.025f); flash = Mathf.Max(flash, 0.12f);
                if (hud != null) hud.Big(Loc.T("전탄 발사!"), .65f, 26, new Color(1f, .87f, .58f));
            }
            shake = Mathf.Max(shake, first ? .14f : .045f);
            OrbitSfx.Play("launch", first ? .8f : .5f);
        }

        void PlayShellEvent(SwEvent e)
        {
            if (e.cluster != ClusterPart.None && UseClusterSurface(e.clusterAwake))
            {
                LaunchCluster(e);
                return;
            }
            var s0 = PxToWorld(e.x, e.y); var s1 = PxToWorld(e.x2, e.y2);
            if (e.k == 1)
            {   // 자탄 — 터진 자리에서 파편 자리로 짧은 포물선
                var bl = Make(square, s0, EffectPixel*2, new Color(1f, 0.82f, 0.54f), 62); bl.enabled = false;   // 11-27 둥근 점 → 네모 파편
                missiles.Add(new Missile { sr = bl, p0 = s0, p1 = (s0 + s1) / 2 + new Vector3(0, 0.3f, 0), p2 = s1, delay = 0.35f, dur = Mathf.Max(0.08f, (float)e.v - 0.35f), small = true, pixelGrid = true });
                return;
            }
            float bend = (Random.value < 0.5f ? -1 : 1) * Random.Range(0.8f, 1.8f);
            var c1 = (s0 + s1) / 2 + new Vector3(bend, 0, 0); c1.y = Mathf.Max(s0.y, s1.y) + 1.2f;   // 위로 튀어 나갔다가 휘어 떨어진다
            var mf = OrbitFxArt.Missile;
            // The 13x5 projectile uses the same pixel grid as its split fragments.
            missiles.Add(new Missile { sr = Make(mf[0], s0, EffectPixel*13, Color.white, 114), p0 = s0, p1 = c1, p2 = s1, dur = .35f, pixelGrid = true });
            ClusterPixelFx(s1,EffectPixel*18,.35f);
            OrbitSfx.PlayPitch("launch", 0.3f, 2.2f);
        }

        void PlayBeamCurtainEvent(SwEvent e)
        {
            var s0 = PxToWorld(0, e.y); var s1 = PxToWorld(e.v, e.y);
            var h = Add(pixel, s0, 0.05f, new Color(1f, 0.82f, 0.45f, 0.6f), 8, 0.4f); h.a = s0; h.b = s1; h.size = 0.28f;
            var c = Add(pixel, s0, 0.05f, Color.white, 8, 0.3f); c.a = s0; c.b = s1; c.size = 0.1f;
            shake = Mathf.Max(shake, 0.15f); flash = Mathf.Max(flash, 0.08f); OrbitSfx.PlayPitch("launch", 0.5f, 1.3f);
        }

        void PlayHoleCoreEvent(SwEvent e, Vector3 at)
        {
            var tg = PxToWorld(e.x2, e.y2);
            SlingFragmentFx(at,tg);
            ReadableTrace(at,tg,new Color(.85f,.65f,1f,1));
            OrbitSfx.Play("launch",.5f,.05f);
        }

        void PlayAwakenedShotEvent(SwEvent e, Vector3 at)
        {
            var tg = PxToWorld(e.x2, e.y2); int wk = e.k;
            if (wk == 1) ReadableTrace(at,tg,new Color(1f,.45f,.55f,1),.025f,true);                                                       // 굴절 거울 — 꺾인 빔은 Beam 사건이 그림 · 맞은 자리만
            else if (wk == 2)
            {
                if (!TryTeslaArc(e))
                    DrawBolt(new LateBolt { p0 = at, p1 = tg, c = new Color(1f, 1f, .75f) });
            }   // 번개 사슬 — 한 칸씩
            else if (wk == 3 || wk == 5 || wk == 8)                                                                              // 압축 발사 · 빙하 창 · 유도 포격 — 시작 → 목표 한 줄
            {
                var col = wk == 3 ? new Color(0.8f, 0.78f, 0.7f, 0.85f) : wk == 5 ? new Color(Ice.r, Ice.g, Ice.b, 0.85f) : new Color(1f, 0.7f, 0.35f, 0.5f);
                var h = Add(pixel, at, 0.05f, col, 8, wk == 8 ? 0.5f : 0.3f); h.a = at; h.b = tg; h.size = wk == 8 ? 0.06f : 0.16f;
                if (wk != 8) Burst(tg, col, wk == 3 ? 8 : 5, 2.4f);
                if (wk == 3) { shake = Mathf.Max(shake, 0.12f); OrbitSfx.Play("clank", 0.5f, 0.05f); }
            }
            else if (wk == 4) Burst(at, new Color(1f, 0.45f, 0.35f), 6, 2.2f);                                                // 추적 기뢰 — 터질 때
            else if (wk == 6) { for (int q = 0; q < 12; q++) { var cp = at + (Vector3)(Random.insideUnitCircle.normalized * 1.4f); Add(pixel, cp, 0.07f, new Color(0.75f, 1f, 0.55f), 0, 0.85f).v = (at - cp) / 0.85f; } }   // 역집중탄 — 조각이 한 점으로 모임
            else if (wk == 7) { /* Rail event draws the reflection joint and returning pulse. */ }                                                   // 반사 궤도 — 꺾이는 자리 (줄은 Rail 사건)
        }

        void PlayEclipseEvent(SwEvent e, Vector3 at)
        {
            float rr = (float)e.v / PxPerUnit;
            Burst(at, new Color(1f, 0.93f, 0.6f), 14, 3.2f); Burst(at, new Color(0.75f, 0.55f, 1f), 10, 2.4f);
            for (int q = 0; q < 16; q++) { var dir = (Vector3)(Random.insideUnitCircle.normalized); Add(pixel, at, 0.08f, q % 2 == 0 ? new Color(1f, 0.9f, 0.55f) : new Color(0.8f, 0.6f, 1f), 0, 0.4f).v = dir * rr / 0.4f; }
            shake = Mathf.Max(shake, 0.25f); flash = Mathf.Max(flash, 0.15f); OrbitSfx.Play("blast", 0.9f, 0.05f);
        }

        void PlayRailEvent(SwEvent e)
        {
            RailReadableFx(e);
            shake = Mathf.Max(shake, .045f);
            OrbitSfx.PlayPitch("launch", .4f, 1.6f);
            if (e.v >= 5) PopAt(e.x2 * 0.3 + e.x * 0.7, e.y2 * 0.3 + e.y * 0.7 - 20, (int)e.v + Loc.T("개 관통!"), Cyan, 18);
        }

        void PlayBoltEvent(SwEvent e)
        {
            if (TryTeslaArc(e)) return;
            var c = e.k == 1 ? new Color(1f, 1f, 0.75f) : new Color(0.7f, 0.85f, 1f);
            var lb = new LateBolt { p0 = PxToWorld(e.x, e.y), p1 = PxToWorld(e.x2, e.y2), c = c, hop = (int)e.v, delay = (float)e.v * 0.03f };   // ⚡ 한 칸씩 차례로 튄다
            if (lb.delay <= 0) DrawBolt(lb); else lateBolts.Add(lb);
        }

        void PlayRingEvent(SwEvent e, Vector3 at)
        {
            if (e.k == 4) { if (PlayVfx(VBlast, at, 1.0f * OrthoBase / 6f, 58, 0, 0, null, Random.value < 0.5f) < 0) Add(glow, at, 0.5f, new Color(1f, 0.6f, 0.3f, 0.85f), 7, 0.12f); Burst(at, new Color(1f, 0.7f, 0.4f), 3, 3f); OrbitSfx.Play("tick", 0.35f, 0.08f); return; }   // 🚀 미사일이 닿았다
            if (e.k == 3)
            {
                if (!TryTeslaBurst(e, at)) ElectricAreaFx(at, (float)e.v / PxPerUnit);
                OrbitSfx.Play("blast", 0.45f, 0.08f); shake = Mathf.Max(shake, 0.06f);
                return;
            }
            LoadAnims();
               // 🧲 보라 구슬이 쏜살같이
            RingFx(at, e.k == 1 ? Red : Orange, 0.45f, (float)e.v * 2 / PxPerUnit);
        }

        void PlayBlastEvent(SwEvent e, Vector3 at)
        {
            if (e.k == SweepSim.MineBlastFx && HasMineSurface())
            {
                StartMineBurst(at, (float)e.v / PxPerUnit);
                OrbitSfx.Play("blast", 0.5f, 0.025f, 0.12f);
                shake = Mathf.Max(shake, 0.05f * MineMotion);
                return;
            }
            if (e.k == 6) { AftershockPixelFx(at,(float)e.v/PxPerUnit); return; }
            if (e.k == 5 && sim.R != null && sim.R.gravity.mode!=0 && gravitySurface) return;
            if (e.k == 5 && VBhCollapse != null) { OrbitSfx.Play("blast", 0.5f, 0.025f, 0.12f); shake = Mathf.Max(shake, 0.08f); return; }   // 🕳 블랙홀 터짐 — 그림은 Release 의 붕괴 그림 (vfx_blast 빼고)
            if (e.k == 3)
            {
                float radius = (float)e.v / PxPerUnit;
                if (!ResolveOrbitalShot(at, radius) && !OrbShotAt(at))
                    Fireball(at, Mathf.Min(radius, .45f) * 1.6f, 99f);
                OrbitSfx.Play("blast", .5f, .025f, .12f);
                return;
            }
            if (e.cluster != ClusterPart.None && UseClusterSurface(e.clusterAwake))
                BurstCluster(e, at);
            else if (!TryTeslaBurst(e, at))
            {
                if (!(e.k == 1 && VClusSplit != null)) RingFx(at, Orange, 0.4f, (float)e.v * 2 / PxPerUnit);   // 분열 그림이 있으면 별도 고리 없음
                if (e.k == 2) Fireball(at, (float)e.v / PxPerUnit * 1.6f, 99f);   // 💥 빨간 폭발 — 하나만 (09-27 여러 개로 채우니 너무 요란했다)
                else FireFill(at, (float)e.v / PxPerUnit);                             // 💥 09-27 폭발 그림 = 맞는 범위 (전엔 상한에 막혀 1/3) · 크면 여러 개
            }
            OrbitSfx.Play("blast", 0.5f, 0.025f, 0.12f);
            shake = Mathf.Max(shake, 0.05f);
        }
    }
}
