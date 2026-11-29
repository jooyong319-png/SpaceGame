using System;
using UnityEditor;
using UnityEngine;
using SalvageRun.Orbit;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.EditorTools
{
    /// <summary>🌟 11-29 사장님 「초신성 유니티에서 해 볼 수 있게」 — 플레이 중에 초신성 칸을 켜고 별을 바로 띄우는 시험 메뉴 (저장에 그대로 남으니 시험 회사에서만)</summary>
    public static class NovaTry
    {
        static SweepGame Game()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[초신성 시험] 플레이 중에만 됩니다"); return null; }
            var g = UnityEngine.Object.FindFirstObjectByType<SweepGame>();
            if (g == null || g.sim == null) Debug.LogWarning("[초신성 시험] 게임을 못 찾음");
            return g;
        }

        static void SetLv(SweepGame g, string id, int lv) { int i = Array.FindIndex(SweepSim.Nodes, n => n.id == id); if (i >= 0) g.sim.S.lv[i] = Math.Min(lv, SweepSim.Nodes[i].max); }

        [MenuItem("SalvageRun/시험 · 초신성 칸 다 켜기 (플레이 중)")]
        static void AllOn()
        {
            var g = Game(); if (g == null) return;
            SetLv(g, "n_seed", 1); SetLv(g, "n_rate", 4); SetLv(g, "n_feed", 4); SetLv(g, "n_blast", 4); SetLv(g, "n_twin", 1);
            Debug.Log("[초신성 시험] 씨앗 · 별 주기 · 먹는 범위 · 고리 폭발 · 쌍둥이 별 켬 — 출동하면 별이 뜬다");
        }

        [MenuItem("SalvageRun/시험 · 초신성 별 바로 띄우기 (출동 중)")]
        static void SpawnNow()
        {
            var g = Game(); if (g == null) return;
            if (g.sim.R == null || g.sim.R.over) { Debug.LogWarning("[초신성 시험] 출동 중에만 됩니다"); return; }
            if (g.sim.Lv("n_seed") <= 0) SetLv(g, "n_seed", 1);
            g.sim.R.novaCd = 0;
            Debug.Log("[초신성 시험] 별 띄움");
        }
    }
}
