using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using System.Collections.Generic;
namespace Dawn.City {
public sealed class CityPainter:EditorWindow {
    const string kitPath="Assets/CityKit/Library/Kit.asset";
    public static CityLibrary Kit=>AssetDatabase.LoadAssetAtPath<CityLibrary>(kitPath);
    int index,angle;
    bool road;
    Vector2 scroll;
    [MenuItem("Tools/Break To Dawn/City Builder")]
    public static void Open(){GetWindow<CityPainter>("City Builder").minSize=new Vector2(310,365);}
    public static GameObject Host(GameObject obj){
        if(!obj||EditorUtility.IsPersistent(obj)||!obj.scene.IsValid()||!obj.scene.isLoaded)return null;
        var owner=obj.GetComponentInParent<CitySkin>();
        if(owner)return owner.gameObject;
        return obj.TryGetComponent<MeshRenderer>(out _)&&obj.TryGetComponent<MeshFilter>(out var mf)&&mf.sharedMesh?obj:null;
    }
    bool wire;
    void OnEnable(){OnSelectionChange();SceneView.duringSceneGui+=DrawBounds;}
    void OnDisable(){SceneView.duringSceneGui-=DrawBounds;SceneView.RepaintAll();}
    void DrawBounds(SceneView view){
        if(!wire)return;
        foreach(var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        foreach(var s in root.GetComponentsInChildren<CitySkin>()){
            var mesh=s.GetComponent<MeshFilter>();
            if(!mesh||!mesh.sharedMesh)continue;
            var b=mesh.sharedMesh.bounds;
            using(new Handles.DrawingScope(new Color(0,1,.85f,.85f),s.transform.localToWorldMatrix))
                Handles.DrawWireCube(b.center,b.size);
        }
    }
    void OnSelectionChange(){
        var h=Host(Selection.activeGameObject);
        if(h&&Kit&&Kit.parts!=null&&h.TryGetComponent<CitySkin>(out var skin)){
            index=Mathf.Max(0,System.Array.FindIndex(Kit.parts,x=>x.id==skin.model));angle=skin.yaw;road=skin.clipAtRoad;
        }
        Repaint();
    }
    static readonly string[] turns={"正向 +Z","右转 90°","反向 180°","左转 90°"};
    static readonly Dictionary<string,string> names=new(){
      {"SUV","蓝色 SUV"},{"Pickup","红色皮卡"},{"Rescue","救护车"},{"BoxTruck","厢式货车"},
      {"Condenser","空调检修架"},{"SteelCanopy","条纹雨棚"},{"Landing","消防梯平台"},{"SteelFlight","斜梯"},
      {"Barrier","隔离墩"},{"ServiceDoor","红色消防门"},{"Pipe","立管"},{"Deli","街角熟食店"},
      {"Coffee","咖啡店"},{"Workshop","维修铺"},{"Loft","公寓上层"},{"Offices","玻璃办公楼"},{"Residence","红砖公寓"},{"City1Road","City1 专用街面"}
    };
    static string Label(CityLibrary.Part m)=>names.TryGetValue(m.id,out var title)?title+"    /    "+m.id:m.id;
    public static void Display(CitySkin s,bool art){
        if(!s||!s.visual)return;
        var r=s.GetComponent<MeshRenderer>();
        Undo.RecordObject(r,"Change blockout view");r.enabled=!art&&s.originalVisible;
        Undo.RecordObject(s.visual,"Change model view");s.visual.SetActive(art);
        PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        PrefabUtility.RecordPrefabInstancePropertyModifications(s.visual);
        EditorSceneManager.MarkSceneDirty(s.gameObject.scene);
    }
    public static void Restore(CitySkin s){
        if(!s)return;
        if(s.visual)Undo.DestroyObjectImmediate(s.visual);
        var r=s.GetComponent<MeshRenderer>();
        Undo.RecordObject(r,"Restore renderer");r.enabled=s.originalVisible;
        PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        Undo.DestroyObjectImmediate(s);
    }
    public static void Apply(GameObject host,CityLibrary.Part part,int turn,bool ground){
        if(!host||!part.prefab)return;
        var renderer=host.GetComponent<MeshRenderer>();
        var bounds=host.GetComponent<MeshFilter>().sharedMesh.bounds;
        Vector3 size=bounds.size,basePoint=bounds.center-Vector3.up*size.y*.5f;
        if(size.x<.001f||size.z<.001f||size.y<.001f&&part.size.y>0){Debug.LogWarning("需要有体积的白盒。",host);return;}
        var tr=host.transform;
        if(ground&&Vector3.Dot(tr.up,Vector3.up)>.999f&&tr.lossyScale.y>0){
            float bury=-tr.TransformPoint(basePoint).y/tr.lossyScale.y;
            if(bury>0&&bury<size.y){size.y-=bury;basePoint.y+=bury;}
        }
        if(!host.TryGetComponent<CitySkin>(out var s)){
            s=Undo.AddComponent<CitySkin>(host);
            s.originalVisible=renderer.enabled;
        }

        if(s.visual)Undo.DestroyObjectImmediate(s.visual);
        var g=(GameObject)PrefabUtility.InstantiatePrefab(part.prefab,tr);
        Undo.RegisterCreatedObjectUndo(g,"Create city visual");
        Undo.RegisterCompleteObjectUndo(s,"Fit city module");
        Undo.RecordObject(g.transform,"Fit transform");
        s.visual=g;s.model=part.id;s.yaw=turn;s.clipAtRoad=ground;
        if(turn%2!=0)size=new Vector3(size.z,size.y,size.x);
        g.transform.localPosition=basePoint;
        g.transform.localRotation=Quaternion.Euler(0,turn*90,0);
        g.transform.localScale=new Vector3(size.x/part.size.x,part.size.y==0?1f/Mathf.Max(.001f,Mathf.Abs(tr.lossyScale.y)):size.y/part.size.y,size.z/part.size.z);
        PrefabUtility.RecordPrefabInstancePropertyModifications(g.transform);EditorUtility.SetDirty(s);
        Display(s,true);
    }
    public static void Group(System.Action work){
        Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("City Builder");
        try{work();}finally{Undo.CollapseUndoOperations(group);SceneView.RepaintAll();}
    }
    void OnGUI(){
        var library=Kit;
        if(!library||library.parts==null||library.parts.Length==0){EditorGUILayout.HelpBox("未找到模型库，请导入 library.json。",MessageType.Info);return;}
        var parts=library.parts;
        var selection=Selection.gameObjects.Select(Host).Where(h=>h).Distinct().ToArray();
        var skins=selection.Select(h=>h.GetComponent<CitySkin>()).Where(s=>s).ToArray();
        scroll=EditorGUILayout.BeginScrollView(scroll);
        GUILayout.Label("CITY  /  01     ·     白盒换装",EditorStyles.boldLabel);
        EditorGUILayout.LabelField("可用对象 "+selection.Length+"    已换装 "+skins.Length);
        index=EditorGUILayout.Popup("模型",Mathf.Clamp(index,0,parts.Length-1),parts.Select(Label).ToArray());
        var current=parts[index];
        angle=EditorGUILayout.Popup("局部旋转",angle,turns);
        road=EditorGUILayout.Toggle("车辆贴地 (Y = 0)",road);
        var preview=AssetPreview.GetAssetPreview(current.prefab);
        if(preview)GUILayout.Label(preview,GUILayout.Height(106));
        else if(AssetPreview.IsLoadingAssetPreview(current.prefab.GetInstanceID()))Repaint();
        if(selection.Length==1)EditorGUILayout.LabelField("白盒局部轴尺寸 (m)",Vector3.Scale(selection[0].GetComponent<MeshFilter>().sharedMesh.bounds.size,selection[0].transform.lossyScale).ToString("F2"));
        EditorGUILayout.HelpBox("选择场景白盒或其外观子节点。按白盒局部 XYZ 适配，保留原碰撞。车辆长度沿 X，门与空调正面朝 +Z。",MessageType.None);
        using(new EditorGUI.DisabledScope(selection.Length==0)){
            if(GUILayout.Button("应用到选中白盒",GUILayout.Height(30)))Group(()=>{foreach(var h in selection)Apply(h,current,angle,road);});
        }
        using(new EditorGUI.DisabledScope(skins.Length==0)){
            if(GUILayout.Button("按各自模型重新适配"))Group(()=>{foreach(var s in skins){var m=parts.FirstOrDefault(x=>x.id==s.model);if(m!=null)Apply(s.gameObject,m,s.yaw,s.clipAtRoad);}});
            if(GUILayout.Button("移除选中外观，恢复原白盒"))Group(()=>{foreach(var s in skins)Restore(s);});
        }
        EditorGUILayout.Space();GUILayout.Label("当前活动场景",EditorStyles.boldLabel);
        GUILayout.BeginHorizontal();
        foreach(bool art in new[]{false,true})if(GUILayout.Button(art?"美术模式":"白盒模式"))Group(()=>{
            foreach(var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                foreach(var s in root.GetComponentsInChildren<CitySkin>(true))Display(s,art);
        });
        GUILayout.EndHorizontal();
        EditorGUI.BeginChangeCheck();
        wire=EditorGUILayout.ToggleLeft("Scene 视图叠加原白盒边界",wire);
        if(EditorGUI.EndChangeCheck())SceneView.RepaintAll();
        if(GUILayout.Button("选中模型预制件"))EditorGUIUtility.PingObject(current.prefab);
        EditorGUILayout.EndScrollView();
    }
}
[CustomEditor(typeof(CitySkin))]
class SkinInspector:Editor{
 public override void OnInspectorGUI(){
    var s=(CitySkin)target;
    EditorGUILayout.LabelField("City Kit",s.model);
    if(GUILayout.Button("打开 City Builder"))CityPainter.Open();
    if(s.visual&&GUILayout.Button(s.visual.activeSelf?"显示白盒":"显示美术"))CityPainter.Group(()=>CityPainter.Display(s,!s.visual.activeSelf));
    if(GUILayout.Button("恢复原始白盒"))CityPainter.Group(()=>CityPainter.Restore(s));
 }
}
}
