using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Draw behind each original screen's content. Card faces and controls are unchanged.
public sealed class SprintBackgroundPulse {
 private sealed class Layer {public Transform background;public Image image;}
 private readonly List<Layer> layers=new List<Layer>();
 public void Bind(Transform background) {
  if(background==null)return;
  layers.RemoveAll(layer=>layer.background==null || layer.image==null);
  foreach(var layer in layers)if(layer.background==background)return;
  var panel=ChainGame.Panel(background,"Challenge final seconds",Vector2.zero,Vector2.one,Color.clear);
  panel.transform.SetAsFirstSibling();
  panel.AddComponent<LayoutElement>().ignoreLayout=true;
  var image=panel.GetComponent<Image>();image.raycastTarget=false;
  layers.Add(new Layer{background=background,image=image});
 }
 public static float Strength(int remaining,int gap,bool enabled) {
  if(!enabled || remaining<=0 || remaining>10000 || gap==0)return 0;
  // Two seconds: one second rising, one second falling, aligned with the round clock.
  return .18f*(.5f-.5f*Mathf.Cos(Mathf.PI*(10000-remaining)/1000f));
 }
 public void Render(int remaining,int gap,bool enabled) {
  float alpha=Strength(remaining,gap,enabled && PlayerPrefs.GetInt("saga.motion.v1",1)!=0);
  var color=gap>0?new Color(.56f,1f,.65f,alpha):new Color(1f,.46f,.52f,alpha);
  foreach(var layer in layers)if(layer.image!=null){
   // Original game stages can insert/reorder their controls after their Start coroutine resumes.
   if(layer.image.transform.GetSiblingIndex()!=0)layer.image.transform.SetAsFirstSibling();
   layer.image.color=color;layer.image.enabled=alpha>0;
  }
 }
 public void Dispose() {
  foreach(var layer in layers)if(layer.image!=null){layer.image.gameObject.SetActive(false);Object.Destroy(layer.image.gameObject);}
  layers.Clear();
 }
}
