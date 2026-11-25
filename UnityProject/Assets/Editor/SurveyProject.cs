using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class SurveyProject
{
    private const string ScenePath = "Assets/Scenes/Survey.unity";

    [MenuItem("MEOWRA/Build Windows player")]
    public static void BuildWindows() => Build("Windows", "MEOWRA.exe", BuildTarget.StandaloneWindows64);

    [MenuItem("MEOWRA/Build macOS player")]
    public static void BuildMac() => Build("macOS", "MEOWRA.app", BuildTarget.StandaloneOSX);

    [MenuItem("MEOWRA/Build Linux player")]
    public static void BuildLinux() => Build("Linux", "MEOWRA.x86_64", BuildTarget.StandaloneLinux64);

    private static void Build(string platform, string player, BuildTarget target)
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
            throw new InvalidOperationException($"Install Unity's {platform} Build Support module first.");

        string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
        string package = Path.Combine(root, "Build", platform, "CatgirlAIInterface");
        Directory.CreateDirectory(package);
        var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, Path.Combine(package, player), target, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"{platform} build failed: {report.summary.result}");

        foreach (string file in new[] { "server.py", "settings.json", "AGENTS.md", "README.md" })
            CopyFile(root, package, Path.Combine("Assistant", file));
        CopyFile(root, package, Path.Combine("UnityProject", "Assets", "Resources", "Study", "Content.json"));
        CopyFile(root, package, Path.Combine("Tools", "PLAYER_README.md"), "README.md");
        Debug.Log($"MEOWRA package is ready at {package}");
    }

    private static void CopyFile(string root, string package, string source, string destination = null)
    {
        string path = Path.Combine(package, destination ?? source);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.Copy(Path.Combine(root, source), path, true);
    }
}
