using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Dawn.City;
using System.Linq;
using System.IO;
public static class PlaceASMart {
 const string scene="Assets/ArchitectureShowcase.unity";
 public static void Run(){
 var sc=EditorSceneManager.OpenScene(scene);
 var v=Object.FindFirstObjectByType<ArchitectureViewer>();var b=GameObject.Find("Buildings");
 if(v.buildings.Length!=6)throw new System.Exception("base");
 string[] names={"SunDeli","DayMart24","TideMart"};int[] counts={37,42,43};
 for(int j=0;j<3;j++){
 string id=names[j],dir="Assets/CityKit/Architecture/MartTrio/";
 var root=new GameObject(id);
 var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(dir+id+".fbx"));
 model.transform.SetParent(root.transform,false);
 var rr=model.GetComponentsInChildren<Renderer>();
 var bounds=rr[0].bounds;foreach(var r in rr)bounds.Encapsulate(r.bounds);
 var front=rr.First(r=>r.name.StartsWith(j==2?"ScreenDoor":"Entry") && !r.name.Contains("Jamb")).bounds.center;
 Debug.Log("ASMart "+bounds+" front "+front+" "+rr.Length);
 if(rr.Length!=counts[j]||bounds.size.x<10||bounds.size.x>20)throw new System.Exception("Scale");
 if(front.z<0)model.transform.rotation=Quaternion.Euler(0,180,0)*model.transform.rotation;
 foreach(var r in rr){
 var mm=r.sharedMaterials;
 for(int i=0;i<mm.Length;i++){
 string n=mm[i].name;string file=dir+n+".mat";
 Material mat=AssetDatabase.LoadAssetAtPath<Material>(file);
 if(!mat){
 if(!ColorUtility.TryParseHtmlString("#"+n.Substring(3),out Color color))throw new System.Exception(n);
 mat=new Material(Shader.Find("Standard"));mat.color=color;mat.SetFloat("_Glossiness",.05f);mat.enableInstancing=true;AssetDatabase.CreateAsset(mat,file);}
 mm[i]=mat;}
 r.sharedMaterials=mm;PrefabUtility.RecordPrefabInstancePropertyModifications(r);
 }
 var lod=root.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(0,rr)});lod.RecalculateBounds();
 var pf=PrefabUtility.SaveAsPrefabAsset(root,dir+id+".prefab");Object.DestroyImmediate(root);
 
 var station=(GameObject)PrefabUtility.InstantiatePrefab(pf,b.transform);
 station.transform.position=new Vector3(65+j*20,0,-6.65f);PrefabUtility.RecordPrefabInstancePropertyModifications(station.transform);
 v.buildings=v.buildings.Where(x=>x).Append(station.GetComponent<LODGroup>()).ToArray();

 }
 EditorUtility.SetDirty(v);EditorSceneManager.MarkSceneDirty(sc);AssetDatabase.SaveAssets();
 if(!EditorSceneManager.SaveScene(sc))throw new System.Exception("save");
 EditorSceneManager.OpenScene(scene);v=Object.FindFirstObjectByType<ArchitectureViewer>();
 for(int j=0;j<3;j++){
 string id=names[j]; var station=v.buildings[j+6].gameObject;
 var parts=v.buildings[j+6].GetLODs()[0].renderers;
 if(parts.Length!=counts[j]||parts.Any(r=>!r||r.sharedMaterials.Any(m=>!m||m.shader.name!="Standard")))throw new System.Exception("parts");
 Debug.Log("TRIO OK "+id+" "+parts.Length);
 var cam=v.GetComponent<Camera>();var rt=new RenderTexture(960,540,24);cam.targetTexture=rt;cam.aspect=960f/540;v.SelectView(j+7);cam.fieldOfView=31;v.Force(0);cam.ResetWorldToCameraMatrix();cam.ResetProjectionMatrix();cam.Render();cam.Render();RenderTexture.active=rt;var tex=new Texture2D(960,540,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,960,540),0,0);tex.Apply();File.WriteAllBytes("D:/breakToDawn/outputs/MartTrio/"+id+"/Unity.png",tex.EncodeToPNG());cam.targetTexture=null;RenderTexture.active=null;rt.Release();Object.DestroyImmediate(tex);Object.DestroyImmediate(rt);
}}}



