using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

// Start screen: plays the falling-drop logo film once (about 1.8 s), then opens the login scene.
// The login scene loads in the background meanwhile; the spinning loading logo is not used here.
public class SplashViewController : MonoBehaviour
{
    private const float MaxSeconds = 3.5f;
    private const float HoldAfterFilm = 0.35f;

    private void Start() { StartCoroutine(Run()); }

    private IEnumerator Run()
    {
        AsyncOperation load = SceneManager.LoadSceneAsync("LoginScene");
        load.allowSceneActivation = false;
        VideoPlayer film = FindObjectOfType<VideoPlayer>();
        float waited = 0f;
        while (waited < MaxSeconds)
        {
            waited += Time.unscaledDeltaTime;
            bool finished = film == null ? waited > 1.5f : waited > 0.5f && film.isPrepared && film.frame > 0 && !film.isPlaying;
            if (finished) break;
            yield return null;
        }
        yield return new WaitForSecondsRealtime(HoldAfterFilm);
        load.allowSceneActivation = true;
    }
}
