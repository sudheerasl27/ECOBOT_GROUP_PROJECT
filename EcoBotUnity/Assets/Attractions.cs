using UnityEngine;

public partial class SavePark {
    static readonly Vector3 hut=new Vector3(-27,0,-30);
    static bool InsideHut(Vector3 p)=>Mathf.Abs(p.x-hut.x)<2.12f&&Mathf.Abs(p.z-hut.z)<2.65f;
    static readonly Vector3 binSpot=hut+new Vector3(1.2f,0,-3.25f);
    GameObject packets;
    float chaseClock,runBlend=1;
    const float dogSpace=1.65f;
    bool CanStep(Vector3 point){
        Vector3 dogGround=dog.position;
        dogGround.y=0;
        return (point-dogGround).sqrMagnitude>=dogSpace*dogSpace
            && (point-binSpot).sqrMagnitude>=1.05f*1.05f
            && AwayFromPeople(point)&&Clear(point);
    }

    Transform dog,muzzle,tail,butterfly;
    readonly Transform[] paws=new Transform[4],legs=new Transform[4],ears=new Transform[2],wings=new Transform[2];

    void BuildAttractions(Transform park,Material mat){
        var s=new Shapes();
        Transform Make(string name,Transform parent,Vector3 position){
            var mesh=s.Finish(name);
            sceneryMeshes.Add(mesh);
            var o=new GameObject(name);
            o.transform.SetParent(parent,false);
            o.transform.localPosition=position;
            o.AddComponent<MeshFilter>().sharedMesh=mesh;
            o.AddComponent<MeshRenderer>().sharedMaterial=mat;
            return o.transform;
        }
        const int cream=0xffefca,red=0xcd2331,teal=0x08726a,wood=0x784021;
        s.Block(0,.05f,0,4.1f,.1f,2.65f,wood);
        s.Block(0,1.3f,-1.21f,4,2.55f,.15f,teal);
        s.Block(0,.55f,1,4,1.02f,.48f,teal);
        s.Block(0,1.09f,1,4.25f,.11f,.79f,cream);
        for(int i=-6;i<=6;i++){
            float x=i*.34f;
            int stripe=i%2==0?red:cream;
            s.Block(x,2.69f,0,.34f,.22f,3.22f,stripe);
            s.Block(x,2.51f,1.54f,.34f,.27f,.12f,stripe);
            s.Oval(x,2.4f,1.54f,.2f,.139f,.08f,stripe);
            if(Mathf.Abs(i)<6)s.Block(x,.54f,1.25f,.027f,.96f,.035f,0x11524e);
        }
        for(int side=-1;side<=1;side+=2){
            s.Block(side*1.92f,.55f,0,.14f,1.05f,2.4f,teal);
            s.Block(side*1.92f,1.34f,1,.15f,2.62f,.16f,cream);
            s.Block(side*1.92f,1.34f,-1,.15f,2.62f,.16f,cream);
            s.Block(side*1.12f,1.36f,-.91f,1.35f,.072f,.5f,wood);
            for(int j=0;j<4;j++){
                float x=side*(.65f+.31f*j);
                s.Block(x,1.56f,-.91f,.207f,.34f,.207f,j%2==0?cream:red);
                s.Block(x,1.76f,-.91f,.22f,.072f,.22f,wood);
            }
        }
        int[] flavors={0xf67288,0xf5da92,0x6fd69a,0x652e18};
        for(int j=0;j<4;j++){
            float x=-1.55f+.39f*j;
            s.Block(x,1.205f,1,.36f,.13f,.447f,0xc8d1d0);
            s.Oval(x,1.284f,1,.19f,.112f,.219f,flavors[j]);
        }
        s.Block(1.33f,1.27f,1,.58f,.25f,.38f,0x143336,.74f);
        s.Block(1.33f,1.29f,1.18f,.32f,.09f,.025f,0x55ffbb);
        s.Block(0,3.13f,1.15f,3.54f,.76f,.128f,teal);
        // Raised lettering faces the plaza. Five rows per glyph, top to bottom.
        string[] sign={"72227","74447","74647","00000","74447","65655","74647","25755","57755"};
        for(int k=0;k<sign.Length;k++)for(int r=0;r<5;r++)for(int c=0;c<3;c++)
            if(((sign[k][r]-'0')&(4>>c))!=0)
                s.Block((4-k)*.363f+(1-c)*.084f,3.13f+(2-r)*.091f,1.231f,.086f,.092f,.048f,cream);
        s.Block(0,3.26f,0,.16f,1.19f,.16f,0xd78532,5);
        s.Oval(0,3.94f,0,.57f,.48f,.57f,flavors[0]);
        s.Oval(0,4.36f,0,.39f,.34f,.39f,cream);
        s.Oval(.05f,4.68f,0,.147f,.147f,.147f,red);
        Make("Ice cream hut",park,hut).localRotation=Quaternion.Euler(0,90,0);

        // Open bin with a permanent rim and a separately collectible load.
        const int violet=0x8033ba,liner=0x161123;
        s.Block(0,.45f,0,.76f,.9f,.76f,teal,1.13f);
        s.Block(0,.91f,0,.84f,.04f,.84f,liner);
        for(int side=-1;side<=1;side+=2){
            s.Block(.427f*side,.963f,0,.073f,.14f,.92f,violet);
            s.Block(0,.963f,.427f,.8f,.14f,.073f,violet);
            s.Block(.434f*side,.54f,0,.036f,.38f,.47f,violet);
            s.Block(.459f*side,.477f,0,.024f,.16f,.035f,cream,4);
            s.Oval(.459f*side,.609f,0,.026f,.09f,.09f,cream);
        }
        Make("Polythene bin",park,binSpot);
        // Crimped seals, a printed ice-pop and a bright band on each wrapper.
        for(int i=0;i<12;i++){
            float x=(i%3-1)*.221f,z=((i/3)%2-.5f)*.34f,y=(i/6)*.089f+.012f*(i%3);
            int foil=i%3==0?red:i%3==1?0x1976d4:0xe99615;
            s.Block(x,y,z,.19f,.076f,.273f,foil,.86f);
            for(int j=-1;j<=1;j+=2){
                s.Block(x,y,z+j*.14f,.194f,.025f,.047f,cream);
                for(int k=-3;k<=3;k++)s.Block(x+k*.026f,y+.014f,z+j*.14f,.01f,.009f,.04f,foil);
            }
            s.Block(x,y+.04f,z-.088f,.155f,.008f,.037f,violet);
            s.Block(x,y+.043f,z-.016f,.019f,.009f,.093f,wood);
            s.Oval(x,y+.045f,z+.037f,.051f,.015f,.08f,cream);
        }
        packets=Make("ItemPolythene Ice cream packets",park,binSpot+Vector3.up*.972f).gameObject;
        System.Array.Resize(ref litter,litter.Length+1);
        litter[litter.Length-1]=packets;

        // Golden retriever, facing local +Z.
        const int coat=0xba601d,gold=0xe69842,brown=0x743315,black=0x080504;
        s.Oval(0,0,0,.226f,.255f,.557f,coat);
        s.Oval(0,.018f,.246f,.24f,.309f,.327f,gold);
        s.Oval(0,.145f,.363f,.196f,.27f,.193f,gold);
        s.Oval(0,.236f,.39f,.209f,.077f,.211f,red);
        s.Oval(0,.195f,.565f,.047f,.062f,.02f,0xfab727);
        dog=Make("Golden retriever",park,Vector3.zero);
        s.Oval(0,0,0,.207f,.206f,.213f,gold);
        s.Oval(0,-.083f,.166f,.119f,.066f,.153f,black);
        s.Oval(0,-.113f,.25f,.059f,.038f,.122f,0xef5261);
        s.Oval(0,-.027f,.178f,.14f,.104f,.178f,0xf2bc75);
        s.Oval(0,.006f,.325f,.075f,.057f,.047f,black);
        for(int side=-1;side<=1;side+=2){
            s.Oval(side*.096f,.047f,.146f,.033f,.038f,.037f,black);
            s.Oval(side*.096f,.059f,.176f,.009f,.009f,.009f,cream);
        }
        muzzle=Make("Head",dog,new Vector3(0,.344f,.455f));
        s.Oval(0,.038f,-.18f,.077f,.087f,.246f,coat);
        s.Oval(0,.121f,-.411f,.061f,.072f,.159f,gold);
        tail=Make("Tail",dog,new Vector3(0,.07f,-.384f));
        for(int i=0;i<4;i++){
            int side=i%2*2-1;
            if(i<2){
                s.Oval(0,-.09f,-.032f,.062f,.177f,.098f,brown);
                ears[i]=Make("Ear",muzzle,new Vector3(side*.172f,.052f,0));
            }
            s.Oval(0,-.095f,0,.103f,.233f,i<2?.1f:.147f,coat);
            legs[i]=Make("Leg",dog,new Vector3(side*.131f,-.006f,i<2?.28f:-.301f));
            s.Oval(0,-.112f,0,.062f,.175f,.063f,gold);
            s.Oval(0,-.231f,.04f,.081f,.067f,.112f,0xe8ac64);
            paws[i]=Make("Paw",legs[i],new Vector3(0,-.24f,0));
        }
        s.Oval(0,0,0,.019f,.021f,.11f,black);
        butterfly=Make("Monarch butterfly",park,Vector3.zero);
        for(int i=0;i<2;i++){
            int side=i*2-1;
            for(int j=0;j<2;j++){
                float x=side*(j==0?.122f:.086f),z=j==0?.064f:-.055f;
                s.Oval(x,0,z,.135f,.012f,.094f,black);
                s.Oval(x,.002f,z,.11f,.019f,.072f,0xff6204);
                s.Oval(x*1.66f,.012f,z,.015f,.011f,.015f,cream);
            }
            wings[i]=Make("Monarch wing",butterfly,Vector3.zero);
        }
    }

    static Vector3 ChasePoint(float t){
        float a=t*.91f+.17f*Mathf.Sin(t*1.8f);
        return new Vector3(27+3.61f*Mathf.Cos(a),0,-15+2.72f*Mathf.Sin(a)+.42f*Mathf.Sin(2*a));
    }
    void UpdateChase(){
        // Small substeps prevent a long frame skipping over the player.
        float remaining=Mathf.Min(Time.deltaTime,.1f);
        bool blocked=false;
        while(remaining>0){
            float dt=Mathf.Min(remaining,.016f);
            if((ChasePoint(chaseClock+dt)-pos).sqrMagnitude<dogSpace*dogSpace){
                blocked=true;
                break;
            }
            chaseClock+=dt;
            remaining-=dt;
        }
        runBlend=Mathf.MoveTowards(runBlend,blocked?0:1,Time.deltaTime*8);
        float t=chaseClock;
        var p=ChasePoint(t);
        float beat=t*14+.83f*Mathf.Sin(t*1.8f);
        float bounce=runBlend*.059f*Mathf.Pow(Mathf.Sin(beat),2);
        dog.SetPositionAndRotation(p+Vector3.up*(.551f+bounce),Quaternion.LookRotation(ChasePoint(t+.035f)-p));
        float lead=t+.46f+.12f*Mathf.Cos(t*2);
        var target=ChasePoint(lead);
        butterfly.SetPositionAndRotation(target+Vector3.up*(1.32f+.29f*Mathf.Sin(3*parkTime)+.1f*Mathf.Cos(7*parkTime)),
            Quaternion.LookRotation(ChasePoint(lead+.05f)-target));
        muzzle.rotation=Quaternion.Slerp(dog.rotation,Quaternion.LookRotation(butterfly.position-muzzle.position),.64f);
        tail.localRotation=Quaternion.Euler(14+7*Mathf.Sin(beat),29*Mathf.Sin(10*parkTime),0);
        for(int i=0;i<4;i++){
            float phase=beat+(i==1||i==2?Mathf.PI:0);
            float swing=runBlend*34*Mathf.Sin(phase);
            float fold=runBlend*Mathf.Max(0,Mathf.Cos(phase))*(i<2?43:-38);
            legs[i].localRotation=Quaternion.Euler(swing-fold*.42f,0,0);
            paws[i].localRotation=Quaternion.Euler(fold,0,0);
            if(i<2){
                ears[i].localRotation=Quaternion.Euler(15+15*Mathf.Sin(beat*2),0,0);
                wings[i].localRotation=Quaternion.Euler(0,0,(2*i-1)*(19+54*Mathf.Sin(36*parkTime)));
            }
        }
    }
}
