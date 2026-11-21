using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class SurveyProject
{
    private const string ScenePath = "Assets/Scenes/Survey.unity";

    [MenuItem("MEOWRA/Build Linux player")]
    public static void BuildLinux()
    {
        string path = Path.GetFullPath("../Build/MEOWRA.x86_64");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, path, BuildTarget.StandaloneLinux64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Linux build failed: " + report.summary.result);
    }
}
