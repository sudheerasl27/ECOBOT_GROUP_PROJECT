using UnityEngine;
using System.Collections.Generic;

public partial class SavePark {
    // The existing movement limits end at z = -44.35, inside the bollards.
    const float RoadZ = -53f;
    readonly List<Transform> cars = new List<Transform>();
    readonly List<Mesh> sceneryMeshes = new List<Mesh>();

    // Batch colored shapes into one garden-shader mesh per moving or static group.
    class Shapes {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<int> indices = new List<int>();
        readonly List<Color32> colors = new List<Color32>();
        static readonly Vector3[] corners = {
            new(-1,-1,-1),new(1,-1,-1),new(1,1,-1),new(-1,1,-1),
            new(-1,-1,1),new(1,-1,1),new(1,1,1),new(-1,1,1)
        };
        static readonly int[] faces = {
            0,2,1,0,3,2, 4,5,6,4,6,7, 0,4,7,0,7,3,
            1,2,6,1,6,5, 3,7,6,3,6,2, 0,1,5,0,5,4
        };
        void Point(Vector3 p,int rgb){
            indices.Add(vertices.Count);
            vertices.Add(p);
            colors.Add(new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255));
        }
        public void Block(float x,float y,float z,float w,float h,float d,int rgb,float taper=1){
            foreach(int i in faces){
                Vector3 p=corners[i];
                if(p.y>0){p.x*=taper;p.z*=taper;}
                Point(new Vector3(x+p.x*w/2,y+p.y*h/2,z+p.z*d/2),rgb);
            }
        }
        // Faceted hills and wheels share the same ring geometry.
        public void Oval(float x,float y,float z,float w,float h,float d,int rgb,bool wheel=false){
            int sides=wheel?12:8;
            Vector3 Ring(int i,float level,float radius){
                float a=i*2*Mathf.PI/sides;
                float u=Mathf.Cos(a)*radius, v=Mathf.Sin(a)*radius;
                return new Vector3(x+w*u,y+h*(wheel?v:level),z+d*(wheel?-level:v));
            }
            for(int i=0;i<sides;i++){
                var a=Ring(i,-.44f,.84f);var b=Ring(i+1,-.44f,.84f);
                var c=Ring(i,.44f,.84f);var e=Ring(i+1,.44f,.84f);
                Point(a,rgb);Point(b,rgb);Point(Ring(i,-1,0),rgb);
                Point(a,rgb);Point(c,rgb);Point(b,rgb);
                Point(b,rgb);Point(c,rgb);Point(e,rgb);
                Point(c,rgb);Point(Ring(i,1,0),rgb);Point(e,rgb);
            }
        }
        public void Trunk(float x,float z,float scale){
            Vector3 Rim(int i,float height){
                float angle=i*Mathf.PI/4;
                float r=.18f*scale;
                return new Vector3(x+r*Mathf.Cos(angle),height*scale-.02f,z+r*Mathf.Sin(angle));
            }
            const int bark=0x140c08;
            for(int i=0;i<8;i++){
                var a=Rim(i,0);var b=Rim(i+1,0);var c=Rim(i,3.2f);var d=Rim(i+1,3.2f);
                Point(a,bark);Point(c,bark);Point(b,bark);
                Point(b,bark);Point(c,bark);Point(d,bark);
            }
        }
        public void Grass(float x,float z,float height,float angle,int shade){
            var root=new Vector3(x,0,z);
            var spread=Radial(angle)*.026f;
            var tip=root+Vector3.up*height+Radial(angle+1.57f)*height*.35f;
            Point(root-spread,0x102606);Point(root+spread,0x102606);
            Point(tip,shade==0?0x91ac28:shade==1?0x60981b:0x428e38);
        }
        public void Ridge(float radius,float offset){
            Vector3 Top(float a){
                var d=Radial(a);
                float h=9+16*Mathf.PerlinNoise(3+d.x*3+offset,4+d.z*3)
                    +3*Mathf.PerlinNoise(8+d.x*16,9+d.z*16);
                return d*radius+Vector3.up*h;
            }
            for(int i=0;i<512;i++){
                var a=Top(i*Mathf.PI/256);var b=Top((i+1)*Mathf.PI/256);
                var c=new Vector3(a.x*.74f,-2,a.z*.74f);
                var d=new Vector3(b.x*.74f,-2,b.z*.74f);
                const int low=0x143a2e,high=0x4a7160;
                Point(a,high);Point(b,high);Point(c,low);
                Point(c,low);Point(b,high);Point(d,low);
            }
        }
        public Mesh Finish(string name){
            var mesh=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            vertices.Clear();indices.Clear();colors.Clear();
            return mesh;
        }
    }

    void CreateSurroundings(){
        var root=new GameObject("Park surroundings").transform;
        root.SetParent(transform,false);
        var garden=GameObject.Find("Turf").GetComponent<MeshRenderer>().sharedMaterial;
        var water=GameObject.Find("Lagoon").GetComponent<MeshRenderer>().sharedMaterial;
        var s=new Shapes();
        Mesh Bake(string label){
            var mesh=s.Finish(label);
            sceneryMeshes.Add(mesh);
            return mesh;
        }
        Transform Place(Mesh mesh,Material mat){
            var obj=new GameObject(mesh.name);
            obj.transform.SetParent(root,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=mat;
            return obj.transform;
        }
        s.Block(0,-.52f,0,600,1,600,0x3f7e17);
        for(int side=-1;side<=1;side+=2){
            float center=5-side*.71f;
            for(int bank=-1;bank<=1;bank+=2)
                s.Block(side*168.5f,.024f,center+bank*6.19f,263,.088f,.32f,0xffdda5);
        }
        Place(Bake("Meadow and banks"),garden);
        for(int side=-1;side<=1;side+=2)
            s.Block(side*168.5f,.019f,5-side*.71f,263,.04f,12.38f,0x034469);
        Place(Bake("River beyond park"),water);

        var rng=new System.Random(721);
        float Range(float low,float high)=>Mathf.Lerp(low,high,(float)rng.NextDouble());
        // Share the park's existing crown meshes, material and scale distribution.
        var trees=new List<MeshFilter>();
        foreach(var filter in bot.parent.GetComponentsInChildren<MeshFilter>())
            if(filter.name=="Canopy")trees.Add(filter);
        s.Ridge(123,0);
        s.Ridge(155,5);
        Place(Bake("Distant hills"),garden).GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        s.Trunk(0,0,1);
        var trunk=Bake("Woodland trunk");
        var woods=new GameObject("Woodland").transform;
        woods.SetParent(root,false);
        for(int x=-160;x<=160;x+=10){
            for(int z=-160;z<=160;z+=10){
                float px=x+Range(-3,3),pz=z+Range(-3,3);
                if((Mathf.Abs(px)<42 && pz<50 && pz>-60) ||
                   Mathf.Abs(pz-RoadZ)<9 || Mathf.Abs(pz-5)<10)continue;
                var source=trees[rng.Next(trees.Count)];
                var tree=Place(source.sharedMesh,garden);
                tree.SetParent(woods,false);
                tree.localPosition=new Vector3(px,-.02f,pz);
                tree.localRotation=Quaternion.Euler(0,Range(0,360),0);
                tree.localScale=source.transform.localScale;
                var stem=Place(trunk,garden);
                stem.SetParent(tree,false);
                // Cull the whole tree together once it has faded into the fog.
                var lod=tree.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[]{new LOD(.045f,new Renderer[]{tree.GetComponent<Renderer>(),stem.GetComponent<Renderer>()})});
                lod.RecalculateBounds();
            }
        }

        const int white=0xece6cd, stone=0x999586, iron=0x0b1820;
        s.Block(0,.017f,-43,4,.05f,4,0xddac5f);
        s.Block(0,-.05f,RoadZ,600,.1f,8,0x20252a);
        for(int side=-1;side<=1;side+=2){
            s.Block(0,.046f,RoadZ+side*6,600,.132f,4,stone);
            s.Block(0,.06f,RoadZ+side*4.1f,600,.16f,.2f,white);
            s.Block(0,.006f,RoadZ+side*3.65f,600,.012f,.11f,white);
        }
        for(int i=-48;i<=48;i++)s.Block(i*6,.006f,RoadZ,3,.012f,.14f,white);
        for(int i=-24;i<=24;i++){
            s.Block(i*1.5f,.49f,-45,.17f,.98f,.17f,iron);
            s.Block(i*1.5f,.81f,-45,.18f,.12f,.18f,0xffb221);
            if(Mathf.Abs(i)>=2)s.Block(i*1.5f,.51f,-45,1.5f,.1f,.1f,iron);
        }
        Place(Bake("Entrance and boulevard"),garden);
        int[] paint={0xb91b10,0x12529a,0xeecb72,0x138574,0xc4d3dc,0x503372};
        var models=new Mesh[paint.Length];
        for(int i=0;i<models.Length;i++){
            int color=paint[i];
            float roof=i%2==0?2.5f:3;
            s.Block(0,.62f,0,4.2f,.64f,1.8f,color,.95f);
            s.Block(-.18f,1.23f,0,roof,.6f,1.65f,0x102739,.74f);
            s.Block(-.18f,1.55f,0,roof*.76f,.09f,1.25f,color);
            s.Block(-.18f,1.23f,0,.13f,.62f,1.67f,color,.74f);
            for(int side=-1;side<=1;side+=2){
                s.Block(2.06f,.72f,side*.59f,.09f,.18f,.42f,white);
                s.Block(-2.06f,.72f,side*.59f,.09f,.18f,.42f,0xff0803);
                for(int axle=-1;axle<=1;axle+=2){
                    s.Oval(axle*1.32f,.34f,side*.85f,.39f,.39f,.29f,0x050608,true);
                    s.Oval(axle*1.32f,.34f,side*.98f,.21f,.21f,.16f,stone,true);
                }
            }
            models[i]=Bake("Passing car");
        }
        for(int lane=0;lane<2;lane++){
            int direction=lane==0?1:-1;
            for(int i=0;i<16;i++){
                var car=Place(models[(i+lane*3)%models.Length],garden);
                car.position=new Vector3(-200+25*i+lane*12+Range(-3,3),0,RoadZ+direction*2);
                if(direction<0)car.rotation=Quaternion.Euler(0,180,0);
                cars.Add(car);
            }
        }
    }
    void DriveTraffic(){
        if(state==Stage.Paused)return;
        foreach(var car in cars){
            var p=car.position;
            float speed=p.z>RoadZ?10:-12;
            p.x=Mathf.Repeat(p.x+200+speed*Time.deltaTime,400)-200;
            car.position=p;
        }
    }
    void OnDestroy(){
        if(menuBackdrop)Destroy(menuBackdrop);
        if(leafIcon)Destroy(leafIcon);
        if(parkMap)Destroy(parkMap);
        if(mapDot)Destroy(mapDot);
        if(arrow)Destroy(arrow);
        foreach(var material in finishes)Destroy(material);
        if(grassStep)Destroy(grassStep);
        if(deckStep)Destroy(deckStep);
        if(ping)Destroy(ping);
        foreach(var mesh in sceneryMeshes)Destroy(mesh);
    }
}
