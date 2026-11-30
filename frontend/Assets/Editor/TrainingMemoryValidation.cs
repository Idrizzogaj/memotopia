using System;
using System.Linq;
using System.Reflection;
using Assets.Script.Constants;
using Assets.Script.Models;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class TrainingMemoryValidation
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static object Get(object source,string field){return source.GetType().GetField(field,Flags).GetValue(source);}
    static void Call(object source,string method,params object[] args){source.GetType().GetMethod(method,Flags).Invoke(source,args);}
    static void Check(bool okay,string message){if(!okay)throw new Exception("Training memory: "+message);}
    static void Capture(Canvas canvas,Camera camera,int width,int height,string name){typeof(SagaValidation).GetMethod("Capture",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{canvas,camera,width,height,name});}
    static Button[] Cards(SagaPairsBoard board){return board.Root.GetComponentsInChildren<Button>().Where(b=>b.name.StartsWith("Saga pair ")).ToArray();}
    public static void Validate(){
        Check(Application.productName=="MemotopiaSagaValidation","Use the isolated validation project.");
        var prior=UserConstants.s_user;bool challenge=ChallengeConstants.s_isChallenge;ChallengeConstants.s_isChallenge=false;
        TrainingMemoryProgress.SuppressNetworkForValidation=true;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("Training memory validation",typeof(RectTransform),typeof(Canvas));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
        var camera=new GameObject("Training memory camera",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;camera.transform.position=new Vector3(0,0,-20);camera.nearClipPlane=.1f;camera.farClipPlane=1000;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.white;canvas.worldCamera=camera;
        var host=ChainGame.Panel(root.transform,"Training host",Vector2.zero,Vector2.one,Color.white).GetComponent<RectTransform>();
        TrainingMemoryGame game=null;
        try{
            for(int n=1;n<=20;n++){
                Check(FlashingPairsGame.Pairs(n)==n+1 && FlashingPairsGame.StudySeconds(n)==n+2,"Flashing Pairs increments once per level.");
                Check(SortGame.Pictures(n)>=5 && SortGame.Pictures(n)<=25 && SortGame.StudySeconds(n)>=10 && SortGame.StudySeconds(n)<=35,"SORT curve bounds.");
                if(n>1)Check(SortGame.Pictures(n)>SortGame.Pictures(n-1) && SortGame.StudySeconds(n)>SortGame.StudySeconds(n-1),"SORT must increase every level.");
            }
            Check(SortGame.Pictures(1)==5 && SortGame.Pictures(20)==25 && SortGame.StudySeconds(1)==10 && SortGame.StudySeconds(20)==35 && TrainingMemoryGame.RecallSeconds==60,"Approved SORT endpoints and recall budget.");
            int scenario=0;
            foreach(bool isPairs in new[]{true,false})foreach(bool tablet in new[]{false,true}){
                int owner=1999999840+scenario++;UserConstants.s_user=new User{id=owner,username="Training validation"};
                PlayerPrefs.SetString("levels.v1."+owner,"{}");PlayerPrefs.SetString("achievements.verified.v2."+owner,"{}");LevelProgress.EnsureUser();
                int width=tablet?1200:800,height=tablet?1600:1734;((RectTransform)root.transform).sizeDelta=new Vector2(width,height);camera.orthographicSize=height*.5f;
                string name=isPairs?"FlashingPairs":"Sort",prefix=name.ToLowerInvariant();
                game=isPairs?FlashingPairsGame.Open(host):SortGame.Open(host);
                Check(!TrainingMemoryProgress.CanUpload(name) && TrainingMemoryProgress.CanUpload("Pairs"),"Unregistered games cannot block or upload to legacy games.");
                Check(!GameManager.completedAchievements.Contains(prefix+"-first"),"Opening a game cannot earn a completion badge.");
                foreach(int level in new[]{1,20}){
                    game.StartLevel(level);var intro=(GameObject)Get(game,"intro");
                    Check(intro.GetComponentsInChildren<Button>().Count()==2 && !intro.GetComponentsInChildren<Text>().Any(t=>t.text=="LEVELS"),"Start screen has only START and the original back arrow.");
                    Check((intro.transform.Find("First level instructions")!=null)==(level==1),"Only level1 shows instructions.");
                    var back=intro.transform.Find("Original back").GetComponent<Button>();var originalBack=Resources.Load<GameObject>("Prefabs/ExactFlashChainRecall").GetComponentsInChildren<Button>(true).First(b=>b.name=="Exact Quit");
                    Check(back.GetComponentsInChildren<Image>().Any(image=>image.sprite!=null && originalBack.GetComponentsInChildren<Image>(true).Any(native=>native.sprite==image.sprite)),"Back arrow reuses the existing artwork.");
                    Capture(canvas,camera,width,height,"minimal-"+prefix+"-start-"+level+(tablet?"-tablet":"-phone"));
                    var oldStart=intro.GetComponentsInChildren<Button>().First(b=>b.GetComponentsInChildren<Text>().Any(t=>t.text=="START"));game.Tick(30);Check(Get(game,"state")==null,"Choosing a level never starts the study clock.");back.onClick.Invoke();Check(Get(game,"levels")!=null && Get(game,"intro")==null,"Top back returns to level selection.");
                    game.StartLevel(level);var activeStart=(GameObject)Get(game,"intro");oldStart.onClick.Invoke();Check(Get(game,"state")==null,"Stale START cannot begin a different selected level.");
                    activeStart.GetComponentsInChildren<Button>().First(b=>b.GetComponentsInChildren<Text>().Any(t=>t.text=="START")).onClick.Invoke();var state=(ChainState)Get(game,"state");
                    int count=isPairs?FlashingPairsGame.Pairs(level)*2:SortGame.Pictures(level),study=isPairs?FlashingPairsGame.StudySeconds(level):SortGame.StudySeconds(level);
                    Check(state.Sequence.Length==count && state.Hearts==(isPairs?5:3),"Normal level counts/hearts.");
                    var pairs=(SagaPairsBoard)Get(game,"pairs");var sort=(SagaSortBoard)Get(game,"sort");
                    var boardRoot=isPairs?pairs.Root:sort.Root;
                    Check(!boardRoot.GetComponentsInChildren<Text>().Where(text=>text.enabled).Any(t=>t.text.Contains("MEMORIZE") || t.text.Contains("RECALL") || new[]{"Timer","Lives","Quit"}.Contains(t.text.Trim())),"Play has no extra game/phase captions; original controls remain.");
                    Check(boardRoot.GetComponentsInChildren<Text>().Where(text=>text.enabled).Any(t=>t.text==(isPairs?FlashingPairsGame.StudySeconds(level):SortGame.StudySeconds(level)).ToString()),"Study countdown remains visible.");
                    Button[] cards=isPairs?Cards(pairs):null;Vector3[] places=isPairs?cards.Select(b=>b.transform.position).ToArray():null;
                    if(isPairs){var faces=(int[])Get(game,"faces");Check(faces.GroupBy(x=>x).Count()==count/2 && faces.GroupBy(x=>x).All(g=>g.Count()==2),"Exactly two identical faces per pair.");pairs.Choose(1);Check(state.Position==0,"Study input ignored.");}
                    Capture(canvas,camera,width,height,"training-"+prefix+"-study-"+level+(tablet?"-tablet":"-phone"));
                    Call(game,"OnApplicationPause",true);game.Tick(10);Check((float)Get(game,"remaining")==study,"Backgrounding pauses study.");Call(game,"OnApplicationPause",false);
                    game.Tick(study-.1f);Check((bool)Get(game,"studying"),"Full study budget must elapse.");game.Tick(.11f);Check((bool)Get(game,"recalling") && (float)Get(game,"remaining")==60,"Recall begins with its own full minute.");
                    Check(!boardRoot.GetComponentsInChildren<Text>().Where(text=>text.enabled).Any(t=>t.text.Contains("MEMORIZE") || t.text.Contains("RECALL")) && boardRoot.GetComponentsInChildren<Text>().Where(text=>text.enabled).Any(t=>t.text=="60"),"Recall keeps its countdown and removes extra labels.");
                    if(isPairs){Check(cards.All(b=>b.image.overrideSprite==Resources.Load<Sprite>("GamesResources/Pairs/M")),"Recall hides every face.");Check(cards.Select((b,i)=>b.transform.position==places[i]).All(v=>v),"Identical-pair recall retains memorized positions.");}
                    else Check(!sort.CurrentOrder.SequenceEqual(state.Sequence),"SORT shuffles identities on the same board.");
                    Call(game,"Quit");float remaining=(float)Get(game,"remaining");game.Tick(5);Check((float)Get(game,"remaining")==remaining,"Quit confirmation pauses recall.");
                    var dialog=(GameObject)Get(game,"quitDialog");dialog.transform.GetChild(0).GetChild(2).GetComponent<Button>().onClick.Invoke();
                    if(isPairs){pairs.Choose(1);pairs.Choose(3);Check(state.Hearts==4,"A wrong identical pair costs exactly one heart.");game.Tick(.6f);for(int id=1;id<=count;id+=2){pairs.Choose(id);pairs.Choose(id+1);}}
                    else{sort.Submit();Check(state.Hearts==2 && !state.Finished,"Wrong DONE costs one heart, keeps the attempt.");game.Tick(.5f);for(int slot=0;slot<count;slot++)sort.Place(state.Sequence[slot],slot);Check(!state.Finished && state.Hearts==2,"Swapping never auto-submits or spends hearts.");sort.Submit();}
                    Check(state.Won && TrainingMemoryProgress.Stars(name,owner,level)==2,"A win saves the game's own best level stars.");
                    var result=(GameObject)Get(game,"result");Check(result.GetComponentsInChildren<Text>().Any(t=>t.text==(isPairs?"FLASHING PAIRS":"SORT")+"\nLEVEL "+level),"Correct result identity.");
                    var record=MemoryStatisticsPanel.Read(name);Check(record.known && record.highest==level && record.stars==(level==1?2:4),"Statistics read the actual new level awards.");
                    Capture(canvas,camera,width,height,"training-"+prefix+"-result-"+level+(tablet?"-tablet":"-phone"));
                    var replay=result.transform.GetChild(0).GetChild(11).GetComponent<Button>();replay.onClick.Invoke();var activeIntro=(GameObject)Get(game,"intro");replay.onClick.Invoke();Check(activeIntro!=null && activeIntro==(GameObject)Get(game,"intro"),"Old/double result callbacks cannot restart a new round.");
                }
                Check(GameManager.completedAchievements.Contains(prefix+"-first") && !GameManager.completedAchievements.Contains(prefix+"-all"),"First badge needs a win; clearing only1and20does not earn all-levels.");
                game.StartLevel(1);game.BeginStudy();game.Tick(100);game.Tick(61);Check(((ChainState)Get(game,"state")).TimedOut && (GameObject)Get(game,"result")!=null,"Recall timeout produces a usable loss result.");
                Check(TrainingMemoryProgress.Stars(name,owner,1)==2,"Failure cannot erase a better record.");
                for(int n=1;n<=20;n++)TrainingMemoryProgress.Complete(name,owner,n,3,25);
                for(int n=1;n<=20;n++){game.StartLevel(n);var page=(GameObject)Get(game,"intro");Check(page!=null && (page.transform.Find("First level instructions")!=null)==(n==1),"Level1 is the only instruction page across all20levels.");}
                Check(GameManager.completedAchievements.Contains(prefix+"-all") && GameManager.completedAchievements.Contains(prefix+"-star"),"All20real test awards unlock all-levels and perfect badges.");
                Check(MemoryStatisticsPanel.Read(name).stars==60 && MemoryStatisticsPanel.Read(name).levels==20,"New game statistics total exactly20levels/60stars.");
                MemorySettings.Practice=true; // These new games remain explicitly timed without overwriting this preference.
                game.ShowLevels();game.StartLevel(21);Check(((GameObject)Get(game,"intro")).transform.Find("First level instructions")==null,"Athlete has no repeated instructions.");game.BeginStudy();var athlete=(ChainState)Get(game,"state");Check(athlete.Hearts==1,"Memory Athlete has one heart.");
                game.Tick(isPairs?22:35);
                if(isPairs){var board=(SagaPairsBoard)Get(game,"pairs");for(int id=1;id<=42;id+=2){board.Choose(id);board.Choose(id+1);}}
                else{var board=(SagaSortBoard)Get(game,"sort");for(int slot=0;slot<25;slot++)board.Place(athlete.Sequence[slot],slot);board.Submit();}
                Check(athlete.Won && TrainingAthleteTile.Completed(name) && GameManager.completedAchievements.Contains("athlete-one-heart-"+prefix),"Memory Athlete result and reward receipt use the game's own key even when an untimed preference is saved.");
                Check(MemorySettings.Practice,"The saved practice preference must remain unchanged.");MemorySettings.Practice=false;
                var pending=LevelProgress.Pending.Where(e=>e.game==name).ToArray();Check(pending.Length==20 && pending.All(e=>e.level<=20),"Athlete never becomes an invalid level21upload.");
                Check(!TrainingMemoryProgress.CanSyncBadge(prefix+"-first"),"New badges wait for a recognized server catalogue.");TrainingMemoryProgress.ServerRecognized(name,owner);
                Check(TrainingMemoryProgress.CanSyncBadge(prefix+"-first") && !TrainingMemoryProgress.CanSyncBadge("athlete-one-heart-"+prefix),"Athlete waits for level20sync before its500XP request.");
                LevelProgress.Confirm(pending.Single(e=>e.level==20));Check(TrainingMemoryProgress.CanSyncBadge("athlete-one-heart-"+prefix),"Athlete reward becomes eligible after prerequisite sync.");
                Check(LevelProgress.Get("Pairs")==null && LevelProgress.Get("Flash")==null && LevelProgress.Get("Boxes")==null,"Legacy level histories stay unchanged.");
                game.StartLevel(1);game.BeginStudy();UserConstants.s_user=new User{id=1999999899,username="Other validation owner"};game.Tick(0);Check(!game.IsOpen,"Account switch closes the old board.");
            }
            // Render the same seven-tile layout used by the live Training menu.
            foreach(bool tablet in new[]{false,true}){
                int width=tablet?1200:800,height=tablet?1600:1734;((RectTransform)root.transform).sizeDelta=new Vector2(width,height);camera.orthographicSize=height*.5f;
                var tiles=new System.Collections.Generic.List<RectTransform>();foreach(string title in new[]{"Pairs","Boxes","Flash","Chain"}){var tile=ChainGame.Panel(host,title,Vector2.zero,Vector2.one,Color.white);tile.AddComponent<Button>();tiles.Add((RectTransform)tile.transform);}
                TrainingHubLayout.Arrange(host,tiles,host.rect.yMax-200);Canvas.ForceUpdateCanvases();
                Check(tiles.Count==7 && tiles.All(t=>t!=null),"Seven Memory tiles retain the existing games.");
                Capture(canvas,camera,width,height,"training-seven-games"+(tablet?"-tablet":"-phone"));
                foreach(var child in host.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
            Check(SagaRoute.Count==240 && SagaRoute.Games.Length==6,"Neither new Training entry changes Saga.");
            Check(ExtraAchievements.Built().Where(a=>a.constantString.StartsWith("sort-") || a.constantString.StartsWith("flashingpairs-") || a.constantString=="athlete-one-heart-sort" || a.constantString=="athlete-one-heart-flashingpairs").All(a=>a.icon!=null),"Every new badge has existing Memotopia artwork.");
            Debug.Log("TRAINING_MEMORY_VALIDATION_PASSED:both native games,20tiers,phone/tablet,identical stationary pairs,SORT swaps/DONE,study/recall clocks,pause,hearts,results,owner isolation,statistics,badges,Athlete,outbox/server readiness,unchanged Saga/legacy levels.");
        }finally{if(game!=null)game.Close();UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(camera.gameObject);TrainingMemoryProgress.SuppressNetworkForValidation=false;UserConstants.s_user=prior;ChallengeConstants.s_isChallenge=challenge;}
    }
}
