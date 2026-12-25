using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SortItRight.EditorTools
{
    /// <summary>
    /// Entry points for building the project. Everything can be reproduced from the Unity menu
    /// (Sort It Right > ...) or from the command line with -executeMethod.
    /// </summary>
    public static class BuildEntry
    {
        private const string WebGLOutput = "Build/WebGL";

        // --------------------------------------------------------- menu items --
        [MenuItem("Sort It Right/1. Build Every Asset & Scene", false, 1)]
        public static void BuildEverything()
        {
            bool ok = RunAllSteps();
            if (!ok) EditorUtility.DisplayDialog("Sort It Right",
                "Something failed - check the Console for details.", "OK");
        }

        [MenuItem("Sort It Right/2. Capture Report Screenshots", false, 2)]
        public static void CaptureScreenshots()
        {
            ScreenshotTool.CaptureAll();
        }

        [MenuItem("Sort It Right/3. Encode Introduction Video", false, 3)]
        public static void EncodeVideo()
        {
            VideoEncode.EncodeIntroduction();
        }

        [MenuItem("Sort It Right/4. Build WebGL", false, 4)]
        public static void BuildWebGL()
        {
            BuildWebGLInternal(false);
        }

        // ------------------------------------------------------ batch entry -----
        /// <summary>Used by the command line: -executeMethod SortItRight.EditorTools.BuildEntry.BuildAllBatch</summary>
        public static void BuildAllBatch()
        {
            Debug.Log("=========== SORT IT RIGHT BATCH BUILD START ===========");
            bool ok = false;
            try
            {
                ok = RunAllSteps();
                if (ok) VideoEncode.EncodeIntroduction();
                ScreenshotTool.CaptureAll();
                Debug.Log("=========== BATCH BUILD " + (ok ? "OK" : "FAILED") + " ===========");
            }
            catch (Exception e)
            {
                Debug.LogError("[BuildEntry] BATCH EXCEPTION: " + e);
                ok = false;
            }
            EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>Batch entry that also produces the WebGL build.</summary>
        public static void BuildWebGLBatch()
        {
            Debug.Log("=========== SORT IT RIGHT WEBGL BUILD START ===========");
            bool ok = false;
            try
            {
                ok = BuildWebGLInternal(true);
                Debug.Log("=========== WEBGL BUILD " + (ok ? "OK" : "FAILED") + " ===========");
            }
            catch (Exception e)
            {
                Debug.LogError("[BuildEntry] WEBGL EXCEPTION: " + e);
                ok = false;
            }
            EditorApplication.Exit(ok ? 0 : 1);
        }

        // ----------------------------------------------------------- steps -----
        private static bool RunAllSteps()
        {
            try
            {
                AssetSetup.EnsureFolders();
                AssetSetup.ConfigureTextures();
                AssetSetup.ConfigureAudio();
                AssetSetup.CreateFonts();
                AssetSetup.CreateSpriteLibrary();
                AssetSetup.CreateRenderTexture();
                MixerBuilder.BuildOrFix();
                PrefabFactory.BuildAll();
                SceneFactory.BuildAll();
                ConfigurePlayer();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[BuildEntry] Step failed: " + e);
                return false;
            }
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "BTPR2033 Multimedia Design";
            PlayerSettings.productName = "Sort It Right: Recycling Challenge";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            // The WebGL canvas keeps the 16:9 layout the UI is designed for.
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.runInBackground = true;
            PlayerSettings.resizableWindow = true;

            PlayerSettings.colorSpace = ColorSpace.Gamma;

            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.WebGL, "com.btpr2033.sortitright");
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.WebGL, ScriptingImplementation.IL2CPP);
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.memorySize = 512;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;

            Debug.Log("[BuildEntry] Player settings configured for WebGL.");
        }

        private static bool BuildWebGLInternal(bool batch)
        {
            ConfigurePlayer();   // player settings must be applied before the build reads them

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string output = Path.Combine(projectRoot, WebGLOutput);

            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                Debug.LogError("[BuildEntry] Could not switch the active build target to WebGL.");
                return false;
            }

            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.LogError("[BuildEntry] Build Settings has no scenes.");
                return false;
            }

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            Debug.Log("[BuildEntry] Building WebGL -> " + output);
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            Debug.Log("[BuildEntry] Build result: " + summary.result +
                      " | size: " + (summary.totalSize / (1024 * 1024)) + " MB" +
                      " | time: " + summary.totalTime);

            if (summary.result != BuildResult.Succeeded)
            {
                foreach (var step in report.steps)
                {
                    foreach (var message in step.messages)
                    {
                        if (message.type == LogType.Error)
                            Debug.LogError("[BuildEntry] " + message.content);
                    }
                }
                return false;
            }

            Debug.Log("[BuildEntry] WEBGL_OK " + Path.Combine(output, "index.html"));
            return true;
        }
    }
}
