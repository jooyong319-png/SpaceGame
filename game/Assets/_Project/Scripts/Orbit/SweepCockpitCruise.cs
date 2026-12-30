using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // A visual clock for the bridge. It never advances the flight or consumes gameplay RNG.
    internal sealed class CockpitCruise
    {
        internal float Seconds { get; private set; }
        internal float Motion { get; private set; }
        internal float Roll { get; private set; }
        internal Vector2 Offset { get; private set; }
        internal float Jet { get; private set; }
        internal float Direction { get; private set; } = 1;
        internal float Passage { get; private set; }
        float correction = 5.1f, trimAge=10, valve=2.65f;
        int cycle;
        internal bool FireJet { get; private set; }
        internal bool Click { get; private set; }

        internal void Step(float dt, bool bridge, bool running, float strength)
        {
            FireJet = Click = false;
            if (!bridge)
            {
                Motion = Roll = Jet = 0;
                Offset = Vector2.zero;
                trimAge = 10;
                correction = Mathf.Max(correction,4.6f);
                valve = Mathf.Max(valve,1.4f);
                return;
            }
            float step = running ? Mathf.Clamp(dt,0,.1f) : 0;
            Seconds += step;
            trimAge += step;
            valve -= step;
            correction -= step;
            if (valve <= 0)
            {
                Click = true;
                valve = 6.2f + 2.1f*Mathf.Sin(Seconds*.47f);
            }
            if (correction <= 0)
            {
                Direction = (cycle++ & 1)==0 ? 1 : -1;
                correction = 16.2f+3.1f*Mathf.Sin(cycle*2.38f);
                trimAge = 0;
                FireJet = true;
                valve = Mathf.Max(valve,3.6f);
            }

            Motion = strength <= 0 ? 0 : Mathf.MoveTowards(Motion,strength,step*1.4f);
            float t = Seconds, a = trimAge;
            // Accelerate for a short pulse. The opposite nozzle arrests the roll;
            // a much smaller overshoot settles back into the normal attitude.
            Jet = Mathf.SmoothStep(0,1,a/.085f)*Mathf.Exp(-a*3.6f);
            float thrust = Direction*(Mathf.SmoothStep(0,1,a/.52f)-Mathf.SmoothStep(0,1,(a-.52f)/1.12f));
            float rebound = Direction * Mathf.Sin(Mathf.Max(0,a-1.2f)*4.7f)*Mathf.Exp(-Mathf.Max(0,a-1.2f)*2.4f);
            float roll = 1.56f*thrust-.52f*rebound;
            Roll = Motion*(roll+.28f*Mathf.Sin(t*.56f)+.11f*Mathf.Sin(t*1.28f));
            Offset = Motion * new Vector2(11*Mathf.Sin(t*.29f)+3.2f*Mathf.Sin(t*.78f)+7.2f*thrust,
                3.5f*Mathf.Sin(1.04f*t)+1.35f*Mathf.Sin(.45f*t)+2.1f*thrust);
            // The tiny foreground flecks keep their distance from the ship after a correction.
            Passage += step*(1 + Jet*2.6f);
        }

        internal float Pendulum(int id)
        {
            float delay = .09f+.018f*(id%5);
            float u = Mathf.Max(0,trimAge-delay);
            float inertia = Direction*Mathf.Sin(u*(5.7f+.17f*(id%4)))*Mathf.Exp(-1.16f*u);
            return Motion*(6.6f*inertia - 1.25f*Mathf.Sin(Seconds*1.04f-delay*2) - .55f*Mathf.Sin(Seconds*.56f));
        }
    }

    public partial class SweepHud
    {
        internal readonly CockpitCruise Cruise = new CockpitCruise();
        internal void StepBridge(float dt)
        {
            bool bridge = CockpitView && !lobby && !CastOn && !OpeningOn && !sim.S.dead && !sim.M.cleanReady;
            bool running = bridge && flow == 2 && !ModalUp && !CockpitBooting && zoomOutT<=0;
            float weight = reduceMotion ? 0 : SweepGame.ShakeMul;
            Cruise.Step(dt,bridge,running,weight);
            if (OrbitSfx.I)
            {
                float volume = !bridge ? 0 : !running ? .28f : Talking ? .45f : 1;
                OrbitSfx.I.BridgeAudio(dt, Cruise,volume);
            }
        }
    }

    public partial class SweepGame
    {
        readonly SpriteRenderer[] flotsam = new SpriteRenderer[3];
        bool cruiseCamera;

        // The offset is in virtual screen pixels, so wider flight orbits don't magnify it.
        void BridgeCamera(float dt)
        {
            hud?.StepBridge(dt);
            var c = hud?.Cruise;
            if (c == null || c.Motion <= 0)
            {
                if (!cruiseCamera) return;
                cruiseCamera=false;
                cam.transform.rotation = Quaternion.identity;
                foreach (var sr in flotsam) if (sr && sr.enabled) sr.enabled=false;
                return;
            }
            cruiseCamera=true;
            float unit=cam.orthographicSize/300f;
            cam.transform.rotation=Quaternion.Euler(0,0,c.Roll);
            cam.transform.position+=(Vector3)c.Offset*unit;
            if (!PerspectiveOn)
            {
                foreach (var sr in flotsam) if (sr && sr.enabled) sr.enabled=false;
                return;
            }

            // Pass in front of the orbital band and behind the dashboard. A slight
            // perspective scale change makes a fragment approach, then recede.
            for (int i=0;i<flotsam.Length;i++)
            {
                bool rings=sim.DisplayOrbit==4;
                bool distant=sim.DisplayOrbit==SweepSim.OrbitOrder[SweepSim.OrbitOrder.Length-1];
                float elapsed=c.Passage + (i==0 ? .08f : i==1 ? -4.9f : -1.95f);
                float period=i==0 ? 14.8f : i==1 ? 16.3f : 10.4f;
                float duration=i==0 ? 3.8f : i==1 ? 2.64f : 5.25f;
                if (rings) duration*=1.24f;
                if (distant) { period*=1.42f; duration*=1.48f; }
                float u=Mathf.Repeat(elapsed,period)/duration;
                var sr=flotsam[i];
                if (u>=1)
                {
                    if (sr) sr.enabled=false;
                    continue;
                }
                int lap=Mathf.FloorToInt(elapsed/period);
                Sprite chip=JunkPx(SweepSim.Chip,(i+lap)%3);
                if (!chip) chip=junkArt[i%junkArt.Length];
                if (!sr) flotsam[i]=sr=Make(chip,Vector3.zero,1,Color.white,42);
                sr.enabled=true;
                sr.sprite=chip;
                float approach=Mathf.Sin(Mathf.PI*u);
                float x=405-810*u;
                float y=i==0 ? 181-63*u : i==1 ? 38+66*u : 194+24*u;
                if (rings && i==0) y=124-.105f*x;
                y+=21*Mathf.Sin(i*4.7f+lap*2.6f)+11*approach;
                float size=(i==0?30:i==1?43:13)*(.72f+.33f*approach);
                sr.transform.position=new Vector3((x-c.Offset.x*.65f)*unit,camBase+y*unit,0);
                sr.transform.rotation=Quaternion.Euler(0,0,30*i+u*(i==1?-216:155));
                sr.transform.localScale=Vector3.one*(unit*size/chip.bounds.size.x);
                float opacity=Mathf.SmoothStep(0,1,(381-Mathf.Abs(x))/66)*c.Motion;
                sr.color=new Color(.78f,.91f,1,(i==2?.62f:1)*opacity);
            }
        }
    }
}
