using UnityEngine;
using PipLab;
using System.Linq;
using static UnityEngine.Mathf;
namespace Offline3C {
[DefaultExecutionOrder(100)]
public sealed class PipDriver : MonoBehaviour {
    public AnimationClip[] clips;
    public Mesh armsOnly;
    public Move Current {get;private set;}
    public bool FirstPerson {get;private set;}
    public float WristError {get;private set;}
    OfflineCharacterMotor m;
    Renderer[] legacy;
    SkinnedMeshRenderer skin;
    Mesh full;
    GameObject rig;
    Transform root,head;
    Transform[] bones;
    Quaternion[] bind,previous,legs;
    Vector3[] oldPos,oldScale;
    int[] lower;
    readonly Transform[] upper=new Transform[2],fore=new Transform[2],hand=new Transform[2];
    readonly Quaternion[] neutral=new Quaternion[2];
    float gait,idle,land=1,transition;
    readonly Transform[] thumb=new Transform[2];
    bool airborne,initialized;
    Move last;
    Transform Bone(string n)=>System.Array.Find(bones,t=>t.name==n);
    public void Bind(OfflineCharacterMotor motor,Renderer[] old){
        m=motor;legacy=old;
        var animator=GetComponentInChildren<Animator>();animator.enabled=false;rig=animator.gameObject;
        skin=GetComponentInChildren<SkinnedMeshRenderer>();full=skin.sharedMesh;skin.updateWhenOffscreen=true;
        bones=skin.bones;root=Bone("Root");head=Bone("Head");
        bind=bones.Select(t=>Quaternion.Inverse(transform.rotation)*t.rotation).ToArray();
        lower=Enumerable.Range(0,bones.Length).Where(i=>bones[i].name.StartsWith("Thigh")||bones[i].name.StartsWith("Shin")||bones[i].name.StartsWith("Foot")).ToArray();
        legs=new Quaternion[bones.Length];previous=new Quaternion[bones.Length];oldPos=new Vector3[bones.Length];oldScale=new Vector3[bones.Length];
        for(int i=0;i<2;i++){
            string side=i==0?".L":".R";thumb[i]=Bone("Thumb"+side);upper[i]=Bone("UpperArm"+side);fore[i]=Bone("Forearm"+side);hand[i]=Bone("Hand"+side);
            neutral[i]=Quaternion.AngleAxis(i==0?90:-90,Vector3.up)*Quaternion.Inverse(transform.rotation)*hand[i].rotation;
        }
        foreach(var r in legacy)r.forceRenderingOff=true;
    }
    void OnDisable(){if(legacy!=null)foreach(var r in legacy)if(r)r.forceRenderingOff=false;if(skin)skin.enabled=false;}
    void OnEnable(){if(legacy!=null)foreach(var r in legacy)if(r)r.forceRenderingOff=true;if(skin)skin.enabled=true;}
    void Play(Move action,float t){
        var clip=clips[(int)action];clip.SampleAnimation(rig,Clamp01(t)*clip.length);
    }
    static float Ramp(float t,float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
    void LateUpdate(){
        if(!m||!m.ready)return;
        var view=m.view;
        bool fp=view?!view.observer&&!(view.chase&&view.chase.Live&&view.chase.Mode!=0):m.eyes&&!m.Overview;
        if(!initialized||fp!=FirstPerson){
            FirstPerson=fp;skin.sharedMesh=fp?armsOnly:full;
            skin.localBounds=new Bounds(Vector3.up,Vector3.one*5);
        }
        skin.enabled=!(fp&&((view&&view.LookingBack)||m.limp));
        float dt=Time.deltaTime;
        var up=Vector3.up;
        var yaw=Quaternion.Euler(0,m.lookAngles.x,0);
        var floor=m.Position-up*.975f;
        var vel=Vector3.ProjectOnPlane(m.velocity,up);
        float v=vel.magnitude;
        bool grip=m.Gripping;
        if(grip){
            yaw=m.GripRotation;
            // Match the mascot's shoulder height to the ledge, even at a low catch.
            float settle=m.Mantling?1-Ramp(m.ClimbTime,0,.32f):m.GripBlend;
            floor.y=Lerp(floor.y,m.Lip.y-.96f,settle);
        }
        transform.SetPositionAndRotation(floor,yaw);
        WristError=0;
        if(m.limp){
            airborne=false;land=1;Current=Move.Idle;
            Play(Move.Idle,0);Ragdoll();initialized=false;return;
        }
        bool off=!grip&&(!m.grounded||m.jumping);
        if(airborne&&!off&&!grip)land=0;
        if(last==Move.Climb&&!grip&&Abs(m.velocity.y)<1.5f)off=false;
        if(grip)land=1;
        airborne=off;land+=dt;
        idle=Repeat(idle+dt/3.6f,1);
        var walk=v<.18f?Move.Idle:v<m.speed*.63f?Move.Walk:m.sprinting&&v>m.speed*.93f?Move.Sprint:Move.Run;
        float step=walk==Move.Walk?1.85f:walk==Move.Run?3.12f:3.75f;
        if(!off&&!grip)gait=Repeat(gait+dt*v/step*(Vector3.Dot(vel,transform.forward)<-.15f?-1:1),1);
        Current=walk;
        float t=walk==Move.Idle?idle:gait;
        if(off||land<.34f){
            Current=Move.Jump;
            t=off?Lerp(.19f,.71f,InverseLerp(m.jumpSpeed,-m.jumpSpeed,m.velocity.y)):Lerp(.72f,1,land/.34f);
        }
        if(grip){
            Current=m.Mantling?Move.Climb:Move.Hang;
            t=m.Mantling?Lerp(.16f,.6f,Clamp01(m.ClimbTime/.32f))+.4f*Clamp01((m.ClimbTime-.32f)/.24f):Repeat(Time.time/2.4f,1);
        }
        Play(Current,t);
        Vector3 basePos=root.localPosition,baseScale=root.localScale;
        // Only the motor moves the body through the world.
        if(grip||off||land<.34f)basePos=Vector3.zero;
        if(!grip&&(m.Punching||m.Winding)){
            foreach(int k in lower)legs[k]=bones[k].localRotation;
            float elapsed=m.AttackTime;
            if(m.Winding||m.Heavy){
                Current=Move.Heavy;
                t=m.Winding?.54f*m.Charge:elapsed<.14f?Lerp(.54f,.65f,elapsed/.14f):Lerp(.65f,1,(elapsed-.14f)/.39f);
            }else{
                Current=Move.Combo;
                bool right=m.StrikeSide==1;
                t=elapsed<.13f?Lerp(right?.55f:.07f,right?.67f:.185f,elapsed/.13f):Lerp(right?.67f:.185f,right?.9f:.39f,(elapsed-.13f)/.21f);
            }
            Play(Current,t);
            foreach(int k in lower)bones[k].localRotation=legs[k];
            if(off)root.localScale=baseScale;
        }
        root.localPosition=basePos;
        // Preserve continuity at state boundaries without delaying hit frames.
        if(Current!=last)transition=0;
        transition+=dt;
        float blend=initialized&&transition<.11f?Clamp01(dt/Max(.001f,.11f-transition+dt)):1;
        for(int i=0;i<bones.Length;i++){
            var b=bones[i];
            if(blend<1){
                b.localRotation=Quaternion.Slerp(previous[i],b.localRotation,blend);
                b.localPosition=Vector3.Lerp(oldPos[i],b.localPosition,blend);
                b.localScale=Vector3.Lerp(oldScale[i],b.localScale,blend);
            }
            previous[i]=b.localRotation;oldPos[i]=b.localPosition;oldScale[i]=b.localScale;
        }
        last=Current;initialized=true;
        if(Current==Move.Combo||Current==Move.Heavy){
            for(int j=0;j<2;j++)thumb[j].rotation=Quaternion.AngleAxis((j==0?-1:1)*99,hand[j].rotation*Quaternion.Inverse(neutral[j])*Vector3.up)*thumb[j].rotation;
        }
        if(!grip)head.rotation=Quaternion.AngleAxis(-m.lookAngles.y*.34f,transform.right)*head.rotation;
        for(int i=0;i<2;i++)Pose(i,fp,fp?m.eyes.transform:null);
    }
    void Pose(int i,bool fp,Transform camera){
        int s=i*2-1;
        Vector3 p=upper[i].position,w=hand[i].position;
        Quaternion q=hand[i].rotation;
        bool attack=m.Punching&&m.StrikeSide==i||m.Winding&&i==1;
        if(fp){
            float swing=Sin(gait*2*PI)*s*Clamp01(m.velocity.magnitude/4);
            if(airborne||m.Gripping)swing=0;
            p=camera.TransformPoint(new Vector3(.245f*s,-.355f,-.055f));
            float lift=airborne?.046f:land<.28f?-.05f*Sin(PI*land/.28f):.007f*Sin(4*PI*idle);
            var offset=new Vector3(.316f*s,-.305f-.027f*swing+lift,.397f-.04f*swing);
            var angle=Quaternion.Euler(-9,0,-90*s);
            if(attack){
                float time=m.AttackTime;
                float hit=m.Winding?0:Ramp(time,0,m.Heavy?.14f:.13f)*(1-Ramp(time,m.Heavy?.22f:.16f,m.Heavy?.53f:.34f));
                float pull=m.Winding?m.Charge:m.Heavy?m.StoredPower*(1-Ramp(time,0,.14f)):0;
                offset+=new Vector3(.04f*s,.089f,-.068f)*pull;
                offset=Vector3.Lerp(offset,new Vector3(.092f*s,-.078f,.69f),hit);
                angle=Quaternion.Slerp(angle,Quaternion.Euler(0,0,-12*s),hit);
            }
            hand[i].localScale*=Lerp(.74f,1,m.GripBlend);
            w=camera.TransformPoint(offset);
            q=camera.rotation*angle*neutral[i];
        }else if(attack&&m.Punching){
            float hit=m.Heavy?.14f:.13f;
            float ext=Ramp(m.AttackTime,0,hit)*(1-Ramp(m.AttackTime,hit+.025f,m.Heavy?.49f:.32f));
            var aim=Quaternion.Euler(-m.lookAngles.y,m.lookAngles.x,0);
            w=Vector3.Lerp(w,m.HeadPosition+aim*new Vector3(s*.12f,-.09f,.79f),ext);
            q=Quaternion.Slerp(q,aim*neutral[i],ext);
        }
        if(m.Gripping){
            float a=m.GripBlend;
            Vector3 contact=m.GripPin(i)+Vector3.up*.075f-transform.forward*.152f;
            w=Vector3.Lerp(w,contact,a);
            q=Quaternion.Slerp(q,m.GripRotation*neutral[i],a);
        }
        if(!fp&&!m.Gripping&&!attack)return;
        var delta=w-p;float d=Max(.001f,delta.magnitude);
        var axis=delta/d;
        Vector3 pole=(fp?camera.rotation:transform.rotation)*new Vector3(.68f*s,-1,-.54f);
        float elbowOffset=Sqrt(Max(.0004f,.19f*.19f-d*d*.25f));
        Vector3 mid=p+delta*.5f+Vector3.ProjectOnPlane(pole,axis).normalized*elbowOffset;
        upper[i].position=p;
        upper[i].rotation=Quaternion.FromToRotation(fore[i].position-p,mid-p)*upper[i].rotation;
        fore[i].position=mid;
        fore[i].rotation=Quaternion.FromToRotation(hand[i].position-mid,w-mid)*fore[i].rotation;
        hand[i].SetPositionAndRotation(w,q);
        if(m.Hanging)WristError=Max(WristError,Vector3.Distance(hand[i].position,w));
    }
    void Ragdoll(){
        var body=m.bodies;
        transform.SetPositionAndRotation(m.Position-body[0].rotation*Vector3.up*.35f,body[0].rotation);
        for(int i=0;i<11;i++){
            var b=rag[i];var target=Bone(b);
            target.rotation=body[i].rotation*bind[System.Array.IndexOf(bones,target)];
        }
    }
    static readonly string[] rag={"Hips","Chest","Head","UpperArm.L","UpperArm.R","Thigh.L","Thigh.R","Forearm.L","Forearm.R","Shin.L","Shin.R"};
}
}
