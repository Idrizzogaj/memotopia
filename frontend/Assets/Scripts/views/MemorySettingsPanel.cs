using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Settings screen (the existing Settings entry opens it). Big picture tiles choose what Training is played with,
/// switches handle the extras. Challenges ignore all of this and always use pictures.
/// </summary>
public class MemorySettingsPanel : MonoBehaviour
{
    private GameObject overlay;
    private RectTransform content;
    private ScrollRect scroll;
    private string hint;
    private const string Marker = "MemorySettingsEntry";
    private static readonly Color Ink = new Color32(43, 43, 58, 255), Muted = new Color32(120, 120, 135, 255), Purple = new Color32(123, 31, 255, 255), Page = new Color32(247, 245, 255, 255), LockedTone = new Color32(226, 226, 234, 255), LockInk = new Color32(115, 115, 140, 255);
    private static readonly Color Blue = new Color32(28, 168, 205, 255), Pink = new Color32(214, 24, 90, 255), Orange = new Color32(240, 138, 40, 255), Green = new Color32(60, 170, 90, 255), Red = new Color32(190, 25, 55, 255), Violet = new Color32(106, 28, 225, 255);

    public static void Ensure(MenuNavigation menu)
    {
        if (menu == null || menu.sideMenu == null) return;
        var host = menu.GetComponent<MemorySettingsPanel>() ?? menu.gameObject.AddComponent<MemorySettingsPanel>();
        foreach (var entry in menu.sideMenu.GetComponentsInChildren<RectTransform>(true))
        {
            if (entry.name != "Settings") continue;
            var image = entry.GetComponent<Image>() ?? entry.gameObject.AddComponent<Image>();
            image.color = Color.clear;
            var b = entry.GetComponent<Button>() ?? entry.gameObject.AddComponent<Button>();
            b.targetGraphic = image;
            b.onClick = new Button.ButtonClickedEvent();
            b.onClick.AddListener(host.Open);
            if (b.transform.Find(Marker) == null)
            {
                var marker = new GameObject(Marker);
                marker.transform.SetParent(b.transform, false);
            }
            entry.gameObject.SetActive(true);
        }
    }
    public static bool IsEntry(Button button) { return button.transform.Find(Marker) != null; }

    public void Open()
    {
        if (overlay != null) { overlay.SetActive(true); overlay.transform.SetAsLastSibling(); hint = null; Rebuild(); return; }
        var canvas = GetComponent<MenuNavigation>().sideMenu.GetComponentInParent<Canvas>().rootCanvas;
        overlay = ChainGame.Panel(canvas.transform, "MemorySettings", Vector2.zero, Vector2.one, Page);
        var heading = ChainGame.Label(overlay.transform, "Settings", new Vector2(.2f, .915f), new Vector2(.8f, .975f), 50, Ink); heading.fontStyle = FontStyle.Bold;
        SprintUi.Back(overlay.transform, () => { overlay.SetActive(false); RefreshBars(); });
        scroll = SprintUi.Scroll(overlay.transform, "Scroll", new Vector2(.05f, .02f), new Vector2(.95f, .9f));
        content = scroll.content;
        var layout = content.GetComponent<VerticalLayoutGroup>(); layout.spacing = 16; layout.padding = new RectOffset(4, 4, 8, 40);
        hint = null;
        Rebuild();
        Onboarding.OnScreen("settings");
    }

    private void Rebuild()
    {
        float keep = content.anchoredPosition.y;
        for (int i = content.childCount - 1; i >= 0; i--) { var old = content.GetChild(i).gameObject; old.SetActive(false); Destroy(old); }
        var selected = CardFaces.Selected;
        bool deck = (selected & CardFaces.Choice.Deck) != 0, advanced = CardFaces.AdvancedUnlocked, mix = (selected & CardFaces.Choice.Random) != 0;
        bool threeDigits = MemorySettings.Digits == 3 && advanced;

        Heading("Train with", "Only for training. Challenges always use pictures.");
        var first = Row(3, false);
        Tile(first, "set_pictures", "Pictures", Blue, (selected & CardFaces.Choice.Images) != 0 && !deck, false, () => { if (threeDigits) { hint = "The 100 pictures use 00-99. Choose 2 digits below to play with pictures."; Rebuild(); return; } Pick(CardFaces.Choice.Images); });
        Tile(first, "set_words", "Words", Pink, (selected & CardFaces.Choice.Words) != 0 && !deck && !mix, !advanced, () => Pick(CardFaces.Choice.Words));
        Tile(first, "set_numbers", "Numbers", Orange, (selected & CardFaces.Choice.Numbers) != 0 && !deck && !mix, !advanced, () => Pick(CardFaces.Choice.Numbers));
        var second = Row(2, true);
        Tile(second, "set_mix", "Mix", Green, mix && !deck, !advanced, () => Pick(CardFaces.Choice.Random));
        Tile(second, "set_deck", "The Deck", Red, deck, false, () => Pick(CardFaces.Choice.Deck));
        if (!advanced) Note("Words, Numbers and Mix unlock with the Memory Athlete badge: clear level 20 in Pairs, Flash or Boxes to earn the badge.");
        else if (!deck && !mix) Note("Tap more than one to play with a mix of them.");

        if (deck)
        {
            Heading("Show the cards as", "How every card of The Deck looks.");
            var a = Row(3, false);
            Tile(a, "set_pictures", "Pictures", Blue, MemorySettings.DeckMode == DeckDisplay.Images, false, () => Show(DeckDisplay.Images));
            Tile(a, "set_deck", "Cards", Red, MemorySettings.DeckMode == DeckDisplay.Cards, false, () => Show(DeckDisplay.Cards));
            Tile(a, "set_words", "Words", Pink, MemorySettings.DeckMode == DeckDisplay.Words, false, () => Show(DeckDisplay.Words));
            var b = Row(2, true);
            Tile(b, "help", "Help", Violet, MemorySettings.DeckMode == DeckDisplay.Decode, false, () => Show(DeckDisplay.Decode));
            Tile(b, "set_mix", "Mix", Green, MemorySettings.DeckMode == DeckDisplay.Random, false, () => Show(DeckDisplay.Random));
        }

        Heading("Major System", "How many digits one picture, word or number stands for.");
        var digits = Row(2, false, 170);
        Option(digits, "2 digits", "00-99", !threeDigits, false, () => SetDigits(2));
        Option(digits, "3 digits", "000-999", threeDigits, !advanced, () => SetDigits(3));
        if (!advanced) Note("3 digits unlock with the Memory Athlete badge.");

        Heading("Extras", null);
        bool help = (selected & CardFaces.Choice.Help) != 0 && !deck;
        Switch("help", "Help", "Tap the “?” in a game to see what the picture stands for.", Violet, help, !CardFaces.HelpUnlocked, () => { if (!CardFaces.HelpUnlocked) { hint = "Help unlocks when you read the Major System tip (Tips)."; Rebuild(); return; } hint = null; CardFaces.Selected = CardFaces.Selected ^ CardFaces.Choice.Help; Rebuild(); });
        Switch("set_numbers", "Numbers on pictures", "Show the number on every picture.", Orange, MemorySettings.ShowImageNumbers, false, () => { MemorySettings.ShowImageNumbers = !MemorySettings.ShowImageNumbers; Rebuild(); });
        Switch("set_words", "Word codes", "Show the word code (" + (MemorySettings.Digits == 3 ? "000-999" : "00-99") + ") on every card.", Pink, MemorySettings.ShowWordNumbers, false, () => { MemorySettings.ShowWordNumbers = !MemorySettings.ShowWordNumbers; Rebuild(); });
        Switch("set_practice", "Practice", "Count time upwards, no achievements. Challenges stay timed.", Blue, MemorySettings.Practice, false, () => { MemorySettings.Practice = !MemorySettings.Practice; Rebuild(); });
        if (hint != null) Note(hint);

        Heading("More", null);
        Bar("Show me around", "The app tour, step by step", new Color32(214, 238, 247, 255), () => { overlay.SetActive(false); Onboarding.ResetAll(); Onboarding.Run(GetComponent<MenuNavigation>(), "home", 0); });
        Bar("Meet the creator", "More from Zogaj", new Color32(253, 191, 80, 255), () => CreatorPage.Open(GetComponent<MenuNavigation>()));
        Bar("Open-source credits", "Licences of the words and cards", new Color32(226, 220, 250, 255), Credits);
        Bar("The science behind memory", scienceOpen ? "Tap a study to read it" : "The research behind the tips", new Color32(214, 238, 247, 255), () => { scienceOpen = !scienceOpen; Rebuild(); });
        if (scienceOpen)
            foreach (var r in Science)
            {
                var url = r[2];
                Bar(r[0], r[1], new Color32(236, 244, 250, 255), () => UrlOpener.Open(url));
            }
        var version = Text("Memotopia · " + AppVersion.Label, 26, 60); version.color = Muted; version.alignment = TextAnchor.MiddleCenter;
        Canvas.ForceUpdateCanvases();
        content.anchoredPosition = new Vector2(content.anchoredPosition.x, keep);
    }

    private void Pick(CardFaces.Choice choice) { hint = null; SelectContent(choice); Rebuild(); RefreshBars(); }
    private void Show(DeckDisplay mode) { MemorySettings.DeckMode = mode; Rebuild(); RefreshBars(); }

    private static Image Soft(Image image, float multiplier = 2.6f) { image.sprite = UiArt.Soft(); image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = multiplier; return image; }

    private void Heading(string title, string sub)
    {
        var t = Text(title, 40, sub == null ? 70 : 60); t.fontStyle = FontStyle.Bold; t.color = Ink;
        if (sub != null) { var n = Text(sub, 27, 44); n.color = Muted; }
    }
    private void Note(string text) { var n = Text(text, 26, 80); n.color = Muted; n.resizeTextForBestFit = true; n.resizeTextMinSize = 20; n.resizeTextMaxSize = 26; }

    private Text Text(string value, int size, float height)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(Text), typeof(LayoutElement)); go.transform.SetParent(content, false);
        var t = go.GetComponent<Text>(); t.font = UiArt.Font; t.text = value; t.fontSize = size; t.color = Ink; t.alignment = TextAnchor.MiddleLeft; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        go.GetComponent<LayoutElement>().preferredHeight = height;
        return t;
    }

    // A row of equal tiles; a short row is centred between two half-width spacers.
    private RectTransform Row(int count, bool centred, float height = 270)
    {
        var go = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement)); go.transform.SetParent(content, false);
        var h = go.GetComponent<HorizontalLayoutGroup>(); h.spacing = 18; h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = true;
        go.GetComponent<LayoutElement>().preferredHeight = height;
        if (centred) { Spacer(go.transform, "Space"); Spacer(go.transform, "SpaceEnd"); }
        return (RectTransform)go.transform;
    }
    private static void Spacer(Transform parent, string name)
    {
        var sp = new GameObject(name, typeof(RectTransform), typeof(LayoutElement)); sp.transform.SetParent(parent, false);
        var l = sp.GetComponent<LayoutElement>(); l.flexibleWidth = .5f; l.preferredWidth = 0;
    }

    // A coloured tile: icon on top, name below. Chosen = purple ring and a tick; locked = grey with a lock.
    private void Tile(RectTransform row, string icon, string label, Color tone, bool chosen, bool locked, UnityEngine.Events.UnityAction action)
    {
        var ring = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement)); ring.transform.SetParent(row, false);
        var ringImage = Soft(ring.GetComponent<Image>(), 2.2f); ringImage.color = chosen ? Purple : new Color(1, 1, 1, 0);
        var le = ring.GetComponent<LayoutElement>(); le.flexibleWidth = 1; le.preferredWidth = 0;
        if (row.Find("SpaceEnd") != null) ring.transform.SetSiblingIndex(row.childCount - 2);
        ring.GetComponent<Button>().targetGraphic = ringImage; ring.GetComponent<Button>().onClick.AddListener(action);
        var inner = ChainGame.Panel(ring.transform, "Tile", Vector2.zero, Vector2.one, locked ? LockedTone : tone);
        var ir = (RectTransform)inner.transform; float pad = 8; ir.offsetMin = new Vector2(pad, pad); ir.offsetMax = new Vector2(-pad, -pad);
        Soft(inner.GetComponent<Image>(), 2.4f).raycastTarget = false;
        var pic = UiArt.IconImage(inner.transform, icon, new Vector2(.2f, .34f), new Vector2(.8f, .92f)); if (locked) pic.color = new Color(1f, 1f, 1f, .6f);
        var name = ChainGame.Label(inner.transform, label, new Vector2(.04f, .06f), new Vector2(.96f, .3f), 34, locked ? LockInk : Color.white); name.fontStyle = FontStyle.Bold;
        if (locked) UiArt.IconImage(inner.transform, "set_lock", new Vector2(.64f, .64f), new Vector2(.92f, .92f)).color = LockInk;
        if (chosen) Tick(ring.transform);
    }

    // Round purple badge with a white tick on the top right corner of a chosen tile.
    private static void Tick(Transform parent)
    {
        var badge = ChainGame.Panel(parent, "Tick", new Vector2(1f, 1f), new Vector2(1f, 1f), Purple); var br = (RectTransform)badge.transform;
        br.pivot = new Vector2(.5f, .5f); br.sizeDelta = new Vector2(64, 64); br.anchoredPosition = new Vector2(-30, -30);
        Soft(badge.GetComponent<Image>(), 1f).raycastTarget = false;
        // short arm down to the right, long arm up to the right; the pair is centred on the badge
        Arm(badge.transform, new Vector2(-9f, -5f), new Vector2(18, 7), -50f);
        Arm(badge.transform, new Vector2(8f, 2f), new Vector2(32, 7), 52f);
    }
    private static void Arm(Transform parent, Vector2 at, Vector2 size, float angle)
    {
        var bar = ChainGame.Panel(parent, "Arm", new Vector2(.5f, .5f), new Vector2(.5f, .5f), Color.white); var r = (RectTransform)bar.transform;
        r.sizeDelta = size; r.anchoredPosition = at; r.localRotation = Quaternion.Euler(0, 0, angle); bar.GetComponent<Image>().raycastTarget = false;
    }

    // Wide pill with two lines of text (the digits).
    private void Option(RectTransform row, string title, string sub, bool chosen, bool locked, UnityEngine.Events.UnityAction action)
    {
        var go = new GameObject(title, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement)); go.transform.SetParent(row, false);
        var image = Soft(go.GetComponent<Image>()); image.color = locked ? LockedTone : chosen ? Purple : (Color)new Color32(236, 231, 255, 255);
        var le = go.GetComponent<LayoutElement>(); le.flexibleWidth = 1; le.preferredWidth = 0;
        go.GetComponent<Button>().targetGraphic = image; go.GetComponent<Button>().onClick.AddListener(action);
        var a = ChainGame.Label(go.transform, title, new Vector2(.05f, .5f), new Vector2(.95f, .88f), 40, chosen && !locked ? Color.white : locked ? LockInk : Ink); a.fontStyle = FontStyle.Bold;
        ChainGame.Label(go.transform, sub, new Vector2(.05f, .14f), new Vector2(.95f, .5f), 32, chosen && !locked ? (Color)new Color32(226, 214, 255, 255) : Muted);
        if (locked) UiArt.IconImage(go.transform, "set_lock", new Vector2(.76f, .58f), new Vector2(.94f, .9f)).color = LockInk;
    }

    // Full-width row: round coloured icon, title, one line of help, on/off switch.
    private void Switch(string icon, string title, string sub, Color tone, bool on, bool locked, UnityEngine.Events.UnityAction action)
    {
        var go = new GameObject(title, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement)); go.transform.SetParent(content, false);
        var image = Soft(go.GetComponent<Image>()); image.color = Color.white; go.GetComponent<LayoutElement>().preferredHeight = 150;
        go.GetComponent<Button>().targetGraphic = image; go.GetComponent<Button>().onClick.AddListener(action);
        var chip = ChainGame.Panel(go.transform, "Icon", new Vector2(0, .5f), new Vector2(0, .5f), locked ? LockedTone : tone); var cr = (RectTransform)chip.transform;
        cr.pivot = new Vector2(0, .5f); cr.sizeDelta = new Vector2(100, 100); cr.anchoredPosition = new Vector2(24, 0); Soft(chip.GetComponent<Image>(), 1f).raycastTarget = false;
        var pic = UiArt.IconImage(chip.transform, locked ? "set_lock" : icon, new Vector2(.14f, .14f), new Vector2(.86f, .86f)); pic.color = locked ? LockInk : Color.white;
        var t = ChainGame.Label(go.transform, title, new Vector2(.21f, .5f), new Vector2(.76f, .9f), 36, locked ? LockInk : Ink); t.fontStyle = FontStyle.Bold; t.alignment = TextAnchor.LowerLeft;
        var d = ChainGame.Label(go.transform, sub, new Vector2(.21f, .08f), new Vector2(.76f, .52f), 25, Muted); d.alignment = TextAnchor.UpperLeft; d.resizeTextMinSize = 18;
        bool lit = on && !locked;
        var track = ChainGame.Panel(go.transform, "Switch", new Vector2(1, .5f), new Vector2(1, .5f), lit ? Purple : (Color)new Color32(208, 204, 222, 255)); var tr = (RectTransform)track.transform;
        tr.pivot = new Vector2(1, .5f); tr.sizeDelta = new Vector2(116, 64); tr.anchoredPosition = new Vector2(-28, 0); Soft(track.GetComponent<Image>(), 1f).raycastTarget = false;
        float side = lit ? 1f : 0f;
        var knob = ChainGame.Panel(track.transform, "Knob", new Vector2(side, .5f), new Vector2(side, .5f), Color.white); var kr = (RectTransform)knob.transform;
        kr.pivot = new Vector2(side, .5f); kr.sizeDelta = new Vector2(52, 52); kr.anchoredPosition = new Vector2(lit ? -6 : 6, 0); Soft(knob.GetComponent<Image>(), 1f).raycastTarget = false;
    }

    // Full-width tappable bar.
    private void Bar(string title, string sub, Color tone, UnityEngine.Events.UnityAction action)
    {
        var go = new GameObject(title, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement)); go.transform.SetParent(content, false);
        var image = Soft(go.GetComponent<Image>()); image.color = tone; go.GetComponent<LayoutElement>().preferredHeight = 120;
        go.GetComponent<Button>().targetGraphic = image; go.GetComponent<Button>().onClick.AddListener(action);
        var t = ChainGame.Label(go.transform, title, new Vector2(.06f, .5f), new Vector2(.94f, .88f), 38, Ink); t.fontStyle = FontStyle.Bold; t.alignment = TextAnchor.LowerLeft;
        var d = ChainGame.Label(go.transform, sub, new Vector2(.06f, .12f), new Vector2(.94f, .5f), 27, new Color32(80, 70, 110, 255)); d.alignment = TextAnchor.UpperLeft;
    }

    private void SelectContent(CardFaces.Choice choice)
    {
        var current = CardFaces.Selected;
        if (choice == CardFaces.Choice.Deck) { CardFaces.Selected = (current & CardFaces.Choice.Deck) != 0 ? CardFaces.Choice.Images : choice; return; }
        if (choice == CardFaces.Choice.Random)
        {
            CardFaces.Selected = (current & choice) != 0 ? CardFaces.Choice.Images : (current & CardFaces.Choice.Help) | choice;
            return;
        }
        current &= ~(CardFaces.Choice.Deck | CardFaces.Choice.Random);
        CardFaces.Selected = current ^ choice;
    }
    private bool scienceOpen;
    // Title, plain claim and where it was published. Each link was checked against the publisher record (Crossref) before it was added.
    private static readonly string[][] Science =
    {
        new[] { "The method of loci, trained in an app", "Sandberg, Zogaj et al. 2021, J Gerontology B", "https://doi.org/10.1093/geronb/gbaa216" },
        new[] { "Loci training transfers across ages", "Sandberg, Zogaj et al. 2023, J Cogn Enhancement", "https://doi.org/10.1007/s41465-023-00273-y" },
        new[] { "Testing beats re-reading", "Roediger & Karpicke 2006, Psychological Science", "https://doi.org/10.1111/j.1467-9280.2006.01693.x" },
        new[] { "Spread your practice out", "Cepeda et al. 2006, Psychological Bulletin", "https://doi.org/10.1037/0033-2909.132.3.354" },
        new[] { "Sleep strengthens memories", "Abel et al. 2013, Current Biology", "https://doi.org/10.1016/j.cub.2013.07.025" },
        new[] { "The brain replays learning in sleep", "Denis & Cairney 2023, Emerging Topics in Life Sciences", "https://doi.org/10.1042/ETLS20230109" },
        new[] { "Memory training changes the brain", "Dresler et al. 2017, Neuron", "https://doi.org/10.1016/j.neuron.2017.02.003" },
    };
    private void Credits()
    {
        // The licence texts live on the website; the bundled copy below is only the offline fallback.
        if (Application.internetReachability != NetworkReachability.NotReachable) { UrlOpener.Open("https://www.memotopia.com/licenses.html"); return; }
        if (content.Find("LicenseCredits") != null) return;
        foreach (var path in new[] { "Licenses/CMUDICT-LICENSE", "Licenses/WORDNET-LICENSE", "Licenses/CLASSIC-DECK-CC0" })
        {
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null) continue;
            var text = Text(asset.text, 22, 100);
            if (content.Find("LicenseCredits") == null) text.name = "LicenseCredits";
            text.gameObject.GetComponent<LayoutElement>().preferredHeight = -1;
        }
        // The reaction pictures: attribution required by CC BY 4.0 (it no longer sits under the icons in the game).
        var emoji = Text("Emoji graphics: Twemoji, copyright Twitter, Inc. and other contributors, licensed CC BY 4.0 (creativecommons.org/licenses/by/4.0). Source: github.com/twitter/twemoji", 22, 100);
        emoji.gameObject.GetComponent<LayoutElement>().preferredHeight = -1;
        Canvas.ForceUpdateCanvases();
    }
    private void SetDigits(int digits) { hint = null; MemorySettings.Digits = digits; CardFaces.Selected = CardFaces.Selected; Rebuild(); RefreshBars(); }
    private void RefreshBars() { foreach (var bar in FindObjectsOfType<ContentSelectorBar>()) bar.RefreshFromSettings(); }
}
