using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PiyaElite.EditorTools
{
    /// <summary>
    /// Headless entry points (CI or command line):
    /// Unity -batchmode -quit -projectPath &lt;path&gt; -executeMethod PiyaElite.EditorTools.BatchBuild.BuildEverything -logFile build.log
    /// Exit code 0 = built and every orientation check passed.
    /// </summary>
    public static class BatchBuild
    {
        public static void BuildEverything()
        {
            var lines = new List<string>();
            int code = 0;
            try
            {
                lines.AddRange(SitePipeline.Build(true));
                foreach (var f in FlatPipeline.LoadFlats()) lines.AddRange(FlatPipeline.Build(f.Name, 0, true));
                if (lines.Any(l => l.StartsWith("FAIL") || l.Contains("FAILED"))) code = 2;
            }
            catch (System.Exception e)
            {
                lines.Add("FAIL exception: " + e);
                code = 1;
            }
            foreach (var l in lines) Debug.Log("[PiyaElite] " + l);
            Debug.Log(code == 0 ? "[PiyaElite] BUILD OK" : $"[PiyaElite] BUILD FAILED ({code})");
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }
    }
}
