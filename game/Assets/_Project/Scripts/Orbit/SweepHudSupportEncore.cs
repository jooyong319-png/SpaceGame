using UnityEngine;

namespace SalvageRun.Orbit
{
    // The synth and camera read the same score, including the rests before the big hits.
    internal sealed class ChainFanfare
    {
        internal readonly struct Note
        {
            internal readonly float time, hz;
            internal readonly Vector2 recoil;
            internal Note(float time, float hz, float x, float y)
            {
                this.time = time;
                this.hz = hz;
                recoil = new Vector2(x, y);
            }
        }

        internal readonly string id;
        internal readonly float length;
        internal readonly Note[] notes;

        ChainFanfare(string id, float length, params Note[] notes)
        {
            this.id = id;
            this.length = length;
            this.notes = notes;
        }

        internal static readonly ChainFanfare Rush = new ChainFanfare("chain_rush", .93f,
            new Note(0, 392, -4, 1), new Note(.145f, 523, 4, 1), new Note(.31f, 784, -6, 2));
        internal static readonly ChainFanfare Spectrum = new ChainFanfare("chain_spectrum", 1.12f,
            new Note(0, 523, -3, 1), new Note(.105f, 659, -2, 3), new Note(.21f, 784, 1, 3),
            new Note(.31f, 988, 3, 2), new Note(.45f, 1175, 4, -1), new Note(.68f, 1568, 0, 5));
        internal static readonly ChainFanfare Platinum = new ChainFanfare("chain_platinum", 1.57f,
            new Note(0, 1047, 0, 4), new Note(.31f, 1319, 0, -4), new Note(.68f, 1568, 0, 6.5f));
        internal static readonly ChainFanfare Legend = new ChainFanfare("chain_legend", 1.96f,
            new Note(0, 392, -3, 2), new Note(.155f, 523, 3, 2), new Note(.31f, 659, -4, 3),
            new Note(.50f, 784, 4, 3), new Note(.68f, 1047, 0, 5), new Note(1.08f, 1568, 0, 7.5f));

        internal static ChainFanfare For(int tier) => tier switch
        {
            5 => Rush, 6 => Spectrum, 7 => Platinum, 8 => Legend, _ => null
        };

        internal int Beat(float age)
        {
            int i = notes.Length - 1;
            while (i > 0 && age < notes[i].time) i--;
            return i;
        }
    }

    public partial class SweepHud
    {
        float EncoreTitleDuration => chainCueTier == 8 ? 2.95f : 2.25f;

        // A short dark backing keeps the lettering legible through dust and late-game barrages.
        void DrawEncoreTitle()
        {
            if (!cBigEncore || cBigT <= 0 || Event.current.type != EventType.Repaint) return;
            var saved = GUI.color;
            float alpha = Mathf.Clamp01(cBigT*2.5f);
            float x = Mathf.Round(vw/2), y = FlightCalloutY+4;
            int old = pop.fontSize;
            pop.fontSize = cBigSize;
            reliefMeasure.text = cBigTxt;
            float half = Mathf.Ceil(pop.CalcSize(reliefMeasure).x/2)+7;
            pop.fontSize = old;
            float travel = reduceMotion ? 0 : 22 * (1-Mathf.SmoothStep(0,1,ChainAge/.27f));
            var ink = cBigC;
            ink.a = alpha;
            var shade = new Color(.02f,.02f,.08f,alpha*.66f);
            CastBox(new Rect(x-half,y-23,half*2,48),shade);
            for (int side=-1; side<=1; side+=2)
            {
                for (int j=0; j<6; j++)
                {
                    shade.a = alpha*.66f*(6-j)/7;
                    CastBox(new Rect(x+side*(half+4*j+2)-2,y-23+j*2,4,48-j*4),shade);
                }
                float wing = x+side*(half+12+travel);
                for (int j=-3; j<=3; j++)
                    CastBox(new Rect(wing-Mathf.Abs(j)*side*3-3,y+j*3,6,3),ink);
                CastBox(new Rect(wing+(side<0?-23:5),y,18,2),ink);
            }
            GUI.color = new Color(1,1,1,alpha);
            ReliefText(cBigTxt,x,y,cBigSize,Color.Lerp(cBigC,Color.white,.73f),cBigC,
                new Color(.07f,.02f,.12f),0);
            GUI.color = saved;
        }

        static string EncoreName(int tier) => tier switch
        {
            5 => UiText("후원 대폭주", "TIP SURGE"),
            6 => UiText("방송 과열", "ON FIRE"),
            7 => UiText("백금 연쇄", "PLATINUM"),
            _ => UiText("전설의 연쇄", "LEGEND")
        };
    }
}
