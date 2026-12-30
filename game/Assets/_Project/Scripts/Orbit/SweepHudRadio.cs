using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        const float RadioHold = 7.6f;
        static readonly string[] RadioSamples = { "A01", "D01", "A21" };
        SweepState radioOwner;
        string radioCall, radioId, radioOverride, wrapSource, wrapped;
        float radioT, radioSoundAt;
        int radioSize;
        string[] radioLines;
        float pilotWidth;
        int pilotExtra;
        float promptAt = -1f;
        bool radioReply, answeringNow, cuePlayed;
        float radioAge, radioKickAt;
        float radioShade;
        bool BriefingDue => CoreRequired && sim.M.clone == 1 && sim.M.totalRuns == 0
            && !DockStory.Seen(sim.M, DockLines.Briefing);
        int spokenChars;
        bool Talking => radioOwner==sim.S && radioT>0 && RadioVisible;
        float PageEnd => answeringNow ? timing.answerDone : timing.done;
        bool PageReady => radioAge>=PageEnd;
        void ShowRadioPrompt()
        {
            // Both a skip and the normal typewriter can finish a page. Sound it once.
            if (!PageReady || promptAt >= 0) return;
            promptAt = Time.unscaledTime;
            OrbitSfx.Play("radio_ready", .67f, 0, 0);
        }
        void FinishReturn()
        {
            // Only closing or explicitly skipping the whole call completes preflight.
            if (radioCall == DockLines.Briefing && BriefingDue)
            {
                DockStory.Remember(sim.M, DockLines.Briefing);
                game.Save();
            }
            if(!radioReply && ChatMode==ChatFull && radioOverride==null) ReturnChat(radioCall);
            ClearRadio();
            if (reduceMotion) radioShade = 0;
        }
        // Follow the existing one-shot calls, so a skip also skips the extra line.
        // Keep the reply in live chat attached to the original speaker.
        string ReturnAdvice()
        {
            if (radioOverride != null || sim.M.endless) return null;
            switch (radioId)
            {
                case "A01" when sim.M.totalRuns == 1 && sim.OwnsKeepsake(SweepSim.FirstSortiePlantId):
                    return sim.Wearing(SweepSim.FirstSortiePlantId) ? "G02" : "G01";
                case "D01" when sim.M.totalRuns == 2:
                    // The free core and starter loadout are not purchases.
                    return System.Array.Exists(sim.S.skillPaid, paid => paid > 0) ? null : "G03";
                case "A02" when sim.M.clone == 1 && sim.Frontier == 0 && sim.GateUp:
                    return sim.S.gateRuns switch { 2 => "G04", 3 => "G05", _ => null };
                case "A09" when sim.M.legend == 0 && sim.Frontier == SweepSim.AutoUnlockZone:
                    if (!sim.AutoUnlocked) return "G06";
                    return game.autoMode ? "G07" : "G08";
                default: return null;
            }
        }

        float radioClickAfter;
        void AdvanceRadioInput()
        {
            if (Time.unscaledTime < radioClickAfter) return;
            AdvanceRadio();
            radioClickAfter=Time.unscaledTime+(Talking?.12f:.23f);
        }
        void AdvanceRadio()
        {
            if(!Talking)return;
            if(!PageReady)
            {
                radioAge=PageEnd;
                PlayReturnCue();
                ShowRadioPrompt();
            }
            else if(!answeringNow && !string.IsNullOrEmpty(pilotLine))
            {
                answeringNow=true;
                promptAt=-1;
                radioAge=timing.answer;
                spokenChars=0;
                radioSoundAt=radioAge;
                OrbitSfx.Play("mic_open",.7f);
            }
            else if (DockLines.NextPage(radioId) is string next)
            {
                StartRadioPage(radioCall, next);
                if (reduceMotion) radioAge = PageEnd;
            }
            else if (ReturnAdvice() is string tip)
            {
                FinishReturn();
                StartRadio(tip);
                if (reduceMotion) radioAge = PageEnd;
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
                if (id == "A19c") speed = words.Length / .72f;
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
        string pilotLine, wrappedPilot;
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
            radioCall = radioId = radioOverride = pilotLine = null;
            radioT = 0;
            radioReply=answeringNow=cuePlayed=false;
            promptAt=-1;
            spokenChars=0;
            radioAge=0;
        }

        // Save and chat track the call, while each page has its own text and timing.
        void StartRadio(string id) => StartRadioPage(id, id);

        void StartRadioPage(string call, string id)
        {
            ClearRadio();
            radioOwner = sim.S;
            radioCall = call;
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
            if (radioOwner != sim.S && radioOwner != null) { ClearRadio(); radioShade = 0; }
            if (!RadioVisible) { radioShade = 0; return; }
            if (radioT <= 0 && BriefingDue) StartRadio(DockLines.Briefing);
            // An intercepted message can resume after a sortie or a visit to the skill tree.
            bool intercepted = ChatMode == ChatFull && storyPaused < 0 && Time.unscaledTime < glitchUntil;
            if (radioT<=0 && !intercepted && (!string.IsNullOrEmpty(sim.S.pendingRadio) || sim.M.pendingEpisode != 0))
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
            // Independent of the typewriter clock so clicks never flash the cockpit.
            float target = radioT > 0 ? 1 : 0;
            radioShade = reduceMotion ? target : Mathf.MoveTowards(radioShade, target, Time.unscaledDeltaTime / .18f);
            if (radioT <= 0) return;
            if (radioEnglish != Loc.En) PrepareRadio();
            radioAge=reduceMotion?PageEnd:Mathf.Min(PageEnd,radioAge+Time.unscaledDeltaTime);
            radioT=Mathf.Max(1,RadioHold-radioAge);
            PlayReturnCue();
            ShowRadioPrompt();
            if(!radioReply && PageReady && DockLines.NextPage(radioId) == null &&
                (answeringNow || string.IsNullOrEmpty(pilotLine)))
            {
                radioReply=true;
                if(ChatMode==ChatFull && radioOverride==null) ReturnChat(radioCall);
            }
        }

        GUIStyle radioStyle;
        void RadioText(Rect r, string value, int size, Color ink, float alpha, bool centered=false)
        {
            if (string.IsNullOrEmpty(value)) return;
            radioStyle ??= new GUIStyle(label) { richText=false, wordWrap=false };
            radioStyle.fontSize=size;
            radioStyle.alignment=centered ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            radioStyle.normal.textColor=ink;
            GUI.color=new Color(1,1,1,alpha);
            Lbl(r,value,radioStyle);
            GUI.color=Color.white;
        }

        void RadioMonitor(string who, bool go, bool seo, Color accent, bool speaking)
        {
            var screen=DeckSlot(21,29.5f,136,107);
            float fade=reduceMotion || radioCall != radioId ? 1 : Mathf.SmoothStep(0,1,radioAge/.11f);
            void Fill(float x,float y,float w,float h,Color color)
            {
                color.a*=fade;
                CastBox(new Rect(screen.x+x,screen.y+y,w,h),color);
            }
            Fill(0,0,136,screen.height,new Color(.025f,.09f,.14f));
            var grid=new Color(.064f,.17f,.215f);
            for(int i=0;i<8;i++)Fill(1,4+i*12,134,.75f,grid);
            for(int i=0;i<12;i++)Fill(2+i*12,1,.75f,94,grid);

            bool open=speaking && !reduceMotion && Mathf.FloorToInt(radioAge*9)%2==1;
            var face=CastArt(go?"news/go":seo?(open?"news/anchor_b1":"news/anchor_b0"):"news/yoon");
            if(face)
            {
                // Keep the existing 64 px faces at two pixels per dot at 720p.
                const float unit=RefH/360f;
                float x=screen.width*.5f-32*unit, y=go?2:seo?0:1;
                GUI.color=new Color(1,1,1,fade);
                GUI.DrawTexture(new Rect(screen.x+x,screen.y+y,64*unit,64*unit),face,ScaleMode.ScaleToFit);
                if(open&&!seo)
                {
                    x+=(go?33:28)*unit;
                    y+=(go?26:37)*unit;
                    Fill(x,y,go?7:9,3,new Color(.35f,.13f,.14f));
                    Fill(x+1.5f,y+2,go?4:6,1.5f,new Color(.9f,.46f,.42f));
                }
            }
            for(int i=0;i<28;i++)Fill(1,2+i*3.33f,134,.83f,new Color(.01f,.05f,.08f,.13f));
            if(!reduceMotion && radioCall == radioId && radioAge<.34f)
                Fill(2,2+88*radioAge/.34f,132,2,new Color(accent.r,accent.g,accent.b,.46f));
            Brackets(new Rect(screen.x+4,screen.y+4,128,88),new Color(accent.r,accent.g,accent.b,fade),7,1.5f);
            for(int i=0;i<4;i++)Fill(109+4*i,20-3*i,2.25f,3+3*i,accent);
            Fill(1,95,134,23,new Color(.021f,.067f,.106f));
            Fill(1,95,134,1,new Color(accent.r,accent.g,accent.b,.45f));
            var name=Loc.En?(go?"Go":seo?"Producer Seo":"Yoon"):who;
            RadioText(new Rect(screen.x,screen.y+95,136,23),name,14,accent,fade,true);
        }

        void RadioBubble(Rect r, Color trim, Color panel, float fade, bool pilot=false)
        {
            void Fill(float x,float y,float w,float h,Color c)
            {
                c.a*=fade;
                CastBox(new Rect(x,y,w,h),c);
            }
            void Plate(Rect b,Color c)
            {
                // Overlap the steps slightly to avoid seams at fractional UI scales.
                for(int i=0;i<=3;i++)
                {
                    int cut=6-2*i;
                    Fill(b.x+cut,b.y+2*i,b.width-2*cut,b.height-4*i,c);
                }
            }
            Plate(new Rect(r.x-2,r.y-2,r.width+4,r.height+5),new Color(.005f,.02f,.035f,.93f));
            Plate(r,trim);
            Plate(InsetDeck(r,1.5f),panel);
            if(pilot)
            {
                for(int i=0;i<5;i++)Fill(r.xMax-53+i*3,r.yMax-1+i*3,28-i*3,3.5f,trim);
                for(int i=0;i<5;i++)Fill(r.xMax-50+i*3,r.yMax-3+i*3,23-i*3,3.5f,panel);
            }
            else
            {
                for(int i=0;i<6;i++)Fill(r.x-3-i*3,r.y+30+3*i,4,36-i*6,trim);
                for(int i=0;i<6;i++)Fill(r.x-1-i*3,r.y+32+3*i,4,32-i*6,panel);
            }
        }

        void RadioPrompt(Rect bubble,Color accent,bool reply)
        {
            float age=Mathf.Max(0,Time.unscaledTime-promptAt);
            float beat=reduceMotion?0:Mathf.Repeat(age,1.28f);
            bool down=beat>=.32f && beat<.49f;
            float slide=reduceMotion?0:Mathf.Round(3*(1-Mathf.SmoothStep(0,1,age/.13f)));
            var face=Color.Lerp(accent,Color.white,reduceMotion?0:.63f*(1-Mathf.Clamp01(age/.26f)));
            var dark=new Color(.025f,.067f,.10f);
            float w=Loc.En?166:reply?140:127;
            float x=Mathf.Round(bubble.xMax-w-7), y=bubble.y+5+slide;
            var cap=new Rect(x,y,w,21);
            KeyPlate(new Rect(x,y+2,w,21),new Color(face.r*.42f,face.g*.45f,face.b*.5f));
            if(down)cap.y++;
            KeyPlate(cap,face);
            CastBox(new Rect(x+3,cap.y,w-6,1),new Color(1,1,1,.5f));

            // The lit left switch moves with the key. The entire view accepts the press.
            float mx=x+10, my=cap.y+2;
            void Dot(float dx,float dy,float width,float height,Color c)
                => CastBox(new Rect(mx+dx,my+dy,width,height),c);
            float shift=down?1.5f:0;
            Dot(2,shift,9,16-shift,dark);
            Dot(0,shift+2,13,12-shift,dark);
            Dot(1.7f,8+shift,9.6f,4.6f-shift,face);
            Dot(3.1f,12,6.8f,2.2f,face);
            Dot(7.5f,2+shift,3.5f,4.4f,face);
            if(down)
            {
                Dot(2,1.6f+shift,3.6f,4.8f,Color.white);
                Dot(-3,-1,2,2,dark);
                Dot(1,-3,1.75f,2,dark);
                Dot(-4,3,2.3f,1.75f,dark);
            }
            var hint=reply ? UiText("클릭해서 답하기","Click to reply")
                : DockLines.NextPage(radioId) != null || ReturnAdvice() != null ? UiText("클릭해서 계속","Click to continue")
                : UiText("클릭해서 닫기","Click to close");
            RadioText(new Rect(x+30,cap.y+1,w-31,20),hint,14,dark,1);
            float push=reduceMotion?0:Mathf.Round(4*Mathf.Clamp01(1-age/.35f));
            for(int j=-2;j<=2;j++)
                CastBox(new Rect(x-10-2*Mathf.Abs(j)-push,cap.center.y+2*j-1,4,2),face);
        }

        void RadioBox()
        {
            if (Event.current.type!=EventType.Repaint || !RadioVisible) return;
            if (radioShade > 0) FadeBroadcast(.28f * Mathf.SmoothStep(0, 1, radioShade));
            if (!Talking) return;
            string who = DockLines.Speaker(radioId);
            string text = radioOverride ?? DockLines.Text(radioId);
            float age = radioAge;
            float entry = Mathf.Max(0, age - timing.start + .13f);
            float fade=reduceMotion || radioCall != radioId ? 1 : Mathf.SmoothStep(0,1,entry/.18f);
            bool seo = who=="서 PD", go = who=="고 영감";
            float bubbleWidth = Loc.En ? 490 : 434;
            var accent = go ? new Color(1,.81f,.42f) : seo ? new Color(.38f,.93f,.82f) : new Color(.53f,.79f,1f);
            if (wrapSource != text)
            {
                wrapSource = text;
                radioSize = 17;
                do
                {
                    wrapped = KWrap(text,radioSize,bubbleWidth-36);
                    radioLines = wrapped.Split('\n');
                    if (radioLines.Length<=2 || radioSize<=14) break;
                    radioSize--;
                } while (true);
                if (!string.IsNullOrEmpty(pilotLine))
                {
                    wrappedPilot=KWrap(pilotLine,17,398);
                    pilotExtra=24*(wrappedPilot.Split('\n').Length-1);
                    radioStyle ??= new GUIStyle(label) { richText=false, wordWrap=false };
                    radioStyle.fontSize=17;
                    pilotWidth=Mathf.Clamp(Mathf.Ceil(radioStyle.CalcSize(new GUIContent(pilotLine)).x)+54,Loc.En?252:226,430);
                }
            }
            // KWrap replaces spaces with line breaks. Only authored breaks carry a pause.
            int count = Mathf.Min(wrapped.Length,timing.Count(text,age,reduceMotion));
            bool uttering = age >= timing.start && (age < timing.firstEnd || timing.split && age>=timing.second && age<timing.done);
            bool speaking = uttering && count>0 && wrapped[count-1] != '…' && wrapped[count-1] != '\n';
            bool answering=answeringNow;
            int replyCount=answering?RadioTiming.Reveal(wrappedPilot.Length,age,timing.answer,timing.answerDone,reduceMotion):0;
            if(!PageReady)
            {
                int emitted=answering?replyCount:count;
                string phrase=answering?wrappedPilot:wrapped;
                if(emitted>spokenChars && age>=radioSoundAt && char.IsLetterOrDigit(phrase[emitted-1]))
                {
                    float pitch=answering?.89f:go?.72f:seo?1.13f:1.29f;
                    OrbitSfx.PlayPitch("radio_bit",.46f,pitch+((emitted*7)%5-2)*.025f);
                    radioSoundAt=age+.064f;
                }
                spokenChars=emitted;
            }
            var before=GUI.color;
            var deckMatrix=GUI.matrix;
            RadioGesture();
            RadioMonitor(who,go,seo,accent,speaking);
            GUI.matrix=deckMatrix;

            if(fade>0)
            {
                // Go points at the sticker on the window frame. Leave it in view.
                var r=new Rect(Mathf.Round(ox+183-(1-fade)*13),go?66:46,bubbleWidth,94+24*Mathf.Max(0,radioLines.Length-2));
                if(answering)fade*=.58f;
                RadioBubble(r,accent,new Color(.036f,.094f,.153f),fade);
                void LED(Rect rect)
                {
                    var c=accent; c.a=fade;
                    CastBox(rect,c);
                }
                LED(new Rect(r.x+12,r.y+13,5,5));
                string dept=go?UiText("정비반","Workshop"):seo?UiText("방송실","Studio"):UiText("인사팀","Personnel");
                RadioText(new Rect(r.x+24,r.y+5,210,21),dept,12,accent,fade);
                if(!answering && PageReady) RadioPrompt(r,accent,!string.IsNullOrEmpty(pilotLine));
                else for(int j=0;j<12;j++)
                {
                    float h=speaking&&!reduceMotion
                        ? 3+Mathf.RoundToInt(10*Mathf.Abs(Mathf.Sin(j*1.41f+age*19)*Mathf.Cos(j+age*12)))
                        : j%3==1?5:3;
                    LED(new Rect(r.xMax-64+j*4,r.y+16-h/2,2,h));
                }
                for(int i=0,left=count;i<radioLines.Length && left>0;i++)
                {
                    string line=radioLines[i];
                    RadioText(new Rect(r.x+15,r.y+27+i*24,r.width-30,24),
                        left>=line.Length?line:line.Substring(0,left),radioSize,Color.white,fade);
                    left-=line.Length+1;
                }
            }
            if(answering)
            {
                float alpha=reduceMotion?1:Mathf.SmoothStep(0,1,(age-timing.answer)/.125f);
                var blue=new Color(.48f,.84f,1);
                int extra=pilotExtra;
                var b=new Rect(Mathf.Round(ox+762-pilotWidth),253-extra+Mathf.Round(8*(1-alpha)),pilotWidth,64+extra);
                RadioBubble(b,blue,new Color(.047f,.118f,.192f),alpha,true);
                RadioText(new Rect(b.x+13,b.y+4,b.width-172,22),Loc.T("청소부"),13,blue,alpha);
                RadioText(new Rect(b.x+13,b.y+26,b.width-26,27+extra),wrappedPilot.Substring(0,replyCount),17,Color.white,alpha);
                if(PageReady)RadioPrompt(b,blue,false);
            }
            GUI.color=before;
        }
    }
}
