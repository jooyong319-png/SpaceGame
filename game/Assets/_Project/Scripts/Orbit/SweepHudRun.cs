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
        bool cBigEncore;
        /// <summary>가운데 큰 글자 한 줄 — 떠 있는 게 더 크거나 같으면 새 것은 버린다 (막 사라지는 중이면 바꾼다)</summary>
        public void Big(string t, float dur, int size, Color c) { if (cBigT > 0.35f && size < cBigSize) return; cBigEncore = false; cBigTxt = t; cBigT = dur; cBigSize = size; cBigC = c; }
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
            // HUD brackets draw above the world. Keep cargo and fuel markers behind
            // the incoming round, even when the cargo itself is completely hidden.
            Vector3 ShotDisc(BossPatternTarget shot)
            {
                if (shot?.junk == null || shot.junk.dead) return default;
                var pos = new Vector2((float)shot.x, (float)shot.y);
                var head = SimGui(pos);
                float radius = Mathf.Abs(SimGui(pos + Vector2.right * (float)shot.radius).x - head.x);
                return new Vector3(head.x, head.y, radius);
            }
            var boss = sim.Boss;
            bool missiles = boss.kind == BossPatternKind.Teleport || boss.kind == BossPatternKind.Replica;
            var leadDisc = ShotDisc(missiles && boss.targets.Count > 0 ? boss.targets[0] : boss.patrolShot);
            var trailingDisc = missiles && boss.targets.Count > 1 ? ShotDisc(boss.targets[1]) : default;
            static bool Overlaps(Vector3 disc, float x, float y, float w, float h)
            {
                if (disc.z <= 0) return false;
                float dx = disc.x - Mathf.Clamp(disc.x, x, x + w);
                float dy = disc.y - Mathf.Clamp(disc.y, y, y + h);
                return dx * dx + dy * dy < disc.z * disc.z;
            }
            bool BehindShot(float x, float y, float w, float h) =>
                Overlaps(leadDisc, x, y, w, h) || Overlaps(trailingDisc, x, y, w, h);
            foreach (var d in R.junk)
            {
                if (d.dead || !(d.cargoCache || d.fuelDrop)) continue;
                var center = SimGui(new Vector2((float)d.x,(float)d.y));
                float span = (d.cargoCache ? 45 : 33) * game.PixS / scale;
                var col = d.cargoCache ? new Color(1,.79f,.24f) : new Color(.38f,1,.76f);
                for (int j = 0; j < 4; j++)
                {
                    float x = center.x + (j % 2 == 0 ? -span : span - 8), y = center.y + (j < 2 ? -span : span);
                    if (BehindShot(x, y + (j < 2 ? 0 : -6), 8, 8)) continue;
                    CastBox(new Rect(x,y,8,2),col);
                    CastBox(new Rect(x + (j%2==0?0:6), y + (j<2?0:-6),2,8),col);
                }
                if (d.cargoCache && !BehindShot(center.x-21, center.y+span+4, 42, 6))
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
            if (!sim.R.over && sim.Lv("e_brink") > 0 && sim.R.fuel > 0 && sim.R.fuel <= 2 + sim.Lv("e_brink") && !reduceMotion) Frame(new Rect(1, 1, vw - 2, RefH - 2), new Color(1f, 0.8f, 0.25f, 0.5f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f)), 1);
            if (game.flash > 0.01f) { GUI.color = new Color(1f, 0.97f, 0.9f, game.flash * 0.3f * SweepGame.FlashMul); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); }   // 흰 번쩍임 0.7 → 0.3 (블룸이 있어 화면이 하얗게 날아갔다)
            GUI.color = Color.white;
            var R = sim.R;
            if (game.kessText != null) { if(sim.GateJunk==null)Big(game.kessText + " ×" + R.chain, game.kessT, game.kessText == Loc.T("케슬러!") ? 30 : 36, new Color(1f, 0.6f, 0.3f)); game.kessText = null; }   // 케슬러 단계도 같은 통로 (정돈 6)
            if (cBigT > 0 && !R.over)
            {   // 🔠 가운데 큰 글자 — 한 번에 하나 (09-26 정돈 규칙 ①)
                cBigT = cBigEncore ? Mathf.Max(0,EncoreTitleDuration-ChainAge) : cBigT-UiDt;
                if(!cBigEncore && Event.current.type==EventType.Repaint)
                {
                    var tint=GUI.color;
                    GUI.color=new Color(1,1,1,Mathf.Clamp01(cBigT*2.5f));
                    ReliefText(cBigTxt,vw*.5f,FlightCalloutY,cBigSize,Color.Lerp(cBigC,Color.white,.44f),
                        cBigC,new Color(.14f,.035f,.055f),reduceMotion?0:-3);
                    GUI.color=tint;
                }
            }
            if (bannerT > 0 && banner != null && !sim.R.over && sim.GateJunk!=null && sim.Boss.phase==0 &&
                !PatrolCallout && !sim.R.WarningActive && sim.Boss.shield<=0)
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
        }

        static string WeatherSeconds(double delta)
        {
            double seconds=System.Math.Abs(delta);
            return (delta<0?"−":"+")+(seconds<.05?"<0.1":seconds.ToString("0.0"))+UiText("초","s");
        }

        void WeatherFeedback(SweepRun r)
        {
            if(Event.current.type!=EventType.Repaint)return;
            float age=(float)(r.t-r.weatherEnd);
            float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.18f,1.55f,age));
            bool hit=r.WeatherHit;
            Color ink=hit?new Color(1,.29f,.22f):r.weatherStopped?CloneTeal:Steel;
            // Draw a brief impact at the sides of the glass. Keep the reticle clear.
            if(hit && age<.45f && !reduceMotion && SweepGame.FlashMul>0)
            {
                float pulse=Mathf.Pow(1-age/.45f,2)*Mathf.Clamp01(SweepGame.FlashMul);
                for(int i=0;i<5;i++)
                {
                    float x=i*6, y=54+i*18;
                    var edge=new Color(1,.1f,.05f,pulse*(i==0?.9f:.38f/i));
                    CastBox(new Rect(x,y,6,RefH-2*y),edge);
                    CastBox(new Rect(vw-x-6,y,6,RefH-2*y),edge);
                }
            }
            float kick=reduceMotion?0:Mathf.Clamp01(1-age/.18f);
            float cy=Mathf.Round(RefH*.625f+kick*7);
            string label=hit?UiText("피격","HIT"):r.weatherStopped?UiText("저지 성공","STOPPED"):UiText("피해 없음","NO DAMAGE");
            if(r.weatherFuel!=0)label+="   "+UiText("연료 ","FUEL ")+WeatherSeconds(r.weatherFuel);
            Color saved=GUI.color;
            GUI.color=new Color(1,1,1,fade);
            var shadow=new Color(.006f,.018f,.048f,.98f);
            int size=21+Mathf.RoundToInt(kick*4);
            float width=ReliefText(sim.WeatherName,vw*.5f,cy-21,14,Color.white,ink*.45f,shadow,0);
            width=Mathf.Max(width,ReliefText(label,vw*.5f,cy+4,size,Color.Lerp(ink,Color.white,.64f),ink,shadow,0));
            GUI.color=saved;
            ink.a=fade;
            for(int side=-1;side<=1;side+=2)
            {
                float x=Mathf.Round(vw*.5f+side*(width*.5f+10+kick*14));
                for(int i=0;i<5;i++)
                    CastBox(new Rect(x+side*2*Mathf.Abs(i-2),cy-6+4*i,4,4),ink);
            }
        }

        // Keep the banner and drifting numbers off the marked target.
        float WarningBannerY()
        {
            bool NearBanner(Junk q)
            {
                if(q==null||q.dead)return false;
                var pt=game.WorldToScreen(game.PxToWorld(q.x,q.y));
                return Mathf.Abs(pt.x/scale-vw*.5f)<198 && (Screen.height-pt.y)/scale-oy<130;
            }
            return NearBanner(sim.R.unstable)||NearBanner(sim.R.linkedThreat)?136:PatrolCallout?89:58;
        }

        void FlightWarning()
        {
            var r=sim.R;
            if(r.over||r.clean||launchT>0)return;
            float ph=(float)(r.t%22);
            bool active=r.WarningActive;
            float y=active?WarningBannerY():sim.GateJunk==null?58:110;
            if(r.WeatherResultVisible) WeatherFeedback(r);
            if(active)
            {
                var panel=new Rect(Mathf.Round(vw*.5f-166),y,332,30);
                var ink=TrinketGold;
                CastBox(panel,new Color(.02f,.032f,.052f,.93f));
                CastBox(new Rect(panel.x,y,3,30),ink);
                string prompt=r.linkedThreat==null?UiText("표시된 잔해 파괴","Destroy target"):
                    r.eitherTarget?UiText("한쪽만 파괴","Break either"):UiText("양쪽 모두 파괴","Break both");
                string time=Mathf.Max(0,(float)(r.deadline-r.t)).ToString("0.0")+"s";
                ReportText(new Rect(panel.x+6,y+3,95,24),sim.WeatherName,13,ColorUtility.ToHtmlStringRGB(ink),center);
                ReportText(new Rect(panel.x+102,y+3,142,24),prompt,13,"f2f7fc",center);
                ReportText(new Rect(panel.x+243,y+3,82,24),time,13,ColorUtility.ToHtmlStringRGB(ink),center);
                y+=34;
            }
            if(SweepSim.Orbits[sim.S.orbit].storm && ph>14 && ph<19.5f && r.launchGate==null)
            {
                var sand=new Rect(vw*.5f-144,y,288,28);
                CastBox(sand,new Color(.12f,.044f,.017f,.94f));
                CastBox(new Rect(sand.x,sand.y,3,28),TrinketGold);
                ReportText(sand,UiText("모래 폭풍    잔해 증가 · 가치 ×1.5","DUST STORM    More debris · value ×1.5"),13,"ffd0b0",center);
            }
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
                Lbl(new Rect(0, 150 + dy, vw, 50), "<color=#ffdf95>" + (sim.R.clean ? UiText("마지막 출동","FINAL FLIGHT") : sim.M.endless ? o.name : o.name + Loc.T(" 궤도")) + "</color>", title);
                var c = sim.CurContract;
                title.fontSize = 16;
                Lbl(new Rect(0, 200 + dy, vw, 26), sim.R.clean ? UiText("성간 공간에서 지구까지","Interstellar space to Earth") : GateCount() + Loc.T(" · 연료 ") + Mathf.RoundToInt((float)sim.R.max) + (c != null && !sim.R.clean ? Loc.T(" · 의뢰: ") + c.Value.text : ""), title);
                GUI.color = Color.white; title.fontSize = 18;
            }
        }

        void WindowEdge()
        {
            EdgeShade(new Rect(0, 0, vw, RefH), new Color(0.03f, 0.05f, 0.08f, 0.3f), 110, 10);   // 창 가장자리 사각 어둠 (둥근 비네트 대신 11-22)
            DrawChainEdge();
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

        float FlightCalloutY => sim.GateJunk==null && sim.R.hazards.Count==0 && !sim.R.WarningActive ? 120 : RefH-94;
        readonly List<Rect> popOccupied = new List<Rect>(12);

        void ReserveFlightText()
        {
            var r=sim.R;
            popOccupied.Clear();
            void Reserve(float y,float w,float h) => popOccupied.Add(new Rect((vw-w)*.5f,y,w,h));
            if(sim.GateJunk!=null){
                Reserve(50,560,57);
                if(r.WarningActive)Reserve(WarningBannerY(),340,32);
            }
            else
            {
                bool sand=SweepSim.Orbits[sim.S.orbit].storm && r.t%22>14 && r.t%22<19.5;
                if(r.WarningActive)Reserve(WarningBannerY(),340,sand?64:32);
                else if(bannerT>0||r.t<3.6||sand)Reserve(58,480,32);
            }
            if(cBigT>0)Reserve(FlightCalloutY-27,cBigEncore?420:290,54);
            if(game.autoMode&&!sim.MouseHeld&&!sim.SignatureActive)Reserve(RefH*.5f-27,206,70);
            if(r.WeatherResultVisible)Reserve(RefH*.625f-32,354,57);
        }

        // Keep a label on the same side of its neighbours when an older number fades.
        float PlaceFlightText(SweepGame.Pop item,float x,float anchor,float width,float halfHeight)
        {
            float top=53+halfHeight, bottom=RefH-55-halfHeight;
            float best=Mathf.Clamp(anchor+item.labelOffset,top,bottom);
            float above=best,below=best;
            for(int sweep=0;sweep<popOccupied.Count;sweep++)
            {
                float previousAbove=above, previousBelow=below;
                foreach(var r in popOccupied)
                {
                    if(x+width*.5f<=r.xMin||x-width*.5f>=r.xMax)continue;
                    if(above>r.yMin-halfHeight && above<r.yMax+halfHeight)above=r.yMin-halfHeight;
                    if(below>r.yMin-halfHeight && below<r.yMax+halfHeight)below=r.yMax+halfHeight;
                }
                if(previousAbove==above&&previousBelow==below)break;
            }
            bool up=above>=top && (best-above<=below-best||below>bottom);
            float y=Mathf.Clamp(up?above:below,top,bottom);
            if(y!=best)item.labelOffset=y-anchor;
            popOccupied.Add(new Rect(x-width*.5f,y-halfHeight,width,2*halfHeight));
            return y;
        }

        // Match the critical hit's dark silhouette and lit lower edge for all world labels.
        readonly GUIContent reliefMeasure = new GUIContent();
        float ReliefText(string message,float cx,float cy,int size,Color face,Color rim,Color shadow,float angle,SweepGame.Pop item=null)
        {
            int oldSize=pop.fontSize;
            var oldInk=pop.normal.textColor;
            pop.fontSize=size;
            reliefMeasure.text=message;
            float width=Mathf.Ceil(pop.CalcSize(reliefMeasure).x)+8, height=size+14;
            if(item!=null)
            {
                var view=game.ViewRect;
                float dx=width*.5f+6,dy=(size+5)*.5f+Mathf.Abs(angle)*width*.009f;
                cx=Mathf.Clamp(cx,view.xMin/scale+dx,view.xMax/scale-dx);
                cy=PlaceFlightText(item,cx,cy,width,dy);
            }
            var box=new Rect(Mathf.Round(cx-width*.5f),Mathf.Round(cy-height*.5f),width,height);
            var matrix=GUI.matrix;
            if(angle!=0)GUIUtility.RotateAroundPivot(angle,box.center);
            void Layer(float x,float y,Color ink)
            {
                pop.normal.textColor=ink;
                Lbl(new Rect(box.x+x,box.y+y,width,height),message,pop);
            }
            Layer(-1,-1,shadow);
            Layer(1,-1,shadow);
            Layer(-1,2,shadow);
            Layer(1,3,shadow);
            Layer(0,1.5f,rim);
            Layer(0,0,face);
            if(angle!=0)GUI.matrix=matrix;
            pop.fontSize=oldSize;
            pop.normal.textColor=oldInk;
            return width;
        }

        void Pops()
        {
            if (Event.current.type != EventType.Repaint) return;
            if(game.pops.Count==0 || sim.HomeFlight)return;
            ReserveFlightText();
            string critical=Loc.T("치명타!");
            var saved=GUI.color;
            foreach (var p in game.pops)
            {
                var sp=game.WorldToScreen(game.PxToWorld(p.px.x,p.px.y));
                if(!game.ViewRect.Contains(new Vector2(sp.x,sp.y)))continue;
                bool heavy=p.baseText=="×5", crit=heavy||p.baseText==critical;
                float kick=reduceMotion?0:Mathf.Clamp01(1-p.age*5);
                int size=crit?(heavy?22:17):Mathf.RoundToInt(p.size);
                size+=Mathf.RoundToInt((crit?5:3)*kick);
                Color face=crit?new Color(1,heavy?.85f:.94f,.55f):Color.Lerp(p.c,Color.white,.48f);
                Color rim=crit?new Color(1,.36f,.09f):Color.Lerp(p.c,Color.black,.28f);
                Color shadow=crit?new Color(.14f,.035f,.055f):new Color(.025f,.032f,.075f);
                GUI.color=new Color(1,1,1,Mathf.Clamp01(1-p.age*p.age));
                ReliefText(p.text,sp.x/scale,(Screen.height-sp.y)/scale-oy,size,face,rim,shadow,
                    reduceMotion?0:crit?-6:-3,p);
            }
            GUI.color=saved;
        }

        // ───────────────────────────────── 출동 중 위 띠

        void RunStatusHeader()
        {
            var r = sim.R;
            EnsureDeckGlyphs();
            var gold=new Color(1,.75f,.31f);
            var cashPanel=new Rect(9,6,201,44);
            bool combat=sim.GateJunk!=null||game.LateGateDie;
            Color rail=combat?ReportAlert:MetalEdge;
            CastBox(new Rect(0,0,vw,3),Steel);
            CastBox(new Rect(0,3,vw,1),DeckInk);
            if(combat)
            {
                float heat=reduceMotion||flashLv>0?.82f:.76f+.2f*Mathf.Sin((float)r.t*5);
                CastBox(new Rect(0,0,vw,2),new Color(rail.r,rail.g,rail.b,heat));
            }
            Instrument(cashPanel,gold);
            DeckIcon(deckMoney,31,28,2,gold);
            ReportText(new Rect(51,10,76,15),UiText("보유 자금","BALANCE"),11,"b8cfdf");
            if(sim.RecordBonus>0)
                ReportText(new Rect(116,10,84,15),UiText("기록 +","Bonus +")+Mathf.RoundToInt((float)sim.RecordBonus*100)+"%",11,"efbc6a",cost);
            ReportText(new Rect(50,23,150,22),KNum.Fmt(shown),17,"ffca62",cost);
            CreditScreen=new Vector2(130*scale,Screen.height-(30+oy)*scale);
            if (r.clean) { HomeGauge(); return; }
            if (sim.GateJunk == null && !game.LateGateDie)
            {
                string stage = r.launchGate != null && r.launchGate.dead ? UiText("보스 격파","BOSS DOWN")
                    : GateCount();
                float cx=Mathf.Round(Mathf.Min(vw*.5f,(sim.AutoUnlocked?FlightAutoRect.x:vw-291)-110));
                var nav=new Rect(cx-105,4,210,45);
                KeyPlate(nav,new Color(.02f,.045f,.076f,.91f));
                CastBox(new Rect(nav.x+5,4,200,2),MetalEdge);
                ReportText(new Rect(cx-88,7,176,16),SweepSim.Orbits[sim.S.orbit].name,12,"aacde1",center);
                ReportText(new Rect(cx-82,23,164,23),stage,16,sim.GateUp && sim.S.gateRuns<=1?"ff9b8f":"ffdf95",center);
                for(int i=-1;i<=1;i+=2)
                {
                    Lamp(cx+i*92,26,DeckBlue);
                    CastBox(new Rect(cx+i*93-7,47,14,2),MetalEdge);
                }
            }
            float fuelX = vw - 253, fuelW = 171;
            float fraction = Mathf.Clamp01((float)(r.fuel / System.Math.Max(.01, r.max)));
            bool low = fraction <= .2f;
            var damage = sim.Boss;
            bool weather = r.WeatherHit;
            double lossAmount = weather ? -r.weatherFuel : damage.lastFuelDamage;
            float damageAge = (float)(r.t - (weather ? r.weatherEnd : damage.fuelDamageAt));
            bool showDamage = lossAmount > 0 && damageAge >= 0 && damageAge < 1.1f;
            bool alarm=low || showDamage && damageAge<.24f;
            Color fuelTint=alarm?new Color(1,.34f,.28f):new Color(.42f,.84f,1);
            var fuelPanel=new Rect(vw-291,6,219,44);
            Instrument(fuelPanel,fuelTint);
            float blink=low&&!reduceMotion&&flashLv==0?.65f+.35f*Mathf.Sin((float)r.t*8):1;
            FuelGlyph(vw-282,17,Color.Lerp(Steel,fuelTint,blink));
            ReportText(new Rect(fuelX,11,low&&!showDamage?116:39,18),
                low&&!showDamage?UiText("연료 부족","LOW FUEL"):Loc.T("연료"),12,alarm?"ff9487":"c2dce9");
            ReportText(new Rect(fuelX+116,11,55,18),Mathf.CeilToInt(fraction*100)+"%",14,alarm?"ff9487":"88e3ff",cost);
            CastBox(new Rect(fuelX-2,30,fuelW+4,14),DeckInk);
            for(int i=0;i<19;i++)
            {
                float x=fuelX+i*9;
                float extent=7*Mathf.Clamp01(fraction*19-i);
                CastBox(new Rect(x,32,7,10),Steel);
                if(extent>0)
                {
                    CastBox(new Rect(x,32,extent,10),fuelTint);
                    CastBox(new Rect(x,32,extent,2),Color.Lerp(fuelTint,Color.white,.46f));
                    CastBox(new Rect(x,40,extent,2),Color.Lerp(fuelTint,DeckInk,.38f));
                }
            }
                    float filled = fraction*19;
            float glowWidth = Mathf.Floor(filled)*9 + (filled-Mathf.Floor(filled))*7;
            Illuminate(Lens.Gauge,new Rect(fuelX,32,glowWidth,10),
                fuelTint,1,new Vector4(1,alarm?blink:0,0,0));
            if (showDamage)
            {
                float lost = Mathf.Clamp01((float)(lossAmount / System.Math.Max(.01, r.max)));
                // Hold the lost segment briefly, then drain it into the current fuel level.
                float trail = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.18f, .8f, damageAge));
                GUI.color = new Color(1f, .34f, .27f, .9f);
                float trailWidth = Mathf.Min(fuelW * (1 - fraction), Mathf.Max(3, fuelW * lost) * trail);
                if(trailWidth>0)GUI.DrawTexture(new Rect(fuelX + fuelW * fraction, 32, trailWidth, 10), white);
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
                string loss = weather ? WeatherSeconds(r.weatherFuel) : cause+" −"+(lost * 100).ToString("0.#") + "%";
                ReportText(new Rect(fuelX+40,10,76,18),loss,12,"ff9b8f",center);
                GUI.color = Color.white;
            }
            if (!sim.GateUp && launchT <= 0)
            {
                if (bannerT>0 && banner!=null && !r.WarningActive && !r.WeatherResultVisible &&
                    !(SweepSim.Orbits[sim.S.orbit].storm && r.t%22>14 && r.t%22<19.5))
                    FlightLine(banner,bannerKind==-1 ? SweepGame.Amber2 : new Color(1,.77f,.63f),61);
                else if (r.t < 3.6 && !r.WarningActive && !r.WeatherResultVisible) FlightLine(RunGoal(),new Color(.77f,.85f,.9f),61);
            }
        }

        void DrawChainMeter(int count,int tier,float alpha,bool paid = false)
        {
            var cg=new Rect(218,6,124,44);
            float intensity=Mathf.Max(.6f,alpha);
            Color accent = tier >= 5 ? SupportInk(tier) : TrinketGold;
            Instrument(cg,Color.Lerp(MetalEdge,accent,paid?1:Mathf.Clamp01(chainPopT)));
            GUI.color=new Color(1,1,1,intensity);
            Lbl(new Rect(cg.x+8,cg.y+4,53,18),"<size=14><color=#78f2ff>"+UiText("연쇄","Chain")+"</color></size>",label);
            string value=Fit("×"+count,18+Mathf.Min(2,tier)+(!reduceMotion&&chainPopT>.35f?1:0),70,cost,12);
            Lbl(new Rect(cg.x+46,cg.y,70,28),"<b><color=#ffdf95>"+value+"</color></b>",cost);
            string detail=paid ? game.ChainPayment : UiText("최고 ","Best ")+Mathf.Max(sim.R.chainBest,sim.M.bestChain);
            string tint=paid?"#ffdc69":"#cad7e5";
            Lbl(new Rect(cg.x+8,cg.y+23,108,17),"<color="+tint+">"+Fit(detail,paid?13:11,106,cost)+"</color>",cost);
            CastBox(new Rect(cg.x+4,cg.yMax-4,Mathf.Round(116*Mathf.Clamp01(paid?intensity:alpha)),2),paid||tier>=5?accent:CloneTeal);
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
            if (!R.over && R.chain >= 3 && R.chainT > 0)
            {
                int tier = Mathf.Max(1,R.tier);
                // Extra small meter pulses between the main broadcast milestones.
                int ms = 0; for (long m = 100; m <= R.chain; m = m.ToString()[0] == '1' ? m * 5 / 2 : m * 2) ms++;   // 100 · 250 · 500 · 1000 · 2500 …
                if (ms > chainHund) { chainHund = ms; chainPopT = 1.1f; }
                if (tier > chainTierSeen) { chainTierSeen = tier; chainPopT = Mathf.Max(chainPopT, 0.6f); }
                chainPopT -= UiDt;
                DrawChainMeter(R.chain,tier,Mathf.Min(1,(float)R.chainT*3));
            }
            else {
                chainHund=0;chainTierSeen=0;
                if(game.ChainPaymentAlpha>0)DrawChainMeter(game.PaidChain,1,game.ChainPaymentAlpha,paid:true);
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
            float first=game.FirstSaleGlow;
            if(first>0)Frame(new Rect(tr.x-3,tr.y-3,tr.width+6,tr.height+6),new Color(.35f,.98f,.78f,first),2);
                Lcd(tr, pu);
                ReportText(new Rect(tr.x+8,tr.y+3,120,15),UiText("이번 출동 수익","THIS RUN"),11,"96d9bf");
                Lamp(tr.xMax-12,tr.y+10,ReportMint,.52f+.48f*pu);
                ReportText(new Rect(tr.x+7,tr.y+15,tr.width-15,21),game.runTally>0?"+"+KNum.Fmt(game.runTally):"—",
                    15+Mathf.RoundToInt(pu*2),"73f6c4",cost);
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
        void FuelGlyph(float x,float y,Color tint)
        {
            void P(int i,int j,int w,int h) => CastBox(new Rect(x+i*2,y+j*2,w*2,h*2),tint);
            P(3,0,4,1);P(2,1,1,8);P(7,1,1,8);P(3,9,4,1);P(3,3,4,1);P(4,6,2,2);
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
            Instrument(r,overAuto?Color.white:tint);
            var toggle=new Rect(r.xMax-40,r.y+10,31,17);
            KeyPlate(toggle,Color.Lerp(DeckDisplay,tint,on?.36f:.16f));
            var knob=new Rect(toggle.x+(on?15:2),toggle.y+2,14,13);
            CastBox(knob,tint);
            CastBox(new Rect(knob.x,knob.y,14,2),Color.Lerp(tint,Color.white,.52f));
            CastBox(new Rect(knob.x+6,knob.y+3,2,7),Steel);
            ReportText(new Rect(r.x+10,r.y+7,46,17),"AUTO",13,on?"83ffe4":"b2c9dd");
            ReportText(new Rect(r.x+10,r.y+21,58,16),manual?UiText("직접 조작","MANUAL"):on?"ON":"OFF",11,manual?"ffdc86":"bdd3e5");
            ReportText(new Rect(r.xMax-34,r.y+25,22,12),"[A]",10,"94b1c7",cost);
            if(!on||manual||launchT>0||settingsOpen||sim.R.fuel<=0)
            {
                if (!on || launchT>0) beaconVisible=false;
                return;
            }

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
            AutoBeacon();
        }

        SweepRun beaconRun;
        float beaconAt, beaconClearAt;
        bool beaconVisible;
        Texture2D autoLetters;

        // A single point-filtered wordmark. The one-pixel keyline replaces the old opaque box.
        Texture2D AutoLetters()
        {
            if (autoLetters) return autoLetters;
            const int width=54, height=18;
            var pixels=new Color32[width*height];
            string[] rows={
                "01110 10001 11111 01110",
                "11011 10001 00100 11011",
                "10001 10001 00100 10001",
                "11111 10001 00100 10001",
                "10001 10001 00100 10001",
                "10001 11011 00100 11011",
                "10001 01110 00100 01110"
            };
            for(int pass=0;pass<2;pass++)
                for(int j=0;j<7;j++)
                    for(int i=0;i<rows[j].Length;i++)
                    {
                        if(rows[j][i]!='1')continue;
                        int x=2+i*2+i/6, y=14-j*2;
                        int edge=1-pass;
                        Color32 color=pass==0?new Color32(3,21,29,248):
                            j<3?new Color32(199,255,244,255):new Color32(99,248,217,255);
                        for(int v=-edge;v<2+edge;v++)
                            for(int u=-edge;u<2+edge;u++)pixels[(y+v)*width+x+u]=color;
                    }
            autoLetters=new Texture2D(width,height,TextureFormat.RGBA32,false) {
                name="Auto pilot readout",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
                hideFlags=HideFlags.HideAndDontSave
            };
            autoLetters.SetPixels32(pixels);autoLetters.Apply(false,true);
            return autoLetters;
        }

        void AutoBeacon()
        {
            if (sim.HomeFlight) return;
            float now=Time.unscaledTime;
            if (!beaconVisible || beaconRun!=sim.R)
            {
                beaconAt=now;
                beaconClearAt=0;
                beaconRun=sim.R;
                beaconVisible=true;
            }
            // Avoid covering a manual objective or the crosshair. Don't chase the cursor.
            bool occupied=sim.Boss.phase>0 || sim.BossHasProjectiles;
            if (game.aimOn)
            {
                var pt=game.WorldToScreen(game.PxToWorld(game.aimPx.x,game.aimPx.y));
                occupied |= Mathf.Abs(pt.x-Screen.width*.5f)<85*scale &&
                            Mathf.Abs(pt.y-Screen.height*.5f)<48*scale;
            }
            if (occupied) beaconClearAt=now+.18f;
            if (now<beaconClearAt) return;
            float age=now-beaconAt;
            bool still=reduceMotion || flashLv>0;
            float intro=still?1:Mathf.SmoothStep(0,1,age/.27f);
            float pulse=still?0:Mathf.Repeat(age*.73f,1);
            float fade=still?1:Mathf.SmoothStep(0,1,(now-beaconClearAt)/.16f);
            float steady=still?1:Mathf.SmoothStep(0,1,(age-.7f)/.72f);
            float opacity=fade*Mathf.Lerp(.98f,.48f,steady);
            float x=Mathf.Round(vw*.5f),y=RefH*.5f;
            var saved=GUI.color;
            GUI.color=new Color(1,1,1,opacity);
            float grow=still?0:Mathf.Round(6*(1-steady)*intro);
            GUI.DrawTexture(new Rect(x-45-grow,y-17-grow/3,90+2*grow,30+2*grow/3),AutoLetters());
            for(int pass=0;pass<2;pass++)
            for(int sign=-1;sign<=1;sign+=2)
                for(int i=0;i<2;i++)
                {
                    float a=still?.78f-i*.22f:.54f+.44f*Mathf.Clamp01(1-Mathf.Abs(pulse-.21f-i*.24f)*3);
                    float start=49+i*8+Mathf.Round((1-intro)*11);
                    for(int j=-2;j<=2;j++)
                    {
                        float px=x+sign*(start+4-Mathf.Abs(j)*2);
                        if(pass==0) CastBox(new Rect(px-2,y+j*2-2,5,4),new Color(.012f,.08f,.115f,.84f*opacity));
                        else CastBox(new Rect(px-1,y+j*2-1,3,2),new Color(.28f,1,.84f,a*opacity));
                    }
                }
            GUI.color=new Color(1,1,1,fade*Mathf.Lerp(.98f,.69f,steady));
            Lbl(new Rect(x-92,y+16,184,22),"<size=13><color=#00101b><b>"+UiText("[A] 자동 조준 해제","[A] Turn Auto off")+"</b></color></size>",center);
            Lbl(new Rect(x-92,y+14,184,22),"<size=13><color=#cbfff6><b>"+UiText("[A] 자동 조준 해제","[A] Turn Auto off")+"</b></color></size>",center);
            GUI.color=saved;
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
