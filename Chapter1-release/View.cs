using UnityEngine;

// These signatures bind to existing MapControl members in Controls.cs.
static class Links {
 public static bool showClassicFrame, devShowSaveControls;
 public static string DevRuntimePath(string name){return null;}
 public static byte[] DevTryReadRuntimeFile(string path){return null;}
 public static void DevWriteRuntimeFile(string path,byte[] data){}
}
static class View {
 // Called once when a WAIT begins. Match the exact SE126 / WAIT / stop /
 // WAIT / Wrong End 1 sequence in either localized Chapter 1 script.
 public static int[] ScissorsEndingCue(byte[] script,int pc,int[] wait){
  if(pc!=5385 && pc!=5387 && pc!=5390 && pc!=5392)return null;
  int first=pc<5390?5385:5390;
  int p=(first-1)*8;
  if(script.Length<p+40 || script[p]!=15 || script[p+1]!=126 || script[p+2]!=0 ||
     script[p+3]!=1 || script[p+8]!=37 || script[p+9]!=60 || script[p+10]!=0 ||
     script[p+16]!=15 || script[p+17]!=126 || script[p+18]!=0 || script[p+19]!=0 ||
     script[p+21]!=24 || script[p+24]!=37 || script[p+25]!=134 || script[p+26]!=1 ||
     script[p+32]!=51 || script[p+33]!=1)return null;
  // Reference: drops 8.174 s, strings 9.583 s, ending 18.615 s.
  // Include the dispatch ticks between successive non-chained commands.
  if(pc==first){wait[0]=82;return null;}
  wait[0]=541;
  int[] cue=new int[6];
  cue[0]=19;cue[1]=1;cue[4]=120;cue[5]=100;
  return cue;
 }
 static bool preferencesRead, insetApplied;
 static Camera worldCam, lowCam, borderCam;
 static GameObject currentFrame;
 const string SettingsFile="CP2021-display-tools.bin";
 public static void ReadOptions(){
  if(preferencesRead)return;
  preferencesRead=true;
  try{
   byte[] data=Links.DevTryReadRuntimeFile(Links.DevRuntimePath(SettingsFile));
   if(data!=null && data.Length==2 && data[0]==1 && data[1]<4){
    Links.showClassicFrame=(data[1]&1)!=0;
    Links.devShowSaveControls=(data[1]&2)!=0;
   }
  }catch(System.Exception ex){Debug.LogException(ex);}
 }
 public static void WriteOptions(){
  try{
   byte[] data=new byte[2];
   data[0]=1;
   data[1]=(byte)((Links.showClassicFrame?1:0)|(Links.devShowSaveControls?2:0));
   Links.DevWriteRuntimeFile(Links.DevRuntimePath(SettingsFile),data);
  }catch(System.Exception ex){Debug.LogException(ex);}
 }
 // MapFrame0 has a feathered opening measuring 1160 x 768 at half opacity.
 // Adjust only the decorative prefab. Leave the HUD and both camera projections alone.
 const float PictureWidth=1360f;
 public static void TrackMapFrame(GameObject frame){
  currentFrame=frame;
  if(frame!=null)frame.transform.localScale=new Vector3(PictureWidth/1160f,1f,1f);
 }
 static Camera SceneCamera(string name){
  GameObject obj=GameObject.Find(name);
  return obj==null?null:obj.GetComponent<Camera>();
 }
 public static void FitGameView(){
  bool inset=Links.showClassicFrame && currentFrame!=null;
  if(!inset && !insetApplied)return;
  if(borderCam==null)borderCam=SceneCamera("Camera_MapFrame");
  if(worldCam==null)worldCam=SceneCamera("Camera_Default");
  if(lowCam==null)lowCam=SceneCamera("Camera_UiLow");
  if(borderCam==null || worldCam==null || lowCam==null)return;
  // Always start from the untouched letterboxed frame, including after a resize.
  Rect area=borderCam.rect;
  if(inset){
   const float scale=PictureWidth/1920f;
   area=new Rect(area.x+area.width*(1-scale)/2,area.y+area.height*(1-scale)/2,
                 area.width*scale,area.height*scale);
  }
  if(worldCam.rect!=area)worldCam.rect=area;
  if(lowCam.rect!=area)lowCam.rect=area;
  insetApplied=inset;
 }
 public static void RaisePanel(Renderer text){
  text.sortingLayerID=619205187;
  text.sortingOrder=32767;
 }
}
