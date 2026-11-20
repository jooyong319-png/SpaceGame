using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 💥 사건 받기 · 효과 — 규칙이 낸 사건(SwEv)을 소리 · 빛 · 글자로 (09-28 SweepGame.cs 에서 나눔)
    //    11-21 나눔: 터짐 효과 = SweepGameFxBurst.cs · 무기 연출 = SweepGameFxWeapon.cs · 값 숫자 · 색 = SweepGamePops.cs · 관문 그림 = SweepGameArt.cs
    public partial class SweepGame
    {
        // ───────────────────────────────── 사건 → 연출 · 소리

        void Consume()
        {
            LateBegin();                                                         // 🎯 11-10 탄이 닿을 때 터지게 (SweepGameLate.cs)
            while (sim.Events.Count > 0) { var e = sim.Events.Dequeue(); if (!LateHold(e)) PlayEv(e); }
        }
        void PlayEv(SwEvent e)
        {
            if (sim.R != null && LzBoltEv(e)) return;   // 🔴 11-18 집속 광선 — 녹은 방울 · 천공광 곁가지 (번개 그림 아님)
            if (e.kind == SwEv.Bolt && sim.R != null && HoloOrigin(e.x, e.y)) { HoloExtra(e); return; }   // 🛰 11-15 홀로 포대 둘째 표적부터 — 파란 번개(테슬라와 같았다) 대신 포대 예광선
            {
                if ((e.kind == SwEv.Laser || e.kind == SwEv.Vac || e.kind == SwEv.Shell && e.k == 0 || e.kind == SwEv.Rail || e.kind == SwEv.Bolt) && sim.R != null && !sim.R.over
                    && (e.kind != SwEv.Bolt || e.v < 0.5)                                     // 번개는 첫 줄기만 — 튀는 줄기까지 포구에서 뻗으면 화면을 가르는 선이 됐다 (09-25)
                    && (curW > 0 || System.Math.Abs(e.x - sim.ShipX) < 2 && System.Math.Abs(e.y - sim.ShipY) < 2))   // 무기 포대가 쏘는 중이면 늘 그 포구에서
                {
                    var mw = PxToWorld(e.x, e.y); var nt = ShotFrom(); e.x = 480 + nt.x * PxPerUnit; e.y = 310 - nt.y * PxPerUnit;
                    if ((e.kind == SwEv.Laser && (e.k & 64) == 0) || e.kind == SwEv.Rail) { e.x2 += e.x - (480 + mw.x * PxPerUnit); e.y2 += e.y - (310 - mw.y * PxPerUnit); }   // 64 = 조준점에서 멈추는 빔
                }
                var at = PxToWorld(e.x, e.y);
                switch (e.kind)
                {
                    case SwEv.SkillReady: OrbitSfx.Play("tick", 0.5f, 1.4f, 0.05f); if (e.k == 1) Note(Loc.T("전탄 준비 · 우클릭"), Amber); break;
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
                    {
                        curW = 0; int sh = e.ship > 0 ? e.ship : sim.Ship;   // ◇ 예비 포신 발사면 그 형태 연출
                        if (sh == 1) { ScatterFx(at, (float)e.v, e.k == 1); break; }   // 🚀 산탄선 (09-26)
                        if (sh == 2) { HarpoonFx((int)e.v); break; }   // 🚀 작살선 — 욘두 화살 (경로는 sim.HarpoonPath)
                        if (sh == 3) { TeslaFx(); break; }                                   // 🚀 전격선
                        if (sh == 4) { if (e.k == 1) MissileLaunchFx(); break; }             // 🚀 미사일선
                        if (sh == 5) { if (e.k == 1) OrbitSfx.Play("tick", 0.3f, 0.06f); break; }   // ❄ 냉동선 — 그림은 냉동 빔(Laser) 것을 쓴다
                        if (sh == SweepSim.LaserShip) { LzFlash(); break; }              // 🔴 레이저선 — 전탄 · 한 발 더는 짧은 빔
                        if (sh == 6) break;                                                  // 🎆 분열탄선 — 그림은 분열탄(Shell) 것을 쓴다
                        bool spot = e.v <= SweepSim.PickR + 0.1;      // 아직 좁은 빔 — 한 점
                        PulseBolt(at, spot ? 0 : (float)e.v, e.k == 1);   // ⚡ 10-18 사장님 시안 B · B-1 — 펄스 볼트 (범위가 있으면 굵게 + 범위만큼 충격 고리)
                        if (e.k == 1)
                        {
                            Burst(at, new Color(0.6f, 1f, 0.92f), spot ? 3 : 5, 2.2f, PulseFly);   // 불똥은 청록으로 (소리 · 흔들림은 PulseBolt 가)
                        }
                        break;
                    }
                    case SwEv.GateDie: GateDieFx(at, (int)e.v, e.k == 1, (float)e.x2); break;   // 💥 11-10 관문 파괴 손맛
                    case SwEv.Leg: LegArrive((int)e.v); break;   // 🚀 11-13 다음 행성 도착 (SweepGameVoyage.cs)
                    case SwEv.Broke:
                    {
                        int k = e.k / 100; var att = (Att)(e.k % 100);
                        // 💥 드물게 부서질 때(초반)만 굵게 — 번쩍 · 파편 · 흔들림 (09-24 사장님 15번 「극 초반 타격감」). 후반 수백 개/초엔 가벼운 그대로
                        if (Time.time - brokeWinT > 0.25f) { brokeWinT = Time.time; brokeWinN = 0; }
                        if (++brokeWinN <= 4)
                        {
                            float bk = k == SweepSim.Big ? 2.2f : k == SweepSim.Vault ? 1.5f : 1f;   // 💥 11-05 타격감 — 큰 것일수록 번쩍 · 흰 충격 고리
                            Add(glow, at, 0.6f * bk * ViewBase / 6f, new Color(1f, 0.93f, 0.75f, 0.9f), 7, 0.09f).sr.sortingOrder = 120;   // 🗺 11-13 화면 고정 → 월드 (맵이 넓어지면 같이 작게)
                            Burst(at, Color.Lerp(JunkColor(k), Color.white, 0.3f), 6, 4f);
                            shake = Mathf.Max(shake, 0.07f);
                            BreakSnd("clank", 0.55f, 0.08f, 0.02f);
                        }
                        Burst(at, JunkColor(k), k == SweepSim.Big ? 30 : k == SweepSim.Vault ? 10 : k == SweepSim.Chip ? 1 : 3, k == SweepSim.Big ? 6f : 3f);
                        if (att != Att.None && att != Att.Cable) Burst(at, AttColor(att), 3, 3.5f);
                        if (k == SweepSim.Big || k == SweepSim.Vault) OrbitSfx.Play(k == SweepSim.Big ? "break" : "unit", 0.7f, 0.03f); else BreakSnd(k == SweepSim.Chip ? "pick" : "clank", k == SweepSim.Chip ? 0.3f : 0.7f, 0.03f, 0.06f);
                        if (k == SweepSim.Big) shake = Mathf.Max(shake, 0.2f);
                        break;
                    }
                    case SwEv.ChainPay:
                    {   // 💰 09-27 연쇄가 끝나면 모은 보너스 — 큰 글씨 + 금화가 계산대로 파파팍
                        if (e.v < 1) break;                                                  // 돈은 부술 때 이미 들어갔다 — 여기선 보여 주기만
                        if (e.k >= 5)
                        {
                            PopAt(e.x, e.y - 34, Loc.T("연쇄 ") + e.k + Loc.T(" 보너스 +") + KNum.Fmt(e.v), new Color(1f, 0.87f, 0.4f), 18 + Mathf.Min(10, e.k / 20f));
                            int coins = Mathf.Clamp(6 + e.k / 6, 6, 36);
                            for (int i = 0; i < coins && fx.Count < 880; i++) Add(disc, at + (Vector3)(Random.insideUnitCircle * 0.4f), 0.13f, Amber, 2, 1.4f + i * 0.02f).v = (Vector3)(Random.insideUnitCircle.normalized * Random.Range(2f, 5f));
                            OrbitSfx.Play("buy", 0.9f); OrbitSfx.Play("coin", 0.8f, 0.05f);
                            creditPulse = 1; shake = Mathf.Max(shake, 0.05f + Mathf.Min(0.1f, e.k / 1000f));
                        }
                        break;
                    }
                    case SwEv.Coin:
                    {
                        HoleCoin(e); ConvoyCoin(e);   // 🎬 11-18 G 블랙홀 회수 총액 · 호송 총액 (SweepGameFxFin.cs)
                        int src = e.k % 10; bool cut = e.k >= 10;
                        Color c = src == 3 ? Green : cut ? new Color(0.9f, 0.65f, 0.6f) : Amber2;
                        if (sim.R != tallyRun) { tallyRun = sim.R; runTally = 0; }
                        if (src != 3 && e.v > 0) runTally += e.v;                                   // 값은 계산대에 모은다 — 쓰레기 위 숫자는 아주 큰 것만
                        if (src == 1 && e.v >= 1 && Time.time - dronePopT > 0.16f) { dronePopT = Time.time; CoinPop(e.x, e.y - 8, "+", e.v, new Color(0.56f, 0.91f, 1f)); }   // 🤖 드론이 번 돈 — 하늘색 (1초에 6개까지)
                        else if (e.v >= 1 && (src == 3 || e.v > sim.ValMult * 400 || brokeWinN <= 2)) CoinPop(e.x, e.y - 8, src == 3 ? Loc.T("할부 -") : "+", e.v, c);   // 🏷 딱지 = 청구서를 깎는다 (09-27 「빚 -」라 떠서 돈이 빠지는 줄 알았다)
                        if (Random.value < 0.25f) Add(disc, at, 0.11f, src == 3 ? Green : Amber, 2, 1.6f).v = (Vector3)(Random.insideUnitCircle * 3f);
                        break;
                    }
                    case SwEv.Pop: if (e.k == 4 && ConvoyPop(e)) break; if (e.k == 6) { OrbitSfx.Play("unit", 0.8f); break; } if (e.k >= 3) Note(KNum.MoneyIn(e.text), e.k == 3 ? Orange : e.k == 4 ? new Color(1f, 0.5f, 0.85f) : Violet); else PopAt(e.x, e.y, e.text, e.k == 1 ? Green : Amber2, 15); if (e.k == 3) OrbitSfx.Play("unit", 0.8f); if (e.k >= 4) OrbitSfx.Play("buy", 0.6f); break;
                    case SwEv.Meteor:
                    {
                        hud.MarkAt(e.x, e.y, 80, new Color(1f, 0.36f, 0.31f), Loc.T("운석!"));   // 📍 10-10
                        var to = at; var from = to + new Vector3(-6f, 7f, 0);
                        if (Prop(ref meteorSpr, "meteor") != null) meteors.Add(new Meteor { sr = MakeAnim(meteorSpr, from, 0.55f, Color.white, 62), a = from, b = to });
                        else { var tail = Add(pixel, from, 0.05f, new Color(1f, 0.6f, 0.2f, 0.9f), 8, 0.4f); tail.a = from; tail.b = to; tail.size = 0.25f; }
                        OrbitSfx.Play("launch", 0.7f);                                              // ☄ 빛 · 흔들림은 떨어질 때 (UpdateMissiles)
                        Note(Loc.T("운석!"), Orange);
                        break;
                    }
                    case SwEv.Tourist:
                    {   OrbitSfx.Play("whoosh", 0.7f, 0.5f, 0.02f);   // 🔊 10-16 소리 없던 것
                        var ts = Prop(ref touristSpr, "tourist");
                        var p = Add(ts != null ? ts : droneArt, PxToWorld(-40, 120), ts != null ? 1.3f : 0.9f, ts != null ? Color.white : new Color(0.6f, 0.85f, 1f), 6, 4f);
                        p.sr.transform.rotation = Quaternion.Euler(0, 0, ts != null ? 0 : -90); p.sr.sortingOrder = 85; p.v = new Vector3(1040f / PxPerUnit / 4f, -0.1f, 0);   // 🛳 관광 셔틀 (픽셀랩) · 10-31 이동이 주석 뒤로 밀려 화면 밖에 서 있었다 (09-26 ~)
                        break;
                    }
                    case SwEv.Laser:
                    {
                        var s0 = PxToWorld(e.x, e.y); var s1 = PxToWorld(e.x2, e.y2); bool awk = (e.k & 2) != 0, cr = (e.k & 1) != 0;
                        float w = (float)e.v * 2 / PxPerUnit;
                        bool fence = (e.k & 16) != 0, ice = (e.k & 32) != 0, sling = (e.k & 4) != 0;
                        Color hc = ice ? new Color(0.55f, 0.85f, 1f, 0.4f) : fence ? new Color(1f, 0.4f, 0.45f, 0.5f) : sling ? new Color(1f, 0.6f, 0.2f, 0.45f) : awk ? new Color(1f, 0.45f, 0.9f, 0.35f) : new Color(1f, 0.3f, 0.25f, 0.35f);
                        Color cc = ice ? new Color(0.9f, 0.98f, 1f, 1f) : fence ? new Color(1f, 0.75f, 0.75f, 1f) : cr ? new Color(1f, 1f, 0.8f, 1f) : new Color(1f, 0.85f, 0.8f, 0.95f);
                        bool spot = (e.k & 64) != 0; float spotR = spot ? (float)e.v / PxPerUnit : 0;       // 64 = 조준점 원 (레이저 · 냉동)
                        if (spot) { w = ice ? 0.08f : 0.07f; hc.a *= 0.6f; }                                      // 굵으면 도트 격자에서 계단 띠가 됐다 (09-25 점검)
                        if (!(spot && ice))
                        {
                            var halo = Add(pixel, s0, 0.05f, hc, 8, 0.13f); halo.a = s0; halo.b = s1; halo.size = w;
                            var core = Add(pixel, s0, 0.05f, cc, 8, 0.1f); core.a = s0; core.b = s1; core.size = Mathf.Max(0.04f, w * 0.22f);
                        }
                        if (!ice && !fence && Time.time - lastLaserCharge > 0.3f)
                        {   // 🔴 레이저 — 포구에 충전 빛이 모였다가 · 끝에서 불똥 (0.3초에 한 번 — 쬐는 동안 매번이면 시끄럽다)
                            lastLaserCharge = Time.time;
                            for (int q = 0; q < 6; q++) { var cp = s0 + (Vector3)(Random.insideUnitCircle.normalized * 0.35f); Add(pixel, cp, 0.06f, new Color(1f, 0.7f, 0.45f), 0, 0.08f).v = (s0 - cp) / 0.08f; }
                            var wide = Add(pixel, s0, 0.05f, new Color(hc.r, hc.g, hc.b, hc.a * 0.6f), 8, 0.22f); wide.a = s0; wide.b = s1; wide.size = w * 1.8f;   // 굵어졌다가 가늘어진다
                            for (int q = 0; q < 3; q++) Add(pixel, s1, 0.06f, new Color(1f, 0.82f, 0.55f), 0, 0.25f).v = (Vector3)(Random.insideUnitCircle.normalized * Random.Range(1.5f, 3f));
                        }
                        if (spot && ice && sim.Ship == 5) { CrystalFx(s0, s1, spotR); if (cr) Star(s1, hc, 0.5f, 7, 0.16f); break; }   // ❄ 10-19 냉동선 — 시안 D 결정 성장 (사장님 「D 좋네」)
                        if (spot && ice && Time.time - lastIceShot > 0.15f)
                        {   // ❄ 냉동 — 얼음 탄 세 발이 0.03초 간격으로 꽂힌다 (0.08초 안에 닿음 · 규칙은 즉시)
                            lastIceShot = Time.time;
                            for (int q = 0; q < 3; q++) Shot(s0, s1 + new Vector3((q - 1) * spotR * 0.35f, (q - 1) * spotR * 0.2f), new Color(0.9f, 0.97f, 1f), 0.09f, q * 0.03f, 0.08f);
                        }
                        if (spot && !ice)
                        {
                            if (!fence && Random.value < 0.5f) for (int q = 0; q < 6; q++) Add(pixel, s1 + (Vector3)(Random.insideUnitCircle.normalized * spotR), 0.06f, new Color(1f, 0.6f, 0.35f, 0.75f), 0, 0.2f);   // 🔴 09-27 태우는 원 경계 — 불똥 알갱이   // 🔴 태우는 점 — 픽셀랩 끓는 점이 조준점에서 반복 (없으면 빛 번짐)
                            LoadAnims();
                            if (animBurn != null)
                            {
                                if (burnView == null) burnView = Make(animBurn[0], s1, 1f, Color.white, 59);
                                burnView.transform.position = s1; burnView.transform.localScale = Vector3.one * spotR * 1.1f / FullW(animBurn[0]); burnView.color = new Color(1, 1, 1, 0.8f); burnT = 0.18f;   // 🔴 태우는 점이 레이저 범위의 2배로 커서 조준점에 큰 주황 공 — 절반 · 조금 투명 (09-26 「너무 큰 게」) · 10-31 burnT 가 주석 뒤로 밀려 한 번도 안 켜졌다
                            }
                            else { Add(glow, s1, spotR * 2.6f, new Color(1f, 0.35f, 0.25f, 0.55f), 7, 0.12f); Add(glow, s1, spotR * 1.1f, new Color(1f, 0.95f, 0.85f, 0.9f), 7, 0.09f); }
                            if (Random.value < 0.5f) Add(pixel, s1, 0.07f, new Color(1f, 0.7f, 0.4f), 0, 0.3f).v = (Vector3)(Random.insideUnitCircle.normalized * Random.Range(1.5f, 3.5f));
                        }
                        if (spot && ice)
                        {   // ❄ 서리 원 — 픽셀랩 얼음 폭발 (0.25초마다 한 번 · 없으면 원 + 서리)
                            LoadAnims();
                            { if (Time.time - lastFrost > 0.25f) { lastFrost = Time.time; FrostFlakes(s1, spotR); } }   // ❄ 코드로 그린 얼음 — 고리 + 조각 넷 (09-26 · 픽셀랩 눈꽃은 과했다)
                            for (int q = 0; q < 3; q++) { var fp = s1 + (Vector3)(Random.insideUnitCircle * spotR); Add(pixel, fp, 0.08f, new Color(0.9f, 0.98f, 1f), 0, 0.5f).v = (Vector3)(Random.insideUnitCircle * 0.6f); }
                            for (int q = 0; q < 10; q++) { var ep = s1 + (Vector3)(Random.insideUnitCircle.normalized * spotR); Add(pixel, ep, 0.06f, new Color(0.8f, 0.93f, 1f, 0.8f), 0, 0.3f); }   // ❄ 09-27 사장님 「범위가 표시에 비해 너무 크다」 — 눈꽃 가지 끝(그림 폭의 37.5%)이 실제 범위에 닿게 키우고, 경계에 서리 알갱이
                        }
                        if (cr && !fence) Star(s1, hc, 0.5f, 7, 0.16f);                             // 치명타 — 끝점에서 빛살
                        if (!fence && Random.value < 0.25f) OrbitSfx.PlayPitch("tick", 0.12f, ice ? 2.8f : 2.2f + Random.value * 0.3f);
                        break;
                    }
                    case SwEv.Proc:
                    {   // 🔫 확률 효과 발동 — 무기 이름이 조준점 위에 잠깐 · 포대가 그 색으로 번쩍
                        MagProcSeen(e); int pw = (int)e.v; var pc = WeaponCol(pw);
                        curW = pw; if (pw > 0 && pw < 9) { wTgt[pw] = PxToWorld(e.x, e.y + (e.k == 0 ? 26 : 20)); wRec[pw] = 1; }
                        if (e.k == 0) { Add(glow, ShotFrom(), 0.3f * OrthoBase / 6f, pc, 7, 0.18f).sr.sortingOrder = 150; }
                        break;
                    }
                    case SwEv.Orb: OrbFx(e, at); break;                              // 🔫 11-05 새 보조 무기
                    case SwEv.Whip: WhipFx(e, at); break;
                    case SwEv.Holo: HoloFx(e, at); break;
                    case SwEv.Worm: WormFx(e, at); break;                            // 🌌 11-18 특수 무기 셋 (SweepGameFxStrange.cs)
                    case SwEv.Stop: StopFx(e, at); break;
                    case SwEv.Nova: NovaFx(e, at); break;
                    case SwEv.TraitFx:
                        if (e.k == 2) { Burst(at, new Color(1f, 0.85f, 0.35f), 22, 6f); OrbitSfx.Play("coin", 0.8f); shake = Mathf.Max(shake, 0.12f); }   // 🌕 월면 금고 — 금화
                        else if (e.k == 6) { var ff = OrbitFxArt.Frost; var fr = Make(ff[0], at, (float)e.v * 2 / PxPerUnit, Color.white, 58); frameFx.Add(new FrameFx { sr = fr, f = ff, fps = 18 }); OrbitSfx.PlayPitch("tick", 0.4f, 2.6f); }   // 🧊 고리 얼음 — 둘레가 언다
                        else if (e.k == 8) OrbitSfx.PlayPitch("launch", 0.35f, 0.6f);        // 🌬 돌풍
                        break;
                    case SwEv.Volley:
                    {   // 🚀 전탄 발사 — 멈칫 · 번쩍 · 흔들림 · 큰 글자
                        flash = Mathf.Max(flash, 0.35f); shake = Mathf.Max(shake, 0.35f);   // 멈춤 0.22 → 0.08 (09-26 「전탄 발사 랙」)   // 11-01 GPT 「화면 전체 빛이 조준점을 지운다」 0.55 → 0.35 · 빛은 포구로
                        { var mz = ShotFrom(); Add(glow, mz, 1.8f, new Color(1f, 0.85f, 0.55f, 0.95f), 7, 0.22f); Star(mz, new Color(1f, 0.93f, 0.7f), 0.9f, 10, 0.16f); }
                        if (hud != null) hud.Big(Loc.T("전탄 발사!"), 1f, 34, new Color(1f, 0.87f, 0.58f));
                        OrbitSfx.Play("launch", 1f); OrbitSfx.Play("blast", 0.8f, 0.1f);
                        break;
                    }
                    case SwEv.Vac:
                    {   OrbitSfx.Play("whoosh", 0.45f, 0.25f);   // 🔊 10-16 소리 없던 것   // 🌀 소용돌이 — 조준점 원 테두리 · 안으로 휘어 드는 알갱이 · 포구로 흘러가는 줄기 (09-24)
                        float R = (float)e.v / PxPerUnit; var mz = ShotFrom();
                        LoadAnims();
                        if (false && animVortex != null)                                          // 픽셀랩 소용돌이는 크게 늘면 네모 덩어리 — 점선 흡입으로 (09-26)
                        {
                            if (vacView == null) vacView = Make(animVortex[0], at, 1f, Color.white, 57);
                            vacView.transform.position = at; vacView.transform.localScale = Vector3.one * R * 1.6f / animVortex[0].bounds.size.x; vacView.color = new Color(1, 1, 1, 0.7f); vacT = 0.3f;   // 2.3 → 1.6 · 반투명 (09-26 정돈 3: 보라 덩어리가 숫자를 덮었다)
                        }
                        Add(glow, at, R * 1.2f, new Color(0.3f, 0.85f, 0.8f, 0.3f), 7, 0.12f);
                        if (Time.time - lastVacLine > 0.08f)
                        {   // 🌀 청소기 — 포구 ↔ 조준점 점선 흡입 줄기(짧게 · 흘러가는 점) · 조준점 점선 고리 · 조각이 포구로 빨려 온다
                            lastVacLine = Time.time;
                            var dv = mz - at; float L = dv.magnitude; int nd = Mathf.Min(40, Mathf.FloorToInt(L / 0.25f));
                            float ph = Mathf.Repeat(Time.time * 4f, 1f);
                            for (int q = 0; q < nd; q++) { float u = (q + ph) / Mathf.Max(1, nd); Add(pixel, at + dv * u, 0.12f, new Color(0.6f, 1f, 0.95f, 0.95f), 0, 0.09f); }
                            for (int q = 0; q < 10; q++) { float aa = q * 0.628f + Time.time * 5f; Add(pixel, at + new Vector3(Mathf.Cos(aa), Mathf.Sin(aa)) * R, 0.12f, new Color(0.6f, 1f, 0.95f, 0.95f), 0, 0.09f); }
                            for (int q = 0; q < 2; q++) { var pp = at + (Vector3)(Random.insideUnitCircle * R * 0.7f); Add(pixel, pp, 0.08f, new Color(0.85f, 0.6f, 0.29f, 0.95f), 0, 0.3f).v = (mz - pp) / 0.3f; }
                        }
                        for (int q = 0; q < 6; q++)   // 11-16 끌림 알갱이 3 → 6 · 0.08 → 0.12 (미리보기에서 빨려 드는 느낌이 약했다)
                        {
                            float aa = Random.value * 6.283f; var pp = at + new Vector3(Mathf.Cos(aa), Mathf.Sin(aa)) * R;
                            var inward = (at - pp) * 3.2f + new Vector3(-Mathf.Sin(aa), Mathf.Cos(aa)) * R * 1.1f;   // 안으로 + 조금 옆으로 — 옆 힘이 크면 화면을 가로지르는 호가 됐다 (09-24)
                            Add(pixel, pp, 0.16f, new Color(0.85f, 1f, 1f, 1f), 0, 0.28f).v = inward;
                        }
                        // 포구로 흘러가는 줄기는 뺐다 — 포대가 옆으로 가면서 화면을 가로지르는 계단 호가 됐다 (09-25 점검)
                        break;
                    }
                    case SwEv.Shell:
                    {   // 🚀 분열탄 = 진짜 미사일 (09-26 사장님 「미사일처럼」 · 시안 https://claude.ai/artifact/PiacR6DKdyPgWiYXsSZsAo)
                        var s0 = PxToWorld(e.x, e.y); var s1 = PxToWorld(e.x2, e.y2);
                        if (e.k == 2)
                        {   // 💣 11-15 3차 기뢰 파편 — 기뢰 자리에서 곧바로 튀는 짧은 불똥 (피해는 터진 순간)
                            var fb = Make(pixel, s0, 0.07f, new Color(1f, 0.62f, 0.38f), 62); fb.enabled = false;
                            missiles.Add(new Missile { sr = fb, p0 = s0, p1 = (s0 + s1) / 2 + new Vector3(0, 0.12f, 0), p2 = s1, delay = 0f, dur = 0.12f, small = true, noSmoke = true });
                            break;
                        }
                        if (e.k == 1)
                        {   // 자탄 — 터진 자리에서 파편 자리로 짧은 포물선
                            var bl = Make(pixel, s0, 0.09f, new Color(1f, 0.82f, 0.54f), 62); bl.enabled = false;
                            missiles.Add(new Missile { sr = bl, p0 = s0, p1 = (s0 + s1) / 2 + new Vector3(0, 0.3f, 0), p2 = s1, delay = 0.35f, dur = Mathf.Max(0.08f, (float)e.v - 0.35f), small = true });
                            break;
                        }
                        float bend = (Random.value < 0.5f ? -1 : 1) * Random.Range(0.8f, 1.8f);
                        var c1 = (s0 + s1) / 2 + new Vector3(bend, 0, 0); c1.y = Mathf.Max(s0.y, s1.y) + 1.2f;   // 위로 튀어 나갔다가 휘어 떨어진다
                        var mf = OrbitFxArt.Missile;
                        missiles.Add(new Missile { sr = Make(mf[0], s0, 0.66f, Color.white, 62), p0 = s0, p1 = c1, p2 = s1, dur = 0.35f });
                        OrbitSfx.PlayAt("launch", 0.3f, 2.2f, 0.05f);   // 11-01 전탄은 한 프레임에 여러 발 — 같은 소리가 같은 위상으로 겹쳐 20발이면 찢어짐 선을 넘었다
                        break;
                    }
                    case SwEv.Rail:
                    {
                        var s0 = PxToWorld(e.x, e.y); var s1 = PxToWorld(e.x2, e.y2);
                        var h = Add(pixel, s0, 0.05f, new Color(0.7f, 0.85f, 1f, 0.55f), 8, 0.35f); h.a = s0; h.b = s1; h.size = 0.32f;   // 레일건 빔 굵기 절반 (09-26)
                        var c = Add(pixel, s0, 0.05f, Color.white, 8, 0.28f); c.a = s0; c.b = s1; c.size = 0.16f;
                        Add(glow, s0, 0.6f, new Color(0.8f, 0.9f, 1f, 0.8f), 7, 0.3f);
                        Zap(s0, s1, new Color(0.6f, 0.8f, 1f), 0.22f, 0.35f, 12); Zap(s0, s1, new Color(0.6f, 0.8f, 1f), 0.18f, 0.25f, 12);
                        for (int q = 0; q < 8; q++) { var cp = s0 + (Vector3)(Random.insideUnitCircle.normalized * 0.5f); Add(pixel, cp, 0.06f, new Color(0.75f, 0.88f, 1f), 0, 0.08f).v = (s0 - cp) / 0.08f; }   // ⚡ 전기가 포구로 모인다
                        { var dl = s1 - s0; var nl = new Vector3(-dl.y, dl.x).normalized; for (int q = 0; q < 16; q++) Add(pixel, s0 + dl * (q / 16f) + nl * Random.Range(-0.08f, 0.08f), 0.05f, new Color(0.75f, 0.88f, 1f, 0.7f), 0, 0.5f); }   // 줄 따라 잔상
                        shake = Mathf.Max(shake, 0.2f); flash = Mathf.Max(flash, 0.12f);
                        OrbitSfx.PlayPitch("launch", 0.55f, 1.6f);
                        if (e.v >= 5) PopAt(e.x2 * 0.3 + e.x * 0.7, e.y2 * 0.3 + e.y * 0.7 - 20, (int)e.v + Loc.T("개 관통!"), Cyan, 18);
                        break;
                    }
                    case SwEv.Bolt:
                    {   OrbitSfx.Play("zap", 0.45f, 0.06f, 0.12f);   // 🔊 10-16 소리 없던 것
                        var c = e.k == 1 ? new Color(1f, 1f, 0.75f) : new Color(0.7f, 0.85f, 1f);
                        var lb = new LateBolt { p0 = PxToWorld(e.x, e.y), p1 = PxToWorld(e.x2, e.y2), c = c, hop = (int)e.v, delay = (float)e.v * 0.03f };   // ⚡ 한 칸씩 차례로 튄다
                        if (lb.delay <= 0) DrawBolt(lb); else lateBolts.Add(lb);
                        break;
                    }
                    case SwEv.Beam:
                    {   // 🤖 드론 수집 빔 — 굵고 밝게 · 맞은 자리 빛 · 하늘색 조각이 드론으로 빨려 든다 (10-07 · 전엔 0.05 굵기라 안 보였다)
                        var to = PxToWorld(e.x2, e.y2);
                        var p = Add(pixel, at, 0.11f, new Color(0.63f, 0.94f, 1f, 0.95f), 3, 0.22f); p.a = at; p.b = to;
                        Add(glow, to, 0.35f, new Color(0.63f, 0.94f, 1f, 0.6f), 7, 0.18f);
                        if (!(hud != null && hud.reduceMotion) && fx.Count < 1500)
                            for (int bi = 0; bi < 5; bi++) { var b = Add(pixel, to + (Vector3)(Random.insideUnitCircle * 0.12f), 0.06f, new Color(0.63f, 0.94f, 1f, 0.9f), 0, 0.3f); b.v = (at - to) / 0.3f + (Vector3)(Random.insideUnitCircle * 0.6f); }
                        break;
                    }
                    case SwEv.Ring:
                        if (e.k == 5) { VolleyRingFx(at, (float)e.v / PxPerUnit); break; }   // 🖱 11-13 전탄 착탄 원 — 고른 자리
                        if (e.k == 4) { Add(glow, at, 0.5f, new Color(1f, 0.6f, 0.3f, 0.85f), 7, 0.12f); Burst(at, new Color(1f, 0.7f, 0.4f), 5, 3f); OrbitSfx.Play("tick", 0.35f, 0.08f); break; }   // 🚀 미사일이 닿았다
                        if (e.k == 3)
                        {   // ⚡ 전격선 구체가 터진다 — 파란 고리 · 불똥 · 번개 가시
                            var cy = new Color(0.55f, 0.88f, 1f); float rw = (float)e.v / PxPerUnit;
                            Add(glow, at, rw * 1.6f, new Color(0.6f, 0.9f, 1f, 0.7f), 7, 0.16f); Burst(at, cy, 10, 4f);
                            for (int zi = 0; zi < 5; zi++) Zap(at, at + (Vector3)(Random.insideUnitCircle.normalized * rw), cy, 0.12f, 0.15f, 5);
                            OrbitSfx.Play("blast", 0.45f, 0.08f); shake = Mathf.Max(shake, 0.06f);
                            break;
                        }
                        LoadAnims();
                        if (e.k == 2 && RingIsMag(e)) { if (sim.WeaponOwned(7)) Shot(MuzzleOf(7), at, new Color(0.78f, 0.66f, 1f), 0.16f, 0, 0.08f); MagFx(at, (float)e.v / PxPerUnit); }   // 🧲 자석만 조여드는 그림 (11-18 G — 각성 · 드론 신호도 k 2 라 자석처럼 보였다)
                        else if (e.k == 2) SoftRing(at, (float)e.v / PxPerUnit);   // 그 밖의 k 2 — 퍼지는 옅은 고리   // 🧲 코드로 그린 자석 — 조여드는 고리 둘 (09-26)   // 🧲 픽셀랩 자석 — 조여든다
                        break;
                    case SwEv.Blast:
                        if (e.k == 2) Fireball(at, (float)e.v / PxPerUnit * 1.6f, 99f);   // 💥 빨간 폭발 — 하나만 (09-27 여러 개로 채우니 너무 요란했다)
                        else if (e.k == 1) FireFill(at, (float)e.v / PxPerUnit);   // 🎆 분열탄선 포탄 · 파편 — 맞는 범위만큼 (09-27 「범위가 표시보다 크다」)
                        else FireFill(at, (float)e.v / PxPerUnit);                             // 💥 09-27 폭발 그림 = 맞는 범위 (전엔 상한에 막혀 1/3) · 크면 여러 개
                        OrbitSfx.Play("blast", 0.5f, 0.025f, 0.12f);
                        shake = Mathf.Max(shake, 0.05f);
                        break;
                    case SwEv.Tier:
                        OnTier(e.k);
                        break;
                    case SwEv.Crit: PopAt(e.x, e.y, Loc.T("치명타!"), Orange, 16); OrbitSfx.Play("blast", 0.8f, 0.1f); shake = Mathf.Max(shake, 0.1f); break;
                    case SwEv.Collapse: Note(Loc.T("붕괴! ") + (int)e.v + Loc.T("개 흩어짐"), Red); Burst(at, Red, 40, 7f); shake = 0.25f; OrbitSfx.Play("collide", 1f); break;
                    case SwEv.Release:
                        HoleReleased(e);
                        Burst(at, Violet, 12 + (int)Mathf.Min(24, (float)e.v), 6f);
                        shake = Mathf.Max(shake, Mathf.Min(0.3f, 0.08f + (float)e.v * 0.01f));
                        if (e.text != null) Note(e.text, Violet);
                        OrbitSfx.Play("break", 1f, 0.05f);
                        break;
                    case SwEv.Shatter: OrbitSfx.Play("pick", 0.7f); break;
                    case SwEv.Warn: hud.Banner(e.text, e.k, 2.2f); OrbitSfx.Play("warn", 0.8f); break;
                    case SwEv.EvWarn: hud.EventWarn(e.k, e.x, e.y, e.v, e.text); break;          // 📍 10-10 사건 예고 — 띠 · 점선 표적 · 소리
                    case SwEv.EventGo: hud.EventGo(e.k, e.x, e.y, e.v, e.text); hud.SawEvent(e.k); break;   // 발생 — 실선 표적 · 이름표 (전엔 대사가 늘 ev0 이었다)
                    case SwEv.EvAt: hud.EventAt(e.x, e.y, e.v, e.text); break;
                    case SwEv.Mark: hud.MarkAt(e.x, e.y, e.v, e.k == 1 ? new Color(1f, 0.81f, 0.43f) : new Color(1f, 0.36f, 0.31f), e.text); OrbitSfx.Play("grab", 0.9f); break;
                    case SwEv.Collector: hud.Banner(e.text, -2, 3f); CollectorShip(); OrbitSfx.Play("warn", 1f); break;
                    case SwEv.RunEnd: Save(); hud.OnRunEnd(); PlayLog(); break;
                    case SwEv.Overdue: OrbitSfx.Play("warn", 1f); hud.RadioOverdue(sim.S.bill); break;
                    case SwEv.Act: hud.ShowAct((int)e.v, e.text); flash = Mathf.Max(flash, 0.8f); shake = Mathf.Max(shake, 0.25f); OrbitSfx.Play("ending", 1f); OrbitSfx.Play("launch", 0.8f); Save(); break;
                    case SwEv.BillPaid: hud.OnBillPaid(e.text, (int)e.v); hud.RadioPaid((int)e.v); OrbitSfx.Play("unit", 1f); OrbitSfx.Play("buy", 1f, 0.01f); Save(); break;
                    case SwEv.Bankrupt: OrbitSfx.Play("lock", 1f); hud.RadioBankrupt(); Save(); break;
                    case SwEv.News: hud.OnNews(e.text, e.k == 1); break;
                    case SwEv.Won: OrbitSfx.Play("ending", 1f); Save(); hud.OnWon(); break;
                }
            }
        }

        // 🎵 11-01 사장님 시안 1 — 연쇄가 쌓일수록 부서지는 소리가 음계로 오른다 (다섯 개마다 한 단 · 그림 · 규칙은 그대로)
        static readonly int[] ChainScale = { 0, 2, 4, 7, 9, 12, 14, 16 };
        void BreakSnd(string name, float vol, float gap, float jitter)
        {
            int chain = sim.R != null ? sim.R.chain : 0;
            if (chain < 5) { OrbitSfx.Play(name, vol, gap, jitter); return; }
            OrbitSfx.PlayAt(name, vol, Mathf.Pow(2f, ChainScale[Mathf.Min(ChainScale.Length - 1, chain / 5)] / 12f), Mathf.Max(gap, 0.05f));
        }
        void OnTier(int tier)
        {
            // 🔴 도파민 사다리 — 연쇄 10 · 30 · 80 · 200
            bool calm = hud != null && hud.reduceMotion;
            switch (tier)
            {
                case 1: shake = Mathf.Max(shake, 0.06f); break;
                case 2: hud?.SawChain(); edgeGlow = Mathf.Max(edgeGlow, 0.7f); trackWave = 1; if (!calm) punch = 0.7f; OrbitSfx.PlayAccent("collide", 0.9f, 0.62f); break;   // 11-01 손맛 시안 2 — 궤도선이 안에서 밖으로 · 낮은 소리
                case 3: edgeGlow = 1f; bandLit = 1f; trackWave = 1; if (!calm) punch = 0.85f; kessT = 1.4f; kessText = Loc.T("케슬러!"); OrbitSfx.PlayAccent("cine", 1f); break;
                case 4: if (!calm) { flash = 1f; punch = 1f; } bandLit = 1f; trackWave = 1; rimLit = 1f; kessT = 2.4f; kessText = Loc.T("케슬러 연쇄"); OrbitSfx.PlayAccent("ending", 0.9f); break;
            }
        }

        void CollectorShip()
        {
            // 추심선 — 청소선과 같은 배 그림을 빨갛게, 크게. 꼬리에 빨간 불꽃
            var p = Add(droneArt, PxToWorld(-40, 150), 1.1f, new Color(1f, 0.42f, 0.36f), 6, 3.2f);
            p.sr.transform.rotation = Quaternion.Euler(0, 0, -90);
            p.sr.sortingOrder = 85;
            p.v = new Vector3(1040f / PxPerUnit / 3.2f, -0.2f, 0);
            var glowTail = Add(glow, PxToWorld(-70, 152), 0.9f, new Color(1f, 0.35f, 0.3f, 0.5f), 6, 3.2f);
            glowTail.v = p.v;
        }
    }
}
