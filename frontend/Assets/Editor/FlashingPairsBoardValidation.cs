using System;
using System.Linq;
using System.Reflection;
using Assets.Script.Constants;
using Assets.Script.Models;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Check normal card sizing and persistent matched pictures without changing Saga Pairs.
public static class FlashingPairsBoardValidation
{
    static void Check(bool value,string message){if(!value)throw new Exception("Flashing Pairs board: "+message);}
    static GridLayoutGroup Grid(SagaPairsBoard board){return board.Root.GetComponentsInChildren<ScrollRect>().First().content.GetComponent<GridLayoutGroup>();}
    public static void Validate(){
        Check(Application.productName=="MemotopiaSagaValidation","Use the isolated validation project.");
        var prior=UserConstants.s_user;UserConstants.s_user=new User{id=1999999825,username="Pairs board validation"};
        var achievements=GameManager.PendingAchievements.ToArray();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("Pairs board test canvas",typeof(RectTransform),typeof(Canvas));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
        var camera=new GameObject("Pairs board camera",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;camera.transform.position=new Vector3(0,0,-20);camera.nearClipPlane=.1f;camera.farClipPlane=1000;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.white;canvas.worldCamera=camera;
        var theme=new Material(Resources.Load<Shader>("MemotopiaTheme"));theme.SetColor("_ThemeColor",new Color32(36,189,224,255));
        SagaPairsBoard board=null;
        try{
            foreach(bool tablet in new[]{false,true})foreach(int count in Enumerable.Range(2,20).Select(pairs=>pairs*2)){
                int width=tablet?1200:800,height=tablet?1600:1734;
                ((RectTransform)root.transform).sizeDelta=new Vector2(width,height);camera.orthographicSize=height*.5f;CardFaces.BeginImageSession();
                var sequence=Enumerable.Range(1,count).ToArray();var state=new ChainState(sequence,5);bool ready=true;
                board=new SagaPairsBoard(root.transform,sequence,()=>{},theme,(first,second)=>{bool right=state.ChoosePair(first,second);board.Hearts(state.Hearts);return right;},true,id=>CardFaces.SmallFace((id+1)/2),()=>ready,5,keepMatchedVisible:true);
                Vector2 normalSize=Grid(board).cellSize;board.FitAll(count<=10?2:count<=24?4:6);board.ShowClock(3);board.Hearts(5);Canvas.ForceUpdateCanvases();
                var cards=board.Root.GetComponentsInChildren<Button>().Where(b=>b.name.StartsWith("Saga pair ")).ToArray();
                var grid=Grid(board);
                Check(grid.cellSize.x<=normalSize.x+.1f && grid.cellSize.y<=normalSize.y+.1f,"Cards never grow larger than normal Pairs.");
                if(count==4)Check(Mathf.Approximately(grid.cellSize.x,Mathf.Min(normalSize.x,normalSize.y)) && grid.childAlignment==TextAnchor.UpperCenter,"First level uses centered normal-size pictures.");
                Check(cards.Length==count && cards.All(b=>!b.interactable && b.image.overrideSprite!=Resources.Load<Sprite>("GamesResources/Pairs/M")),"Study shows every image and ignores input.");
                board.Choose(1);Check(state.Position==0,"Study cannot score.");
                var scroll=board.Root.GetComponentsInChildren<ScrollRect>().First();var viewport=scroll.viewport!=null?scroll.viewport:(RectTransform)scroll.transform;
                var corners=new Vector3[4];foreach(var card in cards){card.GetComponent<RectTransform>().GetWorldCorners(corners);foreach(var corner in corners){var point=viewport.InverseTransformPoint(corner);Check(point.x>=viewport.rect.xMin-.5f && point.x<=viewport.rect.xMax+.5f && point.y>=viewport.rect.yMin-.5f && point.y<=viewport.rect.yMax+.5f,"All study cards fit without scrolling.");}}
                typeof(SagaValidation).GetMethod("Capture",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{canvas,camera,width,height,"flashing-pairs-board-study-"+count+"-"+(tablet?"tablet":"phone")});
                board.BeginRecall(false);Check(cards.All(b=>b.interactable && b.image.overrideSprite==Resources.Load<Sprite>("GamesResources/Pairs/M")),"Recall hides every face before accepting input.");
                ready=false;board.Choose(1);Check(cards.First(b=>b.name=="Saga pair 1").interactable,"Modal input guard blocks card reveal.");ready=true;
                board.Choose(1);board.Choose(3);Check(state.Hearts==4 && state.Position==0,"Training experiment can charge a heart for a mismatch.");board.Tick(.6f);
                if(count==4){
                    board.Choose(1);board.Choose(2);board.Tick(.6f);int progress=state.Position;
                    foreach(var card in cards.Where(card=>card.name=="Saga pair 1" || card.name=="Saga pair 2")){
                        var group=card.GetComponent<CanvasGroup>();Check(card.gameObject.activeSelf && card.image.overrideSprite==CardFaces.SmallFace(1) && !card.interactable && (group==null || group.alpha==1),"Found pair stays visible and cannot be selected again.");
                    }
                    board.Choose(1);board.Choose(2);Check(state.Position==progress && state.Hearts==4,"Found cards cannot score twice or spend hearts.");
                    typeof(SagaValidation).GetMethod("Capture",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{canvas,camera,width,height,"flashing-pairs-kept-match-"+(tablet?"tablet":"phone")});
                    board.Choose(3);board.Choose(4);Check(state.Won && state.Hearts==4,"Correct pairs complete the board.");
                }
                else {for(int error=0;error<4;error++){board.Choose(1);board.Choose(3);board.Tick(.6f);}Check(state.Finished && !state.Won && state.Hearts==0,"Five mismatches exhaust the Training hearts.");}
                board.Destroy();board=null;CardFaces.EndSession();
            }
            // Ordinary Saga Pairs still hides matches with the constructor's default policy.
            var sagaState=new ChainState(new[]{1,2,3,4},3);board=new SagaPairsBoard(root.transform,sagaState.Sequence,()=>{},theme,(a,b)=>sagaState.ChoosePair(a,b));
            board.Choose(1);board.Choose(2);Check(board.Root.GetComponentsInChildren<Button>().Where(card=>card.name=="Saga pair 1" || card.name=="Saga pair 2").All(card=>card.GetComponent<CanvasGroup>()!=null && card.GetComponent<CanvasGroup>().alpha==0),"Saga keeps its existing hidden-match rule.");board.Destroy();board=null;
            Check(GameManager.PendingAchievements.SequenceEqual(achievements) && ChainProgress.Mask==0,"Experimental board cannot award badges or ordinary Chain progress.");
            Debug.Log("FLASHING_PAIRS_BOARD_VALIDATION_PASSED:all20levels fit phone/tablet,normal-size first level,persistent unclickable matches,no duplicate credit,Saga default preserved,study/paused guards,mismatch hearts and no achievements.");
        }finally{if(board!=null)board.Destroy();CardFaces.EndSession();UnityEngine.Object.DestroyImmediate(theme);UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(camera.gameObject);UserConstants.s_user=prior;}
    }
}
