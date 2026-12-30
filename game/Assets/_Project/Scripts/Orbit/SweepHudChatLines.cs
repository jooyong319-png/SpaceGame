using SalvageRun.Orbit.Sim;
using UnityEngine;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        // Recurring viewers keep a handle, a colour and a point of view across screens.
        enum Viewer { Orbit, Scrap, Night, Dust, Saturn, Satellite, Chain, Skeptic, Tidy, Beam, Dad }
        static readonly string[] ChatNicks = { "궤도덕후", "고철왕", "야간근무", "먼지구름", "토성까지", "위성이", "연쇄장인", "케슬러싫어", "청소광", "빔빔", "애아빠" };
        static readonly string[] ViewerColors = { "73dfff", "ffc571", "c6a6ff", "f6a2c1", "f4cd84", "80e5c1", "ff9a82", "aebcff", "98d4b0", "85bbff", "ffd080" };

        static string ViewerName(Viewer viewer) =>
            viewer == Viewer.Dad ? UiText("애아빠","BabyDad") : Loc.T(ChatNicks[(int)viewer]);

        readonly struct Remark
        {
            public readonly Viewer viewer;
            public readonly string text;
            public string Name => ViewerName(viewer);
            public string Color => ViewerColors[(int)viewer];
            public Remark(Viewer v, string value) { viewer = v; text = value; }
            public Remark(Viewer v, string ko, string en) : this(v, UiText(ko, en)) { }
        }

        static Remark DockRemark(int index)
        {
            switch (index % 12)
            {
                case 0: return new Remark(Viewer.Scrap, "고철값 들어오는 소리가 제일 좋음", "That payday sound gets me every time");
                case 1: return new Remark(Viewer.Tidy, "이거 틀어 놓고 나도 방 치우는 중", "Cleaning my room with this on");
                case 2: return new Remark(Viewer.Night, "커피 타 왔어요 뭐 샀어요?", "Back with coffee. What’d we buy?");
                case 3: return new Remark(Viewer.Skeptic, "치약 광고 나오면 우리 고양이도 따라 울어", "My cat sings along to the toothpaste ad");
                case 4: return new Remark(Viewer.Dust, "창밖 멍하니 보다 또 한 판 다 봄", "Lost another run just staring out that window");
                case 5: return new Remark(Viewer.Beam, "나만 마우스로 같이 조준하냐 ㅋㅋ", "Anyone else aiming along with the mouse?");
                case 6: return new Remark(Viewer.Tidy, "책상은 다 치웠는데 바닥이 더 심각해짐", "Desk’s clean. Floor’s a disaster now");
                case 7: return new Remark(Viewer.Night, "나 이거 보느라 커피 또 식음", "Got distracted. Cold coffee again");
                case 8: return new Remark(Viewer.Orbit, "화면 구석에 달라붙은 게 내 모니터 먼지였음", "That speck in the corner was on my monitor");
                case 9: return new Remark(Viewer.Chain, "연쇄 끊길 때 나도 모르게 숨 내쉼", "I hold my breath till the chain breaks");
                case 10: return new Remark(Viewer.Scrap, "저 고철로 월세 내려면 몇 판이지", "How many runs would cover my rent?");
                default: return new Remark(Viewer.Satellite, "여기 조종석 앉아 보고 싶다 딱 한 번만", "I want one turn in that pilot’s seat");
            }
        }

        Remark PatternFollowup()
        {
            var b = sim.Boss;
            if (b.kind == BossPatternKind.MoonVault && b.step == 1 && b.targets.Count == 2)
                return b.targets[0].done
                    ? new Remark(Viewer.Beam, "오른쪽 하나 남았어!", "Hit the right thruster!")
                    : new Remark(Viewer.Beam, "왼쪽 하나 남았어!", "Hit the left thruster!");
            if (b.kind == BossPatternKind.IceFall)
                foreach (var hazard in sim.R.hazards)
                    if (hazard.Active && hazard.fragment)
                        return new Remark(Viewer.Chain, "갈라졌다! 조각도 쏴야 돼", "Split! Shoot the shards too.");
            return default;
        }

        Remark PatternRemark(BossPatternKind kind)
        {
            switch (kind)
            {
                case BossPatternKind.StationCore: return new Remark(Viewer.Beam, "가운데 동력로 열리면 세 발!", "Three hits on the open core!");
                case BossPatternKind.MoonVault: return chatMoonShield ?
                    new Remark(Viewer.Beam, "또 열린다! 양쪽 분사구 한 발씩!", "Again! One hit per thruster!") :
                    new Remark(Viewer.Orbit, "불 들어오면 양쪽 분사구 한 발씩!", "One hit per lit thruster!");
                case BossPatternKind.Sandstorm: return new Remark(Viewer.Beam, "빨간 드릴에 두 발!", "Two hits on the red drill!");
                case BossPatternKind.OreSeam: return new Remark(Viewer.Scrap, "금색 끝부터 반대쪽까지 쭉 그어!", "Drag between the gold tips!");
                case BossPatternKind.GreatSpot: return new Remark(Viewer.Dust, "소용돌이 한가운데 계속 쏴", "Keep firing into the eye!");
                case BossPatternKind.IceRing: return new Remark(Viewer.Satellite, "도는 얼음 두 개만 깨자!", "Break two orbiting crystals!");
                case BossPatternKind.EngineJump: return new Remark(Viewer.Orbit, "멈출 때마다 추진기 쏴!", "Hit the engine at each stop!");
                case BossPatternKind.Thunder: return new Remark(Viewer.Chain, "숫자 봐! 1번부터 셋 다 깨야 돼", "Hit them in order! 1, 2, 3!");
                case BossPatternKind.CometFall: return new Remark(Viewer.Dust, "혜성 머리 따라가면서 쏴!", "Aim for the comet’s head!");
                case BossPatternKind.IceFall: return new Remark(Viewer.Beam, "얼음 갈라지기 전에 세 발!", "Hit ice 3x before it splits!");
                case BossPatternKind.SolarBurst: return new Remark(Viewer.Chain, "불꽃 밝아지는 순서대로 쏴!", "Follow the flashes in order!");
                case BossPatternKind.RiftTear: return new Remark(Viewer.Orbit, "균열 양끝을 빠르게 한 발씩!", "Hit both rift ends quickly!");
                case BossPatternKind.Teleport: return new Remark(Viewer.Satellite, "보스 사라지면 미사일부터 쏴!", "When it jumps, shoot the missile!");
                case BossPatternKind.Charge: return new Remark(Viewer.Beam, "빨개진다! 본체 계속 쏴!", "Turning red! Hit the hull!");
                case BossPatternKind.Replica: return new Remark(Viewer.Satellite, "지직거리는 쪽이 복제야. 쟤부터!", "Shoot the flickering copy!");
                case BossPatternKind.AbsorbAttack: return new Remark(Viewer.Scrap, "끌려가는 보라색 잔해 쏴!", "Shoot the purple debris it pulls in!");
                case BossPatternKind.Targets: return new Remark(Viewer.Chain, "중계기 다 깨야 보스가 회복 못 해", "Break all relays to stop healing!");
                default: return default;
            }
        }

        Remark ReportRemark(SweepRun run, bool cleared, bool record)
        {
            if (cleared)
            {
                if (sim.M.endless) return new Remark(Viewer.Orbit, UiText($"{sim.M.depth-1}층 돌파! 다음은 누가 나오려나", $"Floor {sim.M.depth-1} clear! Who’s next?"));
                if (sim.M.cleanReady) return new Remark(Viewer.Night, "마지막 관문까지 다 담았어요", "Got the last gate on tape");
                if (run.launchGate != null && run.launchGate.dead && run.gateT > run.t - 1)
                    return new Remark(Viewer.Night, "와 끝까지 버티더니 잡았네", "What a finish!");
                if (run.launchOrbit == 1) return new Remark(Viewer.Satellite, "착륙선 치웠다! 화성 가자", "Lander down! On to Mars");
                return new Remark(Viewer.Orbit, "길 열렸다. 다음은 어디야?", "Route’s open! Where to next?");
            }
            if (run.launchGate != null && sim.GateUp)
            {
                if (sim.BossRank == 1 && chatMoonShield)
                    return new Remark(Viewer.Beam, "다음엔 양쪽 분사구부터 쏘자", "Hit both jets to stop the shield.");
                int pct = UnityEngine.Mathf.CeilToInt((float)(sim.S.gateFrac * 100));
                if (pct < 100)
                    return new Remark(Viewer.Night, UiText($"다음 판 보스 체력 {pct}%부터야", $"Boss starts at {pct}% HP next run"));
                return new Remark(Viewer.Beam, "다음엔 열릴 때 노려 보자", "Catch the next opening.");
            }
            if (record) return new Remark(Viewer.Chain, UiText($"{run.chainBest}연쇄? 이건 저장해야지", $"{run.chainBest} in a row! Clipped."));
            if (sim.GateUp) return new Remark(Viewer.Orbit, "다음 출동에 보스 뜬다", "Boss on the next flight.");
            if (sim.S.runs == 1 && resultOptions > 0 && resultCheapest >= 0 &&
                SweepSim.Nodes[resultCheapest].id == "c_pow" && sim.Lv("c_pow") == 0)
                return new Remark(Viewer.Beam, "첫 월급이다 ㅋㅋ 주포 올릴까?", "First payday! Upgrade the main gun?");
            if (run.cFuel > 0)
                return new Remark(Viewer.Satellite, UiText($"연료통 {run.cFuel}개 챙긴 거 봤어", $"You picked up {run.cFuel} fuel cans."));
            if (run.broke > 0 && run.payout > 0)
                return new Remark(Viewer.Scrap, UiText($"이번 판에 {KNum.Fmt(run.payout)} 벌었네", $"{KNum.Fmt(run.payout)} from that run."));
            return new Remark(Viewer.Night, "나 다음 판도 보고 갈게", "Staying for another run.");
        }

        int chatSuggestedKey = -1, chatFocusKey = -1;
        float chatFocusUntil;
        Rect chatAction;
        bool chatHover;

        void EndSuggestion(bool remove = false)
        {
            if (chatSuggestedStat < 0) return;
            for (int i = chat.Count - 1; i >= 0; i--)
            {
                var c = chat[i];
                if (!c.suggestion) continue;
                if (remove) chat.RemoveAt(i);
                else { c.suggestion = false; c.displayStyle = null; chat[i] = c; }
            }
            chatSuggestedStat = chatSuggestedKey = chatFocusKey = -1;
            chatHover = false;
            chatAction = Rect.zero;
        }

        PlanetSkillLayout ChatLayout => routeBoardState == sim.S && routeBoardShip == sim.Ship && planetLayout != null
            ? planetLayout : PlanetSkillLayout.ForShip(sim);

        bool SuggestionAvailable()
        {
            if (circuitReady && circuitState == sim.S && !circuitVisible.Contains(chatSuggestedKey)) return false;
            if (chatSuggestedKey < 0 || sim.S.main < 0 || !sim.R.over || sim.S.dead || sim.M.cleanReady) return false;
            var layout = ChatLayout;
            return layout.byStage.TryGetValue(chatSuggestedKey, out var n) && n.stat == chatSuggestedStat &&
                sim.S.lv[n.stat] < n.level && CircuitStepReady(n) && sim.State(n.stat) == NodeSt.Can;
        }

        // Navigation only. A second, separate click on a circuit node is required to buy.
        bool LocateSuggestion()
        {
            if (flow != 3 || !PlanetChatReserved || !SuggestionAvailable() ||
                !circuitVisible.Contains(chatSuggestedKey) || !circuitPoints.TryGetValue(chatSuggestedKey, out var point)) return false;
            circuitFocusNext = -1;
            circuitDragArmed = circuitDragging = false;
            circuitZoomGoal = Mathf.Max(1.25f, circuitZoomGoal);
            // Keep nearby nodes in view. Only a distant or obscured node needs the full pan.
            var target = circuitOrigin + circuitPanGoal + point * circuitZoomGoal;
            var center = planetArea.center;
            var inset = planetArea.size * .24f;
            bool nearby = planetArea.Contains(target) && !BehindChat(CircuitSquare(target, 52));
            if (nearby)
            {
                center.x = Mathf.Clamp(target.x, center.x-inset.x, center.x+inset.x);
                center.y = Mathf.Clamp(target.y, center.y-inset.y, center.y+inset.y);
                if (BehindChat(CircuitSquare(center, 52))) center.x = planetArea.center.x;
            }
            circuitPanGoal = center - circuitOrigin - point * circuitZoomGoal;
            planetTipPlaced = false;
            chatFocusKey = chatSuggestedKey;
            chatFocusUntil = Time.unscaledTime + 3;
            return true;
        }

        void ChatCircuitInput(Event e)
        {
            chatHover = GUI.enabled && !skillPanelClosing && !settingsOpen && !newsOpen &&
                circuitChatVisible && chatSuggestedKey >= 0 && Time.frameCount - lastChatFrame <= 1 &&
                chatAction.Contains(circuitMouse) && circuitVisible.Contains(chatSuggestedKey);
            if (!chatHover || e.type != EventType.MouseDown || e.button != 0) return;
            if (LocateSuggestion()) OrbitSfx.Play("tick", .45f);
            e.Use();
        }

        // Only suggest a step available on the current ship, at its current price.
        void SuggestUpgrade()
        {
            if (sim.S.runs == 0 || sim.M.cleanReady || sim.S.dead || sim.S.main < 0) return;
            int best = -1, key = -1, ranking = 0;
            foreach (var n in ChatLayout.stages)
            {
                int i = n.stat;
                if (sim.S.lv[i] >= n.level || chatSuggested.Contains(i) || !CircuitStepReady(n)
                    || sim.State(i) != NodeSt.Can) continue;
                if (circuitReady && circuitState == sim.S && !circuitVisible.Contains(n.key)) continue;
                int score = SuggestionPriority(SweepSim.Nodes[i].id);
                int route = SweepSim.SkillRoute(i);
                if (score == 8 && route >= 0 && SweepSim.ResearchZones[route] < sim.Frontier) score = 6;
                if (score > ranking) { ranking = score; best = i; key = n.key; }
            }
            if (best < 0) return;
            chatSuggested.Add(best);
            var line = SkillSuggestion(SweepSim.Nodes[best].id);
            EndSuggestion(true);
            if (Say(line, force:true, suggestion:true))
            {
                chatSuggestedStat = best;
                chatSuggestedKey = key;
            }
        }

        int SuggestionPriority(string id)
        {
            switch (id)
            {
                case "boss_runs": return sim.GateUp && sim.S.gateRuns == 1 ? 11 : 0;
                case "c_pow": return sim.GateUp || sim.S.runs == 1 ? 10 : 5;
                case "auto_pilot": return 9;
                case "w_laser": case "d_n": case "b_n": case "n_seed":
                case "w_chain": case "w_rail": case "w_orb": case "w_clus": case "w_mine": case "w_frz":
                case "c_spin": case "v_volley": return sim.Lv(id) == 0 ? 8 : 0;
                case "c_fuel": return sim.GateUp || sim.CompletedRun?.lostToBoss > 0 ? 7 : 3;
                case "c_rad": return sim.S.lastChain >= 8 ? 6 : 4;
                case "e_val": return sim.GateUp ? 0 : 5;
                case "auto_fuel": case "auto_speed": case "auto_cluster": case "auto_value":
                case "auto_boss": case "auto_scan": case "auto_hazard": return game.autoMode ? 6 : 0;
                case "o_density": return sim.GateUp ? 0 : sim.Lv("o_wide") >= 6 ? 4 : 1;
                case "o_wide": return sim.GateUp ? 0 : 2;
                default: return 0;
            }
        }

        Remark SkillSuggestion(string id)
        {
            switch (id)
            {
                case "boss_runs": return new Remark(Viewer.Night, "이거 찍으면 보스 한 번 더 도전 가능", "This buys us one more boss try");
                case "c_pow": return sim.GateUp ?
                    new Remark(Viewer.Beam, "보스전이면 난 주포 위력 한 표", "Boss next. I’d boost the main gun") :
                    new Remark(Viewer.Beam, "난 주포 위력부터 올릴래", "I’d boost the main gun first");
                case "w_laser": return new Remark(Viewer.Beam, "레이저면 한 줄로 쭉 뚫리겠는데?", "Laser for a whole row at once?");
                case "w_rail": return new Remark(Viewer.Beam, "장갑 뚫으려면 레일건 어때?", "Railgun for that armor?");
                case "w_orb": return new Remark(Viewer.Dust, "몰린 자리에 궤도 포격 써 보자", "Try orbital strikes on groups.");
                case "w_clus": return new Remark(Viewer.Chain, "흩어진 건 분열탄으로 잡자", "Split shots for strays?");
                case "w_chain": return new Remark(Viewer.Satellite, "잔해 몰린 데 전격 구체 한 번 써 보자", "Tesla orb for that cluster?");
                case "w_frz": return new Remark(Viewer.Satellite, "빠른 건 냉동으로 묶을까?", "Freeze the fast ones?");
                case "w_mine": return new Remark(Viewer.Satellite, "지나갈 자리에 기뢰 깔면 어때?", "Mines in their path?");
                case "v_volley": return new Remark(Viewer.Beam, "보스 멈췄을 때 전탄 발사 어때?", "Full salvo when the boss stops?");
                case "c_spin": return new Remark(Viewer.Beam, "계속 누르고 쏠 거면 예열 포신!", "Long bursts? Try preheating.");
                case "auto_boss": return new Remark(Viewer.Orbit, "보스 추적 찍으면 본체는 AUTO가 조준해", "Boss tracking aims at the hull");
                case "auto_scan": return new Remark(Viewer.Satellite, "고속 탐색 찍으면 표적 빨리 바뀐다", "Scan faster, switch faster.");
                case "auto_cluster": return new Remark(Viewer.Chain, "밀집 분석으로 몰린 데부터 노리자", "Scan for clusters first?");
                case "auto_value": return new Remark(Viewer.Scrap, "가치 분석 찍고 비싼 것부터 먹자", "Value scans for better payouts.");
                case "auto_hazard": return new Remark(Viewer.Scrap, "일반 출동 때 위험 잔해는 AUTO에 맡길까?", "Let AUTO spot hazards on scrap runs?");
                case "d_n": return new Remark(Viewer.Satellite, "작은 잔해는 드론한테 맡기자", "Let drones handle the small stuff");
                case "b_n": return new Remark(Viewer.Dust, "블랙홀로 한데 모으면 재밌겠다", "Try a black hole on that pile!");
                case "n_seed": return new Remark(Viewer.Dust, "초신성은 잔해 먹고 커진대", "Supernovas grow as we break debris");
                case "auto_pilot": return new Remark(Viewer.Night, "AUTO 살 돈 모였다 손목 좀 쉬자", "We can afford AUTO. Rest that wrist");
                case "c_fuel": return new Remark(Viewer.Night, "연료 늘려서 2초만 더 쏘자", "Two more seconds to shoot?");
                case "c_rad": return sim.Ship == SweepSim.HarpoonShip ?
                    new Remark(Viewer.Chain, "작살 더 많이 튕기게 하자", "More bounces for the harpoon?") : sim.Ship == SweepSim.MissileShip ?
                    new Remark(Viewer.Chain, "미사일이 더 멀리서도 표적 찾게 할까?", "Longer lock-on range for missiles?") :
                    new Remark(Viewer.Chain, "빔 범위 넓히면 여럿 맞겠다", "A wider beam could hit a whole group");
                case "e_val": return new Remark(Viewer.Scrap, "고철값부터 올려 놓으면 쏠쏠해", "More per scrap adds up fast.");
                case "auto_speed": return new Remark(Viewer.Satellite, "AUTO 조준 더 빨라지는 칸 있네", "Can we speed up AUTO’s aim?");
                case "auto_fuel": return new Remark(Viewer.Night, "연료 30% 남으면 AUTO가 연료통부터 노린대", "AUTO can target fuel at 30% left");
                case "o_density": return new Remark(Viewer.Scrap, "궤도 휑한데 잔해 밀집 찍어 볼까?", "Looks empty. More debris?");
                case "o_wide": return new Remark(Viewer.Scrap, "궤도 넓혀서 잔해 더 찾아볼까?", "Wider orbit for more debris?");
                default: return default;
            }
        }

        void ChatSkillPurchased(int stat)
        {
            if (!PlanetChatReserved) return;
            string id = SweepSim.Nodes[stat].id;
            bool reply = chatSuggestedStat == stat;
            EndSuggestion(!reply || FocusChat);
            bool first = sim.S.lv[stat] == 1;
            int route = SweepSim.SkillRoute(stat);
            bool debut = first && (id == "auto_pilot" || id == "boss_runs" ||
                route >= 0 && SweepSim.SkillRoutes[route][0] == id);
            float now = Time.unscaledTime;
            chatNext = now + 10;
            chatSkillPending = false;
            if (now < chatPurchaseNext && !reply && !debut) return;
            if (FocusChat) return;
            var comment = PurchaseRemark(id, reply);
            if (string.IsNullOrEmpty(comment.text)) return;
            chatPurchaseNext = now + 3;
            // A burst of purchases deserves one response to the latest meaningful change.
            reactions.Clear();
            React(comment, .38f, stat);
            if (id == "d_n" && first)
                React(new Remark(Viewer.Dust, "ㅋㅋㅋ 콩이들 찬성", "Team Beans!"), 1.9f, stat);
        }

        Remark PurchaseRemark(string id, bool reply)
        {
            switch (id)
            {
                case "auto_pilot": return new Remark(Viewer.Night, "드디어 손목도 퇴근이다 ㅋㅋ", "My wrist can finally clock out");
                case "boss_runs": return new Remark(Viewer.Night, "와 한 번 더 기회 생겼다", "Another attempt. That's huge.");
                case "prep_runs": return new Remark(Viewer.Scrap, "준비할 시간이 한 판 더 생겼네", "One more run to save up.");
                case "c_fuel": return new Remark(Viewer.Night, "2초 벌었다. 은근 길어 이거", "Two seconds. More than it sounds.");
                case "c_pow": return new Remark(Viewer.Beam, reply ? "오 내 말 듣고 찍었어 ㅋㅋ" : "주포 세졌다 다음 판 궁금함", reply ? "You took my advice!" : "Can’t wait to see that gun in action");
                case "c_rad": return sim.Ship == SweepSim.HarpoonShip ?
                    new Remark(Viewer.Chain, "작살 더 튕기겠네", "Extra bounces!") : sim.Ship == SweepSim.MissileShip ?
                    new Remark(Viewer.Chain, "이제 더 멀리서도 잡히겠다", "Longer lock-on range!") :
                    new Remark(Viewer.Chain, "붙어 있는 건 빔 한 번이면 되겠다", "Catch the whole bunch in one beam.");
                case "d_n": return sim.Lv(id) > 1 ?
                    new Remark(Viewer.Satellite, UiText($"이제 드론이 {sim.DroneCount}대야 ㅋㅋ", $"{sim.DroneCount} drones now!")) :
                    new Remark(Viewer.Satellite, "쟤네 콩이들이라고 부르자", "Can we call them the Beans?");
                case "w_laser": return new Remark(Viewer.Chain, "레이저 샀다 ㅋㅋ 어디까지 뚫릴까", "Let’s line up that laser!");
                case "b_n": return new Remark(Viewer.Dust, "블랙홀 한 번에 몇 개나 빨아들일까", "How much will one black hole pull in?");
                case "n_seed": return new Remark(Viewer.Dust, "우리도 이제 별 키운다 ㅋㅋ", "We get to grow a star now");
                case "e_val": return new Remark(Viewer.Scrap, "같은 고철인데 더 받는 거지 ㅋㅋ", "Same scrap, better pay.");
                case "o_density": return new Remark(Viewer.Orbit, "이제 한 발에 몇 개씩 터지겠네", "Now we can hit a bunch with one shot.");
                case "o_wide": return new Remark(Viewer.Orbit, "이제 바깥쪽 잔해도 보이겠다", "More room to hunt for scrap");
                case "w_chain": return new Remark(Viewer.Satellite, "번개가 몇 개까지 옮겨 갈까?", "How far will the lightning jump?");
                case "w_frz": return new Remark(Viewer.Satellite, "얼어붙는 거 가까이서 보고 싶다", "I want to see that freeze up close.");
                case "v_volley": return new Remark(Viewer.Beam, "전탄 발사 보스한테 써 보자", "Save a volley for the boss.");
                case "auto_speed": return new Remark(Viewer.Night, "AUTO가 얼마나 빨라졌나 보자", "Let’s see how fast AUTO aims now");
                case "auto_fuel": return new Remark(Viewer.Night, "이제 연료 모자라면 알아서 찾겠네", "AUTO can grab fuel when we’re low!");
                default: return default;
            }
        }
    }
}
