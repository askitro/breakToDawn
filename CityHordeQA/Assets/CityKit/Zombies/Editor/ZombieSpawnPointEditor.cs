using UnityEditor;
using UnityEngine;

namespace Dawn.City {
    [CustomEditor(typeof(ZombieSpawnPoint)), CanEditMultipleObjects]
    public sealed class ZombieSpawnPointEditor : Editor {
        public override void OnInspectorGUI() {
            if(DrawDefaultInspector()) SceneView.RepaintAll();
            var p=(ZombieSpawnPoint)target;
            if(!p.GetComponentInParent<CityHordeManager>())
                EditorGUILayout.HelpBox("放置点需要位于 ZombieSystem 下。",MessageType.Warning);
            if(Application.isPlaying)
                EditorGUILayout.HelpBox("按 R 重生成以应用数量和位置变化。退出播放后修改会丢失。",MessageType.Info);
            else if(GUILayout.Button("打开 Zombie Builder")) ZombieBuilderWindow.Open();
        }
        void OnSceneGUI() {
            if(Application.isPlaying || targets.Length!=1) return;
            var p=(ZombieSpawnPoint)target;
            var center=p.transform.position+Vector3.up*.06f;
            if(p.count>1) p.radius=Edit(p,"分布半径",center,Vector3.right,p.radius,Color.cyan);
            p.wakeDistance=Edit(p,"警戒距离",center,Vector3.forward,p.wakeDistance,new Color(1,.5f,.1f));
        }
        static float Edit(ZombieSpawnPoint p,string label,Vector3 c,Vector3 dir,float r,Color color) {
            using var scope=new Handles.DrawingScope(color);
            var at=c+dir*r;
            Handles.DrawWireDisc(c,Vector3.up,r);
            Handles.Label(at+Vector3.up*.3f,$"{label} {r:0.0} m");
            EditorGUI.BeginChangeCheck();
            var end=Handles.Slider(at,dir,HandleUtility.GetHandleSize(at)*.1f,Handles.CubeHandleCap,.1f);
            if(!EditorGUI.EndChangeCheck()) return r;
            Undo.RecordObject(p,label);
            EditorUtility.SetDirty(p);
            return Mathf.Max(0,Vector3.Dot(end-c,dir));
        }
    }
}
