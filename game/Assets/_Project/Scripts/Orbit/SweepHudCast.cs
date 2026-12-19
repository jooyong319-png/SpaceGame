using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        static readonly Color CastGold = new Color(0.95f, 0.76f, 0.31f);
        static readonly Color[] CastBars = { new Color(.75f,.75f,.75f), new Color(.75f,.75f,0), new Color(0,.75f,.75f), new Color(0,.75f,0), new Color(.75f,0,.75f), new Color(.75f,0,0), new Color(0,0,.75f) };
        static readonly System.Collections.Generic.Dictionary<string, Texture2D> castArt = new System.Collections.Generic.Dictionary<string, Texture2D>();
        static Texture2D CastArt(string path) { if (!castArt.TryGetValue(path, out var t)) { t = Resources.Load<Texture2D>(path); if (t != null) t.filterMode = FilterMode.Point; castArt[path] = t; } return t; }
        void CastBox(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, white); GUI.color = Color.white; }
        void CastFill(Color c) { CastBox(new Rect(0, 0, vw, RefH), c); }

        static readonly Color AirDark = new Color(.012f,.021f,.038f);
        void FadeBroadcast(float alpha)
        {
            if (alpha > 0) CastFill(new Color(AirDark.r,AirDark.g,AirDark.b,Mathf.Clamp01(alpha)));
        }

        // One signal meter from the first connection to the last frame on air.
        void AirBadge(float signal)
        {
            bool live = signal >= .99f;
            var c = live ? new Color(1,.36f,.32f) : signal > 0 ? CastGold : new Color(.43f,.51f,.60f);
            var panel = new Rect(24,18,148,26);
            CastBox(panel,new Color(.027f,.047f,.079f,.94f));
            Frame(panel,new Color(.15f,.22f,.30f),1);
            CastBox(new Rect(34,28,6,6),c);
            GUI.color = c;
            Lbl(new Rect(45,20,42,22),live ? "<b>LIVE</b>" : signal > 0 ? "<b>LINK</b>" : "<b>OFF</b>",center);
            GUI.color = Color.white;
            for (int i=0;i<4;i++)
                CastBox(new Rect(92+i*5,37-(4+i*3),3,4+i*3), signal*4 > i ? c : new Color(.17f,.24f,.29f));
            Lbl(new Rect(113,20,54,22),"<size=11><color=#b5c5da>KSL</color></size>",center);
        }

        void ConnectBroadcast(float t)
        {
            CastFill(AirDark);
            float link = Mathf.SmoothStep(0,1,t/.77f);
            float h = reduceMotion ? 98 : Mathf.Round(Mathf.SmoothStep(2,98,t/.34f));
            float cx = Mathf.Round(vw/2);
            for (int i=0;i<7;i++)
            {
                float light = Mathf.SmoothStep(.12f,.92f,(t-i*.063f)/.21f);
                CastBox(new Rect(cx-168+48*i,258-h/2,48,h),Color.Lerp(AirDark,CastBars[i],light));
            }
            CastBox(new Rect(cx-168,316,336,2),new Color(.13f,.18f,.24f));
            CastBox(new Rect(cx-168,316,Mathf.Round(336*link),2),CloneTeal);
            Lbl(new Rect(cx-240,334,480,32),"<size=18>"+Loc.T("방송 준비 중")+"</size>",center);
            FadeBroadcast(Mathf.SmoothStep(0,1,(t-.76f)/.24f));
            AirBadge(Mathf.Max(.01f,link));
        }

        void LowerThird(string kicker, string text, bool gold, float age, float y0 = 404)
        {
            Color c = gold ? CastGold : SweepGame.Red;
            float dx = reduceMotion ? 0 : -Mathf.Lerp(65, 0, Mathf.Clamp01(age / .35f));
            float x = ox + 28 + dx, y = y0;   // 자막 한 줄(494) 위
            CastBox(new Rect(x, y, 115, 23), c);
            var ink = new GUIStyle(label) { normal = { textColor = gold ? Color.black : Color.white }, fontSize = 12 };
            Lbl(new Rect(x + 7, y + 2, 108, 20), Fit(kicker, 12, 104, ink, 9), ink);
            CastBox(new Rect(x, y + 27, 440, 46), new Color(.035f, .045f, .07f, .96f));
            CastBox(new Rect(x, y + 27, 3, 46), c);
            var st = new GUIStyle(big) { fontSize = 23, fontStyle = FontStyle.Bold };
            Lbl(new Rect(x + 14, y + 34, 412, 35), Fit(text, 23, 408, st, 13), st);
        }

        void Subtitle(string who, string line)
        {
            var r = new Rect(vw / 2 - 355, 494, 710, 38);
            CastBox(r, new Color(0, 0, 0, .72f));
            var st = new GUIStyle(label) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
            Lbl(r, Fit("<color=#f2c14e>" + who + "</color>   " + line, 18, r.width - 24, st, 12), st);
        }

        void Badge(int no, string stamp, Color color, float age, bool leaving)
        {
            float drop = reduceMotion ? 0 : Mathf.Lerp(-90, 0, Mathf.Clamp01(age / .4f));
            float away = leaving && !reduceMotion ? Mathf.Clamp01((age - 1.9f) / .5f) * 240 : 0;
            var r = new Rect(vw / 2 - 155 - away, 214 + drop, 310, 156);
            CastBox(r, new Color(.91f, .89f, .83f)); Frame(r, Color.white, 1);
            CastBox(new Rect(r.x + 14, r.y + 16, 84, 112), new Color(.6f, .64f, .7f));
            Color silhouette = new Color(.32f, .36f, .43f);
            CastBox(new Rect(r.x + 39, r.y + 38, 34, 34), silhouette);
            CastBox(new Rect(r.x + 28, r.y + 77, 56, 48), silhouette);
            var ink = new GUIStyle(label) { normal = { textColor = new Color(.12f,.12f,.12f) }, fontSize = 12 };
            Lbl(new Rect(r.x + 109, r.y + 18, 193, 34), Loc.T("궤도 청소 주식회사 · 방송부"), ink);
            var nm = new GUIStyle(ink) { fontSize = 28, fontStyle = FontStyle.Bold };
            Lbl(new Rect(r.x + 109, r.y + 55, 180, 38), Loc.T("청소부"), nm);
            Lbl(new Rect(r.x + 109, r.y + 105, 170, 25), "NO. " + no.ToString("000"), ink);
            if (age < .4f) return;
            float size = reduceMotion ? 1 : Mathf.Lerp(2.2f, 1, Mathf.Clamp01((age - .4f) / .25f));
            var sr = new Rect(r.x + 196, r.y + 104, 92, 38);
            var old = GUI.matrix;
            Vector2 pv = old.MultiplyPoint3x4(sr.center);   // 회전 중심은 화면 좌표 (HUD 배율)
            GUIUtility.RotateAroundPivot(-10, pv);
            GUIUtility.ScaleAroundPivot(new Vector2(size, size), pv);
            Frame(sr, color, 2);
            var ss = new GUIStyle(label) { normal = { textColor = color }, fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            Lbl(sr, stamp, ss);
            GUI.matrix = old;
        }

        void ColorBars(string text, string sub)
        {
            CastFill(new Color(.02f, .025f, .04f));
            var r = new Rect(vw / 2 - 195, 183, 390, 116);
            for (int i = 0; i < 7; i++) CastBox(new Rect(r.x + i * r.width / 7, r.y, r.width / 7 + .5f, r.height), CastBars[i]);
            var st = new GUIStyle(big) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            Lbl(new Rect(vw / 2 - 370, 319, 740, 36), Fit(text, 22, 728, st, 14), st);
            Lbl(new Rect(vw / 2 - 400, 361, 800, 25), Fit(sub, 14, 788, center, 11), center);
        }

        void Static(float t)
        {
            if (game != null && game.BroadcastSurface(new Rect(0,0,vw,RefH),t,false)) return;
            if (reduceMotion || flashLv > 0) { CastFill(new Color(.025f, .035f, .05f)); Frame(new Rect(8, 8, vw - 16, RefH - 16), new Color(.18f, .23f, .29f), 1); return; }
            int seed = Mathf.FloorToInt(t * 8) * 7919;
            for (int y = 0; y < 36; y++)
                for (int x = 0; x < 64; x++)
                {
                    uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
                    float c = .04f + (h & 255) / 255f * .24f;
                    CastBox(new Rect(x * vw / 64, y * RefH / 36, vw / 64 + 1, RefH / 36 + 1), new Color(c, c, c));
                }
            for (int y = 0; y < RefH; y += 8) CastBox(new Rect(0, y, vw, 2), new Color(0, 0, 0, .35f));
        }
    }
}
