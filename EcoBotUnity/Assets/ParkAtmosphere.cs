using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

public partial class SavePark {
    readonly List<Material> finishes=new List<Material>();
    Vector3 velocity;
    float followDistance=5.15f;
    float lastStep;
    AudioClip grassStep,deckStep;

    void LightPark(){
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.74f,.82f,.96f);
        RenderSettings.ambientEquatorColor=new Color(.56f,.64f,.68f);
        RenderSettings.ambientGroundColor=new Color(.42f,.395f,.32f);
        RenderSettings.fog=true;
        RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.fogColor=new Color(.755f,.852f,.901f);
        RenderSettings.fogDensity=.014f;
        var sun=GameObject.Find("Sun").GetComponent<Light>();
        RenderSettings.sun=sun;
        sun.transform.rotation=Quaternion.Euler(38,-42,0);
        sun.color=new Color(1,.932f,.82f);
        sun.intensity=.96f;
        sun.shadows=LightShadows.Soft;
        sun.shadowStrength=.79f;
        sun.shadowBias=.033f;
        sun.shadowNormalBias=.28f;
        QualitySettings.shadowDistance=54;
        if(QualitySettings.GetQualityLevel()>=4){
            QualitySettings.antiAliasing=4;
            QualitySettings.shadowCascades=4;
        }
        cam.allowMSAA=true;
        cam.nearClipPlane=.14f;
        cam.farClipPlane=215;
        cam.fieldOfView=56;
        var garden=GameObject.Find("Turf").GetComponent<MeshRenderer>().sharedMaterial;
        for(int i=1;i<=5;i++){
            var m=new Material(garden);
            m.SetFloat("_Surface",i);
            finishes.Add(m);
        }
        // Blender conversion swapped Y and Z in the combined meshes. Their face
        // normals point inward. The separate canopy assets have correct normals.
        var imported=new MaterialPropertyBlock();
        imported.SetFloat("_Reverse",1);
        foreach(var r in bot.parent.GetComponentsInChildren<MeshRenderer>(true)){
            if(r.name!="Canopy")r.SetPropertyBlock(imported);
            switch(r.name){
                case "Turf": r.sharedMaterial=finishes[0];break;
                case "Court": case "Promenade": r.sharedMaterial=finishes[1];break;
                case "Canopy": r.sharedMaterial=finishes[2];break;
                case "Deck": case "Plank": r.sharedMaterial=finishes[3];break;
            }
        }
        var surroundings=transform.Find("Park surroundings");
        surroundings.Find("Meadow and banks").GetComponent<MeshRenderer>().sharedMaterial=finishes[0];
        foreach(Transform tree in surroundings.Find("Woodland"))
            tree.GetComponent<MeshRenderer>().sharedMaterial=finishes[2];
        var skyShader=Resources.Load<Shader>("ParkSky");
        if(skyShader){
            var sky=new Material(skyShader);
            finishes.Add(sky);
            RenderSettings.skybox=sky;
        }
        PlantBanks();
        grassStep=StepSound(false);
        deckStep=StepSound(true);
    }

    void PlantBanks(){
        var rng=new System.Random(428);
        float Range(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
        var shapes=new Shapes();
        for(int side=-1;side<=1;side+=2){
            for(int j=0;j<160;j++){
                float x=Range(-36,36);
                if(Mathf.Abs(x)<2||Mathf.Abs(Mathf.Abs(x)-24)<2)continue;
                float z=River(x)+side*(Width(x)+Range(.24f,.76f));
                for(int blade=0;blade<14;blade++){
                    float y=Range(.12f,.53f);
                    shapes.Grass(x+Range(-.29f,.29f),z+Range(-.14f,.14f),y,Range(0,6.28f),blade%3);
                }
                if(j%3==0){
                    shapes.Block(x,.179f,z,.016f,.36f,.016f,0x315814);
                    for(int k=0;k<5;k++){
                        var p=Radial(k*1.2566f)*.049f;
                        shapes.Oval(x+p.x,.36f,z+p.z,.046f,.021f,.046f,j%2==0?0xffefcb:0xa668d2);
                    }
                    shapes.Oval(x,.379f,z,.04f,.025f,.04f,0xffad0d);
                }
            }
        }
        var o=new GameObject("Riverside grasses and wildflowers");
        o.transform.SetParent(transform,false);
        var mesh=shapes.Finish(o.name);
        sceneryMeshes.Add(mesh);
        o.AddComponent<MeshFilter>().sharedMesh=mesh;
        o.AddComponent<MeshRenderer>().sharedMaterial=finishes[4];
    }

    AudioClip StepSound(bool wood){
        var clip=AudioClip.Create(wood?"Bridge tread":"Soft tread",7200,1,48000,false);
        var samples=new float[7200];
        var random=new System.Random(81);
        float filtered=0;
        for(int i=0;i<samples.Length;i++){
            float t=i/48000f;
            filtered=.73f*filtered+.27f*((float)random.NextDouble()*2-1);
            float tap=Mathf.Sin(2*Mathf.PI*(wood?177:96)*t)*Mathf.Exp(-t*43);
            samples[i]=.22f*(filtered*Mathf.Exp(-t*29)+tap*(wood?.67f:.31f));
        }
        clip.SetData(samples,0);
        return clip;
    }

    void Travel(Vector3 input,bool fast,float dt){
        Vector3 before=pos;
        float elapsed=Mathf.Min(dt,.1f);
        velocity=Vector3.MoveTowards(velocity,input*(fast?8:5),(input.sqrMagnitude>0?34:54)*elapsed);
        for(int i=0;i<4;i++)Move(velocity*(elapsed*.25f));
        var motion=pos-before;
        if(Mathf.Abs(motion.x)<.00001f)velocity.x=0;
        if(Mathf.Abs(motion.z)<.00001f)velocity.z=0;
        AnimateStep(motion,fast,dt);
        if(motion.sqrMagnitude>.000001f&&Mathf.FloorToInt(lastStep*2)!=Mathf.FloorToInt(stride*2))
            sound.PlayOneShot(Bridge(pos)?deckStep:grassStep,fast?.9f:.64f);
        lastStep=stride;
    }

    void PlaceCamera(){
        var q=Quaternion.Euler(pitch,yaw,0);
        float speed=Mathf.InverseLerp(4,8,velocity.magnitude);
        var pivot=bot.position+Vector3.up*1.22f;
        var back=q*Vector3.back;
        float wanted=5.15f+.38f*speed;
        // Shorten the boom near the hut, lift and tree trunks.
        for(float d=1.6f;d<wanted;d+=.15f){
            Vector3 sample=pivot+back*d;
            if(InsideHut(sample)&&sample.y<3.7f){wanted=d-.18f;break;}
            bool hit=false;
            foreach(var obstacle in blocks){
                if(!Mathf.Approximately(obstacle.y,.34f)&&!Mathf.Approximately(obstacle.y,3.2f))continue;
                float dx=sample.x-obstacle.x,dz=sample.z-obstacle.z;
                if(dx*dx+dz*dz<(obstacle.y+.24f)*(obstacle.y+.24f)){hit=true;break;}
            }
            if(hit){wanted=d-.18f;break;}
        }
        float ease=1-Mathf.Exp(-9*Time.deltaTime);
        followDistance=Mathf.Min(wanted,Mathf.Lerp(followDistance,wanted,ease));
        cam.fieldOfView=Mathf.Lerp(cam.fieldOfView,56+4*speed,ease);
        cam.transform.SetPositionAndRotation(pivot+back*followDistance,q);
    }
}
