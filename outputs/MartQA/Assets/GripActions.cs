using UnityEngine;
namespace Offline3C {
public sealed partial class OfflineCharacterMotor {
    enum Mode { Free, Catch, Hang, Up }
    Mode mode;
    bool hold,locked;
    float timer,punch;
    int lane=-1;
    Vector3 edge,normal,start,hang,land;
    Quaternion facing,initial;
    public bool Hanging=>mode==Mode.Hang;
    public bool Punching=>punch>0;
    public string Hint {get;private set;}="G   Cycle grip lanes behind spawn";
    public void AtLane(int i){
        lane=i;
        ResetBody(i==4?new Vector3(0,1.02f,-12.7f):new Vector3(6-4*i,1.02f,-3.7f));
        lookAngles=new Vector2(180,4);
        for(int j=0;j<bodies.Length;j++){
            bodies[j].rotation=Quaternion.Euler(0,180,0);
            bodies[j].position=Position+bodies[j].rotation*rest[j];
        }
    }
    public void ActionInput(bool grip,bool strike){
        hold=grip;
        if(!hold)locked=false;
        if(strike){BeginCharge();ReleaseCharge();}
    }
    bool FindLip(){
        var dir=Quaternion.Euler(0,lookAngles.x,0)*Vector3.forward;
        if(!Physics.Raycast(Position,dir,out var wall,.96f,1,QueryTriggerInteraction.Ignore)
           ||Mathf.Abs(wall.normal.y)>.02f||Vector3.Dot(-dir,wall.normal)<.75f||wall.rigidbody)return false;
        var n=wall.normal;
        var topProbe=wall.point-n*.12f+Vector3.up*1.28f;
        if(!Physics.Raycast(topProbe,Vector3.down,out var top,1.16f,1,QueryTriggerInteraction.Ignore)
           ||top.collider!=wall.collider||top.normal.y<.97f)return false;
        var lip=wall.point+Vector3.up*(top.point.y-Position.y);
        var side=Vector3.Cross(n,Vector3.up);
        for(int sign=-1;sign<=1;sign+=2){
            if(!Physics.Raycast(topProbe+side*(sign*.32f),Vector3.down,out var test,1.16f,1)
                ||test.collider!=wall.collider||Mathf.Abs(test.point.y-lip.y)>.04f)return false;
        }
        var basePoint=lip+n*.44f;
        float height=lip.y-.90f;
        if(Physics.Raycast(basePoint,Vector3.down,out var floor,1.9f,1))height=Mathf.Max(height,floor.point.y+.985f);
        var anchor=new Vector3(basePoint.x,height,basePoint.z);
        if(Physics.CheckBox(anchor-Vector3.up*.015f,new Vector3(.37f,.91f,.23f),Quaternion.LookRotation(-n),1))return false;
        edge=lip;normal=n;hang=anchor;land=lip-n*.63f+Vector3.up*1.01f;
        facing=Quaternion.LookRotation(-normal);
        return true;
    }
    bool Clear(){
        var probe=land-Vector3.up*.99f;
        if(!Physics.Raycast(probe+Vector3.up*.1f,Vector3.down,out var floor,.18f,1)||floor.normal.y<.97f)return false;
        return !Physics.CheckBox(edge-normal*.09f+Vector3.up*1.05f,new Vector3(.4f,1.03f,.96f),facing,1);
    }
    void EndGrip(){
        if(mode==Mode.Free)return;
        mode=Mode.Free; stepping=false; stepTime=0; pendingUp=false;
        foreach(var b in bodies)b.isKinematic=false;
        locked=hold;queuedJump=chargingJump=false;
    }
    bool StepGrip(){
        float dt=Time.fixedDeltaTime;
        
        if(limp)return false;
        if(mode==Mode.Free){
            bool near=FindLip();
            Hint=near?"HOLD LMB   /   Catch edge":"G   Cycle lanes   |   1-4 heights   5 traverse";
            if(!near||!hold||locked||exhausted||energy<=grabCost)return false;
            Spend(grabCost);CancelPunch();PinHands();
            punch=0;mode=Mode.Catch;timer=0;start=Position;initial=hip.rotation;
            foreach(var b in bodies){
                b.linearVelocity=b.angularVelocity=Vector3.zero;
                b.isKinematic=true;
            }
        }
        timer+=dt;
        pendingUp |= queuedJump;
        bool up=pendingUp||moveInput.y>.35f;
        queuedJump=chargingJump=jumping=grounded=false;
        if(mode!=Mode.Up&&!hold){EndGrip();return false;}
        Vector3 pos=hang;
        Quaternion rot=facing;
        if(mode==Mode.Catch){
            float t=Mathf.SmoothStep(0,1,timer/.14f);
            pos=Vector3.Lerp(start,hang,t);rot=Quaternion.Slerp(initial,facing,t);
            if(timer>=.14f){mode=Mode.Hang;timer=0;}
        }else if(mode==Mode.Hang){
            if(!Support(edge)||!Support(pins[0])||!Support(pins[1])){EndGrip();return false;}
            if(!stepping&&!up&&Mathf.Abs(moveInput.x)>.4f)BeginStep(Mathf.Sign(moveInput.x));
            Spend(dt*(stepping?travelDrain:hangDrain));
            if(energy<=0){exhausted=true;EndGrip();Hint="EXHAUSTED";return false;}
            if(stepping){
                Travel(dt);
                pos=hang;
            }
            bool clear=Clear();
            Hint=stepping?"TRAVERSE    A / D":!clear?"BLOCKED    A / D to move along ledge":energy<Cost?"LOW STAMINA    Release LMB to drop":"GRIP    A / D to move    W / Space to climb";
            if(!stepping){
                pendingUp=false;
                if(clear&&up&&energy>=Cost){Spend(Cost);mode=Mode.Up;timer=0;}
            }
        }else{
            Hint="PULL UP";
            var high=edge+normal*.44f+Vector3.up*1.06f;
            pos=timer<.32f?Vector3.Lerp(hang,high,Mathf.SmoothStep(0,1,timer/.32f)):
                Vector3.Lerp(high,land,Mathf.SmoothStep(0,1,(timer-.32f)/.24f));
            if(timer>=.56f){EndGrip();return false;}
        }
        for(int i=0;i<bodies.Length;i++){
            bodies[i].MovePosition(pos+rot*rest[i]);bodies[i].MoveRotation(rot);
        }
        return true;
    }

    [Header("Stamina / points and seconds")]
    [Min(0)] public float sprintDrain=7f,jumpCost=8f;
    [Min(0)] public float grabCost=3,hangDrain=4,travelDrain=8,regen=25,regenDelay=.6f;
    [Range(.2f,.42f)] public float stride=.38f;
    [Min(.25f)] public float cadence=.38f;
    public float Energy=>energy;
    public bool Traversing=>stepping;
    public float Cost=>edge.y-hang.y>.76f?18:12;
    public float Preview=>Hanging&&!stepping&&Clear()?Cost:0;
    float energy,delay,stepTime;
    bool exhausted,stepping,pendingUp;
    readonly Vector3[] pins=new Vector3[2];
    Vector3 stepStart,stepDelta;
    int leader;
    Vector3 Right=>facing*Vector3.right;
    void ResetActions(){
        CancelPunch();nextSide=1; energy=100;delay=0;exhausted=locked=false;
    }
    void Spend(float amount){
        energy=Mathf.Max(0,energy-amount);delay=regenDelay;
        if(energy<=0)exhausted=true;
    }
    void Recover(float dt){
        delay=Mathf.Max(0,delay-dt);
        if(grounded&&!limp&&delay<=0)energy=Mathf.Min(100,energy+regen*dt);
        if(energy>=15)exhausted=false;
    }
    void PinHands(){
        for(int i=0;i<2;i++)pins[i]=edge+Right*((2*i-1)*.28f);
    }
    bool Support(Vector3 p){
        if(!Physics.Raycast(p-normal*.10f+Vector3.up*.13f,Vector3.down,out var top,.19f,1,QueryTriggerInteraction.Ignore)
            ||top.normal.y<.97f||top.rigidbody||Mathf.Abs(top.point.y-edge.y)>.035f)return false;
        return Physics.Raycast(p+normal*.12f-Vector3.up*.10f,-normal,out var wall,.18f,1,QueryTriggerInteraction.Ignore)
            &&Vector3.Dot(normal,wall.normal)>.99f&&!wall.rigidbody;
    }
    void BeginStep(float sign){
        leader=sign>0?1:0;
        for(float distance=stride;distance>=.09f;distance-=.05f){
            var delta=Right*(distance*sign);
            if(!Support(edge+delta)||!Support(pins[leader]+delta)||!Support(pins[1-leader]+delta))continue;
            if(Physics.CheckBox(hang+delta*.5f-Vector3.up*.015f,new Vector3(.37f+distance*.5f,.91f,.24f),facing,1))continue;
            stepStart=edge;stepDelta=delta;stepTime=0;stepping=true;return;
        }
    }
    void Travel(float dt){
        stepTime+=dt;
        float t=Mathf.Clamp01(stepTime/Mathf.Max(.25f,cadence));
        var newEdge=stepStart+stepDelta*Mathf.SmoothStep(0,1,(t-.15f)/.70f);
        hang+=newEdge-edge;land+=newEdge-edge;edge=newEdge;
        for(int i=0;i<2;i++){
            float u=Mathf.Clamp01((t-(i==leader?0:.54f))/.46f);
            pins[i]=stepStart+Right*((2*i-1)*.28f)+stepDelta*Mathf.SmoothStep(0,1,u);
        }
        if(t>=1){stepping=false;PinHands();}
    }
    float HandLift(int i){
        if(!stepping)return 0;
        float u=Mathf.Clamp01((stepTime/cadence-(i==leader?0:.54f))/.46f);
        return .085f*Mathf.Sin(u*Mathf.PI);
    }
}
}

