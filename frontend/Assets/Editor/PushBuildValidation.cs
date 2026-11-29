#if UNITY_EDITOR && UNITY_ANDROID
using System.IO;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public sealed class PushBuildValidation : IPreprocessBuildWithReport
{
    public int callbackOrder { get { return 0; } }
    public void OnPreprocessBuild(BuildReport report)
    {
        string configuration=Path.Combine(Application.dataPath,"Plugins/Android/MemotopiaPush.androidlib/res/values/push-provider.xml");
        if(!File.Exists(configuration)) throw new BuildFailedException("Firebase Android configuration is missing. Run tools/configure-push-android.py with the local google-services.json and the Android staging project before building.");
    }
}
#endif
