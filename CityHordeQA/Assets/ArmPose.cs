using UnityEngine;
namespace Offline3C {
public sealed partial class OfflineCharacterMotor {
    [Header("Punch / stamina")]
    [Min(0)] public float lightCost=5f, heavyCost=15f;
    float denied;
    public bool PunchDenied=>denied>0;
    public float PunchCost=>charge>=heavyThreshold?heavyCost:lightCost;
    [Header("Punch / seconds")]
    [Range(.18f,.65f)]public float heavyThreshold=.35f;
    [Range(.7f,1.4f)]public float fullCharge=.85f;
    float charge,duration,power;
    bool charging;
    int nextSide=1;
    public bool Heavy{get;private set;}
    public int StrikeSide{get;private set;}
    public float Charge=>charging?Mathf.Clamp01(charge/fullCharge):0;
    public float ContactError{get;private set;}
    readonly Transform[] palms=new Transform[2];
    const float upper=.32f,lower=.30f;
    void InitArms(){
        for(int i=0;i<2;i++){
            var glove=bodies[7+i].transform.GetChild(0);
            // Share the glove mesh. No additional physical shapes.
            var obj=new GameObject(i==0?"Palm L":"Palm R");
            obj.AddComponent<MeshFilter>().sharedMesh=glove.GetComponent<MeshFilter>().sharedMesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=glove.GetComponent<MeshRenderer>().sharedMaterial;
            palms[i]=obj.transform;
            palms[i].SetParent(transform,false);
            palms[i].localScale=new Vector3(.183f,.157f,.192f);
        }
    }
    [System.NonSerialized]public Camera eyes;
    [System.NonSerialized]public OfflineCharacterTestBootstrap view;
    [Min(.1f)]public float punchReach=1.14f;
    public float impactFlash{get;private set;}
    public string feedback{get;private set;}
    bool contactPending;
    public void AtWall(bool heavy=false){
        var panel=BreakPanel.Station(heavy);
        if(!panel)return;
        ResetBody(panel.transform.TransformPoint(0,1.02f,-.80f-panel.Depth*.5f));
        panel.Restore();
        SetViewAngles(new Vector2(panel.transform.eulerAngles.y,-32));
        impactFlash=0;
    }
    public bool AimWall(out BreakPanel wall,out RaycastHit hit){
        wall=null;
        if(view&&view.LookingBack){hit=default;return false;}
        var dir=Quaternion.Euler(-lookAngles.y,lookAngles.x,0)*Vector3.forward;
        var origin=HeadPosition;
        if(eyes&&view&&!view.observer&&(!view.chase||view.chase.Mode==0)){
            dir=eyes.transform.forward;origin=eyes.transform.position;
        }
        if(!Physics.Raycast(origin,dir,out hit,punchReach,1,QueryTriggerInteraction.Ignore))return false;
        if(!hit.collider.TryGetComponent(out wall))return false;
        var line=hit.point-HeadPosition;
        if(line.magnitude>punchReach)return false;
        return Physics.Raycast(HeadPosition,line,out var first,line.magnitude+.01f,1,QueryTriggerInteraction.Ignore)
            &&first.collider.gameObject==wall.gameObject;
    }
    void Impact(){
        if(view&&view.chase&&view.chase.Live&&!view.LookingBack){
            int pushed=view.chase.Push(Heavy);
            if(pushed>0){feedback="PUSH  "+pushed;impactFlash=.36f;return;}
        }
        if(!AimWall(out var panel,out var hit))return;
        int before=panel.Removed;
        panel.Strike(hit.point,(hit.point-HeadPosition).normalized,Heavy,power);
        feedback=(panel.Removed>before?"BREACH  +"+(panel.Removed-before):"DENT   /   Hit again")+(panel.thick?"    N reset":"    B reset");
        impactFlash=.36f;
    }
    void CancelPunch(){contactPending=false;denied=0;charging=Heavy=false;punch=charge=0;}
    public void BeginCharge(){
        if(limp||mode!=Mode.Free||Punching||charging)return;
        denied=0;charging=true;charge=0;
    }
    public void ReleaseCharge(){
        if(!charging)return;
        charging=false;
        float cost=PunchCost;
        if(energy<cost){denied=.6f;Heavy=false;charge=0;return;}
        if(cost>0)Spend(cost);
        Heavy=charge>=heavyThreshold;
        power=Mathf.Clamp01(charge/fullCharge);
        StrikeSide=Heavy?1:nextSide;
        if(!Heavy)nextSide=1-nextSide;
        contactPending=true;
        punch=duration=Heavy?.53f:.34f;
    }
    void TickPunch(float dt){
        denied=Mathf.Max(0,denied-dt);
        if(charging)charge=Mathf.Min(fullCharge,charge+dt);
        punch=Mathf.Max(0,punch-dt);
        impactFlash=Mathf.Max(0,impactFlash-dt);
        if(contactPending&&duration-punch>=(Heavy?.14f:.13f)){
            contactPending=false;
            Impact();
        }
    }
    static void Bone(Transform mesh,Vector3 a,Vector3 b,float width,float length){
        mesh.SetPositionAndRotation((a+b)*.5f,Quaternion.FromToRotation(Vector3.down,b-a));
        mesh.localScale=new Vector3(width,length,width);
    }
    // Fixed lengths, analytic elbow intersection, a separate pole for each arm.
    static Vector3 Solve(Vector3 shoulder,ref Vector3 wrist,Vector3 pole){
        var v=wrist-shoulder;
        float d=Mathf.Clamp(v.magnitude,Mathf.Abs(upper-lower)+.001f,upper+lower-.001f);
        var axis=v.sqrMagnitude<1e-7f?Vector3.down:v.normalized;
        wrist=shoulder+d*axis;
        float x=(d*d+upper*upper-lower*lower)/(2*d);
        var bend=Vector3.ProjectOnPlane(pole,axis);
        if(bend.sqrMagnitude<.0001f)bend=Vector3.Cross(axis,Vector3.right);
        return shoulder+axis*x+bend.normalized*Mathf.Sqrt(Mathf.Max(0,upper*upper-x*x));
    }
    void LateUpdate(){
        if(!ready)return;
        ContactError=0;
        for(int i=0;i<2;i++)PoseArm(i);
    }
    void PoseArm(int i){
        int sign=i*2-1;
        Transform arm=bodies[i+3].transform, fore=bodies[i+7].transform;
        var upperMesh=arm.GetChild(0);
        var lowerMesh=fore.GetChild(0);
        var shoulder=arm.position+arm.up*.16f;
        var wrist=fore.position-fore.up*.15f;
        var baseRot=Quaternion.LookRotation(-fore.up,fore.forward);
        var palmRot=baseRot;
        var bend=arm.position-arm.up*.16f-shoulder;
        var toward=Quaternion.Euler(-lookAngles.y,lookAngles.x,0);
        Vector3 pin=default;
        if(mode!=Mode.Free){
            float weight=mode==Mode.Catch?Mathf.SmoothStep(0,1,timer/.14f):
                mode==Mode.Up?1-Mathf.SmoothStep(0,1,(timer-.13f)/.16f):1;
            pin=pins[i]+Vector3.up*(.075f+HandLift(i))-normal*.045f;
            palmRot=Quaternion.Slerp(baseRot,facing*Quaternion.Euler(5,0,0),weight);
            var target=pin-palmRot*Vector3.forward*.095f;
            var diff=target-shoulder;
            shoulder+=weight*diff.normalized*Mathf.Clamp(diff.magnitude-.60f,0,.13f);
            wrist=Vector3.Lerp(wrist,target,weight);
            bend=Vector3.Lerp(bend,facing*new Vector3(sign*.55f,-.95f,-.52f),weight);
        }else if((Punching&&i==StrikeSide)||(charging&&i==1)){
            float t=duration-punch;
            float hit=charging?0:Mathf.SmoothStep(0,1,(t-(Heavy?0:.025f))/(Heavy?.14f:.105f))*
                (1-Mathf.SmoothStep(0,1,(t-(Heavy?.22f:.16f))/(Heavy?.31f:.18f)));
            float pull=charging?Charge:Heavy?power*(1-hit):0;
            float mix=charging?Mathf.SmoothStep(0,1,charge/.18f):
                (Heavy?1:Mathf.SmoothStep(0,1,t/.055f))*Mathf.SmoothStep(0,1,punch/.12f);
            var wind=new Vector3(sign*(.29f+.10f*pull),-.24f+.10f*pull,.29f-.14f*pull);
            var tip=new Vector3(sign*.075f,-.07f,.78f);
            shoulder+=toward*new Vector3(-sign*.08f,.06f,Heavy?.14f:.08f)*hit;
            wrist=Vector3.Lerp(wrist,HeadPosition+toward*Vector3.Lerp(wind,tip,hit),mix);
            palmRot=Quaternion.Slerp(baseRot,toward*Quaternion.Euler(0,0,sign*(15-30*hit)),mix);
            bend=Vector3.Lerp(bend,toward*new Vector3(sign*.65f,-1,-.24f),mix);
        }
        var elbow=Solve(shoulder,ref wrist,bend);
        Bone(upperMesh,shoulder,elbow,.15f,upper);
        Bone(lowerMesh,elbow,wrist,.143f,lower);
        palms[i].SetPositionAndRotation(wrist+palmRot*Vector3.forward*.095f,palmRot);
        if(Hanging)ContactError=Mathf.Max(ContactError,Vector3.Distance(palms[i].position,pin));
    }
}
}





