using UnityEngine;
namespace Offline3C {
internal sealed class HordeGrid {
    // Coordinates in metres, x in [-24,24), z in [0,96). One support height per cell.
    public const int W=96,H=192,N=W*H;
    public readonly float[] height=new float[N];
    public readonly int[] cost=new int[N],next=new int[N],density=new int[N];
    readonly int[] heap=new int[N+1],index=new int[N];
    int size;
    static readonly int[] delta={1,-1,W,-W,W+1,W-1,-W+1,-W-1};
    public static int Cell(Vector2 p)=>Mathf.Clamp((int)(p.x*2+48),0,W-1)+W*Mathf.Clamp((int)(p.y*2),0,H-1);
    public static Vector2 Center(int c)=>new Vector2((c%W-48)*.5f+.25f,c/W*.5f+.25f);
    public HordeGrid(){Reset();}
    public void Reset(){
        System.Array.Clear(height,0,N);
        for(int i=0;i<N;i++)if(i%W==0||i%W==W-1||i<W||i>=N-W)height[i]=-1;
    }
    public void Box(Vector3 p,Vector3 scale){
        for(int z=1;z<H-1;z++)for(int x=1;x<W-1;x++){
            int i=z*W+x;var v=Center(i);
            if(Mathf.Abs(v.x-p.x)<scale.x*.5f&&Mathf.Abs(v.y-p.z)<scale.z*.5f)
                height[i]=scale.y<=1.8f?scale.y:-1;
        }
    }
    public readonly BoxCollider[] surface=new BoxCollider[N];
    bool streets;
    public void Bake(HordeLayout layout){
        streets=layout.cityRun;
        Reset();System.Array.Clear(surface,0,N);
        foreach(var b in layout.geometry.GetComponentsInChildren<BoxCollider>()){
            if(!b.enabled||b.isTrigger||b.TryGetComponent<BreakPanel>(out _))continue;
            var bounds=b.bounds;
            float top=bounds.max.y-layout.Origin.y;
            if(top<.08f)continue;
            var min=bounds.min-layout.Origin;var max=bounds.max-layout.Origin;
            for(int z=1;z<H-1;z++)for(int x=1;x<W-1;x++){
                int i=z*W+x;var p=Center(i);
                if(p.x<min.x||p.y<min.z||p.x>=max.x||p.y>=max.z)continue;
                if(height[i]>=0&&top>height[i]){
                    height[i]=top>8?-1:top;
                    surface[i]=top>8?null:b;
                }
            }
        }
    }
    public int Portal(BreakPanel wall,Vector3 origin){
        int count=0;
        var p=wall.transform.position-origin;
        int row=Mathf.FloorToInt(p.z*2);
        if(row<1||row>=H-1)return 0;
        for(int col=1;col<W-1;col++){
            int c=row*W+col;
            float x=Center(c).x-p.x;
            if(Mathf.Abs(x)>=2||surface[c])continue;
            height[c]=wall.PassageFloor(x);
            if(baseFloor!=null)baseFloor[c]=height[c];
            if(height[c]>=0)count++;
        }
        return count;
    }
    public int Gate(BreakPanel wall){
        int lanes=0;
        for(int x=44;x<52;x++){
            int id=104*W+x;
            height[id]=wall.PassageFloor(Center(id).x);
            if(height[id]>=0)lanes++;
        }
        return lanes;
    }
    public bool Free(Vector2 p){
        const float r=.222f;
        return height[Cell(new Vector2(p.x-r,p.y-r))]>=0&&height[Cell(new Vector2(p.x+r,p.y-r))]>=0
            &&height[Cell(new Vector2(p.x-r,p.y+r))]>=0&&height[Cell(new Vector2(p.x+r,p.y+r))]>=0;
    }
    public Vector2 Move(Vector2 a,Vector2 d){
        var p=new Vector2(a.x+d.x,a.y);
        if(Free(p))a=p;
        p=new Vector2(a.x,a.y+d.y);
        return Free(p)?p:a;
    }
    void Push(int c){
        int i=index[c];if(i==0)i=++size;
        while(i>1&&cost[heap[i/2]]>cost[c]){
            heap[i]=heap[i/2];index[heap[i]]=i;i/=2;
        }
        heap[i]=c;index[c]=i;
    }
    int Pop(){
        int head=heap[1],c=heap[size--],i=1;
        while(2*i<=size){
            int j=2*i;
            if(j<size&&cost[heap[j+1]]<cost[heap[j]])j++;
            if(cost[c]<=cost[heap[j]])break;
            heap[i]=heap[j];index[heap[i]]=i;i=j;
        }
        if(size>0){heap[i]=c;index[c]=i;}
        index[head]=-1;return head;
    }
    public float[] baseFloor;
    public bool focus;
    public float axis,front,span;
    public bool InLane(int cell){
        var p=Center(cell);
        return Mathf.Abs(p.x-axis)<=span && p.y<front;
    }
    public void Build(int target){
        System.Array.Fill(cost,int.MaxValue);System.Array.Clear(index,0,N);System.Array.Fill(next,-1);
        if(height[target]<0)return;
        cost[target]=0;Push(target);
        while(size>0){
            int c=Pop();
            for(int k=0;k<8;k++){
                int v=c+delta[k];
                if(index[v]<0||height[v]<0)continue;
                if(k>=4&&(height[c+(v%W-c%W)]<0||height[c+(v/W-c/W)*W]<0))continue;
                int climb=height[c]>height[v]?54:0;
                // Prefer a real detour to a climb over an unrelated building.
                if(streets&&baseFloor[c]-baseFloor[v]>.83f&&surface[c]!=surface[target])climb=3000;
                if(focus){
                    if(baseFloor[c]-baseFloor[v]>.83f&&!InLane(v))climb=3000;
                    else climb=0;
                }
                int score=cost[c]+(k<4?10:14)+climb+Mathf.Min(14,density[c]*3);
                if(score>=cost[v])continue;
                cost[v]=score;next[v]=c;Push(v);
            }
        }
    }
}
}
