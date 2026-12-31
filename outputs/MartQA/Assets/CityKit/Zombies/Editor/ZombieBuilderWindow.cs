using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Dawn.City.CityHordeNavigation;

namespace Dawn.City {
    public sealed class ZombieBuilderWindow : EditorWindow {
        int mode, count=20;
        float speed=3.5f, radius=4, spacing=.65f, wake=12;
        int seed=1;
        ZombieSpawnPoint.State state;
        bool preview=true, rings;
        Vector2 scroll;
        CityHordeManager manager;
        CityHordeNavigation nav;
        ZombieSpawnSampler sample;
        ZombieSpawnPoint[] points;
        int signature;
        string warning;
        double lastBake;

        [MenuItem("Tools/Break To Dawn/Zombie Builder")]
        public static void Open() => GetWindow<ZombieBuilderWindow>("Zombie Builder");
        void OnEnable() {
            SceneView.duringSceneGui+=DrawScene;
            Undo.undoRedoPerformed+=Invalidate;
            EditorApplication.hierarchyChanged+=Invalidate;
            Invalidate();
        }
        void OnDisable() {
            SceneView.duringSceneGui-=DrawScene;
            Undo.undoRedoPerformed-=Invalidate;
            EditorApplication.hierarchyChanged-=Invalidate;
            SceneView.RepaintAll();
        }
        void Invalidate() { nav=null; sample=null; Repaint(); SceneView.RepaintAll(); }
        bool Refresh() {
            if(Application.isPlaying) {mode=0; nav=null; return false;}
            if(!manager || manager.gameObject.scene!=SceneManager.GetActiveScene()) {
                manager=FindObjectsByType<CityHordeManager>(FindObjectsSortMode.None)
                    .FirstOrDefault(m=>m.gameObject.scene==SceneManager.GetActiveScene());
                nav=null;
            }
            if(!manager || !manager.road || !manager.player) return false;
            if(nav==null) {
                nav=new CityHordeNavigation(manager.road);
                sample=null;
                lastBake=EditorApplication.timeSinceStartup;
            }
            var all=manager.GetComponentsInChildren<ZombieSpawnPoint>(true);
            var hash=new System.HashCode();
            hash.Add(manager.player.Position);
            foreach(var p in all) {
                hash.Add(p); hash.Add(p.transform.position); hash.Add(p.isActiveAndEnabled);
                hash.Add(p.count); hash.Add(p.seed); hash.Add(p.spacing); hash.Add(p.radius);
            }
            int h=hash.ToHashCode();
            if(sample==null || h!=signature) {
                signature=h;
                points=all;
                sample=new ZombieSpawnSampler(nav,Flat(manager.player.Position),points);
                Repaint();
            }
            return true;
        }
        void OnGUI() {
            if(!Refresh()) {
                EditorGUILayout.HelpBox(Application.isPlaying?"停止播放后可编辑放置点。":"请打开 City1_Art，检查 ZombieSystem 和玩家、路面引用。",MessageType.Info);
                return;
            }
            scroll=EditorGUILayout.BeginScrollView(scroll);
            GUILayout.Label("街面尸群",EditorStyles.boldLabel);
            mode=GUILayout.Toolbar(mode,new[]{"选择","放置僵尸群","放置单只"});
            if(mode!=0) EditorGUILayout.HelpBox("左键点击路面连续放置，Esc 退出。按住 Alt 可调整视角。",MessageType.Info);
            if(!string.IsNullOrEmpty(warning)) EditorGUILayout.HelpBox(warning,MessageType.Warning);
            EditorGUILayout.Space();
            GUILayout.Label("新放置点默认值",EditorStyles.boldLabel);
            using(new EditorGUI.DisabledScope(mode==2)) {
                count=Mathf.Clamp(EditorGUILayout.IntField("僵尸数量",count),1,ZombieSpawnSampler.Limit);
                radius=Mathf.Max(0,EditorGUILayout.FloatField("分布半径 (m)",radius));
                spacing=Mathf.Max(.6f,EditorGUILayout.FloatField("最小间距 (m)",spacing));
            }
            speed=EditorGUILayout.Slider("追击速度 (m/s)",speed,0,15);
            wake=Mathf.Max(0,EditorGUILayout.FloatField("警戒距离 (m)",wake));
            state=(ZombieSpawnPoint.State)EditorGUILayout.EnumPopup("初始状态",state);
            seed=EditorGUILayout.IntField("随机种子",seed);
            EditorGUILayout.Space();
            preview=EditorGUILayout.Toggle("预览出生位置",preview);
            rings=EditorGUILayout.Toggle("显示全部警戒圈",rings);
            if(GUI.changed) SceneView.RepaintAll();
            if(GUILayout.Button("重新检测路面和所有放置点")) {
                Invalidate(); Refresh(); warning=null;
            }
            int total=points.Where(p=>p.isActiveAndEnabled).Sum(p=>p.count);
            GUILayout.Label($"放置点 {points.Length}    可生成 {sample.positions.Count} / {total}    上限 5000",EditorStyles.boldLabel);
            foreach(var p in points) {
                int n=sample.counts[p];
                string text=p.isActiveAndEnabled?$"{n}/{p.count}    {p.speed:0.##} m/s":"已停用";
                if(GUILayout.Button(p.name+"    "+text,EditorStyles.miniButton)) {
                    mode=0;
                    Selection.activeGameObject=p.gameObject;
                    SceneView.lastActiveSceneView?.Frame(new Bounds(p.transform.position,Vector3.one*Mathf.Max(5,p.radius*2.5f)),false);
                }
                if(p.isActiveAndEnabled && n<p.count)
                    EditorGUILayout.HelpBox("空间不足或位置不可达。检查地面高度、障碍、间距、玩家出生区和数量上限。",MessageType.Warning);
            }
            EditorGUILayout.EndScrollView();
        }

        static Color Tint(ZombieSpawnPoint p) => !p.isActiveAndEnabled ? Color.gray :
            p.speed<=2 ? Color.green : p.speed<4.6f ? Color.yellow : new Color(1,.25f,.16f);
        void DrawScene(SceneView view) {
            var e=Event.current;
            if(e.type==EventType.MouseUp && Selection.activeGameObject &&
               !Selection.activeGameObject.GetComponent<ZombieSpawnPoint>() &&
               EditorApplication.timeSinceStartup-lastBake>.3) nav=null;
            if(!Refresh()) return;
            using var scope=new Handles.DrawingScope(Color.white);
            if(e.type==EventType.Repaint) {
                foreach(var p in points) {
                    var pos=p.transform.position+Vector3.up*.07f;
                    Handles.color=new Color(.2f,.65f,1);
                    if(p.count>1) Handles.DrawWireDisc(pos,Vector3.up,p.radius);
                    if(rings || Selection.activeGameObject==p.gameObject) {
                        Handles.color=new Color(1,.5f,.1f);
                        Handles.DrawWireDisc(pos,Vector3.up,p.wakeDistance);
                    }
                    Handles.Label(pos+Vector3.up*2,$"{p.name}  {sample.counts[p]}/{p.count}  {p.speed:0.##} m/s");
                }
                if(preview) for(int i=0;i<sample.positions.Count;i++) {
                    Handles.color=Tint(sample.owners[i]);
                    var pos=nav.World(sample.positions[i]);
                    Handles.DrawLine(pos+Vector3.up*.1f,pos+Vector3.up*1.4f,2);
                    Handles.SphereHandleCap(0,pos+Vector3.up*1.55f,Quaternion.identity,.35f,EventType.Repaint);
                }
            }
            if(mode==0) {
                foreach(var p in points) {
                    Handles.color=Tint(p);
                    var at=p.transform.position+Vector3.up*.2f;
                    float size=HandleUtility.GetHandleSize(at)*.09f;
                    if(Handles.Button(at,Quaternion.identity,size,size,Handles.SphereHandleCap))
                        Selection.activeGameObject=p.gameObject;
                }
                return;
            }
            if(e.type==EventType.KeyDown && e.keyCode==KeyCode.Escape) {
                mode=0;warning=null; e.Use(); Repaint(); return;
            }
            if(e.alt) return;
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
            var ray=HandleUtility.GUIPointToWorldRay(e.mousePosition);
            if(!manager.road.Raycast(ray,out var hit,1000)) return;
            var flat=Flat(hit.point);
            bool valid=nav.Reachable(nav.Cell(flat)) && (flat-Flat(manager.player.Position)).sqrMagnitude>=2.25f;
            if(Physics.Raycast(ray,out var front,hit.distance,~0,QueryTriggerInteraction.Ignore) && front.collider!=manager.road) valid=false;
            if(mode==2) for(int i=0;i<sample.positions.Count && valid;i++)
                valid=(flat-sample.positions[i]).magnitude>=Mathf.Max(spacing,sample.owners[i].spacing);
            Handles.color=valid?Color.green:Color.red;
            Handles.DrawWireDisc(hit.point,Vector3.up,mode==2 ? .3f : radius);
            if(e.type==EventType.MouseMove) view.Repaint();
            if(e.type!=EventType.MouseDown || e.button!=0) return;
            e.Use();
            if(!valid || sample.positions.Count>=ZombieSpawnSampler.Limit) {
                warning="该位置受遮挡、间距不足、靠近出生点或已达到数量上限。"; Repaint(); return;
            }
            warning=null;
            var root=manager.transform.Find("SpawnPoints") ?? manager.transform;
            var go=new GameObject(GameObjectUtility.GetUniqueNameForSibling(root,$"ZP_{points.Length+1:000}"));
            go.transform.SetParent(root);
            go.transform.position=hit.point;
            var point=go.AddComponent<ZombieSpawnPoint>();
            point.count=mode==2?1:count;
            point.speed=speed; point.radius=radius; point.spacing=spacing;
            point.wakeDistance=wake; point.seed=seed; point.state=state;
            Undo.RegisterCreatedObjectUndo(go,"放置僵尸");
            Selection.activeGameObject=go;
            sample=null; Repaint();
        }
    }
}

