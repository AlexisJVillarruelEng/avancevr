using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Callbacks;
using UnityEngine;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

namespace TalentAR.EditorTools
{
    /// <summary>
    /// Builds from the menu or the command line:
    ///   Unity -batchmode -quit -projectPath . -buildTarget iOS -executeMethod TalentAR.EditorTools.TalentARBuild.BuildIOS
    /// Output: Builds/iOS (Xcode project) and Builds/Android/TalentAR.apk.
    /// </summary>
    public static class TalentARBuild
    {
        const string ScenePath = "Assets/TalentAR/Scenes/TalentAR.unity";

        [MenuItem("TalentAR/Build iOS (Xcode project)")]
        public static void BuildIOS() => Build(BuildTarget.iOS, "Builds/iOS");

        [MenuItem("TalentAR/Build Android (APK)")]
        public static void BuildAndroid() => Build(BuildTarget.Android, "Builds/Android/TalentAR.apk");

        static void Build(BuildTarget target, string output)
        {
            TalentARProjectSetup.Apply();
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = target,
                targetGroup = BuildPipeline.GetBuildTargetGroup(target),
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log($"[TalentAR] {target} build: {summary.result}, {summary.totalErrors} errors, output {Path.GetFullPath(output)}");
            if (Application.isBatchMode && summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        /// <summary>iOS Info.plist: show the results CSV/JSON in the Files app and skip the export-compliance prompt.</summary>
        [PostProcessBuild(100)]
        public static void OnPostprocessBuild(BuildTarget target, string path)
        {
#if UNITY_IOS
            if (target != BuildTarget.iOS) return;
            string plistPath = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            var root = plist.root;
            root.SetBoolean("UIFileSharingEnabled", true);
            root.SetBoolean("LSSupportsOpeningDocumentsInPlace", true);
            root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            plist.WriteToFile(plistPath);
#endif
        }
    }
}
