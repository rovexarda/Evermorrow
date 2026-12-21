using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

// Builds the browser version into Builds/WebGL (ignored by git) for itch.io. Safe to rerun.
public static class BuildWebGL
{
    public static string Build()
    {
        // itch.io does not send compression headers, so the loader decompresses gzip itself
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.defaultWebScreenWidth = 960;
        PlayerSettings.defaultWebScreenHeight = 540;
        PlayerSettings.runInBackground = false;

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = "Builds/WebGL",
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        var s = report.summary;
        return $"{s.result} size {s.totalSize / 1048576f:0.0} MB errors {s.totalErrors} time {s.totalTime.TotalSeconds:0}s";
    }
}
