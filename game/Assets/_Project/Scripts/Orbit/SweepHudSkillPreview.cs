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
            if(SweepSim.RouteBranchSlot(index)>=0)return id.EndsWith("_up")?id.Substring(0,id.Length-3):id;
            switch (id)
            {
                case "bh_pull": return "b_n";
                case "bh_ready": return "b_n";
                case "nova_early": return "n_seed";
                case "c_rad":
                    if (sim.Ship != 0) return null;
                    return planetLayout != null && planetLayout.byStage.TryGetValue(planetHoverStage, out var range)
                        && range.level == 2 ? "beam_range_2" : "beam_range_1";
                case "laser_cycle": case "laser_pair":
                case "auto_speed": case "auto_scan": return id;
                case "rail_cycle": return "w_rail";
                case "rail_width": return "w_rail";
                case "rail_finish": return "w_rail";
                case "orb_fast": return "w_orb";
                case "orb_radius": return "w_orb";
                case "mine_fuse": return "w_mine";
                case "mine_stock": return "w_mine";
                case "frost_hold": return "w_frz";
                case "frost_brittle": return "w_frz";
                case "cluster_cycle": return "w_clus";
                case "cluster_radius": return "w_clus";
                case "cluster_target": return "w_clus";
                case "heat_hold": return "auto_observe";
                case "fm_speed": return "fm_x";
                case "fm_lock": return "fm_x";
                case "salvo_charge": return "v_volley";
                case "salvo_opening": return "v_volley";
                case "salvo_duration": return "v_volley";
                case "d_king": return "d_n";
                case "b_after": return "b_n";
                case "c_first": return "auto_observe";
                case "c_crit": return "auto_observe";
                case "f_chainload": return "auto_observe";
                case "g_echo": return "w_laser";
                case "g_pierce": return "w_rail";
                case "g_curtain": return "w_laser";
                case "w_mine_b": return "w_mine";
                case "w_orb_b": return "w_orb";

                case "d_spd": case "d_reach": return "d_n";
                case "d_grade": return planetLayout != null && planetLayout.byStage.TryGetValue(planetHoverStage, out var node) && node.level == 1 ? "d_grade_1" : "d_grade";
                case "b_pr": case "b_br": return "b_n";
                case "n_rate": case "n_feed": case "n_blast": return "n_seed";
                case "n_twin": return "n_twin";
                case "moon_laser_power": case "moon_laser_width": return "w_laser";
                case "auto_volley": return "v_volley";
                case "auto_pilot": case "auto_cluster": case "c_spin": return "auto_observe";
                case "d_n": case "b_n": case "n_seed": case "v_volley":
                case "w_laser": case "w_laser_u": case "w_laser_a":
                case "w_mine": case "w_mine_u": case "w_mine_a": return id;
                case "w_chain_u":
                    return planetLayout != null && planetLayout.byStage.TryGetValue(planetHoverStage, out var orb) && orb.level == 3 ? "w_chain_u3" : id;
                case "w_chain": case "w_chain_a":
                case "w_frz": case "w_frz_u": case "w_frz_a":
                case "w_rail": case "w_rail_u": case "w_rail_a":
                case "w_orb": case "w_orb_u": case "w_orb_a":
                case "w_clus": case "w_clus_u": case "w_clus_a":
                case "fm_x": case "fh_x": return id;
                default: return null;
            }
        }
        void QueueSkillPreview(int index)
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
        }
        void DrawSkillPreview(int index,Rect area)
        {
            string key=PreviewKey(index);
            if(key==null)return;
            QueueSkillPreview(index);
            float height=Mathf.Min(144,area.height-6),width=Mathf.Min(area.width-6,height*16/9);
            height=width*9/16;
            var rect=new Rect(Mathf.Round(area.center.x-width/2),Mathf.Round(area.center.y-height/2),width,height);
            Recess(area,DeckInk);
            if(!previewCache.TryGetValue(key,out var texture)||texture==null)
            {
                ReportText(area,texture==null&&previewCache.ContainsKey(key)?UiText("미리보기 없음","No preview"):UiText("불러오는 중","Loading"),12,"add9ed",center);
                return;
            }
            bool paired = key == "beam_range_1" || key == "beam_range_2" || key == "laser_cycle"
                || key == "laser_pair" || key == "auto_speed" || key == "auto_scan";
            int frame = reduceMotion ? (paired ? 31 : 16) :
                Mathf.FloorToInt(Mathf.Max(0,Time.unscaledTime - planetHoverAt - .2f) * 10) % 48;
            GUI.color = Color.white;
            GUI.DrawTextureWithTexCoords(rect, texture, new Rect((frame % 8) / 8f, 1 - (frame / 8 + 1) / 6f, 1 / 8f, 1 / 6f));
            if (!paired) return;
            bool active = frame >= 24;
            string caption = active ? UiText("강화 후","After") : UiText("강화 전","Before");
            if (key == "beam_range_1" || key == "beam_range_2")
            {
                int lv = (key == "beam_range_2" ? 1 : 0) + (active ? 1 : 0);
                caption = lv == 0 ? UiText("기본","Base") : UiText(lv+"단계","Lv "+lv);
            }
            if (key == "auto_scan") caption += active ? "  0.6s" : "  0.9s";
            var tag = new Rect(rect.x+2,rect.y+2,key == "auto_scan" ? 91 : 58,19);
            CastBox(tag,new Color(.012f,.035f,.055f,.95f));
            ReportText(tag,caption,12,active ? "76ffd3" : "e0ebf5",center);
            CastBox(new Rect(rect.x,rect.yMax-2,rect.width*((frame%24+1)/24f),2),
                active ? ReportMint : new Color(.62f,.73f,.83f));
        }
    }
}
