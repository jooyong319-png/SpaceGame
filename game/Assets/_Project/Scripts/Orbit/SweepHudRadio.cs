using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        const float RadioHold = 7.6f;
        static readonly string[] RadioSamples = { "A01", "D01", "A21" };
        SweepState radioOwner;
        string radioId, radioOverride, wrapSource, wrapped;
        float radioT, radioSoundAt;
        int radioSize;
        bool radioReply, answeringNow, cuePlayed;
        float radioAge, radioKickAt;
        int spokenChars;
        bool Talking => radioOwner==sim.S && radioT>0 && RadioVisible;
        float PageEnd => answeringNow ? timing.answerDone : timing.done;
        bool PageReady => radioAge+.001f>=PageEnd;
        void FinishReturn()
        {
            if(!radioReply && ChatMode==ChatFull && radioOverride==null) ReturnChat(radioId);
            ClearRadio();
        }
        void AdvanceRadio()
        {
            if(!Talking)return;
            if(!PageReady)
            {
                radioAge=PageEnd;
                PlayReturnCue();
            }
            else if(!answeringNow && !string.IsNullOrEmpty(pilotLine))
            {
                answeringNow=true;
                radioAge=timing.answer;
                spokenChars=0;
                radioSoundAt=radioAge;
                OrbitSfx.Play("mic_open",.7f);
            }
            else FinishReturn();
        }

        void PlayReturnCue()
        {
            if(cuePlayed || answeringNow || radioAge<(timing.split?timing.second:timing.start)) return;
            cuePlayed=true;
            radioKickAt=Time.unscaledTime;
            string cue=radioId switch
            {
                "A01" or "A12" or "A22"=>"mic_open",
                "A02" or "A08" or "A10" or "A15" or "C10"=>"drawer",
                "A04" or "A17" or "C07"=>"glass_ping",
                "A09" or "A11" or "A19" or "C06"=>"tape_click",
                "A14" or "A06"=>"screen_tune",
                _=>null
            };
            if(cue!=null)OrbitSfx.Play(cue,.68f);
        }
        void RadioGesture()
        {
            if(!Talking || reduceMotion || !cuePlayed)return;
            float age=Time.unscaledTime-radioKickAt;
            if(age>1.45f)return;
            if(radioId=="A14")GUIUtility.RotateAroundPivot(-1.55f*Mathf.Sin(age*5)*Mathf.Exp(-age*2),new Vector2(vw/2,RefH/2));
            if(radioId=="A02"||radioId=="A08"||radioId=="C10")
                GUI.matrix*=Matrix4x4.Translate(new Vector3(0,Mathf.Round(6*Mathf.Sin(age*17)*Mathf.Exp(-age*6)),0));
            if(radioId=="A06"||radioId=="A11")
                GUI.matrix*=Matrix4x4.Translate(new Vector3(Mathf.Round(4*Mathf.Sin(age*68)*Mathf.Exp(-age*8)),0,0));
        }

        // One clock for the typewriter, voice, pilot and chat. It only advances in the cockpit.
        readonly struct RadioTiming
        {
            public readonly float start, firstEnd, second, done, answer, answerDone;
            public readonly bool split;
            public RadioTiming(string id, string words, string pilot)
            {
                int cut = words.IndexOf('\n');
                split = cut >= 0;
                float speed = Loc.En ? 44 : 24;
                start = id == "A01" ? .54f : .13f;
                firstEnd = start + (split ? cut : words.Length) / speed;
                float wait = id switch
                {
                    "B01" => 1.02f, "A17" or "A23" or "A25" or "B06" => .81f,
                    "C04" or "C15" or "A10" or "B09" => .65f,
                    _ => .39f
                };
                second = firstEnd + wait;
                done = split ? second + (words.Length - cut - 1) / speed : firstEnd;
                answer = done + (id == "A17" ? 1.05f : .68f);
                answerDone = answer + (pilot?.Length ?? 0) / speed;
            }

            public static int Reveal(int length, float age, float from, float until, bool instant)
            {
                if (age < from) return 0;
                if (instant || age >= until) return length;
                return Mathf.FloorToInt(length * (age - from) / (until - from));
            }

            public int Count(string words, float age, bool instant)
            {
                int cut = split ? words.IndexOf('\n') : -1;
                if (cut < 0) return Reveal(words.Length,age,start,done,instant);
                if (age < second)
                    return Reveal(cut,age,start,firstEnd,instant);
                return cut+1 + Reveal(words.Length-cut-1,age,second,done,instant);
            }
        }

        RadioTiming timing;
        string pilotLine;
        bool radioEnglish;
        void PrepareRadio()
        {
            radioEnglish = Loc.En;
            wrapSource = null;
            pilotLine = radioOverride == null ? DockLines.PilotReply(radioId) : null;
            timing = new RadioTiming(radioId,radioOverride ?? DockLines.Text(radioId),pilotLine);
        }

        public int TestRadioCount => RadioSamples.Length;
        public void TestRadio(int k, float hold = .6f)
        {
            StartRadio(RadioSamples[Mathf.Clamp(k,0,RadioSamples.Length-1)]);
            radioT=hold;
            radioAge=Mathf.Min(RadioHold-hold,timing.done);
        }

        void ClearRadio()
        {
            radioOwner = null;
            radioId = radioOverride = pilotLine = null;
            radioT = 0;
            radioReply=answeringNow=cuePlayed=false;
            spokenChars=0;
            radioAge=0;
        }

        void StartRadio(string id)
        {
            ClearRadio();
            radioOwner = sim.S;
            radioId = id;
            radioT = RadioHold;
            radioSoundAt = .16f;
            PrepareRadio();
        }

        // Test tours and contextual tips can still request a plain personnel message.
        public void Radio(string line) { StartRadio("P01"); radioOverride = line; PrepareRadio(); }

        bool RadioVisible => sim.R.over && !sim.S.dead && !sim.M.won && !lobby && flow == 2
            && !ModalUp && !CockpitBooting && zoomOutT <= 0 && !skillPanelClosing;

        void TickReturn()
        {
            if (radioOwner != sim.S && radioOwner != null) ClearRadio();
            if (!RadioVisible) return;
            // An intercepted message can resume after a sortie or a visit to the skill tree.
            if (radioT <= 0 && ChatMode == ChatFull && storyPaused < 0 && Time.unscaledTime < glitchUntil) return;
            if (radioT<=0 && (!string.IsNullOrEmpty(sim.S.pendingRadio) || sim.M.pendingEpisode != 0))
            {
                var id = DockStory.TakeReturn(sim.S,sim.M,ChatMode == ChatFull);
                if (DockLines.Has(id))
                {
                    StartRadio(id);
                    if (id=="A01" && ChatMode==ChatFull)
                        PublishChat(new ChatLine { who=Loc.T("청소부"), text=DockLines.Text("E03"), color="73dfff" });
                }
                game.Save();
            }
            if (radioT <= 0) return;
            if (radioEnglish != Loc.En) PrepareRadio();
            radioAge=reduceMotion?PageEnd:Mathf.Min(PageEnd,radioAge+Time.unscaledDeltaTime);
            radioT=Mathf.Max(1,RadioHold-radioAge);
            PlayReturnCue();
            if(!radioReply && PageReady && (answeringNow || string.IsNullOrEmpty(pilotLine)))
            {
                radioReply=true;
                if(ChatMode==ChatFull && radioOverride==null) ReturnChat(radioId);
            }
        }

        static string SpeakerLabel(string who)
        {
            if (who == "서 PD") return UiText("방송실   /   서 PD", "Studio   /   Producer Seo");
            if (who == "고 영감") return UiText("정비반   /   고 영감", "Workshop   /   Go");
            return UiText("인사팀   /   윤 대리", "Personnel   /   Yoon");
        }

        void RadioBox()
        {
            if (!RadioVisible || radioT <= 0 || radioOwner != sim.S) return;
            string who = DockLines.Speaker(radioId);
            string text = radioOverride ?? DockLines.Text(radioId);
            float age = radioAge;
            float entry = Mathf.Max(0, age - timing.start + .13f);
            float fade=reduceMotion?1:Mathf.SmoothStep(0,1,entry/.18f);
            bool seo = who=="서 PD", go = who=="고 영감";
            var accent = go ? CastGold : seo ? CloneTeal : new Color(.53f,.79f,1f);
            var r = new Rect(Mathf.Round(ox+181), Mathf.Round(229+(reduceMotion?0:(1-fade)*9)),486,100);
            if (wrapSource != text)
            {
                wrapSource = text;
                radioSize = 17;
                do
                {
                    wrapped = KWrap(text,radioSize,366);
                    if (wrapped.Split('\n').Length<=2 || radioSize<=14) break;
                    radioSize--;
                } while (true);
            }
            int count = timing.Count(wrapped,age,reduceMotion);
            bool uttering = age >= timing.start && (age < timing.firstEnd || timing.split && age>=timing.second && age<timing.done);
            bool speaking = uttering && count>0 && wrapped[count-1] != '…' && wrapped[count-1] != '\n';
            bool answering=answeringNow;
            int replyCount=answering?RadioTiming.Reveal(pilotLine.Length,age,timing.answer,timing.answerDone,reduceMotion):0;
            if(Event.current.type==EventType.Repaint && !PageReady)
            {
                int emitted=answering?replyCount:count;
                string phrase=answering?pilotLine:wrapped;
                if(emitted>spokenChars && age>=radioSoundAt && char.IsLetterOrDigit(phrase[emitted-1]))
                {
                    float pitch=answering?.89f:go?.72f:seo?1.13f:1.29f;
                    OrbitSfx.PlayPitch("radio_bit",.46f,pitch+((emitted*7)%5-2)*.025f);
                    radioSoundAt=age+.064f;
                }
                spokenChars=emitted;
            }
            var before = GUI.color;
            void Box(Rect rect, Color c)
            {
                c.a *= fade;
                CastBox(rect,c);
            }
            Box(r,new Color(.018f,.042f,.067f,.967f));
            Frame(r,new Color(accent.r,accent.g,accent.b,.52f*fade),1);
            Box(new Rect(r.x,r.y,3,100),accent);
            var portrait = new Rect(r.x+11,r.y+8,84,84);
            Box(portrait,new Color(accent.r,accent.g,accent.b,.15f));
            bool open = speaking && !reduceMotion && Mathf.FloorToInt(age*9)%2 == 1;
            var face = CastArt(go?"news/go":seo?(open?"news/anchor_b1":"news/anchor_b0"):"news/yoon");
            if (face != null)
            {
                GUI.color = new Color(1,1,1,fade);
                var fp = portrait;
                GUI.DrawTexture(fp,face,ScaleMode.ScaleToFit);
                // Match the mouths on the existing 64px portraits. Seo has dedicated talk frames.
                if (open && !seo)
                {
                    float unit = fp.width/64f;
                    float x = Mathf.Round(fp.x+(go?33:28)*unit);
                    float y = Mathf.Round(fp.y+(go?26:37)*unit);
                    Box(new Rect(x,y,go?6:8,2),new Color(.39f,.15f,.17f));
                    Box(new Rect(x+1,y+2,go?4:6,1),new Color(.9f,.46f,.42f));
                }
            }
            for (int i=0;i<7;i++)
            {
                int h = speaking && !reduceMotion ? 3+Mathf.RoundToInt(11*Mathf.Abs(Mathf.Sin(i*1.4f+age*16))) : 3;
                Box(new Rect(r.xMax-48+i*5,r.y+20-h/2,3,h),accent);
            }
            GUI.color = new Color(accent.r,accent.g,accent.b,fade);
            Lbl(new Rect(r.x+110,r.y+8,292,23),"<size=14><b>"+SpeakerLabel(who)+"</b></size>",label);
            GUI.color = new Color(1,1,1,fade);
            Lbl(new Rect(r.x+109,r.y+35,369,56),"<size="+radioSize+">"+wrapped.Substring(0,count)+"</size>",label);
            if (answering)
            {
                // Leave the original line in view. The pilot speaks from below the radio.
                var strip = new Rect(r.x+49,r.yMax+3,r.width-49,34);
                Box(strip,new Color(.026f,.069f,.112f,1));
                Box(new Rect(strip.xMax-3,strip.y,3,strip.height),new Color(.46f,.81f,1));
                Lbl(new Rect(strip.x+11,strip.y+8,69,25),"<size=14><color=#89d7ff>"+Loc.T("청소부")+"</color></size>",label);
                int n=replyCount;
                Lbl(new Rect(strip.x+84,strip.y+7,343,26),"<size=16>"+pilotLine.Substring(0,n)+"</size>",label);
            }
            float bottom=r.yMax+(answering?37:0);
            var action=new Rect(r.xMax-170,bottom+2,170,24);
            Box(action,DeckInk);
            string hint=!PageReady?UiText("클릭  ·  전체 보기","Click to reveal"):
                !answering && pilotLine!=null ? UiText("클릭  ·  내 대답","Click to reply"):UiText("클릭  ·  계속","Click to continue");
            GUI.color=new Color(1,1,1,fade);
            ReportText(action,hint,12,"ace4ee",center);
            GUI.color = before;
        }
    }
}
