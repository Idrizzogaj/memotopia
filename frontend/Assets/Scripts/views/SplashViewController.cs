using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

// Start screen: plays the falling-drop logo film once (about 1.8 s) and then stays on its last frame (logo on yellow).
// The coach tip is typed out underneath while the login scene loads in the background; then the login scene opens.
// The yellow screen with the tip carries over into the login scene (StartupOverlay), so there is no flash and no spinning logo.
public class SplashViewController : MonoBehaviour
{
    private const float MaxFilmSeconds = 3.5f;
    private const float MaxTipSeconds = 6f;
    private const float HoldAfterTip = 0.35f;

    private void Start() { StartCoroutine(Run()); }

    private IEnumerator Run()
    {
        VideoPlayer film = FindObjectOfType<VideoPlayer>();
        StartupTip.Reset();
        var overlay = StartupOverlay.Ensure(false);
        // The film needs a moment to show its first frame. The typing (a clock) and the scene loading (which can stall a few frames)
        // start only when the drop really begins, so the text is written while the logo falls instead of being done before it.
        float starting = 0f;
        while (film != null && starting < 1.5f && !(film.isPlaying && film.frame > 0))
        {
            starting += Time.unscaledDeltaTime;
            yield return null;
        }
        StartupTip.Begin();
        AsyncOperation load = SceneManager.LoadSceneAsync("LoginScene");
        load.allowSceneActivation = false;
        float waited = 0f;
        while (waited < MaxFilmSeconds)
        {
            waited += Time.unscaledDeltaTime;
            bool finished = film == null ? waited > 1.5f : waited > 0.5f && film.isPrepared && film.frame > 0 && !film.isPlaying;
            if (finished) break;
            yield return null;
        }
        // Stay on the yellow end frame until the tip is written.
        overlay.ShowBackdrop(true);
        float tipWaited = 0f;
        while ((!StartupTip.Typed || load.progress < 0.9f) && tipWaited < MaxTipSeconds)
        {
            tipWaited += Time.unscaledDeltaTime;
            yield return null;
        }
        yield return new WaitForSecondsRealtime(HoldAfterTip);
        load.allowSceneActivation = true;
    }
}
