using System;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class CIBuild
{
    public static void Android()
    {
        if (!EditorApplication.ExecuteMenuItem("Kerala Bus/Build Prototype Scene"))
            throw new Exception("Scene builder did not run");

        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-customBuildPath");
        string path = i >= 0 ? args[i + 1] : "build/Android/KeralaBus.apk";
        if (!path.EndsWith(".apk")) path += ".apk";

        PlayerSettings.productName = "Kerala Bus Simulator";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.cineaura.keralabus");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        EditorUserBuildSettings.buildAppBundle = false;

        var report = BuildPipeline.BuildPlayer(new[] { "Assets/KeralaBus/Prototype.unity" },
            path, BuildTarget.Android, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
