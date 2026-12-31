using UnityEngine;
namespace Offline3C {
public sealed class RubblePool:MonoBehaviour {
    public const int Limit=18;
    readonly Rigidbody[] bodies=new Rigidbody[Limit];
    readonly float[] end=new float[Limit];
    int slot,serial;
    PhysicsMaterial stone;
    Mesh shard;
    const int ChipLimit=96;
    struct Chip { public Vector3 pos,velocity; public float life,size; }
    readonly Chip[] chips=new Chip[ChipLimit];
    readonly Vector3[] points=new Vector3[ChipLimit*8];
    Vector3[] shape;
    Mesh batch;
    MeshRenderer dustRenderer;
    int cursor;
    public int Active {get{int c=0;foreach(var b in bodies)if(b.gameObject.activeSelf)c++;return c;}}
    public float Lowest {get{float low=100;foreach(var b in bodies)if(b.gameObject.activeSelf)low=Mathf.Min(low,b.position.y);return low;}}
    void Awake(){
        stone=new PhysicsMaterial("Chips"){bounciness=.34f,dynamicFriction=.65f,staticFriction=.74f};
        shard=new Mesh{name="Spall"};
        shard.vertices=new Vector3[]{new(-.54f,-.42f,-.5f),new(.47f,-.5f,-.43f),new(.42f,.35f,-.5f),new(-.28f,.53f,-.35f),
            new(-.4f,-.4f,.43f),new(.55f,-.29f,.49f),new(.24f,.53f,.29f),new(-.49f,.31f,.45f)};
        shard.triangles=new[]{0,3,2,0,2,1,4,5,6,4,6,7,0,1,5,0,5,4,3,7,6,3,6,2,0,4,7,0,7,3,1,2,6,1,6,5};
        shard.RecalculateNormals();
        for(int i=0;i<Limit;i++){
            var g=new GameObject("Pooled rubble");g.transform.SetParent(transform);g.layer=2;
            g.AddComponent<MeshFilter>().sharedMesh=shard;
            g.AddComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var col=g.AddComponent<BoxCollider>();col.sharedMaterial=stone;
            var b=bodies[i]=g.AddComponent<Rigidbody>();
            b.excludeLayers=(1<<30)|(1<<2);b.mass=.3f;b.angularDamping=.8f;
            b.solverIterations=3;b.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            g.SetActive(false);
        }
        var dust=new GameObject("Chips");dust.transform.SetParent(transform);
        batch=new Mesh{name="Chip batch"}; batch.MarkDynamic();
        dust.AddComponent<MeshFilter>().sharedMesh=batch;
        dustRenderer=dust.AddComponent<MeshRenderer>();
        dustRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        dustRenderer.enabled=false;
        shape=shard.vertices;
        var indices=shard.triangles;
        var faces=new int[indices.Length*ChipLimit];
        var normals=new Vector3[points.Length];
        var ns=shard.normals;
        for(int i=0;i<ChipLimit;i++){
            for(int k=0;k<indices.Length;k++)faces[i*indices.Length+k]=8*i+indices[k];
            ns.CopyTo(normals,8*i);
        }
        batch.vertices=points;batch.normals=normals;batch.triangles=faces;
    }
    public void Spray(Vector3 point,Vector3 outward,bool heavy,Material material){
        dustRenderer.sharedMaterial=material;
        for(int i=0;i<(heavy?34:10);i++){
            float a=i*2.4f;
            chips[cursor]=new Chip{pos=point,velocity=outward*(.7f+i%4*.35f)+Vector3.up*(1.2f+Mathf.Sin(a)*2)+Vector3.Cross(Vector3.up,outward)*Mathf.Cos(a)*2,
                size=.026f+.012f*(i%5),life=.26f+.06f*(i%4)};
            cursor=(cursor+1)%ChipLimit;
        }
        dustRenderer.enabled=true;
    }
    void StepDust(){
        if(!dustRenderer.enabled)return;
        int live=0;
        float dt=Time.deltaTime;
        var local=dustRenderer.transform.worldToLocalMatrix;
        for(int i=0;i<ChipLimit;i++){
            ref Chip c=ref chips[i];
            if(c.life<=0)continue;
            c.life-=dt;
            if(c.life<=0)continue;
            c.velocity+=Physics.gravity*(1.4f*dt);
            c.pos+=c.velocity*dt;
            var p=local.MultiplyPoint3x4(c.pos);
            float s=c.size*Mathf.Clamp01(c.life*8);
            for(int k=0;k<8;k++)points[live*8+k]=p+shape[k]*s;
            live++;
        }
        if(live==0){dustRenderer.enabled=false;return;}
        // Unused triangles collapse to a point inside the active bounds.
        for(int k=live*8;k<points.Length;k++)points[k]=points[0];
        batch.vertices=points;batch.RecalculateBounds();
    }
    public void Clear(){
        foreach(var b in bodies)b.gameObject.SetActive(false);
        System.Array.Clear(chips,0,chips.Length);dustRenderer.enabled=false;cursor=slot=0;
    }
    public void Emit(Vector3 point,Vector3 outward,bool big,Material mat){
        int id=slot;slot=(slot+1)%Limit;
        var b=bodies[id];float a=(++serial)*2.4f;
        float s=(big?.20f:.09f)*(1+.2f*Mathf.Sin(a));
        b.transform.localScale=new Vector3(s,s*.78f,s*.62f);
        b.GetComponent<MeshRenderer>().sharedMaterial=mat;
        b.gameObject.SetActive(true);
        b.position=point;b.rotation=Quaternion.Euler(a*50,a*30,0);
        b.linearVelocity=outward*(1.25f+.55f*Mathf.Cos(a))+Vector3.up*(1.1f+Mathf.Sin(a))+
            Vector3.Cross(Vector3.up,outward)*Mathf.Cos(a)*1.6f;
        b.angularVelocity=new Vector3(5,Mathf.Sin(a)*8,Mathf.Cos(a)*7);b.WakeUp();
        end[id]=Time.time+3.2f;
    }
    void Update(){
        StepDust();
        for(int i=0;i<Limit;i++)
            if(bodies[i].gameObject.activeSelf&&Time.time>=end[i])bodies[i].gameObject.SetActive(false);
    }
    void OnDestroy(){if(batch)Destroy(batch);if(stone)Destroy(stone);if(shard)Destroy(shard);}
}
}

