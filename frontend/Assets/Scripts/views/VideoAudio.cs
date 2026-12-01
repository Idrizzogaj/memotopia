using System.Runtime.InteropServices;

// On iPhone the video lessons were silent whenever the ring/silent switch was on, because the app's audio session is "ambient".
public static class VideoAudio
{
#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void Memotopia_PlaybackAudio();
#endif
    public static void Prepare()
    {
#if UNITY_IOS && !UNITY_EDITOR
        try { Memotopia_PlaybackAudio(); } catch (System.Exception) { }
#endif
    }
}
