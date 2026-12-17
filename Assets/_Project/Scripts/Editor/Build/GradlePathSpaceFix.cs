#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;

namespace Game.Editor.Build
{
    /// <summary>
    /// Google's dependency manager points Gradle at a package folder inside the project using a file:// URL, and does
    /// not encode spaces, so the Android build fails when the project's path contains one. This encodes them in the
    /// generated Gradle project. It runs on every build because the dependency manager rewrites its own template.
    /// </summary>
    public sealed class GradlePathSpaceFix : IPostGenerateGradleAndroidProject
    {
        private const string Generated = @".replace(""\\"", ""/"")";
        private const string Encoded = @".replace(""\\"", ""/"").replace("" "", ""%20"")";

        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            // path is the unityLibrary module; settings.gradle sits one level above it.
            var settingsPath = Path.Combine(Directory.GetParent(path).FullName, "settings.gradle");
            if (!File.Exists(settingsPath))
                return;

            var text = File.ReadAllText(settingsPath);
            if (text.Contains(Encoded) || !text.Contains(Generated))
                return;

            File.WriteAllText(settingsPath, text.Replace(Generated, Encoded));
        }
    }
}
#endif
