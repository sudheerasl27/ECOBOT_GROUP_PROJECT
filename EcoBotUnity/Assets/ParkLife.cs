using UnityEngine;
using System.Collections.Generic;

public partial class SavePark {
    Texture2D arrow;
    static readonly Color plasticBlue=new Color(.21f,.74f,1),glassGreen=new Color(.35f,1,.39f),paperOrange=new Color(1,.58f,.12f);
    void MakeArrow(){
        arrow=new Texture2D(64,80,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        for(int y=0;y<80;y++)for(int x=0;x<64;x++){
            float half=y<36?y*.86f:11;
            arrow.SetPixel(x,y,Mathf.Abs(x-31.5f)<=half?Color.white:Color.clear);
        }
        arrow.Apply(false,true);
    }
    void MarkItem(GameObject item,float f){
        var a=cam.WorldToScreenPoint(item.transform.position+Vector3.up*.78f);
        if(a.z<.3f||a.z>32)return;
        float x=a.x/f,y=720-a.y/f+4*Mathf.Sin(Time.time*3.6f);
        float size=item==nearest?21:15;
        GUI.color=navy;
        GUI.DrawTexture(new Rect(x-size*.5f-2,y-3,size+4,size*1.25f+6),arrow);
        GUI.color=CategoryColor(item.name);
        GUI.DrawTexture(new Rect(x-size*.5f,y,size,size*1.25f),arrow);
        GUI.color=Color.white;
    }

    class Guest {
        public Transform root,body;
        public Transform[] thigh=new Transform[2],shin=new Transform[2],arm=new Transform[2];
        public float angle,offset,speed;
        public Vector3 start,end;
        public bool strolling,seller;
        public Transform head,cone;
        public Transform[] elbow=new Transform[2];
    }
    class Bird {
        public Transform root,left,right;
        public Vector3 center;
        public float phase,radius;
    }
    readonly List<Guest> guests=new List<Guest>();
    readonly List<Bird> birds=new List<Bird>();
    float parkTime;
    static readonly Vector3 plaza=new Vector3(0,0,-24);
    static Vector3 Radial(float angle)=>new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));

    void PopulatePark(){
        MakeArrow();
        var park=new GameObject("Visitors and birds").transform;
        park.SetParent(transform,false);
        var mat=GameObject.Find("Turf").GetComponent<MeshRenderer>().sharedMaterial;
        var s=new Shapes();
        Transform Part(string label,Transform parent,Vector3 position){
            var mesh=s.Finish(label);
            sceneryMeshes.Add(mesh);
            var obj=new GameObject(label);
            obj.transform.SetParent(parent,false);
            obj.transform.localPosition=position;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=mat;
            return obj.transform;
        }
        int[] shirts={0xd64625,0x168b87,0xf4ac28,0x355baf,0x9e3779,0x498c35,0x6949bb,0xe57744};
        int[] skins={0xad5832,0xf1a873,0x66311e,0xd5844b};
        int[] hair={0x28140b,0x0e0908,0x924c16,0x665446};
        // Routes run along unobstructed stretches on both sides of the river.
        int[,] routes={{-31,-4,20},{-12,12,23},{13,33,26},{-30,-3,37},{4,28,39},
                       {-34,-17,-20},{13,30,-35}};
        int[] seats={0,4,9};
        for(int i=0;i<13;i++){
            var g=new Guest{offset=11+i*21.33f,speed=1.13f+.09f*(i%5),seller=i==10};
            g.root=new GameObject(g.seller?"Ice cream seller":"Park visitor").transform;
            g.root.SetParent(park,false);
            if(i<3)g.angle=.125f+seats[i]*Mathf.PI/6;
            else if(i>10){
                g.offset=i==11?5:18;
                g.start=i==11?new Vector3(-24,0,-21.8f):new Vector3(-20,0,-38);
                g.end=hut+new Vector3(2.05f,0,i==11?.75f:-.75f);
            }
            else if(!g.seller){
                int k=i-3;
                g.strolling=true;
                g.start=new Vector3(routes[k,0],0,routes[k,2]);
                g.end=new Vector3(routes[k,1],0,routes[k,2]);
                g.root.localScale=Vector3.one*(.93f+.035f*(i%5));
            }
            int skin=skins[i%4],shirt=g.seller?0xfff4de:shirts[i%8],pants=i%2==0?0x132339:0x342a25;
            int locks=hair[(i+i/4)%4];
            s.Oval(0,.235f,0,.232f,.36f,.15f,shirt);
            s.Oval(0,.435f,0,.28f,.153f,.157f,shirt);
            s.Oval(0,.018f,0,.237f,.154f,.163f,pants);
            s.Oval(0,.56f,0,.09f,.155f,.089f,skin);
            s.Oval(0,.52f,.026f,.128f,.055f,.13f,g.seller?0x14817b:0xf2e2cb);
            if(g.seller){
                s.Block(0,.19f,.149f,.35f,.58f,.029f,0x147973);
                s.Block(0,.29f,.17f,.18f,.09f,.016f,0xf7dfb4);
            }else if(i%3==0){
                s.Oval(0,.3f,-.16f,.236f,.313f,.15f,0x562c1e);
                for(int side=-1;side<=1;side+=2)s.Block(.15f*side,.34f,.124f,.045f,.38f,.04f,0x40261b);
            }
            g.body=Part("Torso",g.root,Vector3.zero);
            s.Oval(0,.128f,0,.158f,.214f,.166f,skin);
            s.Oval(0,.053f,.057f,.126f,.119f,.116f,skin);
            s.Oval(0,.11f,.162f,.027f,.041f,.033f,skin);
            s.Oval(0,.235f,-.023f,.185f,.134f,.19f,locks);
            s.Oval(0,.15f,-.093f,.172f,.173f,.109f,locks);
            for(int side=-1;side<=1;side+=2){
                s.Oval(side*.15f,.104f,0,.034f,.054f,.031f,skin);
                s.Oval(side*.058f,.143f,.146f,.018f,.015f,.016f,0x090504);
                s.Block(side*.058f,.18f,.147f,.047f,.009f,.014f,locks);
            }
            s.Block(0,.044f,.172f,.051f,.009f,.009f,0x682b23);
            if(i%3==1&&!g.seller)s.Oval(0,.197f,-.23f,.118f,.144f,.119f,locks);
            if(i%4==0||g.seller){
                s.Oval(0,.294f,0,.205f,.124f,.211f,g.seller?0xb92332:shirt);
                s.Oval(0,.262f,.16f,.186f,.024f,.168f,g.seller?0xb92332:shirt);
            }
            g.head=Part("Head",g.body,new Vector3(0,.603f,0));
            for(int j=0;j<2;j++){
                int side=2*j-1;
                s.Oval(0,-.18f,0,.116f,.314f,.127f,pants);
                g.thigh[j]=Part("Thigh",g.body,new Vector3(side*.105f,0,0));
                s.Oval(0,-.174f,0,.093f,.295f,.096f,pants);
                s.Oval(0,-.403f,.055f,.098f,.094f,.183f,0x18161e);
                s.Block(0,-.46f,.047f,.16f,.03f,.268f,0xe7e2cf);
                g.shin[j]=Part("Lower leg",g.thigh[j],new Vector3(0,-.405f,0));
                s.Oval(0,-.17f,0,.072f,.206f,.076f,skin);
                s.Oval(0,-.063f,0,.108f,.172f,.119f,shirt);
                g.arm[j]=Part("Upper arm",g.body,new Vector3(side*.249f,.46f,0));
                s.Oval(0,-.115f,0,.066f,.18f,.065f,skin);
                s.Oval(0,-.276f,0,.061f,.099f,.068f,skin);
                g.elbow[j]=Part("Forearm",g.arm[j],new Vector3(0,-.302f,0));
            }
            if(i>10){
                s.Block(0,.067f,0,.034f,.19f,.034f,0xda8626,4);
                s.Oval(0,.186f,0,.094f,.092f,.094f,i==11?0xff6282:0x86efb3);
                g.cone=Part("Ice cream cone",g.elbow[1],new Vector3(0,-.284f,0));
            }
            guests.Add(g);
        }
        BuildAttractions(park,mat);
        for(int i=0;i<18;i++){
            int feather=i%3==0?0xddd7c2:0x425373;
            s.Oval(0,0,0,.135f,.14f,.245f,feather);
            s.Oval(0,.115f,.157f,.102f,.102f,.105f,0x183442);
            s.Block(0,.1f,.27f,.06f,.046f,.115f,0xff9223,.55f);
            s.Block(0,0,-.23f,.14f,.043f,.24f,0x202739);
            for(int side=-1;side<=1;side+=2)
                s.Oval(side*.076f,.139f,.195f,.019f,.019f,.019f,0x010101);
            var bird=new Bird{root=Part("Park bird",park,Vector3.zero),phase=i*2.4f,
                center=i<9?plaza:new Vector3((i%3-1)*17,0,5),radius=6+i%7};
            for(int j=-1;j<=1;j+=2){
                s.Oval(j*.18f,0,0,.25f,.042f,.144f,feather);
                s.Oval(j*.396f,0,-.06f,.19f,.029f,.098f,0x202739);
                var wing=Part("Wing",bird.root,new Vector3(j*.08f,.045f,0));
                if(j<0)bird.left=wing;else bird.right=wing;
            }
            birds.Add(bird);
        }
        foreach(var g in guests)Visit(g,0);
        UpdatePark();
    }

    void UpdatePark(){
        if(state==Stage.Paused)return;
        parkTime+=Time.deltaTime;
        UpdateChase();
        foreach(var g in guests)Visit(g,Mathf.Min(.05f,Time.deltaTime));
        foreach(var b in birds){
            float a=b.phase+parkTime*3.6f/b.radius;
            float height=(b.center.z<0?4.8f:6.8f)+.85f*Mathf.Sin(a*2)+.38f*(b.radius-8);
            b.root.position=b.center+b.radius*Radial(a)+Vector3.up*height;
            b.root.rotation=Quaternion.LookRotation(Radial(a+Mathf.PI/2))*Quaternion.Euler(0,0,13);
            float flap=12+40*Mathf.Sin(parkTime*13+b.phase)*Mathf.Clamp01(1+Mathf.Sin(parkTime*1.4f+b.phase));
            b.left.localRotation=Quaternion.Euler(0,0,-flap);
            b.right.localRotation=Quaternion.Euler(0,0,flap);
        }
    }

    const float guestSpace=1.02f;
    bool AwayFromPeople(Vector3 p){
        foreach(var g in guests)
            if((g.root.position-p).sqrMagnitude<guestSpace*guestSpace)return false;
        return true;
    }

    void Visit(Guest g,float dt){
        float time=g.offset+dt,walk=0,sit=0;
        Vector3 next,forward;
        if(g.seller){
            next=hut+Vector3.up*.09f;
            forward=Vector3.right;
        }else if(g.cone){
            // Approach, order, turn with a cone, then walk back to the lawn.
            float duration=Vector3.Distance(g.start,g.end)/g.speed;
            float t=Mathf.Repeat(time,2*duration+11);
            float leave=duration+6;
            Vector3 approach=(g.end-g.start).normalized;
            float progress=Mathf.Clamp01(t/duration)-Mathf.Clamp01((t-leave)/duration);
            next=Vector3.Lerp(g.start,g.end,progress);
            if(t<duration){
                forward=approach;
                walk=Mathf.Clamp01(Mathf.Min(t,duration-t)*5);
            }else if(t<leave){
                forward=Vector3.Slerp(approach,Vector3.left,Mathf.Clamp01(t-duration));
                if(t>leave-1)forward=Vector3.Slerp(Vector3.left,-approach,t-leave+1);
            }else{
                forward=Quaternion.AngleAxis(180*Mathf.SmoothStep(0,1,Mathf.Clamp01(t-leave-duration-3)),Vector3.up)*-approach;
                walk=Mathf.Clamp01(Mathf.Min(t-leave,leave+duration-t)*5);
            }
            g.cone.gameObject.SetActive(t>leave-1.5f&&t<leave+duration+2);
        }else if(g.strolling){
            float duration=Vector3.Distance(g.start,g.end)/g.speed;
            float t=Mathf.Repeat(time,2*(duration+1.8f));
            bool back=t>=duration+1.8f;
            if(back)t-=duration+1.8f;
            next=Vector3.Lerp(back?g.end:g.start,back?g.start:g.end,t/duration);
            float turn=Mathf.SmoothStep(0,1,Mathf.InverseLerp(duration+.35f,duration+1.55f,t));
            forward=Radial((turn+(back?1:0))*Mathf.PI);
            walk=Mathf.Clamp01(Mathf.Min(t,duration-t)*5);
        }else{
            float t=Mathf.Repeat(time,64);
            float lap=Mathf.Clamp01((t-5)/40);
            float radius=14.18f-6.24f*Mathf.Clamp01((t-1)/4)+6.24f*Mathf.Clamp01((t-45)/4);
            float angle=g.angle+lap*2*Mathf.PI;
            float turn=Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.65f,5.35f,t))
                +Mathf.SmoothStep(0,1,Mathf.InverseLerp(44.65f,45.35f,t))
                +2*Mathf.SmoothStep(0,1,Mathf.InverseLerp(48.45f,49.35f,t));
            next=plaza+radius*Radial(angle);
            forward=Radial(angle+Mathf.PI-turn*Mathf.PI/2);
            sit=1-Mathf.SmoothStep(0,1,Mathf.Clamp01(t))+Mathf.SmoothStep(0,1,Mathf.Clamp01(t-49.3f));
            walk=Mathf.Clamp01(Mathf.Min(t-1,49-t)*4);
        }
        bool blocked=dt>0&&(next-pos).sqrMagnitude<guestSpace*guestSpace;
        if(!blocked&&dt>0&&!g.strolling&&!g.seller)
            foreach(var other in guests)
                if(other!=g&&(next-other.root.position).sqrMagnitude<.85f*.85f)blocked=true;
        if(blocked)walk=0;
        else{
            g.offset=time;
            g.root.SetPositionAndRotation(next,Quaternion.LookRotation(forward));
        }
        float phase=time*((g.strolling||g.cone)?g.speed*4.75f:6.1f);
        g.body.localPosition=Vector3.up*(.921f-.252f*sit+.024f*walk*Mathf.Abs(Mathf.Sin(phase)));
        g.body.localRotation=Quaternion.Euler(3*walk,6*walk*Mathf.Sin(phase),2*walk*Mathf.Cos(phase));
        g.head.localRotation=Quaternion.Euler(2*Mathf.Sin(parkTime*1.7f),14*Mathf.Sin(.86f*parkTime+g.angle),0);
        for(int j=0;j<2;j++){
            float step=walk*Mathf.Sin(phase+j*Mathf.PI);
            g.thigh[j].localRotation=Quaternion.Euler(-90*sit-26*step,0,0);
            g.shin[j].localRotation=Quaternion.Euler(90*sit+27*walk*Mathf.Max(0,Mathf.Cos(phase+j*Mathf.PI)),0,0);
            g.arm[j].localRotation=Quaternion.Euler(22*step-12*sit,0,0);
            g.elbow[j].localRotation=Quaternion.Euler(g.seller?-66+12*Mathf.Sin(parkTime*2+j):-14-56*sit-11*walk,0,0);
            if(j==1&&g.cone&&g.cone.gameObject.activeSelf){
                g.arm[j].localRotation=Quaternion.Euler(-23,0,0);
                g.elbow[j].localRotation=Quaternion.Euler(-84,0,0);
                g.cone.rotation=g.root.rotation;
            }
        }
    }
}
