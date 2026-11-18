using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🎬 11-18 G 장치 연출 손질 (GPT 점검) — 화면만 · Sim 이 내는 이벤트를 읽는다
    //    블랙홀: 터지기 직전 짧은 고요 · 터진 뒤 회수 총액 한 번 · 범위 고리 = PullR
    //    호송대: 금고마다 뜨던 글 → 「호송 총액」 하나 · 2개 이상이면 강조
    //    자석 펄스: 다른 Ring(k 2) 과 구별 — 자석만 조여드는 그림 + 안으로 빨려 드는 점 · 나머지 k 2 는 퍼지는 옅은 고리
    //    기뢰 울타리: 새 기뢰가 자리 잡아 울타리가 이어지는 순간 짧은 빛줄
    public partial class SweepGame
    {
        // ───────── 블랙홀
        public const float HoleQuietLen = 0.15f;
        /// <summary>터지기 직전인가 (남은 시간 0.15초 안) — 소리 · 빛을 줄인다</summary>
        bool HoleQuiet(SweepRun R) => R.holding && sim.HoleDurNow - R.holdT <= HoleQuietLen && sim.HoleDurNow - R.holdT > 0;
        readonly List<(float x, float y, double v, float t)> holeCoins = new List<(float, float, double, float)>();
        double holeSum; float holeEnd = -1, holeR; Vector2 holeAt;
        void HoleCoin(SwEvent e)
        {
            if (e.k % 10 != 2 || e.v <= 0) return;
            float now = Time.time;
            if (holeEnd > 0 && now <= holeEnd && ((Vector2)new Vector2((float)e.x, (float)e.y) - holeAt).sqrMagnitude <= holeR * holeR) { holeSum += e.v; return; }   // 터진 뒤 폭발로 번 것
            holeCoins.Add(((float)e.x, (float)e.y, e.v, now));
            if (holeCoins.Count > 400) holeCoins.RemoveRange(0, 200);
        }
        void HoleReleased(SwEvent e)
        {
            OrbitSfx.QuietUntil = -1; float now = Time.time; holeAt = new Vector2((float)e.x, (float)e.y); holeSum = 0;
            foreach (var c in holeCoins) if (now - c.t < 0.1f && Mathf.Abs(c.x - holeAt.x) <= 12 && Mathf.Abs(c.y - holeAt.y) <= 12) holeSum += c.v;   // 삼킨 것 (가운데 ±8 에서 깨진다)
            holeCoins.Clear();
            holeR = (float)sim.PullR; holeEnd = now + 0.35f;                     // 바로 뒤 폭발로 번 것까지 0.35초 모은다
        }
        void HoleTallyTick()
        {
            if (holeEnd < 0 || Time.time < holeEnd) return;
            holeEnd = -1;
            if (holeSum < 1) return;
            PopAt(holeAt.x, holeAt.y - 46, Loc.T("회수 +") + KNum.Fmt(holeSum), new Color(0.82f, 0.72f, 1f), 18 + Mathf.Min(8, Mathf.Log10((float)holeSum + 1) * 1.5f));   // 작은 회수도 한 번은
            OrbitSfx.Play("coin", 0.5f, 0.05f, 0f);
        }

        // ───────── 호송대
        public int DbgConvoyPops, DbgConvoyNotes;   // 촬영 기록용
        Sprite holeThinRing; Sprite ThinRing => holeThinRing != null ? holeThinRing : holeThinRing = Ring(512, 0.986f);   // 블랙홀 범위 고리 — 반경이 커도 선은 가늘게
        Vector2 lastCoinAt; double lastCoinV; double convoySum; int convoyN; float convoyAt = -1; Vector2 convoyPos;
        void ConvoyCoin(SwEvent e) { lastCoinAt = new Vector2((float)e.x, (float)e.y); lastCoinV = e.v; }
        /// <summary>호송 금고 글이면 삼키고 합계에 더한다 (true = 글을 띄우지 않음)</summary>
        bool ConvoyPop(SwEvent e)
        {
            if (e.text == null || !e.text.StartsWith(Loc.T("호송 금고 +"))) return false;
            double v = Mathf.Abs(lastCoinAt.x - (float)e.x) < 1f && Mathf.Abs(lastCoinAt.y - (float)e.y - 14) < 1f ? lastCoinV : 0;   // 같은 금고가 막 낸 돈 (Pay 다음에 글)
            DbgConvoyPops++; convoySum += v; convoyN++; convoyAt = Time.time; convoyPos = new Vector2((float)e.x, (float)e.y);
            Burst(PxToWorld(e.x, e.y + 14), new Color(1f, 0.5f, 0.85f), 4, 2.5f);
            return true;
        }
        void ConvoyTick()
        {
            if (convoyAt < 0 || Time.time - convoyAt < 1.2f) return;           // 마지막 금고 뒤 1.2초 — 호송대가 다 지나갔다
            convoyAt = -1;
            if (convoyN <= 0) return;
            var pink = new Color(1f, 0.5f, 0.85f); DbgConvoyNotes++;
            Note(Loc.T("호송 총액 +") + KNum.Fmt(convoySum) + (convoyN >= 2 ? " · " + string.Format(Loc.T("금고 {0}개"), convoyN) : ""), pink);
            if (convoyN >= 2)
            {   // 둘 이상 — 마지막 자리에 큰 숫자 · 반짝 · 소리 한 번
                PopAt(convoyPos.x, convoyPos.y - 40, "+" + KNum.Fmt(convoySum), pink, 22);
                Add(glow, PxToWorld(convoyPos.x, convoyPos.y), 0.9f, new Color(1f, 0.55f, 0.85f, 0.7f), 7, 0.3f);
                OrbitSfx.Play("unit", 0.8f);
            }
            convoySum = 0; convoyN = 0;
        }

        // ───────── 자석 펄스 구별 — 자석 발동(Proc 7) 바로 뒤 같은 자리 Ring 만 자석
        Vector2 magProcAt = new Vector2(-9999, 0); int magProcFrame = -9;
        void MagProcSeen(SwEvent e) { if ((int)e.v == 7) { magProcAt = new Vector2((float)e.x, (float)e.y); magProcFrame = Time.frameCount; } }
        bool RingIsMag(SwEvent e)
        {
            if (Time.frameCount - magProcFrame > 1 || Mathf.Abs(magProcAt.x - (float)e.x) > 1f) return false;
            float dy = (float)e.y - magProcAt.y;
            return Mathf.Abs(dy) < 1f || Mathf.Abs(dy - 20) < 1f || Mathf.Abs(dy - 26) < 1f;
        }
        /// <summary>자석 — 조여드는 보라 고리(픽셀랩) + 테두리에서 가운데로 빨려 드는 점 열둘</summary>
        void MagFx(Vector3 at, float rw)
        {
            var mf = OrbitFxArt.Magnet; var mg = Make(mf[0], at, rw * 2 / 0.75f, Color.white, 58); frameFx.Add(new FrameFx { sr = mg, f = mf, fps = 22 });
            var c = new Color(0.78f, 0.66f, 1f, 0.95f);
            if (!(hud != null && hud.reduceMotion) && fx.Count < 1500)
                for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6 + Random.value * 0.3f; var o = new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * rw; var p = Add(pixel, at + o, 0.07f, c, 6, 0.3f); p.v = -o / 0.3f; }
            Add(glow, at, rw * 0.5f, new Color(0.7f, 0.55f, 1f, 0.5f), 7, 0.35f);
        }
        /// <summary>그 밖의 k 2 — 각성 · 드론 신호 · 공명 등: 퍼지는 옅은 금빛 고리 하나</summary>
        void SoftRing(Vector3 at, float rw) { Add(ring, at, rw * 2, new Color(1f, 0.9f, 0.65f, 0.55f), 5, 0.35f); }

        // ───────── 기뢰 울타리 — 새 기뢰가 자리 잡는 순간 이웃과 이어지는 빛줄
        readonly HashSet<Blast> mineArmed = new HashSet<Blast>();
        void MineFenceTick(SweepRun R)
        {
            if (R.over || R.mines.Count == 0) { mineArmed.Clear(); return; }
            bool awk = sim.Lv("w_mine_a") > 0;
            for (int i = 0; i < R.mines.Count; i++)
            {
                var m = R.mines[i]; if (m.t > 0 || mineArmed.Contains(m)) continue;
                mineArmed.Add(m);
                if (!awk) continue;
                bool linked = false;
                foreach (int j in new[] { i - 1, i + 1 })
                {
                    if (j < 0 || j >= R.mines.Count) continue;
                    var a = PxToWorld(m.x, m.y); var b = PxToWorld(R.mines[j].x, R.mines[j].y);
                    var bm = Add(pixel, a, 0.05f, new Color(1f, 0.85f, 0.85f, 1f), 8, 0.28f); bm.a = a; bm.b = b; bm.size = 0.11f;
                    Add(glow, b, 0.3f, new Color(1f, 0.45f, 0.5f, 0.7f), 7, 0.25f);
                    linked = true;
                }
                if (linked) { Add(glow, PxToWorld(m.x, m.y), 0.4f, new Color(1f, 0.5f, 0.55f, 0.8f), 7, 0.25f); OrbitSfx.PlayPitch("tick", 0.35f, 1.7f); }
            }
            if (mineArmed.Count > 64) mineArmed.RemoveWhere(x => !R.mines.Contains(x));
        }
    }
}
