using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Native Focus training with account-scoped device records and standard achievement sync.
public sealed class FocusGame : MonoBehaviour {
 public static readonly Color Teal=new Color32(0,112,122,255),Green=new Color32(22,131,84,255),Red=new Color32(206,56,88,255);
 // Each Focus game has its own soft rainbow shade (red, orange, green, blue); Deep() is the same hue for text on white.
 public static readonly Color[] Tones={new Color32(255,107,107,255),new Color32(255,159,67,255),new Color32(91,209,107,255),new Color32(77,140,255,255)};
 public static Color Deep(int game){var c=Tones[game];return new Color(c.r*.62f,c.g*.62f,c.b*.62f,1f);}
 readonly System.Random random=new System.Random();readonly List<string> earned=new List<string>();
 GameObject overlay,body,popup;Text clock,levelText,scoreText,scoreLabel,message,rule,answerText,questionText,roundText;Button start,minus,plus,help;
 int owner,runOwner,flashPart;string runId;int kind,level,startLevel=1,score,correct,errors,streak,cursor,questionIndex,priorFrameRate;float remaining=90,last,messageUntil;PracticeSession practiceRun;bool practice,playing,transition,flashWatching;float flashRemaining;string answer="";
 FocusRules.Sum sum;int[] sequence;readonly List<Arena> arenas=new List<Arena>();
 sealed class NativeBall {public FocusRules.Ball State;public Image Image,Halo;}
 sealed class Arena {public int Target;public RectTransform Box;public List<NativeBall> Balls=new List<NativeBall>();public Image[] Walls=new Image[4];public Text Count;}
 public static FocusGame Open(RectTransform parent,int kind){var game=parent.GetComponent<FocusGame>()??parent.gameObject.AddComponent<FocusGame>();game.Show(kind);return game;}
 Text Label(Transform parent,string value,Vector2 min,Vector2 max,int size,Color color){var text=ChainGame.Label(parent,value,min,max,size,color);text.fontStyle=FontStyle.Bold;text.raycastTarget=false;return text;}
 Button Button(Transform parent,string caption,Vector2 min,Vector2 max,UnityEngine.Events.UnityAction click){var button=SprintUi.Button(parent,caption,min,max,click);button.image.color=new Color32(254,191,75,255);button.image.sprite=UiArt.Soft();button.image.type=Image.Type.Sliced;button.image.pixelsPerUnitMultiplier=2.4f;return button;}
 void Show(int index){
  if(SprintRuntime.Active)return;Close();Assets.Script.Constants.ChallengeConstants.s_isChallenge=false;owner=GameManager.AchievementUserId;priorFrameRate=Application.targetFrameRate;Application.targetFrameRate=60;kind=index;practice=MemorySettings.Practice;startLevel=level=1;flashPart=0;score=correct=errors=streak=0;remaining=90;RefreshBest();
  overlay=ChainGame.Panel(transform,"Native Focus "+FocusRules.Names[kind],Vector2.zero,Vector2.one,Tones[kind]);
  Decorate(overlay.transform);
  // Reuse the actual Flash header frame, not a lookalike drawn for Focus.
  var template=Resources.Load<GameObject>("Prefabs/ExactFlashChainRecall");var source=template.GetComponentsInChildren<RectTransform>(true).First(t=>t.name=="Exact recall header");
  var header=UnityEngine.Object.Instantiate(source,overlay.transform,false);header.gameObject.SetActive(true);header.name="Original Focus header";header.anchorMin=new Vector2(.13f,.82f);header.anchorMax=new Vector2(.94f,.96f);header.offsetMin=header.offsetMax=Vector2.zero;header.localScale=Vector3.one;
  var frame=header.GetComponentsInChildren<Image>(true).FirstOrDefault(i=>i.name=="header")??header.GetComponentInChildren<Image>(true);
  foreach(var graphic in header.GetComponentsInChildren<Graphic>(true))graphic.enabled=graphic==frame;
  if(frame.transform!=header){frame.rectTransform.SetParent(header,false);frame.rectTransform.anchorMin=Vector2.zero;frame.rectTransform.anchorMax=Vector2.one;frame.rectTransform.offsetMin=frame.rectTransform.offsetMax=Vector2.zero;}
  frame.preserveAspect=false;frame.material=null;frame.color=Color.white;
  Label(header,FocusRules.Display[kind].ToUpperInvariant(),new Vector2(.05f,.69f),new Vector2(.95f,.88f),42,Deep(kind));
  Label(header,"Timer",new Vector2(.02f,.42f),new Vector2(.32f,.59f),23,Color.gray);clock=Label(header,"90",new Vector2(.02f,.12f),new Vector2(.32f,.44f),44,Deep(kind));
  Label(header,"Level",new Vector2(.35f,.42f),new Vector2(.65f,.59f),23,Color.gray);levelText=Label(header,"1",new Vector2(.35f,.12f),new Vector2(.65f,.44f),44,Deep(kind));
  scoreLabel=Label(header,"Score",new Vector2(.64f,.42f),new Vector2(.99f,.59f),23,Color.gray);scoreLabel.resizeTextForBestFit=true;scoreLabel.resizeTextMinSize=13;scoreLabel.resizeTextMaxSize=23;scoreText=Label(header,"0",new Vector2(.68f,.12f),new Vector2(.98f,.44f),44,Deep(kind));
  var back=SprintUi.Back(overlay.transform,Quit);foreach(var image in back.GetComponentsInChildren<Image>(true))image.color=Color.white;
  rule=Label(overlay.transform,"",new Vector2(.04f,.76f),new Vector2(.96f,.82f),24,Color.white);
  minus=Button(overlay.transform,"−",new Vector2(.19f,.70f),new Vector2(.34f,.75f),()=>SelectLevel(-1));plus=Button(overlay.transform,"+",new Vector2(.66f,.70f),new Vector2(.81f,.75f),()=>SelectLevel(1));
  roundText=Label(overlay.transform,"",new Vector2(.35f,.70f),new Vector2(.65f,.75f),25,Color.white);
  body=ChainGame.Panel(overlay.transform,"Focus board",new Vector2(.06f,.20f),new Vector2(.94f,.68f),Color.white);{var boardImage=body.GetComponent<Image>();boardImage.sprite=UiArt.Soft();boardImage.type=Image.Type.Sliced;boardImage.pixelsPerUnitMultiplier=2.4f;UiArt.AddShadow((RectTransform)body.transform,.25f,8,8);}
  message=Label(overlay.transform,"",new Vector2(.04f,.135f),new Vector2(.96f,.19f),27,Color.white);
  start=Button(overlay.transform,"START",new Vector2(.27f,.045f),new Vector2(.73f,.115f),Primary);help=HelpIcon(()=>FocusHowTo.Open(overlay.transform,owner,kind,null));Prepare();
 }
 // Big soft circles behind the game, the same cheerful touch as the original Memotopia screens.
 void Decorate(Transform parent){foreach(var spot in new[]{new Vector4(-.12f,.84f,.55f,.10f),new Vector4(.98f,.62f,.42f,.08f),new Vector4(.05f,.08f,.5f,.09f),new Vector4(.95f,.02f,.38f,.07f)}){var go=ChainGame.Panel(parent,"Soft circle",new Vector2(spot.x,spot.y),new Vector2(spot.x,spot.y),new Color(1,1,1,spot.w));var rect=(RectTransform)go.transform;rect.sizeDelta=Vector2.one*spot.z*900f;var image=go.GetComponent<Image>();image.sprite=Circle;image.raycastTarget=false;}}
 // A small round question mark instead of a HELP button.
 Button HelpIcon(UnityEngine.Events.UnityAction click){var go=ChainGame.Panel(overlay.transform,"Help",new Vector2(.05f,.047f),new Vector2(.19f,.113f),Color.clear);var button=go.AddComponent<Button>();button.transition=Selectable.Transition.None;button.onClick.AddListener(click);var icon=UiArt.IconImage(go.transform,"help",new Vector2(.12f,0f),new Vector2(.88f,1f));icon.color=new Color(1,1,1,.9f);return button;}
 void SelectLevel(int delta){if(playing)return;startLevel=level=Mathf.Clamp(startLevel+delta,1,FocusRules.Maximum(kind));flashPart=0;Prepare();}
 void Primary(){if(playing&&practice)Finish();else StartWithGuide();}
 public void StartWithGuide(){if(overlay==null||playing)return;if(startLevel==1&&FocusHowTo.Needed(owner,kind))FocusHowTo.Open(overlay.transform,owner,kind,Begin);else Begin();}
 public void Begin(){if(overlay==null)return;SaveRun(false);flashPart=0;runOwner=owner;practice=MemorySettings.Practice;if(practice)earned.Clear();practiceRun=practice?PracticeSession.Begin(this,"Focus."+FocusRules.Names[kind],startLevel,true):null;runId=practice?null:FocusStats.Begin(runOwner,kind,startLevel);StopAllCoroutines();Remove(popup);popup=null;level=startLevel;score=correct=errors=streak=0;remaining=90;playing=true;transition=false;last=Time.realtimeSinceStartup;start.gameObject.SetActive(practice);start.GetComponentInChildren<Text>().text=practice?"Finish":"START";help.gameObject.SetActive(false);minus.interactable=plus.interactable=false;minus.gameObject.SetActive(false);plus.gameObject.SetActive(false);Earn("focus-first");Earn(FocusAchievements.First[kind]);Prepare();Feedback(best>=0?"Score to beat: "+best:"GO!");}
 void Update(){if(overlay!=null && owner!=GameManager.AchievementUserId){Close();return;}float now=Time.realtimeSinceStartup;if(playing){if(popup==null)Tick(Mathf.Max(0,now-last));else if(practiceRun!=null)practiceRun.Tick(Mathf.Max(0,now-last));}last=now;if(message!=null && now>messageUntil)message.text="";}
 public void Tick(float elapsed){
  if(!playing)return;if(practiceRun!=null)practiceRun.Tick(elapsed);if(!practice)remaining=Mathf.Max(0,remaining-elapsed);if(!practice&&remaining<=0){Finish();return;}
  if(kind==2 && flashWatching){flashRemaining=Mathf.Max(0,flashRemaining-elapsed);if(flashRemaining<=0)HideFlashNumbers();}
  if(kind==1 && !transition)foreach(var arena in arenas)foreach(var ball in arena.Balls){
   bool armed=ball.State.Armed;int wall=ball.State.Step(Mathf.Min(elapsed,.06f));
   if(wall>=0){if(!armed && ball.State.Hits<arena.Target){Award(false);Flash(arena.Walls[wall],Red);}ball.State.Armed=false;}
   PlaceBall(ball,arena.Target);
  }
  Hud();
 }
 void Hud(){if(clock==null)return;clock.text=practice?PracticeSession.Clock(this):Mathf.CeilToInt(remaining).ToString();clock.color=!practice&&remaining<=10?Red:Deep(kind);levelText.text=level.ToString();scoreText.text=score.ToString();if(scoreLabel!=null)scoreLabel.text=best>=0?"Score · best "+best:"Score";roundText.text=(practice?"Practice · ":"")+"Level "+(playing?level:startLevel)+(kind==2?" · "+(flashPart+1)+"/3":"");}
 void Feedback(string value){if(message!=null)message.text=value;messageUntil=Time.realtimeSinceStartup+1.2f;}
 void Award(bool right){if(right){if(practiceRun!=null)practiceRun.Progress(level);score++;correct++;streak=0;Feedback("+1");}else{errors++;streak++;score--;Feedback("−1");WrongFeedback.Vibrate();}Hud();if(!right&&score<=-10&&playing){lostFocus=true;Finish();lostFocus=false;}}
 bool lostFocus;int best=-1;
 Color WallColour{get{return Color.Lerp(Color.white,Tones[kind],.35f);}}
 void RefreshBest(){best=-1;if(owner<=0)return;var game=FocusStats.Read(owner).games[kind];if(game.hasBest)best=game.bestScore;}
 void Prepare(){
  transition=false;flashWatching=false;arenas.Clear();for(int i=body.transform.childCount-1;i>=0;i--)Remove(body.transform.GetChild(i).gameObject);Hud();
  if(kind==0)MathBoard();else if(kind==1)BoxesBoard();else NumbersBoard();
  if(!playing)ReadyCard();
 }
 // Before START the board shows what the game is about, in a picture and one line, plus the score to beat.
 static readonly string[] Hints={"Solve as many sums as you can","Tap the wall before the ball hits it","Watch the numbers, then tap in order","Green goes up, red goes down"};
 void ReadyCard(){
  var card=ChainGame.Panel(body.transform,"Ready card",Vector2.zero,Vector2.one,Color.white);var back=card.GetComponent<Image>();back.sprite=UiArt.Soft();back.type=Image.Type.Sliced;back.pixelsPerUnitMultiplier=2.4f;back.raycastTarget=false;
  Canvas.ForceUpdateCanvases();var area=((RectTransform)body.transform).rect.size;float edge=Mathf.Min(area.x*.56f,area.y*.44f);var tile=ChainGame.Panel(card.transform,"Game tile",new Vector2(.5f,.66f),new Vector2(.5f,.66f),Tones[kind]);((RectTransform)tile.transform).sizeDelta=new Vector2(edge,edge);var tileImage=tile.GetComponent<Image>();tileImage.sprite=UiArt.Soft();tileImage.type=Image.Type.Sliced;tileImage.pixelsPerUnitMultiplier=2.4f;tileImage.raycastTarget=false;
  UiArt.IconImage(tile.transform,"focus_"+new[]{"math","boxes","flash","chain"}[kind],new Vector2(.04f,.04f),new Vector2(.96f,.96f));
  var hint=Label(card.transform,Hints[kind],new Vector2(.06f,.22f),new Vector2(.94f,.37f),32,Deep(kind));hint.fontStyle=FontStyle.Bold;
  if(best>=0)Label(card.transform,"Score to beat: "+best,new Vector2(.10f,.10f),new Vector2(.90f,.22f),28,Deep(kind));else Label(card.transform,"Press START",new Vector2(.10f,.10f),new Vector2(.90f,.22f),28,Deep(kind));
 }
 void NextLevel(){if(transition)return;transition=true;Feedback(kind==2 && flashPart<FocusRules.FlashParts-1?"Round complete!":"Level complete!");StartCoroutine(Advance());}
 IEnumerator Advance(){yield return new WaitForSecondsRealtime(.4f);if(!playing)yield break;if(kind==2 && flashPart<FocusRules.FlashParts-1){flashPart++;Prepare();yield break;}flashPart=0;int before=level;level=Mathf.Min(level+1,FocusRules.Maximum(kind));if(practiceRun!=null)practiceRun.Progress(level);Earn(FocusAchievements.Reached(kind,startLevel,before,level));Prepare();}
 void MathBoard(){
  questionIndex=0;questionText=Label(body.transform,"",new Vector2(.03f,.76f),new Vector2(.97f,.96f),68,ChainGame.Ink);answerText=Label(body.transform,"?",new Vector2(.12f,.62f),new Vector2(.88f,.78f),52,Teal);
  var keys=new[]{"1","2","3","4","5","6","7","8","9","Clear","0","OK"};for(int i=0;i<keys.Length;i++){string key=keys[i];int col=i%3,row=i/3;var button=Button(body.transform,key,new Vector2(.04f+col*.31f,.04f+(3-row)*.14f),new Vector2(.32f+col*.31f,.165f+(3-row)*.14f),()=>MathKey(key));if(key!="OK")button.image.color=new Color32(237,245,245,255);}NewQuestion();
 }
 void NewQuestion(){sum=FocusRules.Question(level,random);answer="";questionText.text=sum.Operator=="%"?sum.B+"% of "+sum.A:sum.A+" "+sum.Operator+" "+sum.B;answerText.text="?";rule.text="Up to "+sum.Limit+"  ·  "+(questionIndex+1)+" / "+sum.Count;}
 public void MathKey(string key){if(!playing || transition)return;
  if(key=="Clear")answer="";
  else if(key=="OK"){int parsed;if(!int.TryParse(answer,out parsed))return;if(parsed==sum.Answer){Award(true);questionIndex++;if(questionIndex>=sum.Count){NextLevel();return;}NewQuestion();}else{Award(false);answer="";}}
  else if(answer.Length<4)answer+=key;
  answerText.text=answer.Length==0?"?":answer;
 }
 static Sprite circle;
 public static Sprite Circle {get{
  if(circle!=null)return circle;const int size=64;var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);texture.hideFlags=HideFlags.HideAndDontSave;texture.filterMode=FilterMode.Bilinear;texture.wrapMode=TextureWrapMode.Clamp;
  var pixels=new Color[size*size];for(int y=0;y<size;y++)for(int x=0;x<size;x++){float distance=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(32,32));pixels[y*size+x]=new Color(1,1,1,Mathf.Clamp01(32-distance));}texture.SetPixels(pixels);texture.Apply();
  circle=Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);circle.hideFlags=HideFlags.HideAndDontSave;return circle;
 }}
 public static Button NumberToken(Transform parent,int key,Vector2 centre,float diameter,bool circle){
  Color colour=key>1000?Red:Green;var go=ChainGame.Panel(parent,"Token "+key,centre,centre,colour);var rect=(RectTransform)go.transform;rect.sizeDelta=new Vector2(diameter,diameter);var image=go.GetComponent<Image>();image.sprite=circle?Circle:UiArt.Soft();image.type=circle?Image.Type.Simple:Image.Type.Sliced;image.pixelsPerUnitMultiplier=1.9f;
  var inner=ChainGame.Panel(go.transform,"White centre",Vector2.zero,Vector2.one,Color.white).GetComponent<Image>();float rim=Mathf.Clamp(diameter*.085f,5f,10f);inner.rectTransform.offsetMin=new Vector2(rim,rim);inner.rectTransform.offsetMax=new Vector2(-rim,-rim);inner.color=Color.Lerp(Color.white,colour,.10f);inner.sprite=image.sprite;inner.type=image.type;inner.pixelsPerUnitMultiplier=2.4f;inner.raycastTarget=false;
  var text=ChainGame.Label(go.transform,(key%1000).ToString(),Vector2.zero,Vector2.one,Mathf.RoundToInt(diameter*.42f),colour);text.fontStyle=FontStyle.Bold;text.raycastTarget=false;var button=go.AddComponent<Button>();button.transition=Selectable.Transition.None;return button;
 }
 Button Token(int key,Vector2 centre,float diameter,bool circle){var button=NumberToken(body.transform,key,centre,diameter,circle);var text=button.GetComponentInChildren<Text>();button.onClick.AddListener(()=>Choose(key,button,text));return button;}
 void NumbersBoard(){
  sequence=FocusRules.Sequence(kind,level,flashPart);cursor=0;int mode=FocusRules.NumberMode(kind,level,flashPart),n=FocusRules.NumberCount(kind,level);rule.text=mode==0?"Green ↑":mode==1?"Red ↓":mode==2?"Green ↑ first. Then red ↓":"Alternate: Green ↑, Red ↓";Canvas.ForceUpdateCanvases();var size=((RectTransform)body.transform).rect.size;
  if(kind==2){
   var keys=sequence.OrderBy(_=>random.Next()).ToArray();var positions=new List<Vector3>();
   float baseSize=Mathf.Min(105,Mathf.Sqrt(size.x*size.y/keys.Length)*.52f);
   foreach(int key in keys){
    float diameter=baseSize*(.76f+(float)random.NextDouble()*.45f);Vector2 point=Vector2.zero;bool placed=false;
    for(int attempt=0;attempt<2500;attempt++){
     point=new Vector2(diameter*.6f+(float)random.NextDouble()*(size.x-diameter*1.2f),diameter*.6f+(float)random.NextDouble()*(size.y-diameter*1.2f));
     if(positions.All(p=>Vector2.Distance(point,new Vector2(p.x,p.y))>(diameter+p.z)*.5f+10)){placed=true;break;}
    }
    if(!placed){diameter*=.75f;for(int attempt=0;attempt<2500;attempt++){point=new Vector2(diameter*.6f+(float)random.NextDouble()*(size.x-diameter*1.2f),diameter*.6f+(float)random.NextDouble()*(size.y-diameter*1.2f));if(positions.All(p=>Vector2.Distance(point,new Vector2(p.x,p.y))>(diameter+p.z)*.5f+6)){placed=true;break;}}}
    if(!placed)throw new InvalidOperationException("Could not place non-overlapping Focus circles");
    positions.Add(new Vector3(point.x,point.y,diameter));Token(key,new Vector2(point.x/size.x,point.y/size.y),diameter,true);
   }
   flashWatching=true;flashRemaining=FocusRules.FlashSeconds(keys.Length);rule.text="Memorise · "+flashRemaining+"s";

  }else{
   var colours=mode==0?new[]{false}:mode==1?new[]{true}:new[]{false,true};
   // One evenly filled grid, as large as fits. Green and red are shuffled together only on levels that use both colours.
   var all=new List<int>();foreach(bool red in colours)for(int value=1;value<=n;value++)all.Add(value+(red?1000:0));
   all=all.OrderBy(_=>random.Next()).ToList();
   float usableW=size.x*.9f,usableH=size.y*.84f,diameter=0;int columns=2;
   for(int c=2;c<=8;c++){int r=Mathf.CeilToInt(all.Count/(float)c);float d=Mathf.Min(usableW/c,usableH/r)*.86f;if(d>diameter){diameter=d;columns=c;}}
   int rows=Mathf.CeilToInt(all.Count/(float)columns);diameter=Mathf.Min(diameter,size.x*.3f);
   for(int i=0;i<all.Count;i++){
    int col=i%columns,row=i/columns,inRow=Mathf.Min(columns,all.Count-row*columns);
    float x=.5f+(col-(inRow-1)/2f)*(usableW/columns)/size.x,y=.5f+(rows/2f-row-.5f)*(usableH/rows)/size.y;
    Token(all[i],new Vector2(x,y),diameter,false);
   }
  }
 }
 void HideFlashNumbers(){flashWatching=false;foreach(var button in body.GetComponentsInChildren<Button>())if(button.name.StartsWith("Token ")){var text=button.GetComponentInChildren<Text>();if(text!=null)text.text="";}rule.text="Recall · "+(FocusRules.NumberMode(kind,level,flashPart)==0?"Green ↑":FocusRules.NumberMode(kind,level,flashPart)==1?"Red ↓":"Alternate Green ↑, Red ↓");}
 public void Choose(int key,Button button,Text text){if(!playing || transition || flashWatching || !button.interactable)return;
  if(sequence[cursor]==key){text.text="";button.interactable=false;var color=button.image.color;color.a=.25f;button.image.color=color;cursor++;Award(true);if(cursor==sequence.Length)NextLevel();}
  else{Award(false);if(kind==2 && streak>=5){level=Mathf.Max(1,level-1);flashPart=0;streak=0;Prepare();Feedback("Five errors · Level "+level);}}
 }
 void BoxesBoard(){
  var spec=FocusRules.Boxes(level);rule.text="Tap the next wall before impact  ·  +1 / −1";Canvas.ForceUpdateCanvases();var size=((RectTransform)body.transform).rect.size;
  float side=spec[0]==1?Mathf.Min(size.x*.86f,size.y*.80f):Mathf.Min(size.x*.42f,size.y*(spec[0]==3?.29f:.68f));
  var catcher=body.GetComponent<FocusWallTarget>()??body.AddComponent<FocusWallTarget>();catcher.Tap=TapBoxArea;
  for(int a=0;a<spec[0];a++){
   var arena=new Arena{Target=spec[2]};arenas.Add(arena);Vector2 centre=spec[0]==1?new Vector2(.5f,.52f):a==2?new Vector2(.5f,.19f):new Vector2(a==0?.25f:.75f,spec[0]==3?.70f:.52f);
   var box=ChainGame.Panel(body.transform,"Box "+(a+1),centre,centre,WallColour);{var boxImage=box.GetComponent<Image>();boxImage.sprite=UiArt.Soft();boxImage.type=Image.Type.Sliced;boxImage.pixelsPerUnitMultiplier=2.6f;box.AddComponent<Mask>().showMaskGraphic=true;}((RectTransform)box.transform).sizeDelta=new Vector2(side,side);arena.Box=(RectTransform)box.transform;
   for(int s=0;s<4;s++){
    int wall=s;Vector2 min=s==0?new Vector2(0,.95f):s==1?new Vector2(.95f,0):Vector2.zero,max=s==0?Vector2.one:s==1?Vector2.one:s==2?new Vector2(1,.05f):new Vector2(.05f,1);
    var visible=ChainGame.Panel(box.transform,"Wall "+s,min,max,WallColour).GetComponent<Image>();visible.raycastTarget=false;arena.Walls[s]=visible;
    float hit=Mathf.Clamp(120f/side,.22f,.45f);min=s==0?new Vector2(0,1-hit):s==1?new Vector2(1-hit,0):Vector2.zero;max=s==0||s==1?Vector2.one:s==2?new Vector2(1,hit):new Vector2(hit,1);
    var target=ChainGame.Panel(box.transform,"Tap wall "+s,min,max,Color.clear);var hitTarget=target.AddComponent<FocusWallTarget>();hitTarget.Tap=TapBoxArea;
   }
   {var playArea=ChainGame.Panel(box.transform,"Play area",new Vector2(.05f,.05f),new Vector2(.95f,.95f),new Color32(252,253,253,255));var areaImage=playArea.GetComponent<Image>();areaImage.sprite=UiArt.Soft();areaImage.type=Image.Type.Sliced;areaImage.pixelsPerUnitMultiplier=1.4f;areaImage.raycastTarget=false;}
   for(int b=0;b<spec[1];b++){
    float angle=(25+(float)random.NextDouble()*40)*Mathf.Deg2Rad;var state=new FocusRules.Ball{Random=random,Position=new Vector2(.22f+b*.21f,.35f+b*.14f),Velocity=new Vector2(Mathf.Cos(angle)*(b%2==0?1:-1),Mathf.Sin(angle)*(b%3==0?1:-1))*.25f};
    var image=ChainGame.Panel(box.transform,"Ball "+b,state.Position,state.Position,ChainGame.Ink).GetComponent<Image>();image.sprite=Circle;image.raycastTarget=false;image.rectTransform.sizeDelta=new Vector2(28,28);var halo=ChainGame.Panel(image.transform,"Saved halo",Vector2.zero,Vector2.one,new Color(Green.r,Green.g,Green.b,.24f)).GetComponent<Image>();halo.sprite=Circle;halo.raycastTarget=false;halo.rectTransform.offsetMin=new Vector2(-9,-9);halo.rectTransform.offsetMax=new Vector2(9,9);var ball=new NativeBall{State=state,Image=image,Halo=halo};arena.Balls.Add(ball);PlaceBall(ball,arena.Target);
   }
   arena.Count=Label(box.transform,"",new Vector2(0,-.13f),new Vector2(1,-.02f),20,ChainGame.Ink);Counts(arena);
  }
 }
 public void TapBoxArea(Vector2 screenPoint){
  if(!playing || transition || arenas.Count==0)return;var canvas=body.GetComponentInParent<Canvas>().rootCanvas;Camera camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;Vector2 local;var rect=(RectTransform)body.transform;RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,screenPoint,camera,out local);Vector2 uv=new Vector2((local.x-rect.rect.xMin)/rect.rect.width,(local.y-rect.rect.yMin)/rect.rect.height);int zone=FocusRules.BoxZone(uv,arenas.Count);var arena=arenas[zone];RectTransformUtility.ScreenPointToLocalPointInRectangle(arena.Box,screenPoint,camera,out local);Wall(arena,FocusRules.WallAt(local-arena.Box.rect.center));
 }
 void PlaceBall(NativeBall ball,int target){ball.Image.rectTransform.anchorMin=ball.Image.rectTransform.anchorMax=ball.State.Position;ball.Image.rectTransform.anchoredPosition=Vector2.zero;ball.Image.color=ball.State.Armed?Green:ball.State.Hits>=target?Color.gray:Red;if(ball.Halo!=null)ball.Halo.gameObject.SetActive(ball.State.Armed);}
 void Counts(Arena arena){arena.Count.text=string.Join("  ",arena.Balls.Select(b=>b.State.Hits+"/"+arena.Target).ToArray());}
 void Wall(Arena arena,int wall){if(!playing || transition)return;var ball=arena.Balls.Where(b=>b.State.Hits<arena.Target && !b.State.Armed && b.State.NextWall()==wall).OrderBy(b=>b.State.Arrival()).FirstOrDefault();if(ball==null){Award(false);Flash(arena.Walls[wall],Red);return;} // guessing a wall costs a point and vibrates
  ball.State.Armed=true;ball.State.Hits++;Award(true);Flash(arena.Walls[wall],Green);
  // Single big box only: a correct tap sends the ball back, so the next wall comes sooner.
  if(arenas.Count==1){ball.State.Bounce(wall);ball.State.Armed=false;}
  PlaceBall(ball,arena.Target);Counts(arena);if(arenas.All(a=>a.Balls.All(b=>b.State.Hits>=a.Target)))NextLevel();}
 void Flash(Image wall,Color colour){StartCoroutine(Blink(wall,colour));}
 IEnumerator Blink(Image wall,Color colour){wall.color=colour;yield return new WaitForSecondsRealtime(.25f);if(wall!=null)wall.color=WallColour;}
 void Dialog(string first,string second,string left,string right,UnityEngine.Events.UnityAction no,UnityEngine.Events.UnityAction yes){
  Remove(popup);popup=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Prefabs/GamePopUps/MidGameQuitPanel"),overlay.transform,false);var content=popup.transform.GetChild(0);
  // Preserve the original frame and two buttons; replace only their labels and message.
  var prompt=content.GetComponentsInChildren<Text>(true).Where(t=>!t.transform.IsChildOf(content.GetChild(2)) && !t.transform.IsChildOf(content.GetChild(3))).ToArray();if(prompt.Length>0)prompt[0].text=prompt.Length==1?first+"\n"+second:first;if(prompt.Length>1)prompt[1].text=second;
  var a=content.GetChild(2).GetComponent<Button>();var b=content.GetChild(3).GetComponent<Button>();a.onClick=new Button.ButtonClickedEvent();b.onClick=new Button.ButtonClickedEvent();a.GetComponentInChildren<Text>().text=left;b.GetComponentInChildren<Text>().text=right;a.onClick.AddListener(no);b.onClick.AddListener(yes);
 }
 void Earn(string key){if(!practice&&!string.IsNullOrEmpty(key) && GameManager.AchievementUserId>0 && GameManager.UnlockAchievement(key))earned.Add(key);}
 void SaveRun(bool complete){if(practiceRun!=null)practiceRun.Stop();if(string.IsNullOrEmpty(runId))return;FocusStats.End(runOwner,runId,level,score,correct,errors,90-remaining,complete);runId=null;}
 void Finish(){if(GuestDemo.Active){playing=false;transition=false;StopAllCoroutines();Hud();GuestDemo.Result(score,correct,errors);return;}DailyStreak.Record();SaveRun(true);RefreshBest();playing=false;transition=false;StopAllCoroutines();Hud();Dialog(lostFocus?"LOST FOCUS":practice?"Practice complete":"BRAINS OUT!","Score "+score+"\n"+correct+" correct · "+errors+" errors","Home","Replay",Close,Begin);if(Application.isPlaying&&!practice){foreach(string key in earned)BadgePopup.ShowFor(this,key);earned.Clear();if(!string.IsNullOrEmpty(PlayerPrefs.GetString("token")))ProgressSync.Instance.GetApi<Assets.Script.Controllers.AchievementsAPIController>().FlushPending();}}
 void Quit(){if(!playing){Close();return;}if(popup!=null)return;Dialog("Are you sure you","want to quit?","No","Yes",()=>{Remove(popup);popup=null;last=Time.realtimeSinceStartup;},Close);}
 public void Close(){SaveRun(false);PracticeSession.Release(this);practiceRun=null;bool wasOpen=overlay!=null;playing=false;StopAllCoroutines();Remove(overlay);overlay=body=popup=null;arenas.Clear();if(wasOpen)Application.targetFrameRate=priorFrameRate;}
 static void Remove(GameObject value){if(value!=null){value.SetActive(false);CardFaces.DestroyGenerated(value);}}
 void OnDisable(){Close();}
}
