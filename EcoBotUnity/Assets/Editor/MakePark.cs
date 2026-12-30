using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Collections.Generic;
using UnityEngine.Rendering;
public class MakePark {
 static Vector3 Read(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
 static Mesh Data(BinaryReader r){
 int n=r.ReadInt32()*3;var v=new Vector3[n];var c=new Color32[n];var t=new int[n];
 for(int i=0;i<n;i+=3){
 for(int j=0;j<3;j++){v[i+j]=Read(r);t[i+j]=i+2-j;}
 var col=Read(r);Color a=new Color(col.x,col.y,col.z);
 c[i]=c[i+1]=c[i+2]=a;
 }
 var m=new Mesh{indexFormat=IndexFormat.UInt32,vertices=v,colors32=c,triangles=t};return m;
 }
 public static void Create(){
 var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
 PlayerSettings.productName="EcoBot - Save the Park";PlayerSettings.companyName="EcoBot";
 PlayerSettings.colorSpace=ColorSpace.Linear;
 PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
 PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
 var g=new GameObject("Level 01").AddComponent<SavePark>();
 var mat=new Material(Shader.Find("EcoBot/Garden"));
 AssetDatabase.CreateAsset(mat,"Assets/Botanical.mat");
 var botMat=new Material(mat);botMat.SetFloat("_Glossiness",.62f);AssetDatabase.CreateAsset(botMat,"Assets/Ceramic.mat");
 var water=new Material(mat);water.SetFloat("_Glossiness",.89f);AssetDatabase.CreateAsset(water,"Assets/River.mat");
 var meshes=new List<Mesh>();var groups=new Dictionary<string,List<CombineInstance>>();
 var saved=new HashSet<Mesh>();var items=new List<GameObject>();
 var parent=new GameObject("Botanical gardens").transform;
 using(var r=new BinaryReader(File.OpenRead("Assets/Garden.bytes"))){
 int code;while((code=r.ReadInt32())!=0){
 if(code==1){meshes.Add(Data(r));continue;}
 var mesh=meshes[r.ReadInt32()];string n=System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
 Matrix4x4 m=new Matrix4x4();for(int j=0;j<16;j++)m[j/4,j%4]=r.ReadSingle();
 var p=new Vector3(m.m03,m.m23,m.m13);
 var swap=Matrix4x4.identity;swap.m11=swap.m22=0;swap.m12=swap.m21=1;
 m=swap*m;
 if(n=="Bot"){m.m03-=.22f;m.m13-=.05f;m.m23+=33;}
 if(n.StartsWith("Item")){
 m.m03=m.m13=m.m23=0;n+="_"+items.Count;
 items.Add(new GameObject(n));items[items.Count-1].transform.position=p;
 }
 if(n=="Tree"){
 if(!saved.Contains(mesh)){
 var v=mesh.vertices;for(int j=0;j<v.Length;j++)v[j]=swap.MultiplyPoint3x4(v[j]);mesh.vertices=v;mesh.RecalculateNormals();mesh.RecalculateBounds();
 AssetDatabase.CreateAsset(mesh,"Assets/Crown"+saved.Count+".asset");saved.Add(mesh);}
 var tree=new GameObject("Canopy");tree.transform.SetParent(parent);tree.transform.position=p;var tr=m*swap;tree.transform.rotation=tr.rotation;tree.transform.localScale=tr.lossyScale;
 tree.AddComponent<MeshFilter>().sharedMesh=mesh;tree.AddComponent<MeshRenderer>().sharedMaterial=mat;continue;}
 if(!groups.ContainsKey(n))groups[n]=new List<CombineInstance>();
 groups[n].Add(new CombineInstance{mesh=mesh,transform=m});
 float rad=n=="Trunk"?.34f:n=="Border"?1.45f:n=="Lamp"?.15f:n=="Lift"?3.2f:n=="Parterre"?.46f:n=="Bench"? .69f:0;
 if(rad>0)g.blocks.Add(new Vector3(p.x,rad,p.z));
 }}
 g.blocks.Add(new Vector3(0,3,-24));
 foreach(var kv in groups){
 string n=kv.Key;var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(kv.Value.ToArray());mesh.RecalculateNormals();mesh.RecalculateBounds();
 AssetDatabase.CreateAsset(mesh,"Assets/"+n+".asset");
 var o=n.StartsWith("Item")?items[int.Parse(n.Split('_')[1])]:new GameObject(n);
 o.transform.SetParent(parent);o.AddComponent<MeshFilter>().sharedMesh=mesh;
 o.AddComponent<MeshRenderer>().sharedMaterial=n=="Bot"?botMat:n=="Lagoon"?water:mat;
 if(n=="Bot")g.bot=o.transform;
 }
 g.litter=items.ToArray();g.bot.position=new Vector3(0,.06f,-33);
 var cam=new GameObject("Follow camera");cam.tag="MainCamera";g.cam=cam.AddComponent<Camera>();cam.AddComponent<AudioListener>();
 cam.transform.position=new Vector3(0,3.6f,-38);cam.transform.LookAt(new Vector3(0,1,-32));
 var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(42,-35,0);sun.shadows=LightShadows.Soft;sun.intensity=1.25f;sun.color=new Color(1,.935f,.8f);
 RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.65f,.72f,.8f);RenderSettings.fog=true;RenderSettings.fogColor=new Color(.72f,.85f,.9f);RenderSettings.fogDensity=.013f;
 RenderSettings.skybox=AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
 EditorSceneManager.SaveScene(scene,"Assets/Save the Park.unity");
 EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scene.path,true)};
 AssetDatabase.SaveAssets();Debug.Log("GARDEN OK "+items.Count+" items "+g.blocks.Count+" obstacles");
 }
 public static void Build(){
 var report=BuildPipeline.BuildPlayer(new[]{"Assets/Save the Park.unity"},"../Play EcoBot/EcoBot.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
 if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new System.Exception("Build failed");
 }
}
