using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        // Shared stationary anchor across flight, cockpit and skill-map broadcasts.
        Rect DockChatRect => new Rect(ox + 12, RefH - 148 - 72, 290, 148);
        // Keep the existing saved values. Focus mode skips banter and story threads.
        const int ChatOff = 0, ChatFull = 1, ChatFocus = 2;
        int ChatMode => PlayerPrefs.GetInt("orbit.chat", ChatFull);
        bool PlanetChatReserved => ChatMode != ChatOff;
        bool FocusChat => ChatMode == ChatFocus;
        bool ChatVisible()
        {
            if (sim == null || lobby || sim.M.won || CockpitBooting || settingsOpen || newsOpen || !PlanetChatReserved)
                return false;
            if (CastOn && castPhase > 1) return false;
            return CastOn || !sim.R.over || flow == 2 || flow == 3 && sim.S.main >= 0;
        }
        GUIStyle chatTextStyle;

        // Measure full rows before drawing. Anchor the last line to the cockpit edge.
        readonly int[] chatRows = new int[5];
        const float ChatBar = 24, ChatInset = 10;
        float chatBoxHeight, chatBoxAt;
        Rect paintedSkillChat;
        int lastChatFrame = -1;
        string chatViewerLabel;
        int chatViewerNumber = -1;
        bool chatViewerEnglish;

        void MeasureChatRow(int i, float width, float now)
        {
            var c = chat[i];
            bool deleted = c.delAt > 0 && now >= c.delAt;
            if (c.displayStyle == chatTextStyle && c.displayDeleted == deleted && c.displayWidth == width) return;
            c.displayWidth = width;
            bool cheer = c.suggestion || c.tactical || c.commissioning;
            if (cheer) c.display = "<color=#" + (c.tactical ? "c2ffed" : "ffe9ae") + ">" + c.text + "</color>";
            else if (c.sys) c.display = "<color=#a0b5bf>" + c.text + "</color>";
            else if (deleted) c.display = "<color=#8da3b3>" + c.who + "  " + UiText("삭제된 메시지", "Message removed") + "</color>";
            else if (c.gold) c.display = "<color=#ffcf75>" + c.who + "  " + c.text + "</color>";
            else if (c.supporter)
            {
                c.display = "<color=#ffda75>" + c.who + "</color>  " + c.text;
                if (c.tipReceipt) c.display = Fit(c.display,13,width-2,chatTextStyle,10);
            }
            else c.display = "<color=#" + c.color + ">" + c.who + "</color>  " + c.text;
            if (flow == 2 && sim.R.over && !CastOn && !cheer && !deleted && !c.sys && !c.gold && !string.IsNullOrEmpty(c.who))
            {
                // The narrower cockpit display should break at a space, including the name in line one.
                string plain = c.who + "  " + c.text;
                if (chatTextStyle.CalcSize(new GUIContent(plain)).x > width)
                {
                    int size = label.CalcSize(new GUIContent("<size=12>"+plain+"</size>")).x <= width ? 12 : 13;
                    string wrapped = KWrap(plain,size,width-1);
                    if (wrapped.StartsWith(c.who,System.StringComparison.Ordinal))
                        c.display = "<size="+size+"><color=#"+c.color+">"+c.who+"</color>"+wrapped.Substring(c.who.Length)+"</size>";
                }
            }
            c.displayDeleted = deleted;
            c.displayStyle = chatTextStyle;
            float textHeight = Mathf.Ceil(Mathf.Max(17, chatTextStyle.CalcHeight(new GUIContent(c.display), width)));
            c.displayHeight = textHeight + (cheer ? 32 : 4);
            chat[i] = c;
        }

        // Keep the silhouette intact even at a fractional UI scale.
        static Texture2D chatHeart;
        static Texture2D ChatHeart()
        {
            if (chatHeart == null)
                chatHeart = HudGlyph("Viewer heart",7,0b0110110,0b1111111,0b1111111,0b0111110,0b0011100,0b0001000);
            return chatHeart;
        }

        // A viewer's cheer uses the visual language of a super chat, never a currency award.
        void DrawCheer(Rect area, ChatLine c, float now)
        {
            bool combat = c.tactical;
            Color ink = combat ? new Color(.34f,.94f,.79f) : new Color(1,.8f,.34f);
            Color shade = combat ? new Color(.025f,.15f,.15f,.98f) : new Color(.18f,.121f,.045f,.98f);
            Color dark = combat ? new Color(.025f,.18f,.16f) : new Color(.21f,.112f,.035f);
            bool hover = c.suggestion && chatHover;
            float entry = reduceMotion ? 0 : 1 - Mathf.Clamp01((now - c.t) / .18f);
            area.y += Mathf.Round(3 * entry * entry);
            if (c.suggestion) chatAction = area;
            CastBox(area, shade);
            Frame(area, ink, 1);
            CastBox(new Rect(area.x,area.y,area.width,21), hover ? Color.Lerp(ink, Color.white,.26f) : ink);
            GUI.color = dark;
            GUI.DrawTexture(new Rect(area.x+7,area.y+5,14,12), ChatHeart());
            GUI.color = Color.white;
            string tone = combat ? "062923" : "342208";
            string subject = combat ? UiText("보스 공략","Boss tip") : UiText("스킬 추천","Upgrade");
            ReportText(new Rect(area.x+27,area.y+3,area.width-112,17), c.who + "  ·  " + subject,11,tone);
            if (c.suggestion)
            {
                ReportText(new Rect(area.xMax-85,area.y+3,70,17),UiText("칸 보기","Show skill"),11,tone,cost);
                for (int i=-2; i<=2; i++)
                    CastBox(new Rect(area.xMax-9-Mathf.Abs(i)*2,area.y+10+i*2,2,2),dark);
            }
            else if (combat && sim.AutoControlling && sim.Boss.phase == 2)
                ReportText(new Rect(area.xMax-89,area.y+3,81,17),UiText("직접 조준","Aim manually"),11,tone,cost);
            Lbl(new Rect(area.x+8,area.y+26,area.width-16,area.height-28),
                c.display,chatTextStyle);
        }

        int CurrentCheer()
        {
            for (int i=chat.Count-1; i>=0; --i)
            {
                var c = chat[i];
                if (c.tactical || c.suggestion || c.commissioning && CoreRequired) return i;
            }
            return -1;
        }

        // The banner borrows the live line. Resolving the pattern or buying the
        // skill invalidates it immediately without a second queue or reward.
        float CheerSeconds(ChatLine line) => line.tactical ? 1.35f : 3.6f;
        Rect cheerBanner;
        void DrawViewerAlert(int index, float now)
        {
            if (index < 0 || ModalUp || CockpitBooting || skillPanelClosing || CoreRevealing || BossArrivalActive) return;
            var c = chat[index];
            bool battle = c.tactical;
            if (battle ? sim.R.over || launchT > 0 : flow != 3 || !sim.R.over) return;
            float duration = CheerSeconds(c), age = now-c.t;
            if (age < 0 || age >= duration) return;

            // A cutaway in the upgrade header and the empty space beside the boss timer.
            float w = battle ? 288 : 322, h = battle ? 51 : 43;
            // Leave the balance and its coin visible for both languages.
            float x = battle ? vw-w-12 : Mathf.Min(vw*.5f-w*.5f-32,SettingsButtonRect().x-210-w);
            float y = battle ? (sim.R.holding ? 101 : 62) : 15;
            float enter = Mathf.SmoothStep(0,1,age/.18f);
            float exit = Mathf.SmoothStep(0,1,(duration-age)/.28f);
            float alpha = Mathf.Min(enter,exit);
            if (alpha <= 0) return;
            if (!reduceMotion && battle) x += (1-alpha)*10;
            if (!reduceMotion && !battle) y -= (1-alpha)*6;
            var r = new Rect(Mathf.Round(x),Mathf.Round(y),w,h);
            if (battle)
            {
                var safe = new Rect(r.x-9,r.y-9,r.width+18,r.height+18);
                if (safe.Contains(Event.current.mousePosition) ||
                    game.aimOn && safe.Contains(SimGui(game.aimPx))) return;
                // Leave the shot and flying objectives clear even without a pointer over them.
                foreach (var j in sim.R.junk)
                {
                    if (j.dead || !(j.bossRelay || j.bossProjectile || j.bossClone || j == sim.R.launchGate)) continue;
                    var p = SimGui(new Vector2((float)j.x,(float)j.y));
                    float radius = j.bossClone || j == sim.R.launchGate ? 74 : 29;
                    if ((p-new Vector2(Mathf.Clamp(p.x,safe.xMin,safe.xMax),Mathf.Clamp(p.y,safe.yMin,safe.yMax))).sqrMagnitude < radius*radius) return;
                }
            }
            cheerBanner = r;
            Color ink = battle ? new Color(.37f,1,.83f) : new Color(1,.80f,.35f);
            Color dark = battle ? new Color(.03f,.18f,.166f) : new Color(.21f,.125f,.03f);
            Color bg = battle ? new Color(.024f,.089f,.11f,.97f) : new Color(.104f,.082f,.047f,.98f);
            Color Fade(Color tone) { tone.a *= alpha; return tone; }
            CastBox(new Rect(r.x+2,r.y+3,r.width,r.height),Fade(new Color(0,0,0,.46f)));
            CastBox(r,Fade(bg));
            Frame(r,Fade(new Color(ink.r,ink.g,ink.b,.75f)),1);
            float icon = h-8;
            var tile = new Rect(r.x+4,r.y+4,icon,icon);
            CastBox(tile,Fade(ink));
            float beat = !reduceMotion && age < .38f ? Mathf.Sin(Mathf.PI*age/.38f) : 0;
            float size = 3+Mathf.Round(beat);
            GUI.color = Fade(dark);
            GUI.DrawTexture(new Rect(Mathf.Round(tile.center.x-3.5f*size),Mathf.Round(tile.center.y-3*size),7*size,6*size),ChatHeart());
            GUI.color = Color.white;
            float tx = tile.xMax+9, room = r.xMax-tx-8;
            string who = UiText(c.who+" 님의 응원", "Cheer from "+c.who);
            GUI.color = Fade(ink);
            Lbl(new Rect(tx,r.center.y-18,room,15), Fit(who,11,room,label),label);
            GUI.color = Fade(Color.white);
            Lbl(new Rect(tx,r.center.y-2,room,21),Fit("<b>"+c.text+"</b>",15,room,label,10),label);
            GUI.color = Color.white;
            if (!reduceMotion)
                CastBox(new Rect(r.x,r.yMax-1,Mathf.Round(w*(1-age/duration)),2),Fade(ink));
        }

        // The chat feed itself moves. Keep its measured rows and base coordinates intact
        // so scrolling, shooting and recommendations still use the original dock.
        void StageChat(Rect box, float now, float interference)
        {
            if (reduceMotion || storyPaused >= 0 || !StoryActive || flow != 2 || !sim.R.over) return;
            float age = now-glitchAt;
            bool crossing = interference > 0 && interference < 1;
            float size = 1 + .4f*interference;
            var from = new Vector2(box.x,box.yMax);
            var to = new Vector2(vw*.5f-box.width*.7f,162+box.height*.7f);
            var anchor = Vector2.Lerp(from,to,interference);
            if (interference <= 0)
            {
                // A lighter lift for ordinary eyewitnesses. Stay below the ship monitor.
                float pulse = Mathf.SmoothStep(0,1,(now-storyAt)/.33f) *
                    (chatQ.Count > 0 ? 1 : Mathf.SmoothStep(0,1,(chatQNext-now)/.4f));
                size += .075f*pulse;
            }
            else
            {
                // Dim only the glass behind the signal, never the console or launch control.
                var back = new Rect(vw/2-265,71,530,195);
                CastBox(back,new Color(.009f,.016f,.037f,.27f*interference));
                if (crossing)
                {
                    anchor.y -= 44*interference*(1-interference);
                    if (flashLv == 0)
                    {
                        float sign = age < 2 ? -1 : 1;
                        for (int i=1;i<=2;i++)
                        {
                            var echo = new Rect(anchor.x+sign*i*9,anchor.y-size*box.height-sign*i*7,box.width*size,box.height*size);
                            Frame(echo,new Color(.99f,.36f,.30f,.32f/i),1);
                        }
                    }
                }
            }
            GUI.matrix = GUI.matrix * Matrix4x4.Translate(new Vector3(Mathf.Round(anchor.x),Mathf.Round(anchor.y),0)) *
                Matrix4x4.Scale(new Vector3(size,size,1)) * Matrix4x4.Translate(new Vector3(-from.x,-from.y,0));
        }

        void FeedFrame(Rect box, float interference, bool run)
        {
            var rim = Color.Lerp(new Color(.24f,.65f,.74f,.48f), new Color(1,.46f,.39f,.92f),interference);
            CastBox(box,Color.Lerp(new Color(.018f,.053f,.085f,run ? .77f : .9f),new Color(.058f,.034f,.069f,.965f),interference));
            Frame(box,rim,1);
            CastBox(new Rect(box.x+1,box.y+1,box.width-2,ChatBar),
                Color.Lerp(new Color(.12f,.55f,.65f,.105f),new Color(.96f,.23f,.21f,.14f),interference));
            HoloCorners(box,.64f); GUI.color = Color.white;
            CastBox(new Rect(box.x+10,box.y+10,5,5),Color.Lerp(new Color(1,.33f,.32f),rim,interference));
        }

        // The same viewer makes a recording on the first night and plays it back after sign-off.
        void FilmFeed(float age, bool replay)
        {
            if (age <= 0 || ChatMode != ChatFull) return;
            float slide = reduceMotion ? 1 : Mathf.SmoothStep(0,1,age/.46f);
            float replyAt = replay ? 1.88f : 2.78f;
            float reply = Mathf.SmoothStep(0,1,(age-replyAt)/.24f);
            float expand = reduceMotion ? 1 : reply;
            float width = replay ? 404 : 286;
            float height = 66 + (replay ? 38 : 30)*expand;
            float x = replay ? Mathf.Lerp(DockChatRect.x,vw/2-width/2,slide) : DockChatRect.x;
            float y = replay ? Mathf.Lerp(DockChatRect.yMax,436,slide) : 468 + 35*(1-slide);
            var box = new Rect(Mathf.Round(x),Mathf.Round(y-height),width,Mathf.Round(height));
            FeedFrame(box,0,false);
            ReportText(new Rect(box.x+20,box.y+5,70,18),replay ? "REPLAY" : "LIVE",11,"ff8276");
            ReportText(new Rect(box.x+78,box.y+5,width-90,18),replay ? UiText("시청자 녹화본","Viewer recording") :
                UiText("첫 방송","First broadcast"),11,"a9ced9");
            CastBox(new Rect(box.x+9,box.y+ChatBar,width-18,1),new Color(.37f,.73f,.81f,.45f));
            bool recorded = sim.M.flags.Contains("chat:intrusion:10") || sim.M.flags.Contains("chat:intrusion:11");
            var line = replay ? recorded ? UiText("네 목소리까지 다 녹화했어","I got it all. Your voice, too.") :
                UiText("여기까지 다 녹화했어","I recorded it right to the end.") :
                UiText("화면 들어온다. 녹화 켰어","We're live. I'm recording.");
            GUI.color = new Color(1,1,1,slide);
            ReportText(new Rect(box.x+14,box.y+34,width-28,25),"<color=#c6a6ff>"+Loc.T("야간근무")+"</color>   "+line,
                replay ? 16 : 14,"dfecf3");
            if (reply > .4f)
            {
                GUI.color = new Color(1,1,1,reply);
                var answer = replay ? "<color=#ff897e>#0</color>   "+Loc.T("고마워") :
                    "<color=#73dfff>"+Loc.T("궤도덕후")+"</color>   "+UiText("어, 지금 눈 떴어!","Hey, their eyes opened!");
                ReportText(new Rect(box.x+14,box.y+62,width-28,replay ? 30 : 24),answer,replay ? 20 : 14,replay ? "ffe9be" : "e2f0f5");
            }
            GUI.color = Color.white;
        }

        void ChatDraw()
        {
            if (Event.current.type != EventType.Repaint) return;
            cheerBanner = paintedSkillChat = chatAction = Rect.zero;
            if (!ChatVisible()) return;
            float now = Time.unscaledTime;
            int pinned = CurrentCheer();
            DrawViewerAlert(pinned,now);
            bool run = !sim.R.over, rush = now < chatBurstUntil;
            // Dock hardware has a narrower opening. Keep the other screens' targeting bounds unchanged.
            bool mounted = !run && flow == 2 && !CastOn;
            var box = mounted ? ChatScreen : DockChatRect;
            if (run && sim.GateUp)
            {
                void Avoid(Junk body)
                {
                    if (body == null || body.dead) return;
                    var wpos = game.PxToWorld(body.x, body.y);
                    var p = game.WorldToScreen(wpos);
                    float radius = 1.14f * Mathf.Abs(game.WorldToScreen(wpos + Vector3.right * game.GateVisHalf).x - p.x) / scale + 8;
                    float dx = Mathf.Max(0, p.x / scale - box.xMax);
                    if (dx >= radius) return;
                    float py = (Screen.height - p.y) / scale - oy;
                    if (py - radius > box.yMax) return;
                    float bottom = py + Mathf.Sqrt(radius * radius - dx * dx);
                    box.yMin = Mathf.Max(box.yMin, Mathf.Ceil(bottom));
                }
                if (sim.SignatureActive) box.yMin += Mathf.Round(61f * (float)sim.BossFocus);
                Avoid(sim.GateJunk);
                Avoid(sim.Boss.replica?.body);
            }
            if (box.height < 56) return;
            if (chatTextStyle == null)
            {
                chatTextStyle = new GUIStyle(label) { fontSize = 13, clipping = TextClipping.Clip, wordWrap = true };
                chatTextStyle.normal.textColor = new Color(.92f,.96f,1);
            }

            float width = box.width - 2 * ChatInset, height = ChatBar + 11;
            if (pinned >= 0)
            {
                int i = pinned;
                MeasureChatRow(i,box.width-28,now);
                height += chat[i].displayHeight;
                if (height > box.height)
                {
                    float h = chat[i].displayHeight;
                    if (h <= box.height)
                    {
                        var compact = new Rect(box.x+6,box.yMax-h,box.width-12,h);
                        if (!run || sim.AutoControlling || !compact.Contains(Event.current.mousePosition))
                            DrawCheer(compact, chat[i],now);
                    }
                    return;
                }
            }
            bool intrusion = !run && flow == 2 && storyPaused < 0 && now >= glitchAt && now < glitchUntil;
            float interference = intrusion ? Mathf.SmoothStep(0,1,(now-glitchAt)/.4f)*
                Mathf.SmoothStep(0,1,(glitchUntil-now)/.52f) : 0;
            bool censored = false;
            int count = 0, maxRows = run ? (rush ? 3 : 2) : chatRows.Length;
            for (int i = chat.Count - 1; i >= 0 && count < maxRows; i--)
            {
                var c = chat[i];
                if (c.commissioning || c.tactical || c.suggestion || run && now - c.t >= 11 || !run && now - c.t >= 60) continue;
                if (pinned >= 0 && run && i < pinned) continue;
                if (intrusion && !c.story) continue;
                if (c.ghost && now >= c.delAt)
                {
                    if (censored) continue;
                    censored = true;
                }
                MeasureChatRow(i, width - (c.supporter ? 18 : 0), now);
                if (height + chat[i].displayHeight > box.height) break;
                chatRows[count++] = i;
                height += chat[i].displayHeight;
            }
            if (count == 0 && pinned < 0 && !SupportLive)
            {
                if (run || FocusChat) return;
                height = ChatBar + 2;
            }
            if (intrusion && !reduceMotion)
            {
                // Pre-open the next line just before it lands. Size to the longer translation.
                float anticipation = Mathf.SmoothStep(0,1,(now-chatQNext+.22f)/.22f);
                float target = Loc.En ? 244 : 195;
                for (int i=0;i<count;i++)
                    target = Mathf.Max(target,chatTextStyle.CalcSize(new GUIContent(chat[chatRows[i]].display)).x+32);
                target = Mathf.Min(box.width,target);
                width = Mathf.Round(Mathf.Lerp(box.width,target,interference))-2*ChatInset;
                box.width = width+2*ChatInset;
                if (count < 3 && !censored && chatQ.Count > 0 && chatQ.Peek().ghost)
                    height = Mathf.Max(height,Mathf.Round(47+21*(count+anticipation)));
                else if (!censored) height += 10;
            }
            // Keep the donation card steady as one-line replies replace one another.
            if (SupportLive) height = Mathf.Max(height,ChatBar+11+3*21);
            // No text is ever drawn through a resizing frame.
            if (reduceMotion || Time.frameCount - lastChatFrame > 1 || height >= chatBoxHeight)
                chatBoxHeight = height;
            else chatBoxHeight = Mathf.MoveTowards(chatBoxHeight, height, 420f * (now - chatBoxAt));
            lastChatFrame = Time.frameCount; chatBoxAt = now;
            if(!mounted || intrusion || (storyPaused<0 && StoryActive))
                box.yMin = box.yMax - Mathf.Min(box.height, Mathf.Ceil(chatBoxHeight));
            if (run && !sim.AutoControlling && box.Contains(Event.current.mousePosition)) return; // Leave the shot unobstructed.

            if (!run && flow == 3) paintedSkillChat = box;
            var matrix = GUI.matrix;
            try
            {
                StageChat(box,now,interference);
                DrawFeed(box,now,width,pinned,count,run,rush,interference);
                if (run) DrawSupport(box);
            }
            finally { GUI.matrix = matrix; }
        }

        void DrawFeed(Rect box, float now, float width, int pinned, int count, bool run, bool rush, float interference)
        {
            bool recessed = !run && flow == 2 && !CastOn && interference <= 0 && box.height == ChatScreen.height;
            if(recessed){
                CastBox(box,new Color(.021f,.065f,.101f));
                MonitorLight(box,DeckBlue,0,.74f);
                Frame(box,ReportEdge,1);
                CastBox(new Rect(box.x+1,box.y+1,box.width-2,ChatBar),new Color(.043f,.106f,.165f));
                CastBox(new Rect(box.x+10,box.y+10,5,5),ReportAlert);
            }else FeedFrame(box,interference,run);
            Lbl(new Rect(box.x+20,box.y+5,43,18),"<size=11><color=#ff8276><b>LIVE</b></color></size>",label);
            int number = sim.M.totalRuns==0 ? 3 : Mathf.RoundToInt(Mathf.Max(0, viewers));
            if (number != chatViewerNumber || chatViewerEnglish != Loc.En)
            {
                chatViewerNumber = number; chatViewerEnglish = Loc.En;
                chatViewerLabel = "<size=11><color=#a9ced9>" + UiText("시청자 ", "Viewers ") + number.ToString("N0") + "</color></size>";
            }
            if (interference > .1f)
                ReportText(new Rect(box.x+61,box.y+5,box.width-96,18),UiText("신호 간섭   //   00","INTERFERENCE   //   00"),11,"ffb39b");
            else Lbl(new Rect(box.x+61,box.y+5,126,18),chatViewerLabel,label);
            if (LastRun && !recessed)
                ReportText(new Rect(box.xMax-101,box.y+5,90,18), UiText("마지막 도전","LAST TRY"),11,"ffbe91",cost);
            else
                for (int i = 0; i < 4; i++)
                {
                    float bar = 3 + 2 * i;
                    if (interference > 0 && !reduceMotion)
                        bar = Mathf.Round(6+4*Mathf.Sin(i*2+Mathf.Floor(now*8)));
                    CastBox(new Rect(box.xMax-26+4*i,box.y+17-bar,2,bar), new Color(.42f,.86f,.87f,rush ? 1 : .63f));
                }
            if (interference > 0)
            {
                float k = Mathf.Clamp01((glitchUntil - now) / .8f);
                CastBox(new Rect(box.x + 1, box.y + 1, box.width - 2, 1), new Color(1,.33f,.28f,.66f*k));
                if (!reduceMotion && flashLv == 0)
                {
                    float scanY = box.y + Mathf.Floor(Mathf.Repeat((now-glitchAt)*37, box.height-2));
                    CastBox(new Rect(box.x+2,scanY,box.width-4,1),new Color(1,.32f,.28f,.18f*k));
                }
            }
            if (pinned >= 0)
                DrawCheer(new Rect(box.x+6,box.y+ChatBar+3,box.width-12,chat[pinned].displayHeight),chat[pinned],now);
            else if (count > 0)
                CastBox(new Rect(box.x+9,box.y+ChatBar,box.width-18,1),new Color(.35f,.69f,.77f,.26f));
            float y = box.yMax - 5;
            if (recessed)
            {
                y = box.y + ChatBar + 6 + (pinned >= 0 ? chat[pinned].displayHeight : 0);
                for(int i=0;i<count;i++) y += chat[chatRows[i]].displayHeight;
            }
            if (interference > 0)
            {
                float content = 0;
                for (int i=0;i<count;i++) content += chat[chatRows[i]].displayHeight;
                y -= Mathf.Max(0,Mathf.Floor((box.height-ChatBar-8-content)*.5f*interference));
            }
            for (int row = 0; row < count; row++)
            {
                var c = chat[chatRows[row]];
                y -= c.displayHeight;
                float age = now - c.t;
                float a = row == 0 ? 1 : row == 1 ? .94f : .79f;
                a *= run ? Mathf.Clamp01(11 - age) : Mathf.Clamp01((60 - age) / 4);
                float entering = reduceMotion ? 0 : 1 - Mathf.Clamp01(age / .16f);
                if (c.supporter)
                {
                    CastBox(new Rect(box.x+3,y,box.width-6,c.displayHeight-1),new Color(.97f,.56f,.22f,a*(.12f+.20f*entering)));
                    GUI.color = new Color(1,.39f,.49f,a);
                    GUI.DrawTexture(new Rect(box.x+ChatInset,y+4,14,12),ChatHeart());
                }
                if (c.gold)
                    CastBox(new Rect(box.x+3, y,box.width-6,c.displayHeight-1),new Color(.95f,.76f,.31f,.12f*a));
                if (c.ghost && !c.displayDeleted)
                    CastBox(new Rect(box.x + 3, y + 2, 2, c.displayHeight - 4), new Color(.98f,.42f,.39f,.8f*a));
                if (c.displayDeleted && now - c.delAt < .32f && !reduceMotion && flashLv == 0)
                {
                    float cut = Mathf.Clamp01((now - c.delAt) / .32f);
                    CastBox(new Rect(box.x + ChatInset, y + 3, Mathf.Round(width * (1-cut)), c.displayHeight - 6),
                        new Color(.53f,.68f,.74f,.36f * (1-cut)));
                }
                float dx = c.ghost && !c.displayDeleted && !reduceMotion && flashLv == 0 ? Mathf.Round(Mathf.Sin(Mathf.Floor(now * 8))) : 0;
                GUI.color = new Color(1,1,1,a * (1 - .48f * entering));
                Lbl(new Rect(box.x + ChatInset + dx + (c.supporter?18:0), y + Mathf.Round(3*entering) + (c.supporter?2:0), c.displayWidth, c.displayHeight), c.display, chatTextStyle);
                GUI.color = Color.white;
            }
        }

        // 📺 방송 자막 (연출 밖) — 관문 등장 · 마지막 출동 · 기록
        string lowK, lowText; bool lowGold; float lowAt = -10;
        void ShowLower(string kicker, string text, bool gold) { lowK = kicker; lowText = text; lowGold = gold; lowAt = Time.unscaledTime; }

        void LiveDraw()
        {
            if (lobby || CastOn || sim.M.won || Event.current.type != EventType.Repaint) return;
            float now = Time.unscaledTime;
            if (LastRun && (reduceMotion || Mathf.FloorToInt(now * 2.5f) % 2 == 0)) Frame(new Rect(1, 1, vw - 2, RefH - 2), SweepGame.Red, 2);   // 마지막 출동 — 빨간 테
            float age = now - lowAt;
            if (age >= 0 && age < 3.4f)
            {
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01((3.4f - age) / 0.4f));
                LowerThird(lowK, lowText, lowGold, age, sim.R.over ? 250 : 72);   // 출동 중엔 왼쪽 위 (아래는 대화 창) · 조종실은 왼쪽 위쪽 (아래는 채팅)
                GUI.color = Color.white;
            }
        }
    }
}
