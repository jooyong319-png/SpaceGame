using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        bool diaryOpen;
        string diaryPageText;
        string[] diaryRows;
        int diaryType;
        float diaryLeading, diaryWheelAt;
        bool DiaryAvailable => sim.M.legend > 0 && !sim.M.awaitingSignOff;
        int DiaryPage => Mathf.Clamp(sim.M.diaryPage,0,SeoDiary.Pages.Length-1);

        void OpenDiary()
        {
            if (!DiaryAvailable) return;
            diaryOpen = true;
            OrbitSfx.PlayPitch("tick",.54f,1.17f);
        }
        void CloseDiary()
        {
            diaryOpen = false;
            game.Save();
            OrbitSfx.PlayPitch("tick",.43f,.93f);
        }
        void TurnPage(int i)
        {
            if (i == DiaryPage || i < 0 || i >= SeoDiary.Pages.Length) return;
            sim.M.diaryPage = i;
            OrbitSfx.PlayPitch("tick",.35f,1.09f);
        }
        void DiaryInput()
        {
            var key = Keyboard.current;
            if (key == null) return;
            if (key.escapeKey.wasPressedThisFrame) CloseDiary();
            else if (key.leftArrowKey.wasPressedThisFrame || key.pageUpKey.wasPressedThisFrame) TurnPage(DiaryPage-1);
            else if (key.rightArrowKey.wasPressedThisFrame || key.pageDownKey.wasPressedThisFrame || key.spaceKey.wasPressedThisFrame) TurnPage(DiaryPage+1);
            else if (key.homeKey.wasPressedThisFrame) TurnPage(0);
            else if (key.endKey.wasPressedThisFrame) TurnPage(SeoDiary.Pages.Length-1);
        }

        void DiaryStar(float x,float y,int size)
        {
            for (int j=0;j<7;j++)
            {
                int bits = j switch { 0=>8, 1=>28, 2=>127, 3=>62, 4=>28, 5=>54, _=>34 };
                for (int k=0;k<7;k++) if ((bits & (1<<k))!=0)
                    CastBox(new Rect(x+k*size,y+j*size,size,size),j==6?new Color(.9f,.57f,.2f):CastGold);
            }
        }

        void DrawDiary()
        {
            var e = Event.current;
            if (e.type == EventType.ScrollWheel)
            {
                if (Time.unscaledTime>diaryWheelAt && e.delta.y!=0)
                {
                    TurnPage(DiaryPage+(e.delta.y>0?1:-1));
                    diaryWheelAt = Time.unscaledTime+.19f;
                }
                e.Use();
            }
            CastFill(AirDark);
            float x = Mathf.Round(vw/2)-450;
            ReportCard(new Rect(x,34,900,532),CloneTeal);
            CastBox(new Rect(x+206,35,693,530),new Color(.055f,.092f,.137f));
            var face = CastArt("news/anchor_b0");
            if (face!=null) GUI.DrawTexture(new Rect(x+18,50,56,56),face,ScaleMode.ScaleToFit);
            ReportText(new Rect(x+80,54,116,24),UiText("서 PD","Producer Seo"),16,"9ef4d6");
            ReportText(new Rect(x+80,79,116,22),UiText("개인 기록","Private file"),13,"98aebc");
            int page=DiaryPage;
            int count=SeoDiary.Pages.Length;
            for(int k=0;k<count;k++)
            {
                var r=new Rect(x+19+86*(k/12),126+32*(k%12),80,27);
                bool active=page==k;
                bool hover=r.Contains(e.mousePosition);
                if (active || hover) CastBox(r,active ? new Color(.13f,.31f,.33f) : new Color(.13f,.18f,.24f));
                if (active) CastBox(new Rect(r.x,r.y,3,r.height),CloneTeal);
                var entry=SeoDiary.Pages[k];
                string shortDate=entry.date.Replace("월 "," / ").Replace("일","");
                ReportText(r,shortDate,14,active?"adffe0":hover?"ffffff":"a7bcd0",center);
                if (Bt(r,GUIContent.none,GUIStyle.none)) TurnPage(k);
            }
            ReportText(new Rect(x+580,60,106,34),$"{page+1} / {count}",15,"a9cadf",cost);
            if(page==11 && count>12) ReportText(new Rect(x+12,514,181,36),UiText("다음은 오른쪽 첫 줄 ↗","Next column  ›"),12,"ffcf76",center);
            var current=SeoDiary.Pages[page];
            ReportText(new Rect(x+239,58,338,39),Loc.En?current.englishDate:current.date,26,"ffe4a4");
            DiaryStar(x+704,67,3);
            if (ReportButton(new Rect(x+746,55,130,35),UiText("닫기  Esc","Close  Esc"),false)) CloseDiary();
            CastBox(new Rect(x+239,109,625,1),new Color(.26f,.36f,.45f));
            var content = Loc.En?current.en:current.ko;
            if (diaryPageText!=content)
            {
                diaryPageText=content;
                for (diaryType=19;diaryType>=13;diaryType--)
                {
                    diaryRows=KWrap(content,diaryType,619).Split('\n');
                    float units=0;
                    foreach(var row in diaryRows) units+=row.Length==0?.53f:1;
                    diaryLeading=Mathf.Min(diaryType+10,355/units);
                    if (diaryLeading>=diaryType+4) break;
                }
            }
            float y=129;
            foreach(string row in diaryRows)
            {
                if (row.Length>0) ReportText(new Rect(x+240,Mathf.Round(y),624,diaryType+8),row,diaryType,"e4eef3");
                y+=diaryLeading*(row.Length==0?.53f:1);
            }
            CastBox(new Rect(x+239,500,625,1),new Color(.26f,.36f,.45f));
            ReportText(new Rect(x+12,519,180,27),(page+1).ToString("00")+"   /   "+count,14,"87b5b8",center);
            if (page>0 && ReportButton(new Rect(x+239,514,114,36),UiText("◀  이전","◀  Prev"),false)) TurnPage(page-1);
            ReportText(new Rect(x+370,517,360,28),UiText("←  →    또는 마우스 휠","←  →    or mouse wheel"),13,"9badbd",center);
            if (page+1<count && ReportButton(new Rect(x+751,514,114,36),UiText("다음  ▶","Next  ▶"),false)) TurnPage(page+1);
        }
    }
}
