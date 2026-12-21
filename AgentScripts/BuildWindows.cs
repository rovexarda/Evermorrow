using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

// Builds the Windows version into Builds/Windows (ignored by git). Safe to rerun.
public static class BuildWindows
{
    public static string Build()
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = "Builds/Windows/Evermorrow.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        var s = report.summary;
        return $"{s.result} scenes {string.Join(", ", scenes)} size {s.totalSize / 1048576f:0.0} MB errors {s.totalErrors} time {s.totalTime.TotalSeconds:0}s";
    }
}
