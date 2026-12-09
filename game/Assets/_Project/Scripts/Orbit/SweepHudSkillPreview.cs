using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        float planetPreviewHeight;
        readonly Dictionary<string, Texture2D> previewCache = new Dictionary<string, Texture2D>();
        readonly Queue<string> previewOrder = new Queue<string>();
        ResourceRequest previewRequest;
        string previewLoading;
        string PreviewKey(int index)
        {
            if (index < 0) return null;
            string id = SweepSim.Nodes[index].id;
            switch (id)
            {
                case "d_spd": case "d_reach": return "d_n";
                case "d_grade": return planetLayout != null && planetLayout.byStage.TryGetValue(planetHoverStage, out var node) && node.level == 1 ? "d_grade_1" : "d_grade";
                case "b_pr": case "b_br": return "b_n";
                case "n_rate": case "n_feed": case "n_blast": return "n_seed";
                case "n_twin": return "n_twin";
                case "moon_laser_power": case "moon_laser_width": return "w_laser";
                case "c_spin": return "auto_observe";
                case "d_n": case "b_n": case "n_seed": case "v_volley":
                case "w_laser": case "w_laser_u": case "w_laser_a":
                case "w_mine": case "w_mine_u": case "w_mine_a":
                case "w_frz": case "w_frz_u": case "w_frz_a":
                case "w_rail": case "w_rail_u": case "w_rail_a":
                case "w_orb": case "w_orb_u": case "w_orb_a":
                case "w_clus": case "w_clus_u": case "w_clus_a":
                case "fm_x": case "fh_x": return id;
                default: return null;
            }
        }
        void DrawSkillPreview(int index, Rect area)
        {
            string key = PreviewKey(index);
            if (key == null) return;
            if (previewRequest != null && previewRequest.isDone)
            {
                var loaded = previewRequest.asset as Texture2D;
                previewCache[previewLoading] = loaded;
                previewOrder.Enqueue(previewLoading);
                while (previewOrder.Count > 3)
                {
                    string old = previewOrder.Dequeue();
                    if (previewCache[old] != null) Resources.UnloadAsset(previewCache[old]);
                    previewCache.Remove(old);
                }
                previewRequest = null;
            }
            if (!previewCache.ContainsKey(key) && previewRequest == null)
            {
                previewLoading = key;
                previewRequest = Resources.LoadAsync<Texture2D>("skill_preview/" + key);
            }
            Lbl(new Rect(area.x, area.y, area.width, 18), UiText("동작 예시 · 단계별 수치는 아래 참고", "Action example · stage values below"), planetSmall);
            if (!previewCache.TryGetValue(key, out var texture) || texture == null) return;
            float height = Mathf.Min(144, area.height - 18), width = height * 16 / 9;
            var rect = new Rect(area.center.x - width / 2, area.y + 18, width, height);
            int frame = reduceMotion ? 16 : Mathf.FloorToInt((Time.unscaledTime - planetHoverAt) * 10) % 48;
            GUI.color = Color.white;
            GUI.DrawTextureWithTexCoords(rect, texture, new Rect((frame % 8) / 8f, 1 - (frame / 8 + 1) / 6f, 1 / 8f, 1 / 6f));
        }
    }
}
