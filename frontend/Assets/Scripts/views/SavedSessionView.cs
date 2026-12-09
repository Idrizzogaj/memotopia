using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The start-up tip: one random coach tip, typed out on the yellow start screen while the app loads.
// The same tip continues from the start scene into the login scene.
public static class StartupTip
{
    public const float CharsPerSecond = 40f, HoldSeconds = 1.2f;   // typed out, then at most about a second and a half before the next screen
    public static string Text;
    public static float StartedAt = -1f;

    public static void Reset() { Text = null; StartedAt = -1f; }

    public static void Begin()
    {
        if (Text != null) return;
        Text = DailyStreak.RandomTip();
        StartedAt = Time.unscaledTime;
    }

    public static float TypingSeconds { get { return Text == null ? 0f : Text.Length / CharsPerSecond; } }
    public static bool Typed { get { return Text == null || Time.unscaledTime - StartedAt >= TypingSeconds; } }
    // Typed out and then readable for a moment.
    public static bool Seen { get { return Text == null || Time.unscaledTime - StartedAt >= TypingSeconds + HoldSeconds; } }

    // The unwritten rest stays invisible so the text does not jump while it is typed.
    public static string Display()
    {
        if (Text == null) return "";
        int n = Mathf.Clamp(Mathf.FloorToInt((Time.unscaledTime - StartedAt) * CharsPerSecond), 0, Text.Length);
        return Text.Substring(0, n) + "<color=#00000000>" + Text.Substring(n) + "</color>";
    }
}

// The yellow start screen with the last frame of the falling-drop logo film (the logo in the middle) and the tip below it.
// It is created by the start scene, stays over the login scene and goes away when the menu (or the login form) takes over.
public sealed class StartupOverlay : MonoBehaviour
{
    private static StartupOverlay instance;
    public static StartupOverlay Instance { get { return instance; } }
    public RectTransform Root { get { return (RectTransform)transform; } }
    public Text Tip { get; private set; }

    private GameObject ground, logo;

    // While the drop film plays in the start scene only the tip is shown (typed over the film); the yellow ground and the logo frame follow when the film ends.
    public void ShowBackdrop(bool on)
    {
        if (ground != null) ground.SetActive(on);
        if (logo != null) logo.SetActive(on);
    }

    public static StartupOverlay Ensure(bool backdrop = true)
    {
        if (instance != null) return instance;
        var go = new GameObject("Start-up screen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(go);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        var scaler = go.GetComponent<CanvasScaler>();   // same scaling as the start scene, so the logo sits in the same place
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(800, 600);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;
        instance = go.AddComponent<StartupOverlay>();

        var ground = new GameObject("Ground", typeof(RectTransform), typeof(Image));
        ground.transform.SetParent(go.transform, false);
        var gr = (RectTransform)ground.transform;
        gr.anchorMin = Vector2.zero; gr.anchorMax = Vector2.one; gr.offsetMin = gr.offsetMax = Vector2.zero;
        var groundImage = ground.GetComponent<Image>();
        groundImage.color = new Color32(235, 179, 78, 255);
        groundImage.raycastTarget = true;   // nothing underneath can be tapped while this is up

        var bytes = Resources.Load<TextAsset>("Memotopia_UI/AccountAndSettings/SplashEndFrame");
        if (bytes != null)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (texture.LoadImage(bytes.bytes))
            {
                var frame = new GameObject("Logo", typeof(RectTransform), typeof(RawImage));
                frame.transform.SetParent(go.transform, false);
                var fr = (RectTransform)frame.transform;
                fr.anchorMin = fr.anchorMax = fr.pivot = new Vector2(.5f, .5f);
                fr.anchoredPosition = Vector2.zero;
                fr.sizeDelta = new Vector2(1080f, 1920f);   // as in the start scene
                var raw = frame.GetComponent<RawImage>();
                raw.texture = texture;
                raw.raycastTarget = false;
            }
        }

        instance.ground = ground;
        instance.logo = go.transform.Find("Logo") != null ? go.transform.Find("Logo").gameObject : null;
        instance.Tip = ChainGame.Label(go.transform, "", new Vector2(.08f, .13f), new Vector2(.92f, .28f), 34, new Color32(24, 24, 24, 255));
        instance.Tip.supportRichText = true;
        instance.Tip.raycastTarget = false;
        if (!backdrop) instance.ShowBackdrop(false);
        SceneManager.sceneLoaded += instance.OnSceneLoaded;
        return instance;
    }

    // The login scene may keep it; any other scene (the menu) ends it.
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "LoginScene") Dismiss();
    }

    public static void Dismiss()
    {
        if (instance == null) return;
        SceneManager.sceneLoaded -= instance.OnSceneLoaded;
        var go = instance.gameObject;
        instance = null;
        if (Application.isPlaying) Destroy(go); else DestroyImmediate(go);
    }

    private void Update()
    {
        if (Tip != null && Tip.gameObject.activeSelf) Tip.text = StartupTip.Display();
    }
}

// A local presentation of session restoration, never a substitute for server authentication.
public sealed class SavedSessionView : MonoBehaviour
{
    private Text status;
    private Button retry, signIn;
    private StartupOverlay overlay;

    // True when the tip has been typed out and has stayed readable for a moment.
    public bool TipSeen { get { return StartupTip.Seen; } }

    public static SavedSessionView Show(Transform parent, Action onRetry, Action onSignIn)
    {
        // The yellow start screen with the tip; no spinning logo.
        if (StartupOverlay.Instance == null) StartupTip.Reset();   // not coming from the start scene: a fresh tip
        StartupTip.Begin();
        var overlay = StartupOverlay.Ensure();
        var root = overlay.gameObject;
        var view = root.GetComponent<SavedSessionView>(); if (view == null) view = root.AddComponent<SavedSessionView>();
        view.overlay = overlay;
        if (view.status == null)
        {
            view.status = ChainGame.Label(root.transform, "", new Vector2(.12f, .29f), new Vector2(.88f, .38f), 28, new Color32(24, 24, 24, 255));
            view.retry = SprintUi.Button(root.transform, "Retry", new Vector2(.18f, .18f), new Vector2(.82f, .25f), () => onRetry());
            view.signIn = SprintUi.Button(root.transform, "Sign in", new Vector2(.18f, .08f), new Vector2(.82f, .15f), () => onSignIn());
        }
        view.Pending();
        return view;
    }

    public void Pending()
    {
        status.text = "";
        if (overlay != null && overlay.Tip != null) overlay.Tip.gameObject.SetActive(true);
        retry.gameObject.SetActive(false);
        signIn.gameObject.SetActive(false);
    }

    public void RetryAvailable()
    {
        status.text = "Your sign-in is saved.\nWaiting for a connection…";
        if (overlay != null && overlay.Tip != null) overlay.Tip.gameObject.SetActive(false);   // the buttons take that space
        retry.gameObject.SetActive(true);
        signIn.gameObject.SetActive(true);
    }

    public void Hide()
    {
        StartupOverlay.Dismiss();
    }
}
