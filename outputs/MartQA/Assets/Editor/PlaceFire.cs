using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Dawn.City;
using System.Linq;
using System.IO;
public static class PlaceFire {
 const string scene="Assets/ArchitectureShowcase.unity";
 public static void Run(){
 var sc=EditorSceneManager.OpenScene(scene);
 var v=Object.FindFirstObjectByType<ArchitectureViewer>();var b=GameObject.Find("Buildings");
 if(v.buildings.Length!=9)throw new System.Exception("base");
 string[] names={"Engine17","Volunteer","Rescue8"};int[] counts={43,35,50};
 for(int j=0;j<3;j++){
 string id=names[j],dir="Assets/CityKit/Architecture/FireTrio/";
 var root=new GameObject(id);
 var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(dir+id+".fbx"));
 model.transform.SetParent(root.transform,false);
 var rr=model.GetComponentsInChildren<Renderer>();
 var bounds=rr[0].bounds;foreach(var r in rr)bounds.Encapsulate(r.bounds);
 var front=rr.First(r=>r.name==new[]{"RedGate","ShutterLeft","ShutterBay0"}[j]).bounds.center;
 Debug.Log("ASMart "+bounds+" front "+front+" "+rr.Length);
 if(rr.Length!=counts[j]||bounds.size.x<10||bounds.size.x>40)throw new System.Exception("Scale");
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
 station.transform.position=new Vector3(new float[]{48,69,101}[j],0,26.6f);station.transform.rotation=Quaternion.Euler(0,180,0);PrefabUtility.RecordPrefabInstancePropertyModifications(station.transform);
 v.buildings=v.buildings.Where(x=>x).Append(station.GetComponent<LODGroup>()).ToArray();

 }
 var pavement=v.street.GetComponentsInChildren<Transform>(true).First(x=>x.name=="Walkway"&&x.position.z>0);
 var back=Object.Instantiate(pavement,pavement.parent);back.name="Fire Station apron";back.localScale=new Vector3(82,.2f,7);back.position=new Vector3(79,-.1f,33.5f);
 EditorUtility.SetDirty(v);EditorSceneManager.MarkSceneDirty(sc);AssetDatabase.SaveAssets();
 if(!EditorSceneManager.SaveScene(sc))throw new System.Exception("save");
 EditorSceneManager.OpenScene(scene);v=Object.FindFirstObjectByType<ArchitectureViewer>();
 for(int j=0;j<3;j++){
 string id=names[j]; var station=v.buildings[j+9].gameObject;
 var parts=v.buildings[j+9].GetLODs()[0].renderers;
 if(parts.Length!=counts[j]||parts.Any(r=>!r||r.sharedMaterials.Any(m=>!m||m.shader.name!="Standard")))throw new System.Exception("parts");
 Debug.Log("TRIO OK "+id+" "+parts.Length);
 var cam=v.GetComponent<Camera>();var rt=new RenderTexture(960,540,24);cam.targetTexture=rt;cam.aspect=960f/540;v.SelectView(j+10);cam.fieldOfView=34;v.Force(0);cam.ResetWorldToCameraMatrix();cam.ResetProjectionMatrix();cam.Render();cam.Render();RenderTexture.active=rt;var tex=new Texture2D(960,540,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,960,540),0,0);tex.Apply();File.WriteAllBytes("D:/breakToDawn/outputs/FireTrio/"+id+"/Unity.png",tex.EncodeToPNG());cam.targetTexture=null;RenderTexture.active=null;rt.Release();Object.DestroyImmediate(tex);Object.DestroyImmediate(rt);
}}}





