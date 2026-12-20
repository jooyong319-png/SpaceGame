#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SalvageRun.EditorTools
{
    /// <summary>
    /// Keep every release candidate and publish its path only after a successful build.
    /// </summary>
    public static class WinBuild
    {
        static bool building;
        [MenuItem("SalvageRun/윈도우 64비트 빌드")]
        public static void Build() => BuildChannel("standalone", new string[0]);
        [MenuItem("SalvageRun/스토브 Windows 빌드")]
        public static void BuildStove() => BuildChannel("stove", new[] { "ORBIT_STOVE" });
        [MenuItem("SalvageRun/Steam Windows 빌드")]
        public static void BuildSteam() => BuildChannel("steam", new[] { "ORBIT_STEAM" });
        static void BuildChannel(string channel, string[] symbols)
        {
            if (building) throw new BuildFailedException("A Windows build is already running.");
            string root = Path.GetDirectoryName(Path.GetDirectoryName(Application.dataPath));
            string builds = Directory.CreateDirectory(Path.Combine(root, "Builds")).FullName;
            string outDir = Path.Combine(builds, "OrbitSweeper_" + channel + "_win64_" + System.DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff"));
            string res = Path.Combine(builds, "build_result.txt");
            File.WriteAllText(res, "Building");
            building = true;
            try
            {
                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                if (scenes.Length == 0 || scenes.Any(s => !File.Exists(s) || s.Contains("InitTestScene")))
                    throw new BuildFailedException("Check enabled player scenes.");
                if (!File.Exists("Assets/_Project/Resources/OFL.txt"))
                    throw new BuildFailedException("Missing Galmuri license.");
                var rep = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = Path.Combine(outDir, "OrbitSweeper.exe"),
                    target = BuildTarget.StandaloneWindows64,
                    extraScriptingDefines = symbols,
                    options = BuildOptions.StrictMode
                });
                if (rep.summary.result != BuildResult.Succeeded || rep.summary.totalErrors != 0 ||
                    !File.Exists(Path.Combine(outDir, "Galmuri-OFL.txt")))
                    throw new BuildFailedException("Windows player or license validation failed.");
                File.WriteAllText(res, "Succeeded errors=0 path=" + outDir);
                Debug.Log("[SalvageRun] 윈도우 빌드 " + rep.summary.result + " → " + outDir);
            }
            catch (System.Exception e) { File.WriteAllText(res, "Failed " + e.Message); throw; }
            finally { building = false; }
        }
    }
}
#endif
