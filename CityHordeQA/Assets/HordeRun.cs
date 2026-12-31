using UnityEngine;
using UnityEngine.InputSystem;
namespace Offline3C {
[DefaultExecutionOrder(100)]
public sealed partial class HordeRun:MonoBehaviour {
    const int Max=5000;
    const float dt=1f/30f;
    public static readonly Vector3 Origin=new(110,0,0);
    public OfflineCharacterMotor hero;
    public BreakPanel gate;
    public int Count{get;private set;}
    public bool Live=>Count>0;
    public int OpenLanes{get;private set;}
    public int Touching{get;private set;}
#if UNITY_EDITOR
    public Vector2 ProbePosition(int i)=>pos[i];
#endif
    public int PastWall{get;private set;}
    public int OnTop{get;private set;}
    public float Nearest{get;private set;}
    public float Pressure{get;private set;}
    public string Result{get;private set;}
    public bool Testing;
    public int Invalid{get;private set;}
    public int Builds{get;private set;}
    public float Cpu{get;private set;}
    readonly HordeGrid nav=new();
    readonly Vector2[] pos=new Vector2[Max],vel=new Vector2[Max],facing=new Vector2[Max];
    readonly float[] level=new float[Max],stun=new float[Max],phase=new float[Max];
    readonly int[] first=new int[HordeGrid.N],link=new int[Max];
    int tick,goal,lastHit,seen,scan,clocks;
    float accumulator,elapsed;
    Vector2 memory;
    HordeArt art;
    Vector2 Flat(Vector3 p)=>new(p.x-root.x,p.z-root.z);
    Vector3 World(Vector2 p,float y)=>root+new Vector3(p.x,y,p.y);
    public void Setup(OfflineCharacterMotor player,GameObject street){
        hero=player;
        gate=street.GetComponentInChildren<BreakPanel>();
        foreach(var obj in street.GetComponentsInChildren<BoxCollider>())
            if(obj.name.StartsWith("Barrier")||obj.name.StartsWith("Perch"))nav.Box(obj.transform.position-Origin,obj.transform.lossyScale);
        art=new HordeArt(street.GetComponentInChildren<MeshFilter>().sharedMesh,gate.intact);
    }
    void OnDestroy(){art?.Dispose();}
    public void StartRun(int n){
        if(layout){BeginArea(area,n);return;}
        Count=Mathf.Clamp(n,1,Max);hero.ResetBody(Origin+new Vector3(0,1.02f,40));
        gate.Restore();lastHit=gate.Contacts;OpenLanes=nav.Gate(gate);
        tick=scan=seen=Invalid=Builds=clocks=0;elapsed=accumulator=Pressure=Cpu=0;
        Result="";Nearest=99;Touching=PastWall=OnTop=0;
        memory=Flat(hero.Position);goal=HordeGrid.Cell(memory);
        System.Array.Clear(nav.density,0,nav.density.Length);
        int cols=n<=256?20:n<=1000?42:80;
        for(int i=0;i<Count;i++){
            pos[i]=new Vector2((i%cols-cols*.5f+.5f)*.56f,35-i/cols*.54f);
            vel[i]=Vector2.zero;facing[i]=Vector2.up;stun[i]=level[i]=0;phase[i]=i*1.727f;
        }
    }
    public void StopRun(){Count=0;Result="";}
    void Update(){
        if(Testing||!hero.acceptHardwareInput)return;
        var k=Keyboard.current;
        if(layout&&k!=null){
            if(!layout.cityRun&&k.digit1Key.wasPressedThisFrame)BeginArea(1,Count);
            if(!layout.cityRun&&k.digit2Key.wasPressedThisFrame)BeginArea(2,Count);
            if(!layout.cityRun&&k.digit3Key.wasPressedThisFrame)BeginArea(3,Count);
            if(k.digit4Key.wasPressedThisFrame)BeginArea(4,Count);
            if(k.rKey.wasPressedThisFrame)BeginArea(area,Count);
            if(k.vKey.wasPressedThisFrame)overview=(overview+1)%3;
            if(k.xKey.wasPressedThisFrame)Collapse();
        }
        if(k!=null){
            if(k.zKey.wasPressedThisFrame)StartRun(Count==0?256:Count);
            else if((!layout||!layout.cityRun)&&k.hKey.wasPressedThisFrame)StartRun(Count==256?1000:Count==1000?5000:256);
            else if(!layout&&(k.rKey.wasPressedThisFrame||k.bKey.wasPressedThisFrame||k.nKey.wasPressedThisFrame||k.gKey.wasPressedThisFrame))StopRun();
        }
        if(!Live||Result!="")return;
        if(!layout&&hero.Position.x<80){StopRun();return;}
        if(layout&&hero.Position.y<root.y-4)BeginArea(area,Count);
        accumulator=Mathf.Min(accumulator+Time.deltaTime,dt*3);
        while(accumulator>=dt&&Result==""){Step();accumulator-=dt;}
    }
    public void LateUpdate(){
        if(Live&&!Testing)art.Draw(Count,pos,facing,level,phase,stun,root,support,layer);
    }
    void Sense(Vector2 player){
        bool changed=layout?RefreshPanels(player):gate&&lastHit!=gate.Contacts;
        if(!layout&&changed){
            lastHit=gate.Contacts;OpenLanes=nav.Gate(gate);
            var door=Flat(gate.transform.position);
            memory=door+Vector2.up*(player.y<door.y?-.85f:.85f);seen=tick;
        }
        if(layout&&(area!=4||layout.cityRun)){if(nav.height[HordeGrid.Cell(player)]>=0)memory=player;seen=tick;}
        else if(tick%3==0){
            bool detected=false;
            for(int k=0;k<12;k++){
                int i=scan++%Count;
                var offset=player-pos[i];
                if(offset.sqrMagnitude>31*31)continue;
                var eyes=World(pos[i],level[i]+1.38f);
                if(!Physics.Linecast(eyes,hero.HeadPosition,1,QueryTriggerInteraction.Ignore)){
                    detected=true;break;
                }
                float hearing=hero.sprinting?10:hero.velocity.sqrMagnitude>4?5:1.5f;
                if(offset.sqrMagnitude<hearing*hearing){detected=true;break;}
            }
            if(detected&&nav.height[HordeGrid.Cell(player)]>=0){memory=player;seen=tick;}
        }
        int target=HordeGrid.Cell(memory);
        if(layout&&TrackLedge(target))changed=true;
        if(changed||tick==0||(tick%6==0&&target!=goal)||tick%18==0){
            goal=target;nav.Build(goal);Builds++;
        }
    }
    void Buckets(){
        System.Array.Fill(first,-1);System.Array.Clear(nav.density,0,nav.density.Length);
        for(int i=0;i<Count;i++){
            if(support[i])continue;
            int c=HordeGrid.Cell(pos[i]);
            link[i]=first[c];first[c]=i;nav.density[c]++;
        }
    }
    Vector2 playerCenter;
    // Reserve capacity as each move commits, including corrections from neighbours.
    void Commit(int i,Vector2 shift){
        var a=pos[i];
        var b=nav.Move(a,shift);
        var v=b-playerCenter;
        if(v.sqrMagnitude<.65f*.65f&&Mathf.Abs(hero.Position.y-root.y-1-level[i])<.9f){
            if(v.sqrMagnitude<.000001f)v=Vector2.right;
            var clear=playerCenter+v.normalized*.65f;
            b=nav.Move(a,Vector2.ClampMagnitude(clear-a,.24f));
        }
        int src=HordeGrid.Cell(a),dst=HordeGrid.Cell(b);
        if(layout&&src!=dst&&nav.height[dst]>level[i]+maxStep)return;
        if(src!=dst){
            int capacity=(b-playerCenter).sqrMagnitude<12f?1:2;
            if(nav.density[dst]>=capacity)return;
            nav.density[src]--;nav.density[dst]++;
        }
        pos[i]=b;
    }
    void Separate(){
        Buckets();
        for(int i=0;i<Count;i++){
            if(support[i])continue;
            int cell=HordeGrid.Cell(pos[i]),budget=20;
            Vector2 correction=default;
            for(int row=cell-HordeGrid.W;row<=cell+HordeGrid.W&&budget>0;row+=HordeGrid.W)
                for(int c=row-1;c<=row+1&&budget>0;c++)
                    for(int j=first[c];j>=0&&budget>0;j=link[j]){
                        if(i==j)continue;
                        budget--;
                        var diff=pos[i]-pos[j];float d=diff.sqrMagnitude;
                        if(d>=.24f||Mathf.Abs(level[i]-level[j])>.75f)continue;
                        if(d<.000001f){correction+=new Vector2(.02f,0);continue;}
                        correction+=diff*((.49f/Mathf.Sqrt(d)-1)*.43f);
                    }
            if(correction.sqrMagnitude>1e-8f)Commit(i,Vector2.ClampMagnitude(correction,.085f));
        }
    }
    public void Step(){
        long start=System.Diagnostics.Stopwatch.GetTimestamp();
        var player=Flat(hero.Position);
        playerCenter=player;
        Buckets();
        Sense(player);
        if(layout&&tick%3==0)Stack();
        for(int i=0;i<Count;i++){
            if(support[i])continue;
            if(sleeping[i]){
                if(stun[i]<=0&&(player-pos[i]).sqrMagnitude>layout.wakeDistance*layout.wakeDistance)continue;
                sleeping[i]=false;
            }
            int c=HordeGrid.Cell(pos[i]),to=nav.next[c];
            var delta=c==goal?memory-pos[i]:to>=0?HordeGrid.Center(to)-pos[i]:Vector2.zero;
            float speed=4.55f+(i*47%103)*.011f;
            if(tick-seen>105)speed=0;
            if(stun[i]>0){stun[i]-=dt;vel[i]*=.87f;}
            else{
                if(Mathf.Abs(level[i]-nav.height[c])>.14f)speed=.48f;
                if((memory-pos[i]).sqrMagnitude<.68f)speed=0;
                else if(to>=0&&nav.density[to]>0)speed*=.72f;
                var target=delta.normalized*speed;
                vel[i]=Vector2.MoveTowards(vel[i],target,dt*32);
                if(target.sqrMagnitude>.01f)facing[i]=Vector2.Lerp(facing[i],target.normalized,.38f);
            }
            Commit(i,vel[i]*dt);
            phase[i]+=dt*(vel[i].magnitude*2.55f);
        }
        Separate();if(Count<=1000)Separate();
        Touching=PastWall=OnTop=0;float nearest=10000;
        for(int i=0;i<Count;i++){
            if(support[i])continue;
            int c=HordeGrid.Cell(pos[i]);float floor=nav.height[c];
            if(floor<0)Invalid++;
            level[i]=Mathf.MoveTowards(level[i],floor,dt*(floor>level[i]?2.3f:5));
            if(layout?targetTop>0&&ReferenceEquals(nav.surface[c],ledge)&&level[i]>=targetTop-.15f:level[i]>1.35f)OnTop++;
            if(pos[i].y>52.6f)PastWall++;
            float d=(player-pos[i]).sqrMagnitude;
            nearest=Mathf.Min(nearest,d);
            if(d<1.08f&&Mathf.Abs(hero.Position.y-root.y-1-level[i])<.93f&&stun[i]<=0&&
                !Physics.Linecast(World(pos[i],level[i]+1.1f),hero.Position,1,QueryTriggerInteraction.Ignore))Touching++;
        }
        Nearest=Mathf.Sqrt(nearest);
        Pressure=Mathf.Clamp01(Pressure+dt*(Touching>0?.44f+.13f*Mathf.Min(4,Touching):-.5f));
        if(Result==""){
            if(layout&&area!=4){if(OnTop>0&&FirstSummit<0)FirstSummit=(tick-focusTick)*dt;}
            else if(Pressure>=1)Result="OVERRUN";
            else if(hero.grounded&&(layout?AtExit():player.y>=87&&Mathf.Abs(player.x)<5))Result="ESCAPED";
        }
        tick++;elapsed+=(float)((System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency);
        if(++clocks==30){Cpu=elapsed/30;clocks=0;elapsed=0;}
    }
    public int Push(bool heavy){
        var p=Flat(hero.Position);
        var dir=Quaternion.Euler(0,hero.lookAngles.x,0)*Vector3.forward;
        int n=0;
        for(int i=0;i<Count;i++){
            if(support[i])continue;
            var d=pos[i]-p;
            if(d.sqrMagnitude>(heavy?3.24f:1.69f)||Mathf.Abs(hero.Position.y-root.y-1-level[i])>1)continue;
            var v=d.normalized;
            if(v.x*dir.x+v.y*dir.z<(heavy?.4f:.7f)||Physics.Linecast(hero.Position,World(pos[i],level[i]+1),1))continue;
            stun[i]=heavy?.85f:.43f;vel[i]=v*(heavy?7:4);n++;
        }
        return n;
    }
    void OnGUI(){
        if(Testing)return;
        if(layout){ShowLab();return;}
        if(!Live){GUI.Box(new Rect(12,149,450,26),"Z   Chase street    /    H   Change crowd size");return;}
        var rect=new Rect(Screen.width*.5f-216,12,432,78);
        if(Screen.width<1390)rect.y=152;
        GUI.Box(rect,Result!=""?Result+"     Z  Retry    R  Exit":"RUN TO THE MINT GATE    /    Q  Look back    F2  Overhead");
        GUI.Label(new Rect(rect.x+11,rect.y+24,422,23),$"H  {Count} runners    {Nearest:F1} m    {Cpu:F2} ms/step    Exit {Mathf.Max(0,87-hero.Position.z):F0} m    Z restart");
        var old=GUI.color;GUI.color=new Color(1,.28f,.1f);
        GUI.DrawTexture(new Rect(rect.x+10,rect.y+55,412*Pressure,9),Texture2D.whiteTexture);GUI.color=old;
    }
}
}
