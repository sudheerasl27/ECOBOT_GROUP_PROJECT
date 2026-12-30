using UnityEngine;
using System.Collections.Generic;

public partial class SavePark {
    float gait,sprint;
    Transform torso;
    readonly Transform[] hips=new Transform[2], knees=new Transform[2], boots=new Transform[2];

    // Bot.asset is a baked triangle list. Keep the original winding, normals and
    // ceramic colors, splitting only rigid parts at their original component seams.
    void RigRobot(){
        var source=bot.GetComponent<MeshFilter>().sharedMesh;
        var renderer=bot.GetComponent<MeshRenderer>();
        var v=source.vertices;var n=source.normals;var c=source.colors32;
        if(v.Length!=108348)throw new System.InvalidOperationException("Update EcoBot joint ranges for this mesh");
        var triangles=source.triangles;
        Transform Part(string label,Transform parent,Vector3 pivot,int part,int offset){
            var points=new List<Vector3>();var normals=new List<Vector3>();
            var colors=new List<Color32>();var indices=new List<int>();
            foreach(int index in triangles){
                int local=index-offset;
                int id=Section(part==0 && index>=61188?index-39264:local);
                if(id!=part)continue;
                Vector3 p=v[index];
                // The straight internal support spans both segments in the source.
                // Fit a copy inside each link so the support bends at the knee.
                if(part!=0 && local>=36132 && local<36240){
                    float t=Mathf.InverseLerp(.317f,.863f,p.y);
                    p.y=Mathf.Lerp(part==1?.607f:.317f,part==1?.86f:.607f,t);
                    p.x=Mathf.Sign(p.x)*Mathf.Lerp(part==1?.21f:.24f,part==1?.18f:.21f,t);
                }
                indices.Add(points.Count);points.Add(p-pivot);normals.Add(n[index]);colors.Add(c[index]);
            }
            var mesh=new Mesh{name=label,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            sceneryMeshes.Add(mesh);
            mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
            var obj=new GameObject(label);
            obj.transform.SetParent(parent,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=renderer.sharedMaterial;
            return obj.transform;

            int Section(int i){
                if(i>=36132 && i<36240)return part==1?1:2;
                if(i>=36240 && i<38676)return 1;
                if((i>=32208 && i<36132)||(i>=38676 && i<41112))return 2;
                if((i>=23412 && i<24900)||(i>=41112 && i<42996))return 3;
                return 0;
            }
        }
        torso=Part("Body",bot,Vector3.up*.86f,0,0);
        for(int i=0;i<2;i++){
            int side=i*2-1,offset=i*39264;
            hips[i]=Part("Thigh",bot,new Vector3(side*.18f,.86f,0),1,offset);
            knees[i]=Part("Knee",hips[i],new Vector3(side*.21f,.607f,0),2,offset);
            boots[i]=Part("Boot",knees[i],new Vector3(side*.24f,.34f,0),3,offset);
            knees[i].localPosition=new Vector3(side*.03f,-.253f,0);
            boots[i].localPosition=new Vector3(side*.03f,-.267f,0);
        }
        renderer.enabled=false;
    }

    void AnimateStep(Vector3 motion,bool fast,float dt){
        float distance=motion.magnitude;
        bool moving=distance>.0001f;
        gait=Mathf.MoveTowards(gait,moving?1:0,dt*8);
        sprint=Mathf.MoveTowards(sprint,fast && moving?1:0,dt*5);
        if(moving){
            bot.rotation=Quaternion.Slerp(bot.rotation,Quaternion.LookRotation(-motion),1-Mathf.Exp(-18*dt));
            stride=Mathf.Repeat(stride+distance/Mathf.Lerp(2.18f,3.1f,sprint),1);
        }
        if(gait==0)stride=0;
        PoseRobot();
    }

    void PoseRobot(){
        float phase=stride*2*Mathf.PI;
        float sway=.023f*gait*Mathf.Cos(phase);
        float height=.86f-gait*(.081f+.049f*Mathf.Cos(2*phase));
        torso.localPosition=new Vector3(sway,height,0);
        torso.localRotation=Quaternion.Euler(-gait*(4+5*sprint),5*gait*Mathf.Sin(phase),-sway*65);
        for(int i=0;i<2;i++){
            float t=Mathf.Repeat(stride+i*.5f+.5f,1)-.5f;
            float cycle=Mathf.Lerp(2.18f,3.1f,sprint);
            float contact=.225f/cycle;
            // Travel backwards at ground speed during contact, then lift and recover.
            float swing=Mathf.Clamp01((Mathf.Abs(t)-contact)/(.5f-contact));
            float z=Mathf.Sign(t)*gait*(Mathf.Abs(t)<=contact?Mathf.Abs(t)*cycle:
                .225f*(1-swing*swing)+.12f*Mathf.Sin(Mathf.PI*swing));
            float lift=gait*Mathf.Lerp(.16f,.24f,sprint)*Mathf.Sin(swing*Mathf.PI*.5f);
            float down=height-.34f-lift;
            const float upper=.253f,lower=.267f;
            float reach=Mathf.Clamp(Mathf.Sqrt(z*z+down*down),.02f,upper+lower);
            float bend=Mathf.Acos(Mathf.Clamp((reach*reach-upper*upper-lower*lower)/(2*upper*lower),-1,1));
            float thigh=Mathf.Atan2(-z,down)+Mathf.Atan2(lower*Mathf.Sin(bend),upper+lower*Mathf.Cos(bend));
            hips[i].localPosition=new Vector3((i*2-1)*.18f+sway,height,0);
            hips[i].localRotation=Quaternion.Euler(thigh*Mathf.Rad2Deg,0,0);
            knees[i].localRotation=Quaternion.Euler(-bend*Mathf.Rad2Deg,0,0);
            boots[i].localRotation=Quaternion.Euler((bend-thigh)*Mathf.Rad2Deg-lift*55,0,0);
        }
    }
}
