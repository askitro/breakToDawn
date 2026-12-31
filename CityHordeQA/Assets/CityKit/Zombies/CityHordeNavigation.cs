using UnityEngine;

namespace Dawn.City {
    // Single street level. Sample static collision once, then share one distance field.
    public sealed class CityHordeNavigation {
        public const float CellSize = .4f;
        readonly Vector2 origin;
        readonly int width, height;
        readonly bool[] free;
        readonly int[] distance, next, queue;
        int goal = -1;
        public int Size => free.Length;
        public float Ground { get; }
        public Bounds Bounds { get; }
        public static Vector2 Flat(Vector3 p) => new(p.x,p.z);
        public Vector3 World(Vector2 p) => new(p.x,Ground,p.y);

        public CityHordeNavigation(Collider road) {
            Physics.SyncTransforms();
            Bounds = road.bounds;
            Ground = Bounds.max.y;
            origin = Flat(Bounds.min);
            width = Mathf.FloorToInt(Bounds.size.x / CellSize);
            height = Mathf.FloorToInt(Bounds.size.z / CellSize);
            free = new bool[width*height];
            distance = new int[Size];
            next = new int[Size];
            queue = new int[Size];
            // A broad phase keeps most of the large flat road out of physics queries.
            var obstacles = new System.Collections.Generic.List<Collider>();
            var overlaps=new Collider[32];
            bool Blocked(Vector3 p) {
                int n=Physics.OverlapCapsuleNonAlloc(p+Vector3.up*.56f,p+Vector3.up*1.33f,.51f,overlaps,~0,QueryTriggerInteraction.Ignore);
                for(int j=0;j<n;j++)
                    if(overlaps[j]!=road && !overlaps[j].attachedRigidbody) return true;
                return n==overlaps.Length;
            }
            foreach(var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
                if(c != road && c.enabled && !c.isTrigger && !c.attachedRigidbody &&
                   c.bounds.min.y < Ground+1.85f && c.bounds.max.y > Ground+.04f)
                    obstacles.Add(c);
            for(int y=1;y<height-1;y++)
                for(int x=1;x<width-1;x++) {
                    int i=x+y*width;
                    var p=World(Center(i));
                    free[i]=road.Raycast(new Ray(p+Vector3.up,Vector3.down),out _,1.1f);
                    foreach(var c in obstacles) {
                        var b=c.bounds;
                        if(p.x < b.min.x-.52f || p.x > b.max.x+.52f ||
                           p.z < b.min.z-.52f || p.z > b.max.z+.52f) continue;
                        // Ray from above also rejects points inside closed, hollow mesh colliders.
                        var ray=new Ray(new Vector3(p.x,b.max.y+.1f,p.z),Vector3.down);
                        if(c.Raycast(ray,out var hit,b.size.y+.2f) && hit.point.y>Ground+.04f ||
                           Blocked(p)) {
                            free[i]=false;
                            break;
                        }
                    }
                }
        }

        public int Cell(Vector2 p) {
            var v=(p-origin)/CellSize;
            if(v.x<0 || v.y<0 || v.x>=width || v.y>=height) return -1;
            return (int)v.x+(int)v.y*width;
        }
        public Vector2 Center(int i) => origin + new Vector2(i%width+.5f,i/width+.5f)*CellSize;
        public bool Free(int i) => i>=0 && i<Size && free[i];
        public bool Reachable(int i) => Free(i) && goal>=0 && distance[i]>=0;
        public int Offset(int x,int y) => x+y*width;
        public bool CanMove(int i,int j) {
            if(!Reachable(j)) return false;
            int dx=j%width-i%width, dy=j/width-i/width;
            return Mathf.Abs(dx)<=1 && Mathf.Abs(dy)<=1 && Free(i+dx) && Free(i+dy*width);
        }

        public void Target(Vector2 player) {
            int cell=Cell(player);
            if(!Reachable(cell) && (!Free(cell) || goal>=0)) {
                float best=float.MaxValue;
                for(int i=0;i<Size;i++) {
                    if(!free[i] || goal>=0 && distance[i]<0) continue;
                    float d=(Center(i)-player).sqrMagnitude;
                    if(d<best){cell=i;best=d;}
                }
            }
            if(cell==goal || !Free(cell)) return;
            goal=cell;
            System.Array.Fill(distance,-1);
            int tail=1;
            queue[0]=cell;
            next[cell]=cell;
            distance[cell]=0;
            for(int k=0;k<tail;k++) {
                int a=queue[k];
                Visit(a-1,a); Visit(a+1,a); Visit(a-width,a); Visit(a+width,a);
            }
            void Visit(int b,int a) {
                if(!free[b] || distance[b]>=0) return;
                distance[b]=distance[a]+1;
                next[b]=a;
                queue[tail++]=b;
            }
        }
        public Vector2 Destination(int i,Vector2 player) {
            if(i==goal) return Cell(player)==goal ? player : Center(goal);
            int best=next[i];
            float score=(Center(best)-player).sqrMagnitude;
            for(int y=-1;y<=1;y++) for(int x=-1;x<=1;x++) {
                int j=i+Offset(x,y);
                if(distance[j]<0 || distance[j]>=distance[i] || !CanMove(i,j)) continue;
                float d=(Center(j)-player).sqrMagnitude;
                if(distance[j]<distance[best] || distance[j]==distance[best] && d<score) {
                    best=j; score=d;
                }
            }
            return Center(best);
        }
    }
}


