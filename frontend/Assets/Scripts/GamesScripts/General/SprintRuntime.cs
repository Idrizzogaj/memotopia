using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Assets.Script.Constants;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Session controller only. All study/recall controls remain the original game scenes.
public sealed class SprintRuntime : MonoBehaviour {
 public static SprintRuntime Current {get;private set;}
 public static bool Active {get{return Current!=null;}}
 public ChallengeSprintState State {get;private set;}
 public SprintBattleView Battle {get;private set;}
 public int LegIndex {get;private set;}
 public int Size {get{return ChallengeSprintRules.StageSize(Game,State==null?0:State.Stage);}}
 public string Game {get{return Battle.legs[LegIndex].game;}}
 public int StageSeed {get{return unchecked(Battle.legs[LegIndex].seed+(State==null?0:State.Stage)*104729);}}
 public SprintRandom Random {get;private set;}
 public bool Ready {get{return State!=null && !State.Finished && !transition && !ending && !connecting && quitDialog==null;}}
 private bool connecting;private float savedScale=1;private GameObject connectionOverlay;
 private GameObject stageRoot,stageTemplate,templateHolder;private ChainGame chainGame;
 private int owner;private bool transition,ending,introStarting,paced,cancelling,closed;private SprintAPI api;private GameObject quitDialog;private Button retry;
 private float progressAt;private bool progressBusy;private int liveUnits;
 private Image pulse; // live rounds: a faint green or red wash in the last ten seconds, breathing every two seconds
 private Button waitingBack,exitButton;private Canvas hud;private Text timer,cue,status;private Image lead;private RectTransform paceTrack,paceCentre;private bool verticalPace;private GameObject introCover;private float cueUntil;
 private readonly HashSet<string> solved=new HashSet<string>();
 private SprintTrace[] opponent=new SprintTrace[0];private Action<SprintBattleView> finished;
#if UNITY_EDITOR
 public static Func<long> EditorNow;
#endif
 private long Now {get{
#if UNITY_EDITOR
  if(EditorNow!=null)return EditorNow();
#endif
  return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
 }}
 public string ClockText {get{return State==null?"90":Mathf.CeilToInt(State.Remaining(Now)/1000f).ToString();}}
 public static void Begin(SprintBattleView battle,Action<SprintBattleView> finished){
  if(Active)throw new InvalidOperationException("A sprint is already active");
  var root=new GameObject("Challenge Sprint90");DontDestroyOnLoad(root);
  var runtime=root.AddComponent<SprintRuntime>();Current=runtime;runtime.Battle=battle;runtime.LegIndex=battle.legs.Length-1;runtime.owner=GameManager.AchievementUserId;runtime.finished=finished;runtime.api=root.AddComponent<SprintAPI>();
  var leg=battle.legs[runtime.LegIndex];var result=runtime.owner==battle.ownerId?leg.recipientResult:leg.ownerResult;
  runtime.paced=result!=null;if(result!=null && result.trace!=null)runtime.opponent=result.trace;
  PlayerPrefs.SetString("sprint.active."+runtime.owner,JsonUtility.ToJson(battle));PlayerPrefs.Save();
  runtime.Random=new SprintRandom(runtime.StageSeed);runtime.BuildHud();SceneManager.sceneLoaded+=runtime.SceneLoaded;runtime.LoadGame();
 }
 private void BuildHud(){
  var root=new GameObject("Sprint HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));root.transform.SetParent(transform,false);
  hud=root.GetComponent<Canvas>();hud.renderMode=RenderMode.ScreenSpaceOverlay;hud.sortingOrder=28000;   // above every screen of the menu/game scenes, so nothing underneath can show through the white intro cover
 
  var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(800,1400);
  pulse=ChainGame.Panel(root.transform,"Live pulse",Vector2.zero,Vector2.one,Color.clear).GetComponent<Image>();pulse.raycastTarget=false;pulse.transform.SetAsFirstSibling();
  edges=new Image[1];   // coloured frame around the playing area, rounded on the inside to match the phone's round corners
  edges[0]=ChainGame.Panel(pulse.transform,"Frame",Vector2.zero,Vector2.one,Color.clear).GetComponent<Image>();edges[0].raycastTarget=false;
  edges[0].sprite=FrameSprite();edges[0].type=Image.Type.Sliced;
  timer=ChainGame.Label(root.transform,"90",new Vector2(.43f,.91f),new Vector2(.57f,.96f),38,ChainGame.Ink);timer.gameObject.SetActive(Game=="Chain" || Game=="Says");
  status=ChainGame.Label(root.transform,"",new Vector2(.1f,.86f),new Vector2(.9f,.90f),22,ChainGame.Ink);
  cue=ChainGame.Label(root.transform,"",new Vector2(.05f,.40f),new Vector2(.95f,.63f),72,ChainGame.Ink);cue.fontStyle=FontStyle.Bold;
  var track=ChainGame.Panel(root.transform,"Opponent pace",new Vector2(.18f,.90f),new Vector2(.82f,.908f),Color.clear);   // the thin bar is gone: the frame and the number show the lead
  paceTrack=(RectTransform)track.transform;
  lead=ChainGame.Panel(track.transform,"Lead",new Vector2(.5f,0),new Vector2(.5f,1),Color.green).GetComponent<Image>();lead.raycastTarget=false;
  var centre=ChainGame.Panel(track.transform,"Centre",new Vector2(.497f,-.4f),new Vector2(.503f,1.4f),Color.clear);centre.GetComponent<Image>().raycastTarget=false;track.GetComponent<Image>().raycastTarget=false;
  paceCentre=(RectTransform)centre.transform;
  introCover=ChainGame.Panel(root.transform,"Original round intro cover",Vector2.zero,Vector2.one,Color.white);cue.transform.SetAsLastSibling();
  retry=SprintUi.Button(root.transform,"Retry",new Vector2(.25f,.20f),new Vector2(.75f,.29f),()=>{retry.gameObject.SetActive(false);if(cancelling)Cancel();else if(State==null)StartCoroutine(Intro());else StartCoroutine(Submit());});retry.gameObject.SetActive(false);
  waitingBack=SprintUi.Back(root.transform,Quit);
  exitButton=SprintUi.Button(root.transform,"Leave",new Vector2(.73f,.925f),new Vector2(.98f,.975f),Quit);
  // The reaction bar under the game is gone: it made the game slow and the room has the chat now.
  connectionOverlay=ChainGame.Panel(root.transform,"Connection recovery",Vector2.zero,Vector2.one,new Color(1,1,1,.12f));
  var wifi=new GameObject("Connection wifi",typeof(RectTransform),typeof(CanvasRenderer),typeof(PresenceIndicator));wifi.transform.SetParent(connectionOverlay.transform,false);var wifiRect=(RectTransform)wifi.transform;wifiRect.anchorMin=wifiRect.anchorMax=new Vector2(.5f,.55f);wifiRect.sizeDelta=new Vector2(250,250);wifi.GetComponent<PresenceIndicator>().color=new Color(.8f,.05f,.12f,.24f);wifi.GetComponent<PresenceIndicator>().raycastTarget=false;
  ChainGame.Label(connectionOverlay.transform,"Connecting",new Vector2(.15f,.38f),new Vector2(.85f,.46f),44,new Color(.65f,.08f,.12f));connectionOverlay.SetActive(false);
 }
 private void SceneLoaded(Scene scene,LoadSceneMode mode){
  if(!Active || ending)return;
  transition=false;
  if(Game=="Chain"){StartCoroutine(OpenChain());return;}
  if(Game=="Says"){StartCoroutine(OpenSays());return;}
  // Capture the actual scene before Start initialises the first round. Inactive parent
  // prevents the stored template's behaviours from running or subscribing to events.
  var roots=scene.GetRootGameObjects();stageRoot=new GameObject("Sprint original scene roots");
  foreach(var root in roots)root.transform.SetParent(stageRoot.transform,true);
  templateHolder=new GameObject("Inactive original scene template");templateHolder.transform.SetParent(transform,false);templateHolder.SetActive(false);
  stageTemplate=Instantiate(stageRoot,templateHolder.transform,false);stageTemplate.name="Sprint stage template";
 }
 private IEnumerator OpenChain(){
  yield return null;var menu=FindObjectOfType<MenuNavigation>();if(menu==null){Fail("Could not open Chain");yield break;}
  menu.GoToTraining();ChainGame.Attach((RectTransform)menu.trainingScreen.transform);
  chainGame=menu.trainingScreen.GetComponentInChildren<ChainGame>(true);chainGame.Open();chainGame.StartLevel(20);
 }
 private SaysGame saysGame;
 private IEnumerator OpenSays(){
  yield return null;var menu=FindObjectOfType<MenuNavigation>();if(menu==null){Fail("Could not open Says");yield break;}
  menu.GoToTraining();saysGame=SaysGame.OpenSprint((RectTransform)menu.trainingScreen.transform);
 }
 private void LoadGame(){
  ChallengeConstants.s_isChallenge=true;LevelScript._selectedLevel=Battle.tier;
  Random=new SprintRandom(StageSeed);solved.Clear();
  SceneManager.LoadSceneAsync(Game=="Chain" || Game=="Says"?"GameMenu":Game+"Scene");
 }
 public IEnumerator Intro(){
  if(State!=null)yield break;
  if(introStarting){while(State==null && !ending)yield return null;yield break;}
  introStarting=true;
  if(Battle.live)cue.text="Waiting for your opponent to join...";
  else {cue.text="Neurons on the ready";yield return new WaitForSecondsRealtime(2);}
  bool waiting=true;string failure=null;
  api.Request<SprintBattleView>("/"+Battle.id+"/start","{}",battle=>{Battle=battle;waiting=false;},error=>{failure=error;waiting=false;});
  while(waiting)yield return null;
  if(failure!=null){introStarting=false;Fail(failure);while(State==null && !ending)yield return null;yield break;}
  if(Concluded(Battle)){ReturnToLobby(Battle);yield break;}
  if(Battle.live){
   // Both originals must be loaded before the server schedules one common deadline.
   float waitStart=Time.realtimeSinceStartup; // the opponent has 30 seconds to start; the last 5 are counted down on screen
   while(Battle.legs[LegIndex].liveStart==0){
    for(float t=0;t<1f;t+=.1f){float left=30f-(Time.realtimeSinceStartup-waitStart);cue.text=left<=5f?"Game will time out in "+Mathf.CeilToInt(Mathf.Max(left,0))+" s":"Waiting for your opponent to join...";yield return new WaitForSecondsRealtime(.1f);}
    if(Time.realtimeSinceStartup-waitStart>=30f){cue.text="Timed out. Your opponent did not start.";yield return new WaitForSecondsRealtime(1.5f);introStarting=false;ReturnToLobby(Battle);yield break;}
    waiting=true;failure=null;api.Request<SprintBattleView>("/"+Battle.id,null,battle=>{Battle=battle;waiting=false;},error=>{failure=error;waiting=false;});
    while(waiting)yield return null;
    if(failure!=null){introStarting=false;Fail(failure);while(State==null && !ending)yield return null;yield break;}
    if(Concluded(Battle)){ReturnToLobby(Battle);yield break;}
   }
  }
  long start=owner==Battle.ownerId?Battle.legs[LegIndex].ownerStart:Battle.legs[LegIndex].recipientStart;
  long target=Now+(start-Battle.serverTime)-Battle.roundTripMs/2;
  if(Battle.live){
   // One clock for the whole run-up, driven by the common server deadline: "Neurons on the ready", then 3 - 2 - 1 - GO! with a pop on every change.
   // GO! is said on the cover; the game appears at the same moment.
   int lastDigit=-1;float popAt=0;
   while(Now<target){
    long rem=target-Now;int digit=-1;
    if(rem>3500)cue.text="Neurons on the ready";else if(rem>500){digit=(int)((rem+499)/1000);cue.text=digit.ToString();}else{digit=0;cue.text="GO!";}
    if(digit!=lastDigit){lastDigit=digit;popAt=Time.realtimeSinceStartup;}
    float k=digit>=0?Mathf.Clamp01(1f-(Time.realtimeSinceStartup-popAt)/.4f):0f;cue.rectTransform.localScale=Vector3.one*(1f+.4f*k*k);
    yield return null;
   }
   cue.rectTransform.localScale=Vector3.one;
  }
  State=new ChallengeSprintState(Game,Battle.tier,target);
  introCover.SetActive(false);
  waitingBack.gameObject.SetActive(false);
  cue.text="";cueUntil=0;
 }
 public static IEnumerator ReadyIntro(){if(Active)yield return Current.Intro();}
 public bool Turn(){return Ready && State.Turn(Now);}
 public void Error(){if(Ready)State.Error(Now);}
 public bool Solve(string identity){
  if(!Ready || !solved.Add(identity))return false;
  bool complete=State.Solve(Now);if(complete){transition=true;StartCoroutine(NextStage());}return complete;
 }
 private IEnumerator NextStage(){
  yield return null;if(ending || !State.Tick(Now))yield break;
  Random=new SprintRandom(StageSeed);solved.Clear();
  if(Game=="Chain"){transition=false;chainGame.StartLevel(20);yield break;}
  if(Game=="Says"){transition=false;saysGame.NextSprintStage();yield break;}
  stageRoot.SetActive(false);Destroy(stageRoot);
  var next=Instantiate(stageTemplate,templateHolder.transform,false);next.SetActive(false);next.transform.SetParent(null,true);
  SceneManager.MoveGameObjectToScene(next,SceneManager.GetActiveScene());stageRoot=next;transition=false;next.SetActive(true);
 }
 private void Update(){
  if(GameManager.AchievementUserId!=owner){Close();return;}
  if(exitButton!=null){var exitText=exitButton.GetComponentInChildren<Text>();string want=State==null?"Leave":"Give up";if(exitText!=null && exitText.text!=want)exitText.text=want;}   // Give up only once the round has really started
  if(State==null || ending)return;
  State.Tick(Now);int remaining=State.Remaining(Now);
  if(Battle.live && Application.internetReachability==NetworkReachability.NotReachable)SetConnecting(true);
  if(connecting && State.Finished){Cancel(true);return;}
  timer.text=Mathf.CeilToInt(remaining/1000f).ToString();
  string announcement=ChallengeSprintRules.Cue(lastRemaining,remaining);lastRemaining=remaining;
  // No text in the middle of the game: "Half time" and "10" are two quick pulses, the last three seconds are three pulses.
  if(announcement=="Half time!")doublePulseAt=Time.realtimeSinceStartup;
  if(Time.realtimeSinceStartup>cueUntil)cue.text="";
  int own=State.NetRaw;   // every wrong tap costs one point, also below zero
  if(own>progressPeak)progressPeak=own;   // the server only accepts rising progress: the friend sees the peak, the final result carries the penalties
  if(Battle.live && !progressBusy && Time.unscaledTime>=progressAt){
   progressAt=Time.unscaledTime+1;progressBusy=true;
   api.Request<SprintBattleView>("/"+Battle.id+"/progress",JsonUtility.ToJson(new SprintProgress{legIndex=LegIndex,ms=90000-remaining,units=progressPeak}),value=>{
    if(this==null || closed)return;progressBusy=false;
    if(connecting && State.Remaining(Now)<=0){Cancel(true);return;}
    SetConnecting(false);Battle=value;var leg=value.legs[LegIndex];liveUnits=owner==value.ownerId?leg.recipientUnits:leg.ownerUnits;
    if(value.done && !ending){ending=true;SprintLobby.Latest=value;ToMenu(value);}
   },error=>{if(this==null || closed)return;progressBusy=false;SetConnecting(true);},3);
  }
  int gap=own-(Battle.live?liveUnits:ChallengeSprintRules.OpponentAt(opponent,90000-remaining));
  float dt=Time.realtimeSinceStartup-doublePulseAt,dp=Mathf.Max(Mathf.Pow(1f-Mathf.Clamp01(dt/.5f),2f),dt>=.65f?Mathf.Pow(1f-Mathf.Clamp01((dt-.65f)/.5f),2f):0f);
  if(pulse!=null && dt<1.2f && remaining>3000){pulse.color=new Color(.42f,.11f,.88f,.38f*dp);}
  else if(pulse!=null && remaining>0 && remaining<=3000){   // 3 - 2 - 1: one clear pulse of the whole screen edge-to-edge on every second, so the last three seconds can be felt without reading
   float since=1f-(remaining%1000)/1000f;if(remaining%1000==0)since=0;float beat=Mathf.Pow(1f-Mathf.Clamp01(since/.6f),2f);
   pulse.color=new Color(1f,.55f,.1f,.42f*beat);
  }
  else if(pulse!=null){if(Battle.live && remaining>0 && remaining<=10000 && gap!=0){float breath=.5f+.5f*Mathf.Sin(Time.unscaledTime*Mathf.PI*.8f);Color tone=gap>0?new Color(0f,.72f,.2f):new Color(.95f,.08f,.12f);pulse.color=new Color(tone.r,tone.g,tone.b,Mathf.Lerp(.05f,.14f,breath));}else pulse.color=Color.clear;}
  // The whole playing area is framed in the lead colour: green ahead, red behind, grey level. The number sits by the clock: +4, −3 or =.
  leadShown=paced || Battle.live;
  statusTone=!leadShown?ChainGame.Ink:gap>0?new Color(.05f,.5f,.25f):gap<0?new Color(.78f,.15f,.2f):new Color(.42f,.4f,.5f);
  SetFrame(!leadShown?Color.clear:gap>0?new Color(.13f,.72f,.38f,.92f):gap<0?new Color(.9f,.24f,.3f,.92f):new Color(.66f,.64f,.74f,.8f));   // sharp but not harsh: clear, slightly softened tones
  if(paced || Battle.live){float fraction=Mathf.Clamp(gap/20f,-1,1);lead.rectTransform.anchorMin=verticalPace?new Vector2(0,.5f+Mathf.Min(0,fraction)*.5f):new Vector2(.5f+Mathf.Min(0,fraction)*.5f,0);lead.rectTransform.anchorMax=verticalPace?new Vector2(1,.5f+Mathf.Max(0,fraction)*.5f):new Vector2(.5f+Mathf.Max(0,fraction)*.5f,1);lead.color=Color.clear;status.text=gap==0?"=":gap>0?"+"+gap:"−"+(-gap);}
  else status.text="Set the pace!";
  if(State.Finished){if(connecting)Cancel(true);else{ending=true;StartCoroutine(Submit());}}
 }
 private void LateUpdate(){
  if(hud==null || paceTrack==null || status==null)return;var space=(RectTransform)hud.transform;bool vertical=space.rect.height<space.rect.width*1.6f;
  if(vertical!=verticalPace){var a=lead.rectTransform.anchorMin;var b=lead.rectTransform.anchorMax;lead.rectTransform.anchorMin=new Vector2(a.y,a.x);lead.rectTransform.anchorMax=new Vector2(b.y,b.x);verticalPace=vertical;}
  var label=status.rectTransform;
  if(vertical){paceTrack.anchorMin=new Vector2(.98f,.32f);paceTrack.anchorMax=new Vector2(.99f,.78f);paceCentre.anchorMin=new Vector2(-.4f,.497f);paceCentre.anchorMax=new Vector2(1.4f,.503f);label.anchorMin=label.anchorMax=new Vector2(.95f,.55f);label.sizeDelta=new Vector2(330,24);label.anchoredPosition=Vector2.zero;label.localRotation=Quaternion.Euler(0,0,90);status.fontSize=status.resizeTextMaxSize=leadShown?44:20;status.fontStyle=leadShown?FontStyle.Bold:FontStyle.Normal;status.color=leadShown?statusTone:(Game=="Flash"?ChainGame.Ink:Color.white);}
  else{paceTrack.anchorMin=new Vector2(.18f,.90f);paceTrack.anchorMax=new Vector2(.82f,.908f);paceCentre.anchorMin=new Vector2(.497f,-.4f);paceCentre.anchorMax=new Vector2(.503f,1.4f);label.localRotation=Quaternion.identity;label.anchorMin=new Vector2(.3f,leadShown?.835f:.86f);label.anchorMax=new Vector2(.7f,leadShown?.905f:.90f);label.offsetMin=label.offsetMax=Vector2.zero;status.fontSize=status.resizeTextMaxSize=leadShown?64:22;status.fontStyle=leadShown?FontStyle.Bold:FontStyle.Normal;status.color=statusTone;}
 }
 private static Sprite frameSprite;
 // A 9-sliced ring: square outside, inner opening with rounded corners (white, tinted by the lead colour).
 private static Sprite FrameSprite(){
  if(frameSprite!=null)return frameSprite;
  const int S=256;const float t=30f,r=70f;var tex=new Texture2D(S,S,TextureFormat.RGBA32,false);var px=new Color32[S*S];float h=S/2f-t;
  for(int y=0;y<S;y++)for(int x=0;x<S;x++){
   float qx=Mathf.Abs(x+.5f-S/2f)-(h-r),qy=Mathf.Abs(y+.5f-S/2f)-(h-r);
   float d=new Vector2(Mathf.Max(qx,0),Mathf.Max(qy,0)).magnitude+Mathf.Min(Mathf.Max(qx,qy),0)-r;
   px[y*S+x]=new Color32(255,255,255,(byte)(Mathf.Clamp01(d+.5f)*255f));}
  tex.SetPixels32(px);tex.Apply();tex.wrapMode=TextureWrapMode.Clamp;
  frameSprite=Sprite.Create(tex,new Rect(0,0,S,S),new Vector2(.5f,.5f),100f,0,SpriteMeshType.FullRect,new Vector4(102,102,102,102));
  return frameSprite;}
 private bool leadShown;private Color statusTone=Color.black;private int progressPeak;private Image[] edges;private void SetFrame(Color c){if(edges!=null)foreach(var e in edges)if(e!=null)e.color=c;}
 private int lastRemaining=90000;private float doublePulseAt=-10f;
 private IEnumerator Submit(){
  if(quitDialog!=null){Destroy(quitDialog);quitDialog=null;}
  cue.text="BRAINS OUT!";cue.rectTransform.localScale=Vector3.one;
  // Time is up: the game underneath must stop at once (Flash kept showing its pictures while the result was sent) and is hidden behind a white cover.
  foreach(var game in FindObjectsOfType<GamesScript>())if(game.gameObject.scene==SceneManager.GetActiveScene()){game.StopAllCoroutines();game.enabled=false;}
  if(chainGame!=null)chainGame.enabled=false;
  if(introCover!=null){introCover.SetActive(true);cue.transform.SetAsLastSibling();}
  foreach(var canvas in FindObjectsOfType<Canvas>())if(canvas.gameObject.scene==SceneManager.GetActiveScene()){var group=canvas.GetComponent<CanvasGroup>();if(group==null)group=canvas.gameObject.AddComponent<CanvasGroup>();group.interactable=false;group.blocksRaycasts=false;}
  string payload=JsonUtility.ToJson(new SprintSubmit{legIndex=LegIndex,result=State.Result()});
  PlayerPrefs.SetString("sprint.pending."+owner,JsonUtility.ToJson(Battle)+"\n"+payload);PlayerPrefs.Save();
  PlayerPrefs.DeleteKey("sprint.active."+owner);PlayerPrefs.Save();
  yield return new WaitForSecondsRealtime(1);
  api.Request<SprintBattleView>("/"+Battle.id+"/result",payload,battle=>{
   PlayerPrefs.DeleteKey("sprint.pending."+owner);PlayerPrefs.Save();SprintLobby.Latest=battle;var callback=finished;ToMenu(battle);if(callback!=null)callback(battle);
  },Fail);
 }
 private bool Concluded(SprintBattleView battle){return battle.done || (battle.legs!=null && LegIndex<battle.legs.Length && (owner==battle.ownerId?battle.legs[LegIndex].ownerPlayed:battle.legs[LegIndex].recipientPlayed));}
 private void ReturnToLobby(SprintBattleView battle){if(closed)return;PlayerPrefs.DeleteKey("sprint.pending."+owner);if(battle.done)PlayerPrefs.DeleteKey("sprint.cancel."+owner);PlayerPrefs.Save();SprintLobby.Latest=battle;ToMenu(battle);}
 private void Fail(string error){
  cue.text="";status.text=error;retry.gameObject.SetActive(true);retry.transform.SetAsLastSibling();waitingBack.gameObject.SetActive(true);
  api.Request<SprintBattleView>("/"+Battle.id,null,battle=>{if(this!=null && Concluded(battle))ReturnToLobby(battle);},ignored=>{});
 }
 public void Quit(){
  if(quitDialog!=null)return;
  quitDialog=Instantiate(Resources.Load<GameObject>("Prefabs/GamePopUps/MidGameQuitPanel"),hud.transform,false);
  var content=quitDialog.transform.GetChild(0);var no=content.GetChild(2).GetComponent<Button>();var yes=content.GetChild(3).GetComponent<Button>();
  foreach(var text in content.GetComponentsInChildren<Text>(true))text.text=text.text.Replace("quit?",State==null?"leave?":"give up?").Replace("Quit?",State==null?"Leave?":"Give up?");
  no.onClick=new Button.ButtonClickedEvent();yes.onClick=new Button.ButtonClickedEvent();
  no.onClick.AddListener(()=>{Destroy(quitDialog);quitDialog=null;});
  yes.onClick.AddListener(()=>{Destroy(quitDialog);quitDialog=null;Cancel();});
 }
 private void Cancel(bool connectionLost=false){
  ending=cancelling=true;
  Battle.endReason=connectionLost?"connection":"gave_up";
  PlayerPrefs.SetString("sprint.cancel."+owner,JsonUtility.ToJson(Battle));PlayerPrefs.Save();
  api.Request<SprintBattleView>("/"+Battle.id+"/cancel",JsonUtility.ToJson(new SprintCancel{reason=Battle.endReason}),ReturnToLobby,error=>{if(closed)return;ToMenu(null);});
 }
 private void SetConnecting(bool value){
  if(connecting==value)return;connecting=value;
  if(value){savedScale=Time.timeScale;Time.timeScale=0;}else Time.timeScale=savedScale;
  if(connectionOverlay!=null){connectionOverlay.SetActive(value);connectionOverlay.transform.SetAsLastSibling();}
 }
 private void OnApplicationPause(bool paused){if(Battle!=null && Battle.live && State!=null && !ending){SetConnecting(true);progressAt=0;}}
 // Never a black screen between the game and the menu: a cover with the result stays up until the menu (or the room) is ready.
 private void ToMenu(SprintBattleView battle){ResultCover.Show(battle,owner);Close();SceneManager.LoadSceneAsync("GameMenu");}
 public void Close(){
  if(closed)return;closed=true;
  if(LiveRoom.InSession)LiveRoom.PlayedGame=true;   // after any end (finished, left, given up) the room is shown again if the friend is still there
  SetConnecting(false);
  PlayerPrefs.DeleteKey("sprint.active."+owner);PlayerPrefs.Save();
  SceneManager.sceneLoaded-=SceneLoaded;
  // The old scene can survive until the asynchronous menu load completes. Do not
  // let its normal180second training timers or coroutines resume in that gap.
  if(stageRoot!=null)stageRoot.SetActive(false);
  foreach(var game in FindObjectsOfType<GamesScript>())if(game.gameObject.scene==SceneManager.GetActiveScene()){game.StopAllCoroutines();game.enabled=false;}
  if(chainGame!=null)chainGame.enabled=false;
  ChallengeConstants.s_isChallenge=false;CardFaces.EndSession();Current=null;Destroy(gameObject);
 }
 private void OnDestroy(){SceneManager.sceneLoaded-=SceneLoaded;if(Current==this)Current=null;}
}

// Shown from the moment a game ends until the menu (or the live room) is on screen, so the screen is never black.
public sealed class ResultCover : MonoBehaviour
{
 private static ResultCover instance;
 private float shownAt, fadeFrom = -1f; private CanvasGroup group;
 public static void Show(SprintBattleView battle, int me)
 {
  if (instance != null) { if (instance.gameObject != null) Destroy(instance.gameObject); instance = null; }
  string headline = "Back to the menu", sub = ""; Color tone = new Color32(107, 29, 224, 255);
  if (battle != null)
  {
   string other = me == battle.ownerId ? battle.recipientName : battle.ownerName; if (string.IsNullOrEmpty(other)) other = "your friend";
   if (battle.done)
   {
    if (battle.winner == 0) { headline = "A draw - well played!"; sub = "You and " + other + " were level"; }
    else if (battle.winner == me) { headline = "Great - you won!"; sub = "Well done against " + other; tone = new Color32(46, 150, 90, 255); }
    else { headline = "Oh no, better luck next time!"; sub = other + " won this one"; tone = new Color32(214, 80, 120, 255); }
   }
   else { headline = "Nice game!"; sub = "Waiting for " + other + " to finish…"; }
  }
  var go = new GameObject("Result cover", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
  DontDestroyOnLoad(go);
  var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 29000;
  var scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(800, 600); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; scaler.matchWidthOrHeight = 0f;
  var ground = new GameObject("Ground", typeof(RectTransform), typeof(Image)); ground.transform.SetParent(go.transform, false);
  var gr = (RectTransform)ground.transform; gr.anchorMin = Vector2.zero; gr.anchorMax = Vector2.one; gr.offsetMin = gr.offsetMax = Vector2.zero;
  ground.GetComponent<Image>().color = tone;
  var head = ChainGame.Label(go.transform, headline, new Vector2(.08f, .50f), new Vector2(.92f, .62f), 56, Color.white); head.fontStyle = FontStyle.Bold;
  ChainGame.Label(go.transform, sub, new Vector2(.08f, .40f), new Vector2(.92f, .48f), 34, new Color(1, 1, 1, .85f));
  var cover = go.AddComponent<ResultCover>(); cover.shownAt = Time.unscaledTime; cover.group = go.GetComponent<CanvasGroup>(); instance = cover;
 }
 private void Update()
 {
  float elapsed = Time.unscaledTime - shownAt;
  if (fadeFrom >= 0f)
  {
   float k = (Time.unscaledTime - fadeFrom) / .4f; group.alpha = 1f - Mathf.Clamp01(k);
   if (k >= 1f) { if (instance == this) instance = null; Destroy(gameObject); }
   return;
  }
  bool menu = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "GameMenu";
  bool roomUp = !LiveRoom.ShouldReturn || (LiveRoom.Current != null && LiveRoom.Current.IsOpen);
  if ((menu && elapsed >= 2.2f && roomUp) || elapsed > (LiveRoom.InSession ? 20f : 9f)) fadeFrom = Time.unscaledTime;   // in a room the cover waits for the room, never shows the plain menu in between
 }
}
