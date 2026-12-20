using System;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        float resultAt;
        int resultBeat, resultCheapest, resultSecond, resultOptions;
        static readonly Color ReportEdge = new Color(.17f,.28f,.36f);
        static readonly Color ReportMint = new Color(.35f,.93f,.78f);
        static readonly Color ReportAlert = new Color(1,.41f,.32f);

        // Count each next purchase once, using exactly the stages visible on this ship's circuit.
        void CountUpgrades(out int cheapest, out int second, out int count)
        {
            cheapest = second = -1; count = 0;
            if (sim.S.main < 0) return;
            double best = double.PositiveInfinity;
            foreach (var n in PlanetSkillLayout.ForShip(sim).stages)
            {
                if (sim.S.lv[n.stat] >= n.level || !CircuitStepReady(n)) continue;
                var status = sim.State(n.stat);
                if (status != NodeSt.Can && status != NodeSt.Poor) continue;
                if (status == NodeSt.Can) count++;
                double price = sim.TileCost(n.stat);
                if (price < best) { second = cheapest; best = price; cheapest = n.stat; }
                else if (second < 0 || price < sim.TileCost(second)) second = n.stat;
            }
        }

        void ReportText(Rect r, string text, int size, string color = "e9f3ff", GUIStyle style = null)
        {
            style = style ?? label;
            Lbl(r, Fit("<color=#" + color + ">" + text + "</color>", size, r.width - 2, style, 10), style);
        }

        void ReportCard(Rect r, Color accent)
        {
            CastBox(r, new Color(.032f,.063f,.099f,.98f));
            Frame(r, ReportEdge, 1);
            CastBox(new Rect(r.x, r.y, 46, 2), accent);
        }

        bool ReportButton(Rect r, string text, bool primary)
        {
            bool hover = GUI.enabled && r.Contains(Event.current.mousePosition);
            Color edge = primary ? SweepGame.Amber : ReportEdge * 1.65f;
            CastBox(r, primary ? new Color(.23f,.16f,.055f) : new Color(.055f,.099f,.145f));
            if (hover) CastBox(r, new Color(edge.r,edge.g,edge.b,.17f));
            Frame(r, hover ? Color.white : edge, 2);
            ReportText(r, text, 18, primary ? "ffdf95" : "deebf9", center);
            return Bt(r, GUIContent.none, GUIStyle.none);
        }

        // Both screens scale the same six deposits, including zero-income runs.
        const int IncomeBars = SweepSim.IncomeHistoryLength;

        static double PeakIncome(SweepState state)
        {
            double peak = 1;
            foreach (double deposit in state.runEarn)
                peak = Math.Max(peak, deposit);
            return peak;
        }

        void FlowResult()
        {
            var s = sim.S;
            var r = last;
            float x = vw / 2 - 420;
            bool cleared = sim.M.endless ? r.launchGate != null && r.launchGate.dead : sim.Frontier > runStartZone || sim.M.cleanReady;
            var e = Event.current;
            if (GUI.enabled && e.type == EventType.MouseDown && e.button == 0 &&
                new Rect(x, 50, 840, 377).Contains(e.mousePosition))
            {
                resultAt = Time.unscaledTime - 2; e.Use();
            }
            float t = reduceMotion ? 2 : Time.unscaledTime - resultAt;
            float tally = 1 - Mathf.Pow(1 - Mathf.Clamp01((t - .08f) / 1.03f), 2);
            int beat = Mathf.FloorToInt(tally * 6);
            if (e.type == EventType.Repaint && beat != resultBeat)
            {
                if (resultBeat < 3 && beat >= 3 && !settingsOpen && (r.FloorMilestone || r.newFloorRecord))
                    OrbitSfx.PlayPitch(r.FloorMilestone ? "unit" : "boss_chime",r.FloorMilestone ? .76f : .36f,
                        r.FloorMilestone && r.clearedFloor == 100 ? 1.25f : 1);
                resultBeat = beat;
                if (r.payout > 0 && beat > 0 && !settingsOpen)
                    OrbitSfx.PlayPitch("coin", beat == 6 ? .58f : .25f, .84f + .07f * beat);
            }
            float impact = reduceMotion || flashLv > 0 ? 0 : Mathf.Max(0, 1 - Mathf.Abs(t - 1.12f) / .14f);
            CastBox(new Rect(0,0,vw,RefH), new Color(.009f,.024f,.047f,.87f));
            EnsureDeckGlyphs();
            MonitorCase(new Rect(x-24,20,888,550));
            var titlePanel=new Rect(x,42,840,74);
            Recess(titlePanel,DeckDisplay);
            var planet=PlanetArt.Icon(sim.M.endless ? sim.DisplayOrbit : r.launchOrbit);
            if(planet)GUI.DrawTextureWithTexCoords(new Rect(x+15,59,40,40),planet.texture,SprUV(planet));
            if (r.FloorMilestone || r.newFloorRecord)
            {
                bool milestone = r.FloorMilestone;
                Color accent = milestone ? (r.clearedFloor==100 ? new Color(1,.78f,.32f) :
                    new Color(.70f,.76f,1)) : ReportMint;
                var seal = new Rect(x+343,58,170,43);
                KeyPlate(seal,Steel);
                float pct = Mathf.Clamp01((t-.1f)*2.4f);
                float span = Mathf.Round((seal.width-8)*(1-Mathf.Pow(1-pct,3)));
                CastBox(new Rect(seal.center.x-span*.5f,seal.yMax-4,span,2),accent);
                for (int i=0;i<(milestone ? 3 : 1);i++)
                    if(pct > i*.24f) {
                        float d=6+i*5;
                        CastBox(new Rect(seal.x+d,seal.center.y-6,3,12),accent);
                        CastBox(new Rect(seal.xMax-d-3,seal.center.y-6,3,12),accent);
                    }
                string badge = milestone ? UiText("관문 돌파","MILESTONE") : UiText("최고 기록","NEW BEST");
                ReportText(new Rect(seal.x,seal.y+4,seal.width,32),badge,16,ColorUtility.ToHtmlStringRGB(accent),center);
            }
            else
            {
                var serial=new Rect(x+349,62,142,36);
                KeyPlate(serial,Steel);
                Vent(serial.x+10,serial.y+13,6);
                ReportText(new Rect(serial.x+46,serial.y+3,85,30),"SR - "+sim.M.clone.ToString("00"),14,"b6cbd7",center);
            }
            DeckIcon(deckMoney,x+590,79,2,TrinketGold);
            // Header and deposit
            CastBox(new Rect(x+6,54,3,50), cleared ? ReportMint : SweepGame.Amber);
            ReportText(new Rect(x+66,50,278,22), SweepSim.Orbits[r.launchOrbit].name + "  /  " +
                UiText("작업 보고서  #","WORK REPORT  #") + s.runs.ToString("00"), 14, "98b6cb");
            string title = r.FloorMilestone ? UiText($"{r.clearedFloor}층 돌파!", $"Floor {r.clearedFloor} clear!") :
                r.newFloorRecord ? UiText($"{sim.M.depth}층 도달", $"Floor {sim.M.depth} reached") :
                cleared ? UiText("관문 격파!", "Gate cleared!") : UiText("출동 완료", "Run complete");
            ReportText(new Rect(x+65,70,277,41),title,Loc.En ? 23 : 27);
            ReportText(new Rect(x+610,51,210,22), UiText("보유 자금","Balance"), 14, "9db6c9", cost);
            ReportText(new Rect(x+610,73,210,36), KNum.Fmt(tally >= 1 ? s.cash : r.launchCash + r.payout * tally), 23, "ffdc8f", cost);

            var earnings = new Rect(x,130,448,148);
            Recess(earnings,new Color(.018f,.078f,.079f));
            if (!Illuminate(Lens.Display,InsetDeck(earnings,4),ReportMint,1,new Vector4(.31f,impact,0,0)))
                for(int scan=1;scan<35;scan++)
                    CastBox(new Rect(x+7,131+scan*4,434,1),new Color(.18f,.84f,.65f,.044f));
            Lamp(x+22,158,ReportMint,tally>.99f?1:.4f);
            ReportText(new Rect(x+35,146,240,24), UiText("이번 출동 수익","Run earnings"), 15, "a1d5c7");
            ReportText(new Rect(x+16,173,280,56), "+" + KNum.Fmt(r.payout*tally), 34 + Mathf.RoundToInt(3*impact), "70efd0");
            var history = s.runEarn;
            int n = history.Count;
            double delta = n < 2 ? 0 : Math.Floor(r.payout) - Math.Floor(history[n-2]);
            string compare = n < 2 ? UiText("첫 출동 기록","First run") :
                UiText("지난 출동 대비  ","Since last run  ") + (delta > 0 ? "+" : "") + KNum.Fmt(delta);
            if (r.firstGrant > 0) compare = UiText("첫 방송 지원금 포함  +","Includes debut grant  +") + KNum.Fmt(Math.Ceiling(r.firstGrant));
            else if (r.refitGrant > 0) compare = UiText("정비 지원금 포함  +","Includes refit grant  +") + KNum.Fmt(Math.Ceiling(r.refitGrant));
            ReportText(new Rect(x+18,239,285,26), compare, 14, delta > 0 ? "8ae4ca" : "aec2d4");
            double peak = PeakIncome(s);
            for (int i = 0; i < IncomeBars; i++)
            {
                int j = i + n - IncomeBars;
                bool latest = j == n - 1;
                float bx = x+314 + 19*i;
                CastBox(new Rect(bx,163,13,86),new Color(.075f,.126f,.176f));
                if (j < 0) continue;
                float h = Mathf.Round(86 * (float)(history[j]/peak) * (latest ? tally : 1));
                if(h>0){
                    CastBox(new Rect(bx,249-h,13,h),latest ? ReportMint : new Color(.25f,.54f,.54f));
                    if(latest) Illuminate(Lens.Gauge,new Rect(bx,249-h,13,h),ReportMint,.86f);
                    CastBox(new Rect(bx,249-h,13,2),latest ? Color.white : new Color(.44f,.81f,.75f));
                }
            }
            if (r.armorSalvage > 0)
                ReportText(new Rect(x+251,141,179,20),UiText("장갑 회수  +","Armor salvage  +")+KNum.Fmt(r.armorSalvage),13,"95d6e9",cost);
            var weapons = new Rect(x,290,448,137);
            Recess(weapons,DeckDisplay);
            ReportText(new Rect(x+18,301,136,22), UiText("무기별 피해","Weapon damage"), 14, "aac8dd");
            DmgChart(weapons,r,tally);
            ReportNext(new Rect(x+460,130,380,148),tally,cleared);

            float rx = x+460;
            Recess(new Rect(rx,290,380,137),DeckDisplay);
            ReportText(new Rect(rx+17,304,164,24),UiText("파괴한 잔해","Debris cleared"),14,"adc1d2");
            ReportText(new Rect(rx+202,304,160,24),UiText("최대 연쇄","Best chain"),14,"adc1d2");
            ReportText(new Rect(rx+17,331,161,35),Mathf.RoundToInt(r.broke*tally).ToString("N0"),22);
            bool record = r.chainBest > prevBestChain && r.chainBest >= 10;
            ReportText(new Rect(rx+202,331,80,35),Mathf.RoundToInt(r.chainBest*tally).ToString(),22,record?"ffda8b":"e9f3ff");
            if(record&&t>=.87f)
            {
                float stamp=reduceMotion?1:Ease((t-.87f)/.16f);
                var mark=new Rect(rx+285,331,77,30);
                var matrix=GUI.matrix;
                var pivot=matrix.MultiplyPoint3x4(mark.center);
                var punch=Vector3.one*(1+(1-stamp)*.34f+.06f*impact);
                GUI.matrix=Matrix4x4.TRS(pivot,Quaternion.Euler(0,0,-5),punch)*Matrix4x4.Translate(-pivot)*matrix;
                Frame(mark,TrinketGold,2);
                ReportText(mark,UiText("신기록","NEW"),14,"ffd881",center);
                GUI.matrix=matrix;
            }
            CastBox(new Rect(rx+16,372,348,1),ReportEdge);
            bool chatEnabled = PlanetChatReserved && (!FocusChat || !cleared && sim.GateUp);
            var remark = chatEnabled ? ReportRemark(r, cleared, record) : default;
            ReportText(new Rect(rx+16,389,90,26), chatEnabled ? remark.Name : UiText("출동 시간","Time"),
                13,chatEnabled ? remark.Color : "64d6ea");
            ReportText(new Rect(rx+111,389,254,26), chatEnabled ? remark.text :
                Mathf.CeilToInt((float)r.t)+UiText("초","s"),14);

            string upgrades = UiText("함선 강화","Upgrades") + (resultOptions > 0 ?
                UiText("  ·  구매 가능 ","  ·  Available ") + resultOptions : "");
            if (DeckKey(new Rect(x,442,448,60),upgrades,deckChip,true,resultOptions>0,true,null,true)) GoFlow(3);
            if (DeckKey(new Rect(rx,442,380,60),UiText("조종실로","Return to cockpit"),deckForward,false,resultOptions==0,true,null,true)) GoFlow(2);
            string hint = resultCheapest < 0 ? RunGoal() :
                sim.NodeName(resultCheapest) + (resultOptions > 0 ?
                UiText("  ·  가격 ","  ·  Cost ") + KNum.Fmt(sim.TileCost(resultCheapest)) :
                UiText("까지 ","  ·  ") + KNum.Fmt(Math.Ceiling(sim.TileCost(resultCheapest) - s.cash)) + UiText(" 부족"," more needed"));
            if (resultSecond >= 0 && resultOptions > 0 && sim.Frontier == 0 && s.runs > 1)
            {
                string quote = sim.NodeName(resultSecond) + "  " + KNum.Fmt(sim.TileCost(resultSecond));
                hint = sim.NodeName(resultCheapest) + "  " + KNum.Fmt(sim.TileCost(resultCheapest)) +
                    (resultOptions == 1 ? UiText("   /   더 모으면  ", "   /   Save for  ") : "   /   ") + quote;
            }
            Recess(new Rect(x,512,840,35),DeckDisplay);
            ReportText(new Rect(x+12,516,816,26),hint,14,"bed7e8",center);
        }

        void ReportNext(Rect r,float k,bool cleared)
        {
            bool boss = sim.GateUp;
            bool lastTry = boss && sim.S.gateRuns == 1;
            Color accent = boss ? ReportAlert : SweepGame.Cyan;
            Recess(r,DeckDisplay);
            Lamp(r.x+21,r.y+28,accent);
            string next = sim.M.endless ? UiText("무한 궤도","Endless orbit") : cleared && !sim.M.cleanReady ? SweepSim.ZoneName[sim.Frontier] + UiText(" 항로 개방"," route open") : UiText("다음 출동","Up next");
            ReportText(new Rect(r.x+34,r.y+16,154,24),next,14,"b7d1e7");
            if (!sim.M.cleanReady) ReportText(new Rect(r.x+193,r.y+16,170,24),sim.M.endless && !boss ? FloorLabel(sim.M.depth) : GateCount(),14,boss ? "ff9686" : "72deff",cost);
            if (boss)
            {
                float hp = Mathf.Clamp01((float)sim.S.gateFrac);
                ReportText(new Rect(r.x+17,r.y+48,266,29),sim.GateName,18);
                ReportText(new Rect(r.x+284,r.y+48,78,29),Mathf.Max(1, Mathf.RoundToInt(100*hp))+"%",17,"ffa68c",cost);
                var bar = new Rect(r.x+18,r.y+82,r.width-36,9);
                CastBox(bar,ReportEdge);
                bar.width *= Mathf.Lerp(1,hp,k);
                CastBox(bar,accent);
            }
            else if (!sim.M.cleanReady)
            {
                int total = sim.M.endless ? SweepSim.EndlessBossInterval - 1 : sim.PreparationRuns;
                int left = sim.M.endless ? sim.FloorsToBoss : sim.S.gateWait;
                ReportText(new Rect(r.x+17,r.y+48,r.width-34,29), UiText($"보스 등장까지 {left}회",$"{left} runs until the boss"),18);
                float w = (r.width-36-6*(total-1))/total;
                for (int i=0;i<total;i++)
                    CastBox(new Rect(r.x+18+i*(w+6),r.y+82,w,9),i<total-left ? accent : ReportEdge);
            }
            else ReportText(new Rect(r.x+17,r.y+51,r.width-34,34),GateCount(),19);
            string tip = lastTry ? UiText("마지막 도전 · 실패하면 GAME OVER","Last attempt · Failure means GAME OVER") :
                boss ? UiText("깎은 체력은 다음 도전에도 유지돼요.","Boss damage carries over to your next try.") :
                sim.M.cleanReady ? RunGoal() :
                sim.M.endless ? UiText($"{sim.M.depth+sim.FloorsToBoss}층에서 무작위 보스와 대결합니다.", $"Random boss on floor {sim.M.depth+sim.FloorsToBoss}.") :
                UiText($"보스는 {sim.BossAttemptRuns}번 안에 격파하세요.",$"Defeat the boss within {sim.BossAttemptRuns} attempts.");
            ReportText(new Rect(r.x+17,r.y+108,r.width-34,26),tip,14,lastTry ? "ff9883" : "a7c1d6");
        }
    }
}
