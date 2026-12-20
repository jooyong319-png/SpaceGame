using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        enum Accent { Tether, Cut, Fence, Rebound, Separation, Aftershock, Storm }
        struct AccentCue
        {
            public Accent kind;
            public Vector3 from, to;
            public double start;
            public float duration, scale;
        }

        // Coordinates and times come from the shot. Never consume sim RNG or track a new target here.
        readonly List<AccentCue> accents = new List<AccentCue>(24);
        SweepRun accentOwner;
        const int MaxCues = 24, MaxPieces = 175;
        int piecesLeft;
        float accentPx;

        void BindAccents(SweepRun run)
        {
            if (accentOwner == run) return;
            accents.Clear();
            accentOwner = run;
        }

        void CueAwakening(SwEvent e, Vector3 at)
        {
            if (sim.R == null) return;
            Accent type;
            float duration;
            Vector3 to = at;
            switch (e.kind)
            {
                case SwEv.Awake when e.k == SweepSim.HarpoonShip:
                    type = Accent.Tether;
                    duration = .36f;
                    if (!TipOf(turFire, out to, out _)) to = PxToWorld(sim.ShipX, sim.ShipY);
                    break;
                case SwEv.Rail when e.k == 2:
                    type = Accent.Rebound;
                    duration = .32f;
                    to = PxToWorld(e.x2,e.y2);
                    break;
                case SwEv.Laser when e.k == 2 || e.k == 3:
                    type = Accent.Cut;
                    duration = .23f;
                    to = PxToWorld(e.x2,e.y2);
                    break;
                case SwEv.Laser when e.k == 16:
                    type = Accent.Fence;
                    duration = (float)SweepSim.MineFenceSeconds;
                    to = PxToWorld(e.x2,e.y2);
                    break;
                case SwEv.Blast when e.clusterAwake && e.cluster == ClusterPart.Shell:
                    type = Accent.Separation;
                    duration = .36f;
                    break;
                case SwEv.OrbAfter:
                    type = Accent.Aftershock;
                    duration = .39f;
                    break;
                case SwEv.Bolt when e.zapEmitter?.tesla == TeslaCast.Awakened:
                    type = Accent.Storm;
                    duration = .21f;
                    to = PxToWorld(e.x2,e.y2);
                    break;
                default: return;
            }
            BindAccents(sim.R);
            if (accents.Count == MaxCues) accents.RemoveAt(0);
            accents.Add(new AccentCue { kind=type, from=at, to=to, start=sim.R.t,
                duration=duration, scale=(float)e.v });
        }

        // The same pool as the turret and ice lances. Each stroke is measured in scene pixels.
        void AwakePiece(Sprite sprite, Vector3 pos, float width, float length, float angle, Color color, int order)
        {
            if (width<=0 || length<=0 || color.a<=0) return;
            var part = TPiece(sprite,color,order);
            part.transform.SetPositionAndRotation(EffectSnap(pos),Quaternion.Euler(0,0,angle));
            float px = EffectPixel;
            part.transform.localScale = new Vector3(width*px/sprite.bounds.size.x,length*px/sprite.bounds.size.y,1);
        }

        static Vector3 RayAt(float rad) => new Vector3(Mathf.Cos(rad), Mathf.Sin(rad));
        static Vector3 NormalTo(Vector3 axis) => new Vector3(-axis.y,axis.x);

        void Streak(Vector3 a, Vector3 b, Color ink, float width = 1)
        {
            var d = b-a;
            if (piecesLeft--<=0 || d.sqrMagnitude<accentPx*accentPx) return;
            AwakePiece(square,(a+b)*.5f,d.magnitude/accentPx,width,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,ink,-21);
        }

        void Halo(Vector3 p, Color c, float size)
        {
            if (GentleHazards || piecesLeft--<=0) return;
            c.a *= Mathf.Clamp01(FlashMul);
            AwakePiece(glow,p,size,size,0,c,-23);
        }

        void DrawAwakeningAccents()
        {
            var run = sim.R;
            BindAccents(run);
            if (run == null || run.over) return;
            accentPx = EffectPixel;
            piecesLeft = MaxPieces;
            // Moving parts come first. Under a full volley shed lingering glints before trails.
            foreach (var missile in run.missiles)
                if (missile.awakened && piecesLeft>0) DrawRocketPlume(missile);
            foreach (var blast in run.pend)
                if (blast.awake && blast.cluster == ClusterPart.Shell && piecesLeft>0)
                    DrawFissionCore(blast);
            for (int i=accents.Count-1; i>=0; i--)
            {
                var cue = accents[i];
                float u = (float)(run.t-cue.start)/cue.duration;
                if (u>=1 || u<0) { accents.RemoveAt(i); continue; }
                if (piecesLeft<=0) continue;
                DrawAccent(cue,u);
            }
        }

        void DrawRocketPlume(Sim.Missile missile)
        {
            var at = PxToWorld(missile.x,missile.y);
            var axis = new Vector3((float)-missile.vx,(float)missile.vy).normalized*accentPx;
            var side = NormalTo(axis);
            var tail = at+axis*8;
            float length = GentleHazards?10:22+Mathf.Sin((float)missile.life*48)*4;
            Halo(tail,new Color(1,.35f,.02f,.64f),36);
            Streak(tail,tail+axis*length,new Color(1,.29f,.05f,.87f),4);
            Streak(tail,tail+axis*(length*.72f),new Color(1,.94f,.58f),2);
            if (!GentleHazards)
                for (int i=-1; i<=1; i+=2)
                    Streak(tail+side*3*i+axis*12,tail+side*5*i+axis*(length+10),new Color(1,.64f,.15f,.79f));
        }

        void DrawFissionCore(Blast shell)
        {
            var p = PxToWorld(shell.x,shell.y);
            float charge = 1-Mathf.Clamp01((float)(shell.t/SweepSim.ClusterFlightTime));
            float reach = GentleHazards ? 15 : 34-29*charge;
            Halo(p,new Color(1,.09f,.36f,charge*.57f),58);
            for (int i=0; i<3; i++)
            {
                Vector3 axis = RayAt(i*Mathf.PI*2/3+(GentleHazards?0:charge*1.47f))*accentPx;
                Vector3 side = NormalTo(axis);
                Vector3 tip = p+axis*reach;
                var c = new Color(1,.34f,.62f,.3f+.67f*charge);
                Streak(tip,tip+axis*9+side*5,c,2);
                Streak(tip,tip+axis*9-side*5,c,2);
            }
        }

        void DrawAccent(AccentCue cue,float u)
        {
            float fade = 1-u*u;
            var a = cue.from;
            var b = cue.to;
            var axis = (b-a).normalized*accentPx;
            var side = NormalTo(axis);
            var white = new Color(1,.98f,.8f,fade);
            switch (cue.kind)
            {
                case Accent.Tether:
                {
                    float q = Mathf.InverseLerp(.08f,1,u);
                    var p = Vector3.Lerp(a,b,q*q);
                    var cyan = new Color(.23f,1,.91f,fade);
                    Halo(a,cyan,40*fade);
                    for(int s=-1;s<=1;s+=2)
                    {
                        var hook = a+side*s*(7+u*9);
                        Streak(hook+axis*6,hook-axis*9,cyan,2);
                        Streak(hook-axis*9,hook-axis*3-side*s*5,white,2);
                        if(!GentleHazards)Streak(p+axis*9,p-axis*7+side*s*7,cyan,2);
                    }
                    break;
                }
                case Accent.Cut:
                {
                    var hot = new Color(1,.28f,.10f,fade);
                    var p = Vector3.Lerp(a,b,Mathf.Min(1,u*3));
                    Halo(b,hot,80*fade);
                    if(!GentleHazards)
                    {
                        // A pair of hot rails folds back into the cutting line.
                        float width = Mathf.Min(9,cue.scale/PxPerUnit/accentPx*.55f)*fade;
                        var core = new Color(1,.89f,.46f,fade);
                        var lead = Vector3.Lerp(a,b,Mathf.Min(1,u*5));
                        Streak(Vector3.Lerp(a,lead,u*u),lead,core,2);
                        for(int i=0;i<2;i++)
                        {
                            var flank = side*width*(i==0?1:-1);
                            var waist = (a+lead)*.5f+flank;
                            Streak(a,waist,hot);
                            Streak(waist,lead,hot);
                        }
                    }
                    for(int s=-1;s<=1;s+=2)
                    {
                        if(!GentleHazards)Streak(p,p-axis*40+side*s*5,hot,2);
                        var ray = side*s+axis*.34f*s;
                        Streak(b+ray*u*31,b+ray*(22+u*26),white,2);
                        Streak(b+ray*u*18+axis*3,b+ray*(12+u*10)+axis*3,hot);
                    }
                    break;
                }
                case Accent.Fence:
                {
                    float q = GentleHazards?.5f:u;
                    var p = Vector3.Lerp(a,b,q);
                    var amber = new Color(1,.53f,.05f,.87f);
                    Halo(p,amber,38);
                    // The two live terminals are visible even against a bright planet.
                    for(int i=0;i<2;i++)
                    {
                        var node = i==0?a:b;
                        var inward = i==0?axis:-axis;
                        var edge = node+inward*10;
                        Halo(node,new Color(1,.18f,.03f,.67f),34);
                        Streak(edge-side*6,edge+side*6,amber,2);
                        Streak(edge-side*5,edge-side*8+inward*5,white,2);
                        Streak(edge+side*5,edge+side*8+inward*5,white,2);
                    }
                    Streak(p-axis*7,p+axis*7,white,3);
                    for (int s=-1;s<=1;s+=2)
                        Streak(p-side*s*6-axis*3,p+axis*4,amber,2);
                    break;
                }
                case Accent.Rebound:
                {
                    float q = GentleHazards?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.14f,.93f,u));
                    var p = Vector3.Lerp(a,b,q);
                    var blue = new Color(.16f,.87f,1,fade);
                    Halo(p,blue,60);
                    Streak(p,p-axis*42,blue,4);
                    Streak(p,p-axis*24,white,2);
                    for(int s=-1;s<=1;s+=2)
                    {
                        Streak(p,p-axis*10+side*s*10,white,2);
                        Streak(a+side*7*s,p+side*7*s,blue);
                    }
                    break;
                }
                case Accent.Separation:
                {
                    var pink = new Color(1,.19f,.49f,fade);
                    Halo(a,pink,65*fade);
                    if (GentleHazards) break;
                    for (int i=0;i<6;i++)
                    {
                        var ray = RayAt(i*Mathf.PI/3+1.47f)*accentPx;
                        var p = a+ray*(7+u*47);
                        var tip = p+ray*(16*fade);
                        Streak(p,tip,pink,3);
                        Streak(p,p+ray*6,white);
                        Streak(p+NormalTo(ray)*5,tip,pink);
                    }
                    break;
                }
                case Accent.Aftershock:
                {
                    // Debris jets rise out of each concentric post-impact pulse.
                    var gold = new Color(1,.58f,.08f,fade);
                    float size = Mathf.Clamp(cue.scale/PxPerUnit/accentPx,16,95);
                    Halo(a,gold,1.5f*size*fade);
                    for (int s=-1;s<=1;s+=2)
                    {
                        var p = a+Vector3.right*(size*accentPx*s*(GentleHazards?.38f:u));
                        Streak(p,p-Vector3.right*(s*size*.55f*accentPx),white,2);
                    }
                    if (GentleHazards) break;
                    for (int i=-3;i<=3;i++)
                    {
                        var ray = new Vector3(i*.37f,.96f-Mathf.Abs(i)*.22f)*accentPx;
                        var p = a+ray*(Mathf.Sqrt(u)*size)-Vector3.up*(u*u*size*.45f*accentPx);
                        Streak(p,p+ray*(24*fade),gold,3);
                        Streak(p,p+ray*(12*fade),white);
                    }
                    break;
                }
                case Accent.Storm:
                {
                    var violet = new Color(.67f,.34f,1,fade);
                    Halo(b,violet,65*fade);
                    if (GentleHazards) break;
                    var joint = Vector3.Lerp(a,b,.53f)+side*8;
                    var fork = Vector3.Lerp(a,b,.68f)-side*4;
                    Streak(joint,fork,violet,2);
                    Streak(fork,fork+axis*7-side*16,white);
                    Streak(fork,fork+axis*12+side*8,violet,2);
                    for(int s=-1;s<=1;s+=2)
                    {
                        var p = b+side*s*(9+u*7)-axis*4;
                        var q = p+side*s*5+axis*9;
                        Streak(b,p,white,2);
                        Streak(p,q,violet,2);
                        Streak(q,b+side*s*(25+u*13)+axis*2,white);
                    }
                    break;
                }
            }
        }
    }
}
