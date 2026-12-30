using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
public class Preview {
 public static void Capture(){
 EditorSceneManager.OpenScene("Assets/Save the Park.unity");
 var g=Object.FindFirstObjectByType<SavePark>();
 g.SendMessage("Start");
 var tex=new RenderTexture(1100,620,24);
 g.cam.targetTexture=tex;g.cam.Render();
 RenderTexture.active=tex;
 var image=new Texture2D(1100,620,TextureFormat.RGB24,false);
 image.ReadPixels(new Rect(0,0,1100,620),0,0);image.Apply();
 System.IO.File.WriteAllBytes("../Level1.png",image.EncodeToPNG());
 }
}
