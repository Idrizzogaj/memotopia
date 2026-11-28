using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// All Saga games share one result contract. Training keeps its original results.
public sealed class SagaResultView : MonoBehaviour
{
    public int Stop {get;private set;}
    public bool Won {get;private set;}
    public bool Consumed {get;private set;}
    public Action BeforeMap {get;set;}
    const float MinimumVictoryReadSeconds=2f;
    float actionsReadyAt;
    Button[] actions;
    bool waitingForRead;
    public bool CanContinue {get{return !Application.isPlaying || !Won || Time.realtimeSinceStartup>=actionsReadyAt;}}

    public static GameObject Show(Transform parent,int stop,bool won,int stars,string score,UnityAction replay,UnityAction map){
        var panel=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Prefabs/GamePopUps/"+(won?"WinPanel":"LosePanel")),parent,false);
        panel.name="Saga result";
        var view=panel.AddComponent<SagaResultView>();view.Stop=stop;view.Won=won;view.actionsReadyAt=Time.realtimeSinceStartup+MinimumVictoryReadSeconds;
        var content=panel.transform.GetChild(0);
        string title="SAGA LEVEL "+stop;
        if(won){
            content.GetChild(0).GetChild(0).GetComponent<Text>().text=title;
            content.GetChild(10).GetChild(0).GetComponent<Text>().text=score;
            var message=content.GetComponentsInChildren<Text>(true).FirstOrDefault(t=>t.text=="AWESOME");if(message!=null)message.text="You won!";
            foreach(var fill in panel.GetComponentsInChildren<StarFillScript>(true)){
                fill.EarnedStarsOverride=stars;
                if(!Application.isPlaying){
                    var images=new[]{fill.leftStar,fill.midStar,fill.rightStar};var visible=new[]{fill.leftStarG,fill.midStarG,fill.rightStarG};
                    for(int i=0;i<3;i++){visible[i].SetActive(i<stars);images[i].GetComponent<Image>().fillAmount=i<stars?1:0;}
                }
            }
            var replayButton=content.GetChild(11).GetComponent<Button>();var mapButton=content.GetChild(12).GetComponent<Button>();
            foreach(var button in new[]{replayButton,mapButton}){var rect=button.GetComponent<RectTransform>();rect.anchoredPosition=new Vector2(rect.anchoredPosition.x,-215);}
            Bind(view,replayButton,"REPLAY",replay,false);Bind(view,mapButton,"MAP",map,true);
        }else{
            var heading=content.GetComponentsInChildren<Text>(true).FirstOrDefault(t=>t.text.Trim().Equals("Game Over",StringComparison.OrdinalIgnoreCase));
            if(heading!=null)heading.text=title;
            var replayButton=content.GetChild(2).GetComponent<Button>();var mapButton=content.GetChild(3).GetComponent<Button>();
            replayButton.onClick=new Button.ButtonClickedEvent();mapButton.onClick=new Button.ButtonClickedEvent();
            replayButton.onClick.AddListener(()=>view.Use(replay,false));mapButton.onClick.AddListener(()=>view.Use(map,true));
            replayButton.GetComponentInChildren<Text>().text="REPLAY";mapButton.GetComponentInChildren<Text>().text="MAP";
        }
        // Ignore the finishing gameplay tap, then wait indefinitely for an explicit action.
        view.actions=panel.GetComponentsInChildren<Button>(true);
        view.waitingForRead=!view.CanContinue;
        foreach(var button in view.actions)button.interactable=!view.waitingForRead;
        return panel;
    }
    static void Bind(SagaResultView view,Button button,string caption,UnityAction action,bool isMap){button.gameObject.SetActive(true);button.onClick=new Button.ButtonClickedEvent();button.onClick.AddListener(()=>view.Use(action,isMap));var text=button.GetComponentInChildren<Text>(true);if(text!=null)text.text=caption;}
    void Update(){
        if(!waitingForRead || !CanContinue)return;
        waitingForRead=false;
        foreach(var button in actions)if(button!=null)button.interactable=true;
    }
    void Use(UnityAction action,bool isMap){
        if(Consumed || !CanContinue)return;Consumed=true;var before=isMap?BeforeMap:null;BeforeMap=null;
        if(before!=null)before();action();
    }
}
