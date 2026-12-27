using System;
using System.Reflection;
using UnityEngine;
namespace UnityEngine {
 public struct Rect {
  public float x,y,width,height;
  public Rect(float a,float b,float c,float d){x=a;y=b;width=c;height=d;}
  public static bool operator ==(Rect a,Rect b){return a.Equals(b);}
  public static bool operator !=(Rect a,Rect b){return !a.Equals(b);}
  public override bool Equals(object b){return base.Equals(b);}
  public override int GetHashCode(){return base.GetHashCode();}
 }
 public struct Vector3 {
  public float x,y,z;
  public Vector3(float a,float b,float c){x=a;y=b;z=c;}
 }
 public class Transform {public Vector3 localScale;}
 public class Camera {public Rect rect;}
 public class GameObject {
  public static GameObject scene=new GameObject(),ui=new GameObject(),frame=new GameObject();
  public Camera camera=new Camera();
  public Transform transform=new Transform();
  public static GameObject Find(string n){return n=="Camera_MapFrame"?frame:n=="Camera_UiLow"?ui:scene;}
  public T GetComponent<T>() where T:class{return camera as T;}
 }
 public class Renderer{public int sortingLayerID,sortingOrder;}
 public static class Debug{public static void LogException(Exception e){throw e;}}
}
class TestView {
 static void Check(bool ok){if(!ok)throw new Exception("Check failed");}
 static void Main(){
  var bytes=System.IO.File.ReadAllBytes("../CorpseParty_Data/resources.assets");
  string raw=System.Text.Encoding.ASCII.GetString(bytes);
  int hits=0,waits=0;
  foreach(System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(raw,@"chap\d_scriptlist_BIN")){
   int pos=m.Index+m.Length;
   var script=new byte[BitConverter.ToInt32(bytes,pos)];
   Array.Copy(bytes,pos+4,script,0,script.Length);
   for(int pc=0;pc<script.Length/8;pc++){
    if(script[pc*8]!=37)continue;
    int n=BitConverter.ToUInt16(script,pc*8+1);
    int[] args={n,0};
    int[] cue=View.ScissorsEndingCue(script,pc,args);
    if(args[0]==n && cue==null)continue;
    Check(m.Value=="chap1_scriptlist_BIN");
    int first=script.Length==70200?5390:5385;
    if(pc==first){Check(n==60 && args[0]==82 && cue==null);waits++;}
    else{Check(pc==first+2 && n==390 && args[0]==541 && string.Join(",",cue)=="19,1,0,0,120,100");hits++;}
   }
  }
  Check(hits==4 && waits==4);
  Console.WriteLine("PASS: all four localized ending cues and no other modified waits");
  for(int i=0;i<4;i++){
   Links.showClassicFrame=(i&1)!=0;Links.devShowSaveControls=(i&2)!=0;
   View.WriteOptions();
   Links.showClassicFrame=!Links.showClassicFrame;Links.devShowSaveControls=!Links.devShowSaveControls;
   typeof(View).GetField("preferencesRead",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,false);
   View.ReadOptions();
   Check(Links.showClassicFrame==((i&1)!=0)&&Links.devShowSaveControls==((i&2)!=0));
  }
  View.TrackMapFrame(GameObject.frame);
  foreach(var outer in new[]{new Rect(0,0,1,1),new Rect(.125f,0,.75f,1),new Rect(0,.1f,1,.8f)}){
   GameObject.frame.camera.rect=outer;
   for(int i=0;i<100;i++)View.FitGameView();
   var r=GameObject.scene.camera.rect;
   Check(r==GameObject.ui.camera.rect && Math.Abs(r.width/outer.width-1360f/1920)<.0001 && Math.Abs(r.height/outer.height-765f/1080)<.0001);
   Check(Math.Abs(GameObject.frame.transform.localScale.x*1160-1360)<.001);
   Check(Math.Abs(r.x+r.width/2-.5)<.0001 && Math.Abs(r.y+r.height/2-.5)<.0001);
   Links.showClassicFrame=false;View.FitGameView();
   Check(GameObject.scene.camera.rect==outer && GameObject.ui.camera.rect==outer);
   Links.showClassicFrame=true;
  }
  var text=new Renderer();View.RaisePanel(text);Check(text.sortingLayerID==619205187&&text.sortingOrder>100);
  Console.WriteLine("PASS: preferences, camera fit, resize, restore, sorting");
 }
}
