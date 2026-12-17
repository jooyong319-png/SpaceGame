using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        const float ArrivalLength = 2.15f, IdentifyAt = .90f;
        SweepRun arrivalRun;
        bool skipArrivalRequested;
        float ArrivalAge => ArrivalLength - launchT;
        public bool BossArrivalActive => launchT > 0 && arrivalRun != null && arrivalRun == sim.R && !arrivalRun.over;
        bool QuietArrival => reduceMotion || flashLv > 0;
        float ArrivalPulse => QuietArrival ? .45f : Mathf.Max(0, 1 - Mathf.Min(Mathf.Abs(ArrivalAge - .16f), Mathf.Abs(ArrivalAge - .53f)) / .25f);
        internal Color ArrivalOutline => Color.Lerp(new Color(1f, .26f, .20f), new Color(1f, .82f, .39f), Ease((ArrivalAge - IdentifyAt) / .48f));
        internal float ArrivalShade => BossArrivalActive ? Ease((ArrivalAge + .14f) / .32f) * Ease(launchT / .30f) * .74f : 0;

        void BeginLaunch()
        {
            skipArrivalRequested = false;
            // GateUp alone is insufficient on an earlier orbit, where no boss was spawned.
            arrivalRun = sim.GateJunk != null ? sim.R : null;
            launchT = arrivalRun == null ? LaunchLen : zoomInT + ArrivalLength;
            if (arrivalRun == null) return;
            lowAt = -10;
            ResetBossBar();
        }

        void SkipBossArrival()
        {
            // Let the flight update remove the backdrop and the HUD together.
            skipArrivalRequested = true;
            game.IgnoreSkipPress();
        }

        internal void AdvanceBossArrival(float dt)
        {
            if (skipArrivalRequested)
            {
                skipArrivalRequested = false;
                arrivalRun = null;
                launchT = zoomInT = 0;
                return;
            }
            float before = ArrivalAge;
            launchT = launchT <= dt + .00001f ? 0 : launchT - dt;
            zoomInT = Mathf.Max(0, launchT - ArrivalLength);
            float age = ArrivalAge;
            if (before <= 0 && age > 0) OrbitSfx.Play("boss_static", .72f, .05f, 0);
            if (before < .16f && age >= .16f || before < .53f && age >= .53f)
                OrbitSfx.Play("boss_alarm", .95f, .04f, 0);
            if (before < IdentifyAt && age >= IdentifyAt) OrbitSfx.Play("boss_acquired", 1f, .05f, 0);
            if (launchT == 0) arrivalRun = null;
        }

        // Use the same point-sampled viewport as the world, including the letterbox offsets.
        void DrawBossArrival()
        {
            if (Event.current.type != EventType.Repaint || ArrivalAge < 0) return;
            var gate = sim.GateJunk;
            if (gate == null) return;
            var view = game.ViewRect;
            var previous = GUI.matrix;
            var colour = GUI.color;
            GUI.matrix = Matrix4x4.TRS(new Vector3(view.x, view.y, 0), Quaternion.identity, Vector3.one * game.PixS);
            try
            {
                float age = ArrivalAge;
                float alpha = Ease(age / .14f) * Ease(launchT / .18f);
                var at = game.WorldToScreen(game.PxToWorld(gate.x, gate.y));
                var point = new Vector2(Mathf.Round((at.x - view.x) / game.PixS), Mathf.Round((view.yMax - at.y) / game.PixS));
                if (!QuietArrival && age < .19f) game.DrawArrivalStatic(age);
                ArrivalLights(alpha);
                float warning = alpha * (1 - Ease((age - .74f) / .16f));
                if (warning > 0) WarningBand(warning, age);
                float lockOn = alpha * Ease((age - .77f) / .18f);
                if (lockOn > 0) ArrivalTarget(point, lockOn, age);
                // The attempt limit stays in one place throughout both beats, away from the ship.
                int y = point.y < 270 ? 435 : 106;
                if (alpha > 0) ArrivalCaption(y, alpha, lockOn);
            }
            finally { GUI.matrix = previous; GUI.color = colour; }
        }

        void ArrivalLights(float alpha)
        {
            float light = ArrivalPulse;
            Color red = new Color(1, .21f, .17f, alpha * (.62f + light * .38f));
            Color warm = new Color(1, .79f, .58f, alpha * (.46f + light * .54f));
            for (int i = 0; i < 2; i++)
            {
                int edge = i == 0 ? 0 : 960;
                for (int j = 0; j < 8; j++)
                {
                    int w = 5 + 3 * j;
                    CastBox(new Rect(i == 0 ? j * 6 : edge - j * 6 - w, 0, w, 540),
                        new Color(.86f, .055f, .052f, alpha * (.095f + .065f * light) * (1 - j / 8f)));
                }
                for (int j = -1; j <= 1; j++)
                {
                    int y = 270 + j * 70;
                    CastBox(new Rect(i == 0 ? 3 : 950, y - 28, 7, 56), red);
                    CastBox(new Rect(i == 0 ? 4 : 954, y - 24, 2, 48), warm);
                }
            }
            Brackets(new Rect(13, 34, 934, 472), red, 36, 3);
        }

        void WarningBand(float alpha, float age)
        {
            float enter = QuietArrival ? 1 : Ease(age / .18f);
            int half = Mathf.RoundToInt(58 * enter);
            var red = new Color(1, .20f, .16f, alpha);
            CastBox(new Rect(0, 270 - half, 960, half * 2), new Color(.105f,.022f,.038f,alpha*.96f));
            for (int side = -1; side <= 1; side += 2)
            {
                int y = 270 + side * half;
                CastBox(new Rect(0, y - 1, 960, 2), red);
                CastBox(new Rect(0, y + side * 5, 960, 1), new Color(1,.34f,.23f,alpha*.6f));
                int slide = QuietArrival ? 0 : Mathf.FloorToInt(age * 50) % 24;
                for (int j = 0; j < 11; j++)
                {
                    int x = 480 + side * (230 + 24 * j - slide);
                    int h = Mathf.RoundToInt(enter * 23);
                    GUI.color = new Color(1, .19f, .15f, alpha * (1 - j * .068f));
                    var m = GUI.matrix;
                    GUI.matrix = m * Matrix4x4.Translate(new Vector3(x, 270, 0))
                        * Matrix4x4.Rotate(Quaternion.Euler(0, 0, side * 24));
                    GUI.DrawTexture(new Rect(-5, -h, 10, h * 2), white);
                    GUI.matrix = m;
                }
            }
            if (half < 42) return;
            float jitter = !QuietArrival && age < .23f ? ((int)(age * 40) % 2 == 0 ? -4 : 4) : 0;
            var word = new Rect(280 + jitter, 220, 400, 64);
            GUI.color = new Color(1, 1, 1, alpha);
            Lbl(new Rect(word.x + 2, word.y + 3, word.width, word.height), "<size=52><b><color=#9f2220>W A R N I N G</color></b></size>", center);
            Lbl(word, "<size=52><b><color=#fff1d6>W A R N I N G</color></b></size>", center);
            Lbl(new Rect(280, 285, 400, 30), "<size=20><color=#ff8062>" + UiText("보스 등장", "BOSS INCOMING") + "</color></size>", center);
            GUI.color = Color.white;
        }

        void ArrivalTarget(Vector2 p, float a, float age)
        {
            float k = reduceMotion ? 1 : Ease((age - .79f) / .36f);
            int outer = Mathf.RoundToInt(game.GateVisHalf * 270 / game.cam.orthographicSize) + 8;
            int r = Mathf.Min(outer + Mathf.RoundToInt(42 * (1 - k)), Mathf.FloorToInt(Mathf.Min(p.x, 960-p.x, p.y, 540-p.y)) - 3);
            if (r < 10) return;
            var col = ArrivalOutline; col.a = a;
            var box = new Rect(p.x-r, p.y-r, 2*r, 2*r);
            Brackets(box, new Color(.08f, .035f, .03f, a), 17, 5);
            Brackets(box, col, 16, 3);
            if (!QuietArrival && age < 1.38f)
            {
                float scan = Mathf.InverseLerp(.86f, 1.38f, age);
                int y = Mathf.RoundToInt(box.y + box.height * scan);
                CastBox(new Rect(box.x+4, y, box.width-8, 1), new Color(1,.75f,.43f,.74f*a));
            }
        }

        void ArrivalCaption(int y, float alpha, float acquired)
        {
            if (acquired > 0)
            {
                int nameY = y - 60;
                CastBox(new Rect(255, nameY, 450, 52), new Color(.034f,.043f,.063f,acquired*.96f));
                CastBox(new Rect(255, nameY, 4, 52), new Color(1,.31f,.21f,acquired));
                CastBox(new Rect(701, nameY, 4, 52), new Color(1,.31f,.21f,acquired));
                GUI.color = new Color(1,1,1,acquired);
                Lbl(new Rect(269, nameY, 422, 52), Fit("<color=#fff0ce>" + sim.GateName + "</color>", 28, 416, center, 16), center);
            }
            int left = sim.S.gateRuns;
            string attempts = left == 1 ? UiText("마지막 도전", "LAST ATTEMPT") : UiText($"남은 도전 {left}회", $"{left} ATTEMPTS LEFT");
            string result = left == 1 ? UiText("실패하면 ", "Fail and it's ") : UiText("모두 실패하면 ", "Fail them all and it's ");
            CastBox(new Rect(255, y, 450, 38), new Color(.042f,.047f,.066f,alpha*.97f));
            GUI.color = new Color(1,1,1,alpha);
            string text = "<color=#ffd38a>" + attempts + "</color>   <color=#697386>|</color>   " + result + "<color=#ff7965>GAME OVER</color>";
            Lbl(new Rect(263, y, 434, 38), Fit(text, 17, 428, center, 12), center);
            GUI.color = Color.white;
        }
    }

    public partial class SweepGame
    {
        SpriteRenderer arrivalShade;
        void DrawArrivalShade()
        {
            float a = hud == null ? 0 : hud.ArrivalShade;
            if (a <= 0) { if (arrivalShade != null) arrivalShade.enabled = false; return; }
            // A veil behind the actual boss sprite keeps its position and silhouette intact.
            if (arrivalShade == null) arrivalShade = Make(square, Vector3.zero, 1, Color.black, 175);
            arrivalShade.enabled = true;
            arrivalShade.color = new Color(.015f,.023f,.044f,a);
            var c = cam.transform.position;
            arrivalShade.transform.position = new Vector3(c.x,c.y,0);
            float h = cam.orthographicSize * 2.01f;
            arrivalShade.transform.localScale = new Vector3(h * cam.aspect,h,1);
        }

        internal void DrawArrivalStatic(float age)
        {
            if (pixRT == null) return;
            int frame = Mathf.FloorToInt(age * 25);
            for (int i = 0; i < 13; i++)
            {
                int y = (i * 137 + frame * 89) % 522, h = 2 + (i * 7 + frame) % 13;
                int dx = (i * 19 + frame * 31) % 57 - 28;
                int w = PixW - Mathf.Abs(dx);
                GUI.color = i%3 == 0 ? new Color(1,.44f,.44f,1) : new Color(.70f,.89f,1,1);
                GUI.DrawTextureWithTexCoords(new Rect(Mathf.Max(0,dx), y, w, h), pixRT,
                    new Rect(Mathf.Max(0,-dx)/(float)PixW, 1-(y+h)/(float)PixH, w/(float)PixW, h/(float)PixH), false);
            }
            GUI.color = Color.white;
        }
    }
}
