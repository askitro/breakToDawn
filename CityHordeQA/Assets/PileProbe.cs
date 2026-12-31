#if UNITY_EDITOR
using UnityEngine;
using Offline3C;
public class PileProbe:MonoBehaviour {
    void Start(){
        var lab=FindFirstObjectByType<HordeLayout>();
        var h=lab.GetComponent<HordeRun>();h.Testing=true;lab.player.acceptHardwareInput=false;
        bool ok=true;
        foreach(int area in new[]{1,2,3}){
            foreach(bool enabledPile in new[]{false,true}){
                lab.allowStacking=enabledPile;
                h.BeginArea(area,256);
                for(int t=0;t<600;t++)h.Step();
                Debug.Log($"PILE wall={area} enabled={enabledPile} packed={h.Anchored} peak={h.PileHeight} first={h.FirstSummit} summit={h.OnTop} invalid={h.Invalid}");
                ok&=h.Invalid==0&&(enabledPile?h.FirstSummit>0&&h.Anchored>0:h.FirstSummit<0&&h.Anchored==0);
                h.Collapse();ok&=h.Anchored==0;
                if(enabledPile&&area==2){
                    for(int s=0;s<420;s++)h.Step();
                    Debug.Log($"REBUILD packed={h.Anchored} peak={h.PileHeight} top={h.OnTop}");
                    ok&=h.Anchored>0&&h.PileHeight>3;
                }
            }
        }
        // Move the same player without resetting the wave, even after the first summit.
        h.BeginArea(2,256);
        for(int t=0;t<360;t++)h.Step();
        foreach(int dest in new[]{0,1,3,0}){
            var feet=dest==0?lab.Origin+new Vector3(0,0,41):lab.Top(dest-1);
            lab.player.ResetBody(feet+Vector3.up*1.02f);
            h.Step();
            int retained=h.Anchored;
            for(int t=1;t<(dest==0?180:750);t++)h.Step();
            Debug.Log($"SWITCH dest={dest} retained={retained} packed={h.Anchored} top={h.OnTop} first={h.FirstSummit} contact={h.Touching} invalid={h.Invalid}");
            ok&=retained==0&&h.Count==256&&h.Invalid==0&&h.Touching>0&&
                (dest==0?h.Anchored==0&&h.OnTop==0:h.OnTop>0&&h.FirstSummit>0&&h.Anchored>0);
        }
        // Sample a ground route across the front, then climb at the side of each ledge.
        foreach(int dest in new[]{1,3}){
            float side=dest==1?-1:1;
            var start=lab.player.Position;
            var front=new Vector3(start.x,lab.Origin.y+1.02f,lab.Origin.z+43);
            var corner=lab.Origin+new Vector3(side*6,1.02f,43);
            var approach=lab.Origin+new Vector3(side*8.5f,1.02f,49);
            var landing=lab.Top(dest-1)+new Vector3(-side*3.6f,1.02f,1.2f);
            for(int t=1;t<=300;t++){
                lab.player.ResetBody(t<=60?Vector3.Lerp(start,front,t/60f):
                    t<=210?Vector3.Lerp(front,corner,(t-60)/150f):Vector3.Lerp(corner,approach,(t-210)/90f));
                h.Step();
                if(t>=60)ok&=h.Anchored==0;
            }
            lab.player.ResetBody(landing);
            for(int t=0;t<900;t++)h.Step();
            Debug.Log($"SIDE dest={dest} packed={h.Anchored} top={h.OnTop} first={h.FirstSummit} contact={h.Touching} invalid={h.Invalid}");
            ok&=h.Invalid==0&&h.OnTop>0&&h.Touching>0;
        }
        foreach(int n in new[]{256,1000,5000}){
            h.BeginArea(2,n);long ticks=0;var samples=new double[360];
            for(int i=0;i<samples.Length;i++){
                long start=System.Diagnostics.Stopwatch.GetTimestamp();h.Step();
                long d=System.Diagnostics.Stopwatch.GetTimestamp()-start;ticks+=d;
                samples[i]=1000.0*d/System.Diagnostics.Stopwatch.Frequency;
            }
            System.Array.Sort(samples);
            Debug.Log($"LOAD agents={h.Count} packed={h.Anchored} top={h.OnTop} avg={ticks*1000.0/samples.Length/System.Diagnostics.Stopwatch.Frequency:F3}ms p95={samples[341]:F3}ms max={samples[359]:F3}ms");
            ok&=n==h.Count&&h.Invalid==0&&h.FirstSummit>0;
        }
        var wall=lab.gate;
        var door=wall.transform.position;
        lab.waveFront.position=door-Vector3.forward*5;
        foreach(float hit in new[]{0f,.95f,1.13f,1.6f,2.4f}){
            h.BeginArea(4,128);
            lab.player.ResetBody(door+new Vector3(0,1.02f,5));
            if(hit>0)wall.Strike(door+new Vector3(.5f,hit,0),Vector3.forward,hit!=.95f,1);
            Physics.SyncTransforms();
            int crossed=0,bad=0;
            var passed=new bool[h.Count];
            var center=door-lab.Origin;
            for(int t=0;t<140;t++){
                h.Step();
                for(int i=0;i<h.Count;i++){
                    var p=h.ProbePosition(i);
                    float x=p.x-center.x,z=p.y-center.z;
                    if(Mathf.Abs(z)<.1f&&Mathf.Abs(x)<2&&wall.PassageFloor(x)<0)bad++;
                    if(!passed[i]&&z>.5f&&Mathf.Abs(x)<2){passed[i]=true;crossed++;}
                }
            }
            bool open=hit==1.13f||hit==1.6f;
            Debug.Log($"BREACH hit={hit} lanes={h.OpenLanes} crossed={crossed} blocked={bad} invalid={h.Invalid}");
            ok&=bad==0&&h.Invalid==0&&(open?h.OpenLanes>0&&crossed>=6:h.OpenLanes==0&&crossed==0);
        }
        // An extra panel must block the route until it is broken during pursuit.
        var extra=Instantiate(wall,wall.transform.parent);
        extra.transform.position=door-Vector3.forward*3;
        lab.waveFront.position=door-Vector3.forward*9;
        h.BeginArea(4,128);
        lab.player.ResetBody(door+new Vector3(0,1.02f,4));
        wall.Strike(door+Vector3.up*1.13f,Vector3.forward,true,1);
        Physics.SyncTransforms();
        for(int t=0;t<35;t++)h.Step();
        int before=h.OpenLanes;
        extra.Strike(extra.transform.position+Vector3.up*1.13f,Vector3.forward,true,1);
        Physics.SyncTransforms();
        int through=0;
        for(int t=0;t<140;t++)h.Step();
        for(int i=0;i<h.Count;i++){
            var p=h.ProbePosition(i);
            if(p.y>door.z-lab.Origin.z+.5f&&Mathf.Abs(p.x-door.x+lab.Origin.x)<2)through++;
        }
        Debug.Log($"DOUBLE before={before} after={h.OpenLanes} through={through} invalid={h.Invalid}");
        ok&=before>0&&h.OpenLanes>before&&through>0&&h.Invalid==0;
        Debug.Log("PILE PASS="+ok);
        UnityEditor.EditorApplication.Exit(ok?0:1);
    }
}
#endif
