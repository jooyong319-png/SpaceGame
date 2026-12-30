using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // The upgrade circuit opens above the cockpit without moving the ship camera.
    public partial class SweepHud
    {
        // Keep live debris off the title. Settle the view on the windshield on entry.
        public float CockpitDx => !CockpitView ? 0 : lobby ? 173f :
            reduceMotion || flow != 2 ? 0 : Mathf.SmoothStep(173, 0, (Time.unscaledTime-lobbyExitAt)/.54f);

        public void GoFlow(int to)
        {
            showDockReport = false;
            if (to == 5) to = 3; // Legacy links/save state return to the skill map.
            lobby = false;
            if (to == 3 && flow == 3 && skillPanelClosing) { skillPanelClosing = false; skillPanelAt = Time.unscaledTime; return; }
            if (to == flow || skillPanelClosing) return;
            if (flow == 3 && to == 2)
            {
                if (CoreRevealing) FinishCoreReveal();
                SavePlanetView(); planetHover = planetHoverStage = planetHoverZone = -1; planetTipPlaced = false;
                skillPanelClosing = true; skillPanelAt = Time.unscaledTime;
                OrbitSfx.Play("tick", .4f); SkillPanelTick(); return;
            }
            if (to == 3) { researchEntry = true; skillPanelAt = Time.unscaledTime; skillPanelClosing = false; }
            if (flow == 1 && to == 2 && !reduceMotion) {zoomOutT = ZoomLen; berthAt=Time.unscaledTime;}   // 🪟 11-10 결산 → 조종실 · 가게 — 창에서 물러나며
            bool strip = (flow >= 2 && flow <= 5) && (to >= 2 && to <= 5);
            flow = to;
            if (strip) OrbitSfx.Play("tick", 0.5f, 0.3f, 0.02f);
        }

        void NavKeys(Keyboard kb)
        {
            if (kb == null || !sim.R.over || sim.M.won || sim.S.dead || newsOpen) return;
            if (kb.leftArrowKey.wasPressedThisFrame && flow == 2) GoFlow(3);
            if (kb.rightArrowKey.wasPressedThisFrame && flow == 3) GoFlow(2);
        }

        float skillPanelAt = -10;
        bool skillPanelClosing;
        const float SkillPanelDuration = .18f;
        float SkillPanelProgress => reduceMotion ? (skillPanelClosing ? 0 : 1) : Mathf.Clamp01((Time.unscaledTime - skillPanelAt) / SkillPanelDuration);
        void SkillPanelTick()
        {
            if (skillPanelClosing && (reduceMotion || SkillPanelProgress >= 1))
            { skillPanelClosing = false; flow = 2; }
        }
        void Strip()
        {
            if (flow == 5) { flow = 3; skillPanelAt = Time.unscaledTime; }
            bool panel = flow == 3;
            var ev = Event.current; var type = ev.type;
            bool enabled = GUI.enabled;
            if (panel)
            {
                GUI.enabled = false;
                if (ev.isMouse || ev.isKey || type == EventType.ScrollWheel) ev.type = EventType.Ignore;
            }
            var zoomMatrix = GUI.matrix;
            bool zooming = !panel && ZoomOutBegin(out zoomMatrix);
            Cockpit();
            if(zooming)
            {
                // Keep the feed inside its physical screen all the way back to the console.
                if(zoomOutT>Time.unscaledDeltaTime)ChatDraw();
                ZoomOutEnd(zoomMatrix);
            }
            GUI.enabled = enabled;
            if (panel && ev.type == EventType.Ignore) ev.type = type;
            if (!panel) return;
            float progress = SkillPanelProgress;
            float shown = skillPanelClosing ? 1 - progress : progress;
            shown = shown * shown * (3 - 2 * shown);
            GUI.color = new Color(0, .012f, .025f, .55f * shown);
            GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); GUI.color = Color.white;
            var matrix = GUI.matrix;
            GUI.matrix = matrix * Matrix4x4.Translate(new Vector3(0, Mathf.Round(16 * (1 - shown)), 0));
            GUI.enabled = enabled && !skillPanelClosing && progress >= 1;
            Bay();
            if(shown<1&&Event.current.type==EventType.Repaint)
            {
                // The display powers up from the middle, without moving the gameplay camera.
                float h=Mathf.Round(222*(1-shown));
                var area=new Rect(ox+20,90,MonRight-ox-36,h);
                CastBox(area,DeckDisplay);
                CastBox(new Rect(area.x,area.yMax,area.width,2),DeckBlue);
                area.y=530-h;
                CastBox(area,DeckDisplay);
                CastBox(new Rect(area.x,area.y-2,area.width,2),DeckBlue);
            }
            GUI.matrix = matrix;
            GUI.enabled = enabled;
        }

        // 🖥 10-07 정비고 = 모니터 화면 — 남색 강철 테(PixelLab) 바깥 8칸을 원래 크기로, 원래 여백(8) 자리에. 테 밖은 방 바탕색으로 가린다
        //    (처음엔 내용을 0.94배로 줄였더니 도트 글꼴 획이 빠졌다 → 축소 없음 · 사장님 「잘려 글자가」)
        static Texture2D monTex; Matrix4x4 roomM0; bool roomFramed;
        const float RoomK = 1f, MonB = 8, MonBd = 8;                         // 내용 배율(1 = 그대로) · 테 그림 가장자리(그림 칸) · 그릴 굵기
        Vector2 RoomC => new Vector2(ox + 480, 300);
        float MonRight => Mathf.Min(ox + 960, Mathf.Min(vw - 42, ox + 964) - 4);   // 🖥 11-25 모니터 테 오른쪽 끝 — 오른쪽 탭과 안 겹치게 (좁은 화면)
        Vector2 RoomPt(Vector2 p) => roomFramed ? RoomC + (p - RoomC) * RoomK : p;   // 테 안 좌표 → 바깥 좌표 (동전 날리기 등)
        bool RoomFrameBegin()
        {
            if (monTex == null) monTex = Resources.Load<Texture2D>("cockpit/monitor_frame");
            if (monTex == null) return false;
            roomM0 = GUI.matrix; var c = RoomC;
            GUI.matrix = roomM0 * Matrix4x4.TRS(c, Quaternion.identity, new Vector3(RoomK, RoomK, 1)) * Matrix4x4.Translate(-c);
            return roomFramed = true;
        }
        void RoomFrameEnd(Color bg)
        {
            GUI.matrix = roomM0; roomFramed = false;
            var fr = new Rect(ox, 0, MonRight - ox, RefH);
            GUI.color = bg;                                                   // 테 밖 — 넓은 화면에서 삐져나온 내용 가리기
            GUI.DrawTexture(new Rect(0, 0, fr.x, RefH), white); GUI.DrawTexture(new Rect(fr.xMax, 0, vw - fr.xMax, RefH), white);
            GUI.DrawTexture(new Rect(fr.x, 0, fr.width, fr.y), white); GUI.DrawTexture(new Rect(fr.x, fr.yMax, fr.width, RefH - fr.yMax), white);
            GUI.color = Color.white;
            float tw = monTex.width, th = monTex.height, u = MonB / tw, v = MonB / th, b = MonBd;
            float[] xs = { fr.x, fr.x + b, fr.xMax - b, fr.xMax }, ys = { fr.y, fr.y + b, fr.yMax - b, fr.yMax };
            float[] us = { 0, u, 1 - u, 1 }, vs = { 1, 1 - v, v, 0 };       // 그림 v 는 아래가 0
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    if (i == 1 && j == 1) continue;                           // 가운데(화면)는 비워 둔다
                    GUI.DrawTextureWithTexCoords(Rect.MinMaxRect(xs[i], ys[j], xs[i + 1], ys[j + 1]), monTex, Rect.MinMaxRect(us[i], vs[j + 1], us[i + 1], vs[j]));
                }
        }
    }
}
