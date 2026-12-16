using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.IO;
namespace Horizon25 {
[DefaultExecutionOrder(220)]
public class Weekend:MonoBehaviour {
 public Sprint race;
 public Conditions weather;
 public Material tint;
 public bool trial,showGhost=true;
 public bool manual,abs=true,tc=true;
 public string AssistKey=>(manual?"M":"A")+(abs?"1":"0")+(tc?"1":"0");
 string BoxMode=>manual?"MANUAL":"AUTO";
 void Tires(){
  Bar(951,148,567,408,new Color(.022f,.042f,.068f,.95f));
  Bar(951,148,6,408,gold);
  Label("TIRE STATUS",985,170,300,48,29,white,true);
  Label(page==Page.Results?BoxMode:BoxMode+"   /   "+car.DriveLabel,1210,170,275,48,22,gold,false,true);
  Label("WHEEL",985,239,110,34,16,soft);
  Label("TEMP",1104,239,136,34,16,soft);
  Label("TREAD REMAINING",1250,239,210,34,16,soft);
  for(int i=0;i<4;i++){
   float y=286+48*i;
   float temp=car.Heat[i],left=1-car.Wear[i];
   var color=temp<55?new Color(.39f,.83f,1):temp>106?new Color(1,.46f,.29f):new Color(.43f,.94f,.71f);
   Label(suffix[i],985,y,90,34,22,white,true);
   Label(temp.ToString("0.0")+" C",1104,y,144,34,21,color);
   Bar(1250,y+13,128,8,new Color(.17f,.21f,.24f));
   Bar(1250,y+13,128*left,8,left<.3f?gold:color);
   Label((left*100).ToString("0.0")+"%",1380,y,105,34,18,white,false,true);
  }
  Label("ABS   "+(abs?"ON":"OFF")+"       TC   "+(tc?"ON":"OFF")+"       "+(page==Page.Results?"PEAK "+car.PeakRevs:car.Revs.ToString())+" RPM",985,488,490,42,20,gold);
 }
 public Transform r7;
 public TextMesh display;
 public int laps=1,level=1,vehicle;
 enum Page {Home,Garage,Setup,Guide,Trial,Drive,Pause,Results}
 Page page;
 public bool Showcase=>page<Page.Drive;
 public bool Paused=>page==Page.Pause;
 public bool Blocked=>page!=Page.Drive;
 KestrelDrive car=>race.cars[0];
 SeatedDrive seat=>race.seat;
 Transform[] wheels,hubs;
 Transform steering;
 Vector3 eye;
 Vector3[] mount=new Vector3[4];
 float[] radius=new float[4];
 JointSpring[] springs=new JointSpring[4];
 BoxCollider[] original,gt;
 List<GameObject> formula=new List<GameObject>();
 string[] suffix={"FL","FR","RL","RR"};
 bool cockpit,auto,tour;
 string Model=>vehicle==0?"KESTREL F09":"MERIDIAN R7";
 string Difficulty=>new[]{"CLUB","SPORT","PRO"}[level];
 string Distance=>laps+(laps==1?" LAP":" LAPS");
 void Start(){
  Application.runInBackground=true;
  tour=SeatedDrive.Flag("-weekend-tour");auto=tour||SeatedDrive.Flag("-weekend-test");
  wheels=(Transform[])car.wheels.Clone();hubs=(Transform[])car.uprights.Clone();steering=car.steering;eye=car.eye.localPosition;
  foreach(Transform t in car.transform)
   if(t!=r7&&t!=car.eye&&!t.GetComponent<WheelCollider>()&&!t.GetComponentInChildren<Camera>(true)&&t.GetComponentInChildren<Renderer>(true))formula.Add(t.gameObject);
  for(int i=0;i<4;i++){var t=car.tires[i];mount[i]=t.transform.localPosition;radius[i]=t.radius;springs[i]=t.suspensionSpring;}
  original=car.GetComponents<BoxCollider>();
  BoxCollider Hull(Vector3 p,Vector3 s){var box=car.gameObject.AddComponent<BoxCollider>();box.enabled=false;box.center=p;box.size=s;return box;}
  gt=new[]{Hull(new Vector3(0,.42f,0),new Vector3(1.85f,.55f,4.38f)),Hull(new Vector3(0,.88f,-.1f),new Vector3(1.5f,.55f,1.9f))};
  CreateUI();Open(Page.Home);
  if(auto)StartCoroutine(Check());
 }
 void Swap(){
  bool road=vehicle==0;vehicle=road?1:0;
  foreach(var o in formula)o.SetActive(!road);
  foreach(var c in original)c.enabled=!road;
  foreach(var c in gt)c.enabled=road;
  r7.gameObject.SetActive(road);
  car.steering=road?r7.Find("Steering"):steering;
  car.eye.localPosition=road?new Vector3(-.34f,1.01f,-.155f):eye;
  for(int i=0;i<4;i++){
   var t=car.tires[i];var s=springs[i];
   car.wheels[i]=road?r7.Find("Wheel"+suffix[i]):wheels[i];
   car.uprights[i]=road?r7.Find("Hub"+suffix[i]):hubs[i];
   if(road){s.spring=i<2?82000:89000;s.damper=i<2?7700:8500;}
   t.suspensionSpring=s;
   t.radius=road?(i<2?.346f:.354f):radius[i];
   t.transform.localPosition=road?new Vector3((i%2==0?-1:1)*(i<2?.825f:.83f),t.radius+.069f,i<2?1.377f:-1.37f):mount[i];
  }
  car.Tune(road);car.Place(true,-1);
  Debug.Log($"S25 selected {Model} body={original.Length} groups={formula.Count} mass={car.GetComponent<Rigidbody>().mass}");
 }
 Canvas canvas;
 RectTransform root;
 Font font;
 Color ink=new Color(.025f,.05f,.085f),gold=new Color(1,.753f,.30f),white=Color.white,soft=new Color(.76f,.83f,.89f);
 Texture2D fade;
 List<RectTransform> rows=new List<RectTransform>();
 int selected;
 RectTransform Box(string title,float x,float y,float w,float h){
  var t=new GameObject(title,typeof(RectTransform)).GetComponent<RectTransform>();t.SetParent(root,false);
  t.sizeDelta=new Vector2(w,h);t.anchoredPosition=new Vector2(x+w/2-800,450-y-h/2);return t;
 }
 Image Bar(float x,float y,float w,float h,Color color){
  var img=Box("Band",x,y,w,h).gameObject.AddComponent<Image>();img.color=color;return img;
 }
 void Label(string msg,float x,float y,float w,float h,int size,Color c,bool italic=false,bool right=false){
  var t=Box(msg,x,y,w,h).gameObject.AddComponent<Text>();t.font=font;t.text=msg;t.fontSize=size;
  t.fontStyle=italic?FontStyle.BoldAndItalic:FontStyle.Bold;t.color=c;t.alignment=right?TextAnchor.MiddleRight:TextAnchor.MiddleLeft;
  t.verticalOverflow=VerticalWrapMode.Overflow;t.horizontalOverflow=HorizontalWrapMode.Overflow;
 }
 void CreateUI(){
  font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
  canvas=new GameObject("Weekend interface",typeof(Canvas)).GetComponent<Canvas>();root=(RectTransform)canvas.transform;
  var scaler=canvas.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
  scaler.referenceResolution=new Vector2(1600,900);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
  fade=new Texture2D(128,1);fade.wrapMode=TextureWrapMode.Clamp;
  for(int i=0;i<128;i++)fade.SetPixel(i,0,new Color(ink.r,ink.g,ink.b,.98f*(1-Mathf.SmoothStep(0,1,(i-20)/94f))));
  fade.Apply();
 }
 void OnDestroy(){if(canvas)Destroy(canvas.gameObject);if(fade)Destroy(fade);}
 void Row(string msg,float y,string value=""){
  bool focus=rows.Count==selected;var c=focus?ink:white;
  var b=Bar(84,y,476,63,focus?gold:new Color(.075f,.107f,.15f,.89f));rows.Add(b.rectTransform);
  Label(msg,110,y,300,63,23,c,focus);Label(value==""?">":"<   "+value+"   >",280,y,254,63,19,focus?ink:gold,false,true);
 }
 static string Stamp(float t)=>t<=0?"ON TRACK":$"{(int)t/60}:{t%60:00.00}";
 bool vr;
 void Paint(){
  rows.Clear();foreach(Transform t in root){t.gameObject.SetActive(false);Destroy(t.gameObject);}
  vr=seat.Live;canvas.worldCamera=seat.InSeat?seat.head:car.view;
  if(vr){
   canvas.renderMode=RenderMode.WorldSpace;root.sizeDelta=new Vector2(1600,900);root.localScale=Vector3.one*.00042f;
   Bar(0,0,1600,900,new Color(.015f,.03f,.05f,.88f));
  }else{
   canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.planeDistance=canvas.worldCamera.nearClipPlane+.009f;
   var bg=Box("Shade",0,0,1600,900).gameObject.AddComponent<RawImage>();bg.texture=fade;
   bg.rectTransform.anchorMin=Vector2.zero;bg.rectTransform.anchorMax=Vector2.one;bg.rectTransform.sizeDelta=Vector2.zero;
  }
  for(int i=0;i<3;i++)Bar(91+i*17,68,10,25,gold).transform.localRotation=Quaternion.Euler(0,0,-21);
  Label("S O U T H P O I N T     /     3.44 KM",158,60,490,40,18,white);
  Label(page==Page.Home?"P R O J E C T":"PROJECT   /   HORIZON",84,155,500,40,23,gold);
  string title=page==Page.Trial?"TIME TRIAL":page==Page.Home?"HORIZON":page==Page.Garage?"GARAGE":page==Page.Setup?"RACE SETUP":page==Page.Guide?"CONTROLS":Paused?"PAUSED":"RESULTS";
  Label(title,77,185,800,114,page==Page.Home?108:77,white,true);
  Label(trial?"1 LAP    /    "+weather.Hour+"    /    "+weather.Forecast:Difficulty+"    /    "+Distance+"    /    "+(seat.Live?"VR COCKPIT":(Showcase?cockpit:car.Cockpit)?"COCKPIT":"CHASE"),86,309,520,35,19,soft);
  switch(page){
   case Page.Home: Row("START RACE",364);Row("GARAGE",435);Row("RACE SETUP",506);Row("CONTROLS",577);Row("TIME TRIAL",648);Row("QUIT",719);break;
   case Page.Trial:
    Label("PERSONAL BEST     /     "+(race.pace.Best>0?Stamp(race.pace.Best):"NO TIME"),87,366,500,50,23,gold);
    Row("START TRIAL",441);Row("GHOST",514,showGhost?"ON":"OFF");Row("BACK",587);
    Label("Recovery invalidates your time.",87,678,500,38,20,white);
    Label("Choose a car in Garage and a view in Race Setup.",87,718,560,38,17,soft);
    break;
   case Page.Setup:
    Row("LAPS",364,laps.ToString());Row("RIVALS",435,Difficulty);
    Row("WEATHER",506,weather.Forecast);Row("TIME OF DAY",577,weather.Hour);
    if(!vr)Row("CAMERA",648,cockpit?"COCKPIT":"CHASE");
    Row("DONE",719);break;
   case Page.Garage:
    Row("CAR",364,Model);Row("GEARBOX",435,BoxMode);Row("ABS",506,abs?"ON":"OFF");Row("TRACTION CONTROL",577,tc?"ON":"OFF");
    Label(manual?(vr?"Right stick up / down to shift":"E / Q   or   RB / LB     Shift up / down"):(vehicle==0?"Single-seater   /   815 kg":"Road coupe   /   1,360 kg"),88,653,544,45,21,white);
    Row("DONE",719);break;
   case Page.Guide:
    var help=vr?new[]{"Triggers     Drive / brake","Left stick or both grips     Steer","Right primary     Recenter","Left primary     Recover","Left secondary     Pause","Right secondary     Reverse"}:new[]{"W A S D   /   Triggers + stick     Drive","B   /   Pad B     Reverse","C   /   Pad Y     Camera","R   /   Pad X     Recover","M     Mouse steering     /     V     Seat","Esc   /   Start     Pause"};
    for(int i=0;i<help.Length;i++)Label(help[i],88,380+42*i,520,40,21,white);Row("BACK",665);break;
   case Page.Pause:Tires();Row("RESUME",390);Row("RESTART",463);Row("MAIN MENU",536);break;
   case Page.Results:
    Tires();
    if(trial){
     var pace=race.pace;
     Label(Stamp(race.Result(0)),84,350,310,65,48,gold,true);
     Label(pace.Best>0?"PREVIOUS   "+Stamp(pace.Best):"FIRST RUN",267,360,290,46,18,soft,false,true);
     for(int i=0;i<3;i++){
      float elapsed=race.Sectors[i]-(i==0?0:race.Sectors[i-1]);
      float delta=elapsed-pace.Sector(i);float y=425+i*45;
      Bar(84,y,476,41,new Color(.075f,.107f,.15f,.88f));
      Label("S"+(i+1),100,y,60,41,19,soft);Label(Stamp(elapsed),175,y,160,41,22,white);
      if(pace.Best>0)Label(delta.ToString("+0.00;-0.00;0.00"),368,y,171,41,21,delta<=0?Color.cyan:new Color(1,.54f,.4f),false,true);
     }
     Label(race.Penalties>0?"INVALID    /    RECOVERY":pace.Failed?"TIME COULD NOT BE SAVED":pace.Saved?"NEW PERSONAL BEST":"PERSONAL BEST    "+Stamp(pace.Best),86,563,570,44,20,gold);
     Row("TRY AGAIN",625);Row("MAIN MENU",698);break;
    }
    for(int i=0;i<3;i++){
     int y=362+54*race.Position(i);var c=i==0?gold:white;
     Label("P"+race.Position(i)+"     "+race.Name(i),86,y-42,305,48,23,c,true);Label(Stamp(race.Result(i)),351,y-42,205,48,22,c,false,true);
    }
    Label(race.Penalties>0?"RECOVERIES   "+race.Penalties+"    /    UNRANKED TIME":race.Record?"NEW PERSONAL BEST":race.Best>0?"CLEAN BEST    "+Stamp(race.Best):"CLEAN FINISH",87,548,550,44,19,gold);
    Row("RACE AGAIN",625);Row("MAIN MENU",698);break;
  }
  if(!vr){
   Bar(1074,693,448,47,new Color(.02f,.04f,.07f,.9f));
   Label(BoxMode+"    /    "+weather.Hour+"    /    "+weather.Forecast,1085,693,402,47,19,gold,false,true);
   Bar(1074,742,443,87,new Color(.02f,.04f,.07f,.9f));Bar(1517,742,5,87,gold);
   Label(Model,1085,742,402,87,39,white,true,true);
  }
  Label(vr?"LEFT STICK    /    A   SELECT    /    B   BACK":"ARROWS   Navigate      /      ENTER   Select      /      ESC   Back",85,815,750,40,17,soft);
 }
 void Open(Page p,int index=0){
  page=p;selected=index;Time.timeScale=Showcase||Paused?0:auto&&p==Page.Results?14:1;AudioListener.pause=Blocked;canvas.gameObject.SetActive(Blocked);
  if(p==Page.Trial){trial=true;race.Prepare();}
  if(p==Page.Home){
   trial=false;weather.ResetConditions();
   if(!seat.Live&&seat.InSeat)seat.SetSeat(false);
   if(!seat.Live&&car.Cockpit)car.SwitchView();
   for(int i=1;i<3;i++)race.cars[i].gameObject.SetActive(true);race.ResetGrid();for(int i=1;i<3;i++)race.cars[i].gameObject.SetActive(false);
  }
  if(Blocked)Paint();
  Debug.Log($"S25 {p} {Model} {Distance} {Difficulty}");
 }
 void Launch(){
  for(int i=1;i<3;i++)race.cars[i].gameObject.SetActive(true);
  if(!seat.Live){if(seat.InSeat)seat.SetSeat(false);if(car.Cockpit!=cockpit)car.SwitchView();}
  race.StartLights();Open(Page.Drive);
 }
 void Back(){
  if(Paused)Open(Page.Drive);
  else if(page==Page.Results)Open(Page.Home);
  else if(page==Page.Trial)Open(Page.Home,4);
  else if(page!=Page.Home)Open(Page.Home,page==Page.Garage?1:page==Page.Setup?2:3);
 }
 void Choose(int dir){
  if(page==Page.Trial){
   if(selected==0)Launch();else if(selected==1){showGhost=!showGhost;Paint();}else Back();
   return;
  }
  if(page==Page.Garage&&selected<4){
   if(selected==0)Swap();else if(selected==1)manual=!manual;else if(selected==2)abs=!abs;else tc=!tc;
  }
  else if(page==Page.Setup&&selected<rows.Count-1){
   if(selected==0)laps=1+(laps-1+dir+3)%3;else if(selected==1)level=(level+dir+3)%3;else if(selected==2)weather.forecast=(weather.forecast+dir+3)%3;
   else if(selected==3)weather.daylight=(weather.daylight+dir+3)%3;
   else cockpit=!cockpit;
   weather.ResetConditions();
  }else {
   if(page==Page.Home){
    if(selected==0)Launch();else if(selected==5)Application.Quit();else Open((Page)selected);
   }else if(Paused){if(selected==0)Back();else if(selected==1)Launch();else Open(Page.Home);}
   else if(page==Page.Results&&selected==0)Launch();else Back();
   return;
  }
  Paint();
 }
 Vector2 prev;
 bool enter,back,pause;
 int done;
 void Update(){
  var k=Keyboard.current;var g=Gamepad.current;var m=Mouse.current;
  bool Tap(Key key)=>k!=null&&k[key].wasPressedThisFrame;
  bool ok=seat.MenuEnter&&!enter,undo=seat.MenuBack&&!back,stop=seat.MenuPause&&!pause;
  enter=seat.MenuEnter;back=seat.MenuBack;pause=seat.MenuPause;
  bool esc=Tap(Key.Escape)||g?.startButton.wasPressedThisFrame==true||stop;
  if(!Blocked){if(race.Finished)Open(Page.Results);else if(esc)Open(Page.Pause);return;}
  if(page==Page.Results){
   int count=0;for(int i=0;i<3;i++)if(race.Result(i)>0)count++;
   if(count!=done){done=count;Paint();}
  }
  if(vr!=seat.Live)Paint();
  if(auto&&!keys)return;
  if(esc||undo||g?.buttonEast.wasPressedThisFrame==true){Back();return;}
  Vector2 stick=vr?seat.Navigation:g==null?Vector2.zero:g.dpad.ReadValue()+g.leftStick.ReadValue();
  int dy=Tap(Key.UpArrow)||stick.y>.6f&&prev.y<=.6f?-1:Tap(Key.DownArrow)||stick.y<-.6f&&prev.y>=-.6f?1:0;
  int dx=Tap(Key.LeftArrow)||stick.x<-.6f&&prev.x>=-.6f?-1:Tap(Key.RightArrow)||stick.x>.6f&&prev.x<=.6f?1:0;prev=stick;
  if(dy!=0){selected=(selected+dy+rows.Count)%rows.Count;Paint();return;}
  if(dx!=0&&page==Page.Trial&&selected==1){Choose(dx);return;}
  if(dx!=0&&(page==Page.Garage||page==Page.Setup)&&selected<rows.Count-1){Choose(dx);return;}
  if(ok||Tap(Key.Enter)||g?.buttonSouth.wasPressedThisFrame==true){Choose(1);return;}
  if(!vr&&m!=null&&(m.leftButton.wasPressedThisFrame||m.delta.ReadValue().sqrMagnitude>0)){
   for(int i=0;i<rows.Count;i++)if(RectTransformUtility.RectangleContainsScreenPoint(rows[i],m.position.ReadValue(),canvas.worldCamera)){
    bool change=i!=selected;selected=i;
    if(m.leftButton.wasPressedThisFrame){RectTransformUtility.ScreenPointToLocalPointInRectangle(rows[i],m.position.ReadValue(),canvas.worldCamera,out var point);Choose(point.x<120&&point.x>0?-1:1);}
    else if(change)Paint();break;
   }
  }
 }
 void LateUpdate(){
  if(vr&&Blocked){var h=seat.head.transform;root.SetPositionAndRotation(h.position+h.forward*.48f,h.rotation);}
  if(!Showcase||seat.Live)return;
  var t=car.transform;var p=t.TransformPoint(4.9f+.55f*Mathf.Sin(Time.unscaledTime*.19f),1.22f,5.75f);
  var aim=t.TransformPoint(0,.55f,0);var q=Quaternion.LookRotation(aim-p,t.up);
  car.view.transform.SetPositionAndRotation(p,Quaternion.LookRotation(aim-p-q*Vector3.right*1.17f,t.up));float aspect=Mathf.Min(1,car.view.aspect/(16f/9f));
  car.view.fieldOfView=2*Mathf.Rad2Deg*Mathf.Atan(.341f/aspect);
 }
 void Shot(string name){
  if(!tour)return;
  string dir=Path.GetFullPath(Application.dataPath+"/../Views");Directory.CreateDirectory(dir);
  Camera cam=car.view;var rt=RenderTexture.GetTemporary(1440,810,24);var old=RenderTexture.active;
  cam.targetTexture=rt;Canvas.ForceUpdateCanvases();cam.Render();RenderTexture.active=rt;
  var pic=new Texture2D(1440,810,TextureFormat.RGB24,false);pic.ReadPixels(new Rect(0,0,1440,810),0,0);pic.Apply();
  File.WriteAllBytes(Path.Combine(dir,name+".png"),pic.EncodeToPNG());Destroy(pic);
  RenderTexture.active=old;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
 }
 bool keys;
 IEnumerator Press(Key key){
  InputSystem.QueueStateEvent(Keyboard.current,new UnityEngine.InputSystem.LowLevel.KeyboardState(key));
  yield return null;
  InputSystem.QueueStateEvent(Keyboard.current,new UnityEngine.InputSystem.LowLevel.KeyboardState());
  yield return null;
 }
 IEnumerator Straight(){
  float end=Time.realtimeSinceStartup+28;
  Time.timeScale=1;
  bool active()=>Time.realtimeSinceStartup<end&&race.Clock<18;
  void Input(params Key[] buttons)=>InputSystem.QueueStateEvent(Keyboard.current,new UnityEngine.InputSystem.LowLevel.KeyboardState(buttons));
  while(!race.Racing&&active())yield return null;
  car.Synth.Record();
  Input(Key.W);
  while(car.LimitTicks<12&&active())yield return null;
  float limit=car.Speed*3.6f;
  Input(Key.W,Key.E);yield return null;Input(Key.W);
  while(car.Speed*3.6f<91&&active())yield return null;
  Input(Key.W,Key.Q);yield return null;Input(Key.S);
  float top=car.Speed*3.6f;
  while(car.Speed*3.6f>52&&active())yield return null;
  Input(Key.Q,Key.S);yield return null;Input(Key.S);
  while(car.Speed>.4f&&active())yield return null;
  Input();yield return null;
  string dir=Path.GetFullPath(Application.dataPath+"/../Views");Directory.CreateDirectory(dir);
  int samples=car.Synth.Export(Path.Combine(dir,car.road?"Meridian.wav":"Kestrel.wav"));
  bool ok=active()&&car.LimitTicks>=12&&car.Up==1&&car.Down==1&&car.Refused==1&&car.Gear==1&&race.Penalties==0&&car.Speed<1&&samples>44100;
  Debug.Log($"S25 brake limit={limit:F1} top={top:F1} final={car.Speed:F2} up={car.Up} down={car.Down} blocked={car.Refused} abs={car.AbsTicks} tc={car.TcTicks} samples={samples} passed={ok}");
  Application.Quit(ok?0:1);
 }
 IEnumerator Check(){
  Application.targetFrameRate=tour?90:-1;float deadline=Time.realtimeSinceStartup+180;
  for(int i=0;i<10;i++)yield return null;
  Shot("Home");
  keys=true;
  if(Keyboard.current==null)InputSystem.AddDevice<Keyboard>();
  yield return Press(Key.DownArrow);yield return Press(Key.Enter);yield return Press(Key.RightArrow);
  keys=false;
  if(page!=Page.Garage||vehicle!=1){Debug.LogError("S25 key test failed");Application.Quit(2);yield break;}
  Debug.Log("S25 keyboard confirmed");Shot("Garage");
  if(!SeatedDrive.Flag("-r7"))Choose(1);
  if(SeatedDrive.Flag("-manual")){selected=1;Choose(1);}
  if(SeatedDrive.Flag("-noabs")){selected=2;Choose(1);}
  if(SeatedDrive.Flag("-notc")){selected=3;Choose(1);}
  yield return null;yield return null;Shot("Garage");
  Back();keys=true;
  var pad=InputSystem.AddDevice<Gamepad>();
  var state=new UnityEngine.InputSystem.LowLevel.GamepadState();
  InputSystem.QueueStateEvent(pad,state.WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadDown));yield return null;
  InputSystem.QueueStateEvent(pad,new UnityEngine.InputSystem.LowLevel.GamepadState());yield return null;
  InputSystem.QueueStateEvent(pad,new UnityEngine.InputSystem.LowLevel.GamepadState().WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.South));yield return null;
  InputSystem.RemoveDevice(pad);keys=false;
  if(page!=Page.Setup){Debug.LogError("S25 pad test failed");Application.Quit(3);yield break;}
  Debug.Log("S25 gamepad confirmed");
  if(SeatedDrive.Flag("-long"))Choose(1);
  if(SeatedDrive.Flag("-three")){Choose(1);Choose(1);}
  selected=1;if(SeatedDrive.Flag("-pro"))Choose(1);if(SeatedDrive.Flag("-club"))Choose(-1);
  selected=2;
  if(SeatedDrive.Flag("-rain"))Choose(1);else if(SeatedDrive.Flag("-change"))Choose(-1);
  selected=3;
  if(SeatedDrive.Flag("-morning"))Choose(1);else if(SeatedDrive.Flag("-noon"))Choose(-1);
  if(tour&&weather.forecast==2){
   selected=3;
   for(int i=0;i<3;i++){
    yield return null;yield return null;Shot(weather.Hour);
    Choose(1);
   }
  }
  if(!SeatedDrive.Flag("-chase")){selected=4;Choose(1);}yield return null;yield return null;Shot("Setup");Back();
  if(SeatedDrive.Flag("-trial")){
   selected=4;Choose(1);
   if(SeatedDrive.Flag("-no-ghost")){selected=1;Choose(1);selected=0;}
   yield return null;yield return null;Shot("Trial");
   Debug.Log("S25 reference "+race.pace.Best);
  }
  selected=0;Choose(1);
  if(SeatedDrive.Flag("-shift-check")){yield return Straight();yield break;}
  Time.timeScale=12;
  while(race.Clock<2&&Time.realtimeSinceStartup<deadline)yield return null;
  Time.timeScale=0;yield return null;yield return null;Shot("Seat");Open(Page.Pause);float at=race.Clock;yield return null;yield return null;
  bool frozen=at==race.Clock;Shot("Pause");
  Back();if(car.Cockpit)car.SwitchView();Time.timeScale=16;
  while(race.Clock<(race.Slower?11:6)&&Time.realtimeSinceStartup<deadline)yield return null;
  Time.timeScale=0;yield return null;yield return null;Shot("Drive");bool seen=race.pace.Visible;
  Debug.Log($"S25 visible={seen} gap={race.pace.Gap}");
  if(SeatedDrive.Flag("-invalid"))race.Rescue(0);
  Time.timeScale=16;int last=0;
  if(tour){
   foreach(int second in new[]{37,86,119}){
    while(race.Clock<second&&!race.Finished&&Time.realtimeSinceStartup<deadline)yield return null;
    Time.timeScale=0;yield return null;yield return null;Shot("Track"+second);Time.timeScale=16;
   }
  }
  while(!race.AllDone&&race.Clock<laps*300&&Time.realtimeSinceStartup<deadline){
   if(last!=race.Lap){last=race.Lap;Debug.Log($"S25 lap {last} time={race.Clock} tires={car.ContactCount}");}
   yield return null;
  }
  yield return null;yield return null;Shot("Results");
  Debug.Log($"S25 weather verified={weather.Verify()} peak={weather.PeakWet} drying={weather.Drying} grip={weather.Grip}");
  bool pass=car.VerifyDrive()&&weather.Verify()&&frozen&&race.AllDone&&page==Page.Results&&race.Lap==race.Laps;
  if(trial){
   bool invalid=SeatedDrive.Flag("-invalid");
   var pace=race.pace;
   pass&=race.Sectors[0]>0&&race.Sectors[1]>race.Sectors[0]&&race.Sectors[2]>race.Sectors[1]&&!pace.Failed;
   pass&=invalid?race.Penalties>0&&!pace.Saved:race.Penalties==0;
   pass&=!pace.Visible;
   if(race.Slower)pass&=seen==showGhost&&pace.Best>0&&!pace.Saved&&pace.Delta>0;
   if(SeatedDrive.Flag("-faster"))pass&=pace.Saved&&pace.Best>race.Result(0)&&pace.Delta<0;
   if(SeatedDrive.Flag("-seed"))pass&=pace.Saved||Mathf.Abs(pace.Best-race.Result(0))<.05f;
   Debug.Log($"S25 sectors={string.Join(",",race.Sectors)} saved={pace.Saved} old={pace.Best}");
  }
  Debug.Log($"S25 finish {pass} pos={race.Position(0)} time={race.Result(0)} recoveries={race.Penalties}");
  if(pass){
   Choose(1);yield return null;pass=!race.Finished&&race.Clock==0&&!Blocked&&car.Wear[0]==0&&car.Gear==1;
   Open(Page.Pause);selected=2;Choose(1);yield return null;
   pass&=page==Page.Home&&Time.timeScale==0;
  }
  Debug.Log("S25 test "+pass);Application.Quit(pass?0:1);
 }
}
}
