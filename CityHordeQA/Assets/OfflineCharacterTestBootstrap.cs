using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Offline3C
{
    [DefaultExecutionOrder(-1000)]
    public sealed class OfflineCharacterTestBootstrap : MonoBehaviour
    {
        public OfflineCharacterMotor character;
        public Camera testCamera;
        public bool observer,automated;
        [Header("Stride front view")]
        [Range(1.6f,4f)] public float frontDistance=2.48f;
        public bool FrontView {get; private set;}
        Vector3 cameraPosition;
        public float firstPersonForwardOffset = 0.08f;
        public float lookDownForwardOffset = 0.4f;
        [NonSerialized] public float externalCameraPullback;
        [NonSerialized] public Func<Vector2, bool> blocksCursorCapture;

        public Vector3 GetFirstPersonTarget(float pitch)
        {
            // Ease ahead of the broad stylized chest when looking down; retain the eye anchor otherwise.
            float down = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(15f, 70f, -pitch));
            float offset = Mathf.Lerp(firstPersonForwardOffset, lookDownForwardOffset, down);
            Vector3 origin = character.HeadPosition;
            Vector3 direction = Quaternion.Euler(0f, character.lookAngles.x, 0f) * Vector3.forward;
            offset -= externalCameraPullback;
            // Keep the ledge and both hands visible without moving the physics body.
            if (character.usePip && character.Gripping)
            {
                var grip = character.GripBlend;
                var delta = character.GripRotation * Vector3.back * .25f +
                    Vector3.up * Mathf.Clamp(character.Lip.y + .015f - origin.y, 0f, .23f);
                var travel = Vector3.Lerp(direction * offset, delta, grip);
                offset = travel.magnitude;
                direction = travel.normalized;
            }
            if (offset < 0f) { direction = -direction; offset = -offset; }
            // Layer 0 is the test world, while the physical character is on layer 30.
            if (Physics.SphereCast(origin, 0.06f, direction, out RaycastHit hit, offset, 1, QueryTriggerInteraction.Ignore))
                offset = Mathf.Max(0f, hit.distance - 0.02f);
            return origin + direction * offset;
        }
        public HordeRun chase;
        public bool LookingBack=>chase&&chase.Live&&!observer&&Keyboard.current!=null&&Keyboard.current.qKey.isPressed;
        void Awake(){
            var layout=GetComponent<HordeLayout>();
            if(layout){
                chase=gameObject.AddComponent<HordeRun>();
                chase.SetupLab(layout);
            }else{
                var course=Resources.Load<GameObject>("GripCourse");
                if(course)Instantiate(course);
                var station=Resources.Load<GameObject>("BreachStation");
                if(station)Instantiate(station);
            }
            Time.fixedDeltaTime=1f/60;
            character.eyes=testCamera;
            character.view=this;
            SetObserver(false);
            if(!Application.isBatchMode){Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}
        }
        public void SetObserver(bool on){
            FrontView=false; observer=on;
            ShowHead(on);
        }
        public void ToggleFront(){
            if(chase)return;
            bool next=!FrontView;
            SetObserver(next);
            FrontView=next;
        }
        public void CycleView(){
            if(!chase && observer && !FrontView) ToggleFront();
            else SetObserver(!observer);
        }
        bool renderedHead;
        void ShowHead(bool on){
            renderedHead=on;
            foreach(var r in character.bodies[2].GetComponentsInChildren<Renderer>())r.enabled=on;
        }
        void Update(){
            if(automated||!Application.isFocused)return;
            Keyboard k = Keyboard.current;
            if (k != null && k.f2Key.wasPressedThisFrame) CycleView();
            else if (k != null && k.f3Key.wasPressedThisFrame) ToggleFront();
            if (k != null && k.escapeKey.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame &&
                (blocksCursorCapture == null || !blocksCursorCapture(Mouse.current.position.ReadValue()))) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        }

        private void LateUpdate()
        {
            if (character == null || !character.ready) return;
            bool showHead=observer||(chase&&chase.Live&&chase.Mode!=0);
            if(renderedHead!=showHead){ShowHead(showHead);}
            Quaternion rotation = Quaternion.Euler(-character.lookAngles.y, character.lookAngles.x, 0f);
            Vector3 target = GetFirstPersonTarget(character.lookAngles.y);
            cameraPosition = Vector3.Lerp(cameraPosition, target, 1f - Mathf.Exp(-12f * Time.deltaTime));
            cameraPosition = target + Vector3.ClampMagnitude(cameraPosition - target, 0.1f);
            if(chase&&chase.Live&&chase.Mode!=0){chase.CameraPose(testCamera);}
            else if(observer&&chase&&chase.Live){
                testCamera.transform.position=character.Position+new Vector3(0,25,-10);
                testCamera.transform.LookAt(character.Position);
            }
            else if (FrontView && observer)
            {
                var yaw=character.Gripping ? character.GripRotation : Quaternion.Euler(0,character.lookAngles.x,0);
                var center=character.Position+Vector3.up*.045f;
                var eye=center+yaw*Vector3.forward*frontDistance+Vector3.up*.14f;
                testCamera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(center-eye));
            }
            else if (observer)
            {
                testCamera.transform.position = character.Position + Quaternion.Euler(0,character.lookAngles.x,0)*new Vector3(3f, 1.4f, -3f);
                testCamera.transform.LookAt(character.Position + Vector3.up * 0.5f);
            }
            else
            {


                testCamera.transform.SetPositionAndRotation(cameraPosition, LookingBack?Quaternion.Euler(8,character.lookAngles.x+180,0):rotation);
            }
        }
        static void Fill(Rect rect, Color color){
            var old=GUI.color;GUI.color=color;
            GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;
        }
        void GripHUD(){
            var safe=Screen.safeArea;
            float w=Mathf.Clamp(safe.width*.20f,195,320);
            float x=safe.xMin+22, y=Screen.height-safe.yMin-65;
            float e=character.Energy;
            var ink=new Color(.045f,.083f,.12f,.92f);
            var accent=e<=15?new Color(1,.24f,.2f):e<=30?new Color(1,.65f,.14f):new Color(.18f,.92f,.75f);
            Fill(new Rect(x-10,y-5,w+20,52),ink);
            var style=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,fontSize=13};
            style.normal.textColor=Color.white;
            float cost=character.Preview;
            GUI.Label(new Rect(x,y,w,22),$"STAMINA  {Mathf.CeilToInt(e)} / 100",style);
            style.alignment=TextAnchor.MiddleRight;
            GUI.Label(new Rect(x,y,w,22),cost>0?$"UP  -{cost}":character.Traversing?"TRAVERSE":"",style);
            Fill(new Rect(x,y+26,w,10),new Color(.21f,.29f,.34f));
            Fill(new Rect(x,y+26,w*e/100,10),accent);
            if(cost>0)Fill(new Rect(x+w*Mathf.Max(0,e-cost)/100,y+26,w*Mathf.Min(e,cost)/100,10),new Color(1,.84f,.42f,.8f));
            for(int i=1;i<10;i++)Fill(new Rect(x+i*w/10,y+26,2,10),ink);
            if(character.Charge>0||character.PunchDenied){
                Fill(new Rect(x-10,y-40,w+20,33),ink);
                GUI.Label(new Rect(x,y-39,w,20),character.PunchDenied||character.Energy<character.PunchCost?"LOW STAMINA":character.Charge*character.fullCharge>=character.heavyThreshold?$"HEAVY   -{character.PunchCost}   /   RELEASE":$"LIGHT   -{character.PunchCost}",style);
                Fill(new Rect(x,y-15,w*character.Charge,4),new Color(1,.56f,.18f));
            }
        }
        void OnGUI(){
            GripHUD();
            if(!observer&&!LookingBack&&(!chase||chase.Mode==0)){
                var color=character.impactFlash>0?new Color(1,.36f,.12f):character.AimWall(out _,out _)?Color.cyan:Color.white;
                float cx=Screen.width*.5f,cy=Screen.height*.5f;
                Fill(new Rect(cx-4,cy-4,8,8),new Color(.04f,.07f,.1f,.85f));
                Fill(new Rect(cx-2,cy-2,4,4),color);
            }
            if(chase)return;
            GUI.Box(new Rect(12,92,450,53),"LMB Grip   A/D Move   RMB Punch   G Lanes   B Thin   N Thick");
            GUI.Label(new Rect(24,116,432,24),character.impactFlash>0?character.feedback:character.Hint);
            GUI.Box(new Rect(12,12,450,76),"STRIDE   /   OFFLINE 3C                                      01   ROOFTOPS");
            GUI.Label(new Rect(25,36,425,48),$"{(character.limp?"RAGDOLL":character.Hanging?"HANG":character.grounded?"GROUND":"AIR")}    {Vector3.ProjectOnPlane(character.velocity,Vector3.up).magnitude:F1} m/s    T  Jump {(character.delayed?"100 ms":"instant")}    F2 Cycle   F3 Front\nWASD  Move    Shift  Run    Space  Jump    F  Fall / recover    R  Reset");
        }
        void OnDestroy(){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
    }
}











