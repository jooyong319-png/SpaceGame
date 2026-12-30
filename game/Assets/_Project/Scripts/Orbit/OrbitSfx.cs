using System.Collections.Generic;
using UnityEngine;

namespace SalvageRun.Orbit
{
    /// <summary>
    /// 🔴 소리 — 음원 파일 없이 코드로 합성한다 (완성도 루프 3, 2026-09-22).
    /// 도파민에 제일 크게 보탤 곳인데 그전까지 소리가 0 이었다.
    ///
    /// ⚠️ 만든 쪽(Claude)은 소리를 못 듣는다. 크기 · 음색은 사장님이 들어보고 판정하신다.
    ///    값은 전부 이 파일 위쪽 Make(...) 줄에 있다. M 키 / Esc 메뉴로 끈다.
    /// ⚠️ 씬에 AudioListener 가 없으면 소리가 안 난다 — 없으면 카메라에 붙인다 (Wiki_gm verification ⑧).
    /// </summary>
    public partial class OrbitSfx : MonoBehaviour
    {
        public static OrbitSfx I;
        const int Rate = 44100;
        const string MuteKey = "orbit.mute";

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> lastAt = new Dictionary<string, float>();
        readonly List<AudioSource> voices = new List<AudioSource>();
        int next;
        public bool Muted { get; private set; }

        void Awake()
        {
            I = this;
            Muted = PlayerPrefs.GetInt(MuteKey, 0) == 1;
            var cam = Camera.main;
            if (FindFirstObjectByType<AudioListener>() == null && cam != null) cam.gameObject.AddComponent<AudioListener>();
            for (int i = 0; i < GeneralVoices + CueVoices + 2; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.priority = i >= GeneralVoices ? 32 : 128;
                voices.Add(src);
            }
            var rng = new System.Random(3);
            float N() => (float)(rng.NextDouble() * 2 - 1);

            // 이름 · 길이(초) · 파형
            Make("pick", 0.07f, t => Sweep(t, 900, 1500, 0.07f) * Env(t, 0.004f, 0.03f) * 0.5f);
            Make("tick", 0.03f, t => N() * Env(t, 0.001f, 0.008f) * 0.35f);
            Make("radio_bit",.054f,t=>(.38f*Square(t,680)+.16f*Square(t,1360)) * Env(t,.003f,.016f));
            // Two soft notes, distinct from the square-wave voice and the mic switch.
            Make("radio_ready", .158f, t =>
            {
                float note = t < .056f ? t : t - .056f;
                float phase = 6.283185f * (t < .056f ? 988f : 1318.51f) * note;
                return (.36f * Mathf.Sin(phase) + .07f * Mathf.Sin(phase * 3))
                    * Env(note, .003f, t < .056f ? .013f : .024f);
            });
            Make("mic_open",.19f,t=>.3f*Square(t,t<.055f?560:850)*Env(t,.004f,.056f)+.15f*N()*Env(t,.002f,.014f));
            // Short pressure release, compressor starting, then two small bubbles in the fluid.
            // A local generator keeps the noise sequence of all other effects unchanged.
            var pumpNoise=new System.Random(1707);
            float low=0, mid=0;
            Make("lab_valve",1.85f,t=>
            {
                float noise=(float)pumpNoise.NextDouble()*2-1;
                low+=(noise-low)*.08f;
                mid+=(noise-mid)*.33f;
                float valve=(mid-low)*.61f*Env(t,.021f,.22f);
                float motor=(.22f*Sweep(t,82,64,1.85f)+.12f*Sweep(t,162,134,1.85f)+.16f*low)*Env(t,.16f,.52f);
                float u=t<.92f?t-.56f:t-.92f;
                float air=u>0?.19f*Sweep(u,t<.92f?295:410,735,.09f)*Env(u,.007f,.024f):0;
                return valve+motor+air;
            });
            Make("air_pass",.92f,t => (.18f*N()+.28f*Sweep(t,200,43,.92f))*Env(t,.46f,.105f));
            Make("air_arrival",1.74f,t => (.36f*Sweep(t,108,54,1.74f)+.055f*N())*Env(t,.28f,.45f));
            Make("air_sweep",3.95f,t => (.14f*Sweep(t,66,254,3.95f)+.13f*N())*Env(t,3.6f,.18f));
            Make("air_clear",1.42f,t => .51f*Sweep(t,144,32,.64f)*Env(t,.014f,.17f)
                +.28f*N()*Env(t,.004f,.054f)+.17f*Sweep(t,1048,1045,1.42f)*Env(t,.065f,.32f));
            Make("glass_ping",.52f,t=>(.29f*Mathf.Sin(6.2832f*987*t)+.08f*Mathf.Sin(6.2832f*1975*t))*Env(t,.006f,.14f));
            Make("drawer",.37f,t=>.24f*N()*Env(t,.003f,.06f)+.42f*Sweep(t,140,68,.25f)*Env(t,.01f,.10f)
                +(t>.17f?.47f*Square(t,95)*Env(t-.17f,.002f,.036f):0));
            Make("tape_click",.23f,t=>.42f*N()*(Env(t,.002f,.012f)+(t>.105f?Env(t-.105f,.003f,.022f):0)));
            Make("screen_tune",.38f,t=>.19f*N()*Env(t,.005f,.096f)+.27f*Sweep(t,850,290,.29f)*Env(t,.01f,.098f));
            Make("talk", 0.06f, t => (Square(t, 480) * 0.3f + Mathf.Sin(6.2832f * 960 * t) * 0.35f) * Env(t, 0.003f, 0.018f) * 0.55f);   // 💬 11-04 NPC 대사 한 글자씩 — 말하는 사람마다 음높이만 다르게
            Make("zap", 0.2f, t => (N() * (Mathf.Sin(6.2832f * 70 * t) > 0.2f ? 1 : 0.15f) * 0.6f + Sweep(t, 2200, 700, 0.2f) * 0.25f) * Env(t, 0.002f, 0.06f) * 0.55f);   // 번개 · 레이저 빔 지직 (원본 그대로)
            Make("coin", 0.16f, t => (Mathf.Sin(6.2832f * 1568 * t) + 0.6f * Mathf.Sin(6.2832f * 2093 * t)) * Env(t, 0.002f, 0.05f) * 0.35f);
            // Use an independent noise source so existing procedural sound clips stay unchanged.
            var shellNoise = new System.Random(817);
            Make("stream_shell",.62f,t => {
                float hiss = (float)shellNoise.NextDouble()*2-1;
                float body = Mathf.Sin(6.2832f*(67*t+2.4f*(1-Mathf.Exp(-33*t))));
                float crackle = Mathf.Max(0,Mathf.Abs(hiss)-.62f)*Mathf.Max(0,Mathf.Sin(168*t)*Mathf.Sin(113*t));
                return (.78f*body+.21f*hiss)*Env(t,.004f,.096f)+.62f*crackle*hiss*Env(t,.06f,.21f);
            });
            // A glassy two-note pickup. Staggered tips play a rising scale.
            static float TipNote(float t) {
                if (t < 0) return 0;
                float attack = Mathf.Sin(6.2832f*659*t)*Env(t,.002f,.033f);
                float u = Mathf.Max(0,t-.052f);
                float bell = (Mathf.Sin(6.2832f*988*u)+.22f*Mathf.Sin(6.2832f*1980*u))*Env(u,.003f,.069f);
                return .42f*attack+.46f*bell;
            }
            Make("stream_tip",.29f,TipNote);
            // Bake the notes together so their timing doesn't depend on frame rate.
            const float beat = SweepHud.ChainBeat;
            static float ChainNote(float t, float pitch) => t < 0 ? 0 :
                TipNote(t*pitch) + .32f*Sweep(t,140,55,.11f)*Env(t,.003f,.035f);
            Make("chain_pair", .48f, t => .86f*ChainNote(t,.8f) + ChainNote(t-beat,1));
            Make("chain_trio", .64f, t => .82f*ChainNote(t,.8f) + .91f*ChainNote(t-beat,1) + ChainNote(t-2*beat,1.25f));
            for (int tier = 5; tier < Sim.SweepSim.ChainMarks.Count; tier++)
            {
                var score = ChainFanfare.For(tier);
                Make(score.id, score.length, t => FanfareSample(score, t));
            }
            Make("blast", 0.32f, t => (Sweep(t, 140, 45, 0.32f) * 0.8f + N() * 0.5f * Env(t, 0.001f, 0.05f)) * Env(t, 0.003f, 0.09f));
            Make("clank", 0.14f, t => (Square(t, 230) * 0.4f + Mathf.Sin(6.2832f * 1310 * t) * 0.3f + N() * 0.3f) * Env(t, 0.001f, 0.04f) * 0.6f);
            Make("break", 0.6f, t => (N() * 0.7f + Sweep(t, 110, 35, 0.6f) * 0.6f) * Env(t, 0.004f, 0.18f));
            Make("collide", 0.35f, t => (N() * 0.6f + Sweep(t, 90, 40, 0.35f) * 0.4f) * Env(t, 0.002f, 0.1f) * 0.8f);
            Make("buy", 0.2f, t => (t < 0.08f ? Mathf.Sin(6.2832f * 660 * t) : Mathf.Sin(6.2832f * 990 * t)) * Env(t % 0.08f, 0.003f, 0.05f) * 0.35f);
            Make("unit", 0.9f, t => Arp(t, new[] { 523f, 659f, 784f, 1047f }, 0.09f) * Env(t, 0.005f, 0.45f) * 0.4f);
            Make("warn", 0.8f, t => Square(t, t % 0.4f < 0.2f ? 740 : 560) * 0.25f * Env(t % 0.4f, 0.005f, 0.15f));
            Make("lock", 1.4f, t => (Sweep(t, 70, 28, 1.4f) * 0.9f + N() * 0.5f * Env(t, 0.002f, 0.25f)) * Env(t, 0.005f, 0.5f));
            Make("cine", 2.4f, t => (Sweep(t, 55, 30, 2.4f) * 0.8f + N() * 0.35f * Env(t, 0.01f, 0.6f) + Mathf.Sin(6.2832f * 110 * t) * 0.2f * Mathf.Clamp01(t)) * Env(t, 0.01f, 1.1f));
            // rev17 — 지구 보급 · 붕괴 경고 (2026-09-23)
            Make("launch", 1.1f, t => (Sweep(t, 55, 480, 1.1f) * 0.45f + N() * 0.4f * Env(t, 0.04f, 0.45f)) * Env(t, 0.06f, 0.55f) * 0.6f);   // 출발
            Make("heart", 0.32f, t => (Mathf.Sin(6.2832f * 55 * t) * Env(t, 0.005f, 0.06f) + Mathf.Sin(6.2832f * 48 * t) * Env(Mathf.Max(0, t - 0.14f), 0.005f, 0.07f) * (t > 0.14f ? 1 : 0)) * 0.9f);   // 경매 — 두근
            Make("crash", 0.9f, t => (N() * 0.6f * Env(t, 0.002f, 0.25f) + Sweep(t, 900, 60, 0.9f) * 0.4f) * Env(t, 0.003f, 0.5f) * 0.7f);   // 경매 — 폭락
            Make("supply", 0.5f, t => (Sweep(t, 300, 1100, 0.5f) * 0.5f + N() * 0.25f * Env(t, 0.01f, 0.12f)) * Env(t, 0.02f, 0.22f) * 0.5f);
            Make("grab", 0.22f, t => (Mathf.Sin(6.2832f * 880 * t) * 0.5f + Mathf.Sin(6.2832f * 1320 * t) * 0.4f) * Env(t, 0.003f, 0.08f) * 0.45f);
            Make("danger", 0.5f, t => (Square(t, t % 0.25f < 0.125f ? 320 : 250) * 0.3f + Sweep(t, 180, 120, 0.5f) * 0.3f) * Env(t % 0.25f, 0.004f, 0.1f) * 0.7f);
            Make("ending", 2.2f, t => (Mathf.Sin(6.2832f * 262 * t) + Mathf.Sin(6.2832f * 330 * t) + Mathf.Sin(6.2832f * 392 * t) + 0.5f * Mathf.Sin(6.2832f * 523 * t)) * 0.18f * Env(t, 0.08f, 1.0f));
            // Boss collision: restrained wind-up, short intake/jet, then metal/glass contact with low body.
            Make("boss_gather",.88f,t=>(Sweep(t,80,285,.88f)*.27f+Sweep(t,340,550,.88f)*.12f+N()*.08f)*Env(t,.42f,.20f));
            Make("boss_lock",.43f,t=>(N()*.30f+Sweep(t,320,49,.43f)*.41f)*Env(t%.17f,.002f,.047f)*Env(t,.002f,.32f));
            Make("boss_chime",.34f,t=>(Sweep(t,685,698,.34f)*.28f+Sweep(t,1027,1039,.34f)*.18f)*Env(t,.004f,.13f));
            Make("boss_sand",1.52f,t=>(N()*.26f+Sweep(t,143,54,1.52f)*.22f)*Env(t,.29f,.74f)*(.8f+.2f*Mathf.Sin(t*8)));
            Make("boss_vortex",1.8f,t=>(Sweep(t,188,58,1.8f)*.34f+N()*.12f)*Env(t,.21f,.95f)*(.7f+.3f*Mathf.Sin(t*21)));
            Make("boss_ore",.16f,t=>(N()*.18f+Sweep(t,520,230,.16f)*.38f)*Env(t,.002f,.045f));
            Make("boss_static", .17f, t => (N() * .31f + Sweep(t, 1910, 290, .17f) * .12f) * Env(t, .004f, .06f));
            Make("boss_alarm", .34f, t => (Sweep(t, 486, 531, .34f) * .30f + Sweep(t, 729, 796, .34f) * .13f
                + Square(t, 243) * .065f) * Env(t, .014f, .16f));
            Make("boss_acquired", .48f, t => (Sweep(t, 164, 45, .48f) * .50f + N() * .10f) * Env(t, .004f, .13f)
                + Sweep(t, 1200, 690, .14f) * .20f * Env(t, .002f, .048f));
            Make("boss_relay_open",.55f,t=>(Sweep(t,160,460,.55f)*.18f+N()*.06f)*Env(t,.02f,.25f));
            Make("boss_relay_heal",.85f,t=>(Sweep(t,170,620,.85f)*.25f+Mathf.Sin(t*6.2832f*340)*.08f)*Env(t,.04f,.5f));
            Make("boss_signal_warn",.42f,t=>Square(t,350)*Env(t%.18f,.005f,.055f)*Env(t,.005f,.35f)*.18f);
            Make("boss_signal_arm",.12f,t=>Sweep(t,620,1050,.12f)*Env(t,.003f,.045f)*.28f);
            Make("boss_signal_hit",.06f,t=>(N()*.13f+Sweep(t,1200,470,.06f)*.16f)*Env(t,.002f,.018f));
            Make("boss_signal_break",.22f,t=>(N()*.28f+Sweep(t,820,190,.22f)*.24f)*Env(t,.002f,.07f));
            var clearNotes=new[]{660f,880f,1320f};
            Make("boss_signal_clear",.40f,t=>Arp(t,clearNotes,.09f)*Env(t,.004f,.20f)*.28f);
            Make("boss_signal_fire",.44f,t=>(Sweep(t,160,70,.44f)*.36f+N()*.22f)*Env(t,.008f,.18f));
            Make("boss_teleport_fold",.18f,t=>(Sweep(t,460,75,.18f)*.24f+N()*.08f)*Env(t,.008f,.10f));
            Make("boss_teleport_snap",.18f,t=>(Sweep(t,110,720,.18f)*.16f+N()*.16f)*Env(t,.002f,.055f));
            Make("boss_replica_form",.55f,t=>(Sweep(t,190,490,.55f)*.18f+N()*.12f)*(.35f+.65f*Mathf.Pow(Mathf.Abs(Mathf.Sin(t*87)),4))*Env(t,.025f,.24f));
            Make("boss_replica_break",.34f,t=>(Sweep(t,650,85,.34f)*.2f+N()*.22f)*(.3f+.7f*Mathf.Pow(Mathf.Abs(Mathf.Sin(t*113)),3))*Env(t,.002f,.12f));
            Make("boss_shell_launch",.34f,t=>(Sweep(t,130,45,.34f)*.42f+N()*.20f)*Env(t,.008f,.14f));
            Make("station_turbine",1.55f,t=>(Sweep(t,60,172,1.55f)*.19f+Sweep(t,182,528,1.55f)*.07f+N()*.05f)*Env(t,.16f,.73f));
            Make("station_strike",.27f,t=>(Sweep(t,420,110,.16f)*.28f+Sweep(t,925,610,.22f)*.14f+N()*.32f)*Env(t,.001f,.075f));
            Make("station_break",.71f,t=>(N()*.41f+Sweep(t,162,32,.53f)*.5f)*Env(t,.004f,.25f));
            Make("station_windup",.62f,t=>(Sweep(t,132,810,.62f)*.14f+Sweep(t,58,212,.62f)*.3f+N()*.06f)*Env(t,.42f,.09f));
            Make("station_laser",.79f,t=>{
                float front=(Sweep(t,1660,250,.19f)*.25f+N()*.36f)*Env(t,.002f,.049f);
                float beam=Sweep(t,320,106,.55f)*.30f+Sweep(t,136,51,.60f)*.25f+Square(t,122)*.07f+N()*.10f;
                return front+beam*Env(t,.018f,.34f)*Mathf.Clamp01((.79f-t)/.35f);
            });
            Make("boss_coil",1.1f,t=>(Sweep(t,85,240,1.1f)*.2f+N()*.05f)*Env(t,.06f,.8f));
            Make("boss_absorb",1.25f,t=>(Sweep(t,65,155,1.25f)*.16f+N()*.11f*(.4f+.6f*Mathf.Abs(Mathf.Sin(t*6.2832f*7))))*Env(t,.1f,.8f));
            Make("boss_scrap_pack",.36f,t=>(Sweep(t,160,48,.36f)*.32f+N()*.22f*Mathf.Pow(Mathf.Abs(Mathf.Sin(t*6.2832f*19)),8))*Env(t,.008f,.24f));
            Make("boss_scrap_burst",.72f,t=>(Sweep(t,105,32,.38f)*.52f*Env(t,.001f,.18f)+N()*.46f*Env(t,.001f,.075f)+N()*.17f*Mathf.Pow(Mathf.Abs(Mathf.Sin(t*6.2832f*31)),5)*Env(t,.035f,.31f))*.9f);
            Make("boss_windup",.18f,t=>(Sweep(t,180,55,.18f)*.25f+N()*.06f)*Env(t,.006f,.10f));
            Make("boss_charge_rush",.24f,t=>(N()*.38f+Sweep(t,90,460,.24f)*.25f)*Mathf.Clamp01(t*26)*Mathf.Clamp01((.24f-t)*30));
            Make("boss_rush",.46f,t=>(N()*.38f+Sweep(t,90,460,.46f)*.25f)*Mathf.Clamp01(t*12)*Mathf.Clamp01((.46f-t)*15));
            Make("vent_ignite",.68f,t=>(N()*.29f+Sweep(t,285,74,.68f)*.26f)*Env(t,.021f,.24f));
            Make("drill_spin",.87f,t=>(N()*.21f+Sweep(t,92,185,.87f)*.30f+Sweep(t,334,585,.87f)*.09f)
                *(.64f+.36f*Mathf.Sin(t*(106+55*t)))*Env(t,.08f,.39f));
            Make("engine_skip",.40f,t=>(Sweep(t,645,83,.4f)*.23f+Sweep(t,130,715,.4f)*.16f+N()*.21f)*Env(t,.018f,.13f));
            Make("flare_focus",.87f,t=>(Sweep(t,156,745,.87f)*.23f+Sweep(t,219,1090,.87f)*.13f+N()*.15f)*Env(t,.49f,.19f));
            Make("breach",.73f,t=>(N()*.25f+Sweep(t,176,53,.73f)*.33f+Sweep(t,856,179,.73f)*.13f)
                *(.5f+.45f*Mathf.Sin(t*53))*Env(t,.04f,.34f));
            Make("boss_contact",1.2f,t=>(Sweep(t,80,24,.5f)*.6f*Env(t,.001f,.24f)+N()*.42f*Env(t,.001f,.055f)+(Mathf.Sin(t*6.2832f*361)+Mathf.Sin(t*6.2832f*577))*.065f*Env(t,.002f,.16f)+N()*.12f*Env(Mathf.Max(0,t-.12f),.002f,.19f)*(t>.12f?1:0))*.9f);
            // A short fracture followed by two smaller chips. Leave room for the deck knock.
            Make("ice_crack",.34f,t=>{
                float shard=N()*.47f+Sweep(t,2140,1530,.14f)*.18f+Sweep(t,3260,2710,.13f)*.1f;
                float taps=Env(t,.001f,.038f);
                if(t>.028f)taps+=.56f*Env(t-.028f,.001f,.021f);
                if(t>.074f)taps+=.31f*Env(t-.074f,.002f,.051f);
                return shard*taps+Sweep(t,804,568,.24f)*.15f*Env(t,.001f,.094f);
            });
            Make("whoosh",.25f,t=>(N()*.29f+Sweep(t,660,160,.25f)*.19f)*Env(t,.06f,.06f));
            Make("freeze_cast",.45f,t=>{
                float hiss=N()*.34f*Env(t,.026f,.065f);
                float glass=(Sweep(t,1320,2210,.17f)*.23f+Sweep(t,1850,2930,.28f)*.16f)*Env(t,.016f,.12f);
                return glass+hiss+Sweep(t,610,295,.20f)*.21f*Env(t,.009f,.1f);
            });
            Make("drone_collect",.15f,t=>(Sweep(t,1440,670,.1f)*.41f+N()*.13f)*Env(t,.003f,.039f)
                + (t>.052f?Sweep(t-.052f,850,1680,.095f)*.21f*Env(t-.052f,.002f,.025f):0));
            Make("mine_set",.22f,t=>(Sweep(t,310,98,.14f)*.4f+N()*.12f)*Env(t,.003f,.046f)
                + (t>.11f?Sweep(t-.11f,770,760,.1f)*.24f*Env(t-.11f,.003f,.028f):0));
            Make("nova_seed",.75f,t=>(Sweep(t,174,670,.74f)*.3f+Sweep(t,348,1340,.74f)*.13f+N()*.1f)*Env(t,.055f,.3f));
            Make("nova_burst",.95f,t=>Sweep(t,205,42,.31f)*.47f*Env(t,.003f,.22f)
                +N()*.42f*Env(t,.003f,.14f)+Sweep(t,860,372,.7f)*.16f*Env(t,.02f,.26f));
            Make("peril",.45f,t=>{
                float beat=t<.17f?t:t-.17f;
                return (Sweep(beat,390,368,.14f)*.35f+Sweep(beat,780,736,.14f)*.16f)*Env(beat,.006f,.048f);
            });
            Make("peril_tick",.14f,t=>(Sweep(t,245,115,.085f)*.46f+Square(t,755)*.13f)*Env(t,.002f,.033f));

            // Boss cues have a short transient plus a pitched body which survives
            // small speakers. The noise generator is local, never the gameplay RNG.
            Make("boss_shield_clamp",.67f,t=>{
                float clasp=(Sweep(t,390,81,.092f)*.45f+N()*.25f)*Env(t,.002f,.042f);
                float lockTone=(Sweep(t,238,242,.64f)*.22f+Sweep(t,351,363,.64f)*.14f)*Env(t,.052f,.29f);
                return clasp+lockTone+(t>.09f?N()*.27f*Env(t-.09f,.003f,.04f):0);
            });
            Make("boss_cinch",.19f,t=>(Sweep(t,397,545,.16f)*.27f+Sweep(t,161,103,.11f)*.16f+N()*.06f)*Env(t,.006f,.054f));
            Make("boss_nozzle",.27f,t=>(Sweep(t,109,354,.23f)*.38f+N()*.19f)*Env(t,.008f,.085f)
                +(t>.046f?Sweep(t-.046f,713,886,.15f)*.18f*Env(t-.046f,.003f,.04f):0));
            Make("boss_arc",.65f,t=>{
                float strike=(N()*.41f+Sweep(t,3380,312,.10f)*.17f)*Env(t,.001f,.045f);
                float echo=(t>.076f?N()*.22f*Env(t-.076f,.001f,.075f):0);
                return strike+echo+(Sweep(t,141,45,.43f)*.36f+N()*.058f)*Env(t,.012f,.23f);
            });
            Make("boss_ice_split",.47f,t=>{
                float shard=Sweep(t,1760,1337,.27f)*.15f+Sweep(t,2573,1834,.34f)*.07f+N()*.31f;
                float tabs=Env(t,.001f,.025f);
                if(t>.054f)tabs+=Env(t-.054f,.002f,.051f);
                if(t>.114f)tabs+=.74f*Env(t-.114f,.003f,.075f);
                return shard*tabs+Sweep(t,401,94,.31f)*.26f*Env(t,.005f,.13f);
            });
            Make("boss_solar_cut",.26f,t=>(Sweep(t,730,326,.14f)*.26f+N()*.23f)*Env(t,.002f,.06f)
                +Sweep(t,818,963,.19f)*.13f*Env(t,.016f,.074f));
            Make("boss_solar_hit",.75f,t=>{
                float push=Sweep(t,199,54,.39f)*.48f*Env(t,.005f,.17f);
                float ember=N()*(.16f+.12f*Mathf.Sin(t*86))*Env(t,.013f,.27f);
                return push+ember+Sweep(t,970,212,.43f)*.12f*Env(t,.006f,.09f);
            });
            Make("gravity_wind",2.98f,t=>{
                float s=t/3f;
                float beat=Mathf.Sin(8*t+2*t*t*t);
                return (Sweep(t,63,198,3)*.23f+Sweep(t,95,291,3)*.14f+N()*.034f)*(.58f+.42f*beat)
                    *Mathf.Min(1,t*3)*(.4f+.6f*s);
            });
            Make("gravity_merge",1.35f,t=>Sweep(t,168,39,.22f)*.56f*Env(t,.004f,.28f)
                +Sweep(t,81,34,.7f)*.26f*Env(t,.042f,.42f)
                +(N()*.25f+Sweep(t,930,123,.18f)*.12f)*Env(t,.002f,.084f));
            Make("gravity_jet",1.04f,t=>(Sweep(t,110,45,.23f)*.49f+N()*.23f)*Env(t,.006f,.22f)
                + (Sweep(t,1540,380,.25f)+Sweep(t,1880,481,.37f))*.11f*Env(t,.006f,.23f)
                + N()*Mathf.Pow(Mathf.Abs(Mathf.Sin(t*55)),6)*.18f*Env(t,.03f,.28f));
            Make("stellar_draw",.86f,t=>(Sweep(t,80,410,.85f)*.37f+Sweep(t,205,1540,.86f)*.17f+N()*.06f)
                *Mathf.SmoothStep(0,1,t/.53f)*Mathf.Clamp01((.81f-t)/.085f));
            Make("stellar_break",1.85f,t=>{
                float crack = (N()*.53f+Sweep(t,1050,115,.14f)*.29f)*Env(t,.001f,.043f);
                float sub = (Sweep(t,122,34,.45f)*.55f+Sweep(t,73,31,.82f)*.28f)*Env(t,.008f,.42f);
                return crack+sub+N()*.13f*Env(t,.04f,.31f)+Sweep(t,925,484,1.75f)*.08f*Env(t,.1f,.45f);
            });
            Make("stellar_arc",1.38f,t=>{
                float swell=Mathf.Max(0,1-Mathf.Abs(t-.63f)/.63f);
                return swell*(Sweep(t,78,47,1.35f)*.44f+N()*.086f+Sweep(t,213,102,.91f)*.18f)
                    + (t>.62f?Sweep(t-.62f,180,59,.4f)*.33f*Env(t-.62f,.016f,.14f):0);
            });
            Make("boss_seal",.31f,t=>(Sweep(t,280,917,.25f)*.26f+Sweep(t,562,1390,.22f)*.13f+N()*.08f)*Env(t,.007f,.104f));
            Make("boss_tear",.64f,t=>{
                float slip=.33f+.67f*Mathf.Pow(Mathf.Abs(Mathf.Sin(t*170-t*t*81)),3);
                return (N()*.26f+Sweep(t,763,97,.35f)*.22f)*slip*Env(t,.003f,.20f)
                    +Sweep(t,128,49,.46f)*.38f*Env(t,.016f,.21f);
            });
            // Distant radio reflections, with a different timbre in each flight region.
            Make("orbit_inner",2.1f,t=>(Sweep(t,330,326,2)*.36f+Sweep(t,492,486,2)*.15f)*Env(t,.12f,.54f));
            Make("orbit_giant",2.5f,t=>(Sweep(t,95,66,2.5f)*.53f+N()*.045f)*Env(t,.39f,.9f));
            Make("orbit_outer",2.4f,t=>(Sweep(t,661,492,2.4f)*.18f+Sweep(t,333,370,2.4f)*.25f)*Env(t,.32f,.62f));
            Make("orbit_loop",2.6f,t=>(Sweep(t,147,293,2.6f)*.31f+Sweep(t,294,146,2.6f)*.26f)*Env(t,.38f,1));
            Make("rack_light",.12f,t=>(Sweep(t,1290,420,.10f)*.27f+N()*.07f)*Env(t,.003f,.032f));
            Make("rack_heavy",.22f,t=>(Sweep(t,254,57,.16f)*.58f+N()*.23f)*Env(t,.004f,.054f));
            Make("rack_charge",.29f,t=>(Sweep(t,332,916,.21f)*.38f+Sweep(t,660,1530,.22f)*.12f)*Env(t,.007f,.11f));
        }

        static readonly string[] FlightBeds={"orbit_inner","orbit_giant","orbit_outer","orbit_loop"};
        static readonly float[] SidePitch={1,1.15f,.72f,1,.83f,1.39f,1.32f,.69f,1.05f};
        public static void SideRelease(int weapon,bool awake)
        {
            if (I==null || I.Muted || weapon<1 || weapon>=SidePitch.Length) return;
            if (awake) Play("rack_charge",.45f,.31f,0);
            bool light=weapon==1 || weapon==2 || weapon==5;
            var name=light ? "rack_light" : "rack_heavy";
            float now=Time.unscaledTime;
            if (I.lastAt.TryGetValue(name,out float last) && now-last < .135f) return;
            I.lastAt[name]=now;
            PlayPitch(name,light ? .33f : .48f,SidePitch[weapon]);
        }

        public static void RegionEcho(int rank,bool endless)
        {
            var id=FlightBeds[endless ? 3 : rank < 3 ? 0 : rank < 7 ? 1 : 2];
            PlayPitch(id,.36f,1+.038f*(rank%3));
        }

        const int GeneralVoices = 12, CueVoices = 6;
        int nextCue;
        float duckUntil, warningUntil;
        int nextWarning;
        // Lower the tails of shots and cheers already ringing when a warning starts.
        // Newly triggered sounds keep the same balance during the release.
        float alarmMix=1f;
        void Update()
        {
            if (alarmMix>=1 && Time.unscaledTime>=warningUntil) return;
            ApplyAlarmMix(Time.unscaledTime<warningUntil ? .32f : Mathf.MoveTowards(alarmMix,1,Time.unscaledDeltaTime*3.4f));
        }

        void ApplyAlarmMix(float gain)
        {
            if (Mathf.Approximately(gain,alarmMix)) return;
            alarmMix=gain;
            for(int i=0;i<GeneralVoices;i++)voices[i].volume=Mathf.Lerp(.12f,1,gain);
            voices[GeneralVoices+CueVoices].volume=gain;
            voices[GeneralVoices+CueVoices+1].volume=gain;
        }

        void RouteSound(string id, AudioClip clip, float volume, float pitch)
        {
            // Paused listeners keep one-shots queued. Discard them while unfocused
            // so they cannot exhaust channels or all play at once on returning.
            if (AudioListener.pause || SfxVol <= 0 || volume <= 0) return;
            bool station=id.StartsWith("station_",System.StringComparison.Ordinal);
            bool cue = station || id=="vent_ignite" || id=="engine_skip" || id=="drill_spin" || id=="flare_focus" || id=="breach"
                || id.StartsWith("boss_", System.StringComparison.Ordinal) || id=="peril" || id=="peril_tick"
                || id=="ice_crack" || id=="freeze_cast" || id=="nova_burst" || id.StartsWith("stellar_", System.StringComparison.Ordinal);
            float mix = volume*.8f*SfxVol*SfxBase;
            bool warning = id=="peril_tick" || id=="peril" || id=="vent_ignite" || id=="boss_signal_arm"
                || id=="boss_signal_warn" || id=="boss_alarm" || id=="boss_lock" || id=="boss_relay_open" || id=="warn";
            if (warning)
            {
                // Two dedicated channels keep both halves of a warning clear of awakening sounds.
                var alarm = voices[GeneralVoices+4+nextWarning];
                nextWarning = 1-nextWarning;
                alarm.Stop();
                alarm.pitch = pitch;
                alarm.PlayOneShot(clip,mix*1.49f);
                warningUntil = Mathf.Max(warningUntil,Time.unscaledTime+.42f);
                ApplyAlarmMix(.32f);
                return;
            }
            bool alarmActive = Time.unscaledTime < warningUntil;
            if (id.StartsWith("chain_", System.StringComparison.Ordinal))
            {
                var melody = voices[GeneralVoices+CueVoices+1];
                melody.Stop();
                melody.PlayOneShot(clip,mix * 1.22f);
                duckUntil = Mathf.Max(duckUntil,Time.unscaledTime+clip.length-.10f);
                return;
            }
            if (id == "stream_tip")
            {
                // Keep the rising notes in tune even at hundreds of hits per second.
                var chime = voices[GeneralVoices+CueVoices];
                chime.pitch = pitch;
                chime.PlayOneShot(clip, mix * 1.13f);
                return;
            }
            if (cue)
            {
                // Reserve sources so rapid hits cannot re-pitch the telegraph in mid-note.
                int slot=nextCue;
                for(int j=0;j<CueVoices-2;j++) {
                    int candidate=(nextCue+j)%(CueVoices-2);
                    if(!voices[GeneralVoices+candidate].isPlaying){slot=candidate;break;}
                }
                int index=GeneralVoices+slot;
                nextCue=(slot+1)%(CueVoices-2);
                var channel = voices[index];
                channel.pitch = pitch;
                channel.PlayOneShot(clip,mix*(alarmActive ? .68f : station ? 1.07f : 1.17f));
                duckUntil = Mathf.Max(duckUntil,Time.unscaledTime+Mathf.Min(.36f,clip.length));
                return;
            }
            var v=voices[next];
            next=(next+1)%GeneralVoices;
            v.pitch=pitch;
            v.PlayOneShot(clip,alarmActive ? .64f*mix : Time.unscaledTime < duckUntil ? .53f*mix : mix);
        }

        // ───────────────────────────────── 재생

        /// <summary>
        /// minGap = 같은 소리를 이 초 안에 다시 안 낸다 (초당 수십 번 터지는 장르라 안 막으면 소음이다 —
        /// Wiki_gm: 이 장르는 이벤트 빈도가 다른 장르의 10배).
        /// </summary>
        public static void Play(string name, float volume = 1f, float minGap = 0.03f, float pitchJitter = 0.06f)
        {
            if (I == null || I.Muted || !I.clips.TryGetValue(name, out var clip)) return;
            float now = Time.unscaledTime;
            if (I.lastAt.TryGetValue(name, out var last) && now - last < minGap) return;
            I.lastAt[name] = now;
            I.RouteSound(name, clip, volume, 1f + Random.Range(-pitchJitter, pitchJitter));
        }
        public static float SfxVol = 1f;
        const float SfxBase = 0.6f;                                       // 🎚 효과음 전체 — 09-25 측정: 출동 중 평균 0.22 · 최고 1.0(찢어짐)                                   // ⚙ 설정 — 효과음 크기

        /// <summary>음높이를 정해서 (경매 띡띡 — 오를수록 높게)</summary>
        public static void PlayPitch(string name, float volume, float pitch)
        {
            if (I == null || I.Muted || !I.clips.TryGetValue(name, out var clip)) return;
            I.RouteSound(name, clip, volume, pitch);
        }

        public void ToggleMute()
        {
            Muted = !Muted;
            PlayerPrefs.SetInt(MuteKey, Muted ? 1 : 0);
            PlayerPrefs.Save();
            if (Muted) foreach (var v in voices) v.Stop();
            if (Muted) StopBridgeAudio();
        }

        // ───────────────────────────────── 합성

        void Make(string name, float seconds, System.Func<float, float> f)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate), -1f, 1f);
            // 끝 5ms 는 0 으로 — 뚝 끊기는 딸깍 소리를 없앤다
            int tail = Mathf.Min(n, Rate / 200);
            for (int i = 0; i < tail; i++) data[n - 1 - i] *= i / (float)tail;
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            clips[name] = clip;
        }

        static float FanfareSample(ChainFanfare score, float time)
        {
            float mix = 0;
            for (int i = 0; i < score.notes.Length; i++)
            {
                var note = score.notes[i];
                float t = time - note.time;
                if (t < 0) break;
                bool last = i == score.notes.Length - 1;
                float phase = 6.283185f * note.hz * t;
                float body = Mathf.Sin(phase);
                if (score == ChainFanfare.Rush)
                {
                    // Staccato arcade synth and a descending kick.
                    mix += (.41f*body + .12f*Square(t,note.hz*.5f) + .10f*Mathf.Sin(2*phase))
                        * Env(t,.003f,last?.16f:.07f);
                }
                else if (score == ChainFanfare.Spectrum)
                {
                    // Bubble arpeggio. The attack scoops up into each note.
                    mix += (.44f*Mathf.Sin(phase + 2.1f*Mathf.Exp(-85*t)) + .16f*Mathf.Sin(phase*.5f))
                        * Env(t,.006f,last?.13f:.072f);
                }
                else if (score == ChainFanfare.Platinum)
                {
                    // A struck bell with quiet, inharmonic upper partials.
                    mix += (.31f*body + .19f*Mathf.Sin(phase*.5f)) * Env(t,.003f,.23f)
                        + .15f*Mathf.Sin(2.013f*phase) * Env(t,.002f,.062f);
                    if (last) mix += .17f*Mathf.Sin(phase/3) * Env(t,.018f,.31f);
                }
                else
                {
                    // Ascending brass, a rest, then the full C major chord.
                    float chord = last ? .20f*Mathf.Sin(phase/3) + .14f*Mathf.Sin(phase*5/12) : 0;
                    mix += (.26f*body + .20f*Mathf.Sin(phase*.5f) + .085f*Mathf.Sin(phase*1.5f) + chord)
                        * Env(t,.018f,last?.29f:.11f);
                }
                if (last || score == ChainFanfare.Rush || score == ChainFanfare.Legend)
                    mix += (last?.34f:.21f)*Mathf.Sin(6.2832f*(64*t+2.6f*(1-Mathf.Exp(-34*t))))
                        * Env(t,.004f,last?.108f:.05f);
            }
            return mix;
        }

        static float Env(float t, float attack, float decay) => t < attack ? t / attack : Mathf.Exp(-(t - attack) / decay);
        static float Sweep(float t, float f0, float f1, float len)
        {
            float k = (f1 - f0) / len;
            return Mathf.Sin(6.2832f * (f0 * t + 0.5f * k * t * t));
        }
        static float Square(float t, float f) => Mathf.Sin(6.2832f * f * t) >= 0 ? 1f : -1f;
        static float Arp(float t, float[] notes, float step)
        {
            float s = 0;
            for (int i = 0; i < notes.Length; i++)
            {
                float tt = t - i * step;
                if (tt < 0) break;
                s += Mathf.Sin(6.2832f * notes[i] * tt) * Mathf.Exp(-tt / 0.35f);
            }
            return s * 0.5f;
        }
    }
}
