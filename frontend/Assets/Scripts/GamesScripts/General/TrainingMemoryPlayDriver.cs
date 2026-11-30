#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Assets.Script.Constants;
using Assets.Script.Models;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Real runtime/input checks, excluded from all player builds.
public sealed class TrainingMemoryPlayDriver : MonoBehaviour
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    float started;
    static object Get(object source,string field){return source.GetType().GetField(field,Flags).GetValue(source);}
    static void Check(bool okay,string message){if(!okay)throw new Exception("Training memory play: "+message);}
    public static void Begin(){
        if(Application.productName!="MemotopiaSagaValidation")throw new Exception("Use the isolated validation project.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);new GameObject("Training memory runtime").AddComponent<TrainingMemoryPlayDriver>();EditorApplication.EnterPlaymode();
    }
    void Update(){if(started>0 && Time.realtimeSinceStartup-started>90){Debug.LogError("Training memory runtime timed out.");EditorApplication.Exit(1);}}
    IEnumerator Start(){
        started=Time.realtimeSinceStartup;Application.runInBackground=true;EditorApplication.LockReloadAssemblies();AssetDatabase.DisallowAutoRefresh();
        Application.logMessageReceived+=(message,trace,type)=>{if(type==LogType.Exception || type==LogType.Error){Debug.Log("TRAINING_MEMORY_PLAY_FAILED: "+message+"\n"+trace);EditorApplication.Exit(1);}};
        TrainingMemoryProgress.SuppressNetworkForValidation=true;UserConstants.s_user=new User{id=1999999881,username="Training runtime validation"};ChallengeConstants.s_isChallenge=false;
        PlayerPrefs.SetString("levels.v1.1999999881","{}");PlayerPrefs.SetString("achievements.verified.v2.1999999881","{}");LevelProgress.EnsureUser();
        var root=new GameObject("Training runtime canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        root.GetComponent<CanvasScaler>().uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;root.GetComponent<CanvasScaler>().referenceResolution=new Vector2(800,1734);
        var host=ChainGame.Panel(root.transform,"Training host",Vector2.zero,Vector2.one,Color.white).GetComponent<RectTransform>();var events=new GameObject("Training events",typeof(EventSystem),typeof(StandaloneInputModule)).GetComponent<EventSystem>();var pointer=new PointerEventData(events);
        Time.timeScale=0; // The requested study/recall budgets are real active time.
        var game=FlashingPairsGame.Open(host);game.StartLevel(1);
        var firstIntro=(GameObject)Get(game,"intro");var back=firstIntro.transform.Find("Original back").GetComponent<Button>();back.OnPointerClick(pointer);yield return null;
        Check(Get(game,"levels")!=null && Get(game,"state")==null,"Native top back returns without starting a round.");game.StartLevel(1);
        var startPage=(GameObject)Get(game,"intro");Check(startPage.GetComponentsInChildren<Button>().Count()==2,"Only back and START before play.");
        startPage.GetComponentsInChildren<Button>().Single(b=>b.GetComponentsInChildren<Text>().Any(t=>t.text=="START")).OnPointerClick(pointer);
        var board=(SagaPairsBoard)Get(game,"pairs");var state=(ChainState)Get(game,"state");var cards=board.Root.GetComponentsInChildren<Button>().Where(b=>b.name.StartsWith("Saga pair ")).ToArray();
        cards[0].OnPointerClick(pointer);Check(state.Position==0,"Study taps cannot uncover/score cards.");
        float studyStart=Time.realtimeSinceStartup;yield return new WaitForSecondsRealtime(2.7f);
        // A batch-editor frame may stall beyond the requested wait. Judge actual time, not the requested yield duration.
        float observed=Time.realtimeSinceStartup-studyStart;if(observed<2.95f)Check((bool)Get(game,"studying"),"Level1must display for its full3seconds.");
        while((bool)Get(game,"studying")){Check(Time.realtimeSinceStartup-studyStart<15,"Study countdown did not advance in real time.");yield return null;}
        Check(Time.realtimeSinceStartup-studyStart>=2.95f,"Recall cannot begin before the3second study budget.");
        Debug.Log("TRAINING_STUDY_OBSERVED_SECONDS: "+(Time.realtimeSinceStartup-studyStart));
        Check((float)Get(game,"remaining")>55 && cards.All(b=>b.image.overrideSprite==Resources.Load<Sprite>("GamesResources/Pairs/M")),"Hidden recall minute begins after study, allowing batch-frame scheduling delay.");
        Action<int> tap=id=>cards.Single(b=>b.name=="Saga pair "+id).OnPointerClick(pointer);
        tap(1);tap(3);Check(state.Hearts==4,"Native wrong-pair clicks cost one heart.");yield return new WaitForSecondsRealtime(.6f);tap(1);tap(2);tap(3);tap(4);
        var result=(GameObject)Get(game,"result");Check(state.Won && result!=null,"Native identical-pair clicks win.");var replay=result.transform.GetChild(0).GetChild(11).GetComponent<Button>();
        Check(!replay.IsInteractable(),"Victory reading time begins locked.");replay.onClick.Invoke();Check(result==(GameObject)Get(game,"result"),"Finishing tap cannot leave victory.");yield return new WaitForSecondsRealtime(6);
        Check(result!=null && result==(GameObject)Get(game,"result") && replay.IsInteractable(),"Result stays until explicitly chosen.");replay.OnPointerClick(pointer);yield return null;
        var intro=(GameObject)Get(game,"intro");replay.onClick.Invoke();Check(intro!=null && ReferenceEquals(intro,Get(game,"intro")),"Destroyed result callbacks cannot restart the new attempt.");
        game=SortGame.Open(host);game.StartLevel(1);game.BeginStudy();state=(ChainState)Get(game,"state");game.Tick(9.95f);yield return new WaitForSecondsRealtime(.15f);
        Check((bool)Get(game,"recalling"),"SORT switches after the full study time.");var sort=(SagaSortBoard)Get(game,"sort");var order=sort.CurrentOrder;int target=Enumerable.Range(0,order.Length).First(i=>order[i]!=state.Sequence[i]);
        var item=sort.Root.GetComponentsInChildren<DragAndDropItem>().Single(i=>i.name==state.Sequence[target].ToString());var data=new PointerEventData(events){position=new Vector2(100,400),pressPosition=new Vector2(100,100),pointerDrag=item.gameObject};
        item.OnPointerDown(data);item.OnBeginDrag(data);Check(DragAndDropItem.draggedItem==item,"Native SORT card begins a drag.");sort.Root.GetComponentsInChildren<SagaSortSlot>().Single(s=>s.Slot==target).OnDrop(data);item.OnEndDrag(data);
        Check(sort.CurrentOrder[target]==state.Sequence[target] && state.Hearts==3,"Native drop swaps the desired picture without a penalty.");
        sort.Place(state.Sequence[1],0);var done=sort.Root.GetComponentsInChildren<Button>().Single(b=>b.name=="Sort DONE");done.OnPointerClick(pointer);Check(state.Hearts==2 && !state.Finished,"Incorrect DONE costs one heart.");yield return new WaitForSecondsRealtime(.5f);
        for(int slot=0;slot<state.Sequence.Length;slot++)sort.Place(state.Sequence[slot],slot);Check(!state.Finished,"Reordering alone cannot finish SORT.");done.OnPointerClick(pointer);Check(state.Won && (GameObject)Get(game,"result")!=null,"DONE accepts a complete correct order.");
        yield return new WaitForSecondsRealtime(2.1f);result=(GameObject)Get(game,"result");result.transform.GetChild(0).GetChild(12).GetComponent<Button>().OnPointerClick(pointer);yield return null;
        Check((int)Get(game,"level")==2 && (GameObject)Get(game,"intro")!=null,"NEXT LEVEL enters the correct new level.");
        UserConstants.s_user=new User{id=1999999882,username="Other runtime owner"};yield return null;yield return null;Check(!game.IsOpen,"Account changes close all new-game overlays.");
        Time.timeScale=1;TrainingMemoryProgress.SuppressNetworkForValidation=false;
        Debug.Log("TRAINING_MEMORY_PLAY_PASSED:real3second study,unscaled clock,native card clicks,identical pairs,hearts,6second manual result,stale callback guard,native SORT drag/drop,DONE,next level,owner cancellation.");EditorApplication.Exit(0);
    }
}
#endif
