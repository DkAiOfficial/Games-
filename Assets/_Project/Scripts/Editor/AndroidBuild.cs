using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MafiaHero.EditorTools
{
    /// <summary>
    /// One-click / CI Android build. Regenerates the test scene, applies mobile player settings
    /// and writes a debug-signed APK (sideload ke liye ready).
    /// Menu: MafiaHero > Build Android APK.  CI: -executeMethod MafiaHero.EditorTools.AndroidBuild.BuildFromCI
    /// </summary>
    public static class AndroidBuild
    {
        private const string DefaultOutput = "Build/Android/MafiaHero.apk";

        [MenuItem("MafiaHero/Build Android APK")]
        public static void BuildFromMenu() => Run(DefaultOutput, false);

        public static void BuildFromCI()
        {
            string path = GetArg("-customBuildPath");
            if (string.IsNullOrEmpty(path)) path = DefaultOutput;
            if (!path.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
                path = Path.Combine(path, "MafiaHero.apk");
            Run(path, true);
        }

        private static void Run(string outputPath, bool exitWhenDone)
        {
            bool ok = false;
            try
            {
                TestSceneBuilder.Build();
                ApplyPlayerSettings();

                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath)));
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/_Project/Scenes/Phase2_Test.unity" },
                    locationPathName = outputPath,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                ok = report.summary.result == BuildResult.Succeeded;
                Debug.Log($"[MafiaHero] Android build {report.summary.result}: {outputPath} " +
                          $"({report.summary.totalSize / (1024 * 1024)} MB, errors {report.summary.totalErrors})");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }

            if (exitWhenDone) EditorApplication.Exit(ok ? 0 : 1);
        }

        private static void ApplyPlayerSettings()
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = false;

            PlayerSettings.companyName = "DkAiOfficial";
            PlayerSettings.productName = "Mafia Hero";
            PlayerSettings.bundleVersion = "0.2.0";
            PlayerSettings.Android.bundleVersionCode = 2;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.dkaiofficial.mafiahero");

            // 64-bit phones ke liye IL2CPP + ARM64 (aur purane phones ke liye ARMv7)
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            // Landscape only
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            PlayerSettings.Android.useCustomKeystore = false; // debug keystore (sideload)
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.SplashScreen.showUnityLogo = true;

            QualitySettings.vSyncCount = 0;
            AssetDatabase.SaveAssets();
        }

        private static string GetArg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
