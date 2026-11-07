using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    /// <summary>
    /// 📍 10-10 출동 중 사건 — 「무슨 일이 일어난 줄도 모르겠다」(사장님). 시안 https://claude.ai/artifact/GD3vDhbo6FBPdUbV3kdkCj
    /// ① 2초 전: 화면 위 사선 띠 + 큰 이름 + 한 줄 설명 + 카운트다운, 나올 자리에 점선 표적
    /// ② 발생: 그 자리에 실선 표적 · 꺾쇠 · 이름표 + 그쪽 가장자리 빛
    /// ③ 빨강 = 위험 · 기회(충돌 · 폭풍 · 대충돌), 노랑 = 놓치면 손해(보급선 · 금고 호송대 · 떠돌이 소행성)
    /// 그리는 것만 — 판정 · 숫자는 그대로.
    /// </summary>
    public partial class SweepHud
    {
        static readonly Color EvRed = new Color(1f, 0.36f, 0.31f), EvGold = new Color(1f, 0.81f, 0.43f);
        static Color EvCol(int ev) => ev == 0 || ev == 3 ? EvGold : EvRed;

        GUIStyle evHintSt; float evWarnT, evGoT, evWarnDur = 2.2f; int evWarnEv = -1, evGoEv = -1; string evWarnName, evWarnHint, evGoName, evGoArrow;
        Vector2 evWarnPos, evGoPos; float evWarnR, evGoR;
        class EvMark { public Vector2 p; public float r, t; public Color c; public string label; }
        readonly System.Collections.Generic.List<EvMark> evMarks = new System.Collections.Generic.List<EvMark>();
        static Texture2D texStripe, texDash;

        public void EventWarn(int ev, double x, double y, double rad, string text)
        {
            evWarnEv = ev; evWarnT = evWarnDur = sim.Part("foresee") > 0 ? 5.2f : 2.2f;   // 📡 사건 예보기 — 띠도 5초 (10-20)
            var parts = (text ?? "").Split('\n'); evWarnName = parts[0]; evWarnHint = parts.Length > 1 ? parts[1] : ""; if (ev == 4 && !sim.DetOn) evWarnHint = Loc.T("오른쪽 위에 파편 60개 · 뭉쳤을 때 쓸면 연쇄");   /* 🗣 11-04 폭탄 위성은 「기폭 장치」 칸을 사야 나온다 */
            evWarnPos = new Vector2((float)x, (float)y); evWarnR = (float)rad;
            actEv = ev; actWarnAt = Time.unscaledTime; actWarnSim = (float)sim.R.t; actPos = evWarnPos; actR = evWarnR;   // 🎬 등장 시작
            OrbitSfx.Play(ev == 0 || ev == 3 ? "grab" : "danger", 0.9f);
        }
        public void EventGo(int ev, double x, double y, double rad, string name)
        {
            evGoEv = ev; evGoT = 1.8f; evGoName = name; evGoArrow = ev == 2 ? "◀" : null; evGoPos = new Vector2((float)x, (float)y); evGoR = (float)rad;
            if (actEv != ev) { actEv = ev; actWarnAt = Time.unscaledTime - 2f; actWarnSim = (float)sim.R.t - 2f; actPos = evGoPos; actR = evGoR; }
            actGoAt = Time.unscaledTime; actGoSim = (float)sim.R.t;
            if (ev == 2) wreckSim = (float)sim.R.t;                              // 🌪 11-07 화물선은 사건 표시와 따로 — 다른 사건이 오면 배가 중간에 사라졌다
            if (evWarnEv == ev) evWarnT = Mathf.Min(evWarnT, 0.25f);                 // 띠는 접혀 들어간다
            OrbitSfx.Play(ev == 0 || ev == 3 ? "supply" : "blast", 1f);
            if (ev != 0 && ev != 3) OrbitSfx.Play("collide", 0.8f);
        }
        /// <summary>호송대처럼 발생 순간에야 자리가 정해지는 것</summary>
        public void EventAt(double x, double y, double rad, string arrow) { int dir = arrow == "◀" ? -1 : 1; tugs.Add(((float)sim.R.t, new Vector2(dir > 0 ? -30 : 990, (float)y), dir, evGoEv == 0)); if (evGoEv == 0 && sim.Lv("s_tanker") >= 3) tugs.Add(((float)sim.R.t, new Vector2((dir > 0 ? -30 : 990) - dir * 260, (float)y + 60), dir, true));   /* 11-04 3단계 「셔틀 두 대」 — 연료통만 두 줄이고 셔틀은 한 대였다 */ if (tugs.Count > 6) tugs.RemoveAt(0); evGoPos = new Vector2((float)x, (float)y); evGoR = (float)rad; evGoT = Mathf.Max(evGoT, 1.8f); evGoArrow = arrow; }
        /// <summary>떠돌이 소행성 · 운석 — 작은 표적 하나</summary>
        public void MarkAt(double x, double y, double rad, Color c, string label)
        {
            evMarks.Add(new EvMark { p = new Vector2((float)x, (float)y), r = (float)rad, t = 1.6f, c = c, label = label });
            if (evMarks.Count > 6) evMarks.RemoveAt(0);
        }
        public void ClearEventFx() { evWarnT = evGoT = 0; evMarks.Clear(); wreckSim = -99; }
        float wreckSim = -99;
        /// <summary>🌪 난파 화물선 — 오른쪽 밖에서 왼쪽 밖까지 · 잔해 위 층(107)에 (11-07 사장님 「레이어 문제 · 가다가 슥 없어짐」)</summary>
        void WreckFx(float now)
        {
            if (wreckSim < -50 || sim.R == null) return;
            float sg = (float)sim.R.t - wreckSim, x = 1010 - (float)SweepSim.StormShipV * sg;
            if (sg < 0 || x < -260) { wreckSim = -99; return; }                  // 새 판(시간이 되돌아감) · 왼쪽 밖
            float a = Mathf.Clamp01(sg / 0.3f) * Mathf.Clamp01((x + 260) / 120f);
            var p = new Vector2(x + 90, (float)sim.StormY + Mathf.Sin(now * 2.3f) * 6);
            actOrder = 107; ActSprite(tWreck, p, 260, false, a * 0.95f); actOrder = 9;   // 잔해(10~13) 위 · 예인선(108) · 조준점 아래
        }

        Vector2 SimGui(Vector2 p) { var sp = game.WorldToScreen(game.PxToWorld(p.x, p.y)); return new Vector2(sp.x / scale, (Screen.height - sp.y) / scale - oy); }

        static void EnsureEvTex()
        {
            if (texStripe == null)
            {   // 사선 띠 — 32×32 한 칸, 가로로 반복
                texStripe = new Texture2D(32, 32) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
                var px = new Color[32 * 32];
                for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) px[y * 32 + x] = ((x + y) % 32) < 12 ? Color.white : new Color(1, 1, 1, 0);
                texStripe.SetPixels(px); texStripe.Apply();
            }
            if (texDash == null)
            {   // 점선 고리 — 128칸, 조각 28개 중 절반
                const int N = 128; texDash = new Texture2D(N, N) { filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
                var px = new Color[N * N]; float r1 = N / 2f - 1, r0 = r1 - 5;
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float dx = x + 0.5f - N / 2f, dy = y + 0.5f - N / 2f, d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Atan2(dy, dx) / (Mathf.PI * 2) + 0.5f;
                    bool on = d <= r1 && d >= r0 && ((int)(a * 28)) % 2 == 0;
                    px[y * N + x] = on ? Color.white : new Color(1, 1, 1, 0);
                }
                texDash.SetPixels(px); texDash.Apply();
            }
        }

        Texture2D texHex;
        /// <summary>🛡 육각 방어막 — 굵은 테두리 + 안쪽 벌집 선 (가운데로 갈수록 옅게)</summary>
        static Texture2D MakeHex(int n)
        {
            var t = new Texture2D(n, n) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point }; var px = new Color[n * n];
            float R = (n / 2f - 2) * 0.8660254f;                                     // 10-31 위아래 변까지 잰 거리라 좌우 꼭짓점(R ÷ 0.866)이 그림 밖으로 잘렸다
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = Mathf.Abs(x - n / 2f + 0.5f), dy = Mathf.Abs(y - n / 2f + 0.5f);
                float hd = Mathf.Max(dx * 0.8660254f + dy * 0.5f, dy);              // 위아래가 변 · 꼭짓점이 좌우인 육각 거리
                float a = 0;
                if (hd <= R)
                {
                    if (hd > R - 3.5f) a = 1;                                            // 테두리
                    else
                    {   // 벌집 — 작은 육각 격자 선
                        float s = 12, q = (x * 0.57735f - y / 3f) / s * 2, r2 = y * 2f / 3f / s * 2;
                        float fq = q - Mathf.Floor(q), fr = r2 - Mathf.Floor(r2), fs = (-q - r2) - Mathf.Floor(-q - r2);
                        bool line = fq < 0.08f || fr < 0.08f || fs < 0.08f;
                        a = (line ? 0.2f : 0.04f) * Mathf.Lerp(0.35f, 1f, hd / R);   // 10-29 GPT 「안쪽 격자가 밝아 관문 그림을 가린다」 — 0.45/0.07 → 0.2/0.04 (테두리는 그대로)
                    }
                }
                px[y * n + x] = new Color(1, 1, 1, a);
            }
            t.SetPixels(px); t.Apply(); return t;
        }
        /// <summary>표적 — 점선(예고) 또는 실선(발생) 고리 + 꺾쇠 넷 + 바깥 빛</summary>
        void DrawTarget(Vector2 g, float rGui, Color c, bool dashed, float a, string label)
        {
            float pulse = 1 + 0.06f * Mathf.Sin(Time.unscaledTime * 9);
            float r = rGui * pulse;
            var rr = new Rect(g.x - r, g.y - r, r * 2, r * 2);
            GUI.color = new Color(c.r, c.g, c.b, (dashed ? 0.1f : 0.2f) * a); GUI.DrawTexture(new Rect(g.x - r - 14, g.y - r - 14, r * 2 + 28, r * 2 + 28), texDisc);   // 은은한 바탕 빛
            GUI.color = new Color(c.r, c.g, c.b, a);
            if (dashed)
            {   // 🔔 10-17 시안 A — 예고는 점선 + 밖으로 퍼지는 물결 (곧 무언가 온다)
                GUI.DrawTexture(rr, texDash);
                for (int w = 0; w < 2; w++) { float ph = Mathf.Repeat(Time.unscaledTime / 1.4f + w * 0.5f, 1f), rw = r * (0.8f + 0.6f * ph); GUI.color = new Color(c.r, c.g, c.b, a * 0.5f * (1 - ph)); GUI.DrawTexture(new Rect(g.x - rw, g.y - rw, rw * 2, rw * 2), texRing); }
                GUI.color = new Color(c.r, c.g, c.b, a);
            }
            // 발생(금고 호송대 · 사고 자리)은 동그라미 없이 굵은 꺾쇠 넷 — 「조준 중」 (10-17 시안 A)
            float k = r * (dashed ? 0.78f : 0.9f), L = Mathf.Max(8, r * (dashed ? 0.22f : 0.3f)), th = dashed ? 2 : 4;
            for (int sx = -1; sx <= 1; sx += 2) for (int sy = -1; sy <= 1; sy += 2)
            {
                float cx = g.x + sx * k, cy = g.y + sy * k;
                GUI.DrawTexture(new Rect(sx > 0 ? cx - L : cx, cy - th / 2, L, th), white);
                GUI.DrawTexture(new Rect(cx - th / 2, sy > 0 ? cy - L : cy, th, L), white);
            }
            if (!string.IsNullOrEmpty(label))
            {
                string t = "<size=22><b>" + label + "</b></size>"; float w = pop.CalcSize(new GUIContent(t)).x + 20;
                var lb = new Rect(Mathf.Clamp(g.x - w / 2, 4, vw - w - 4), Mathf.Max(34, g.y - r - 40), w, 32);
                if (lb.Overlaps(new Rect(vw - 150, 38, 138, 86))) lb.x = Mathf.Max(4, vw - 156 - w);   // 11-01 오른쪽 위 연쇄 계기를 덮었다
                if (stockOpen && lb.Overlaps(StockRect)) lb.x = Mathf.Max(4, StockRect.x - 6 - w);   // 10-26 S 시세 창이 오른쪽 위 사건 이름표(「연료 보급선 ◀」)를 덮었다 — 창 왼쪽으로
                GUI.color = new Color(0.04f, 0.02f, 0.03f, 0.85f * a); GUI.DrawTexture(lb, white);
                GUI.color = Color.white; Frame(lb, new Color(c.r, c.g, c.b, a), 2);
                pop.fontSize = 22; pop.normal.textColor = new Color(c.r, c.g, c.b, a); Lbl(lb, t, pop);
            }
            GUI.color = Color.white;
        }

        // ───────────────────────────────── 🎬 10-10 「뭐가 나온다 하면 진짜 뭐가 나와야」(사장님) — 사건마다 등장하는 것
        // 충돌 · 대충돌 = 있는 잔해 그림 둘이 다가와 부딪쳐 폭발 · 보급선 = 셔틀이 연료통을 놓고 감 · 폭풍 = 부서진 화물선이 고철을 쏟음 · 호송대 = 예인선이 앞장
        static Texture2D[] exTex, blastTex; static Texture2D tShuttle, tWreck, tTug, tSatA, tSatB, tStation, tBig;
        float actGoSim, actWarnSim; float actWarnAt = -99, actGoAt = -99; int actEv = -1; Vector2 actPos; float actR; readonly List<(float at, Vector2 start, int dir, bool fuel)> tugs = new List<(float, Vector2, int, bool)>();   // 10-29 사장님 「호송선 지나가던 중 하나 더 나오면 가던 게 사라짐」 — 한 대만 기억해 새 것이 덮었다 → 여러 대
        bool TugOn { get { foreach (var g in tugs) if (sim.R.t - g.at < 7f) return true; return false; } }
        static Texture2D LoadTex(string p) => Resources.Load<Texture2D>(p);
        void EnsureActTex()
        {
            if (exTex != null) return;
            exTex = new Texture2D[9]; for (int i = 0; i < 9; i++) exTex[i] = LoadTex("anim/explode_" + i);
            blastTex = new Texture2D[14]; for (int i = 0; i < 14; i++) blastTex[i] = LoadTex("anim/blast_" + i);
            tShuttle = LoadTex("event/ev_shuttle"); tWreck = LoadTex("event/ev_wreck"); tTug = LoadTex("event/ev_tug");
            tSatA = LoadTex("junk/junk_sat"); tSatB = LoadTex("junk/junk_sat_comm"); tStation = LoadTex("junk/junk_big_station"); tBig = LoadTex("junk/junk_big");
        }
        /// <summary>시뮬 자리 p 에 크기 size(시뮬 px) 로 — flip 이면 좌우 뒤집기</summary>
        void ActSprite(Texture2D t, Vector2 p, float size, bool flip, float a)
        {
            if (t == null || a <= 0.01f) return;
            if (!actWorld) return;   // 🥞 11-04 세계 층으로 — 글자 층에 그리면 조준점 · 탄 · 폭발 · 잔해를 전부 덮었다
            if (!actSpr.TryGetValue(t, out var sp)) { sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), t.width, 0, SpriteMeshType.FullRect); actSpr[t] = sp; }
            if (actSprN >= actPool.Count) { var go = new GameObject("act"); go.transform.SetParent(game.transform); actPool.Add(go.AddComponent<SpriteRenderer>()); }
            var sr = actPool[actSprN++]; Vector3 wp = game.PxToWorld(p.x, p.y); float ws = Mathf.Abs(game.PxToWorld(p.x + size, p.y).x - wp.x);
            sr.enabled = true; sr.sprite = sp; sr.flipX = flip; sr.sortingOrder = actOrder; sr.color = new Color(actTint.r, actTint.g, actTint.b, actTint.a * a);
            sr.transform.position = wp; sr.transform.localScale = Vector3.one * ws;
        }
        readonly List<SpriteRenderer> actPool = new List<SpriteRenderer>(); readonly Dictionary<Texture2D, Sprite> actSpr = new Dictionary<Texture2D, Sprite>();
        int actSprN, actOrder = 9; bool actWorld; Color actTint = Color.white;
        /// <summary>🥞 지나가는 배 · 방어막 · 사건 폭발을 세계에 놓는다 (SweepGame.LateUpdate). 순서: 지구 &lt; 배 9 &lt; 잔해 10~109 · 호송 표적 110 &lt; 폭발 112 &lt; 조준점 130 &lt; 글자 층</summary>
        public void ActorsWorld()
        {
            actSprN = 0;
            if (sim != null && sim.R != null && !sim.R.over) { actWorld = true; GateShieldFx(); EventActors(); actWorld = false; }
            for (int i = actSprN; i < actPool.Count; i++) actPool[i].enabled = false;
        }
        /// <summary>🚚 예인선 → 가장 가까운 호송대 잔해(금고 · 연료통)까지 끄는 줄</summary>
        void TowLine(Vector2 from, int kind, Color c)
        {
            if (c.a <= 0.01f || actWorld) return;
            Junk best = null; float bd = 1e9f;
            foreach (var d in sim.R.junk) { if (d.dead || !d.convoy || d.k != kind) continue; float dd = (new Vector2((float)d.x, (float)d.y) - from).sqrMagnitude; if (dd < bd) { bd = dd; best = d; } }
            if (best == null || bd > 220 * 220) return;
            Line(SimGui(from), SimGui(new Vector2((float)best.x, (float)best.y)), c, 3);
        }
        static float EaseIn(float k) { k = Mathf.Clamp01(k); return k * k; }
        void EventActors()
        {
            EnsureActTex();
            float now = Time.unscaledTime, tw = (float)sim.R.t - actWarnSim, tg = (float)sim.R.t - actGoSim;   // 11-04 게임 시간 — 창 밖으로 나가 판이 멈추면 사건과 어긋났다
            bool going = actGoAt > actWarnAt;
            switch (actEv)
            {
                case 1: case 4:
                {   // 💥 둘이 양쪽에서 다가와 부딪친다 → 폭발
                    bool big = actEv == 4; float sz = big ? 120 : 58, far = big ? 330 : 240;
                    if (!going && tw < 2.4f)
                    {
                        float k = EaseIn(tw / 2f);
                        ActSprite(big ? tStation : tSatA, actPos + new Vector2(-far, -far * 0.22f) * (1 - k), sz, false, Mathf.Clamp01(tw / 0.3f));
                        ActSprite(big ? tBig : tSatB, actPos + new Vector2(far, far * 0.18f) * (1 - k), sz, true, Mathf.Clamp01(tw / 0.3f));
                    }
                    if (going && big && tg < 1f)
                    {   // 💥 11-04 대충돌 전용 다단 폭발 (PixelLab · 14프레임 14fps) — 표적 원(r120)을 덮는 크기
                        actOrder = 112; ActSprite(blastTex[Mathf.Clamp((int)(tg * 14), 0, 13)], actPos, 280, false, 1); actOrder = 9;
                    }
                    else if (going && !big && tg < 0.75f)
                    {
                        int f = Mathf.Clamp((int)(tg / 0.75f * 9), 0, 8);
                        actOrder = 112; ActSprite(exTex[f], actPos, Mathf.Min(actR * 2.2f, 190), false, 1); actOrder = 9;
                    }
                    break;
                }
                case 2:
                {   // 🌪 10-17 사장님 「큰 것 하나 + 자잘한 것들이 오른쪽 → 왼쪽으로 슥」 — 거대한 난파 화물선이 화면을 가로지르며 고철을 흘린다
                    break;                                                           // 🌪 11-07 배는 아래 WreckFx 에서 (사건 표시가 바뀌어도 끝까지 지나간다)
                }
            }
            WreckFx(now);
            // 🚚 호송대 앞 예인선 — 행렬과 같은 속도 190px/초
            tugs.RemoveAll(g => sim.R.t - g.at >= 9f || sim.R.t + 0.01 < g.at);   // 11-04 사장님 「연료선이라는데 연료만 지나감」 — at 은 float 라 반올림으로 지금보다 커지면 첫 프레임에 지워졌다 (새 판에서 시간이 되돌아간 것만 거른다)
            foreach (var (tugAt, tugStart, tugDir, tugFuel) in tugs)
            {
                float t = (float)sim.R.t - tugAt;   // 10-26 사장님 「보급선 뒤 물건이 뒤처져 따라간다」 — 셔틀은 실제 시간, 연료통은 게임 시간이라 연습 · 대화로 시간이 멈추면 셔틀만 앞서 갔다 → 게임 시간으로
                float fa = Mathf.Clamp01(t / 0.3f);
                if (tugFuel)
                {   // ⛽ 10-17 사장님 「더 큰 걸 끌고 가게」 — 셔틀 밑에 큰 연료 탱크를 매달고 (연료통 잔해는 그대로 하나)
                    var p = tugStart + new Vector2(tugDir * (92 + 170 * t), -10);   /* 🎨 11-04 연료통 앞에서 줄로 끈다 — 바로 위에 붙어 장착 장비처럼 보였다 */   // 10-19 사장님 「큰 아이콘 대신 굵은 초록 테두리 · 끄는 연료를 크게」 — 장식 짐 그림은 빼고, 쏴서 먹는 연료통(크게 · 초록 고리)에 줄을 잇는다
                    TowLine(p + new Vector2(-tugDir * 30, 8), SweepSim.Fuel, new Color(0.55f, 1f, 0.6f, 0.75f * fa));
                    actOrder = 108; ActSprite(tShuttle, p, 96, tugDir < 0, fa); actOrder = 9;   // 🥞 11-04 관문 · 잔해 뒤로 숨으면 다시 「연료만 지나감」 — 끄는 표적(110)과 조준점 바로 아래
                }
                else
                {   // 🚚 금고 호송대 — 예인선이 행렬 바로 앞에서(전엔 90px 떨어져 멀리서 따로 오는 것 같았다) 큰 금고 컨테이너를 끈다
                    var p = tugStart + new Vector2(tugDir * (78 + 190 * t), -6);   // 10-19 장식 금고 그림 빼고 — 쏴서 먹는 금고(크게 · 금색 고리)에 줄
                    TowLine(p + new Vector2(-tugDir * 44, -8), SweepSim.Vault, new Color(1f, 0.82f, 0.4f, 0.8f * fa));
                    actOrder = 108; ActSprite(tTug, p, 104, tugDir < 0, fa); actOrder = 9;
                }
            }
        }

        void EventFx()
        {
            if (sim.R.over) { evWarnT = evGoT = 0; evMarks.Clear(); actEv = -1; tugs.Clear(); return; }
            EnsureEvTex();
            float dt = UiDt;
            // ② 발생 — 표적 · 이름표 · 가장자리 빛
            if (evGoT > 0)
            {
                evGoT -= dt; var c = EvCol(evGoEv); float a = Mathf.Clamp01(evGoT / 0.4f);
                if (evGoR > 0)
                {
                    var g = SimGui(evGoPos); float rg = Mathf.Abs(SimGui(evGoPos + new Vector2(evGoR, 0)).x - g.x);
                    if (!reduceMotion) { GUI.color = new Color(c.r, c.g, c.b, 0.35f * Mathf.Clamp01(evGoT - 0.6f)); GUI.DrawTexture(new Rect(0, 0, vw, RefH), texVignette); }
                    DrawTarget(g, rg, c, false, a, evGoName + "!" + (evGoArrow != null ? " " + evGoArrow : ""));
                }
            }
            // 작은 표적 (소행성 · 운석)
            for (int i = evMarks.Count - 1; i >= 0; i--)
            {
                var m = evMarks[i]; m.t -= dt; if (m.t <= 0) { evMarks.RemoveAt(i); continue; }
                var g = SimGui(m.p); float rg = Mathf.Abs(SimGui(m.p + new Vector2(m.r, 0)).x - g.x);
                DrawTarget(g, rg, m.c, false, Mathf.Clamp01(m.t / 0.4f), m.label);
            }
            // ① 예고 띠 — 위 계기 줄 아래. 처음 0.2초 펼쳐지고, 끝 0.3초 위로 접힌다
            if (evWarnT > 0)
            {
                evWarnT -= dt; var c = EvCol(evWarnEv);
                float age = evWarnDur - evWarnT, open = Mathf.Clamp01(age / 0.2f) * Mathf.Clamp01(evWarnT / 0.3f);
                if (evWarnR > 0)
                {
                    var g = SimGui(evWarnPos); float rg = Mathf.Abs(SimGui(evWarnPos + new Vector2(evWarnR, 0)).x - g.x);
                    DrawTarget(g, rg, c, true, Mathf.Clamp01(age / 0.3f), null);
                }
                float h = 42 * open, y0 = 46;   // 11-01 GPT 두 번 지적 「띠가 전장을 가린다」 — 64 → 42 · 이름과 설명을 한 줄로
                if (h > 1)
                {
                    var band = new Rect(0, y0 + (42 - h) / 2, vw, h);
                    GUI.color = new Color(0.04f, 0.02f, 0.03f, TugOn ? 0.82f : 0.94f); GUI.DrawTexture(band, white);   // 10-10 0.8 이면 아래 연쇄 상자 숫자가 비쳤다 · 10-19 U1 호송대 · 보급 셔틀이 지나가는 동안은 반투명(띠 밑으로 짐이 가렸다)
                    GUI.color = new Color(c.r, c.g, c.b, 0.28f);
                    float sw = 120, sc = Time.unscaledTime * 1.5f;
                    GUI.DrawTextureWithTexCoords(new Rect(0, band.y, sw, h), texStripe, new Rect(sc, 0, sw / 32f, h / 32f));
                    GUI.DrawTextureWithTexCoords(new Rect(vw - sw, band.y, sw, h), texStripe, new Rect(-sc, 0, sw / 32f, h / 32f));
                    GUI.color = c; GUI.DrawTexture(new Rect(0, band.y, vw, 3), white); GUI.DrawTexture(new Rect(0, band.yMax - 3, vw, 3), white);
                    GUI.color = new Color(1, 1, 1, open);
                    if (open > 0.6f)
                    {
                        bool blink = Mathf.Sin(Time.unscaledTime * 14) > -0.4f;
                        string nm = "<size=24><b><color=#" + ColorUtility.ToHtmlStringRGB(blink ? c : Color.Lerp(c, Color.white, 0.4f)) + ">!! " + evWarnName + "</color></b></size>";
                        center.fontSize = 13; float nw = center.CalcSize(new GUIContent(nm)).x;
                        string hn = Fit("<color=#f5efe5>" + evWarnHint + "</color>", 14, 680 - nw - 16 - 34, label, 10);
                        float hw = label.CalcSize(new GUIContent(hn)).x, tx = vw / 2 - (nw + 16 + hw + 34) / 2;
                        var nr = new Rect(tx - 4, band.center.y - 19, nw + 8, 38); var hr = new Rect(tx + nw + 16, band.center.y - 19, hw + 6, 38);   // 띠가 열리는 동안에도 글자 칸은 그대로
                        Lbl(nr, nm, center);
                        var hs = evHintSt ?? (evHintSt = new GUIStyle(label) { alignment = TextAnchor.MiddleLeft }); Lbl(hr, hn, hs);
                        if (open >= 1) { var bx = new Rect(vw / 2 - 340, band.y, 680, 42); ProbeIn(bx, nr, nm, center); ProbeIn(bx, hr, hn, hs); }   // 🔍 띠 가운데 680 (양옆 줄무늬)
                        // 카운트다운 2 → 1
                        int cd = Mathf.Max(1, Mathf.CeilToInt(evWarnT - 0.2f));
                        var cr = new Rect(hr.xMax + 6, band.center.y - 13, 26, 26);
                        GUI.color = c; GUI.DrawTexture(cr, texRing); GUI.color = Color.white;
                        Lbl(cr, "<size=15><b><color=#" + ColorUtility.ToHtmlStringRGB(c) + ">" + cd + "</color></b></size>", center);
                    }
                    GUI.color = Color.white;
                }
            }
        }
    }
}
