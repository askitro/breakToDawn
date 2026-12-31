using UnityEngine;
using Offline3C;
using static Dawn.City.CityHordeNavigation;

namespace Dawn.City {
    [DisallowMultipleComponent]
    public sealed class CityHordeManager : MonoBehaviour {
        public OfflineCharacterMotor player;
        public Collider road;
        public Material material;
        public Mesh cube;
        public int Count => positions?.Length ?? 0;
        public int AwakeCount { get; private set; }
        public Vector2 Position(int i) => positions[i];

        CityHordeNavigation nav;
        HordeArt art;
        Bounds drawBounds;
        Vector2[] positions, home, facing, motion;
        ZombieSpawnPoint[] owners;
        float[] level, phase, stun;
        bool[] active, support;
        int[] heads, links;
        float time, accumulator;
        int tick;
        const float StepTime=1f/30;

        void Start() {
            if(!player || !road || !cube || !material) {
                Debug.LogError("尸群缺少玩家、路面、网格或材质引用",this);
                enabled=false;
                return;
            }
            art=new HordeArt(cube,material);
            Rebuild();
        }
        public void Rebuild() {
            nav=new CityHordeNavigation(road);
            heads=new int[nav.Size];
            drawBounds=nav.Bounds;
            drawBounds.Expand(6);
            ResetHorde();
        }
        public void ResetHorde() {
            if(nav==null) return;
            var sample=new ZombieSpawnSampler(nav,Flat(player.Position),GetComponentsInChildren<ZombieSpawnPoint>());
            foreach(var pair in sample.counts)
                if(pair.Key.isActiveAndEnabled && pair.Value<pair.Key.count)
                    Debug.LogWarning($"{pair.Key.name} 实际生成 {pair.Value}/{pair.Key.count}，请检查位置、间距和总数上限。",pair.Key);
            owners=sample.owners.ToArray();
            positions=sample.positions.ToArray();
            home=sample.positions.ToArray();
            motion=new Vector2[Count];
            facing=new Vector2[Count];
            level=new float[Count];
            phase=new float[Count];
            stun=new float[Count];
            active=new bool[Count];
            support=new bool[Count];
            links=new int[Count];
            time=accumulator=0;
            tick=AwakeCount=0;
            for(int i=0;i<Count;i++) {
                active[i]=owners[i].state==ZombieSpawnPoint.State.直接追击;
                facing[i]=Flat(owners[i].transform.forward).normalized;
                level[i]=nav.Ground;
                phase[i]=i%2*3;
            }
        }
        void Update() {
            accumulator=Mathf.Min(accumulator+Time.deltaTime,StepTime*3);
            while(accumulator>=StepTime) {
                Simulate(Flat(player.Position));
                accumulator-=StepTime;
            }
        }
        public void Simulate(Vector2 target) {
            if(Count==0) return;
            time+=StepTime;
            if(tick++%4==0) nav.Target(target);
            System.Array.Fill(heads,-1);
            for(int i=0;i<Count;i++) {
                int cell=nav.Cell(positions[i]);
                links[i]=heads[cell];
                heads[cell]=i;
            }
            AwakeCount=0;
            for(int i=0;i<Count;i++) {
                motion[i]=Vector2.zero;
                var point=owners[i];
                if(!point || !point.isActiveAndEnabled) continue;
                var p=positions[i];
                int cell=nav.Cell(p);
                float d=(target-p).sqrMagnitude;
                if(d<=point.wakeDistance*point.wakeDistance) active[i]=true;
                Vector2 direction;
                float speed=point.speed;
                if(active[i]) {
                    AwakeCount++;
                    direction=d<.72f ? Vector2.zero : nav.Destination(cell,target)-p;
                } else {
                    if(point.state!=ZombieSpawnPoint.State.游荡) continue;
                    float a=time*.65f+i*2.4f;
                    direction=home[i]+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*Mathf.Min(point.radius,1.5f)-p;
                    speed=Mathf.Min(speed,1);
                }
                var repel=Vector2.zero;
                for(int y=-2;y<=2;y++) for(int x=-2;x<=2;x++) {
                    int bin=cell+nav.Offset(x,y);
                    if(bin<0 || bin>=heads.Length) continue;
                    for(int j=heads[bin];j>=0;j=links[j]) {
                        if(i==j) continue;
                        var delta=p-positions[j];
                        float len=delta.magnitude;
                        if(len<.63f) repel+=delta.normalized*(.63f-len)*5;
                    }
                }
                var step=Vector2.ClampMagnitude(direction,speed*StepTime);
                motion[i]=Vector2.ClampMagnitude(step+repel*StepTime*speed,speed*StepTime);
            }
            for(int i=0;i<Count;i++) {
                var move=motion[i];
                if(move.sqrMagnitude<.000001f) continue;
                var p=positions[i];
                int steps=Mathf.CeilToInt(move.magnitude/.19f);
                var sub=move/steps;
                for(int k=0;k<steps;k++) {
                    int c=nav.Cell(p);
                    if(nav.CanMove(c,nav.Cell(p+sub))) p+=sub;
                    else if(nav.CanMove(c,nav.Cell(p+new Vector2(sub.x,0)))) p.x+=sub.x;
                    else if(nav.CanMove(c,nav.Cell(p+new Vector2(0,sub.y)))) p.y+=sub.y;
                }
                var delta=p-positions[i];
                if(delta.sqrMagnitude>.000001f) facing[i]=delta.normalized;
                phase[i]=(phase[i]+delta.magnitude*3)%6;
                positions[i]=p;
            }
        }
        void LateUpdate() {
            if(Count>0) art.Draw(Count,positions,facing,level,phase,stun,Vector3.zero,support,.62f,drawBounds);
        }
        void OnDestroy() => art?.Dispose();
    }
}
