using System.Collections.Generic;
using UnityEngine;

namespace SalvageRun.Orbit
{
    /// <summary>
    /// 🔴 소리 — 음원 파일 없이 코드로 합성한다.
    ///
    /// ⚠️ 만든 쪽(Claude)은 소리를 못 듣는다. 크기 · 음색은 사장님이 들어보고 판정하신다.
    ///    값은 전부 이 파일 위쪽 Make(...) 줄에 있다. M 키 / Esc 메뉴로 끈다.
    /// ⚠️ 씬에 AudioListener 가 없으면 소리가 안 난다 — 없으면 카메라에 붙인다 (Wiki_gm verification ⑧).
    /// </summary>
    public class OrbitSfx : MonoBehaviour
    {
        public static OrbitSfx I;
        const int Rate = 44100;
        const string MuteKey = "orbit.mute";

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> lastAt = new Dictionary<string, float>();
        readonly List<AudioSource> voices = new List<AudioSource>();
        readonly float[] voiceEnd = new float[12];
        public bool Muted { get; private set; }

        void Awake()
        {
            I = this;
            Muted = PlayerPrefs.GetInt(MuteKey, 0) == 1;
            var cam = Camera.main;
            if (FindFirstObjectByType<AudioListener>() == null && cam != null) cam.gameObject.AddComponent<AudioListener>();
            for (int i = 0; i < 12; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                voices.Add(src);
            }
            var rng = new System.Random(3);
            float N() => (float)(rng.NextDouble() * 2 - 1);

            // 이름 · 길이(초) · 파형
            Make("pick", 0.07f, t => Sweep(t, 900, 1500, 0.07f) * Env(t, 0.004f, 0.03f) * 0.5f);
            Make("tick", 0.03f, t => N() * Env(t, 0.001f, 0.008f) * 0.35f); Make("hit", 0.06f, t => (Mathf.Sin(6.2832f * 1250 * t) * 0.55f + Mathf.Sin(6.2832f * 2500 * t) * 0.2f + N() * 0.25f * Env(t, 0.001f, 0.006f)) * Env(t, 0.001f, 0.022f) * 0.5f);
            Make("talk", 0.06f, t => (Square(t, 480) * 0.3f + Mathf.Sin(6.2832f * 960 * t) * 0.35f) * Env(t, 0.003f, 0.018f) * 0.55f);   // 💬 NPC 대사 한 글자씩 — 말하는 사람마다 음높이만 다르게
            Make("coin", 0.16f, t => (Mathf.Sin(6.2832f * 1568 * t) + 0.6f * Mathf.Sin(6.2832f * 2093 * t)) * Env(t, 0.002f, 0.05f) * 0.35f);
            Make("blast", 0.32f, t => (Sweep(t, 140, 45, 0.32f) * 0.8f + N() * 0.5f * Env(t, 0.001f, 0.05f)) * Env(t, 0.003f, 0.09f));
            Make("clank", 0.14f, t => (Square(t, 230) * 0.4f + Mathf.Sin(6.2832f * 1310 * t) * 0.3f + N() * 0.3f) * Env(t, 0.001f, 0.04f) * 0.6f);
            Make("break", 0.6f, t => (N() * 0.7f + Sweep(t, 110, 35, 0.6f) * 0.6f) * Env(t, 0.004f, 0.18f));
            Make("collide", 0.35f, t => (N() * 0.6f + Sweep(t, 90, 40, 0.35f) * 0.4f) * Env(t, 0.002f, 0.1f) * 0.8f);
            Make("buy", 0.2f, t => (t < 0.08f ? Mathf.Sin(6.2832f * 660 * t) : Mathf.Sin(6.2832f * 990 * t)) * Env(t % 0.08f, 0.003f, 0.05f) * 0.35f);
            Make("unit", 0.9f, t => Arp(t, ArpUnit, 0.09f) * Env(t, 0.005f, 0.45f) * 0.4f);
            Make("warn", 0.8f, t => Square(t, t % 0.4f < 0.2f ? 740 : 560) * 0.25f * Env(t % 0.4f, 0.005f, 0.15f));
            Make("lock", 1.4f, t => (Sweep(t, 70, 28, 1.4f) * 0.9f + N() * 0.5f * Env(t, 0.002f, 0.25f)) * Env(t, 0.005f, 0.5f));
            Make("cine", 2.4f, t => (Sweep(t, 55, 30, 2.4f) * 0.8f + N() * 0.35f * Env(t, 0.01f, 0.6f) + Mathf.Sin(6.2832f * 110 * t) * 0.2f * Mathf.Clamp01(t)) * Env(t, 0.01f, 1.1f));
            // 지구 보급 · 붕괴 경고
            Make("launch", 1.1f, t => (Sweep(t, 55, 480, 1.1f) * 0.45f + N() * 0.4f * Env(t, 0.04f, 0.45f)) * Env(t, 0.06f, 0.55f) * 0.6f);   // 출발
            Make("supply", 0.5f, t => (Sweep(t, 300, 1100, 0.5f) * 0.5f + N() * 0.25f * Env(t, 0.01f, 0.12f)) * Env(t, 0.02f, 0.22f) * 0.5f);
            Make("grab", 0.22f, t => (Mathf.Sin(6.2832f * 880 * t) * 0.5f + Mathf.Sin(6.2832f * 1320 * t) * 0.4f) * Env(t, 0.003f, 0.08f) * 0.45f);
            Make("danger", 0.5f, t => (Square(t, t % 0.25f < 0.125f ? 320 : 250) * 0.3f + Sweep(t, 180, 120, 0.5f) * 0.3f) * Env(t % 0.25f, 0.004f, 0.1f) * 0.7f);
            // 복권 · 그 밖의 소리 (사장님 「복권 당첨 사운드 · 지금 소리 없는 것들 채우기」 10-16)
            Make("jackpot", 1.8f, t => (Arp(t, ArpJackpot, 0.07f) * 0.9f + Mathf.Sin(6.2832f * 3136 * t) * 0.12f * Mathf.Abs(Mathf.Sin(t * 40)) * Env(t, 0.35f, 0.6f) + (t > 0.4f ? N() * 0.08f * Env(t - 0.4f, 0.01f, 0.5f) * (Mathf.Sin(t * 90) > 0.7f ? 1 : 0) : 0)) * Env(t, 0.005f, 0.9f) * 0.55f);   // 1 · 2등 — 높이 오르는 화음 + 반짝 + 동전 비
            Make("winmid", 1.1f, t => (Arp(t, ArpWinmid, 0.06f) * 0.8f + Mathf.Sin(6.2832f * 3136 * t) * 0.1f * Mathf.Abs(Mathf.Sin(t * 50)) * Env(t, 0.25f, 0.3f)) * Env(t, 0.004f, 0.5f) * 0.5f);   // 🎟 5 ~ 3등 — 등수 높을수록 도파민 (사장님 11-08)
            Make("fanfare", 3.2f, t => ((t < 0.5f ? Arp(t, ArpFanfare, 0.06f) * 0.7f : 0) + (t >= 0.42f ? (Mathf.Sin(6.2832f * 523 * t) + Mathf.Sin(6.2832f * 659 * t) + Mathf.Sin(6.2832f * 784 * t) + 0.7f * Mathf.Sin(6.2832f * 1047 * t)) * 0.2f * (1 + 0.25f * Mathf.Sin(t * 34)) * Env(t - 0.42f, 0.03f, 1.3f) : 0) + Mathf.Sin(6.2832f * 3520 * t) * 0.1f * Mathf.Abs(Mathf.Sin(t * 60)) * Env(t, 0.5f, 1.2f) + (t > 0.42f && t < 1.6f ? N() * 0.07f * (Mathf.Sin(t * 120) > 0.6f ? 1 : 0) : 0)) * 0.6f);   // 🎟 1등 — 오르는 화음 → 큰 화음 지속 + 반짝 + 동전 비
            Make("win", 0.7f, t => Arp(t, ArpWin, 0.07f) * Env(t, 0.004f, 0.3f) * 0.55f);   // 3등 이하 당첨
            Make("scratch", 0.07f, t => N() * (0.5f + 0.5f * Mathf.Sin(6.2832f * 2600 * t)) * Env(t, 0.004f, 0.025f) * 0.3f);   // 은박 긁기
            Make("zap", 0.2f, t => (N() * (Mathf.Sin(6.2832f * 70 * t) > 0.2f ? 1 : 0.15f) * 0.6f + Sweep(t, 2200, 700, 0.2f) * 0.25f) * Env(t, 0.002f, 0.06f) * 0.55f);   // 번개
            Make("whoosh", 0.9f, t => N() * Mathf.Sin(3.1416f * Mathf.Clamp01(t / 0.9f)) * (0.4f + 0.6f * Mathf.Abs(Sweep(t, 400, 120, 0.9f))) * 0.35f);   // 휙 지나감 (진공 · 관광선)
            Make("ending", 2.2f, t => (Mathf.Sin(6.2832f * 262 * t) + Mathf.Sin(6.2832f * 330 * t) + Mathf.Sin(6.2832f * 392 * t) + 0.5f * Mathf.Sin(6.2832f * 523 * t)) * 0.18f * Env(t, 0.08f, 1.0f));
            // ⏩ 돌려 보기 — 테이프 빨리 감기 · 째깍 · 속보 상승/하락 · 테이프 멈춤 · 숫자 세기 · 이득/손해 (사장님 「돌려 보기 사운드도」 11-07)
            Make("ffwd", 1.1f, t => (Sweep(t, 180, 1900, 1.1f) * 0.35f + Square(t, 60 + 900 * t) * 0.12f + N() * 0.18f * (0.5f + 0.5f * Mathf.Sin(6.2832f * 28 * t))) * Env(t, 0.02f, 0.5f) * 0.55f);   // 위잉 — 감기 시작
            Make("ffblip", 0.045f, t => (Sweep(t, 1400, 1900, 0.045f) * 0.5f + N() * 0.2f) * Env(t, 0.001f, 0.015f) * 0.4f);   // 돌리는 동안 째깍 (PlayAt 으로 음높이 올림)
            Make("newsup", 0.42f, t => (Square(t, t < 0.12f ? 660 : t < 0.24f ? 880 : 1320) * 0.22f + Mathf.Sin(6.2832f * 2640 * t) * 0.12f * Env(t, 0.25f, 0.1f)) * Env(t % 0.12f, 0.003f, 0.08f) * 0.6f);   // ▲ 속보
            Make("newsdn", 0.5f, t => (Square(t, t < 0.14f ? 520 : t < 0.28f ? 390 : 260) * 0.24f + Sweep(t, 160, 70, 0.5f) * 0.25f) * Env(t % 0.14f, 0.003f, 0.1f) * 0.6f);   // ▼ 속보
            Make("tapestop", 0.55f, t => (Sweep(t, 1500, 60, 0.55f) * 0.4f + N() * 0.15f * Env(t, 0.005f, 0.2f)) * Env(t, 0.005f, 0.3f) * 0.55f);   // 위우웅 — 다 돌림
            Make("count", 0.025f, t => Mathf.Sin(6.2832f * 2200 * t) * Env(t, 0.001f, 0.01f) * 0.25f);   // 숫자 세는 또르르
            Make("lose", 0.75f, t => Arp(t, ArpLose, 0.12f) * Env(t, 0.004f, 0.35f) * 0.45f);   // 손해 — 내려가는 세 음
            // 📦 보급 상자 (11-22 「연출 조금은 · 사운드 있나」 · PixelLab 소리는 요금제 밖이라 합성)
            Make("box_press", 0.2f, t => (Sweep(t, 170, 55, 0.2f) * 0.8f + N() * 0.45f * Env(t, 0.001f, 0.012f)) * Env(t, 0.002f, 0.07f) * 0.75f);   // 쿵 · 딸깍
            Make("box_shake", 0.42f, t => (N() * 0.5f + Square(t, 190) * 0.18f) * Env(t % 0.14f, 0.001f, 0.028f) * 0.45f);   // 덜컹 셋
            Make("box_open", 0.62f, t => (t < 0.05f ? (Square(t, 320) * 0.45f + N() * 0.45f) * Env(t, 0.001f, 0.018f) : 0) + N() * 0.26f * Mathf.Clamp01((t - 0.03f) / 0.05f) * Env(t, 0.05f, 0.2f) + Sweep(t, 260, 900, 0.62f) * 0.12f * Env(t, 0.04f, 0.2f));   // 철컥 + 칙 (봉인 풀림)
            Make("card_deal", 0.09f, t => N() * (0.5f + 0.5f * Mathf.Sin(6.2832f * 1800 * t)) * Env(t, 0.004f, 0.028f) * 0.32f);   // 착
            Make("card_flip", 0.07f, t => (N() * 0.35f * Env(t, 0.001f, 0.014f) + Sweep(t, 1700, 2600, 0.07f) * 0.16f * Env(t, 0.002f, 0.022f)));   // 탁
            Make("reveal_rare", 0.5f, t => Arp(t, ArpRare, 0.1f) * Env(t, 0.003f, 0.22f) * 0.42f);   // 띵딩 (파랑)
            Make("reveal_hero", 1.0f, t => (Arp(t, ArpHero, 0.07f) * 0.8f + Mathf.Sin(6.2832f * 2637 * t) * 0.12f * Mathf.Abs(Mathf.Sin(t * 45)) * Env(t, 0.28f, 0.35f)) * Env(t, 0.004f, 0.45f) * 0.5f);   // 반짝 올라감 (보라)
            Make("reveal_legend", 1.9f, t => (Sweep(t, 95, 38, 0.5f) * 0.7f * Env(t, 0.002f, 0.14f) + (t > 0.12f ? (Mathf.Sin(6.2832f * 523 * t) + Mathf.Sin(6.2832f * 659 * t) + Mathf.Sin(6.2832f * 784 * t) + 0.7f * Mathf.Sin(6.2832f * 1047 * t)) * 0.16f * Env(t - 0.12f, 0.03f, 0.75f) : 0) + Mathf.Sin(6.2832f * 3136 * t) * 0.1f * Mathf.Abs(Mathf.Sin(t * 38)) * Env(t, 0.35f, 0.6f)) * 0.75f);   // 쿵 + 금빛 화음
            Make("rainbow", 0.9f, t => (Sweep(t, 700, 2300, 0.9f) * 0.18f + Mathf.Sin(6.2832f * 3136 * t) * 0.12f * Mathf.Abs(Mathf.Sin(t * 30))) * Env(t, 0.18f, 0.35f) * 0.6f);   // 무지개 예고 — 유리 반짝 상승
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
            float pc = 1f + Random.Range(-pitchJitter, pitchJitter); var v = I.Voice(clip, pc, now);
            v.pitch = pc;
            v.PlayOneShot(clip, volume * 0.8f * SfxVol * SfxBase * Busy(now) * Quiet(now));
        }
        /// <summary>💥 타격감 — 음높이를 정해서 (깎인 만큼 올라가는 「틱」)</summary>
        public static void PlayPitch(string name, float volume, float pitch, float minGap = 0.04f)
        {
            if (I == null || I.Muted || !I.clips.TryGetValue(name, out var clip)) return;
            float now = Time.unscaledTime; string key = name + "~p";
            if (I.lastAt.TryGetValue(key, out var last) && now - last < minGap) return;
            I.lastAt[key] = now;
            var v = I.Voice(clip, pitch, now); v.pitch = pitch;
            v.PlayOneShot(clip, volume * 0.8f * SfxVol * SfxBase * Busy(now) * Quiet(now));
        }
        // 🔉 0.4초 안에 소리가 많이 겹칠수록 하나하나를 줄인다 (한두 개일 땐 그대로) — 사장님 「나중 가면 효과음이 너무 시끄러워」 10-16
        readonly Queue<float> recent = new Queue<float>();
        static float Busy(float now)
        {
            var q = I.recent; while (q.Count > 0 && now - q.Peek() > 0.4f) q.Dequeue(); q.Enqueue(now);
            int n = q.Count; return n <= 3 ? 1f : Mathf.Max(0.3f, 1.8f / Mathf.Sqrt(n));   // 4개 0.9 · 9개 0.6 · 36개 0.3
        }
        public static float SfxVol = 1f;
        public static float QuietUntil = -1;                               // 🎬 G 블랙홀 터지기 직전 고요 — 이때까지 효과음을 작게
        static float Quiet(float now) => now < QuietUntil ? 0.3f : 1f;
        const float SfxBase = 0.6f;                                       // 🎚 효과음 전체 — 출동 중 겹치면 찢어지지 않는 크기 · ⚙ 설정 — 효과음 크기

        /// <summary>가장 먼저 끝나는 음성을 고른다 — 차례로 돌려 쓰면 pitch 가 재생 중인 소리까지 바꾼다</summary>
        AudioSource Voice(AudioClip clip, float pitch, float now)
        {
            int b = 0; for (int i = 1; i < voices.Count; i++) if (voiceEnd[i] < voiceEnd[b]) b = i;
            if (voiceEnd[b] > now) voices[b].Stop();   // 12개가 다 차면 곧 끝날 소리를 끊는다 — 그냥 두면 음높이가 바뀐다
            voiceEnd[b] = now + clip.length / Mathf.Max(0.1f, pitch); return voices[b];
        }
        /// <summary>연쇄 고비 소리 — 겹침 줄임에 묻히지 않게 하한 0.7</summary>
        public static void PlayAccent(string name, float volume, float pitch = 1f)
        {
            if (I == null || I.Muted || !I.clips.TryGetValue(name, out var clip)) return;
            float now = Time.unscaledTime; var v = I.Voice(clip, pitch, now);
            v.pitch = pitch;
            v.PlayOneShot(clip, volume * 0.8f * SfxVol * SfxBase * Mathf.Max(0.7f, Busy(now)));
        }
        /// <summary>음높이를 정해서 (경매 띡띡 — 오를수록 높게)</summary>
        public static void PlayPitch(string name, float volume, float pitch)
        {
            if (I == null || I.Muted || !I.clips.TryGetValue(name, out var clip)) return;
            var v = I.Voice(clip, pitch, Time.unscaledTime);
            v.pitch = pitch;
            v.PlayOneShot(clip, volume * 0.8f * SfxVol * SfxBase * Busy(Time.unscaledTime));
        }

        /// <summary>연쇄 음높이 — 정한 음높이에 간격 제한까지 (초당 수백 개 부서질 때 소음이 안 되게)</summary>
        public static void PlayAt(string name, float volume, float pitch, float minGap)
        {
            if (I == null || I.Muted || !I.clips.TryGetValue(name, out var clip)) return;
            float now = Time.unscaledTime;
            if (I.lastAt.TryGetValue(name, out var last) && now - last < minGap) return;
            I.lastAt[name] = now;
            var v = I.Voice(clip, pitch, now);
            v.pitch = pitch;
            v.PlayOneShot(clip, volume * 0.8f * SfxVol * SfxBase * Busy(now) * Quiet(now));
        }

        public void ToggleMute()
        {
            Muted = !Muted;
            PlayerPrefs.SetInt(MuteKey, Muted ? 1 : 0);
            PlayerPrefs.Save();
            if (Muted) foreach (var v in voices) v.Stop();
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

        static float Env(float t, float attack, float decay) => t < attack ? t / attack : Mathf.Exp(-(t - attack) / decay);
        static float Sweep(float t, float f0, float f1, float len)
        {
            float k = (f1 - f0) / len;
            return Mathf.Sin(6.2832f * (f0 * t + 0.5f * k * t * t));
        }
        static float Square(float t, float f) => Mathf.Sin(6.2832f * f * t) >= 0 ? 1f : -1f;
        // 화음 음계 — 람다 안에서 new[] 하면 샘플마다(초당 44100번) 배열이 생긴다
        static readonly float[] ArpUnit = { 523f, 659f, 784f, 1047f };
        static readonly float[] ArpRare = { 988f, 1319f };
        static readonly float[] ArpHero = { 659f, 784f, 988f, 1319f, 1568f };
        static readonly float[] ArpJackpot = { 1047f, 1319f, 1568f, 2093f, 2637f };
        static readonly float[] ArpWinmid = { 784f, 988f, 1175f, 1568f, 1976f };
        static readonly float[] ArpFanfare = { 523f, 659f, 784f, 1047f, 1319f, 1568f, 2093f };
        static readonly float[] ArpWin = { 784f, 988f, 1175f };
        static readonly float[] ArpLose = { 523f, 440f, 349f };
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
