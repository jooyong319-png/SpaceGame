using UnityEngine;

namespace SalvageRun.Orbit
{
    public partial class OrbitSfx
    {
        AudioSource propulsion, valves;
        float engineLevel;

        void PrepareBridgeAudio()
        {
            propulsion=gameObject.AddComponent<AudioSource>();
            valves=gameObject.AddComponent<AudioSource>();
            propulsion.playOnAwake=valves.playOnAwake=false;
            propulsion.priority=valves.priority=180;
            propulsion.loop=true;
            propulsion.volume=0;

            // Integer cycles over four seconds and a slow beat between close
            // frequencies keep the join inaudible. Low bandwidth is sufficient here.
            const int rate=12000;
            float[] loop=new float[rate*4];
            for(int i=0;i<loop.Length;i++)
            {
                float p=2*Mathf.PI*i/rate;
                float air=.21f*Mathf.Sin(p*.5f)+.08f*Mathf.Sin(p*1.25f);
                loop[i]=.32f*Mathf.Sin(p*49)+.23f*Mathf.Sin(p*73.5f+air)+.09f*Mathf.Sin(p*98.25f)
                    +.11f*Mathf.Sin(p*147+air*2)+.047f*Mathf.Sin(p*293.75f+air*3);
            }
            var hum=AudioClip.Create("Cabin engine",loop.Length,1,rate,false);
            hum.SetData(loop,0);
            propulsion.clip=hum;

            // Bypass the pitched combat pool so a different weapon can't bend the exhaust note.
            var random=new System.Random(92);
            float low=0,high=0;
            Make("bridge_nozzle",1.22f,t=>{
                float n=(float)random.NextDouble()*2-1;
                low+=(n-low)*.046f;
                high+=(n-high)*(.39f-.17f*t);
                float exhaust=(high-low)*1.62f*Env(t,.05f,.22f);
                float kick=Mathf.Sin(6.283185f*(58*t+3.4f*(1-Mathf.Exp(-29*t))))*Env(t,.02f,.13f);
                float close=t-.53f;
                return .49f*kick+exhaust+(close<0?0:.38f*(low+Mathf.Sin(6.283185f*155*close))*Env(close,.003f,.034f));
            });
            Make("bridge_relay",.38f,t=>{
                float x=t<.13f?t:t-.13f;
                float n=(float)random.NextDouble()*2-1;
                float level=t<.13f?.51f:.31f;
                return level*(.46f*n+.39f*Mathf.Sin(6.2832f*812*x))*Env(x,.001f,.014f)
                    +.2f*Mathf.Sin(6.2832f*197*x)*Env(x,.002f,.031f);
            });
        }

        internal void BridgeAudio(float dt, CockpitCruise cruise,float level)
        {
            if (!propulsion && (level<=0 || Muted || SfxVol<=0)) return;
            if (!propulsion) PrepareBridgeAudio();
            if (Muted || SfxVol<=0 || AudioListener.pause) { StopBridgeAudio(); return; }
            engineLevel=Mathf.MoveTowards(engineLevel,level,dt*(level>engineLevel ? 1.3f : 4));
            if (engineLevel<=0) { StopBridgeAudio(); return; }
            propulsion.volume=SfxVol*engineLevel*(.084f+.036f*cruise.Jet);
            propulsion.pitch=1+.007f*Mathf.Sin(cruise.Seconds*.8f)+.065f*cruise.Jet;
            if(!propulsion.isPlaying) propulsion.Play();
            valves.volume=SfxVol*engineLevel;
            if(level>0 && (cruise.FireJet || cruise.Click))
            {
                valves.panStereo=cruise.Direction*(cruise.FireJet?.32f:-.24f);
                valves.PlayOneShot(clips[cruise.FireJet?"bridge_nozzle":"bridge_relay"],cruise.FireJet?.265f:.17f);
            }
        }

        void StopBridgeAudio()
        {
            engineLevel=0;
            if (propulsion && propulsion.isPlaying) propulsion.Stop();
            if (valves && valves.isPlaying) valves.Stop();
        }
    }
}
