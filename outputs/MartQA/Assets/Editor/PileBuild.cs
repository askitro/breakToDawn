using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Offline3C;
public static class PileBuild {
    public static void Verify(){
        EditorApplication.delayCall+=()=>{
            EditorSceneManager.OpenScene("Assets/HordeLab.unity");SessionState.SetBool("pileProbe",true);
            EditorApplication.delayCall+=EditorApplication.EnterPlaymode;
        };
    }
    [InitializeOnLoadMethod]static void Hook(){EditorApplication.playModeStateChanged+=s=>{
        if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("pileProbe",false)){
            SessionState.SetBool("pileProbe",false);new GameObject("QA").AddComponent<PileProbe>();
        }
    };}
}

