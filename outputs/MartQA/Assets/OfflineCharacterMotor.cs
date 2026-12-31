using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

namespace Offline3C
{
    [DefaultExecutionOrder(-50)]
    public sealed partial class OfflineCharacterMotor : MonoBehaviour
    {
        public Rigidbody[] bodies;
        public Rigidbody hip => bodies[0];
        public Vector3 Position => hip.position;
        public Vector3 HeadPosition => bodies[2].position + Vector3.up*.035f;
        public float movementTurnSpeed=20,airMovementTurnSpeed=4;
        public float speed=4.6f,sprintSpeed=7.5f,jumpSpeed=6.5f;
        public bool delayed;
        public bool limp {get;private set;}
        Vector3 worldInput,groundNormal=Vector3.up;
        bool queuedJump,requestedSprint;
        float chargeTime,phase;
        Vector3[] rest;
        public AnimationCurve jumpGravityCurve;
        public float mouseSensitivity = 0.1f;
        public bool acceptHardwareInput = true;
        // Input ownership only; cargo rotation never writes hand/IK rotations.
        public bool SuppressLookInput { get; set; }
        public bool ready { get; private set; }
        public Vector2 moveInput { get; private set; }
        public Vector2 lookInput { get; private set; }
        public Vector2 lookAngles { get; private set; }
        public void SetViewAngles(Vector2 angles) => lookAngles = angles;
        public bool grounded { get; private set; }
        public bool sprinting { get; private set; }
        public Vector3 velocity { get; private set; }
        public float sinceGrounded { get; private set; }
        public bool jumping { get; private set; }
        public bool chargingJump { get; private set; }
        public bool SprintRequested => requestedSprint;
        public bool SprintHeld { get; private set; }
        public uint SprintPress { get; private set; }
        private void Awake(){
            rest=Array.ConvertAll(bodies,b=>b.position-Position);
            Physics.IgnoreLayerCollision(30,30,true);
            InitArms(); ResetActions(); ready=true; AttachPip();
        }
        public void ResetBody(Vector3 origin,bool refill=true){
            EndGrip(); if(refill)ResetActions();else CancelPunch(); hold=false; limp=false;
            for(int i=0;i<bodies.Length;i++){
                var b=bodies[i];
                b.position=origin+rest[i];
                b.rotation=Quaternion.identity;
                b.linearVelocity=b.angularVelocity=Vector3.zero;
            }
            hip.constraints=RigidbodyConstraints.FreezeRotation;
            worldInput=Vector3.zero;
            jumping=chargingJump=queuedJump=false;
            lookAngles=Vector2.zero;
        }
        public void Toggle(){
            if(limp){
                var at=Position;
                if(Physics.Raycast(at+Vector3.up*.25f,Vector3.down,out var floor,2f,1))
                    ResetBody(floor.point+Vector3.up*1.05f,false);
                else ResetBody(Vector3.up*1.05f,false);
                return;
            }
            EndGrip(); CancelPunch(); limp=true;
            hip.constraints=RigidbodyConstraints.None;
            bodies[1].AddForce(Vector3.right*4,ForceMode.VelocityChange);
        }
        public void SetTestInput(Vector2 move, Vector2 look, bool sprint, bool jump = false)
        {
            moveInput = Vector2.ClampMagnitude(move, 1f);
            lookInput = look;
            if (sprint && !SprintHeld) SprintPress++;
            SprintHeld = sprint;
            requestedSprint = sprint && moveInput.y > 0.01f;

            queuedJump |= jump;
        }

        private void Update()
        {
            if (!ready) return;
            if (acceptHardwareInput)
            {
                Keyboard k = Keyboard.current;
                Mouse m = Mouse.current;
                bool active = Application.isFocused && Cursor.lockState == CursorLockMode.Locked;
                hold=active && m!=null && m.leftButton.isPressed;
                if(!hold)locked=false;
                if(!active||m==null)CancelPunch();
                else {
                    if(m.rightButton.wasPressedThisFrame)BeginCharge();
                    if(m.rightButton.wasReleasedThisFrame)ReleaseCharge();
                }
                Vector2 move = Vector2.zero;
                if (k != null && active)
                    move = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
                // Keep the physical Shift press separate from whether foreground movement is
                // allowed. Unlocking the cursor or changing direction cannot rearm exhaustion.
                bool shift = k != null && k.leftShiftKey.isPressed;
                if (SprintHeld && shift && k.leftShiftKey.wasPressedThisFrame) SprintPress++;
                SetTestInput(move, active && m != null ? m.delta.ReadValue() : Vector2.zero,
                    shift,
                    active && k != null && k.spaceKey.wasPressedThisFrame);
            }
            if (SuppressLookInput) lookInput = Vector2.zero;
            Vector2 angles = lookAngles + lookInput * mouseSensitivity;
            angles.y = Mathf.Clamp(angles.y, -85f, 85f);
            lookAngles = angles;
            if (!acceptHardwareInput) lookInput = Vector2.zero;
            Quaternion yaw = Quaternion.Euler(0f, lookAngles.x, 0f);
            Vector3 forward = yaw * Vector3.forward;
            Vector3 right = yaw * Vector3.right;
            Vector3 normal = sinceGrounded > 0.2f ? Vector3.up : groundNormal;
            Vector3 target = grounded
                ? Vector3.Cross(right, normal) * moveInput.y - Vector3.Cross(forward, normal) * moveInput.x
                : forward * moveInput.y + right * moveInput.x;
            target = Vector3.ClampMagnitude(target, 1f);
            float turn = Mathf.Lerp(movementTurnSpeed, airMovementTurnSpeed, sinceGrounded * 4f);
            worldInput = Vector3.MoveTowards(worldInput, target, Time.deltaTime * turn);
            var key=Keyboard.current;
            if(acceptHardwareInput && key!=null){
                if(!view||!view.chase){
                if(key.bKey.wasPressedThisFrame)AtWall();
                if(key.nKey.wasPressedThisFrame)AtWall(true);
                if(key.gKey.wasPressedThisFrame)AtLane((lane+1)%5);
                if(key.rKey.wasPressedThisFrame)ResetBody(Vector3.up*1.05f);
                }
                if(key.fKey.wasPressedThisFrame)Toggle();
                if(key.tKey.wasPressedThisFrame)delayed=!delayed;
            }
        }
        private void FixedUpdate(){
            if(Position.y < -10f)ResetBody(Vector3.up*1.05f);
            velocity=hip.linearVelocity;
            grounded=Physics.Raycast(Position,Vector3.down,out var hit,1.05f,1)&&velocity.y<2&&!limp;
            groundNormal=grounded?hit.normal:Vector3.up;
            sinceGrounded=grounded?0:sinceGrounded+Time.fixedDeltaTime;
            if(grounded)jumping=false;
            TickPunch(Time.fixedDeltaTime);
            if(StepGrip()){sprinting=false;return;}
            if(queuedJump&&grounded&&!chargingJump){chargingJump=true;chargeTime=0;}
            queuedJump=false;
            bool launch=false;
            if(chargingJump){
                chargeTime+=Time.fixedDeltaTime;
                if(!grounded)chargingJump=false;
                else if(!delayed||chargeTime>=.0999f){launch=jumping=true;chargingJump=false;}
            }
            var yaw=Quaternion.Euler(0,lookAngles.x,0);
            var flat=Vector3.ProjectOnPlane(velocity,Vector3.up);
            // Only ground propulsion spends sprint stamina. Keep takeoff speed in flight.
            if(grounded)sprinting=requestedSprint && !exhausted;
            else sprinting=sprinting && requestedSprint && !limp;
            if(launch)Spend(jumpCost);
            else if(grounded && sprinting && flat.sqrMagnitude>.04f)Spend(sprintDrain*Time.fixedDeltaTime);
            else Recover(Time.fixedDeltaTime);
            var dv=Vector3.ClampMagnitude(worldInput*(sprinting?sprintSpeed:speed)-flat,(grounded?30:7)*Time.fixedDeltaTime);
            if(!limp)hip.MoveRotation(yaw);
            phase+=Time.fixedDeltaTime*flat.magnitude*2.1f;
            float swing=grounded?Mathf.Sin(phase)*Mathf.Clamp01(flat.magnitude/4)*27:12;
            for(int i=0;i<bodies.Length;i++){
                var b=bodies[i];
                if(i>0){
                    var joint=b.GetComponent<ConfigurableJoint>();
                    joint.slerpDrive=new JointDrive{positionSpring=limp?0:110,positionDamper=limp?0:6,maximumForce=150};
                    float angle=i switch{3=>swing,4=>-swing,5=>-swing,6=>swing,7 or 8=>-38,9=>Mathf.Max(0,swing),10=>Mathf.Max(0,-swing),_=>0};
                    // OfflineBodyPart joint-space conversion, identity rest rotation on this rig.
                    Vector3 right=joint.axis;
                    Vector3 forward=Vector3.Cross(right,joint.secondaryAxis).normalized;
                    Quaternion jointSpace=Quaternion.LookRotation(forward,Vector3.Cross(forward,right).normalized);
                    joint.targetRotation=Quaternion.Inverse(jointSpace)*Quaternion.Inverse(Quaternion.Euler(angle,0,0))*jointSpace;
                }
                if(limp)continue;
                b.AddForce(dv+(launch?Vector3.up*(jumpSpeed-velocity.y):Vector3.zero),ForceMode.VelocityChange);
                float lift=grounded&&!launch?20+Mathf.Clamp((.975f-hit.distance)*300-velocity.y*24,-30,70):0;
                b.AddForce(Vector3.up*(lift-10.19f),ForceMode.Acceleration);
            }
        }
    }
}









