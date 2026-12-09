using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Assets.Script.Constants;

// The first-run tours: short, step by step walks through Home and through each main screen. Every step dims the screen,
// lights up one part and explains it in a line or two. Each tour shows once per account, the first time that screen
// opens, and can all be shown again from Settings ("Show me around").
public static class Onboarding
{
    class Step { public string Title, Body, Target; public Step(string title, string body, string target) { Title = title; Body = body; Target = target; } }
    class Tour { public string Name; public Step[] Steps; public System.Func<MenuNavigation, Transform> Root; }

    static readonly Tour[] Tours =
    {
        new Tour { Name = "home", Root = m => m.homeScreen.transform, Steps = new[] {
            new Step("Welcome to Memotopia", "Your world of brain training, created by memory world-champion coach Idriz Zogaj. Let us take a quick look around.", null),
            new Step("Train", "Practise your memory with five games: Pairs, Boxes, Flash, Chain and Says. Four Focus games train your attention. And stay tuned, more games and areas will come.", "Training"),
            new Step("Challenge friends", "Pick a friend and a game, play your round and pass on the challenge. Or play live with online friends. Free accounts can start 3 challenges a day.", "Challenge"),
            new Step("Learn the techniques", "Introductions on the Major System and memory palaces techniques. Reading a tip will unlock new features in the games, so don’t skip! Some tips are for Premium users only.", "Tips"),
            new Step("Watch and learn", "Video lessons from your world memory champion coach, Idriz.", "Videos"),
            new Step("Follow your progress", "See your level, your XP, your badges, your world ranking and how you are improving.", "Statistics"),
            new Step("Your menu", "Open the menu for your account, Premium and inviting friends. In Settings you can choose how to train; with pictures, words, numbers or The Deck.", "OpenMenuBtn"),
            new Step("You are ready", "Start with Training. You can take this tour again any time from Settings.", null) } },
        new Tour { Name = "training", Root = m => m.trainingScreen.transform, Steps = new[] {
            new Step("Training", "Two kinds of games. Memory games train your memory and how to remember better. Focus games train how fast you think and react.", null),
            new Step("Memory games", "Pairs, Boxes, Flash, Chain and Says. Every game has 20 levels, and you earn stars on each one. The last level, “Memory athlete”, is for users who are experts in memory already.", "Pairs Btn"),
            new Step("Focus games", "Math, Boxes, Flash and Chain. Each round is 90 seconds, and a wrong answer costs a point.", "Focus PAIRS"),
            new Step("Pictures, words or cards", "Want to train with words, numbers or The Deck? Choose in Settings, in the menu on Home. Challenges always use pictures.", null),
            new Step("Go on, press a game", "Every game explains itself the first time you play it.", null) } },
        new Tour { Name = "challenge", Root = m => m.GetComponent<ChallengeNavigation>().challengeGameScreen.transform, Steps = new[] {
            new Step("Challenge a friend", "Play against your friends. You play your part and send it on, if they accept, then they play theirs.", null),
            new Step("Choose a game", "Tap a game to start. Challenges are played with pictures.", "Paris"),
            new Step("Pick someone", "Next you pick a friend, play your round and it is sent on. Your friend answers with Yes or No.", null),
            new Step("Play live", "Both online? Play live. A green frame around the game shows you are ahead. Red means you are trailing, so speed up your neurons! Grey (=) means level, and the number tells you by how many points. Every wrong tap costs one point, and the last three seconds pulse.", null),
            new Step("Free and Premium", "Free accounts can start 3 challenges a day. Premium gives you unlimited challenges.", null),
            new Step("Who wins?", "The most correct answers wins, and the fastest time breaks a tie. Finished matches are removed after a week.", null) } },
        new Tour { Name = "statistics", Root = m => m.statisticsScreen.transform, Steps = new[] {
            new Step("Your progress", "You earn XP in every game played, and the level goes up as you play.", "CirclesPanel"),
            new Step("Global score", "See how you rank among the best players in the world.", "GlobalScoreButton"),
            new Step("Achievements", "Earn badges for levels, games and special goals, such as “Memory Athlete”.", "AchievementsButton"),
            new Step("Your challenges", "How many challenges you have played, won and lost.", "ChallengeStatsPanel"),
            new Step("Time and stars", "How long you have trained and how many stars you have collected.", "LastTwoPanels") } },
        new Tour { Name = "tips", Root = m => m.tipsScreen.transform, Steps = new[] {
            new Step("Tips", "Short lessons from coach Idriz on how memory works and how to train it.", null),
            new Step("Free tips", "The “Link Method” and the “Fun Image” are free to read.", "LinkMethod"),
            new Step("Start with the Major System", "It turns numbers into pictures. Read it to earn a badge and unlock Help in the games.", "MajorSystem"),
            new Step("Premium tips", "Some parts may be behind a subscription. Tips such as “Memory Palace”, “Senses” and “Emotion” are Premium.", null) } },
        new Tour { Name = "videos", Root = m => m.videoScreen.transform, Steps = new[] {
            new Step("Videos", "Video lessons from coach Idriz. The videos are in landscape format.", null),
            new Step("Start here", "The introduction is free to watch.", "IntroVideo"),
            new Step("More lessons", "The longer lessons are Premium, and the short game guides are free.", null) } },
        new Tour { Name = "settings", Root = m => SettingsRoot(), Steps = new[] {
            new Step("Settings", "Make Memotopia yours. Everything here is saved on your account.", null),
            new Step("Train with", "Pick pictures, words, numbers, a mix or the whole deck of cards. This is only for training. Challenges always use pictures.", "Pictures"),
            new Step("Words, numbers and mix", "They unlock with the Memory Athlete badge: clear level 20 in any of the memory games to earn it!", "Words"),
            new Step("Major System", "Choose how many digits one picture or word stands for.", "2 digits"),
            new Step("More below", "Further down: switches for Help, Numbers on pictures, Word codes and Practice. Practice counts time upwards, with no achievements and no stop time. And “Show me around” plays these tours again.", null) } },
    };

    static Transform SettingsRoot() { var go = GameObject.Find("MemorySettings"); return go == null ? null : go.transform; }

    static Tour Find(string name) { foreach (var t in Tours) if (t.Name == name) return t; return null; }
    static string Key(string name) { return "tour." + name + ".v1." + (UserConstants.s_user == null ? 0 : UserConstants.s_user.ID); }
    public static bool Seen(string name) { try { return PlayerPrefs.GetInt(Key(name), 0) == 1; } catch (System.Exception) { return true; } }
    static void MarkSeen(string name) { try { PlayerPrefs.SetInt(Key(name), 1); PlayerPrefs.Save(); } catch (System.Exception) { } }

    // "Show me around" in Settings: every screen explains itself again the next time it is opened.
    public static void ResetAll() { try { foreach (var t in Tours) PlayerPrefs.DeleteKey(Key(t.Name)); PlayerPrefs.Save(); } catch (System.Exception) { } }

    // Waits a moment for the screen to settle, then shows its tour if this account has not seen it.
    public static IEnumerator Delayed(MenuNavigation menu, string name = "home", float wait = 1.2f)
    {
        yield return new WaitForSecondsRealtime(wait);
        var tour = Find(name);
        if (menu == null || tour == null || UserConstants.s_user == null || Seen(name) || GameObject.Find("App tour") != null) yield break;
        if (LiveRoom.InSession || SprintRuntime.Active) yield break;   // never in the middle of a live room or a match; it comes at the next normal visit
        Transform root = null;
        try { root = tour.Root(menu); } catch (System.Exception) { }
        if (root == null || !root.gameObject.activeInHierarchy) yield break;
        Run(menu, name, 0);
    }

    // Called when a screen opens.
    public static void OnScreen(string name)
    {
        var menu = Object.FindObjectOfType<MenuNavigation>();
        if (menu != null && !Seen(name)) menu.StartCoroutine(Delayed(menu, name, name == "challenge" ? 1f : 1.4f));
    }

    public static GameObject Run(MenuNavigation menu, string name, int first)
    {
        var tour = Find(name); var steps = tour.Steps; var root = tour.Root(menu);
        var canvas = root.GetComponentInParent<Canvas>().rootCanvas;
        var overlay = new GameObject("App tour", typeof(RectTransform));
        overlay.transform.SetParent(canvas.transform, false);
        var rect = (RectTransform)overlay.transform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
        overlay.transform.SetAsLastSibling();
        int index = first;
        System.Action show = null;
        show = () =>
        {
            for (int i = overlay.transform.childCount - 1; i >= 0; i--) { var old = overlay.transform.GetChild(i).gameObject; old.SetActive(false); Object.Destroy(old); }
            Draw(root, overlay, steps[index], index, steps.Length,
                () => { if (index < steps.Length - 1) { index++; show(); } else { MarkSeen(name); Object.Destroy(overlay); } },
                () => { index--; show(); },
                () => { MarkSeen(name); Object.Destroy(overlay); });
        };
        show();
        return overlay;
    }

    static RectTransform FindTarget(Transform root, string name)
    {
        if (name == null) return null;
        foreach (var t in root.GetComponentsInChildren<RectTransform>(false)) if (t.name == name) return t;
        return null;
    }

    static void Draw(Transform root, GameObject overlay, Step step, int index, int count, UnityEngine.Events.UnityAction next, UnityEngine.Events.UnityAction back, UnityEngine.Events.UnityAction skip)
    {
        var host = (RectTransform)overlay.transform;
        Canvas.ForceUpdateCanvases();
        Rect full = host.rect;
        var target = FindTarget(root, step.Target);
        Color dim = new Color(.09f, .05f, .2f, .78f);
        bool targetInUpperHalf = false;
        if (target == null) Block(host, full.xMin, full.yMin, full.xMax, full.yMax, dim);
        else
        {
            var corners = new Vector3[4]; target.GetWorldCorners(corners);
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (var c in corners) { var p = host.InverseTransformPoint(c); x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y); }
            float pad = Mathf.Max(10f, 0.012f * full.width); if (x1 - x0 < full.width * .2f) pad = full.width * .03f;
            x0 = Mathf.Max(full.xMin, x0 - pad); x1 = Mathf.Min(full.xMax, x1 + pad); y0 = Mathf.Max(full.yMin, y0 - pad); y1 = Mathf.Min(full.yMax, y1 + pad);
            Block(host, full.xMin, y1, full.xMax, full.yMax, dim); Block(host, full.xMin, full.yMin, full.xMax, y0, dim);
            Block(host, full.xMin, y0, x0, y1, dim); Block(host, x1, y0, full.xMax, y1, dim);
            var ring = new GameObject("Light", typeof(RectTransform), typeof(Image)); ring.transform.SetParent(host, false);
            var rr = (RectTransform)ring.transform; rr.anchorMin = rr.anchorMax = new Vector2(.5f, .5f); rr.pivot = Vector2.zero; rr.anchoredPosition = new Vector2(x0, y0); rr.sizeDelta = new Vector2(x1 - x0, y1 - y0);
            var ri = ring.GetComponent<Image>(); ri.sprite = UiArt.Soft(); ri.type = Image.Type.Sliced; ri.pixelsPerUnitMultiplier = 2f; ri.color = new Color(1f, 1f, 1f, 0f); ri.raycastTarget = false;
            var outline = ring.AddComponent<Outline>(); outline.effectColor = new Color(1f, 1f, 1f, .95f); outline.effectDistance = new Vector2(4f, 4f);
            targetInUpperHalf = (y0 + y1) / 2f > full.center.y;   // then the card sits at the bottom
        }
        // the card
        float cardH = 0.31f;
        float yMin = target == null ? .33f : (targetInUpperHalf ? .04f : .60f);
        var card = ChainGame.Panel(host, "Card", new Vector2(.05f, yMin), new Vector2(.95f, yMin + cardH - (target == null ? .02f : 0f)), Color.white);
        var cardImage = card.GetComponent<Image>(); cardImage.sprite = UiArt.Soft(); cardImage.type = Image.Type.Sliced; cardImage.pixelsPerUnitMultiplier = 2.2f;
        var title = ChainGame.Label(card.transform, step.Title, new Vector2(.06f, .72f), new Vector2(.94f, .94f), 46, new Color32(43, 43, 58, 255)); title.fontStyle = FontStyle.Bold; title.alignment = TextAnchor.MiddleLeft;
        var body = ChainGame.Label(card.transform, step.Body, new Vector2(.06f, .38f), new Vector2(.94f, .72f), 30, new Color32(90, 88, 110, 255)); body.alignment = TextAnchor.UpperLeft; body.resizeTextMinSize = 20;
        // step dots
        for (int i = 0; i < count; i++)
        {
            float x = .06f + i * .035f;
            var dot = ChainGame.Panel(card.transform, "Dot", new Vector2(x, .26f), new Vector2(x + .02f, .26f), i == index ? new Color32(123, 31, 255, 255) : new Color32(214, 208, 236, 255));
            var dr = (RectTransform)dot.transform; dr.sizeDelta = new Vector2(16, 16); dr.pivot = new Vector2(0f, .5f); var di = dot.GetComponent<Image>(); di.sprite = UiArt.Soft(); di.type = Image.Type.Sliced; di.pixelsPerUnitMultiplier = 1f; di.raycastTarget = false;
        }
        bool last = index == count - 1;
        Pill(card.transform, last ? "Let's go" : (index == 0 ? "Show me" : "Next"), new Vector2(.55f, .05f), new Vector2(.94f, .22f), new Color32(123, 31, 255, 255), Color.white, next);
        if (index > 0 && !last) Pill(card.transform, "Back", new Vector2(.30f, .05f), new Vector2(.51f, .22f), new Color32(236, 231, 255, 255), new Color32(43, 43, 58, 255), back);
        if (!last) Pill(card.transform, "Skip", new Vector2(.06f, .05f), new Vector2(.26f, .22f), Color.clear, new Color32(120, 120, 135, 255), skip);
    }

    // A dark rectangle between two corners of the overlay; it also catches taps so nothing behind the tour is pressed.
    static void Block(RectTransform host, float x0, float y0, float x1, float y1, Color color)
    {
        if (x1 - x0 < 1f || y1 - y0 < 1f) return;
        var go = new GameObject("Dim", typeof(RectTransform), typeof(Image)); go.transform.SetParent(host, false);
        var r = (RectTransform)go.transform; r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.pivot = Vector2.zero; r.anchoredPosition = new Vector2(x0, y0); r.sizeDelta = new Vector2(x1 - x0, y1 - y0);
        go.GetComponent<Image>().color = color;
    }

    static void Pill(Transform parent, string label, Vector2 min, Vector2 max, Color back, Color ink, UnityEngine.Events.UnityAction action)
    {
        var go = ChainGame.Panel(parent, label, min, max, back);
        var image = go.GetComponent<Image>(); image.sprite = UiArt.Soft(); image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = 1.6f;
        var button = go.AddComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(action);
        var text = ChainGame.Label(go.transform, label, new Vector2(.04f, .06f), new Vector2(.96f, .94f), 32, ink); text.fontStyle = FontStyle.Bold;
    }
}
