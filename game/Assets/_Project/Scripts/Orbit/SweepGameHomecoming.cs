using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        SpriteRenderer[] slipstream;
        SpriteRenderer dawn, sunbeam, sweepLeft, sweepRight;
        int homeCue = -1;
        Texture2D Horizon;

        void PrepareHomeSky()
        {
            if (slipstream != null) return;
            Horizon = Resources.Load<Texture2D>("cast/home_horizon");
            var panorama = Sprite.Create(Horizon, new Rect(0,0,Horizon.width,Horizon.height),
                new Vector2(.5f,.5f), PxPerUnit, 0, SpriteMeshType.FullRect);
            dawn = Make(panorama, Vector3.zero, 1, Color.clear, 4);
            sunbeam = Make(glow, Vector3.zero, 1, Color.clear, 6);
            sweepLeft = Make(glow, Vector3.zero, 1, Color.clear, 8);
            sweepRight = Make(glow, Vector3.zero, 1, Color.clear, 8);
            slipstream = new SpriteRenderer[166];
            for (int i = 0; i < slipstream.Length; i++)
                slipstream[i] = Make(square, Vector3.zero, 1, Color.clear, 2);
        }

        void ExitHomeSky()
        {
            if (homeCue < 0) return;
            homeCue = -1;
            foreach (var line in slipstream) line.enabled = false;
            dawn.enabled = sunbeam.enabled = sweepLeft.enabled = sweepRight.enabled = false;
            earth.enabled = atmo.enabled = atmoDash.enabled = band.enabled = bandGlow.enabled = true;
            foreach (var tr in tracks) tr.enabled = true;
            foreach (var dot in trackDots) dot.enabled = true;
        }

        void FlyBy(int pi)
        {
            PrepareHomeSky();
            int rank = sim.HomeRank;
            float seconds = (float)sim.R.t;
            bool calm = hud != null && hud.reduceMotion;
            float leg = (float)SweepSim.HomeLeg;
            float phase = Mathf.Repeat(seconds,leg) / leg;
            float blend = Mathf.SmoothStep(0,1,(seconds-(float)SweepSim.EarthArrival+1.2f)/3.4f);
            float step = cam.orthographicSize / 270f;
            var centre = cam.transform.position;
            centre.z = 0;
            Vector3 Point(float x,float y) => centre + new Vector3((x-480)*step,(270-y)*step,0);
            void Size(SpriteRenderer image, float width, float height)
            {
                var size = image.sprite.bounds.size;
                image.transform.localScale = new Vector3(step*width/size.x,step*height/size.y,1);
            }

            sun.enabled = sunCore.enabled = moon.enabled = band.enabled = bandGlow.enabled = false;
            foreach (var tr in tracks) tr.enabled = false;
            foreach (var dot in trackDots) dot.enabled = false;
            earth.enabled = atmo.enabled = atmoDash.enabled = rank > 0;
            int cue = rank > 0 ? SweepSim.OrbitOrder.Length-1-rank : seconds < SweepSim.SweepAt ? 11 : seconds < SweepSim.ClearAt ? 12 : 13;
            if (cue != homeCue)
            {
                homeCue = cue;
                if (cue>0) OrbitSfx.Play(cue==13 ? "air_clear" : cue==12 ? "air_sweep" : cue==11 ? "air_arrival" : "air_pass",
                    cue>=11 ? .88f : .52f,.1f,.035f);
            }
            if (rank > 0)
            {
                float side = rank%2==0 ? 1 : -1;
                float reach = calm ? 334 : 173 + 231*phase + 343*Mathf.Pow(phase,8);
                float y = 153 + (rank%3)*20 + (calm ? 0 : 62*phase*phase);
                var pos = Point(480+side*reach,y);
                float diameter = (pi==3 || pi==4 ? 1.18f : 1) *
                    (calm ? 175 : 110 + 239*phase + 82*phase*phase);
                earth.transform.position = atmo.transform.position = atmoDash.transform.position = pos;
                ringF.transform.position = ringB.transform.position = pos;
                Size(earth,diameter,diameter);
                Size(atmo,diameter*1.53f,diameter*1.53f);
                Size(atmoDash,diameter*1.53f,diameter*1.53f);
                if (pi==4) { Size(ringF,diameter*2,.60f*diameter); Size(ringB,diameter*2,.60f*diameter); }
                float fade = Mathf.SmoothStep(0,1,phase*6)*Mathf.SmoothStep(0,1,(1-phase)*8);
                earth.color = ringF.color = ringB.color = new Color(1,1,1,fade);
                var ac = atmo.color; ac.a *= fade; atmo.color = ac;
                ac.a *= .45f; atmoDash.color = ac;
            }

            dawn.enabled = sunbeam.enabled = blend > 0;
            float drift = calm ? 0 : (1-blend)*170 + 32*Mathf.Clamp01((32-seconds)/10);
            dawn.transform.position = Point(480,270+Mathf.Round(drift));
            Size(dawn,960,540);
            dawn.color = new Color(1,1,1,blend);
            sunbeam.transform.position = Point(636,267+drift);
            Size(sunbeam,420,34);
            sunbeam.color = new Color(1,.72f,.38f,.46f*blend);

            for (int i=0; i<slipstream.Length; ++i)
            {
                var ray = slipstream[i];
                ray.enabled = !calm && blend < 1;
                if (!ray.enabled) continue;
                float a = i*2.399963f;
                float u = Mathf.Repeat(i*.618034f+seconds*(.46f+.037f*(i%13)),1);
                float v = u*u;
                float x = Mathf.Cos(a)*666, y = Mathf.Sin(a)*390;
                ray.transform.position = Point(480+x*v,198+y*v);
                ray.transform.rotation = Quaternion.Euler(0,0,Mathf.Atan2(-y,x)*Mathf.Rad2Deg);
                Size(ray,1+v*(12+i%9*5),i%11==0?1.7f:1);
                var tint = i%7==0 ? new Color(1,.8f,.58f) : new Color(.47f,.8f,1);
                tint.a = (.16f+.055f*(i%9))*Mathf.Sin(u*Mathf.PI)*(1-blend);
                ray.color = tint;
            }
            float front = (float)sim.HomeFront;
            sweepLeft.enabled = sweepRight.enabled = front>0 && front<1;
            if (sweepLeft.enabled)
            {
                float dx = 500*(1-front);
                sweepLeft.transform.position = Point(480-dx,226);
                sweepRight.transform.position = Point(480+dx,226);
                Size(sweepLeft,100,500); Size(sweepRight,100,500);
                sweepLeft.color = sweepRight.color = new Color(.44f,1,1,.65f);
            }
        }
    }
}
