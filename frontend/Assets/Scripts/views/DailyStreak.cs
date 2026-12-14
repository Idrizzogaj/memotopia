using System;
using UnityEngine;
using UnityEngine.UI;
using Assets.Script.Constants;

// The daily streak: days in a row on which you finished at least one round of any game. Saved on the phone per account.
//  - A rest day: one missed day does not break the streak while you hold a rest day. You earn one every 7 days (keep at most 2).
//  - A daily goal of 3 rounds fills the day's dot.
//  - The card at the bottom of Home shows the streak and the last 7 days; tapping it opens "Your day" with the goal and a coach tip.
public static class DailyStreak
{
    public const int Goal = 3;
    static readonly int[] Milestones = { 3, 7, 14, 30, 60, 100, 365 };

    static string Key(string name) { return "streak.v1." + (UserConstants.s_user == null ? 0 : UserConstants.s_user.ID) + "." + name; }
    static int Get(string name, int fallback) { try { return PlayerPrefs.GetInt(Key(name), fallback); } catch (Exception) { return fallback; } }
    static void Set(string name, int value) { try { PlayerPrefs.SetInt(Key(name), value); } catch (Exception) { } }
    public static int Today() { return (int)(DateTime.Now.Date - new DateTime(2026, 1, 1)).TotalDays; }

    // Call when a round of any game has finished.
    public static void Record()
    {
        if (UserConstants.s_user == null || UserConstants.s_user.ID <= 0) return;
        int today = Today(), last = Get("last", -1), count = Get("count", 0), mask = Get("mask", 0), rounds = Get("rounds", 0);
        if (last == today) { rounds++; }
        else
        {
            int gap = last < 0 ? 0 : today - last;
            mask = gap > 0 && gap < 7 ? (mask << gap) & 0x7F : (gap >= 7 ? 0 : mask);
            if (last < 0) count = 1;
            else if (gap == 1) count++;
            else if (gap == 2 && Get("rest", 0) > 0) { Set("rest", Get("rest", 0) - 1); count++; mask |= 2; }
            else count = 1;
            rounds = 1;
            if (Array.IndexOf(Milestones, count) >= 0) Set("milestone", count);
            if (count > 0 && count % 7 == 0) Set("rest", Math.Min(2, Get("rest", 0) + 1));
        }
        mask |= 1;
        Set("last", today); Set("count", count); Set("mask", mask); Set("rounds", rounds);
        if (count > Get("best", 0)) Set("best", count);
        try { PlayerPrefs.Save(); } catch (Exception) { }
    }

    // The streak as it stands now: still alive today or yesterday, or saved by a rest day.
    public static int Current()
    {
        int last = Get("last", -1), today = Today();
        if (last < 0) return 0;
        if (last == today || last == today - 1) return Get("count", 0);
        if (last == today - 2 && Get("rest", 0) > 0) return Get("count", 0);
        return 0;
    }
    public static bool PlayedToday() { return Get("last", -1) == Today(); }
    public static int RoundsToday() { return PlayedToday() ? Get("rounds", 0) : 0; }
    public static int Best() { return Math.Max(Get("best", 0), Current()); }
    public static int RestDays() { return Get("rest", 0); }
    public static int Milestone() { return PlayedToday() ? Get("milestone", 0) : 0; }

    // Played on the day that is i days ago (0 = today).
    public static bool Played(int daysAgo)
    {
        int last = Get("last", -1); if (last < 0) return false;
        int shift = Today() - last; if (shift < 0 || shift + daysAgo > 6) return false;
        return ((Get("mask", 0) << shift) & (1 << daysAgo)) != 0;
    }

    // One short coach tip a day, the same all day. The tips live in Resources/CoachTips.txt, one per line.
    public static string TipOfTheDay() { return Tip(false); }
    // A different tip on every app start (used on the start-up screen).
    public static string RandomTip() { return Tip(true); }

    static string Tip(bool random)
    {
        const string fallback = "Turn what you want to remember into a picture.";
        var asset = Resources.Load<TextAsset>("CoachTips");
        if (asset == null) return fallback;
        var list = new System.Collections.Generic.List<string>();
        foreach (var raw in asset.text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length > 3 && char.IsDigit(line[0]) && char.IsDigit(line[1]) && line[2] == ' ') list.Add(line.Substring(3).Trim());
        }
        if (list.Count == 0) return fallback;
        return list[random ? UnityEngine.Random.Range(0, list.Count) : Today() % list.Count];
    }

    // ---------- Home card

    public static void AttachHome(MenuNavigation menu)
    {
        if (menu == null || menu.homeScreen == null || menu.homeScreen.transform.Find("Streak card") != null) return;
        var card = ChainGame.Panel(menu.homeScreen.transform, "Streak card", new Vector2(.03f, .004f), new Vector2(.97f, .048f), Color.white);
        var image = card.GetComponent<Image>(); image.sprite = UiArt.Soft(); image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = 2.4f;
        card.AddComponent<Outline>().effectColor = new Color32(226, 220, 245, 255);
        var button = card.AddComponent<Button>(); button.targetGraphic = image;
        button.onClick.AddListener(() => OpenSheet(menu));
        card.AddComponent<StreakCard>().Build();
        card.transform.SetAsLastSibling();
    }

    class StreakCard : MonoBehaviour
    {
        void OnEnable() { Build(); }
        public void Build()
        {
            for (int i = transform.childCount - 1; i >= 0; i--) { var old = transform.GetChild(i).gameObject; old.SetActive(false); Destroy(old); }
            int streak = Current(); bool alive = streak > 0;
            var flame = UiArt.IconImage(transform, "streak_flame", new Vector2(.03f, .14f), new Vector2(.14f, .86f));
            if (!alive) flame.color = new Color(.78f, .76f, .86f, 1f);
            string head = alive ? streak + (streak == 1 ? "-day streak" : "-day streak") : "Start a streak";
            var title = ChainGame.Label(transform, head, new Vector2(.16f, .5f), new Vector2(.62f, .92f), 40, alive ? new Color32(43, 43, 58, 255) : new Color32(120, 120, 135, 255));
            title.fontStyle = FontStyle.Bold; title.alignment = TextAnchor.LowerLeft;
            int rounds = RoundsToday();
            string sub = rounds >= Goal ? "Goal done today" : PlayedToday() ? "Today " + rounds + " / " + Goal + " rounds" : alive ? "Play a round to keep it" : "Play a round today";
            var line = ChainGame.Label(transform, sub, new Vector2(.16f, .08f), new Vector2(.62f, .5f), 28, new Color32(120, 120, 135, 255)); line.alignment = TextAnchor.UpperLeft;
            for (int i = 0; i < 7; i++)
            {
                int ago = 6 - i; bool played = Played(ago);
                float x = .66f + i * .045f;
                var dot = ChainGame.Panel(transform, "Day", new Vector2(x, .5f), new Vector2(x, .5f), played ? new Color32(255, 138, 36, 255) : new Color32(228, 224, 240, 255));
                var dr = (RectTransform)dot.transform; dr.sizeDelta = new Vector2(24, 24); dr.pivot = new Vector2(0f, .5f);
                var di = dot.GetComponent<Image>(); di.sprite = UiArt.Soft(); di.type = Image.Type.Sliced; di.pixelsPerUnitMultiplier = 1f; di.raycastTarget = false;
                if (ago == 0) { var ring = dot.AddComponent<Outline>(); ring.effectColor = new Color32(123, 31, 255, 255); ring.effectDistance = new Vector2(2f, 2f); }
            }
        }
    }

    // ---------- "Your day" sheet

    public static void OpenSheet(MenuNavigation menu)
    {
        var canvas = menu.homeScreen.GetComponentInParent<Canvas>().rootCanvas;
        var overlay = ChainGame.Panel(canvas.transform, "Your day", Vector2.zero, Vector2.one, new Color(.09f, .05f, .2f, .6f));
        overlay.AddComponent<Button>().onClick.AddListener(() => UnityEngine.Object.Destroy(overlay));
        overlay.transform.SetAsLastSibling();
        var card = ChainGame.Panel(overlay.transform, "Card", new Vector2(.05f, .2f), new Vector2(.95f, .8f), Color.white);
        var ci = card.GetComponent<Image>(); ci.sprite = UiArt.Soft(); ci.type = Image.Type.Sliced; ci.pixelsPerUnitMultiplier = 2.2f;
        card.AddComponent<Button>();   // catches taps so the sheet stays open
        int streak = Current(); bool alive = streak > 0;
        var flame = UiArt.IconImage(card.transform, "streak_flame", new Vector2(.06f, .72f), new Vector2(.24f, .96f)); if (!alive) flame.color = new Color(.78f, .76f, .86f, 1f);
        var big = ChainGame.Label(card.transform, alive ? streak + (streak == 1 ? " day" : " days") : "No streak yet", new Vector2(.26f, .78f), new Vector2(.94f, .96f), 54, new Color32(43, 43, 58, 255)); big.fontStyle = FontStyle.Bold; big.alignment = TextAnchor.MiddleLeft;
        var best = ChainGame.Label(card.transform, "Best: " + Best() + (Best() == 1 ? " day" : " days") + "   ·   Rest days: " + RestDays(), new Vector2(.26f, .70f), new Vector2(.94f, .79f), 28, new Color32(120, 120, 135, 255)); best.alignment = TextAnchor.MiddleLeft;
        // the last 7 days, with weekday letters
        string[] letters = { "S", "M", "T", "W", "T", "F", "S" };
        for (int i = 0; i < 7; i++)
        {
            int ago = 6 - i; bool played = Played(ago); float x = .08f + i * .125f;
            var dot = ChainGame.Panel(card.transform, "Day", new Vector2(x, .6f), new Vector2(x + .1f, .6f), played ? new Color32(255, 138, 36, 255) : new Color32(228, 224, 240, 255));
            var dr = (RectTransform)dot.transform; dr.sizeDelta = new Vector2(0, 62); dr.pivot = new Vector2(0f, .5f);
            var di = dot.GetComponent<Image>(); di.sprite = UiArt.Soft(); di.type = Image.Type.Sliced; di.pixelsPerUnitMultiplier = 1.2f; di.raycastTarget = false;
            if (ago == 0) { var ring = dot.AddComponent<Outline>(); ring.effectColor = new Color32(123, 31, 255, 255); ring.effectDistance = new Vector2(3f, 3f); }
            var letter = ChainGame.Label(dot.transform, letters[(int)DateTime.Now.AddDays(-ago).DayOfWeek], Vector2.zero, Vector2.one, 30, played ? Color.white : (Color)new Color32(150, 146, 170, 255)); letter.fontStyle = FontStyle.Bold;
        }
        // daily goal bar
        int rounds = Math.Min(RoundsToday(), Goal);
        var goal = ChainGame.Label(card.transform, rounds >= Goal ? "Daily goal done!" : "Daily goal: " + Goal + " rounds  (" + rounds + " / " + Goal + ")", new Vector2(.06f, .43f), new Vector2(.94f, .51f), 32, new Color32(43, 43, 58, 255)); goal.fontStyle = FontStyle.Bold; goal.alignment = TextAnchor.MiddleLeft;
        var track = ChainGame.Panel(card.transform, "Goal track", new Vector2(.06f, .385f), new Vector2(.94f, .43f), new Color32(228, 224, 240, 255));
        var ti = track.GetComponent<Image>(); ti.sprite = UiArt.Soft(); ti.type = Image.Type.Sliced; ti.pixelsPerUnitMultiplier = 1f; ti.raycastTarget = false;
        if (rounds > 0) { var fill = ChainGame.Panel(track.transform, "Fill", Vector2.zero, new Vector2(rounds / (float)Goal, 1f), new Color32(255, 138, 36, 255)); var fi = fill.GetComponent<Image>(); fi.sprite = UiArt.Soft(); fi.type = Image.Type.Sliced; fi.pixelsPerUnitMultiplier = 1f; fi.raycastTarget = false; }
        // coach tip
        var tipBack = ChainGame.Panel(card.transform, "Tip", new Vector2(.06f, .13f), new Vector2(.94f, .35f), new Color32(243, 238, 255, 255));
        var tb = tipBack.GetComponent<Image>(); tb.sprite = UiArt.Soft(); tb.type = Image.Type.Sliced; tb.pixelsPerUnitMultiplier = 2f; tb.raycastTarget = false;
        var tl = ChainGame.Label(tipBack.transform, "COACH TIP · IDRIZ", new Vector2(.05f, .68f), new Vector2(.95f, .94f), 24, new Color32(123, 31, 255, 255)); tl.fontStyle = FontStyle.Bold; tl.alignment = TextAnchor.MiddleLeft;
        var tt = ChainGame.Label(tipBack.transform, TipOfTheDay(), new Vector2(.05f, .08f), new Vector2(.95f, .7f), 30, new Color32(43, 43, 58, 255)); tt.alignment = TextAnchor.UpperLeft; tt.resizeTextMinSize = 18;
        // buttons
        var play = Pill(card.transform, "Challenge a friend", new Vector2(.06f, .02f), new Vector2(.60f, .11f), new Color32(255, 196, 64, 255), new Color32(43, 43, 58, 255));
        play.onClick.AddListener(() => {
            UnityEngine.Object.Destroy(overlay);
            menu.OpenChallengeDirect();   // straight to the Challenge page, on the friends (the ones starred as favourites)
            var navigation = menu.GetComponent<ChallengeNavigation>();
            if (navigation != null) navigation.GoToChallengeHome();
        });
        var close = Pill(card.transform, "Close", new Vector2(.64f, .02f), new Vector2(.94f, .11f), new Color32(236, 231, 255, 255), new Color32(43, 43, 58, 255));
        close.onClick.AddListener(() => UnityEngine.Object.Destroy(overlay));
    }

    static Button Pill(Transform parent, string label, Vector2 min, Vector2 max, Color back, Color ink)
    {
        var go = ChainGame.Panel(parent, label, min, max, back);
        var image = go.GetComponent<Image>(); image.sprite = UiArt.Soft(); image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = 1.6f;
        var button = go.AddComponent<Button>(); button.targetGraphic = image;
        var text = ChainGame.Label(go.transform, label, new Vector2(.04f, .06f), new Vector2(.96f, .94f), 30, ink); text.fontStyle = FontStyle.Bold;
        return button;
    }
}
