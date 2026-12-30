using SalvageRun.Orbit.Sim;
using UnityEngine;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        // One, two or three notes. The last of three lands on the first shell.
        internal const float ChainBeat = .155f;
        SweepRun chainCueRun;
        double chainCueAt;
        int chainCueTier;
        int chainEdgeTier;
        double edgeHeldAt;
        const float EdgeRelease = .55f;

        float ChainAge => chainCueRun == null || chainCueRun != sim.R || sim.R.over
            ? float.PositiveInfinity : (float)(sim.R.t - chainCueAt);
        float ChainDuration => chainCueTier >= 5 ? (float)FloodLength :
            chainCueTier == 4 ? 3.65f : chainCueTier == 3 ? 2.1f : 1.55f;
        internal bool EncoreActive => chainCueTier >= 5 && ChainAge < ChainDuration;

        internal void BeginChainCue(int tier)
        {
            var r = sim.R;
            if (tier < 2 || tier >= SweepSim.ChainMarks.Count || r.over || r.launchGate != null) return;
            // Black holes can start the count again while a larger celebration is playing.
            if (ChainAge < ChainDuration && tier <= chainCueTier) return;
            chainCueRun = r;
            chainCueTier = tier;
            chainCueAt = r.t;
            chainEdgeTier = tier;
            edgeHeldAt = r.t;
            if (tier >= 5)
            {
                game.kessText = null;
                Big(EncoreName(tier) + " ×" + SweepSim.ChainMarks[tier], EncoreTitleDuration,
                    tier == 8 ? 42 : 37, SupportInk(tier));
                cBigEncore = true;
                OrbitSfx.PlayPitch(ChainFanfare.For(tier).id, 1f, 1f);
            }
            else if (tier == 2) OrbitSfx.PlayPitch("stream_tip", .64f, .8f);
            else OrbitSfx.PlayPitch(tier == 3 ? "chain_pair" : "chain_trio", tier == 3 ? .79f : .94f, 1f);
        }

        float BeatAge(float age, out int beat)
        {
            var score = ChainFanfare.For(chainCueTier);
            if (score != null)
            {
                beat = score.Beat(age);
                return age - score.notes[beat].time;
            }
            beat = Mathf.Min(chainCueTier - 2, Mathf.FloorToInt(age / ChainBeat));
            return age - beat * ChainBeat;
        }

        // A short recoil on each note, measured on the same pixel grid at every zoom.
        internal Vector2 ChainKickPixels
        {
            get
            {
                float age = ChainAge;
                if (age < 0 || age >= ChainDuration || reduceMotion || Blocking) return Vector2.zero;
                float t = BeatAge(age, out int beat) / ChainBeat;
                if (t >= 1) return Vector2.zero;
                // Hold the crest for 25 ms, then spring back once before the next note.
                float q = Mathf.Clamp01((t - .16f) / .84f);
                float swing = (1 - q) * (1 - q) * Mathf.Cos(q * 7.2f);
                if (chainCueTier >= 5)
                    return ChainFanfare.For(chainCueTier).notes[beat].recoil * (swing * SweepGame.ShakeMul);
                float strength = (chainCueTier == 4 ? 5.6f : chainCueTier == 3 ? 3.6f : 2f)
                    * (beat == chainCueTier - 2 ? 1 : .72f);
                return new Vector2(beat == 1 ? -.55f : .55f, 1) * (swing * strength * SweepGame.ShakeMul);
            }
        }

        readonly Texture2D[] chainEdges = new Texture2D[SweepSim.ChainMarks.Count - 2];

        // Bake one small gradient per tier. Only the outer part of the glass is tinted.
        Texture2D ChainEdge(int tier)
        {
            int index = tier - 2;
            if (chainEdges[index]) return chainEdges[index];
            const int w = 240, h = 135;
            var tex = new Texture2D(w,h,TextureFormat.RGBA32,false) {
                name = "Chain edge " + tier, hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var rim = SupportInk(tier);
            var inner = tier switch {
                8 => new Color(.55f,.09f,1), 7 => new Color(.25f,.53f,1), 5 => new Color(1,.02f,.12f),
                4 => new Color(1,.29f,.055f), 3 => new Color(.36f,.12f,1), _ => new Color(.03f,.32f,1)
            };
            float width = tier >= 5 ? 34 : tier == 4 ? 28 : tier == 3 ? 23 : 18;
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = Mathf.Min(x,w-1-x) / width;
                float dy = Mathf.Min(y/.56f,(h-1-y)/.78f) / width;
                float u = Mathf.Max(0,1-dx), v = Mathf.Max(0,1-dy);
                float coverage = 1 - (1-u*u) * (1-v*v*(y < h/2 ? .7f : 1f));
                if (coverage <= 0) continue;
                Color c = Color.Lerp(inner,rim,coverage*coverage);
                if (tier == 6)
                    c = Color.HSVToRGB(Mathf.Repeat(.13f + Mathf.Atan2(y-h/2f,x-w/2f)/(2*Mathf.PI),1),.84f,1);
                if (tier == 8)
                    c = Color.Lerp(c,new Color(1,.60f,.05f),Mathf.Max(0,1-Mathf.Abs(coverage-.73f)*4));
                c.a = coverage * (.88f+.12f*Mathf.Max(u,v));
                pixels[y*w+x] = c;
            }
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            return chainEdges[index] = tex;
        }

        // The milestone is a one-shot. Keep a quieter rim on the glass while the
        // counter is live, even with chat off or while the last hits are in flight.
        float ChainEdgeOpacity()
        {
            float age = ChainAge;
            if (age < 0 || float.IsInfinity(age)) return 0;
            var r = sim.R;
            bool opening = age < ChainDuration;
            // A black hole can reset the counter mid-fanfare. Let the first
            // celebration finish, then follow the new tier without replaying it.
            if (r.tier >= 2 && (!opening || r.tier >= chainCueTier))
            {
                chainEdgeTier = r.tier;
                edgeHeldAt = r.t;
            }
            float release = (float)(r.t - edgeHeldAt) / EdgeRelease;
            if (!opening && release >= 1) return 0;
            bool calm = reduceMotion || flashLv != 0;
            float peak = chainEdgeTier >= 5 ? .94f : chainEdgeTier == 4 ? .80f : chainEdgeTier == 3 ? .68f : .56f;
            float sustain = calm ? .17f : .48f + .035f*Mathf.Sin(age*2.3f);
            float hold = sustain * Mathf.SmoothStep(1,0,release);
            if (!opening) return peak*hold;
            float t = BeatAge(age, out _) / ChainBeat;
            float pulse = calm ? 0 : Mathf.Pow(Mathf.Max(0,1-t),2);
            float attack = (calm ? .31f : .67f+.33f*pulse) * Mathf.SmoothStep(1,0,age/ChainDuration);
            return peak * Mathf.Max(attack,hold);
        }

        void DrawChainEdge()
        {
            if (Event.current.type != EventType.Repaint || Blocking || launchT > 0) return;
            float alpha = ChainEdgeOpacity();
            if (alpha <= 0) return;
            var saved = GUI.color;
            GUI.color = new Color(1,1,1,alpha);
            GUI.DrawTexture(new Rect(0,0,vw,RefH),ChainEdge(chainEdgeTier));
            GUI.color = saved;
        }
    }
}
