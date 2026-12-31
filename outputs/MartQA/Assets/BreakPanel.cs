using UnityEngine;
using System.Collections.Generic;
namespace Offline3C {
[RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
public sealed class BreakPanel:MonoBehaviour {
    const int W=20,H=15;
    const float Cell=.2f;
    public bool thick;
    public float Depth=>thick?.48f:.16f;
    byte MaxHP=2;
    public Material intact,chipped,stripe;
    public int Removed{get;private set;}
    public int Contacts{get;private set;}
    public int Dented{get;private set;}
    public static BreakPanel Station(bool heavy){
        foreach(var p in FindObjectsByType<BreakPanel>(FindObjectsSortMode.None))if(p.thick==heavy&&p.transform.position.x<80)return p;
        return null;
    }
    readonly byte[,] hp=new byte[W,H];
    readonly List<BoxCollider> boxes=new();
    readonly List<Vector3> verts=new(7500);
    readonly List<int>[] tris={new(4800),new(6500),new(1600)};
    readonly Vector3[,,] corners=new Vector3[W+1,H+1,3];
    readonly Vector3[] debris=new Vector3[W*H];
    Mesh mesh;
    public RubblePool pool{get;private set;}
    // Find 1.8 m of uninterrupted headroom across the whole navigation lane.
    public float PassageFloor(float x){
        int lo=Mathf.FloorToInt((x-.249f)/Cell+W*.5f);
        int hi=Mathf.FloorToInt((x+.249f)/Cell+W*.5f);
        if(lo<0||hi>=W)return -1;
        int floor=0;
        for(int y=0;y<floor+9;y++){
            for(int i=lo;i<=hi;i++){
                if(!Solid(i,y))continue;
                if(y>=2)return -1;
                floor=y+1;
                break;
            }
        }
        return floor*Cell;
    }
    void Awake(){
        mesh=new Mesh{name="Fractured panel"};mesh.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh=mesh;
        GetComponent<MeshRenderer>().sharedMaterials=new[]{intact,chipped,stripe};
        pool=transform.parent.GetComponent<RubblePool>();
        if(!pool)pool=transform.parent.gameObject.AddComponent<RubblePool>();
        MaxHP=(byte)(thick?4:2);
        Restore();
    }
    void OnDestroy(){if(mesh)Destroy(mesh);}
    public void Restore(){
        Contacts=Removed=Dented=0;
        pool.Clear();
        for(int x=0;x<W;x++)for(int y=0;y<H;y++)hp[x,y]=MaxHP;
        Rebuild();
    }
    static Vector3 Center(int x,int y)=>new((x+.5f-W*.5f)*Cell,(y+.5f)*Cell,0);
    static float Noise(int x,int y,int key){
        uint n=unchecked((uint)(x*73471+y*13007+key*31723));
        n=unchecked((n^(n>>16))*0x45d9f3bu);n^=n>>16;
        return (n&65535)/32767.5f-1;
    }
    public void Strike(Vector3 point,Vector3 dir,bool heavy,float power){
        Vector3 p=transform.InverseTransformPoint(point);
        float side=Mathf.Sign(p.z);p.z=0;
        Contacts++;
        float rx=heavy?Mathf.Lerp(.43f,.86f,power):.18f;
        float ry=heavy?Mathf.Lerp(.54f,1.29f,power):.20f;
        int broken=0;Dented=0;
        for(int i=0;i<W;i++)for(int j=0;j<H;j++){
            if(hp[i,j]==0)continue;
            var diff=Center(i,j)-p;
            float x=diff.x/rx,y=diff.y/ry;
            float d=heavy?x*x*x*x+y*y*y*y:x*x+y*y;
            float rough=Noise(i,j,3)*.32f+Noise(i/2,j/2,8)*.18f;
            // Preserve a clear central path in a fully charged opening.
            if(heavy&&power>.97f&&Mathf.Abs(diff.x)<.57f&&Mathf.Abs(diff.y)<1.23f)d=0;
            if(d>1.68f+rough)continue;
            int damage=d<=1.03f+rough?2:1;
            if(thick&&!heavy)damage=1;
            hp[i,j]=(byte)Mathf.Max(0,hp[i,j]-damage);
            if(hp[i,j]==0){Removed++;debris[broken++]=Center(i,j);}
            else Dented++;
        }
        Rebuild();
        int count=broken>0?Mathf.Min(broken,heavy?12:3):heavy?5:2;
        for(int k=0;k<count;k++){
            var pos=broken>0?debris[(2*k+1)*broken/(2*count)]:p;
            float sign=broken==0||k%3==0?side:-side;
            pos.z=sign*(Depth*.5f+.17f);
            pool.Emit(transform.TransformPoint(pos),transform.forward*sign,broken>0&&heavy,k%3==0?chipped:intact);
        }
        pool.Spray(point+side*.075f*transform.forward,side*transform.forward,heavy,intact);
    }
    bool Solid(int x,int y)=>x>=0&&y>=0&&x<W&&y<H&&hp[x,y]>0;
    void Corner(int i,int j){
        int min=MaxHP;bool hole=false;
        for(int x=i-1;x<=i;x++)for(int y=j-1;y<=j;y++){
            if(x<0||x>=W||y<0||y>=H)continue;
            if(hp[x,y]==0)hole=true;
            else min=Mathf.Min(min,hp[x,y]);
        }
        float damage=1-min/(float)MaxHP;
        for(int k=0;k<3;k++){
            float r=hole?.063f:damage*.035f;
            float z=(k-1)*Depth*.5f*(1-damage*(.7f+.18f*Noise(i,j,11)));
            corners[i,j,k]=new Vector3((i-W*.5f)*Cell+r*Noise(i,j,k+1),j*Cell+(j==0?0:r*Noise(i,j,k+5)),z);
        }
    }
    void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int m){
        int n=verts.Count;
        verts.Add(a);verts.Add(b);verts.Add(c);verts.Add(d);
        var t=tris[m];t.Add(n);t.Add(n+1);t.Add(n+2);t.Add(n);t.Add(n+2);t.Add(n+3);
    }
    void Rim(int x,int y,int u,int v){
        for(int k=0;k<2;k++)Face(corners[x,y,k],corners[u,v,k],corners[u,v,k+1],corners[x,y,k+1],1);
    }
    void Rebuild(){
        verts.Clear();foreach(var t in tris)t.Clear();
        for(int x=0;x<=W;x++)for(int y=0;y<=H;y++)Corner(x,y);
        int used=0;
        for(int y=0;y<H;y++){
            int begin=-1;
            for(int x=0;x<=W;x++){
                if(Solid(x,y)){
                    if(begin<0)begin=x;
                    int m=hp[x,y]<MaxHP?1:y==5||y==H-1?2:0;
                    Face(corners[x,y,0],corners[x,y+1,0],corners[x+1,y+1,0],corners[x+1,y,0],m);
                    Face(corners[x,y,2],corners[x+1,y,2],corners[x+1,y+1,2],corners[x,y+1,2],m);
                    if(!Solid(x,y-1))Rim(x,y,x+1,y);
                    if(!Solid(x+1,y))Rim(x+1,y,x+1,y+1);
                    if(!Solid(x,y+1))Rim(x+1,y+1,x,y+1);
                    if(!Solid(x-1,y))Rim(x,y+1,x,y);
                }else if(begin>=0){
                    if(used==boxes.Count)boxes.Add(gameObject.AddComponent<BoxCollider>());
                    var box=boxes[used++];box.enabled=true;
                    box.center=(Center(begin,y)+Center(x-1,y))*.5f;
                    box.size=new Vector3(Cell*(x-begin),Cell,Depth);
                    begin=-1;
                }
            }
        }
        for(int i=used;i<boxes.Count;i++)boxes[i].enabled=false;
        mesh.Clear();mesh.SetVertices(verts);mesh.subMeshCount=3;
        for(int i=0;i<3;i++)mesh.SetTriangles(tris[i],i,false);
        mesh.RecalculateBounds();mesh.RecalculateNormals();
    }
}
}
