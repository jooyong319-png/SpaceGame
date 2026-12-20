using System;
using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        // The impact delay belongs to the shot. Read shield and hull from the same frame.
        struct GaugeSample
        {
            public float at;
            public int hp;
            public double shield, capacity;
        }
        readonly Queue<GaugeSample> bossHistory = new Queue<GaugeSample>(32);
        GaugeSample BossReading(Junk gate, bool dying)
        {
            float delay = game.LateDelay;
            var sample = new GaugeSample {
                at = Time.time, hp = dying ? 0 : gate.hp,
                shield = dying ? 0 : sim.SignatureArmor ? 1 : sim.Boss.shield,
                capacity = sim.SignatureArmor ? 1 : sim.Boss.shieldMax
            };
            if (delay <= 0) { bossHistory.Clear(); return sample; }
            if (bossHistory.Count == 0) delayedBoss = sample;
            else if (Time.deltaTime <= 0) return delayedBoss;
            bossHistory.Enqueue(sample);
            while (bossHistory.Count > 0 && bossHistory.Peek().at <= sample.at - delay)
                delayedBoss = bossHistory.Dequeue();
            return delayedBoss;
        }

        float gateTagA = 1;
        Junk bossGate;
        SweepRun gaugeRun;
        int bossLines;
        string bossNm;
        GaugeSample delayedBoss;
        float bossSndT;
        int bossBreaks;
        readonly BossMeter bossMeter = new BossMeter();

        float rowLossUntil;
        int batchLoss;

        void ResetBossBar()
        {
            bossGate = null;
            gaugeRun = null;
            bossHistory.Clear();
            bossBreaks = batchLoss = 0;
            rowLossUntil = 0;
            bossSndT = -1;
            bossMeter.Clear();
        }

        // One active row and a notched overview of the hull. The silver shield
        // takes over the wide row, never the hull count or the notch history.
        public sealed class BossMeter
        {
            public int rows, total, lostThrough;
            public float fill, trail, entry, hit, pop, broken, restored, shieldIn, milestone;
            public int RowsPerNotch => total <= 24 ? 1 : total < 100 ? 5 : 10*((total+199)/200);
            public int Notches => (total + RowsPerNotch - 1) / RowsPerNotch;
            public bool MilestoneNow { get; private set; }
            public bool shielded;
            float hold;
            public void Clear()
            {
                rows = total = lostThrough = 0;
                fill = trail = entry = hit = pop = broken = restored = shieldIn = milestone = hold = 0;
                MilestoneNow = false;
                shielded = false;
            }

            public int Step(int hp, int maximum, int lines, double shield, double capacity, float dt, bool still)
            {
                dt = Mathf.Clamp(dt, 0, .1f);
                bool first = total == 0;
                total = Mathf.Max(1, lines);
                maximum = Mathf.Max(1, maximum);
                // Integer row boundaries avoid a full extra row at exact multiples.
                long scaled = (long)Mathf.Clamp(hp, 0, maximum) * total;
                int count = SweepSim.RemainingGateLines(hp,maximum,total);
                bool covered = shield > 0;
                float fraction = covered ? Mathf.Clamp01((float)(shield / Math.Max(1, capacity))) :
                    count == 0 ? 0 : (float)(scaled - (count-1L)*maximum) / maximum;
                int lost = first ? 0 : Mathf.Max(0, rows-count);
                MilestoneNow = lost > 0 && count > 0 && (count == 1 || (rows-1)/10 != (count-1)/10);
                milestone = MilestoneNow ? 1 : Mathf.Max(0, milestone-dt/.42f);
                bool refill = !first && !covered && !shielded && (count > rows || count == rows && fraction > fill);
                bool change = first || covered != shielded;
                entry = still ? 1 : Mathf.MoveTowards(entry, 1, dt/.24f);
                hit = Mathf.Max(0, hit-dt/.16f);
                pop = Mathf.Max(0, pop-dt/.32f);
                broken = Mathf.Max(0, broken-dt/.32f);
                restored = Mathf.Max(0, restored-dt/.46f);
                shieldIn = Mathf.Max(0, shieldIn-dt/.28f);
                if (change || refill)
                {
                    trail = fraction; hit = hold = 0;
                    if (refill) { restored = 1; pop = milestone = 0; }
                    if (covered && change) { shieldIn = 1; restored = broken = 0; }
                    if (!covered && shielded) { broken = 1; shieldIn = 0; }
                }
                else if (lost > 0 || fraction < fill)
                {
                    // A sustained beam must not pin a damage trail at full width.
                    if (lost > 0) { trail = 1; hold = .07f; }
                    else if (trail <= fill + .001f) hold = .09f;
                    hit = 1; restored = 0;
                }
                if (lost > 0)
                {
                    lostThrough = pop > .4f ? Mathf.Max(lostThrough,rows) : rows;
                    pop = 1;
                }
                if (hold > 0) hold -= dt;
                else trail = Mathf.MoveTowards(trail, fraction, dt * 3.4f);
                if (still) trail = fraction;
                rows = count; fill = fraction; shielded = covered;
                return lost;
            }
        }

        // Leave the chain meter and the Auto button their entire hit areas at 16:9.
        Rect BossMeterRect()
        {
            float right = sim.AutoUnlocked ? FlightAutoRect.x-8 : vw-350;
            float width = Mathf.Min(420, right-350);
            return new Rect(Mathf.Round(Mathf.Min(vw*.5f-width*.5f,right-width)),6,Mathf.Floor(width),44);
        }

        void BossBar()
        {
            var gate = sim.GateJunk;
            bool dying = gate == null && bossGate != null && game.LateGateDie;
            if (dying) gate = bossGate;
            if (gate == null || !dying && !sim.GateUp)
            {
                if (bossGate != null) ResetBossBar();
                return;
            }
            if (gate != bossGate || gaugeRun != sim.R)
            {
                ResetBossBar();
                bossGate = gate; gaugeRun = sim.R;
                bossLines = SweepSim.RowsForHealth(gate.max); bossNm = BossTitle;
            }
            var sample = BossReading(gate,dying);
            var m = bossMeter;
            int lost = m.Step(sample.hp,gate.max,bossLines,sample.shield,sample.capacity,UiDt,reduceMotion);
            if (lost > 0)
            {
                bossBreaks += lost;
                if (rowLossUntil < Time.unscaledTime)
                {
                    batchLoss = 0;
                    rowLossUntil = Time.unscaledTime + .56f;
                }
                batchLoss += lost;
                if (Time.unscaledTime - bossSndT > .125f)
                {
                    bossSndT = Time.unscaledTime;
                    OrbitSfx.PlayPitch("break", .45f, 1f+.12f*(bossBreaks%5));
                }
                if (m.MilestoneNow)
                    OrbitSfx.Play("blast", .55f);
            }
            var panel = BossMeterRect();
            DrawBossMeter(panel,sample,dying);
            if (!dying && !BossPressure()) WreckTag(panel);
        }

        /// <summary>🛰 관문 이름표 — 조준점이 24px 안이면 0.22, 70px 밖이면 1 (0.15초쯤 걸려 바뀜)</summary>
        float GateTagAlpha(Rect gr)
        {
            var R = sim.R; if (R == null || R.over) return gateTagA = 1;
            Vector3 sp = game.WorldToScreen(game.PxToWorld(R.ax, R.ay)); float mx = sp.x / scale, my = (Screen.height - sp.y) / scale - oy;
            float dx = Mathf.Max(0, Mathf.Max(gr.x - mx, mx - gr.xMax)), dy = Mathf.Max(0, Mathf.Max(gr.y - my, my - gr.yMax)), dd = Mathf.Sqrt(dx * dx + dy * dy);
            if (Event.current.type == EventType.Repaint) gateTagA = Mathf.MoveTowards(gateTagA, Mathf.Lerp(0.22f, 1f, Mathf.InverseLerp(24, 70, dd)), Time.unscaledDeltaTime * 6);
            return gateTagA;
        }

        static readonly Color[] RowEnamel = {
            new Color(1,.36f,.25f), new Color(1,.61f,.20f), new Color(.97f,.25f,.35f)
        };
        static readonly Color HullAmber = new Color(1,.58f,.31f);
        static readonly Color GuardSilver = new Color(.68f,.74f,.80f);
        static readonly Color RepairMint = new Color(.35f,.92f,.67f);

        void DrawBossMeter(Rect panel, GaugeSample sample, bool dying)
        {
            var m = bossMeter;
            bool shield = m.shielded;
            bool healing = !dying && !shield && sim.Boss.kind == BossPatternKind.Targets &&
                sim.Boss.phase == 3 && sim.Boss.relayHealed > 0;
            Color hue = m.rows <= 1 ? new Color(1,.21f,.23f) : RowEnamel[(m.rows-1)%3];
            float repair = healing ? 1 : m.restored;
            Color rim = shield ? GuardSilver : Color.Lerp(m.rows <= 1 ? hue : HullAmber, RepairMint, repair);
            Color ink = shield ? GuardSilver : Color.Lerp(hue, RepairMint, repair);
            float flash = flashLv == 0 ? 1 : .28f;
            float intro = 1 - Mathf.Pow(1-m.entry,3);
            float split = panel.xMax-58;

            Instrument(panel,rim);
            CastBox(new Rect(split,panel.y+5,1,34),new Color(rim.r,rim.g,rim.b,.33f));
            if (m.pop > 0 || m.broken > 0)
            {
                Color glow = m.broken > 0 ? GuardSilver : rim;
                glow.a = .31f * Mathf.Max(m.broken,m.pop) * flash;
                CastBox(new Rect(split+1,panel.y+1,56,panel.height-2),glow);
            }
            BossInsignia(panel.x+9,panel.y+5,shield,rim);
            int attempt = Mathf.Clamp(sim.BossAttemptRuns - sim.S.gateRuns + 1,1,sim.BossAttemptRuns);
            string badge = UiText("도전 ","TRY ")+attempt+"/"+sim.BossAttemptRuns;
            const float valueWidth = 74;
            var title = new Rect(panel.x+31,panel.y+6,split-panel.x-valueWidth-42,18);
            Lbl(title,"<color=#e4edf6>"+Fit(bossNm,14,title.width-2,label,10)+"</color>",label);
            Lbl(new Rect(split+2,panel.y+4,54,17),"<color=#c0d2de>"+Fit(badge,11,52,center,9)+"</color>",center);
            string value = shield && sim.SignatureArmor ? UiText("피해 차단","BLOCK") : shield ? UiText("보호막 ","SHIELD ")+KNum.Fmt(Math.Ceiling(sample.shield)) :
                healing ? "+"+KNum.Fmt(sim.Boss.relayHealed) : "HP "+sample.hp.ToString("N0");
            string digits = shield ? "dce6ee" : healing ? "8df5bd" : "ffcfab";
            Lbl(new Rect(split-valueWidth-7,panel.y+6,valueWidth,18),
                "<color=#"+digits+">"+Fit(value,13,valueWidth-2,cost,10)+"</color>",cost);

            var track = new Rect(panel.x+9,panel.y+22,split-panel.x-16,11);
            DrawBossTrack(track,ink,intro,flash);
            DrawBossNotches(track,intro,flash);
            int size = 17 + (reduceMotion ? 0 : Mathf.RoundToInt(4*m.pop*m.pop));
            string count = "×"+m.rows;
            if (!shield && batchLoss >= 2 && rowLossUntil > Time.unscaledTime)
            {
                var tag = new Rect(panel.xMax+5,panel.yMax+6,66,24);
                CastBox(tag,new Color(.10f,.045f,.025f,.93f));
                CastBox(new Rect(tag.x,tag.y,3,24),HullAmber);
                ReportText(tag,UiText("−"+batchLoss+"줄","−"+batchLoss+" bars"),14,"ffd785",center);
            }
            float bump = reduceMotion ? 0 : Mathf.Round(Mathf.Sin(m.pop*Mathf.PI));
            var counter = new Rect(split+1,panel.y+17-bump,56,26);
            Lbl(counter,"<color="+(m.rows <= 1 ? "#ff8976" : "#fff4de")+">"+
                Fit("<b>"+count+"</b>",size,53,center,13)+"</color>",center);
            GUI.color = Color.white;
        }

        static Texture2D bossGlyph, shieldGlyph;
        void BossInsignia(float x,float y,bool shield,Color tint)
        {
            if (bossGlyph == null)
                bossGlyph = HudGlyph("Gate skull",8,0x7e,0xff,0x99,0x99,0xff,0x7e,0x24);
            if (shieldGlyph == null)
                shieldGlyph = HudGlyph("Gate shield",8,0xff,0x81,0x81,0x81,0x42,0x24,0x18);
            GUI.color = tint;
            GUI.DrawTexture(new Rect(x,y,16,14),shield ? shieldGlyph : bossGlyph);
            GUI.color = Color.white;
        }

        void DrawBossTrack(Rect r,Color ink,float intro,float flash)
        {
            var m = bossMeter;
            Frame(new Rect(r.x-1,r.y-1,r.width+2,r.height+2),new Color(.015f,.022f,.04f),1);
            CastBox(r,m.shielded ? new Color(.15f,.19f,.24f) : new Color(.20f,.095f,.115f));
            float fraction = intro * (reduceMotion ? 1 : 1-m.shieldIn*m.shieldIn*m.shieldIn);
            float width = Mathf.Round(r.width * m.fill * fraction);
            float trail = Mathf.Round(r.width * m.trail * fraction);
            float tip = r.x + width;
            if (trail > width)
                CastBox(new Rect(tip,r.y,trail-width,r.height),Color.Lerp(ink,Color.white,.42f+.32f*flash*m.hit));
            if (width > 0)
            {
                CastBox(new Rect(r.x,r.y,width,r.height), ink);
                Illuminate(Lens.Gauge,new Rect(r.x,r.y,width,r.height),ink,1,new Vector4(0,m.hit*flash,0,0));
                CastBox(new Rect(r.x,r.y,width,2), new Color(1,1,1,.37f));
                CastBox(new Rect(r.x,r.yMax-2,width,2), new Color(.04f,.01f,.02f,.28f));
                for (int i=1;i<8;i++)
                {
                    float at = Mathf.Round(r.width*i/8);
                    if (at >= width-1) break;
                    CastBox(new Rect(r.x+at,r.y,1,r.height),new Color(.04f,.02f,.03f,.32f));
                }
                float edge = Mathf.Min(width,2+Mathf.Round(3*m.hit));
                CastBox(new Rect(tip-edge,r.y,edge,r.height),new Color(1,.98f,.87f,.62f+.32f*m.hit*flash));
            }
            if (m.milestone > 0 && !reduceMotion)
            {
                // Knock a spark along the upper and lower lips at each ten-row boundary.
                float t = 1-m.milestone;
                var light = new Color(1,.92f,.58f,flash*m.milestone);
                for (int i = 0; i < 4; i++)
                {
                    float u = t*1.55f - i*.068f;
                    if (u < 0 || u > 1) continue;
                    float len = Mathf.Round(r.width*(.085f-.016f*i));
                    float x = Mathf.Round((r.width-len)*u);
                    CastBox(new Rect(r.xMax-x-len,r.y-1,len,2),light);
                    CastBox(new Rect(r.x+x,r.yMax-1,len,2),light);
                }
            }
            if (!reduceMotion && m.broken > 0)
            {
                // The last pieces of the grey coating retract along the rails, never over the name.
                float length = Mathf.Round(r.width*.5f*m.broken*m.broken);
                var metal = new Color(.89f,.96f,1,m.broken*(.44f+.46f*flash));
                if (length > 0)
                {
                    CastBox(new Rect(r.x,r.y-1,length,3),metal);
                    CastBox(new Rect(r.xMax-length,r.yMax-2,length,3),metal);
                }
            }
        }

        void DrawBossNotches(Rect track,float intro,float flash)
        {
            var m = bossMeter;
            int group = m.RowsPerNotch, slots = m.Notches;
            Color empty = new Color(.20f,.24f,.29f);
            for (int i=0;i<slots;i++)
            {
                float x = Mathf.Round(track.width*i/slots);
                float w = Mathf.Round(track.width*(i+1)/slots) - x - (i==slots-1 ? 0 : 2);
                var cell = new Rect(track.x+x,track.yMax+3,w,3);
                // The last group may be shorter. A new 159-row hull must still read as full.
                int inCell = Mathf.Min(group,m.total-i*group);
                float live = Mathf.Clamp01((Mathf.Min(m.rows, intro*m.total)-i*group)/inCell);
                float lost = m.pop > 0 ? Mathf.Clamp01((m.lostThrough-i*group)/(float)inCell) : 0;
                if (live < 1) CastBox(cell,empty);
                if (lost > live)
                    CastBox(new Rect(cell.x,cell.y,Mathf.Round(w*lost),cell.height),
                        Color.Lerp(empty,new Color(1,.87f,.63f),m.pop*flash));
                if (live <= 0) continue;
                var tint = (m.rows-1)/group==i ? new Color(1,.86f,.58f) : new Color(.86f,.40f,.21f);
                if (m.restored>0) tint = Color.Lerp(tint,RepairMint,m.restored);
                cell.width = Mathf.Max(1, Mathf.Round(w*live));
                CastBox(cell,tint);
            }
        }

        // 📺 12-04 보고서 2순위 — 지난 번호가 터진 관문이면 바 아래 「#N · 여기서 송출 중단」 (가장 최근 번호 · 여럿이면 +N)
        void WreckTag(Rect bar)
        {
            var hs = sim.M.history; int last = -1, n = 0;
            for (int i = 0; i < hs.Count; i++) if (!hs[i].won && hs[i].reached == sim.Frontier) { last = hs[i].company; n++; }
            if (last < 0) return;
            float y = bar.yMax + 6;
            var ic = new Rect(bar.x, y + 4, 10, 8);   // 부서진 배 — 회색 네모 둘이 어긋남
            GUI.color = new Color(0.55f, 0.32f, 0.3f); GUI.DrawTexture(new Rect(ic.x, ic.y + 2, 5, 4), white); GUI.DrawTexture(new Rect(ic.x + 6, ic.y, 4, 4), white);
            GUI.color = Color.white;
            Lbl(new Rect(bar.x + 14, y, 320, 16), "<size=11><color=#ff8a7a>#" + last + "</color><color=#8a93a3> · " + Loc.T("여기서 송출 중단") + (n > 1 ? "  +" + (n - 1) : "") + "</color></size>", label);
        }
    }
}
