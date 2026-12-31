using UnityEditor;
using UnityEngine;
using System.IO;
using System.Linq;
using System.Collections.Generic;
namespace Dawn.City {
public static class CityBake {
    [System.Serializable] class Pack {public string[] palette=null;public Item[] models=null;}
    [System.Serializable] class Item {public string name=null;public float[] size=null,points=null;public int[] colors=null;}
    const string root="Assets/CityKit/Library/";
    static T Get<T>(string path,System.Func<T> make) where T:Object{
        var value=AssetDatabase.LoadAssetAtPath<T>(root+path);
        if(value)return value;
        value=make();AssetDatabase.CreateAsset(value,root+path);return value;
    }
    [MenuItem("Tools/Break To Dawn/Import Blender CityKit JSON")]
    static void Pick(){
        string f=EditorUtility.OpenFilePanel("Choose library.json","","json");
        if(f!=""&&EditorUtility.DisplayDialog("City Kit","将更新 CityKit/Library 下同名网格、预制件与调色板。","导入","取消"))Import(f);
    }
    public static void Import(string file){
        var data=JsonUtility.FromJson<Pack>(File.ReadAllText(file));
        if(data==null||data.models==null||data.palette==null||data.palette.Length>64)throw new InvalidDataException("Invalid CityKit library");
        if(!AssetDatabase.IsValidFolder("Assets/CityKit/Library"))AssetDatabase.CreateFolder("Assets/CityKit","Library");
        var tex=Get("Paint.asset",()=>new Texture2D(64,1,TextureFormat.RGBA32,false));
        tex.filterMode=FilterMode.Point;tex.wrapMode=TextureWrapMode.Clamp;
        for(int i=0;i<data.palette.Length;i++){
            ColorUtility.TryParseHtmlString("#"+data.palette[i],out var c);tex.SetPixel(i,0,c);
        }
        tex.Apply();EditorUtility.SetDirty(tex);
        var mat=Get("Palette.mat",()=>new Material(Shader.Find("Standard")));
        mat.mainTexture=tex;mat.color=Color.white;mat.SetFloat("_Glossiness",.095f);mat.enableInstancing=true;EditorUtility.SetDirty(mat);
        var lib=Get("Kit.asset",()=>ScriptableObject.CreateInstance<CityLibrary>());
        var list=new List<CityLibrary.Part>();
        foreach(var item in data.models){
            if(!System.Text.RegularExpressions.Regex.IsMatch(item.name,@"^[a-zA-Z0-9_]+$"))throw new InvalidDataException();
            var mesh=Get(item.name+".asset",()=>new Mesh());
            mesh.Clear();mesh.name=item.name;
            int count=item.colors.Length;
            var p=new Vector3[count];var uv=new Vector2[count];
            for(int i=0;i<count;i++){
                p[i]=new(item.points[3*i],item.points[3*i+1],item.points[3*i+2]);
                uv[i]=new((item.colors[i]+.5f)/64,.5f);
            }
            mesh.indexFormat=count>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.vertices=p;mesh.uv=uv;mesh.triangles=Enumerable.Range(0,count).ToArray();
            mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
            var g=new GameObject(item.name);
            g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;
            var prefab=PrefabUtility.SaveAsPrefabAsset(g,root+item.name+".prefab");
            Object.DestroyImmediate(g);
            list.Add(new CityLibrary.Part{id=item.name,prefab=prefab,size=new Vector3(item.size[0],item.size[1],item.size[2])});
        }
        var sky=list.Find(x=>x.id=="Backdrop");
        var road=list.Find(x=>x.id=="City1Road");
        if(sky!=null&&road!=null){
            string path=AssetDatabase.GetAssetPath(road.prefab);
            var editable=PrefabUtility.LoadPrefabContents(path);
            try{
                var child=(GameObject)PrefabUtility.InstantiatePrefab(sky.prefab,editable.transform);
                child.transform.localPosition=Vector3.zero;
                road.prefab=PrefabUtility.SaveAsPrefabAsset(editable,path);
            }finally{PrefabUtility.UnloadPrefabContents(editable);}
            list.Remove(sky);
        }
        lib.parts=list.ToArray();EditorUtility.SetDirty(lib);AssetDatabase.SaveAssets();
        Debug.Log("CITY baked "+list.Count+" prefabs");
    }
}
}
