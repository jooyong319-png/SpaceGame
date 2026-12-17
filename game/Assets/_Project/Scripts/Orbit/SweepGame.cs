#pragma warning disable CS0649
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    /// <summary>
    /// 🔴 rev17 「궤도 청소부」 — 화면 · 입력 · 연출 · 저장. 규칙은 전부 Sim/SweepSim.cs (정본 wiki/rev17-detail.md).
    /// 커서 = 조준점 (빔은 저절로 쏜다). Q 또는 아래 칸 = 블랙홀 스킬 — 3초 빨아들이고 모인 만큼 연쇄 폭발.
    /// 그림은 평평한 도형 + 빛 (§1). 도트 안 해도 된다.
    /// </summary>
    public partial class SweepGame : MonoBehaviour
    {
        public SweepSim sim;
        public SweepHud hud;
        public Camera cam;
        public float timeScale = 1f;

        const string StateKey = "sweep.state", MetaKey = "sweep.meta";
        public const float PxPerUnit = 50f;

        Sprite disc, ring, pixel, glow, bandSprite, square;
        Sprite[] junkArt;
        Sprite deadSat, wreck, droneArt;
        readonly List<SpriteRenderer> views = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> attViews = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> droneViews = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> cableViews = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> podViews = new List<SpriteRenderer>();
        SpriteRenderer shipView, shipFlame;
        readonly List<SpriteRenderer> mineViews = new List<SpriteRenderer>();
        SpriteRenderer earth, ringB, ringF, atmo, rim, band, bandGlow, claw, clawRing, clawWind, holeCore, holeGlow, holeRing, moon, sun, sunCore;
        float t, saveTimer, bandInner = -1, earthR = 120, camBase;
        SpriteRenderer atmoDash; Sprite thinRing; readonly SpriteRenderer[] tracks = new SpriteRenderer[5]; readonly Transform[] trackRoot = new Transform[5]; readonly SpriteRenderer[] trackDots = new SpriteRenderer[30]; readonly float[] dotPhase = new float[30];
        public bool aimOn, holdOn;
        bool castPending;
        public Vector2 aimPx;
        public static bool TestAim, TestHold;
        public static double PerfSim, PerfFx, PerfDraw, PerfUfx; public static int PerfFxN; static readonly System.Diagnostics.Stopwatch PerfSw = new System.Diagnostics.Stopwatch();   // ⏱ 렉 재기 (에디터 계측 · 09-26)
        public static Vector2 TestPx;

        // 도파민 사다리 (§5)
        public float hitStop, slowMo, flash, edgeGlow, bandLit, rimLit, shake, creditPulse, kessT, tallyPulse;
        public double runTally; SweepRun tallyRun;                         // 💰 「이번 판」 계산대 (시안 DbsvFEEy1K5ddbZsM61B2y)
        public string kessText;

        sealed class P
        {
            public readonly Transform tr;
            public readonly SpriteRenderer sr;
            public Vector3 v, a, b;
            public float age, life, size;
            public Color c;
            public int kind;

            public P(Transform parent)
            {
                var go = new GameObject("fx");
                tr = go.transform;
                tr.SetParent(parent);
                sr = go.AddComponent<SpriteRenderer>();
                sr.enabled = false;
            }
        }
        readonly List<P> fx = new List<P>();
        readonly Stack<P> pool = new Stack<P>();
        public class Pop { public Vector2 px; public string text, baseText; public Color c; public float age, size; public double val; public int n = 1; }
        // 📣 알림줄 — 특별한 일(황금 · 열쇠 · 운석 · 붕괴 …)은 맞은 자리가 아니라 왼쪽 가장자리에 한 줄 (09-26 정돈 2)
        public class Notice
        {
            public string text;
            public Color c;
            public float t;
            public int n = 1;
            internal int displayCount;
            internal float displayWidth;
            internal string displayText;
            internal GUIStyle displayStyle;
        }
        public readonly List<Notice> notices = new List<Notice>();
        public void Note(string text, Color c) => AddNotice(text,c);
        Notice AddNotice(string text, Color c)
        {
            foreach (var q in notices) if (q.text == text && q.t < 2f) { q.n++; q.t = 0; return q; }
            var note = new Notice { text = text, c = c };
            notices.Add(note);
            if (notices.Count > 4) notices.RemoveAt(0);
            return note;
        }
        public readonly List<Pop> pops = new List<Pop>();

        public static readonly Color Amber = new Color(0.95f, 0.76f, 0.31f), Amber2 = new Color(1f, 0.87f, 0.58f), Cyan = new Color(0.44f, 0.83f, 0.91f),
            Violet = new Color(0.71f, 0.61f, 1f), Red = new Color(0.89f, 0.35f, 0.29f), Green = new Color(0.44f, 0.81f, 0.59f), Ice = new Color(0.62f, 0.85f, 1f),
            Mag = new Color(0.88f, 0.48f, 0.88f), Orange = new Color(1f, 0.6f, 0.3f), Grey = new Color(0.7f, 0.73f, 0.78f);

        // ───────────────────────────────── 부팅

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (FindFirstObjectByType<SweepGame>() != null) return;
            new GameObject(Loc.T("== 궤도 청소부 rev17 ==")).AddComponent<SweepGame>();
        }

        void Awake()
        {
            TestAim = false; TestHold = false;                                // 시험 스위치는 Play 를 넘어 남는다 (정적) — 켜진 채 남으면 사장님 커서가 안 먹는다
            SweepHud.CastReq = false;
            autoMode = PlayerPrefs.GetInt("orbit.auto", 1) != 0;
            Application.targetFrameRate = 60;
            OrbitMusic.Ensure();                                             // 🎵 배경음 (09-25)
            if (!Application.isEditor)                                                  // 🖥 빌드는 전체 화면으로 시작 (09-24) — 창 모드 · 창 크기는 설정에서 (09-27, Alt+Enter 끔)
            {
                SweepHud.ApplyScreen();                                                 // 🖥 09-27 설정에 저장한 화면 · 창 크기로 (처음엔 전체 화면)
            }
            Load();
            PerspectiveOn = PlayerPrefs.GetInt("orbit.persp", 1) != 0;
            cam = Camera.main;
            if (cam == null) { var go = new GameObject("Main Camera"); go.tag = "MainCamera"; cam = go.AddComponent<Camera>(); }
            cam.orthographic = true; cam.orthographicSize = 6f; OrthoBase = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.012f, 0.02f, 0.04f);
            cam.transform.position = new Vector3(0, 0, -10);
            // World art uses a fixed 960x540 grid; HUD text renders at display resolution.
            EnsurePixRT();
            var pc = new GameObject("Present Camera").AddComponent<Camera>();
            pc.clearFlags = CameraClearFlags.SolidColor; pc.backgroundColor = Color.black; pc.cullingMask = 0; pc.depth = cam.depth + 1; pc.orthographic = true;
            if (FindFirstObjectByType<Light2D>() == null) { var l = new GameObject("Global Light 2D").AddComponent<Light2D>(); l.lightType = Light2D.LightType.Global; }
            // ✨ 블룸 — 빔 · 맞는 자리 · 블랙홀이 번져 빛난다 (09-24 사장님 참고 그림)
            {
                var cd = cam.GetUniversalAdditionalCameraData(); cd.renderPostProcessing = true;
                var prof = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
                var bl = prof.Add<Bloom>(true); bl.threshold.Override(0.82f); bl.intensity.Override(1.1f); bl.scatter.Override(0.72f); bl.clamp.Override(8f);
                var vol = new GameObject("Bloom Volume").AddComponent<UnityEngine.Rendering.Volume>(); vol.isGlobal = true; vol.priority = 10; vol.sharedProfile = prof;
            }

            disc = Ring(128, 0f); ring = Ring(128, 0.9f); pixel = Ring(8, 0f); glow = Glow(128); square = Square();
            junkArt = OrbitArt.Debris(); deadSat = OrbitArt.DeadSat(); wreck = OrbitArt.BigWreck(); droneArt = OrbitArt.Drone();

            Stars();
            moon = Make(disc, PxToWorld(790, 122), 0.6f, new Color(0.6f, 0.62f, 0.66f), 1);
            sun = Make(glow, PxToWorld(160, 500), 7.5f, new Color(1f, 0.86f, 0.6f, 0.18f), 0);     // 정지궤도 — 멀리 있는 태양
            sunCore = Make(disc, PxToWorld(160, 500), 0.5f, new Color(1f, 0.95f, 0.82f, 0.9f), 1);
            atmo = Make(glow, Vector3.zero, 3.4f, new Color(0.35f, 0.6f, 1f, 0.35f), 4);
            earth = Make(PlanetArt.Get(0), Vector3.zero, 2.4f, Color.white, 5);
            ringB = Make(PlanetArt.RingBack, Vector3.zero, 1f, Color.white, 4);      // 토성 고리 — 뒤 · 앞
            ringF = Make(PlanetArt.RingFront, Vector3.zero, 1f, Color.white, 6);
            rim = Make(ring, Vector3.zero, 2.5f, new Color(1f, 0.87f, 0.58f, 0), 6);
            band = Make(disc, Vector3.zero, 7f, new Color(1, 1, 1, 0.05f), 1);
            bandGlow = Make(ring, Vector3.zero, 7f, new Color(1f, 0.76f, 0.3f, 0), 2);
            // 🛰 궤도선 — 가는 타원 다섯 줄 + 선을 따라 도는 빛점 (09-24 사장님 「좀 더 궤도 같은 느낌」)
            thinRing = Ring(1024, 0.993f); bandGlow.sprite = thinRing;
            for (int k = 0; k < 5; k++) tracks[k] = Make(thinRing, Vector3.zero, 7f, new Color(1, 1, 1, 0), 2);
            for (int i = 0; i < trackDots.Length; i++) { trackDots[i] = Make(glow, Vector3.zero, 0.16f, new Color(1, 1, 1, 0), 3); dotPhase[i] = Random.value * 6.283f; }
            // ⋯ 11-22 사장님 「점선이 나은 듯 · 돌아가는 느낌」 — 궤도선 = 점선 (부모가 타원으로 누르고 자식이 돌아 점선이 궤도를 따라 흐름) · 대기 = 얇은 점선 테 · 빛점 = 네모 (bd9c9559)
            var dashRing = ShapeRing(1024, 0.993f, 1f, 1, 96); bandGlow.sprite = dashRing;
            for (int k = 0; k < 5; k++) { trackRoot[k] = new GameObject("Track" + k).transform; trackRoot[k].SetParent(transform, false); tracks[k].sprite = dashRing; tracks[k].transform.SetParent(trackRoot[k], false); tracks[k].transform.localPosition = Vector3.zero; tracks[k].transform.localScale = Vector3.one; }
            atmoDash = Make(ShapeRing(512, 0.70f, 0.712f, 1, 64), Vector3.zero, 3.4f, new Color(1, 1, 1, 0), 4);   // 대기 빛은 그대로 두고 위에 옅은 점선 테만 (빛을 빼면 행성 둘레가 검게 비어 반달 띠가 보였다)
            foreach (var d in trackDots) d.sprite = square;
            claw = Make(droneArt, Vector3.zero, 0.5f, Color.white, 70);
            shipView = Make(droneArt, Vector3.zero, 0.62f, new Color(1f, 0.9f, 0.7f), 72);            // 🚀 청소선 — 궤도 바깥에서 조준 쪽으로 (09-24)
            shipFlame = Make(glow, Vector3.zero, 0.5f, new Color(1f, 0.6f, 0.25f, 0.6f), 71);
            clawRing = Make(ring, Vector3.zero, 1.7f, new Color(1f, 0.76f, 0.3f, 0.8f), 69);
            clawWind = Make(disc, Vector3.zero, 0.18f, Amber2, 71);
            holeGlow = Make(glow, Vector3.zero, 1f, Violet, 66);
            holeCore = Make(disc, Vector3.zero, 0.4f, Color.black, 67);
            holeRing = Make(ring, Vector3.zero, 3f, new Color(0.71f, 0.61f, 1f, 0.25f), 65);

            gameObject.AddComponent<OrbitSfx>();
            hud = gameObject.AddComponent<SweepHud>();
            hud.game = this;
        }

        // ───────────────────────────────── 저장

        // 💾 09-29 저장 안전 — 깨진 저장을 만나면 말없이 새 게임으로 시작해, 다음 저장이 그걸 덮어써 진행이 사라졌다.
        //    켤 때 잘 불러온 저장은 「.good」 으로 복사해 두고, 불러오기가 실패하면 그걸로 되살린다. 깨진 것은 「.broken」 으로 남긴다.
        public string LoadNote;                                                  // 되살렸으면 조종실에 한 줄 (SweepHud 가 보인다)
        [System.Serializable] sealed class StateHeader { public int version; public int[] lv; }
        // JsonUtility creates empty Lists for missing fields; arrays preserve null so missing headers are rejected.
        [System.Serializable] sealed class MetaHeader { public int clone; public NewsItem[] news; public string[] flags; public PastCompany[] history; }
        void Load()
        {
            string js = PlayerPrefs.GetString(StateKey, ""), jm = PlayerPrefs.GetString(MetaKey, "");
            string gs = PlayerPrefs.GetString(StateKey + ".good", ""), gm = PlayerPrefs.GetString(MetaKey + ".good", "");
            bool missingWithBackup = js == "" && jm == "" && (gs != "" || gm != "");
            if (!missingWithBackup && TryLoad(js, jm, out sim))
            {
                if (!string.IsNullOrEmpty(js) || !string.IsNullOrEmpty(jm)) { PlayerPrefs.SetString(StateKey + ".good", js); PlayerPrefs.SetString(MetaKey + ".good", jm); PlayerPrefs.Save(); }
                return;
            }
            PlayerPrefs.SetString(StateKey + ".broken", js); PlayerPrefs.SetString(MetaKey + ".broken", jm);
            if ((gs != "" || gm != "") && TryLoad(gs, gm, out sim)) LoadNote = Loc.T("저장 파일 손상 — 마지막 정상 저장으로 복구");
            else { sim = new SweepSim(null, null); LoadNote = Loc.T("저장을 읽지 못해 새로 시작 — 손상된 저장은 따로 보관"); }
            PlayerPrefs.Save();
            Debug.LogWarning("[저장] " + LoadNote);
        }
        static bool TryLoad(string js, string jm, out SweepSim sim)
        {
            sim = null;
            try
            {
                if (string.IsNullOrEmpty(jm) && !string.IsNullOrEmpty(js)) throw new System.FormatException("Incomplete save pair");
                if (string.IsNullOrEmpty(js) && !string.IsNullOrEmpty(jm))   // 12-03 회사 저장만 없음 = 새 회사 시작(경력은 그대로) — 손상 아님
                {
                    var mh0 = JsonUtility.FromJson<MetaHeader>(jm);
                    if (mh0 != null && mh0.clone < 1 && jm.Contains("\"company\"")) { sim = new SweepSim(null, null); return true; }   // 12-04 옛 기록(청구서 시절 · 번호 칸 없음)은 새로 시작 · 손상 아님
                    if (mh0 == null || mh0.clone < 1 || mh0.news == null || mh0.flags == null || mh0.history == null) throw new System.FormatException("Missing meta");
                    var m0 = new SweepMeta(); JsonUtility.FromJsonOverwrite(jm, m0);
                    sim = new SweepSim(null, m0);
                    return sim.S != null && sim.M != null && sim.S.lv != null;
                }
                SweepState s = null; SweepMeta m = null;
                if (!string.IsNullOrEmpty(js))
                {
                    var sh = JsonUtility.FromJson<StateHeader>(js); var mh = JsonUtility.FromJson<MetaHeader>(jm);
                    if (sh != null && sh.version > 0 && sh.version < 35) { sim = new SweepSim(null, null); return true; }   // 12-04 구조 개편 · 옛 저장(청구서 시절)은 새로 시작 · 손상 아님
                    if (sh == null || sh.version <= 0 || sh.lv == null || sh.lv.Length == 0 || mh == null || mh.clone < 1 || mh.news == null || mh.flags == null || mh.history == null) throw new System.FormatException("Missing save header");
                    m = new SweepMeta(); JsonUtility.FromJsonOverwrite(jm, m);
                    s = new SweepState(); JsonUtility.FromJsonOverwrite(js, s);
                    SweepSaveValidation.Validate(s, m);
                }
                sim = new SweepSim(s, m);
                if (sim.S == null || sim.M == null || sim.S.lv == null) { sim = null; return false; }
                return true;
            }
            catch (System.Exception e) { Debug.LogWarning("[저장] 불러오기 실패 — " + e.Message); sim = null; return false; }
        }

        // 📝 09-26 사장님 「내 기준으로 청구서를 맞추자」 — 판이 끝날 때마다 한 줄
        // 🖱 09-29 「내가 클릭하는 횟수 기반으로 시뮬」 — 손 기록 칸을 더하고 빌드에서도 남긴다
        //    에디터: SalvageRun/playlog.tsv · 빌드: %USERPROFILE%/AppData/LocalLow/jooco/Orbit Sweeper/playlog.tsv
        public static string PlayLogPath => Application.isEditor ? Application.dataPath + "/../../playlog.tsv" : Application.persistentDataPath + "/playlog.tsv";
        const string PlayLogHead = "시각\t분\t복제\t출동\t남은출동\t최고행성\t방송중단\t주포\t돈\t벌이\t테이프\t궤도\t관문수\t관문체력\t트리%\t연쇄\t판초\t누름\t초당누름\t누른%\t관문초\t관문노림%\t배";
        void PlayLog()
        {
            try
            {
                var S = sim.S; var R = sim.CompletedRun ?? sim.R; var g = R?.launchGate;
                double h = 0, m = 0; for (int i = 0; i < SweepSim.NodeCount; i++) { var nd = SweepSim.Nodes[i]; if (nd.id.StartsWith("p_")) continue; h += System.Math.Min(S.lv[i], nd.max); m += nd.max; }
                string path = PlayLogPath;
                if (System.IO.File.Exists(path)) { string head; using (var rd = new System.IO.StreamReader(path)) head = rd.ReadLine(); if (head != PlayLogHead) System.IO.File.Move(path, path.Replace(".tsv", "_old_" + System.DateTime.Now.ToString("MMdd_HHmm") + ".tsv")); }   // 칸이 바뀌면 옛 기록은 따로 보관
                if (!System.IO.File.Exists(path)) System.IO.File.AppendAllText(path, PlayLogHead + "\n");
                double rt = R != null ? R.t : 0;
                string F(double v, string fmt) => v.ToString(fmt, System.Globalization.CultureInfo.InvariantCulture);
                System.IO.File.AppendAllText(path, System.DateTime.Now.ToString("MM-dd HH:mm") + "\t" + F(sim.M.playSeconds / 60, "0.0") + "\t" + sim.M.clone + "\t" + S.runs + "\t" + S.gateRuns + "\t" + sim.M.bestZone + "\t" + (S.dead ? 1 : 0) + "\t" + S.main + "\t" + System.Math.Round(S.cash) + "\t" + System.Math.Round(R != null ? R.Earned : 0) + "\t" + sim.M.tapes + "\t" + SweepSim.Orbits[R?.launchOrbit ?? S.orbit].name + "\t" + sim.ZoneOpen + "\t" + (g != null ? System.Math.Max(0, g.hp) + "/" + g.max : "-") + "\t" + F(m > 0 ? h / m * 100 : 0, "0") + "\t" + (R != null ? R.chainBest : 0)
                    + "\t" + F(rt, "0.0") + "\t" + (R != null ? R.presses : 0) + "\t" + F(rt > 0 ? R.presses / rt : 0, "0.00") + "\t" + F(rt > 0 ? R.heldT / rt * 100 : 0, "0") + "\t" + F(R != null ? R.gateT : 0, "0.0") + "\t" + F(R != null && R.gateT > 0 ? R.gateAimT / R.gateT * 100 : 0, "0") + "\t" + sim.Ship + "\n");

                // Keep the original TSV format so existing reports can still append.
                if (R == null) return;
                string detail = System.IO.Path.ChangeExtension(path,"detail.tsv");
                if (!System.IO.File.Exists(detail))
                    System.IO.File.WriteAllText(detail, "시각\t복제\t출동\t행성\t정산액\tAUTO초\t패턴시작\t저지\t실패\t보스피격\t보스연료손실\t환경연료손실\t보유스킬\n");
                var loadout = new System.Text.StringBuilder();
                for (int i=0; i<SweepSim.NodeCount; i++)
                {
                    if (S.lv[i]<=0) continue;
                    if (loadout.Length>0) loadout.Append(' ');
                    loadout.Append(SweepSim.Nodes[i].id).Append('=').Append(S.lv[i]);
                }
                var b = sim.Boss;
                System.IO.File.AppendAllText(detail, string.Join("\t", new object[] {
                    System.DateTime.Now.ToString("MM-dd HH:mm"),sim.M.clone,S.runs,SweepSim.Orbits[R.launchOrbit].name,
                    F(R.payout,"0"),F(R.autoSeconds,"0.0"),b.serial,b.successes,b.failures,b.hitsTaken,
                    F(R.lostToBoss,"0.0"),F(R.lostToHazards,"0.0"),loadout
                })+"\n");
            }
            catch (System.Exception e) { Debug.LogWarning("playlog " + e.Message); }
        }

        public void Save()
        {
            if (sim == null) return;
            PlayerPrefs.SetString(StateKey, JsonUtility.ToJson(sim.S));
            PlayerPrefs.SetString(MetaKey, JsonUtility.ToJson(sim.M));
            PlayerPrefs.Save();
        }

        /// <summary>엔딩 뒤 새 회사 — 기사 · 기록 · 지난 회사들은 남긴다 (§9-5)</summary>
        public void WipeAll()
        {
            PlayerPrefs.DeleteKey(StateKey); PlayerPrefs.DeleteKey(MetaKey);
            PlayerPrefs.DeleteKey(StateKey + ".good"); PlayerPrefs.DeleteKey(MetaKey + ".good");   // 💾 지운 진행이 「되살리기」로 돌아오지 않게
            PlayerPrefs.Save();
            sim = new SweepSim();
        }

        void OnApplicationQuit() { Save(); }
        // ⏸ 09-29 점검 — 창이 뒤에 있어도 판이 계속 흘렀다(설정: 뒤에서도 돌기). 빌드에서만: 창을 벗어나면 저장 · 소리 멈춤 · 출동 중이면 판도 멈춘다
        //    (에디터는 자동 시험이 뒤에서 돌아야 해서 그대로)
        void OnApplicationFocus(bool on) { if (Application.isEditor) return; AudioListener.pause = !on; if (!on) Save(); }
        bool BgPause => !Application.isEditor && !Application.isFocused && sim != null && sim.R != null && !sim.R.over;

        // ───────────────────────────────── 매 프레임

        bool externalFrameStep; // Capture drivers still need OnGUI and rendering callbacks.
        void Update()
        {
            if (sim == null) { Load(); return; }
            if (externalFrameStep) return;
            RunCursor();                                                        // 🖱 출동 중에만 창 안에 가두고 조준 커서 (09-29)
            if (BgPause) return;                                                // ⏸ 출동 중 창을 벗어나면 판이 멈춘다 (빌드만)
            float dt = Time.deltaTime;
            t += dt;
            // The boss introduction shares the flight clock's focus and pause gates.
            bool introducingBoss = hud != null && hud.BossArrivalActive;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (Application.isEditor && kb.f2Key.wasPressedThisFrame) timeScale = timeScale > 1f ? 1f : 3f;   // 🔧 3배속은 시험용 — 출시 빌드에선 안 된다
                if (kb.mKey.wasPressedThisFrame && OrbitSfx.I != null) OrbitSfx.I.ToggleMute();
            }
            ReadAim();
            ReadBossPointer();
            if (introducingBoss && !hud.settingsOpen) hud.AdvanceBossArrival(dt);
            if (hud != null && sim != null)
            {   // 🎵 지금 화면에 맞는 곡 — 로비 · 방 = 조종실, 출동 = 행성 따라 셋, 연체 = 긴장, 엔딩 = 빚 청산
                string mw;
                if (sim.M.won && !sim.M.awaitingSignOff) mw = "end";
                else if (!sim.R.over) mw = sim.M.endless || sim.Rank >= 6 ? "runC" : sim.Rank >= 3 ? "runB" : "runA";
                else mw = "cockpit";
                OrbitMusic.Want(mw);
                if (OrbitMusic.I != null) OrbitMusic.I.BroadcastLevel = hud.BroadcastLevel;
            }
            if (!sim.R.over)
            {
                if (sim.WeaponOwned(1)) sim.laserBarrel = SideTip(1);
                float sdt = dt * timeScale;
                if (introducingBoss || hud != null && (hud.launchT > 0 || hud.settingsOpen)) sdt = 0;
                else if (hitStop > 0) { hitStop -= dt; sdt = 0; }
                else if (slowMo > 0) { slowMo -= dt; sdt *= 0.4f; }
                int steps = Mathf.Max(1, Mathf.CeilToInt(sdt / 0.03f));
                PerfSw.Restart();
                if (sdt > 0) { for (int i = 0; i < steps; i++) sim.Tick(sdt / steps, aimPx.x, aimPx.y, aimOn, holdOn || castPending); castPending = false; }   // 히트스톱 중에 누른 것도 멈춤이 풀리면 열린다
            }
            else { sim.IdleTick(dt); castPending = false; }             // 조종실 창밖 — 궤도는 계속 돈다
            PerfSim = PerfSim * 0.9 + PerfSw.Elapsed.TotalMilliseconds * 0.1; PerfSw.Restart();
            UpdateWorldCamera(dt);
            HarpPrewarm(); Consume();                                         // 🏹 11-28 작살선 효과 그릇 미리 채움
            PerfFx = PerfFx * 0.9 + PerfSw.Elapsed.TotalMilliseconds * 0.1; PerfSw.Restart();
            DrawWorld();
            DrawJunk();
            DrawArrivalShade();
            DrawBossPatterns();
            DrawTools();
            DrawOrbs();                                                       // ⚡ 전격선 구체
            DrawMissiles();                                                   // 🚀 미사일선
            DrawSkyShots(dt); DrawSeqFx(dt);                                  // ☄ 궤도 포격 (SweepGameOrb.cs)
            PerfDraw = PerfDraw * 0.9 + PerfSw.Elapsed.TotalMilliseconds * 0.1; PerfSw.Restart();
            DrawAimTrail();
            DrawChargeGrid();
            DrawFallingDebris();
            DrawMineFence();
            UpdateFx(dt);
            DrawLaserSurfaceLighting();
            PerfUfx = PerfUfx * 0.9 + PerfSw.Elapsed.TotalMilliseconds * 0.1; PerfFxN = fx.Count;
            UpdateScreenFeedback(dt);
            saveTimer += dt;
            if (saveTimer > 5f) { saveTimer = 0; Save(); }
        }

        // Keep presentation decay shared with deterministic gameplay captures.
        void UpdateScreenFeedback(float dt)
        {
            dt = Mathf.Max(0, dt);
            creditPulse = Mathf.MoveTowards(creditPulse, 0, dt * 3f); tallyPulse = Mathf.MoveTowards(tallyPulse, 0, dt * 3f);
            shake = Mathf.MoveTowards(shake, 0, dt * 0.9f);
            flash = Mathf.MoveTowards(flash, 0, dt * 1.5f);
            edgeGlow = Mathf.MoveTowards(edgeGlow, 0, dt * 0.5f);
            bandLit = Mathf.MoveTowards(bandLit, 0, dt * 0.6f);
            rimLit = Mathf.MoveTowards(rimLit, 0, dt * 0.5f);
            kessT = Mathf.MoveTowards(kessT, 0, dt);
        }

        bool ignoringSkipPress;
        internal void IgnoreSkipPress() => ignoringSkipPress = true;

        void ReadAim()
        {
            SyncAutoUnlock();
            var mouse = Mouse.current;
            if (ignoringSkipPress && (mouse == null || !mouse.leftButton.isPressed || mouse.leftButton.wasReleasedThisFrame))
                ignoringSkipPress = false;
            aimOn = false; holdOn = false; autoAiming = false;
            var kb = Keyboard.current;
            if (kb != null && kb.aKey.wasPressedThisFrame && hud != null && !hud.Blocking) ToggleAuto();
            if (hud != null && !hud.Blocking && (SweepHud.CastReq || kb != null && kb.qKey.wasPressedThisFrame)) castPending = true;   // 블랙홀 스킬 (Q · 아래 칸) — 모달 뒤 요청은 버린다
            if (hud == null || hud.Blocking) castPending = false;
            SweepHud.CastReq = false;
            sim.SetAutoInput(autoMode, false);
            if (!sim.VolleyManual && sim.VolleyReady && hud != null && !hud.Blocking) sim.FireVolley();
            if ((SweepHud.VolleyReq || kb != null && kb.spaceKey.wasPressedThisFrame) && hud != null && !hud.Blocking) sim.FireVolley();
            SweepHud.VolleyReq = false;
            sim.ManualFire = hud != null && hud.manualFire; sim.FireHeld = false; sim.MouseHeld = false;   // 👆 수동 공격 — 아래에서 누르고 있으면 켠다
            if (TestAim && hud != null && !hud.Blocking) { aimPx = TestPx; aimOn = true; holdOn = TestHold; sim.FireHeld = true; sim.MouseHeld = TestHold; return; }   // 에디터 시험용 (MCP 자동 플레이)
            if (mouse == null || hud == null || hud.Blocking || (ignoringSkipPress && !autoMode)) return;
            Vector2 sp = mouse.position.ReadValue();
            hud.overAuto=hud.OverAutoAt(sp);
            bool inside = ViewRect.Contains(sp);
            if ((sp - lastMouse).sqrMagnitude > 4) { idleT = 0; lastMouse = sp; } else idleT += Time.deltaTime;
            // 🎯 자동 조준 — 사면 늘 스스로 잔해를 찾는다. 왼쪽 단추를 누르고 있을 때만 마우스로 직접 (사장님 「마우스 따라다니는데?」)
            bool manual = !ignoringSkipPress && inside && !hud.overSkill && !hud.overAuto && !hud.overVolley && mouse.leftButton.isPressed;
            sim.MouseHeld = manual;
            if (manual) sim.SetAutoInput(autoMode, true);
            if ((manual || !autoMode) && !sim.R.over) sim.R.idleT = 0;          // ★ 게으름 보너스 — 손을 대면 처음부터
            autoAiming = autoMode && !sim.R.over && !manual;
            sim.FireHeld = manual || autoAiming;
            if (manual && mouse.leftButton.wasPressedThisFrame) { autoPilot.Reset(); sim.PressFire(); }   // 👆 누르는 순간 한 방            // 수동이면 AUTO 칸이 있어도 누르고 있는 동안만 — 자동 · 수동을 그대로 비교하게 (09-26)
            if (autoAiming) { AutoAim(); sim.FireHeld = aimOn; autoAiming = aimOn; return; }
            if (!inside) return;
            Vector3 w = ScreenToWorld(sp);
            aimPx = WorldToPx(w);
            aimOn = true;
            if (hud.overSkill || hud.overAuto || hud.overVolley) aimOn = false;          // 스킬 칸 위 — 빔 자리는 그대로 둔다
            else if (mouse.leftButton.wasPressedThisFrame && !sim.R.over && sim.ClickShot(aimPx.x, aimPx.y)) { retKick = Mathf.Max(retKick, 1f); shake = Mathf.Max(shake, 0.04f); OrbitSfx.Play("clank", 0.5f, 0.02f, 0.1f); }   // 👆 수동 사격
        }

        Vector2 lastMouse; float idleT;
        readonly SweepAutoAim autoPilot = new SweepAutoAim();
        public bool autoAiming, autoMode;
        public static float ShakeMul = 1f, FlashMul = 1f;               // ⚙ 설정 — 흔들림 · 번쩍임
        float brokeWinT, brokeStopT; int brokeWinN;                                   // 💥 최근 0.25초 부서진 수 — 적을 때만 굵은 연출
        bool autoUnlockedLast;
        void SyncAutoUnlock()
        {
            bool unlocked = sim.AutoUnlocked;
            if (!unlocked) autoMode = false;
            else if (!autoUnlockedLast)
            {
                autoMode = PlayerPrefs.GetInt("orbit.auto", 1) != 0;
                if (!sim.M.flags.Contains("auto:unlocked"))
                {
                    sim.M.flags.Add("auto:unlocked");
                    hud?.Banner(Loc.En ? "AUTO purchased · watch your ship work" : "Auto 구매 완료 · 이제 청소선에 맡겨보세요", 1, 4f);
                    Save();
                }
            }
            autoUnlockedLast = unlocked;
        }
        public void ToggleAuto()
        {
            if (sim == null || !sim.AutoUnlocked) return;
            autoMode = !autoMode; autoPilot.Reset();
            PlayerPrefs.SetInt("orbit.auto", autoMode ? 1 : 0); PlayerPrefs.Save(); OrbitSfx.Play("tick", .7f);
        }
        void AutoAim()
        {
            double x=aimPx.x,y=aimPx.y;
            aimOn=autoPilot.Tick(sim, Time.deltaTime * timeScale, ref x, ref y);
            aimPx=new Vector2((float)x,(float)y);
        }

        // Stable world detail at every window size. Keep UI on its separate display-resolution layer.
        public const int WorldPixelWidth = 960, WorldPixelHeight = 540;
        public int PixW => WorldPixelWidth;
        public int PixH => WorldPixelHeight;
        public float PixS => ViewRect.width / WorldPixelWidth;
        /// <summary>Camera half-height in the fixed 16:9 world viewport. Other aspect ratios use presentation bars.</summary>
        public float OrthoBase = 6f; public static float NarrowK = 1f;
        /// <summary>🗺 11-13 잔해 그림 배율 — sim.JunkK 를 카메라처럼 부드럽게 따라간다 (맵이 넓어지면 잔해도 조금 커져 점이 되지 않게)</summary>
        public float JunkVis = 1f;
        RenderTexture pixRT;
        void EnsurePixRT()
        {
            if (pixRT != null && pixRT.width == PixW && pixRT.height == PixH)
            {
                if(!pixRT.IsCreated())pixRT.Create();
                cam.targetTexture=pixRT;
                return;
            }
            if (pixRT != null) { cam.targetTexture = null; pixRT.Release(); Destroy(pixRT); }
            pixRT = new RenderTexture(PixW, PixH, 24, RenderTextureFormat.ARGBHalf) { filterMode = FilterMode.Point, name = "PixelGrid" };
            cam.targetTexture = pixRT;
        }
        public static Rect PixelViewport(int screenWidth,int screenHeight)
        {
            float sw=Mathf.Max(1,screenWidth),sh=Mathf.Max(1,screenHeight);
            float scale=Mathf.Min(sw/WorldPixelWidth,sh/WorldPixelHeight);
            float w=WorldPixelWidth*scale,h=WorldPixelHeight*scale;
            return new Rect((sw-w)*.5f,(sh-h)*.5f,w,h);
        }
        public Rect ViewRect => PixelViewport(Screen.width,Screen.height);
        public Vector3 ScreenToWorld(Vector2 sp)                                           // 화면 좌표(아래가 0) → 월드 (도트 격자를 거쳐)
        {
            var v = ViewRect; return cam.ScreenToWorldPoint(new Vector3((sp.x - v.x) / v.width * PixW, (sp.y - v.y) / v.height * PixH, 10));
        }
        public Vector3 WorldToScreen(Vector3 w)                                            // 월드 → 화면 좌표(아래가 0)
        {
            var v = ViewRect; var p = cam.WorldToScreenPoint(w); return new Vector3(v.x + p.x / PixW * v.width, v.y + p.y / PixH * v.height, p.z);
        }
        void OnGUI()                                                                       // 도트 격자 그림을 화면에 — HUD(SweepHud.OnGUI) 보다 뒤에
        {
            GUI.depth = 100;
            if (Event.current.type == EventType.Layout) EnsurePixRT();                     // 창 크기가 바뀌면 격자도 다시
            if (Event.current.type == EventType.Repaint && pixRT != null) GUI.DrawTexture(ViewRect, pixRT, ScaleMode.StretchToFill, false);
        }

        public Vector3 PxToWorld(double x, double y) => new Vector3((float)(x - 480) / PxPerUnit, (float)(310 - y) / PxPerUnit, 0);
        public Vector2 WorldToPx(Vector3 w) => new Vector2(480 + w.x * PxPerUnit, 310 - w.y * PxPerUnit);
        public bool PerspectiveOn { get; private set; }
        public void SetPerspective(bool on) => PerspectiveOn = on;
        public float DepthAt(double y) => !PerspectiveOn || sim == null ? 1f : Mathf.Lerp(0.85f, 1.15f, Mathf.Clamp01((float)((y - SweepSim.EY) / (2 * sim.Bo * SweepSim.Tilt) + 0.5)));   // 임시값: 뒤 0.85~앞 1.15
        public float DepthAt(Vector3 w) => DepthAt(WorldToPx(w).y);

    }
}
