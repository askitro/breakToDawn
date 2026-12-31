#if UNITY_EDITOR
using UnityEngine;
using Offline3C;
public class StrideProbe:MonoBehaviour{
    BreakPanel panel;int lightCount,medium;
    OfflineCharacterMotor m; OfflineCharacterTestBootstrap view;
    float worstIK,spent;int samples;
    void LateUpdate(){if(m&&m.Hanging){worstIK=Mathf.Max(worstIK,m.ContactError);samples++;}}
    int n,instant,slow;bool firstOK,costOK,resumed;float peak,low=10,speed;bool landed;
    void Start(){m=FindFirstObjectByType<OfflineCharacterMotor>();view=FindFirstObjectByType<OfflineCharacterTestBootstrap>();view.automated=true;m.acceptHardwareInput=false;Time.timeScale=12;}
    void FixedUpdate(){
        n++;
        m.SetTestInput(n>60&&n<200?Vector2.up:Vector2.zero,Vector2.zero,true,n==110||n==410);
        if(n>110&&n<135&&m.jumping&&instant==0)instant=n-110;
        if(n>410&&m.jumping&&slow==0)slow=n-410;
        if(n==108){speed=m.velocity.z; Debug.Log($"SPRINT stamina={m.Energy}");}
        if(n==110)spent=m.Energy;
        if(n==111){Debug.Log($"JUMP spent={spent-m.Energy}");costOK=spent<96&&Mathf.Abs(spent-m.Energy-m.jumpCost)<.01f;}
        if(n==130)costOK&=Mathf.Abs(spent-m.Energy-m.jumpCost)<.01f;
        if(n>110&&n<190)peak=Mathf.Max(peak,m.Position.y);
        if(n==220){landed=m.grounded;m.Toggle();view.SetObserver(true);}
        if(n>225&&n<310)low=Mathf.Min(low,m.bodies[2].position.y);
        if(n==310){m.Toggle();view.SetObserver(false);}
        if(n%30==0)Debug.Log($"STEP {n} {m.Position} head={m.HeadPosition} eye={view.testCamera.transform.position}");
        if(n==400){
            bool ok=speed>6&&peak>1.55f&&landed&&low<1&&m.grounded&&m.HeadPosition.y>1.45f&&Vector3.Distance(view.testCamera.transform.position,m.HeadPosition)<.5f;
            Debug.Log($"STRIDE ok={ok} speed={speed} peak={peak} landed={landed} low={low} eye={view.testCamera.transform.position}");
            firstOK=ok&&costOK;m.delayed=true;
        }
        if(n==480){
            Debug.Log($"JUMP instant={instant} delayed={slow} ground={m.grounded}");
            firstOK &= slow-instant==5&&m.grounded;
            m.delayed=false;
        }
        if(n>=481&&n<=1120){
            int i=(n-481)/160, t=(n-481)%160;
            if(t==0)m.AtLane(i);
            if(i==0&&t==12)m.BeginCharge();
            if(i==0&&t==42){m.ReleaseCharge();firstOK&=m.Energy>95&&!m.Punching;Debug.Log($"GRAB CANCEL {m.Energy}");}
            m.SetTestInput(t<55?Vector2.up:Vector2.zero,Vector2.zero,false,i==2&&t==24);
            m.ActionInput(t>=20&&t<115,false);
            if(t==80&&i==3){Debug.Log("BLOCK "+m.Hint);firstOK&=m.Hanging;}
            if(t==145){
                float h=new[]{1.55f,2.05f,2.65f,0}[i];
                bool ok=m.grounded&&Mathf.Abs(m.Position.y-h-.975f)<.16f&&(i==3?m.Position.z>-7:m.Position.z<-7);
                Debug.Log($"LANE {i} pos={m.Position} {m.Hint} result={ok}");
                firstOK&=ok;
            }
        }
        if(n==1121){float before=m.Energy;m.ActionInput(false,true);m.ReleaseCharge();
            firstOK&=Mathf.Abs(before-m.Energy-5)<.001f;Debug.Log($"LIGHT COST {before-m.Energy}");}
        if(n==1130){
            float reach=m.Position.z-m.bodies[8].transform.GetChild(0).position.z;
            Debug.Log($"PUNCH reach={reach} active={m.Punching}");
            firstOK&=m.Punching&&reach>.4f;
        }
        if(n==1160){firstOK&=!m.Punching&&m.StrikeSide==1;m.ActionInput(false,true);}
        if(n==1168){firstOK&=m.Punching&&!m.Heavy&&m.StrikeSide==0; Debug.Log("LIGHT LEFT "+firstOK);}
        if(n==1190)m.BeginCharge();
        if(n==1250){firstOK&=m.Charge>.99f;float before=m.Energy;m.ReleaseCharge();firstOK&=Mathf.Abs(before-m.Energy-15)<.001f;Debug.Log($"HEAVY COST {before-m.Energy}");firstOK&=m.Heavy&&m.StrikeSide==1;Debug.Log("HEAVY RIGHT "+firstOK);}
        if(n==1290)m.AtLane(4);
        if(n>=1290&&n<1600){
            int t=n-1290;
            m.SetTestInput(t<46?Vector2.up:t>=65&&t<210?Vector2.right:t>=225?Vector2.up:Vector2.zero,Vector2.zero,false);
            m.ActionInput(t>20&&t<290,false);
            if(t==55){firstOK&=m.Hanging;spent=m.Energy;}
            if(t==218){Debug.Log($"TRAVEL {m.Position} grip {m.Energy} {m.Hint}");firstOK&=m.Position.x<-2&&m.Energy<spent-15;}
            if(t==278){Debug.Log($"TOP {m.Position}"); firstOK&=m.Position.y>3&&m.grounded;}
        }
        if(n==1600){m.AtLane(4);m.hangDrain=64;}
        if(n>=1600){
            int t=n-1600;
            m.SetTestInput(t<46?Vector2.up:Vector2.zero,Vector2.zero,false);
            m.ActionInput(t>20,false);
            if(t==150){Debug.Log($"DROP {m.Energy} {m.Position}");firstOK&=m.Energy<1&&!m.Hanging;}
            if(t==235){
                firstOK&=m.Energy>=15&&!m.Hanging&&samples>0&&worstIK<.025f;
                Debug.Log($"RECOVERY {m.Energy} IK worst={worstIK} samples={samples} PASS={firstOK}");
                Time.timeScale=12;
            }
            if(t==236){m.hangDrain=4;m.AtLane(4);}
            if(t>236&&t<800){
                int a=t-236;
                m.SetTestInput(a<46?Vector2.up:a>55?Vector2.left:Vector2.zero,Vector2.zero,false);
                m.ActionInput(a>20,false);
                if(a==540){
                    firstOK &= m.Hanging&&m.Position.x>6.3f&&m.Position.x<6.75f&&!m.Traversing;
                    Debug.Log($"LEFT LIMIT {m.Position} grip={m.Energy} stable={firstOK}");
                }
            }
            if(t>=800&&t<1800){
                m.ActionInput(true,false);
                if(t==1200){
                    Debug.Log($"LOW HOLD {m.Energy}"); firstOK&=m.Hanging&&m.Energy<15;
                    m.SetTestInput(Vector2.zero,Vector2.zero,false,true);
                }
                if(t==1208){firstOK&=m.Hanging;Debug.Log($"REFUSAL {m.Hint}");}
                if(t==1750){
                    firstOK &= !m.Hanging&&m.grounded&&m.Energy>15&&worstIK<.025f;
                    Debug.Log($"FINAL grip={m.Energy} IK={worstIK} PASS={firstOK}");
                    m.ResetBody(Vector3.up*1.05f);
                    m.sprintDrain=120;
                }
            }
        }
        if(n>=3350&&n<3516){
            int tick=n-3350;
            m.SetTestInput(Vector2.up,Vector2.zero,true,tick==65);
            if(tick==64){
                Debug.Log($"TIRED stamina={m.Energy} sprint={m.sprinting}");
                m.ActionInput(false,true);
                firstOK&=m.Energy==0&&!m.sprinting&&!m.Punching&&m.PunchDenied;
            }
            if(tick==70){firstOK&=m.jumping&&m.Energy==0;m.sprintDrain=7;}
            if(tick>70&&m.Energy>0&&m.Energy<14&&!resumed)firstOK&=!m.sprinting;
            if(tick>70&&m.sprinting&&!resumed){
                resumed=true;
                Debug.Log($"RESUMED tick={tick} stamina={m.Energy}");
                firstOK&=m.Energy>=14.8f;
            }
            if(tick==165){
                firstOK&=resumed;
                Debug.Log($"STAMINA PASS={firstOK&&m.sprinting} sprint={m.sprinting} stamina={m.Energy}");
                firstOK&=m.sprinting;
            }
        }
        if(n>=3516){
            int frame=n-3516;
            if(frame==0){m.SetTestInput(Vector2.zero,Vector2.zero,false);panel=BreakPanel.Station(false);m.AtWall();Time.timeScale=6;}
            if(frame==24||frame==52)m.ActionInput(false,true);
            if(frame==29)firstOK&=panel.Contacts==0;
            if(frame==48){
                lightCount=panel.Removed;
                Debug.Log($"WALL lightCount={lightCount} hits={panel.Contacts} stamina={m.Energy}");
                firstOK&=lightCount>0&&lightCount<10&&panel.Contacts==1&&Mathf.Abs(m.Energy-95)<.01f;
            }
            if(frame==80){
                Debug.Log($"WALL through hole hits={panel.Contacts}");
                firstOK&=panel.Contacts==1;m.AtWall();
            }
            if(frame==90)m.BeginCharge();
            if(frame==116)m.ReleaseCharge();
            if(frame==150){
                medium=panel.Removed;
                Debug.Log($"WALL partial={medium}");
                firstOK&=medium>lightCount&&panel.Contacts==1;m.AtWall();
            }
            if(frame==160)m.BeginCharge();
            if(frame==220)m.ReleaseCharge();
            if(frame==246){
                Debug.Log($"WALL full={panel.Removed} hits={panel.Contacts} stamina={m.Energy}");
                firstOK&=panel.Removed>medium&&panel.Contacts==1&&Mathf.Abs(m.Energy-85)<.01f;
            }
            if(frame>248&&frame<286)m.SetTestInput(Vector2.up,Vector2.zero,false);
            if(frame==312){
                Debug.Log($"WALL crossed={m.Position} grounded={m.grounded}");
                firstOK&=m.Position.z>.6f&&m.grounded;
                m.AtWall();
                m.ResetBody(new Vector3(10.5f,1,-2.7f));
            }
            if(frame==335)m.ActionInput(false,true);
            if(frame==367){
                firstOK&=panel.Contacts==0&&panel.Removed==0;
                Debug.Log($"WALL rebuilt and distant miss={panel.Contacts} PASS={firstOK}");
                panel=BreakPanel.Station(true);m.AtWall(true);
            }
            if(frame==395||frame==495)m.BeginCharge();
            if(frame==452||frame==552)m.ReleaseCharge();
            if(frame==483){
                firstOK&=panel.Removed==0&&panel.Dented>0&&panel.Contacts==1&&panel.pool.Active>0;
                Debug.Log($"THICK dent={panel.Dented} gone={panel.Removed} active={panel.pool.Active}");
            }
            if(frame==581){
                firstOK&=panel.Removed>70&&panel.Contacts==2&&panel.pool.Active<=RubblePool.Limit;
                Debug.Log($"THICK hole={panel.Removed} chips={panel.pool.Active}");
            }
            if(frame==615){
                Debug.Log($"THICK lowest={panel.pool.Lowest}");
                firstOK&=panel.pool.Lowest>-.15f&&panel.pool.Lowest<.32f;
            }
            if(frame>=620&&frame<661)m.SetTestInput(Vector2.up,Vector2.zero,false);
            if(frame==780){
                firstOK&=panel.pool.Active==0&&m.Position.z>.7f&&m.grounded;
                Debug.Log($"THICK crossed={m.Position} pooled={panel.pool.Active} PASS={firstOK}");
                var sw=new System.Diagnostics.Stopwatch();
                int peakCount=0;
                for(int j=0;j<8;j++){
                    panel.Restore();
                    for(int rep=0;rep<6;rep++){
                        var p=panel.transform.TransformPoint(new Vector3((rep/2-1)*1.25f,1.12f,-.24f));
                        sw.Start();panel.Strike(p,Vector3.forward,true,1);sw.Stop();
                        peakCount=Mathf.Max(peakCount,panel.pool.Active);
                    }
                }
                firstOK&=peakCount==RubblePool.Limit;
                Debug.Log($"RUBBLE 48 impacts peak={peakCount} meanCPU={sw.Elapsed.TotalMilliseconds/48:F3}ms PASS={firstOK}");
                var h=view.gameObject.AddComponent<HordeRun>();view.chase=h;
                h.Setup(m,Instantiate(Resources.Load<GameObject>("ChaseStreet"),HordeRun.Origin,Quaternion.identity));h.Testing=true;
                h.StartRun(256);
                for(int frameId=0;frameId<95;frameId++)h.Step();
                m.SetViewAngles(new Vector2(180,0));
                int pushed=h.Push(true);
                Debug.Log($"CHASE near={h.Nearest} touching={h.Touching} pressure={h.Pressure} pushed={pushed}");
                firstOK&=h.Nearest<1&&h.Nearest>.45f&&h.Touching<=24&&h.Pressure>0&&pushed>0;
                for(int frameId=0;frameId<120;frameId++)h.Step();
                firstOK&=h.Result=="OVERRUN";
                h.StartRun(256);
                m.ResetBody(HordeRun.Origin+new Vector3(0,1,51));
                for(int frameId=0;frameId<75;frameId++)h.Step();
                firstOK&=h.OpenLanes==0&&h.PastWall==0;
                var contact=h.gate.transform.TransformPoint(0,1.12f,-.08f);
                h.gate.Strike(contact,Vector3.forward,false,0);h.Step();
                firstOK&=h.OpenLanes==0;
                h.gate.Strike(contact,Vector3.forward,true,1);
                m.ResetBody(HordeRun.Origin+new Vector3(0,1,57));
                for(int frameId=0;frameId<205;frameId++)h.Step();
                Debug.Log($"GATE lanes={h.OpenLanes} crossed={h.PastWall} invalid={h.Invalid}");
                firstOK&=h.OpenLanes>0&&h.PastWall>5&&h.Invalid==0;
                m.ResetBody(HordeRun.Origin+new Vector3(4,2.6f,69));
                for(int frameId=0;frameId<180;frameId++)h.Step();
                Debug.Log($"HEIGHT onTop={h.OnTop} invalid={h.Invalid}");
                firstOK&=h.OnTop>0&&h.Invalid==0;
                h.StartRun(256);m.ResetBody(HordeRun.Origin+new Vector3(0,1,88));h.Step();
                firstOK&=h.Result=="ESCAPED";
                foreach(int count in new[]{256,1000,5000}){
                    h.StartRun(count);
                    var timer=System.Diagnostics.Stopwatch.StartNew();
                    for(int step=0;step<120;step++)h.Step();
                    timer.Stop();
                    Debug.Log($"PERF count={count} mean={timer.Elapsed.TotalMilliseconds/120:F3}ms fields={h.Builds} invalid={h.Invalid} near={h.Nearest}");
                    firstOK&=h.Invalid==0&&h.Nearest<1;
                }
                Debug.Log("HORDE PASS="+firstOK);
                UnityEditor.EditorApplication.Exit(firstOK?0:1);
            }
        }
    }
}
#endif














