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

        void Consume()
        {
            LateBegin();                                                         // 🎯 11-10 탄이 닿을 때 터지게 (SweepGameLate.cs)
            while (sim.Events.Count > 0) { var e = sim.Events.Dequeue(); if (!LateHold(e)) PlayEv(e); }
        }
        void PlayEv(SwEvent e)
        {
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
                    case SwEv.WeakHit: weakKick = 1; PopAt(e.x, e.y - 16, "×" + e.v.ToString("0.#"), Color.white, 13); OrbitSfx.Play("clank", 0.7f); break;   // 임시값
                    case SwEv.WeakMove: break;
                    case SwEv.P5Burst: for (int i = 0; i < 8; i++) { var piece = Add(square, at, 0.04f, Amber2, 120, 0.35f); piece.v = new Vector3(Random.Range(-2f, 2f), Random.Range(-2f, 2f), 0); } break;   // 임시값
                    case SwEv.P53Donation: if (hud != null) hud.Donation(e.v); break;
                    case SwEv.P53Sector: for (int i = 0; i < 4; i++) { var edge = Add(square, at, 0.02f, Amber, 7, 0.4f); edge.sr.sortingOrder = 120; float size = (float)e.v / PxPerUnit; edge.sr.transform.position = at + new Vector3(i < 2 ? 0 : (i == 2 ? -1 : 1) * size / 2, i < 2 ? (i == 0 ? -1 : 1) * size / 2 : 0); edge.sr.transform.localScale = i < 2 ? new Vector3(size, 0.02f, 1) : new Vector3(0.02f, size, 1); } break;   // 임시값
                    case SwEv.P5Edge: { if (e.k == 53) at = P53GatePoint(e.x, e.y); var end = e.k == 53 || e.k == 54 ? P53GatePoint(e.x2, e.y2) : PxToWorld(e.x2, e.y2); var direction = end - at; var edge = Add(square, (at + end) / 2, 0.04f, Amber, 7, 0.18f); edge.sr.sortingOrder = 120; edge.sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg); edge.sr.transform.localScale = new Vector3(direction.magnitude / square.bounds.size.x, (2f + (float)e.v) / PxPerUnit / square.bounds.size.y, 1); break; }   // 임시값
                    case SwEv.P5Mark: if (e.k == 53) at = P53GatePoint(e.x, e.y); for (int i = 0; i < 4; i++) { var bit = Add(square, at + new Vector3((i % 2 == 0 ? -1 : 1) * 0.12f, (i < 2 ? -1 : 1) * 0.12f), 0.06f, Color.white, 7, 0.3f); bit.sr.sortingOrder = 120; bit.sr.transform.localScale = new Vector3(0.12f, 0.025f, 1); } break;   // 임시값
                    case SwEv.P5Combo: PopAt(e.x + 18, e.y, e.v.ToString("0"), Amber2, 12); break;   // 임시값
                    case SwEv.P5Highlight: slowMo = Mathf.Max(slowMo, 0.5f); PopAt(e.x, e.y - 26, Loc.T("시청자 +10%"), Amber, 13); for (int i = 0; i < 4; i++) { var edge = Add(square, PxToWorld(i < 2 ? 480 : i == 2 ? 100 : 860, i < 2 ? i == 0 ? 80 : 540 : 310), 0.04f, Amber, 120, 0.5f); edge.sr.transform.localScale = i < 2 ? new Vector3(7.6f, 0.02f, 1) : new Vector3(0.02f, 4.6f, 1); } break;   // 임시값
                    case SwEv.P5Cash: for (int i = 0; i < 8; i++) { var from = at + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f)); var piece = Add(square, from, 0.06f, Amber, 120, 0.55f); piece.v = (PxToWorld(e.x2, e.y2) - from) * 2f; } break;   // 임시값
                    case SwEv.Nova:
                        NovaEvent(e, at);
                        break;
                    case SwEv.SkillReady: OrbitSfx.Play("tick", 0.5f, 1.4f, 0.05f); if (e.k == 1) VolleyReadyFx(); if (e.k == 1) Note(Loc.T("전탄 발사 준비 — Space"), Amber); break;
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
                        curW = 0;
                        if (e.text == "aux") break;
                        if (sim.Ship == SweepSim.HarpoonShip) { HarpoonFx((int)e.v); break; }   // 🚀 작살선 — 욘두 화살 (경로는 sim.HarpoonLog · 11-27)
                        if (sim.Ship == SweepSim.MissileShip) { if (e.k == 1) MissileLaunchFx(); break; }             // 🚀 미사일선
                        bool spot = e.v <= SweepSim.PickR + 0.1;      // 아직 좁은 빔 — 한 점
                        Beam(at, e.k == 1);
                        if (e.k == 1 && VBeamHit == null) RingFx(at, Amber2, spot ? 0.26f : 0.22f, (float)e.v * 2 / PxPerUnit);   // 🎆 11-27 맞는 자리 그림이 있으면 둥근 고리 없이
                        if (e.k == 1)
                        {
                            OrbitSfx.Play(spot ? "clank" : "tick", spot ? 0.5f : 0.45f, 0.05f);
                            shake = Mathf.Max(shake, spot ? 0.045f : 0.035f);
                            Burst(at, Amber2, spot ? 3 : 5, 2.2f);
                        }
                        break;
                    }
                    case SwEv.Broke:
                    {
                        int k = e.k / 100; var att = (Att)(e.k % 100);
                        // 💥 드물게 부서질 때(초반)만 굵게 — 번쩍 · 파편 · 경직 · 흔들림 (09-24 사장님 15번 「극 초반 타격감」). 후반 수백 개/초엔 가벼운 그대로
                        int vb = VfxBroke(at, (int)e.v - 1, k, att); bool vOn = vb >= 0;      // 🎆 11-25 픽셀랩 부서짐 그림 (금속 · 얼음 · 금 · 관문) — 있으면 둥근 번쩍은 빼고 파편은 줄인다
                        if (Time.time - brokeWinT > 0.25f) { brokeWinT = Time.time; brokeWinN = 0; }
                        if (++brokeWinN <= 4)
                        {
                            if (!vOn) Add(glow, at, 0.6f * OrthoBase / 6f, new Color(1f, 0.93f, 0.75f, 0.9f), 7, 0.09f).sr.sortingOrder = 120;
                            Burst(at, Color.Lerp(JunkColor(k), Color.white, 0.3f), vOn ? 3 : 6, 4f);
                            if (brokeWinN == 1 && Time.time - brokeStopT > 0.5f && (sim.R == null || sim.R.volleyT <= 0)) { brokeStopT = Time.time; hitStop = Mathf.Max(hitStop, 0.015f); }   // 🐢 09-26 사장님 「해왕성 · 전탄 발사 랙」 — 멈칫이 연달아 걸려 끊겨 보였다 → 0.5초에 한 번 · 절반 · 전탄 중엔 없음
                            shake = Mathf.Max(shake, 0.07f);
                            OrbitSfx.Play("clank", 0.55f, 0.08f, 0.02f);
                        }
                        Burst(at, JunkColor(k), k == SweepSim.Big ? (vOn ? 14 : 30) : k == SweepSim.Vault ? (vOn ? 5 : 10) : k == SweepSim.Chip ? 1 : vOn ? 2 : 3, k == SweepSim.Big ? 6f : 3f);
                        if (att != Att.None && att != Att.Cable) Burst(at, AttColor(att), vOn ? 2 : 3, 3.5f);
                        OrbitSfx.Play(k == SweepSim.Big ? "break" : k == SweepSim.Vault ? "unit" : k == SweepSim.Chip ? "pick" : "clank", k == SweepSim.Chip ? 0.3f : 0.7f, 0.03f);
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
                        int src = e.k % 10; bool cut = e.k >= 10;
                        Color c = src == 3 ? Green : cut ? new Color(0.9f, 0.65f, 0.6f) : Amber2;
                        if (sim.R != tallyRun) { tallyRun = sim.R; runTally = 0; }
                        if (src != 3 && e.v > 0) runTally += e.v;                                   // 값은 계산대에 모은다 — 쓰레기 위 숫자는 아주 큰 것만
                        if (e.v >= 1 && (src == 3 || e.v > sim.ValMult * 400 || brokeWinN <= 2)) CoinPop(e.x, e.y - 8, src == 3 ? Loc.T("청구서 -") : "+", e.v, c);   // 🏷 딱지 = 청구서를 깎는다 (09-27 「빚 -」라 떠서 돈이 빠지는 줄 알았다)
                        if (Random.value < 0.25f) Add(disc, at, 0.11f, src == 3 ? Green : Amber, 2, 1.6f).v = (Vector3)(Random.insideUnitCircle * 3f);
                        break;
                    }
                    case SwEv.Pop: if (e.k >= 3) Note(e.text, e.k == 3 ? Orange : e.k == 4 ? new Color(1f, 0.5f, 0.85f) : Violet); else PopAt(e.x, e.y, e.text, e.k == 1 ? Green : Amber2, 15); if (e.k == 3) OrbitSfx.Play("unit", 0.8f); if (e.k >= 4) OrbitSfx.Play("buy", 0.6f); break;
                    case SwEv.Meteor:
                    {
                        var to = at; var from = to + new Vector3(-6f, 7f, 0);
                        if (Prop(ref meteorSpr, "meteor") != null) meteors.Add(new Meteor { sr = MakeAnim(meteorSpr, from, 0.55f, Color.white, 62), a = from, b = to });
                        else { var tail = Add(pixel, from, 0.05f, new Color(1f, 0.6f, 0.2f, 0.9f), 8, 0.4f); tail.a = from; tail.b = to; tail.size = 0.25f; }
                        OrbitSfx.Play("launch", 0.7f);                                              // ☄ 빛 · 흔들림은 떨어질 때 (UpdateMissiles)
                        Note(Loc.T("운석!"), Orange);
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
                        if (spot && ice && Time.time - lastIceShot > 0.15f)
                        {   // ❄ 냉동 — 얼음 탄 세 발이 0.03초 간격으로 꽂힌다 (0.08초 안에 닿음 · 규칙은 즉시)
                            lastIceShot = Time.time;
                            if (!FlyVfx(VFrostShell, s0, (s0 + s1) / 2, s1, 40f * TK * 1.2f, 0.1f))   // 🎆 11-27 V1b 서리 포탄 그림 (없으면 얼음 탄 셋)
                                for (int q = 0; q < 3; q++) Shot(s0, s1 + new Vector3((q - 1) * spotR * 0.35f, (q - 1) * spotR * 0.2f), new Color(0.9f, 0.97f, 1f), 0.09f, q * 0.03f, 0.08f);
                        }
                        if (spot && !ice)
                        {
                            bool lh = !fence && LoopFx("lz", VWLaserHit, s1, Mathf.Max(spotR * 2.6f, 0.55f * OrthoBase / 6f), 0.2f, 59);   // 🎆 11-27 V5 레이저 닿는 자리 반복 그림 (있으면 불똥 고리 · 둥근 끓는 점 · 둥근 빛 없이)
                            if (!lh) {
                            if (!fence && Random.value < 0.5f) for (int q = 0; q < 6; q++) Add(pixel, s1 + (Vector3)(Random.insideUnitCircle.normalized * spotR), 0.06f, new Color(1f, 0.6f, 0.35f, 0.75f), 0, 0.2f);   // 🔴 09-27 태우는 원 경계 — 불똥 알갱이   // 🔴 태우는 점 — 픽셀랩 끓는 점이 조준점에서 반복 (없으면 빛 번짐)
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
                            LoadAnims();
                            bool wfz = true && LoopFx("frz", VWFrzHit, s1, Mathf.Max(spotR * 2.2f, 0.6f * OrthoBase / 6f), 0.3f, 114);   // 🎆 11-27 V5 보조 냉동 빔 닿는 자리 (냉동선은 V1b 결정)
                            bool fh = wfz || VFrostHit != null;
                            if (!wfz && Time.time - lastFrost > 0.25f) { lastFrost = Time.time; if (!fh || PlayVfx(VFrostHit, s1, Mathf.Max(spotR * 2f / 0.8f * 0.75f, 0.7f * OrthoBase / 6f), 114, Random.Range(0, 4) * 90f, 1, null, false, 0.1f) < 0) FrostFlakes(s1, spotR); }   // 🎆 11-27 V1b 얼음 결정 그림 (포탄이 닿는 0.1초 뒤 · 없으면 눈꽃)
                            if (!fh) {   // ❄ 코드로 그린 얼음 — 고리 + 조각 넷 (09-26 · 픽셀랩 눈꽃은 과했다)
                            for (int q = 0; q < 3; q++) { var fp = s1 + (Vector3)(Random.insideUnitCircle * spotR); Add(pixel, fp, 0.08f, new Color(0.9f, 0.98f, 1f), 0, 0.5f).v = (Vector3)(Random.insideUnitCircle * 0.6f); }
                            for (int q = 0; q < 10; q++) { var ep = s1 + (Vector3)(Random.insideUnitCircle.normalized * spotR); Add(pixel, ep, 0.06f, new Color(0.8f, 0.93f, 1f, 0.8f), 0, 0.3f); }
                            }                                                                            // 그림이 있으면 둥근 점 고리 · 서리 알갱이 없이   // ❄ 09-27 사장님 「범위가 표시에 비해 너무 크다」 — 눈꽃 가지 끝(그림 폭의 37.5%)이 실제 범위에 닿게 키우고, 경계에 서리 알갱이
                        }
                        if (cr && !fence) Star(s1, hc, 0.5f, 7, 0.16f);                             // 치명타 — 끝점에서 빛살
                        if (!fence && Random.value < 0.25f) OrbitSfx.PlayPitch("tick", 0.12f, ice ? 2.8f : 2.2f + Random.value * 0.3f);
                        break;
                    }
                    case SwEv.Proc:
                    {   // 🔫 확률 효과 발동 — 무기 이름이 조준점 위에 잠깐 · 포대가 그 색으로 번쩍
                        int pw = (int)e.v;
                        curW = pw; if (pw > 0 && pw < 10) { wTgt[pw] = PxToWorld(e.x, e.y + (e.k == 0 ? 26 : 20)); wRec[pw] = 1; if (e.k == 0) { sideFireAt[pw] = Time.time; sideFiring[pw] = true; } }
                        if (e.k == 1) VolleyHitFx(PxToWorld(e.x, e.y + 20));                 // 🎆 11-27 V4 전탄 착탄 (0.03초 간격)
                        if (e.k == 0) ShotFrom();
                        break;
                    }
                    case SwEv.TraitFx:
                        if (e.k == 2) { Burst(at, new Color(1f, 0.85f, 0.35f), 22, 6f); RingFx(at, new Color(1f, 0.85f, 0.35f), 0.35f, (float)e.v * 2 / PxPerUnit); OrbitSfx.Play("coin", 0.8f); shake = Mathf.Max(shake, 0.12f); }   // 🌕 월면 금고 — 금화
                        else if (e.k == 6) { var ff = OrbitFxArt.Frost; var fr = Make(ff[0], at, (float)e.v * 2 / PxPerUnit, Color.white, 58); frameFx.Add(new FrameFx { sr = fr, f = ff, fps = 18 }); OrbitSfx.PlayPitch("tick", 0.4f, 2.6f); }   // 🧊 고리 얼음 — 둘레가 언다
                        else if (e.k == 8) OrbitSfx.PlayPitch("launch", 0.35f, 0.6f);        // 🌬 돌풍
                        break;
                    case SwEv.Volley:
                    {
                        if (!sim.VolleyManual) VolleyReadyFx();                           // 🎆 11-27 V4 (수동이면 가득 찬 순간 SkillReady 에서)   // 🚀 전탄 발사 — 멈칫 · 번쩍 · 흔들림 · 큰 글자
                        hitStop = Mathf.Max(hitStop, 0.08f); flash = Mathf.Max(flash, 0.55f); shake = Mathf.Max(shake, 0.35f);   // 멈춤 0.22 → 0.08 (09-26 「전탄 발사 랙」)
                        if (hud != null) hud.Big(Loc.T("전탄 발사!"), 1f, 34, new Color(1f, 0.87f, 0.58f));
                        OrbitSfx.Play("launch", 1f); OrbitSfx.Play("blast", 0.8f, 0.1f);
                        break;
                    }
                    case SwEv.Vac:
                    {   // 🌀 소용돌이 — 조준점 원 테두리 · 안으로 휘어 드는 알갱이 · 포구로 흘러가는 줄기 (09-24)
                        float R = (float)e.v / PxPerUnit; var mz = ShotFrom();
                        LoadAnims();
                        if (false && animVortex != null)                                          // 픽셀랩 소용돌이는 크게 늘면 네모 덩어리 — 점선 흡입으로 (09-26)
                        {
                            if (vacView == null) vacView = Make(animVortex[0], at, 1f, Color.white, 57);
                            vacView.transform.position = at; vacView.transform.localScale = Vector3.one * R * 1.6f / animVortex[0].bounds.size.x; vacView.color = new Color(1, 1, 1, 0.7f); vacT = 0.3f;   // 2.3 → 1.6 · 반투명 (09-26 정돈 3: 보라 덩어리가 숫자를 덮었다)
                        }
                        if (!LoopFx("vac", VWVacPull, at, R * 2f / 0.85f, 0.2f, 57)) Add(glow, at, R * 1.2f, new Color(0.3f, 0.8f, 0.75f, 0.12f), 7, 0.12f);
                        if (Time.time - lastVacLine > 0.08f)
                        {   // 🌀 청소기 — 포구 ↔ 조준점 점선 흡입 줄기(짧게 · 흘러가는 점) · 조준점 점선 고리 · 조각이 포구로 빨려 온다
                            lastVacLine = Time.time;
                            var dv = mz - at; float L = dv.magnitude; int nd = Mathf.Min(40, Mathf.FloorToInt(L / 0.25f));
                            float ph = Mathf.Repeat(Time.time * 4f, 1f);
                            for (int q = 0; q < nd; q++) { float u = (q + ph) / Mathf.Max(1, nd); Add(pixel, at + dv * u, 0.05f, new Color(0.47f, 0.9f, 0.84f, 0.55f), 0, 0.09f); }
                            if (VWVacPull == null) for (int q = 0; q < 10; q++) { float aa = q * 0.628f + Time.time * 5f; Add(pixel, at + new Vector3(Mathf.Cos(aa), Mathf.Sin(aa)) * R, 0.05f, new Color(0.47f, 0.9f, 0.84f, 0.6f), 0, 0.09f); }
                            for (int q = 0; q < 2; q++) { var pp = at + (Vector3)(Random.insideUnitCircle * R * 0.7f); Add(pixel, pp, 0.08f, new Color(0.85f, 0.6f, 0.29f, 0.95f), 0, 0.3f).v = (mz - pp) / 0.3f; }
                        }
                        for (int q = 0; q < 3; q++)
                        {
                            float aa = Random.value * 6.283f; var pp = at + new Vector3(Mathf.Cos(aa), Mathf.Sin(aa)) * R;
                            var inward = (at - pp) * 3.2f + new Vector3(-Mathf.Sin(aa), Mathf.Cos(aa)) * R * 1.1f;   // 안으로 + 조금 옆으로 — 옆 힘이 크면 화면을 가로지르는 호가 됐다 (09-24)
                            Add(pixel, pp, 0.08f, new Color(0.7f, 1f, 0.95f, 0.9f), 0, 0.28f).v = inward;
                        }
                        // 포구로 흘러가는 줄기는 뺐다 — 포대가 옆으로 가면서 화면을 가로지르는 계단 호가 됐다 (09-25 점검)
                        break;
                    }
                    case SwEv.Shell:
                    {   // 🚀 분열탄 = 진짜 미사일 (09-26 사장님 「미사일처럼」 · 시안 https://claude.ai/artifact/PiacR6DKdyPgWiYXsSZsAo)
                        var s0 = PxToWorld(e.x, e.y); var s1 = PxToWorld(e.x2, e.y2);
                        if (e.k == 1)
                        {   // 자탄 — 터진 자리에서 파편 자리로 짧은 포물선
                            var bl = Make(square, s0, 0.07f, new Color(1f, 0.82f, 0.54f), 62); bl.enabled = false;   // 11-27 둥근 점 → 네모 파편
                            missiles.Add(new Missile { sr = bl, p0 = s0, p1 = (s0 + s1) / 2 + new Vector3(0, 0.3f, 0), p2 = s1, delay = 0.35f, dur = Mathf.Max(0.08f, (float)e.v - 0.35f), small = true });
                            break;
                        }
                        float bend = (Random.value < 0.5f ? -1 : 1) * Random.Range(0.8f, 1.8f);
                        var c1 = (s0 + s1) / 2 + new Vector3(bend, 0, 0); c1.y = Mathf.Max(s0.y, s1.y) + 1.2f;   // 위로 튀어 나갔다가 휘어 떨어진다
                        var mf = OrbitFxArt.Missile;
                        if (curW == 6 && VClusShell != null)
                        {   // 🎆 11-27 V1b 분열탄선 — 포탄 그림이 휘어 떨어지고 닿는 자리에 폭발 → 파편 4갈래
                            FlyVfx(VClusShell, s0, c1, s1, 32f * TK * 1.4f, 0.35f);
                            PlayVfx(VClusSplit, s1, 96f * TK * 1.3f, 114, Random.Range(0, 4) * 90f, 1, null, false, 0.35f);
                        }
                        else { missiles.Add(new Missile { sr = Make(mf[0], s0, 0.66f, Color.white, 62), p0 = s0, p1 = c1, p2 = s1, dur = 0.35f }); PlayVfx(VClusSplit, s1, 96f * TK * 1.1f, 114, Random.Range(0, 4) * 90f, 1, null, false, 0.35f); }   // 🎆 11-27 V5 보조 분열탄 맞음 = 분열 그림
                        OrbitSfx.PlayPitch("launch", 0.3f, 2.2f);
                        break;
                    }
                    case SwEv.BeamEcho: Burst(at, new Color(1f, 0.85f, 0.5f, 0.7f), 4, 1.8f); OrbitSfx.Play("tick", 0.3f, 0.1f); break;   // 2-C 잔상 포 — 같은 자리 한 번 더 (작게)
                    case SwEv.BeamCurtain:   // 2-C ★ 레이저 커튼 — 판을 가로로 한 줄
                    {
                        var s0 = PxToWorld(0, e.y); var s1 = PxToWorld(e.v, e.y);
                        var h = Add(pixel, s0, 0.05f, new Color(1f, 0.82f, 0.45f, 0.6f), 8, 0.4f); h.a = s0; h.b = s1; h.size = 0.28f;
                        var c = Add(pixel, s0, 0.05f, Color.white, 8, 0.3f); c.a = s0; c.b = s1; c.size = 0.1f;
                        shake = Mathf.Max(shake, 0.15f); flash = Mathf.Max(flash, 0.08f); OrbitSfx.PlayPitch("launch", 0.5f, 1.3f);
                        break;
                    }
                    case SwEv.HoleCore:   // 2-C ★ 사건의 지평선 — 압축 덩어리를 관문(없으면 큰 잔해)으로
                    {
                        var tg = PxToWorld(e.x2, e.y2);
                        var h = Add(pixel, at, 0.05f, new Color(0.75f, 0.55f, 1f, 0.8f), 8, 0.35f); h.a = at; h.b = tg; h.size = 0.22f;
                        Burst(tg, new Color(0.83f, 0.69f, 1f), 10, 3f); shake = Mathf.Max(shake, 0.18f); OrbitSfx.Play("blast", 0.7f, 0.05f);
                        break;
                    }
                    case SwEv.WeaponB:   // 2-D 각성 B — k = 무기 (1 레이저 · 2 번개 · 3 진공 · 4 기뢰 · 5 냉동 · 6 분열 · 7 레일 · 8 궤도)
                    {
                        var tg = PxToWorld(e.x2, e.y2); int wk = e.k;
                        if (wk == 1) Burst(tg, new Color(1f, 0.55f, 0.5f), 4, 2f);                                                       // 굴절 거울 — 꺾인 빔은 Beam 사건이 그림 · 맞은 자리만
                        else if (wk == 2) { var lb = new LateBolt { p0 = at, p1 = tg, c = new Color(1f, 1f, 0.75f), hop = 0, delay = 0 }; DrawBolt(lb); }   // 번개 사슬 — 한 칸씩
                        else if (wk == 3 || wk == 5 || wk == 8)                                                                              // 압축 발사 · 빙하 창 · 유도 포격 — 시작 → 목표 한 줄
                        {
                            var col = wk == 3 ? new Color(0.8f, 0.78f, 0.7f, 0.85f) : wk == 5 ? new Color(Ice.r, Ice.g, Ice.b, 0.85f) : new Color(1f, 0.7f, 0.35f, 0.5f);
                            var h = Add(pixel, at, 0.05f, col, 8, wk == 8 ? 0.5f : 0.3f); h.a = at; h.b = tg; h.size = wk == 8 ? 0.06f : 0.16f;
                            if (wk != 8) Burst(tg, col, wk == 3 ? 8 : 5, 2.4f);
                            if (wk == 3) { shake = Mathf.Max(shake, 0.12f); OrbitSfx.Play("clank", 0.5f, 0.05f); }
                        }
                        else if (wk == 4) Burst(at, new Color(1f, 0.45f, 0.35f), 6, 2.2f);                                                // 추적 기뢰 — 터질 때
                        else if (wk == 6) { for (int q = 0; q < 12; q++) { var cp = at + (Vector3)(Random.insideUnitCircle.normalized * 1.4f); Add(pixel, cp, 0.07f, new Color(0.75f, 1f, 0.55f), 0, 0.85f).v = (at - cp) / 0.85f; } }   // 역집중탄 — 조각이 한 점으로 모임
                        else if (wk == 7) Burst(at, new Color(0.75f, 0.88f, 1f), 6, 2f);                                                   // 반사 궤도 — 꺾이는 자리 (줄은 Rail 사건)
                        break;
                    }
                    case SwEv.Eclipse:   // 2-E 교차: 일식 — 별이 블랙홀에 닿아 충돌파
                    {
                        float rr = (float)e.v / PxPerUnit;
                        Burst(at, new Color(1f, 0.93f, 0.6f), 14, 3.2f); Burst(at, new Color(0.75f, 0.55f, 1f), 10, 2.4f);
                        for (int q = 0; q < 16; q++) { var dir = (Vector3)(Random.insideUnitCircle.normalized); Add(pixel, at, 0.08f, q % 2 == 0 ? new Color(1f, 0.9f, 0.55f) : new Color(0.8f, 0.6f, 1f), 0, 0.4f).v = dir * rr / 0.4f; }
                        shake = Mathf.Max(shake, 0.25f); flash = Mathf.Max(flash, 0.15f); OrbitSfx.Play("blast", 0.9f, 0.05f);
                        break;
                    }
                    case SwEv.Rail:
                    {
                        var s0 = PxToWorld(e.x, e.y); var s1 = PxToWorld(e.x2, e.y2);
                        bool rl = WRailLine(s0, s1); if (!rl) { var h = Add(pixel, s0, 0.05f, new Color(0.7f, 0.85f, 1f, 0.55f), 8, 0.35f); h.a = s0; h.b = s1; h.size = 0.32f; }   // 레일건 빔 굵기 절반 (09-26)
                        var c = Add(pixel, s0, 0.05f, Color.white, 8, 0.28f); c.a = s0; c.b = s1; c.size = 0.16f;
                        if (VMuzzle == null) Add(glow, s0, 0.6f, new Color(0.8f, 0.9f, 1f, 0.8f), 7, 0.3f);   // 🎆 포구 섬광 그림이 있으면 ShotFrom 이 맡는다
                        Zap(s0, s1, new Color(0.6f, 0.8f, 1f), 0.22f, 0.35f, 12); Zap(s0, s1, new Color(0.6f, 0.8f, 1f), 0.18f, 0.25f, 12);
                        for (int q = 0; q < 8; q++) { var cp = s0 + (Vector3)(Random.insideUnitCircle.normalized * 0.5f); Add(pixel, cp, 0.06f, new Color(0.75f, 0.88f, 1f), 0, 0.08f).v = (s0 - cp) / 0.08f; }   // ⚡ 전기가 포구로 모인다
                        { var dl = s1 - s0; var nl = new Vector3(-dl.y, dl.x).normalized; for (int q = 0; q < 16; q++) Add(pixel, s0 + dl * (q / 16f) + nl * Random.Range(-0.08f, 0.08f), 0.05f, new Color(0.75f, 0.88f, 1f, 0.7f), 0, 0.5f); }   // 줄 따라 잔상
                        shake = Mathf.Max(shake, 0.2f); flash = Mathf.Max(flash, 0.12f);
                        OrbitSfx.PlayPitch("launch", 0.55f, 1.6f);
                        if (e.v >= 5) PopAt(e.x2 * 0.3 + e.x * 0.7, e.y2 * 0.3 + e.y * 0.7 - 20, (int)e.v + Loc.T("개 관통!"), Cyan, 18);
                        break;
                    }
                    case SwEv.Bolt:
                    {
                        var c = e.k == 1 ? new Color(1f, 1f, 0.75f) : new Color(0.7f, 0.85f, 1f);
                        var lb = new LateBolt { p0 = PxToWorld(e.x, e.y), p1 = PxToWorld(e.x2, e.y2), c = c, hop = (int)e.v, delay = (float)e.v * 0.03f };   // ⚡ 한 칸씩 차례로 튄다
                        if (lb.delay <= 0) DrawBolt(lb); else lateBolts.Add(lb);
                        break;
                    }
                    case SwEv.Beam: { var p = Add(square, at, 0.05f, Cyan, 3, 0.16f); p.a = at; p.b = PxToWorld(e.x2, e.y2); DroneGrabFx(p.b); break; }   // 🎆 11-27 V4 드론 집기 · 줄은 네모(둥근 끝 없이)
                    case SwEv.Ring:
                        if (e.k == 4) { if (PlayVfx(VBlast, at, 1.0f * OrthoBase / 6f, 58, 0, 0, null, Random.value < 0.5f) < 0) Add(glow, at, 0.5f, new Color(1f, 0.6f, 0.3f, 0.85f), 7, 0.12f); Burst(at, new Color(1f, 0.7f, 0.4f), 3, 3f); OrbitSfx.Play("tick", 0.35f, 0.08f); break; }   // 🚀 미사일이 닿았다
                        if (e.k == 3)
                        {   // ⚡ 전격선 구체가 터진다 — 파란 고리 · 불똥 · 번개 가시
                            var cy = new Color(0.55f, 0.88f, 1f); float rw = (float)e.v / PxPerUnit;
                            if (PlayVfx(VTeslaHit, at, Mathf.Max(rw * 3.5f, 2.0f * OrthoBase / 6f), 114, Random.Range(0, 4) * 90f, 1) < 0) TeslaRingFallbackFx(at, rw);   // 🎆 11-27 둘레 지짐 · 번개 가지 그림 (없으면 고리 · 빛)
                            Burst(at, cy, 10, 4f);
                            for (int zi = 0; zi < 5; zi++) Zap(at, at + (Vector3)(Random.insideUnitCircle.normalized * rw), cy, 0.12f, 0.15f, 5);
                            OrbitSfx.Play("blast", 0.45f, 0.08f); shake = Mathf.Max(shake, 0.06f);
                            break;
                        }
                        LoadAnims();
                           // 🧲 보라 구슬이 쏜살같이
                        RingFx(at, e.k == 1 ? Red : Orange, 0.45f, (float)e.v * 2 / PxPerUnit);
                        break;
                    case SwEv.Orb: OrbFx(e, at); break;
                    case SwEv.Awake: AwakeFx(e, at); break;
                    case SwEv.GateFx: GateFx(e, at); break;                          // 🛡 11-27 V3 방어막 · 관문 맞음 (SweepGameVfxC.cs)                          // ✨ 11-27 V2 각성 (SweepGameVfxB.cs)                              // ☄ 궤도 포격 — 과녁 · 철갑탄 (SweepGameOrb.cs)
                    case SwEv.Blast:
                        if (e.k == 6 && VBhCollapse != null) { BhCollapseFx(at, 0, (float)e.v); OrbitSfx.Play("blast", 0.5f, 0.025f, 0.12f); shake = Mathf.Max(shake, 0.08f); break; }   // 임시값 · 여진은 같은 그림을 절반 반경으로
                        if (e.k == 5 && VBhCollapse != null) { OrbitSfx.Play("blast", 0.5f, 0.025f, 0.12f); shake = Mathf.Max(shake, 0.08f); break; }   // 🕳 블랙홀 터짐 — 그림은 Release 의 붕괴 그림 (vfx_blast 빼고)
                        if (e.k == 3) { if (!OrbShotAt(at)) Fireball(at, Mathf.Min((float)e.v / PxPerUnit, 0.45f) * 1.6f, 99f); OrbitSfx.Play("blast", 0.5f, 0.025f, 0.12f); break; }   // ☄ 궤도 포격 착탄 — 둥근 고리 없이 폭발 그림 하나 (범위는 팔각 테두리 · 섬광은 ShotImpact)
                        if (!(e.k == 1 && VClusSplit != null)) RingFx(at, Orange, 0.4f, (float)e.v * 2 / PxPerUnit);   // 분열 그림이 있으면 별도 고리 없음
                        if (e.k == 2) Fireball(at, (float)e.v / PxPerUnit * 1.6f, 99f);   // 💥 빨간 폭발 — 하나만 (09-27 여러 개로 채우니 너무 요란했다)
                        else if (e.k == 1) FireFill(at, (float)e.v / PxPerUnit);   // 🎆 분열탄선 포탄 · 파편 — 맞는 범위만큼 (09-27 「범위가 표시보다 크다」)
                        else FireFill(at, (float)e.v / PxPerUnit);                             // 💥 09-27 폭발 그림 = 맞는 범위 (전엔 상한에 막혀 1/3) · 크면 여러 개
                        OrbitSfx.Play("blast", 0.5f, 0.025f, 0.12f);
                        shake = Mathf.Max(shake, 0.05f);
                        break;
                    case SwEv.Tier:
                        OnTier(e.k); ChainBig(at, e.k);                                   // 🎆 11-27 V3 연쇄 문턱 큰 번쩍
                        break;
                    case SwEv.Crit: if (e.v == 5) { PopAt(e.x, e.y, "×5", Amber, 28); OrbitSfx.Play("blast", 1f, 0.05f); shake = Mathf.Max(shake, 0.22f); flash = Mathf.Max(flash, 0.25f); break; } if (e.v == 6) { PopAt(e.x, e.y, Loc.T("처형"), Red, 15); OrbitSfx.Play("break", 0.6f, 0.1f); break; } PopAt(e.x, e.y, Loc.T("치명타!"), Orange, 16); OrbitSfx.Play("blast", 0.8f, 0.1f); shake = Mathf.Max(shake, 0.1f); break;   // 5 = ★ 일격 · 6 = 처형
                    case SwEv.Collapse: Note(Loc.T("붕괴! ") + (int)e.v + Loc.T("개 흩어짐"), Red); Burst(at, Red, 40, 7f); shake = 0.25f; OrbitSfx.Play("collide", 1f); break;
                    case SwEv.Release:
                        BhCollapseFx(at, (int)e.v);                                       // 🎆 11-27 V3 블랙홀 붕괴 그림
                        Burst(at, Violet, 12 + (int)Mathf.Min(24, (float)e.v), 6f);
                        shake = Mathf.Max(shake, Mathf.Min(0.3f, 0.08f + (float)e.v * 0.01f));
                        if (e.text != null) Note(e.text, Violet);
                        OrbitSfx.Play("break", 1f, 0.05f);
                        break;
                    case SwEv.Shatter: RingFx(at, Ice, 0.3f, 0.6f); OrbitSfx.Play("pick", 0.7f); break;
                    case SwEv.Warn: hud.Banner(e.text, e.k, 2.2f); OrbitSfx.Play("warn", 0.8f); break;
                    case SwEv.EventGo: hud.Banner(e.text, -1, 1.6f); hud.SawEvent(e.k); hud.ActGo((int)e.v); break;   // 🎬 10-10 사건 그림 (셔틀 · 화물선 · 예인선)
                    case SwEv.RunEnd: Save(); hud.OnRunEnd(); PlayLog(); break;
                    case SwEv.GameOver: Save(); hud.OnGameOverCast(); break;
                    case SwEv.Record: hud.Banner(Loc.T("새 기록"), 1, 3f); hud.ChatEvent(2); Save(); break;
                    case SwEv.ForkChosen: hud.OnForkChosen(e.k, (int)e.v); break;
                    case SwEv.Act: hud.ShowAct((int)e.v, e.text); if ((int)e.v == 1) hud.ChatEvent(1); flash = Mathf.Max(flash, 0.8f); shake = Mathf.Max(shake, 0.25f); OrbitSfx.Play("ending", 1f); OrbitSfx.Play("launch", 0.8f); Save(); break;
                    case SwEv.News: hud.OnNews(e.text, e.k == 1); break;
                    case SwEv.Won: OrbitSfx.Play("ending", 1f); Save(); hud.OnWon(); break;
                }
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
                var h = Add(pixel, prev, 0.05f, new Color(c.r, c.g, c.b, 0.45f), 8, life); h.a = prev; h.b = q; h.size = 0.12f;
                var k = Add(pixel, prev, 0.05f, new Color(1f, 1f, 1f, 0.95f), 8, life * 0.8f); k.a = prev; k.b = q; k.size = 0.035f;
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
            // 🔴 도파민 사다리 — 연쇄 10 · 30 · 80 · 200
            bool calm = hud != null && hud.reduceMotion;
            switch (tier)
            {
                case 1: shake = Mathf.Max(shake, 0.06f); break;
                case 2: hud?.SawChain(); if (!calm) hitStop = 0.07f; edgeGlow = Mathf.Max(edgeGlow, 0.7f); OrbitSfx.Play("collide", 0.8f); break;
                case 3: if (!calm) slowMo = 0.8f; edgeGlow = 1f; bandLit = 1f; kessT = 1.4f; kessText = Loc.T("케슬러!"); OrbitSfx.Play("cine", 1f); break;
                case 4: if (!calm) flash = 1f; bandLit = 1f; rimLit = 1f; kessT = 2.4f; kessText = Loc.T("케슬러 연쇄"); OrbitSfx.Play("ending", 0.9f); break;
            }
        }

        /// <summary>🔴 빔 — 화면 아래 선체(포구)에서 조준점까지 (사장님 09-23: "집게보단 우주선에서 빔 쏘는 느낌")</summary>
        void Beam(Vector3 at, bool hit)
        {
            var muzzle = sim.R != null && !sim.R.over ? ShotFrom() : new Vector3(0, camBase - OrthoBase - 0.4f, 0);   // 청소선에서 나간다 (09-24)
            var core = Add(pixel, at, 0.05f, hit ? new Color(1f, 0.95f, 0.78f, 1f) : new Color(0.6f, 0.65f, 0.75f, 0.5f), 8, 0.22f);
            core.a = muzzle; core.b = at; core.size = hit ? 0.1f : 0.05f;
            var halo = Add(pixel, at, 0.05f, new Color(1f, 0.76f, 0.3f, hit ? 0.38f : 0.16f), 8, 0.18f);
            halo.a = muzzle; halo.b = at; halo.size = hit ? 0.18f : 0.1f;   // 11-27 판독 「가장자리 번짐이 길고 흐림」 0.3 → 0.18초 · 진하기 0.55 → 0.38 · 굵기 0.3 → 0.18
            if (hit)
            {
                Zap(muzzle, at, new Color(1f, 0.8f, 0.4f), 0.14f, 0.16f, 9);                                // ⚡ 빔 둘레 번개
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
            int on = 0; bool art = VTeslaOrb != null;                                   // 🎆 11-27 구체 그림 (없으면 둥근 빛 둘)
            if (sim.R != null)
            {
                float t = Time.time;
                foreach (var o in sim.R.orbs)
                {
                    double ox = o.x - sim.ShipX, oy = o.y - sim.ShipY; if (ox * ox + oy * oy < 40 * 40) continue;   // 11-27 판독: 막 떠난 구체가 포구에 둥근 파랑 구슬로 남았다 → 포구 근처는 tesla_fire 가 맡는다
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
