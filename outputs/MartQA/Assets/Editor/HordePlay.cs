using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Dawn.City;
[InitializeOnLoad]
public static class HordePlay {
 static HordePlay(){
 if(SessionState.GetBool("HordePlay",false)) EditorApplication.update+=Poll;
 }
 public static void Run(){
 EditorSceneManager.OpenScene("Assets/City1_Art.unity");
 SessionState.SetBool("HordePlay",true);
 EditorApplication.update+=Poll;
 EditorApplication.EnterPlaymode();
 }
 static void Poll(){
 if(!EditorApplication.isPlaying || Time.frameCount<12) return;
 var m=Object.FindFirstObjectByType<CityHordeManager>();
 if(!m||m.Count==0)return;
 Debug.Log("PLAY "+m.Count+" awake="+m.AwakeCount+" "+m.Position(0));
 var c=Object.FindFirstObjectByType<CityWalkthrough>().GetComponent<Camera>();
 var rt=new RenderTexture(960,540,24);
 c.targetTexture=rt;c.Render();RenderTexture.active=rt;
 var t=new Texture2D(960,540,TextureFormat.RGB24,false);
 t.ReadPixels(new Rect(0,0,960,540),0,0);t.Apply();
 System.IO.File.WriteAllBytes("D:/breakToDawn/CityHordeQA/Player.png",t.EncodeToPNG());
 c.targetTexture=null;RenderTexture.active=null;rt.Release();
 SessionState.SetBool("HordePlay",false);
 EditorApplication.update-=Poll;
 EditorApplication.Exit(0);
 }
}
