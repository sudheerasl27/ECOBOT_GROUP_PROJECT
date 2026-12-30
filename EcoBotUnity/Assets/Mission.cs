using UnityEngine;
using System.Collections.Generic;
public partial class SavePark {
 enum Stage {Ready, Live, Paused, Won, Lost}
 Stage state;
 float yaw,pitch,clock,flash,stride;
 Vector3 pos;
 int score;
 GameObject nearest;

 AudioSource sound;
 AudioClip ping;
 GUIStyle label;
 Color navy=new Color(.018f,.08f,.115f,.95f),mint=new Color(.31f,1,.73f),amber=new Color(1,.8f,.23f);
 static float River(float x)=>5+4*Mathf.Sin(.165f*x);
 static float Width(float x)=>5+2.6f*Mathf.Cos(.31f*x);
 static bool Bridge(Vector3 p){
 for(int i=-24;i<=24;i+=24)if(Mathf.Abs(p.x-i)<.91f && Mathf.Abs(p.z-River(i))<Width(i)+2.78f)return true;
 return false;
 }
 bool Clear(Vector3 p){
 if(InsideHut(p))return false;
 if(Mathf.Abs(p.x)>36.35f||Mathf.Abs(p.z)>44.35f)return false;
 if(!Bridge(p)&&Mathf.Abs(p.z-River(p.x))<Width(p.x)+.61f)return false;
 foreach(var b in blocks)if((p.x-b.x)*(p.x-b.x)+(p.z-b.z)*(p.z-b.z)<(b.y+.39f)*(b.y+.39f))return false;
 return true;
 }
 void Start(){
 CreateSurroundings();
 RigRobot();
 PopulatePark();
 CreateStations();
 SurveyPark();MakeParkMap();
 Application.targetFrameRate=75;LightPark();
 sound=gameObject.AddComponent<AudioSource>();ping=AudioClip.Create("Pickup",9600,1,48000,false);
 var samples=new float[9600];for(int i=0;i<samples.Length;i++)samples[i]=.22f*Mathf.Sin(.094f*i+.000003f*i*i)*(1-i/9600f);ping.SetData(samples,0);
 ResetRun();
 if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-ecoCheck")>=0)Check();
 }
 void ResetRun(){
 state=Stage.Ready;clock=seconds;score=0;flash=0;yaw=0;pitch=19;
 pos=new Vector3(0,0,-33);bot.rotation=Quaternion.identity;
 velocity=Vector3.zero;followDistance=5.15f;lastStep=0;cam.fieldOfView=56;
 stride=gait=sprint=0;PoseRobot();
 var bag=new List<GameObject>(litter);
 foreach(var o in bag)o.SetActive(false);
 target=Mathf.Clamp(target,3,bag.Count);
 // Reserve one of the regular collection slots for the packets at the shop.
 bag.Remove(packets);
 packets.SetActive(true);
 load=-1;carried=sorted=0;
 for(int i=0;i<3;i++){totals[i]=0;delivered[i]=0;}
 totals[0]=1;
 ScatterLitter(bag);
 Track();Follow();Unlock();OpenMenu();
 }
 void Unlock(){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
 void Play(){
 if(state==Stage.Ready){cam.ResetProjectionMatrix();cam.fieldOfView=56;Follow();}
 state=Stage.Live;Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}
 void Tick(float dt){clock=Mathf.Max(0,clock-dt);if(clock<=0){state=Stage.Lost;Unlock();}}
 void OnApplicationFocus(bool yes){if(!yes&&state==Stage.Live){state=Stage.Paused;Unlock();}}
 void Follow(){
 bot.position=pos+Vector3.up*((Bridge(pos)?.164f:.055f));
 Shader.SetGlobalVector("_BotGround",bot.position);
 PlaceCamera();
 }
 void Move(Vector3 d){
 var x=pos+Vector3.right*d.x;if(CanStep(x))pos=x;
 var z=pos+Vector3.forward*d.z;if(CanStep(z))pos=z;
 }
 void Update(){
 DriveTraffic();
 UpdatePark();
 if(state==Stage.Ready){MenuInput();return;}
 if(Input.GetKeyDown(KeyCode.R)){ResetRun();Play();return;}
 if(state!=Stage.Live){
 if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space)||(state==Stage.Paused&&Input.GetKeyDown(KeyCode.Escape))){
 if(state==Stage.Won||state==Stage.Lost)ResetRun();Play();}
 return;
 }
 if(Input.GetKeyDown(KeyCode.Escape)){state=Stage.Paused;Unlock();return;}
 float dt=Time.deltaTime;Tick(dt);if(state!=Stage.Live)return;
 yaw+=Input.GetAxisRaw("Mouse X")*2.7f+((Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.LeftArrow)?1:0))*dt*110;
 pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*2,8,53);
 var d=new Vector3((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),0,(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0));
 d=Quaternion.Euler(0,yaw,0)*d.normalized;
 Travel(d,Input.GetKey(KeyCode.LeftShift),dt);
 Follow();Track();flash-=dt;
 if(Input.GetKeyDown(KeyCode.E)||Input.GetMouseButtonDown(0))Take();
 }
 void Box(float x,float y,float w,float h,Color c){GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;}
 void Text(float x,float y,float w,float h,string t,int size,Color c){
 label.fontSize=size;label.normal.textColor=c;GUI.Label(new Rect(x,y,w,h),t,label);
 }
 bool Button(float x,float y,float w,string t){
 var rect=new Rect(x,y,w,46);Box(x,y,w,46,rect.Contains(Event.current.mousePosition)?Color.white:mint);
 Text(x,y,w,46,t,18,navy);return GUI.Button(rect,"",GUIStyle.none);
 }
 void OnGUI(){
 if(label==null)label=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
 if(state==Stage.Ready){DrawMenu();return;}
 float f=Screen.height/720f;float w=Screen.width/f,h=w/2;
 GUI.matrix=Matrix4x4.Scale(new Vector3(f,f,1));
 if(state==Stage.Live){
 SortingHUD(w);
 return;
 }
 Box(0,0,w,720,new Color(0,0,0,.25f));Box(h-279,154,558,412,navy);Box(h-279,154,558,5,mint);
 Text(h-260,180,520,32,"ECOBOT    /    MISSION CLEAN EARTH",17,mint);
 bool end=state==Stage.Won||state==Stage.Lost;
 Text(h-270,221,540,60,state==Stage.Paused?"Paused":state==Stage.Won?"Park restored!":"Time's up",42,Color.white);
 Text(h-270,291,540,40,end?$"{sorted} of {target} unloaded    /    {score} points":$"Sort {target} items in {seconds:0}s.  +5 delivered / -5 wrong pickup",20,amber);
 Text(h-270,346,540,80,"WASD move   Shift sprint   E / click collect or unload\nFinish one colour, then unload at its matching bin.\nMap dots are pickups. Squares are bins.   Esc pause   R retry",17,Color.white);
 if(Button(h-205,460,265,end?"TRY AGAIN":"RESUME")){if(end)ResetRun();Play();}
 if(Button(h+78,460,127,"MAIN MENU"))ResetRun();
 Text(h-250,518,500,30,"Press Enter to continue",14,mint);
 }
 void Check(){
 try{
 for(int run=0;run<5;run++){
 ResetRun();CheckCoverage();Play();Move(Vector3.forward*.2f);
 if(!packets.activeSelf||CanStep(binSpot))throw new System.Exception("shop bin reset");
 if(pos.z<=-33||!Clear(new Vector3(0,0,5))||Clear(new Vector3(9,0,River(9))))throw new System.Exception("navigation");
 int errors=0;
 for(int j=0;j<3;j++){
 int type=(run+j)%3;
 GameObject FindItem(int kind)=>System.Array.Find(litter,o=>o.activeSelf&&Kind(o.name)==kind);
 for(int i=0;i<totals[type];i++){
 var item=FindItem(type);
 if(!item||!Clear(item.transform.position))throw new System.Exception("spawn");
 pos=item.transform.position;Track();Take();
 if(carried!=i+1||load!=type||item.activeSelf)throw new System.Exception("pickup");
 if(j==0&&i==0){
 var wrong=FindItem((type+1)%3);
 pos=wrong.transform.position;Track();Take();errors++;
 if(!wrong.activeSelf||score!=-5||carried!=1)throw new System.Exception("penalty");
 if(totals[type]>1){
 pos=stations[type]+Vector3.back*2;Track();Take();
 if(carried!=1||sorted!=0)throw new System.Exception("partial load");
 }
 }
 }
 if(!Returning||state!=Stage.Live)throw new System.Exception("premature win");
 pos=stations[(type+1)%3]+Vector3.back*2;Track();Take();
 if(!Returning||delivered[type]!=0)throw new System.Exception("wrong bin");
 pos=stations[type]+Vector3.back*2;Track();Take();
 if(carried!=0||load!=-1||delivered[type]!=totals[type])throw new System.Exception("unload");
 }
 if(packets.activeSelf||state!=Stage.Won||score!=(target-errors)*5||sorted!=target)throw new System.Exception("win");
 ResetRun();Play();Tick(seconds+1);if(state!=Stage.Lost)throw new System.Exception("timer");
 }
 Debug.Log("ECO CHECK PASSED");Application.Quit(0);
 }catch(System.Exception e){Debug.LogException(e);Application.Quit(1);}
 }
}
