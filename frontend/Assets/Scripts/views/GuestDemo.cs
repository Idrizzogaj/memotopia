using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// "Try a game first": on the login screen a visitor can play one round of a Focus game without an account. It never
// saves anything and never talks to the server. When the round ends, a friendly card invites them to log in for more.
public static class GuestDemo
{
    public static bool Active;
    static GameObject panel;
    static RectTransform host;
    static Canvas canvas;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook() { SceneManager.sceneLoaded += (scene, mode) => { if (scene.name == "LoginScene") StartAttach(); }; StartAttach(); }

    static void StartAttach()
    {
        if (SceneManager.GetActiveScene().name != "LoginScene") return;
        var runner = new GameObject("Guest demo runner"); runner.AddComponent<Runner>();
    }

    class Runner : MonoBehaviour
    {
        IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(0.6f);
            var found = GameObject.Find("Canvas");   // the login screen's canvas (LoadingCanvas is another one)
            var c = found == null ? null : found.GetComponent<Canvas>();
            if (c != null) Attach(c.rootCanvas);
            Destroy(gameObject);
        }
    }

    // Puts the "Try a game first" button on the login screen's canvas.
    public static void Attach(Canvas root)
    {
        if (root == null || root.transform.Find("Try a game first") != null) return;
        canvas = root;
        var go = ChainGame.Panel(root.transform, "Try a game first", new Vector2(.2f, .02f), new Vector2(.8f, .07f), new Color32(255, 196, 64, 255));
        var image = go.GetComponent<Image>(); image.sprite = UiArt.Soft(); image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = 1.6f;
        var button = go.AddComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(Start);
        var label = ChainGame.Label(go.transform, "Try a game first", new Vector2(.04f, .08f), new Vector2(.96f, .92f), 38, new Color32(43, 43, 58, 255)); label.fontStyle = FontStyle.Bold;
        go.transform.SetAsLastSibling();
        go.AddComponent<OnlyOnLogin>();
    }

    // The button is only shown while the Login page itself is showing (not Sign up or Forgot password).
    class OnlyOnLogin : MonoBehaviour
    {
        float next;
        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.25f;
            var screen = canvas == null ? null : canvas.transform.Find("LoginScreen");
            bool show = screen != null && screen.gameObject.activeInHierarchy && panel == null;
            foreach (var g in GetComponentsInChildren<Graphic>(true)) g.enabled = show;
            var b = GetComponent<Button>(); if (b != null) b.interactable = show;
        }
    }

    static void Start()
    {
        if (canvas == null || panel != null) return;
        panel = ChainGame.Panel(canvas.transform, "Guest demo", Vector2.zero, Vector2.one, Color.white);
        panel.transform.SetAsLastSibling();
        host = (RectTransform)panel.transform;
        panel.AddComponent<Watch>();
        Active = true;
        FocusGame.Open(host, 2);   // Flash: watch the numbers, then tap them in order
    }

    // Closes the demo when the game's own screen has gone (the player pressed Home or the back arrow).
    class Watch : MonoBehaviour
    {
        float born;
        void OnEnable() { born = Time.realtimeSinceStartup; }
        void Update() { if (Time.realtimeSinceStartup - born > 1f && transform.childCount == 0) End(); }
    }

    static void End()
    {
        Active = false;
        if (panel != null) Object.Destroy(panel);
        panel = null;
    }

    // Called by the game when the round is over.
    public static void Result(int score, int correct, int errors)
    {
        if (host == null) return;
        var dim = ChainGame.Panel(host, "Guest result", Vector2.zero, Vector2.one, new Color(.09f, .05f, .2f, .72f));
        var card = ChainGame.Panel(dim.transform, "Card", new Vector2(.07f, .3f), new Vector2(.93f, .7f), Color.white);
        var ci = card.GetComponent<Image>(); ci.sprite = UiArt.Soft(); ci.type = Image.Type.Sliced; ci.pixelsPerUnitMultiplier = 2.2f;
        var title = ChainGame.Label(card.transform, "That was fun, right?", new Vector2(.06f, .76f), new Vector2(.94f, .95f), 52, new Color32(43, 43, 58, 255)); title.fontStyle = FontStyle.Bold;
        var scoreLine = ChainGame.Label(card.transform, "Your score: " + score + "   ·   " + correct + " correct", new Vector2(.06f, .62f), new Vector2(.94f, .76f), 34, new Color32(123, 31, 255, 255)); scoreLine.fontStyle = FontStyle.Bold;
        var more = ChainGame.Label(card.transform, "Log in to keep your score, play nine more games, challenge your friends and collect badges.", new Vector2(.08f, .34f), new Vector2(.92f, .62f), 32, new Color32(90, 88, 110, 255)); more.resizeTextMinSize = 20;
        Pill(card.transform, "Log in to play more", new Vector2(.08f, .17f), new Vector2(.92f, .31f), new Color32(123, 31, 255, 255), Color.white, () => End());
        Pill(card.transform, "Play again", new Vector2(.08f, .03f), new Vector2(.92f, .15f), new Color32(236, 231, 255, 255), new Color32(43, 43, 58, 255), () => { Object.Destroy(dim); var game = host.GetComponent<FocusGame>(); if (game != null) game.Begin(); });
    }

    static void Pill(Transform parent, string label, Vector2 min, Vector2 max, Color back, Color ink, UnityEngine.Events.UnityAction action)
    {
        var go = ChainGame.Panel(parent, label, min, max, back);
        var image = go.GetComponent<Image>(); image.sprite = UiArt.Soft(); image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = 1.6f;
        var button = go.AddComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(action);
        var text = ChainGame.Label(go.transform, label, new Vector2(.04f, .06f), new Vector2(.96f, .94f), 34, ink); text.fontStyle = FontStyle.Bold;
    }
}
