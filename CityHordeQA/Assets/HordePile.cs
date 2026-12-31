using UnityEngine;
namespace Offline3C {
public sealed partial class HordeRun {
    HordeLayout layout;
    BreakPanel[] panels;
    int[] hits,lanes;
    void InitPanels(){
        panels=layout.GetComponentsInChildren<BreakPanel>();
        if(gate&&System.Array.IndexOf(panels,gate)<0){
            System.Array.Resize(ref panels,panels.Length+1);
            panels[panels.Length-1]=gate;
        }
        hits=new int[panels.Length];lanes=new int[panels.Length];
        for(int i=0;i<panels.Length;i++){
            panels[i].Restore();
            lanes[i]=nav.Portal(panels[i],root);
            OpenLanes+=lanes[i];
        }
    }
    bool RefreshPanels(Vector2 player){
        bool changed=false;
        for(int i=0;i<panels.Length;i++){
            var wall=panels[i];
            if(!wall||hits[i]==wall.Contacts)continue;
            hits[i]=wall.Contacts;
            OpenLanes-=lanes[i];
            lanes[i]=nav.Portal(wall,root);
            OpenLanes+=lanes[i];
            var door=Flat(wall.transform.position);
            memory=door+Vector2.up*(player.y<door.y?-.85f:.85f);
            seen=tick;changed=true;
        }
        return changed;
    }
    Vector3 root=Origin;
    int area=2,overview;
    const float maxStep=.83f;
    float targetTop,layer=.62f;
    readonly bool[] support=new bool[Max];
    readonly float[] terrain=new float[HordeGrid.N];
    readonly int[] cooldown=new int[HordeGrid.N];
    int releaseUntil,focusTick;
    BoxCollider ledge;
    // Track the baked surface under the pursuit target, never the temporary pile height.
    bool TrackLedge(int cell){
        var next=terrain[cell]>maxStep?nav.surface[cell]:null;
        if(ReferenceEquals(ledge,next))return false;
        if(Anchored>0){
            ReleasePile();
            Buckets();
        }
        ledge=next;
        nav.focus=area!=4&&ledge!=null;
        targetTop=ledge?terrain[cell]:0;
        FirstSummit=-1;focusTick=tick;
        if(nav.focus){
            var bounds=ledge.bounds;
            nav.axis=bounds.center.x-root.x;nav.front=bounds.min.z-root.z;
            nav.span=Mathf.Min(bounds.extents.x,Mathf.Clamp(Mathf.Floor(Mathf.Sqrt(Count)/8)*.5f,.5f,3.5f));
        }
        return true;
    }
    public float FirstSummit{get;private set;}
    public float PileHeight{get;private set;}
    public int Anchored{get;private set;}

    public int Mode=>overview;
    public void SetupLab(HordeLayout config){
        layout=config;root=config.Origin;hero=config.player;gate=config.gate;
        art=new HordeArt(config.floor.GetComponent<MeshFilter>().sharedMesh,config.floor.GetComponent<MeshRenderer>().sharedMaterial);
        overview=config.spectator?1:0;
    }
    void Start(){
        if(layout&&!Testing)BeginArea(layout.startArea,layout.population);
    }
    public void BeginArea(int which,int number){
        if(which!=area)overview=which==4?0:(layout.spectator?1:0);
        if(which==4&&hero.view.observer)hero.view.SetObserver(false);
        root=layout.Origin;area=which;Count=Mathf.Clamp(number,1,Max);
        layer=Mathf.Clamp(layout.bodyDepth,.5f,.8f);
        layer=Mathf.Min(layer,maxStep-.01f);
        var top=area==4?layout.streetStart.position:layout.Top(area-1);
        targetTop=0;
        hero.ResetBody(top+Vector3.up*1.02f);
        hero.SetViewAngles(new Vector2(area==4?layout.streetStart.eulerAngles.y:180,area==4?0:-24));
        tick=scan=seen=Invalid=Builds=clocks=releaseUntil=Anchored=0;
        elapsed=accumulator=Pressure=Cpu=PileHeight=0;FirstSummit=-1;
        Result="";Nearest=99;Touching=PastWall=OnTop=0;
        nav.Bake(layout);OpenLanes=0;
        InitPanels();
        System.Array.Copy(nav.height,terrain,terrain.Length);
        nav.baseFloor=terrain;nav.focus=false;ledge=null;focusTick=0;
        System.Array.Clear(cooldown,0,cooldown.Length);
        System.Array.Clear(support,0,Max);
        System.Array.Clear(nav.density,0,nav.density.Length);
        memory=Flat(top);goal=HordeGrid.Cell(memory);
        Vector2 front=Flat(layout.waveFront.position);
        int cols=Count<=256?18:Count<=1000?40:80;
        float mid=Mathf.Clamp(front.x,-23+cols*.28f,23-cols*.28f);
        int placed=0;
        for(int row=0;row<180&&placed<Count;row++)for(int x=0;x<cols&&placed<Count;x++){
            var v=new Vector2(mid+(x-cols*.5f+.5f)*.56f,front.y-row*.54f);
            if(v.y<.8f||v.y>95||!nav.Free(v)||nav.height[HordeGrid.Cell(v)]!=0)continue;
            pos[placed++]=v;
        }
        // Fill any overflow from unoccupied ground when a marker is moved close to the border.
        for(int i=0;i<placed;i++)nav.density[HordeGrid.Cell(pos[i])]++;
        for(int c=HordeGrid.W;c<HordeGrid.N-HordeGrid.W&&placed<Count;c++){
            var v=HordeGrid.Center(c);
            if(nav.height[c]!=0||nav.density[c]>0||v.y>front.y||!nav.Free(v))continue;
            pos[placed++]=v;
        }
        Count=placed;
        for(int i=0;i<Count;i++){
            vel[i]=Vector2.zero;facing[i]=Vector2.up;stun[i]=level[i]=0;phase[i]=i*1.727f;
        }
        PlacePacks();
    }
    // Reserve part of the existing wave at visible street corners. No mid-run spawning.
    readonly bool[] sleeping=new bool[Max];
    void PlacePacks(){
        System.Array.Clear(sleeping,0,Count);
        if(!layout.cityRun||layout.streetPacks==null)return;
        int used=0;
        foreach(var marker in layout.streetPacks){
            if(!marker)continue;
            for(int j=0;j<12&&used<Count/2;j++){
                var at=Flat(marker.position)+new Vector2(j%4-1.5f,j/4-1)*.65f;
                int cell=HordeGrid.Cell(at);
                if(!nav.Free(at)||nav.height[cell]!=0||nav.density[cell]!=0)continue;
                int i=Count-1-used++;
                pos[i]=at;facing[i]=Vector2.down;sleeping[i]=true;nav.density[cell]++;
            }
        }
    }
    // Only a blocked leader under local crowd pressure can become a support.
    // The surface stores actual packed height; route costs still allow planning towards a blocked lip.
    void Stack(){
        if(!ledge||!layout.allowStacking||tick<releaseUntil||tick-seen>105)return;
        const int w=HordeGrid.W;
        for(int i=0;i<Count;i++){
            if(sleeping[i]||support[i]||stun[i]>0)continue;
            int c=HordeGrid.Cell(pos[i]),to=nav.next[c];
            if(nav.focus&&!nav.InLane(c))continue;
            if(to<0||cooldown[c]>tick||nav.height[to]-nav.height[c]<=maxStep)continue;
            if(Mathf.Abs(level[i]-nav.height[c])>.17f||terrain[c]>.1f)continue;
            int pressure=0;
            for(int y=c-w;y<=c+w;y+=w)
                pressure+=nav.density[y-1]+nav.density[y]+nav.density[y+1];
            if(pressure<layout.pressureRequired)continue;
            support[i]=true;Anchored++;nav.density[c]--;
            pos[i]=HordeGrid.Center(c);level[i]=nav.height[c];vel[i]=Vector2.zero;
            facing[i]=(HordeGrid.Center(to)-pos[i]).normalized;
            nav.height[c]+=layer;
            PileHeight=Mathf.Max(PileHeight,nav.height[c]-terrain[c]);
            cooldown[c]=tick+Mathf.CeilToInt(layout.layerInterval/dt);
        }
    }
    public void Collapse(){ReleasePile();releaseUntil=tick+60;}
    void ReleasePile(){
        for(int i=0;i<Count;i++)if(support[i]){
            support[i]=false;
            int c=HordeGrid.Cell(pos[i]);nav.height[c]=terrain[c];cooldown[c]=0;
            float a=i*2.4f;
            vel[i]=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*3;
            stun[i]=.55f;
        }
        Anchored=0;PileHeight=0;
    }
    bool AtExit()=>layout.exit&&hero.Position.z>=layout.exit.position.z&&Mathf.Abs(hero.Position.x-layout.exit.position.x)<layout.exit.lossyScale.x*.5f;
    public void CameraPose(Camera cam){
        Vector3 focus=hero.Position-Vector3.up;
        if(overview==1){
            cam.transform.position=focus+new Vector3(8,3,-10);
            cam.transform.LookAt(focus+new Vector3(0,-1.2f,-3));
        }else{
            cam.transform.position=focus+new Vector3(0,22,-9);
            cam.transform.LookAt(focus-Vector3.forward*4);
        }
    }
    void ShowLab(){
        if(layout.cityRun){
            float distance=Vector2.Distance(Flat(hero.Position),Flat(layout.exit.position));
            var rect=new Rect(16,16,317,66);
            var old=GUI.color;
            GUI.color=new Color(.04f,.09f,.16f,.9f);GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color=new Color(.45f,1,.84f);
            GUI.Label(new Rect(29,22,298,23),Result==""?$"PORT  09     /     NORTH FERRY     {distance:F0} m":Result+"     /     R  RESTART");
            GUI.color=Color.white;
            GUI.Label(new Rect(29,45,297,22),$"{Count} runners     Pressure {Pressure*100:F0}%      V  Camera");
            GUI.color=new Color(1,.36f,.2f);GUI.DrawTexture(new Rect(16,78,317*Pressure,4),Texture2D.whiteTexture);
            GUI.color=old;
            return;
        }
        var panel=new Rect(14,14,464,120);
        GUI.Box(panel,area==4?"04    /    ESCAPE     "+Result:"PILE TEST     "+(nav.focus?$"{targetTop:F1} m ledge":"Ground"));
        GUI.Label(new Rect(26,40,445,94),
            $"1 / 2 / 3   Walls     4   Run     V   Camera     X   Collapse\nH   {Count} agents      R   Restart      {Cpu:F2} ms / step     {tick*dt:F1} s\n"+
            $"Packed {Anchored}    Moving {Count-Anchored}    Rise {PileHeight:F2} m\n"+
            (area==4?$"Mint gate    Lanes {OpenLanes}    Pressure {Pressure*100:F0}%":$"On top {OnTop}     First arrival {(FirstSummit<0?"--":FirstSummit.ToString("F1")+" s")}"));
    }
}
}
