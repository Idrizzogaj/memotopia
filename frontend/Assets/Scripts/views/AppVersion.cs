using UnityEngine;

/// <summary>
/// What the player and we can read in Settings to know which build is installed.
/// The version comes from the build itself; Android also shows its build number (versionCode).
/// </summary>
public static class AppVersion
{
    public static string Label
    {
        get
        {
            string build = BuildNumber();
            return "Version " + Application.version + (string.IsNullOrEmpty(build) ? "" : " (build " + build + ")");
        }
    }

    private static string BuildNumber()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var manager = activity.Call<AndroidJavaObject>("getPackageManager"))
            using (var info = manager.Call<AndroidJavaObject>("getPackageInfo", activity.Call<string>("getPackageName"), 0))
                return info.Get<int>("versionCode").ToString();
        }
        catch (System.Exception) { return ""; }
#else
        return "";
#endif
    }
}
