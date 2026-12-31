using UnityEngine;

namespace Offline3C {
public sealed partial class OfflineCharacterMotor {
    [Header("Player visuals")]
    public bool usePip=true;
    void AttachPip(){
        if(!usePip)return;
        var prefab=Resources.Load<PipDriver>("Pip3C");
        if(!prefab)return;
        var legacy=GetComponentsInChildren<Renderer>(true);
        var driver=Instantiate(prefab,transform);
        driver.Bind(this,legacy);
    }
    public bool Overview { get; set; }
    internal bool Gripping=>mode!=Mode.Free;
    internal bool Mantling=>mode==Mode.Up;
    internal float ClimbTime=>timer;
    internal Quaternion GripRotation=>facing;
    internal Vector3 Lip=>edge;
    internal Vector3 GripPin(int i)=>pins[i]+Vector3.up*HandLift(i);
    internal float GripBlend=>mode==Mode.Catch?Mathf.SmoothStep(0,1,timer/.14f):mode==Mode.Up?1-Mathf.SmoothStep(0,1,(timer-.13f)/.16f):Hanging?1:0;
    internal float AttackTime=>duration-punch;
    internal float StoredPower=>power;
    internal bool Winding=>charging;

}
}
