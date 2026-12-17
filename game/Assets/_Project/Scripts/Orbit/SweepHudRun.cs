using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🚀 출동 화면 — 효과 · 폭풍 · 출발 · 알림 · 위 줄 · 자동 조준 · 스킬 (09-28 나눔)
    public partial class SweepHud
    {
        // ───────────────────────────────── 연출 (도파민 사다리 §5)

        int chainHund, chainTierSeen; float chainPopT;
        string cBigTxt; float cBigT; int cBigSize; Color cBigC;
        /// <summary>가운데 큰 글자 한 줄 — 떠 있는 게 더 크거나 같으면 새 것은 버린다 (막 사라지는 중이면 바꾼다)</summary>
        public void Big(string t, float dur, int size, Color c) { if (cBigT > 0.35f && size < cBigSize) return; cBigTxt = t; cBigT = dur; cBigSize = size; cBigC = c; }
        // ───────────────────────────────── 🎬 10-10 「뭐가 나온다 하면 진짜 뭐가 나와야」(사장님) — 사건마다 등장하는 것 (656c8ae6 에서 그림 셋만)
        // 보급선 = 셔틀이 연료통을 놓고 감 · 폭풍 = 부서진 화물선이 고철을 쏟음 · 예고는 sim.R 일정(2초 전)을 본다
        static Texture2D tShuttle, tWreck;
        static bool actTexTried;
        float actWarnAt, actGoAt;
        int actEv;
        Vector2 actPos;
        SweepRun actorRun;
        Vector2 SimGui(Vector2 p) { var sp = game.WorldToScreen(game.PxToWorld(p.x, p.y)); return new Vector2(sp.x / scale, (Screen.height - sp.y) / scale - oy); }
        void Approach(int ev, float start)
        {
            actorRun = sim.R;
            actEv = ev; actWarnAt = start; actGoAt = -1;
            actPos = ev == 0 ? new Vector2((float)sim.DeliveryX, (float)sim.DeliveryY) : new Vector2(36, (float)SweepSim.EY);
        }

        public void ActGo(int ev)
        {
            if (ev != 0 && ev != 2) return;
            Approach(ev, (float)sim.R.t - 2);
            actGoAt = (float)sim.R.t;
            if (ev == 0) OrbitSfx.Play("supply", .82f);
        }
        void ActSprite(Texture2D t, Vector2 p, float size, bool flip, float a)
        {
            if (t == null || a <= 0.01f) return;
            var g = SimGui(p); float s = Mathf.Abs(SimGui(p + new Vector2(size, 0)).x - g.x);
            GUI.color = new Color(1, 1, 1, a);
            GUI.DrawTextureWithTexCoords(new Rect(g.x - s / 2, g.y - s / 2, s, s), t, flip ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1));
            GUI.color = Color.white;
        }
        void EventActors()
        {
            var R = sim.R;
            if (R.over) return;
            if (!actTexTried) { actTexTried = true; tShuttle = Resources.Load<Texture2D>("event/ev_shuttle"); tWreck = Resources.Load<Texture2D>("event/ev_wreck"); }
            foreach (var d in R.junk)
            {
                if (d.dead || !(d.cargoCache || d.fuelDrop)) continue;
                var center = SimGui(new Vector2((float)d.x,(float)d.y));
                float span = (d.cargoCache ? 45 : 33) * game.PixS / scale;
                var col = d.cargoCache ? new Color(1,.79f,.24f) : new Color(.38f,1,.76f);
                for (int j = 0; j < 4; j++)
                {
                    float x = center.x + (j % 2 == 0 ? -span : span - 8), y = center.y + (j < 2 ? -span : span);
                    CastBox(new Rect(x,y,8,2),col);
                    CastBox(new Rect(x + (j%2==0?0:6), y + (j<2?0:-6),2,8),col);
                }
                if (d.cargoCache)
                {
                    CastBox(new Rect(center.x-21,center.y+span+4,42,6),new Color(.14f,.09f,.05f));
                    CastBox(new Rect(center.x-20,center.y+span+5,40*d.hp/(float)d.max,4),col);
                }
            }
            bool first = R.ev1Warn && R.ev1T >= 0;
            int wev = first ? R.ev1 : R.ev2Warn && R.ev2T >= 0 ? R.ev2 : -1;
            if ((wev == 0 || wev == 2) && (actorRun != R || actEv != wev || actGoAt >= 0)) Approach(wev,(float)(first ? R.ev1T : R.ev2T) - 2);
            if (actorRun != R) return;
            float now = (float)R.t, tw = now - actWarnAt, tg = now - actGoAt;
            bool going = actGoAt >= 0;
            if (actEv == 0)
            {
                if (going && tg >= 1.35f) return;
                float unit = (float)sim.DeliveryUnit;
                float age = going ? tg : Mathf.Min(0,tw-2);
                float u = Mathf.Max(0,age);
                // Cargo bay and tank share the exact world anchor at release.
                var pos = actPos + unit * new Vector2(46 * age + (age < 0 ? -77 : 108)*age*age, -23 - 58*u*u);
                float alpha = Mathf.Clamp01(tw*3) * (1-Mathf.Clamp01((age-.94f)/.41f));
                ActSprite(tShuttle,pos,70*unit,false,alpha);
                if (Event.current.type == EventType.Repaint)
                {
                    game.ThrustAt(pos,new Vector2(1,-u*.48f),70*unit);
                    var bay = SimGui(pos+Vector2.up*unit*21);
                    CastBox(new Rect(bay.x-7,bay.y-2,14,3),new Color(.25f,1,.73f,alpha));
                    if (!going)
                    {
                        CastBox(new Rect(bay.x-6,bay.y+1,12,10),new Color(.09f,.16f,.2f,alpha));
                        CastBox(new Rect(bay.x-4,bay.y+2,8,7),new Color(.36f,.98f,.74f,alpha));
                    }
                }
            }
            else if (actEv == 2)
            {   // 🌪 부서진 화물선이 왼쪽 끝에서 흔들리며 고철을 쏟는다 (폭풍 40개 · 약 5초)
                float life = going ? 5.5f - tg : 99, a = Mathf.Clamp01(tw / 0.4f) * Mathf.Clamp01(life / 0.6f);
                if (a > 0 && (!going || tg < 5.5f))
                {
                    float shake = going ? 3f : 1.2f;
                    var p = new Vector2(36 + Mathf.Sin(now * 31) * shake, actPos.y + Mathf.Sin(now * 23) * shake);
                    ActSprite(tWreck, p, 118, false, a);
                }
            }
        }

        void Effects()
        {
            EventActors();                                                    // 🎬 10-10 사건 그림
            if (game.edgeGlow > 0.01f && !reduceMotion) { EdgeShade(new Rect(0, 0, vw, RefH), new Color(1f, 0.76f, 0.3f, game.edgeGlow * 0.2f), 100); }   // 사각 가장자리 띠 (둥근 비네트 대신 11-22)
            if (!sim.R.over && sim.Lv("e_brink") > 0 && sim.R.fuel > 0 && sim.R.fuel <= 2 + sim.Lv("e_brink") && !reduceMotion) Frame(new Rect(1, 1, vw - 2, RefH - 2), new Color(1f, 0.8f, 0.25f, 0.5f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f)), 1);
            if (game.flash > 0.01f) { GUI.color = new Color(1f, 0.97f, 0.9f, game.flash * 0.3f * SweepGame.FlashMul); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); }   // 흰 번쩍임 0.7 → 0.3 (블룸이 있어 화면이 하얗게 날아갔다)
            GUI.color = Color.white;
            var R = sim.R;
            if (game.kessText != null) { if(sim.GateJunk==null)Big(game.kessText + " ×" + R.chain, game.kessT, game.kessText == Loc.T("케슬러!") ? 30 : 36, new Color(1f, 0.6f, 0.3f)); game.kessText = null; }   // 케슬러 단계도 같은 통로 (정돈 6)
            if (cBigT > 0 && !R.over)
            {   // 🔠 가운데 큰 글자 — 한 번에 하나 (09-26 정돈 규칙 ①)
                cBigT -= UiDt;
                chainSt.fontSize = cBigSize; chainSt.normal.textColor = new Color(cBigC.r, cBigC.g, cBigC.b, Mathf.Min(1, cBigT * 2.5f));
                Lbl(new Rect(vw / 2 - 300, sim.GateJunk == null && R.hazards.Count == 0 ? 92 : RefH - 122, 600, 56), cBigTxt, chainSt);
            }
            if (bannerT > 0 && banner != null && !sim.R.over && sim.GateJunk!=null && sim.Boss.phase==0)
                FlightLine(banner, new Color(1,.83f,.67f), 61);
        }

        /// <summary>출동 중에도 「창으로 내다본다」 — 가장자리에 옅은 선체와 창틀 모서리 (사장님 09-23)</summary>
        // 🔴 화성 모래 폭풍 — 22초마다 5초쯤 붉은 먼지가 화면을 덮는다 (화면만, 규칙은 그대로)
        void Storm()
        {
            var o = SweepSim.Orbits[sim.S.orbit];
            if (!o.storm || sim.R.clean) return;
            float ph = (float)(sim.R.t % 22.0);
            float a = ph < 14 ? 0 : ph < 15.5f ? (ph - 14) / 1.5f : ph < 19.5f ? 1 : ph < 21 ? 1 - (ph - 19.5f) / 1.5f : 0;
            if (a <= 0) return;
            // 옅은 붉은 먼지 + 가장자리 짙게 + 빠르게 스치는 모래 줄기 (도트 줄) — 전체 덮기(0.42)는 너무 탁했다
            GUI.color = new Color(0.72f, 0.36f, 0.2f, 0.14f * a); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white);
            EdgeShade(new Rect(0, 0, vw, RefH), new Color(0.75f, 0.35f, 0.15f, 0.5f * a), 120, 10);   // 가장자리 짙게 = 사각 띠
            for (int i = 0; i < 70; i++)
            {
                float sp = 500 + (i * 53 % 7) * 90, y = (i * 97 % 540) + 30, x = Mathf.Repeat(Time.time * sp + i * 211, vw + 300) - 150, len = 30 + (i * 31 % 5) * 22;
                GUI.color = new Color(1f, 0.72f - (i % 3) * 0.08f, 0.45f, (0.25f + (i % 4) * 0.1f) * a); GUI.DrawTexture(new Rect(x, y, len, i % 5 == 0 ? 3 : 2), white);
            }
            GUI.color = Color.white;
            if (ph > 14 && ph < 19.5f) Lbl(new Rect(0, 40, vw, 26), Loc.T("<size=18><color=#ffb080><b>모래 폭풍</b></color></size>  <size=13><color=#ffd0b0>값 ×1.5 · 잔해가 몰려옴</color></size>"), center);
        }

        // 🚀 출발 1.3초 — 조종실 선체가 커지며 밖으로 날아가고, 별 줄기가 쏟아지고, 행성 이름이 뜬다 (사장님 「출발 후가 2% 빠진 느낌」)
        void Launch()
        {
            float k = 1 - Mathf.Clamp01(launchT / LaunchLen);                 // 0 → 1
            var ctr = new Vector2(vw / 2, 300);
            // 별 줄기 — 가운데서 바깥으로
            for (int i = 0; i < (reduceMotion ? 0 : 36); i++)
            {
                float ang = i * 2.39996f, spd = 0.55f + (i * 37 % 11) * 0.06f;
                var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float r0 = 30 + k * spd * 760, r1 = r0 + 20 + k * 220 * spd;
                Line(ctr + dir * r0, ctr + dir * r1, new Color(.85f, .9f, 1f, (flashLv > 0 ? .16f : .42f) * Mathf.Sin(k * Mathf.PI)), 1f + (i % 3) * .3f);
            }
            // 조종실 선체가 커지며 날아간다 (처음 0.55초)
            if (hullTex != null && k < 0.55f)
            {
                float a = 1 - Mathf.SmoothStep(0, 1, k / .55f), sc = reduceMotion ? 1 : 1 + Mathf.SmoothStep(0, 1, k / .55f) * 1.6f;
                var m = GUI.matrix;
                GUIUtility.ScaleAroundPivot(new Vector2(sc, sc), new Vector2(ox + 480, 190));
                GUI.color = new Color(1, 1, 1, a); GUI.DrawTexture(new Rect(ox, 0, 960, 600), hullTex); GUI.color = Color.white;
                GUI.matrix = m;
            }
            // 도착 제목
            float ta = Mathf.Clamp01((k - 0.25f) / 0.2f) * Mathf.Clamp01((1 - k) / 0.2f + 0.35f);
            if (ta > 0)
            {
                var o = SweepSim.Orbits[sim.S.orbit];
                float dy = reduceMotion ? 0 : (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((k - .25f) / .25f))) * 10;
                title.fontSize = 38;
                for (int i = 0; i < 16; i++)
                {   // 제목 뒤 옅은 띠 — 가운데 진하고 양끝 옅게 (궤도 잔해 위에서 글자가 묻혔다)
                    float kk = Mathf.Abs(i - 7.5f) / 7.5f;
                    GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.55f * ta * (1 - kk * kk));
                    GUI.DrawTexture(new Rect(vw / 2 - 360 + i * 45, 146 + dy, 46, 86), white);
                }
                GUI.color = new Color(1, 1, 1, ta);
                Lbl(new Rect(0, 150 + dy, vw, 50), "<color=#ffdf95>" + (sim.R.clean ? Loc.T("청산 출동") : o.name + Loc.T(" 궤도")) + "</color>", title);
                var c = sim.CurContract;
                title.fontSize = 16;
                Lbl(new Rect(0, 200 + dy, vw, 26), GateCount() + Loc.T(" · 연료 ") + Mathf.RoundToInt((float)sim.R.max) + (c != null && !sim.R.clean ? Loc.T(" · 의뢰: ") + c.Value.text : ""), title);
                GUI.color = Color.white; title.fontSize = 18;
            }
        }

        void WindowEdge()
        {
            EdgeShade(new Rect(0, 0, vw, RefH), new Color(0.03f, 0.05f, 0.08f, 0.3f), 110, 10);   // 창 가장자리 사각 어둠 (둥근 비네트 대신 11-22)
            GUI.color = new Color(0.16f, 0.23f, 0.32f, 0.5f);
            float t2 = 3, L = 44;
            GUI.DrawTexture(new Rect(0, 0, vw, t2), white); GUI.DrawTexture(new Rect(0, RefH - t2, vw, t2), white);
            GUI.DrawTexture(new Rect(0, 0, t2, RefH), white); GUI.DrawTexture(new Rect(vw - t2, 0, t2, RefH), white);
            GUI.color = new Color(0.25f, 0.34f, 0.46f, 0.8f);
            foreach (var c in new[] { new Vector2(0, 0), new Vector2(vw - L, 0), new Vector2(0, RefH - 6), new Vector2(vw - L, RefH - 6) })
            { GUI.DrawTexture(new Rect(c.x, c.y, L, 6), white); }
            foreach (var c in new[] { new Vector2(0, 0), new Vector2(vw - 6, 0), new Vector2(0, RefH - L), new Vector2(vw - 6, RefH - L) })
            { GUI.DrawTexture(new Rect(c.x, c.y, 6, L), white); }
            GUI.color = Color.white;
        }

        // 📣 알림줄 — 왼쪽 위 의뢰 카드 아래, 한 줄씩 (정돈 2)
        void Notices()
        {
            if (Event.current.type != EventType.Repaint) return;
            float y = 102;
            foreach (var q in game.notices)
            {
                float a = Mathf.Clamp01(q.t / 0.12f) * Mathf.Clamp01((2.8f - q.t) / 0.5f), sx = (1 - Mathf.Clamp01(q.t / 0.15f)) * -30;
                if (q.displayCount != q.n || q.displayStyle != label)
                {
                    string text = q.text + (q.n > 1 ? "  ×" + q.n : "");
                    q.displayWidth = label.CalcSize(new GUIContent("<size=13><b>" + text + "</b></size>")).x + 22;
                    q.displayText = "<size=13><b><color=#" + ColorUtility.ToHtmlStringRGB(q.c) + ">" + text + "</color></b></size>";
                    q.displayCount = q.n;
                    q.displayStyle = label;
                }
                float w = q.displayWidth;
                var r = new Rect(12 + sx, y, w, 22);
                GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.8f * a); GUI.DrawTexture(r, white);
                GUI.color = new Color(q.c.r, q.c.g, q.c.b, a); GUI.DrawTexture(new Rect(r.x, r.y, 3, r.height), white);
                GUI.color = new Color(1, 1, 1, a); Lbl(new Rect(r.x + 10, r.y + 1, w, 20), q.displayText, label);
                y += 25;
            }
            GUI.color = Color.white;
        }

        void Pops()
        {
            if (Event.current.type != EventType.Repaint) return;
            foreach (var p in game.pops)
            {
                Vector3 sp = game.WorldToScreen(game.PxToWorld(p.px.x, p.px.y));
                var c = p.c; c.a = 1 - p.age * p.age;
                pop.normal.textColor = c; pop.fontSize = Mathf.RoundToInt(p.size);
                float height = Mathf.Max(24, pop.fontSize + 10);
                var viewport=game.ViewRect;
                if(!viewport.Contains(new Vector2(sp.x,sp.y)))continue;
                float w=Mathf.Max(240,Mathf.Ceil(pop.CalcSize(new GUIContent(p.text)).x)+8);
                float left=viewport.xMin/scale+5,right=viewport.xMax/scale-5;
                float x=Mathf.Clamp(sp.x/scale-w*.5f,left,right-w);
                float y=(Screen.height-sp.y)/scale-oy-height*.5f;
                Lbl(new Rect(x,y,w,height),p.text,pop);
            }
        }

        // ───────────────────────────────── 출동 중 위 띠

        void RunStatusHeader()
        {
            var r = sim.R;
            // Soft backing keeps the playfield visible between instruments.
            CastBox(new Rect(0,0,vw,55),new Color(.015f,.035f,.058f,.43f));
            var cashPanel=new Rect(9,6,201,44);
            var gold=new Color(1,.75f,.31f);
            FlightPanel(cashPanel,gold);
            ResourceGlyph(19,18,false,gold);
            Lbl(new Rect(47,8,152,16),"<size=11><color=#b2c8d3>"+UiText("보유 금액","BALANCE")+"</color></size>",label);
            if(sim.RecordBonus>0)
                Lbl(new Rect(46,8,154,16),Fit(UiText("기록 +","Bonus +")+Mathf.RoundToInt((float)sim.RecordBonus*100)+"%",11,88,cost,9),cost);
            Lbl(new Rect(43,23,157,24),Fit(KNum.Fmt(shown),19,155,cost,14),cost);
            CreditScreen=new Vector2(130*scale,Screen.height-(30+oy)*scale);
            if (sim.GateJunk == null && !game.LateGateDie)
            {
                float midW=vw-810;
                string stage = r.launchGate != null && r.launchGate.dead ? UiText("보스 격파","BOSS DOWN") : r.clean ? GateCount() + " " + Mathf.Min(100, Mathf.FloorToInt(100f * r.cleanKills / Mathf.Max(1, r.cleanGoal))) + "%"
                    : sim.M.endless ? GateCount() + " " + sim.M.depth : GateCount();
                Lbl(new Rect(405, 4, midW, 22), Fit(SweepSim.Orbits[sim.S.orbit].name, 16, midW, center, 12), center);
                string col = sim.GateUp && sim.S.gateRuns <= 1 ? "#ff9b8f" : "#ffdf95";
                Lbl(new Rect(405, 27, midW, 23), "<color=" + col + ">" + Fit(stage, 16, midW, center, 12) + "</color>", center);
            }
            float fuelX = vw - 253, fuelW = 171;
            float fraction = Mathf.Clamp01((float)(r.fuel / System.Math.Max(.01, r.max)));
            bool low = fraction <= .2f;
            var damage = sim.Boss;
            double lossAmount = damage.lastFuelDamage;
            float damageAge = (float)(r.t - damage.fuelDamageAt);
            bool showDamage = lossAmount > 0 && damageAge >= 0 && damageAge < 1.1f;
            bool alarm=low || showDamage && damageAge<.24f;
            Color fuelTint=alarm?new Color(1,.34f,.28f):new Color(.42f,.84f,1);
            FlightPanel(new Rect(vw-291,6,219,44),fuelTint);
            ResourceGlyph(vw-281,18,true,fuelTint);
            Lbl(new Rect(fuelX, 7, fuelW, 22), low && !showDamage ? UiText("<color=#ff9b8f>연료 부족</color>", "<color=#ff9b8f>Low fuel</color>") : Loc.T("연료"), label);
            Lbl(new Rect(fuelX, 7, fuelW, 22), Mathf.CeilToInt(fraction * 100) + "%", cost);
            CastBox(new Rect(fuelX,32,fuelW,10),new Color(.13f,.19f,.25f));
            CastBox(new Rect(fuelX,32,fuelW*fraction,10),fuelTint);
            CastBox(new Rect(fuelX,32,fuelW*fraction,2),new Color(1,1,1,.27f));
            for(int i=1;i<10;i++)CastBox(new Rect(fuelX+Mathf.Round(fuelW*i/10),32,2,10),new Color(.025f,.06f,.10f,.78f));
            if (showDamage)
            {
                float lost = Mathf.Clamp01((float)(lossAmount / System.Math.Max(.01, r.max)));
                // Hold the lost segment briefly, then drain it into the current fuel level.
                float trail = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.18f, .8f, damageAge));
                GUI.color = new Color(1f, .34f, .27f, .9f);
                GUI.DrawTexture(new Rect(fuelX + fuelW * fraction, 32, fuelW * Mathf.Min(lost * trail, 1 - fraction), 10), white);
                Frame(new Rect(fuelX - 1, 31, fuelW + 2, 12), new Color(1f, .55f, .43f, Mathf.Clamp01(1 - damageAge / .45f)), 1);
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01((1.1f - damageAge) / .25f));
                string cause=UiText("피격","Hit");
                switch(damage.kind)
                {
                    case BossPatternKind.Thunder: cause=UiText("낙뢰","Bolt");break;
                    case BossPatternKind.CometFall: cause=UiText("혜성","Comet");break;
                    case BossPatternKind.IceFall: cause=UiText("얼음","Ice");break;
                    case BossPatternKind.SolarBurst: cause=UiText("폭발","Flare");break;
                    case BossPatternKind.RiftTear: cause=UiText("균열","Rift");break;
                }
                string loss = cause+" −"+(lost * 100).ToString("0.#") + "%";
                Lbl(new Rect(fuelX + 40, 7, fuelW - 84, 22), "<size=12><color=#ff9b8f>" + loss + "</color></size>", label);
                GUI.color = Color.white;
            }
            if (!sim.GateUp && launchT <= 0)
            {
                if (bannerT>0 && banner!=null)
                    FlightLine(banner,bannerKind==-1 ? SweepGame.Amber2 : new Color(1,.77f,.63f),61);
                else if (r.t < 3.6) FlightLine(RunGoal(),new Color(.77f,.85f,.9f),61);
            }
        }

        void DrawChainMeter(int count,int tier,float alpha)
        {
            var cg=new Rect(218,6,124,44);
            bool paid=game.ChainPaymentAlpha>0;
            float intensity=Mathf.Max(alpha,game.ChainPaymentAlpha);
            GUI.color=new Color(.05f,.06f,.09f,.85f*intensity);
            GUI.DrawTexture(cg,white);
            Frame(cg,new Color(1,.76f,.35f,(paid?.74f:.25f+.5f*Mathf.Clamp01(chainPopT))*intensity),1);
            GUI.color=new Color(1,1,1,intensity);
            Lbl(new Rect(cg.x+8,cg.y+4,53,18),"<size=11><color=#cad7e5>"+UiText("연쇄","Chain")+"</color></size>",label);
            string value=Fit(count.ToString(),17+tier,66,cost,12);
            Lbl(new Rect(cg.x+46,cg.y+1,70,26),"<b><color=#ffdf95>"+value+"</color></b>",cost);
            string detail=paid ? game.ChainPayment : UiText("최고 ","Best ")+Mathf.Max(sim.R.chainBest,sim.M.bestChain);
            string tint=paid?"#ffdc69":"#cad7e5";
            Lbl(new Rect(cg.x+8,cg.y+23,108,17),"<color="+tint+">"+Fit(detail,paid?13:10,106,cost)+"</color>",cost);
            GUI.color=Color.white;
        }

        void RunHud()
        {
            // The Auto button still needs layout, mouse and keyboard events.
            if (Event.current.type != EventType.Repaint)
            {
                AutoSwitch();
                return;
            }
            var S = sim.S; var R = sim.R;
            RunStatusHeader();
            if (!R.over && R.chain >= 10 && R.chainT > 0)
            {
                int tier = R.chain >= 200 ? 4 : R.chain >= 80 ? 3 : R.chain >= 30 ? 2 : 1;
                // 200 넘으면 큰 글자는 200 · 500 · 1000 · 2000 · 5000 … 넘을 때만 1.5초 — 그 사이엔 위쪽 작은 계수기 (09-24: 콤보가 판 내내 가운데를 덮었다)
                int ms = 0; for (long m = 100; m <= R.chain; m = m.ToString()[0] == '1' ? m * 5 / 2 : m * 2) ms++;   // 100 · 250 · 500 · 1000 · 2500 …
                if (ms > chainHund) { chainHund = ms; chainPopT = 1.1f; if(sim.GateJunk==null)Big(Loc.T("연쇄 ") + R.chain + "!", 1.1f, 38, new Color(1f, 0.87f, 0.58f)); }   // 가운데는 고비를 넘을 때만 — 평소엔 오른쪽 위 계기 (09-26 정돈 1)
                if (tier > chainTierSeen) { chainTierSeen = tier; chainPopT = Mathf.Max(chainPopT, 0.6f); }
                chainPopT -= UiDt;
                DrawChainMeter(R.chain,tier,Mathf.Min(1,(float)R.chainT*3));
            }
            else {
                chainHund=0;chainTierSeen=0;
                if(game.ChainPaymentAlpha>0)DrawChainMeter(game.PaidChain,1,game.ChainPaymentAlpha);
            }

            // 🛰 관문 체력 — 위 가운데 (09-26)
            {
                var gj = sim.GateJunk;
                if (gj == null || sim.GateUp) BossBar();                       // 👾 11-10 풀린 관문은 위 가운데 큰 HP 바 (관문 위 작은 막대는 뺐다)
                else
                {   // 🛡 방어막 — 관문 둘레에 푸른 막 · 막대 대신 자물쇠 (09-27)
                    Vector3 gw = game.PxToWorld(gj.x, gj.y), gsp = game.WorldToScreen(gw);    // 🛰 관문 바로 위에 따라다닌다 (09-26 — 위 가운데 막대가 화면을 가렸다)
                    float gx = gsp.x / scale, gy = (Screen.height - gsp.y) / scale - oy;
                    float gRing = Mathf.Max(24, Mathf.Abs(game.WorldToScreen(gw + new Vector3(game.GateVisHalf, 0, 0)).x - gsp.x) / scale * 1.26f);   // 🗺 11-25 막 반지름 = 관문 그림 크기 따라 (전: 80 고정 · 작은 맵 관문은 작다)
                    float sp = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f);
                    // 🛡 11-27 V3 둥근 푸른 막(채움 · 고리)은 뺐다 — 게임 화면이 육각 테두리로 그린다 (SweepGameVfxC.ShieldHex)
                    const float gH = 42; float gTop = gy - gRing - 6 - gH;              // 11-25 이름표는 막 바깥 위 · 두 줄 높이 (전엔 막과 겹쳐 둘째 줄이 잘렸다 · 10-10 옛 코드 두 줄 42)
                    if (gTop < 60) gTop = gy + gRing + 6;                                // 관문이 화면 위쪽이면 막 아래로
                    var gr = new Rect(Mathf.Clamp(gx - 110, 8, vw - 228), Mathf.Clamp(gTop, 60, RefH - 120), 220, gH);
                    float ga = GateTagAlpha(gr) * (1f - 0.85f * game.ShieldFlashK);   // 🛡 11-27 맞은 변 반짝 동안 이름표를 옅게                                       // 11-10 사장님 「글 상자에 마우스가 가까이 가면 반투명하게」 — 조준점이 다가오면 밑의 잔해가 보이게
                    GUI.color = new Color(0.05f, 0.04f, 0.04f, 0.92f * ga); GUI.DrawTexture(gr, white); Frame(gr, new Color(1f, 0.6f, 0.4f, 0.8f * ga), 1);
                    GUI.color = new Color(1, 1, 1, ga);
                    string g1 = Fit("<color=#ffb36b>🛰 " + sim.GateName + "</color>", 11, gr.width - 16, label, 8), g2 = GateCount();
                    Lbl(new Rect(gr.x + 8, gr.y + 2, gr.width - 16, 20), g1, label);
                    Lbl(new Rect(gr.x + 8, gr.y + 20, gr.width - 16, 20), g2, label);
                    GUI.color = Color.white;
                }
            }
            // 💰 이번 판 계산대 — 계기판 위, 포구 오른쪽. 금화가 여기로 날아와 한 숫자로 (시안 DbsvFEEy1K5ddbZsM61B2y)
            {
                var tr = new Rect(vw - 312, RefH - 50, 170, 38);                      // 🟩 계기판 속 액정 (09-24 10 · 28번)
                TallyScreen = new Vector2(tr.center.x * scale, Screen.height - (tr.center.y + oy) * scale);
                float pu = game.tallyPulse;
                Lcd(tr, pu);
                Lbl(new Rect(tr.x + 8, tr.y, tr.width, 18), Loc.T("<size=10><color=#5fa37d>이번 판</color></size>"), label);
                Lbl(new Rect(tr.x, tr.y + 14, tr.width - 8, 24), "<size=" + (15 + Mathf.RoundToInt(pu * 3)) + "><b><color=#ffc35a>" + (game.runTally > 0 ? "+" + KNum.Fmt(game.runTally) : "—") + "</color></b></size>", cost);
            }
            if (R.holding)
            {
                float k = Mathf.Clamp01((float)R.packed.Count / Mathf.Max(1, sim.Cap));
                GUI.DrawTexture(new Rect(vw - 197, 64, 182, 8), texBar);
                GUI.color = k > 0.8f ? SweepGame.Red : SweepGame.Violet; GUI.DrawTexture(new Rect(vw - 197, 64, 182 * k, 8), white); GUI.color = Color.white;
                Lbl(new Rect(vw - 231, 74, 217, 18), Loc.T("압축 ") + R.packed.Count + Loc.T(" / 붕괴 ") + sim.Cap, cost);
            }
            AutoSwitch();
            var c = sim.CurContract;
            if (c != null && !R.clean)
            {   // 📋 의뢰 카드 — 왼쪽 위 돈 아래, 막대 · 성공하면 초록 번쩍 (09-24 사장님 8번 「있는 줄도 몰랐다」)
                int pr = sim.ContractProgress(R); bool ok = pr >= c.Value.target;
                if (R != cardRun) { cardRun = R; cardOk = false; }
                if (ok && !cardOk) { cardOk = true; cardFlash = 1.6f; OrbitSfx.Play("buy", 0.9f); OrbitSfx.Play("coin", 0.6f); }
                cardFlash = Mathf.Max(0, cardFlash - UiDt);
                float big2 = Mathf.Clamp01(1 - ((float)R.t - 3f) / 0.6f);                     // 출발 3초는 크게
                var cr = new Rect(12, 72, 262 + 60 * big2, 44 + 6 * big2);
                GUI.color = ok ? new Color(0.06f, 0.16f, 0.1f, 0.92f) : new Color(0.05f, 0.06f, 0.09f, 0.88f); GUI.DrawTexture(cr, white);
                Frame(cr, ok ? new Color(0.44f, 0.81f, 0.59f, 0.6f + 0.4f * cardFlash) : new Color(0.95f, 0.76f, 0.31f, 0.35f + 0.5f * big2), 1 + cardFlash * 2);
                GUI.color = Color.white;
                int pct = 25 + 10 * sim.Lv("e_quest");
                Lbl(new Rect(cr.x + 8, cr.y + 3, cr.width - 16, 18), "<size=" + (12 + Mathf.RoundToInt(3 * big2)) + Loc.T("><color=#ffdf95><b>의뢰</b></color>  ") + c.Value.text + "</size>", label);
                Lbl(new Rect(cr.x + 8, cr.y + 3, cr.width - 16, 18), "<size=11>" + (ok ? Loc.T("<color=#6fcf97><b>성공! 판 수입 +") + pct + "%</b></color>" : Loc.T("<color=#8a93a3>성공하면 +") + pct + "%</color>") + "</size>", cost);
                var pb = new Rect(cr.x + 62, cr.yMax - 14, cr.width - 70, 6);
                GUI.DrawTexture(pb, texBar); GUI.color = ok ? new Color(0.44f, 0.81f, 0.59f) : SweepGame.Amber;
                GUI.DrawTexture(new Rect(pb.x, pb.y, pb.width * Mathf.Clamp01((float)pr / Mathf.Max(1, c.Value.target)), pb.height), white); GUI.color = Color.white;
                Lbl(new Rect(cr.x + 8, pb.y - 11, 52, 20), "<size=10><color=#c8d0dc>" + Mathf.Min(pr, c.Value.target) + " / " + c.Value.target + "</color></size>", label);
            }
            if (game.timeScale > 1) Lbl(new Rect(vw - 120, RefH - 46, 106, 18), Loc.T("시험 속도 ×3"), cost);
        }

        // 🎯 AUTO — 연료 옆 단추 · 키보드 A. 켜지면 화면 가운데에 「AUTO...」 (사장님 09-23)
        public bool overAuto;
        void FlightPanel(Rect r,Color tint)
        {
            CastBox(r,new Color(.025f,.058f,.092f,.75f));
            Frame(r,new Color(tint.r,tint.g,tint.b,.34f),1);
            CastBox(new Rect(r.x,r.y+7,2,r.height-14),tint);
        }

        void ResourceGlyph(float x,float y,bool fuel,Color tint)
        {
            // 10 x 10 panel pictograms, aligned with the cockpit's two-pixel strokes.
            void P(int i,int j,int w,int h) => CastBox(new Rect(x+i*2,y+j*2,w*2,h*2),tint);
            if(fuel)
            {
                P(3,0,4,1);P(2,1,1,8);P(7,1,1,8);P(3,9,4,1);P(3,3,4,1);P(4,6,2,2);
            }
            else
            {
                P(2,1,6,1);P(1,2,1,6);P(8,2,1,6);P(2,8,6,1);
                P(3,3,4,1);P(3,4,1,2);P(3,6,4,1);
            }
        }

        Rect FlightAutoRect => new Rect(vw-401,7,101,42);
        public bool OverAutoAt(Vector2 screen)
        {
            if(!sim.AutoUnlocked || scale<=0 || sim.R.over)return false;
            return FlightAutoRect.Contains(new Vector2(screen.x/scale,(Screen.height-screen.y)/scale-oy));
        }
        void AutoSwitch()
        {
            if(!sim.AutoUnlocked){overAuto=false;return;}
            var r=FlightAutoRect;
            overAuto=r.Contains(Event.current.mousePosition);
            if(Bt(r,GUIContent.none,GUIStyle.none))game.ToggleAuto();
            if(Event.current.type!=EventType.Repaint)return;
            bool on=game.autoMode,manual=on&&sim.MouseHeld;
            Color tint=on?new Color(.29f,.94f,.83f):new Color(.57f,.68f,.77f);
            FlightPanel(r,tint);
            if(overAuto)Frame(r,tint,2);
            Lbl(new Rect(r.x+9,r.y+3,55,18),on?"<size=13><b><color=#7bffe5>AUTO</color></b></size>":"<size=13>AUTO</size>",label);
            Lbl(new Rect(r.x+9,r.y+21,80,17),"<size=11>"+(manual?UiText("직접 조작","MANUAL"):on?"ON":"OFF")+"</size>",label);
            var toggle=new Rect(r.xMax-38,r.y+7,29,12);
            CastBox(toggle,new Color(tint.r,tint.g,tint.b,on?.42f:.18f));
            CastBox(new Rect(toggle.x+(on?17:2),toggle.y+2,10,8),tint);
            Lbl(new Rect(r.xMax-35,r.y+21,27,17),"<size=10><color=#8faec2>[A]</color></size>",cost);
            if(!on||manual||launchT>0||settingsOpen||sim.R.fuel<=0)return;

            // During a manual counter, keep the centre clear for the vault, vortex or glyph.
            if(sim.SignatureActive)
            {
                bool respond=sim.Boss.phase<=2;
                float left=vw*.5f-(respond?PressureWidth*.5f:240);
                float width=respond?164:62;
                var tag=new Rect(left-width-8,60,width,26);
                CastBox(tag,new Color(.012f,.05f,.07f,.9f));
                Frame(tag,new Color(tint.r,tint.g,tint.b,.5f),1);
                string hint=respond?UiText(" · 눌러서 직접 조준"," · Hold to aim"):"";
                Lbl(tag,"<size=13><color=#a9fff0><b>AUTO</b>"+hint+"</color></size>",center);
                return;
            }

            // No control surface in the playfield. A faint stencil stays on the centre glass.
            float x=vw*.5f,y=RefH*.5f;
            bool busy=sim.Boss.phase>0 || sim.R.holding;
            float a=busy?.58f:.81f;
            var stamp=new Rect(x-31,y-11,62,22);
            CastBox(stamp,new Color(.012f,.05f,.07f,a*.8f));
            for(int side=-1;side<=1;side+=2)
            {
                var ink=new Color(tint.r,tint.g,tint.b,a);
                CastBox(new Rect(x+side*30-1,y-7,2,14),ink);
                for(int j=-1;j<=1;j+=2)CastBox(new Rect(x+side*28-3,y+j*7-1,6,2),ink);
            }
            GUI.color=new Color(1,1,1,busy?.83f:1);
            Lbl(stamp,"<size=14><color=#a9fff0><b>AUTO</b></color></size>",center);
            GUI.color=Color.white;
        }

        void Lcd(Rect r, float glow)                                            // 🟩 계기판 액정 — 어두운 초록 · 안쪽 그림자
        {
            GUI.color = new Color(0.02f, 0.03f, 0.03f, 0.95f); GUI.DrawTexture(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), white);
            GUI.color = new Color(0.035f, 0.09f, 0.06f, 0.97f); GUI.DrawTexture(r, white);
            GUI.color = new Color(0.44f, 0.81f, 0.59f, 0.06f); for (float yy = r.y + 2; yy < r.yMax; yy += 3) GUI.DrawTexture(new Rect(r.x, yy, r.width, 1), white);
            Frame(r, Color.Lerp(new Color(0.16f, 0.26f, 0.2f), new Color(1f, 0.76f, 0.35f), glow), 1); GUI.color = Color.white;
        }

        public static bool CastReq;
        public bool overSkill;
        void SkillSlot(SweepRun R)
        {
            var r = new Rect(vw / 2 - 34, RefH - 92, 68, 68);
            overSkill = r.Contains(Event.current.mousePosition);
            bool ready = R.shots > 0 && !R.holding;
            GUI.color = new Color(0.05f, 0.05f, 0.08f, 0.9f); GUI.DrawTexture(r, white);
            if (R.shots < R.maxShots && !R.clean) Lbl(new Rect(r.x - 20, r.yMax + 1, r.width + 40, 16), Loc.T("<size=9><color=#8a7fb0>공격 ") + (sim.HoleChance * 100).ToString("0.#") + "%</color></size>", center);   // 확률로 찬다
            if (R.holding)
            {
                float k = 1 - Mathf.Clamp01((float)(R.holdT / SweepSim.HoleDur));
                GUI.color = SweepGame.Violet; GUI.DrawTexture(new Rect(r.x, r.yMax - 4, r.width * k, 4), white);
            }
            GUI.color = ready ? new Color(0.85f, 0.78f, 1f) : new Color(0.35f, 0.33f, 0.42f);
            DrawIcon(new Rect(r.x + 12, r.y + 10, 44, 44), "b_n");
            GUI.color = Color.white;
            Frame(r, ready ? SweepGame.Violet : new Color(0.22f, 0.21f, 0.26f), ready && overSkill ? 3 : 2);
            Lbl(new Rect(r.x + 4, r.y + 2, 30, 18), "<size=11>Q</size>", dim);
            Lbl(new Rect(r.xMax - 34, r.yMax - 20, 30, 18), "<size=12>" + R.shots + "</size>", cost);
            if (Bt(r, GUIContent.none, GUIStyle.none) && ready) CastReq = true;
        }

    }
}
