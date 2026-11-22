using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 보급 상자 (가게 진열대 자리 · 장비 화면 「보급 상자」) — 1 · 5 · 10회 · 상인 특가 1회 · 천장 게이지
    //    뽑으면 화물 봉인 해제 (눌림 → 흔들림 → 틈 벌어짐 · 꺾쇠 · 틈 선 = 최고 등급 예고) → 카드 뒷면이 올라와 깔림 → 눌러 한 장씩 · 모두 열기 (무작위 순서 · 왼쪽 위부터 · 영웅 · 전설은 무지개 꺾쇠 뒤 뒤집힘)
    //    판 드롭 · 관문 첫 돌파 · 할부 완납 장비도 같은 카드로 (보관함에 새 번호가 생기면) · 보조 칸이 열리면 셋 중 하나
    public partial class SweepHud
    {
        List<GearItem> gdItems; float[] gdOpenAt; float gdT0, gdAllNext; bool gdBox, gdAll; string gdTitle;
        int gSeenMax = -1; SweepSim gSeenSim; SweepState gSeenS; int gChoiceHover = -1; bool starterMainUp, gStorageAfterChoice;
        readonly HashSet<int> gResultShown = new HashSet<int>();
        bool GRewardPending { get { if (sim?.S.gear == null) return false; foreach (var it in sim.S.gear) if (it.id > gSeenMax && !gResultShown.Contains(it.id)) return true; foreach (var it in sim.S.gearInbox) if (it.id > gSeenMax && !gResultShown.Contains(it.id)) return true; return false; } }
        bool ChoiceUp => sim.S.gearChoices != null && sim.S.gearChoices.Count > 0 && sim.R.over && flow >= 2 && !sim.M.careerOpen && !sim.M.won && gdItems == null && !GRewardPending && !BillUp && !OfferUp && !loanOpen && !newsOpen && !settingsOpen;
        bool StarterMainVisible => starterMainUp && sim.S.hired && !hireOpen;
        public bool GearOverlayUp => sim != null && (gdItems != null || ChoiceUp || StarterMainVisible);
        int GMaxId() { int m = 0; foreach (var it in sim.S.gear) m = Mathf.Max(m, it.id); foreach (var it in sim.S.gearInbox) m = Mathf.Max(m, it.id); return m; }
        // 「화물 봉인 해제」 (11-22 GPT 설계) — 눌림 0.15 · 흔들림 ~0.55 · 틈 벌어짐 ~0.85 · 뒷면 올라옴 ~1.55 · 뒤집기 0.14 (영웅 · 전설은 직전 0.30 무지개 꺾쇠)
        const float GFlipDur = 0.14f, GLegWait = 0.30f, GAllGap = 0.045f, GDealGap = 0.06f, GRiseDur = 0.16f;
        static float GTraceDur(int r) => r == 3 ? 0.6f : r == 2 ? 0.45f : 0.4f;
        float GDealDur(int r) => GFlipDur + (r >= 1 ? GTraceDur(r) : 0.06f);   // 뒤집기 + 테 한 바퀴 (이게 끝나야 단추)
        float GBoxHintAt => reduceMotion ? 0.1f : 0.15f;
        float GBoxOpenAt => reduceMotion ? 0.25f : 0.55f;
        float GBoxCardsAt => reduceMotion ? 0.4f : 0.85f;
        float GBoxEndAt => reduceMotion ? 0.6f : 1.25f;
        static readonly Color[] GHintCol = { new Color(0.62f, 0.67f, 0.74f), new Color(0.333f, 0.78f, 0.871f), new Color(0.651f, 0.353f, 0.831f), new Color(0.91f, 0.71f, 0.275f) };   // 등급색 (일반 회색 · 희귀 #55C7DE · 영웅 #A65AD4 · 전설 #E8B546) · 상자 예고는 회색 · 무지개 둘뿐 (11-22)
        int gdBoxSfx; int[] gdSfx;   // 상자 소리 비트 (1 누름 · 2 흔들림 · 4 열림 · 8 무지개) · 카드마다 비트 (1 안착 · 2 뒤집기 · 4 등급 공개)
        readonly List<int> gdFxI = new List<int>(); readonly List<Rect> gdFxR = new List<Rect>(), gdFxD = new List<Rect>();   // 이번 프레임 공개 연출 중인 카드 (번호 · 제자리 · 그린 자리)
        static readonly System.Random gdShuf = new System.Random();   // 깔리는 순서 섞기 — 화면 전용 (게임 난수 · 결과는 그대로)

        void GDealStart(List<GearItem> items, string title, bool box)
        {
            if (items == null || items.Count == 0) return;
            var l = new List<GearItem>(items); for (int i = l.Count - 1; i > 0; i--) { int j = gdShuf.Next(i + 1); var tmp = l[i]; l[i] = l[j]; l[j] = tmp; }   // 등급 순 정렬 대신 무작위 (11-22 사장님)
            gdItems = l; gdOpenAt = new float[l.Count]; gdSfx = new int[l.Count]; for (int i = 0; i < l.Count; i++) gdOpenAt[i] = -1;
            gdT0 = Time.unscaledTime; gdBox = box; gdAll = false; gdTitle = title; gdBoxSfx = 0;   // 움직임 줄이기여도 상자는 짧게 (흔들림 · 튐만 뺌)
        }
        float GDealStartT => gdT0 + (gdBox ? GBoxCardsAt : 0.2f);
        void GOpenCard(int i)
        {
            if (gdItems == null || i < 0 || i >= gdItems.Count || gdOpenAt[i] >= 0) return;
            var it = gdItems[i]; gdOpenAt[i] = Time.unscaledTime + (it.rarity >= 2 ? GLegWait : 0);   // 영웅 · 전설은 0.30초 뒤 뒤집힘 (그동안 무지개 꺾쇠가 들어옴 · 둘이 같게)
        }   // 소리는 GDealDraw 에서 (card_flip = 실제로 뒤집히는 순간 · reveal_* = 앞면이 보이는 순간)
        bool GDealAllOpen { get { if (gdItems == null) return true; foreach (var t in gdOpenAt) if (t < 0) return false; return true; } }
        /// <summary>다 열렸고 뒤집기 연출도 끝남 · 마지막 금 카드가 열리기 전에 「보관함으로」 가 먼저 떴다 (11-22)</summary>
        bool GDealSettled { get { if (!GDealAllOpen) return false; if (gdItems == null) return true; float now = Time.unscaledTime; for (int i = 0; i < gdItems.Count; i++) if (now - gdOpenAt[i] < GDealDur(gdItems[i].rarity)) return false; return true; } }
        int gNewIdx, gNewTot;   // 새 장비 카드 순서 「1/2」 (한 장씩 이어 뜸)
        void GDealClose()
        {
            int tab = gdItems != null && gdItems.Count > 0 ? gdItems[0].kind < SweepSim.GearSubFirst ? 0 : gdItems[0].kind < SweepSim.GearPartFirst ? 1 : gdItems[0].kind - SweepSim.GearPartFirst + 2 : gearTab;
            gdItems = null; gdAll = false;
            gearTab = tab;
            if (GRewardPending) return;
            if (sim.S.gearChoices.Count > 0) { gStorageAfterChoice = true; return; }
            GOpenStorage();
        }
        void GOpenStorage() { if (flow != 3) GoFlow(3); GearOpenWin(gearTab); gearMode = 0; }
        void GOverlayKey()
        {
            if (gdItems != null)
            {
                if (Time.unscaledTime < GDealStartT) { gdBox = false; gdT0 = Time.unscaledTime - 0.2f; return; }
                if (!GDealAllOpen) { if (!gdAll) GOpenAllStart(); } else GDealClose();
            }
        }
        void GOpenAllStart() { gdAll = true; gdAllNext = Time.unscaledTime + GAllGap * 0.5f; }   // 왼쪽 위부터 0.045초 간격 차례로 (깔린 순서가 무작위)
        int GNextClosed() { if (gdItems == null) return -1; for (int i = 0; i < gdOpenAt.Length; i++) if (gdOpenAt[i] < 0) return i; return -1; }

        /// <summary>새 장비 감시 — 보관함 · 대기함에 처음 보는 번호가 생기면 카드로 보여 줌 (판 드롭 · 관문 첫 돌파 · 할부 완납). 상자 · 합성 · 고르기는 그 자리에서 번호를 올려 겹치지 않게</summary>
        void GearWatch()
        {
            if (sim == null || sim.S.gear == null) return;
            if (gSeenSim != sim || gSeenS != sim.S) { gSeenSim = sim; gSeenS = sim.S; gSeenMax = GMaxId(); gResultShown.Clear(); if (resultGearDrop != null) gResultShown.Add(resultGearDrop.id); return; }
            if (!sim.R.over || flow < 2 || flow == 1 || sim.M.careerOpen || sim.M.won || gdItems != null || starterMainUp || OfferUp || BillUp || loanOpen || newsOpen || settingsOpen || dlgId != null) return;
            int m = GMaxId(); if (m <= gSeenMax) return;   // 기준은 회사(S)마다 새로 — 파산하면 번호가 1부터라 새 장비 카드를 건너뛰었다 (11-21)
            GearItem next = null;
            foreach (var it in sim.S.gear) if (it.id > gSeenMax && !gResultShown.Contains(it.id) && (next == null || it.id < next.id)) next = it;
            foreach (var it in sim.S.gearInbox) if (it.id > gSeenMax && !gResultShown.Contains(it.id) && (next == null || it.id < next.id)) next = it;
            gSeenMax = next?.id ?? m;
            if (next != null)
            {   // 둘 이상 이어 뜨면 순서를 보임 · 파란 장비 뒤 설명 없이 보라 장비로 바뀌었다 (11-22)
                int rem = 0;
                foreach (var it in sim.S.gear) if (it.id > next.id && !gResultShown.Contains(it.id)) rem++;
                foreach (var it in sim.S.gearInbox) if (it.id > next.id && !gResultShown.Contains(it.id)) rem++;
                if (gNewIdx >= gNewTot || gNewIdx + 1 + rem != gNewTot) { gNewIdx = 1; gNewTot = 1 + rem; } else gNewIdx++;   // 이어지는 줄이 아니면 새로 셈
                string tt = gNewTot > 1 ? Loc.T("새 장비") + "  " + gNewIdx + "/" + gNewTot : Loc.T("새 장비");
                GDealStart(new List<GearItem> { next }, tt, false); OrbitSfx.Play("supply", 0.7f);
            }
        }
        void GearOverlay()
        {
            if (sim == null) return;
            SkStyles();
            var goM = PushY(Cy0);                                             // 📐 주포 선택 · 상자 개봉 · 보조 칸 고르기는 600 기준 — 세로 가운데로 (덮개는 -Cy0 부터)
            if (StarterMainVisible) GStarterMainDraw();
            else if (gdItems != null) GDealDraw();
            else if (ChoiceUp) GChoiceDraw();
            GUI.matrix = goM;
        }

        /// <summary>뽑기 · 개봉 화면 뒤 — 위아래 여백(oy)까지 짙게 덮는다</summary>
        void GachaShade() { GUI.color = new Color(0.016f, 0.024f, 0.045f, 0.95f); GUI.DrawTexture(new Rect(-4, -oy - 4 - Cy0, vw + 8, RefH + oy * 2 + 8), white); GUI.color = Color.white; }
        void GStarterMainDraw()
        {
            var ev = Event.current; float cx = ox + 480, cw = 236, ch = 312, gap = 26;
            GachaShade();
            Lbl(new Rect(cx - 400, 40, 800, 36), "<size=26><b>" + Col(HGold, Loc.T("주포 선택")) + "</b></size>", skC);   // 셋 중 하나 고르는 화면인지 · 고르면 바로 출동 (11-22)
            Lbl(new Rect(cx - 400, 78, 800, 24), "<size=16>" + Col(HInk, Loc.T("하나 선택") + " · " + Loc.T("바로 출동")) + "</size>", skC);
            for (int i = 0; i < 3; i++)
            {
                var it = new GearItem { kind = i, rarity = 0, level = 1 };
                var r = new Rect(cx - (3 * cw + 2 * gap) / 2 + i * (cw + gap), 140, cw, ch);
                bool hov = r.Contains(Mp); if (hov) { r.y -= 6; Frame(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), SkGold, 2); }
                GStarterCard(r, it);
                if (Bt(r, GUIContent.none, GUIStyle.none) && sim.GearChooseStarterMain(i))
                {
                    sim.M.flags.Add("gear:starter"); starterMainUp = false; OrbitSfx.Play("buy", 0.9f); GSave(); Go(); return;
                }
            }
        }

        void GStarterCard(Rect r, GearItem it)
        {
            SkRect(r, SkPanel, RarCol[it.rarity], 2);
            Lbl(new Rect(r.x + 16, r.y + 21, r.width - 32, 30), Fit("<b>" + Col(HInk, GName(it)) + "</b>", 20, r.width - 32, skC, 12), skC);
            float iconSize = 130, iconY = r.y + 71;
            SkFill(new Rect(r.center.x - 71, iconY - 6, 142, 142), new Color(0.03f, 0.045f, 0.08f, 0.94f));
            Frame(new Rect(r.center.x - 71, iconY - 6, 142, 142), RarCol[it.rarity], 1);
            GIconAt(new Rect(r.center.x - iconSize / 2, iconY, iconSize, iconSize), it);
            Lbl(new Rect(r.x + 20, r.y + 220, r.width - 40, 28), Fit(Col(HDim, Loc.T("위력")) + "  <b>" + Col(RarHex(it.rarity), GPowNum(it)) + "</b>", 17, r.width - 40, skC, 11), skC);
            string[] traits = { Loc.T("관통 · 묵직한 한 발"), Loc.T("연쇄 번개"), Loc.T("추적 · 폭발 범위") };
            var b = new Rect(r.x + 20, r.yMax - 50, r.width - 40, 30);
            Lbl(b, Fit(Col(HInk, traits[it.kind]), 16, b.width, skC, 11), skC);
        }

        // ───────────────────────── 카드 뒷면
        void GBack(Rect r, int rar, float a, bool hov)
        {
            // 그림 대신 코드 — 짙은 남색 + 얇은 회로선 · 픽셀 점 + 꺾쇠. 모든 카드 같은 중립 뒷면 (등급 미리 안 보임 11-22 사장님)
            //    영웅 · 전설만 테 · 꺾쇠가 은은한 무지개로 흐름 (둘은 똑같이 보임)
            var c0 = GUI.color; float now = Time.unscaledTime;
            CardShadow(r, a);
            GUI.color = new Color(0.035f, 0.05f, 0.095f, a); GUI.DrawTexture(r, white);
            if (r.width < 6) { GUI.color = c0; return; }   // 뒤집히며 얇아질 때
            var rc = new Color(0.55f, 0.65f, 0.8f); const float lv = 0.6f;   // 중립 회청색 하나
            bool rain = rar >= 2; float ph = GRainPhase;
            Color LC(float u, float v, float al) => rain ? GRainCol(u * 0.6f + v * 0.4f - ph, al * 1.7f, 0.6f) : new Color(rc.r, rc.g, rc.b, al);   // 영웅 이상 = 회로선도 무지개로 물듦 (11-22 한 단계 밝게)
            float X(float u) => Mathf.Round(r.x + r.width * u);
            float Y(float v) => Mathf.Round(r.y + r.height * v);
            float px = r.width >= 120 ? 2 : 1;
            void H(float u0, float u1, float v) { GUI.color = LC(u0, v, 0.32f * lv * a); GUI.DrawTexture(new Rect(X(u0), Y(v), X(u1) - X(u0), 1), white); }
            void V(float u, float v0, float v1) { GUI.color = LC(u, v0, 0.32f * lv * a); GUI.DrawTexture(new Rect(X(u), Y(v0), 1, Y(v1) - Y(v0)), white); }
            void P(float u, float v) { GUI.color = LC(u, v, 0.75f * lv * a); GUI.DrawTexture(new Rect(X(u) - px / 2, Y(v) - px / 2, px + 1, px + 1), white); }
            // 가운데 칩 + 사방으로 뻗는 회로선
            float cu0 = 0.36f, cu1 = 0.64f, cv0 = 0.395f, cv1 = 1 - cv0;   // 높이 비는 고정 (뒤집힐 때 폭만 줄어도 칩 모양 유지)
            Frame(new Rect(X(cu0), Y(cv0), X(cu1) - X(cu0), Y(cv1) - Y(cv0)), new Color(rc.r, rc.g, rc.b, 0.6f * lv * a), 1);
            H(0.14f, cu0, 0.42f); V(0.14f, 0.18f, 0.42f); P(0.14f, 0.18f);
            H(cu1, 0.86f, 0.58f); V(0.86f, 0.58f, 0.82f); P(0.86f, 0.82f);
            V(0.44f, 0.1f, cv0); P(0.44f, 0.1f); V(0.56f, cv1, 0.9f); P(0.56f, 0.9f);
            H(0.22f, cu0, 0.56f); P(0.22f, 0.56f); H(cu1, 0.78f, 0.44f); P(0.78f, 0.44f);
            H(0.56f, 0.8f, 0.24f); V(0.56f, 0.24f, cv0); P(0.8f, 0.24f); H(0.2f, 0.44f, 0.76f); V(0.44f, cv1, 0.76f); P(0.2f, 0.76f);
            // 테 · 꺾쇠 — 앞면과 같은 얇은 말 (1px)
            float len = Mathf.Min(GBracketLen(r), r.width * 0.45f);
            var rb = new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2);
            if (rain)
            {   // 영웅 · 전설 = 같은 무지개 · 10장 중에서도 한눈에 (11-22 검수: 가늘고 어두워 안 보였다)
                float per = 2 * (r.width + r.height);
                GRainLine(r, 0, per, 2, a, 0.72f);   // 나머지 테 2px (GPT 재검수: 1px 은 일반 카드와 안 갈렸다 · 11-22 화면 전체로 보면 어둡다 → 채도 0.58→0.72 · 알파 0.85→1)
                GRainLine(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), 0, 2 * (r.width + r.height + 12), 1, 0.4f * a, 0.72f);   // 바깥 1px 둘째 테 (띠처럼 두껍게 보임)
                if (reduceMotion) GRainLine(r, 0, per, 2, a, 0.6f); else GRainBand(r, (now / 2f % 1f) * per, per * 0.28f, 3, a);   // 밝은 띠 조각 (둘레 28%) 한 바퀴 2초
                GRainBrackets(rb, len, 2, a, 0.72f);
                GRainSparks(r, a);   // 2~3초마다 테 위 네모 픽셀 2~3개 반짝
            }
            else { Frame(r, new Color(rc.r, rc.g, rc.b, 0.32f * a), 1); Brackets(rb, new Color(rc.r, rc.g, rc.b, 0.78f * a), len, 1); }
            if (!reduceMotion)
            {   // 빛 줄 — 가는 사선 한 줄이 비스듬히 지나감 (모든 카드 같음)
                const float cyc = 3.2f; float k = (now % cyc) / cyc;
                if (k < 0.5f)
                {
                    GUI.BeginGroup(r);
                    float bx = Mathf.Lerp(-r.height * 0.35f, r.width + 4, k / 0.5f);
                    GUI.color = new Color(1, 1, 1, 0.16f * a);
                    for (float yy = 0; yy < r.height; yy += 2) GUI.DrawTexture(new Rect(Mathf.Round(bx + (r.height - yy) * 0.35f), yy, 1, 2), white);
                    GUI.EndGroup();
                }
            }
            if (hov) Frame(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(1, 1, 1, 0.75f * a), 1);
            GUI.color = c0;
        }

        // ───────────────────────── 화물 봉인 해제 (상자)
        /// <summary>상자 — 픽셀 상자(box_closed 를 뚜껑 · 몸통 둘로 잘라 씀) + 청사진 꺾쇠 4 · 잠금 표시 · 뚜껑 틈 1px 선. 원 · 둥근 빛 그림 없음 (11-22)</summary>
        void GBoxDraw(float t, int best, float cx)
        {
            var tex = GTex("box_closed"); bool rm = reduceMotion;
            float S = 208, tH = GBoxHintAt, tO = GBoxOpenAt, tC = GBoxCardsAt, tE = GBoxEndAt;
            float E(float q) { q = Mathf.Clamp01(q); return 1 - (1 - q) * (1 - q); }
            // 움직임 — 눌림 4px → 좌우 2px 3번 → 열린 뒤 어둡게 8px 내려앉으며 사라짐
            float dx = 0, dy = 0;
            if (!rm)
            {
                dy = t < tH ? 6 * E(t / tH) : 6 * (1 - E((t - tH) / 0.15f));   // GPT 검수: 4px 은 안 읽혔다
                if (t >= tH && t < tO) dx = Mathf.Round(3 * Mathf.Sin((t - tH) / (tO - tH) * Mathf.PI * 4));
            }
            float sink = E((t - tC) / (tE - tC)); dy += 8 * sink;
            float lum = 1 - 0.7f * sink, fade = 1 - Mathf.Clamp01((t - tC - (tE - tC) * 0.4f) / ((tE - tC) * 0.6f));
            if (fade <= 0) return;
            float oq = t < tO ? 0 : E((t - tO) / (tC - tO)), gap = t < tO ? 0 : Mathf.Round(Mathf.Lerp(2, 14, oq)), lid = 8 * oq;
            float bx = Mathf.Round(cx - S / 2 + dx), by = Mathf.Round(300 - S / 2 + dy), f = 0.4f, seam = Mathf.Round(by + S * f);   // 뚜껑 이음매 = 그림 위에서 40%
            // 등급 예고 — 0.15초부터 · 영웅 이상이 하나라도 들었으면 무지개 흐름 (영웅 · 전설 구분 없음) · 아니면 중립 회색 (11-22 사장님)
            var hc = GHintCol[0]; bool hint = t >= tH, rain = hint && best >= 2;
            if ((gdBoxSfx & 1) == 0) { gdBoxSfx |= 1; OrbitSfx.Play("box_press", 0.8f, 0.03f, 0.02f); }
            if (hint && (gdBoxSfx & 2) == 0) { gdBoxSfx |= 2; OrbitSfx.Play("box_shake", 0.7f, 0.03f, 0.03f); }
            if (rain && (gdBoxSfx & 8) == 0) { gdBoxSfx |= 8; OrbitSfx.Play("rainbow", 0.7f, 0.03f, 0f); }
            if (t >= tO && (gdBoxSfx & 4) == 0) { gdBoxSfx |= 4; OrbitSfx.Play("box_open", 0.75f, 0.03f, 0.03f); }
            Color lc = !hint ? new Color(0.42f, 0.5f, 0.6f, 0.7f * fade) : rain ? GRainCol(-GRainPhase, 0.9f * fade) : new Color(hc.r, hc.g, hc.b, 0.55f * fade);   // 무지개일 땐 자물쇠 색이 시간 따라 바뀜
            // 잠금 꺾쇠 — 누르는 동안 10px 바깥에서 닫힘
            float o = rm ? 0 : Mathf.Round(10 * (1 - E(t / tH)));
            var fr = new Rect(cx - 112 + dx - o, 300 - 100 + dy - o, 224 + o * 2, 200 + o * 2);
            if (rain)
            {   // 무지개 꺾쇠 숨쉬기 — 밝기 · 1~2px 바깥으로 들숨
                float br = rm ? 0 : 0.5f + 0.5f * Mathf.Sin((t - tH) * 9f), bo = Mathf.Round(2 * br);
                GRainBrackets(new Rect(fr.x - bo, fr.y - bo, fr.width + bo * 2, fr.height + bo * 2), 14 + bo * 2, 2, fade * (0.7f + 0.3f * br));
            }
            else Brackets(fr, lc, 14, 1);
            // 몸통
            if (tex != null) { GUI.color = new Color(lum, lum, lum, fade); GUI.DrawTextureWithTexCoords(new Rect(bx, seam, S, by + S - seam), tex, new Rect(0, 0, 1, 1 - (seam - by) / S)); }
            // 뚜껑 틈 1px 선
            float gw = Mathf.Round(S * 0.56f), lx = Mathf.Round(cx + dx - gw / 2);
            if (rain) GRainH(lx, seam - 1, gw, 2, fade); else if (hint) { GUI.color = lc; GUI.DrawTexture(new Rect(lx, seam - 1, gw, 1), white); }
            if (hint && t >= tO - 0.12f && t < tO + 0.06f) { float q = Mathf.Clamp01((t - tO + 0.12f) / 0.18f); GUI.color = new Color(1, 1, 1, (1 - Mathf.Abs(q * 2 - 1)) * 0.9f * fade); GUI.DrawTexture(new Rect(lx - 6, seam - 1, gw + 12, 2), white); }   // 열리기 직전 틈이 밝게 (GPT 검수)
            // 뚜껑 — 틈만큼 들리고 왼쪽 경첩을 축으로 8° 열림
            if (tex != null)
            {
                var m0 = GUI.matrix;
                if (lid > 0) GUIUtility.RotateAroundPivot(-lid, new Vector2(bx + S * 0.16f, seam - gap));
                GUI.color = new Color(lum, lum, lum, fade);
                GUI.DrawTextureWithTexCoords(new Rect(bx, by - gap, S, seam - by), tex, new Rect(0, 1 - (seam - by) / S, 1, (seam - by) / S));
                GUI.matrix = m0;
            }
            // 잠금 표시 — 꺾쇠 아래 가운데 · 열리면 고리가 들림
            GBoxLock(new Vector2(cx + dx, fr.yMax), 2, lc, t < tO ? 0 : oq);
            if (rain && !rm && t < tO)
                for (int i = 0; i < 8; i++)
                {   // 흔들리는 동안 틈에서 무지개 네모 픽셀이 조금씩 새어 나옴 (위로 짧게)
                    int h = (i * 2654435 + 331) & 1023;
                    float age = t - tH - (tO - tH) * 0.85f * i / 8f, life = 0.3f; if (age < 0 || age > life) continue;
                    float pq = age / life, px = lx + gw * (0.08f + 0.84f * ((h * 7 % 991) / 990f)), py = seam - 2 - (8 + 14 * ((h % 9) / 8f)) * E(pq);
                    float ps = i % 3 == 0 ? 3 : 2;
                    GUI.color = GRainCol(i / 8f - GRainPhase, (1 - pq) * 0.9f * fade, 0.45f);
                    GUI.DrawTexture(new Rect(Mathf.Round(px), Mathf.Round(py), ps, ps), white);
                }
            // 틈에서 작은 네모 픽셀이 위로만 튐 (10개)
            if (!rm && t >= tO)
                for (int i = 0; i < 10; i++)
                {
                    int h = (i * 2654435 + 977) & 1023;
                    float age = t - tO - i * 0.02f, life = 0.38f + 0.12f * ((h % 7) / 6f); if (age < 0 || age > life) continue;
                    float pq = age / life, px = lx + gw * (0.06f + 0.88f * ((h * 13 % 997) / 996f)), py = seam - gap - (40 + 50 * ((h % 11) / 10f)) * E(pq);
                    float ps = i % 3 == 0 ? 4 : 3;
                    GUI.color = rain ? GRainCol(i / 10f - GRainPhase, (1 - pq * pq) * fade) : new Color(Mathf.Lerp(hc.r, 1, 0.6f), Mathf.Lerp(hc.g, 1, 0.6f), Mathf.Lerp(hc.b, 1, 0.6f), (1 - pq * pq) * fade);
                    GUI.DrawTexture(new Rect(Mathf.Round(px), Mathf.Round(py), ps, ps), white);
                }
            GUI.color = Color.white;
        }
        /// <summary>도트 자물쇠 (c = 몸통 위 가운데 · u = 한 점) · open 0 닫힘 → 1 고리 2점 들림</summary>
        void GBoxLock(Vector2 c, float u, Color col, float open)
        {
            float x = Mathf.Round(c.x - 2.5f * u), y = Mathf.Round(c.y - u), lift = Mathf.Round(2 * u * Mathf.Clamp01(open));
            GUI.color = new Color(0.016f, 0.024f, 0.045f, col.a); GUI.DrawTexture(new Rect(x - u, y - 3 * u - lift - u, 7 * u, 9 * u + lift), white);   // 꺾쇠 선과 겹치지 않게 바탕
            GUI.color = col;
            GUI.DrawTexture(new Rect(x, y, 5 * u, 4 * u), white);
            GUI.DrawTexture(new Rect(x + u, y - 3 * u - lift, 3 * u, u), white);
            GUI.DrawTexture(new Rect(x + u, y - 3 * u - lift, u, 3 * u), white); GUI.DrawTexture(new Rect(x + 3 * u, y - 3 * u - lift, u, 3 * u), white);
            GUI.color = new Color(0.016f, 0.024f, 0.045f, col.a); GUI.DrawTexture(new Rect(x + 2 * u, y + u, u, 2 * u), white);
            GUI.color = Color.white;
        }

        // ───────────────────────── 깔린 카드
        void GDealDraw()
        {
            float now = Time.unscaledTime, t = now - gdT0; int n = gdItems.Count;
            GachaShade();
            float cx = ox + 480;
            int best = 0; foreach (var it in gdItems) best = Mathf.Max(best, it.rarity);
            Lbl(new Rect(cx - 400, 26, 800, 32), "<size=22><b>" + Col(HInk, gdTitle) + "</b></size>", skC);
            float ds = GDealStartT;
            if (gdBox && t < GBoxEndAt) GBoxDraw(t, best, cx);   // 카드가 올라오는 동안 상자는 뒤에서 어둡게 내려앉음
            if (now < ds)
            {   // 상자 단계 — 아무 데나 누르면 건너뜀
                if (Bt(new Rect(-4, -oy - 4 - Cy0, vw + 8, RefH + oy * 2 + 8), GUIContent.none, GUIStyle.none)) { gdBox = false; gdT0 = now - 0.2f; }
                return;
            }
            // 자리
            float cw, ch, gap = 14; int cols = n;
            if (n == 1) { cw = 252; ch = 330; }
            else if (n <= 5) { cw = 150; ch = 200; }
            else { cw = 134; ch = 178; cols = 5; gap = 16; }
            int rows = Mathf.CeilToInt(n / (float)cols); float tw = cols * cw + (cols - 1) * gap, th = rows * ch + (rows - 1) * 18;
            float x0 = cx - tw / 2, y0 = 306 - th / 2;
            float landT = ds + (n - 1) * GDealGap + GRiseDur; bool landed = now >= landT;
            if (gdAll && landed && now >= gdAllNext)
            {   // 모두 열기 — 0.045초 간격 · 영웅 · 전설 다음은 꺾쇠 · 뒤집기가 끝난 뒤
                int nx = GNextClosed();
                if (nx < 0) gdAll = false; else { GOpenCard(nx); gdAllNext = now + (gdItems[nx].rarity >= 2 ? GLegWait + GFlipDur : GAllGap); }
            }
            gdFxI.Clear(); gdFxR.Clear(); gdFxD.Clear();
            for (int i = 0; i < n; i++)
            {
                var it = gdItems[i]; float oa = gdOpenAt[i];
                var r = new Rect(x0 + (i % cols) * (cw + gap), y0 + (i / cols) * (ch + 18), cw, ch);
                float di = (now - ds - i * GDealGap) / GRiseDur; if (di <= 0) continue; di = Mathf.Clamp01(di);
                if (di >= 1 && (gdSfx[i] & 1) == 0) { gdSfx[i] |= 1; OrbitSfx.Play("card_deal", 0.45f, 0.03f, 0.08f); }
                float e = 1 - (1 - di) * (1 - di), a = e;
                if (!reduceMotion) r.y += Mathf.Round(20 * (1 - e));   // 자리 아래 20px 에서 올라와 안착
                bool hov = oa < 0 && r.Contains(Mp) && di >= 1;
                if (hov) r.y -= 4;
                if (oa < 0) { GBack(r, it.rarity, a, hov); if (di >= 1 && Bt(r, GUIContent.none, GUIStyle.none)) GOpenCard(i); continue; }
                float k = (now - oa) / GFlipDur;
                if (k < 0)
                {   // 영웅 · 전설 — 뒤집기 직전 0.30초 · 무지개 꺾쇠가 8px 바깥에서 제자리로 (둘이 같음 · 뒤집힌 뒤 진짜 등급색)
                    GBack(r, it.rarity, 1, false);
                    float q = Mathf.Clamp01(1 + (now - oa) / GLegWait), eq = 1 - (1 - q) * (1 - q), o = reduceMotion ? 0 : Mathf.Round(8 * (1 - eq));
                    float len = Mathf.Min(GBracketLen(r) + 4, r.width * 0.45f);
                    GRainBrackets(new Rect(r.x - 1 - o, r.y - 1 - o, r.width + 2 + o * 2, r.height + 2 + o * 2), len, 2, reduceMotion ? q : 0.35f + 0.65f * eq);
                    continue;
                }
                if ((gdSfx[i] & 2) == 0) { gdSfx[i] |= 2; OrbitSfx.Play("card_flip", 0.6f, 0.02f, 0.06f); }   // 실제로 뒤집히는 순간마다
                float rv = now - oa - GFlipDur * 0.5f;   // 앞면이 보인 뒤 지난 시간
                if (rv >= 0 && (gdSfx[i] & 4) == 0)
                {   // 등급 공개 — 앞면이 보이는 순간 · 전설만 흔들림
                    gdSfx[i] |= 4;
                    if (it.rarity >= 1) OrbitSfx.Play(it.rarity == 3 ? "reveal_legend" : it.rarity == 2 ? "reveal_hero" : "reveal_rare", 0.8f, 0.02f, 0.02f);
                    if (it.rarity == 3 && !reduceMotion) game.shake = Mathf.Max(game.shake, 0.12f);
                }
                if (it.rarity == 3 && !reduceMotion && rv >= 0) r.y -= GLift(rv);   // 전설 — 6px 들렸다 내려앉음
                var dr = r;
                if (k < 1)
                {   // 뒤집기 — 카드 폭 줄였다 늘림 0.14초
                    float sx = Mathf.Abs(Mathf.Cos(k * Mathf.PI));
                    dr = new Rect(r.center.x - r.width * sx / 2, r.y, r.width * sx, r.height);
                    if (k < 0.5f) GBack(dr, it.rarity, 1, false); else GCard(dr, it, null);
                }
                else GCard(r, it, null);
                if (it.rarity >= 1 && rv >= 0 && rv < 1.3f) { gdFxI.Add(i); gdFxR.Add(r); gdFxD.Add(dr); }   // 공개 연출은 카드를 다 그린 뒤 위에 (옆 카드에 덮이지 않게)
            }
            GRevealPass(n, now);
            // 아래 단추
            if (!landed) return;
            var br = new Rect(cx - 110, 540, 220, 42);
            if (!GDealAllOpen)
            {
                GBtn(br, gdAll ? Loc.T("여는 중") : n == 1 ? Loc.T("열기") : Loc.T("모두 열기"), gdAll ? 0 : 3, false, () => GOpenAllStart(), 18);
                return;
            }
            if (!GDealSettled) return;   // 마지막 카드 뒤집기가 끝난 뒤 단추
            if (sim.S.gearInbox.Count > 0) Lbl(new Rect(cx - 300, 508, 600, 22), "<size=14>" + Col(HAmber, Loc.T("보관함 가득") + " · " + string.Format(Loc.T("대기 {0}"), sim.S.gearInbox.Count)) + "</size>", skC);
            if (n == 1 && !gdBox && sim.S.gear.Contains(gdItems[0]) && !GEquipped(gdItems[0]))
            {   // 하나 — 바로 끼기
                var it = gdItems[0]; int ts = GTargetSlot(it); bool can = ts >= 0 && GSlotOpen(ts);
                var b1 = new Rect(cx - 226, 540, 220, 42); var b2 = new Rect(cx + 6, 540, 220, 42);
                GBtn(b1, GCounter(it) != null ? Loc.T("교체") : Loc.T("끼기"), can ? 3 : 0, false, () => { if (sim.GearEquip(it.id, ts)) { OrbitSfx.Play("buy", 0.8f); GSave(); } GDealClose(); }, 18);
                GBtn(b2, Loc.T("보관함으로"), 1, false, () => GDealClose(), 18);
                return;
            }
            GBtn(br, Loc.T("보관함으로"), 3, false, () => GDealClose(), 18);
        }

        // ───────────────────────── 등급 공개 연출 (뒤집힌 순간 · 등급별로 점점 크게 · 0.3~0.6초 · 11-22 사장님 「연출 조금은」)
        //    희귀 = 파랑 테 한 바퀴 · 영웅 = 보라 테 + 좌우 가로 빛줄 + 꺾쇠 10px 튐 + 네모 픽셀 12
        //    전설 = 금 테 2겹 + 십자 빛줄 + 꺾쇠 14px 튐 + 금 픽셀 20 + 6px 들림 + 0.25초 화면 살짝 어둡게 (사각형)
        //    여러 장이면 빛줄 · 튐 · 픽셀 거리를 줄여 옆 카드 글자를 덮지 않음 · 원 · 원형 번짐 · 흰 섬광 없음
        static float GLift(float rv)
        {
            if (rv < 0 || rv >= 0.5f) return 0;
            if (rv < 0.12f) { float u = rv / 0.12f; return Mathf.Round(6 * (1 - (1 - u) * (1 - u))); }
            float w = (rv - 0.12f) / 0.38f; return Mathf.Round(6 * (1 - w * w * (3 - 2 * w)));
        }
        static float GDimA(float rv) => rv < 0 || rv >= 0.25f ? 0 : rv < 0.05f ? 0.24f * rv / 0.05f : 0.24f * (1 - (rv - 0.05f) / 0.2f);
        void GRevealPass(int n, float now)
        {
            if (gdFxI.Count == 0) return;
            float sc = n == 1 ? 1 : n <= 5 ? 0.65f : 0.5f, rayL = n <= 5 ? 28 : 22;
            float dim = 0;
            for (int j = 0; j < gdFxI.Count; j++) if (gdItems[gdFxI[j]].rarity == 3 && !reduceMotion) dim = Mathf.Max(dim, GDimA(now - gdOpenAt[gdFxI[j]] - GFlipDur * 0.5f));
            if (dim > 0.004f)
            {   // 전설 — 화면 전체를 사각형으로 아주 살짝 어둡게 → 전설 카드만 다시 위에
                GUI.color = new Color(0.008f, 0.012f, 0.025f, dim); GUI.DrawTexture(new Rect(-4, -oy - 4 - Cy0, vw + 8, RefH + oy * 2 + 8), white); GUI.color = Color.white;
                for (int j = 0; j < gdFxI.Count; j++) if (gdItems[gdFxI[j]].rarity == 3) GCard(gdFxD[j], gdItems[gdFxI[j]], null);
            }
            for (int j = 0; j < gdFxI.Count; j++)
            {
                int i = gdFxI[j]; var it = gdItems[i]; var r = gdFxR[j]; int rr = it.rarity; var c = RarCol[rr]; bool leg = rr == 3;
                float rv = now - gdOpenAt[i] - GFlipDur * 0.5f, tt = (now - gdOpenAt[i] - GFlipDur) / GTraceDur(rr);
                GTrace(r, c, tt);   // 테를 따라 1px 빛 한 바퀴 · 모서리 픽셀 차례로
                if (leg) GTrace(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), c, tt - 0.12f, 1f);   // 전설 = 2겹 (바깥 겹도 또렷하게)
                if (rr < 2) continue;
                float q = rv / (leg ? 0.6f : 0.45f);
                float lh = n == 1 ? (leg ? 180 : 140) : rayL;   // 빛줄 — 카드 테에서 바깥으로만 (카드 글자 위를 지나지 않음)
                GRay(new Vector2(r.x - 2, r.center.y), new Vector2(-1, 0), lh, c, q);
                GRay(new Vector2(r.xMax + 2, r.center.y), new Vector2(1, 0), lh, c, q);
                if (leg)
                {   // 위아래 — 제목 · 단추 자리 앞에서 멈춤
                    float up = Mathf.Min(n == 1 ? 150 : rayL, r.y - 66), dn = Mathf.Min(n == 1 ? 150 : rayL, 534 - r.yMax);
                    GRay(new Vector2(r.center.x, r.y - 2), new Vector2(0, -1), up, c, q);
                    GRay(new Vector2(r.center.x, r.yMax + 2), new Vector2(0, 1), dn, c, q);
                }
                float bq = rv / 0.4f;
                if (bq < 1)
                {   // 꺾쇠가 바깥으로 튀었다 돌아옴
                    float u1 = 1 - Mathf.Min(1, bq / 0.3f), u2 = 1 - Mathf.Max(0, (bq - 0.3f) / 0.7f);
                    float bump = bq < 0.3f ? 1 - u1 * u1 : u2 * u2, o = reduceMotion ? 0 : Mathf.Round((leg ? 14 : 10) * sc * bump);
                    float len = Mathf.Min(GBracketLen(r) + 4, r.width * 0.45f);
                    Brackets(new Rect(r.x - 1 - o, r.y - 1 - o, r.width + 2 + o * 2, r.height + 2 + o * 2), new Color(c.r, c.g, c.b, 1 - 0.5f * bq), len, 2);
                }
                GPixBurst(r, c, rv, leg ? 20 : 12, (leg ? 56 : 42) * sc, leg ? 0.55f : 0.45f, i + 1);   // 네모 픽셀이 테에서 바깥으로
            }
            GUI.color = Color.white;
        }

        // ───────────────────────── 보조 칸이 열림 — 셋 중 하나
        void GChoiceDraw()
        {
            var ev = Event.current; var list = sim.S.gearChoices; float now = Time.unscaledTime;
            GachaShade();
            float cx = ox + 480;
            Lbl(new Rect(cx - 400, 26, 800, 34), "<size=24><b>" + Col(HGold, Loc.T("보조 무기 칸 열림")) + "</b></size>", skC);
            Lbl(new Rect(cx - 400, 60, 800, 24), "<size=15>" + Col(HInk, Loc.T("하나 선택")) + "</size>", skC);
            int n = list.Count; float cw = 236, ch = 312, gap = 26, x0 = cx - (n * cw + (n - 1) * gap) / 2, y0 = 112;
            gChoiceHover = -1;
            for (int i = 0; i < n; i++)
            {
                var it = list[i]; var r = new Rect(x0 + i * (cw + gap), y0, cw, ch);
                bool hov = r.Contains(Mp); if (hov) { gChoiceHover = i; r.y -= 6; Frame(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), SkGold, 2); }
                GCard(r, it, null);
                var b = new Rect(r.x + 20, r.yMax + 16, r.width - 40, 40);
                SkRect(b, hov ? SkAmber : SkTile, hov ? SkAmber : SkCanEdge, 2);
                Lbl(b, Fit("<b>" + Col(hov ? HDark : HInk, Loc.T("빈 칸에 장착")) + "</b>", 16, b.width - 10, skC, 10), skC);   // 새로 열린 빈 보조 칸에 들어감 (Sim GearChoose · 바꾸는 것 없음) · 무엇이 바뀌는지 안 읽혔다 (11-22)
                if (Bt(new Rect(r.x, r.y, r.width, b.yMax - r.y), GUIContent.none, GUIStyle.none))
                {
                    int id = it.id;
                    if (sim.GearChoose(id)) { gSeenMax = GMaxId(); OrbitSfx.Play("buy", 0.9f); game.shake = Mathf.Max(game.shake, 0.06f); GSave(); if (gStorageAfterChoice) { gStorageAfterChoice = false; GOpenStorage(); } }
                    return;
                }
            }
        }

        // ───────────────────────── 보급 상자 판 (장비 화면 · 떠돌이 상인 공용)
        float gBoxBuyT = -9;
        void GBoxPanel(Rect a, bool merchant, bool modal)
        {
            var S = sim.S; float now = Time.unscaledTime;
            float lw = a.width * 0.5f; var bc = new Vector2(a.x + lw * 0.5f + 10, a.y + a.height * 0.42f);
            // 상자 — 가만히 숨쉼 · 마우스 올리면 살짝 흔들림
            bool open = GearWorkshop;
            float wob = reduceMotion ? 0 : Mathf.Sin(now * 1.7f) * 1.2f;
            var m0 = GUI.matrix; GUIUtility.RotateAroundPivot(wob, bc);
            var bt = GTex("box_closed"); if (bt != null) { GUI.color = open ? Color.white : new Color(0.45f, 0.48f, 0.55f); GUI.DrawTexture(new Rect(bc.x - 112, bc.y - 120, 224, 224), bt); GUI.color = Color.white; }
            GUI.matrix = m0;
            // 등급 확률 막대 (일반 · 희귀 · 영웅 · 전설)
            {
                float[] w = sim.Frontier < SweepSim.GearLegendFrom ? new[] { 72f, 23f, 5f, 0f } : new[] { 72f, 23f, 4.5f, 0.5f }; float bw = 260, bx = bc.x - bw / 2, by = bc.y + 118, tot = 100, x = bx;
                for (int i = 0; i < 4; i++) { if (w[i] <= 0) continue; float ww = Mathf.Max(6, bw * w[i] / tot) - (i < 3 ? 3 : 0); if (i == 3 || i == 2 && w[3] <= 0) ww = bx + bw - x; SkFill(new Rect(x, by, ww, 10), RarCol[i]); x += ww + 3; }
                bool legLock = sim.Frontier < SweepSim.GearLegendFrom;   // 전설 조건은 전설 확률 자리에 (따로 떨어져 있었다 11-22)
                string P(string v) => "<b>" + Col(HInk, v) + "</b>";   // 확률 숫자 · 작고 어두워 안 읽혔다 (gear-50 · rv-09 검수 2차 11-22)
                string lt = Col(RarHex(0), Parts.RarName[0]) + " " + P("72%") + "   " + Col(RarHex(1), Parts.RarName[1]) + " " + P("23%") + "   " + Col(RarHex(2), Parts.RarName[2]) + " " + P(w[2].ToString("0.#") + "%") + "   " + (legLock ? Col(RarHex(3), Loc.T("전설 · 카이퍼부터")) : Col(RarHex(3), Parts.RarName[3]) + " " + P(w[3].ToString("0.#") + "%"));
                Lbl(new Rect(bx - 60, by + 14, bw + 120, 24), Fit(lt, 16, bw + 120, skC, 11), skC);
            }
            // 천장 게이지 — 전설까지
            {
                var gr = new Rect(bc.x + 160, bc.y - 120, 16, 230); float k = Mathf.Clamp01(S.gearNoLegend / 100f);
                SkRect(gr, SkBox, SkLine, 1); SkFill(new Rect(gr.x + 2, gr.yMax - 2 - (gr.height - 4) * k, gr.width - 4, (gr.height - 4) * k), SkGold);
                Lbl(new Rect(gr.center.x - 50, gr.y - 22, 100, 18), Fit(Col(RarHex(3), Loc.T("전설 보장")), 12, 100, skC, 9), skC);   // 100회 안에 전설 확정 (Sim gearNoLegend) · 막대 뜻을 몰랐다 (11-22)
                Lbl(new Rect(gr.center.x - 40, gr.yMax + 4, 80, 18), "<size=12>" + Col(HDim, S.gearNoLegend + "/100") + "</size>", skC);
            }
            // 오른쪽 — 단추
            float rx = a.x + lw + 30, rw = a.xMax - rx - 10, y = a.y + 30;
            if (!open)
            {
                var lr = new Rect(rx, y + 120, rw, 90); SkDash(lr, new Color(0.24f, 0.31f, 0.43f));
                string zt = Col(HAmber, string.Format(Loc.T("{0}에서 열림"), SweepSim.ZoneName[2])); float zw = skL.CalcSize(new GUIContent("<size=18>" + zt + "</size>")).x;
                Padlock(new Vector2(lr.center.x - zw / 2 - 20, lr.center.y - 7), 1.8f, SkAmber); Lbl(new Rect(lr.center.x - zw / 2, lr.y, zw + 8, lr.height), "<size=18>" + zt + "</size>", skLM);
                return;
            }
            bool sale = merchant && sim.ShopOpen && !S.gearMerchantUsed;
            if (merchant && sim.ShopOpen)
            {
                var sr = new Rect(rx, y, rw, 70);
                SkRect(sr, sale ? new Color(0.114f, 0.102f, 0.078f) : SkPanel, sale ? SkAmber : SkLine, 2);
                Lbl(new Rect(sr.x + 14, sr.y + (sale ? 8 : 0), 120, sale ? 26 : sr.height), Fit("<b>" + Col(sale ? HAmber : HDim, Loc.T("특가 상자")) + "</b>", 17, 120, skLM, 10), skLM);
                if (sale)
                {
                    double p1 = sim.GearBoxPrice(1), ps = sim.GearBoxPrice(1, true);
                    var b = new Rect(sr.x + 138, sr.y + 10, sr.width - 150, 50);
                    GBoxBtn(b, 1, ps, p1, 1, true, modal);   // 정가는 단추 안에 그어 둠 · 아래 1회 단추와 값 차이가 단추만으론 안 보였다 (11-22)
                    Lbl(new Rect(sr.x + 16, sr.y + 36, 120, 20), Fit(Col(HDim, Loc.T("1회 한정")), 13, 118, skL, 9), skL);
                }
                else Lbl(new Rect(sr.x, sr.y, sr.width - 16, sr.height), "<size=14>" + Col(HDim, Loc.T("사용 완료")) + "</size>", new GUIStyle(skLM) { alignment = TextAnchor.MiddleRight });
                y += 86;
            }
            else y += 20;
            GBoxBtn(new Rect(rx, y, rw, 62), 1, sim.GearBoxPrice(1), 0, 1, false, modal); y += 76;
            GBoxBtn(new Rect(rx, y, rw, 62), 5, sim.GearBoxPrice(5), 0, 5, false, modal); y += 64;
            Lbl(new Rect(rx + 4, y, rw, 18), Fit(Col(HDim, string.Format(Loc.T("{0} 이상 1 보장"), Parts.RarName[1])), 12, rw - 4, skL, 9), skL); y += 26;
            GBoxBtn(new Rect(rx, y, rw, 62), 10, sim.GearBoxPrice(10), 0, 10, false, modal); y += 64;
            Lbl(new Rect(rx + 4, y, rw, 18), Fit(Col(HDim, string.Format(Loc.T("{0} 이상 1 보장"), Parts.RarName[2])), 12, rw - 4, skL, 9), skL); y += 26;
            if (sim.GearStoredCount + 10 > SweepSim.GearCapacity) Lbl(new Rect(rx + 4, y, rw, 18), Fit(Col(HAmber, Loc.T("보관함 가득 · 넘친 장비는 대기")), 12, rw - 4, skL, 9), skL);
        }
        void GBoxBtn(Rect b, int cntN, double price, double was, int n, bool merchant, bool modal)
        {
            string cnt = string.Format(Loc.T("{0}회"), cntN);
            bool can = sim.S.cash >= price && price > 0, hv = !modal && can && b.Contains(Mp);
            SkRect(b, can ? (hv ? new Color(1f, 0.8f, 0.45f) : SkAmber) : new Color(0, 0, 0, 0), can ? SkAmber : SkLine, 2);
            string hx = can ? HDark : HDim;
            string pt = KNum.ShortDec(price);
            string t = "<size=20><b>" + Col(hx, cnt) + "</b></size>   <size=20><b>" + Col(hx, pt) + "</b></size>";
            string wt = was > 0 ? "<size=17><b>" + Col(can ? "2e1e03" : "d0d8e4", KNum.ShortDec(was)) + "</b></size>" : null; float ww = wt != null ? skL.CalcSize(new GUIContent(wt)).x : 0;
            var mr = wt != null ? new Rect(b.x, b.y, b.width - ww - 14, b.height) : b;   // 정가가 있으면 본 값은 왼쪽 몫에 (겹치지 않게)
            Lbl(mr, Fit(t, 20, mr.width - 16, skC, 11), skC);
            if (wt != null)
            {   // 원래 값 — 그어 둠 · 14 · 갈색은 금빛 바탕에 묻혀 17 · 진하게 (검토 gear-50 3차 11-22)
                Lbl(new Rect(b.xMax - ww - 12, b.center.y - 14, ww + 4, 28), wt, skL); SkFill(new Rect(b.xMax - ww - 12, b.center.y - 1, ww + 2, 2), can ? new Color(0.18f, 0.12f, 0.02f) : new Color(0.82f, 0.85f, 0.9f));
            }
            if (!can && price > 0) Lbl(new Rect(b.x, b.yMax - 18, b.width - 10, 16), "<size=11>" + Col(HDim, Loc.T("돈 부족")) + "</size>", skR);
            if (!modal && Bt(b, GUIContent.none, GUIStyle.none))
            {
                if (!can) { OrbitSfx.Play("clank", 0.35f, 0.05f, 0f); return; }
                var got = sim.GearDraw(n, merchant);
                if (got == null) { GToast(Loc.T("뽑기 불가")); return; }
                gSeenMax = GMaxId(); gBoxBuyT = Time.unscaledTime;
                skSpentTxt = "-" + KNum.ShortDec(price); skSpentT = Time.unscaledTime;
                GDealStart(got, Loc.T("보급 상자") + " " + cnt, true); GSave();   // 누름 소리는 GBoxDraw 의 box_press
            }
        }
        /// <summary>떠돌이 상인 방 — 진열대 자리에 보급 상자 (특가 1회 포함)</summary>
        void GearShopRoom()
        {
            SkStyles(); var S = sim.S;
            GUI.color = Th.room; GUI.DrawTexture(new Rect(0, 0, vw, RefH), white);
            GUI.color = Th.scan; for (float yy = 0; yy < RefH; yy += 4) GUI.DrawTexture(new Rect(0, yy, vw, 1), white);
            GUI.color = Color.white;
            var shM = PushY(Cy0);                                             // 📐 가게 판은 600 기준 — 세로 가운데로 (11-22)
            float X0 = ox + 34, W = 892; bool modal = ModalUp;
            var hd = new Rect(X0, 22, W, 46);
            string ttl = "<size=22><b>" + Col("ffdf95", Loc.T("떠돌이 상인")) + "</b></size>"; float ttlW = skL.CalcSize(new GUIContent(ttl)).x;
            Lbl(new Rect(hd.x, hd.y + 4, ttlW + 4, 34), ttl, skL);
            {
                int mx = Mathf.Max(1, sim.MerchantStayMax), on = Mathf.Clamp(S.merchantStay, 0, mx); float px = hd.x + ttlW + 18, py = hd.y + 16;
                for (int i = 0; i < mx; i++) { var pr = new Rect(px + i * 18, py, 12, 12); if (i < on) SkFill(pr, ShopAmber2); else Frame(pr, new Color(0.25f, 0.32f, 0.54f), 2); }
                string st = on >= 2 ? string.Format(Loc.T("{0}판 뒤 출항"), on) : Loc.T("다음 출동 때 출항");
                Lbl(new Rect(px + mx * 18 + 4, py - 5, 220, 22), "<size=12>" + Col(InkHex.TrimStart('#'), st) + "</size>", skL);
            }
            string money = "<size=20><b>" + Col("ffdf95", KNum.ShortDec(S.cash)) + "</b></size>"; float moneyW = skR.CalcSize(new GUIContent(money)).x;
            Lbl(new Rect(hd.x, hd.y + 8, hd.width, 30), money, skR); OrbIco(hd.xMax - moneyW - 24, hd.y + 15, 16);
            var pr2 = new Rect(X0, 80, W, 430); SkRect(pr2, new Color(0.067f, 0.102f, 0.2f, 0.85f), ShopLine, 2);
            Lbl(new Rect(pr2.x + 18, pr2.y + 12, 400, 24), "<size=17><b>" + Col(HInk, Loc.T("보급 상자")) + "</b></size>", skL);
            GBoxPanel(new Rect(pr2.x + 10, pr2.y + 20, pr2.width - 20, pr2.height - 30), true, modal);
            var bk = new Rect(X0 + W - 140, 520, 140, 38);
            SkRect(bk, new Color(0.059f, 0.184f, 0.2f), ShopTeal2, 2); Lbl(bk, "<size=15>" + Col("5fe0d0", Loc.T("조종실로")) + "</size>", skC);
            if (!modal && Bt(bk, GUIContent.none, GUIStyle.none)) { GoFlow(2); OrbitSfx.Play("tick", 0.6f); }
            var gb = new Rect(X0, 520, 180, 38);
            if (!modal && BpBtn(gb, "<size=15>" + Loc.T("장비") + " ▸" + (sim.GearNewCount > 0 ? "  " + Col(HAmber, "● " + sim.GearNewCount) : "") + "</size>", true)) { GoFlow(3); GearOpenWin(); }
            GUI.matrix = shM;
        }

        // ───────────────────────── 시험
        public void TestGearClose() { gearOpen = false; gdItems = null; gfxKind = null; }   // 에디터 캡처용
        public void TestGearDeal(int[] rars, bool box)   // 에디터 캡처용 — 정한 등급으로 상자 한 번
        {
            var l = new List<GearItem>();
            for (int i = 0; i < rars.Length; i++) { var it = sim.GearCreate((i * 5 + 3) % SweepSim.GearNames.Length, rars[i]); sim.GearReceive(it); l.Add(it); }
            gSeenMax = GMaxId(); GDealStart(l, Loc.T("보급 상자") + " " + string.Format(Loc.T("{0}회"), rars.Length), box);
        }
        public void TestGearOpenAll() { if (gdItems != null) { gdBox = false; GOpenAllStart(); } }   // 에디터 캡처용
        public void TestGearFill() { int k = 0; while (sim.GearStoredCount < SweepSim.GearCapacity) { var it = sim.GearCreate(k++ % SweepSim.GearNames.Length, k % 7 == 0 ? 2 : k % 3 == 0 ? 1 : 0); it.isNew = false; sim.GearReceive(it); } for (int i = 0; i < 2; i++) sim.GearReceive(sim.GearCreate(8 + i, 2 + i)); gSeenMax = GMaxId(); }   // 에디터 캡처용
        public void TestGearChoice() { sim.S.gearChoices.Clear(); foreach (int k in new[] { 9, 11, 12 }) sim.S.gearChoices.Add(sim.GearCreate(k, 1)); gSeenSim = sim; gSeenMax = GMaxId(); }   // 에디터 캡처용
        public void TestGearDrop() { gSeenSim = sim; gSeenMax = GMaxId(); var it = sim.GearCreate(4, 2); sim.GearReceive(it); }   // 에디터 캡처용 — 판 드롭 하나 (관문 · 금고)
    }
}
