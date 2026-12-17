using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Synaptrace.EditorTools
{
    public static class ReleaseBuild
    {
        [MenuItem("Synaptrace/Build/Windows Playable Game")]
        public static void Windows() => BuildWindows(false);

        [MenuItem("Synaptrace/Build/Windows Review Player")]
        public static void WindowsReview() => BuildWindows(true);

        public static void WindowsReviewAndRelease()
        {
            BuildWindows(true);
            BuildWindows(false);
        }

        private static void BuildWindows(bool review)
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath,"../../.."));
            string destination = Path.Combine(root,"Builds",review ? "ReviewPlayer" : "Synaptrace","Synaptrace.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            PlayerSettings.companyName = "Synaptrace";
            PlayerSettings.bundleVersion = "1.2.0-preview.1";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = destination,
                target = BuildTarget.StandaloneWindows64,
                options = review ? BuildOptions.Development : BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("Windows build failed: " + report.summary.result);
            Debug.Log("[Synaptrace] PLAYABLE BUILD / " + destination);
        }
    }
}
