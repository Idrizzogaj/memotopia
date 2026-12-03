using System;
using UnityEngine;
using UnityEngine.UI;

// A local presentation of session restoration, never a substitute for server authentication.
public sealed class SavedSessionView : MonoBehaviour
{
    private Text status, tip;
    private Button retry, signIn;
    private string tipFull = "";
    private float shownAt = -1f;
    private const float CharsPerSecond = 40f, HoldSeconds = 3f;

    // True when the tip has been typed out and has stayed readable for a moment.
    public bool TipSeen
    {
        get
        {
            if (tip == null || shownAt < 0f) return true;
            float typing = tipFull.Length / CharsPerSecond;
            return Time.unscaledTime - shownAt >= typing + HoldSeconds;
        }
    }

    private void Update()
    {
        if (tip == null || shownAt < 0f || !tip.gameObject.activeSelf) return;
        int n = Mathf.Clamp(Mathf.FloorToInt((Time.unscaledTime - shownAt) * CharsPerSecond), 0, tipFull.Length);
        // The unwritten rest stays invisible so the text does not jump while it is typed.
        tip.text = tipFull.Substring(0, n) + "<color=#00000000>" + tipFull.Substring(n) + "</color>";
    }

    public static SavedSessionView Show(Transform parent, Action onRetry, Action onSignIn)
    {
        // Reuse the existing opaque loading screen and animated Memotopia logo.
        var root = Instantiate(Resources.Load<GameObject>("Prefabs/LoadingScreen"), parent, false);
        root.name = "Restoring saved sign-in";
        var rect = (RectTransform)root.transform;
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        root.SetActive(true);
        var view = root.AddComponent<SavedSessionView>();
        view.status = ChainGame.Label(root.transform, "", new Vector2(.12f, .29f), new Vector2(.88f, .38f), 28, ChainGame.Ink);
        view.tipFull = "Tip: " + DailyStreak.RandomTip();
        view.tip = ChainGame.Label(root.transform, "", new Vector2(.08f, .13f), new Vector2(.92f, .28f), 36, ChainGame.Ink);
        view.tip.supportRichText = true;
        view.retry = SprintUi.Button(root.transform, "Retry", new Vector2(.18f, .18f), new Vector2(.82f, .25f), () => onRetry());
        view.signIn = SprintUi.Button(root.transform, "Sign in", new Vector2(.18f, .08f), new Vector2(.82f, .15f), () => onSignIn());
        view.Pending();
        return view;
    }

    public void Pending()
    {
        status.text = "Connecting…";
        if (tip != null) { tip.gameObject.SetActive(true); if (shownAt < 0f) shownAt = Time.unscaledTime; }
        retry.gameObject.SetActive(false);
        signIn.gameObject.SetActive(false);
    }

    public void RetryAvailable()
    {
        status.text = "Your sign-in is saved.\nWaiting for a connection…";
        if (tip != null) tip.gameObject.SetActive(false);   // the buttons take that space
        retry.gameObject.SetActive(true);
        signIn.gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
        if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject);
    }
}
