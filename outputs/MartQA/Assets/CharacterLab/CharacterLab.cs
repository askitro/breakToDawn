using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
namespace PipLab {
public sealed class CharacterLab : MonoBehaviour {
    public PipMotion actor;
    public Transform ledge;
    public Camera view;
    public Move action;
    [Range(1.25f,1.9f)]public float height=1.5f;
    [Range(0,1)]public float phase;
    [Range(.1f,1.5f)]public float speed=1;
    public bool paused;
    public float yaw=24,pitch=9,distance=3.85f;
    static readonly string[] Names={"Idle + blink","Walk","Run","Sprint","Jump + land","L / R jab","Heavy right","Hang IK","Climb IK"};
    static readonly Key[] Keys={Key.Digit1,Key.Digit2,Key.Digit3,Key.Digit4,Key.Digit5,Key.Digit6,Key.Digit7,Key.Digit8,Key.Digit9};
    public void Select(Move value){
        action=value;phase=0;paused=false;
        yaw=action>=Move.Hang?112:action==Move.Idle?24:58;
        distance=action>=Move.Hang?5.55f:action==Move.Jump?5:3.85f;
    }
    void Update(){
        var k=Keyboard.current;
        if(k!=null){
            for(int i=0;i<9;i++)if(k[Keys[i]].wasPressedThisFrame)Select((Move)i);
            if(k.spaceKey.wasPressedThisFrame)paused=!paused;
            if(k.rKey.wasPressedThisFrame)Select(action);
            if(k.rightArrowKey.wasPressedThisFrame||k.leftArrowKey.wasPressedThisFrame){
                paused=true;phase=Repeat(phase+(k.rightArrowKey.wasPressedThisFrame?1:-1)/(60*PipMotion.Seconds[(int)action]),1);
            }
        }
        var m=Mouse.current;
        if(m!=null){
            if(m.rightButton.isPressed){var delta=m.delta.ReadValue();yaw+=delta.x*.28f;pitch=Clamp(pitch-delta.y*.22f,-5,70);}
            distance=Clamp(distance-m.scroll.ReadValue().y*.002f,1.55f,9);
        }
        if(!paused){
            phase+=Time.deltaTime*speed/PipMotion.Seconds[(int)action];
            if(action==Move.Climb && phase>=1){phase=1;paused=true;}
            else phase=Repeat(phase,1);
        }
    }
    void LateUpdate()=>Preview();
    public void Preview(){
        bool wall=action>=Move.Hang;
        ledge.gameObject.SetActive(wall);
        ledge.position=Vector3.up*height;
        actor.Sample(action,phase,height);
        Vector3 focus=new(0,wall?height+.33f:action==Move.Jump?1.29f:.91f,wall?.36f:0);
        var rot=Quaternion.Euler(pitch,yaw+180,0);
        view.transform.SetPositionAndRotation(focus-rot*Vector3.forward*distance,rot);
    }
    GUIStyle title,small,button;
    void OnGUI(){
        float scale=Min(Screen.width/1100f,Screen.height/680f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        if(title==null){
            title=new GUIStyle(GUI.skin.label){fontSize=22,fontStyle=FontStyle.Bold};
            small=new GUIStyle(GUI.skin.label){fontSize=14};
            button=new GUIStyle(GUI.skin.button){fontSize=15,alignment=TextAnchor.MiddleLeft,padding=new RectOffset(12,0,0,0)};
        }
        GUI.color=new Color(.048f,.085f,.15f,.93f);
        GUI.DrawTexture(new Rect(18,18,223,644),Texture2D.whiteTexture);
        GUI.color=new Color(.45f,1,.86f);GUI.Label(new Rect(36,31,207,34),"PIP   /   MOTION",title);
        GUI.color=Color.white;
        for(int i=0;i<9;i++){
            GUI.backgroundColor=i==(int)action?new Color(.18f,.92f,.76f):new Color(.42f,.53f,.67f);
            if(GUI.Button(new Rect(35,76+i*35,188,31),$"{i+1}    {Names[i]}",button))Select((Move)i);
        }
        GUI.backgroundColor=Color.white;
        if(GUI.Button(new Rect(35,404,90,30),paused?"Play":"Pause"))paused=!paused;
        if(GUI.Button(new Rect(131,404,92,30),"Replay"))Select(action);
        GUI.Label(new Rect(35,441,185,23),$"Time     {phase*100:0}%   /   {PipMotion.Seconds[(int)action]:0.00} s",small);
        float next=GUI.HorizontalSlider(new Rect(35,466,188,18),phase,0,1);
        if(Abs(next-phase)>.00001f){paused=true;phase=next;}
        GUI.Label(new Rect(35,483,185,23),$"Speed    {speed:0.00} x",small);
        speed=GUI.HorizontalSlider(new Rect(35,508,188,18),speed,.1f,1.5f);
        if(action>=Move.Hang){
            GUI.Label(new Rect(35,524,194,23),$"Ledge    {height:0.00} m",small);
            height=GUI.HorizontalSlider(new Rect(35,549,188,18),height,1.25f,1.9f);
            GUI.Label(new Rect(35,568,192,23),actor.Locked?$"Wrist error   {actor.GripError*1000:0.0} mm":"Released",small);
        }
        GUI.Label(new Rect(35,599,198,52),"RMB orbit   /   Scroll zoom\nSpace pause   /   Arrows step",small);
    }
}
}
