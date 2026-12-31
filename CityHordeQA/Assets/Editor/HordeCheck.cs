using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Dawn.City;
using System.Linq;
using static Dawn.City.CityHordeNavigation;
public static class HordeCheck {
 static void Test(bool build){
 var scene=EditorSceneManager.OpenScene("Assets/City1_Art.unity");
 Physics.SyncTransforms();
 var m=Object.FindFirstObjectByType<CityHordeManager>();
 if(build){
 m=new GameObject("ZombieSystem").AddComponent<CityHordeManager>();
 m.player=Object.FindFirstObjectByType<CityWalkthrough>().player;
 m.road=GameObject.Find("Plane").GetComponent<Collider>();
 m.material=AssetDatabase.LoadAssetAtPath<Material>("Assets/CityKit/Library/Palette.mat");
 m.cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
 var root=new GameObject("SpawnPoints").transform;
 root.SetParent(m.transform);
 void Add(string name,float x,float z,int n,float v,float r,float wake) {
 var p=new GameObject(name).AddComponent<ZombieSpawnPoint>();
 p.transform.SetParent(root);
 p.transform.position=new Vector3(x,0,z);
 p.speed=v;p.count=n;p.radius=r;p.wakeDistance=wake;p.seed=root.childCount;
 }
 Add("ZP_001_前街",-.6f,10,8,1.5f,1.65f,8);
 Add("ZP_002_路口",2,-1,25,3.5f,3,10);
 Add("ZP_003_车旁",-3,5,12,5.5f,2,7);
 Add("ZP_004_建筑侧巷",-8,3.8f,20,3.5f,2.7f,9);
 Add("ZP_005_主干道",.3f,-12,60,3.5f,4.6f,15);
 Add("ZP_006_攀爬点",-7.5f,11.5f,15,5.5f,2,6);
 Add("ZP_007_后街",0,29,80,4.8f,5.4f,8);
 Add("ZP_008_远端街道",.5f,-23,30,2.5f,3.4f,13);
 EditorSceneManager.MarkSceneDirty(scene);
 if(!EditorSceneManager.SaveScene(scene)) throw new System.Exception("save");
 }
 if(!m.cube||!m.material||!m.road||!m.player)throw new System.Exception("refs");
 var start=Flat(m.player.Position);
 var sw=System.Diagnostics.Stopwatch.StartNew();
 m.Rebuild();
 Debug.Log("BAKE "+sw.ElapsedMilliseconds+"ms");
 var points=m.GetComponentsInChildren<ZombieSpawnPoint>();
 var nav=new CityHordeNavigation(m.road);
 var s=new ZombieSpawnSampler(nav,start,points);
 foreach(var pair in s.counts)Debug.Log("PACK "+pair.Key.name+" "+pair.Value+"/"+pair.Key.count);
 if(m.Count!=250)throw new System.Exception("count "+m.Count);
 sw.Restart();
 for(int j=0;j<360;j++){
 var target=j<90 ? start : start-Vector2.up*((j-90)*.15f);
 m.Simulate(target);
 if(j%60==0) Debug.Log("STEP "+j+" "+m.AwakeCount+" "+m.Position(0));
 for(int i=0;i<m.Count;i++) if(!nav.Reachable(nav.Cell(m.Position(i))))throw new System.Exception("wall");
 }
 Debug.Log("RUN "+sw.ElapsedMilliseconds+"ms");
 m.ResetHorde();
 for(int i=0;i<m.Count;i++) if(m.Position(i)!=s.positions[i])throw new System.Exception("reset");
 foreach(var p in points)p.enabled=false;
 var a=points[0];a.enabled=true;a.count=1;a.state=ZombieSpawnPoint.State.直接追击;
 foreach(float speed in new float[]{0,1.5f,5.5f}){
 a.speed=speed;m.ResetHorde();
 var before=m.Position(0);
 for(int j=0;j<15;j++)m.Simulate(start);
 float d=(m.Position(0)-before).magnitude;
 Debug.Log("SPEED "+speed+" moved "+d);
 if(Mathf.Abs(d-speed*.5f)>.25f)throw new System.Exception("speed");
 }
 a.transform.position=new Vector3(0,0,5);m.ResetHorde();
 if(m.Count!=0)throw new System.Exception("car");
 a.transform.position=new Vector3(8,0,14);m.ResetHorde();
 if(m.Count!=0)throw new System.Exception("building");
 a.transform.position=new Vector3(0,0,10);a.count=6;a.radius=0;m.ResetHorde();
 if(m.Count!=1)throw new System.Exception("overlap");
 var window=ScriptableObject.CreateInstance<ZombieBuilderWindow>();
 bool ok=(bool)typeof(ZombieBuilderWindow).GetMethod("Refresh",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(window,null);
 if(!ok)throw new System.Exception("preview");
 Object.DestroyImmediate(window);
 Debug.Log("PASS");
 }
 public static void Build()=>Test(true);
 public static void Verify()=>Test(false);
}


