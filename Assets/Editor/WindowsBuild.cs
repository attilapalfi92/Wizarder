using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.Rendering;

namespace Wizarder.Editor
{
    public static class WindowsBuild
    {
        [MenuItem("Wizarder/Build Windows")]
        public static void Run()
        {
            var scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();
            if (scenes.Length == 0)
                throw new BuildFailedException("Enable a scene in Build Profiles first.");

            const BuildTarget target = BuildTarget.StandaloneWindows64;
            PlayerSettings.SetUseDefaultGraphicsAPIs(target, false);
            PlayerSettings.SetGraphicsAPIs(target, new[] { GraphicsDeviceType.Direct3D11 });
            var report = BuildPipeline.BuildPlayer(scenes, "Builds/Windows/Wizarder.exe",
                target, BuildOptions.StrictMode);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Windows build failed with {report.summary.totalErrors} errors.");
        }
    }
}
