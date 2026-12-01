using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Assets.Script.Constants;

// The first-run tour: a short, step by step walk through Home. Each step dims the screen, lights up one part of Home and
// explains it in one or two lines. It shows once per account and can be started again from Settings.
public static class Onboarding
{
    class Step { public string Title, Body, Target; public Step(string title, string body, string target) { Title = title; Body = body; Target = target; } }

    static readonly Step[] Steps =
    {
        new Step("Welcome to Memotopia", "Your world of brain training, made by world-champion memory coach Idriz Zogaj. Let us take a quick look around.", null),
        new Step("Train", "Practise your memory with five games: Pairs, Boxes, Flash, Chain and Says. Four fast Focus games train your attention. Every game has 20 levels.", "Training"),
        new Step("Challenge friends", "Pick a friend and a game, play your round and send it on. Or play live when you are both online.", "Challenge"),
        new Step("Learn the technique", "Short lessons on the Major System and memory palaces. Reading a tip can unlock new things in the games.", "Tips"),
        new Step("Watch and learn", "Video lessons from Idriz, your memory coach.", "Videos"),
        new Step("Follow your progress", "See your level, your XP, your badges and how you are improving.", "Statistics"),
        new Step("Your menu", "Open the menu for your account, Premium and inviting friends. In Settings you choose whether to train with pictures, words, numbers or The Deck.", "OpenMenuBtn"),
        new Step("You are ready", "Start with Training. You can take this tour again any time from Settings.", null),
    };

    static string Key { get { return "tour.v1." + (UserConstants.s_user == null ? 0 : UserConstants.s_user.ID); } }
    public static bool Seen { get { try { return PlayerPrefs.GetInt(Key, 0) == 1; } catch (System.Exception) { return true; } } }
    static void MarkSeen() { try { PlayerPrefs.SetInt(Key, 1); PlayerPrefs.Save(); } catch (System.Exception) { } }

    // Called from the menu: waits a moment for Home to settle, then shows the tour to a new account.
    public static IEnumerator Delayed(MenuNavigation menu)
    {
        yield return new WaitForSecondsRealtime(1.2f);
        if (menu == null || menu.homeScreen == null || !menu.homeScreen.activeInHierarchy || UserConstants.s_user == null || Seen) yield break;
        Run(menu, 0);
    }

    public static GameObject Run(MenuNavigation menu, int first)
    {
        var canvas = menu.homeScreen.GetComponentInParent<Canvas>().rootCanvas;
        var overlay = new GameObject("App tour", typeof(RectTransform));
        overlay.transform.SetParent(canvas.transform, false);
        var rect = (RectTransform)overlay.transform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
        overlay.transform.SetAsLastSibling();
        int index = first;
        System.Action show = null;
        show = () =>
        {
            for (int i = overlay.transform.childCount - 1; i >= 0; i--) { var old = overlay.transform.GetChild(i).gameObject; old.SetActive(false); Object.Destroy(old); }
            Draw(menu, overlay, Steps[index], index, Steps.Length,
                () => { if (index < Steps.Length - 1) { index++; show(); } else { MarkSeen(); Object.Destroy(overlay); } },
                () => { index--; show(); },
                () => { MarkSeen(); Object.Destroy(overlay); });
        };
        show();
        return overlay;
    }

    static RectTransform FindTarget(MenuNavigation menu, string name)
    {
        if (name == null) return null;
        foreach (var t in menu.homeScreen.GetComponentsInChildren<RectTransform>(false)) if (t.name == name) return t;
        return null;
    }

    static void Draw(MenuNavigation menu, GameObject overlay, Step step, int index, int count, UnityEngine.Events.UnityAction next, UnityEngine.Events.UnityAction back, UnityEngine.Events.UnityAction skip)
    {
        var host = (RectTransform)overlay.transform;
        Canvas.ForceUpdateCanvases();
        Rect full = host.rect;
        var target = FindTarget(menu, step.Target);
        Color dim = new Color(.09f, .05f, .2f, .78f);
        bool lower = false;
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
            lower = (y0 + y1) / 2f > full.center.y;   // target in the upper half: card at the bottom
        }
        bool top = target != null && !lower;
        // the card
        float cardH = 0.31f;
        float yMin = target == null ? .33f : (lower ? .04f : .60f);
        var card = ChainGame.Panel(host, "Card", new Vector2(.05f, yMin), new Vector2(.95f, yMin + cardH - (target == null ? .02f : 0f)), Color.white);
        var cardImage = card.GetComponent<Image>(); cardImage.sprite = UiArt.Soft(); cardImage.type = Image.Type.Sliced; cardImage.pixelsPerUnitMultiplier = 2.2f;
        top = false;
        var title = ChainGame.Label(card.transform, step.Title, new Vector2(.06f, .72f), new Vector2(.94f, .94f), 46, new Color32(43, 43, 58, 255)); title.fontStyle = FontStyle.Bold; title.alignment = TextAnchor.MiddleLeft;
        var body = ChainGame.Label(card.transform, step.Body, new Vector2(.06f, .38f), new Vector2(.94f, .72f), 30, new Color32(90, 88, 110, 255)); body.alignment = TextAnchor.UpperLeft; body.resizeTextMinSize = 20;
        // step dots
        for (int i = 0; i < count; i++)
        {
            var dot = ChainGame.Panel(card.transform, "Dot", new Vector2(.06f + i * .035f, .26f), new Vector2(.06f + i * .035f + .02f, .26f), i == index ? new Color32(123, 31, 255, 255) : new Color32(214, 208, 236, 255));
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
