using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using Vuforia;

namespace TalentAR.EditorTools
{
    /// <summary>
    /// One-time project setup (runs on first open, or from the menu TalentAR > Apply project settings):
    /// Vuforia license key, app name/id, Android IL2CPP + ARM64, auto-rotation and the build scene.
    /// The license key is read from Assets/TalentAR/Editor/VuforiaLicense.txt (git-ignored).
    /// </summary>
    [InitializeOnLoad]
    public static class TalentARProjectSetup
    {
        const string ScenePath = "Assets/TalentAR/Scenes/TalentAR.unity";
        const string LicensePath = "Assets/TalentAR/Editor/VuforiaLicense.txt";
        static string DoneKey => "TalentAR.Setup.v2." + Application.dataPath;

        static TalentARProjectSetup()
        {
            EditorApplication.delayCall += () =>
            {
                ApplyLicense();
                if (!EditorPrefs.GetBool(DoneKey, false)) Apply();
            };
        }

        [MenuItem("TalentAR/Apply project settings")]
        public static void Apply()
        {
            PlayerSettings.productName = "TalentAR";
            PlayerSettings.companyName = "ESAN";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "pe.edu.esan.talentar");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "pe.edu.esan.talentar");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "pe.edu.esan.talentar");

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            ApplyIOS();

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            if (File.Exists(ScenePath))
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            ApplyLicense();
            EditorPrefs.SetBool(DoneKey, true);
            Debug.Log("[TalentAR] Project settings applied (name, Android + iOS, auto-rotation, build scene).");
        }

        const string TeamIdPath = "Assets/TalentAR/Editor/AppleTeamId.txt";
        const string BundleIdPath = "Assets/TalentAR/Editor/AppleBundleId.txt";

        /// <summary>
        /// iOS: IL2CPP/ARM64 (Unity default), iOS 15+, camera permission text, hidden status bar and automatic
        /// signing with the Apple team in AppleTeamId.txt (git-ignored, one line, e.g. ABCDE12345).
        /// Optional AppleBundleId.txt (git-ignored) overrides the bundle id, so each developer can sign with their own team.
        /// </summary>
        public static void ApplyIOS()
        {
            PlayerSettings.iOS.cameraUsageDescription = "TalentAR uses the camera to track the game sheet.";
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            PlayerSettings.statusBarHidden = true;
            PlayerSettings.preserveFramebufferAlpha = true; // "Render Over Native UI", required by Vuforia on iOS
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);

            if (File.Exists(BundleIdPath))
            {
                string bundle = File.ReadAllText(BundleIdPath).Trim();
                if (bundle.Length > 0) PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, bundle);
            }

            if (File.Exists(TeamIdPath))
            {
                string team = File.ReadAllText(TeamIdPath).Trim();
                if (team.Length > 0)
                {
                    PlayerSettings.iOS.appleDeveloperTeamID = team;
                    PlayerSettings.iOS.appleEnableAutomaticSigning = true;
                }
            }
        }

        static void ApplyLicense()
        {
            if (!File.Exists(LicensePath)) return;
            string key = File.ReadAllText(LicensePath).Trim();
            if (string.IsNullOrEmpty(key)) return;

            var config = VuforiaConfiguration.Instance;
            // a key typed in ARCamera / Vuforia Configuration wins; the text file only fills an empty one
            if (config == null || !string.IsNullOrEmpty(config.Vuforia.LicenseKey)) return;
            config.Vuforia.LicenseKey = key;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            Debug.Log("[TalentAR] Vuforia license key applied.");
        }

        [MenuItem("TalentAR/Open game scene")]
        static void OpenScene() => UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);

        [MenuItem("TalentAR/Open results folder")]
        static void OpenResults() => EditorUtility.RevealInFinder(Application.persistentDataPath);
    }
}
