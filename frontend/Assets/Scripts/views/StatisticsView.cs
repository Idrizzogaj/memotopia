using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Script.Constants;
using Assets.Script.Controllers;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class StatisticsView : MonoBehaviour
{
    public UserStatisticsAPIController userStatisticsAPIController;

    public GameObject[] peoples;

    [SerializeField]
    private GameObject statisticsGameObject;
    [SerializeField]
    private List<GameObject> circleImages = new List<GameObject>();
    [SerializeField]
    private GameObject achievementsButton;
    [SerializeField]
    private GameObject globalScoreButton;
    [SerializeField]
    private GameObject challengeStatsPanel;
    [SerializeField]
    private GameObject lastTwoPanels;
    [SerializeField]
    private GameObject starsContainer;
    [SerializeField]
    private GameObject levelCircle;
    [SerializeField]
    private GameObject xpCircle;
    [SerializeField]
    private TextMeshProUGUI timePlayed;
    [SerializeField]
    private TextMeshProUGUI starsPerGame;

    private int challengeRequest;
    private int rankingRequest;
    private readonly Dictionary<Text, Color> rankingColors = new Dictionary<Text, Color>();

    public static int[] RankingRows(UserStatistics[] statistics, int owner, int capacity)
    {
        var rows = new List<int>();
        if (statistics == null || capacity <= 0) return rows.ToArray();
        int ownIndex = -1;
        for (int i = 0; i < statistics.Length; i++)
        {
            if (statistics[i] == null || statistics[i].user == null) continue;
            if (rows.Count < capacity) rows.Add(i);
            if (owner > 0 && statistics[i].user.ID == owner) ownIndex = i;
        }
        // A missing account must never fall back to the winner at index zero.
        if (ownIndex >= 0 && !rows.Contains(ownIndex)) rows[rows.Count - 1] = ownIndex;
        return rows.ToArray();
    }

    private void OnEnable()
    {
        ApplyChallengeCounters(UserConstants.s_user == null ? null : UserConstants.s_user.userStatistics);
        if (userStatisticsAPIController == null)
            userStatisticsAPIController = gameObject.AddComponent<UserStatisticsAPIController>();
        int request = ++rankingRequest;
        int owner = UserConstants.s_user == null ? 0 : UserConstants.s_user.ID;
        foreach (var person in peoples) person.SetActive(false);
        userStatisticsAPIController.GetGlobalScore(result =>
        {
            if (request != rankingRequest || !isActiveAndEnabled || UserConstants.s_user == null || UserConstants.s_user.ID != owner) return;
            var statistics = result == null ? null : result.statistics;
            int[] rows = RankingRows(statistics, owner, peoples.Length);
            for (int i = 0; i < rows.Length; i++)
            {
                peoples[i].SetActive(true);
                setupUserRaw(peoples[i], statistics, rows[i]);
            }
        }, error => { /* Keep unknown ranks hidden rather than displaying stale sample rows. */ });
    }

    private void OnDisable() { rankingRequest++; }

    void Start()
    {
        string compleatedAchievements = GameManager.completedAchievements.Count.ToString();

        if ((int)(Math.Round((float)Screen.width / (float)Screen.height * 4)) == 3)
        {
            statisticsGameObject.GetComponent<VerticalLayoutGroup>().padding.top = 60;
            statisticsGameObject.GetComponent<VerticalLayoutGroup>().padding.top = 40;
            statisticsGameObject.GetComponent<VerticalLayoutGroup>().spacing = 20;
            foreach (var item in circleImages)
            {
                item.GetComponent<RectTransform>().sizeDelta = new Vector2(200, 200);
            }
            levelCircle.GetComponent<VerticalLayoutGroup>().padding.top = 50;
            levelCircle.GetComponent<VerticalLayoutGroup>().padding.bottom = 50;
            xpCircle.GetComponent<VerticalLayoutGroup>().padding.top = 50;
            xpCircle.GetComponent<VerticalLayoutGroup>().padding.bottom = 50;
            //achievementsButton.GetComponent<LayoutElement>().preferredHeight = 90;
            // Challenge cards now determine their own height.
            lastTwoPanels.GetComponent<LayoutElement>().preferredHeight = 450;
        }
        else
        {

            statisticsGameObject.GetComponent<VerticalLayoutGroup>().padding.top = 100;
            statisticsGameObject.GetComponent<VerticalLayoutGroup>().padding.top = 100;
            statisticsGameObject.GetComponent<VerticalLayoutGroup>().spacing = 70;
            foreach (var item in circleImages)
            {
                item.GetComponent<RectTransform>().sizeDelta = new Vector2(350, 350);
            }
            levelCircle.GetComponent<VerticalLayoutGroup>().padding.top = 90;
            levelCircle.GetComponent<VerticalLayoutGroup>().padding.bottom = 90;
            xpCircle.GetComponent<VerticalLayoutGroup>().padding.top = 90;
            xpCircle.GetComponent<VerticalLayoutGroup>().padding.bottom = 90;
            //achievementsButton.GetComponent<LayoutElement>().preferredHeight = 100;
            // Challenge cards now determine their own height.
            lastTwoPanels.GetComponent<LayoutElement>().preferredHeight = 300;
        }
    }

    public void ApplyChallengeCounters(UserStatistics statistics)
    {
        if (challengeStatsPanel != null) ChallengeStatisticsPanel.Apply(challengeStatsPanel.transform, statistics);
    }
    // Retain the existing editor preview entry point.
    public void ApplyFocusStatistics(){ApplyGameStatistics();}
    public void ApplyGameStatistics(bool refresh=true){
        if(challengeStatsPanel==null)return;
        // The original Statistics screen was a fixed-height layout, not a scroll view.
        // Keep its real header/back button fixed and move the original panels into a viewport.
        var root=statisticsGameObject.transform;
        if(root.Find("Statistics scroll")==null){
            var original=root.Cast<Transform>().ToArray();
            var oldLayout=root.GetComponent<VerticalLayoutGroup>();if(oldLayout!=null)oldLayout.enabled=false;
            var header=(RectTransform)original[0];header.anchorMin=new Vector2(.03f,.89f);header.anchorMax=new Vector2(.97f,.985f);header.offsetMin=header.offsetMax=Vector2.zero;
            var caption=ChainGame.Label(header,"Statistics",new Vector2(.18f,0),new Vector2(.90f,1),40,ChainGame.Ink);caption.fontStyle=FontStyle.Bold;
            var scroll=SprintUi.Scroll(root,"Statistics scroll",new Vector2(.02f,.025f),new Vector2(.98f,.875f));var layout=scroll.content.GetComponent<VerticalLayoutGroup>();layout.spacing=24;layout.padding=new RectOffset(16,16,16,30);
            foreach(var panel in original.Skip(1))panel.SetParent(scroll.content,false);
            scroll.verticalNormalizedPosition=1;
        }
        ApplyChallengeCounters(UserConstants.s_user == null ? null : UserConstants.s_user.userStatistics);
        MemoryStatisticsPanel.Apply(challengeStatsPanel.transform, true);
        FocusStatisticsPanel.Apply(challengeStatsPanel.transform);
        if (!refresh) return;
        int owner = GameManager.AchievementUserId;
        foreach (string game in new[]{"Pairs", "Boxes", "Flash", "FlashingPairs", "Sort"}) ProgressSync.Instance.GetLevels(game, ready => {
            if (this == null || GameManager.AchievementUserId != owner || !statisticsGameObject.activeInHierarchy) return;
            MemoryStatisticsPanel.Apply(challengeStatsPanel.transform, true);
        });
    }

    private void RefreshChallengeCounters()
    {
        int request=++challengeRequest, owner=GameManager.AchievementUserId;
        userStatisticsAPIController.GetUserStatisticsChallengeGames(result=>{
            if(this==null || request!=challengeRequest || GameManager.AchievementUserId!=owner)return;
            ApplyChallengeCounters(result);if(UserConstants.s_user!=null)UserConstants.s_user.userStatistics=result;
        },error=>{ /* Keep last verified counters; unavailable format counts stay unknown. */ });
    }

    public void CallLevelsAvg()
    {
        RefreshChallengeCounters();
        InitStars();
        userStatisticsAPIController.GetLevelsAvg(
        (OnSuccess) =>
            {
                float decimalPart = OnSuccess.avg % 1;
                int starsAvg = (int)Math.Floor(OnSuccess.avg);
                if(decimalPart > 0.1)
                    FillStars(starsAvg, starsAvg+1);
                else
                    FillStars(starsAvg, 0);

                starsPerGame.text = OnSuccess.avg.ToString() + " / Game";
            },
            (OnFailure) =>
            {
                print("fail");
            }
        );
    }

    public void TimePlayed()
    {
        userStatisticsAPIController.GetTimePlayed(
            (OnSuccesss) =>
            {
                float gameTime = OnSuccesss.timePlayed;

                int seconds = (int)(gameTime % 60);
                int minutes = (int)(gameTime / 60) % 60;
                int hours = (int)(gameTime / 3600) % 24;
                string timeString = string.Format("{0:0}h {1:0}m {2:0}s", hours, minutes, seconds);
                timePlayed.text = timeString;
            },
            (OnFailuree) =>
            {
                print("fail");
            }
        );
    }

    private void FillStars(int starsNr, int halfStar)
    {
        for (int j = 0; j < starsNr; j++)
        {
            string starImage = "";

            if (j == 0)
                starImage = "GamesResources\\Levels\\Asset 15";
            else if (j == 1)
                starImage = "GamesResources\\Levels\\Asset 14";
            else if (j == 2)
                starImage = "GamesResources\\Levels\\Asset 13";
            starsContainer.transform.GetChild(j).GetComponent<Image>().sprite =
                Resources.Load<Sprite>(starImage) as Sprite;
        }
        if(halfStar > 0)
        {
            string halfStarImage = "";
            if (halfStar == 1)
                halfStarImage = "GamesResources\\Levels\\Asset 15-1";
            else if (halfStar == 2)
                halfStarImage = "GamesResources\\Levels\\Asset 14-1";
            else if (halfStar == 3)
                halfStarImage = "GamesResources\\Levels\\Asset 13-1";
            starsContainer.transform.GetChild(halfStar - 1).GetComponent<Image>().sprite =
                    Resources.Load<Sprite>(halfStarImage) as Sprite;
        }
    }

    private void InitStars()
    {
        for (int j = 0; j < 2; j++)
        {
            string starImage = "";

            if (j == 0)
                starImage = "GamesResources\\Levels\\Asset 12";
            else if (j == 1)
                starImage = "GamesResources\\Levels\\Asset 10";
            else if (j == 2)
                starImage = "GamesResources\\Levels\\Asset 11";
            starsContainer.transform.GetChild(j).GetComponent<Image>().sprite =
                Resources.Load<Sprite>(starImage) as Sprite;
        }
    }

    void setupUserRaw(GameObject people, UserStatistics[] statistics, int idx)
    {
        Text[] texts = people.GetComponentsInChildren<Text>();
        Image[] images = people.GetComponentsInChildren<Image>();

        texts[0].text = (idx + 1).ToString();
        texts[1].text = statistics[idx].user.username;
        texts[2].text = statistics[idx].xp + "xp";
        images[0].sprite = Resources.Load<Sprite>("Memotopia_UI/AccountAndSettings/" + statistics[idx].user.Avatar);

        foreach (var text in texts)
        {
            if (!rankingColors.ContainsKey(text)) rankingColors[text] = text.color;
            text.color = rankingColors[text];
        }
        if (UserConstants.s_user != null && statistics[idx].user.ID == UserConstants.s_user.ID)
        {
            texts[0].color = new Color(123f / 255f, 67f / 255f, 245f / 255f);
            texts[1].color = new Color(123f / 255f, 67f / 255f, 245f / 255f);
            texts[2].color = new Color(123f / 255f, 67f / 255f, 245f / 255f);
        }
    }
}
