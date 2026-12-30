using UnityEngine;

public partial class SavePark {
    bool guideOpen;
    int menuChoice;
    Texture2D menuBackdrop,leafIcon;
    GUIStyle menuStyle;
    static readonly Color seafoam=new Color(.43f,1,.74f);
    static readonly Color chalk=new Color(.965f,1,.95f);
    static readonly Color muted=new Color(.72f,.85f,.82f);
    static readonly Color ink=new Color(.025f,.16f,.15f);

    void OpenMenu(){
        guideOpen=false;
        menuChoice=0;
        FrameMenu();
    }

    void FrameMenu(){
        float t=Time.unscaledTime;
        var pivot=bot.position+Vector3.up*1.06f;
        var angle=Quaternion.Euler(9+.65f*Mathf.Sin(t*.34f),-10+4*Mathf.Sin(t*.22f),0);
        cam.transform.SetPositionAndRotation(pivot-angle*Vector3.forward*4.75f,angle);
        cam.ResetProjectionMatrix();
        cam.fieldOfView=43;
        var projection=cam.projectionMatrix;
        projection.m02=cam.aspect<1.1f?0:-.426f;
        cam.projectionMatrix=projection;
    }

    void MenuInput(){
        FrameMenu();
        if(Input.GetKeyDown(KeyCode.Escape)){
            if(guideOpen){guideOpen=false;menuChoice=1;}
            return;
        }
        int count=guideOpen?2:3;
        if(Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.W))
            menuChoice=(menuChoice+count-1)%count;
        if(Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.S)||Input.GetKeyDown(KeyCode.Tab))
            menuChoice=(menuChoice+1)%count;
        if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.Space))
            SelectMenu(menuChoice);
    }

    void SelectMenu(int index){
        if(index==0){
            sound.PlayOneShot(ping,.7f);
            Play();
        }else if(index==1){
            guideOpen=!guideOpen;
            menuChoice=guideOpen?0:1;
        }else{
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }
    }

    void PaintMenu(){
        // A curved edge leaves the animated scene visible beside the controls.
        menuBackdrop=new Texture2D(512,720,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color32[512*720];
        for(int y=0;y<720;y++)for(int x=0;x<512;x++){
            float u=x/511f,v=y/719f;
            float edge=.882f+.068f*Mathf.Sin(v*4.7f-.55f)+.027f*Mathf.Sin(v*8+1);
            Color fill=Color.Lerp(new Color(.018f,.105f,.127f),new Color(.025f,.246f,.214f),v);
            float rings=Mathf.Sqrt((u-.97f)*(u-.97f)+(v-1.08f)*(v-1.08f)*2);
            if(rings<.5f&&Mathf.Repeat(rings,.036f)<.0028f)fill=Color.Lerp(fill,seafoam,.095f);
            if(u>edge)fill=Color.Lerp(seafoam,ink,Mathf.Clamp01((u-edge)*45));
            fill.a=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.009f,.018f,u-edge));
            pixels[y*512+x]=fill;
        }
        menuBackdrop.SetPixels32(pixels);menuBackdrop.Apply(false,true);
        leafIcon=new Texture2D(80,80,TextureFormat.RGBA32,false);
        for(int y=0;y<80;y++)for(int x=0;x<80;x++){
            float along=(x+y-80)*.707f,across=(x-y)*.707f;
            float width=22*(1-Mathf.Pow(along/44,2));
            float alpha=Mathf.Clamp01(width-Mathf.Abs(across));
            if(along<20)alpha*=Mathf.Clamp01(Mathf.Abs(across)-2);
            leafIcon.SetPixel(x,y,new Color(1,1,1,alpha));
        }
        leafIcon.Apply(false,true);
    }

    void MenuText(float x,float y,float width,float height,string text,int size,Color color,bool bold=false){
        menuStyle.fontSize=size;
        menuStyle.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        menuStyle.normal.textColor=color;
        GUI.Label(new Rect(x,y,width,height),text,menuStyle);
    }

    bool MenuButton(int index,float x,float y,float width,string title){
        var rect=new Rect(x,y,width,56);
        bool hover=rect.Contains(Event.current.mousePosition);
        if(hover&&(Event.current.type==EventType.MouseMove||Event.current.type==EventType.MouseDown))
            menuChoice=index;
        bool selected=menuChoice==index||hover;
        Color bg=selected?(hover?chalk:seafoam):new Color(.088f,.286f,.274f);
        GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,bg,0,13);
        Color fg=selected?ink:chalk;
        MenuText(x+22,y,width-68,56,title,20,fg,true);
        if(selected){
            var old=GUI.matrix;
            var pivot=new Vector2(x+width-24,y+28);
            GUIUtility.RotateAroundPivot(45,pivot);
            Box(pivot.x-10,pivot.y-2,12,3,fg);
            Box(pivot.x-1,pivot.y-2,3,12,fg);
            GUI.matrix=old;
        }
        return GUI.Button(rect,GUIContent.none,GUIStyle.none);
    }

    void DrawMenu(){
        if(!menuBackdrop)PaintMenu();
        if(menuStyle==null)menuStyle=new GUIStyle(GUI.skin.label){
            alignment=TextAnchor.MiddleLeft,padding=new RectOffset(),wordWrap=false,richText=true
        };
        var old=GUI.matrix;
        float scale=Mathf.Min(Screen.height/720f,Screen.width/540f);
        float top=(Screen.height-720*scale)/2;
        GUI.matrix=Matrix4x4.TRS(new Vector3(0,top,0),Quaternion.identity,new Vector3(scale,scale,1));
        if(cam.aspect<1.1f){
            Box(0,-top/scale,Screen.width/scale,Screen.height/scale,new Color(.01f,.09f,.1f,.93f));
            GUI.matrix=GUI.matrix*Matrix4x4.Translate(Vector3.right*(Screen.width/scale-442)/2);
        }else GUI.DrawTexture(new Rect(0,0,534,720),menuBackdrop);
        const float x=58,w=328;
        GUI.color=seafoam;
        GUI.DrawTexture(new Rect(x-4,52,39,39),leafIcon);
        GUI.color=Color.white;
        MenuText(x+44,51,w,42,"M I S S I O N   C L E A N   E A R T H",13,seafoam,true);
        int action=-1;
        if(!guideOpen){
            MenuText(x-5,125,398,112,"<color=#74FFBE>Eco</color>Bot",98,chalk,true);
            MenuText(x,234,370,51,"Save the Park",39,chalk,true);
            MenuText(x,306,370,32,$"{target} items   /   3 bins   /   {seconds:0} seconds",19,muted);
            if(MenuButton(0,x,386,w,"Start game"))action=0;
            if(MenuButton(1,x,454,w,"How to play"))action=1;
            if(MenuButton(2,x,522,w,"Quit"))action=2;
            MenuText(x,636,365,32,"Up / Down to choose     Enter to select",15,muted);
        }else{
            MenuText(x,112,365,60,"How to play",40,chalk,true);
            MenuText(x,181,370,27,"01   Choose one colour",20,seafoam,true);
            MenuText(x,214,377,26,"Collect all the matching dots on the map.",17,chalk);
            MenuText(x,243,376,26,"<color=#59C4FF>Plastic</color>      <color=#77FF77>Glass</color>      <color=#FFAF53>Cardboard</color>",17,chalk,true);
            MenuText(x,287,375,27,"02   Find the matching bin",20,seafoam,true);
            MenuText(x,319,376,26,"Unload at the square of the same colour.",17,chalk);
            MenuText(x,346,380,26,"+5 per item delivered. Wrong pickups cost 5.",17,chalk);
            MenuText(x,388,377,28,$"03   Finish all three in {seconds:0} seconds",20,seafoam,true);
            MenuText(x,429,376,25,"WASD   Move        Mouse   Look",17,chalk);
            MenuText(x,457,376,25,"Shift   Sprint          Esc   Pause",17,chalk);
            MenuText(x,485,376,25,"E or left click   Collect or unload",17,chalk);
            if(MenuButton(0,x,548,w,"Start game"))action=0;
            if(MenuButton(1,x,616,w,"Back"))action=1;
        }
        GUI.matrix=old;
        if(action>=0)SelectMenu(action);
    }
}

