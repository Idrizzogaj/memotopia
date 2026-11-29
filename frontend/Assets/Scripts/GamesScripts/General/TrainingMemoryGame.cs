using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Shared native Training presentation for the two new games. Saga keeps its own rules.
public sealed class TrainingMemoryGame : MonoBehaviour
{
    public enum Kind { FlashingPairs, Sort }
    Kind kind;
    GameObject overlay,levels,intro,result,quitDialog;
    Material theme,whiteTheme;
    SagaPairsBoard pairs;
    SagaSortBoard sort;
    ChainState state;
    Text phase;
    int owner,level;
    float remaining,lastTick,resultReadyAt;
    bool studying,recalling,backgrounded,resultConsumed,resultWaiting;
    Button[] resultActions;
    int[] faces;
    public const int RecallSeconds=60;
    public string GameName {get{return kind==Kind.FlashingPairs?"FlashingPairs":"Sort";}}
    string Title {get{return kind==Kind.FlashingPairs?"FLASHING PAIRS":"SORT";}}
    Color Tone {get{return kind==Kind.FlashingPairs?FlashingPairsGame.Tone:SortGame.Tone;}}
    int Count {get{return kind==Kind.FlashingPairs?FlashingPairsGame.Pairs(level):SortGame.Pictures(level);}}
    int StudySeconds {get{return kind==Kind.FlashingPairs?FlashingPairsGame.StudySeconds(level):SortGame.StudySeconds(level);}}
    int StartingHearts {get{return level==MemoryAthlete.Level?1:kind==Kind.Sort?3:5;}}
    GameObject BoardRoot {get{return pairs!=null?pairs.Root:sort!=null?sort.Root:null;}}
    public bool IsOpen {get{return overlay!=null;}}
    public static TrainingMemoryGame Open(RectTransform parent,Kind kind){
        var game=parent.GetComponent<TrainingMemoryGame>()??parent.gameObject.AddComponent<TrainingMemoryGame>();
        game.Close();game.kind=kind;game.Show();return game;
    }
    public static void ValidateLevel(int value){if(value<1 || value>MemoryAthlete.Level)throw new ArgumentOutOfRangeException("value");}
    public static int Stars(string game,int user,int number){return TrainingMemoryProgress.Stars(game,user,number);}
    bool Unlocked(int number){return number==1 || number==20 || (number==21?Stars(GameName,owner,20)>0:Stars(GameName,owner,number)>0 || Stars(GameName,owner,number-1)>0);}
    void Show(){
        owner=GameManager.AchievementUserId;
        var canvas=GetComponentInParent<Canvas>().rootCanvas;var safe=canvas.GetComponent<MobileSafeArea>();
        overlay=ChainGame.Panel(safe!=null && safe.Content!=null?safe.Content:canvas.transform,Title,Vector2.zero,Vector2.one,Tone);
        theme=new Material(Resources.Load<Shader>("MemotopiaTheme"));theme.SetColor("_ThemeColor",Tone);
        whiteTheme=new Material(Resources.Load<Shader>("MemotopiaTheme"));whiteTheme.SetColor("_ThemeColor",Color.white);
        ShowLevels();
        TrainingMemoryProgress.Refresh(GameName,owner,()=>{if(levels!=null && owner==GameManager.AchievementUserId)ShowLevels();});
    }
    public void ShowLevels(){
        if(overlay==null || owner!=GameManager.AchievementUserId){Close();return;}
        ClearRound();if(levels!=null)CardFaces.DestroyGenerated(levels);
        levels=Instantiate(Resources.Load<GameObject>("Prefabs/ExactFlashChainLevels"),overlay.transform,false);
        Stretch(levels);var background=levels.GetComponent<Image>();background.sprite=Resources.Load<Sprite>("GamesResources/Levels/FlashBackground");background.material=theme;
        foreach(var button in levels.GetComponentsInChildren<Button>(true)){button.onClick=new Button.ButtonClickedEvent();button.onClick.AddListener(Close);}
        foreach(var text in levels.GetComponentsInChildren<Text>(true))if(text.text.Trim().Equals("Challenge",StringComparison.OrdinalIgnoreCase))text.gameObject.SetActive(false);
        var images=levels.GetComponentsInChildren<Image>(true);
        foreach(var image in images){
            if(image.name=="Chain title"){
                image.sprite=Resources.Load<Sprite>("GamesResources/Levels/FlashTop");image.color=Color.white;image.material=whiteTheme;
                var cover=ChainGame.Panel(image.transform,Title+" title",new Vector2(.21f,.50f),new Vector2(.79f,.85f),Color.white);cover.GetComponent<Image>().raycastTarget=false;
                var word=ChainGame.Label(cover.transform,Title.Replace(" ","\n"),Vector2.zero,Vector2.one,42,Tone);word.fontStyle=FontStyle.Bold;word.raycastTarget=false;
            }
            if(!image.name.StartsWith("Chain Level "))continue;
            int number=int.Parse(image.name.Substring(12));bool unlocked=Unlocked(number);
            image.sprite=Resources.Load<Sprite>(unlocked?"GamesResources/Levels/AAA-11":"GamesResources/Levels/FlashLevelCell");if(!unlocked)image.material=theme;
            var button=image.transform.GetChild(1).GetComponent<Button>();button.interactable=unlocked;button.onClick=new Button.ButtonClickedEvent();button.onClick.AddListener(()=>StartLevel(number));
            var label=button.GetComponentInChildren<Text>(true);label.text=number.ToString();label.color=Tone;
            var stars=image.transform.GetChild(0);int earned=Stars(GameName,owner,number);stars.gameObject.SetActive(earned>0);
            for(int n=0;n<stars.childCount;n++){stars.GetChild(n).gameObject.SetActive(n<earned);var star=stars.GetChild(n).GetComponent<Image>();if(star!=null)star.sprite=Resources.Load<Sprite>("GamesResources/Levels/Asset "+(15-n));}
        }
        TrainingAthleteTile.Attach(images.First(i=>i.name=="Chain Level 20"),images.First(i=>i.name=="Chain Level 16"),Tone,()=>StartLevel(21),Stars(GameName,owner,20)>0);
    }
    public void StartLevel(int value){
        ValidateLevel(value);if(overlay==null || owner!=GameManager.AchievementUserId || !Unlocked(value))return;
        ClearRound();if(levels!=null)CardFaces.DestroyGenerated(levels);levels=null;level=value;resultConsumed=false;
        intro=ChainGame.Panel(overlay.transform,Title+" instructions",new Vector2(.06f,.16f),new Vector2(.94f,.84f),Color.white);
        intro.GetComponent<Image>().sprite=ContentSelectorBar.Rounded();intro.GetComponent<Image>().type=Image.Type.Sliced;
        ChainGame.Label(intro.transform,level==21?"MEMORY ATHLETE":Title+" · "+level,new Vector2(.05f,.83f),new Vector2(.95f,.98f),38,Tone).fontStyle=FontStyle.Bold;
        string rules=kind==Kind.FlashingPairs?"Remember where the matching pictures are.\nThen uncover the identical pairs.":"Remember the pictures in order.\nDrag two pictures to swap their places.\nPress DONE when the whole order is right.";
        ChainGame.Label(intro.transform,rules+"\n\n"+Count+(kind==Kind.FlashingPairs?" pairs":" pictures")+" · "+StudySeconds+" s to memorize\n60 s to recall · "+StartingHearts+(StartingHearts==1?" heart":" hearts"),new Vector2(.08f,.25f),new Vector2(.92f,.82f),30,ChainGame.Ink);
        ChainGame.Button(intro.transform,"LEVELS",new Vector2(.08f,.07f),new Vector2(.43f,.22f),ShowLevels);
        var start=ChainGame.Button(intro.transform,"START",new Vector2(.50f,.07f),new Vector2(.92f,.22f),BeginStudy);start.image.color=Tone;start.GetComponentInChildren<Text>().color=Color.white;
    }
    public void BeginStudy(){
        if(intro==null || overlay==null || owner!=GameManager.AchievementUserId)return;
        CardFaces.DestroyGenerated(intro);intro=null;CardFaces.BeginImageSession();
        int[] pool=Enumerable.Range(1,CardFaces.ContentCount).OrderBy(id=>UnityEngine.Random.value).ToArray();
        if(kind==Kind.FlashingPairs){
            faces=pool.Take(Count).SelectMany(id=>new[]{id,id}).ToArray();
            state=new ChainState(Enumerable.Range(1,Count*2).ToArray(),StartingHearts);
            pairs=new SagaPairsBoard(overlay.transform,state.Sequence.OrderBy(id=>UnityEngine.Random.value).ToArray(),Quit,theme,Compare,true,id=>CardFaces.SmallFace(faces[id-1]),CanRecall,StartingHearts,keepMatchedVisible:true);
            pairs.FitAll(state.Sequence.Length<=10?2:state.Sequence.Length<=24?4:6);
            foreach(var heart in pairs.Root.GetComponentsInChildren<Image>(true).Where(i=>i.name.StartsWith("Saga pair heart "))){int n=int.Parse(heart.name.Substring("Saga pair heart ".Length));heart.rectTransform.anchorMin=new Vector2(.30f+n*.075f,.90f);heart.rectTransform.anchorMax=new Vector2(.36f+n*.075f,.93f);}
        }else{
            state=new ChainState(pool.Take(Count).ToArray(),StartingHearts);
            sort=new SagaSortBoard(overlay.transform,state.Sequence,Quit,theme,SubmitSort,CanRecall);
        }
        studying=true;recalling=false;
        phase=ChainGame.Label(BoardRoot.transform,Title+"\nMEMORIZE",new Vector2(.26f,kind==Kind.Sort?.84f:.94f),new Vector2(.76f,kind==Kind.Sort?.89f:.99f),24,Tone);phase.raycastTarget=false;phase.fontStyle=FontStyle.Bold;
        // Resource/board creation must not consume the short study budget.
        remaining=StudySeconds;lastTick=Time.realtimeSinceStartup;ShowClock();ShowHearts();
    }
    bool CanRecall(){return recalling && !backgrounded && quitDialog==null && result==null && owner==GameManager.AchievementUserId && state!=null && !state.Finished;}
    bool Compare(int first,int second){if(!CanRecall())return false;bool correct=state.ChoosePair(first,second);ShowHearts();if(state.Finished)Finish();return correct;}
    bool SubmitSort(int[] order){
        if(!CanRecall())return false;
        bool correct=order.SequenceEqual(state.Sequence);
        if(correct)for(int i=0;i<order.Length;i++)state.Place(order[i],i);
        else state.Choose(int.MinValue);
        ShowHearts();if(state.Finished)Finish();return correct;
    }
    void ShowClock(){int seconds=Mathf.CeilToInt(remaining);if(pairs!=null)pairs.ShowClock(seconds);if(sort!=null)sort.ShowClock(seconds);}
    void ShowHearts(){if(pairs!=null)pairs.Hearts(state.Hearts);if(sort!=null)sort.Hearts(state.Hearts);}
    public void Tick(float elapsed){
        if(overlay==null)return;if(owner!=GameManager.AchievementUserId){Close();return;}
        if(backgrounded || quitDialog!=null || BoardRoot==null || state==null || state.Finished || (!studying && !recalling))return;
        elapsed=Mathf.Max(0,elapsed);remaining=Mathf.Max(0,remaining-elapsed);ShowClock();
        if(studying && remaining<=0){studying=false;recalling=true;remaining=RecallSeconds;if(pairs!=null)pairs.BeginRecall(false);else sort.BeginRecall();phase.text=Title+"\nRECALL";ShowClock();return;}
        if(recalling && remaining<=0){state.Expire();Finish();return;}
        if(recalling){if(pairs!=null)pairs.Tick(elapsed);else sort.Tick(elapsed);}
    }
    void Finish(){
        if(state==null || result!=null || owner!=GameManager.AchievementUserId)return;
        studying=recalling=false;
        bool won=state.Won;int stars=level==21?0:state.MaxHearts==3?state.Hearts:state.Hearts==5?3:state.Hearts>=3?2:1;
        if(won)TrainingMemoryProgress.Complete(GameName,owner,level,stars,kind==Kind.FlashingPairs?state.Position/2:state.Position);
        result=Instantiate(Resources.Load<GameObject>("Prefabs/GamePopUps/"+(won?"WinPanel":"LosePanel")),overlay.transform,false);result.name=Title+" result";
        var content=result.transform.GetChild(0);var shown=result;UnityAction replay=()=>UseResult(shown,()=>StartLevel(level)),back=()=>UseResult(shown,ShowLevels);
        string title=level==21?"MEMORY ATHLETE":Title+"\nLEVEL "+level;
        if(won){
            var heading=content.GetChild(0).GetChild(0).GetComponent<Text>();heading.text=title;heading.resizeTextForBestFit=true;heading.resizeTextMinSize=18;heading.resizeTextMaxSize=36;content.GetChild(10).GetChild(0).GetComponent<Text>().text=(kind==Kind.FlashingPairs?state.Position/2:state.Position).ToString();
            foreach(var fill in result.GetComponentsInChildren<StarFillScript>(true)){
                fill.EarnedStarsOverride=stars;fill.enabled=level!=21;
                if(!Application.isPlaying){var fills=new[]{fill.leftStar,fill.midStar,fill.rightStar};var visible=new[]{fill.leftStarG,fill.midStarG,fill.rightStarG};for(int n=0;n<3;n++){visible[n].SetActive(n<stars);fills[n].GetComponent<Image>().fillAmount=n<stars?1:0;}}
            }
            if(level==21)foreach(var image in result.GetComponentsInChildren<Image>(true))if(image.name.IndexOf("Star",StringComparison.OrdinalIgnoreCase)>=0)image.gameObject.SetActive(false);
            GamesScript.ConfigureWinButtons(result,level,replay,()=>UseResult(shown,()=>StartLevel(level+1)),back);
        }else{
            var heading=content.GetComponentsInChildren<Text>(true).FirstOrDefault(t=>t.text.Trim().Equals("Game Over",StringComparison.OrdinalIgnoreCase));if(heading!=null)heading.text=title;
            var again=content.GetChild(2).GetComponent<Button>();var backButton=content.GetChild(3).GetComponent<Button>();again.onClick=new Button.ButtonClickedEvent();backButton.onClick=new Button.ButtonClickedEvent();again.onClick.AddListener(replay);backButton.onClick.AddListener(back);again.GetComponentInChildren<Text>().text="REPLAY";backButton.GetComponentInChildren<Text>().text="LEVELS";
        }
        resultReadyAt=Time.realtimeSinceStartup+(won?2:0);resultWaiting=Application.isPlaying && won;resultActions=result.GetComponentsInChildren<Button>(true);
        foreach(var button in resultActions)button.interactable=!resultWaiting;
    }
    void UseResult(GameObject shown,UnityAction action){if(!ReferenceEquals(shown,result) || resultConsumed || owner!=GameManager.AchievementUserId || (Application.isPlaying && Time.realtimeSinceStartup<resultReadyAt))return;resultConsumed=true;action();}
    void Quit(){
        if(state==null || state.Finished){ShowLevels();return;}if(quitDialog!=null)return;
        quitDialog=Instantiate(Resources.Load<GameObject>("Prefabs/GamePopUps/MidGameQuitPanel"),overlay.transform,false);
        var content=quitDialog.transform.GetChild(0);var no=content.GetChild(2).GetComponent<Button>();var yes=content.GetChild(3).GetComponent<Button>();no.onClick=new Button.ButtonClickedEvent();yes.onClick=new Button.ButtonClickedEvent();no.onClick.AddListener(()=>{CardFaces.DestroyGenerated(quitDialog);quitDialog=null;lastTick=Time.realtimeSinceStartup;});yes.onClick.AddListener(ShowLevels);
    }
    void ClearRound(){
        studying=recalling=resultWaiting=false;state=null;phase=null;faces=null;resultActions=null;
        if(pairs!=null)pairs.Destroy();pairs=null;if(sort!=null)sort.Destroy();sort=null;
        foreach(var obj in new[]{intro,result,quitDialog})if(obj!=null){obj.SetActive(false);CardFaces.DestroyGenerated(obj);}intro=result=quitDialog=null;CardFaces.EndSession();
    }
    public void Close(){
        ClearRound();if(overlay!=null){overlay.SetActive(false);CardFaces.DestroyGenerated(overlay);}overlay=levels=null;
        if(theme!=null)CardFaces.DestroyGenerated(theme);theme=null;if(whiteTheme!=null)CardFaces.DestroyGenerated(whiteTheme);whiteTheme=null;
    }
    static void Stretch(GameObject obj){var rect=(RectTransform)obj.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;rect.localScale=Vector3.one;rect.anchoredPosition3D=Vector3.zero;}
    void Update(){
        if(overlay==null)return;
        if(resultWaiting && Time.realtimeSinceStartup>=resultReadyAt){resultWaiting=false;foreach(var button in resultActions)if(button!=null)button.interactable=true;}
        if(Input.GetKeyDown(KeyCode.Escape)){if(levels!=null)Close();else Quit();}
        float now=Time.realtimeSinceStartup,elapsed=Mathf.Max(0,now-lastTick);lastTick=now;Tick(elapsed);
    }
    void OnApplicationPause(bool paused){backgrounded=paused;lastTick=Time.realtimeSinceStartup;}
    void OnDisable(){if(overlay!=null)Close();}
}
