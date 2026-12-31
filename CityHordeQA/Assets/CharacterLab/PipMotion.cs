using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace PipLab {
public enum Move { Idle, Walk, Run, Sprint, Jump, Combo, Heavy, Hang, Climb }

// Positions in metres, +Z forward. Sample is deterministic for scrubbing and baking.
public sealed class PipMotion : MonoBehaviour {
    public static readonly float[] Seconds={3.6f,1f,.68f,.5f,1.22f,1.16f,1.56f,2.4f,2.5f};
    public float GripError {get;private set;}
    public bool Locked {get;private set;}
    public Vector3 LeftTarget {get;private set;}
    public Vector3 RightTarget {get;private set;}
    struct Rest {
        public Transform t; public Vector3 pos,scale; public Quaternion rot,relative;
        public void Reset(){t.localPosition=pos;t.localRotation=rot;t.localScale=scale;}
    }
    readonly Dictionary<string,Rest> bones=new();
    Transform B(string name)=>bones[name].t;
    public void Bind(){
        if(bones.Count!=0)return;
        foreach(var t in GetComponentsInChildren<SkinnedMeshRenderer>(true).First().bones)
            bones.Add(t.name,new Rest {t=t,pos=t.localPosition,rot=t.localRotation,scale=t.localScale,relative=Quaternion.Inverse(transform.rotation)*t.rotation});
    }
    void Turn(string n,Vector3 axis,float angle){
        var t=B(n);t.rotation=Quaternion.AngleAxis(angle,transform.rotation*axis)*t.rotation;
    }
    void Shift(string n,Vector3 delta){B(n).position+=transform.TransformVector(delta);}
    static float Ease(float t,float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
    static float Pulse(float t,float a,float b,float c)=>Ease(t,a,b)*(1-Ease(t,b,c));
    static readonly int[] Sides={-1,1};
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    void Aim(string a,string b,Vector3 p){
        var t=B(a);t.rotation=Quaternion.FromToRotation(B(b).position-t.position,p-t.position)*t.rotation;
    }
    // Analytic two-link chain. Pole direction selects the outside elbow.
    void Arm(string side,int s,Vector3 wrist,Vector3 pole,Vector3 direction,float fist,float size){
        string a="UpperArm"+side,b="Forearm"+side,h="Hand"+side;
        var p=B(a).position;
        float l=(B(b).position-p).magnitude,r=(B(h).position-B(b).position).magnitude;
        Vector3 target=transform.TransformPoint(wrist),axis=(target-p).normalized;
        float d=Clamp((target-p).magnitude,Abs(l-r)+.0001f,l+r-.0001f);
        float k=(l*l-r*r+d*d)/(2*d);
        var normal=Vector3.ProjectOnPlane(transform.TransformDirection(pole),axis).normalized;
        Aim(a,b,p+axis*k+normal*Sqrt(Max(0,l*l-k*k)));
        Aim(b,h,p+axis*d);
        if(Locked)GripError=Max(GripError,Vector3.Distance(B(h).position,target));
        var hand=B(h);
        hand.rotation=transform.rotation*Quaternion.LookRotation(direction, Y)*Quaternion.AngleAxis(-90*s,Y)*bones[h].relative;
        hand.localScale*=size;
        var curl=Vector3.Cross(direction.normalized,Vector3.ProjectOnPlane(Vector3.down,direction).normalized);
        for(int i=1;i<=3;i++){
            string digit="Finger"+i+side;
            Turn(digit,curl,fist*(105+i*3));
            B(digit).localScale=Vector3.Scale(B(digit).localScale,new Vector3(1,1-.35f*fist,1+.12f*fist));
        }
        Turn("Thumb"+side,Y,-s*fist*40);
    }
    public void Sample(Move move,float t,float height=1.5f) {
        Bind();foreach(var item in bones.Values)item.Reset();
        Locked=false;GripError=0;
        float cycle=2*PI*t,wave=Sin(cycle),breath=Sin(2*cycle);
        bool gait=move>=Move.Walk && move<=Move.Sprint,wall=move>=Move.Hang;
        float pace=move==Move.Walk?.42f:move==Move.Run?.73f:1;
        float rise=0,forward=0,lean=0,twist=0,squash=0,bend=0,fly=0,load=0,strike=0,release=0;
        float punchL=0,punchR=0;
        if(gait){
            lean=pace*17;twist=wave*pace*13;
            rise=pace*(.045f*wave*wave-.021f);bend=pace*10;
        } else if(move==Move.Idle){
            rise=.009f*breath;bend=5+3*breath;
            twist=3*wave;
        } else if(move==Move.Jump){
            float v=Clamp01((t-.18f)/.54f);
            fly=4*v*(1-v);
            squash=.15f*Pulse(t,0,.115f,.205f)+.22f*Pulse(t,.702f,.79f,.94f)-.055f*Pulse(t,.12f,.215f,.35f)-.035f*Pulse(t,.82f,.935f,1);
            bend=Max(0,squash)*220+36*fly;
            rise=.86f*fly;lean=60*squash+5*fly;
        } else if(move==Move.Combo||move==Move.Heavy){
            bool heavy=move==Move.Heavy;
            load=heavy?Ease(t,0,.51f)*(1-Ease(t,.55f,.65f)):0;
            punchL=heavy?0:Pulse(t,.07f,.185f,.39f);
            punchR=heavy?Pulse(t,.54f,.65f,.94f):Pulse(t,.55f,.67f,.9f);
            strike=Max(punchL,punchR);
            twist=load*39+(punchL-punchR)*(heavy?38:24);
            lean=6+strike*(heavy?21:11)-load*12;
            bend=15+load*26;squash=.11f*load;forward=strike*(heavy?.18f:.07f);
        } else {
            float pull=move==Move.Climb?Ease(t,.16f,.6f):0;
            release=move==Move.Climb?Ease(t,.57f,.83f):0;
            Locked=release==0;
            rise=height-.956f+.416f*pull+.54f*release+.12f*Pulse(t,.55f,.77f,.94f)+.012f*wave*(1-pull);
            forward=move==Move.Climb?.038f*pull+.982f*Ease(t,.735f,.96f):0;
            bend=22*(1-release);lean=0;
        }
        var root=B("Root");
        Shift("Root",Y*rise+Z*forward);
        // Scale along character axes even when the FBX bone's local Y is vertical.
        var up=Quaternion.Inverse(root.rotation)*transform.up;
        root.localScale=Vector3.Scale(root.localScale,Vector3.one*(1+.45f*squash)-new Vector3(Abs(up.x),Abs(up.y),Abs(up.z))*1.45f*squash);
        Turn("Spine",X,lean*.45f);Turn("Chest",X,lean*.55f);Turn("Chest",Y,twist);
        Turn("Head",X,-lean*.78f+(move==Move.Idle?2*breath:0));Turn("Head",Y,-twist*.76f);
        if(wall)Turn("Head",X,-27*(1-Ease(t,.18f,.5f)*(move==Move.Climb?1:0)));
        foreach(int s in Sides){
            string side=s<0?".L":".R";
            float swing=wave*s, knee=bend,thigh=-bend*.55f;
            if(gait){thigh-=swing*pace*47;knee+=Max(0,-Cos(cycle)*s)*pace*71;thigh-=.32f*(knee-bend);}
            if(wall){thigh+=s*10*(1-release)+4*wave*(1-release);knee+=8*(1-release);}
            if(move==Move.Jump)thigh+=fly*(s*15-18);
            Turn("Thigh"+side,X,thigh);Turn("Shin"+side,X,knee);
            Turn("Foot"+side,X,-(thigh+knee)*.88f+fly*20);
            float blink=move==Move.Idle?Pulse(t,.315f,.34f,.368f)+Pulse(t,.817f,.84f,.87f):0;
            var eye=B("Eye"+side);
            if(blink>0){
                var ax=Quaternion.Inverse(eye.rotation)*transform.up;
                eye.localScale=Vector3.Scale(eye.localScale,Vector3.one-new Vector3(Abs(ax.x),Abs(ax.y),Abs(ax.z))*.94f*blink);
                Shift("Eye"+side,Z*.025f*blink);
            }
            Shift("Brow"+side,Y*(.008f*breath-.024f*load-.012f*strike));
            Vector3 wrist=new(s*.368f,.553f+.013f*breath,.105f),dir=new(s*.33f,-.82f,.54f),pole=new(s,-.5f,-.8f);
            float fist=.32f,size=1;
            if(gait){
                wrist=new(s*.393f,.579f+.075f*pace-.052f*swing,.101f-swing*pace*.235f);
                pole=new(.68f*s,-1,-.7f);dir=Z;fist=.94f;
            }else if(move==Move.Jump){
                wrist=new(s*(.36f+.09f*fly),.56f+.39f*fly-squash*.4f,.08f-.11f*fly);
                dir=new(s*.9f,fly-.45f,.28f);fist=.13f;
            }else if(move==Move.Combo||move==Move.Heavy){
                float jab=s<0?punchL:punchR;
                wrist=new(s*Lerp(.412f,.167f,jab),.735f+.051f*jab,.244f+jab*.38f-.17f*(strike-jab));
                if(s>0)wrist+=load*new Vector3(.042f,.01f,-.39f);
                dir=new(s*.13f*(1-jab),.31f*(1-jab),1);pole=new(s*.7f,-1,-.35f);
                fist=1;size=1+jab*(move==Move.Heavy?.48f:.15f)+(s>0?load*.28f:0);
            }
            wrist+=Y*rise+Z*forward;
            if(wall){
                Vector3 target=new(s*.35f,height+.072f,.145f);
                if(s<0)LeftTarget=target;else RightTarget=target;
                wrist=Vector3.Lerp(target,wrist,release);
                dir=Vector3.Lerp(Z,dir,release);pole=new(s,-.25f,-.45f);
                fist=Lerp(.13f,.36f,release);
            }
            Arm(side,s,wrist,pole,dir,fist,size);
            // Mirror the wrist roll: palms inward, thumbs up, knuckles forward.
            if(gait){
                Turn("Thumb"+side,Y,s*99f);
                Turn("Hand"+side,Z,-90f*s);
            }
        }
    }
}
}


