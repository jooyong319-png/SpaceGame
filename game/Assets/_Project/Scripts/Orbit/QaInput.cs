#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace SalvageRun.Orbit
{
    /// <summary>🧪 GPT 시험 플레이(배치 모드) 가짜 마우스 — 다른 화면 스크립트보다 먼저 그리기 이벤트를 받아 클릭 · 끌기로 바꿔 끼운다.
    /// 유니티는 스크립트마다 그리기를 시작할 때 이벤트의 마우스 위치를 기준으로 잡으니, 그 전에 바꿔야 단추가 그 자리를 본다 (Editor/QaPlay.cs)</summary>
    public class QaInput : MonoBehaviour
    {
        public static readonly Queue<KeyValuePair<EventType, Vector2>> Pending = new Queue<KeyValuePair<EventType, Vector2>>();
        public static int Sent;
        bool active;
        void OnGUI()
        {
            GUI.depth = 10000;
            var e = Event.current;
            if (e.type == EventType.Repaint && Pending.Count > 0)
            {
                var kv = Pending.Dequeue(); e.type = kv.Key; e.button = 0; e.clickCount = 1; e.mousePosition = kv.Value; Sent++; active = true; SweepHud.QaOff = GUIUtility.GUIToScreenPoint(Vector2.zero); SweepHud.QaType = kv.Key; SweepHud.QaUsed = false; SweepHud.QaScreen = kv.Value;
            }
            else if (active && e.type != EventType.Layout) { active = false; SweepHud.QaScreen = null; }
        }
    }
}
#endif
