using System.IO;
using UnityEditor.Android;
using UnityEngine;

namespace ColorFusion.Editor
{
    public class AndroidPostProcess : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 999;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string unityLibraryManifest = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (File.Exists(unityLibraryManifest))
            {
                InjectVibratePermission(unityLibraryManifest);
            }

            string launcherManifest = Path.Combine(path, "..", "launcher", "src", "main", "AndroidManifest.xml");
            if (File.Exists(launcherManifest))
            {
                InjectVibratePermission(launcherManifest);
            }
        }

        private void InjectVibratePermission(string manifestPath)
        {
            string content = File.ReadAllText(manifestPath);
            if (!content.Contains("android.permission.VIBRATE"))
            {
                string tag = "<uses-permission android:name=\"android.permission.VIBRATE\" />\n";
                int idx = content.IndexOf("<application");
                if (idx != -1)
                {
                    content = content.Insert(idx, tag);
                    File.WriteAllText(manifestPath, content);
                    Debug.Log($"[ColorFusion] Injected VIBRATE permission into: {manifestPath}");
                }
            }
        }
    }
}
