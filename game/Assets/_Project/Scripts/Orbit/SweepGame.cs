using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    /// <summary>
    /// 🔴 「궤도 청소부」 — 화면 · 입력 · 연출 · 저장. 규칙은 전부 Sim/SweepSim*.cs.
    /// 커서 = 조준점. Q 또는 아래 칸 = 블랙홀 스킬 — 3초 빨아들이고 모인 만큼 연쇄 폭발.
    /// </summary>
    public partial class SweepGame : MonoBehaviour
    {
        public static bool IsUiAudit
        {
            get
            {
#if UNITY_EDITOR
                return System.Environment.GetEnvironmentVariable("SALVAGE_UI_QA") == "1";
#else
                return false;
#endif
            }
        }
        /// <summary>📷 에디터 촬영(MapCapture) 중 — 사장님 저장을 건드리지 않는다 (Play 를 넘어 남게 SessionState · 빌드에선 늘 false)</summary>
        public static bool NoSave
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.SessionState.GetBool("salvage.nosave", false);
#else
                return false;
#endif
            }
        }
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
        readonly List<SpriteRenderer> cvViews = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> crackViews = new List<SpriteRenderer>(); readonly Dictionary<int, double> hitSeen = new Dictionary<int, double>();   // 💥 맞은 기록 (금 · 틱)
        readonly List<SpriteRenderer> weakViews = new List<SpriteRenderer>();   // 🎯 약점 점 · 🚚 호송대 금고 · 연료통 — 굵은 금색 · 초록 고리
        static Sprite thickRing;
        readonly List<SpriteRenderer> droneViews = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> cableViews = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> podViews = new List<SpriteRenderer>();
        SpriteRenderer shipView, shipFlame;
        readonly List<SpriteRenderer> mineViews = new List<SpriteRenderer>();
        SpriteRenderer earth, ringB, ringF, atmo, rim, band, bandGlow, claw, clawRing, clawWind, holeCore, holeGlow, holeRing, moon, sun, sunCore;
        float t, saveTimer, bandInner = -1, earthR = 120, camBase;
        Sprite thinRing; readonly SpriteRenderer[] tracks = new SpriteRenderer[5]; readonly Transform[] trackRoot = new Transform[5]; readonly SpriteRenderer[] trackDots = new SpriteRenderer[30]; readonly float[] dotPhase = new float[30];
        public bool aimOn, holdOn;
        bool castPending;
        public Vector2 aimPx;
        public static bool TestAim, TestHold, TestNoFire;   // TestNoFire — 무기 미리보기 촬영 때 주포는 쉼
        public static double PerfSim, PerfFx, PerfDraw, PerfUfx; public static int PerfFxN; static readonly System.Diagnostics.Stopwatch PerfSw = new System.Diagnostics.Stopwatch();   // ⏱ 렉 재기 (에디터 계측)
        public static Vector2 TestPx;

        // 도파민 사다리 (§5)
        public float punch, trackWave, flash, edgeGlow, bandLit, rimLit, shake, creditPulse, kessT, tallyPulse;
        public double runTally; SweepRun tallyRun; public double RunTallyNow => sim != null && sim.R == tallyRun ? runTally : 0;   // 이번 판 것만 (새 판 첫 돈 전엔 0)
        // 💰 「이번 판」 계산대 (시안 DbsvFEEy1K5ddbZsM61B2y)
        public string kessText;

        class P { public SpriteRenderer sr; public Vector3 v, a, b; public float age, life, size; public Color c; public int kind; }
        readonly List<P> fx = new List<P>();
        readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();
        public class Pop { public Vector2 px; public string text, baseText; public Color c; public float age, size; public double val; public int n = 1; }
        // 📣 알림줄 — 특별한 일(황금 · 열쇠 · 운석 · 붕괴 …)은 맞은 자리가 아니라 왼쪽 가장자리에 한 줄
        public class Notice { public string text; public Color c; public float t; public int n = 1; }
        public readonly List<Notice> notices = new List<Notice>();
        public void Note(string text, Color c)
        {
            foreach (var q in notices) if (q.text == text && q.t < 2f) { q.n++; q.t = 0; return; }
            notices.Add(new Notice { text = text, c = c });
            if (notices.Count > 4) notices.RemoveAt(0);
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
            TestAim = false; TestHold = false; TestNoFire = false;                                // 시험 스위치는 Play 를 넘어 남는다 (정적) — 켜진 채 남으면 사장님 커서가 안 먹는다
            SweepHud.CastReq = false;
            autoMode = PlayerPrefs.GetInt("orbit.auto", 0) != 0; // 저장한 AUTO 설정은 그대로 · 해금 검사는 따로
            Application.targetFrameRate = 60;
            OrbitMusic.Ensure();                                             // 🎵 배경음
            if (!Application.isEditor)                                                  // 🖥 빌드는 전체 화면으로 시작 — 창 모드 · 창 크기는 설정에서 (Alt+Enter 끔)
            {
                SweepHud.ApplyScreen();                                                 // 🖥 설정에 저장한 화면 · 창 크기로 (처음엔 전체 화면)
            }
            if (IsUiAudit) sim = new SweepSim(null,null,101); else Load();
            if (sim != null) { sim.CloseStocks(); Save(); }                   // 🚫 주식 없음 — 옛 저장의 주식 · 레버리지는 돈으로 환급
            cam = Camera.main;
            if (cam == null) { var go = new GameObject("Main Camera"); go.tag = "MainCamera"; cam = go.AddComponent<Camera>(); }
            cam.orthographic = true; cam.orthographicSize = 6f; OrthoBase = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.012f, 0.02f, 0.04f);
            cam.transform.position = new Vector3(0, 0, -10);
            // 🟦 640×360 도트 격자 — 게임 화면은 작은 그림에 그려 도트 그대로 키운다 (사장님 「픽셀 개수를 안 정해서 지저분」 09-24). 글자(HUD)는 화면 해상도 그대로
            EnsurePixRT();
            EnsureScreenFx();                                                 // 🖥 화면 효과
            var pc = new GameObject("Present Camera").AddComponent<Camera>();
            pc.clearFlags = CameraClearFlags.SolidColor; pc.backgroundColor = Color.black; pc.cullingMask = 0; pc.depth = cam.depth + 1; pc.orthographic = true;
            if (FindFirstObjectByType<Light2D>() == null) { var l = new GameObject("Global Light 2D").AddComponent<Light2D>(); l.lightType = Light2D.LightType.Global; }
            // ✨ 블룸 — 빔 · 맞는 자리 · 블랙홀이 번져 빛난다 (사장님 참고 그림 09-24)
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
            // 🛰 궤도선 — 가는 타원 다섯 줄 + 선을 따라 도는 빛점 (사장님 「좀 더 궤도 같은 느낌」 09-24)
            thinRing = Ring(1024, 0.993f); bandGlow.sprite = thinRing;
            for (int k = 0; k < 5; k++) tracks[k] = Make(thinRing, Vector3.zero, 7f, new Color(1, 1, 1, 0), 2);
            for (int i = 0; i < trackDots.Length; i++) { trackDots[i] = Make(glow, Vector3.zero, 0.16f, new Color(1, 1, 1, 0), 3); dotPhase[i] = Random.value * 6.283f; }
            // ⋯ 11-22 사장님 「점선이 나은 듯 · 돌아가는 느낌」 — 궤도선 = 점선 (부모가 타원으로 누르고 자식이 돌아 점선이 궤도를 따라 흐름) · 대기 = 얇은 점선 테 · 빛점 = 네모
            var dashRing = ShapeRing(1024, 0.993f, 1f, 1, 96); bandGlow.sprite = dashRing;
            for (int k = 0; k < 5; k++) { trackRoot[k] = new GameObject("Track" + k).transform; trackRoot[k].SetParent(transform, false); tracks[k].sprite = dashRing; tracks[k].transform.SetParent(trackRoot[k], false); tracks[k].transform.localPosition = Vector3.zero; tracks[k].transform.localScale = Vector3.one; }
            atmo.sprite = ShapeRing(512, 0.70f, 0.716f, 1, 64);
            foreach (var d in trackDots) d.sprite = square;
            claw = Make(droneArt, Vector3.zero, 0.5f, Color.white, 70);
            shipView = Make(droneArt, Vector3.zero, 0.62f, new Color(1f, 0.9f, 0.7f), 72);            // 🚀 청소선 — 궤도 바깥에서 조준 쪽으로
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

        // 💾 저장 안전 — 깨진 저장을 만나 말없이 새 게임으로 시작하면 다음 저장이 덮어써 진행이 사라진다.
        //    켤 때 잘 불러온 저장은 「.good」 으로 복사해 두고, 불러오기가 실패하면 그걸로 되살린다. 깨진 것은 「.broken」 으로 남긴다.
        public string LoadNote;                                                  // 되살렸으면 조종실에 한 줄 (SweepHud 가 보인다)
        void Load()
        {
            string js = PlayerPrefs.GetString(StateKey, ""), jm = PlayerPrefs.GetString(MetaKey, "");
            if (TryLoad(js, jm, out sim))
            {
                if (!string.IsNullOrEmpty(js) || !string.IsNullOrEmpty(jm)) { PlayerPrefs.SetString(StateKey + ".good", js); PlayerPrefs.SetString(MetaKey + ".good", jm); PlayerPrefs.Save(); }
                return;
            }
            PlayerPrefs.SetString(StateKey + ".broken", js); PlayerPrefs.SetString(MetaKey + ".broken", jm);
            string gs = PlayerPrefs.GetString(StateKey + ".good", ""), gm = PlayerPrefs.GetString(MetaKey + ".good", "");
            if ((gs != "" || gm != "") && TryLoad(gs, gm, out sim)) LoadNote = Loc.T("저장 파일 손상 · 마지막 정상 저장으로 복구");
            else { sim = new SweepSim(null, null); LoadNote = Loc.T("저장을 읽지 못해 새로 시작 · 손상된 저장은 따로 보관"); }
            PlayerPrefs.Save();
            Debug.LogWarning("[저장] " + LoadNote);
        }
        static bool TryLoad(string js, string jm, out SweepSim sim)
        {
            sim = null;
            try
            {
                SweepState s = null; SweepMeta m = null;
                if (!string.IsNullOrEmpty(jm)) { m = new SweepMeta(); JsonUtility.FromJsonOverwrite(jm, m); }
                if (!string.IsNullOrEmpty(js)) { s = new SweepState(); JsonUtility.FromJsonOverwrite(js, s); if (!js.Contains("\"mapV\"")) s.mapV = 0; if (!js.Contains("\"planetV\"")) s.planetV = 0; if (!js.Contains("\"billV\"")) s.billV = 0; if (!js.Contains("\"balV\"")) s.balV = 0; if (!js.Contains("\"shopV\"")) s.shopV = 0; }   // 🗺 옛 저장 — 궤도 확장 단계 옮기기
                sim = new SweepSim(s, m);
                if (sim.S == null || sim.M == null || sim.S.lv == null) { sim = null; return false; }
                return true;
            }
            catch (System.Exception e) { Debug.LogWarning("[저장] 불러오기 실패 — " + e.Message); sim = null; return false; }
        }

        // 📝 판이 끝날 때마다 한 줄 (사장님 「내 기준으로 청구서를 맞추자」 09-26)
        // 🖱 손 기록 칸 · 빌드에서도 남긴다 (사장님 「내가 클릭하는 횟수 기반으로 시뮬」 09-29)
        //    에디터: SalvageRun/playlog.tsv · 빌드: %USERPROFILE%/AppData/LocalLow/jooco/Orbit Sweeper/playlog.tsv
        public static string PlayLogPath => Application.isEditor ? Application.dataPath + "/../../playlog.tsv" : Application.persistentDataPath + "/playlog.tsv";
        const string PlayLogHead = "시각\t분\t회사\t판\t청구서\t금액\t기한\t연체\t돈\t벌이\t빚\t궤도\t관문수\t관문체력\t트리%\t연쇄\t판초\t누름\t초당누름\t누른%\t관문초\t관문노림%\t배\t행성판\t청구서납부\t항로구매\t스킬구매\t대출\t빚상환\t산칸\t가게\t복권\t주식매수\t주식매도\t도착궤도\t시작청구서\t각성횟수\t회복연료\t기타회복연료\t보급연료\t잔열연료\t시작구매가능\t시작최저값\t종료구매가능\t종료최저값\t관문시작HP\t관문종료HP\t성장버전\t주포벌이\t드론벌이\t폭발벌이";   // 📒 뒤 칸 = 이 판 앞에 쓴 돈 · 관문 · 벌이 갈래 (경제 밸런스)
        void PlayLog()
        {
            if (botWatch || IsUiAudit || NoSave) return;   // 🤖 봇 관전 판은 플레이 기록에 안 남긴다
            try
            {
                var S = sim.S; var R = sim.LastRun ?? sim.R;
                double h = 0, m = 0; for (int i = 0; i < SweepSim.NodeCount; i++) { var nd = SweepSim.Nodes[i]; if (nd.id.StartsWith("p_")) continue; h += System.Math.Min(S.lv[i], nd.max); m += nd.max; }
                string path = PlayLogPath;
                if (System.IO.File.Exists(path)) { string head; using (var rd = new System.IO.StreamReader(path)) head = rd.ReadLine(); if (head != PlayLogHead) System.IO.File.Move(path, path.Replace(".tsv", "_old_" + System.DateTime.Now.ToString("MMdd_HHmmss_fff") + ".tsv")); }   // 칸이 바뀌면 옛 기록은 따로 보관
                if (!System.IO.File.Exists(path)) System.IO.File.AppendAllText(path, PlayLogHead + "\n");
                double rt = R != null ? R.t : 0;
                var sp = sim.Spend; int runOrbit = R != null ? R.startOrbit : S.orbit; if (runOrbit != sp.lastOrbit) { sp.lastOrbit = runOrbit; sp.orbitRun = 0; } sp.orbitRun++;
                string F(double v, string fmt) => v.ToString(fmt, System.Globalization.CultureInfo.InvariantCulture);
                System.IO.File.AppendAllText(path, System.DateTime.Now.ToString("MM-dd HH:mm") + "\t" + F(sim.M.playSeconds / 60, "0.0") + "\t" + sim.M.company + "\t" + S.runs + "\t" + S.bill + "\t" + System.Math.Round(sim.BillAmount) + "\t" + S.billDue + "\t" + (S.overdue ? 1 : 0) + "\t" + System.Math.Round(S.cash) + "\t" + System.Math.Round(R != null ? R.Earned : 0) + "\t" + System.Math.Round(S.debt) + "\t" + SweepSim.Orbits[runOrbit].name + "\t" + sim.ZoneOpen + "\t" + (R != null && R.gateStartHp > 0 ? F(R.gateEndHp, "0") + "/" + F(R.gateStartHp, "0") : "-") + "\t" + F(m > 0 ? h / m * 100 : 0, "0") + "\t" + (R != null ? R.chainBest : 0)
                    + "\t" + F(rt, "0.0") + "\t" + (R != null ? R.presses : 0) + "\t" + F(rt > 0 ? R.presses / rt : 0, "0.00") + "\t" + F(rt > 0 ? R.heldT / rt * 100 : 0, "0") + "\t" + F(R != null ? R.gateT : 0, "0.0") + "\t" + F(R != null && R.gateT > 0 ? R.gateAimT / R.gateT * 100 : 0, "0") + "\t" + (R != null ? R.startShip : sim.Ship)
                    + "\t" + sp.orbitRun + "\t" + System.Math.Round(sp.bill) + "\t" + System.Math.Round(sp.route) + "\t" + System.Math.Round(sp.skill) + "\t" + System.Math.Round(sp.loan) + "\t" + System.Math.Round(sp.repay) + "\t" + string.Join(";", sp.bought)
                    + "\t" + System.Math.Round(sp.shop) + "\t" + System.Math.Round(sp.luck) + "\t" + System.Math.Round(sp.stockBuy) + "\t" + System.Math.Round(sp.stockSell)
                    + "\t" + SweepSim.Orbits[S.orbit].name + "\t" + (R != null ? R.startBill : S.bill)
                    + "\t" + (R != null ? R.awakenCount : 0) + "\t" + F(R != null ? R.fuelRecovered : 0, "0.00")
                    + "\t" + F(R != null ? R.fuelBy[0] : 0, "0.00") + "\t" + F(R != null ? R.fuelBy[1] : 0, "0.00") + "\t" + F(R != null ? R.fuelBy[2] : 0, "0.00")
                    + "\t" + (R != null ? R.affordableStart : 0) + "\t" + F(R != null ? R.cheapestStart : 0, "0")
                    + "\t" + (R != null ? R.affordableEnd : 0) + "\t" + F(R != null ? R.cheapestEnd : 0, "0")
                    + "\t" + F(R != null ? R.gateStartHp : 0, "0") + "\t" + F(R != null ? R.gateEndHp : 0, "0") + "\t" + SweepSim.ProgressionVersion + "\t" + F(R != null ? R.earnClaw : 0, "0") + "\t" + F(R != null ? R.earnDrone : 0, "0") + "\t" + F(R != null ? R.earnBlast : 0, "0") + "\n");
                sp.bill = sp.route = sp.skill = sp.loan = sp.repay = sp.shop = sp.luck = sp.stockBuy = sp.stockSell = 0; sp.bought.Clear();
            }
            catch (System.Exception e) { Debug.LogWarning("playlog " + e.Message); }
        }

        /// <summary>📍 진행 기록 — 이정표가 늘었을 때만 milestones.tsv 를 통째로 다시 쓴다 (저장할 때 · 구매 · 파산 뒤 바로 꺼도 남게)</summary>
        int msWritten = -1;
        void MilestonesTsv()
        {
            if (sim.M.milestones == null || sim.M.milestones.Count == msWritten) return;
            msWritten = sim.M.milestones.Count;
            try
            {   // 📍 저장된 이정표에서 통째로 다시 쓴다 (다시 켜도 겹치지 않고 · 쓰다 실패해도 다음 판에 채워짐)
                var sb = new System.Text.StringBuilder("이정표\t분\t회사\t판\n");
                if (sim.M.milestones != null) foreach (var ms in sim.M.milestones) sb.Append(ms.key).Append('\t').Append(ms.minutes.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append('\t').Append(ms.company).Append('\t').Append(ms.run).Append('\n');
                System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(PlayLogPath), "milestones.tsv"), sb.ToString());
            }
            catch (System.Exception e) { Debug.LogWarning("milestones " + e.Message); }
        }

        public void Save()
        {
            if (sim == null || botWatch || IsUiAudit || NoSave) return;   // 🤖 봇 관전 중엔 저장 안 함 · 📷 촬영 중
            FlushEconomyLog();
            PlayerPrefs.SetString(StateKey, JsonUtility.ToJson(sim.S));
            PlayerPrefs.SetString(MetaKey, JsonUtility.ToJson(sim.M));
            PlayerPrefs.Save();
            MilestonesTsv();
        }

        /// <summary>엔딩 뒤 새 회사 — 기사 · 기록 · 지난 회사들은 남긴다 (§9-5)</summary>
        public void NewGame(bool keepRecords)
        {
            var old = sim.M;
            var m = new SweepMeta();
            if (keepRecords)
            {
                m.news = old.news; m.history = old.history; m.bestChain = old.bestChain; m.bestPack = old.bestPack; m.scoops = old.scoops;
                foreach (var f in old.flags) if (f.StartsWith("n:")) m.flags.Add(f);
                m.company = old.company + 1;
                m.legend = old.legend; m.bestDepth = old.bestDepth;               // ★ 전설 경력 · 무한 궤도 최고 층은 남는다
            }
            sim = new SweepSim(null, m); if (hud != null) hud.DlgReset();
            if (keepRecords) sim.S.keys += m.legend;                             // ★ 하나당 처음 열쇠 +1
            Save();
        }

        public void WipeAll()
        {
            PlayerPrefs.DeleteKey(StateKey); PlayerPrefs.DeleteKey(MetaKey);
            PlayerPrefs.DeleteKey(StateKey + ".good"); PlayerPrefs.DeleteKey(MetaKey + ".good");   // 💾 지운 진행이 「되살리기」로 돌아오지 않게
            PlayerPrefs.Save();
            sim = new SweepSim(); if (hud != null) hud.DlgReset();
        }

        void OnApplicationQuit() { Save(); }
        // ⏸ 빌드에서만: 창을 벗어나면 저장 · 소리 멈춤 · 출동 중이면 판도 멈춘다 (설정이 뒤에서도 돌기라 그대로면 판이 흐른다)
        //    (에디터는 자동 시험이 뒤에서 돌아야 해서 그대로)
        void OnApplicationFocus(bool on) { if (Application.isEditor) return; AudioListener.pause = !on; if (!on) Save(); }
        bool BgPause => !Application.isEditor && !Application.isFocused && sim != null && sim.R != null && !sim.R.over;

        // ───────────────────────────────── 매 프레임

        static Sprite vaultBigPx;
        void LateUpdate() { if (hud != null) hud.ActorsWorld(); }   // 🥞 지나가는 배 · 방어막을 세계 층에
        void Update()
        {
            if (sim == null) { Load(); return; }
            RunCursor();                                                        // 🖱 출동 중에만 창 안에 가두고 조준 커서
            if (BgPause) return;                                                // ⏸ 출동 중 창을 벗어나면 판이 멈춘다 (빌드만)
            float dt = Time.deltaTime;
            t += dt;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (Application.isEditor && kb.f2Key.wasPressedThisFrame) timeScale = timeScale > 1f ? 1f : 3f;   // 🔧 3배속은 시험용 — 출시 빌드에선 안 된다
                if (kb.mKey.wasPressedThisFrame && OrbitSfx.I != null) OrbitSfx.I.ToggleMute();
                BotWatchKeys(kb);   // 🤖 봇 관전 (Ctrl+Shift+B)
            }
            ReadAim();
            BotWatchStep(dt);   // 🤖 봇 관전 — 판 사이 자동
            if (hud != null && sim != null)
            {   // 🎵 지금 화면에 맞는 곡 — 로비 · 방 = 조종실, 출동 = 행성 따라 셋, 연체 = 긴장, 엔딩 = 빚 청산
                string mw;
                if (sim.M.won) mw = "end";
                else if (!sim.R.over) mw = sim.M.endless || sim.Rank >= SweepSim.RankOf(SweepSim.OUranus) ? "runC" : sim.Rank >= SweepSim.RankOf(SweepSim.OBelt) ? "runB" : "runA";   // 천왕성부터 · 소행성대부터
                else mw = !hud.lobby && sim.S.overdue && !sim.M.cleanReady ? "due" : "cockpit";
                OrbitMusic.Want(mw);
            }
            PerfSw.Restart();                                                   // ⏱ 조종실(IdleTick)에서도 여기서 잰다 — 렌더 · vsync 대기가 simMs 로 잡히지 않게
            if (!sim.R.over)
            {
                float sdt = dt * timeScale;
                if (hud != null && hud.launchT > 0) sdt = 0;                   // 🚀 출발 연출 중 — 판은 아직
                // ⏯ 연출용 멈칫(히트스톱) · 슬로모션 없음 — 남는 멈춤은 무전 · 대화와 창 벗어났을 때뿐 (번쩍임 · 흔들림은 그대로 · 사장님 10-10)
                int steps = Mathf.Max(1, Mathf.CeilToInt(sdt / 0.03f));
                if (sdt > 0) { for (int i = 0; i < steps; i++) sim.Tick(sdt / steps, aimPx.x, aimPx.y, aimOn, holdOn || castPending); castPending = false; }   // 히트스톱 중에 누른 것도 멈춤이 풀리면 열린다
            }
            else { sim.IdleTick(dt); castPending = false; }             // 조종실 창밖 — 궤도는 계속 돈다
            PerfSim = PerfSim * 0.9 + PerfSw.Elapsed.TotalMilliseconds * 0.1; PerfSw.Restart();
            Consume();
            PerfFx = PerfFx * 0.9 + PerfSw.Elapsed.TotalMilliseconds * 0.1; PerfSw.Restart();
            LegTick(dt);                                                      // 🚀 항해 연출 — 다음 행성으로 가는 중인지
            DrawWorld();
            DrawJunk();
            DrawTools();
            DrawOrbs();                                                       // ⚡ 전격선 구체
            DrawMissiles();                                                   // 🚀 미사일선
            DrawLaserShip(dt);
            DrawSkyShots(dt); DrawLashes(dt); DrawSeqFx(dt);                                 // ☄ 궤도 포격 · ⚡ 전자 채찍
            DrawHolos(dt);                                                    // 🛰 홀로 포대
            DrawStrange(dt);                                                  // 🌌 웜홀 · 시간 정지장 · 초신성 씨앗 (SweepGameFxStrange.cs) · 🔴 레이저선 — 충전 · 빔
            PerfDraw = PerfDraw * 0.9 + PerfSw.Elapsed.TotalMilliseconds * 0.1; PerfSw.Restart();
            UpdateFx(dt);
            PerfUfx = PerfUfx * 0.9 + PerfSw.Elapsed.TotalMilliseconds * 0.1; PerfFxN = fx.Count;
            creditPulse = Mathf.MoveTowards(creditPulse, 0, dt * 3f); tallyPulse = Mathf.MoveTowards(tallyPulse, 0, dt * 3f);
            shake = Mathf.MoveTowards(shake, 0, dt * 0.9f);
            flash = Mathf.MoveTowards(flash, 0, dt * 1.5f);
            edgeGlow = Mathf.MoveTowards(edgeGlow, 0, dt * 0.5f);
            bandLit = Mathf.MoveTowards(bandLit, 0, dt * 0.6f);
            trackWave = Mathf.MoveTowards(trackWave, 0, dt * 1.6f); punch = Mathf.MoveTowards(punch, 0, dt * 4f);
            rimLit = Mathf.MoveTowards(rimLit, 0, dt * 0.5f);
            kessT = Mathf.MoveTowards(kessT, 0, dt);
            // 조종실에선 카메라가 물러나 지구가 창 가운데 오게 (창 = SweepHud.Win)
            bool cockpit = hud != null && hud.CockpitView;
            // 출동 중엔 궤도 띠가 화면에 차도록 당긴다 (사장님 「좀 더 확대」) — 띠가 넓어지면 그만큼 물러난다
            // 📷 확장을 산 뒤 첫 출동 — 이전 크기에서 시작해 1.2초 동안 천천히 물러나며 넓어진 궤도를 보여 준다
            bool inRun = !cockpit && !sim.R.over;
            if (inRun && !wasInRun)
            {
                double wn = sim.Widen;   // 🗺 폭 값 그대로 비교 (단계가 잘게 나뉜다)
                if (lastWiden > 0 && wn > lastWiden + 1e-6) TestWidenReveal(lastWiden);
                lastWiden = wn;
            }
            wasInRun = inRun; widenRevealT = Mathf.Max(0, widenRevealT - dt);
            float wantSize = cockpit ? 9.6f * SweepHud.RefH / 600f : (float)sim.ViewHalf;   // 📐 조종실 창밖은 창틀(600 그림)과 같은 비율로 ·  아래 계기판 몫만큼 물린다 (sim.ViewHalf 와 같은 식)
            OrthoBase = Mathf.Lerp(OrthoBase, wantSize, 1 - Mathf.Exp(-dt * (widenRevealT > 0 ? 1.6f : 5f)));
            JunkVis = Mathf.Lerp(JunkVis, (float)sim.RadK, 1 - Mathf.Exp(-dt * (widenRevealT > 0 ? 1.6f : 5f)));   // 🗺 잔해 그림도 카메라와 같이 천천히 (판정은 sim 이 바로)
            NarrowK = Mathf.Max(1f, SweepHud.MinAspect / Mathf.Max(0.1f, (float)Screen.width / Mathf.Max(1, Screen.height)));   // 📐 16:9보다 좁으면 (16:10 · 4:3 · 5:4) 화면 글자처럼 16:9 폭이 다 들어가게 넓게 본다 — 위아래는 띠
            cam.orthographicSize = OrthoBase * NarrowK * (1 - 0.03f * punch * punch) * (1 - warpZoom);   // 🚀 항해 중 살짝 당김 · 고비에 0.25초 살짝 당김 — 카메라만 (sim 시간 그대로) · 커서 아래 세계 좌표가 같이 움직여 조준은 안 어긋난다
            float camY = cockpit ? -180f / SweepHud.RefH * OrthoBase : -0.1f * OrthoBase;   // 📐 조종실은 지구가 600 기준 y210 (가운데로 내린 창 안 같은 자리) ·  출동 중엔 궤도가 계기판 위로
            camBase = Mathf.Lerp(camBase, camY, 1 - Mathf.Exp(-dt * 5f));
            float camX = hud != null ? -hud.CockpitDx * 2f * OrthoBase / SweepHud.RefH : 0f;   // 옆 방으로 밀리면 창밖도 같이
            cam.transform.position = new Vector3(camX, camBase, -10) + (Vector3)(Random.insideUnitCircle * shake * ShakeMul);
            foreach (var bp in bgParts) bp.sr.transform.position = new Vector3(bp.at.x + camX * bp.par, bp.at.y + camBase * bp.par, 0);   // 멀리 있는 것은 카메라를 거의 따라온다
            if (bgView != null)
            {
                float bh = OrthoBase * NarrowK * 2f, bw = bh * cam.aspect; var bs = bgView.sprite.bounds.size;
                bgView.transform.position = new Vector3(camX * 0.9f, camBase * 0.9f, 0);        // 살짝 느리게 — 멀리 있는 느낌
                bgView.transform.localScale = Vector3.one * Mathf.Max(bw / bs.x, bh / bs.y) * 1.12f;
            }
            saveTimer += dt;
            if (saveTimer > 5f) { saveTimer = 0; Save(); }
        }

        /// <summary>⏩ 돌려 보기를 한 번에 끝낸다 (누르면 건너뛰기)</summary>
        void ReadAim()
        {
            var mouse = Mouse.current;
            aimOn = false; holdOn = false;
            var kb = Keyboard.current;
            if (SweepHud.CastReq || (kb != null && kb.qKey.wasPressedThisFrame && hud != null && !hud.Blocking)) castPending = true;   // 블랙홀 스킬 (Q · 아래 칸) — 커서가 창 밖이어도
            SweepHud.CastReq = false;
            sim.VolleyManual = !autoMode || AutoOwned;                          // 🚀 전탄 발사 — 사람은 우클릭 · 단추, 시험용 자동만 차면 바로 · 자동 조종 칸 AUTO 도 우클릭으로 직접 (사장님 「AUTO 에서 전탄 발사는 자동 ㄴ」 11-07)
            if (autoMode && !AutoOwned && sim.VolleyReady) sim.FireVolley();
            bool volleyBtn = SweepHud.VolleyReq && hud != null && !hud.Blocking; SweepHud.VolleyReq = false;   // 🖱 우클릭 = 커서 자리 · 단추 = 마지막 놀이판 커서 자리 (아래) · Space 아님
            if (!AutoOwned && !botWatch) autoMode = false;                     // 🤖 자동 조종 칸이 없으면 늘 꺼짐 (봇 관전은 예외)
            else if (kb != null && kb.vKey.wasPressedThisFrame && hud != null && !hud.Blocking && !sim.R.over) { ToggleAuto(); hud.AutoPop(); }   // 🤖 V — AUTO 켜고 끄기
            sim.ManualFire = hud != null && hud.manualFire; sim.FireHeld = false; sim.MouseHeld = false; sim.LzAuto = false;   // 👆 수동 공격 — 아래에서 누르고 있으면 켠다
            if (TestAim && hud != null && !hud.Blocking) { aimPx = TestPx; aimOn = true; holdOn = TestHold; sim.FireHeld = !TestNoFire; sim.MouseHeld = TestHold; return; }   // 에디터 시험용 (MCP 자동 플레이)
            if (mouse == null || hud == null || hud.Blocking) return;
            Vector2 sp = mouse.position.ReadValue();
            bool inside = !(sp.x < 0 || sp.y < 0 || sp.x > Screen.width || sp.y > Screen.height);
            if ((sp - lastMouse).sqrMagnitude > 4) { idleT = 0; lastMouse = sp; } else idleT += Time.deltaTime;
            bool overHud = hud.overSkill || hud.overAuto || hud.overVolley;
            Vector2 curPx = aimPx; if (inside) { Vector3 cw = ScreenToWorld(sp); curPx = new Vector2(480 + cw.x * PxPerUnit, 310 - cw.y * PxPerUnit); if (!overHud) { playPx = curPx; playPxOk = true; } }
            if (!sim.R.over && (volleyBtn || inside && mouse.rightButton.wasPressedThisFrame)) VolleyAt(volleyBtn || overHud ? (playPxOk ? playPx : new Vector2((float)sim.R.ax, (float)sim.R.ay)) : curPx);   // 🚀 전탄 착탄 지정
            // 🎯 자동 조준 — 사면 늘 스스로 잔해를 찾는다. 왼쪽 단추를 누르고 있을 때만 마우스로 직접 (사장님 「마우스 따라다니는데?」)
            bool manual = inside && !hud.overSkill && !hud.overAuto && !hud.overVolley && mouse.leftButton.isPressed;
            if ((manual || !autoMode) && !sim.R.over) sim.R.idleT = 0;          // ★ 게으름 보너스 — 손을 대면 처음부터
            autoAiming = autoMode && !sim.R.over && !manual;
            sim.FireHeld = manual || autoAiming && (!hud.manualFire || AutoOwned || botWatch); sim.MouseHeld = manual;   // 🤖 자동 조종 칸이 있으면 AUTO 일 때 스스로 쏜다
            if (manual && mouse.leftButton.wasPressedThisFrame) sim.PressFire();   // 👆 누르는 순간 한 방 · 수동이면 AUTO 칸이 있어도 누르고 있는 동안만 — 자동 · 수동을 그대로 비교하게
            if (autoAiming) { AutoAim(3); return; }
            if (!inside) return;
            Vector3 w = ScreenToWorld(sp);
            aimPx = new Vector2(480 + w.x * PxPerUnit, 310 - w.y * PxPerUnit);   // PxToWorld 의 역변환 — 카메라 위치는 빼지 않는다 (빼면 조준 · 착탄이 커서보다 위로 간다)
            aimOn = true;
            if (autoMode && manual && mouse.leftButton.wasPressedThisFrame) { var mj = sim.MarkAt(aimPx.x, aimPx.y); if (mj != null) { pilot.Order(sim, mj.x, mj.y); MarkFx(mj); } else pilot.Order(sim, aimPx.x, aimPx.y); }   // 🖱 AUTO 중 좌클릭 = 표식 (누르고 있으면 그대로 수동 조준)
            if (hud.overSkill || hud.overAuto || hud.overVolley) aimOn = false;          // 스킬 칸 위 — 빔 자리는 그대로 둔다
            else if (mouse.leftButton.wasPressedThisFrame && !sim.R.over && sim.ClickShot(aimPx.x, aimPx.y)) { retKick = Mathf.Max(retKick, 1f); shake = Mathf.Max(shake, 0.04f); OrbitSfx.Play("clank", 0.5f, 0.02f, 0.1f); }   // 👆 수동 사격
        }

        Vector2 lastMouse; float idleT;
        Vector2 playPx; bool playPxOk;                                         // 🖱 마지막으로 놀이판 위에 있던 커서 (시뮬 px) — 전탄 단추를 누르면 그 자리로
        /// <summary>🚀 전탄 착탄 지정 — 커서 자리 원 안으로 (안 찼으면 아무 일 없음)</summary>
        void VolleyAt(Vector2 px)
        {
            if (!sim.FireVolley(px.x, px.y)) return;
            retKick = Mathf.Max(retKick, 1f);
        }
        /// <summary>🖱 표식이 붙는 순간 — 노란 고리가 조여 들고 짧은 소리</summary>
        void MarkFx(Junk j)
        {
            var at = PxToWorld(j.x, j.y); float r = (float)(SweepSim.Rad(j) + 26) / PxPerUnit;
            Add(ring, at, 0.1f, new Color(1f, 0.85f, 0.3f, 0.95f), 5, 0.25f, r * 2.2f);   // kind 5 = 0.1 에서 grow 까지 퍼지는 고리
            Add(glow, at, r * 1.4f, new Color(1f, 0.85f, 0.3f, 0.35f), 7, 0.15f);
            OrbitSfx.Play("tick", 0.6f, 1.6f, 0.05f);
        }
        readonly SweepPilot pilot = new SweepPilot();
        public bool autoAiming, autoMode;
        public static float ShakeMul = 1f, FlashMul = 1f;
        float brokeWinT; int brokeWinN;
        public bool AutoOwned => sim != null && sim.Lv("q_auto") > 0;
        public void ToggleAuto() { autoMode = !autoMode; PlayerPrefs.SetInt("orbit.auto", autoMode ? 1 : 0); PlayerPrefs.Save(); OrbitSfx.Play("tick", 0.7f); }
        void AutoAim(int al)
        {
            pilot.Aim(sim, Time.deltaTime * timeScale, out double x, out double y);
            aimPx = new Vector2((float)x, (float)y); aimOn = true;
        }

        // 🟦 도트 격자 — 모니터 높이를 정수로 나눠 약 540줄 (1080p = 960×540 ×2 · 1600 = 853×533 ×3). 띠 없이 도트가 고르다 (사장님 「픽셀 수를 좀 늘리자」 09-24)
        public int PixW = 960, PixH = 540, PixS = 2;
        /// <summary>📐 카메라 기준 크기 — 16:10 이상 화면의 세로 반폭. 좁은 화면(4:3)은 실제 카메라가 NarrowK 배 넓다.
        /// 효과 · 포대 · 계기판은 이 기준으로 그린다 (화면 글자 칸 960×600 과 맞게)</summary>
        public float OrthoBase = 6f; public static float NarrowK = 1f;
        public void TestWidenReveal(double fromWiden) { OrthoBase = (float)sim.ViewHalfAt(fromWiden); JunkVis = (float)System.Math.Pow(System.Math.Max(1, sim.ViewHalfAt(fromWiden) / sim.ViewHalfAt(1)), SweepSim.RadPow); widenRevealT = 1.4f; }   // 에디터 시험용 · 확장 뒤 첫 출동 — 넓어짐 연출 (스킬 미리보기 촬영)
        bool wasInRun; double lastWiden = -1; float widenRevealT;   // 📷 확장 뒤 첫 출동 연출
        /// <summary>🗺 잔해 그림 배율 — sim.RadK 를 카메라처럼 부드럽게 따라간다 (맵이 넓어지면 잔해도 조금 커져 점이 되지 않게)</summary>
        public float JunkVis = 1f;
        /// <summary>🗺 화면 고정 크기로 그리던 효과는 이 값(폭 1 일 때 카메라 크기)으로 월드에 묶는다 (사장님 「맵이 커지면 화면에서 보이는 공격도 작아져야」 11-13)</summary>
        public float ViewBase => sim != null ? (float)sim.ViewHalfAt(1) : 6f;
        /// <summary>🗺 숫자 팝업 글자 배율 — 맵이 넓어지면 같이 작아지되 0.7배 아래로는 안 줄인다 (작은 맵에선 그대로)</summary>
        public float PopK => Mathf.Clamp(ViewBase / Mathf.Max(0.1f, OrthoBase), 0.7f, 1f);
        RenderTexture pixRT;
        void EnsurePixRT()
        {
            int sw = Mathf.Max(1, Screen.width), sh = Mathf.Max(1, Screen.height);
            int s = Mathf.Max(1, Mathf.RoundToInt(sh / 540f)), w = Mathf.Max(1, sw / s), h = Mathf.Max(1, sh / s);
            if (pixRT != null && w == PixW && h == PixH && s == PixS) return;
            PixW = w; PixH = h; PixS = s;
            if (pixRT != null) { cam.targetTexture = null; pixRT.Release(); Destroy(pixRT); }
            pixRT = new RenderTexture(PixW, PixH, 24, RenderTextureFormat.ARGBHalf) { filterMode = FilterMode.Point, name = "PixelGrid" };
            cam.targetTexture = pixRT;
        }
        public Rect ViewRect { get { float w = PixW * PixS, h = PixH * PixS; return new Rect((Screen.width - w) / 2, (Screen.height - h) / 2, w, h); } }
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

    }
}
