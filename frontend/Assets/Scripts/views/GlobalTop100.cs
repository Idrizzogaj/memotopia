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
            for (int i = 0; i < list.Length && i < Shown; i++) Row(scroll.content, list[i], i + 1, owner);
            int own = System.Array.FindIndex(list, s => s.user.ID == owner);
            if (own >= Shown) Row(scroll.content, list[own], own + 1, owner);
        }, error => { if (overlay != null) status.text = "Could not load the list"; });
    }

    static void Row(Transform parent, UserStatistics player, int rank, int owner)
    {
        bool mine = player.user.ID == owner;
        // Gold, silver and bronze for the first three places.
        Color medalTone = rank == 1 ? (Color)new Color32(255, 196, 40, 255) : rank == 2 ? (Color)new Color32(176, 184, 204, 255) : (Color)new Color32(214, 140, 84, 255);
        Color rowTone = rank == 1 ? (Color)new Color32(255, 232, 150, 255) : rank == 2 ? (Color)new Color32(228, 232, 242, 255) : rank == 3 ? (Color)new Color32(246, 214, 182, 255) : (Color)new Color32(245, 243, 255, 255);
        Color tone = mine ? (Color)new Color32(214, 198, 255, 255) : rowTone;
        var go = ChainGame.Panel(parent, "Rank " + rank, Vector2.zero, Vector2.one, tone);
        go.GetComponent<Image>().sprite = UiArt.Soft(); go.GetComponent<Image>().type = Image.Type.Sliced; go.GetComponent<Image>().pixelsPerUnitMultiplier = 3f; go.GetComponent<Image>().raycastTarget = false;
        go.AddComponent<LayoutElement>().preferredHeight = rank == 1 ? 128 : rank <= 3 ? 108 : 92;
        Color ink = mine ? (Color)new Color32(70, 20, 170, 255) : ChainGame.Ink;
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
        var name = ChainGame.Label(go.transform, player.user.username, new Vector2(.30f, .1f), new Vector2(.68f, .9f), 32, ink); name.alignment = TextAnchor.MiddleLeft; name.fontStyle = FontStyle.Bold;
        var xp = ChainGame.Label(go.transform, player.xp + " xp", new Vector2(.66f, .1f), new Vector2(.97f, .9f), 30, ink); xp.alignment = TextAnchor.MiddleRight;
    }
}
