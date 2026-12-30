using UnityEngine;
using System.Collections.Generic;

public partial class SavePark {
    static readonly string[] types={"Plastic","Glass","Cardboard"};
    static readonly Vector3[] stations={
        new Vector3(-11,0,-5),new Vector3(8,0,16),new Vector3(16,0,-5)
    };
    static int Kind(string name)=>name.Contains("Glass")?1:name.Contains("Cardboard")?2:0;
    static Color Tint(int kind)=>kind==0?plasticBlue:kind==1?glassGreen:paperOrange;
    static Color CategoryColor(string name)=>Tint(Kind(name));
    static string Category(string name)=>types[Kind(name)];
    readonly int[] totals=new int[3], delivered=new int[3];
    int load=-1,carried,sorted,nearBin;
    GameObject pickup;
    string notice;
    Color noticeColor;
    bool Returning=>load>=0&&carried==totals[load];

    void CreateStations(){
        var material=GameObject.Find("Turf").GetComponent<MeshRenderer>().sharedMaterial;
        int[] colors={0x086bd6,0x159739,0xe96309};
        for(int i=0;i<3;i++){
            var s=new Shapes();
            const int dark=0x081a20,white=0xefeede;
            s.Block(0,.16f,0,1.58f,.25f,1.24f,dark);
            s.Block(0,.88f,0,1.46f,1.47f,1.14f,colors[i],1.1f);
            s.Block(0,1.62f,0,1.76f,.16f,1.39f,dark);
            s.Block(0,1.81f,0,1.76f,.29f,1.39f,colors[i],.83f);
            s.Block(0,1.961f,0,1.07f,.025f,.5f,dark);
            for(int sign=-1;sign<=1;sign+=2){
                float z=.644f*sign;
                s.Block(0,1.31f,z,1.18f,.23f,.06f,dark);
                if(i==2){
                    s.Block(0,.78f,z,.68f,.48f,.07f,white);
                    s.Block(0,.91f,z*1.06f,.114f,.23f,.04f,colors[i]);
                }else{
                    s.Block(0,.73f,z,.33f,.43f,.075f,white);
                    s.Block(0,.978f,z,.33f,.13f,.075f,white,.44f);
                    s.Block(0,1.09f,z,.145f,.135f,.07f,white);
                    if(i==0)s.Block(0,.73f,z*1.06f,.34f,.11f,.04f,colors[i]);
                }
            }
            var obj=new GameObject(types[i]+" recycling bin");
            obj.transform.SetParent(transform,false);
            obj.transform.position=stations[i];
            var mesh=s.Finish(obj.name);
            sceneryMeshes.Add(mesh);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=material;
            blocks.Add(new Vector3(stations[i].x,1.06f,stations[i].z));
        }
    }

    // Keep each route near its station while retaining randomized ground positions.
    static readonly int[] route={0,0,2,2,2, 0,0,2,2,2, 0,0,1,1,1, 0,1,1,1,1};
    int ChooseItem(List<GameObject> bag,int zone,int remaining){
        int kind=route[zone];
        // Even a custom short mission must contain all three categories.
        int missing=(totals[1]==0?1:0)+(totals[2]==0?1:0);
        if(remaining<=missing)kind=totals[1]==0?1:2;
        int index=Random.Range(0,bag.Count);
        for(int j=0;j<bag.Count;j++){
            int k=(index+j)%bag.Count;
            if(Kind(bag[k].name)==kind)return k;
        }
        return index;
    }

    void Track(){
        nearest=null;pickup=null;nearBin=-1;
        float best=float.PositiveInfinity,reach=2.7f;
        foreach(var item in litter)if(item.activeSelf){
            float d=Vector3.Distance(item.transform.position,pos);
            if(d<=reach){reach=d;pickup=item;}
            if(d<best&&(load<0||Kind(item.name)==load)){best=d;nearest=item;}
        }
        if(load>=0){
            for(int i=0;i<3;i++){
                float d=Vector3.Distance(stations[i],pos);
                if(d<=reach){reach=d;nearBin=i;pickup=null;}
            }
        }
    }

    void Feedback(string message,Color color){
        notice=message;noticeColor=color;flash=1.35f;
    }

    void Take(){
        if(state!=Stage.Live||clock<=0)return;
        if(nearBin>=0){
            if(nearBin!=load){Feedback("Use the "+types[load]+" bin",amber);return;}
            if(!Returning){Feedback("Collect "+(totals[load]-carried)+" more "+types[load]+" items",amber);return;}
            int reward=carried*5;
            delivered[load]=carried;
            sorted+=carried;score+=reward;
            Feedback(types[load]+" unloaded    +"+reward,mint);
            load=-1;carried=0;
            sound.PlayOneShot(ping);
            if(sorted==target){state=Stage.Won;Unlock();}
        }else if(pickup){
            int type=Kind(pickup.name);
            if(load>=0&&type!=load){
                score-=5;
                Feedback("Wrong category    -5",new Color(1,.45f,.32f));
                return;
            }
            load=type;carried++;
            pickup.SetActive(false);
            sound.PlayOneShot(ping);
            Feedback(Returning?"Return to the "+types[load]+" bin":types[load]+"   "+carried+" / "+totals[load],Tint(load));
        }
        Track();
    }

    void SortingHUD(float w){
        foreach(var o in litter)if(o.activeSelf)MarkItem(o,Screen.height/720f);
        float f=Screen.height/720f;
        for(int i=0;i<3;i++){
            var a=cam.WorldToScreenPoint(stations[i]+Vector3.up*2.42f);
            if(a.z<.3f||a.z>32)continue;
            float x=a.x/f,y=720-a.y/f;
            Box(x-66,y-14,132,28,navy);
            Text(x-66,y-14,132,28,types[i]+" bin",16,Tint(i));
        }
        Box(22,22,288,164,navy);
        Text(22,26,288,31,$"{sorted} / {target} unloaded    {score} pts",20,Color.white);
        Box(32,61,268f*sorted/target,4,mint);
        for(int i=0;i<3;i++){
            string progress=delivered[i]>0?"Done":load==i?carried+" / "+totals[i]+" carried":totals[i]+" left";
            Text(25,69+i*26,147,26,types[i],16,Tint(i));
            Text(171,69+i*26,135,26,progress,15,Color.white);
        }
        Text(23,150,286,29,"Ice cream packets count as plastic",14,plasticBlue);
        Box(w-164,22,142,60,navy);
        int sec=Mathf.CeilToInt(clock);
        Text(w-164,22,142,60,$"{sec/60:00}:{sec%60:00}",30,sec<30?amber:Color.white);
        DrawParkMap();
        float h=Mathf.Max(w/2,382);
        Vector3 goal=Returning?stations[load]:nearest.transform.position;
        var v=Quaternion.Euler(0,-yaw,0)*(goal-pos);
        float aGoal=Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg;
        string dir=Mathf.Abs(aGoal)<18?"Ahead":Mathf.Abs(aGoal)>155?"Behind":aGoal<0?"Left":"Right";
        bool across=(pos.z-River(pos.x))*(goal.z-River(goal.x))<0;
        string action=Returning?"Unload "+types[load]:load<0?"Choose any category":"Collect "+types[load];
        string hint=dir+"   /   "+Mathf.CeilToInt(v.magnitude)+" m"+(across?"   /   Cross a bridge":"");
        if(nearBin>=0&&nearBin==load&&Returning)hint="[ E ]   Unload "+carried+" items";
        else if(pickup)hint=load>=0&&load!=Kind(pickup.name)?Category(pickup.name)+"   /   Wrong category (-5)":"[ E ]   Collect "+Category(pickup.name);
        Box(h-190,622,380,70,navy);
        Text(h-190,624,380,30,action,18,load<0?mint:Tint(load));
        Text(h-190,654,380,32,hint,17,Color.white);
        if(flash>0){
            Box(w/2-167,406,334,39,navy);
            Text(w/2-167,406,334,39,notice,18,noticeColor);
        }
    }
}

