using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Slap.EditorTools
{
    /// Makes the web build. Called by tools/build.py.
    public static class WebBuild
    {
        static string Arg(string name, string or)
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : or;
        }

        public static void FromCommandLine()
        {
            string r = Run(Arg("-out", "../builds/test"), Arg("-kind", "test"));
            EditorApplication.Exit(r.StartsWith("Succeeded") ? 0 : 1);
        }

        /// kind "test": tuning panel, bot and capture tools are included. kind "final": none of them.
        public static string Run(string outDir, string kind)
        {
            var web = NamedBuildTarget.WebGL;
            bool test = kind != "final";
            PlayerSettings.productName = GameName.Working;
            PlayerSettings.SetScriptingDefineSymbols(web, test ? "SLAP_TOOLS" : "");
            UnityEditor.WebGL.UserBuildSettings.codeOptimization = test
                ? UnityEditor.WebGL.WasmCodeOptimization.BuildTimes
                : UnityEditor.WebGL.WasmCodeOptimization.RuntimeSpeedLTO;
            var o = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.CleanBuildCache & 0
            };
            BuildReport rep = BuildPipeline.BuildPlayer(o);
            var s2 = rep.summary;
            string msg = $"{s2.result} errors={s2.totalErrors} size={s2.totalSize / 1048576f:0.0}MB time={s2.totalTime.TotalSeconds:0}s -> {Path.GetFullPath(outDir)}";
            Debug.Log("[WebBuild] " + msg);
            return msg;
        }
    }
}
