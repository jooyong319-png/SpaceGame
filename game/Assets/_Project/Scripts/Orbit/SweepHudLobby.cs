using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🚪 로비 — 켜면 여기부터: 이어하기 · 새로 시작 · 설정 · 끝내기 (09-24 사장님 19번)
    // 시안 https://claude.ai/artifact/CthkM2c8KDnFcaxG8m5zJt — 왼쪽에 이름과 단추, 오른쪽은 창밖 궤도가 그대로 돈다
    public partial class SweepHud
    {
        public bool lobby = true;
        float lobbyT; public bool wipeAsk;                                        // 새로 시작 — 확인 창 (09-25 사장님 「동의를 물으면 되지」)

        bool HasProgress => sim.M.totalRuns > 0 || sim.S.runs > 0 || sim.M.clone > 1;

        float lobbyExitAt = -10;
        void LobbyContinue()
        {
            lobbyExitAt = Time.unscaledTime;
            lobby = false; flow = 2;
            OrbitSfx.Play("launch", 0.6f);
        }

        void Lobby()
        {
            float dt = UiDt; lobbyT += dt;
            bool en0 = GUI.enabled; GUI.enabled = en0 && !wipeAsk;
            float a = Mathf.Clamp01(lobbyT / 0.6f);
            // 왼쪽 어두운 판 — 오른쪽으로 갈수록 옅게
            for (int i = 0; i < 24; i++)
            {
                float k = i / 23f;
                GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.92f * (1 - Mathf.SmoothStep(0f, 1f, (k - 0.42f) / 0.58f)) * a);   // 이름 · 단추 뒤는 진하게, 오른쪽으로 옅게
                GUI.DrawTexture(new Rect(i * vw * 0.025f, 0, vw * 0.025f + 1, RefH), white);
            }
            GUI.color = new Color(1, 1, 1, a);
            float x = Mathf.Max(48, ox + 40);
            // 이름
            title.fontSize = 58; title.alignment = TextAnchor.UpperLeft;
            GUI.color = new Color(1f, 0.76f, 0.3f, 0.25f * a); Lbl(new Rect(x + 2, 96, 520, 80), Loc.T("궤도 청소부"), title);
            GUI.color = new Color(1, 1, 1, a); Lbl(new Rect(x, 94, 520, 80), Loc.T("<color=#ffdf95>궤도 청소부</color>"), title);
            title.alignment = TextAnchor.MiddleCenter; title.fontSize = 34;
            if (!Loc.En) Lbl(new Rect(x + 4, 162, 400, 20), "<size=12><color=#8a93a3>O R B I T   S W E E P E R</color></size>", label);   // 🌐 영어면 큰 제목과 같은 말이라 뺀다

            float y = 240, w = 320, h = 54;
            bool Btn(string main, string sub, bool primary, bool destructive=false)
            {
                var r = new Rect(x, y, w, h); y += h + 10;
                bool ov = GUI.enabled && r.Contains(Event.current.mousePosition);
                GUI.color = new Color(0.04f, 0.055f, 0.08f, 0.9f * a); GUI.DrawTexture(r, white);
                Frame(r, primary ? new Color(1f, 0.76f, 0.35f, (ov ? 1f : 0.7f) * a) : new Color(0.3f, 0.34f, 0.42f, (ov ? 1f : 0.7f) * a), ov ? 2 : 1);
                if (ov) { GUI.color = new Color(1f, 0.76f, 0.35f, 0.08f * a); GUI.DrawTexture(r, white); }
                GUI.color = new Color(1, 1, 1, a);
                Lbl(new Rect(r.x + 16, r.y + (sub == null ? 11 : 4), r.width - (primary ? 100 : 32), 28), "<size=" + (primary ? 19 : 16) + "><b>" + (primary ? "<color=#ffdf95>" + main + "</color>" : main) + "</b></size>", label);
                if (primary)
                {
                    var key = new Rect(r.xMax-70, r.y+8, 56, 19);
                    Frame(key, new Color(1,.76f,.35f,.65f*a), 1);
                    GUI.color = new Color(1,1,1,a);
                    Lbl(key, "<size=12><color=#ffdf95>SPACE</color></size>", center);
                }
                if (sub != null) Lbl(new Rect(r.x + 16, r.y + 30, r.width - 26, 18), (destructive?"<color=#ffad89>":"<color=#b3c6d9>") + Fit(sub, 12, r.width - 26, label) + "</color>", label);
                return Bt(r, GUIContent.none, GUIStyle.none);
            }
            if (HasProgress)
            {
                int min = Mathf.RoundToInt((float)sim.M.playSeconds / 60f);
                string elapsed = min >= 60 ? UiText($"{min/60}시간 {min%60}분", $"{min/60}h {min%60}m") : UiText($"{min}분", $"{min}m");
                string next = sim.EndlessRetired ? UiText("무한 궤도 정산","Endless settlement") :
                    sim.S.dead ? UiText("게임 오버 · 정산","Game over · Settlement") :
                    sim.M.endless ? FloorLabel(sim.M.depth)+" · "+(sim.GateUp ? UiText("보스전","Boss") :
                        UiText("다음 보스 ","Boss on ")+FloorLabel(sim.M.depth+sim.FloorsToBoss)) :
                    SweepSim.Orbits[sim.LaunchOrbit].name+" · "+GateCount();
                string info = next + "  ·  " + elapsed;
                if (Btn(Loc.T("이어하기"), info, true)) LobbyContinue();
                if (Btn(UiText("기록 초기화","Reset save"), UiText("진행 상황과 수집 기록 모두 삭제", "Erase all progress and collections"), false,true)) { wipeAsk = true; OrbitSfx.Play("tick", 0.7f); }
            }
            else if (Btn(Loc.T("시작하기"), Loc.T("청소부의 첫 출동"), true)) LobbyContinue();
            if (DiaryAvailable && Btn(UiText("서 PD의 일기","Seo’s diary"),null,false)) OpenDiary();
            if (Btn(Loc.T("설정"), null, false)) { settingsOpen = true; OrbitSfx.Play("tick", 0.6f); }
            if (Btn(Loc.T("끝내기"), null, false)) { game.Save(); Application.Quit(); }
            string footer=UiText("오늘도 궤도는 깨끗합니다", "The orbit is clean today, too.");
            if(HasProgress && sim.M.bestZone>0 && sim.M.bestChain>0)
            {
                footer=UiText("최고 연쇄  ×","Best chain  ×")+sim.M.bestChain;
                if (!reduceMotion && (int)(lobbyT/7)%2==1)
                    for(int i=sim.M.news.Count-1;i>=0;i--)
                    {
                        var item=sim.M.news[i];
                        if(!item.read || item.kind=="scoop")continue;
                        string head=ArchiveCopy(item).head;
                        if(!string.IsNullOrEmpty(head) && head.Length<=36)footer=head;
                        break;
                    }
            }
            Lbl(new Rect(x, RefH-35, 384, 20),Fit("<color=#a3b5c8>v"+Application.version+"   ·   "+footer+"</color>",12,380,label),label);
            GUI.enabled = en0;
            GUI.color = Color.white;
        }

        void ProtectedSavePanel()
        {
            GUI.color = Color.white;
            var box = new Rect(vw / 2 - 280, RefH / 2 - 100, 560, 200);
            GUI.color = new Color(.03f,.065f,.11f,.98f);
            GUI.DrawTexture(box, white);
            GUI.color = Color.white;
            Frame(box, new Color(1,.7f,.3f), 2);
            string explanation = game.SaveStatus == OrbitSaveStore.Result.Newer
                ? UiText("더 최신 버전의 기록입니다. 게임을 업데이트하세요.", "This save needs a newer version. Please update the game.")
                : game.SaveStatus == OrbitSaveStore.Result.Damaged
                ? UiText("저장과 백업을 읽을 수 없습니다. 기록을 보존했습니다.", "Unreadable save and backup. Both have been kept.")
                : UiText("저장 폴더의 접근 권한과 디스크 상태를 확인하세요.", "Check disk space and access to the save folder.");
            if (game.SaveFailed)
                explanation = UiText("저장 공간과 권한을 확인하세요. 지금 종료하면 진행을 잃을 수 있어요.", "Check disk space and permissions. Quitting may lose progress.");
            Lbl(new Rect(box.x+12,box.y+18,536,36), game.SaveFailed ? UiText("저장 실패", "Save failed") : UiText("저장 기록 보호", "Save protected"), center);
            Lbl(new Rect(box.x+12,box.y+62,536,40), Fit(explanation,14,526,center), center);
            if (Bt(new Rect(box.x+32,box.y+132,228,42), UiText("다시 시도","Retry"), btn))
            {
                if (game.SaveBlocked) game.RetryLoad(); else game.Save();
            }
            if (Bt(new Rect(box.x+300,box.y+132,228,42), UiText("끝내기","Quit"), btn)) Application.Quit();
        }

        void WipeConfirm()
        {
            GUI.color = new Color(0, 0, 0, 0.65f); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white);
            var w = new Rect(vw / 2 - 230, RefH / 2 - 130, 460, 250);
            GUI.color = new Color(0.06f, 0.05f, 0.05f, 0.98f); GUI.DrawTexture(w, white); Frame(w, new Color(1f, 0.42f, 0.35f), 2); GUI.color = Color.white;
            Lbl(new Rect(w.x, w.y + 18, w.width, 30), Loc.T("<size=20><b><color=#ffb3a8>정말 처음부터 할까요?</color></b></size>"), center);
            Lbl(new Rect(w.x + 30, w.y + 60, w.width - 60, 20), Loc.T("<size=13>아래 내용이 모두 삭제되며 되돌릴 수 없음</size>"), center);
            string lost = UiText("현재 방송과 모든 강화", "Current broadcast and upgrades")
                + "\n" + UiText("장식 · 테이프 · 업적 · 기사 · 일기", "Keepsakes, tapes, achievements, news and diary")
                + "\n" + UiText("최고 연쇄와 무한 궤도 기록", "Best chain and endless records");
            Lbl(new Rect(w.x + 30, w.y + 88, w.width - 60, 70), "<size=13><color=#c8d0dc>" + lost + "</color></size>", center);
            var al = btn.alignment; btn.alignment = TextAnchor.MiddleCenter;
            if (Bt(new Rect(w.x + 30, w.yMax - 62, 190, 40), Loc.T("<size=14><color=#ffb3a8>지우고 새로 시작</color></size>"), btn)) { if (game.WipeAll()) { wipeAsk = false; LobbyContinue(); } }
            var cancel=new Rect(w.xMax-220,w.yMax-62,190,40);
            bool outside=Event.current.type==EventType.MouseDown && !w.Contains(Event.current.mousePosition);
            if (outside) Event.current.Use();
            if (Bt(cancel,Loc.T("<size=14>취소</size>"),btn) || outside) { wipeAsk=false; OrbitSfx.Play("tick",.6f); }
            Frame(cancel,ReportMint,2);
            btn.alignment = al;
        }
    }
}
