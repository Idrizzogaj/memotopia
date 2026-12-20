using System.Linq;
using Assets.Script.Constants;
using Assets.Script.Controllers;
using UnityEngine;
using UnityEngine.UI;

// The global score list: the first 100 players by XP, with the player's own place marked (and added below if it is outside the first 100).
public static class GlobalTop100
{
    const int Shown = 100;

    public static void Open(MenuNavigation menu)
    {
        var canvas = menu.sideMenu.GetComponentInParent<Canvas>().rootCanvas;
        var overlay = ChainGame.Panel(canvas.transform, "Global top 100", Vector2.zero, Vector2.one, Color.white);
        overlay.transform.SetAsLastSibling();
        var title = ChainGame.Label(overlay.transform, "Global score", new Vector2(.2f, .915f), new Vector2(.8f, .975f), 46, ChainGame.Ink);
        title.fontStyle = FontStyle.Bold;
        SprintUi.Back(overlay.transform, () => Object.Destroy(overlay));
        ChainGame.Label(overlay.transform, "Top " + Shown + " by XP", new Vector2(.2f, .885f), new Vector2(.8f, .918f), 24, new Color32(120, 120, 135, 255));
        var scroll = SprintUi.Scroll(overlay.transform, "List", new Vector2(.04f, .03f), new Vector2(.96f, .88f));
        var status = ChainGame.Label(overlay.transform, "Loading", new Vector2(.1f, .45f), new Vector2(.9f, .55f), 32, new Color32(120, 120, 135, 255));
        var api = overlay.AddComponent<UserStatisticsAPIController>();
        int owner = UserConstants.s_user == null ? 0 : UserConstants.s_user.ID;
        api.GetGlobalScore(result =>
        {
            if (overlay == null) return;
            var list = result == null || result.statistics == null ? new UserStatistics[0] : result.statistics.Where(s => s != null && s.user != null).ToArray();
            status.gameObject.SetActive(list.Length == 0);
            if (list.Length == 0) { status.text = "No players yet"; return; }
            for (int i = 0; i < list.Length && i < Shown; i++) Row(scroll.content, list[i], i + 1, owner, menu, overlay);
            int own = System.Array.FindIndex(list, s => s.user.ID == owner);
            if (own >= Shown) Row(scroll.content, list[own], own + 1, owner, menu, overlay);
        }, error => { if (overlay != null) status.text = "Could not load the list"; });
    }

    // Tapping another player opens a small card with "Visit profile". The profile page lives in the Challenge part of the app,
    // so the usual Challenge check (free accounts: 3 a day) runs first; if it opens a popup instead, nothing more happens.
    static void Card(GameObject overlay, MenuNavigation menu, UserStatistics player)
    {
        var old = overlay.transform.Find("Profile card"); if (old != null) Object.Destroy(old.gameObject);
        var dim = ChainGame.Panel(overlay.transform, "Profile card", Vector2.zero, Vector2.one, new Color(0, 0, 0, .45f));
        var close = dim.AddComponent<Button>(); close.transition = Selectable.Transition.None; close.onClick.AddListener(() => Object.Destroy(dim));
        var card = ChainGame.Panel(dim.transform, "Card", new Vector2(.08f, .34f), new Vector2(.92f, .66f), Color.white);
        card.GetComponent<Image>().sprite = UiArt.Soft(); card.GetComponent<Image>().type = Image.Type.Sliced; card.GetComponent<Image>().pixelsPerUnitMultiplier = 3f;
        var avatar = ChainGame.Panel(card.transform, "Avatar", new Vector2(.05f, .52f), new Vector2(.25f, .92f), Color.white).GetComponent<Image>();
        avatar.sprite = Resources.Load<Sprite>("Memotopia_UI/AccountAndSettings/" + player.user.Avatar); avatar.preserveAspect = true; avatar.raycastTarget = false; avatar.enabled = avatar.sprite != null;
        var name = ChainGame.Label(card.transform, player.user.username, new Vector2(.28f, .62f), new Vector2(.95f, .92f), 38, ChainGame.Ink); name.alignment = TextAnchor.MiddleLeft; name.fontStyle = FontStyle.Bold;
        var xp = ChainGame.Label(card.transform, "Level " + player.level + " · " + player.xp + " xp", new Vector2(.28f, .50f), new Vector2(.95f, .63f), 26, new Color32(120, 120, 135, 255)); xp.alignment = TextAnchor.MiddleLeft;
        var visit = SprintUi.Button(card.transform, "Visit profile", new Vector2(.06f, .08f), new Vector2(.62f, .40f), () => { Object.Destroy(overlay); menu.StartCoroutine(Visit(menu, player)); });
        visit.image.color = TrainingHubLayout.MemoryTone;
        foreach (var label in visit.GetComponentsInChildren<Text>()) label.color = Color.white;
        SprintUi.Button(card.transform, "Close", new Vector2(.66f, .08f), new Vector2(.94f, .40f), () => Object.Destroy(dim));
    }

    static System.Collections.IEnumerator Visit(MenuNavigation menu, UserStatistics player)
    {
        if (menu == null) yield break;
        bool opened = true;
        try { menu.OpenChallengeDirect(); }   // no daily-limit check: the profile is only looked at
        catch (System.Exception problem) { opened = false; Debug.LogWarning("Open Challenge failed: " + problem); Toast(menu, "Could not open Challenge (" + problem.GetType().Name + ": " + problem.Message + ")"); }
        if (!opened) yield break;
        yield return null;            // let the Challenge screen switch on first
        if (menu == null) yield break;
        var navigation = menu.GetComponent<ChallengeNavigation>();
        if (navigation == null) { Toast(menu, "Could not open the profile (no Challenge navigation)"); yield break; }
        var user = player.user; if (user.userStatistics == null) user.userStatistics = player;
        try { navigation.goToUserProfileScreen(user, false); }
        catch (System.Exception problem)
        {
            Debug.LogWarning("Visit profile failed: " + problem);
            navigation.GoToChallengeHome();
            Toast(menu, "Could not open the profile (" + problem.GetType().Name + ": " + problem.Message + ")");
        }
    }

    // A short message at the bottom of the screen, so a failure is never silent.
    static void Toast(MenuNavigation menu, string text)
    {
        var canvas = menu.sideMenu.GetComponentInParent<Canvas>().rootCanvas;
        var box = ChainGame.Panel(canvas.transform, "Profile message", new Vector2(.05f, .06f), new Vector2(.95f, .17f), new Color32(43, 43, 58, 235));
        box.GetComponent<Image>().raycastTarget = false;
        var label = ChainGame.Label(box.transform, text, new Vector2(.03f, 0), new Vector2(.97f, 1), 26, Color.white);
        label.resizeTextForBestFit = true; label.resizeTextMinSize = 16; label.resizeTextMaxSize = 26;
        box.transform.SetAsLastSibling();
        Object.Destroy(box, 6f);
    }

    static void Row(Transform parent, UserStatistics player, int rank, int owner, MenuNavigation menu, GameObject overlay)
    {
        bool mine = player.user.ID == owner;
        // Gold, silver and bronze for the first three places.
        Color medalTone = rank == 1 ? (Color)new Color32(255, 196, 40, 255) : rank == 2 ? (Color)new Color32(176, 184, 204, 255) : (Color)new Color32(214, 140, 84, 255);
        Color rowTone = rank == 1 ? (Color)new Color32(255, 232, 150, 255) : rank == 2 ? (Color)new Color32(228, 232, 242, 255) : rank == 3 ? (Color)new Color32(246, 214, 182, 255) : (Color)new Color32(245, 243, 255, 255);
        // The first three keep their gold, silver and bronze even when it is the player's own row; below that the own row is purple.
        Color tone = mine && rank > 3 ? (Color)new Color32(214, 198, 255, 255) : rowTone;
        var go = ChainGame.Panel(parent, "Rank " + rank, Vector2.zero, Vector2.one, tone);
        go.GetComponent<Image>().sprite = UiArt.Soft(); go.GetComponent<Image>().type = Image.Type.Sliced; go.GetComponent<Image>().pixelsPerUnitMultiplier = 3f; go.GetComponent<Image>().raycastTarget = !mine;
        if (!mine) { var tap = go.AddComponent<Button>(); tap.transition = Selectable.Transition.None; tap.onClick.AddListener(() => Card(overlay, menu, player)); }
        go.AddComponent<LayoutElement>().preferredHeight = rank == 1 ? 128 : rank <= 3 ? 108 : 92;
        Color ink = mine && rank > 3 ? (Color)new Color32(70, 20, 170, 255) : ChainGame.Ink;
        if (rank == 1)
        {
            UiArt.IconImage(go.transform, "rank_crown", new Vector2(.01f, .06f), new Vector2(.165f, .98f));
            var one = ChainGame.Label(go.transform, "1", new Vector2(.01f, .2f), new Vector2(.165f, .62f), 34, new Color32(120, 70, 0, 255)); one.fontStyle = FontStyle.Bold;
        }
        else if (rank <= 3)
        {
            var disc = UiArt.IconImage(go.transform, "rank_medal", new Vector2(.016f, .1f), new Vector2(.15f, .9f)); disc.color = medalTone;
            var n = ChainGame.Label(go.transform, rank.ToString(), new Vector2(.016f, .1f), new Vector2(.15f, .9f), 38, rank == 2 ? new Color32(60, 66, 86, 255) : new Color32(92, 46, 14, 255)); n.fontStyle = FontStyle.Bold;
        }
        else
        {
            var number = ChainGame.Label(go.transform, rank.ToString(), new Vector2(.02f, .1f), new Vector2(.15f, .9f), 38, ink); number.fontStyle = FontStyle.Bold;
        }
        var avatar = ChainGame.Panel(go.transform, "Avatar", new Vector2(.16f, .12f), new Vector2(.27f, .88f), Color.white).GetComponent<Image>();
        avatar.sprite = Resources.Load<Sprite>("Memotopia_UI/AccountAndSettings/" + player.user.Avatar); avatar.preserveAspect = true; avatar.raycastTarget = false; avatar.enabled = avatar.sprite != null;
        var name = ChainGame.Label(go.transform, player.user.username + (mine ? " (you)" : ""), new Vector2(.30f, .1f), new Vector2(.68f, .9f), 32, ink); name.alignment = TextAnchor.MiddleLeft; name.fontStyle = FontStyle.Bold;
        var xp = ChainGame.Label(go.transform, player.xp + " xp", new Vector2(.66f, .1f), new Vector2(.97f, .9f), 30, ink); xp.alignment = TextAnchor.MiddleRight;
    }
}
