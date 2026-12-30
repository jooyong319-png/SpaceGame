using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        // 0–3 충돌과 송출 중단, 6 결산, 4 재복제, 10–11 첫 방송, 12 함선 선택, 13 확정.
        const float CrashBoom = 1.75f, CrashFlash = 0.15f, CrashStatic = .75f;

        int castPhase = -1, castClone, castZone;
        int returningShip = -1;
        bool FirstAccident => castClone == 1 && castPhase >= 0 && castPhase <= 4;
        float castAt;
        bool castAdvanced, castBoomed;
        public bool CastOn => castPhase >= 0;

        public void OnGameOverCast()
        {
            castClone = sim.M.clone; castZone = sim.BossRank;
            returningShip = -1;
            castAdvanced = false; castBoomed = false; castPhase = 0; castAt = Time.unscaledTime; ChatEvent(ChatCue.Crash);
        }

        void ShowSeasonRecap()
        {
            castClone = sim.M.clone;
            castZone = sim.BossRank;
            castPhase = 6;
            castAt = Time.unscaledTime;
            castAdvanced = false;
        }

        void CastTick()
        {
            if (castPhase == -2) return;
            if (castPhase < 0)
            {
                if (lobby || !sim.R.over) return;   // 로비 · 출동 중엔 시작 안 함
                if (sim.RecapReady) ShowSeasonRecap();   // 껐다 켜거나 로비에서 돌아오면 결산부터
                else if (sim.S.main < 0) { castAdvanced = true; castPhase = 10; castAt = Time.unscaledTime; } // Existing clone needs its first weapon; only death advances the clone.
                return;
            }
            float t = Time.unscaledTime - castAt;
            float limit = castPhase == 0 ? CrashBoom : castPhase == 1 ? CrashFlash :
                castPhase == 2 ? CrashStatic : castPhase == 3 ? 2.3f : castPhase == 10 ? 1f : .85f;
            if (castPhase >= 12 || castPhase == 6 || t < limit) return;
            if (castPhase == 4 || castPhase == 10 || castPhase == 11) ShowShipChoice();
            else
            {
                castAt = Time.unscaledTime;
                castPhase = castPhase == 3 ? 6 : castPhase + 1;
            }
        }

        void AdvanceCloneOnce()
        {
            if (castPhase != 4 || castAdvanced) return;
            castAdvanced = true;
            sim.NextClone();
            if (returningShip >= 0) sim.PickMain(returningShip);
            game.Save();
        }

        void ShowShipChoice()
        {
            AdvanceCloneOnce();
            if (castPhase == 4 && returningShip >= 0 && sim.S.main == returningShip)
            {
                returningShip = -1;
                EnterCockpit(!reduceMotion);
                return;
            }
            returningShip = -1;
            OrbitSfx.PlayPitch("tick",.55f,1.15f);
            castPhase = 12;
            castAt = Time.unscaledTime;
        }

        bool CanSkipCast => castPhase == 10 || castPhase == 11 || castPhase == 4 || castPhase == 13
            || castPhase >= 0 && castPhase <= 3 && (castPhase != 0 || Time.unscaledTime - castAt >= .3f);

        void SkipCast()
        {
            if (castPhase == 13) EnterCockpit(false);
            else if (castPhase <= 3)
            {
                castPhase = 6;
                castAt = Time.unscaledTime;
            }
            else ShowShipChoice();
        }

        void FailingInstruments(float age)
        {
            var ink=flashLv>0?MetalEdge:ReportAlert;
            for(int side=0;side<2;side++)
            {
                float x=side==0?9:vw-291;
                var r=new Rect(x,6,side==0?201:219,44);
                Instrument(r,Color.Lerp(ink,Steel,Ease(age/.6f)));
                float fill=1-Ease((age-side*.08f)/.56f);
                IgnitionRail(x+17,24,20,ink,fill);
                if(age>.14f&&age<.65f)
                    for(int i=0;i<4;i++)
                        CastBox(new Rect(x+3,10+((int)(age*57)+i*9)%32,r.width-6,2),DeckInk);
            }
        }

        void ClonePanel()
        {
            float t = Time.unscaledTime - castAt;
            if (castPhase != 0 && castPhase != 1 && castPhase != 12) CastFill(new Color(0.02f, 0.025f, 0.04f, 0.96f));   // 폭발 단계는 판 화면이 보이게
            if (castPhase == 0)
            {
                float k = Mathf.Clamp01(t / 0.95f), tb = t - 0.95f;   // 관문이 화면 쪽으로 다가온다 (0.95초) · 꽉 차는 순간 폭발 (폭발도 맨 위층에 · 사장님 12-04 「뒤에서 터져」)
                CastFill(new Color(0, 0, 0, tb < 0 ? 0.5f * k : Mathf.Max(0, 0.5f - tb * 1.2f)));
                var gt = CastArt("gate/gate_" + Mathf.Clamp(castZone, 0, 10));
                float gcx = vw / 2, gcy = RefH * 0.42f;
                if (gt != null && tb >= 0 && tb < 0.75f && !reduceMotion)
                {   // 관문이 4x4 조각으로 깨져 날아간다
                    float sz = 1150, pc = sz / 4, rot0 = 0.95f * 35, rad = rot0 * Mathf.Deg2Rad, e = 1 - Mathf.Pow(1 - Mathf.Clamp01(tb / 0.75f), 2);
                    for (int i = 0; i < 16; i++)
                    {
                        int px = i % 4, py = i / 4; float h = ((i * 37) % 11) / 11f;
                        var off = new Vector2((px - 1.5f) * pc, (py - 1.5f) * pc);
                        var ro = new Vector2(off.x * Mathf.Cos(rad) - off.y * Mathf.Sin(rad), off.x * Mathf.Sin(rad) + off.y * Mathf.Cos(rad));
                        var c = new Vector2(gcx, gcy) + ro + ro.normalized * (500 + h * 500) * e;
                        var pr = new Rect(c.x - pc / 2, c.y - pc / 2, pc, pc);
                        var old = GUI.matrix; Vector2 pv = old.MultiplyPoint3x4(pr.center);
                        GUIUtility.RotateAroundPivot(rot0 + (h - 0.5f) * 400 * tb, pv);
                        GUI.color = new Color(1, 1, 1, 1 - tb / 0.75f); GUI.DrawTextureWithTexCoords(pr, gt, new Rect(px / 4f, 1 - (py + 1) / 4f, 0.25f, 0.25f)); GUI.color = Color.white;
                        GUI.matrix = old;
                    }
                }
                if (tb >= 0 && tb < 0.7f)
                {   // 파편 사각형 (동그란 빛 없이)
                    for (int i = 0; i < 70; i++)
                    {
                        float h1 = ((i * 73) % 97) / 97f, h2 = ((i * 131) % 89) / 89f, ang = h1 * 6.283f, d = (200 + h2 * 700) * tb * (1 - tb * 0.5f), sq = 3 + ((i * 17) % 5) * 2;
                        Color col = i % 3 == 0 ? Color.white : new Color(1f, 0.55f, 0.25f); col.a = Mathf.Clamp01(1 - tb / 0.7f);
                        CastBox(new Rect(gcx + Mathf.Cos(ang) * d - sq / 2, gcy + Mathf.Sin(ang) * d - sq / 2, sq, sq), col);
                    }
                    if (tb < 0.18f) CastFill(new Color(1, 1, 1, (1 - tb / 0.18f) * (SweepGame.FlashMul > 0 ? 0.9f : 0.3f)));   // 꽉 찬 순간 번쩍
                }
                if (gt != null && tb < 0)
                {
                    float sz = Mathf.Lerp(90, 1150, k * k); var gr = new Rect(vw / 2 - sz / 2, RefH * 0.42f - sz / 2, sz, sz);
                    var old = GUI.matrix; Vector2 pv = old.MultiplyPoint3x4(gr.center);
                    if (!reduceMotion) GUIUtility.RotateAroundPivot(t * 35, pv);
                    GUI.DrawTexture(gr, gt); GUI.matrix = old;
                }
                if(tb>=0&&!reduceMotion)FailingInstruments(tb);
                if(tb>=0 && tb<.8f && !reduceMotion && flashLv==0)
                    Illuminate(Lens.Dropout,new Rect(0,0,vw,RefH),ReportAlert,Mathf.Sin(tb*Mathf.PI/.8f),new Vector4(tb/.8f,0,0,0));
                if (t >= 0.95f && !castBoomed) { castBoomed = true; game.CastBoomFx(); }
                if (reduceMotion || Mathf.FloorToInt(t * 8) % 2 == 0) Frame(new Rect(1, 1, vw - 2, RefH - 2), SweepGame.Red, 1);
                if (FirstAccident)
                {
                    AirBadge(tb < 0 ? 1 : 0);
                    if (ChatMode == ChatFull)
                        TransmissionChat(vw/2-143,486,t,UiText("마지막 송신","Last transmission"),
                            Viewer.Orbit,UiText("어?","Huh?"),Viewer.Scrap,UiText("아…","Oh…"),.82f);
                }
                else LowerThird(Loc.T("방송 사고"), Loc.T("관문 충돌"), false, t);
            }
            else if (castPhase == 1) { GUI.color = new Color(.88f, .93f, 1f, (reduceMotion || flashLv > 0 ? .08f : .30f) * (1 - Mathf.Clamp01(t / CrashFlash))); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); GUI.color = Color.white; }
            else if (castPhase == 2)
            {
                Static(t);
                float y=reduceMotion?300:Mathf.Round(300+(t<.2f?Mathf.Sin(t*140)*3:0));
                var lost=new Rect(vw/2-146,y-34,292,68);
                MonitorCase(lost);
                Lamp(lost.x+29,y,ReportAlert,.78f);
                Vent(lost.xMax-48,y-4,5);
                ReportText(lost,UiText("송출 중단","SIGNAL LOST"),20,"ff998b",center);
            }
            else if (castPhase == 3)
            {
                CommercialBreak(t);
            }
            else if (castPhase == 6) RecapPanel(t);
            else if (castPhase == 4 || castPhase == 10 || castPhase == 11) ConnectBroadcast(t);
            else if (castPhase == 12) MainChoice();
        }

        public void TestCastBoom() { OnGameOverCast(); }
        public void TestCastPick() { castPhase = 11; castAt = Time.unscaledTime; castAdvanced = true; }
        public void TestCastChoose(int i) { if (castPhase == 12 && castPick < 0) { castPick = i; castPickAt = Time.unscaledTime; } }   // 촬영용 — 주포 칩 누르기
    }
}
