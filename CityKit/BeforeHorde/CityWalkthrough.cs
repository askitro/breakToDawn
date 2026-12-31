using UnityEngine;
using UnityEngine.InputSystem;
using Offline3C;
namespace Dawn.City {
    // Isolated walkthrough. No training course, spawners or changes to the source scene.
    [RequireComponent(typeof(Camera))]
    public sealed class CityWalkthrough:MonoBehaviour {
        public OfflineCharacterMotor player;
        Vector3 start;
        bool overview;
        Renderer[] head;
        void Start(){
            if(!player){enabled=false;return;}
            start=player.Position;player.eyes=GetComponent<Camera>();player.Overview=false;
            Time.fixedDeltaTime=1f/60;
            head=player.bodies[2].GetComponentsInChildren<Renderer>();
            player.SetViewAngles(new Vector2(180,6));
            foreach(var r in head)r.enabled=false;
            if(!Application.isBatchMode)Capture(true);
        }
        void Capture(bool on){
            Cursor.lockState=on?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!on;
        }
        void Update(){
            var k=Keyboard.current;
            if(k!=null&&k.escapeKey.wasPressedThisFrame)Capture(false);
            if(Mouse.current!=null&&Mouse.current.leftButton.wasPressedThisFrame&&!Application.isBatchMode)Capture(true);
            if(k!=null&&k.f2Key.wasPressedThisFrame){
                overview=!overview;player.Overview=overview;
                foreach(var r in head)r.enabled=overview;
            }
        }
        void LateUpdate(){
            var k=Keyboard.current;
            if(k!=null&&k.rKey.wasPressedThisFrame){
                player.ResetBody(start);player.SetViewAngles(new Vector2(180,6));
            }
            if(overview){
                transform.SetPositionAndRotation(new Vector3(-3,23,37),Quaternion.LookRotation(new Vector3(1,-18,-28)));
                return;
            }
            var rot=Quaternion.Euler(-player.lookAngles.y,player.lookAngles.x,0);
            var forward=Quaternion.Euler(0,player.lookAngles.x,0)*Vector3.forward;
            var eye=player.HeadPosition;
            var dist=Physics.SphereCast(eye,.06f,forward,out var hit,.13f,1,QueryTriggerInteraction.Ignore)?Mathf.Max(0,hit.distance-.02f):.13f;
            transform.SetPositionAndRotation(eye+forward*dist,rot);
        }
    }
}

