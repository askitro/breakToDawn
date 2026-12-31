using UnityEngine;
namespace Offline3C {
// Edit scene objects in place. No procedural construction runs on entering Play.
public sealed class HordeLayout:MonoBehaviour {
    public OfflineCharacterMotor player;
    public Transform floor,geometry,exit,streetStart;
    public Transform[] platforms;
    public Transform waveFront;
    public BreakPanel gate;
    public Camera sceneCamera;
    [Header("Test settings")]
    [Range(1,4)]public int startArea=2;
    [Range(1,5000)]public int population=256;
    [Range(.1f,1f)]public float layerInterval=.28f;
    [Range(1,8)]public int pressureRequired=3;
    [Range(.5f,.8f)]public float bodyDepth=.62f;
    public bool cityRun;
    public Transform[] streetPacks;
    [Range(3,20)]public float wakeDistance=10;

    public bool allowStacking=true, spectator=true;
    public Vector3 Origin=>transform.position;
    public Vector3 Top(int i){
        var t=platforms[i];
        var b=t.GetComponent<BoxCollider>().bounds;
        return new Vector3(b.center.x,b.max.y,b.min.z+Mathf.Min(1.8f,b.extents.z));
    }
    void OnDrawGizmos(){
        Gizmos.color=new Color(.2f,1,.65f,.65f);
        if(gate)Gizmos.DrawWireCube(gate.transform.position+Vector3.up*1.5f,new Vector3(4,3,.16f));
        if(waveFront)Gizmos.DrawWireCube(waveFront.position,new Vector3(10,.5f,.6f));
        if(streetStart)Gizmos.DrawWireSphere(streetStart.position,.65f);
        if(exit)Gizmos.DrawWireCube(exit.position,new Vector3(exit.lossyScale.x,2,.3f));
        if(cityRun&&streetPacks!=null){
            Gizmos.color=new Color(1,.25f,.1f,.7f);
            foreach(var t in streetPacks)if(t)Gizmos.DrawWireCube(t.position+Vector3.up,new Vector3(3,2,2));
        }
        if(platforms==null)return;
        for(int i=0;i<platforms.Length;i++)if(platforms[i]&&platforms[i].GetComponent<BoxCollider>())Gizmos.DrawWireSphere(Top(i)+Vector3.up,.45f);
    }
}
}
